using System.Runtime.InteropServices;
using OpenCvSharp;
using SkiaSharp;

/// <summary>Uji ujung ke ujung dengan OCR sungguhan pada foto nota buatan.</summary>
public class PembacaNotaTests
{
    static readonly DateOnly HariIni = new(2026, 12, 25);

    static Mat FotoNota(string teks)
    {
        using var kertas = new SKBitmap(new SKImageInfo(620, 900, SKColorType.Bgra8888, SKAlphaType.Opaque));
        using (var c = new SKCanvas(kertas))
        using (var huruf = new SKFont(SKTypeface.FromFamilyName("Consolas"), 27))
        using (var tinta = new SKPaint { Color = new SKColor(50, 50, 55), IsAntialias = true })
        {
            c.Clear(new SKColor(232, 230, 226));
            float y = 70;
            foreach (var b in teks.ReplaceLineEndings("\n").Split('\n')) { c.DrawText(b, 30, y, huruf, tinta); y += 42; }
        }
        using var bgra = Mat.FromPixelData(kertas.Height, kertas.Width, MatType.CV_8UC4, kertas.GetPixels());
        using var bgr = new Mat();
        Cv2.CvtColor(bgra, bgr, ColorConversionCodes.BGRA2BGR);

        var foto = new Mat(1080, 1920, MatType.CV_8UC3);
        Cv2.Randn(foto, new Scalar(45, 70, 100), new Scalar(8, 8, 8));
        using var m = Cv2.GetPerspectiveTransform([new(0, 0), new(619, 0), new(619, 899), new(0, 899)], [new(640, 70), new(1290, 100), new(1330, 1010), new(600, 980)]);
        Cv2.WarpPerspective(bgr, foto, m, foto.Size(), InterpolationFlags.Linear, BorderTypes.Transparent);
        Cv2.GaussianBlur(foto, foto, new Size(3, 3), 0.7);
        return foto;
    }

    const string Struk = """
              TOKO SUMBER REJEKI
           Jl. Pasar Baru No. 12
        Tgl 03/11/2026  14:05

        GULA PASIR 1KG
          2 x 17.500        35.000
        MINYAK GORENG 2L
          1 x 38.000        38.000
        TELUR AYAM
          3 x 28.500        85.500
        --------------------------
        TOTAL              158.500
        TUNAI              200.000
        KEMBALI             41.500
        """;

    [Fact]
    public void Foto_miring_dibaca_sampai_total_cocok()
    {
        using var mesin = new MesinOcr();
        using var foto = FotoNota(Struk);
        var h = new PembacaNota(mesin.Baca).Baca(foto, [], _ => null, HariIni).Ekstraksi;
        Assert.Equal(new DateOnly(2026, 11, 3), h.Tanggal);
        Assert.Equal("TOKO SUMBER REJEKI", h.NamaToko);
        Assert.Equal([("GULA PASIR 1KG", 2m, 35000L), ("MINYAK GORENG 2L", 1m, 38000L), ("TELUR AYAM", 3m, 85500L)], h.Item.Select(i => (i.Nama, i.Jumlah, i.Subtotal)));
        Assert.Equal(158500, h.Total);
        Assert.False(h.RaguTotal);
    }

    [Fact]
    public void Koreksi_nama_toko_sebelumnya_diterapkan()
    {
        var baca = new PembacaNota(_ => [new("TK MJU JY", 0, 100, 10, 20, 0, 0.5)]);
        using var foto = new Mat(100, 100, MatType.CV_8UC3, Scalar.Black);
        var h = baca.Baca(foto, [], n => n == "TK MJU JY" ? "Toko Maju Jaya" : null, HariIni).Ekstraksi;
        Assert.Equal("Toko Maju Jaya", h.NamaToko);
        Assert.False(h.RaguToko);
    }

    /// <summary>OCR palsu yang mencatat ukuran gambar yang diterimanya. Kotak dibuat relatif terhadap ukuran itu.</summary>
    static (HasilEkstraksi Hasil, List<Size> Ukuran) BacaPalsu(Size foto, params Func<Size, List<KotakTeks>>[] jawaban)
    {
        var ukuran = new List<Size>();
        var baca = new PembacaNota(m => { ukuran.Add(m.Size()); return jawaban[Math.Min(ukuran.Count, jawaban.Length) - 1](m.Size()); });
        using var kosong = new Mat(foto, MatType.CV_8UC3, Scalar.Black); // tanpa tepi nota
        return (baca.Baca(kosong, [], _ => null, HariIni).Ekstraksi, ukuran);
    }

    static List<KotakTeks> BarisTotal(Size u, string angka, double kiri, double kanan, double atas, double bawah)
    {
        double t = u.Height * 0.02;
        return
        [
            new("TOKO MAJU", u.Width * kiri, u.Width * kanan, u.Height * atas, t, 0, 0.9),
            new("TOTAL", u.Width * kiri, u.Width * (kiri + (kanan - kiri) * 0.4), u.Height * bawah, t, 0, 0.9),
            new(angka, u.Width * (kiri + (kanan - kiri) * 0.6), u.Width * kanan, u.Height * bawah, t, 0, 0.9),
        ];
    }

    [Fact]
    public void Foto_kecil_diperbesar_sebelum_dibaca()
    {
        var (_, ukuran) = BacaPalsu(new Size(640, 480), _ => []);
        Assert.Equal(new Size(1280, 960), ukuran[0]);
    }

    [Fact]
    public void Tanpa_tepi_nota_area_bertulisan_dibaca_ulang_lebih_dekat()
    {
        var (h, ukuran) = BacaPalsu(new Size(1920, 1080),
            u => BarisTotal(u, "18.5", 0.4, 0.6, 0.2, 0.8),
            u => [.. BarisTotal(u, "18.500", 0.1, 0.9, 0.1, 0.9), new("TUNAI 20.000 KEMBALI 1.500", 10, 200, 5, 10, 0, 0.9)]);
        Assert.Equal(2, ukuran.Count);
        Assert.True(ukuran[1].Height > ukuran[1].Width, $"potongan harus mengikuti bentuk area tulisan, bukan {ukuran[1]}");
        Assert.Equal(1280, ukuran[1].Height);
        Assert.Equal(18500, h.Total);
    }

    [Fact]
    public void Bacaan_pertama_dipakai_kalau_bacaan_ulang_lebih_sedikit()
    {
        var (h, ukuran) = BacaPalsu(new Size(1920, 1080), u => BarisTotal(u, "18.500", 0.4, 0.6, 0.2, 0.8), _ => []);
        Assert.Equal(2, ukuran.Count);
        Assert.Equal(18500, h.Total);
    }

    [Fact]
    public void Tulisan_yang_sudah_memenuhi_foto_tidak_dibaca_dua_kali()
    {
        var (_, ukuran) = BacaPalsu(new Size(900, 1300), u => BarisTotal(u, "18.500", 0.05, 0.95, 0.05, 0.95));
        Assert.Single(ukuran);
    }

    [Fact]
    public void Model_ocr_dilepas_setelah_menganggur_lalu_dimuat_lagi()
    {
        using var mesin = new MesinOcr(TimeSpan.FromMilliseconds(50));
        using var kosong = new Mat(200, 200, MatType.CV_8UC3, Scalar.White);
        Assert.False(mesin.Termuat);
        Assert.Empty(mesin.Baca(kosong));
        Assert.True(SpinWait.SpinUntil(() => !mesin.Termuat, 5000));
        Assert.Empty(mesin.Baca(kosong));
    }
}
