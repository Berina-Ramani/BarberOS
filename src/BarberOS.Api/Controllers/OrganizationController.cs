using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize]
[Route("api/organization")]
public sealed class OrganizationController(BarberDbContext database, IConfiguration configuration) : TenantControllerBase
{
    [HttpGet("branches")]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> GetBranches()
    {
        var companyId = await database.Organizations.AsNoTracking()
            .Where(item => item.Id == OrganizationId)
            .Select(item => item.CompanyId)
            .SingleAsync();
        return Ok(await database.Organizations.AsNoTracking()
            .Where(item => item.CompanyId == companyId)
            .OrderBy(item => item.Name)
            .Select(item => new OrganizationBranchResponse(
                item.Id, item.Name, item.Address, item.Country, item.Currency))
            .ToListAsync());
    }

    [HttpPost("branches")]
    [Authorize(Roles = Roles.Owner)]
    public async Task<ActionResult<OrganizationBranchResponse>> CreateBranch(OrganizationBranchRequest request)
    {
        var name = request.Name?.Trim();
        var address = request.Address?.Trim();
        var country = request.Country?.Trim();
        var currency = request.Currency?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120 ||
            address?.Length > 240 ||
            country is not ("Kosovo" or "Albania" or "North Macedonia") ||
            currency is not ("EUR" or "ALL" or "MKD"))
            return BadRequest(new { message = "Emri, adresa, shteti ose monedha e degës nuk është e vlefshme." });

        var companyId = await database.Organizations
            .Where(item => item.Id == OrganizationId)
            .Select(item => item.CompanyId)
            .SingleAsync();
        var branch = new Organization
        {
            CompanyId = companyId,
            Name = name,
            CompanyName = await database.Organizations.AsNoTracking()
                .Where(item => item.Id == OrganizationId)
                .Select(item => item.CompanyName)
                .SingleAsync(),
            Address = string.IsNullOrWhiteSpace(address) ? null : address,
            Country = country,
            Currency = currency,
            TimeZoneId = country switch
            {
                "Albania" => "Europe/Tirane",
                "North Macedonia" => "Europe/Skopje",
                _ => "Europe/Belgrade"
            },
            VatRatePercent = SaleTaxCalculator.StandardRateForCountry(country)
        };
        database.Organizations.Add(branch);
        await database.SaveChangesAsync();
        return Created($"/api/organization/branches/{branch.Id}",
            new OrganizationBranchResponse(branch.Id, branch.Name, branch.Address, branch.Country, branch.Currency));
    }

    [HttpPost("active-branch")]
    [Authorize(Roles = Roles.Owner)]
    public async Task<ActionResult<UserResponse>> SwitchBranch(SwitchOrganizationBranchRequest request)
    {
        var companyId = await database.Organizations.AsNoTracking()
            .Where(item => item.Id == OrganizationId)
            .Select(item => item.CompanyId)
            .SingleAsync();
        var organization = await database.Organizations.SingleOrDefaultAsync(item =>
            item.Id == request.OrganizationId && item.CompanyId == companyId);
        if (organization is null)
            return NotFound(new { message = "Dega nuk u gjet në këtë kompani." });

        var claims = User.Claims
            .Where(claim => claim.Type is not ("tenant_id" or "organization_name" or "currency"))
            .ToList();
        claims.Add(new Claim("tenant_id", organization.Id.ToString()));
        claims.Add(new Claim("organization_name", organization.Name));
        claims.Add(new Claim("currency", organization.Currency));
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var id)) return Unauthorized();
        var user = await database.Users.SingleAsync(item => item.Id == id && item.IsActive);
        return new UserResponse(
            user.Id, user.DisplayName, user.Email, user.Role, organization.Name, organization.Currency, organization.Id,
            string.Equals(user.Email, configuration["PlatformAdmin:Email"], StringComparison.OrdinalIgnoreCase));
    }

    [HttpGet]
    public async Task<ActionResult<OrganizationResponse>> Get()
    {
        var organization = await database.Organizations.AsNoTracking()
            .SingleAsync(item => item.Id == OrganizationId);
        return new OrganizationResponse(organization.Name, organization.Address, organization.LogoUrl,
            organization.Currency, organization.Country, organization.VatRatePercent, organization.CompanyName);
    }

    [HttpPut]
    [Authorize(Roles = Roles.Owner)]
    public async Task<ActionResult<OrganizationResponse>> Update(OrganizationProfileRequest request)
    {
        var name = request.Name?.Trim();
        var address = request.Address?.Trim();
        var logoUrl = request.LogoUrl?.Trim();
        var companyName = request.CompanyName?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120 ||
            companyName?.Length > 120 ||
            address?.Length > 240 || logoUrl?.Length > 1000 ||
            request.VatRatePercent is < 0 or > 100 ||
            request.VatRatePercent is decimal vatRate && decimal.Round(vatRate, 2) != vatRate)
            return BadRequest(new { message = "Kontrolloni emrin, adresën, logon ose normën e DDV-së (0–100%, dy shifra dhjetore)." });
        if (!string.IsNullOrEmpty(logoUrl) &&
            (!Uri.TryCreate(logoUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http")))
            return BadRequest(new { message = "Logoja duhet të jetë URL e vlefshme HTTP ose HTTPS." });

        var organization = await database.Organizations.SingleAsync(item => item.Id == OrganizationId);
        organization.Name = name;
        if (companyName is not null)
        {
            var companyOrganizations = await database.Organizations
                .Where(item => item.CompanyId == organization.CompanyId)
                .ToListAsync();
            var updatedCompanyName = string.IsNullOrWhiteSpace(companyName) ? "AmBerTech" : companyName;
            foreach (var companyOrganization in companyOrganizations)
                companyOrganization.CompanyName = updatedCompanyName;
        }
        organization.Address = string.IsNullOrWhiteSpace(address) ? null : address;
        organization.LogoUrl = string.IsNullOrWhiteSpace(logoUrl) ? null : logoUrl;
        if (request.VatRatePercent is decimal updatedVatRate)
            organization.VatRatePercent = updatedVatRate;
        await database.SaveChangesAsync();
        return new OrganizationResponse(organization.Name, organization.Address, organization.LogoUrl,
            organization.Currency, organization.Country, organization.VatRatePercent, organization.CompanyName);
    }

    [HttpGet("business-hours")]
    public async Task<ActionResult<IReadOnlyList<BusinessHourResponse>>> GetBusinessHours()
    {
        var stored = await database.BusinessHours.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .ToDictionaryAsync(item => item.DayOfWeek);
        var response = Enumerable.Range(0, 7)
            .Select(day => stored.TryGetValue(day, out var item)
                ? ToResponse(item)
                : new BusinessHourResponse(day, true, "09:00", "17:00"))
            .ToArray();
        return response;
    }

    [HttpGet("booking-settings")]
    public async Task<ActionResult<BookingSettingsResponse>> GetBookingSettings()
    {
        var buffer = await database.Organizations.AsNoTracking()
            .Where(item => item.Id == OrganizationId)
            .Select(item => item.AppointmentBufferMinutes)
            .SingleAsync();
        return new BookingSettingsResponse(buffer);
    }

    [HttpPut("booking-settings")]
    [Authorize(Roles = Roles.Owner)]
    public async Task<ActionResult<BookingSettingsResponse>> UpdateBookingSettings(BookingSettingsRequest request)
    {
        if (request.BufferMinutes is < 0 or > 120 || request.BufferMinutes % 5 != 0)
            return BadRequest(new { message = "Koha shtesë duhet të jetë 0–120 minuta, me hapa nga 5 minuta." });
        var organization = await database.Organizations.SingleAsync(item => item.Id == OrganizationId);
        organization.AppointmentBufferMinutes = request.BufferMinutes;
        await database.SaveChangesAsync();
        return new BookingSettingsResponse(organization.AppointmentBufferMinutes);
    }

    [HttpPut("business-hours")]
    [Authorize(Roles = Roles.Owner)]
    public async Task<ActionResult<IReadOnlyList<BusinessHourResponse>>> UpdateBusinessHours(
        [FromBody] IReadOnlyList<BusinessHourRequest> request)
    {
        if (request.Count != 7 || request.Select(item => item.DayOfWeek).Distinct().Count() != 7 ||
            request.Any(item => item.DayOfWeek is < 0 or > 6 ||
                !TimeOnly.TryParseExact(item.OpensAt, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ||
                !TimeOnly.TryParseExact(item.ClosesAt, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)))
            return BadRequest(new { message = "Përcaktoni orarin për secilën ditë të javës në formatin HH:mm." });

        var hours = request.Select(item => new BusinessHour
        {
            OrganizationId = OrganizationId,
            DayOfWeek = item.DayOfWeek,
            IsClosed = item.IsClosed,
            OpensAt = TimeOnly.ParseExact(item.OpensAt, "HH:mm", CultureInfo.InvariantCulture),
            ClosesAt = TimeOnly.ParseExact(item.ClosesAt, "HH:mm", CultureInfo.InvariantCulture)
        }).ToArray();
        if (hours.Any(item => !item.IsClosed && item.ClosesAt <= item.OpensAt))
            return BadRequest(new { message = "Ora e mbylljes duhet të jetë pas orës së hapjes." });

        await using var transaction = await database.Database.BeginTransactionAsync();
        var existing = await database.BusinessHours.Where(item => item.OrganizationId == OrganizationId).ToListAsync();
        database.BusinessHours.RemoveRange(existing);
        database.BusinessHours.AddRange(hours);
        await database.SaveChangesAsync();
        await transaction.CommitAsync();
        return hours.OrderBy(item => item.DayOfWeek).Select(ToResponse).ToArray();
    }

    private static BusinessHourResponse ToResponse(BusinessHour item) =>
        new(item.DayOfWeek, item.IsClosed,
            item.OpensAt.ToString("HH:mm", CultureInfo.InvariantCulture),
            item.ClosesAt.ToString("HH:mm", CultureInfo.InvariantCulture));
}
