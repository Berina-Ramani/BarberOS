using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize]
[Route("api/service-packages")]
public sealed class ServicePackagesController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List()
    {
        var packages = await database.ServicePackages.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.Name)
            .ToListAsync();
        var items = await database.ServicePackageItems.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .Join(database.Services.AsNoTracking(),
                item => new { item.OrganizationId, item.ServiceId },
                service => new { service.OrganizationId, ServiceId = service.Id },
                (item, service) => new { item.PackageId, service.Name })
            .ToListAsync();
        return Ok(packages.Select(package => new ServicePackageResponse(
            package.Id,
            package.Name,
            package.Price,
            package.IsActive,
            items.Where(item => item.PackageId == package.Id).Select(item => item.Name).ToArray())));
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> Create(ServicePackageRequest request)
    {
        var name = request.Name?.Trim();
        var serviceIds = request.ServiceIds?.Distinct().ToArray() ?? [];
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120 ||
            request.Price <= 0 || request.Price > 9_999_999_999.99m ||
            decimal.Round(request.Price, 2) != request.Price ||
            serviceIds.Length is < 2 or > 20)
            return BadRequest(new { message = "Paketa duhet të ketë emër, çmim të vlefshëm dhe 2–20 shërbime të ndryshme." });

        var services = await database.Services.Where(item =>
            item.OrganizationId == OrganizationId && item.IsActive && serviceIds.Contains(item.Id)).ToListAsync();
        if (services.Count != serviceIds.Length)
            return BadRequest(new { message = "Të gjitha shërbimet e paketës duhet të jenë aktive në këtë degë." });

        var package = new ServicePackage
        {
            OrganizationId = OrganizationId,
            Name = name,
            Price = request.Price
        };
        database.ServicePackages.Add(package);
        database.ServicePackageItems.AddRange(serviceIds.Select(serviceId => new ServicePackageItem
        {
            OrganizationId = OrganizationId,
            PackageId = package.Id,
            ServiceId = serviceId
        }));
        await database.SaveChangesAsync();
        return Created($"/api/service-packages/{package.Id}", new ServicePackageResponse(
            package.Id, package.Name, package.Price, package.IsActive,
            services.OrderBy(item => item.Name).Select(item => item.Name).ToArray()));
    }

    [HttpPatch("{id:guid}/active")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] bool isActive)
    {
        var package = await database.ServicePackages.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId);
        if (package is null) return NotFound();
        package.IsActive = isActive;
        await database.SaveChangesAsync();
        return NoContent();
    }
}
