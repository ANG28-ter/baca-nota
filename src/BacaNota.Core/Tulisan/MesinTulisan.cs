using System.Runtime.InteropServices;
using Microsoft.ML.OnnxRuntime;
using OpenCvSharp;

namespace BacaNota.Core;

/// <summary>
/// Menjalankan model PP-OCRv5 secara langsung supaya keluaran mentahnya bisa dinilai: satu pencari tulisan dan dua pengenal
/// kecil (Latin dan Inggris) yang kesalahannya berbeda. Dipakai sebentar untuk satu nota, lalu dibuang supaya memori kembali.
/// </summary>
public sealed class MesinTulisan : IDisposable
{
    readonly SessionOptions opsi, opsiSatu;
    readonly ParallelOptions serentak;
    readonly InferenceSession pencari, latin, inggris;
    readonly Abjad abjadLatin, abjadInggris;

    public MesinTulisan(int? thread = null)
    {
        int n = thread ?? Math.Clamp(Environment.ProcessorCount / 2, 1, 4);
        // Potongan tulisan kecil-kecil dan banyak: lebih cepat dibaca serentak, masing-masing satu thread.
        (opsi, opsiSatu, serentak) = (Opsi(n), Opsi(1), new() { MaxDegreeOfParallelism = n });
        var model = Path.Combine(AppContext.BaseDirectory, "models");
        pencari = new(Path.Combine(model, "v5", "ch_PP-OCRv5_mobile_det.onnx"), opsi);
        latin = new(Path.Combine(model, "v5", "latin_PP-OCRv5_rec_mobile_infer.onnx"), opsiSatu);
        inggris = new(Path.Combine(model, "tulisan", "en_PP-OCRv5_rec_mobile.onnx"), opsiSatu);
        abjadLatin = MuatAbjad(latin, Path.Combine(model, "v5", "ppocrv5_latin_dict.txt"));
        abjadInggris = MuatAbjad(inggris, Path.Combine(model, "tulisan", "en_dict.txt"));
    }

    static SessionOptions Opsi(int thread) => new() { IntraOpNumThreads = thread, InterOpNumThreads = 1, EnableCpuMemArena = false, EnableMemoryPattern = false, LogSeverityLevel = OrtLoggingLevel.ORT_LOGGING_LEVEL_ERROR };

    static Abjad MuatAbjad(InferenceSession sesi, string berkas) => new(File.ReadAllLines(berkas), sesi.OutputMetadata[sesi.OutputNames[0]].Dimensions[^1] is > 0 and var n ? n : null);

    /// <summary>Menjalankan pekerjaan untuk tiap unsur secara serentak, dengan urutan hasil yang tetap.</summary>
    public TKe[] Serentak<TDari, TKe>(IReadOnlyList<TDari> dari, Func<TDari, TKe> kerja)
    {
        var hasil = new TKe[dari.Count];
        Parallel.For(0, dari.Count, serentak, i => hasil[i] = kerja(dari[i]));
        return hasil;
    }

    static float[] Jalankan(InferenceSession sesi, float[] isi, long[] ukuran, out long[] bentuk)
    {
        using var masuk = OrtValue.CreateTensorValueFromMemory(isi, ukuran);
        using var jalan = new RunOptions();
        using var hasil = sesi.Run(jalan, new Dictionary<string, OrtValue> { [sesi.InputNames[0]] = masuk }, [sesi.OutputNames[0]]);
        bentuk = hasil[0].GetTensorTypeAndShape().Shape;
        return hasil[0].GetTensorDataAsSpan<float>().ToArray();
    }

    /// <summary>Mengenali satu potongan. Hasilnya peluang semua huruf di tiap bingkai.</summary>
    public Bingkai Kenali(Mat potongan, bool modelInggris)
    {
        const int Tinggi = 48, LebarMin = 320;
        int lebar = Math.Max(16, (int)Math.Ceiling((double)Tinggi * potongan.Width / potongan.Height));
        using var kecil = new Mat();
        Cv2.Resize(potongan, kecil, new Size(lebar, Tinggi), 0, 0, potongan.Height < Tinggi ? InterpolationFlags.Cubic : InterpolationFlags.Area);
        int penuh = Math.Max(lebar, LebarMin);
        var isi = new float[3 * Tinggi * penuh];
        for (int y = 0; y < Tinggi; y++)
        {
            var baris = MemoryMarshal.Cast<byte, Vec3b>(MemoryMarshal.CreateReadOnlySpan(ref kecil.At<byte>(y, 0), lebar * 3));
            for (int x = 0; x < lebar; x++)
            {
                isi[y * penuh + x] = baris[x].Item0 / 127.5f - 1;
                isi[(Tinggi + y) * penuh + x] = baris[x].Item1 / 127.5f - 1;
                isi[(2 * Tinggi + y) * penuh + x] = baris[x].Item2 / 127.5f - 1;
            }
        }
        var p = Jalankan(modelInggris ? inggris : latin, isi, [1, 3, Tinggi, penuh], out var bentuk);
        return new(p, (int)bentuk[1], modelInggris ? abjadInggris : abjadLatin);
    }

    /// <summary>
    /// Kotak tulisan di foto. Notanya dicari dulu di foto utuh, lalu bagian itu saja dibaca lebih besar, karena tulisan tangan
    /// yang tipis baru terlihat setelah diperbesar.
    /// </summary>
    public List<Point2f[]> CariKotak(Mat foto)
    {
        var kasar = CariKotak(foto, 960);
        if (kasar.Count == 0) return [];
        var titik = kasar.SelectMany(k => k).ToList();
        float x0 = titik.Min(p => p.X), x1 = titik.Max(p => p.X), y0 = titik.Min(p => p.Y), y1 = titik.Max(p => p.Y);
        // Total nota ditulis di pojok bawah, jauh dari tulisan lain, dan paling sering terlewat pada pencarian pertama.
        float tepi = 0.08f * Math.Max(x1 - x0, y1 - y0), bawah = 0.25f * (y1 - y0);
        var area = Rect.FromLTRB((int)Math.Max(0, x0 - tepi), (int)Math.Max(0, y0 - tepi), (int)Math.Min(foto.Width, x1 + tepi), (int)Math.Min(foto.Height, y1 + bawah));
        if (area.Width < 8 || area.Height < 8) return kasar;
        using var dekat = foto.SubMat(area);
        return [.. CariKotak(dekat, 1700).Select(k => k.Select(p => new Point2f(p.X + area.X, p.Y + area.Y)).ToArray())];
    }

    List<Point2f[]> CariKotak(Mat gambar, int sisi)
    {
        const double AmbangPiksel = 0.3, AmbangKotak = 0.5, Pelebaran = 1.5;
        double skala = (double)sisi / Math.Max(gambar.Width, gambar.Height);
        int lebar = Bulatkan(gambar.Width * skala), tinggi = Bulatkan(gambar.Height * skala);
        using var besar = new Mat();
        Cv2.Resize(gambar, besar, new Size(lebar, tinggi), 0, 0, skala > 1 ? InterpolationFlags.Cubic : InterpolationFlags.Area);
        var isi = new float[3 * lebar * tinggi];
        ReadOnlySpan<float> rata = [0.485f, 0.456f, 0.406f], sebar = [0.229f, 0.224f, 0.225f];
        for (int y = 0; y < tinggi; y++)
        {
            var baris = MemoryMarshal.CreateReadOnlySpan(ref besar.At<byte>(y, 0), lebar * 3);
            for (int s = 0; s < 3; s++)
            {
                int dasar = (s * tinggi + y) * lebar;
                for (int x = 0; x < lebar; x++) isi[dasar + x] = (baris[x * 3 + s] / 255f - rata[s]) / sebar[s];
            }
        }
        using var peta = Mat.FromPixelData(tinggi, lebar, MatType.CV_32FC1, Jalankan(pencari, isi, [1, 3, tinggi, lebar], out _));
        using var ambang = new Mat();
        Cv2.Threshold(peta, ambang, AmbangPiksel, 255, ThresholdTypes.Binary);
        ambang.ConvertTo(ambang, MatType.CV_8UC1);
        Cv2.FindContours(ambang, out Point[][] kontur, out _, RetrievalModes.List, ContourApproximationModes.ApproxSimple);

        var hasil = new List<Point2f[]>();
        double kx = (double)gambar.Width / lebar, ky = (double)gambar.Height / tinggi;
        foreach (var k in kontur)
        {
            if (k.Length < 4) continue;
            var kotak = Cv2.MinAreaRect(k);
            if (Math.Min(kotak.Size.Width, kotak.Size.Height) < 3) continue;
            var sudut = kotak.Points();
            if (Keyakinan(peta, sudut) < AmbangKotak) continue;
            double luas = kotak.Size.Width * (double)kotak.Size.Height, keliling = 2 * (kotak.Size.Width + (double)kotak.Size.Height);
            float tambah = (float)(2 * luas * Pelebaran / keliling);
            kotak.Size = new Size2f(kotak.Size.Width + tambah, kotak.Size.Height + tambah);
            hasil.Add(Urutkan([.. kotak.Points().Select(p => new Point2f((float)(p.X * kx), (float)(p.Y * ky)))]));
        }
        return hasil;
    }

    static int Bulatkan(double v) => Math.Max(32, (int)Math.Round(v / 32, MidpointRounding.ToEven) * 32);

    static double Keyakinan(Mat peta, Point2f[] sudut)
    {
        var titik = sudut.Select(p => new Point((int)p.X, (int)p.Y)).ToArray();
        var r = Cv2.BoundingRect(titik).Intersect(new Rect(0, 0, peta.Width, peta.Height));
        if (r.Width <= 0 || r.Height <= 0) return 0;
        using var topeng = new Mat(r.Size, MatType.CV_8UC1, Scalar.Black);
        Cv2.FillPoly(topeng, [titik.Select(p => new Point(p.X - r.X, p.Y - r.Y)).ToArray()], Scalar.White);
        using var bagian = peta.SubMat(r);
        return Cv2.Mean(bagian, topeng).Val0;
    }

    /// <summary>Kiri atas, kanan atas, kanan bawah, kiri bawah.</summary>
    public static Point2f[] Urutkan(Point2f[] p)
    {
        var x = p.OrderBy(q => q.X).ToArray();
        var kiri = x[..2].OrderBy(q => q.Y).ToArray();
        var kanan = x[2..].OrderBy(q => q.Y).ToArray();
        return [kiri[0], kanan[0], kanan[1], kiri[1]];
    }

    /// <summary>Kotak yang ditambah ruang di sekelilingnya, sekian bagian dari tingginya.</summary>
    public static Point2f[] Lebarkan(Point2f[] b, float bagian)
    {
        float tinggi = Jarak(b[0], b[3]), lebar = Math.Max(1, Jarak(b[0], b[1]));
        Point2f a = (b[1] - b[0]) * (tinggi * bagian / lebar), c = (b[3] - b[0]) * bagian;
        return [b[0] - a - c, b[1] + a - c, b[2] + a + c, b[3] - a + c];
    }

    public static float Jarak(Point2f a, Point2f b) => (float)a.DistanceTo(b);

    /// <summary>Memotong dan meluruskan satu kotak.</summary>
    public static Mat Potong(Mat foto, Point2f[] b)
    {
        float w = Math.Max(Jarak(b[0], b[1]), Jarak(b[3], b[2])), h = Math.Max(Jarak(b[0], b[3]), Jarak(b[1], b[2]));
        float skala = Math.Clamp(192 / Math.Max(1, h), 1, 4);
        int lebar = Math.Max(8, (int)(w * skala)), tinggi = Math.Max(8, (int)(h * skala));
        using var m = Cv2.GetPerspectiveTransform(b, [new(0, 0), new(lebar, 0), new(lebar, tinggi), new(0, tinggi)]);
        var hasil = new Mat();
        Cv2.WarpPerspective(foto, hasil, m, new Size(lebar, tinggi), InterpolationFlags.Cubic, BorderTypes.Replicate);
        return hasil;
    }

    public void Dispose()
    {
        pencari.Dispose();
        latin.Dispose();
        inggris.Dispose();
        opsi.Dispose();
        opsiSatu.Dispose();
    }
}
