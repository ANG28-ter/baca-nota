using Microsoft.ML.OnnxRuntime;
using OpenCvSharp;
using RapidOcrNet;
using SkiaSharp;

namespace BacaNota.Core;

/// <summary>
/// OCR lokal PP-OCRv5 (huruf Latin) lewat ONNX Runtime. Model dimuat saat pertama dipakai dan dilepas
/// setelah menganggur, supaya memori aplikasi tetap kecil di komputer low spec.
/// </summary>
public sealed class MesinOcr : IDisposable
{
    /// <summary>Sisi terpanjang gambar yang diproses. Lebih besar lebih teliti, tetapi lebih lambat dan boros memori.</summary>
    public const int SisiMaks = 1280;

    static readonly RapidOcrOptions Opsi = RapidOcrOptions.Default with { ImgResize = SisiMaks, DoAngle = false };

    readonly Lock kunci = new();
    readonly TimeSpan lepasSetelah;
    readonly Timer pewaktu;
    readonly int thread;
    RapidOcr? ocr;

    public MesinOcr(TimeSpan? lepasSetelah = null, int? thread = null)
    {
        this.lepasSetelah = lepasSetelah ?? TimeSpan.FromSeconds(60);
        this.thread = thread ?? Math.Clamp(Environment.ProcessorCount / 2, 1, 4);
        pewaktu = new Timer(_ => Lepas());
    }

    public bool Termuat => ocr is not null;

    public List<KotakTeks> Baca(Mat gambar)
    {
        lock (kunci)
        {
            pewaktu.Change(Timeout.Infinite, Timeout.Infinite);
            try
            {
                ocr ??= Muat();
                using var bgra = new Mat();
                Cv2.CvtColor(gambar, bgra, ColorConversionCodes.BGR2BGRA);
                using var bitmap = new SKBitmap();
                bitmap.InstallPixels(new SKImageInfo(bgra.Width, bgra.Height, SKColorType.Bgra8888, SKAlphaType.Opaque), bgra.Data, (int)bgra.Step());
                return ocr.Detect(bitmap, Opsi).TextBlocks.Select(Ubah).ToList();
            }
            finally { pewaktu.Change(lepasSetelah, Timeout.InfiniteTimeSpan); }
        }
    }

    RapidOcr Muat()
    {
        // Arena dan pola memori ONNX dimatikan: puncak RAM turun jauh, waktunya hampir sama.
        var sesi = new SessionOptions { IntraOpNumThreads = thread, InterOpNumThreads = 1, EnableCpuMemArena = false, EnableMemoryPattern = false };
        var model = Path.Combine(AppContext.BaseDirectory, "models", "v5");
        var baru = new RapidOcr();
        baru.InitModels(
            Path.Combine(model, "ch_PP-OCRv5_mobile_det.onnx"),
            Path.Combine(model, "ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx"),
            Path.Combine(model, "latin_PP-OCRv5_rec_mobile_infer.onnx"),
            Path.Combine(model, "ppocrv5_latin_dict.txt"),
            sesi);
        return baru;
    }

    static KotakTeks Ubah(TextBlock b)
    {
        var p = b.BoxPoints; // kiri atas, kanan atas, kanan bawah, kiri bawah
        double lebar = Math.Max(1, p[1].X - p[0].X);
        double tinggi = Math.Max(1, (p[3].Y - p[0].Y + p[2].Y - p[1].Y) / 2.0);
        double yakin = b.CharScores is { Length: > 0 } s ? s.Average() : 0;
        return new(b.Text.Trim(), Math.Min(p[0].X, p[3].X), Math.Max(p[1].X, p[2].X), p.Average(q => (double)q.Y), tinggi, (p[1].Y - p[0].Y) / lebar, yakin);
    }

    void Lepas()
    {
        lock (kunci)
        {
            ocr?.Dispose();
            ocr = null;
        }
        GC.Collect(2, GCCollectionMode.Aggressive, true, true);
    }

    public void Dispose()
    {
        pewaktu.Dispose();
        lock (kunci) { ocr?.Dispose(); ocr = null; }
    }
}
