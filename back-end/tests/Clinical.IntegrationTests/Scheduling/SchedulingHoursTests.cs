using System.Net;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Scheduling.Hours;

namespace Clinical.IntegrationTests.Scheduling;

[Collection(ApiTestGroup.Name)]
public sealed class SchedulingHoursTests(ApiFixture api) : SchedulingTestBase(api)
{
    private static readonly HttpStatusCode[] OkOrConflict = [HttpStatusCode.OK, HttpStatusCode.Conflict];

    [Fact]
    public async Task Admin_replaces_and_reads_the_weekly_hours()
    {
        var scene = await NewSceneAsync(withHours: false);

        var put = await ReadAsync<WorkingHoursResponse>(await PutHoursAsync(scene.Admin.Token, scene, [new(3, "13:00", "17:00"), new(1, "08:00", "12:00")]));
        var again = await ReadAsync<WorkingHoursResponse>(await PutHoursAsync(scene.Admin.Token, scene, [new(2, "09:00", "10:00")]));
        var read = await ReadAsync<WorkingHoursResponse>(await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/working-hours?unitId={scene.Unit}&clinicianId={scene.Clinician.UserId}", scene.Secretary.Token));

        Assert.Equal([new WorkingRange(1, "08:00", "12:00"), new WorkingRange(3, "13:00", "17:00")], put.Ranges);
        Assert.Equal([new WorkingRange(2, "09:00", "10:00")], again.Ranges);
        Assert.Equal(again.Ranges, read.Ranges);
    }

    [Fact]
    public async Task Clinician_edits_only_the_own_hours()
    {
        var scene = await NewSceneAsync(withHours: false);
        var colleague = await ActorAsync(TeamRole.Clinician);

        Assert.Equal(HttpStatusCode.OK, (await PutHoursAsync(scene.Clinician.Token, scene, OfficeWeek)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PutHoursAsync(scene.Clinician.Token, scene, OfficeWeek, colleague.UserId)).StatusCode);
    }

    [Fact]
    public async Task Secretary_cannot_edit_hours()
    {
        var scene = await NewSceneAsync(withHours: false);

        Assert.Equal(HttpStatusCode.Forbidden, (await PutHoursAsync(scene.Secretary.Token, scene, OfficeWeek)).StatusCode);
    }

    [Fact]
    public async Task User_without_the_clinician_role_cannot_have_hours()
    {
        var scene = await NewSceneAsync(withHours: false);

        var response = await PutHoursAsync(scene.Admin.Token, scene, OfficeWeek, scene.Secretary.UserId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_ranges_answer_400_and_keep_the_old_hours()
    {
        var scene = await NewSceneAsync();

        var response = await PutHoursAsync(scene.Admin.Token, scene, [new(1, "10:00", "09:00")]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var read = await ReadAsync<WorkingHoursResponse>(await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/working-hours?unitId={scene.Unit}&clinicianId={scene.Clinician.UserId}", scene.Admin.Token));
        Assert.Equal(OfficeWeek.Length, read.Ranges.Count);
    }

    [Fact]
    public async Task Other_unit_than_the_active_one_answers_404()
    {
        var scene = await NewSceneAsync();
        var other = Database.UnitsOfA[1];

        var get = await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/working-hours?unitId={other}&clinicianId={scene.Clinician.UserId}", scene.Admin.Token);
        var put = await Client.SendAsync(HttpMethod.Put, "/api/scheduling/working-hours", scene.Admin.Token, new WorkingHoursRequest(other, scene.Clinician.UserId, OfficeWeek));

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
    }

    [Fact]
    public async Task Exceptions_are_created_listed_and_deleted_for_the_unit_and_for_a_clinician()
    {
        var scene = await NewSceneAsync();
        var date = UniqueFar(DayOfWeek.Wednesday);
        var holiday = await ReadAsync<ExceptionResponse>(
            await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", scene.Admin.Token, new ExceptionRequest(scene.Unit, null, date, null, null, "Holiday")),
            HttpStatusCode.Created);
        var dayOff = await ReadAsync<ExceptionResponse>(
            await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", scene.Clinician.Token, new ExceptionRequest(scene.Unit, scene.Clinician.UserId, date.AddDays(1), "09:00", "10:00", null)),
            HttpStatusCode.Created);

        var list = await ReadAsync<List<ExceptionResponse>>(await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/exceptions?unitId={scene.Unit}&clinicianId={scene.Clinician.UserId}&from={Day(date)}&to={Day(date.AddDays(2))}", scene.Secretary.Token));
        var removed = await Client.SendAsync(HttpMethod.Delete, $"/api/scheduling/exceptions/{dayOff.Id}", scene.Clinician.Token);
        var after = await ReadAsync<List<ExceptionResponse>>(await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/exceptions?unitId={scene.Unit}&from={Day(date)}&to={Day(date.AddDays(2))}", scene.Secretary.Token));

        Assert.Equal([holiday.Id, dayOff.Id], list.Select(e => e.Id));
        Assert.Equal(("09:00", "10:00"), (list[1].Start, list[1].End));
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal([holiday.Id], after.Select(e => e.Id));
    }

    [Fact]
    public async Task Unit_wide_exception_is_admin_only_and_clinician_exception_is_own_only()
    {
        var scene = await NewSceneAsync();
        var date = UniqueFar(DayOfWeek.Thursday);
        var colleague = await ActorAsync(TeamRole.Clinician);

        var unitWideByClinician = await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", scene.Clinician.Token, new ExceptionRequest(scene.Unit, null, date, null, null, null));
        var bySecretary = await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", scene.Secretary.Token, new ExceptionRequest(scene.Unit, scene.Clinician.UserId, date, null, null, null));
        var forColleague = await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", scene.Clinician.Token, new ExceptionRequest(scene.Unit, colleague.UserId, date, null, null, null));

        Assert.All([unitWideByClinician, bySecretary, forColleague], response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));
    }

    [Fact]
    public async Task Deleting_someone_elses_clinician_exception_is_forbidden()
    {
        var scene = await NewSceneAsync();
        var created = await ReadAsync<ExceptionResponse>(
            await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", scene.Clinician.Token, new ExceptionRequest(scene.Unit, scene.Clinician.UserId, Next(DayOfWeek.Friday), null, null, null)),
            HttpStatusCode.Created);
        var colleague = await ActorAsync(TeamRole.Clinician);

        var response = await Client.SendAsync(HttpMethod.Delete, $"/api/scheduling/exceptions/{created.Id}", colleague.Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Concurrent_hour_replacements_never_leave_duplicate_ranges()
    {
        var scene = await NewSceneAsync(withHours: false);

        var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => PutHoursAsync(scene.Admin.Token, scene, [new(1, "08:00", "12:00")])));

        Assert.All(results, response => Assert.Contains(response.StatusCode, OkOrConflict));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM scheduling.working_hours WHERE clinician_user_id = @c", ("c", scene.Clinician.UserId)));
    }
}
