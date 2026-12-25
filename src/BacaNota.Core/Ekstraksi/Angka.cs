using System.Globalization;
using System.Text.RegularExpressions;

namespace BacaNota.Core;

/// <summary>Membaca angka gaya Indonesia (12.000,00) maupun gaya struk (12,000.00), termasuk salah baca OCR yang umum.</summary>
public static partial class Angka
{
    [GeneratedRegex(@"^(?:Rp|IDR)\.?\s*|^@\s*|\s+|,-$|\.-$", RegexOptions.IgnoreCase)]
    private static partial Regex Hiasan();

    [GeneratedRegex(@"^\d{1,3}(?:[.,]\d{3})+(?:[.,]\d{2})?$|^\d+(?:[.,]\d{2})?$")]
    private static partial Regex PolaRupiah();

    public static readonly CultureInfo Indonesia = BuatBudaya();

    static CultureInfo BuatBudaya()
    {
        var b = (CultureInfo)CultureInfo.GetCultureInfo("id-ID").Clone();
        // Dikunci di sini supaya hasil tidak bergantung pada pengaturan regional Windows pengguna.
        b.NumberFormat.NumberGroupSeparator = ".";
        b.NumberFormat.NumberDecimalSeparator = ",";
        return CultureInfo.ReadOnly(b);
    }

    public static string Rupiah(long nilai) => nilai.ToString("#,0", Indonesia);

    public static string JumlahTeks(decimal nilai) => nilai.ToString("0.###", Indonesia);

    public static bool CobaRupiah(string teks, out long nilai)
    {
        nilai = 0;
        var t = Hiasan().Replace(Hiasan().Replace(teks.Trim(), ""), "");
        bool negatif = false;
        if (t.StartsWith('(') && t.EndsWith(')')) { negatif = true; t = t[1..^1]; }
        if (t.StartsWith('-')) { negatif = true; t = t[1..]; }
        else if (t.EndsWith('-')) { negatif = true; t = t[..^1]; }
        t = BetulkanDigit(t);
        if (!PolaRupiah().IsMatch(t)) return false;
        bool naik = false;
        if (t.Length > 3 && t[^3] is '.' or ',') (naik, t) = (t[^2] >= '5', t[..^3]); // sen dibulatkan
        if (!long.TryParse(t.Replace(".", "").Replace(",", ""), NumberStyles.None, CultureInfo.InvariantCulture, out nilai)) return false;
        if (naik) nilai++;
        if (negatif) nilai = -nilai;
        return true;
    }

    public static bool CobaJumlah(string teks, out decimal nilai)
    {
        var t = BetulkanDigit(teks.Trim());
        var pecahan = t.Split('/');
        if (pecahan.Length == 2 && int.TryParse(pecahan[0], out var a) && int.TryParse(pecahan[1], out var b) && b is > 0 and <= 10)
        {
            nilai = (decimal)a / b;
            return true;
        }
        return decimal.TryParse(t.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out nilai);
    }

    /// <summary>Mengganti huruf yang mirip angka (O, l, S) hanya jika potongan itu memang tampak seperti angka.</summary>
    public static string BetulkanDigit(string t)
    {
        int digit = t.Count(char.IsAsciiDigit);
        if (digit == 0 || t.Any(c => char.IsLetter(c) && !"OoIlSs".Contains(c))) return t;
        if (t.Count(char.IsLetter) > digit + 1) return t;
        return string.Concat(t.Select(c => c switch { 'O' or 'o' => '0', 'I' or 'l' => '1', 'S' or 's' => '5', _ => c }));
    }
}
