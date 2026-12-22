using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using ReleaseGateApi.Api.Serialization;
using ReleaseGateApi.Data;
using ReleaseGateApi.Domain.Enums;
using ReleaseGateApi.Domain.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new StrictStringEnumConverter<ReleaseStatus>());
        options.JsonSerializerOptions.Converters.Add(new StrictStringEnumConverter<GateName>());
        options.JsonSerializerOptions.Converters.Add(new StrictNullableStringEnumConverter<GateName>());
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SQLite keeps local runs and tests free of an external database. The path is not a secret.
var connectionString = builder.Configuration.GetConnectionString("ReleaseGate")
    ?? "Data Source=releasegate.db";

builder.Services.AddReleaseGateData(connectionString);
builder.Services.AddScoped<ReleaseService>();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ReleaseGateDbContext>(name: "sqlite", tags: ["ready"]);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ReleaseGateDbContext>();
    try
    {
        dbContext.Database.EnsureCreated();
    }
    catch (Exception) when (dbContext.Database.CanConnect())
    {
        // Two hosts can race on first SQLite create; if the database is reachable, the schema is already there.
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

// Liveness only confirms the process is up; readiness also verifies SQLite connectivity.
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResultStatusCodes =
    {
        [Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy] = StatusCodes.Status200OK,
        [Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded] = StatusCodes.Status200OK,
        [Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
});

app.Run();

public partial class Program;
