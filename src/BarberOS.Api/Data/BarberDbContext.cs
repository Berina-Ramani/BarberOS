using BarberOS.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Data;

public sealed class BarberDbContext(DbContextOptions<BarberDbContext> options) : DbContext(options)
{
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<BusinessHour> BusinessHours => Set<BusinessHour>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<BarberServicePrice> BarberServicePrices => Set<BarberServicePrice>();
    public DbSet<ServicePackage> ServicePackages => Set<ServicePackage>();
    public DbSet<ServicePackageItem> ServicePackageItems => Set<ServicePackageItem>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<Barber> Barbers => Set<Barber>();
    public DbSet<BarberWorkingHour> BarberWorkingHours => Set<BarberWorkingHour>();
    public DbSet<BarberTimeOff> BarberTimeOffs => Set<BarberTimeOff>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentWaitlistEntry> AppointmentWaitlistEntries => Set<AppointmentWaitlistEntry>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleRefund> SaleRefunds => Set<SaleRefund>();
    public DbSet<CashRegisterSession> CashRegisterSessions => Set<CashRegisterSession>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<ProductPurchase> ProductPurchases => Set<ProductPurchase>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();
    public DbSet<SupportRequest> SupportRequests => Set<SupportRequest>();
    public DbSet<StaffPayment> StaffPayments => Set<StaffPayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Organization>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<Organization>().Property(x => x.CompanyName).HasMaxLength(120).HasDefaultValue("AmBerTech").IsRequired();
        modelBuilder.Entity<Organization>().Property(x => x.Currency).HasMaxLength(3).IsRequired();
        modelBuilder.Entity<Organization>().Property(x => x.Address).HasMaxLength(240);
        modelBuilder.Entity<Organization>().Property(x => x.LogoUrl).HasMaxLength(1000);
        modelBuilder.Entity<Organization>().Property(x => x.VatRatePercent).HasPrecision(5, 2).HasDefaultValue(18m);
        modelBuilder.Entity<Organization>().Property(x => x.IsActive).HasDefaultValue(true);
        modelBuilder.Entity<Organization>().HasIndex(x => new { x.IsActive, x.AccessUntilUtc });
        modelBuilder.Entity<Organization>().Property(x => x.AppointmentBufferMinutes).HasDefaultValue(0);
        modelBuilder.Entity<Organization>().HasIndex(x => x.CompanyId);
        modelBuilder.Entity<Organization>()
            .HasOne<Organization>().WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BusinessHour>().HasKey(x => new { x.OrganizationId, x.DayOfWeek });
        modelBuilder.Entity<BusinessHour>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<AppUser>().Property(x => x.Email).HasMaxLength(254).IsRequired();
        modelBuilder.Entity<AppUser>().Property(x => x.PasswordHash).IsRequired();
        modelBuilder.Entity<Service>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        modelBuilder.Entity<Service>().Property(x => x.Price).HasPrecision(12, 2);
        modelBuilder.Entity<Service>().HasAlternateKey(x => new { x.OrganizationId, x.Id });
        modelBuilder.Entity<BarberServicePrice>().HasKey(x => new { x.OrganizationId, x.ServiceId, x.BarberId });
        modelBuilder.Entity<BarberServicePrice>().Property(x => x.Price).HasPrecision(12, 2);
        modelBuilder.Entity<BarberServicePrice>()
            .HasOne<Service>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ServiceId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<BarberServicePrice>()
            .HasOne<Barber>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BarberId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ServicePackage>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<ServicePackage>().Property(x => x.Price).HasPrecision(12, 2);
        modelBuilder.Entity<ServicePackage>().HasAlternateKey(x => new { x.OrganizationId, x.Id });
        modelBuilder.Entity<ServicePackage>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ServicePackageItem>().HasKey(x => new { x.OrganizationId, x.PackageId, x.ServiceId });
        modelBuilder.Entity<ServicePackageItem>()
            .HasOne<ServicePackage>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.PackageId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ServicePackageItem>()
            .HasOne<Service>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ServiceId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Promotion>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<Promotion>().Property(x => x.DiscountType).HasMaxLength(16).IsRequired();
        modelBuilder.Entity<Promotion>().Property(x => x.DiscountValue).HasPrecision(12, 2);
        modelBuilder.Entity<Promotion>().HasIndex(x => new { x.OrganizationId, x.ServiceId, x.StartsAtUtc, x.EndsAtUtc });
        modelBuilder.Entity<Promotion>()
            .HasOne<Service>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ServiceId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Barber>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<Barber>().Property(x => x.Email).HasMaxLength(254);
        modelBuilder.Entity<Barber>().Property(x => x.Specialties).HasMaxLength(500);
        modelBuilder.Entity<Barber>().Property(x => x.CommissionRatePercent).HasPrecision(5, 2).HasDefaultValue(0m);
        modelBuilder.Entity<Barber>().HasAlternateKey(x => new { x.OrganizationId, x.Id });
        modelBuilder.Entity<BarberWorkingHour>().HasKey(x => new { x.OrganizationId, x.BarberId, x.DayOfWeek });
        modelBuilder.Entity<BarberWorkingHour>()
            .HasOne<Barber>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BarberId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<BarberTimeOff>().HasIndex(x => new { x.OrganizationId, x.BarberId, x.StartsAtUtc });
        modelBuilder.Entity<BarberTimeOff>()
            .HasOne<Barber>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BarberId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Customer>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<Customer>().Property(x => x.Phone).HasMaxLength(32).IsRequired();
        modelBuilder.Entity<Customer>().Property(x => x.Notes).HasMaxLength(1000);
        modelBuilder.Entity<Customer>().HasIndex(x => new { x.OrganizationId, x.Phone });
        modelBuilder.Entity<Customer>().HasAlternateKey(x => new { x.OrganizationId, x.Id });
        modelBuilder.Entity<Appointment>().HasIndex(x => new { x.OrganizationId, x.BarberId, x.StartsAtUtc });
        modelBuilder.Entity<Sale>().Property(x => x.Amount).HasPrecision(12, 2);
        modelBuilder.Entity<Sale>().Property(x => x.VatRatePercent).HasPrecision(5, 2).HasDefaultValue(0m);
        modelBuilder.Entity<Sale>().Property(x => x.VatAmount).HasPrecision(12, 2).HasDefaultValue(0m);
        modelBuilder.Entity<Sale>().Property(x => x.NetAmount).HasPrecision(12, 2).HasDefaultValue(0m);
        modelBuilder.Entity<Sale>().Property(x => x.CommissionRatePercent).HasPrecision(5, 2).HasDefaultValue(0m);
        modelBuilder.Entity<Sale>().Property(x => x.CommissionAmount).HasPrecision(12, 2).HasDefaultValue(0m);
        modelBuilder.Entity<Sale>().Property(x => x.TipAmount).HasPrecision(12, 2).HasDefaultValue(0m);
        modelBuilder.Entity<Sale>().Property(x => x.CashAmount).HasPrecision(12, 2);
        modelBuilder.Entity<Sale>().Property(x => x.CardAmount).HasPrecision(12, 2);
        modelBuilder.Entity<Sale>().Property(x => x.DiscountAmount).HasPrecision(12, 2);
        modelBuilder.Entity<Sale>().HasIndex(x => new { x.OrganizationId, x.CashRegisterSessionId });
        modelBuilder.Entity<Sale>().HasAlternateKey(x => new { x.OrganizationId, x.Id });
        modelBuilder.Entity<SaleRefund>().Property(x => x.Amount).HasPrecision(12, 2);
        modelBuilder.Entity<SaleRefund>().Property(x => x.Reason).HasMaxLength(500).IsRequired();
        modelBuilder.Entity<SaleRefund>().HasIndex(x => new { x.OrganizationId, x.SaleId }).IsUnique();
        modelBuilder.Entity<SaleRefund>().HasIndex(x => new { x.OrganizationId, x.CreatedAtUtc });
        modelBuilder.Entity<CashRegisterSession>().Property(x => x.OpeningCash).HasPrecision(12, 2);
        modelBuilder.Entity<CashRegisterSession>().Property(x => x.ClosingCash).HasPrecision(12, 2);
        modelBuilder.Entity<CashRegisterSession>().Property(x => x.ExpectedCash).HasPrecision(12, 2);
        modelBuilder.Entity<CashRegisterSession>().Property(x => x.Difference).HasPrecision(12, 2);
        modelBuilder.Entity<CashRegisterSession>().HasAlternateKey(x => new { x.OrganizationId, x.Id });
        modelBuilder.Entity<CashRegisterSession>()
            .HasIndex(x => x.OrganizationId)
            .IsUnique()
            .HasFilter("\"ClosedAtUtc\" IS NULL");
        modelBuilder.Entity<Expense>().Property(x => x.Amount).HasPrecision(12, 2);
        modelBuilder.Entity<Expense>().Property(x => x.PaymentMethod).HasMaxLength(16).IsRequired();
        modelBuilder.Entity<Expense>().Property(x => x.Category).HasMaxLength(80).IsRequired();
        modelBuilder.Entity<Expense>().Property(x => x.Notes).HasMaxLength(500);
        modelBuilder.Entity<Expense>().HasIndex(x => new { x.OrganizationId, x.CreatedAtUtc });
        modelBuilder.Entity<Product>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<Product>().Property(x => x.Sku).HasMaxLength(80);
        modelBuilder.Entity<Product>().Property(x => x.Price).HasPrecision(12, 2);
        modelBuilder.Entity<Product>().HasAlternateKey(x => new { x.OrganizationId, x.Id });
        modelBuilder.Entity<Product>().HasIndex(x => new { x.OrganizationId, x.Sku }).IsUnique();

        modelBuilder.Entity<AppUser>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Service>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Barber>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Customer>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Customer>()
            .HasOne<Barber>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.FavoriteBarberId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Appointment>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Appointment>()
            .HasOne<Customer>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.CustomerId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Appointment>()
            .HasOne<Service>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ServiceId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Appointment>()
            .HasOne<Barber>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BarberId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Sale>()
            .HasOne<Barber>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.TipBarberId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AppointmentWaitlistEntry>()
            .HasIndex(x => new { x.OrganizationId, x.CreatedAtUtc });
        modelBuilder.Entity<AppointmentWaitlistEntry>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AppointmentWaitlistEntry>()
            .HasOne<Customer>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.CustomerId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AppointmentWaitlistEntry>()
            .HasOne<Service>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ServiceId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AppointmentWaitlistEntry>()
            .HasOne<Barber>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BarberId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Sale>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Sale>()
            .HasOne<Customer>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.CustomerId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Sale>()
            .HasOne<Barber>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BarberId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Sale>()
            .HasOne<Service>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ServiceId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Sale>()
            .HasOne<Product>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ProductId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Sale>()
            .HasOne<ServicePackage>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.PackageId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Sale>()
            .HasOne<Promotion>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.PromotionId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Sale>()
            .HasOne<CashRegisterSession>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.CashRegisterSessionId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SaleRefund>()
            .HasOne<Sale>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.SaleId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SaleRefund>()
            .HasOne<CashRegisterSession>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.CashRegisterSessionId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CashRegisterSession>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Expense>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Expense>()
            .HasOne<CashRegisterSession>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.CashRegisterSessionId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Product>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<StockMovement>()
            .HasOne<Product>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ProductId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Supplier>().Property(x => x.Name).HasMaxLength(160).IsRequired();
        modelBuilder.Entity<Supplier>().Property(x => x.ContactName).HasMaxLength(120);
        modelBuilder.Entity<Supplier>().Property(x => x.Phone).HasMaxLength(32);
        modelBuilder.Entity<Supplier>().Property(x => x.Email).HasMaxLength(254);
        modelBuilder.Entity<Supplier>().HasAlternateKey(x => new { x.OrganizationId, x.Id });
        modelBuilder.Entity<Supplier>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ProductPurchase>().Property(x => x.UnitCost).HasPrecision(12, 2);
        modelBuilder.Entity<ProductPurchase>().HasIndex(x => new { x.OrganizationId, x.PurchasedAtUtc });
        modelBuilder.Entity<ProductPurchase>()
            .HasOne<Supplier>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.SupplierId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ProductPurchase>()
            .HasOne<Product>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ProductId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AdminAuditLog>().Property(x => x.Action).HasMaxLength(16).IsRequired();
        modelBuilder.Entity<AdminAuditLog>().Property(x => x.EntityType).HasMaxLength(80).IsRequired();
        modelBuilder.Entity<AdminAuditLog>().Property(x => x.EntityId).HasMaxLength(160).IsRequired();
        modelBuilder.Entity<AdminAuditLog>().HasIndex(x => new { x.OrganizationId, x.OccurredAtUtc });
        modelBuilder.Entity<SupportRequest>().Property(x => x.Subject).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<SupportRequest>().Property(x => x.Description).HasMaxLength(2000).IsRequired();
        modelBuilder.Entity<SupportRequest>().Property(x => x.Status).HasMaxLength(24).IsRequired();
        modelBuilder.Entity<SupportRequest>().Property(x => x.Response).HasMaxLength(2000);
        modelBuilder.Entity<SupportRequest>().HasIndex(x => new { x.OrganizationId, x.CreatedAtUtc });
        modelBuilder.Entity<StaffPayment>().Property(x => x.Amount).HasPrecision(12, 2);
        modelBuilder.Entity<StaffPayment>().Property(x => x.PaymentMethod).HasMaxLength(16).IsRequired();
        modelBuilder.Entity<StaffPayment>().Property(x => x.Notes).HasMaxLength(500);
        modelBuilder.Entity<StaffPayment>().HasIndex(x => new { x.OrganizationId, x.CreatedAtUtc });
        modelBuilder.Entity<StaffPayment>()
            .HasOne<Barber>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BarberId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        foreach (var entity in modelBuilder.Model.GetEntityTypes()
                     .Where(entity => entity.ClrType.GetProperty(nameof(AppUser.OrganizationId)) is not null))
        {
            modelBuilder.Entity(entity.ClrType)
                .HasIndex(nameof(AppUser.OrganizationId));
        }
    }
}
