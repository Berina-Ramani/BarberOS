using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace BarberOS.Api.Controllers;

public abstract class TenantControllerBase : ControllerBase
{
    protected Guid OrganizationId => Guid.Parse(User.FindFirstValue("tenant_id")!);
}
