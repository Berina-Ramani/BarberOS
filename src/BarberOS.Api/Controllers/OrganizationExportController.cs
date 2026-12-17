using System.IO.Compression;
using System.Globalization;
using System.Text;
using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Owner)]
[Route("api/organization/export")]
public sealed class OrganizationExportController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Download()
    {
        var users = await database.Users.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.Email)
            .ToListAsync();
        var organization = await database.Organizations.AsNoTracking()
            .SingleAsync(item => item.Id == OrganizationId);
        var services = await database.Services.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.Name)
            .ToListAsync();
        var barberServicePrices = await database.BarberServicePrices.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.ServiceId).ThenBy(item => item.BarberId)
            .ToListAsync();
        var servicePackages = await database.ServicePackages.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.Name)
            .ToListAsync();
        var servicePackageItems = await database.ServicePackageItems.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.PackageId).ThenBy(item => item.ServiceId)
            .ToListAsync();
        var promotions = await database.Promotions.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.StartsAtUtc)
            .ToListAsync();
        var barbers = await database.Barbers.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.Name)
            .ToListAsync();
        var businessHours = await database.BusinessHours.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.DayOfWeek)
            .ToListAsync();
        var customers = await database.Customers.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.Name)
            .ToListAsync();
        var appointments = await database.Appointments.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.StartsAtUtc)
            .ToListAsync();
        var sales = await database.Sales.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.CreatedAtUtc)
            .ToListAsync();
        var expenses = await database.Expenses.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.CreatedAtUtc)
            .ToListAsync();
        var refunds = await database.SaleRefunds.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.CreatedAtUtc)
            .ToListAsync();
        var products = await database.Products.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.Name)
            .ToListAsync();
        var barberHours = await database.BarberWorkingHours.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.BarberId).ThenBy(item => item.DayOfWeek)
            .ToListAsync();
        var timeOffs = await database.BarberTimeOffs.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.StartsAtUtc)
            .ToListAsync();
        var suppliers = await database.Suppliers.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.Name)
            .ToListAsync();
        var purchases = await database.ProductPurchases.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.PurchasedAtUtc)
            .ToListAsync();
        var waitlistEntries = await database.AppointmentWaitlistEntries.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.CreatedAtUtc)
            .ToListAsync();
        var auditLogs = await database.AdminAuditLogs.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.OccurredAtUtc)
            .ToListAsync();
        var staffPayments = await database.StaffPayments.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.CreatedAtUtc)
            .ToListAsync();

        using var archiveStream = new MemoryStream();
        using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddCsv(archive, "organization.csv", ["Id", "CompanyId", "Name", "CompanyName", "Country", "Currency", "TimeZoneId", "Address", "LogoUrl", "AppointmentBufferMinutes", "VatRatePercent"],
                [new[] { organization.Id.ToString(), organization.CompanyId.ToString(), organization.Name, organization.CompanyName, organization.Country, organization.Currency, organization.TimeZoneId, organization.Address ?? "", organization.LogoUrl ?? "", organization.AppointmentBufferMinutes.ToString(CultureInfo.InvariantCulture), organization.VatRatePercent.ToString("0.00", CultureInfo.InvariantCulture) }]);
            AddCsv(archive, "users.csv", ["Id", "Name", "Email", "Role", "Active"], users.Select(item =>
                new[] { item.Id.ToString(), item.DisplayName, item.Email, item.Role, item.IsActive.ToString() }));
            AddCsv(archive, "services.csv", ["Id", "Name", "DurationMinutes", "Price"], services.Select(item =>
                new[] { item.Id.ToString(), item.Name, item.DurationMinutes.ToString(CultureInfo.InvariantCulture), item.Price.ToString("0.00", CultureInfo.InvariantCulture) }));
            AddCsv(archive, "barber-service-prices.csv", ["ServiceId", "BarberId", "Price"], barberServicePrices.Select(item =>
                new[] { item.ServiceId.ToString(), item.BarberId.ToString(), item.Price.ToString("0.00", CultureInfo.InvariantCulture) }));
            AddCsv(archive, "service-packages.csv", ["Id", "Name", "Price", "Active"], servicePackages.Select(item =>
                new[] { item.Id.ToString(), item.Name, item.Price.ToString("0.00", CultureInfo.InvariantCulture), item.IsActive.ToString() }));
            AddCsv(archive, "service-package-items.csv", ["PackageId", "ServiceId"], servicePackageItems.Select(item =>
                new[] { item.PackageId.ToString(), item.ServiceId.ToString() }));
            AddCsv(archive, "promotions.csv", ["Id", "ServiceId", "Name", "DiscountType", "DiscountValue", "StartsAtUtc", "EndsAtUtc", "Active"], promotions.Select(item =>
                new[] { item.Id.ToString(), item.ServiceId.ToString(), item.Name, item.DiscountType, item.DiscountValue.ToString("0.00", CultureInfo.InvariantCulture), item.StartsAtUtc.ToString("O", CultureInfo.InvariantCulture), item.EndsAtUtc.ToString("O", CultureInfo.InvariantCulture), item.IsActive.ToString() }));
            AddCsv(archive, "barbers.csv", ["Id", "Name", "Email", "Specialties", "CommissionRatePercent", "Active"], barbers.Select(item =>
                new[] { item.Id.ToString(), item.Name, item.Email ?? "", item.Specialties ?? "", item.CommissionRatePercent.ToString("0.00", CultureInfo.InvariantCulture), item.IsActive.ToString() }));
            AddCsv(archive, "business-hours.csv", ["DayOfWeek", "IsClosed", "OpensAt", "ClosesAt"], businessHours.Select(item =>
                new[] { item.DayOfWeek.ToString(CultureInfo.InvariantCulture), item.IsClosed.ToString(), item.OpensAt.ToString("HH:mm", CultureInfo.InvariantCulture), item.ClosesAt.ToString("HH:mm", CultureInfo.InvariantCulture) }));
            AddCsv(archive, "barber-working-hours.csv", ["BarberId", "DayOfWeek", "IsClosed", "OpensAt", "ClosesAt"], barberHours.Select(item =>
                new[] { item.BarberId.ToString(), item.DayOfWeek.ToString(CultureInfo.InvariantCulture), item.IsClosed.ToString(), item.OpensAt.ToString("HH:mm", CultureInfo.InvariantCulture), item.ClosesAt.ToString("HH:mm", CultureInfo.InvariantCulture) }));
            AddCsv(archive, "barber-time-off.csv", ["BarberId", "StartsAtUtc", "EndsAtUtc", "Reason"], timeOffs.Select(item =>
                new[] { item.BarberId.ToString(), item.StartsAtUtc.ToString("O", CultureInfo.InvariantCulture), item.EndsAtUtc.ToString("O", CultureInfo.InvariantCulture), item.Reason ?? "" }));
            AddCsv(archive, "customers.csv", ["Id", "Name", "Phone", "Email", "MarketingConsent", "Notes", "FavoriteBarberId"], customers.Select(item =>
                new[] { item.Id.ToString(), item.Name, item.Phone, item.Email ?? "", item.MarketingConsent.ToString(), item.Notes ?? "", item.FavoriteBarberId?.ToString() ?? "" }));
            AddCsv(archive, "appointments.csv", ["CustomerId", "ServiceId", "BarberId", "StartsAtUtc", "EndsAtUtc", "Status"], appointments.Select(item =>
                new[] { item.CustomerId.ToString(), item.ServiceId.ToString(), item.BarberId.ToString(), item.StartsAtUtc.ToString("O", CultureInfo.InvariantCulture), item.EndsAtUtc.ToString("O", CultureInfo.InvariantCulture), item.Status }));
            AddCsv(archive, "appointment-waitlist.csv", ["Id", "CustomerId", "ServiceId", "BarberId", "CreatedAtUtc"], waitlistEntries.Select(item =>
                new[] { item.Id.ToString(), item.CustomerId.ToString(), item.ServiceId.ToString(), item.BarberId?.ToString() ?? "", item.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture) }));
            AddCsv(archive, "sales.csv", ["Id", "CreatedAtUtc", "Amount", "DiscountAmount", "VatRatePercent", "VatAmount", "NetAmount", "CommissionRatePercent", "CommissionAmount", "TipAmount", "TipBarberId", "PromotionId", "PaymentMethod", "CashAmount", "CardAmount", "Quantity", "ServiceId", "ProductId", "PackageId", "BarberId", "CashRegisterSessionId", "ReceiptReference", "IsRefunded", "RefundedAtUtc"], sales.Select(item =>
                new[] { item.Id.ToString(), item.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture), item.Amount.ToString("0.00", CultureInfo.InvariantCulture), item.DiscountAmount.ToString("0.00", CultureInfo.InvariantCulture), item.VatRatePercent.ToString("0.00", CultureInfo.InvariantCulture), item.VatAmount.ToString("0.00", CultureInfo.InvariantCulture), item.NetAmount.ToString("0.00", CultureInfo.InvariantCulture), item.CommissionRatePercent.ToString("0.00", CultureInfo.InvariantCulture), item.CommissionAmount.ToString("0.00", CultureInfo.InvariantCulture), item.TipAmount.ToString("0.00", CultureInfo.InvariantCulture), item.TipBarberId?.ToString() ?? "", item.PromotionId?.ToString() ?? "", item.PaymentMethod, item.CashAmount.ToString("0.00", CultureInfo.InvariantCulture), item.CardAmount.ToString("0.00", CultureInfo.InvariantCulture), item.Quantity.ToString(CultureInfo.InvariantCulture), item.ServiceId?.ToString() ?? "", item.ProductId?.ToString() ?? "", item.PackageId?.ToString() ?? "", item.BarberId?.ToString() ?? "", item.CashRegisterSessionId?.ToString() ?? "", item.ReceiptReference ?? "", item.IsRefunded.ToString(), item.RefundedAtUtc?.ToString("O", CultureInfo.InvariantCulture) ?? "" }));
            AddCsv(archive, "staff-payments.csv", ["Id", "BarberId", "CashRegisterSessionId", "PaidByUserId", "Amount", "PaymentMethod", "Notes", "CreatedAtUtc"], staffPayments.Select(item =>
                new[] { item.Id.ToString(), item.BarberId.ToString(), item.CashRegisterSessionId?.ToString() ?? "", item.PaidByUserId.ToString(), item.Amount.ToString("0.00", CultureInfo.InvariantCulture), item.PaymentMethod, item.Notes ?? "", item.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture) }));
        var stockMovements = await database.StockMovements.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.CreatedAtUtc)
            .ToListAsync();
        var cashRegisterSessions = await database.CashRegisterSessions.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderBy(item => item.OpenedAtUtc)
            .ToListAsync();
            AddCsv(archive, "expenses.csv", ["Id", "CreatedAtUtc", "Amount", "PaymentMethod", "Category", "CashRegisterSessionId", "Notes"], expenses.Select(item =>
                new[] { item.Id.ToString(), item.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture), item.Amount.ToString("0.00", CultureInfo.InvariantCulture), item.PaymentMethod, item.Category, item.CashRegisterSessionId?.ToString() ?? "", item.Notes ?? "" }));
            AddCsv(archive, "sale-refunds.csv", ["Id", "SaleId", "ProcessedByUserId", "CashRegisterSessionId", "Amount", "Reason", "CreatedAtUtc"], refunds.Select(item =>
                new[] { item.Id.ToString(), item.SaleId.ToString(), item.ProcessedByUserId.ToString(), item.CashRegisterSessionId.ToString(), item.Amount.ToString("0.00", CultureInfo.InvariantCulture), item.Reason, item.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture) }));
            AddCsv(archive, "products.csv", ["Id", "Name", "Sku", "Price", "StockQuantity", "LowStockThreshold", "Active"], products.Select(item =>
                new[] { item.Id.ToString(), item.Name, item.Sku ?? "", item.Price.ToString("0.00", CultureInfo.InvariantCulture), item.StockQuantity.ToString(CultureInfo.InvariantCulture), item.LowStockThreshold.ToString(CultureInfo.InvariantCulture), item.IsActive.ToString() }));
            AddCsv(archive, "suppliers.csv", ["Id", "Name", "ContactName", "Phone", "Email", "Active"], suppliers.Select(item =>
                new[] { item.Id.ToString(), item.Name, item.ContactName ?? "", item.Phone ?? "", item.Email ?? "", item.IsActive.ToString() }));
            AddCsv(archive, "product-purchases.csv", ["Id", "SupplierId", "ProductId", "Quantity", "UnitCost", "PurchasedAtUtc"], purchases.Select(item =>
                new[] { item.Id.ToString(), item.SupplierId.ToString(), item.ProductId.ToString(), item.Quantity.ToString(CultureInfo.InvariantCulture), item.UnitCost.ToString("0.00", CultureInfo.InvariantCulture), item.PurchasedAtUtc.ToString("O", CultureInfo.InvariantCulture) }));
            AddCsv(archive, "stock-movements.csv", ["Id", "ProductId", "SaleId", "QuantityDelta", "Reason", "CreatedAtUtc"], stockMovements.Select(item =>
                new[] { item.Id.ToString(), item.ProductId.ToString(), item.SaleId?.ToString() ?? "", item.QuantityDelta.ToString(CultureInfo.InvariantCulture), item.Reason, item.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture) }));
            AddCsv(archive, "cash-register-sessions.csv", ["OpenedByUserId", "OpenedAtUtc", "OpeningCash", "ClosedAtUtc", "ClosingCash", "ExpectedCash", "Difference"], cashRegisterSessions.Select(item =>
                new[] { item.OpenedByUserId.ToString(), item.OpenedAtUtc.ToString("O", CultureInfo.InvariantCulture), item.OpeningCash.ToString("0.00", CultureInfo.InvariantCulture), item.ClosedAtUtc?.ToString("O", CultureInfo.InvariantCulture) ?? "", item.ClosingCash?.ToString("0.00", CultureInfo.InvariantCulture) ?? "", item.ExpectedCash?.ToString("0.00", CultureInfo.InvariantCulture) ?? "", item.Difference?.ToString("0.00", CultureInfo.InvariantCulture) ?? "" }));
            AddCsv(archive, "admin-audit.csv", ["Id", "OrganizationId", "ActorUserId", "Action", "EntityType", "EntityId", "OccurredAtUtc"], auditLogs.Select(item =>
                new[] { item.Id.ToString(), item.OrganizationId.ToString(), item.ActorUserId.ToString(), item.Action, item.EntityType, item.EntityId, item.OccurredAtUtc.ToString("O", CultureInfo.InvariantCulture) }));
        }

        return File(archiveStream.ToArray(), "application/zip", $"barberos-export-{DateTime.UtcNow:yyyyMMdd}.zip");
    }

    private static void AddCsv(
        ZipArchive archive,
        string fileName,
        string[] headers,
        IEnumerable<string[]> rows)
    {
        var entry = archive.CreateEntry(fileName, CompressionLevel.Fastest);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        writer.WriteLine(string.Join(';', headers.Select(Escape)));
        foreach (var row in rows)
            writer.WriteLine(string.Join(';', row.Select(Escape)));
    }

    private static string Escape(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
}
