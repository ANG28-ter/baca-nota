using System.Diagnostics;
using Android.Content;
using BacaNota.Core;
using OpenCvSharp;

namespace BacaNota.Ponsel;

public sealed record Bacaan(HasilEkstraksi Hasil, IReadOnlyList<Baris> Baris, long Milidetik);

/// <summary>Bagian yang dipakai semua layar. Pembaca nota dan penyimpanannya adalah kode yang sama dengan versi PC.</summary>
public static class Layanan
{
    static readonly MesinOcr mesin = new(TimeSpan.FromMinutes(3));
    static readonly PembacaNota pembaca = new(mesin.Baca, PembacaTulisan.Baca);
    static readonly Lock kunci = new();
    static bool modelSiap;

    public static FolderData Folder { get; private set; } = null!;
    public static GudangData Gudang { get; private set; } = null!;
    public static PenyimpanFoto Foto { get; private set; } = null!;
    public static Pengaturan Pengaturan { get; private set; } = null!;
    public static DateOnly HariIni => DateOnly.FromDateTime(DateTime.Today);

    public static void Buka(Context k)
    {
        if (Folder is not null) return;
        var folder = new FolderData(Path.Combine(k.FilesDir!.AbsolutePath, "data"));
        Gudang = new GudangData(folder);
        Foto = new PenyimpanFoto(folder, () => new Android.OS.StatFs(folder.Akar).AvailableBytes);
        Pengaturan = Pengaturan.Muat(folder);
        Folder = folder;
    }

    /// <summary>Menyalin model dari paket aplikasi ke folder yang dicari kode PC.</summary>
    public static void SiapkanModel(Context k)
    {
        lock (kunci)
        {
            if (modelSiap) return;
            foreach (var d in new[] { "v5", "tulisan" })
            {
                var ke = Path.Combine(AppContext.BaseDirectory, "models", d);
                Directory.CreateDirectory(ke);
                foreach (var nama in k.Assets!.List($"models/{d}")!)
                {
                    var tujuan = Path.Combine(ke, nama);
                    using var isi = new MemoryStream();
                    using (var dari = k.Assets.Open($"models/{d}/{nama}")) dari.CopyTo(isi);
                    if (!File.Exists(tujuan) || new FileInfo(tujuan).Length != isi.Length) File.WriteAllBytes(tujuan, isi.ToArray());
                }
            }
            modelSiap = true;
        }
    }

    /// <summary>Memuat mesin OCR lebih dulu, supaya foto pertama tidak menunggu.</summary>
    public static void Panaskan()
    {
        if (mesin.Termuat) return;
        using var kosong = new Mat(200, 200, MatType.CV_8UC3, Scalar.White);
        mesin.Baca(kosong);
    }

    public static Bacaan BacaFoto(Mat foto)
    {
        var jam = Stopwatch.StartNew();
        var h = pembaca.Baca(foto, Gudang.TokoDikenal(), Gudang.KoreksiNamaToko, HariIni);
        return new(h.Ekstraksi, h.Baris, jam.ElapsedMilliseconds);
    }

    /// <summary>Nota yang masih perlu tindakan pengguna: belum diperiksa, atau totalnya belum cocok.</summary>
    public static List<Nota> PerluDiperiksa() => [.. Gudang.Daftar(status: StatusNota.Baru), .. Gudang.Daftar(status: StatusNota.PerluReview)];

    public static void Hapus(Nota nota)
    {
        if (nota.Id != 0 && Gudang.Hapus(nota.Id) is { } foto) File.Delete(Foto.PathLengkap(foto));
    }
}
