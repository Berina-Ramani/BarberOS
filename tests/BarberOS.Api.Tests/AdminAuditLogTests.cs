using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Tests;

public sealed class AdminAuditLogTests
{
    [Fact]
    public void Created_entity_is_recorded_without_business_data()
    {
        var organizationId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var service = new Service
        {
            OrganizationId = organizationId,
            Name = "Private service name",
            DurationMinutes = 30,
            Price = 25
        };
        using var database = CreateDatabase();
        database.Services.Add(service);

        var audit = AdminAuditSaveChangesInterceptor.CreateAuditLog(
            database.Entry(service), actorId, Guid.NewGuid(), DateTime.UtcNow);

        Assert.NotNull(audit);
        Assert.Equal(organizationId, audit.OrganizationId);
        Assert.Equal(actorId, audit.ActorUserId);
        Assert.Equal("Created", audit.Action);
        Assert.Equal(nameof(Service), audit.EntityType);
        Assert.Equal(service.Id.ToString(), audit.EntityId);
        Assert.DoesNotContain("Private service name", audit.EntityId);
    }

    [Fact]
    public void Deleted_entity_uses_its_original_key()
    {
        var service = new Service
        {
            OrganizationId = Guid.NewGuid(),
            Name = "Service",
            DurationMinutes = 30,
            Price = 25
        };
        using var database = CreateDatabase();
        database.Services.Attach(service);
        database.Services.Remove(service);

        var audit = AdminAuditSaveChangesInterceptor.CreateAuditLog(
            database.Entry(service), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);

        Assert.NotNull(audit);
        Assert.Equal("Deleted", audit.Action);
        Assert.Equal(service.Id.ToString(), audit.EntityId);
    }

    [Fact]
    public void Audit_rows_are_not_audited_again()
    {
        using var database = CreateDatabase();
        var audit = new AdminAuditLog
        {
            OrganizationId = Guid.NewGuid(),
            ActorUserId = Guid.NewGuid(),
            Action = "Created",
            EntityType = nameof(Service),
            EntityId = Guid.NewGuid().ToString()
        };
        database.AdminAuditLogs.Add(audit);

        Assert.Null(AdminAuditSaveChangesInterceptor.CreateAuditLog(
            database.Entry(audit), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow));
    }

    private static BarberDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<BarberDbContext>()
            .UseNpgsql("Host=localhost;Database=barberos_test")
            .Options;
        return new BarberDbContext(options);
    }
}
