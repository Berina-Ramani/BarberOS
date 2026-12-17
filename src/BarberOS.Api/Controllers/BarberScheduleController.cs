using System.Globalization;
using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
[Route("api/barbers/{barberId:guid}")]
public sealed class BarberScheduleController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet("schedule")]
    public async Task<ActionResult<IReadOnlyList<BarberWorkingHourResponse>>> GetSchedule(Guid barberId)
    {
        if (!await IsBarber(barberId)) return NotFound();
        var stored = await database.BarberWorkingHours.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId && item.BarberId == barberId)
            .ToDictionaryAsync(item => item.DayOfWeek);
        return Enumerable.Range(0, 7).Select(day => stored.TryGetValue(day, out var item)
            ? ToResponse(item)
            : new BarberWorkingHourResponse(day, true, "09:00", "17:00")).ToArray();
    }

    [HttpPut("schedule")]
    public async Task<ActionResult<IReadOnlyList<BarberWorkingHourResponse>>> UpdateSchedule(
        Guid barberId, [FromBody] IReadOnlyList<BarberWorkingHourRequest> request)
    {
        if (!await IsBarber(barberId)) return NotFound();
        if (request.Count != 7 || request.Select(item => item.DayOfWeek).Distinct().Count() != 7 ||
            request.Any(item => item.DayOfWeek is < 0 or > 6 ||
                !TimeOnly.TryParseExact(item.OpensAt, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ||
                !TimeOnly.TryParseExact(item.ClosesAt, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)))
            return BadRequest(new { message = "Përcaktoni orarin për secilën ditë në formatin HH:mm." });

        var hours = request.Select(item => new BarberWorkingHour
        {
            OrganizationId = OrganizationId,
            BarberId = barberId,
            DayOfWeek = item.DayOfWeek,
            IsClosed = item.IsClosed,
            OpensAt = TimeOnly.ParseExact(item.OpensAt, "HH:mm", CultureInfo.InvariantCulture),
            ClosesAt = TimeOnly.ParseExact(item.ClosesAt, "HH:mm", CultureInfo.InvariantCulture)
        }).ToArray();
        if (hours.Any(item => !item.IsClosed && item.ClosesAt <= item.OpensAt))
            return BadRequest(new { message = "Mbyllja duhet të jetë pas hapjes." });

        await using var transaction = await database.Database.BeginTransactionAsync();
        var existing = await database.BarberWorkingHours
            .Where(item => item.OrganizationId == OrganizationId && item.BarberId == barberId)
            .ToListAsync();
        database.BarberWorkingHours.RemoveRange(existing);
        await database.SaveChangesAsync();
        database.BarberWorkingHours.AddRange(hours);
        await database.SaveChangesAsync();
        await transaction.CommitAsync();
        return hours.OrderBy(item => item.DayOfWeek).Select(ToResponse).ToArray();
    }

    [HttpGet("time-off")]
    public async Task<ActionResult<IReadOnlyList<BarberTimeOffResponse>>> GetTimeOff(Guid barberId)
    {
        if (!await IsBarber(barberId)) return NotFound();
        return await database.BarberTimeOffs.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId && item.BarberId == barberId &&
                           item.EndsAtUtc >= DateTime.UtcNow)
            .OrderBy(item => item.StartsAtUtc)
            .Select(item => new BarberTimeOffResponse(item.Id, item.StartsAtUtc, item.EndsAtUtc, item.Reason))
            .ToListAsync();
    }

    [HttpPost("time-off")]
    public async Task<ActionResult<BarberTimeOffResponse>> AddTimeOff(Guid barberId, BarberTimeOffRequest request)
    {
        if (!await IsBarber(barberId)) return NotFound();
        var start = request.StartsAtUtc.UtcDateTime;
        var end = request.EndsAtUtc.UtcDateTime;
        var reason = request.Reason?.Trim();
        if (start < DateTime.UtcNow.AddMinutes(-5) || end <= start ||
            end - start > TimeSpan.FromDays(31) || reason?.Length > 200)
            return BadRequest(new { message = "Periudha e pushimit ose arsyeja nuk është e vlefshme." });

        var overlap = await database.BarberTimeOffs.AnyAsync(item =>
            item.OrganizationId == OrganizationId && item.BarberId == barberId &&
            start < item.EndsAtUtc && end > item.StartsAtUtc);
        if (overlap) return Conflict(new { message = "Kjo periudhë përputhet me pushim tjetër." });
        if (await database.Appointments.AnyAsync(item =>
                item.OrganizationId == OrganizationId && item.BarberId == barberId &&
                item.Status != AppointmentStatuses.Cancelled &&
                start < item.EndsAtUtc && end > item.StartsAtUtc))
            return Conflict(new { message = "Ka termine ekzistuese në këtë periudhë; zhvendosini ose anuloni para se të regjistroni pushimin." });

        var timeOff = new BarberTimeOff
        {
            OrganizationId = OrganizationId,
            BarberId = barberId,
            StartsAtUtc = start,
            EndsAtUtc = end,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason
        };
        database.BarberTimeOffs.Add(timeOff);
        await database.SaveChangesAsync();
        return Created($"/api/barbers/{barberId}/time-off/{timeOff.Id}",
            new BarberTimeOffResponse(timeOff.Id, start, end, timeOff.Reason));
    }

    [HttpDelete("time-off/{id:guid}")]
    public async Task<IActionResult> DeleteTimeOff(Guid barberId, Guid id)
    {
        var timeOff = await database.BarberTimeOffs.SingleOrDefaultAsync(item =>
            item.Id == id && item.OrganizationId == OrganizationId && item.BarberId == barberId);
        if (timeOff is null) return NotFound();
        database.BarberTimeOffs.Remove(timeOff);
        await database.SaveChangesAsync();
        return NoContent();
    }

    private Task<bool> IsBarber(Guid barberId) => database.Barbers.AnyAsync(item =>
        item.Id == barberId && item.OrganizationId == OrganizationId);

    private static BarberWorkingHourResponse ToResponse(BarberWorkingHour item) =>
        new(item.DayOfWeek, item.IsClosed, item.OpensAt.ToString("HH:mm"), item.ClosesAt.ToString("HH:mm"));
}
