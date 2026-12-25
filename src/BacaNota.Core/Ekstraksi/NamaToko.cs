namespace BacaNota.Core;

public static class NamaToko
{
    /// <summary>Bentuk baku untuk membandingkan nama: huruf besar, tanpa tanda baca, spasi tunggal.</summary>
    public static string Normal(string nama) =>
        string.Join(' ', new string(nama.ToUpperInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Kemiripan 0 sampai 1. Angka yang mirip huruf dianggap sama karena OCR sering menukarnya.</summary>
    public static double Kemiripan(string a, string b)
    {
        a = Samakan(a); b = Samakan(b);
        int maks = Math.Max(a.Length, b.Length);
        return maks == 0 ? 0 : 1 - (double)Jarak(a, b) / maks;
    }

    public static string? Cocokkan(string nama, IEnumerable<string> dikenal)
    {
        var (terbaik, skor) = dikenal.Select(d => (d, Kemiripan(nama, d))).DefaultIfEmpty(("", 0)).MaxBy(x => x.Item2);
        return skor >= 0.8 ? terbaik : null;
    }

    static string Samakan(string s) => Normal(s).Replace('0', 'O').Replace('1', 'I').Replace('5', 'S').Replace(" ", "");

    public static int Jarak(string a, string b)
    {
        var d = Enumerable.Range(0, b.Length + 1).ToArray();
        for (int i = 1; i <= a.Length; i++)
        {
            int diagonal = d[0];
            d[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int atas = d[j];
                d[j] = Math.Min(Math.Min(d[j] + 1, d[j - 1] + 1), diagonal + (a[i - 1] == b[j - 1] ? 0 : 1));
                diagonal = atas;
            }
        }
        return d[^1];
    }
}
