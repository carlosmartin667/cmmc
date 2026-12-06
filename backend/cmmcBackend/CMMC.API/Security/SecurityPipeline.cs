using System.Threading.RateLimiting;
using CMMC.Application.Security;
using CMMC.Domain.Security;
using CMMC.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.OpenApi;

namespace CMMC.API.Security;

internal static class SecurityPipeline
{
    public static IServiceCollection AddCmmcSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCmmcIdentity(configuration);
        services.AddHttpContextAccessor();
        services.AddScoped<IAuditContextAccessor, RequestAuditContext>();
        services.AddSingleton<JwtTokens>();
        services.AddExceptionHandler<SecurityExceptionHandler>();
        services.AddValidation();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme).Configure<JwtTokens>((options, jwt) =>
        {
            options.MapInboundClaims = false;
            options.IncludeErrorDetails = false;
            options.TokenValidationParameters = jwt.Validation();
            options.Events = new JwtBearerEvents { OnTokenValidated = ValidateSessionAsync };
        });
        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        services.AddAuthorizationBuilder().AddPolicy(RequestSecurity.ActiveAccount, policy =>
            policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(RequestSecurity.ActiveAccount)));
        foreach (var permission in PermissionCatalog.All)
        {
            services.AddAuthorizationBuilder().AddPolicy(permission, policy =>
                policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(permission)));
        }

        var requestsPerMinute = Math.Clamp(configuration.GetValue("Security:AuthRequestsPerMinute", 25), 5, 200);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = requestsPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));
        });

        return services;
    }

    public static void AddBearerDocumentation(this Microsoft.AspNetCore.OpenApi.OpenApiOptions options)
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Token de acceso de CMMC. El token de renovación se transmite solo por cookie.",
            };
            return Task.CompletedTask;
        });
        options.AddOperationTransformer((operation, context, _) =>
        {
            var metadata = context.Description.ActionDescriptor.EndpointMetadata;
            var path = context.Description.RelativePath?.TrimEnd('/');
            if (path is "api/auth/login" or "api/auth/refresh" or "api/auth/2fa/verify" or "api/auth/logout" or "api/auth/logout-all")
            {
                operation.Parameters ??= [];
                operation.Parameters.Add(new OpenApiParameter
                {
                    Name = "X-CMMC-CSRF",
                    In = ParameterLocation.Header,
                    Required = true,
                    Description = "Ingresá 1. El navegador agrega Origin.",
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String, Default = System.Text.Json.Nodes.JsonValue.Create("1") },
                });
            }

            if (metadata.OfType<IAllowAnonymous>().Any() || !metadata.OfType<IAuthorizeData>().Any()) return Task.CompletedTask;
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = [] });
            operation.Responses ??= new OpenApiResponses();
            operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Autenticación requerida." });
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Permisos insuficientes." });
            var policies = metadata.OfType<IAuthorizeData>().Select(x => x.Policy).Where(x => x is not null and not RequestSecurity.ActiveAccount);
            operation.Description = string.Join(" ", new[] { operation.Description }.Concat(policies.Select(x => $"Permiso requerido: {x}.")).Where(x => !string.IsNullOrEmpty(x)));
            return Task.CompletedTask;
        });
    }

    public static void UseCmmcRequestContext(this WebApplication app) => app.Use(async (http, next) =>
    {
        if (!http.Request.Path.StartsWithSegments("/api"))
        {
            await next(http);
            return;
        }

        var accessor = http.RequestServices.GetRequiredService<IAuditContextAccessor>();
        var logger = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("CMMC.Http");
        var correlation = accessor.Current.CorrelationId;
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlation });
        http.Response.Headers["X-Correlation-ID"] = correlation;
        http.Response.Headers.XContentTypeOptions = "nosniff";
        http.Response.Headers["Referrer-Policy"] = "no-referrer";
        http.Response.Headers.CacheControl = "no-store";
        if (!http.Request.IsHttps)
        {
            await Results.Problem(statusCode: 400, title: "Esta ruta requiere HTTPS.").ExecuteAsync(http);
            return;
        }

        await next(http);
        var status = http.Response.StatusCode;
        if (logger.IsEnabled(LogLevel.Information))
        {
            var audit = accessor.Current;
            logger.LogInformation("API {Route} returned {StatusCode} in {ElapsedMs} ms", audit.RouteTemplate, status, audit.DurationMs);
        }
        if (status is 401 or 403 or 404 or 429 && http.GetEndpoint()?.Metadata.GetMetadata<SecurityEndpoint>() is { } area)
        {
            await RecordFailureAsync(http, area.Module, area.Action, status);
        }
    });

    internal static async Task RecordFailureAsync(HttpContext http, string module, string action, int status)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try
        {
            await using var scope = http.RequestServices.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
            var audits = scope.ServiceProvider.GetRequiredService<IAuditService>();
            await audits.RecordAsync(new("Access", module, action, status), timeout.Token);
        }
        catch (Exception error)
        {
            var logger = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("CMMC.Audit");
            logger.LogError(error, "Audit failure for {Module}.{Action}", module, action);
        }
    }

    private static async Task ValidateSessionAsync(TokenValidatedContext context)
    {
        if (context.Principal is not { } principal || !Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var user) ||
            !Guid.TryParse(principal.FindFirst("sid")?.Value, out var session) ||
            !Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value, out _))
        {
            context.Fail("Invalid identity");
            return;
        }

        var sessions = context.HttpContext.RequestServices.GetRequiredService<SessionService>();
        if (!await sessions.ValidateAsync(user, session, context.HttpContext.RequestAborted)) context.Fail("Inactive session");
    }
}

internal sealed record SecurityEndpoint(string Module, string Action);

internal sealed class SecurityExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not SecurityOperationException security) return false;
        if (httpContext.GetEndpoint()?.Metadata.GetMetadata<SecurityEndpoint>() is { } area)
        {
            await SecurityPipeline.RecordFailureAsync(httpContext, area.Module, area.Action, security.Status);
        }

        await Results.Problem(statusCode: security.Status, title: security.Message).ExecuteAsync(httpContext);
        return true;
    }
}
