using Estoka.Application.Common;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Estoka.Web.Infrastructure;

internal static class TelemetrySetup
{
    /// <summary>
    /// OpenTelemetry: traces (HTTP, database through Npgsql and use cases), metrics (ASP.NET Core, runtime and business) and logs.
    /// OTLP export only turns on when OTEL_EXPORTER_OTLP_ENDPOINT is set (e.g. Grafana Cloud, Honeycomb,
    /// local Jaeger/Aspire Dashboard) — without it, nothing is sent and the cost is negligible.
    /// </summary>
    public static WebApplicationBuilder AddEstokaTelemetry(this WebApplicationBuilder builder)
    {
        var otlpEnabled = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);
        var version = typeof(TelemetrySetup).Assembly.GetName().Version?.ToString() ?? "1.0.0";

        var otel = builder.Services.AddOpenTelemetry()
            .ConfigureResource(r => r
                .AddService(serviceName: builder.Configuration["OTEL_SERVICE_NAME"] ?? "estoka", serviceVersion: version)
                .AddAttributes([new("deployment.environment", builder.Environment.EnvironmentName)]))
            .WithTracing(tracing => tracing
                .AddSource(EstokaTelemetry.Name)
                .AddAspNetCoreInstrumentation(o => o.Filter = ctx =>
                    !ctx.Request.Path.StartsWithSegments("/health") && !ctx.Request.Path.StartsWithSegments("/_framework")
                    && !ctx.Request.Path.StartsWithSegments("/_content"))
                .AddHttpClientInstrumentation()
                .AddNpgsql())
            .WithMetrics(metrics => metrics
                .AddMeter(EstokaTelemetry.Name)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation());

        if (otlpEnabled)
        {
            builder.Logging.AddOpenTelemetry(o =>
            {
                o.IncludeFormattedMessage = true;
                o.IncludeScopes = true;
            });
            otel.UseOtlpExporter();
        }

        return builder;
    }
}
