using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
[Route("api/team/accounts")]
public sealed class TeamAccountsController(
    BarberDbContext database,
    IPasswordHasher<AppUser> passwordHasher) : TenantControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() =>
        Ok(await database.Users.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.DisplayName)
            .Select(item => new StaffAccountResponse(item.Id, item.DisplayName, item.Email, item.Role, item.IsActive))
            .ToListAsync());

    [HttpPost]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Create(StaffAccountRequest request)
    {
        var role = request.Role.Trim();
        var email = request.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(request.Name) || !email.Contains('@') ||
            request.Password.Length < 10 || role is not (Roles.Manager or Roles.Barber))
            return BadRequest(new { message = "Emri, email-i, fjalëkalimi 10+ karaktere dhe roli janë të detyrueshëm." });
        if (await database.Users.AnyAsync(item => item.Email == email))
            return Conflict(new { message = "Ky email është përdorur tashmë." });

        var account = new AppUser
        {
            OrganizationId = OrganizationId,
            Email = email,
            DisplayName = request.Name.Trim(),
            PasswordHash = string.Empty,
            Role = role
        };
        account.PasswordHash = passwordHasher.HashPassword(account, request.Password);
        database.Users.Add(account);
        if (role == Roles.Barber && !await database.Barbers.AnyAsync(item =>
                item.OrganizationId == OrganizationId && item.Email == email))
        {
            database.Barbers.Add(new Barber
            {
                OrganizationId = OrganizationId,
                Name = account.DisplayName,
                Email = email
            });
        }
        await database.SaveChangesAsync();
        return Created($"/api/team/accounts/{account.Id}",
            new StaffAccountResponse(account.Id, account.DisplayName, account.Email, account.Role, account.IsActive));
    }

    [HttpPatch("{id:guid}/active")]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] bool isActive)
    {
        var account = await database.Users.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId);
        if (account is null) return NotFound();
        if (account.Role == Roles.Owner)
            return BadRequest(new { message = "Llogaria e pronarit nuk mund të çaktivizohet nga ky ekran." });
        account.IsActive = isActive;
        await database.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id:guid}/password")]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> ResetPassword(Guid id, PasswordResetRequest request)
    {
        if (request.NewPassword is null || request.NewPassword.Length < 10)
            return BadRequest(new { message = "Fjalëkalimi i ri duhet të ketë së paku 10 karaktere." });
        var account = await database.Users.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId && item.Role != Roles.Owner);
        if (account is null) return NotFound();
        account.PasswordHash = passwordHasher.HashPassword(account, request.NewPassword);
        await database.SaveChangesAsync();
        return NoContent();
    }
}
