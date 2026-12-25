using System.Text.RegularExpressions;

namespace BacaNota.Core;

/// <summary>Mengenali cara penulisan tanggal di nota Indonesia, lalu memilih mana yang tanggal nota.</summary>
public static partial class PenguraiTanggal
{
    static readonly Dictionary<string, int> Bulan = new[]
    {
        "JANUARI JANUARY JAN", "FEBRUARI PEBRUARI FEBRUARY FEB PEB", "MARET MARCH MAR MRT", "APRIL APR", "MEI MAY", "JUNI JUNE JUN",
        "JULI JULY JUL", "AGUSTUS AUGUST AGU AGT AGS AUG", "SEPTEMBER SEPT SEP", "OKTOBER OCTOBER OKT OCT", "NOVEMBER NOPEMBER NOV NOP", "DESEMBER DECEMBER DES DEC",
    }.SelectMany((nama, i) => nama.Split(' ').Select(n => (n, i + 1))).ToDictionary(x => x.n, x => x.Item2);

    [GeneratedRegex(@"(?<![\d]|v\.?)(\d{4})[-/.](\d{1,2})[-/.](\d{1,2})(?!\d)", RegexOptions.IgnoreCase)] // "V.2026.9.2" adalah versi mesin kasir
    private static partial Regex TahunDulu();
    [GeneratedRegex(@"(?<![\d.,])(\d{1,2})\s?([-/.])\s?(\d{1,2})\s?\2\s?(\d{4}|\d{2})(?!\d)")]
    private static partial Regex HariDulu();
    // Tiga digit di depan berarti garis tabel terbaca sebagai angka 1. "20.000" di belakang adalah harga, bukan tahun.
    [GeneratedRegex(@"(?<!\d)(1?\d{1,2})[\s\-/.,']*([A-Za-z0][A-Za-z0-9|!]{2,9}?)[\s\-/.,']*(\d{4}|\d{2})(?!\d|[.,]\d)")]
    private static partial Regex NamaBulan();
    [GeneratedRegex(@"\b([A-Za-z0][A-Za-z0-9|!]{2,8})[\s.]*(\d{1,2})\s*,?\s+(\d{4})(?!\d)")]
    private static partial Regex BulanDulu();
    [GeneratedRegex(@"(?<=[\d/\-.])[Oo](?![A-Za-z])|[Oo](?=[\d/])")]
    private static partial Regex HurufO();
    [GeneratedRegex(@"[\u2010-\u2015\u2212~]")]
    private static partial Regex TandaHubung();

    [GeneratedRegex(@"\b(tanggal|tangga\w|tgl|tg[l1i]|date|waktu|transaksi)\b", RegexOptions.IgnoreCase)]
    private static partial Regex KataTanggal();
    [GeneratedRegex(@"\b(tanggal|tgl|waktu)\s*(faktur|nota|transaksi|penjualan|pembelian|pemesanan|buka|bayar|invoice)\b", RegexOptions.IgnoreCase)]
    private static partial Regex JudulTanggalNota();
    [GeneratedRegex(@"\b(jatuh|tempo|jt|pengukuh\w*|berlaku|exp|expired?|kadaluarsa|kedaluwarsa|hangus|periode|hingga|sampai|s/d|sejak|promo)\b", RegexOptions.IgnoreCase)]
    private static partial Regex BukanTanggalNota();
    [GeneratedRegex(@"\d{4}")]
    private static partial Regex TahunLengkap();
    [GeneratedRegex(@"\b\d{1,2}[:.]\d{2}([:.]\d{2})?\b")]
    private static partial Regex Jam();

    /// <summary>Tanggal pertama di satu baris yang masuk akal: tidak di masa depan dan tidak lebih tua dari 10 tahun.</summary>
    public static DateOnly? Cari(string teks, DateOnly hariIni) => CariLengkap(teks, hariIni)?.Tanggal;

    /// <summary>
    /// Apakah baris ini berisi tanggal, bukan barang. Berbeda dari <see cref="Cari"/>, tanggal di masa depan (jatuh tempo, masa berlaku)
    /// ikut dihitung asalkan tahunnya ditulis lengkap atau ada kata penandanya. "7 Januari 2027" bukan barang seharga 2.027.
    /// </summary>
    public static bool BarisTanggal(string teks, DateOnly hariIni) =>
        Cari(teks, hariIni) is not null || Kandidat(teks).Any(k => BukanTanggalNota().IsMatch(teks) || TahunLengkap().IsMatch(teks[k.Awal..k.Akhir]));

    /// <summary>
    /// Memilih tanggal nota dari seluruh baris. Baris jatuh tempo, masa berlaku, dan pengukuhan pajak dilewati;
    /// baris yang menyebut "tanggal" atau memuat jam diutamakan.
    /// </summary>
    public static (DateOnly? Tanggal, bool Ragu) Pilih(IReadOnlyList<Baris> baris, DateOnly hariIni)
    {
        var calon = new List<(DateOnly Tanggal, int Nilai, bool Ragu)>();
        for (int i = 0; i < baris.Count; i++)
        {
            var teks = baris[i].Teks;
            if (CariLengkap(teks, hariIni) is not { } t || BukanTanggalNota().IsMatch(teks)) continue;
            int nilai = (KataTanggal().IsMatch(teks) || i > 0 && JudulTanggalNota().IsMatch(baris[i - 1].Teks) ? 2 : 0) + (Jam().IsMatch(teks[t.Akhir..]) ? 2 : 0);
            calon.Add((t.Tanggal, nilai, t.Ragu || baris[i].Yakin < PenguraiNota.BatasYakin));
        }
        if (calon.Count == 0) return (null, true);
        var pilih = calon.MaxBy(c => c.Nilai); // kalau seri, yang paling atas
        return (pilih.Tanggal, pilih.Ragu || calon.Any(c => c.Nilai == pilih.Nilai && c.Tanggal != pilih.Tanggal));
    }

    static (DateOnly Tanggal, bool Ragu, int Akhir)? CariLengkap(string teks, DateOnly hariIni)
    {
        teks = HurufO().Replace(TandaHubung().Replace(teks, "-"), "0");
        return Kandidat(teks).Where(k => k.Tanggal <= hariIni && k.Tanggal >= hariIni.AddYears(-10))
            .Select(k => ((DateOnly, bool, int, int)?)k).MinBy(k => k!.Value.Item4) is { } p ? (p.Item1, p.Item2, Math.Min(p.Item3, teks.Length)) : null;
    }

    static IEnumerable<(DateOnly Tanggal, bool Ragu, int Akhir, int Awal)> Kandidat(string teks)
    {
        foreach (var (m, d) in Semua(TahunDulu(), teks, m => Buat(m.Groups[1], N(m.Groups[2]), N(m.Groups[3]))))
            yield return (d, false, m.Index + m.Length, m.Index);
        foreach (var (m, d) in Semua(HariDulu(), teks, m => Buat(m.Groups[4], N(m.Groups[3]), N(m.Groups[1])) ?? Buat(m.Groups[4], N(m.Groups[1]), N(m.Groups[3])))) // terakhir: 12/23/2026
            yield return (d, false, m.Index + m.Length, m.Index);
        foreach (var (m, d) in Semua(NamaBulan(), teks, m => Buat(m.Groups[3], NomorBulan(m.Groups[2].Value), N(m.Groups[1]) % 100)))
            yield return (d, m.Groups[1].Length == 3, m.Index + m.Length, m.Index);
        foreach (var (m, d) in Semua(BulanDulu(), teks, m => Buat(m.Groups[3], NomorBulan(m.Groups[1].Value), N(m.Groups[2]))))
            yield return (d, false, m.Index + m.Length, m.Index);
    }

    /// <summary>Kecocokan yang bukan tanggal dilewati satu huruf saja, supaya "12 ANDI 25 Des 2026" tetap ditemukan.</summary>
    static IEnumerable<(Match, DateOnly)> Semua(Regex pola, string teks, Func<Match, DateOnly?> buat)
    {
        for (var m = pola.Match(teks); m.Success;)
        {
            if (buat(m) is { } d) { yield return (m, d); m = m.NextMatch(); }
            else m = pola.Match(teks, m.Index + 1);
        }
    }

    static int N(Group g) => int.Parse(g.Value);

    static DateOnly? Buat(Group tahun, int bulan, int hari)
    {
        int t = N(tahun);
        if (t < 100) t += 2000;
        return bulan is >= 1 and <= 12 && t is >= 2000 and <= 2100 && hari >= 1 && hari <= DateTime.DaysInMonth(t, bulan) ? new DateOnly(t, bulan, hari) : null;
    }

    /// <summary>
    /// Nomor bulan, atau 0. Nama pendek hanya boleh keliru angka-huruf ("Ju1", "0kt"), karena beda satu huruf saja sudah
    /// menjadi kata lain (JAM, MARIE). Nama panjang boleh salah satu huruf.
    /// </summary>
    static int NomorBulan(string s)
    {
        s = s.ToUpperInvariant().Replace('0', 'O').Replace('5', 'S').Replace('8', 'B').Replace('|', 'I').Replace('!', 'I');
        if (Bulan.TryGetValue(s.Replace('1', 'L'), out int b) || Bulan.TryGetValue(s.Replace('1', 'I'), out b)) return b;
        return s.Length < 6 ? 0 : Bulan.FirstOrDefault(x => x.Key.Length >= 6 && NamaToko.Jarak(s, x.Key) <= 1).Value;
    }
}
