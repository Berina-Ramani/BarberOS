using System.Data;
using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize]
[Route("api/appointments")]
public sealed class AppointmentsController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to)
    {
        var start = (from ?? DateTimeOffset.UtcNow.Date).UtcDateTime;
        var end = (to ?? DateTimeOffset.UtcNow.Date.AddDays(7)).UtcDateTime;
        if (end <= start || end - start > TimeSpan.FromDays(93))
            return BadRequest(new { message = "Intervali i kalendarit duhet të jetë deri në 93 ditë." });
        var rows = await database.Appointments.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId && item.StartsAtUtc < end && item.EndsAtUtc > start)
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
            .ToListAsync();
        return Ok(rows);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager + "," + Roles.Barber)]
    public async Task<IActionResult> Create(AppointmentRequest request)
    {
        var organizationId = OrganizationId;
        var start = request.StartsAtUtc.UtcDateTime;
        if (start < DateTime.UtcNow.AddMinutes(-5))
            return BadRequest(new { message = "Termini duhet të jetë në të ardhmen." });

        var service = await database.Services.SingleOrDefaultAsync(item =>
            item.Id == request.ServiceId && item.OrganizationId == organizationId && item.IsActive);
        var barberExists = await database.Barbers.AnyAsync(item =>
            item.Id == request.BarberId && item.OrganizationId == organizationId && item.IsActive);
        var customerExists = await database.Customers.AnyAsync(item =>
            item.Id == request.CustomerId && item.OrganizationId == organizationId);
        if (service is null || !barberExists || !customerExists)
            return BadRequest(new { message = "Shërbimi, berberi ose klienti nuk është i vlefshëm." });

        var end = start.AddMinutes(service.DurationMinutes);
        if (!await CanScheduleAppointment(request.BarberId, start, end))
            return Conflict(new { message = "Ora është jashtë orarit të berberit ose gjatë pushimit të tij." });
        var bufferMinutes = await GetBufferMinutes();
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var conflict = await database.Appointments.AnyAsync(
                AppointmentRules.Conflicts(organizationId, request.BarberId, start, end, bufferMinutes: bufferMinutes));
            if (conflict)
            {
                await transaction.RollbackAsync();
                return Conflict(new { message = "Berberi ka një rezervim që përputhet me këtë orar." });
            }

            var appointment = new Appointment
            {
                OrganizationId = organizationId,
                CustomerId = request.CustomerId,
                ServiceId = request.ServiceId,
                BarberId = request.BarberId,
                StartsAtUtc = start,
                EndsAtUtc = end,
                Status = AppointmentStatuses.Confirmed
            };
            database.Appointments.Add(appointment);
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
            return Created($"/api/appointments/{appointment.Id}", new { appointment.Id, appointment.Status });
        }
        catch (PostgresException exception) when (exception.SqlState == "40001")
        {
            await transaction.RollbackAsync();
            return Conflict(new { message = "Ora u rezervua nga një kërkesë tjetër. Zgjidhni një orar tjetër." });
        }
    }

    [HttpPost("walk-in")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager + "," + Roles.Barber)]
    public async Task<IActionResult> CreateWalkIn(WalkInAppointmentRequest request)
    {
        var organizationId = OrganizationId;
        if (string.IsNullOrWhiteSpace(request.CustomerName) || request.CustomerName.Trim().Length > 120 ||
            string.IsNullOrWhiteSpace(request.CustomerPhone) || request.CustomerPhone.Trim().Length > 32)
            return BadRequest(new { message = "Emri (deri në 120 karaktere) dhe telefoni (deri në 32 karaktere) janë të detyrueshëm." });

        var start = request.StartsAtUtc.UtcDateTime;
        if (start < DateTime.UtcNow.AddMinutes(-5))
            return BadRequest(new { message = "Termini duhet të jetë në të ardhmen." });

        var service = await database.Services.SingleOrDefaultAsync(item =>
            item.Id == request.ServiceId && item.OrganizationId == organizationId && item.IsActive);
        var barberExists = await database.Barbers.AnyAsync(item =>
            item.Id == request.BarberId && item.OrganizationId == organizationId && item.IsActive);
        if (service is null || !barberExists)
            return BadRequest(new { message = "Shërbimi ose berberi nuk është i vlefshëm." });

        var end = start.AddMinutes(service.DurationMinutes);
        if (!await CanScheduleAppointment(request.BarberId, start, end))
            return Conflict(new { message = "Ora është jashtë orarit të berberit ose gjatë pushimit të tij." });
        var bufferMinutes = await GetBufferMinutes();
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var conflict = await database.Appointments.AnyAsync(
                AppointmentRules.Conflicts(organizationId, request.BarberId, start, end, bufferMinutes: bufferMinutes));
            if (conflict)
            {
                await transaction.RollbackAsync();
                return Conflict(new { message = "Berberi ka një rezervim që përputhet me këtë orar." });
            }

            var customer = new Customer
            {
                OrganizationId = organizationId,
                Name = request.CustomerName.Trim(),
                Phone = request.CustomerPhone.Trim(),
                MarketingConsent = false
            };
            database.Customers.Add(customer);
            var appointment = new Appointment
            {
                OrganizationId = organizationId,
                CustomerId = customer.Id,
                ServiceId = request.ServiceId,
                BarberId = request.BarberId,
                StartsAtUtc = start,
                EndsAtUtc = end,
                Status = AppointmentStatuses.Confirmed
            };
            database.Appointments.Add(appointment);
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
            return Created($"/api/appointments/{appointment.Id}", new { appointment.Id, appointment.Status });
        }
        catch (PostgresException exception) when (exception.SqlState == "40001")
        {
            await transaction.RollbackAsync();
            return Conflict(new { message = "Ora u rezervua nga një kërkesë tjetër. Zgjidhni një orar tjetër." });
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager + "," + Roles.Barber)]
    public async Task<IActionResult> Update(Guid id, AppointmentRequest request)
    {
        var organizationId = OrganizationId;
        var appointment = await database.Appointments.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == organizationId);
        if (appointment is null) return NotFound();
        if (appointment.Status == AppointmentStatuses.Completed)
            return Conflict(new { message = "Terminet e përfunduara nuk mund të ndryshohen." });

        var start = request.StartsAtUtc.UtcDateTime;
        if (start < DateTime.UtcNow.AddMinutes(-5))
            return BadRequest(new { message = "Termini duhet të jetë në të ardhmen." });

        var service = await database.Services.SingleOrDefaultAsync(item =>
            item.Id == request.ServiceId && item.OrganizationId == organizationId && item.IsActive);
        var barberExists = await database.Barbers.AnyAsync(item =>
            item.Id == request.BarberId && item.OrganizationId == organizationId && item.IsActive);
        var customerExists = await database.Customers.AnyAsync(item =>
            item.Id == request.CustomerId && item.OrganizationId == organizationId);
        if (service is null || !barberExists || !customerExists)
            return BadRequest(new { message = "Shërbimi, berberi ose klienti nuk është i vlefshëm." });

        var end = start.AddMinutes(service.DurationMinutes);
        if (!await CanScheduleAppointment(request.BarberId, start, end))
            return Conflict(new { message = "Ora është jashtë orarit të berberit ose gjatë pushimit të tij." });
        var bufferMinutes = await GetBufferMinutes();
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var conflict = await database.Appointments.AnyAsync(
                AppointmentRules.Conflicts(organizationId, request.BarberId, start, end, id, bufferMinutes));
            if (conflict)
            {
                await transaction.RollbackAsync();
                return Conflict(new { message = "Berberi ka një rezervim që përputhet me këtë orar." });
            }

            appointment.CustomerId = request.CustomerId;
            appointment.ServiceId = request.ServiceId;
            appointment.BarberId = request.BarberId;
            appointment.StartsAtUtc = start;
            appointment.EndsAtUtc = end;
            if (appointment.Status == AppointmentStatuses.Cancelled)
                appointment.Status = AppointmentStatuses.Confirmed;
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
            return NoContent();
        }
        catch (PostgresException exception) when (exception.SqlState == "40001")
        {
            await transaction.RollbackAsync();
            return Conflict(new { message = "Ora u rezervua nga një kërkesë tjetër. Zgjidhni një orar tjetër." });
        }
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = Roles.Owner + "," + Roles.Manager + "," + Roles.Barber)]
    public async Task<IActionResult> SetStatus(Guid id, AppointmentStatusRequest request)
    {
        var validStatuses = new[]
        {
            AppointmentStatuses.Pending, AppointmentStatuses.Confirmed, AppointmentStatuses.Completed,
            AppointmentStatuses.Cancelled, AppointmentStatuses.NoShow
        };
        if (!validStatuses.Contains(request.Status, StringComparer.Ordinal))
            return BadRequest(new { message = "Status i pavlefshëm." });
        var appointment = await database.Appointments.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId);
        if (appointment is null) return NotFound();
        appointment.Status = request.Status;
        await database.SaveChangesAsync();
        return NoContent();
    }

    private async Task<int> GetBufferMinutes() =>
        await database.Organizations.AsNoTracking()
            .Where(item => item.Id == OrganizationId)
            .Select(item => item.AppointmentBufferMinutes)
            .SingleAsync();

    private async Task<bool> CanScheduleAppointment(Guid barberId, DateTime startUtc, DateTime endUtc)
    {
        var organization = await database.Organizations.AsNoTracking()
            .SingleAsync(item => item.Id == OrganizationId);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(organization.TimeZoneId);
        var localStart = TimeZoneInfo.ConvertTimeFromUtc(startUtc, timeZone);
        var localEnd = TimeZoneInfo.ConvertTimeFromUtc(endUtc, timeZone);
        if (localStart.Date != localEnd.Date) return false;
        var day = (int)localStart.DayOfWeek;
        var barberHours = await database.BarberWorkingHours.AsNoTracking().SingleOrDefaultAsync(item =>
            item.OrganizationId == OrganizationId && item.BarberId == barberId && item.DayOfWeek == day);
        var hours = await database.BusinessHours.AsNoTracking().SingleOrDefaultAsync(item =>
            item.OrganizationId == OrganizationId && item.DayOfWeek == day);
        if (barberHours?.IsClosed == true || hours is null || hours.IsClosed) return false;
        var opensAt = barberHours is null || barberHours.OpensAt < hours.OpensAt
            ? hours.OpensAt
            : barberHours.OpensAt;
        var closesAt = barberHours is null || barberHours.ClosesAt > hours.ClosesAt
            ? hours.ClosesAt
            : barberHours.ClosesAt;
        if (closesAt <= opensAt || TimeOnly.FromDateTime(localStart) < opensAt ||
            TimeOnly.FromDateTime(localEnd) > closesAt)
            return false;
        return !await database.BarberTimeOffs.AnyAsync(item =>
            item.OrganizationId == OrganizationId && item.BarberId == barberId &&
            startUtc < item.EndsAtUtc && endUtc > item.StartsAtUtc);
    }
}
