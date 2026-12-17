using System.Data;
using System.Security.Claims;
using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
[Route("api/staff-payments")]
public sealed class StaffPaymentsController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StaffPaymentResponse>>> List()
    {
        return await (
            from payment in database.StaffPayments.AsNoTracking()
            join barber in database.Barbers.AsNoTracking()
                on new { payment.OrganizationId, payment.BarberId }
                equals new { barber.OrganizationId, BarberId = barber.Id }
            where payment.OrganizationId == OrganizationId
            orderby payment.CreatedAtUtc descending
            select new StaffPaymentResponse(
                payment.Id, payment.BarberId, barber.Name, payment.Amount,
                payment.PaymentMethod, payment.Notes, payment.CreatedAtUtc))
            .Take(100).ToArrayAsync();
    }

    [HttpPost]
    public async Task<ActionResult<StaffPaymentResponse>> Create(StaffPaymentRequest request)
    {
        var notes = request.Notes?.Trim();
        if (request.Amount <= 0 || request.Amount > 9_999_999_999.99m ||
            decimal.Round(request.Amount, 2) != request.Amount ||
            request.PaymentMethod is not ("Cash" or "Card") ||
            notes?.Length > 500)
            return BadRequest(new { message = "Kontrolloni shumën, metodën e pagesës dhe shënimet." });
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        var barber = await database.Barbers.SingleOrDefaultAsync(item =>
            item.Id == request.BarberId && item.OrganizationId == OrganizationId);
        if (barber is null) return BadRequest(new { message = "Berberi nuk u gjet në këtë organizatë." });

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var register = request.PaymentMethod == "Cash"
            ? await database.CashRegisterSessions.SingleOrDefaultAsync(item =>
                item.OrganizationId == OrganizationId && item.ClosedAtUtc == null)
            : null;
        if (request.PaymentMethod == "Cash" && register is null)
            return Conflict(new { message = "Hapni arkën para regjistrimit të pagesës cash për stafin." });

        var payment = new StaffPayment
        {
            OrganizationId = OrganizationId,
            BarberId = barber.Id,
            CashRegisterSessionId = register?.Id,
            PaidByUserId = userId,
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes,
        };
        database.StaffPayments.Add(payment);
        database.Expenses.Add(new Expense
        {
            OrganizationId = OrganizationId,
            CashRegisterSessionId = register?.Id,
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            Category = "Pagesë staf",
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes,
        });
        try
        {
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (PostgresException exception) when (exception.SqlState == "40001")
        {
            return Conflict(new { message = "Arka u ndryshua njëkohësisht. Rifreskoni dhe provoni përsëri." });
        }
        catch (DbUpdateException exception) when
            (exception.InnerException is PostgresException { SqlState: "40001" })
        {
            return Conflict(new { message = "Arka u ndryshua njëkohësisht. Rifreskoni dhe provoni përsëri." });
        }
        return Created($"/api/staff-payments/{payment.Id}",
            new StaffPaymentResponse(payment.Id, barber.Id, barber.Name, payment.Amount,
                payment.PaymentMethod, payment.Notes, payment.CreatedAtUtc));
    }
}
