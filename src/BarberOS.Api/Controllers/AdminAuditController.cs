using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
[Route("api/admin-audit")]
public sealed class AdminAuditController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() =>
        Ok(await database.AdminAuditLogs.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderByDescending(item => item.OccurredAtUtc)
            .Take(100)
            .Select(item => new AdminAuditLogResponse(
                item.Id,
                item.ActorUserId,
                item.Action,
                item.EntityType,
                item.EntityId,
                item.OccurredAtUtc))
            .ToListAsync());
}
