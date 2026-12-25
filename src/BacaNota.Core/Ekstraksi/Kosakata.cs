using System.Text.RegularExpressions;

namespace BacaNota.Core;

/// <summary>
/// Membetulkan kata yang salah baca satu atau dua huruf ("HINYAK" menjadi "MINYAK") memakai kosakata nota Indonesia.
/// Huruf yang bentuknya mirip dianggap lebih dekat daripada huruf lain. Kata yang terbaca jelas, yang dikenal, atau yang punya
/// dua calon sama dekat dibiarkan, karena mengubah kata yang benar lebih merugikan daripada melewatkan kata yang salah.
/// </summary>
public static partial class Kosakata
{
    /// <summary>Pada struk uji, 87% kata yang salah baca ada di bawah keyakinan ini, dan hanya 33% kata yang benar.</summary>
    const double BatasJelas = 0.985;
    const double Mirip = 0.4;
    /// <summary>Calon kedua harus setidaknya sejauh ini dari calon terbaik.</summary>
    const double JarakAman = 0.35;

    // Pasangan huruf yang sering tertukar oleh OCR pada cetakan struk.
    static readonly string[] Pasangan =
    [
        "MH", "MN", "HN", "VU", "VY", "OG", "OQ", "OC", "OD", "O0", "OU", "QG", "Q0", "CG", "G6", "GS", "D0", "S5", "AS", "A4", "B8", "BR", "DB", "EF", "TF", "T7", "IL", "I1", "L1", "IJ", "IT", "PF", "RK", "Z2",
    ];
    static readonly bool[,] TabelMirip = SusunTabel(Pasangan);
    // Tulisan tangan menambah pasangan lain. Hanya aman untuk frasa, yang cukup panjang untuk tidak tertukar.
    static readonly bool[,] TabelTangan = SusunTabel([.. Pasangan, "AO", "AU", "CE"]);

    static readonly Lazy<(string[] Sasaran, HashSet<string> Dikenal, (string Rapat, string Frasa)[] Frasa, string[] Merek)> Isi = new(Muat);

    [GeneratedRegex(@"[A-Za-z0-9]{4,}")]
    private static partial Regex Kata();

    /// <param name="yakin">Keyakinan OCR untuk teks ini.</param>
    public static string Betulkan(string teks, double yakin) => yakin >= BatasJelas ? teks : Kata().Replace(teks, m => Cari(m.Value) is { } benar ? SamakanHuruf(m.Value, benar) : m.Value);

    /// <summary>
    /// Membetulkan nama barang utuh memakai daftar nama yang lazim: "Gulapasir" menjadi "Gula pasir". Ukuran di belakangnya dibiarkan.
    /// Nama yang semua katanya dikenal tidak disentuh.
    /// </summary>
    public static string BetulkanFrasa(string nama, double yakin)
    {
        if (yakin >= BatasJelas) return nama;
        var kata = nama.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int n = kata.TakeWhile(k => !k.Any(char.IsAsciiDigit)).Count();
        var (_, dikenal, frasa, _) = Isi.Value;
        var huruf = kata.Take(n).SelectMany(k => k.Split('-', '/')).Select(k => new string(k.Where(char.IsAsciiLetter).ToArray()).ToUpperInvariant()).ToList();
        var rapat = string.Concat(huruf);
        if (rapat.Length < 6 || huruf.All(h => h.Length < 3 || dikenal.Contains(h))) return nama;
        return Terdekat(rapat, frasa.Select(f => (f.Rapat, f.Frasa)), TabelTangan) is { } benar
            ? string.Join(' ', kata.Skip(n).Prepend(SamakanHuruf(string.Concat(kata.Take(n)), benar))) : nama;
    }

    public static bool Dikenal(string kata) => Isi.Value.Dikenal.Contains(kata.ToUpperInvariant());

    /// <summary>Merek yang hanya berbeda satu huruf dari kata tulisan tangan ("Swalow" menjadi "Swallow"), atau null.</summary>
    public static string? MerekTerdekat(string kata)
    {
        if (kata.Length < 4 || !kata.All(char.IsAsciiLetter) || Dikenal(kata)) return null;
        var calon = Isi.Value.Merek.Where(m => Math.Abs(m.Length - kata.Length) <= 1 && NamaToko.Jarak(kata.ToUpperInvariant(), m) == 1).Take(2).ToList();
        return calon.Count == 1 ? calon[0][0] + calon[0][1..].ToLowerInvariant() : null;
    }

    static string? Cari(string kata)
    {
        int angka = kata.Count(char.IsAsciiDigit);
        if (angka * 2 >= kata.Length) return null; // kode atau ukuran, bukan kata
        var (sasaran, dikenal, _, _) = Isi.Value;
        kata = kata.ToUpperInvariant();
        return dikenal.Contains(kata) ? null : Terdekat(kata, sasaran.Select(s => (s, s)), TabelMirip);
    }

    /// <summary>Hasil dari kunci yang paling dekat, atau null kalau terlalu jauh atau ada dua yang hampir sama dekat.</summary>
    static string? Terdekat(string kata, IEnumerable<(string Kunci, string Hasil)> calon, bool[,] mirip)
    {
        string? terbaik = null;
        int panjang = 0;
        double jarak = double.MaxValue, kedua = double.MaxValue;
        foreach (var (s, hasil) in calon)
        {
            double batas = Batas(Math.Min(s.Length, kata.Length));
            if (Math.Abs(s.Length - kata.Length) > 2) continue;
            var j = Jarak(kata, s, batas + JarakAman, mirip);
            if (j < jarak) (terbaik, panjang, kedua, jarak) = (hasil, s.Length, jarak, j);
            else if (j < kedua) kedua = j;
        }
        return terbaik is not null && jarak <= Batas(Math.Min(panjang, kata.Length)) + 1e-9 && kedua - jarak >= JarakAman ? terbaik : null;
    }

    /// <summary>Kata pendek punya banyak tetangga, jadi hanya boleh berbeda pada huruf yang mirip.</summary>
    static double Batas(int panjang) => panjang switch { <= 5 => Mirip, 6 => 2 * Mirip, 7 => 1, < 10 => 1.4, _ => 1.8 };

    static double Jarak(string a, string b, double batas, bool[,] mirip)
    {
        Span<double> d = stackalloc double[b.Length + 1];
        for (int j = 1; j <= b.Length; j++) d[j] = d[j - 1] + Sisip(b, j - 1);
        for (int i = 1; i <= a.Length; i++)
        {
            double diagonal = d[0], paling = d[0] += Sisip(a, i - 1);
            for (int j = 1; j <= b.Length; j++)
            {
                double atas = d[j];
                double ganti = diagonal + (a[i - 1] == b[j - 1] ? 0 : mirip[a[i - 1], b[j - 1]] ? Mirip : char.IsAsciiDigit(a[i - 1]) ? 3 : 1);
                d[j] = Math.Min(ganti, Math.Min(atas + Sisip(a, i - 1), d[j - 1] + Sisip(b, j - 1)));
                diagonal = atas;
                paling = Math.Min(paling, d[j]);
            }
            if (paling > batas) return double.MaxValue;
        }
        return d[b.Length];
    }

    /// <summary>Biaya huruf yang hilang atau berlebih. Huruf kembar sering terbaca satu (COFEE); angka tidak pernah dibuang.</summary>
    static double Sisip(string s, int i) => char.IsAsciiDigit(s[i]) ? 3 : i > 0 && s[i] == s[i - 1] ? Mirip : 1;

    static string SamakanHuruf(string asal, string benar)
    {
        if (asal.Count(char.IsAsciiLetterUpper) * 2 > asal.Count(char.IsAsciiLetter)) return benar;
        return char.IsAsciiLetterUpper(asal[0]) ? benar[0] + benar[1..].ToLowerInvariant() : benar.ToLowerInvariant();
    }

    static bool[,] SusunTabel(string[] pasangan)
    {
        var t = new bool[128, 128];
        foreach (var p in pasangan) t[p[0], p[1]] = t[p[1], p[0]] = true;
        return t;
    }

    static (string[], HashSet<string>, (string, string)[], string[]) Muat()
    {
        using var isi = new StreamReader(typeof(Kosakata).Assembly.GetManifestResourceStream("kosakata.txt")!);
        var sasaran = new HashSet<string>();
        var dikenal = new HashSet<string>();
        var frasa = new List<(string, string)>();
        var merek = new List<string>();
        while (isi.ReadLine() is { } baris)
        {
            if (baris.StartsWith('#')) continue;
            if (baris.StartsWith('+')) 
            {
                foreach (var f in baris[1..].Split(';', StringSplitOptions.TrimEntries))
                {
                    frasa.Add((f.Replace(" ", ""), f));
                    dikenal.UnionWith(f.Split(' '));
                }
                continue;
            }
            if (baris.StartsWith('*'))
            {
                merek.AddRange(baris[1..].Split(' ', StringSplitOptions.RemoveEmptyEntries));
                dikenal.UnionWith(merek);
                continue;
            }
            bool diam = baris.StartsWith('=');
            foreach (var k in baris.TrimStart('=').Split(' ', StringSplitOptions.RemoveEmptyEntries)) { dikenal.Add(k); if (!diam) sasaran.Add(k); }
        }
        return ([.. sasaran], dikenal, [.. frasa], [.. merek]);
    }
}
