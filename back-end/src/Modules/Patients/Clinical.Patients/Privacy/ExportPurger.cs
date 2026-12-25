using Clinical.Audit.Contracts;
using Clinical.Patients.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Clinical.Patients.Privacy;

public sealed class ExportPurgeOptions
{
    public const string Section = "Privacy:ExportPurge";

    public bool Enabled { get; set; } = true;

    public int IntervalMinutes { get; set; } = 60;
}

/// <summary>
/// Empties the payload of expired export files, downloaded or not (LGPD: kept no longer than needed). Tenants come from a
/// SECURITY DEFINER function that returns ids only; each tenant is then purged as <c>clinical_app</c> under RLS.
/// </summary>
public sealed class ExportPurger(IServiceScopeFactory scopes, TimeProvider clock)
{
    public const string PurgedAction = "export_purged";

    /// <summary>Purges everything expired now. Returns the number of files emptied.</summary>
    public async Task<int> RunOnceAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        IReadOnlyList<Guid> tenants;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();
            tenants = await db.Database.SqlQuery<Guid>($"SELECT tenant_id AS \"Value\" FROM patients.expired_export_tenants({now})").ToListAsync(cancellationToken);
        }

        var purged = 0;
        foreach (var tenantId in tenants)
        {
            purged += await PurgeTenantAsync(tenantId, now, cancellationToken);
        }

        return purged;
    }

    private async Task<int> PurgeTenantAsync(Guid tenantId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();
        var audit = scope.ServiceProvider.GetRequiredService<IPatientChangeRecorder>();

        var expired = await db.DataExports.Where(e => e.ExpiresAt <= now && e.Payload.Length > 0).ToListAsync(cancellationToken);
        foreach (var export in expired)
        {
            export.Payload = [];
        }

        await db.SaveChangesAsync(cancellationToken);
        foreach (var patientId in expired.Select(e => e.PatientId).Distinct())
        {
            await audit.RecordAsync(new PatientChangeEntry(tenantId, null, null, patientId, PurgedAction, ["data_export"]), cancellationToken);
        }

        return expired.Count;
    }
}

/// <summary>Runs <see cref="ExportPurger"/> on a timer. Safe with several replicas: emptying twice is a no-op.</summary>
internal sealed partial class ExportPurgeService(ExportPurger purger, IOptions<ExportPurgeOptions> options, ILogger<ExportPurgeService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        // Short head start: the host (or the OpenAPI generator at build time) finishes starting before the first sweep.
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, options.Value.IntervalMinutes)));
        do
        {
            try
            {
                await purger.RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogCycleFailed(ex.GetType().Name);
            }
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Export purge cycle failed ({Error})")]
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
