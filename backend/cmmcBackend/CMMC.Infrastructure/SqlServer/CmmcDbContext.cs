using CMMC.Infrastructure.Security;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CMMC.Infrastructure.SqlServer;

public class CmmcDbContext : IdentityDbContext<CmmcUser, CmmcRole, Guid>
{
    public CmmcDbContext(DbContextOptions<CmmcDbContext> options) : base(options) { }
    protected CmmcDbContext(DbContextOptions options) : base(options) { }

    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<LoginChallenge> LoginChallenges => Set<LoginChallenge>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AuditAudience> AuditAudiences => Set<AuditAudience>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        SecurityMappings.Configure(builder, Database.IsNpgsql());
    }
}
