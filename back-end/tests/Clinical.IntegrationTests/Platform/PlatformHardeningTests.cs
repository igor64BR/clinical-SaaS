using System.Net;
using System.Text.Json;
using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Platform;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Clinical.IntegrationTests.Platform;

/// <summary>Hardening of the platform admin path: least privilege role, reason in the body, fail-closed audit.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class PlatformHardeningTests(ApiFixture api) : PlatformTestBase(api)
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private const string Reason = "Chamado 9917: usuario sem acesso a unidade";

    /// <summary>The only table-level grants the platform role may hold: what the platform views read.</summary>
    private static readonly string[] AllowedTableGrants =
    [
        "audit.access_denied_events:SELECT",
        "audit.platform_access_events:SELECT",
        "identity.unit_memberships:SELECT",
        "organizations.tenants:SELECT",
        "organizations.units:SELECT",
        "platform.audit_events_v:SELECT",
        "platform.organizations_v:SELECT",
        "platform.overview_v:SELECT",
        "platform.support_team_v:SELECT",
        "platform.support_units_v:SELECT",
    ];

    private static readonly string[] AllowedColumnGrants =
    [
        "identity.users.email:SELECT",
        "identity.users.full_name:SELECT",
        "identity.users.id:SELECT",
        "payments.payments.recorded_at:SELECT",
        "scheduling.appointments.starts_at:SELECT",
    ];

    [Fact]
    public async Task Platform_role_holds_exactly_the_grants_the_views_need()
    {
        var tables = await ListAsync(
            "SELECT table_schema || '.' || table_name || ':' || privilege_type FROM information_schema.role_table_grants WHERE grantee = 'clinical_platform'");
        var columns = await ListAsync(
            "SELECT table_schema || '.' || table_name || '.' || column_name || ':' || privilege_type FROM information_schema.column_privileges WHERE grantee = 'clinical_platform' AND (table_schema, table_name) NOT IN (SELECT table_schema, table_name FROM information_schema.role_table_grants WHERE grantee = 'clinical_platform')");

        Assert.Equal(AllowedTableGrants, tables);
        Assert.Equal(AllowedColumnGrants, columns);
    }

    [Theory]
    [InlineData("SELECT password_hash FROM identity.users")]
    [InlineData("SELECT security_stamp FROM identity.users")]
    [InlineData("SELECT concurrency_stamp FROM identity.users")]
    [InlineData("SELECT * FROM identity.users")]
    [InlineData("SELECT count(*) FROM catalog.services")]
    [InlineData("SELECT count(*) FROM scheduling.working_hours")]
    [InlineData("SELECT count(*) FROM payments.charges")]
    [InlineData("SELECT patient_id FROM scheduling.appointments")]
    public async Task Platform_role_is_denied_secrets_and_unrelated_tables(string sql)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.PlatformConnectionString);
        await using var command = new NpgsqlCommand(sql, connection);

        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteScalarAsync(Ct));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Theory]
    [InlineData("platform.organizations_v")]
    [InlineData("platform.audit_events_v")]
    [InlineData("platform.support_units_v")]
    [InlineData("platform.support_team_v")]
    [InlineData("platform.overview_v")]
    public async Task Platform_role_still_reads_every_view(string view)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.PlatformConnectionString);
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {view}", connection);

        Assert.True((long)(await command.ExecuteScalarAsync(Ct))! >= 0);
    }

    [Fact]
    public async Task Support_of_one_organization_never_shows_the_other_in_either_direction()
    {
        var token = await SuperAdminTokenAsync();
        var (teamA, _) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Clinician));
        var (teamB, _) = await NewUserAsync(false, (TenantB, Database.UnitsOfB[0], TeamRole.Clinician));

        var ofA = await SupportAsync(token, TenantA);
        var ofB = await SupportAsync(token, TenantB);

        Assert.Contains(ofA.Team, member => member.UserId == teamA);
        Assert.DoesNotContain(ofA.Team, member => member.UserId == teamB);
        Assert.DoesNotContain(ofA.Units, unit => Database.UnitsOfB.Contains(unit.Id));
        Assert.Contains(ofB.Team, member => member.UserId == teamB);
        Assert.DoesNotContain(ofB.Team, member => member.UserId == teamA);
        Assert.DoesNotContain(ofB.Units, unit => Database.UnitsOfA.Contains(unit.Id));
    }

    [Fact]
    public async Task Support_answers_404_for_an_unknown_organization_without_data()
    {
        var token = await SuperAdminTokenAsync();

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{Guid.NewGuid()}/support", token, new { reason = Reason });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Support_reason_in_the_query_string_is_not_a_route_and_is_never_stored()
    {
        var token = await SuperAdminTokenAsync();
        const string leaked = "Motivo vazado na URL 5530";

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/platform/organizations/{TenantA}/support?reason={Uri.EscapeDataString(leaked)}", token);

        Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed, $"answered {response.StatusCode}");
        Assert.DoesNotContain("\"team\"", await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM audit.platform_access_events WHERE reason = @r OR route LIKE '%5530%'", ("r", leaked)));
    }

    [Fact]
    public async Task Support_reason_never_reaches_the_logs_or_the_audited_route()
    {
        var logs = new CapturingLoggerProvider();
        using var factory = Api.WithWebHostBuilder(host => host.ConfigureLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Trace);
            logging.AddProvider(logs);
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var (_, email) = await NewUserAsync(isPlatformAdmin: true);
        var token = (await client.LoginOkAsync(email)).AccessToken;
        const string secret = "Cliente reclamou de cobranca 7781";

        var response = await client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{TenantA}/support", token, new { reason = secret });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty(logs.Lines);
        Assert.DoesNotContain(logs.Lines, line => line.Contains("7781", StringComparison.Ordinal) || line.Contains(secret, StringComparison.Ordinal));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM audit.platform_access_events WHERE route LIKE '%7781%' OR action LIKE '%7781%'"));
        Assert.Equal(secret, await ScalarAsync<string>("SELECT reason FROM audit.platform_access_events WHERE reason = @r LIMIT 1", ("r", secret)));
    }

    [Fact]
    public async Task Failure_to_write_the_audit_fails_the_request_and_returns_no_data()
    {
        using var factory = Api.WithWebHostBuilder(host => host.ConfigureServices(services =>
        {
            services.RemoveAll<IPlatformAccessRecorder>();
            services.AddScoped<IPlatformAccessRecorder, FailingRecorder>();
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var (_, email) = await NewUserAsync(isPlatformAdmin: true);
        var token = (await client.LoginOkAsync(email)).AccessToken;

        foreach (var (method, url, body) in new (HttpMethod, string, object?)[]
        {
            (HttpMethod.Get, "/api/platform/organizations", null),
            (HttpMethod.Get, $"/api/platform/organizations/{TenantA}", null),
            (HttpMethod.Get, "/api/platform/overview", null),
            (HttpMethod.Post, $"/api/platform/organizations/{TenantA}/support", new { reason = Reason }),
        })
        {
            var response = await client.SendAsync(method, url, token, body);
            var content = await response.Content.ReadAsStringAsync(Ct);

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.DoesNotContain("tenant-a", content, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Tenant A", content, StringComparison.Ordinal);
            Assert.DoesNotContain("email", content, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("activeOrganizations", content, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Failure_to_audit_a_write_rolls_the_write_back()
    {
        var superToken = await SuperAdminTokenAsync();
        var created = await CreateOrganizationAsync(superToken);
        using var factory = Api.WithWebHostBuilder(host => host.ConfigureServices(services =>
        {
            services.RemoveAll<IPlatformAccessRecorder>();
            services.AddScoped<IPlatformAccessRecorder, FailingRecorder>();
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var (_, email) = await NewUserAsync(isPlatformAdmin: true);
        var token = (await client.LoginOkAsync(email)).AccessToken;
        var slug = $"rb-{Guid.NewGuid():N}"[..20];

        var suspend = await client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{created.Id}/suspend", token, new { reason = "Inadimplencia reiterada" });
        var create = await client.SendAsync(HttpMethod.Post, "/api/platform/organizations/", token, NewOrganization(slug: slug));

        Assert.Equal(HttpStatusCode.InternalServerError, suspend.StatusCode);
        Assert.Equal(HttpStatusCode.InternalServerError, create.StatusCode);
        Assert.Equal("active", await ScalarAsync<string>("SELECT status FROM organizations.tenants WHERE id = @id", ("id", created.Id)));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM organizations.tenants WHERE slug = @s", ("s", slug)));
    }

    [Fact]
    public async Task Successful_write_is_audited_once_in_its_transaction()
    {
        var superToken = await SuperAdminTokenAsync();
        var created = await CreateOrganizationAsync(superToken);

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{created.Id}/suspend", superToken, new { reason = "Inadimplencia reiterada" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(
            "success:204:Inadimplencia reiterada",
            await ScalarAsync<string>(
                "SELECT string_agg(result || ':' || status_code || ':' || reason, ',') FROM audit.platform_access_events WHERE target_tenant_id = @t AND route LIKE '%suspend'",
                ("t", created.Id)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.platform_access_events WHERE target_tenant_id = @t AND method = 'POST' AND route = '/api/platform/organizations'", ("t", created.Id)));
    }

    [Fact]
    public async Task Oversized_platform_response_fails_closed_without_data()
    {
        using var factory = Api.WithWebHostBuilder(host => host.ConfigureServices(services =>
            services.AddTransient<Microsoft.AspNetCore.Hosting.IStartupFilter, OversizedPlatformRoute>()));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var (userId, email) = await NewUserAsync(isPlatformAdmin: true);
        var token = (await client.LoginOkAsync(email)).AccessToken;

        var response = await client.SendAsync(HttpMethod.Post, OversizedPlatformRoute.Path, token, new { });
        var content = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("xxxx", content, StringComparison.Ordinal);
        Assert.Contains("may have been applied", content, StringComparison.Ordinal);
        Assert.Equal("error:500", await ScalarAsync<string>("SELECT string_agg(result || ':' || status_code, ',') FROM audit.platform_access_events WHERE actor_user_id = @u", ("u", userId)));
    }

    /// <summary>Terminal handler after the endpoints: still inside the platform audit middleware.</summary>
    private sealed class OversizedPlatformRoute : Microsoft.AspNetCore.Hosting.IStartupFilter
    {
        public const string Path = "/api/platform/test-oversized";

        public Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> Configure(Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Run(async context =>
            {
                if (context.Request.Path != Path)
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }

                var chunk = System.Text.Encoding.ASCII.GetBytes(new string('x', 64 * 1024));
                for (var i = 0; i < 40; i++)
                {
                    await context.Response.Body.WriteAsync(chunk);
                }
            });
        };
    }

    [Fact]
    public void Ef_sensitive_data_logging_is_off()
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Clinical.Organizations.Persistence.OrganizationsDbContext>();
        var options = db.GetService<Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptions>()
            .FindExtension<Microsoft.EntityFrameworkCore.Infrastructure.CoreOptionsExtension>();
        Assert.False(options?.IsSensitiveDataLoggingEnabled ?? false);
    }

    [Fact]
    public async Task Suspended_organization_401_on_platform_routes_is_audited()
    {
        var superToken = await SuperAdminTokenAsync();
        var created = await CreateOrganizationAsync(superToken);
        var unit = await IdentityTestData.InsertUnitAsync(Database, created.Id, "Unidade Suspensa");
        var (userId, email) = await NewUserAsync(false, (created.Id, unit, TeamRole.Admin));
        var token = (await Client.LoginOkAsync(email)).AccessToken;
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await Client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{created.Id}/suspend", superToken, new { reason = "Inadimplencia reiterada" })).StatusCode);

        var response = await Client.SendAsync(HttpMethod.Get, "/api/platform/overview", token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(
            "denied:401:GET /api/platform/overview",
            await ScalarAsync<string>("SELECT result || ':' || status_code || ':' || action FROM audit.platform_access_events WHERE actor_user_id = @u", ("u", userId)));
    }

    private async Task<SupportOrganizationResponse> SupportAsync(string token, Guid tenant)
    {
        var response = await Client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{tenant}/support", token, new { reason = Reason });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonSerializer.Deserialize<SupportOrganizationResponse>(await response.Content.ReadAsStringAsync(Ct), Web)!;
    }

    private async Task<string[]> ListAsync(string sql)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var rows = new List<string>();
        while (await reader.ReadAsync(Ct))
        {
            rows.Add(reader.GetString(0));
        }

        return [.. rows.Order(StringComparer.Ordinal)];
    }

    private sealed class FailingRecorder : IPlatformAccessRecorder
    {
        public Task RecordAsync(PlatformAccessEntry entry, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Audit store unavailable");

        public Task RecordAsync(System.Data.Common.DbTransaction transaction, PlatformAccessEntry entry, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Audit store unavailable");
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly System.Collections.Concurrent.ConcurrentQueue<string> _lines = new();

        public IReadOnlyList<string> Lines => [.. _lines];

        public ILogger CreateLogger(string categoryName) => new Capture(categoryName, _lines);

        public void Dispose()
        {
        }

        private sealed class Capture(string category, System.Collections.Concurrent.ConcurrentQueue<string> lines) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                var text = $"{category}: {formatter(state, exception)}";
                if (state is IEnumerable<KeyValuePair<string, object?>> values)
                {
                    text += " " + string.Join(' ', values.Select(pair => $"{pair.Key}={pair.Value}"));
                }

                lines.Enqueue(text + exception);
            }
        }
    }
}
