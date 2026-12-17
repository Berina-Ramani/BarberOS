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
[Route("api/customers")]
public sealed class CustomersController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search)
    {
        var query = database.Customers.Where(item => item.OrganizationId == OrganizationId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Name.Contains(term) || item.Phone.Contains(term));
        }
        return Ok(await query.OrderBy(item => item.Name).Take(100).ToListAsync());
    }

    [HttpGet("{id:guid}/visits")]
    public async Task<IActionResult> Visits(Guid id)
    {
        var customerExists = await database.Customers.AnyAsync(item =>
        item.Id == id && item.OrganizationId == OrganizationId);
        if (!customerExists) return NotFound();

        var rows = await database.Appointments.AsNoTracking()
        .Where(item => item.OrganizationId == OrganizationId && item.CustomerId == id)
        .Join(database.Customers, appointment => appointment.CustomerId, customer => customer.Id,
            (appointment, customer) => new { appointment, customer })
        .Join(database.Services, row => row.appointment.ServiceId, service => service.Id,
            (row, service) => new { row.appointment, row.customer, service })
        .Join(database.Barbers, row => row.appointment.BarberId, barber => barber.Id,
            (row, barber) => new AppointmentResponse(
                row.appointment.Id, row.appointment.CustomerId, row.appointment.ServiceId, row.appointment.BarberId,
                row.customer.Name, row.customer.Phone, row.service.Name, barber.Name,
                row.appointment.StartsAtUtc, row.appointment.EndsAtUtc, row.appointment.Status))
        .OrderByDescending(item => item.StartsAtUtc)
        .Take(100)
        .ToListAsync();
        return Ok(rows);
    }

    [HttpPatch("{id:guid}/profile")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager + "," + Roles.Barber)]
    public async Task<IActionResult> UpdateProfile(Guid id, CustomerProfileRequest request)
    {
        var customer = await database.Customers.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId);
        if (customer is null) return NotFound();
        if (request.Notes?.Length > 1000)
            return BadRequest(new { message = "Shënimi nuk mund të jetë më i gjatë se 1000 karaktere." });
        if (request.FavoriteBarberId is not null &&
            !await database.Barbers.AnyAsync(item => item.Id == request.FavoriteBarberId &&
                                                       item.OrganizationId == OrganizationId && item.IsActive))
            return BadRequest(new { message = "Berberi i preferuar nuk është aktiv ose nuk ekziston." });
        customer.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        customer.FavoriteBarberId = request.FavoriteBarberId;
        await database.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager + "," + Roles.Barber)]
    public async Task<IActionResult> Create(CustomerRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Phone))
            return BadRequest(new { message = "Emri dhe numri i telefonit janë të detyrueshëm." });
        var customer = new Customer
        {
            OrganizationId = OrganizationId,
            Name = request.Name.Trim(),
            Phone = request.Phone.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            MarketingConsent = request.MarketingConsent
        };
        database.Customers.Add(customer);
        await database.SaveChangesAsync();
        return Created($"/api/customers/{customer.Id}", customer);
    }
}
