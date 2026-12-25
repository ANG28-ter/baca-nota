using OpenCvSharp;

public class GambarTests
{
    static readonly Point2f[] Sudut = [new(420, 130), new(860, 160), new(890, 950), new(380, 930)];

    /// <summary>Meja bertekstur dengan kertas nota miring berisi baris teks.</summary>
    static Mat Foto(Point2f[] sudut, double terang = 1, double blur = 0, Scalar? meja = null)
    {
        var foto = new Mat(1080, 1280, MatType.CV_8UC3);
        Cv2.Randn(foto, meja ?? new Scalar(45, 70, 100), new Scalar(8, 8, 8));
        using var kertas = new Mat(900, 480, MatType.CV_8UC3, new Scalar(225, 228, 230));
        for (int y = 60; y < 860; y += 40)
        {
            Cv2.PutText(kertas, "GULA PASIR", new Point(25, y), HersheyFonts.HersheySimplex, 0.8, new Scalar(40, 40, 40), 2);
            Cv2.PutText(kertas, "17.500", new Point(350, y), HersheyFonts.HersheySimplex, 0.8, new Scalar(40, 40, 40), 2);
        }
        using var m = Cv2.GetPerspectiveTransform([new(0, 0), new(479, 0), new(479, 899), new(0, 899)], sudut);
        Cv2.WarpPerspective(kertas, foto, m, foto.Size(), InterpolationFlags.Linear, BorderTypes.Transparent);
        if (blur > 0) Cv2.GaussianBlur(foto, foto, new Size(), blur);
        if (terang != 1) foto.ConvertTo(foto, -1, terang);
        return foto;
    }

    [Fact]
    public void Tepi_nota_ditemukan_berurutan_dari_kiri_atas()
    {
        using var f = Foto(Sudut);
        var s = DeteksiNota.Cari(f)!;
        Assert.NotNull(s);
        for (int i = 0; i < 4; i++) Assert.InRange(s[i].DistanceTo(Sudut[i]), 0, 15);
    }

    static readonly Scalar KayuTerang = new(140, 180, 210);

    static void SudutHarusCocok(Point2f[]? s)
    {
        Assert.NotNull(s);
        for (int i = 0; i < 4; i++) Assert.InRange(s[i].DistanceTo(Sudut[i]), 0, 25);
    }

    [Fact]
    public void Tepi_ditemukan_di_meja_kayu_terang_dengan_cahaya_tidak_rata()
    {
        using var f = Foto(Sudut, meja: KayuTerang);
        // Sisi kanan foto lebih gelap 45% daripada sisi kiri.
        using var gradasi = new Mat(1, f.Width, MatType.CV_32FC3);
        for (int x = 0; x < 1280; x++) gradasi.Set(0, x, new Vec3f(1 - 0.45f * x / 1280, 1 - 0.45f * x / 1280, 1 - 0.45f * x / 1280));
        using var penuh = new Mat(); Cv2.Repeat(gradasi, f.Height, 1, penuh);
        using var a = new Mat(); f.ConvertTo(a, MatType.CV_32FC3);
        Cv2.Multiply(a, penuh, a); a.ConvertTo(f, MatType.CV_8UC3);
        SudutHarusCocok(DeteksiNota.Cari(f));
    }

    [Fact]
    public void Tangan_yang_memegang_nota_tidak_ikut_terpotong()
    {
        using var f = Foto(Sudut, meja: new Scalar(35, 35, 40));
        Cv2.Ellipse(f, new Point(230, 880), new Size(180, 70), -10, 0, 360, new Scalar(130, 160, 205), -1);
        Cv2.Rectangle(f, new Rect(0, 850, 200, 230), new Scalar(130, 160, 205), -1);
        SudutHarusCocok(DeteksiNota.Cari(f));
    }

    [Fact]
    public void Benda_terang_tak_beraturan_tidak_dianggap_nota()
    {
        using var f = new Mat(1080, 1280, MatType.CV_8UC3, new Scalar(40, 40, 40));
        Cv2.Circle(f, new Point(600, 500), 300, new Scalar(220, 220, 220), -1);
        Assert.Null(DeteksiNota.Cari(f));
    }

    [Fact]
    public void Meja_kosong_tidak_dianggap_nota()
    {
        using var f = new Mat(1080, 1280, MatType.CV_8UC3);
        Cv2.Randn(f, new Scalar(45, 70, 100), new Scalar(8, 8, 8));
        Assert.Null(DeteksiNota.Cari(f));
    }

    [Fact]
    public void Nota_diluruskan_ke_ukuran_aslinya()
    {
        using var f = Foto(Sudut);
        using var lurus = DeteksiNota.Luruskan(f, Sudut);
        Assert.InRange(lurus.Width, 430, 530);
        Assert.InRange(lurus.Height, 760, 830);
        var pojok = lurus.At<Vec3b>(5, 5); // kertas, bukan meja
        Assert.True(pojok.Item0 > 180);
    }

    [Fact]
    public void Foto_bagus_lolos()
    {
        using var f = Foto(Sudut);
        var k = PemeriksaKualitas.Periksa(f, DeteksiNota.Cari(f));
        Assert.True(k.Lolos, k.ToString());
    }

    [Fact]
    public void Foto_buram_terdeteksi()
    {
        using var f = Foto(Sudut, blur: 5);
        Assert.True(PemeriksaKualitas.Periksa(f, DeteksiNota.Cari(f)).Buram);
    }

    [Fact]
    public void Foto_gelap_terdeteksi()
    {
        using var f = Foto(Sudut, terang: 0.2);
        Assert.True(PemeriksaKualitas.Periksa(f, DeteksiNota.Cari(f)).Gelap);
    }

    [Fact]
    public void Nota_keluar_bingkai_terdeteksi_terpotong()
    {
        using var f = Foto([new(420, 330), new(860, 360), new(890, 1250), new(380, 1230)]);
        Assert.True(PemeriksaKualitas.Periksa(f, DeteksiNota.Cari(f)).Terpotong);
    }

    [Theory]
    [InlineData(640, 480, true)]
    [InlineData(480, 640, true)] // kamera diputar
    [InlineData(960, 720, false)]
    [InlineData(1280, 720, false)]
    [InlineData(720, 1280, false)]
    [InlineData(1920, 1080, false)]
    public void Gambar_kamera_di_bawah_720_terlalu_kecil_untuk_nota(int lebar, int tinggi, bool kecil) =>
        Assert.Equal(kecil, PemeriksaKualitas.KameraTerlaluKecil(new Size(lebar, tinggi)));

    [Theory]
    [InlineData(1836, 3264, 1125, 2000)] // kamera yang mengirim gambar lebih besar daripada yang diminta
    [InlineData(1920, 1080, 1920, 1080)]
    public void Jepretan_kamera_dikecilkan_sama_seperti_foto_dari_berkas(int lebar, int tinggi, int lebarHasil, int tinggiHasil)
    {
        using var asli = new Mat(tinggi, lebar, MatType.CV_8UC3, Scalar.White);
        using var hasil = BacaNota.Core.Foto.Kecilkan(asli);
        Assert.Equal((lebarHasil, tinggiHasil), (hasil.Width, hasil.Height));
        Assert.NotEqual(asli.Data, hasil.Data); // salinan: gambar kamera yang asli segera dibuang
    }
}
