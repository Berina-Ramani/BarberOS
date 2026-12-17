using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize]
[Route("api/promotions")]
public sealed class PromotionsController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> List()
    {
        var promotions = await database.Promotions.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .Join(database.Services.AsNoTracking(),
                promotion => new { promotion.OrganizationId, promotion.ServiceId },
                service => new { service.OrganizationId, ServiceId = service.Id },
                (promotion, service) => new PromotionResponse(
                    promotion.Id, promotion.ServiceId, service.Name, promotion.Name, promotion.DiscountType,
                    promotion.DiscountValue, promotion.StartsAtUtc, promotion.EndsAtUtc, promotion.IsActive))
            .OrderBy(item => item.StartsAtUtc)
            .ToListAsync();
        return Ok(promotions);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> Create(PromotionRequest request)
    {
        var name = request.Name?.Trim();
        var startsAtUtc = request.StartsAtUtc.UtcDateTime;
        var endsAtUtc = request.EndsAtUtc.UtcDateTime;
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120 ||
            request.DiscountType is not ("Percent" or "Amount") ||
            request.DiscountValue <= 0 || request.DiscountValue > 9_999_999_999.99m ||
            decimal.Round(request.DiscountValue, 2) != request.DiscountValue ||
            request.DiscountType == "Percent" && request.DiscountValue > 100 ||
            endsAtUtc <= startsAtUtc)
            return BadRequest(new { message = "Kontrolloni emrin, llojin, vlerën dhe periudhën e promocionit." });

        var service = await database.Services.SingleOrDefaultAsync(item =>
            item.Id == request.ServiceId && item.OrganizationId == OrganizationId && item.IsActive);
        if (service is null)
            return BadRequest(new { message = "Promocioni duhet t'i përkasë një shërbimi aktiv të kësaj dege." });
        if (request.DiscountType == "Amount" && request.DiscountValue >= service.Price)
            return BadRequest(new { message = "Zbritja fikse duhet të jetë më e vogël se çmimi bazë i shërbimit." });

        var promotion = new Promotion
        {
            OrganizationId = OrganizationId,
            ServiceId = service.Id,
            Name = name,
            DiscountType = request.DiscountType,
            DiscountValue = request.DiscountValue,
            StartsAtUtc = startsAtUtc,
            EndsAtUtc = endsAtUtc
        };
        database.Promotions.Add(promotion);
        await database.SaveChangesAsync();
        return Created($"/api/promotions/{promotion.Id}", new PromotionResponse(
            promotion.Id, service.Id, service.Name, promotion.Name, promotion.DiscountType,
            promotion.DiscountValue, promotion.StartsAtUtc, promotion.EndsAtUtc, promotion.IsActive));
    }

    [HttpPatch("{id:guid}/active")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] bool isActive)
    {
        var promotion = await database.Promotions.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId);
        if (promotion is null) return NotFound();
        promotion.IsActive = isActive;
        await database.SaveChangesAsync();
        return NoContent();
    }
}
