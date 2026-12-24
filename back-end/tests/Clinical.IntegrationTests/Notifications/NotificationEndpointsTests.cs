using System.Net;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Notifications;

namespace Clinical.IntegrationTests.Notifications;

/// <summary>History, unread counter and read marks. Every call sees only the caller's own notifications.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class NotificationEndpointsTests(ApiFixture api) : NotificationsTestBase(api)
{
    private async Task<Scene> SceneWithNotificationsAsync(int count, Guid? tenant = null)
    {
        var tenantId = tenant ?? TenantA;
        var scene = await NewSceneAsync(tenantId);
        await LinkAccountAsync(scene.PatientId, scene.Secretary.UserId);
        for (var i = 0; i < count; i++)
        {
            await EnqueueAsync(tenantId, Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, DateTimeOffset.UtcNow.AddDays(14 + i)));
        }

        await DispatchAsync();
        return scene;
    }

    [Fact]
    public async Task Lists_only_the_own_notifications_newest_first()
    {
        var scene = await SceneWithNotificationsAsync(3);

        var page = await GetAsync<NotificationPageResponse>(scene.Secretary.Token, "/api/notifications");
        var other = await GetAsync<NotificationPageResponse>(scene.Admin.Token, "/api/notifications");

        Assert.Equal(3, page.Total);
        Assert.Equal(3, page.Items.Count);
        Assert.All(page.Items, item => Assert.False(item.IsRead));
        Assert.Equal(page.Items.OrderByDescending(item => item.CreatedAt).Select(item => item.Id), page.Items.Select(item => item.Id));
        Assert.Equal("Consulta agendada", page.Items[0].Title);
        Assert.Equal(0, other.Total);
    }

    [Fact]
    public async Task Pages_through_the_history()
    {
        var scene = await SceneWithNotificationsAsync(3);

        var first = await GetAsync<NotificationPageResponse>(scene.Secretary.Token, "/api/notifications?page=1&pageSize=2");
        var second = await GetAsync<NotificationPageResponse>(scene.Secretary.Token, "/api/notifications?page=2&pageSize=2");

        Assert.Equal((2, 1, 3), (first.Items.Count, second.Items.Count, first.Total));
        Assert.Empty(first.Items.Select(item => item.Id).Intersect(second.Items.Select(item => item.Id)));
    }

    [Fact]
    public async Task Marking_one_as_read_lowers_the_counter_and_is_idempotent()
    {
        var scene = await SceneWithNotificationsAsync(2);
        var page = await GetAsync<NotificationPageResponse>(scene.Secretary.Token, "/api/notifications");

        var first = await PostAsync(scene.Secretary.Token, $"/api/notifications/{page.Items[0].Id}/read");
        var again = await PostAsync(scene.Secretary.Token, $"/api/notifications/{page.Items[0].Id}/read");

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (first.StatusCode, again.StatusCode));
        Assert.Equal(1, (await GetAsync<UnreadCountResponse>(scene.Secretary.Token, "/api/notifications/unread-count")).Count);
        Assert.Equal(1, (await GetAsync<NotificationPageResponse>(scene.Secretary.Token, "/api/notifications")).Items.Count(item => item.IsRead));
    }

    [Fact]
    public async Task Read_all_zeroes_the_counter()
    {
        var scene = await SceneWithNotificationsAsync(3);
        Assert.Equal(3, (await GetAsync<UnreadCountResponse>(scene.Secretary.Token, "/api/notifications/unread-count")).Count);

        var response = await PostAsync(scene.Secretary.Token, "/api/notifications/read-all");

        Assert.Equal(3, (await ReadAsync<ReadAllResponse>(response)).Updated);
        Assert.Equal(0, (await GetAsync<UnreadCountResponse>(scene.Secretary.Token, "/api/notifications/unread-count")).Count);
    }

    [Fact]
    public async Task Read_all_of_one_account_does_not_touch_another()
    {
        var scene = await SceneWithNotificationsAsync(2);

        await PostAsync(scene.Admin.Token, "/api/notifications/read-all");

        Assert.Equal(2, (await GetAsync<UnreadCountResponse>(scene.Secretary.Token, "/api/notifications/unread-count")).Count);
    }

    [Fact]
    public async Task Marking_a_notification_of_another_account_answers_404_and_changes_nothing()
    {
        var scene = await SceneWithNotificationsAsync(1);
        var id = (await GetAsync<NotificationPageResponse>(scene.Secretary.Token, "/api/notifications")).Items[0].Id;

        var response = await PostAsync(scene.Admin.Token, $"/api/notifications/{id}/read");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(1, (await GetAsync<UnreadCountResponse>(scene.Secretary.Token, "/api/notifications/unread-count")).Count);
    }

    [Theory]
    [InlineData("GET", "/api/notifications")]
    [InlineData("GET", "/api/notifications/unread-count")]
    [InlineData("POST", "/api/notifications/read-all")]
    public async Task Anonymous_calls_are_rejected(string method, string url)
    {
        var response = await Client.SendAsync(new HttpMethod(method), url, null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(TeamRole.Secretary)]
    [InlineData(TeamRole.Clinician)]
    [InlineData(TeamRole.Admin)]
    public async Task Every_team_role_may_read_its_own_history(TeamRole role)
    {
        var actor = await ActorAsync(role);

        var response = await Client.SendAsync(HttpMethod.Get, "/api/notifications", actor.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
