using System.Text.Json.Serialization;
using AirtimeVending.Extensions;
using AirtimeVending.Features.Diagnostics;
using AirtimeVending.Features.Ledger;
using AirtimeVending.Features.Vends;
using AirtimeVending.Infrastructure.Persistence;
using AirtimeVending.Presentation.Middleware;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    options.UseUtcTimestamp = true;
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

WebApplication app = builder.Build();

if (builder.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    await using AsyncServiceScope scope = app.Services.CreateAsyncScope();

    ILogger<Program> logger =
        scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    AppDbContext dbContext =
        scope.ServiceProvider.GetRequiredService<AppDbContext>();

    logger.LogInformation("Starting database migration...");

    await dbContext.Database.MigrateAsync();

    logger.LogInformation("Database migration completed successfully.");
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<ApiKeyMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.DocumentTitle = "Airtime Vending API Explorer";
    options.DisplayRequestDuration();
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Airtime Vending API v1");
});

app.MapScalarApiReference("/scalar", options => options
    .WithTitle("Airtime Vending API Reference")
    .WithOpenApiRoutePattern("/swagger/{documentName}/swagger.json")
    .DisableAgent());

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready"),
});

app.MapVendEndpoints();
app.MapLedgerEndpoints();
app.MapAssessmentEndpoints();

app.Run();

public partial class Program;
