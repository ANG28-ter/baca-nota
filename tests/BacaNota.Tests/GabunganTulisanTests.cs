using System.Runtime.InteropServices;
using OpenCvSharp;
using SkiaSharp;

/// <summary>Kapan bacaan tulisan tangan dipakai, dan nota bertabel rekaan yang dibaca dengan model sungguhan.</summary>
public class GabunganTulisanTests
{
    static readonly DateOnly HariIni = new(2026, 12, 25);

    static KotakTeks K(string teks, double x, double y, double yakin = 0.6) => new(teks, x, x + 12 * teks.Length, y, 20, 0, yakin);
    static readonly KotakTeks[] Kepala = [K("NAMA BARANG", 100, 100), K("JUMLAH", 600, 100)];

    static HasilTulisan Tulisan(bool cocok = true, bool tertulis = true, DateOnly? tanggal = null, string? toko = null, params ItemHasil[] item) =>
        new(tanggal, true, toko, [.. item], cocok ? -5000 : 0, 45000, tertulis, cocok);
    static readonly ItemHasil Panci = new("Panci", 1, 50000, 50000, true), Wajan = new("Wajan", 1, 20000, 20000, true);

    static (HasilEkstraksi Hasil, int Panggilan) Baca(IEnumerable<KotakTeks> kotak, HasilTulisan? tulisan, Func<string, string?>? koreksi = null)
    {
        int n = 0;
        using var foto = new Mat(1300, 900, MatType.CV_8UC3, Scalar.Black);
        var h = new PembacaNota(_ => [.. kotak], (_, _) => { n++; return tulisan; }).Baca(foto, [], koreksi ?? (_ => null), HariIni).Ekstraksi;
        return (h, n);
    }

    [Fact]
    public void Nota_yang_terbaca_jelas_tidak_dibaca_ulang()
    {
        var (h, n) = Baca([.. Kepala, K("Gula pasir", 100, 200, 0.99), K("17.500", 600, 200, 0.99), K("Kopi bubuk", 100, 250, 0.99), K("12.500", 600, 250, 0.99), K("TOTAL", 100, 400, 0.99), K("30.000", 600, 400, 0.99)], Tulisan(item: Panci));
        Assert.Equal((0, 30000L), (n, h.Total));
    }

    [Fact]
    public void Struk_tanpa_kepala_tabel_tidak_dibaca_ulang() => Assert.Equal(0, Baca([K("Fotal", 100, 400), K("22.5", 600, 400)], Tulisan(item: Panci)).Panggilan);

    [Fact]
    public void Bacaan_tulisan_yang_hitungannya_cocok_menggantikan_bacaan_ragu()
    {
        var (h, n) = Baca([.. Kepala, K("Pnci", 100, 200), K("50.80", 600, 200)], Tulisan(tanggal: new(2026, 11, 14), item: Panci));
        Assert.Equal(1, n);
        Assert.Equal([Panci], h.Item);
        Assert.Equal((-5000L, 45000L, false), (h.Penyesuaian, h.Total, h.TotalDihitung));
        Assert.True(h.RaguTotal, "tulisan tangan selalu diminta dicek");
        Assert.Equal(new DateOnly(2026, 11, 14), h.Tanggal);
        Assert.False(h.RaguTanggal);
    }

    [Fact]
    public void Bacaan_lama_tetap_dipakai_kalau_tulisan_tidak_punya_bukti_lebih()
    {
        var (h, n) = Baca([.. Kepala, K("Wajan", 100, 200), K("Rp 25.000", 600, 200)], Tulisan(cocok: false, tertulis: false, item: Wajan));
        Assert.Equal(1, n);
        Assert.Equal(25000, Assert.Single(h.Item).Subtotal);
    }

    [Fact]
    public void Barang_yang_terlewat_di_nota_tanpa_total_dilengkapi()
    {
        var (h, _) = Baca([.. Kepala, K("Wajan", 100, 200), K("Rp 20.000", 600, 200)], Tulisan(cocok: false, tertulis: false, item: [Panci, Wajan]));
        Assert.Equal([Panci, Wajan], h.Item);
        Assert.True(h.TotalDihitung);
    }

    [Fact]
    public void Bacaan_tulisan_mengisi_nota_yang_barangnya_tidak_terbaca()
    {
        var (h, _) = Baca(Kepala, Tulisan(cocok: false, tertulis: false, item: Wajan));
        Assert.Equal([Wajan], h.Item);
        Assert.True(h.TotalDihitung);
    }

    [Fact]
    public void Nama_toko_dari_logo_ikut_dikoreksi_dengan_koreksi_sebelumnya()
    {
        var (h, _) = Baca(Kepala, Tulisan(toko: "SINAR", item: Panci), n => n == "SINAR" ? "Sinar Terang" : null);
        Assert.Equal("Sinar Terang", h.NamaToko);
        Assert.False(h.RaguToko);
        Assert.True(Baca(Kepala, Tulisan(toko: "SINAR", item: Panci)).Hasil.RaguToko);
    }

    [Fact]
    public void Tabel_yang_tidak_ditemukan_membiarkan_bacaan_lama() => Assert.Null(Baca(Kepala, null).Hasil.Total);

    // ---- model sungguhan ----

    static readonly string? HurufTangan = new[] { "Segoe Print", "Ink Free" }.FirstOrDefault(n => SKTypeface.FromFamilyName(n).FamilyName == n);

    static Mat FotoNotaTangan(int jarakTanggal = 0)
    {
        using var kertas = new SKBitmap(new SKImageInfo(1000, 900, SKColorType.Bgra8888, SKAlphaType.Opaque));
        using (var c = new SKCanvas(kertas))
        using (var cetak = new SKFont(SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold), 26))
        using (var tangan = new SKFont(SKTypeface.FromFamilyName(HurufTangan), 40))
        using (var biru = new SKPaint { Color = new SKColor(60, 80, 160), IsAntialias = true, StrokeWidth = 2 })
        using (var tinta = new SKPaint { Color = new SKColor(35, 35, 45), IsAntialias = true })
        {
            c.Clear(new SKColor(236, 236, 240));
            if (jarakTanggal == 0) c.DrawText("14/11", 700, 70, tangan, tinta);
            else { c.DrawText("14/", 700, 70, tangan, tinta); c.DrawText("11", 700 + tangan.MeasureText("14/") + jarakTanggal, 70, tangan, tinta); }
            c.DrawText("NAMA BARANG", 180, 170, cetak, biru);
            c.DrawText("HARGA", 560, 170, cetak, biru);
            c.DrawText("JUMLAH", 780, 170, cetak, biru);
            for (int i = 0; i < 9; i++) c.DrawLine(40, 190 + 65 * i, 960, 190 + 65 * i, biru);
            c.DrawText("Panci besar", 150, 240, tangan, tinta); c.DrawText("165.000", 770, 240, tangan, tinta);
            c.DrawText("Wajan", 150, 305, tangan, tinta); c.DrawText("85.000", 770, 305, tangan, tinta);
            c.DrawText("Jumlah Rp", 560, 760, cetak, biru); c.DrawText("250.000", 770, 760, tangan, tinta);
        }
        using var bgra = Mat.FromPixelData(kertas.Height, kertas.Width, MatType.CV_8UC4, kertas.GetPixels());
        using var bgr = new Mat();
        Cv2.CvtColor(bgra, bgr, ColorConversionCodes.BGRA2BGR);
        var foto = new Mat();
        Cv2.Resize(bgr, foto, new Size(640, 576), 0, 0, InterpolationFlags.Area);
        Cv2.GaussianBlur(foto, foto, new Size(3, 3), 0.6);
        return foto;
    }

    [Fact]
    public void Nota_bertabel_tulisan_tangan_dibaca_sampai_hitungannya_cocok()
    {
        Assert.SkipWhen(HurufTangan is null, "huruf tulisan tangan Windows tidak terpasang");
        using var foto = FotoNotaTangan();
        using var mesin = new MesinTulisan();
        var h = PembacaTulisan.Baca(foto, HariIni, mesin);
        Assert.NotNull(h);
        Assert.Equal([165000L, 85000L], h.Item.Select(i => i.Subtotal));
        Assert.True(NamaToko.Kemiripan(h.Item[0].Nama, "Panci besar") >= 0.8, h.Item[0].Nama);
        Assert.Equal((0L, 250000L, true, true), (h.Potongan, h.Total, h.TotalTertulis, h.Cocok));
        Assert.Equal(new DateOnly(2026, 11, 14), h.Tanggal);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(22)]
    public void Tanggal_yang_terpisah_dua_kotak_tetap_utuh(int jarak)
    {
        Assert.SkipWhen(HurufTangan is null, "huruf tulisan tangan Windows tidak terpasang");
        using var foto = FotoNotaTangan(jarak);
        using var mesin = new MesinTulisan();
        Assert.Equal(new DateOnly(2026, 11, 14), PembacaTulisan.Baca(foto, HariIni, mesin)?.Tanggal);
    }

    [Fact]
    public void Foto_tanpa_tulisan_bukan_nota_bertabel()
    {
        using var kosong = new Mat(480, 640, MatType.CV_8UC3, Scalar.White);
        using var mesin = new MesinTulisan();
        Assert.Null(PembacaTulisan.Baca(kosong, HariIni, mesin));
    }
}
