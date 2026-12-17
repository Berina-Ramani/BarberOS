using System.Data;
using System.Globalization;
using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[AllowAnonymous]
[EnableRateLimiting("public-booking")]
[Route("api/public/booking")]
public sealed class PublicBookingController(BarberDbContext database) : ControllerBase
{
    [HttpGet("{organizationId:guid}")]
    public async Task<ActionResult<PublicBookingCatalogResponse>> Catalog(Guid organizationId)
    {
        var organization = await database.Organizations.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == organizationId);
        if (organization is null) return NotFound();

        var hours = await database.BusinessHours.AsNoTracking()
            .Where(item => item.OrganizationId == organizationId)
            .OrderBy(item => item.DayOfWeek)
            .ToListAsync();
        var services = await database.Services.AsNoTracking()
            .Where(item => item.OrganizationId == organizationId && item.IsActive)
            .OrderBy(item => item.Name)
            .ToListAsync();
        var barberPrices = await database.BarberServicePrices.AsNoTracking()
            .Where(item => item.OrganizationId == organizationId)
            .Join(database.Barbers.AsNoTracking(),
                price => new { price.OrganizationId, price.BarberId },
                barber => new { barber.OrganizationId, BarberId = barber.Id },
                (price, barber) => new
                {
                    price.ServiceId,
                    Response = new BarberServicePriceResponse(price.BarberId, barber.Name, price.Price)
                })
            .ToListAsync();
        var now = DateTime.UtcNow;
        var promotions = await database.Promotions.AsNoTracking()
            .Where(item => item.OrganizationId == organizationId && item.IsActive &&
                           item.StartsAtUtc <= now && item.EndsAtUtc > now)
            .ToListAsync();
        return new PublicBookingCatalogResponse(
            organization.Name,
            organization.Currency,
            Enumerable.Range(0, 7).Select(day =>
            {
                var item = hours.SingleOrDefault(hour => hour.DayOfWeek == day);
                return item is null
                    ? new BusinessHourResponse(day, true, "09:00", "17:00")
                    : ToResponse(item);
            }).ToArray(),
            services.Select(service =>
            {
                var promotion = promotions
                    .Where(item => item.ServiceId == service.Id)
                    .OrderByDescending(item => item.DiscountType == "Percent"
                        ? service.Price * item.DiscountValue / 100m
                        : Math.Min(item.DiscountValue, service.Price - 0.01m))
                    .FirstOrDefault();
                return new PublicServiceResponse(
                    service.Id,
                    service.Name,
                    service.DurationMinutes,
                    service.Price,
                    barberPrices.Where(item => item.ServiceId == service.Id)
                        .Select(item => item.Response).ToArray(),
                    promotion?.Name,
                    promotion?.DiscountType,
                    promotion?.DiscountValue);
            }).ToArray(),
            await database.Barbers.AsNoTracking()
                .Where(item => item.OrganizationId == organizationId && item.IsActive)
                .OrderBy(item => item.Name)
                .Select(item => new PublicBarberResponse(item.Id, item.Name, item.Specialties))
                .ToListAsync());
    }

    [HttpGet("{organizationId:guid}/slots")]
    public async Task<ActionResult<IReadOnlyList<PublicBookingSlotResponse>>> Slots(
        Guid organizationId,
        [FromQuery] Guid serviceId,
        [FromQuery] Guid barberId,
        [FromQuery] DateOnly date)
    {
        var slots = await FindSlots(organizationId, serviceId, barberId, date);
        if (slots is null) return NotFound(new { message = "Organizata, shërbimi ose berberi nuk ekziston/është joaktiv." });
        return slots;
    }

    [HttpPost("{organizationId:guid}")]
    public async Task<IActionResult> Create(Guid organizationId, PublicBookingRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName) || request.CustomerName.Trim().Length > 120 ||
            string.IsNullOrWhiteSpace(request.CustomerPhone) || request.CustomerPhone.Trim().Length > 32)
            return BadRequest(new { message = "Emri (deri në 120 karaktere) dhe telefoni (deri në 32 karaktere) janë të detyrueshëm." });

        var organization = await database.Organizations.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == organizationId);
        if (organization is null) return NotFound();

        var localStart = TimeZoneInfo.ConvertTime(request.StartsAtUtc, TimeZoneInfo.FindSystemTimeZoneById(organization.TimeZoneId));
        var date = DateOnly.FromDateTime(localStart.DateTime);
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var slots = await FindSlots(organizationId, request.ServiceId, request.BarberId, date);
            if (slots is null) return BadRequest(new { message = "Shërbimi ose berberi nuk është aktiv ose nuk ekziston." });
            if (!slots.Any(slot => slot.StartsAtUtc == request.StartsAtUtc.UtcDateTime))
                return Conflict(new { message = "Ky orar nuk është më i lirë. Zgjidhni një orar tjetër." });

            var customerPhone = request.CustomerPhone.Trim();
            var customer = await database.Customers.SingleOrDefaultAsync(item =>
                item.OrganizationId == organizationId && item.Phone == customerPhone);
            if (customer is null)
            {
                customer = new Customer
                {
                    OrganizationId = organizationId,
                    Name = request.CustomerName.Trim(),
                    Phone = customerPhone,
                    MarketingConsent = false
                };
                database.Customers.Add(customer);
            }

            var service = await database.Services.AsNoTracking().SingleAsync(item =>
                item.Id == request.ServiceId && item.OrganizationId == organizationId);
            var appointment = new Appointment
            {
                OrganizationId = organizationId,
                CustomerId = customer.Id,
                ServiceId = request.ServiceId,
                BarberId = request.BarberId,
                StartsAtUtc = request.StartsAtUtc.UtcDateTime,
                EndsAtUtc = request.StartsAtUtc.UtcDateTime.AddMinutes(service.DurationMinutes),
                Status = AppointmentStatuses.Pending
            };
            database.Appointments.Add(appointment);
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
            return Accepted(new { appointment.Id, appointment.Status });
        }
        catch (PostgresException exception) when (exception.SqlState == "40001")
        {
            return Conflict(new { message = "Ky orar u rezervua njëkohësisht. Rifreskoni oraret dhe zgjidhni një tjetër." });
        }
    }

    private async Task<List<PublicBookingSlotResponse>?> FindSlots(
        Guid organizationId, Guid serviceId, Guid barberId, DateOnly date)
    {
        var organization = await database.Organizations.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == organizationId);
        var service = await database.Services.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == serviceId && item.OrganizationId == organizationId && item.IsActive);
        var barber = await database.Barbers.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == barberId && item.OrganizationId == organizationId && item.IsActive);
        if (organization is null || service is null || barber is null) return null;

        var timezone = TimeZoneInfo.FindSystemTimeZoneById(organization.TimeZoneId);
        var localDate = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timezone));
        if (date < today || date > today.AddDays(90)) return [];

        var hours = await database.BusinessHours.AsNoTracking().SingleOrDefaultAsync(item =>
            item.OrganizationId == organizationId && item.DayOfWeek == (int)date.DayOfWeek);
        if (hours is null || hours.IsClosed) return [];

        var barberHours = await database.BarberWorkingHours.AsNoTracking().SingleOrDefaultAsync(item =>
            item.OrganizationId == organizationId && item.BarberId == barberId && item.DayOfWeek == (int)date.DayOfWeek);
        var opensAt = barberHours is null || barberHours.OpensAt < hours.OpensAt
            ? hours.OpensAt
            : barberHours.OpensAt;
        var closesAt = barberHours is null || barberHours.ClosesAt > hours.ClosesAt
            ? hours.ClosesAt
            : barberHours.ClosesAt;
        if (barberHours?.IsClosed == true) return [];
        var openLocal = date.ToDateTime(opensAt, DateTimeKind.Unspecified);
        var closeLocal = date.ToDateTime(closesAt, DateTimeKind.Unspecified);
        if (timezone.IsInvalidTime(openLocal) || timezone.IsInvalidTime(closeLocal)) return [];
        var openUtc = TimeZoneInfo.ConvertTimeToUtc(openLocal, timezone);
        var closeUtc = TimeZoneInfo.ConvertTimeToUtc(closeLocal, timezone);
        if (closeUtc <= openUtc) return [];

        var bookings = await database.Appointments.AsNoTracking()
            .Where(item => item.OrganizationId == organizationId && item.BarberId == barberId &&
                           item.Status != AppointmentStatuses.Cancelled &&
                           item.StartsAtUtc < closeUtc && item.EndsAtUtc > openUtc)
            .Select(item => new BookingInterval(item.StartsAtUtc, item.EndsAtUtc))
            .ToListAsync();
        var timeOffs = await database.BarberTimeOffs.AsNoTracking()
            .Where(item => item.OrganizationId == organizationId && item.BarberId == barberId &&
                           item.StartsAtUtc < closeUtc && item.EndsAtUtc > openUtc)
            .Select(item => new BookingInterval(item.StartsAtUtc, item.EndsAtUtc))
            .ToListAsync();
        bookings.AddRange(timeOffs);
        var bufferMinutes = organization.AppointmentBufferMinutes;

        var result = new List<PublicBookingSlotResponse>();
        foreach (var candidate in AppointmentRules.AvailableStarts(
                     openUtc, closeUtc, service.DurationMinutes, bookings, DateTime.UtcNow, bufferMinutes))
        {
            var localTime = TimeZoneInfo.ConvertTimeFromUtc(candidate, timezone);
            if (timezone.IsAmbiguousTime(localTime)) continue;
            result.Add(new PublicBookingSlotResponse(
                candidate,
                localTime.ToString("HH:mm", CultureInfo.InvariantCulture)));
        }
        return result;
    }

    private static BusinessHourResponse ToResponse(BusinessHour item) =>
        new(item.DayOfWeek, item.IsClosed,
            item.OpensAt.ToString("HH:mm", CultureInfo.InvariantCulture),
            item.ClosesAt.ToString("HH:mm", CultureInfo.InvariantCulture));
}
