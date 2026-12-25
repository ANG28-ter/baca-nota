using OpenCvSharp;

namespace BacaNota.Core;

/// <summary>
/// Membaca nama toko yang dicetak sebagai logo berwarna biru, warna cetak nota kontan yang paling umum. Pencari tulisan sering
/// melewatkan logo, jadi di sini jendela sempit digeser di atas logo dan kata yang paling sering muncul yang dipakai.
/// </summary>
static class PembacaLogo
{
    /// <param name="area">Bagian foto di atas tabel nota.</param>
    /// <param name="satuan">Perbandingan ukuran huruf nota ini terhadap foto 640 piksel.</param>
    public static string? Cari(Mat foto, Rect area, double satuan, MesinTulisan mesin)
    {
        area = area.Intersect(new Rect(0, 0, foto.Width, foto.Height));
        if (area.Width < 40 * satuan || area.Height < 15 * satuan) return null;
        if (Wilayah(foto, area, satuan) is not { } w) return null;
        int bawah = w.Bottom;
        var atas = Suara(Geser(foto, w.X + (int)(0.25 * w.Width), w.Y, w.Right, bawah, [14, 17], satuan, mesin));
        if (atas.Count == 0) return null;
        var (kata, nilai, y) = atas[0];
        if (nilai < 0.4) return null;

        var kedua = new List<(string, double, double)>();
        foreach (var kiri in new[] { 0.3, 0.4, 0.5 })
            kedua.AddRange(Geser(foto, w.X + (int)(kiri * w.Width), y + 5 * satuan, w.X + (int)(0.95 * w.Width), Math.Min(y + 30 * satuan, bawah + 2 * satuan), [11, 14, 17], satuan, mesin));
        var lanjut = Suara(kedua).Where(s => s.Y > y + 7 * satuan && NamaToko.Jarak(s.Kata, kata) > 1)
            .Select(s => (s.Kata, Nilai: s.Nilai + (Kosakata.Dikenal(s.Kata) ? 0.8 : 0))).OrderByDescending(s => s.Nilai).FirstOrDefault();
        return lanjut.Nilai >= 0.8 ? $"{kata} {lanjut.Kata}" : kata;
    }

    static Rect? Wilayah(Mat foto, Rect area, double satuan)
    {
        using var bagian = foto.SubMat(area);
        using var hsv = new Mat();
        Cv2.CvtColor(bagian, hsv, ColorConversionCodes.BGR2HSV);
        using var biru = new Mat();
        Cv2.InRange(hsv, new Scalar(96, 76, 61), new Scalar(124, 255, 255), biru);
        using var inti = Mat.Ones(Math.Max(3, (int)(7 * satuan)), Math.Max(3, (int)(17 * satuan)), MatType.CV_8UC1).ToMat();
        Cv2.MorphologyEx(biru, biru, MorphTypes.Close, inti);
        using var label = new Mat(); using var ukuran = new Mat(); using var pusat = new Mat();
        int n = Cv2.ConnectedComponentsWithStats(biru, label, ukuran, pusat);
        int terbesar = -1, luas = 0;
        for (int i = 1; i < n; i++) if (ukuran.At<int>(i, 4) > luas) (terbesar, luas) = (i, ukuran.At<int>(i, 4));
        if (terbesar < 0) return null;
        int x = ukuran.At<int>(terbesar, 0), y = ukuran.At<int>(terbesar, 1), l = ukuran.At<int>(terbesar, 2), t = ukuran.At<int>(terbesar, 3);
        if (l < 40 * satuan || t < 15 * satuan) return null;
        int atas = Math.Max(0, area.Y + y - 2), bawah = (int)Math.Min(area.Y + y + t + 2, atas + 62 * satuan);
        return Rect.FromLTRB(area.X + x, atas, area.X + x + l + 4, bawah);
    }

    static List<(string Kata, double Nilai, double Y)> Geser(Mat foto, double x0, double y0, double x1, double y1, int[] tinggi, double satuan, MesinTulisan mesin)
    {
        const double Miring = 0.05;
        var jendela = new List<(double Y, float Tinggi)>();
        foreach (var h in tinggi)
            for (double y = y0; y < y1 - h * satuan; y += 3 * satuan)
                jendela.Add((y, (float)(h * satuan)));
        return [.. mesin.Serentak(jendela, j =>
        {
            float a = (float)j.Y, b = (float)(j.Y + Miring * (x1 - x0)), t = j.Tinggi;
            using var potongan = MesinTulisan.Potong(foto, [new((float)x0, a), new((float)x1, b), new((float)x1, b + t), new((float)x0, a + t)]);
            var (teks, yakin) = mesin.Kenali(potongan, true).Terkuat();
            int huruf = teks.Count(char.IsLetter);
            bool kata = huruf >= 3 && huruf >= 0.8 * teks.Replace(" ", "").Length && yakin > 0.6;
            return (Kata: kata ? teks : "", Yakin: yakin, Y: j.Y + t / 2 + Miring * (x1 - x0) / 2);
        }).Where(b => b.Kata.Length > 0)];
    }

    /// <summary>Kata yang sama di banyak jendela lebih dipercaya daripada satu bacaan yang sangat yakin.</summary>
    static List<(string Kata, double Nilai, double Y)> Suara(IEnumerable<(string Kata, double Yakin, double Y)> bacaan) =>
        [.. bacaan.GroupBy(b => b.Kata.ToUpperInvariant().Trim(' ', '.', '-', ',')).Select(g => (g.Key, g.Sum(b => b.Yakin - 0.6), g.Average(b => b.Y))).OrderByDescending(g => g.Item2)];
}
