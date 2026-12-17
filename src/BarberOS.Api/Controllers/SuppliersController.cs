using System.Data;
using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
[Route("api/suppliers")]
public sealed class SuppliersController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SupplierResponse>>> List() =>
        await database.Suppliers.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.Name)
            .Select(item => new SupplierResponse(item.Id, item.Name, item.ContactName, item.Phone, item.Email, item.IsActive))
            .ToListAsync();

    [HttpPost]
    public async Task<ActionResult<SupplierResponse>> Create(SupplierRequest request)
    {
        var name = request.Name?.Trim();
        var contact = request.ContactName?.Trim();
        var phone = request.Phone?.Trim();
        var email = request.Email?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 160 || contact?.Length > 120 ||
            phone?.Length > 32 || email?.Length > 254 ||
            (!string.IsNullOrWhiteSpace(email) &&
             (!System.Net.Mail.MailAddress.TryCreate(email, out var address) ||
              !address.Address.Equals(email, StringComparison.OrdinalIgnoreCase))))
            return BadRequest(new { message = "Kontrolloni emrin dhe të dhënat e kontaktit të furnitorit." });

        var supplier = new Supplier
        {
            OrganizationId = OrganizationId,
            Name = name,
            ContactName = string.IsNullOrWhiteSpace(contact) ? null : contact,
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone,
            Email = string.IsNullOrWhiteSpace(email) ? null : email
        };
        database.Suppliers.Add(supplier);
        await database.SaveChangesAsync();
        return Created($"/api/suppliers/{supplier.Id}", ToResponse(supplier));
    }

    [HttpPost("purchases")]
    public async Task<ActionResult<ProductPurchaseResponse>> CreatePurchase(ProductPurchaseRequest request)
    {
        if (request.Quantity is <= 0 or > 100_000 || request.UnitCost is < 0 or > 9_999_999_999.99m ||
            decimal.Round(request.UnitCost, 2) != request.UnitCost)
            return BadRequest(new { message = "Sasia duhet të jetë pozitive dhe kostoja deri në dy shifra dhjetore." });

        try
        {
            await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var supplier = await database.Suppliers.SingleOrDefaultAsync(item =>
                item.Id == request.SupplierId && item.OrganizationId == OrganizationId && item.IsActive);
            var product = await database.Products.SingleOrDefaultAsync(item =>
                item.Id == request.ProductId && item.OrganizationId == OrganizationId);
            if (supplier is null || product is null)
                return BadRequest(new { message = "Furnitori ose produkti nuk është aktiv/i vlefshëm." });

            var updatedStock = (long)product.StockQuantity + request.Quantity;
            if (updatedStock > int.MaxValue)
                return Conflict(new { message = "Sasia e stokut tejkalon kufirin e lejuar." });

            var purchase = new ProductPurchase
            {
                OrganizationId = OrganizationId,
                SupplierId = supplier.Id,
                ProductId = product.Id,
                Quantity = request.Quantity,
                UnitCost = request.UnitCost
            };
            product.StockQuantity = (int)updatedStock;
            database.ProductPurchases.Add(purchase);
            database.StockMovements.Add(new StockMovement
            {
                OrganizationId = OrganizationId,
                ProductId = product.Id,
                QuantityDelta = request.Quantity,
                Reason = $"Purchase:{supplier.Name}"
            });
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
            return Created($"/api/suppliers/purchases/{purchase.Id}",
                new ProductPurchaseResponse(purchase.Id, supplier.Name, product.Name,
                    purchase.Quantity, purchase.UnitCost, purchase.PurchasedAtUtc));
        }
        catch (PostgresException exception) when (exception.SqlState == "40001")
        {
            return Conflict(new { message = "Stoku ndryshoi njëkohësisht. Rifreskoni dhe provoni përsëri." });
        }
    }

    [HttpGet("purchases")]
    public async Task<ActionResult<IReadOnlyList<ProductPurchaseResponse>>> ListPurchases(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        if (from is not null && to is not null && (to < from || to.Value.DayNumber - from.Value.DayNumber > 366))
            return BadRequest(new { message = "Periudha e kërkuar nuk është e vlefshme." });
        var query = database.ProductPurchases.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId);
        if (from is not null)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(item => item.PurchasedAtUtc >= start);
        }
        if (to is not null)
        {
            var end = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(item => item.PurchasedAtUtc < end);
        }
        return await query
            .Join(database.Suppliers, item => item.SupplierId, supplier => supplier.Id,
                (item, supplier) => new { item, supplier })
            .Join(database.Products, row => row.item.ProductId, product => product.Id,
                (row, product) => new ProductPurchaseResponse(row.item.Id, row.supplier.Name, product.Name,
                    row.item.Quantity, row.item.UnitCost, row.item.PurchasedAtUtc))
            .OrderByDescending(item => item.PurchasedAtUtc)
            .Take(500)
            .ToListAsync();
    }

    private static SupplierResponse ToResponse(Supplier item) =>
        new(item.Id, item.Name, item.ContactName, item.Phone, item.Email, item.IsActive);
}
