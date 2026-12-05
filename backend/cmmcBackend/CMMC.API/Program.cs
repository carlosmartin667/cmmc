using System.Text.Json;
using System.Text.Json.Serialization;
using CMMC.API;
using CMMC.API.Health;
using CMMC.Application;
using CMMC.Domain;
using CMMC.Infrastructure.SqlServer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddCors();
builder.Services.AddOptions<FrontendOptions>()
    .BindConfiguration("Frontend")
    .Validate(options => options.HasValidOrigins(), "Frontend:AllowedOrigins must contain exact HTTP or HTTPS origins.")
    .ValidateOnStart();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<Availability>(JsonNamingPolicy.CamelCase)));
builder.Services.AddScoped<SystemStatusService>();
builder.Services.AddCmmcSqlServer(builder.Configuration);
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseReadinessCheck>("sql-server", tags: ["ready"]);

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    var frontend = app.Services.GetRequiredService<IOptions<FrontendOptions>>().Value;
    app.UseCors(policy => policy.WithOrigins(frontend.AllowedOrigins).WithMethods(HttpMethods.Get));

    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("../openapi/v1.json", "CMMC API v1");
    });
    app.MapGet("/", () => Results.Redirect("/swagger/index.html")).ExcludeFromDescription();
    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = registration => registration.Tags.Contains("ready")
    });
    app.MapGet("/api/system/status", async (
        SystemStatusService status,
        HttpContext context,
        CancellationToken cancellationToken) =>
    {
        context.Response.Headers.CacheControl = "no-store";
        var availability = await status.CheckAsync(cancellationToken);
        return TypedResults.Ok(new SystemStatusResponse(
            availability.Api,
            availability.Database,
            availability.Overall,
            DateTimeOffset.UtcNow));
    })
        .WithName("GetSystemStatus")
        .WithTags("Sistema")
        .WithSummary("Consulta la disponibilidad de la API y de SQL Server");
}

await app.RunAsync();
