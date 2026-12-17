namespace BarberOS.Api.Models;

public static class Roles
{
    public const string Owner = "Owner";
    public const string Manager = "Manager";
    public const string Barber = "Barber";
}

public static class AppointmentStatuses
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
    public const string NoShow = "NoShow";
}

public sealed class Organization
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public required string Name { get; set; }
    public string CompanyName { get; set; } = "AmBerTech";
    public required string Country { get; set; }
    public required string Currency { get; set; }
    public required string TimeZoneId { get; set; }
    public string? Address { get; set; }
    public string? LogoUrl { get; set; }
    public int AppointmentBufferMinutes { get; set; }
    public decimal VatRatePercent { get; set; } = 18m;
    public bool IsActive { get; set; } = true;
    public DateTime? AccessUntilUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class BusinessHour
{
    public Guid OrganizationId { get; set; }
    public int DayOfWeek { get; set; }
    public bool IsClosed { get; set; }
    public TimeOnly OpensAt { get; set; }
    public TimeOnly ClosesAt { get; set; }
}

public sealed class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public required string Email { get; set; }
    public required string DisplayName { get; set; }
    public required string PasswordHash { get; set; }
    public required string Role { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Service
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public required string Name { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class BarberServicePrice
{
    public Guid OrganizationId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid BarberId { get; set; }
    public decimal Price { get; set; }
}

public sealed class ServicePackage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ServicePackageItem
{
    public Guid OrganizationId { get; set; }
    public Guid PackageId { get; set; }
    public Guid ServiceId { get; set; }
}

public sealed class Promotion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid ServiceId { get; set; }
    public required string Name { get; set; }
    public required string DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Barber
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public required string Name { get; set; }
    public string? Email { get; set; }
    public string? Specialties { get; set; }
    public decimal CommissionRatePercent { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class BarberWorkingHour
{
    public Guid OrganizationId { get; set; }
    public Guid BarberId { get; set; }
    public int DayOfWeek { get; set; }
    public bool IsClosed { get; set; }
    public TimeOnly OpensAt { get; set; }
    public TimeOnly ClosesAt { get; set; }
}

public sealed class BarberTimeOff
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid BarberId { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public string? Reason { get; set; }
}

public sealed class Customer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public required string Name { get; set; }
    public required string Phone { get; set; }
    public string? Email { get; set; }
    public bool MarketingConsent { get; set; }
    public string? Notes { get; set; }
    public Guid? FavoriteBarberId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Appointment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid BarberId { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public required string Status { get; set; } = AppointmentStatuses.Confirmed;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AppointmentWaitlistEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid? BarberId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Sale
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? BarberId { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? PackageId { get; set; }
    public Guid? PromotionId { get; set; }
    public decimal DiscountAmount { get; set; }
    public Guid? CashRegisterSessionId { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal Amount { get; set; }
    public decimal VatRatePercent { get; set; }
    public decimal VatAmount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal CommissionRatePercent { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal TipAmount { get; set; }
    public Guid? TipBarberId { get; set; }
    public decimal CashAmount { get; set; }
    public decimal CardAmount { get; set; }
    public required string PaymentMethod { get; set; }
    public string? ReceiptReference { get; set; }
    public bool IsRefunded { get; set; }
    public DateTime? RefundedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SaleRefund
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid SaleId { get; set; }
    public Guid ProcessedByUserId { get; set; }
    public Guid CashRegisterSessionId { get; set; }
    public decimal Amount { get; set; }
    public required string Reason { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CashRegisterSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid OpenedByUserId { get; set; }
    public DateTime OpenedAtUtc { get; set; } = DateTime.UtcNow;
    public decimal OpeningCash { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public decimal? ClosingCash { get; set; }
    public decimal? ExpectedCash { get; set; }
    public decimal? Difference { get; set; }
}

public sealed class Expense
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid? CashRegisterSessionId { get; set; }
    public decimal Amount { get; set; }
    public required string PaymentMethod { get; set; }
    public required string Category { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public required string Name { get; set; }
    public string? Sku { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; } = 5;
    public bool IsActive { get; set; } = true;
}

public sealed class StockMovement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? SaleId { get; set; }
    public int QuantityDelta { get; set; }
    public required string Reason { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Supplier
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public required string Name { get; set; }
    public string? ContactName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ProductPurchase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid SupplierId { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public DateTime PurchasedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AdminAuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid ActorUserId { get; set; }
    public required string Action { get; set; }
    public required string EntityType { get; set; }
    public required string EntityId { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SupportRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid SubmittedByUserId { get; set; }
    public required string Subject { get; set; }
    public required string Description { get; set; }
    public required string Status { get; set; } = "Open";
    public string? Response { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class StaffPayment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid BarberId { get; set; }
    public Guid? CashRegisterSessionId { get; set; }
    public Guid PaidByUserId { get; set; }
    public decimal Amount { get; set; }
    public required string PaymentMethod { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

