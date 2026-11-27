using System.Globalization;
using SigortaCRM.Web.Models;

namespace SigortaCRM.Web.Infrastructure;

public static class Ui
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static string Tl(decimal? v) => v is null ? "-" : v.Value.ToString("N2", Tr) + " ₺";
    public static string Date(DateTime? d) => d?.ToString("dd.MM.yyyy", Tr) ?? "-";
    public static string DateTime(System.DateTime d) => d.ToLocalTime().ToString("dd.MM.yyyy HH:mm", Tr);

    public static string Badge(PolicyStatus s) => s switch
    {
        PolicyStatus.Active => "text-bg-success",
        PolicyStatus.Cancelled => "text-bg-secondary",
        _ => "text-bg-warning"
    };

    public static string Badge(ClaimStatus s) => s switch
    {
        ClaimStatus.Open => "text-bg-primary",
        ClaimStatus.InReview => "text-bg-warning",
        ClaimStatus.Approved => "text-bg-info",
        ClaimStatus.Paid => "text-bg-success",
        _ => "text-bg-danger"
    };

    public static string ExpiryBadge(int days) => days switch
    {
        < 0 => "text-bg-secondary",
        <= 7 => "text-bg-danger",
        <= 30 => "text-bg-warning",
        _ => "text-bg-light"
    };
}
