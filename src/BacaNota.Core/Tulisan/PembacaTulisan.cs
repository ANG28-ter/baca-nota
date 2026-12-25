using System.Text.RegularExpressions;
using OpenCvSharp;

namespace BacaNota.Core;

/// <summary>Hasil baca nota bertabel yang diisi tangan. Yang tidak ditemukan bernilai null atau kosong.</summary>
public sealed record HasilTulisan(DateOnly? Tanggal, bool TanggalYakin, string? NamaToko, List<ItemHasil> Item, long Potongan, long Total, bool TotalTertulis, bool Cocok);

/// <summary>
/// Membaca nota kontan bertabel ("NAMA BARANG", "HARGA", "JUMLAH") yang diisi tulisan tangan. Setiap kotak dibaca dari beberapa
/// potongan dan dua model, harganya dinilai lewat peluang, lalu barang, potongan, dan total dipilih bersama-sama.
/// </summary>
public static partial class PembacaTulisan
{
    [GeneratedRegex(@"^[-.,: ]*[0oO]{2,3}$")]
    private static partial Regex EkorNol();
    [GeneratedRegex(@"\p{L}{3}.*[-−–] ?\w{2,7}$")]
    private static partial Regex KeteranganBerpotongan();
    [GeneratedRegex(@"\b[T7][T1I7l]\b")]
    private static partial Regex TandaTT();

    static readonly string[] PenandaTabel = ["NAMABARANG", "JUMLAH", "HARGA"];
    static readonly string[] KepalaJumlah = ["JUMLAH"], KepalaHarga = ["JUMLAH", "HARGA", "HARGA@", "JUMLAHHARGA", "TOTAL"], KataTotal = ["JUMLAHRP", "JUMLAHRP.", "TOTAL", "TOTALRP"];

    /// <summary>Satu kotak tulisan dengan bacaannya.</summary>
    sealed class Kotak : IDisposable
    {
        readonly Mat foto;
        readonly MesinTulisan mesin;
        readonly Mat[] potongan = new Mat[3];
        readonly Bingkai?[] bingkai = new Bingkai?[6];
        double[]? harga;

        public Kotak(Mat foto, Point2f[] sudut, MesinTulisan mesin)
        {
            (this.foto, this.mesin, Sudut) = (foto, mesin, sudut);
            X0 = sudut.Min(p => p.X); X1 = sudut.Max(p => p.X);
            X = sudut.Average(p => (double)p.X); Y = sudut.Average(p => (double)p.Y);
            Tinggi = MesinTulisan.Jarak(sudut[0], sudut[3]);
            Miring = (sudut[1].Y - sudut[0].Y) / Math.Max(1, sudut[1].X - sudut[0].X);
        }

        public Point2f[] Sudut { get; }
        public double X0 { get; }
        public double X1 { get; }
        public double X { get; }
        public double Y { get; }
        public double Tinggi { get; }
        public double Miring { get; }

        /// <summary>Nomor genap memakai model Latin, ganjil model Inggris; tiap pasangan memakai potongan yang makin longgar.</summary>
        Bingkai Ambil(int i)
        {
            if (bingkai[i] is { } b) return b;
            var p = potongan[i / 2] ??= MesinTulisan.Potong(foto, i < 2 ? Sudut : MesinTulisan.Lebarkan(Sudut, i < 4 ? 0.12f : 0.25f));
            return bingkai[i] = mesin.Kenali(p, i % 2 == 1);
        }

        public (string Teks, double Yakin) Pertama => Ambil(0).Terkuat();
        public IReadOnlyList<Bingkai> Empat => field ??= [Ambil(0), Ambil(1), Ambil(2), Ambil(3)];
        public IReadOnlyList<Bingkai> Enam => field ??= [.. Empat, Ambil(4), Ambil(5)];
        public IReadOnlyList<(string Teks, double Yakin)> Bacaan => field ??= [.. Empat.Select(b => b.Terkuat())];
        public string Teks => Bacaan.OrderByDescending(b => b.Teks.Length > 0).ThenByDescending(b => b.Yakin).First().Teks;
        public double[] Harga => harga ??= [.. PenilaiHarga.Nilai(Enam).Select(v => v / 1.5)]; // enam bacaan, disetarakan dengan empat
        public bool AdaAngka(int banyak) => Bacaan.Any(b => b.Teks.Count(char.IsAsciiDigit) >= banyak);
        public double Mirip(string[] kata) => Bacaan.Max(b => kata.Max(k => PembacaTulisan.Mirip(b.Teks, k)));
        public void Dispose() { foreach (var p in potongan) p?.Dispose(); }
    }

    /// <summary>Apakah bacaan pertama memuat kepala tabel nota. Struk kasir hampir tidak pernah punya, jadi tidak ikut melambat.</summary>
    public static bool AdaTabel(IEnumerable<KotakTeks> kotak) => kotak.Any(k => PenandaTabel.Any(n => Mirip(k.Teks, n) >= 0.6));

    /// <summary>Memuat model, membaca satu nota, lalu melepas model lagi.</summary>
    public static HasilTulisan? Baca(Mat foto, DateOnly hariIni)
    {
        using var mesin = new MesinTulisan();
        return Baca(foto, hariIni, mesin);
    }

    /// <returns>Null kalau foto ini bukan nota bertabel atau tabelnya tidak ditemukan.</returns>
    public static HasilTulisan? Baca(Mat foto, DateOnly hariIni, MesinTulisan mesin, bool cariLogo = true)
    {
        var kotak = mesin.CariKotak(foto).Select(b => new Kotak(foto, b, mesin)).Where(k => k.Tinggi > 7).ToList();
        try
        {
            // Bacaan pertama cukup untuk tahu ada tabelnya atau tidak; foto lain tidak perlu dibaca lebih jauh.
            mesin.Serentak(kotak, k => k.Pertama);
            if (!kotak.Any(k => PenandaTabel.Any(n => Mirip(k.Pertama.Teks, n) >= 0.6))) return null;
            mesin.Serentak(kotak, k => k.Bacaan);
            kotak.RemoveAll(k => k.Teks.Length == 0 && Buang(k));
            GabungkanHargaTerbelah(foto, kotak, mesin);
            return Uraikan(foto, kotak, hariIni, mesin, cariLogo);
        }
        finally { foreach (var k in kotak) k.Dispose(); }
        static bool Buang(Kotak k) { k.Dispose(); return true; }
    }

    /// <summary>"Rp 12" dan "-000" yang dianggap dua tulisan disatukan lagi.</summary>
    static void GabungkanHargaTerbelah(Mat foto, List<Kotak> kotak, MesinTulisan mesin)
    {
        foreach (var ekor in kotak.ToList())
        {
            if (!ekor.Bacaan.Any(b => EkorNol().IsMatch(b.Teks))) continue;
            var depan = kotak.Where(q => q != ekor && ekor.X > q.X && Math.Abs(ekor.Y - q.Y - ekor.Miring * (ekor.X - q.X)) < 0.6 * ekor.Tinggi
                && ekor.X0 - q.X1 < 0.8 * ekor.Tinggi && q.AdaAngka(1)).MaxBy(q => q.X1);
            if (depan is null) continue;
            kotak.Remove(ekor); kotak.Remove(depan);
            kotak.Add(Satukan(foto, depan, ekor, mesin));
            ekor.Dispose(); depan.Dispose();
        }
    }

    static Kotak Satukan(Mat foto, Kotak a, Kotak b, MesinTulisan mesin) => new(foto, MesinTulisan.Urutkan(Cv2.MinAreaRect(a.Sudut.Concat(b.Sudut)).Points()), mesin);

    static HasilTulisan? Uraikan(Mat foto, List<Kotak> kotak, DateOnly hariIni, MesinTulisan mesin, bool cariLogo)
    {
        double miring = Median(kotak.OrderByDescending(k => k.X1 - k.X0).Take(8).Select(k => k.Miring));
        double Tegak(Kotak k) => k.Y - miring * k.X; // tinggi setelah kemiringan nota dibuang

        // ---- kepala tabel ----
        // "NAMA" saja mudah tertukar dengan "NOTA NO", jadi kepala yang lengkap didahulukan.
        var nama = Cari(kotak, ["NAMABARANG"]) ?? Cari(kotak, ["NAMA"]);
        double satuan = Math.Clamp((nama?.Tinggi ?? Median(kotak.Select(k => k.Tinggi))) / 13, 0.7, 6);
        bool DiKolom(Kotak q, Kotak kepala, double lebarMin) => Math.Abs(q.X - (kepala.X - (q.Y - kepala.Y) * miring)) < 0.75 * Math.Max(kepala.X1 - kepala.X0, lebarMin * satuan);
        Kotak? kolom;
        if (nama is null) kolom = Cari(kotak, KepalaJumlah) ?? Cari(kotak, KepalaHarga);
        else
        {
            var sebaris = kotak.Where(k => k.X > nama.X1 && Math.Abs(Tegak(k) - Tegak(nama)) < 1.3 * Math.Max(k.Tinggi, nama.Tinggi)).ToList();
            kolom = sebaris.Where(k => k.Mirip(KepalaHarga) >= 0.6)
                .Select(k => (Kepala: k, Isi: kotak.Count(q => Tegak(q) > Tegak(k) + 6 * satuan && DiKolom(q, k, 40) && q.AdaAngka(2))))
                .Where(k => k.Isi > 0).OrderByDescending(k => k.Isi).ThenByDescending(k => k.Kepala.X).Select(k => k.Kepala).FirstOrDefault()
                ?? kotak.Where(k => Tegak(k) > Tegak(nama) + 6 * satuan && k.X > nama.X1 && k.AdaAngka(2)).MinBy(Tegak);
        }
        if (kolom is null) return null;
        Kotak[] kepala = nama is null ? [kolom] : kolom.Mirip(KepalaHarga) >= 0.6 ? [nama, kolom] : [nama];
        double garis = kepala.Average(Tegak), tinggiKepala = Median(kepala.Select(k => k.Tinggi));
        var diAtas = kotak.Where(k => Tegak(k) < garis - 0.9 * tinggiKepala).ToList();
        var diBawah = kotak.Where(k => Tegak(k) > garis + 6 * satuan && !kepala.Contains(k)).ToList();

        // ---- kolom harga, potongan, total ----
        var harga = diBawah.Where(k => DiKolom(k, kolom, 40) && k.AdaAngka(2) && k.X1 - k.X0 > 1.1 * k.Tinggi).OrderBy(Tegak).ToList();
        if (harga.Count == 0) return null;
        var lain = diBawah.Except(harga).ToList();
        var potongan = lain.Where(k => (nama is null || k.X >= nama.X) && k.Bacaan.Any(b => b.Teks.StartsWith('-') || b.Teks.StartsWith('−') || b.Teks.StartsWith('–'))).OrderBy(Tegak).LastOrDefault();
        mesin.Serentak([.. harga, .. potongan is null ? Array.Empty<Kotak>() : [potongan]], k => k.Harga);
        Kotak? total = null;
        if (harga.Count >= 2)
        {
            var akhir = harga[^1];
            bool berlabel = lain.Any(k => k.X < akhir.X0 && Math.Abs(Tegak(k) - Tegak(akhir)) < 0.8 * akhir.Tinggi && k.Mirip(KataTotal) >= 0.75);
            bool terpisah = Tegak(akhir) - Tegak(harga[^2]) > 3.5 * Median(harga.Select(k => k.Tinggi));
            bool jumlahnya = harga.Count >= 3 && PencocokHitungan.Cari([.. harga.SkipLast(1).Select(k => k.Harga)], akhir.Harga, null) is { Cocok: true, Nilai: > -3 };
            if (potongan is not null && Tegak(potongan) < Tegak(akhir) || berlabel || terpisah || jumlahnya) { total = akhir; harga.RemoveAt(harga.Count - 1); }
        }
        // Tanda minusnya sering tidak terbaca: tulisan pendek di kolom harga satuan, di antara barang terakhir dan total.
        if (total is not null && potongan is null && nama is not null)
            potongan = lain.Where(k => Tegak(k) > Tegak(harga[^1]) + 15 * satuan && Tegak(k) < Tegak(total) - 8 * satuan && k.X > nama.X && k.X < total.X0 && k.Teks.Replace(" ", "").Length <= 6).MaxBy(k => k.X);
        if (total is null) potongan = null;
        // Keterangan dan potongannya kadang menjadi satu kotak ("Retur -5.000"). Nilainya lalu hanya diambil dari selisih.
        bool berpotongan = total is not null && lain.Any(k => Tegak(k) > Tegak(harga[^1]) + 15 * satuan && Tegak(k) < Tegak(total) - 8 * satuan && k.Bacaan.Any(b => KeteranganBerpotongan().IsMatch(b.Teks)));
        var hitungan = PencocokHitungan.Cari([.. harga.Select(k => k.Harga)], total?.Harga, potongan?.Harga ?? (berpotongan ? new double[PenilaiHarga.Banyak] : null));

        // ---- nama barang ----
        var item = new List<ItemHasil>();
        double batas = garis;
        for (int i = 0; i < harga.Count; i++)
        {
            var h = harga[i];
            double bawah = Tegak(h) + 0.95 * h.Tinggi;
            var bagian = lain.Where(q => q != potongan && Tegak(q) > batas + 4 * satuan && Tegak(q) < bawah && q.X < h.X - 10 * satuan)
                .OrderBy(q => Math.Round((Tegak(q) - garis) / Math.Max(8 * satuan, h.Tinggi * 0.9))).ThenBy(q => q.X).ToList();
            var kata = new List<string>();
            long banyak = 1;
            bool ban = false;
            foreach (var q in bagian)
            {
                var teks = q.Teks.Trim(' ', '.');
                int angka = teks.Count(char.IsAsciiDigit);
                if (nama is not null && q.X < nama.X0 && (teks.Length <= 1 || teks.Length == 2 && teks.All(c => char.IsAsciiDigit(c) || c is 'I' or 'l' or '|')))
                {
                    // Kolom banyaknya. Hanya angka yang dibaca sama oleh semua model yang dipakai.
                    if (int.TryParse(teks, out var n) && n is > 1 and < 100 && q.Bacaan.All(b => b.Teks.Trim(' ', '.') == teks) && hitungan.Harga[i] % n == 0) banyak = n;
                    continue;
                }
                if (nama is not null && q.X > nama.X1 && angka * 2 > teks.Length) continue; // harga satuan
                if (angka >= 4 && angka >= 0.6 * teks.Length && PenilaiDaftar.Nilai(q.Empat, PenilaiDaftar.UkuranBan) is var u && u[1].Selisih < -5) { kata.Add(u[0].Nilai); ban = true; }
                else if (NamaTerbaik(q) is { Length: > 0 } n) kata.Add(n);
            }
            var tulisan = string.Join(' ', kata);
            if (ban) tulisan = TandaTT().Replace(tulisan, "TT"); // ban yang memakai ban dalam
            item.Add(new(Kosakata.BetulkanFrasa(tulisan, 0.5), banyak, hitungan.Harga[i] / banyak, hitungan.Harga[i], true));
            batas = bawah - 4 * satuan;
        }

        // "14/" dan "11" yang terpisah disatukan sebagai calon tambahan.
        var berangka = diAtas.Where(k => MungkinTanggal(k.Teks, 2)).ToList();
        var pasangan = (from a in berangka from b in berangka where a != b && b.X > a.X && b.X0 - a.X1 < 0.6 * a.Tinggi && Math.Abs(Tegak(a) - Tegak(b)) < 0.6 * a.Tinggi select Satukan(foto, a, b, mesin)).ToList();
        var (tanggal, yakin) = CariTanggal([.. diAtas, .. pasangan], Tegak, satuan, hariIni);
        foreach (var p in pasangan) p.Dispose();
        string? toko = null;
        if (cariLogo && nama is not null)
        {
            // Logo biasanya di pojok dan tidak ikut terkotak, jadi areanya sedikit lebih lebar dari tulisan yang ditemukan.
            double kiri = kotak.Min(k => k.X0), kanan = kotak.Max(k => k.X1), tepi = 0.15 * (kanan - kiri);
            toko = PembacaLogo.Cari(foto, Rect.FromLTRB((int)(kiri - tepi), 0, (int)Math.Ceiling(kanan + tepi), (int)(nama.Y - nama.Tinggi)), satuan, mesin);
        }
        return new(tanggal, yakin, toko, item, hitungan.Potongan, hitungan.Total, total is not null, hitungan.Cocok);
    }

    static bool MungkinTanggal(string teks, int angkaMin)
    {
        teks = teks.Replace(" ", "");
        int angka = teks.Count(char.IsAsciiDigit);
        return angka >= angkaMin && teks.Length <= 10 && angka >= 0.6 * teks.Length;
    }

    static (DateOnly?, bool) CariTanggal(List<Kotak> diAtas, Func<Kotak, double> tegak, double satuan, DateOnly hariIni)
    {
        (Kotak Kotak, (int Hari, int Bulan, int Tahun) Nilai, double Selisih)? terbaik = null;
        var daftar = new Lazy<List<(string, (int, int, int), double)>>(() => PenilaiDaftar.Tanggal(hariIni));
        foreach (var k in diAtas)
        {
            if (!MungkinTanggal(k.Teks, 3)) continue;
            var n = PenilaiDaftar.Nilai(k.Empat, daftar.Value);
            // Hari dan bulan yang sama dengan dan tanpa tahun bukan pesaing.
            double kedua = n.Skip(1).First(x => (x.Nilai.Item1, x.Nilai.Item2) != (n[0].Nilai.Item1, n[0].Nilai.Item2)).Selisih;
            if (terbaik is null || kedua < terbaik.Value.Selisih) terbaik = (k, n[0].Nilai, kedua);
        }
        if (terbaik is not { Selisih: < -5 } t) return (null, false);

        var (hari, bulan, tahun) = t.Nilai;
        bool terbaca = tahun != 0;
        int wajar = PenilaiDaftar.TahunWajar(hari, bulan, hariIni);
        if (!terbaca)
        {
            // Tahun sering ditulis di kotak sendiri di bawah tanggalnya.
            var calon = Enumerable.Range(0, 5).Select(i => ($"{(wajar - i) % 100:00}", wajar - i, -6.0 * i)).ToList();
            var kotakTahun = diAtas.FirstOrDefault(q => q != t.Kotak && Math.Abs(q.X - t.Kotak.X) < 60 * satuan && tegak(q) > tegak(t.Kotak) && tegak(q) - tegak(t.Kotak) < 45 * satuan);
            tahun = wajar;
            if (kotakTahun is not null) (tahun, terbaca) = (PenilaiDaftar.Nilai(kotakTahun.Empat, calon)[0].Nilai, true);
        }
        return DateTime.DaysInMonth(tahun, bulan) < hari ? (null, false) : (new DateOnly(tahun, bulan, hari), terbaca && t.Selisih < -10);
    }

    /// <summary>Bacaan yang paling didukung semua potongan dan kedua model, dengan sedikit dorongan untuk kata yang dikenal.</summary>
    static string NamaTerbaik(Kotak k)
    {
        var calon = new HashSet<string>();
        foreach (var (t, _) in k.Bacaan)
        {
            if (t.Length == 0) continue;
            var frasa = Kosakata.BetulkanFrasa(t, 0.5);
            if (frasa != t) return frasa;
            calon.Add(string.Join(' ', t.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => Kosakata.MerekTerdekat(w) ?? w)));
        }
        return calon.Count == 0 ? "" : calon.MaxBy(c => PenilaiDaftar.NilaiTeks(k.Enam, c) + 8 * c.Split(' ').Count(w => w.Length > 2 && Kosakata.Dikenal(w)))!.Trim(' ', '.', '-');
    }

    static Kotak? Cari(IEnumerable<Kotak> kotak, string[] kata) => kotak.Select(k => (Kotak: k, Mirip: k.Mirip(kata))).Where(k => k.Mirip >= 0.6).OrderByDescending(k => k.Mirip).Select(k => k.Kotak).FirstOrDefault();

    static double Median(IEnumerable<double> nilai)
    {
        var n = nilai.Order().ToArray();
        return n.Length == 0 ? 0 : (n[(n.Length - 1) / 2] + n[n.Length / 2]) / 2;
    }

    /// <summary>Kemiripan 0 sampai 1 dari potongan-potongan yang sama (Ratcliff-Obershelp), tanpa spasi dan huruf besar.</summary>
    static double Mirip(string a, string b)
    {
        a = a.ToUpperInvariant().Replace(" ", "");
        return a.Length + b.Length == 0 ? 0 : 2.0 * Sama(a, b) / (a.Length + b.Length);
        static int Sama(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
        {
            int panjang = 0, pa = 0, pb = 0;
            for (int i = 0; i < a.Length; i++)
                for (int j = 0; j < b.Length; j++)
                {
                    int n = a[i..].CommonPrefixLength(b[j..]);
                    if (n > panjang) (panjang, pa, pb) = (n, i, j);
                }
            return panjang == 0 ? 0 : panjang + Sama(a[..pa], b[..pb]) + Sama(a[(pa + panjang)..], b[(pb + panjang)..]);
        }
    }
}
