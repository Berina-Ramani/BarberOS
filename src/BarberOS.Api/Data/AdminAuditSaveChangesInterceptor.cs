using System.Security.Claims;
using BarberOS.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BarberOS.Api.Data;

public sealed class AdminAuditSaveChangesInterceptor(IHttpContextAccessor httpContextAccessor)
    : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        AddAuditEntries(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        AddAuditEntries(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public static AdminAuditLog? CreateAuditLog(
        EntityEntry entry,
        Guid actorUserId,
        Guid organizationId,
        DateTime occurredAtUtc)
    {
        if (entry.Entity is AdminAuditLog ||
            entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            return null;

        var keyProperties = entry.Metadata.FindPrimaryKey()?.Properties;
        if (keyProperties is null || keyProperties.Count == 0)
            return null;

        var keyValues = keyProperties.Select(property =>
        {
            var propertyEntry = entry.Property(property.Name);
            return entry.State == EntityState.Deleted ? propertyEntry.OriginalValue : propertyEntry.CurrentValue;
        });
        var entityId = string.Join(':', keyValues.Select(value =>
            Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty));
        if (entityId.Length == 0 || entityId.Length > 160)
            return null;

        var entityOrganization = entry.Metadata.FindProperty(nameof(AdminAuditLog.OrganizationId));
        if (entityOrganization is not null)
        {
            var propertyEntry = entry.Property(entityOrganization.Name);
            var value = entry.State == EntityState.Deleted ? propertyEntry.OriginalValue : propertyEntry.CurrentValue;
            if (value is Guid entityOrganizationId && entityOrganizationId != Guid.Empty)
                organizationId = entityOrganizationId;
        }

        return new AdminAuditLog
        {
            OrganizationId = organizationId,
            ActorUserId = actorUserId,
            Action = entry.State switch
            {
                EntityState.Added => "Created",
                EntityState.Modified => "Updated",
                EntityState.Deleted => "Deleted",
                _ => throw new InvalidOperationException("Unsupported audit state.")
            },
            EntityType = entry.Metadata.ClrType.Name,
            EntityId = entityId,
            OccurredAtUtc = occurredAtUtc
        };
    }

    private void AddAuditEntries(DbContext? context)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (context is null || httpContext is null ||
            (!httpContext.User.IsInRole(Roles.Owner) && !httpContext.User.IsInRole(Roles.Manager)) ||
            !Guid.TryParse(httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorUserId) ||
            !Guid.TryParse(httpContext.User.FindFirstValue("tenant_id"), out var organizationId))
            return;

        var auditEntries = context.ChangeTracker.Entries()
            .Select(entry => CreateAuditLog(entry, actorUserId, organizationId, DateTime.UtcNow))
            .OfType<AdminAuditLog>()
            .ToArray();
        context.Set<AdminAuditLog>().AddRange(auditEntries);
    }
}
