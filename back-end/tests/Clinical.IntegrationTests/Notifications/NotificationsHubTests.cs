using System.Net;
using System.Text.Json;
using System.Threading.Channels;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Notifications.Realtime;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace Clinical.IntegrationTests.Notifications;

/// <summary>Hub over the in-memory server: token in the query string, groups by account and unit, no cross-tenant delivery.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class NotificationsHubTests(ApiFixture api) : NotificationsTestBase(api)
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(1.5);

    private async Task<HubConnection> ConnectAsync(string token)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(
                new Uri(Api.Server.BaseAddress, NotificationsHub.Path),
                options =>
                {
                    options.Transports = HttpTransportType.WebSockets;
                    options.AccessTokenProvider = () => Task.FromResult<string?>(token);
                    options.HttpMessageHandlerFactory = _ => Api.Server.CreateHandler();
                    // Browsers cannot set headers on a WebSocket: the token travels in the query string.
                    options.WebSocketFactory = async (context, cancellationToken) =>
                    {
                        var separator = string.IsNullOrEmpty(context.Uri.Query) ? "?" : "&";
                        var uri = new Uri($"{context.Uri}{separator}access_token={Uri.EscapeDataString(token)}");
                        return await Api.Server.CreateWebSocketClient().ConnectAsync(uri, cancellationToken);
                    };
                })
            .Build();
        await connection.StartAsync(Ct);
        return connection;
    }

    private static Channel<JsonElement> Listen(HubConnection connection, string method)
    {
        var channel = Channel.CreateUnbounded<JsonElement>();
        connection.On<JsonElement>(method, message => channel.Writer.TryWrite(message));
        return channel;
    }

    private static async Task<JsonElement> NextAsync(Channel<JsonElement> channel)
    {
        using var timeout = new CancellationTokenSource(Wait);
        return await channel.Reader.ReadAsync(timeout.Token);
    }

    private static async Task<bool> SilentAsync(Channel<JsonElement> channel)
    {
        using var timeout = new CancellationTokenSource(Quiet);
        try
        {
            await channel.Reader.ReadAsync(timeout.Token);
            return false;
        }
        catch (OperationCanceledException)
        {
            return true;
        }
    }

    [Fact]
    public async Task Staff_of_the_unit_receive_agenda_changed_with_unit_and_date_only()
    {
        var (scene, _) = await NewSceneWithMailAsync();
        var start = At(UniqueFar(DayOfWeek.Monday), 9);
        await using var staff = await ConnectAsync(scene.Admin.Token);
        var events = Listen(staff, NotificationsHub.AgendaChangedMethod);

        await BookOkAsync(scene.Clinician.Token, scene, start);
        await DispatchAsync();

        var payload = await NextAsync(events);
        Assert.Equal(scene.Unit, payload.GetProperty("unitId").GetGuid());
        Assert.Equal(TimeZoneInfo.ConvertTime(start, Zone).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), payload.GetProperty("date").GetString());
        Assert.Equal(2, payload.EnumerateObject().Count());
    }

    [Fact]
    public async Task Staff_of_another_org_never_receive_the_event()
    {
        var (scene, _) = await NewSceneWithMailAsync();
        var outsider = await NewSceneAsync(TenantB);
        await using var other = await ConnectAsync(outsider.Admin.Token);
        var events = Listen(other, NotificationsHub.AgendaChangedMethod);

        await BookOkAsync(scene.Secretary.Token, scene, At(UniqueFar(DayOfWeek.Tuesday), 9));
        await DispatchAsync();

        Assert.True(await SilentAsync(events));
    }

    [Fact]
    public async Task Staff_of_another_unit_of_the_same_org_never_receive_the_event()
    {
        var (scene, _) = await NewSceneWithMailAsync();
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[1], Clinical.Identity.Contracts.TeamRole.Admin));
        await using var other = await ConnectAsync((await Client.LoginOkAsync(email)).AccessToken);
        var events = Listen(other, NotificationsHub.AgendaChangedMethod);

        await BookOkAsync(scene.Secretary.Token, scene, At(UniqueFar(DayOfWeek.Wednesday), 9));
        await DispatchAsync();

        Assert.True(await SilentAsync(events));
    }

    [Fact]
    public async Task Account_receives_notification_with_id_type_and_title_only_and_staff_do_not()
    {
        var (scene, _) = await NewSceneWithMailAsync();
        await LinkAccountAsync(scene.PatientId, scene.Secretary.UserId);
        await using var account = await ConnectAsync(scene.Secretary.Token);
        await using var bystander = await ConnectAsync(scene.Admin.Token);
        var mine = Listen(account, NotificationsHub.NotificationMethod);
        var theirs = Listen(bystander, NotificationsHub.NotificationMethod);

        await EnqueueAsync(TenantA, Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, DateTimeOffset.UtcNow.AddDays(14)));
        await DispatchAsync();

        var payload = await NextAsync(mine);
        Assert.Equal("appointment.created", payload.GetProperty("type").GetString());
        Assert.Equal("Consulta agendada", payload.GetProperty("title").GetString());
        Assert.Equal(3, payload.EnumerateObject().Count());
        Assert.True(await SilentAsync(theirs));
    }

    [Fact]
    public async Task Connection_without_a_token_is_refused()
    {
        var response = await Client.PostAsync($"{NotificationsHub.Path}/negotiate?negotiateVersion=1", null, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_in_the_query_string_is_accepted_on_the_hub_path()
    {
        var actor = await ActorAsync(Clinical.Identity.Contracts.TeamRole.Secretary);

        var response = await Client.PostAsync($"{NotificationsHub.Path}/negotiate?negotiateVersion=1&access_token={actor.Token}", null, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Token_in_the_query_string_is_ignored_outside_the_hub_path()
    {
        var actor = await ActorAsync(Clinical.Identity.Contracts.TeamRole.Secretary);

        var response = await Client.GetAsync($"/api/notifications?access_token={actor.Token}", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Patient_account_joins_only_its_account_group_never_the_unit_group()
    {
        var (tenant, unit, user) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var groups = new RecordingGroups();
        var hub = NewHub(PrincipalOf(user, tenant, unit), groups, false);

        await hub.OnConnectedAsync();

        Assert.Equal([NotificationsHub.AccountGroup(user)], groups.Joined);
    }

    [Fact]
    public async Task Staff_account_joins_account_and_unit_groups()
    {
        var (tenant, unit, user) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var groups = new RecordingGroups();
        var hub = NewHub(PrincipalOf(user, tenant, unit), groups, true);

        await hub.OnConnectedAsync();

        Assert.Equal([NotificationsHub.AccountGroup(user), NotificationsHub.UnitGroup(tenant, unit)], groups.Joined);
    }

    [Fact]
    public async Task Staff_of_tenant_B_never_joins_a_unit_group_of_tenant_A()
    {
        var (unitOfA, user) = (Guid.NewGuid(), Guid.NewGuid());
        var groups = new RecordingGroups();
        var hub = NewHub(PrincipalOf(user, TenantB, unitOfA), groups, true);

        await hub.OnConnectedAsync();

        Assert.DoesNotContain(NotificationsHub.UnitGroup(TenantA, unitOfA), groups.Joined);
        Assert.Contains(NotificationsHub.UnitGroup(TenantB, unitOfA), groups.Joined);
    }

    private static System.Security.Claims.ClaimsPrincipal PrincipalOf(Guid user, Guid tenant, Guid unit) =>
        new(new System.Security.Claims.ClaimsIdentity(
            [new("sub", user.ToString()), new("tid", tenant.ToString()), new("uid", unit.ToString())],
            "test"));

    private static NotificationsHub NewHub(System.Security.Claims.ClaimsPrincipal principal, RecordingGroups groups, bool isStaff) =>
        new(new FakeDirectory(isStaff)) { Context = new FakeContext(principal), Groups = groups };

    private sealed class FakeDirectory(bool isStaff) : Clinical.Identity.Contracts.IMembershipDirectory
    {
        public Task<bool> HasRoleAsync(Guid tenantId, Guid unitId, Guid userId, Clinical.Identity.Contracts.TeamRole role, CancellationToken cancellationToken) =>
            Task.FromResult(isStaff && role == Clinical.Identity.Contracts.TeamRole.Secretary);

        public Task<IReadOnlyList<Clinical.Identity.Contracts.UnitMember>> ListByRoleAsync(Guid tenantId, Guid unitId, Clinical.Identity.Contracts.TeamRole role, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Clinical.Identity.Contracts.UnitMember>>([]);

        public Task<IReadOnlyDictionary<Guid, string>> FindNamesAsync(Guid tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string>());

        public Task<IReadOnlyList<Clinical.Identity.Contracts.UnitRole>> FindRolesAsync(Guid tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Clinical.Identity.Contracts.UnitRole>>([]);
    }

    private sealed class RecordingGroups : Microsoft.AspNetCore.SignalR.IGroupManager
    {
        public List<string> Joined { get; } = [];

        public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
        {
            Joined.Add(groupName);
            return Task.CompletedTask;
        }

        public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeContext(System.Security.Claims.ClaimsPrincipal user) : Microsoft.AspNetCore.SignalR.HubCallerContext
    {
        public override string ConnectionId => "test";

        public override string? UserIdentifier => null;

        public override System.Security.Claims.ClaimsPrincipal? User => user;

        public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();

        public override Microsoft.AspNetCore.Http.Features.IFeatureCollection Features { get; } = new Microsoft.AspNetCore.Http.Features.FeatureCollection();

        public override CancellationToken ConnectionAborted => CancellationToken.None;

        public override void Abort()
        {
        }
    }
}
