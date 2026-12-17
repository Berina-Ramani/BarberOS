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
[Route("api/services")]
public sealed class ServicesController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List()
    {
        var services = await database.Services.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.Name)
            .ToListAsync();
        return Ok(await ToResponses(services));
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> Create(ServiceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.DurationMinutes is < 5 or > 480 || request.Price < 0)
            return BadRequest(new { message = "Kontrolloni emrin, kohëzgjatjen dhe çmimin e shërbimit." });
        var service = new Service
        {
            OrganizationId = OrganizationId,
            Name = request.Name.Trim(),
            DurationMinutes = request.DurationMinutes,
            Price = request.Price
        };
        database.Services.Add(service);
        await database.SaveChangesAsync();
        return Created($"/api/services/{service.Id}", (await ToResponses([service])).Single());
    }

    [HttpPut("{id:guid}/barber-prices")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> SetBarberPrice(Guid id, BarberServicePriceRequest request)
    {
        if (request.Price < 0 || request.Price > 9_999_999_999.99m ||
            decimal.Round(request.Price, 2) != request.Price)
            return BadRequest(new { message = "Çmimi nuk mund të jetë negativ dhe duhet të ketë jo më shumë se dy shifra dhjetore." });
        var serviceExists = await database.Services.AnyAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId);
        var barberExists = await database.Barbers.AnyAsync(item =>
            item.Id == request.BarberId && item.OrganizationId == OrganizationId);
        if (!serviceExists || !barberExists)
            return BadRequest(new { message = "Shërbimi ose berberi nuk ekziston në këtë degë." });

        var price = await database.BarberServicePrices.SingleOrDefaultAsync(item =>
            item.OrganizationId == OrganizationId && item.ServiceId == id && item.BarberId == request.BarberId);
        if (price is null)
        {
            database.BarberServicePrices.Add(new BarberServicePrice
            {
                OrganizationId = OrganizationId,
                ServiceId = id,
                BarberId = request.BarberId,
                Price = request.Price
            });
        }
        else
        {
            price.Price = request.Price;
        }
        await database.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}/barber-prices/{barberId:guid}")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> RemoveBarberPrice(Guid id, Guid barberId)
    {
        var price = await database.BarberServicePrices.SingleOrDefaultAsync(item =>
            item.OrganizationId == OrganizationId && item.ServiceId == id && item.BarberId == barberId);
        if (price is null) return NotFound();
        database.BarberServicePrices.Remove(price);
        await database.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("{id:guid}/active")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] bool isActive)
    {
        var service = await database.Services.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId);
        if (service is null) return NotFound();
        service.IsActive = isActive;
        await database.SaveChangesAsync();
        return NoContent();
    }

    private async Task<IReadOnlyList<ServiceResponse>> ToResponses(IReadOnlyCollection<Service> services)
    {
        if (services.Count == 0) return [];
        var serviceIds = services.Select(item => item.Id).ToArray();
        var prices = await database.BarberServicePrices.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId && serviceIds.Contains(item.ServiceId))
            .Join(database.Barbers.AsNoTracking(),
                price => new { price.OrganizationId, price.BarberId },
                barber => new { barber.OrganizationId, BarberId = barber.Id },
                (price, barber) => new
                {
                    price.ServiceId,
                    Response = new BarberServicePriceResponse(price.BarberId, barber.Name, price.Price)
                })
            .ToListAsync();
        return services.Select(service => new ServiceResponse(
            service.Id,
            service.Name,
            service.DurationMinutes,
            service.Price,
            service.IsActive,
            prices.Where(item => item.ServiceId == service.Id)
                .Select(item => item.Response)
                .ToArray()))
            .ToArray();
    }
}
