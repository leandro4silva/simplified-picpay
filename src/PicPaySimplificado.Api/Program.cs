using System.Net.Sockets;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PicPaySimplificado.Api.ApiModels.Response;
using PicPaySimplificado.Api.Configurations;
using PicPaySimplificado.Api.Filters;
using PicPaySimplificado.Infra.Data.EF;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("secret.json", optional: true, reloadOnChange: true);
builder.Configuration.AddUserSecrets<Program>(optional: true);
builder.Configuration.AddEnvironmentVariables();

var observabilityDisabled = ObservabilityFlags.IsDisabled(builder.Configuration);

builder.Logging.ClearProviders();

if (observabilityDisabled)
{
    builder.Logging.AddSimpleConsole(options => { options.SingleLine = true; });
}
else
{
    builder.Logging.AddJsonConsole();
}

var serviceName = builder.Configuration["OpenTelemetry:ServiceName"] ?? "picpay-simplificado-api";
var serviceEnvironment = builder.Configuration["OpenTelemetry:Environment"] ?? builder.Environment.EnvironmentName;

builder.Services.AddHealthChecks()
    .AddDbContextCheck<PicPaySimplificadoDbContext>("postgres");

if (!observabilityDisabled)
{
    OpenTelemetryBootstrap.Register(builder, serviceName, serviceEnvironment);
}

builder.Services.AddControllers(options => options.Filters.Add<ApiGlobalExceptionFilter>());
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var messages = context.ModelState
            .Where(x => x.Value?.Errors.Count > 0)
            .SelectMany(x => x.Value!.Errors.Select(e =>
                string.IsNullOrEmpty(e.ErrorMessage)
                    ? e.Exception?.Message ?? string.Empty
                    : e.ErrorMessage))
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .ToList();
        var texto = messages.Count > 0 ? string.Join("; ", messages) : "Requisição inválida.";
        return new BadRequestObjectResult(new ApiErrorResponse(texto));
    };
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddPicPayDependencies(builder.Configuration, builder.Environment);

var app = builder.Build();

var swaggerEnabled = app.Environment.IsDevelopment()
    || app.Configuration.GetValue<bool>("Swagger:Enabled");

if (swaggerEnabled)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");
if (!observabilityDisabled)
{
    OpenTelemetryBootstrap.MapPrometheus(app);
}

var skipMigrate = string.Equals(
    Environment.GetEnvironmentVariable("PICPAY_SKIP_DATABASE_MIGRATE"),
    "true",
    StringComparison.OrdinalIgnoreCase);

if (skipMigrate)
{
    app.Logger.LogWarning("PICPAY_SKIP_DATABASE_MIGRATE=true — migrations não serão aplicadas.");
}
else
{
    const int maxAttempts = 30;
    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<PicPaySimplificadoDbContext>();
            if (dbContext.Database.IsRelational())
            {
                dbContext.Database.Migrate();
            }

            break;
        }
        catch (Exception ex) when (attempt < maxAttempts && IsTransientDatabaseFailure(ex))
        {
            app.Logger.LogWarning(
                ex,
                "Tentativa {Attempt}/{Max} de migration falhou (transiente); aguardando Postgres...",
                attempt,
                maxAttempts);
            Thread.Sleep(TimeSpan.FromSeconds(2));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[picpay-api] FATAL: migrations falharam: " + ex);
            app.Logger.LogCritical(ex, "Falha ao aplicar migrations no startup.");
            Environment.Exit(1);
        }
    }
}

app.Run();

static bool IsTransientDatabaseFailure(Exception ex, int depth = 0)
{
    if (depth > 6)
    {
        return false;
    }

    return ex switch
    {
        NpgsqlException npg when npg.IsTransient => true,
        TimeoutException => true,
        SocketException sock when sock.SocketErrorCode == SocketError.ConnectionRefused => true,
        _ => ex.InnerException != null && IsTransientDatabaseFailure(ex.InnerException, depth + 1)
    };
}

public partial class Program
{
}
