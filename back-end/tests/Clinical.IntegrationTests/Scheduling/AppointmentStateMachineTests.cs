using Clinical.Scheduling;
using Clinical.Scheduling.Appointments;
using Clinical.Scheduling.Hours;

namespace Clinical.IntegrationTests.Scheduling;

public sealed class AppointmentStateMachineTests
{
    [Theory]
    [InlineData(AppointmentStatus.AwaitingConfirmation, AppointmentAction.Confirm, AppointmentStatus.Confirmed)]
    [InlineData(AppointmentStatus.AwaitingConfirmation, AppointmentAction.Reschedule, AppointmentStatus.AwaitingConfirmation)]
    [InlineData(AppointmentStatus.Confirmed, AppointmentAction.Reschedule, AppointmentStatus.Confirmed)]
    [InlineData(AppointmentStatus.AwaitingConfirmation, AppointmentAction.CancelByClinic, AppointmentStatus.CancelledByClinic)]
    [InlineData(AppointmentStatus.Confirmed, AppointmentAction.CancelByPatient, AppointmentStatus.CancelledByPatient)]
    [InlineData(AppointmentStatus.Confirmed, AppointmentAction.Complete, AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Confirmed, AppointmentAction.MarkNoShow, AppointmentStatus.NoShow)]
    public void Allowed_transitions(AppointmentStatus from, AppointmentAction action, AppointmentStatus expected)
    {
        Assert.True(AppointmentStateMachine.TryApply(from, action, out var next));
        Assert.Equal(expected, next);
    }

    [Theory]
    [InlineData(AppointmentStatus.AwaitingConfirmation, AppointmentAction.Complete)]
    [InlineData(AppointmentStatus.AwaitingConfirmation, AppointmentAction.MarkNoShow)]
    [InlineData(AppointmentStatus.Confirmed, AppointmentAction.Confirm)]
    [InlineData(AppointmentStatus.Completed, AppointmentAction.CancelByClinic)]
    [InlineData(AppointmentStatus.Completed, AppointmentAction.Reschedule)]
    [InlineData(AppointmentStatus.NoShow, AppointmentAction.Complete)]
    [InlineData(AppointmentStatus.CancelledByClinic, AppointmentAction.Complete)]
    [InlineData(AppointmentStatus.CancelledByPatient, AppointmentAction.Confirm)]
    [InlineData(AppointmentStatus.Expired, AppointmentAction.Confirm)]
    public void Forbidden_transitions(AppointmentStatus from, AppointmentAction action)
    {
        Assert.False(AppointmentStateMachine.TryApply(from, action, out var next));
        Assert.Equal(from, next);
    }

    [Fact]
    public void Blocking_states_are_the_ones_that_hold_the_clinician_time()
    {
        Assert.Equal(
            [AppointmentStatus.AwaitingPayment, AppointmentStatus.AwaitingConfirmation, AppointmentStatus.Confirmed, AppointmentStatus.Completed],
            AppointmentStateMachine.Blocking);
    }
}

public sealed class SchedulingValidatorTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Working_hours_reject_overlap_inverted_range_bad_day_and_bad_time()
    {
        WorkingHoursRequest Request(params WorkingRange[] ranges) => new(Guid.NewGuid(), Guid.NewGuid(), ranges);

        Assert.Empty(HoursValidator.Validate(Request(new WorkingRange(1, "08:00", "12:00"), new WorkingRange(1, "12:00", "18:00"), new WorkingRange(2, "08:00", "12:00"))));
        Assert.Contains("ranges", HoursValidator.Validate(Request(new WorkingRange(1, "08:00", "12:00"), new WorkingRange(1, "11:59", "18:00"))));
        Assert.Contains("ranges", HoursValidator.Validate(Request(new WorkingRange(1, "12:00", "08:00"))));
        Assert.Contains("ranges", HoursValidator.Validate(Request(new WorkingRange(7, "08:00", "12:00"))));
        Assert.Contains("ranges", HoursValidator.Validate(Request(new WorkingRange(1, "8:00", "12:00"))));
        Assert.Contains("ranges", HoursValidator.Validate(Request(new WorkingRange(1, "08:00", "24:00"))));
        Assert.Contains("ranges", HoursValidator.Validate(new WorkingHoursRequest(Guid.NewGuid(), Guid.NewGuid(), null)));
    }

    [Fact]
    public void Exception_needs_both_times_or_none()
    {
        var date = new DateOnly(2027, 3, 1);

        Assert.Empty(HoursValidator.Validate(new ExceptionRequest(Guid.NewGuid(), null, date, null, null, "Holiday")));
        Assert.Empty(HoursValidator.Validate(new ExceptionRequest(Guid.NewGuid(), Guid.NewGuid(), date, "09:00", "10:00", null)));
        Assert.Contains("start", HoursValidator.Validate(new ExceptionRequest(Guid.NewGuid(), null, date, "09:00", null, null)));
        Assert.Contains("start", HoursValidator.Validate(new ExceptionRequest(Guid.NewGuid(), null, date, "10:00", "09:00", null)));
        Assert.Contains("date", HoursValidator.Validate(new ExceptionRequest(Guid.NewGuid(), null, null, null, null, null)));
        Assert.Contains("reason", HoursValidator.Validate(new ExceptionRequest(Guid.NewGuid(), null, date, null, null, new string('x', 121))));
    }

    [Fact]
    public void Appointment_requests_need_ids_and_a_start_in_the_future_window()
    {
        var ok = new CreateAppointmentRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now.AddDays(1), null);

        Assert.Empty(AppointmentRequestValidator.Validate(ok, Now));
        Assert.Contains("startsAt", AppointmentRequestValidator.Validate(ok with { StartsAt = Now.AddMinutes(-1) }, Now));
        Assert.Contains("startsAt", AppointmentRequestValidator.Validate(ok with { StartsAt = Now.AddYears(3) }, Now));
        Assert.Contains("patientId", AppointmentRequestValidator.Validate(ok with { PatientId = null }, Now));
        Assert.Contains("clinicianId", AppointmentRequestValidator.Validate(ok with { ClinicianId = Guid.Empty }, Now));
    }

    [Fact]
    public void Cancel_needs_a_known_party_and_a_reason()
    {
        Assert.Empty(AppointmentRequestValidator.Validate(new CancelRequest("clinic", "Doctor is ill")));
        Assert.Contains("cancelledBy", AppointmentRequestValidator.Validate(new CancelRequest("robot", "x")));
        Assert.Contains("reason", AppointmentRequestValidator.Validate(new CancelRequest("patient", "  ")));
        Assert.Contains("reason", AppointmentRequestValidator.Validate(new CancelRequest("patient", new string('x', 201))));
    }
}
