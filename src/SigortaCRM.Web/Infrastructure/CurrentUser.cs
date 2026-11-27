using SigortaCRM.Web.Data;
using SigortaCRM.Web.Models;

namespace SigortaCRM.Web.Infrastructure;

/// <summary>
/// Demo amaçlı basit rol seçimi. Gerçek projede ASP.NET Core Identity / AD ile değiştirilir.
/// "Temsilci" kişisel verileri maskeli görür; "Yönetici" açık görebilir ama her erişim loglanır.
/// </summary>
public class CurrentUser(IHttpContextAccessor accessor)
{
    public const string CookieName = "demo-role";
    public const string Agent = "Temsilci";
    public const string Manager = "Yönetici";

    public string Role =>
        accessor.HttpContext?.Request.Cookies[CookieName] == "manager" ? Manager : Agent;

    public bool IsManager => Role == Manager;
    public string Name => IsManager ? "demo.yonetici" : "demo.temsilci";
    public string? Ip => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
}

public class AuditService(AppDbContext db, CurrentUser user)
{
    public async Task LogAsync(string action, string entity, object? entityId, string? detail = null)
    {
        db.AuditLogs.Add(new AuditLog
        {
            User = $"{user.Name} ({user.Role})",
            Action = action,
            Entity = entity,
            EntityId = entityId?.ToString(),
            Detail = detail,
            IpAddress = MaskIp(user.Ip)
        });
        await db.SaveChangesAsync();
    }

    // IP adresi de kişisel veridir: son okteti saklamıyoruz.
    private static string? MaskIp(string? ip)
    {
        if (ip is null) return null;
        var i = ip.LastIndexOfAny(['.', ':']);
        return i > 0 ? ip[..i] + (ip[i] == '.' ? ".x" : ":x") : ip;
    }
}
