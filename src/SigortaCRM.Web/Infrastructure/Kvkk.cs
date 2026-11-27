using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace SigortaCRM.Web.Infrastructure;

/// <summary>KVKK kapsamındaki kişisel verileri ekranda maskelemek için yardımcılar.</summary>
public static class KvkkMasker
{
    /// <summary>12345678901 → 123******01</summary>
    public static string MaskNationalId(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 6) return "***";
        return value[..3] + new string('*', value.Length - 5) + value[^2..];
    }

    /// <summary>0532 123 45 67 → 0532 *** ** 67</summary>
    public static string MaskPhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var digits = new string(value.Where(char.IsDigit).ToArray());
        if (digits.Length < 6) return "***";
        return $"{digits[..4]} *** ** {digits[^2..]}";
    }

    /// <summary>ahmet.yilmaz@mail.com → a***z@mail.com</summary>
    public static string MaskEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var at = value.IndexOf('@');
        if (at <= 1) return "***" + (at >= 0 ? value[at..] : "");
        return $"{value[0]}***{value[at - 1]}{value[at..]}";
    }
}

/// <summary>TC Kimlik numarası resmi algoritma kontrolü.</summary>
public static class TcKimlik
{
    public static bool IsValid(string? tc)
    {
        if (tc is null || tc.Length != 11 || !tc.All(char.IsDigit) || tc[0] == '0') return false;
        var d = tc.Select(c => c - '0').ToArray();
        int odd = d[0] + d[2] + d[4] + d[6] + d[8];
        int even = d[1] + d[3] + d[5] + d[7];
        int d10 = ((odd * 7) - even) % 10;
        if (d10 < 0) d10 += 10;
        if (d[9] != d10) return false;
        return d.Take(10).Sum() % 10 == d[10];
    }

    /// <summary>Demo verisi için geçerli rastgele TC üretir (gerçek kişiye ait değildir).</summary>
    public static string Generate(Random rnd)
    {
        var d = new int[11];
        d[0] = rnd.Next(1, 10);
        for (int i = 1; i < 9; i++) d[i] = rnd.Next(0, 10);
        int odd = d[0] + d[2] + d[4] + d[6] + d[8];
        int even = d[1] + d[3] + d[5] + d[7];
        d[9] = (((odd * 7) - even) % 10 + 10) % 10;
        d[10] = d.Take(10).Sum() % 10;
        return string.Concat(d);
    }
}

public class TcKimlikNoAttribute : ValidationAttribute
{
    public TcKimlikNoAttribute() : base("Geçerli bir TC Kimlik No girin") { }
    public override bool IsValid(object? value) => value is null || TcKimlik.IsValid(value as string);
}

public static class EnumExtensions
{
    public static string DisplayName(this Enum value) =>
        value.GetType().GetMember(value.ToString()).FirstOrDefault()
            ?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
}
