using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BarberOS.Api.Data;

public sealed class BarberDbContextFactory : IDesignTimeDbContextFactory<BarberDbContext>
{
    public BarberDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__BarberOS")
            ?? "Host=localhost;Port=5432;Database=barberos;Username=barberos;Password=barberos-local-dev";
        var options = new DbContextOptionsBuilder<BarberDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new BarberDbContext(options);
    }
}
