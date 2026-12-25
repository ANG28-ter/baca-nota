public class KosakataTests
{
    const double Buram = 0.9;

    [Fact]
    public void Kata_yang_terbaca_jelas_tidak_pernah_diubah() => Assert.Equal("HINYAK GORENG", Kosakata.Betulkan("HINYAK GORENG", 0.99));

    [Theory]
    [InlineData("HINYAK GORENG 2L", "MINYAK GORENG 2L")]
    [InlineData("Gu1a Pasir 1KG", "Gula Pasir 1KG")]
    [InlineData("tepung terigv", "tepung terigu")]
    [InlineData("AYAM GORENQ", "AYAM GORENG")]
    [InlineData("BAWAN6 MERAH", "BAWANG MERAH")]
    [InlineData("KECAP MAN1S", "KECAP MANIS")]
    [InlineData("ICED COFEE", "ICED COFFEE")]
    [InlineData("BAGING AYAM", "DAGING AYAM")]
    [InlineData("TELUR AYAN", "TELUR AYAM")]
    [InlineData("Plastlk kresek", "Plastik kresek")]
    [InlineData("(HINERAL)", "(MINERAL)")]
    public void Kata_yang_salah_baca_dibetulkan(string baca, string harap) => Assert.Equal(harap, Kosakata.Betulkan(baca, Buram));

    [Theory]
    [InlineData("KRATINGDAENG 150ML")]      // merek yang tidak ada di kosakata
    [InlineData("Bu Darmi")]
    [InlineData("KURMA AJWA 500GR")]
    [InlineData("PAKU BETON 5CM")]          // mirip PAKU/PALA, tetapi hurufnya tidak lazim tertukar
    [InlineData("BATERAI ABC A2")]
    [InlineData("ACAR BANGKOK BEKAS TELEPON KANTUNG MIKA TAMU")] // kata sah yang satu huruf dari AGAR, MANGKOK, BERAS, TAHU
    [InlineData("BATAGOR BANDUNG BIKA AMBON SATE MADURA")]
    [InlineData("KODE KENDALI CADANG LABA")]
    [InlineData("SAMBEL TERASI")]           // ejaan lain yang juga dipakai
    [InlineData("SUNLIGHT 755ML 1L 5KG B5")]
    [InlineData("SKU10158 0815")]
    public void Kata_yang_tidak_dikenal_dibiarkan(string teks) => Assert.Equal(teks, Kosakata.Betulkan(teks, Buram));

    [Fact]
    public void Dua_calon_yang_sama_dekat_tidak_ditebak() => Assert.Equal("HAMA", Kosakata.Betulkan("HAMA", Buram)); // NAMA atau MAMA

    [Fact]
    public void Tanda_baca_dan_spasi_tidak_berubah() => Assert.Equal("  GULA,  PASIR/ MINYAK-", Kosakata.Betulkan("  GULA,  PASIR/ HINYAK-", Buram));

    [Theory]
    [InlineData("Gulapasir", "Gula pasir")]
    [InlineData("MINYAKGORENG 2L", "MINYAK GORENG 2L")]
    [InlineData("HGulopasir", "Gula pasir")]
    [InlineData("Telur oyom", "Telur ayam")]
    [InlineData("Bawong merah", "Bawang merah")]
    public void Nama_barang_dicocokkan_ke_frasa_yang_lazim(string baca, string harap) => Assert.Equal(harap, Kosakata.BetulkanFrasa(baca, Buram));

    [Theory]
    [InlineData("Gula pasar")]            // kata yang sah semuanya
    [InlineData("Roti susu")]             // dekat dengan "Kopi susu"
    [InlineData("Gado-gado")]
    [InlineData("Teh Tawar")]            // sudah benar, termasuk huruf besarnya
    [InlineData("Bu Darmi")]
    [InlineData("Paku")]
    [InlineData("Kratingdaeng")]
    public void Nama_yang_tidak_mirip_frasa_dibiarkan(string nama) => Assert.Equal(nama, Kosakata.BetulkanFrasa(nama, Buram));

    [Fact]
    public void Frasa_yang_terbaca_jelas_tidak_diubah() => Assert.Equal("Gulapasir", Kosakata.BetulkanFrasa("Gulapasir", 0.99));
}
