public class ValidasiTests
{
    static readonly DateOnly HariIni = new(2026, 12, 25);
    static Nota Sah() => new()
    {
        Tanggal = HariIni, NamaToko = "Pasar", Total = 20000,
        Item = [new() { Nama = "Bakso", Jumlah = 2, HargaSatuan = 10000, Subtotal = 20000 }],
    };
    static List<Tingkat> Tingkatan(Nota n, long toleransi = 100) => Validasi.Periksa(n, HariIni, toleransi).Select(m => m.Tingkat).ToList();

    [Fact] public void Nota_sah_tanpa_masalah() => Assert.Empty(Tingkatan(Sah()));

    [Fact] public void Selisih_dalam_toleransi_diterima() { var n = Sah(); n.Total = 20100; Assert.Empty(Tingkatan(n)); }
    [Fact] public void Selisih_di_atas_toleransi_perlu_review() { var n = Sah(); n.Total = 20101; Assert.Equal([Tingkat.Review], Tingkatan(n)); }
    [Fact] public void Penyesuaian_ikut_dihitung() { var n = Sah(); n.Total = 18000; n.Penyesuaian = -2000; Assert.Empty(Tingkatan(n)); }

    [Fact] public void Tanggal_masa_depan_ditolak() { var n = Sah(); n.Tanggal = HariIni.AddDays(1); Assert.Equal([Tingkat.Blokir], Tingkatan(n)); }
    [Fact] public void Tanggal_kosong_ditolak() { var n = Sah(); n.Tanggal = null; Assert.Equal([Tingkat.Blokir], Tingkatan(n)); }
    [Fact] public void Tepat_dua_tahun_lalu_diterima() { var n = Sah(); n.Tanggal = HariIni.AddYears(-2); Assert.Empty(Tingkatan(n)); }
    [Fact] public void Lebih_dari_dua_tahun_perlu_konfirmasi() { var n = Sah(); n.Tanggal = HariIni.AddYears(-2).AddDays(-1); Assert.Equal([Tingkat.Konfirmasi], Tingkatan(n)); }

    [Theory]
    [InlineData(0, 10000)]
    [InlineData(-1, 10000)]
    [InlineData(1, 0)]
    [InlineData(1, -500)]
    public void Jumlah_dan_harga_harus_positif(int jumlah, long harga)
    {
        var n = Sah(); n.Item[0].Jumlah = jumlah; n.Item[0].HargaSatuan = harga;
        Assert.Contains(Tingkat.Blokir, Tingkatan(n));
    }

    [Fact] public void Total_kosong_ditolak() { var n = Sah(); n.Total = null; Assert.Equal([Tingkat.Blokir], Tingkatan(n)); }
    [Fact] public void Item_tanpa_nama_ditolak() { var n = Sah(); n.Item[0].Nama = " "; Assert.Equal([Tingkat.Blokir], Tingkatan(n)); }
}
