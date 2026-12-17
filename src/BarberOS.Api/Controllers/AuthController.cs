using System.Security.Claims;
using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Route("api/auth")]
public sealed class AuthController(
    BarberDbContext database,
    IPasswordHasher<AppUser> passwordHasher,
    IConfiguration configuration) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("csrf")]
    public IActionResult Csrf([FromServices] IAntiforgery antiforgery) =>
        Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [AllowAnonymous]
    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.OrganizationName) ||
            string.IsNullOrWhiteSpace(request.Name) ||
            !request.Email.Contains('@') ||
            request.Password.Length < 10 ||
            string.IsNullOrWhiteSpace(request.Country) ||
            request.Currency.Length != 3)
        {
            return BadRequest(new { message = "Plotësoni të dhënat e kërkuara. Fjalëkalimi duhet të ketë të paktën 10 karaktere." });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await database.Users.AnyAsync(user => user.Email == email))
            return Conflict(new { message = "Ky email është regjistruar tashmë." });

        var organization = new Organization
        {
            Name = request.OrganizationName.Trim(),
            CompanyName = "AmBerTech",
            Country = request.Country.Trim(),
            Currency = request.Currency.Trim().ToUpperInvariant(),
            VatRatePercent = SaleTaxCalculator.StandardRateForCountry(request.Country.Trim()),
            CompanyId = Guid.Empty,
            TimeZoneId = request.Country switch
            {
                "Albania" => "Europe/Tirane",
                "North Macedonia" => "Europe/Skopje",
                "Kosovo" => "Europe/Belgrade",
                _ => "Europe/Belgrade"
            }
        };
        organization.CompanyId = organization.Id;
        var user = new AppUser
        {
            OrganizationId = organization.Id,
            Email = email,
            DisplayName = request.Name.Trim(),
            PasswordHash = string.Empty,
            Role = Roles.Owner
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        database.Organizations.Add(organization);
        database.Users.Add(user);
        await database.SaveChangesAsync();
        await SignIn(user, organization.Name, organization.Currency, organization.CompanyId);
        return Ok(ToResponse(user, organization));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<UserResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await database.Users.SingleOrDefaultAsync(candidate => candidate.Email == email);
        if (user is null || !user.IsActive || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
            == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Email ose fjalëkalim i pasaktë." });

        var organization = await database.Organizations
            .SingleAsync(candidate => candidate.Id == user.OrganizationId);
        if ((!organization.IsActive || organization.AccessUntilUtc <= DateTime.UtcNow) &&
            !IsPlatformAdmin(user.Email))
            return Unauthorized(new { message = "Qasja e organizatës është pezulluar. Kontaktoni administruesin." });
        await SignIn(user, organization.Name, organization.Currency, organization.CompanyId);
        return Ok(ToResponse(user, organization));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var activeOrganizationId = User.FindFirstValue("tenant_id");
        if (!Guid.TryParse(userId, out var id) || !Guid.TryParse(activeOrganizationId, out var activeId))
            return Unauthorized();
        var user = await database.Users.SingleOrDefaultAsync(candidate => candidate.Id == id);
        if (user is null) return Unauthorized();
        var homeCompanyId = await database.Organizations.Where(home => home.Id == user.OrganizationId)
            .Select(home => home.CompanyId).SingleOrDefaultAsync();
        var organization = await database.Organizations.SingleOrDefaultAsync(candidate =>
            candidate.Id == activeId && candidate.CompanyId == homeCompanyId);
        return organization is null ? Unauthorized() : Ok(ToResponse(user, organization));
    }

    [Authorize]
    [HttpPatch("profile")]
    public async Task<ActionResult<UserResponse>> UpdateProfile(UserProfileRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var id)) return Unauthorized();
        var name = request.Name?.Trim();
        var email = request.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120 ||
            string.IsNullOrWhiteSpace(email) || email.Length > 254 || !email.Contains('@'))
            return BadRequest(new { message = "Emri (deri në 120 karaktere) dhe email-i i vlefshëm janë të detyrueshëm." });

        var user = await database.Users.SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.IsActive);
        if (user is null) return Unauthorized();
        var homeCompanyId = await database.Organizations.Where(candidate => candidate.Id == user.OrganizationId)
            .Select(candidate => candidate.CompanyId).SingleAsync();
        if (!Guid.TryParse(User.FindFirstValue("tenant_id"), out var activeOrganizationId))
            return Unauthorized();
        var organization = await database.Organizations.SingleOrDefaultAsync(candidate =>
            candidate.Id == activeOrganizationId && candidate.CompanyId == homeCompanyId);
        if (organization is null) return Unauthorized();
        if (await database.Users.AnyAsync(candidate => candidate.Email == email && candidate.Id != id))
            return Conflict(new { message = "Ky email është përdorur tashmë." });

        user.DisplayName = name;
        user.Email = email;
        await database.SaveChangesAsync();
        await SignIn(user, organization.Name, organization.Currency, organization.CompanyId, organization.Id);
        return Ok(ToResponse(user, organization));
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private async Task SignIn(
        AppUser user,
        string organizationName,
        string currency,
        Guid companyId,
        Guid? activeOrganizationId = null)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("password_version", PasswordSessionVersion.For(user.PasswordHash)),
            new Claim("tenant_id", (activeOrganizationId ?? user.OrganizationId).ToString()),
            new Claim("company_id", companyId.ToString()),
            new Claim("organization_name", organizationName),
            new Claim("currency", currency)
        };
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    }

    private bool IsPlatformAdmin(string email) =>
        string.Equals(email, configuration["PlatformAdmin:Email"], StringComparison.OrdinalIgnoreCase);

    private UserResponse ToResponse(AppUser user, Organization organization) =>
        new(user.Id, user.DisplayName, user.Email, user.Role, organization.Name, organization.Currency, organization.Id,
            IsPlatformAdmin(user.Email));
}
