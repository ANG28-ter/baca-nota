using BacaNota.Core;
using OpenCvSharp;

namespace BacaNota.App;

/// <summary>
/// Membaca kamera di thread latar. Setiap frame hanya ditampilkan, tidak dianalisis;
/// pemeriksaan gambar baru dilakukan setelah pengguna menekan jepret.
/// </summary>
public sealed class Kamera : IDisposable
{
    const int LebarPratinjau = 960;
    static readonly TimeSpan JedaPratinjau = TimeSpan.FromMilliseconds(66); // cukup 15 gambar per detik

    static readonly Lock satuSesi = new(); // kamera baru menunggu sesi sebelumnya benar-benar lepas

    readonly CancellationTokenSource henti = new();
    readonly Lock kunci = new();
    readonly Action<Mat, Size> tampilkan;
    readonly Action<string> gagal;
    readonly Task tugas;
    Mat? terakhir;

    /// <param name="tampilkan">Dipanggil di thread latar dengan gambar pratinjau dan ukuran gambar aslinya; Mat hanya berlaku selama pemanggilan.</param>
    /// <param name="gagal">Dipanggil sekali jika kamera tidak bisa dibuka atau terputus.</param>
    public Kamera(int nomor, int tinggi, bool jpeg, int putaran, Action<Mat, Size> tampilkan, Action<string> gagal)
    {
        this.tampilkan = tampilkan;
        this.gagal = gagal;
        tugas = Task.Factory.StartNew(() => Jalan(nomor, tinggi, jpeg, putaran), TaskCreationOptions.LongRunning);
    }

    void Jalan(int nomor, int tinggi, bool jpeg, int putaran)
    {
        lock (satuSesi)
            if (!henti.IsCancellationRequested) Tangkap(nomor, tinggi, jpeg, putaran);
    }

    void Tangkap(int nomor, int tinggi, bool jpeg, int putaran)
    {
        try
        {
            using var cap = new VideoCapture(nomor, VideoCaptureAPIs.DSHOW);
            if (!cap.IsOpened()) { gagal("Kamera tidak bisa dibuka. Mungkin sedang dipakai aplikasi lain."); return; }
            if (jpeg) cap.Set(VideoCaptureProperties.FourCC, VideoWriter.FourCC('M', 'J', 'P', 'G'));
            cap.Set(VideoCaptureProperties.FrameWidth, tinggi * 16 / 9);
            cap.Set(VideoCaptureProperties.FrameHeight, tinggi);
            cap.Set(VideoCaptureProperties.BufferSize, 1);

            using var kecil = new Mat();
            var tampilBerikut = DateTime.MinValue;
            int kosong = 0;
            while (!henti.IsCancellationRequested)
            {
                var frame = new Mat();
                if (!cap.Read(frame) || frame.Empty())
                {
                    frame.Dispose();
                    if (++kosong > 60) { gagal("Kamera terputus. Periksa kabel USB-nya."); return; }
                    Thread.Sleep(30);
                    continue;
                }
                kosong = 0;
                if (putaran % 4 != 0) Cv2.Rotate(frame, frame, (RotateFlags)(putaran % 4 - 1));
                lock (kunci)
                {
                    if (henti.IsCancellationRequested) { frame.Dispose(); return; }
                    terakhir?.Dispose();
                    terakhir = frame;
                }

                var kini = DateTime.UtcNow;
                if (kini < tampilBerikut) continue;
                tampilBerikut = kini + JedaPratinjau;
                var asli = frame.Size();
                double skala = Math.Min(1, (double)LebarPratinjau / Math.Max(asli.Width, asli.Height));
                lock (kunci) // Dispose bisa membuang frame ini dari thread lain
                {
                    if (henti.IsCancellationRequested) return;
                    Cv2.Resize(frame, kecil, new Size(), skala, skala, InterpolationFlags.Linear);
                }
                tampilkan(kecil, asli);
            }
        }
        catch (Exception e) when (e is OpenCVException or OpenCvSharpException) { gagal("Kamera berhenti bekerja: " + e.Message); }
    }

    /// <summary>Salinan gambar terakhir, paling besar 2000 px, atau null jika belum ada.</summary>
    public Mat? Jepret()
    {
        lock (kunci) return terakhir is null ? null : Foto.Kecilkan(terakhir);
    }

    /// <summary>Menunggu kamera benar-benar lepas, supaya bisa langsung dibuka lagi.</summary>
    public async Task Hentikan()
    {
        henti.Cancel();
        await tugas;
        Dispose();
    }

    public void Dispose()
    {
        henti.Cancel();
        lock (kunci) { terakhir?.Dispose(); terakhir = null; }
    }
}
