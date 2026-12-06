using CMMC.Application.Security;
using CMMC.Domain.Security;
using CMMC.Infrastructure.SqlServer;
using Microsoft.EntityFrameworkCore;

namespace CMMC.Infrastructure.Security;

public sealed class SettingsService(CmmcDbContext db, SecurityDirectory directory, SecurityWrite writes, IAuditService audit)
{
    private const string OrganizationName = "OrganizationName";

    public async Task<string> GetAsync(Guid actor, CancellationToken ct)
    {
        await directory.RequireAsync(actor, PermissionCatalog.SettingsRead, ct);
        var value = await db.SystemSettings.Where(x => x.Key == OrganizationName).Select(x => x.Value).SingleOrDefaultAsync(ct);
        await audit.RecordAsync(new("Access", "Settings", "Read", 200), ct);
        return value ?? "CMMC";
    }

    public async Task SetAsync(Guid actor, string name, CancellationToken ct)
    {
        await using var transaction = await writes.BeginAsync(ct);
        await directory.RequireAsync(actor, PermissionCatalog.SettingsManage, ct);
        var entry = await db.SystemSettings.FindAsync([OrganizationName], ct);
        if (entry is null)
        {
            db.SystemSettings.Add(new SystemSetting { Key = OrganizationName, Value = name.Trim() });
        }
        else
        {
            entry.Value = name.Trim();
        }

        await audit.RecordAsync(new("Administration", "Settings", "OrganizationNameChanged", 204), ct);
        await transaction.CommitAsync(ct);
    }
}
