using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize]
[Route("api/platform-admin/organizations")]
public sealed class PlatformAdminController(
    BarberDbContext database,
    IConfiguration configuration,
    IPasswordHasher<AppUser> passwordHasher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PlatformOrganizationResponse>>> List(
        [FromHeader(Name = "X-Platform-Admin-Key")] string? key)
    {
        if (!PlatformAdminAuthorization.IsAuthorized(User, key, configuration)) return Forbid();
        return await database.Organizations.AsNoTracking()
            .OrderBy(item => item.Name)
            .Select(item => new PlatformOrganizationResponse(
                item.Id,
                item.Name,
                database.Users.Where(user => user.OrganizationId == item.Id && user.Role == Roles.Owner)
                    .Select(user => user.Email).FirstOrDefault() ?? "",
                item.Country,
                item.Currency,
                item.IsActive && (item.AccessUntilUtc == null || item.AccessUntilUtc > DateTime.UtcNow),
                item.AccessUntilUtc,
                item.CreatedAtUtc,
                database.Barbers.Count(barber => barber.OrganizationId == item.Id),
                database.Users.Count(user => user.OrganizationId == item.Id)))
            .ToArrayAsync();
    }

    [HttpPut("{organizationId:guid}")]
    public async Task<IActionResult> Update(
        Guid organizationId,
        PlatformOrganizationRequest request,
        [FromHeader(Name = "X-Platform-Admin-Key")] string? key)
    {
        if (!PlatformAdminAuthorization.IsAuthorized(User, key, configuration)) return Forbid();
        if (request.AccessUntilUtc is not null &&
            request.AccessUntilUtc.Value <= DateTimeOffset.UtcNow)
            return BadRequest(new { message = "Data e skadimit duhet të jetë në të ardhmen." });

        var organization = await database.Organizations.SingleOrDefaultAsync(item => item.Id == organizationId);
        if (organization is null) return NotFound();
        organization.IsActive = request.IsActive;
        organization.AccessUntilUtc = request.AccessUntilUtc?.UtcDateTime;
        await database.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{organizationId:guid}/owner-password")]
    public async Task<IActionResult> ResetOwnerPassword(
        Guid organizationId,
        PasswordResetRequest request,
        [FromHeader(Name = "X-Platform-Admin-Key")] string? key)
    {
        if (!PlatformAdminAuthorization.IsAuthorized(User, key, configuration)) return Forbid();
        if (request.NewPassword is null || request.NewPassword.Length < 10)
            return BadRequest(new { message = "Fjalëkalimi i ri duhet të ketë së paku 10 karaktere." });
        var owner = await database.Users.SingleOrDefaultAsync(user =>
            user.OrganizationId == organizationId && user.Role == Roles.Owner);
        if (owner is null) return NotFound();
        owner.PasswordHash = passwordHasher.HashPassword(owner, request.NewPassword);
        await database.SaveChangesAsync();
        return NoContent();
    }
}
