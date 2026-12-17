namespace BarberOS.Api.Models;

public sealed record RegisterRequest(
    string OrganizationName,
    string Name,
    string Email,
    string Password,
    string Country,
    string Currency);

public sealed record LoginRequest(string Email, string Password);
public sealed record UserResponse(Guid Id, string Name, string Email, string Role, string OrganizationName, string Currency, Guid OrganizationId, bool IsPlatformAdmin);
public sealed record PlatformOrganizationResponse(
    Guid Id,
    string Name,
    string OwnerEmail,
    string Country,
    string Currency,
    bool IsActive,
    DateTime? AccessUntilUtc,
    DateTime CreatedAtUtc,
    int BarberCount,
    int UserCount);
public sealed record PlatformOrganizationRequest(bool IsActive, DateTimeOffset? AccessUntilUtc);
public sealed record PasswordResetRequest(string NewPassword);

public sealed record CreateSupportRequest(string Subject, string Description);

public sealed record UpdateSupportRequest(string Status, string? Response);

public sealed record SupportRequestResponse(
    Guid Id,
    Guid OrganizationId,
    string OrganizationName,
    string SubmittedByEmail,
    string Subject,
    string Description,
    string Status,
    string? Response,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record StaffPaymentRequest(Guid BarberId, decimal Amount, string PaymentMethod, string? Notes);

public sealed record StaffPaymentResponse(
    Guid Id,
    Guid BarberId,
    string BarberName,
    decimal Amount,
    string PaymentMethod,
    string? Notes,
    DateTime CreatedAtUtc);

public sealed record ServiceRequest(string Name, int DurationMinutes, decimal Price);
public sealed record BarberServicePriceRequest(Guid BarberId, decimal Price);
public sealed record BarberServicePriceResponse(Guid BarberId, string BarberName, decimal Price);
public sealed record ServiceResponse(
    Guid Id,
    string Name,
    int DurationMinutes,
    decimal Price,
    bool IsActive,
    IReadOnlyList<BarberServicePriceResponse> BarberPrices);
public sealed record ServicePackageRequest(string Name, decimal Price, IReadOnlyList<Guid> ServiceIds);
public sealed record ServicePackageResponse(
    Guid Id,
    string Name,
    decimal Price,
    bool IsActive,
    IReadOnlyList<string> ServiceNames);
public sealed record PromotionRequest(
    Guid ServiceId,
    string Name,
    string DiscountType,
    decimal DiscountValue,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc);
public sealed record PromotionResponse(
    Guid Id,
    Guid ServiceId,
    string ServiceName,
    string Name,
    string DiscountType,
    decimal DiscountValue,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    bool IsActive);
public sealed record BarberRequest(string Name, string? Email, string? Specialties = null, decimal CommissionRatePercent = 0m);
public sealed record BarberWorkingHourRequest(int DayOfWeek, bool IsClosed, string OpensAt, string ClosesAt);
public sealed record BarberWorkingHourResponse(int DayOfWeek, bool IsClosed, string OpensAt, string ClosesAt);
public sealed record BarberTimeOffRequest(DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, string? Reason);
public sealed record BarberTimeOffResponse(Guid Id, DateTime StartsAtUtc, DateTime EndsAtUtc, string? Reason);
public sealed record BookingSettingsRequest(int BufferMinutes);
public sealed record BookingSettingsResponse(int BufferMinutes);
public sealed record StaffAccountRequest(string Name, string Email, string Password, string Role);
public sealed record StaffAccountResponse(Guid Id, string Name, string Email, string Role, bool IsActive);
public sealed record CustomerRequest(string Name, string Phone, string? Email, bool MarketingConsent);
public sealed record CustomerProfileRequest(string? Notes, Guid? FavoriteBarberId);
public sealed record AppointmentRequest(Guid CustomerId, Guid ServiceId, Guid BarberId, DateTimeOffset StartsAtUtc);
public sealed record WalkInAppointmentRequest(string CustomerName, string CustomerPhone, Guid ServiceId, Guid BarberId, DateTimeOffset StartsAtUtc);
public sealed record AppointmentStatusRequest(string Status);
public sealed record WaitlistEntryRequest(Guid CustomerId, Guid ServiceId, Guid? BarberId);
public sealed record WaitlistEntryResponse(
    Guid Id,
    Guid CustomerId,
    Guid ServiceId,
    Guid? BarberId,
    string CustomerName,
    string CustomerPhone,
    string ServiceName,
    string? BarberName,
    DateTime CreatedAtUtc);
public sealed record SaleRequest(
    Guid? CustomerId,
    Guid? BarberId,
    decimal Amount,
    string PaymentMethod,
    string? ReceiptReference,
    Guid? ServiceId = null,
    Guid? ProductId = null,
    int Quantity = 1,
    decimal? CashAmount = null,
    decimal? CardAmount = null,
    Guid? PackageId = null,
    Guid? PromotionId = null,
    decimal TipAmount = 0m,
    Guid? TipBarberId = null);
public sealed record SaleRefundRequest(string Reason);
public sealed record SaleRefundResponse(Guid Id, Guid SaleId, decimal Amount, string Reason, DateTime CreatedAtUtc);
public sealed record ExpenseRequest(decimal Amount, string PaymentMethod, string Category, string? Notes);
public sealed record ExpenseResponse(Guid Id, decimal Amount, string PaymentMethod, string Category, string? Notes, DateTime CreatedAtUtc);
public sealed record CashRegisterOpenRequest(decimal OpeningCash);
public sealed record CashRegisterCloseRequest(decimal ClosingCash);
public sealed record CashRegisterResponse(
    Guid? Id,
    bool IsOpen,
    DateTime? OpenedAtUtc,
    decimal? OpeningCash,
    decimal CashSales,
    decimal CashExpenses,
    decimal? ExpectedCash,
    DateTime? ClosedAtUtc,
    decimal? ClosingCash,
    decimal? Difference);
public sealed record ProductRequest(string Name, string? Sku, decimal Price, int StockQuantity, int LowStockThreshold);
public sealed record ProductResponse(Guid Id, string Name, string? Sku, decimal Price, int StockQuantity, int LowStockThreshold, bool IsActive);
public sealed record StockAdjustmentRequest(int Quantity, string Reason);
public sealed record StockMovementResponse(Guid Id, string ProductName, int QuantityDelta, string Reason, DateTime CreatedAtUtc);
public sealed record SupplierRequest(string Name, string? ContactName, string? Phone, string? Email);
public sealed record SupplierResponse(Guid Id, string Name, string? ContactName, string? Phone, string? Email, bool IsActive);
public sealed record ProductPurchaseRequest(Guid SupplierId, Guid ProductId, int Quantity, decimal UnitCost);
public sealed record ProductPurchaseResponse(Guid Id, string SupplierName, string ProductName, int Quantity, decimal UnitCost, DateTime PurchasedAtUtc);
public sealed record UserProfileRequest(string Name, string Email);
public sealed record OrganizationProfileRequest(string Name, string? Address, string? LogoUrl, decimal? VatRatePercent = null, string? CompanyName = null);
public sealed record OrganizationResponse(string Name, string? Address, string? LogoUrl, string Currency, string Country, decimal VatRatePercent, string CompanyName);
public sealed record OrganizationBranchRequest(string Name, string? Address, string Country, string Currency);
public sealed record OrganizationBranchResponse(Guid Id, string Name, string? Address, string Country, string Currency);
public sealed record SwitchOrganizationBranchRequest(Guid OrganizationId);
public sealed record BusinessHourRequest(int DayOfWeek, bool IsClosed, string OpensAt, string ClosesAt);
public sealed record BusinessHourResponse(int DayOfWeek, bool IsClosed, string OpensAt, string ClosesAt);
public sealed record PublicServiceResponse(
    Guid Id,
    string Name,
    int DurationMinutes,
    decimal Price,
    IReadOnlyList<BarberServicePriceResponse> BarberPrices,
    string? PromotionName,
    string? PromotionDiscountType,
    decimal? PromotionDiscount);
public sealed record PublicBarberResponse(Guid Id, string Name, string? Specialties);
public sealed record PublicBookingCatalogResponse(
    string OrganizationName,
    string Currency,
    IReadOnlyList<BusinessHourResponse> BusinessHours,
    IReadOnlyList<PublicServiceResponse> Services,
    IReadOnlyList<PublicBarberResponse> Barbers);
public sealed record PublicBookingRequest(
    Guid ServiceId,
    Guid BarberId,
    DateTimeOffset StartsAtUtc,
    string CustomerName,
    string CustomerPhone);
public sealed record PublicBookingSlotResponse(DateTime StartsAtUtc, string LocalTime);
public sealed record DashboardResponse(
    decimal TodayRevenue,
    int TodayAppointments,
    int ActiveServices,
    int ActiveBarbers,
    IReadOnlyList<DailyRevenue> WeeklyRevenue,
    IReadOnlyList<AppointmentResponse> UpcomingAppointments);
public sealed record DailyRevenue(string Date, decimal Amount);
public sealed record PaymentMethodRevenue(string PaymentMethod, decimal Amount);
public sealed record RevenueReportResponse(
    string From,
    string To,
    decimal Total,
    IReadOnlyList<DailyRevenue> DailyRevenue,
    IReadOnlyList<PaymentMethodRevenue> PaymentMethods,
    decimal PreviousPeriodTotal,
    IReadOnlyList<ServiceRevenue> ServiceRevenue,
    IReadOnlyList<BarberPerformance> BarberPerformance,
    IReadOnlyList<TopProductRevenue> TopProducts,
    decimal RecordedExpenses,
    decimal Refunds,
    decimal InventoryPurchases,
    decimal EstimatedProfit);
public sealed record AdminAuditLogResponse(
    Guid Id,
    Guid ActorUserId,
    string Action,
    string EntityType,
    string EntityId,
    DateTime OccurredAtUtc);
public sealed record ServiceRevenue(string ServiceName, decimal Amount, int SalesCount);
public sealed record BarberPerformance(string BarberName, decimal Revenue, int CompletedAppointments, decimal CommissionAmount, decimal TipAmount);
public sealed record TopProductRevenue(string ProductName, int QuantitySold, decimal Revenue);
public sealed record AppointmentResponse(
    Guid Id,
    Guid CustomerId,
    Guid ServiceId,
    Guid BarberId,
    string CustomerName,
    string CustomerPhone,
    string ServiceName,
    string BarberName,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    string Status);
