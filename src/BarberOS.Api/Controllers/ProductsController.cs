using System.Data;
using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize]
[Route("api/products")]
public sealed class ProductsController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager + "," + Roles.Barber)]
    public async Task<ActionResult<IReadOnlyList<ProductResponse>>> List([FromQuery] bool activeOnly = false)
    {
        var query = database.Products.AsNoTracking().Where(item => item.OrganizationId == OrganizationId);
        if (activeOnly) query = query.Where(item => item.IsActive);
        return await query.OrderBy(item => item.Name)
            .Select(item => new ProductResponse(item.Id, item.Name, item.Sku, item.Price,
                item.StockQuantity, item.LowStockThreshold, item.IsActive))
            .ToListAsync();
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<ActionResult<ProductResponse>> Create(ProductRequest request)
    {
        var name = request.Name?.Trim();
        var sku = request.Sku?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120 || sku?.Length > 80 ||
            request.Price < 0 || request.StockQuantity < 0 || request.LowStockThreshold < 0)
            return BadRequest(new { message = "Kontrolloni emrin, SKU-në, çmimin dhe sasitë jo-negative." });
        if (!string.IsNullOrWhiteSpace(sku) &&
            await database.Products.AnyAsync(item => item.OrganizationId == OrganizationId && item.Sku == sku))
            return Conflict(new { message = "SKU-ja është përdorur tashmë në këtë berberhane." });

        var product = new Product
        {
            OrganizationId = OrganizationId,
            Name = name,
            Sku = string.IsNullOrWhiteSpace(sku) ? null : sku,
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            LowStockThreshold = request.LowStockThreshold
        };
        database.Products.Add(product);
        if (product.StockQuantity > 0)
            database.StockMovements.Add(new StockMovement
            {
                OrganizationId = OrganizationId,
                ProductId = product.Id,
                QuantityDelta = product.StockQuantity,
                Reason = "InitialStock"
            });
        await database.SaveChangesAsync();
        return Created($"/api/products/{product.Id}", ToResponse(product));
    }

    [HttpPatch("{id:guid}/active")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] bool isActive)
    {
        var product = await database.Products.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId);
        if (product is null) return NotFound();
        product.IsActive = isActive;
        await database.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:guid}/adjust-stock")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> AdjustStock(Guid id, StockAdjustmentRequest request)
    {
        if (request.Quantity == 0 || Math.Abs((long)request.Quantity) > 100_000 ||
            string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 120)
            return BadRequest(new { message = "Sasia duhet të jetë jo-zero dhe arsyeja deri në 120 karaktere." });

        try
        {
            await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var product = await database.Products.SingleOrDefaultAsync(item =>
                item.Id == id && item.OrganizationId == OrganizationId);
            if (product is null) return NotFound();
            var updatedStock = (long)product.StockQuantity + request.Quantity;
            if (updatedStock < 0)
                return Conflict(new { message = "Stoku nuk mund të bëhet negativ." });
            product.StockQuantity = (int)updatedStock;
            database.StockMovements.Add(new StockMovement
            {
                OrganizationId = OrganizationId,
                ProductId = product.Id,
                QuantityDelta = request.Quantity,
                Reason = request.Reason.Trim()
            });
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
            return NoContent();
        }
        catch (PostgresException exception) when (exception.SqlState == "40001")
        {
            return Conflict(new { message = "Stoku u ndryshua njëkohësisht. Rifreskoni dhe provoni përsëri." });
        }
    }

    [HttpGet("{id:guid}/movements")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> Movements(Guid id)
    {
        var exists = await database.Products.AnyAsync(item => item.Id == id && item.OrganizationId == OrganizationId);
        if (!exists) return NotFound();
        return Ok(await database.StockMovements.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId && item.ProductId == id)
            .Join(database.Products, movement => movement.ProductId, product => product.Id,
                (movement, product) => new StockMovementResponse(
                    movement.Id, product.Name, movement.QuantityDelta, movement.Reason, movement.CreatedAtUtc))
            .OrderByDescending(item => item.CreatedAtUtc).Take(100).ToListAsync());
    }

    private static ProductResponse ToResponse(Product product) =>
        new(product.Id, product.Name, product.Sku, product.Price,
            product.StockQuantity, product.LowStockThreshold, product.IsActive);
}
