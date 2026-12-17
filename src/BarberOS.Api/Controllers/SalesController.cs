using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Data;
using Npgsql;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize]
[Route("api/sales")]
public sealed class SalesController(BarberDbContext database) : TenantControllerBase
{
    private static readonly string[] PaymentMethods = ["Cash", "Card", "Split"];

    [HttpGet]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> List() =>
        Ok(await database.Sales.Where(item => item.OrganizationId == OrganizationId)
            .OrderByDescending(item => item.CreatedAtUtc).Take(100).ToListAsync());

    [HttpPost]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager + "," + Roles.Barber)]
    public async Task<IActionResult> Create(SaleRequest request)
    {
        if (request.Amount <= 0 || request.Amount > 9_999_999_999.99m ||
            decimal.Round(request.Amount, 2) != request.Amount ||
            !PaymentMethods.Contains(request.PaymentMethod, StringComparer.Ordinal) ||
            request.Quantity is < 1 or > 1000 ||
            request.TipAmount < 0 || request.TipAmount > 999_999_999.99m ||
            decimal.Round(request.TipAmount, 2) != request.TipAmount ||
            new[] { request.ProductId, request.ServiceId, request.PackageId }.Count(item => item is not null) > 1 ||
            request.PromotionId is not null && request.ServiceId is null)
            return BadRequest(new { message = "Shuma duhet të jetë pozitive dhe pagesa të jetë Cash ose Card." });
        if (request.CustomerId is not null &&
            !await database.Customers.AnyAsync(item =>
                item.Id == request.CustomerId && item.OrganizationId == OrganizationId))
            return BadRequest(new { message = "Klienti nuk është i vlefshëm." });
        if (request.BarberId is not null &&
            !await database.Barbers.AnyAsync(item =>
                item.Id == request.BarberId && item.OrganizationId == OrganizationId))
            return BadRequest(new { message = "Berberi nuk është i vlefshëm." });
        if (request.TipBarberId is not null &&
            !await database.Barbers.AnyAsync(item =>
                item.Id == request.TipBarberId && item.OrganizationId == OrganizationId))
            return BadRequest(new { message = "Marrësi i bakshishit nuk është i vlefshëm." });
        if (request.TipAmount > 0 && request.TipBarberId is null && request.BarberId is null)
            return BadRequest(new { message = "Zgjidhni berberin që merr bakshishin." });
        if (request.ServiceId is not null &&
            !await database.Services.AnyAsync(item =>
                item.Id == request.ServiceId && item.OrganizationId == OrganizationId && item.IsActive))
            return BadRequest(new { message = "Shërbimi nuk është aktiv ose nuk ekziston." });
        var discountAmount = 0m;
        if (request.PromotionId is not null)
        {
            var now = DateTime.UtcNow;
            var promotion = await database.Promotions.SingleOrDefaultAsync(item =>
                item.Id == request.PromotionId && item.OrganizationId == OrganizationId &&
                item.ServiceId == request.ServiceId && item.IsActive &&
                item.StartsAtUtc <= now && item.EndsAtUtc > now);
            if (promotion is null)
                return BadRequest(new { message = "Promocioni nuk është aktiv për këtë shërbim ose ka skaduar." });
            discountAmount = PromotionRules.CalculateDiscount(
                request.Amount, promotion.DiscountType, promotion.DiscountValue);
        }
        var totalAmount = request.Amount - discountAmount;
        var vatRatePercent = await database.Organizations
            .Where(item => item.Id == OrganizationId)
            .Select(item => item.VatRatePercent)
            .SingleAsync();
        var taxBreakdown = SaleTaxCalculator.SplitInclusive(totalAmount, vatRatePercent);
        var commissionRatePercent = request.BarberId is not null &&
                                    (request.ServiceId is not null || request.PackageId is not null)
            ? await database.Barbers.Where(item =>
                    item.OrganizationId == OrganizationId && item.Id == request.BarberId)
                .Select(item => item.CommissionRatePercent).SingleOrDefaultAsync()
            : 0m;
        var commissionAmount = CommissionCalculator.Calculate(taxBreakdown.NetAmount, commissionRatePercent);
        if (request.PaymentMethod == "Split" &&
            (request.CashAmount is null || request.CardAmount is null ||
             request.CashAmount < 0 || request.CardAmount < 0 ||
             request.CashAmount + request.CardAmount != totalAmount ||
             decimal.Round(request.CashAmount.Value, 2) != request.CashAmount ||
             decimal.Round(request.CardAmount.Value, 2) != request.CardAmount))
            return BadRequest(new { message = "Për pagesë të ndarë, shumat Cash dhe Card duhet të jenë të vlefshme dhe të barabarta me totalin pas zbritjes." });
        ServicePackage? servicePackage = null;
        if (request.PackageId is not null)
        {
            servicePackage = await database.ServicePackages.SingleOrDefaultAsync(item =>
                item.Id == request.PackageId && item.OrganizationId == OrganizationId && item.IsActive);
            if (servicePackage is null || request.Amount != servicePackage.Price)
                return BadRequest(new { message = "Paketa nuk është aktive në këtë degë ose shuma nuk përputhet me çmimin e saj." });
        }

        try
        {
            await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var activeRegister = await database.CashRegisterSessions.SingleOrDefaultAsync(item =>
                item.OrganizationId == OrganizationId && item.ClosedAtUtc == null);
            Product? product = null;
            if (request.ProductId is not null)
            {
                product = await database.Products.SingleOrDefaultAsync(item =>
                    item.Id == request.ProductId && item.OrganizationId == OrganizationId && item.IsActive);
                if (product is null)
                    return BadRequest(new { message = "Produkti nuk është aktiv ose nuk ekziston." });
                if (product.StockQuantity < request.Quantity)
                    return Conflict(new { message = "Stoku i produktit nuk mjafton për këtë shitje." });
                product.StockQuantity -= request.Quantity;
            }

            var sale = new Sale
            {
                OrganizationId = OrganizationId,
                CustomerId = request.CustomerId,
                BarberId = request.BarberId,
                ServiceId = request.ServiceId,
                ProductId = request.ProductId,
                PackageId = request.PackageId,
                PromotionId = request.PromotionId,
                DiscountAmount = discountAmount,
                CashRegisterSessionId = activeRegister?.Id,
                Quantity = request.Quantity,
                Amount = totalAmount,
                VatRatePercent = vatRatePercent,
                VatAmount = taxBreakdown.VatAmount,
                NetAmount = taxBreakdown.NetAmount,
                CommissionRatePercent = commissionRatePercent,
                CommissionAmount = commissionAmount,
                TipAmount = request.TipAmount,
                TipBarberId = request.TipAmount > 0 ? request.TipBarberId ?? request.BarberId : null,
                CashAmount = request.PaymentMethod == "Cash" ? totalAmount :
                    request.PaymentMethod == "Split" ? request.CashAmount!.Value : 0m,
                CardAmount = request.PaymentMethod == "Card" ? totalAmount :
                    request.PaymentMethod == "Split" ? request.CardAmount!.Value : 0m,
                PaymentMethod = request.PaymentMethod,
                ReceiptReference = string.IsNullOrWhiteSpace(request.ReceiptReference) ? null : request.ReceiptReference.Trim()
            };
            database.Sales.Add(sale);
            if (product is not null)
                database.StockMovements.Add(new StockMovement
                {
                    OrganizationId = OrganizationId,
                    ProductId = product.Id,
                    SaleId = sale.Id,
                    QuantityDelta = -request.Quantity,
                    Reason = "Sale"
                });
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
            return Created($"/api/sales/{sale.Id}", sale);
        }
        catch (PostgresException exception) when (exception.SqlState == "40001")
        {
            return Conflict(new { message = "Stoku u ndryshua njëkohësisht. Rifreskoni dhe provoni përsëri." });
        }
    }

    [HttpPost("{saleId:guid}/refund")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> Refund(Guid saleId, SaleRefundRequest request)
    {
        var reason = request.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            return BadRequest(new { message = "Shkruani arsyen e rimbursimit (deri në 500 karaktere)." });
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var sale = await database.Sales.SingleOrDefaultAsync(item =>
            item.OrganizationId == OrganizationId && item.Id == saleId);
        if (sale is null)
            return NotFound(new { message = "Shitja nuk u gjet." });
        if (sale.IsRefunded || await database.SaleRefunds.AnyAsync(item =>
                item.OrganizationId == OrganizationId && item.SaleId == saleId))
            return Conflict(new { message = "Kjo shitje është rimbursuar tashmë." });
        if (!SaleRefundRules.CanRefundCashSale(sale))
            return BadRequest(new { message = "Rimbursimi mbështetet vetëm për shitje të paguara tërësisht cash." });

        var register = await database.CashRegisterSessions.SingleOrDefaultAsync(item =>
            item.OrganizationId == OrganizationId && item.ClosedAtUtc == null);
        if (register is null)
            return Conflict(new { message = "Hapni arkën para se të regjistroni rimbursimin cash." });

        var now = DateTime.UtcNow;
        var refund = new SaleRefund
        {
            OrganizationId = OrganizationId,
            SaleId = sale.Id,
            ProcessedByUserId = userId,
            CashRegisterSessionId = register.Id,
            Amount = sale.Amount,
            Reason = reason,
            CreatedAtUtc = now
        };
        sale.IsRefunded = true;
        sale.RefundedAtUtc = now;
        database.SaleRefunds.Add(refund);
        database.Expenses.Add(new Expense
        {
            OrganizationId = OrganizationId,
            CashRegisterSessionId = register.Id,
            Amount = refund.Amount,
            PaymentMethod = "Cash",
            Category = "Rimbursim",
            Notes = $"Shitja {sale.Id}: {reason}",
            CreatedAtUtc = now
        });

        try
        {
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
            return Ok(new SaleRefundResponse(refund.Id, sale.Id, refund.Amount, refund.Reason, refund.CreatedAtUtc));
        }
        catch (DbUpdateException exception) when
            (exception.InnerException is PostgresException { SqlState: "23505" or "40001" })
        {
            return Conflict(new { message = "Shitja u rimbursua njëkohësisht nga një përdorues tjetër. Rifreskoni shitjet." });
        }
        catch (PostgresException exception) when (exception.SqlState == "40001")
        {
            return Conflict(new { message = "Arka ose shitja u ndryshua njëkohësisht. Rifreskoni dhe provoni përsëri." });
        }
    }
}
