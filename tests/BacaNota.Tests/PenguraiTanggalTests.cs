public class PenguraiTanggalTests
{
    static readonly DateOnly HariIni = new(2026, 12, 25);

    [Theory]
    [InlineData("25/12/2026", 2026, 12, 25)]
    [InlineData("Tgl: 03-11-26 14:05", 2026, 11, 3)]
    [InlineData("03.11.2026", 2026, 11, 3)]
    [InlineData("2026-11-03 09:12:44", 2026, 11, 3)]
    [InlineData("3 Nov 2026", 2026, 11, 3)]
    [InlineData("17 Agustus 2026", 2026, 8, 17)]
    [InlineData("17-Agt-26", 2026, 8, 17)]
    [InlineData("Dec 05, 2026", 2026, 12, 5)]
    [InlineData("Jakarta, 5 Mei 2026", 2026, 5, 5)]
    [InlineData("12/23/2026", 2026, 12, 23)]
    [InlineData("O3/11/2O26", 2026, 11, 3)]
    [InlineData("Tanggal: 24\u201305-2026 16:45", 2026, 5, 24)] // tanda hubung panjang bercampur pendek
    [InlineData("03. 08. 26", 2026, 8, 3)]
    [InlineData("21.11.26-10:22/2.1.10/AB12", 2026, 11, 21)] // tanggal, jam, dan kode mesin kasir menempel
    [InlineData("Selasa, 05-Juli-2026 /19:21:00", 2026, 7, 5)]
    [InlineData("19 Ju1 2026 10:57", 2026, 7, 19)]
    [InlineData("8 0kt 2026", 2026, 10, 8)]
    [InlineData("3 Nopember 2026", 2026, 11, 3)]
    [InlineData("14 Pebruari 2026", 2026, 2, 14)]
    [InlineData("7 Agustvs 2026", 2026, 8, 7)]
    [InlineData("|23 Sept 2026", 2026, 9, 23)]
    public void Tanggal_ditemukan(string teks, int t, int b, int h) =>
        Assert.Equal(new DateOnly(t, b, h), PenguraiTanggal.Cari(teks, HariIni));

    [Theory]
    [InlineData("Telp 021-555-1234")]
    [InlineData("45/45/2026")]
    [InlineData("12.500")]
    [InlineData("01/01/1998")]
    [InlineData("NASI GORENG 25.000")]
    [InlineData("2 MARTABAK 20.000")]
    [InlineData("1 SEPATU 25")]
    [InlineData("2 MARIE 10")]
    [InlineData("1 JUNGLE JUICE 22")]
    public void Bukan_tanggal_diabaikan(string teks) => Assert.Null(PenguraiTanggal.Cari(teks, HariIni));

    static (DateOnly? Tanggal, bool Ragu) Pilih(params string[] baris) =>
        PenguraiTanggal.Pilih(baris.Select(b => Baris.Dari(b)).ToList(), HariIni);

    [Fact]
    public void Tanggal_jatuh_tempo_dan_pengukuhan_bukan_tanggal_nota()
    {
        Assert.Equal(new DateOnly(2026, 12, 3), Pilih("Tgl Pengukuhan : 01-04-20", "Jatuh tempo 20 Des 2026", "Tanggal Faktur 3 Des 2026").Tanggal);
        Assert.Null(Pilih("Berlaku s/d 01/12/2026", "Poin hangus 02-12-2026").Tanggal);
    }

    [Fact]
    public void Tanggal_berjam_menang_atas_tanggal_lain() =>
        Assert.Equal(new DateOnly(2026, 11, 3), Pilih("Promo 01-10-2026", "03-11-2026 14:05 KASIR 2").Tanggal);

    [Fact]
    public void Dua_tanggal_berbeda_tanpa_petunjuk_ditandai_ragu()
    {
        Assert.True(Pilih("01-10-2026", "03-11-2026").Ragu);
        Assert.False(Pilih("03-11-2026", "03-11-2026").Ragu);
    }

    [Fact]
    public void Tanggal_yang_didahului_garis_tabel_tetap_terbaca_tapi_ragu()
    {
        var (t, ragu) = Pilih("Tanggal Faktur", "123 Des 2026 INV.0078");
        Assert.Equal(new DateOnly(2026, 12, 23), t);
        Assert.True(ragu);
    }
}
