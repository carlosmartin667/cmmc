using CMMC.Infrastructure.SqlServer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace CMMC.Infrastructure.Security;

internal sealed class ProtectedUserStore(CmmcDbContext context, IdentityErrorDescriber errors, IDataProtectionProvider protection)
    : UserStore<CmmcUser, CmmcRole, CmmcDbContext, Guid>(context, errors)
{
    public override Task SetTokenAsync(CmmcUser user, string loginProvider, string name, string? value, CancellationToken cancellationToken)
    {
        var protectedValue = value is null ? null : Protector(user, loginProvider, name).Protect(value);
        return base.SetTokenAsync(user, loginProvider, name, protectedValue, cancellationToken);
    }

    public override async Task<string?> GetTokenAsync(CmmcUser user, string loginProvider, string name, CancellationToken cancellationToken)
    {
        var value = await base.GetTokenAsync(user, loginProvider, name, cancellationToken);
        return value is null ? null : Protector(user, loginProvider, name).Unprotect(value);
    }

    private IDataProtector Protector(CmmcUser user, string provider, string token) =>
        protection.CreateProtector("CMMC.IdentityTokens.v1", user.Id.ToString("D"), provider, token);
}
