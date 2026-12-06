using CMMC.Application.Security;
using CMMC.Infrastructure.SqlServer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CMMC.Infrastructure.Security;

public static class IdentitySetup
{
    public static IServiceCollection AddCmmcIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddDataProtection().SetApplicationName("CMMC");
        services.AddIdentityCore<CmmcUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = configuration.GetValue("Security:MaxFailedAttempts", 5);
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(configuration.GetValue("Security:LockoutMinutes", 15));
            options.Password.RequiredLength = configuration.GetValue("Security:MinimumPasswordLength", 12);
            options.Password.RequiredUniqueChars = 1;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
        }).AddRoles<CmmcRole>().AddEntityFrameworkStores<CmmcDbContext>()
            .AddUserStore<ProtectedUserStore>().AddDefaultTokenProviders();
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromMinutes(30));
        services.AddOptions<SessionOptions>().BindConfiguration("Security:Sessions").Validate(x => x.IsValid()).ValidateOnStart();
        services.AddScoped<SecurityWrite>();
        services.AddScoped<SecurityDirectory>();
        services.AddScoped<SessionService>();
        services.AddScoped<IdentityService>();
        services.AddScoped<SecurityBootstrap>();
        services.AddScoped<UserAdministration>();
        services.AddScoped<RoleAdministration>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<AuditReader>();
        services.AddScoped<SettingsService>();
        services.AddSingleton<PasswordTiming>();
        services.AddOptions<IdentityMailOptions>().BindConfiguration("Security:Mail");
        services.AddScoped<IdentityMail>();
        services.AddScoped<MailActivity>();
        services.AddScoped<MailDelivery>();
        services.AddSingleton<IEmailTransport, SmtpEmailTransport>();
        services.AddSingleton<MailDeliveryQueue>();
        services.AddHostedService(provider => provider.GetRequiredService<MailDeliveryQueue>());
        return services;
    }
}

public sealed class PasswordTiming
{
    private readonly CmmcUser dummy = new();
    private readonly PasswordHasher<CmmcUser> hasher = new();
    private readonly string hash;

    public PasswordTiming() => hash = hasher.HashPassword(dummy, SecretValue.Create());

    public void Verify(string password) => hasher.VerifyHashedPassword(dummy, hash, password);
}
