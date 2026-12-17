using System.Security.Claims;
using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize]
public sealed class SupportRequestsController(
    BarberDbContext database,
    IConfiguration configuration) : TenantControllerBase
{
    [HttpGet("api/support/requests")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<ActionResult<IReadOnlyList<SupportRequestResponse>>> ListForOrganization()
    {
        return await database.SupportRequests.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderByDescending(item => item.CreatedAtUtc)
            .Select(item => new SupportRequestResponse(
                item.Id,
                item.OrganizationId,
                "",
                "",
                item.Subject,
                item.Description,
                item.Status,
                item.Response,
                item.CreatedAtUtc,
                item.UpdatedAtUtc))
            .ToArrayAsync();
    }

    [HttpPost("api/support/requests")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
    public async Task<ActionResult<SupportRequestResponse>> Create(CreateSupportRequest request)
    {
        var subject = request.Subject.Trim();
        var description = request.Description.Trim();
        if (subject.Length is 0 or > 120 || description.Length is 0 or > 2000)
            return BadRequest(new { message = "Plotësoni temën dhe përshkrimin (deri në 120 dhe 2000 karaktere)." });
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var item = new SupportRequest
        {
            OrganizationId = OrganizationId,
            SubmittedByUserId = userId,
            Subject = subject,
            Description = description,
            Status = "Open",
        };
        database.SupportRequests.Add(item);
        await database.SaveChangesAsync();
        return Created("api/support/requests", new SupportRequestResponse(
            item.Id, item.OrganizationId, "", "", item.Subject, item.Description, item.Status,
            item.Response, item.CreatedAtUtc, item.UpdatedAtUtc));
    }

    [HttpGet("api/platform-admin/support")]
    public async Task<ActionResult<IReadOnlyList<SupportRequestResponse>>> ListForPlatform(
        [FromHeader(Name = "X-Platform-Admin-Key")] string? key)
    {
        if (!PlatformAdminAuthorization.IsAuthorized(User, key, configuration)) return Forbid();
        return await SupportQuery().OrderBy(item => item.Status == "Open" ? 0 : 1)
            .ThenByDescending(item => item.CreatedAtUtc).ToArrayAsync();
    }

    [HttpPut("api/platform-admin/support/{id:guid}")]
    public async Task<IActionResult> UpdateForPlatform(
        Guid id,
        UpdateSupportRequest request,
        [FromHeader(Name = "X-Platform-Admin-Key")] string? key)
    {
        if (!PlatformAdminAuthorization.IsAuthorized(User, key, configuration)) return Forbid();
        if (request.Status is not ("Open" or "InProgress" or "Resolved"))
            return BadRequest(new { message = "Statusi i kërkesës nuk njihet." });
        if (request.Response?.Length > 2000)
            return BadRequest(new { message = "Përgjigjja nuk mund të kalojë 2000 karaktere." });
        var item = await database.SupportRequests.SingleOrDefaultAsync(candidate => candidate.Id == id);
        if (item is null) return NotFound();
        item.Status = request.Status;
        item.Response = string.IsNullOrWhiteSpace(request.Response) ? null : request.Response.Trim();
        item.UpdatedAtUtc = DateTime.UtcNow;
        await database.SaveChangesAsync();
        return NoContent();
    }

    private IQueryable<SupportRequestResponse> SupportQuery() =>
        from request in database.SupportRequests.AsNoTracking()
        join organization in database.Organizations.AsNoTracking() on request.OrganizationId equals organization.Id
        join user in database.Users.AsNoTracking() on request.SubmittedByUserId equals user.Id
        select new SupportRequestResponse(
            request.Id,
            request.OrganizationId,
            organization.Name,
            user.Email,
            request.Subject,
            request.Description,
            request.Status,
            request.Response,
            request.CreatedAtUtc,
            request.UpdatedAtUtc);
}
