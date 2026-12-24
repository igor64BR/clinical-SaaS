using System.Net;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Notifications;

namespace Clinical.IntegrationTests.Notifications;

/// <summary>Tenant A x B on every notification endpoint (D-89). B owns the data, A attacks.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class NotificationsIsolationTests(ApiFixture api) : NotificationsTestBase(api)
{
    private sealed record Pair(Scene Victim, Scene Attacker);

    private async Task<(Guid Id, Pair Pair)> ArrangeAsync()
    {
        var victim = await NewSceneAsync(TenantB);
        var attacker = await NewSceneAsync(TenantA);
        await LinkAccountAsync(victim.PatientId, victim.Secretary.UserId);
        await EnqueueAsync(TenantB, Created(victim.PatientId, victim.Unit, victim.Clinician.UserId, DateTimeOffset.UtcNow.AddDays(14)));
        await DispatchAsync();
        var id = (await GetAsync<NotificationPageResponse>(victim.Secretary.Token, "/api/notifications")).Items[0].Id;
        return (id, new Pair(victim, attacker));
    }

    [Fact]
    public async Task Marking_a_notification_of_another_org_as_read_answers_404()
    {
        var (id, pair) = await ArrangeAsync();

        var response = await PostAsync(pair.Attacker.Admin.Token, $"/api/notifications/{id}/read");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(1, (await GetAsync<UnreadCountResponse>(pair.Victim.Secretary.Token, "/api/notifications/unread-count")).Count);
    }

    [Fact]
    public async Task Lists_and_counters_of_the_two_orgs_stay_disjoint()
    {
        var (id, pair) = await ArrangeAsync();
        var attackerAccount = pair.Attacker.Secretary;
        await LinkAccountAsync(pair.Attacker.PatientId, attackerAccount.UserId);
        await EnqueueAsync(TenantA, Created(pair.Attacker.PatientId, pair.Attacker.Unit, pair.Attacker.Clinician.UserId, DateTimeOffset.UtcNow.AddDays(15)));
        await DispatchAsync();

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant =>
            {
                var actor = tenant == TenantA ? attackerAccount : pair.Victim.Secretary;
                return (await GetAsync<NotificationPageResponse>(actor.Token, "/api/notifications")).Items.Select(item => item.Id).ToList();
            },
            TenantA,
            await IdsOfAsync(pair.Attacker.Secretary.UserId),
            TenantB,
            [id]);
    }

    [Fact]
    public async Task Read_all_in_one_org_never_marks_the_other_org()
    {
        var (_, pair) = await ArrangeAsync();

        await PostAsync(pair.Attacker.Secretary.Token, "/api/notifications/read-all");

        Assert.Equal(1, (await GetAsync<UnreadCountResponse>(pair.Victim.Secretary.Token, "/api/notifications/unread-count")).Count);
    }

    private async Task<List<Guid>> IdsOfAsync(Guid user)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new Npgsql.NpgsqlCommand("SELECT id FROM notifications.user_notifications WHERE user_id = @u", connection);
        command.Parameters.AddWithValue("u", user);
        var ids = new List<Guid>();
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            ids.Add(reader.GetGuid(0));
        }

        return ids;
    }
}
