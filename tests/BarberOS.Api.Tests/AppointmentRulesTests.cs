using BarberOS.Api.Models;

namespace BarberOS.Api.Tests;

public sealed class AppointmentRulesTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid BarberId = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 10, 29, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(-30, 30, true)]
    [InlineData(0, 30, true)]
    [InlineData(30, 60, false)]
    [InlineData(-60, 0, false)]
    public void Conflict_detects_only_overlapping_time_ranges(int existingStartMinutes, int existingEndMinutes, bool expected)
    {
        var existing = NewAppointment(
            Start.AddMinutes(existingStartMinutes),
            Start.AddMinutes(existingEndMinutes));
        var conflicts = AppointmentRules.Conflicts(
            OrganizationId, BarberId, Start, Start.AddMinutes(30)).Compile();

        Assert.Equal(expected, conflicts(existing));
    }

    public sealed class PromotionRulesTests
    {
        [Theory]
        [InlineData(100, "Percent", 15, 15)]
        [InlineData(100, "Amount", 12.5, 12.5)]
        [InlineData(20, "Amount", 30, 19.99)]
        [InlineData(100, "Percent", 100, 99.99)]
        public void Discount_is_rounded_and_never_reduces_the_sale_to_zero(
            decimal amount, string type, decimal value, decimal expected)
        {
            Assert.Equal(expected, PromotionRules.CalculateDiscount(amount, type, value));
        }
    }

    [Fact]
    public void Cancelled_appointment_does_not_block_the_time_slot()
    {
        var appointment = NewAppointment(Start, Start.AddMinutes(30));
        appointment.Status = AppointmentStatuses.Cancelled;

        var conflicts = AppointmentRules.Conflicts(
            OrganizationId, BarberId, Start, Start.AddMinutes(30)).Compile();

        Assert.False(conflicts(appointment));
    }

    [Fact]
    public void Conflict_is_scoped_to_the_same_organization_and_barber()
    {
        var appointment = NewAppointment(Start, Start.AddMinutes(30));
        var wrongOrganization = AppointmentRules.Conflicts(
            Guid.NewGuid(), BarberId, Start, Start.AddMinutes(30)).Compile();
        var wrongBarber = AppointmentRules.Conflicts(
            OrganizationId, Guid.NewGuid(), Start, Start.AddMinutes(30)).Compile();

        Assert.False(wrongOrganization(appointment));
        Assert.False(wrongBarber(appointment));
    }

    [Fact]
    public void Update_does_not_conflict_with_the_appointment_being_updated()
    {
        var appointment = NewAppointment(Start, Start.AddMinutes(30));
        var conflicts = AppointmentRules.Conflicts(
            OrganizationId, BarberId, Start, Start.AddMinutes(30), appointment.Id).Compile();

        Assert.False(conflicts(appointment));
    }

    [Fact]
    public void Available_starts_use_fifteen_minute_steps_and_fit_service_before_closing()
    {
        var starts = AppointmentRules.AvailableStarts(
            Start,
            Start.AddHours(1),
            30,
            [],
            Start.AddMinutes(-1)).ToArray();

        Assert.Equal(
            [Start, Start.AddMinutes(15), Start.AddMinutes(30)],
            starts);
    }

    [Fact]
    public void Available_starts_exclude_overlapping_bookings_but_allow_adjacent_visits()
    {
        var starts = AppointmentRules.AvailableStarts(
            Start,
            Start.AddHours(1),
            30,
            [new BookingInterval(Start.AddMinutes(-30), Start)],
            Start.AddMinutes(-1)).ToArray();

        Assert.Equal(
            [Start, Start.AddMinutes(15), Start.AddMinutes(30)],
            starts);
    }

    [Fact]
    public void Available_starts_skip_past_slots_and_overlapping_visits()
    {
        var starts = AppointmentRules.AvailableStarts(
            Start,
            Start.AddHours(1),
            30,
            [new BookingInterval(Start.AddMinutes(15), Start.AddMinutes(45))],
            Start.AddMinutes(10)).ToArray();

        Assert.Empty(starts);
    }

    [Fact]
    public void Available_starts_resume_after_an_existing_visit()
    {
        var starts = AppointmentRules.AvailableStarts(
            Start,
            Start.AddMinutes(90),
            30,
            [new BookingInterval(Start.AddMinutes(15), Start.AddMinutes(45))],
            Start.AddMinutes(-1)).ToArray();

        Assert.Equal(
            [Start.AddMinutes(45), Start.AddMinutes(60)],
            starts);
    }

    [Fact]
    public void Available_starts_apply_buffer_after_existing_appointments()
    {
        var starts = AppointmentRules.AvailableStarts(
            Start,
            Start.AddMinutes(90),
            30,
            [new BookingInterval(Start, Start.AddMinutes(30))],
            Start.AddMinutes(-1),
            15).ToArray();

        Assert.Equal([Start.AddMinutes(45), Start.AddMinutes(60)], starts);
    }

    [Fact]
    public void Conflict_rule_enforces_buffer_between_appointments()
    {
        var appointment = NewAppointment(Start, Start.AddMinutes(30));
        var conflict = AppointmentRules.Conflicts(
            OrganizationId, BarberId, Start.AddMinutes(40), Start.AddMinutes(70), bufferMinutes: 15).Compile();
        var noConflict = AppointmentRules.Conflicts(
            OrganizationId, BarberId, Start.AddMinutes(45), Start.AddMinutes(75), bufferMinutes: 15).Compile();

        Assert.True(conflict(appointment));
        Assert.False(noConflict(appointment));
    }

    private static Appointment NewAppointment(DateTime startsAtUtc, DateTime endsAtUtc) => new()
    {
        OrganizationId = OrganizationId,
        BarberId = BarberId,
        CustomerId = Guid.NewGuid(),
        ServiceId = Guid.NewGuid(),
        StartsAtUtc = startsAtUtc,
        EndsAtUtc = endsAtUtc,
        Status = AppointmentStatuses.Confirmed
    };
}
