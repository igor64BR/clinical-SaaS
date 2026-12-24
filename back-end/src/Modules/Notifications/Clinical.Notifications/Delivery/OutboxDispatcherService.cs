using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Clinical.Notifications.Delivery;

/// <summary>Background loop of the monolith (RNF-ARQ-08). Safe with several replicas: the dispatcher locks rows with SKIP LOCKED.</summary>
internal sealed partial class OutboxDispatcherService(OutboxDispatcher dispatcher, IOptions<DispatcherOptions> options, ILogger<OutboxDispatcherService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        var delay = TimeSpan.FromSeconds(Math.Max(1, options.Value.PollSeconds));
        using var timer = new PeriodicTimer(delay);
        do
        {
            try
            {
                await dispatcher.RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogCycleFailed(ex.GetType().Name);
            }
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox dispatch cycle failed ({Error})")]
    private partial void LogCycleFailed(string error);

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken token)
    {
        try
        {
            return await timer.WaitForNextTickAsync(token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
