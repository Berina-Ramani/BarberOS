using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
[Route("api/dashboard")]
public sealed class DashboardController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> Get()
    {
        var organizationId = OrganizationId;
        var organization = await database.Organizations.SingleAsync(item => item.Id == organizationId);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(organization.TimeZoneId);
        var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone).Date;
        var start = today.AddDays(-6);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(start, DateTimeKind.Unspecified), timeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(today.AddDays(1), DateTimeKind.Unspecified), timeZone);
        var sales = await database.Sales.AsNoTracking()
            .Where(item => item.OrganizationId == organizationId &&
                           item.CreatedAtUtc >= startUtc && item.CreatedAtUtc < endUtc)
            .Select(item => new { item.Amount, item.CreatedAtUtc })
            .ToListAsync();
        var refunds = await database.SaleRefunds.AsNoTracking()
            .Where(item => item.OrganizationId == organizationId &&
                           item.CreatedAtUtc >= startUtc && item.CreatedAtUtc < endUtc)
            .Select(item => new { item.Amount, item.CreatedAtUtc })
            .ToListAsync();
        var daily = Enumerable.Range(0, 7)
            .Select(offset => start.AddDays(offset))
            .Select(date => new DailyRevenue(
                date.ToString("yyyy-MM-dd"),
                sales.Where(item => TimeZoneInfo.ConvertTimeFromUtc(item.CreatedAtUtc, timeZone).Date == date)
                    .Sum(item => item.Amount) -
                refunds.Where(item => TimeZoneInfo.ConvertTimeFromUtc(item.CreatedAtUtc, timeZone).Date == date)
                    .Sum(item => item.Amount)))
            .ToList();
        var todayStartUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(today, DateTimeKind.Unspecified), timeZone);
        var todayAppointments = await database.Appointments.CountAsync(item =>
            item.OrganizationId == organizationId && item.StartsAtUtc >= todayStartUtc &&
            item.StartsAtUtc < endUtc && item.Status != AppointmentStatuses.Cancelled);
        var upcoming = await database.Appointments.AsNoTracking()
            .Where(item => item.OrganizationId == organizationId && item.StartsAtUtc >= DateTime.UtcNow &&
                           item.Status != AppointmentStatuses.Cancelled)
            .Join(database.Customers, appointment => appointment.CustomerId, customer => customer.Id,
                (appointment, customer) => new { appointment, customer })
            .Join(database.Services, row => row.appointment.ServiceId, service => service.Id,
                (row, service) => new { row.appointment, row.customer, service })
            .Join(database.Barbers, row => row.appointment.BarberId, barber => barber.Id,
                (row, barber) => new AppointmentResponse(
                    row.appointment.Id, row.appointment.CustomerId, row.appointment.ServiceId, row.appointment.BarberId,
                    row.customer.Name, row.customer.Phone, row.service.Name, barber.Name,
                    row.appointment.StartsAtUtc, row.appointment.EndsAtUtc, row.appointment.Status))
            .OrderBy(item => item.StartsAtUtc)
            .Take(6)
            .ToListAsync();
        return new DashboardResponse(
            sales.Where(item => TimeZoneInfo.ConvertTimeFromUtc(item.CreatedAtUtc, timeZone).Date == today)
                .Sum(item => item.Amount) -
                refunds.Where(item => TimeZoneInfo.ConvertTimeFromUtc(item.CreatedAtUtc, timeZone).Date == today)
                    .Sum(item => item.Amount),
            todayAppointments,
            await database.Services.CountAsync(item => item.OrganizationId == organizationId && item.IsActive),
            await database.Barbers.CountAsync(item => item.OrganizationId == organizationId && item.IsActive),
            daily,
            upcoming);
    }
}
