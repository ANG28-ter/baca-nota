using System.Text.RegularExpressions;

namespace BacaNota.Core;

/// <summary>
/// Mencari nama toko atau perusahaan di kepala nota: membedakannya dari judul dokumen, alamat, slogan, dan penerima.
/// Aturannya disusun dari struk dan faktur Indonesia sungguhan.
/// </summary>
public static partial class PengenalToko
{
    const RegexOptions Opsi = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    // Struk jaringan ritel sering mencetak namanya sebagai logo yang tidak terbaca OCR. Yang terbaca adalah nama perusahaan
    // atau alamat situsnya ("Pasti", boleh di mana saja). Merek hanya dicari di kepala nota, karena juga dipakai nama barang.
    static readonly (string Nama, string[] Pasti, string Merek)[] Jaringan =
    [
        ("Alfamidi", ["MIDIUTAMAINDONESIA"], "ALFAMIDI"),
        ("Alfamart", ["SUMBERALFARIATRIJAYA"], "ALFAMART"),
        ("Indogrosir", ["INTICAKRAWALACITRA"], "INDOGROSIR"),
        ("Indomaret", ["INDOMARCOPRISMATAMA", "KLIKINDOMARET", "KONTAKINDOMARET"], "INDOMARET"),
        ("Super Indo", ["LIONSUPERINDO", "SUPERINDOCOID"], "SUPERINDO"),
        ("Hypermart", ["MATAHARIPUTRAPRIMA", "HYPERMARTCOID"], "HYPERMART"),
        ("Transmart", ["TRANSRETAILINDONESIA"], "TRANSMART"),
        ("Lotte Grosir", ["LOTTESHOPPINGINDONESIA"], "LOTTEGROSIR"),
        ("Yogya", ["AKURPRATAMA"], "TOSERBAYOGYA"),
        ("Hero", ["HEROSUPERMARKET"], "HEROSUPERMARKET"),
        ("SPBU Pertamina", [], "PERTAMINA"),
    ];

    static readonly string[] Judul =
    [
        "BUKTIPEMBAYARAN", "BUKTITRANSAKSI", "BUKTIPEMBELIAN", "STRUKBELANJA", "STRUKPEMBAYARAN", "STRUKPESANAN", "STRUKPEMBELIAN", "SLIPPEMBAYARAN", "PREVIEWSTRUK",
        "FAKTURPENJUALAN", "FAKTURPEMBELIAN", "FAKTURPEMESANAN", "NOTAKONTAN", "NOTAPENJUALAN", "NOTAPEMBELIAN", "SALESINVOICE", "TANDATERIMA", "SURATJALAN",
        "SELAMATDATANG", "SELAMATBELANJA", "TERIMAKASIH", "PRINTBILL", "CASHRECEIPT", "DUPLIKAT", "KWITANSI", "KUITANSI", "INVOICE", "RECEIPT", "PESANAN", "REPRINT",
        "WELCOME", "FAKTUR", "SALINAN", "STRUK", "LUNAS", "NOTA", "COPY", "BILL",
    ];

    [GeneratedRegex(@"^\W*nama\s*(?:toko|usaha|merchant|outlet)\s*[:=]\s*(?<nama>.{3,})$", Opsi)]
    private static partial Regex Berlabel();
    [GeneratedRegex(@"^\W*(kepada|yth|tuan|nyonya|ny|bpk|bapak|ibu|ditagih|dikirim|kirim|pelanggan|customer|cust|pemesan|pembeli|konsumen|penerima|untuk|nama|kasir|cashier|operator|opr|staff|member)\b|^\W*(toko|dari)\s*:", Opsi)]
    private static partial Regex Penerima();
    [GeneratedRegex(@"^\W*(j[l1i]n?|jalan|ruko|rukan|gedung|gd|komplek|kompleks|komp|perum\w*|blok|lantai|lt|kec|kecamatan|kel|kelurahan|kab|kabupaten|kota|desa|dusun|rt|rw|telp|tlp|telepon|phone|ph|hp|wa|fax|npwp|npp|email|www|ig|fb|no|nomor|alamat|tanggal|tgl|date|waktu|jam|meja|table|bon|ref|id|menyediakan|menjual|melayani|menerima|indonesia)\b"
        + @"|\b(rt|rw|kec|kel|kab|telp|npwp|kode\s?pos)\b|\bno\.?\s?\d|\bkm\.?\s?\d|\blt\.?\s?\d|\d{5,}|@|www\.|\.com|\.id\b|pengukuh", Opsi)]
    private static partial Regex Alamat();
    [GeneratedRegex(@"\b(jakarta|jawa|banten|sumatera|kalimantan|sulawesi|bali|yogyakarta|jogjakarta|indonesia|surabaya|bandung|semarang|tangerang|bekasi|bogor|depok|medan|utara|selatan|barat|timur|tengah)\b|,.*,", Opsi)]
    private static partial Regex Daerah();
    [GeneratedRegex(@"\s*/?\s*\(?(?:\+?62|0)\d[\d\- ]{6,}\W*$")]
    private static partial Regex TeleponDiUjung();
    [GeneratedRegex(@"^\W*(toko|tk|warung|wr|kedai|kantin|depot|rumah makan|rm|resto|restoran|restaurant|cafe|kafe|bakery|apotek|apotik|swalayan|minimarket|supermarket|grosir|agen|pangkalan|koperasi|kopkar|catering|katering|dapur|butik)\b"
        + @"|\b(swalayan|supermarket|minimarket|mart|market|shop|store|bakery|resto|restoran|restaurant|cafe|kafe|coffee|toserba|catering|katering)\W*(?:$|cabang\b)", Opsi)]
    private static partial Regex JenisUsaha();
    [GeneratedRegex(@"^\W*(pt|cv|ud|pd|fa|tb)\b", Opsi)]
    private static partial Regex BadanUsaha();
    [GeneratedRegex(@"^\W*((toko|warung|kedai|kantin|depot|rumah|makan|resto|restoran|restaurant|cafe|kafe|bakery|apotek|swalayan|minimarket|supermarket|grosir|koperasi|catering|shop|store|market|coffee|pt|cv|ud|masakan|padang)\W*)+$", Opsi)]
    private static partial Regex HanyaKataUmum();

    /// <summary>Potongan teks yang berdekatan di satu baris. Kolom kanan faktur menjadi potongan sendiri.</summary>
    sealed record Potongan(string Teks, double X0, double X1, double Tinggi, double Yakin, int Baris);

    /// <param name="akhirKepala">Baris pertama yang sudah berisi barang, total, atau judul kolom.</param>
    public static (string? Nama, bool Ragu) Cari(IReadOnlyList<Baris> baris, int akhirKepala, IReadOnlyCollection<string> dikenal, DateOnly hariIni)
    {
        var potongan = baris.Take(Math.Min(akhirKepala, 12)).SelectMany(Pecah).ToList();
        foreach (var teks in baris.Take(8).Select(b => b.Teks).Concat(potongan.Select(p => p.Teks)))
            if (NamaToko.Cocokkan(teks, dikenal) is { } cocok) return (cocok, false);
        foreach (var p in potongan)
            if (Berlabel().Match(p.Teks) is { Success: true } m) return (Rapikan(m.Groups["nama"].Value), p.Yakin < PenguraiNota.BatasYakin);
        if (CariJaringan(baris, potongan) is { } jaringan) return (jaringan, false);

        var median = potongan.Select(p => p.Tinggi).Order().ElementAtOrDefault(potongan.Count / 2);
        var calon = potongan.Where(p => !DiBawahPenerima(p, potongan) && Layak(p.Teks, hariIni)).Select(p => (Isi: p, Nilai: Nilai(p, median))).OrderByDescending(c => c.Nilai).ToList();
        if (calon.Count == 0) return (null, true);
        var (pilih, nilai) = calon[0];
        bool adaPetunjuk = JenisUsaha().IsMatch(Awal(pilih.Teks)) || BadanUsaha().IsMatch(pilih.Teks);
        bool adaSaingan = calon.Skip(1).Any(c => nilai - c.Nilai < 0.7 && NamaToko.Kemiripan(c.Isi.Teks, pilih.Teks) < 0.8);
        return (Rapikan(Awal(pilih.Teks) + Sambungan(pilih, potongan)), pilih.Yakin < PenguraiNota.BatasYakin || !adaPetunjuk && adaSaingan);
    }

    static IEnumerable<Potongan> Pecah(Baris b, int nomor)
    {
        Potongan? p = null;
        foreach (var k in b.Kotak)
        {
            if (p is not null && k.X0 - p.X1 <= 1.2 * Math.Max(k.Tinggi, p.Tinggi))
                p = new(p.Teks + " " + k.Teks, p.X0, k.X1, Math.Max(p.Tinggi, k.Tinggi), Math.Min(p.Yakin, k.Yakin), nomor);
            else
            {
                if (p is not null) yield return p;
                p = new(BakukanJenisUsaha(k), k.X0, k.X1, k.Tinggi, k.Yakin, nomor);
            }
        }
        if (p is not null) yield return p;
    }

    /// <summary>"SPOTEK KENANGA": hanya jenis usahanya yang dibetulkan. Sisanya nama diri, yang boleh dieja bagaimana saja.</summary>
    static string BakukanJenisUsaha(KotakTeks k)
    {
        int spasi = k.Teks.IndexOf(' ');
        if (spasi < 0 || JenisUsaha().IsMatch(k.Teks)) return k.Teks;
        var betul = Kosakata.Betulkan(k.Teks[..spasi], k.Yakin) + k.Teks[spasi..];
        return JenisUsaha().IsMatch(betul) ? betul : k.Teks;
    }

    static string? CariJaringan(IReadOnlyList<Baris> baris, List<Potongan> kepala)
    {
        var semua = baris.Select(b => Huruf(b.Teks)).ToList();
        var atas = kepala.Select(p => Huruf(p.Teks)).ToList();
        foreach (var j in Jaringan)
            if (atas.Any(t => Memuat(t, j.Merek)) || j.Pasti.Any(k => semua.Any(t => Memuat(t, k)))) return j.Nama;
        return null;
    }

    static string Huruf(string s) => new(s.ToUpperInvariant().Where(char.IsLetter).ToArray());

    /// <summary>Apakah teks memuat kata itu, dengan toleransi salah baca sebanding panjangnya.</summary>
    static bool Memuat(string teks, string kata)
    {
        if (teks.Contains(kata, StringComparison.Ordinal)) return true;
        int toleransi = kata.Length >= 16 ? 3 : kata.Length >= 12 ? 2 : kata.Length >= 8 ? 1 : 0;
        if (toleransi == 0) return false;
        for (int n = kata.Length - toleransi; n <= kata.Length + toleransi; n++)
            for (int i = 0; i + n <= teks.Length; i++)
                if (NamaToko.Jarak(teks.Substring(i, n), kata) <= toleransi) return true;
        return false;
    }

    static bool Layak(string teks, DateOnly hariIni)
    {
        teks = Awal(teks);
        var huruf = Huruf(teks);
        return huruf.Length >= 3 && teks.Count(char.IsDigit) < huruf.Length
            && !Alamat().IsMatch(teks) && !Penerima().IsMatch(teks) && !HanyaKataUmum().IsMatch(teks)
            && !Judul.Any(j => j.Length >= 8 ? Memuat(huruf, j) : huruf == j)
            && PenguraiTanggal.Cari(teks, hariIni) is null;
    }

    static double Nilai(Potongan p, double median)
    {
        var teks = Awal(p.Teks);
        return (JenisUsaha().IsMatch(teks) ? 3 : BadanUsaha().IsMatch(teks) ? 2.5 : 0)
            + Math.Clamp(p.Tinggi / Math.Max(1, median), 0.6, 2) // nama toko biasanya dicetak paling besar
            - (Daerah().IsMatch(teks) ? 1.5 : 0)
            - 0.3 * p.Baris;
    }

    /// <summary>"Kepada :" berdiri sendiri, dan namanya tepat di bawahnya.</summary>
    static bool DiBawahPenerima(Potongan p, List<Potongan> semua) =>
        semua.Any(q => q.Baris == p.Baris - 1 && Penerima().IsMatch(q.Teks) && q.Teks.TrimEnd().EndsWith(':') && p.X0 < q.X1 && q.X0 < p.X1);

    /// <summary>Nama perusahaan panjang di faktur sering terlipat: "CV. Boga Rasa Distribusi" lalu "Sejahtera", rata kiri dan sama besar.</summary>
    static string Sambungan(Potongan p, List<Potongan> semua)
    {
        if (!BadanUsaha().IsMatch(p.Teks)) return "";
        var bawah = semua.FirstOrDefault(q => q.Baris == p.Baris + 1 && Math.Abs(q.X0 - p.X0) < p.Tinggi * 0.5 && q.X1 < p.X1 && q.Tinggi / p.Tinggi is > 0.8 and < 1.25);
        return bawah is not null && bawah.Teks.Split(' ').Length <= 2 && bawah.Teks.All(c => char.IsLetter(c) || c == ' ') && !Alamat().IsMatch(bawah.Teks) && !Daerah().IsMatch(bawah.Teks) ? " " + bawah.Teks : "";
    }

    static string Awal(string teks) => TeleponDiUjung().Replace(teks, "");

    static string Rapikan(string nama) => nama.Trim(' ', '.', ',', '-', '*', '=', ':', '/', '|', '"', '\'', '“', '”', '_');
}
