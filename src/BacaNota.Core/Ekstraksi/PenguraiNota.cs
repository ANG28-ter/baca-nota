using System.Text.RegularExpressions;

namespace BacaNota.Core;

/// <summary>Mengubah baris teks OCR menjadi tanggal, nama toko, item, dan total dengan aturan.</summary>
public static partial class PenguraiNota
{
    /// <summary>Di bawah angka ini hasil OCR ditandai ragu.</summary>
    public const double BatasYakin = 0.85;
    const double YakinDibetulkan = 0.8;
    /// <summary>Struk cetak hampir selalu terbaca dengan keyakinan di atas ini; angkanya tidak ditebak.</summary>
    const double BatasCetak = 0.95;

    const RegexOptions Opsi = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    [GeneratedRegex(@"\b(telp|tlp|telepon|phone|hp|fax|wa|npwp|jl|jln|jalan|kasir|cashier|meja|table|tgl|tanggal|date|jam|pukul|time|order|bill|check|trx|trans\w*|pax|guest|shift|operator|pos|struk|nota|receipt|invoice|faktur|no|kepada|tuan|toko|rt|rw|kec|kab|www|closed|server|member)\b", Opsi)]
    private static partial Regex KataKepala();
    // PPN terbaca PPM atau FPN. PB1 (pajak restoran) juga ditulis PB-1 atau P.Rest, dan terbaca PBI atau FB1.
    const string PolaPajak = @"(?<!\p{L})(?:p\.?\s?p\.?\s?[nm]|fpn|p\.\s?rest\w*|pajak|pjk|tax|[pf]b[\s\-]?[1il]|pbjt|vat)(?!\p{L})";
    [GeneratedRegex(PolaPajak, Opsi)]
    private static partial Regex KataPajak();
    // NPWP, nomor faktur, dan kepala "FAKTUR PAJAK" memuat kata pajak, tetapi angkanya bukan uang.
    [GeneratedRegex(@"\bnpwp\b|\b(?:no|nomor|faktur|wajib|kode)\b\W*(?:seri\W*)?(?:faktur\W*)?(?:pajak|ppn|tax)\b|\b(?:tax|vat|pajak)\W*(?:id|no|nomor|reg\w*|invoice)\b", Opsi)]
    private static partial Regex NomorPajak();
    [GeneratedRegex(@"(?<![\p{L}\-])(?:dpp|dasar pengenaan\s*(?:pajak)?)\W*(?:rp\W*)?\d", Opsi)]
    private static partial Regex DasarPajak();
    // "NON PPN : DPP= 36,500" dan "PPN DIBEBASKAN : DPP= 14,208 PPN= 1,705": pajak yang tidak dipungut.
    [GeneratedRegex(@"\bnon\W*(?:ppn|pajak|pjk)\b|\b(?:ppn|pajak|pjk)\W*(?:di)?bebas", Opsi)]
    private static partial Regex TanpaPajak();
    [GeneratedRegex(PolaPajak + @"|\b(service|svc|srv|layanan|biaya|ongkir|diskon|disc\w*|potongan|promo|voucher|hemat|pembulatan|rounding|round)\b", Opsi)]
    private static partial Regex KataPenyesuaian();
    [GeneratedRegex(@"\b(diskon|disc\w*|potongan|promo|voucher|hemat)\b", Opsi)]
    private static partial Regex KataDiskon();
    [GeneratedRegex(@"\b(tunai|cash|bayar|dibayar|tender\w*|kembali|kembalian|changed?|debit|kredit|credit|kartu|card|qris|gopay|ovo|dana|shopeepay|edc|visa|master\w*|bca|bri|bni|mandiri|payment|paid)\b", Opsi)]
    private static partial Regex KataBayar();
    [GeneratedRegex(@"\b(tunai|cash|dibayar|bayar|tender\w*|payment|paid)\b", Opsi)]
    private static partial Regex KataTunai();
    [GeneratedRegex(@"\b(kembali|kembalian|changed?)\b", Opsi)]
    private static partial Regex KataKembali();
    // "Terima kasih, datang kembali" dan "barang yang dibeli tidak dapat kembali".
    [GeneratedRegex(@"\b(datang|berkunjung|belanja|barang|ditukar|dibeli|tidak|sampai|silahkan|silakan)\b", Opsi)]
    private static partial Regex BukanKembalian();
    [GeneratedRegex(@"\b(disc\w*|diskon|hemat|point|poin|tax|pajak|ppn)\b", Opsi)]
    private static partial Regex BukanTotalUang();
    [GeneratedRegex(@"^\W*(?:promo|diskon|disc\w*|hemat)\s*[\])}]\s*(?=\w*\p{L}{3})", Opsi)]
    private static partial Regex TandaPromo();
    [GeneratedRegex(@"\b(\d{1,2}(?:[.,]\d{1,2})?)\s*%")]
    private static partial Regex Persen();
    // Voucher setelah total adalah alat bayar, dan "hemat" hanya keterangan.
    [GeneratedRegex(@"\b(potongan|diskon|disc\w*)\b", Opsi)]
    private static partial Regex KataPotongan();
    [GeneratedRegex(@"\b(?:rp|idr)\b\.?\s*-?(\d{1,2})\W*$", Opsi)]
    private static partial Regex RupiahKecil();
    [GeneratedRegex(@"\d[.,]\d{3}(?!\d)|\bRp", Opsi)]
    private static partial Regex AngkaBerpemisah();
    [GeneratedRegex(@"(?<=\d[Oo]*)[Oo](?=[\dOo]*(?:ml|gr?|kg|ltr|l|cm|mm|pcs|s)\b)", Opsi)]
    private static partial Regex NolDiUkuran();
    [GeneratedRegex(@"\b(item|items|qty|pcs|pc|barang|produk|quantity)\b", Opsi)]
    private static partial Regex KataBanyaknya();
    [GeneratedRegex(@"^\W*net\w?\s*(sales|amt|amount|total)\b", Opsi)]
    private static partial Regex KataNetto();
    [GeneratedRegex(@"^\W*\d{4,}\W*(?=[A-Za-z])")]
    private static partial Regex KodeBarang();
    [GeneratedRegex(@"^\d+(?:[.,]\d+)?\s*x?\s*items?\b|^items?\s*[:=]?\s*\d+\b|^jumlah\s+(?:item|barang)\b", Opsi)]
    private static partial Regex HitunganItem();
    [GeneratedRegex(@"\b(jumlah|total)\s*\(?\s*(\+|&|dan|termasuk|incl\w*|inc|setelah|sesudah|after)\.?\s*(ppn|pajak|tax|pb\s?1)\b", Opsi)]
    private static partial Regex TotalDenganPajak();
    [GeneratedRegex(@"\b(?:(?<sub>sub\s*)?total\b\s*[:=]?\s*(?:rp|idr)?|jumlah\s*rp)\b\.?\s*\d[\d.,]*\W*$", Opsi)]
    private static partial Regex TotalDiUjung();

    [GeneratedRegex(@"(?<=\d)\s*[x×*]\s*(?=[\d@R])|(?<=\s|^)[x×*]\s*(?=\d)|(?<=\d)[x×](?=\s|$)", Opsi)]
    private static partial Regex TandaKali();
    [GeneratedRegex(@"\b(?:Rp|IDR)\b\.?\s*|\bRp\.?\s*(?=\d)", Opsi)]
    private static partial Regex TandaRupiah();
    [GeneratedRegex(@"(?<=\d[.,])\s(?=\d{3}(?![\d.,]))")]
    private static partial Regex SpasiRibuan();
    [GeneratedRegex(@"(?<![\d.,])\d{1,3}(?: \d{3})+$")]
    private static partial Regex RibuanBerspasi();
    [GeneratedRegex(@"(?<=^\d{1,3})(?=(?:pcs|kg|gr|ltr|lt|ons|bks|btl|dus|pak|ikat|butir|lbr|prs|porsi|cup)\b)", Opsi)]
    private static partial Regex JumlahMenempelSatuan();
    [GeneratedRegex(@"^(pcs|pc|kg|gr|gram|g|ons|ltr|lt|liter|l|bks|bungkus|btl|botol|dus|pak|pack|pck|ikat|butir|btr|lbr|ekor|bh|buah|biji|sak|karung|kotak|box|ea|unit|porsi|prs|cup|gelas)\.?$", Opsi)]
    private static partial Regex Satuan();

    // "Rp" tulisan tangan terbaca "xp", "Ep.", atau "p", dan titik ribuannya menjadi "-" atau ":". Lebih dari satu huruf di depan p
    // berarti kata biasa (SOP, CUP). Angka di depan p harus menempel ke harganya, supaya "2P 5.000" tetap dua pak.
    // Yang terpisah spasi hanya diterima kalau hurufnya mirip R, karena HP, SP, dan UP bisa bagian nama atau nomor telepon.
    [GeneratedRegex(@"(?<![\w.,])(?:[EFKRX]?p[.,:]?\s?|[A-Z\d]p[.,:]?)(?<harga>[1-9]\d{0,2}(?:[.,:·\-]\d{3})+)(?![\w\-]|[.,:]\d)", Opsi)]
    private static partial Regex HargaTulisan();
    [GeneratedRegex(@"(?<=\p{L}\S*\s)(?<harga>[1-9]\d{0,2}[·\-][05]00)\s*$")]
    private static partial Regex HargaBerstrip();
    // Nol yang ditulis bersambung terbaca kurang satu: "30.00". Satu digit di depan titik dibiarkan karena biasanya banyaknya barang.
    [GeneratedRegex(@"(?<=^\D*\p{L}{2}\D*\s)(?<ribu>[1-9]\d{1,2})[.,·]00$")]
    private static partial Regex HargaKurangNol();
    [GeneratedRegex(@"(?<=\p{L}.*Rp \d[\d.]*)\s+\D{1,20}$")]
    private static partial Regex EkorSetelahRupiah();

    /// <summary>Menulis ulang harga tulisan tangan menjadi "Rp 17.500", dan membuang tulisan pendek di kanannya.</summary>
    static string BakukanHarga(string teks, double yakin)
    {
        var t = HargaTulisan().Replace(teks, Tulis);
        t = HargaBerstrip().Replace(t, Tulis);
        if (yakin < BatasCetak && !KataPenyesuaian().IsMatch(t) && !KataBanyaknya().IsMatch(t) && !KataTotal(t, NamaToko.Normal(t).Replace(" ", "")))
            t = HargaKurangNol().Replace(t, "Rp ${ribu}.000");
        return t == teks ? teks : EkorSetelahRupiah().Replace(t, "");
        static string Tulis(Match m) => m.Value.StartsWith("Rp", StringComparison.OrdinalIgnoreCase) && m.Value.IndexOfAny([':', '-', '·']) < 0 ? m.Value
            : "Rp " + Regex.Replace(m.Groups["harga"].Value, "[,:·-]", ".");
    }

    enum Jenis { Item, Subtotal, Total, Penyesuaian, Bayar, Lewati }

    /// <summary>Baris yang memuat nilai pajak: "PPN 11% 11.000", "Total PPN 11.000", tetapi bukan "Total 50.000 (PPN 5.000)".</summary>
    static bool BarisPajak(string teks) => KataPajak().Match(teks) is { Success: true } m && !AngkaBerpemisah().IsMatch(teks[..m.Index]);

    const long BatasPembulatan = 100;

    public static HasilEkstraksi Urai(IReadOnlyList<Baris> baris, IReadOnlyCollection<string> tokoDikenal, DateOnly hariIni)
    {
        var hasil = new HasilEkstraksi();
        (hasil.Tanggal, hasil.RaguTanggal) = PenguraiTanggal.Pilih(baris, hariIni);

        // Golongan baris, barang, dan total memakai teks yang ejaannya sudah dibetulkan; tanggal dan nama toko punya aturan sendiri.
        var teks = baris.Select(b => BakukanHarga(b.TeksBaku, b.Yakin)).ToArray();
        var jenis = teks.Select(t => Golongkan(t, hariIni)).ToArray();
        // "PT. MELATI JAYA MANDIRI" dan "KANTIN DANA" di kepala nota memuat kata pembayaran, padahal belum ada barang yang dibayar.
        for (int i = 0; i < jenis.Length && !(jenis[i] == Jenis.Item && AdaHarga(teks[i]) && !KataKepala().IsMatch(teks[i])); i++)
            if (jenis[i] == Jenis.Bayar && Pecah(teks[i]).Uang.Count == 0 && KataBayar().Replace(teks[i], "").Count(char.IsLetter) >= 3) jenis[i] = Jenis.Item;
        for (int i = 1; i < jenis.Length; i++) // "PPN=1,705" di bawah "PPN DIBEBASKAN : DPP= 14,208"
            if (TanpaPajak().IsMatch(teks[i - 1]) && !teks[i - 1].Contains("non", StringComparison.OrdinalIgnoreCase) && jenis[i] == Jenis.Penyesuaian && KataPajak().Match(teks[i]) is { Index: 0, Success: true } && !DasarPajak().IsMatch(teks[i])
                && KataPajak().Count(teks[i - 1]) == 1) jenis[i] = Jenis.Lewati;
        int akhirItem = Array.FindIndex(jenis, j => j is Jenis.Subtotal or Jenis.Total or Jenis.Bayar);
        if (akhirItem < 0) akhirItem = baris.Count;
        hasil.Item = BacaItem(baris, teks, jenis, akhirItem);

        int awalItem = Enumerable.Range(0, akhirItem).FirstOrDefault(i => KepalaKolom(teks[i]) || jenis[i] == Jenis.Item && AdaHarga(teks[i]), akhirItem);
        (hasil.NamaToko, hasil.RaguToko) = PengenalToko.Cari(baris, awalItem, tokoDikenal, hariIni);

        BacaTotal(baris, teks, jenis, hasil);
        return hasil;
    }

    static bool AdaHarga(string teks) => Pecah(teks) is { Uang.Count: > 0 } p && p.Uang[^1] >= 1000;

    static bool KepalaKolom(string teks)
    {
        var t = NamaToko.Normal(teks);
        string[] kolom = ["BANYAKNYA", "NAMA", "BARANG", "HARGA", "JUMLAH", "QTY", "ITEM", "PRICE", "AMOUNT", "SATUAN", "SUBTOTAL", "TOTAL", "NO", "DESCRIPTION", "KETERANGAN"];
        var kata = t.Split(' ');
        return kata.Length >= 2 && kata.Count(k => kolom.Contains(k)) >= Math.Max(2, kata.Length - 1);
    }

    static Jenis Golongkan(string teks, DateOnly hariIni)
    {
        if (TotalDenganPajak().IsMatch(teks)) return Jenis.Total;
        // "12 ITEMS TOTAL : 35.000", atau ringkasan harga di kanan keterangan dan tanda tangan: "Disetujui Oleh Total 35.000".
        if (TotalDiUjung().Match(teks) is { Success: true } ujung && AdaHarga(teks) && !BukanTotalUang().IsMatch(teks))
            return ujung.Groups["sub"].Success ? Jenis.Subtotal : Jenis.Total;
        if (HitunganItem().IsMatch(teks) || KepalaKolom(teks) || NomorPajak().IsMatch(teks)) return Jenis.Lewati;
        if (TanpaPajak().IsMatch(teks)) return Jenis.Lewati;
        if (DasarPajak().Match(teks) is { Success: true } dasar) return KataPajak().IsMatch(teks[(dasar.Index + dasar.Length)..]) ? Jenis.Penyesuaian : Jenis.Lewati;
        // Kata yang sebagian besar huruf dibetulkan digitnya (T0TAL); kata angka dibiarkan supaya harga tidak ikut terbaca huruf.
        var rapat = string.Concat(NamaToko.Normal(teks).Split(' ').Select(k =>
            k.Count(char.IsLetter) * 2 > k.Length ? k.Replace('0', 'O').Replace('1', 'I').Replace('5', 'S') : k));
        if (rapat.StartsWith("SUBTOTAL") || rapat.StartsWith("SUBTTL") || MiripAwal(rapat, "SUBTOTAL")) return Jenis.Subtotal;
        if (KataNetto().IsMatch(teks)) return Jenis.Subtotal;
        if (KataTotal(teks, rapat) && BarisPajak(teks) && AdaHarga(teks)) return Jenis.Penyesuaian;
        if (KataTotal(teks, rapat))
            return BukanTotalUang().IsMatch(teks) || KataBanyaknya().IsMatch(teks) && !AdaHarga(teks) ? Jenis.Lewati : Jenis.Total;
        if (KataPenyesuaian().Match(teks) is { Success: true } m)
        {
            // "TEH PROMO 17.500" adalah barang; "Diskon 5.000", "Member disc -5.000", dan "PB1 10%" bukan.
            if (TandaPromo().IsMatch(teks)) return Jenis.Item; // "[PROMO] KERIPIK 65G"
            bool pastiBukanBarang = teks[..m.Index].Count(char.IsLetter) < 3 || teks.Contains('%') || Pecah(teks).Uang is [.., < 0];
            return pastiBukanBarang || !KataDiskon().IsMatch(teks) ? Jenis.Penyesuaian : Jenis.Item;
        }
        if (KataBayar().IsMatch(teks)) return Jenis.Bayar;
        if (PenguraiTanggal.BarisTanggal(teks, hariIni)) return Jenis.Lewati;
        return Jenis.Item;
    }

    static bool KataTotal(string teks, string rapat) =>
        rapat.StartsWith("TOTAL") || rapat.StartsWith("GRANDTOTAL") || rapat.StartsWith("NETTO") || MiripAwal(rapat, "AMOUNTDUE") || rapat.StartsWith("TAGIHAN")
        || rapat.StartsWith("JUMLAH") || rapat.StartsWith("JMLH")
        || MiripAwal(rapat, "TOTAL") || MiripAwal(rapat, "GRANDTOTAL")
        || Regex.IsMatch(teks, @"\btotal\b", RegexOptions.IgnoreCase) && rapat.IndexOf("TOTAL", StringComparison.Ordinal) < 12;

    /// <summary>Apakah huruf-huruf di awal baris mirip kata kunci, dengan toleransi salah baca OCR.</summary>
    static bool MiripAwal(string rapat, string kata)
    {
        var huruf = string.Concat(rapat.TakeWhile(char.IsLetter));
        int toleransi = kata.Length >= 8 ? 2 : 1;
        for (int n = kata.Length - 1; n <= kata.Length + 1 && n <= huruf.Length; n++)
            if (NamaToko.Jarak(huruf[..n], kata) <= toleransi) return true;
        return false;
    }

    /// <summary>Isi satu baris: nama di tengah, jumlah di depan atau belakang, dan nilai uang di kanan.</summary>
    sealed record Pecahan(string Nama, decimal? Jumlah, List<long> Uang, bool AdaKali, bool HargaSatuanSaja);

    static Pecahan Pecah(string teks)
    {
        bool at = teks.Contains('@');
        var t = TandaRupiah().Replace(teks, " ").Replace("@", " ");
        t = SpasiRibuan().Replace(t, "");
        bool kali = TandaKali().IsMatch(t);
        t = JumlahMenempelSatuan().Replace(TandaKali().Replace(t, " x ").Trim(), " ");
        var kata = t.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

        var uang = new List<long>();
        decimal? jumlah = null;
        int akhir = kata.Count;
        // Dari kanan: kumpulkan angka sampai bertemu kata yang bukan angka, satuan, atau tanda kali.
        while (akhir > 0)
        {
            var k = kata[akhir - 1].Trim(':', '=', '|', '*', '!', '\'', '`', '"', '·', '•', '~', '_').TrimStart('.', ',');
            if (k.Length == 0 || k is "x" or "X" or "×") { akhir--; continue; }
            if (Satuan().IsMatch(k) && akhir > 1 && AngkaKecil(kata[akhir - 2], out _)) { akhir--; continue; }
            if (AngkaKecil(k, out var j)) { if (jumlah is null) jumlah = j; else break; akhir--; continue; }
            if (Angka.CobaRupiah(k, out var u) && u != 0 && Math.Abs(u) is >= 100 and < 1_000_000_000) { uang.Insert(0, u); akhir--; continue; }
            if (k is "0" or "0.00" or "0,00" or "(0)") { uang.Insert(0, 0); akhir--; continue; }
            // Kolom paling kanan rusak ("?0.000"), tetapi kolom di kirinya masih berupa angka.
            if (uang.Count == 0 && jumlah is null && akhir > 1 && k.Any(char.IsDigit) && !k.Any(c => char.IsLetter(c) && !"OoIlSs".Contains(c)) && Angka.CobaRupiah(kata[akhir - 2], out var kiri) && kiri >= 1000) { akhir--; continue; }
            break;
        }

        int awal = 0;
        if (akhir > 0 && AngkaKecil(kata[0], out var depan) && (jumlah is null || kali) && akhir > 1)
        {
            jumlah = depan;
            awal = 1;
            while (awal < akhir && (kata[awal] is "x" or "X" || Satuan().IsMatch(kata[awal]))) awal++;
        }
        var nama = KodeBarang().Replace(string.Join(' ', kata.Skip(awal).Take(akhir - awal)), "").Trim(' ', '.', ',', '-', '*', '=', ':', '|', '_');
        if (nama.Count(char.IsLetter) < 2) nama = "";
        return new(nama, jumlah, uang, kali, at && uang.Count == 1);
    }

    /// <summary>Jumlah barang: bilangan bulat di bawah 100, atau desimal seperti 0,5 dan 1.00.</summary>
    static bool AngkaKecil(string k, out decimal nilai) =>
        Angka.CobaJumlah(k, out nilai) && nilai is > 0 and < 100 && !Regex.IsMatch(k, @"^\d+[.,]\d{3}$|^0\d$");

    static List<ItemHasil> BacaItem(IReadOnlyList<Baris> baris, string[] teks, Jenis[] jenis, int akhir)
    {
        var item = new List<ItemHasil>();
        string? namaTunda = null;
        double yakinTunda = 1;
        (decimal Jumlah, long Harga)? jumlahTunda = null;
        bool bisaDisambung = false; // item terakhir punya nama dan harga di baris yang sama

        void SambungNama()
        {
            if (namaTunda is { } n && bisaDisambung && item.Count > 0 && n.Split(' ').Length <= 3 && char.IsLetter(n[0]))
                item[^1] = item[^1] with { Nama = $"{item[^1].Nama} {n}", Ragu = item[^1].Ragu || yakinTunda < BatasYakin };
            namaTunda = null;
        }

        var bersih = HargaSetelahDiskon(teks, jenis, akhir);
        var isi = Enumerable.Range(0, akhir).Where(i => jenis[i] == Jenis.Item)
            .Select(Isi).Where(x => x.P.Nama.Length > 0 || x.P.Uang.Count > 0).ToList();
        for (int i = 0; i + 1 < isi.Count; i++)
            if (AngkaBagianNama(isi[i].Teks, isi[i].P, isi[i + 1].Teks, isi[i + 1].P))
                isi[i] = isi[i] with { P = isi[i].P with { Nama = BakukanUkuran(KodeBarang().Replace(isi[i].Teks, "").Trim()), Jumlah = null, Uang = [] } };
        if (HargaDiAtasNama(isi.Select(x => x.P).ToList()))
        {
            for (int i = 0; i + 1 < isi.Count; i++)
                if (isi[i].P is { Nama: "", Uang.Count: > 0 } atas && isi[i + 1].P is { Uang.Count: 0 } bawah)
                {
                    var (jumlah, harga, subtotal) = Hitung(atas);
                    Tambah(bawah.Nama, jumlah, harga, subtotal, Math.Min(isi[i].Yakin, isi[i + 1].Yakin));
                }
            return item;
        }

        foreach (var (isiBaris, p, yakin) in isi)
        {
            if (p.Nama.Length > 0 && p.Uang.Count == 0)
            {
                if (KataKepala().IsMatch(isiBaris) && item.Count == 0) { namaTunda = null; continue; }
                bool sudahAda = namaTunda is not null;
                SambungNama();
                if (sudahAda || p.Jumlah is not null) bisaDisambung = false; // paling banyak satu baris sambungan
                namaTunda = p.Nama;
                yakinTunda = yakin;
            }
            else if (p.Nama.Length > 0)
            {
                if (item.Count == 0 && KataKepala().IsMatch(isiBaris) && p.Jumlah is null && p.Uang.Count == 1) { namaTunda = null; continue; }
                SambungNama();
                var (jumlah, harga, subtotal) = Hitung(p);
                if (jumlahTunda is { } jt && p.Uang.Count == 1 && Math.Round(jt.Jumlah * jt.Harga) == p.Uang[0])
                    (jumlah, harga, subtotal) = (jt.Jumlah, jt.Harga, p.Uang[0]);
                jumlahTunda = null;
                bisaDisambung = Tambah(p.Nama, jumlah, harga, subtotal, yakin);
            }
            else if (p.Uang.Count > 0)
            {
                var (jumlah, harga, subtotal) = Hitung(p);
                if (namaTunda is not null)
                {
                    Tambah(namaTunda, jumlah, harga, subtotal, Math.Min(yakin, yakinTunda));
                    namaTunda = null;
                    bisaDisambung = false;
                }
                else if (item.Count > 0 && p.Jumlah is not null && item[^1].Subtotal == subtotal)
                    item[^1] = item[^1] with { Jumlah = jumlah, HargaSatuan = harga }; // rincian di bawah nama
                else if (p.Jumlah is not null && (p.HargaSatuanSaja || p.AdaKali))
                    jumlahTunda = (p.Jumlah.Value, p.Uang[0]);
            }
        }
        SambungNama();
        return item;

        (string Teks, Pecahan P, double Yakin) Isi(int i)
        {
            var p = Pecah(teks[i]);
            double yakinNama = baris[i].Kotak.Where(k => k.Teks.Count(char.IsLetter) > 2).Select(k => k.Yakin).DefaultIfEmpty(baris[i].Yakin).Min();
            p = p with { Nama = BakukanUkuran(Kosakata.BetulkanFrasa(p.Nama, yakinNama)) };
            if (bersih.TryGetValue(i, out var harga)) p = p with { Uang = [harga], AdaKali = false, HargaSatuanSaja = false };
            // Nama dan harga yang dibetulkan hampir selalu benar, tetapi tetap ditunjukkan ke pengguna. DONNUT menjadi DONUT dan spasi yang dibetulkan tidak perlu.
            bool dibetulkan = teks[i] != baris[i].TeksBaku || !Inti(p.Nama).Equals(Inti(BakukanUkuran(Pecah(baris[i].Teks).Nama)), StringComparison.OrdinalIgnoreCase);
            return (teks[i], p, dibetulkan ? Math.Min(baris[i].Yakin, YakinDibetulkan) : baris[i].Yakin);
        }
        static string Inti(string s) => Regex.Replace(s.Replace(" ", ""), @"(\p{L})\1+", "$1", RegexOptions.IgnoreCase);

        bool Tambah(string nama, decimal jumlah, long harga, long subtotal, double yakin)
        {
            if (subtotal <= 0 || harga <= 0) return false; // barang gratis atau potongan
            bool cocok = Math.Abs(Math.Round(jumlah * harga) - subtotal) <= Math.Max(1, jumlah);
            item.Add(new(nama, jumlah, harga, subtotal, yakin < BatasYakin || !cocok));
            return true;
        }
    }

    /// <summary>
    /// "TISU WAJAH 250 100" di atas "2 X @13.500 : 27.000": angka di ujung nama itu ukuran atau kode, karena harga di struk yang sama
    /// ditulis memakai titik ribuan dan sudah lengkap di baris bawahnya.
    /// </summary>
    static bool AngkaBagianNama(string teks, Pecahan nama, string teksBawah, Pecahan bawah) =>
        nama is { Nama.Length: > 0, Uang.Count: > 0, AdaKali: false } && !AngkaBerpemisah().IsMatch(teks)
        && bawah is { Nama: "", Jumlah: not null, Uang.Count: 2 } && AngkaBerpemisah().IsMatch(teksBawah) && Math.Abs(bawah.Jumlah.Value * bawah.Uang[0] - bawah.Uang[1]) <= 1;

    /// <summary>"16OML" menjadi "160ML".</summary>
    static string BakukanUkuran(string nama) => NolDiUkuran().Replace(nama, "0");

    /// <summary>
    /// Struk supermarket mencetak "1 X @20.000" lalu "Disc : 5% : 19.000", dan angka terakhir itu harga setelah diskon, bukan besar potongannya.
    /// Hanya dipakai kalau persennya membuktikan. Barisnya lalu dilewati supaya tidak ikut dihitung sebagai potongan.
    /// </summary>
    /// <returns>Subtotal bersih untuk baris harga di atasnya.</returns>
    static Dictionary<int, long> HargaSetelahDiskon(string[] teks, Jenis[] jenis, int akhir)
    {
        var bersih = new Dictionary<int, long>();
        for (int i = 1; i < akhir; i++)
        {
            if (jenis[i] != Jenis.Penyesuaian || jenis[i - 1] != Jenis.Item || !KataDiskon().IsMatch(teks[i]) || Persen().Match(teks[i]) is not { Success: true } m) continue;
            if (Pecah(teks[i]).Uang is not [.., > 0 and var nilai] || Pecah(teks[i - 1]) is not { Uang.Count: > 0 } atas) continue;
            var persen = decimal.Parse(m.Groups[1].Value.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
            if (persen is <= 0 or >= 50 || Math.Abs(Hitung(atas).Subtotal * (1 - persen / 100) - nilai) > 1) continue; // di 50% potongan dan harga bersih sama besar
            bersih[i - 1] = nilai;
            jenis[i] = Jenis.Lewati;
        }
        return bersih;
    }

    /// <summary>Sebagian struk mencetak "1 x 52.000 52.000" di atas nama barangnya: tidak ada baris gabungan, dan baris terakhir adalah nama.</summary>
    static bool HargaDiAtasNama(List<Pecahan> p) =>
        p.Count >= 2 && p[^1].Uang.Count == 0 && p[^2].Nama.Length == 0 && (p[^2].Jumlah is not null || p[^2].Uang.Count >= 2) && !p.Any(x => x.Nama.Length > 0 && x.Uang.Count > 0);

    static (decimal Jumlah, long Harga, long Subtotal) Hitung(Pecahan p)
    {
        long akhir = p.Uang[^1];
        if (p.Uang.Count >= 2)
        {
            long harga = p.Uang[^2];
            if (p.Jumlah is { } j) return (j, harga, akhir);
            if (harga > 0 && akhir >= harga && akhir % harga == 0 && akhir / harga < 100) return (akhir / harga, harga, akhir);
            return (1, akhir, akhir);
        }
        var jumlah = p.Jumlah ?? 1;
        return p.HargaSatuanSaja || p.AdaKali
            ? (jumlah, akhir, (long)Math.Round(jumlah * akhir))
            : (jumlah, (long)Math.Round(akhir / jumlah), akhir);
    }

    static void BacaTotal(IReadOnlyList<Baris> baris, string[] teks, Jenis[] jenis, HasilEkstraksi hasil)
    {
        // Nilai uang di baris itu sendiri, atau di baris bawahnya jika labelnya dicetak terpisah.
        (long Nilai, double Yakin)? Nilai(int i)
        {
            // "DPP 100.000 PPN 11.000": yang dicari angka sesudah kata pajaknya.
            if (jenis[i] == Jenis.Penyesuaian && KataPajak().Matches(teks[i]) is [.., var pajak] && Uang(teks[i][(pajak.Index + pajak.Length)..].Replace('(', ' ').Replace(')', ' ')) is { } nilaiPajak)
                return (nilaiPajak, baris[i].Yakin);
            if (Uang(teks[i]) is { } u) return (u, baris[i].Yakin);
            if (i + 1 < baris.Count && jenis[i + 1] == Jenis.Item && Pecah(teks[i + 1]) is { Nama: "", Uang.Count: 1 } bawah)
                return (bawah.Uang[0], Math.Min(baris[i].Yakin, baris[i + 1].Yakin));
            return null;
        }
        // "20 000" di baris total berarti dua puluh ribu; di baris item bisa berarti jumlah dan harga.
        static long? Uang(string t) => Pecah(RibuanBerspasi().Replace(t, m => m.Value.Replace(" ", ""))).Uang is [.., var u] ? u : null;
        IEnumerable<(int I, long Nilai, double Yakin)> Semua(Func<int, bool> syarat)
        {
            for (int i = 0; i < baris.Count; i++)
                if (syarat(i) && Nilai(i) is { } n) yield return (i, n.Nilai, n.Yakin);
        }

        long jumlahItem = hasil.Item.Sum(i => i.Subtotal);
        // Rincian pajak dicetak paling bawah, jadi diambil lebih dulu supaya tidak tergeser banyak potongan.
        var semuaPenyesuaian = Semua(i => jenis[i] == Jenis.Penyesuaian).Where(x => x.Nilai != 0).ToLookup(x => KataPajak().IsMatch(teks[x.I]));
        var barisPenyesuaian = semuaPenyesuaian[false].Take(6).Concat(semuaPenyesuaian[true].Take(3)).ToList();
        var penyesuaian = barisPenyesuaian.Select(x => KataDiskon().IsMatch(teks[x.I]) ? -Math.Abs(x.Nilai) : x.Nilai).ToList();
        var uangBayar = BacaPembayaran();
        long? tunai = uangBayar.Where(b => b.Kata == Pembayaran.Tunai).Select(b => (long?)b.Nilai).FirstOrDefault();
        long? kembali = uangBayar.Where(b => b.Kata == Pembayaran.Kembali).Select(b => (long?)b.Nilai).FirstOrDefault();

        var kandidat = Semua(i => jenis[i] == Jenis.Total).Where(k => k.Nilai > 0)
            .Select(k => (k.Nilai, k.Yakin, Skor:
                (Regex.IsMatch(teks[k.I], @"\b(grand|bayar|belanja|tagihan)\b", RegexOptions.IgnoreCase) ? 2 : 0)
                + (CariPenyesuaian(k.Nilai - jumlahItem, penyesuaian) is not null ? 3 : 0)
                + (tunai - kembali == k.Nilai ? 2 : 0), k.I))
            .ToList();

        if (kandidat.Count > 0)
        {
            var (nilai, yakin, _, letak) = kandidat.OrderByDescending(k => k.Skor).ThenByDescending(k => k.Nilai).First();
            // "TOTAL 19.075", "POTONGAN 75", "TUNAI 19.000": potongannya dicetak setelah total, dan uang yang dibayar membuktikannya.
            long potongan = Enumerable.Range(letak + 1, baris.Count - letak - 1).Where(i => jenis[i] == Jenis.Penyesuaian && KataPotongan().IsMatch(teks[i]))
                .Sum(i => RupiahKecil().Match(teks[i]) is { Success: true } m ? long.Parse(m.Groups[1].Value) : Math.Abs(Nilai(i)?.Nilai ?? 0));
            if (potongan > 0 && potongan < nilai && tunai - (kembali ?? 0) == nilai - potongan)
            {
                nilai -= potongan;
                if (CariPenyesuaian(nilai - jumlahItem, penyesuaian) is null) penyesuaian.Add(-potongan);
            }
            hasil.Total = nilai;
            hasil.RaguTotal = yakin < BatasYakin;
        }
        else
        {
            // Tanpa baris total: pakai subtotal atau tunai dikurangi kembalian, tapi selalu minta diperiksa.
            hasil.Total = Semua(i => jenis[i] == Jenis.Subtotal).Select(x => (long?)x.Nilai).FirstOrDefault() 
                ?? (tunai - kembali is > 0 and var t ? t : default(long?))
                ?? (tunai == jumlahItem && tunai > 0 ? tunai : null);
            hasil.RaguTotal = true;
            // Nota tulisan tangan sering tidak memuat total. Kalau labelnya ada tetapi angkanya tidak terbaca, pengguna yang mengisi.
            if (jumlahItem > 0 && !jenis.Any(j => j is Jenis.Subtotal or Jenis.Total or Jenis.Bayar))
                (hasil.Total, hasil.TotalDihitung) = (jumlahItem + penyesuaian.Sum(), true);
        }

        // Total yang tidak cocok dengan apa pun mungkin salah baca satu-dua digit. Jika angka lain di nota
        // membuktikan nilai yang mirip, nilai itu yang diusulkan, tetapi tetap ditandai ragu.
        if (hasil.Total is { } dibaca && CariPenyesuaian(dibaca - jumlahItem, penyesuaian) is null)
        {
            long lain = penyesuaian.Sum();
            long? subtotal = Semua(i => jenis[i] == Jenis.Subtotal).Select(x => (long?)x.Nilai).FirstOrDefault();
            var dibayar = Semua(i => jenis[i] == Jenis.Bayar && !KataKembali().IsMatch(teks[i])).Select(x => (long?)x.Nilai);
            long?[] bukti = [subtotal + lain, tunai - kembali, jumlahItem + lain, .. dibayar];
            if (bukti.FirstOrDefault(b => b > 0 && b != dibaca && (Terpenggal(dibaca, b.Value) || bukti.Count(x => x == b) >= 2 && BedaSedikit(dibaca, b.Value))) is { } benar)
            {
                hasil.Total = benar;
                hasil.RaguTotal = true;
            }
        }

        if (hasil.Total is { } total)
        {
            if (CariPenyesuaian(total - jumlahItem, penyesuaian) is { } p) hasil.Penyesuaian = p;
            else hasil.RaguTotal = true;
        }
        CatatPajak();
        CatatPembayaran();

        void CatatPajak()
        {
            var pajak = Enumerable.Range(0, barisPenyesuaian.Count).Where(n => penyesuaian[n] > 0 && KataPajak().IsMatch(teks[barisPenyesuaian[n].I])).ToList();
            if (pajak.Count == 0) return;
            // Barang yang terlewat membuat selisihnya tidak bisa dijelaskan. Subtotal yang tercetak masih bisa membuktikan pajaknya ditambahkan atau tidak.
            var dasar = new[] { (long?)jumlahItem }.Concat(Semua(i => jenis[i] == Jenis.Subtotal).Select(x => (long?)x.Nilai))
                .FirstOrDefault(d => hasil.Total is not null && CariGabungan(hasil.Total.Value - d!.Value, penyesuaian) is not null);
            List<int> dipakai;
            if (dasar is { } d)
            {
                var gabungan = CariGabungan(hasil.Total!.Value - d, penyesuaian)!.Value;
                dipakai = pajak.Where(n => (gabungan >> n & 1) == 1).ToList();
                hasil.Penyesuaian = hasil.Total.Value - d;
            }
            else
            {
                // Tanpa bukti: pajak yang dicetak sebelum total biasanya ditambahkan, yang sesudahnya hanya keterangan.
                int letakTotal = Semua(i => jenis[i] == Jenis.Total).Where(x => x.Nilai == hasil.Total).Select(x => x.I).DefaultIfEmpty(Array.FindIndex(jenis, j => j is Jenis.Total or Jenis.Bayar)).First();
                dipakai = pajak.Where(n => letakTotal < 0 || barisPenyesuaian[n].I < letakTotal).ToList();
                hasil.Penyesuaian = dipakai.Sum(n => penyesuaian[n]);
                hasil.RaguPajak = true;
            }
            hasil.PajakTermasuk = dipakai.Count == 0;
            if (dipakai.Count == 0) dipakai = pajak.DistinctBy(n => penyesuaian[n]).ToList(); // "PPN 11.000" lalu "Total PPN 11.000"
            hasil.Pajak = dipakai.Sum(n => penyesuaian[n]);
            hasil.RaguPajak |= dipakai.Any(n => barisPenyesuaian[n].Yakin < BatasYakin);
        }

        // Uang bayar dan kembalian bisa dicetak di satu baris, jadi tiap kata mengambil angka sampai kata berikutnya.
        List<(Pembayaran Kata, long Nilai, double Yakin)> BacaPembayaran()
        {
            var daftar = new List<(Pembayaran, long, double)>();
            for (int i = 0; i < baris.Count; i++)
            {
                if (jenis[i] != Jenis.Bayar) continue;
                var balik = BukanKembalian().IsMatch(teks[i]) ? null : KataKembali().Match(teks[i]) is { Success: true } k ? k : null;
                var uang = KataTunai().Match(teks[i]) is { Success: true } t ? t : null;
                if (balik is not null && uang is not null)
                {
                    var (a, b) = uang.Index < balik.Index ? (teks[i][uang.Index..balik.Index], teks[i][balik.Index..]) : (teks[i][uang.Index..], teks[i][balik.Index..uang.Index]);
                    if (Uang(a) is { } ua && Uang(b) is { } ub)
                    {
                        daftar.Add((Pembayaran.Tunai, Math.Abs(ua), baris[i].Yakin));
                        daftar.Add((Pembayaran.Kembali, Math.Abs(ub), baris[i].Yakin));
                        continue;
                    }
                }
                if (KataKembali().IsMatch(teks[i]) && balik is null || Nilai(i) is not { } n) continue;
                daftar.Add((balik is not null ? Pembayaran.Kembali : uang is not null ? Pembayaran.Tunai : Pembayaran.Lain, Math.Abs(n.Nilai), n.Yakin));
            }
            return daftar;
        }

        void CatatPembayaran()
        {
            var balik = uangBayar.Where(b => b.Kata == Pembayaran.Kembali).Take(1).ToList();
            var bayar = uangBayar.Where(b => b.Kata != Pembayaran.Kembali && b.Nilai > 0).ToList();
            hasil.Kembali = balik.Count > 0 ? balik[0].Nilai : null;
            long? perlu = hasil.Total + (hasil.Kembali ?? 0);
            // "Total bayar 100.000" digolongkan sebagai total, padahal bisa berarti uang yang diserahkan.
            if (bayar.Count == 0 && hasil.Kembali > 0)
                bayar = Semua(i => jenis[i] == Jenis.Total && KataTunai().IsMatch(teks[i])).Where(x => x.Nilai == perlu).Select(x => (Pembayaran.Tunai, x.Nilai, x.Yakin)).ToList();
            var dipakai = bayar.Where(b => b.Nilai == perlu).Take(1).ToList();
            if (dipakai.Count == 0 && bayar.Count > 1 && bayar.Sum(b => b.Nilai) == perlu) dipakai = bayar; // sebagian tunai, sebagian kartu
            // Kata "Cash" atau "Kembali" sering rusak ("CATEND", "CHANSE"), tetapi angka yang persis dibutuhkan hitungan tetap membuktikannya.
            int total = Array.FindLastIndex(jenis, j => j == Jenis.Total);
            (long, double)? Bukti(long? nilai) => total < 0 || nilai is not > 0 ? null : Enumerable.Range(total + 1, baris.Count - total - 1)
                .Where(i => jenis[i] is Jenis.Bayar or Jenis.Item && !(KataKembali().IsMatch(teks[i]) && nilai == perlu) && teks[i].Split(' ', ':', '=').Any(k => Angka.CobaRupiah(k, out var u) && u == nilai))
                .Select(i => ((long, double)?)(nilai.Value, baris[i].Yakin)).FirstOrDefault();
            if (dipakai.Count == 0 && Bukti(perlu) is var (nb, yb)) dipakai = [(Pembayaran.Lain, nb, yb)];
            // Angka di baris kartu bisa berupa nomor, jadi hanya dipakai kalau cocok dengan totalnya.
            if (dipakai.Count == 0) dipakai = bayar.Where(b => b.Kata == Pembayaran.Tunai).Take(1).ToList();
            hasil.Bayar = dipakai.Count > 0 ? dipakai.Sum(b => b.Nilai) : null;
            if (balik.Count == 0 && Bukti(hasil.Bayar - hasil.Total) is var (nk, yk))
            {
                balik = [(Pembayaran.Kembali, nk, yk)];
                (hasil.Kembali, perlu) = (nk, hasil.Bayar);
            }
            hasil.RaguBayar = dipakai.Concat(balik).Any(b => b.Yakin < BatasYakin) || Math.Abs(hasil.Bayar - perlu ?? 0) >= BatasPembulatan || hasil.Bayar is null && hasil.Kembali > 0;

            bool Label(Func<string, bool> kata) => Enumerable.Range(0, baris.Count).Any(i => jenis[i] == Jenis.Bayar && kata(teks[i]));
            if (hasil.Kembali is null && hasil.Bayar >= hasil.Total && Label(t => KataKembali().IsMatch(t) && !BukanKembalian().IsMatch(t)))
                (hasil.Kembali, hasil.RaguBayar) = (hasil.Bayar - hasil.Total, true);
            else if (hasil.Bayar is null && hasil.Kembali is not null && hasil.Total is not null && Label(t => KataTunai().IsMatch(t)))
                (hasil.Bayar, hasil.RaguBayar) = (perlu, true);
        }
    }

    enum Pembayaran { Tunai, Lain, Kembali }

    /// <summary>Digit di awal atau akhir hilang: 13.886 dari 113.886. Satu bukti sudah cukup.</summary>
    static bool Terpenggal(long dibaca, long bukti)
    {
        string a = dibaca.ToString(), b = bukti.ToString();
        return a.Length < b.Length && (b.EndsWith(a) || b.StartsWith(a));
    }

    /// <summary>Digit tertukar. Butuh dua bukti, karena beda satu digit bisa juga berarti ada item yang terlewat.</summary>
    static bool BedaSedikit(long dibaca, long bukti) =>
        NamaToko.Jarak(dibaca.ToString(), bukti.ToString()) <= (bukti >= 100_000 ? 2 : 1);

    /// <summary>
    /// Mencari gabungan pajak/diskon paling sedikit yang menjelaskan selisih total dan item.
    /// Pajak yang sudah termasuk harga dengan begitu tidak ikut ditambahkan.
    /// </summary>
    static long? CariPenyesuaian(long selisih, List<long> nilai) => CariGabungan(selisih, nilai) is null ? null : selisih;

    /// <returns>Bit ke-n menyala bila nilai ke-n dipakai, atau null bila tidak ada gabungan yang cocok.</returns>
    static int? CariGabungan(long selisih, List<long> nilai)
    {
        int? terbaik = null;
        int paling = int.MaxValue;
        for (int pilih = 0; pilih < 1 << nilai.Count; pilih++)
        {
            long jumlah = 0;
            for (int i = 0; i < nilai.Count; i++) if ((pilih >> i & 1) == 1) jumlah += nilai[i];
            int banyak = System.Numerics.BitOperations.PopCount((uint)pilih);
            if (Math.Abs(jumlah - selisih) <= 1 && banyak < paling) { terbaik = pilih; paling = banyak; }
        }
        return terbaik;
    }
}
