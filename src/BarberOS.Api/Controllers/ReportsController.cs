using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
[Route("api/reports")]
public sealed class ReportsController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet("revenue")]
    public async Task<ActionResult<RevenueReportResponse>> Revenue([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        if (from is null || to is null)
            return BadRequest(new { message = "Data e fillimit dhe e mbarimit të raportit janë të detyrueshme." });
        var startDate = from.Value;
        var endDate = to.Value;
        if (endDate < startDate || endDate.DayNumber - startDate.DayNumber > 365)
            return BadRequest(new { message = "Periudha e raportit duhet të jetë deri në 366 ditë." });

        var periodDays = endDate.DayNumber - startDate.DayNumber + 1;
        if (startDate.DayNumber < periodDays)
            return BadRequest(new { message = "Periudha e zgjedhur nuk ka një periudhë krahasimi të vlefshme." });

        var organization = await database.Organizations.AsNoTracking()
            .SingleAsync(item => item.Id == OrganizationId);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(organization.TimeZoneId);
        var startLocal = startDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var endLocal = endDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal, timeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(endLocal, timeZone);
        var previousStartLocal = startDate.AddDays(-periodDays).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var previousStartUtc = TimeZoneInfo.ConvertTimeToUtc(previousStartLocal, timeZone);
        var sales = await database.Sales.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId &&
                           item.CreatedAtUtc >= startUtc && item.CreatedAtUtc < endUtc)
            .Select(item => new
            {
                item.Amount,
                item.PaymentMethod,
                item.CashAmount,
                item.CardAmount,
                item.CreatedAtUtc,
                item.ServiceId,
                item.BarberId,
                item.ProductId,
                item.Quantity,
                item.CommissionAmount,
                item.TipAmount,
                item.TipBarberId
            })
            .ToListAsync();
        var refunds = await (
            from refund in database.SaleRefunds.AsNoTracking()
            join sale in database.Sales.AsNoTracking()
                on new { refund.OrganizationId, Id = refund.SaleId }
                equals new { sale.OrganizationId, Id = sale.Id }
            where refund.OrganizationId == OrganizationId &&
                  refund.CreatedAtUtc >= startUtc && refund.CreatedAtUtc < endUtc
            select new
            {
                refund.Amount,
                refund.CreatedAtUtc,
                sale.ServiceId,
                sale.BarberId,
                sale.ProductId,
                sale.Quantity,
                sale.CommissionAmount,
                sale.TipAmount,
                TipBarberId = sale.TipBarberId
            }).ToListAsync();

        var daily = Enumerable.Range(0, endDate.DayNumber - startDate.DayNumber + 1)
            .Select(offset => startDate.AddDays(offset))
            .Select(date => new DailyRevenue(
                date.ToString("yyyy-MM-dd"),
                sales.Where(item => TimeZoneInfo.ConvertTimeFromUtc(item.CreatedAtUtc, timeZone).Date == date.ToDateTime(TimeOnly.MinValue))
                    .Sum(item => item.Amount) -
                refunds.Where(item => TimeZoneInfo.ConvertTimeFromUtc(item.CreatedAtUtc, timeZone).Date == date.ToDateTime(TimeOnly.MinValue))
                    .Sum(item => item.Amount)))
            .ToArray();
        var byPaymentMethod = new[]
            {
                new PaymentMethodRevenue("Cash", sales.Sum(item => item.CashAmount) - refunds.Sum(item => item.Amount)),
                new PaymentMethodRevenue("Card", sales.Sum(item => item.CardAmount))
            }
            .Where(item => item.Amount != 0)
            .ToArray();
        var serviceIds = sales.Where(sale => sale.ServiceId is not null)
            .Select(sale => sale.ServiceId!.Value)
            .Concat(refunds.Where(refund => refund.ServiceId is not null).Select(refund => refund.ServiceId!.Value))
            .Distinct()
            .ToArray();
        var serviceNames = await database.Services.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId && serviceIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name);
        var serviceRevenue = serviceIds
            .Select(id => new ServiceRevenue(
                serviceNames.GetValueOrDefault(id, "Shërbim"),
                sales.Where(item => item.ServiceId == id).Sum(item => item.Amount) -
                    refunds.Where(item => item.ServiceId == id).Sum(item => item.Amount),
                Math.Max(0, sales.Count(item => item.ServiceId == id) - refunds.Count(item => item.ServiceId == id))))
            .Where(item => item.Amount != 0 || item.SalesCount > 0)
            .OrderByDescending(item => item.Amount)
            .ToArray();
        var barberSalesIds = sales.Where(sale => sale.BarberId is not null)
            .Select(sale => sale.BarberId!.Value)
            .Concat(sales.Where(sale => sale.TipBarberId is not null).Select(sale => sale.TipBarberId!.Value))
            .Concat(refunds.Where(refund => refund.BarberId is not null).Select(refund => refund.BarberId!.Value))
            .Concat(refunds.Where(refund => refund.TipBarberId is not null).Select(refund => refund.TipBarberId!.Value))
            .Distinct()
            .ToArray();
        var barberNames = await database.Barbers.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId && barberSalesIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name);
        var completedAppointments = await database.Appointments.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId &&
                           item.Status == AppointmentStatuses.Completed &&
                           item.StartsAtUtc >= startUtc && item.StartsAtUtc < endUtc)
            .GroupBy(item => item.BarberId)
            .Select(group => new { BarberId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.BarberId, item => item.Count);
        var barberIds = sales.Where(item => item.BarberId is not null)
            .Select(item => item.BarberId!.Value)
            .Concat(sales.Where(item => item.TipBarberId is not null).Select(item => item.TipBarberId!.Value))
            .Concat(refunds.Where(item => item.BarberId is not null).Select(item => item.BarberId!.Value))
            .Concat(refunds.Where(item => item.TipBarberId is not null).Select(item => item.TipBarberId!.Value))
            .Concat(completedAppointments.Keys)
            .Distinct();
        var barberPerformance = barberIds
            .Select(id => new BarberPerformance(
                barberNames.GetValueOrDefault(id, "Berber"),
                sales.Where(item => item.BarberId == id).Sum(item => item.Amount) -
                    refunds.Where(item => item.BarberId == id).Sum(item => item.Amount),
                completedAppointments.GetValueOrDefault(id),
                sales.Where(item => item.BarberId == id).Sum(item => item.CommissionAmount) -
                    refunds.Where(item => item.BarberId == id).Sum(item => item.CommissionAmount),
                sales.Where(item => item.TipBarberId == id).Sum(item => item.TipAmount)))
            .OrderByDescending(item => item.Revenue)
            .ThenByDescending(item => item.CompletedAppointments)
            .ToArray();
        var productIds = sales.Where(sale => sale.ProductId is not null)
            .Select(sale => sale.ProductId!.Value)
            .Concat(refunds.Where(refund => refund.ProductId is not null).Select(refund => refund.ProductId!.Value))
            .Distinct()
            .ToArray();
        var productNames = await database.Products.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId && productIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name);
        var topProducts = productIds
            .Select(id => new TopProductRevenue(
                productNames.GetValueOrDefault(id, "Produkt"),
                sales.Where(item => item.ProductId == id).Sum(item => item.Quantity) -
                    refunds.Where(item => item.ProductId == id).Sum(item => item.Quantity),
                sales.Where(item => item.ProductId == id).Sum(item => item.Amount) -
                    refunds.Where(item => item.ProductId == id).Sum(item => item.Amount)))
            .Where(item => item.QuantitySold != 0 || item.Revenue != 0)
            .OrderByDescending(item => item.QuantitySold)
            .ThenByDescending(item => item.Revenue)
            .Take(10)
            .ToArray();
        var previousPeriodTotal = await database.Sales.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId &&
                           item.CreatedAtUtc >= previousStartUtc && item.CreatedAtUtc < startUtc)
            .SumAsync(item => (decimal?)item.Amount) ?? 0m;
        var previousPeriodRefunds = await database.SaleRefunds.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId &&
                           item.CreatedAtUtc >= previousStartUtc && item.CreatedAtUtc < startUtc)
            .SumAsync(item => (decimal?)item.Amount) ?? 0m;
        var recordedExpenses = await database.Expenses.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId &&
                           item.CreatedAtUtc >= startUtc && item.CreatedAtUtc < endUtc &&
                           item.Category != "Rimbursim")
            .SumAsync(item => (decimal?)item.Amount) ?? 0m;
        var refundAmount = refunds.Sum(item => item.Amount);
        var inventoryPurchases = await database.ProductPurchases.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId &&
                           item.PurchasedAtUtc >= startUtc && item.PurchasedAtUtc < endUtc)
            .SumAsync(item => (decimal?)(item.UnitCost * item.Quantity)) ?? 0m;

        return new RevenueReportResponse(
            startDate.ToString("yyyy-MM-dd"),
            endDate.ToString("yyyy-MM-dd"),
            sales.Sum(item => item.Amount) - refundAmount,
            daily,
            byPaymentMethod,
            previousPeriodTotal - previousPeriodRefunds,
            serviceRevenue,
            barberPerformance,
            topProducts,
            recordedExpenses,
            refundAmount,
            inventoryPurchases,
            sales.Sum(item => item.Amount) - refundAmount - recordedExpenses - inventoryPurchases);
    }
}
