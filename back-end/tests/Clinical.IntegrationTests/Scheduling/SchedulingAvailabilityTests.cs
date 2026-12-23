using System.Net;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Scheduling.Availability;
using Clinical.Scheduling.Hours;

namespace Clinical.IntegrationTests.Scheduling;

[Collection(ApiTestGroup.Name)]
public sealed class SchedulingAvailabilityTests(ApiFixture api) : SchedulingTestBase(api)
{
    [Fact]
    public async Task Slots_follow_working_hours_with_the_service_duration_as_step()
    {
        var scene = await NewSceneAsync(minutes: 60);
        var monday = Next(DayOfWeek.Monday);

        var result = await ReadAsync<AvailabilityResponse>(await AvailabilityAsync(scene.Secretary.Token, scene, monday, monday));

        Assert.Equal(("America/Sao_Paulo", 60), (result.TimeZone, result.DurationMinutes));
        Assert.Equal([8, 9, 10, 11, 14, 15, 16, 17], result.Slots.Select(slot => TimeZoneInfo.ConvertTime(slot.StartsAt, Zone).Hour));
        Assert.Equal(At(monday, 8), result.Slots[0].StartsAt);
        Assert.Equal(11, result.Slots[0].StartsAt.Hour);
    }

    [Fact]
    public async Task Booked_time_is_not_offered_but_a_cancelled_one_is()
    {
        var scene = await NewSceneAsync();
        var monday = Next(DayOfWeek.Monday);
        var booked = await BookOkAsync(scene.Secretary.Token, scene, At(monday, 9));

        Assert.DoesNotContain(At(monday, 9), await SlotStartsAsync(scene.Secretary.Token, scene, monday, monday));

        (await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{booked.Id}/cancel", new { cancelledBy = "patient", reason = "Changed mind" })).EnsureSuccessStatusCode();
        Assert.Contains(At(monday, 9), await SlotStartsAsync(scene.Secretary.Token, scene, monday, monday));
    }

    [Fact]
    public async Task Unit_holiday_empties_the_day_for_every_clinician()
    {
        var scene = await NewSceneAsync();
        var monday = UniqueFar(DayOfWeek.Monday);
        (await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", scene.Admin.Token, new ExceptionRequest(scene.Unit, null, monday, null, null, "Holiday"))).EnsureSuccessStatusCode();

        var slots = await SlotStartsAsync(scene.Secretary.Token, scene, monday, monday.AddDays(1));

        Assert.NotEmpty(slots);
        Assert.All(slots, slot => Assert.Equal(monday.AddDays(1), DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(slot, Zone).DateTime)));
    }

    [Fact]
    public async Task Clinician_day_off_in_a_range_removes_only_that_range()
    {
        var scene = await NewSceneAsync();
        var monday = Next(DayOfWeek.Monday);
        (await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", scene.Clinician.Token, new ExceptionRequest(scene.Unit, scene.Clinician.UserId, monday, "08:00", "12:00", null))).EnsureSuccessStatusCode();

        var slots = await SlotStartsAsync(scene.Secretary.Token, scene, monday, monday);

        Assert.All(slots, slot => Assert.True(TimeZoneInfo.ConvertTime(slot, Zone).Hour >= 14));
        Assert.NotEmpty(slots);
    }

    [Fact]
    public async Task Clinician_not_enabled_for_the_service_answers_409()
    {
        var scene = await NewSceneAsync();
        var other = await ActorAsync(TeamRole.Clinician);

        var response = await AvailabilityAsync(scene.Secretary.Token, scene, Next(DayOfWeek.Monday), Next(DayOfWeek.Monday), other.UserId);

        Assert.Equal("clinician_not_enabled", await CodeOfAsync(response, HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Unknown_service_answers_404_and_a_huge_window_answers_400()
    {
        var scene = await NewSceneAsync();
        var monday = Next(DayOfWeek.Monday);

        Assert.Equal(HttpStatusCode.NotFound, (await AvailabilityAsync(scene.Secretary.Token, scene, monday, monday, service: Guid.NewGuid())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AvailabilityAsync(scene.Secretary.Token, scene, monday, monday.AddDays(40))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AvailabilityAsync(scene.Secretary.Token, scene, monday, monday.AddDays(-1))).StatusCode);
    }

    [Fact]
    public async Task Absurd_dates_answer_400_instead_of_overflowing()
    {
        var scene = await NewSceneAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await AvailabilityAsync(scene.Secretary.Token, scene, DateOnly.MaxValue.AddDays(-3), DateOnly.MaxValue)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AvailabilityAsync(scene.Secretary.Token, scene, DateOnly.MinValue, DateOnly.MinValue.AddDays(2))).StatusCode);
        var list = await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments?unitId={scene.Unit}&from={Iso(DateTimeOffset.MinValue)}&to={Iso(DateTimeOffset.MinValue.AddDays(1))}", scene.Secretary.Token);
        Assert.Equal(HttpStatusCode.BadRequest, list.StatusCode);
        var exception = await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", scene.Admin.Token, new ExceptionRequest(scene.Unit, null, DateOnly.MaxValue, null, null, null));
        Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
    }

    [Fact]
    public async Task Past_days_have_no_slots()
    {
        var scene = await NewSceneAsync();
        var past = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-7);

        Assert.Empty(await SlotStartsAsync(scene.Secretary.Token, scene, past, past.AddDays(6)));
    }
}
