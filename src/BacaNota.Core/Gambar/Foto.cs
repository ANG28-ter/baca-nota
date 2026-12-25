using OpenCvSharp;

namespace BacaNota.Core;

public static class Foto
{
    /// <summary>Foto dari HP bisa 12 MP; dikecilkan supaya proses tetap cepat dan berkas kecil.</summary>
    const int SisiMaks = 2000;

    /// <summary>Memuat foto dari berkas. Orientasi EXIF ikut diterapkan.</summary>
    /// <exception cref="InvalidDataException">Berkas bukan gambar yang bisa dibaca.</exception>
    public static Mat Muat(string path)
    {
        // Dibaca lewat memori karena OpenCV tidak bisa membuka path yang berisi huruf non-ASCII.
        var foto = Cv2.ImDecode(File.ReadAllBytes(path), ImreadModes.Color);
        if (foto.Empty()) throw new InvalidDataException("Berkas ini bukan foto yang bisa dibaca. Gunakan JPG atau PNG.");
        using (foto) return Kecilkan(foto);
    }

    /// <summary>
    /// Salinan foto dengan sisi terpanjang paling besar 2000 px. Kamera yang mengabaikan ukuran yang diminta bisa mengirim gambar
    /// jauh lebih besar, dan hurufnya rusak kalau pengecilannya diserahkan ke mesin OCR.
    /// </summary>
    public static Mat Kecilkan(Mat foto)
    {
        double skala = (double)SisiMaks / Math.Max(foto.Width, foto.Height);
        if (skala >= 1) return foto.Clone();
        var kecil = new Mat();
        Cv2.Resize(foto, kecil, new Size(), skala, skala, InterpolationFlags.Area);
        return kecil;
    }

    public static byte[] KeJpeg(Mat foto, int kualitas)
    {
        Cv2.ImEncode(".jpg", foto, out var isi, new ImageEncodingParam(ImwriteFlags.JpegQuality, kualitas));
        return isi;
    }
}
