using System.Collections.Concurrent;
using Clinical.Notifications.Email;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.IntegrationTests.Support;

/// <summary>Controllable clock shared by the API under test and the tests.</summary>
public sealed class TestClock : TimeProvider
{
    public TimeSpan Offset { get; set; }

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;
}

/// <summary>E-mail port double: records what was sent and can be told to fail like an unreachable SMTP server.</summary>
public sealed class RecordingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public bool Fail { get; set; }

    public IReadOnlyList<EmailMessage> Sent => [.. _sent];

    public IReadOnlyList<EmailMessage> To(string address) => [.. _sent.Where(message => message.To == address)];

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (Fail)
        {
            throw new InvalidOperationException("SMTP unavailable");
        }

        _sent.Enqueue(message);
        return Task.CompletedTask;
    }
}

/// <summary>The real API (as <c>clinical_app</c>) over a migrated Postgres with tenants A and B.</summary>
public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>Test proxy address trusted by <c>ForwardedHeaders:KnownProxies</c>.</summary>
    public const string TrustedProxy = "10.0.0.1";

    /// <summary>Test header that sets the TCP peer address (TestServer has none).</summary>
    public const string RemoteIpHeader = "X-Test-Remote-Ip";

    public const string SigningKey = "integration-test-signing-key-0123456789abcdef";

    public TenantDatabaseFixture Database { get; } = new();

    public TestClock Clock { get; } = new();

    public RecordingEmailSender Emails { get; } = new();

    public async ValueTask InitializeAsync() => await Database.InitializeAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await Database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Postgres", Database.ApiConnectionString);
        builder.UseSetting("ConnectionStrings:PostgresPlatform", Database.PlatformConnectionString);
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("RateLimiting:LoginPerMinute", "100000");
        builder.UseSetting("RateLimiting:PublicPagePerMinute", "100000");
        builder.UseSetting("RateLimiting:RefreshPerMinute", "100000");
        builder.UseSetting("RateLimiting:ForgotPerWindow", "100000");
        builder.UseSetting("RateLimiting:ForgotPerEmailWindow", "100000");
        builder.UseSetting("RateLimiting:ResetPerWindow", "100000");
        builder.UseSetting("RateLimiting:InvitationAcceptPerWindow", "100000");
        builder.UseSetting("ForwardedHeaders:KnownProxies:0", TrustedProxy);
        // Tests drive the dispatcher by hand so timing is deterministic.
        builder.UseSetting("Notifications:Dispatcher:Enabled", "false");
        builder.UseSetting("Privacy:ExportPurge:Enabled", "false");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            services.AddSingleton<IStartupFilter, RemoteIpStartupFilter>();
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}

/// <summary>Gives the in-memory server a peer address, taken from <see cref="ApiFixture.RemoteIpHeader"/>, before forwarded headers run.</summary>
internal sealed class RemoteIpStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, nextMiddleware) =>
        {
            if (System.Net.IPAddress.TryParse(context.Request.Headers[ApiFixture.RemoteIpHeader].ToString(), out var address))
            {
                context.Connection.RemoteIpAddress = address;
            }

            return nextMiddleware();
        });
        next(app);
    };
}

[CollectionDefinition(Name)]
public sealed class ApiTestGroup : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}

/// <summary>Same API as <see cref="ApiFixture"/> but with a 2 per minute login limit.</summary>
public sealed class LimitedApiFactory(ApiFixture inner) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Postgres", inner.Database.ApiConnectionString);
        builder.UseSetting("Jwt:SigningKey", ApiFixture.SigningKey);
        builder.UseSetting("RateLimiting:LoginPerMinute", "2");
        builder.UseSetting("Notifications:Dispatcher:Enabled", "false");
        builder.UseSetting("Privacy:ExportPurge:Enabled", "false");
    }
}

/// <summary>Same API with tight recovery and invitation limits (2 per window) and the recording e-mail port.</summary>
public sealed class TightLimitsApiFactory(ApiFixture inner) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Postgres", inner.Database.ApiConnectionString);
        builder.UseSetting("Jwt:SigningKey", ApiFixture.SigningKey);
        builder.UseSetting("RateLimiting:ForgotPerWindow", "2");
        builder.UseSetting("RateLimiting:ForgotPerEmailWindow", "2");
        builder.UseSetting("RateLimiting:ResetPerWindow", "2");
        builder.UseSetting("RateLimiting:InvitationAcceptPerWindow", "2");
        builder.UseSetting("Notifications:Dispatcher:Enabled", "false");
        builder.UseSetting("Privacy:ExportPurge:Enabled", "false");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(inner.Emails);
            services.AddSingleton<IStartupFilter, RemoteIpStartupFilter>();
        });
    }
}
