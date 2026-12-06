using System.Text.Json;
using System.Text.Json.Serialization;
using CMMC.API;
using CMMC.API.Health;
using CMMC.API.Security;
using CMMC.Application;
using CMMC.Domain;
using CMMC.Domain.Security;
using CMMC.Infrastructure.Security;
using CMMC.Infrastructure.SqlServer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddSimpleConsole(options => options.IncludeScopes = true);
builder.Services.AddOpenApi(options => options.AddBearerDocumentation());
builder.Services.AddProblemDetails();
builder.Services.AddCors();
builder.Services.AddOptions<FrontendOptions>()
    .BindConfiguration("Frontend")
    .Validate(options => options.HasValidOrigins(), "Frontend:AllowedOrigins must contain exact HTTPS origins.")
    .ValidateOnStart();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<Availability>(JsonNamingPolicy.CamelCase)));
builder.Services.AddScoped<SystemStatusService>();
builder.Services.AddCmmcSqlServer(builder.Configuration);
builder.Services.AddCmmcSecurity(builder.Configuration);
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseReadinessCheck>("sql-server", tags: ["ready"]);

var app = builder.Build();
if (args.Contains("--seed-security", StringComparer.Ordinal))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<SecurityBootstrap>().SeedAsync(CancellationToken.None);
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseRouting();
app.UseCmmcRequestContext();
var frontend = app.Services.GetRequiredService<IOptions<FrontendOptions>>().Value;
app.UseCors(policy => policy.WithOrigins(frontend.AllowedOrigins)
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
    .WithHeaders("Content-Type", "Authorization", "X-CMMC-CSRF")
    .WithExposedHeaders("X-Correlation-ID").AllowCredentials());
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapCmmcAuthentication();
app.MapCmmcAdministration();

if (app.Environment.IsDevelopment())
{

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
        .RequireAuthorization(PermissionCatalog.SystemStatusRead)
        .WithMetadata(new SecurityEndpoint("SystemStatus", "Read"))
        .WithTags("Sistema")
        .WithSummary("Consulta la disponibilidad de la API y de SQL Server");
}

await app.RunAsync();
