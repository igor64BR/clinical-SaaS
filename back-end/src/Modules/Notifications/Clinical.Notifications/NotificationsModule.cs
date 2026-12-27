using Clinical.Identity.Contracts;
using Clinical.Notifications.Contracts;
using Clinical.Notifications.Delivery;
using Clinical.Notifications.Email;
using Clinical.Notifications.Persistence;
using Clinical.Notifications.Realtime;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Clinical.Notifications;

/// <summary>NOT module.</summary>
public static class NotificationsModule
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(new ModuleDescriptor("NOT", IsSpecialty: false));
        services.AddModuleDbContext<NotificationsDbContext>(NotificationsDbContext.SchemaName);
        services.TryAddSingleton(TimeProvider.System);
        services.AddOptions<SmtpOptions>().Bind(configuration.GetSection(SmtpOptions.Section));
        services.AddOptions<DispatcherOptions>().Bind(configuration.GetSection(DispatcherOptions.Section));
        services.TryAddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<INotificationOutbox, SqlNotificationOutbox>();
        services.AddSingleton<IAccountMailer, AccountMailer>();
        services.AddSingleton<OutboxDispatcher>();
        services.AddHostedService<OutboxDispatcherService>();
        services.AddSingleton<IRealtimePublisher, SignalRRealtimePublisher>();

        var signalR = services.AddSignalR();
        if (configuration.GetConnectionString("Redis") is { Length: > 0 } redis)
        {
            // Backplane so every replica of the Container App reaches every connected client.
            signalR.AddStackExchangeRedis(redis, options => options.Configuration.ChannelPrefix = RedisChannel.Literal("clinical"));
        }

        // Browsers cannot set headers on WebSocket/SSE: the hub takes the token from the query string, on its own path only.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme).PostConfigure(bearer =>
        {
            bearer.Events ??= new JwtBearerEvents();
            var previous = bearer.Events.OnMessageReceived;
            bearer.Events.OnMessageReceived = async context =>
            {
                if (previous is not null)
                {
                    await previous(context);
                }

                if (string.IsNullOrEmpty(context.Token)
                    && context.HttpContext.Request.Path.StartsWithSegments(NotificationsHub.Path)
                    && context.Request.Query["access_token"] is { Count: > 0 } token)
                {
                    context.Token = token;
                }
            };
        });
        return services;
    }

    public static IEndpointRouteBuilder MapNotificationsHub(this IEndpointRouteBuilder routes)
    {
        routes.MapHub<NotificationsHub>(NotificationsHub.Path).RequirePermission(Permissions.NotificationsRead);
        return routes;
    }
}
