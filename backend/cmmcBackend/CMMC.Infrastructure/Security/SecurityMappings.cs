using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CMMC.Infrastructure.Security;

internal static class SecurityMappings
{
    public static void Configure(ModelBuilder model, bool postgres)
    {
        var user = model.Entity<CmmcUser>();
        user.Property(x => x.FirstName).HasMaxLength(80);
        user.Property(x => x.LastName).HasMaxLength(80);
        user.HasIndex(x => x.NormalizedEmail).IsUnique()
            .HasFilter(postgres ? "\"NormalizedEmail\" IS NOT NULL" : "[NormalizedEmail] IS NOT NULL")
            .HasDatabaseName("EmailIndex");
        user.HasOne<CmmcUser>().WithMany().HasForeignKey(x => x.ManagerUserId).OnDelete(DeleteBehavior.NoAction);
        user.HasOne<CmmcUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);
        user.HasOne<CmmcUser>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.NoAction);
        user.ToTable(t => t.HasCheckConstraint("CK_User_Manager", postgres
            ? "\"ManagerUserId\" IS NULL OR \"ManagerUserId\" <> \"Id\""
            : "[ManagerUserId] IS NULL OR [ManagerUserId] <> [Id]"));

        var role = model.Entity<CmmcRole>();
        role.Property(x => x.DisplayName).HasMaxLength(80);
        role.ToTable(t => t.HasCheckConstraint("CK_Role_Level", postgres
            ? "\"Level\" BETWEEN 1 AND 9999" : "[Level] BETWEEN 1 AND 9999"));
        var login = model.Entity<IdentityUserLogin<Guid>>();
        login.Property(x => x.LoginProvider).HasMaxLength(128);
        login.Property(x => x.ProviderKey).HasMaxLength(128);
        var token = model.Entity<IdentityUserToken<Guid>>();
        token.Property(x => x.LoginProvider).HasMaxLength(128);
        token.Property(x => x.Name).HasMaxLength(128);

        var permission = model.Entity<Permission>();
        permission.HasKey(x => x.Code);
        permission.Property(x => x.Code).HasMaxLength(64).IsUnicode(false);
        var rolePermission = model.Entity<RolePermission>();
        rolePermission.HasKey(x => new { x.RoleId, x.PermissionCode });
        rolePermission.HasOne<CmmcRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.NoAction);
        rolePermission.HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionCode).OnDelete(DeleteBehavior.NoAction);
        var userPermission = model.Entity<UserPermission>();
        userPermission.HasKey(x => new { x.UserId, x.PermissionCode });
        userPermission.HasOne<CmmcUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        userPermission.HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionCode).OnDelete(DeleteBehavior.NoAction);

        var session = model.Entity<UserSession>();
        session.Property(x => x.SecurityStamp).HasMaxLength(96);
        session.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        session.HasIndex(x => new { x.UserId, x.RevokedAtUtc, x.ExpiresAtUtc });
        var refresh = model.Entity<RefreshToken>();
        refresh.HasKey(x => x.Hash);
        refresh.Property(x => x.Hash).HasMaxLength(64).IsUnicode(false).IsFixedLength();
        refresh.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.NoAction);
        refresh.HasIndex(x => x.ExpiresAtUtc);
        var challenge = model.Entity<LoginChallenge>();
        challenge.HasKey(x => x.Hash);
        challenge.Property(x => x.Hash).HasMaxLength(64).IsUnicode(false).IsFixedLength();
        challenge.Property(x => x.SecurityStamp).HasMaxLength(96);
        challenge.HasOne<CmmcUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        challenge.HasIndex(x => x.ExpiresAtUtc);

        var audit = model.Entity<AuditLog>();
        audit.Property(x => x.ActorUserName).HasMaxLength(256);
        audit.Property(x => x.ActorRoles).HasMaxLength(2048);
        audit.Property(x => x.CorrelationId).HasMaxLength(64);
        audit.Property(x => x.EventType).HasMaxLength(64);
        audit.Property(x => x.Module).HasMaxLength(64);
        audit.Property(x => x.Action).HasMaxLength(64);
        audit.Property(x => x.EntityType).HasMaxLength(64);
        audit.Property(x => x.Description).HasMaxLength(192);
        audit.Property(x => x.PreviousValues).HasMaxLength(4000);
        audit.Property(x => x.NewValues).HasMaxLength(4000);
        audit.Property(x => x.HttpMethod).HasMaxLength(16);
        audit.Property(x => x.Endpoint).HasMaxLength(256);
        audit.Property(x => x.Result).HasMaxLength(24);
        audit.Property(x => x.IpAddress).HasMaxLength(48);
        audit.Property(x => x.UserAgent).HasMaxLength(256);
        audit.HasIndex(x => new { x.CreatedAtUtc, x.Id });
        audit.HasIndex(x => new { x.ActorUserId, x.CreatedAtUtc, x.Id });
        audit.HasIndex(x => new { x.Module, x.Result, x.CreatedAtUtc });
        audit.HasOne<CmmcUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.NoAction);
        audit.HasOne<CmmcUser>().WithMany().HasForeignKey(x => x.TargetUserId).OnDelete(DeleteBehavior.NoAction);

        var audience = model.Entity<AuditAudience>();
        audience.HasKey(x => new { x.AuditLogId, x.ViewerUserId });
        audience.HasIndex(x => new { x.ViewerUserId, x.AuditLogId });
        audience.HasOne<AuditLog>().WithMany(x => x.Audience).HasForeignKey(x => x.AuditLogId).OnDelete(DeleteBehavior.NoAction);
        audience.HasOne<CmmcUser>().WithMany().HasForeignKey(x => x.ViewerUserId).OnDelete(DeleteBehavior.NoAction);

        var setting = model.Entity<SystemSetting>();
        setting.HasKey(x => x.Key);
        setting.Property(x => x.Key).HasMaxLength(64);
        setting.Property(x => x.Value).HasMaxLength(256);
    }
}
