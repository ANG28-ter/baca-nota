using OpenCvSharp;

namespace BacaNota.Core;

public sealed record KualitasFoto(double Ketajaman, double Kecerahan, bool Buram, bool Gelap, bool Terpotong)
{
    public bool Lolos => !Buram && !Gelap && !Terpotong;
}

/// <summary>Pemeriksaan sesudah jepret: buram, gelap, atau nota keluar bingkai.</summary>
public static class PemeriksaKualitas
{
    public const double BatasKetajaman = 9;
    public const double BatasKecerahan = 70;

    /// <summary>
    /// Di gambar 640x480 huruf nota sering tinggal sekitar 8 piksel, dan itu tidak bisa diselamatkan sesudah dijepret.
    /// Hanya untuk kamera: file foto kecil bisa saja sudah dipotong pas di tepi nota dan tetap terbaca.
    /// </summary>
    public static bool KameraTerlaluKecil(Size gambar) => Math.Min(gambar.Width, gambar.Height) < 720;

    public static KualitasFoto Periksa(Mat foto, Point2f[]? sudut)
    {
        using var nota = sudut is null ? foto.Clone() : DeteksiNota.Luruskan(foto, sudut);
        using var abu = new Mat();
        Cv2.CvtColor(nota, abu, ColorConversionCodes.BGR2GRAY);
        Cv2.Resize(abu, abu, new Size(800, Math.Max(1, 800 * abu.Height / abu.Width)), 0, 0, InterpolationFlags.Area);

        double kecerahan = Cv2.Mean(abu).Val0;
        double ketajaman = Ketajaman(abu, kecerahan);
        bool terpotong = sudut is not null && sudut.Count(p => DiTepi(p, foto)) >= 1;
        return new(ketajaman, kecerahan, ketajaman < BatasKetajaman, kecerahan < BatasKecerahan, terpotong);
    }

    /// <summary>
    /// Simpangan Laplacian di petak paling bertekstur (berisi huruf), dibagi kecerahan supaya foto redup tidak dikira buram.
    /// </summary>
    static double Ketajaman(Mat abu, double kecerahan)
    {
        using var lap = new Mat();
        Cv2.Laplacian(abu, lap, MatType.CV_32F, 3);
        const int petak = 80;
        int lebar = lap.Width, tinggi = lap.Height;
        var nilai = new List<double>();
        for (int y = 0; y + petak <= tinggi; y += petak)
            for (int x = 0; x + petak <= lebar; x += petak)
            {
                using var p = lap.SubMat(new Rect(x, y, petak, petak));
                Cv2.MeanStdDev(p, out _, out var s);
                nilai.Add(s.Val0);
            }
        if (nilai.Count == 0) return 0;
        nilai.Sort();
        return nilai[(int)(nilai.Count * 0.85)] / Math.Max(kecerahan, 20) * 100;
    }

    static bool DiTepi(Point2f p, Mat foto)
    {
        float batas = Math.Max(foto.Width, foto.Height) * 0.006f;
        return p.X < batas || p.Y < batas || p.X > foto.Width - 1 - batas || p.Y > foto.Height - 1 - batas;
    }
}
