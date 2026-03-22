using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace PicPaySimplificado.Api.Configurations;

/// <summary>
/// Isolado do Program.cs para que, com observabilidade desligada (Kind/Docker Desktop),
/// os assemblies OpenTelemetry não sejam carregados na JIT do entrypoint — evita SIGSEGV (139).
/// </summary>
internal static class OpenTelemetryBootstrap
{
    public static void Register(WebApplicationBuilder builder, string serviceName, string serviceEnvironment)
    {
        const string serviceVersion = "1.0.0";
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(serviceName: serviceName, serviceVersion: serviceVersion)
                .AddAttributes(new Dictionary<string, object> { ["deployment.environment"] = serviceEnvironment }))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddEntityFrameworkCoreInstrumentation())
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddPrometheusExporter());
    }

    public static void MapPrometheus(WebApplication app) =>
        app.MapPrometheusScrapingEndpoint("/metrics");
}
