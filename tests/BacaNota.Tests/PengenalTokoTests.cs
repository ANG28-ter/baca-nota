public class PengenalTokoTests
{
    static readonly DateOnly HariIni = new(2026, 12, 25);

    static HasilEkstraksi Urai(params string[] baris) => PenguraiNota.Urai(baris.Select(b => Baris.Dari(b)).ToList(), [], HariIni);

    /// <summary>Baris berkolom: setiap potongan dipisah " | " dan diberi jarak lebar.</summary>
    static Baris Kolom(string teks, double tinggi = 20) =>
        new(teks.Split(" | ").Select((t, i) => new KotakTeks(t, i * 500, i * 500 + t.Length * 10, 0, tinggi, 0, 0.99)).ToList());

    [Theory]
    [InlineData("Indomaret", "PT.INDOMARCO PRISMATAMA", "JL. ANCOL I NO. 9", "CEMPAKA BARU 02177200011", "GULA PASIR 1KG 1 17.500 17.500", "TOTAL 17.500")]
    [InlineData("Indomaret", "MELATI 7 BANDUNG", "JL. MELATI NO. 7", "GULA PASIR 1KG 1 17.500 17.500", "TOTAL 17.500", "CALL 1500280 - KONTAK@INDOMARET.CO.ID")]
    [InlineData("Alfamart", "CEMPAKA BARU / 081200000001", "PT.SURBER ALFARIA TRIIAYA,TBK", "ALFA TOWER LT. 12", "GULA PASIR 1 17.500 17.500", "TOTAL 17.500")]
    [InlineData("Alfamidi", "ALFAMIDI CEMPAKA", "JL. CEMPAKA NO. 3", "GULA PASIR 1 17.500 17.500", "TOTAL 17.500")]
    [InlineData("Super Indo", "PT LION SUPER INDO", "NPWP : 0017000000000000", "Tanggal Pengukuhan : 06-06-97", "GULA PASIR 1 17.500 17.500", "TOTAL 17.500")]
    public void Jaringan_ritel_dikenali_dari_nama_perusahaan_atau_alamat_email(string toko, params string[] baris)
    {
        var h = Urai(baris);
        Assert.Equal(toko, h.NamaToko);
        Assert.False(h.RaguToko);
    }

    [Fact]
    public void Barang_bermerek_toko_tidak_mengubah_nama_toko() =>
        Assert.Equal("WARUNG BU SRI", Urai("WARUNG BU SRI", "Jl. Mawar 3", "INDOMARET AIR MINERAL 600 2 3.000 6.000", "TOTAL 6.000").NamaToko);

    [Theory]
    [InlineData("BUKTI PEMBAYARAN")]
    [InlineData("FAKTUR PENJUALAN")]
    [InlineData("NOTA KONTAN")]
    [InlineData("D U P L I K A T")]
    [InlineData("** STRUK BELANJA **")]
    [InlineData("SELAMAT DATANG")]
    [InlineData("Jl. Kenanga Raya No. 8")]
    [InlineData("Tanggar Pengukuhar : 06-06-97")]
    public void Judul_dokumen_dan_alamat_bukan_nama_toko(string kepala)
    {
        Assert.Equal("Dapur Kenanga", Urai(kepala, "Dapur Kenanga", "Gula pasir 1 17.500 17.500", "TOTAL 17.500").NamaToko);
        Assert.Null(Urai(kepala, "Gula pasir 1 17.500 17.500", "TOTAL 17.500").NamaToko);
    }

    [Fact]
    public void Kolom_kanan_faktur_tidak_ikut_ke_nama_toko()
    {
        var h = PenguraiNota.Urai([Kolom("CV. Boga Rasa Distribusi | Faktur Penjualan", 40), Kolom("Sejahtera | Tanggal | Nomor", 40), Kolom("Jl. Kenanga 8 | 24 Jun 2026 | SI.01277", 30),
            Kolom("Kepada : Toko Anggrek"), Kolom("Gula pasir | 2 | 17.500 | 35.000"), Kolom("Total | 35.000")], [], HariIni);
        Assert.Equal("CV. Boga Rasa Distribusi Sejahtera", h.NamaToko);
    }

    [Fact]
    public void Penerima_faktur_bukan_nama_toko() =>
        Assert.Equal("UD Tani Makmur", Urai("Kepada: Toko Anggrek", "UD Tani Makmur", "Gula pasir 1 17.500 17.500", "TOTAL 17.500").NamaToko);

    [Fact]
    public void Toko_berlabel_di_kolom_penerima_bukan_penjual()
    {
        var h = PenguraiNota.Urai([Kolom("Anggrek Lengkap | NOTA", 30), Kolom("Menyediakan sembako | Kepada: Ibu Sri"), Kolom("Jl. Mawar 3 | Toko: Sri Sembako"),
            Kolom("Gula pasir | 2 | 17.500 | 35.000"), Kolom("Total | 35.000")], [], HariIni);
        Assert.Equal("Anggrek Lengkap", h.NamaToko);
    }

    [Theory]
    [InlineData("SPOTEK KENANGA", "APOTEK KENANGA")]
    [InlineData("TORO ANGGREK", "TOKO ANGGREK")]
    [InlineData("TOKO GVLA ANGGREK", "TOKO GVLA ANGGREK")] // nama diri tidak disentuh: bisa saja memang ditulis begitu
    public void Hanya_jenis_usaha_di_nama_toko_yang_dibetulkan(string baca, string harap) =>
        Assert.Equal(harap, PenguraiNota.Urai([Baris.Dari(baca, yakin: 0.95), Baris.Dari("Jl. Mawar 3"), Baris.Dari("Gula pasir 1 17.500 17.500"), Baris.Dari("TOTAL 17.500")], [], HariIni).NamaToko);

    [Fact]
    public void Nama_berlabel_dipakai_langsung() =>
        Assert.Equal("Dapur Kenanga", Urai("Struk Belanja", "Nama perusahaan: PT BOGA RASA", "Nama toko: Dapur Kenanga", "Gula pasir 1 17.500 17.500", "TOTAL 17.500").NamaToko);

    [Fact]
    public void Jenis_usaha_mengalahkan_logo_lain_yang_lebih_besar()
    {
        var h = PenguraiNota.Urai([Baris.Dari("KASIRQU", tinggi: 60), Baris.Dari("Kedai Kenanga", tinggi: 35), Baris.Dari("Gula pasir 1 17.500 17.500"), Baris.Dari("TOTAL 17.500")], [], HariIni);
        Assert.Equal("Kedai Kenanga", h.NamaToko);
    }

    [Fact]
    public void Tebakan_tanpa_petunjuk_jenis_usaha_ditandai_ragu() =>
        Assert.True(Urai("MELATI", "KENANGA RAYA", "Gula pasir 1 17.500 17.500", "TOTAL 17.500").RaguToko);
}
