using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize]
[Route("api/barbers")]
public sealed class BarbersController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() =>
        Ok(await database.Barbers.Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.Name).ToListAsync());

    [HttpPost]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> Create(BarberRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 120 ||
            request.Email?.Length > 254 || request.Specialties?.Length > 500 ||
            request.CommissionRatePercent is < 0 or > 100 ||
            decimal.Round(request.CommissionRatePercent, 2) != request.CommissionRatePercent)
            return BadRequest(new { message = "Kontrolloni emrin, email-in, specialitetet ose komisionin (0–100%)." });
        var barber = new Barber
        {
            OrganizationId = OrganizationId,
            Name = request.Name.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            Specialties = string.IsNullOrWhiteSpace(request.Specialties) ? null : request.Specialties.Trim(),
            CommissionRatePercent = request.CommissionRatePercent
        };
        database.Barbers.Add(barber);
        await database.SaveChangesAsync();
        return Created($"/api/barbers/{barber.Id}", barber);
    }

    [HttpPatch("{id:guid}/active")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] bool isActive)
    {
        var barber = await database.Barbers.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId);
        if (barber is null) return NotFound();
        barber.IsActive = isActive;
        await database.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("{id:guid}/commission")]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> SetCommission(Guid id, [FromBody] decimal ratePercent)
    {
        if (ratePercent is < 0 or > 100 || decimal.Round(ratePercent, 2) != ratePercent)
            return BadRequest(new { message = "Komisioni duhet të jetë 0–100% me dy shifra dhjetore." });
        var barber = await database.Barbers.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId);
        if (barber is null) return NotFound();
        barber.CommissionRatePercent = ratePercent;
        await database.SaveChangesAsync();
        return NoContent();
    }
}
