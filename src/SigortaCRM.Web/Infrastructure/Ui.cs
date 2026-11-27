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
        PolicyStatus.Active => "badge-green",
        PolicyStatus.Cancelled => "badge-gray",
        _ => "badge-amber"
    };

    public static string Badge(ClaimStatus s) => s switch
    {
        ClaimStatus.Open => "badge-blue",
        ClaimStatus.InReview => "badge-amber",
        ClaimStatus.Approved => "badge-violet",
        ClaimStatus.Paid => "badge-green",
        _ => "badge-red"
    };

    public static string ProductIcon(ProductType p) => p switch
    {
        ProductType.Trafik => "car",
        ProductType.Kasko => "shield-check",
        ProductType.Dask => "house",
        _ => "heart-pulse"
    };

    public static string Initials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpper(w[0], Tr)));

    public static string ExpiryBadge(int days) => days switch
    {
        < 0 => "badge-gray",
        <= 7 => "badge-red",
        <= 30 => "badge-amber",
        _ => "badge-gray"
    };
}
