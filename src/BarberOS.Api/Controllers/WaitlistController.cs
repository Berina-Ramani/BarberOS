using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
[Route("api/waitlist")]
public sealed class WaitlistController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WaitlistEntryResponse>>> List()
    {
        var entries = await (
            from entry in database.AppointmentWaitlistEntries.AsNoTracking()
            join customer in database.Customers.AsNoTracking()
                on new { entry.OrganizationId, Id = entry.CustomerId }
                equals new { customer.OrganizationId, customer.Id }
            join service in database.Services.AsNoTracking()
                on new { entry.OrganizationId, Id = entry.ServiceId }
                equals new { service.OrganizationId, service.Id }
            join barber in database.Barbers.AsNoTracking()
                on new { entry.OrganizationId, entry.BarberId }
                equals new { barber.OrganizationId, BarberId = (Guid?)barber.Id } into barbers
            from barber in barbers.DefaultIfEmpty()
            where entry.OrganizationId == OrganizationId
            orderby entry.CreatedAtUtc, entry.Id
            select new WaitlistEntryResponse(
                entry.Id,
                entry.CustomerId,
                entry.ServiceId,
                entry.BarberId,
                customer.Name,
                customer.Phone,
                service.Name,
                barber == null ? null : barber.Name,
                entry.CreatedAtUtc))
            .ToListAsync();

        return entries;
    }

    [HttpPost]
    public async Task<ActionResult<WaitlistEntryResponse>> Create(WaitlistEntryRequest request)
    {
        var customer = await database.Customers.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == request.CustomerId && item.OrganizationId == OrganizationId);
        var service = await database.Services.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == request.ServiceId && item.OrganizationId == OrganizationId && item.IsActive);
        if (customer is null || service is null)
            return BadRequest(new { message = "Klienti ose shërbimi nuk është i vlefshëm." });

        Barber? barber = null;
        if (request.BarberId is Guid barberId)
        {
            barber = await database.Barbers.AsNoTracking().SingleOrDefaultAsync(item =>
                item.Id == barberId && item.OrganizationId == OrganizationId && item.IsActive);
            if (barber is null)
                return BadRequest(new { message = "Berberi i zgjedhur nuk është aktiv ose nuk ekziston." });
        }

        var entry = new AppointmentWaitlistEntry
        {
            OrganizationId = OrganizationId,
            CustomerId = customer.Id,
            ServiceId = service.Id,
            BarberId = barber?.Id
        };
        database.AppointmentWaitlistEntries.Add(entry);
        await database.SaveChangesAsync();

        return Created($"/api/waitlist/{entry.Id}", new WaitlistEntryResponse(
            entry.Id,
            entry.CustomerId,
            entry.ServiceId,
            entry.BarberId,
            customer.Name,
            customer.Phone,
            service.Name,
            barber?.Name,
            entry.CreatedAtUtc));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remove(Guid id)
    {
        var entry = await database.AppointmentWaitlistEntries.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId);
        if (entry is null) return NotFound();

        database.AppointmentWaitlistEntries.Remove(entry);
        await database.SaveChangesAsync();
        return NoContent();
    }
}
