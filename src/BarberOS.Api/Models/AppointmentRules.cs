using System.Linq.Expressions;

namespace BarberOS.Api.Models;

public static class AppointmentRules
{
    public static Expression<Func<Appointment, bool>> Conflicts(
        Guid organizationId,
        Guid barberId,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        Guid? exceptAppointmentId = null,
        int bufferMinutes = 0) =>
        appointment =>
            appointment.OrganizationId == organizationId &&
            appointment.BarberId == barberId &&
            (exceptAppointmentId == null || appointment.Id != exceptAppointmentId) &&
            appointment.Status != AppointmentStatuses.Cancelled &&
            appointment.StartsAtUtc < endsAtUtc.AddMinutes(bufferMinutes) &&
            appointment.EndsAtUtc.AddMinutes(bufferMinutes) > startsAtUtc;

    public static IEnumerable<DateTime> AvailableStarts(
        DateTime opensAtUtc,
        DateTime closesAtUtc,
        int durationMinutes,
        IEnumerable<BookingInterval> bookings,
        DateTime nowUtc,
        int bufferMinutes = 0)
    {
        var existing = bookings.Select(item =>
            new BookingInterval(item.StartsAtUtc, item.EndsAtUtc.AddMinutes(bufferMinutes))).ToArray();
        for (var candidate = opensAtUtc;
             durationMinutes > 0 && candidate.AddMinutes(durationMinutes) <= closesAtUtc;
             candidate = candidate.AddMinutes(15))
        {
            var end = candidate.AddMinutes(durationMinutes);
            if (candidate > nowUtc && !existing.Any(item =>
                    candidate < item.EndsAtUtc && end > item.StartsAtUtc))
                yield return candidate;
        }
    }
}

public sealed record BookingInterval(DateTime StartsAtUtc, DateTime EndsAtUtc);
