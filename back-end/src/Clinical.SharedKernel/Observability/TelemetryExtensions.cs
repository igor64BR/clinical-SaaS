using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Clinical.SharedKernel.Observability;

public static class TelemetryExtensions
{
    public const string CorrelationIdHeader = "X-Correlation-Id";

    /// <summary>
    /// Traces, metrics and logs through OpenTelemetry. OTLP when <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> is set,
    /// console traces in Development otherwise. SQL parameter values are never recorded.
    /// </summary>
    public static TBuilder AddClinicalTelemetry<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        var useOtlp = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);
        var useConsole = !useOtlp && builder.Environment.IsDevelopment();

        builder.Logging.AddOpenTelemetry(options =>
        {
            options.IncludeFormattedMessage = true;
            options.IncludeScopes = true;
            if (useOtlp)
            {
                options.AddOtlpExporter();
            }
        });

        builder.Services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("clinical-api"))
            .WithTracing(tracing =>
            {
                tracing.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddSource("Npgsql");
                if (useOtlp)
                {
                    tracing.AddOtlpExporter();
                }
                else if (useConsole)
                {
                    tracing.AddConsoleExporter();
                }
            })
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation().AddRuntimeInstrumentation();
                if (useOtlp)
                {
                    metrics.AddOtlpExporter();
                }
            });

        return builder;
    }

    /// <summary>Echoes the request trace id as <c>X-Correlation-Id</c>.</summary>
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var traceId = Activity.Current?.TraceId.ToString() ?? ActivityTraceId.CreateRandom().ToString();
            context.Response.Headers[CorrelationIdHeader] = traceId;
            await next(context);
        });
}
