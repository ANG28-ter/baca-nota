using OpenCvSharp;

namespace BacaNota.Core;

public sealed record HasilBaca(HasilEkstraksi Ekstraksi, IReadOnlyList<Baris> Baris);

/// <summary>
/// Alur baca: cari tepi, luruskan, OCR, susun baris, lalu uraikan. Kalau tepi tidak ditemukan, area yang bertulisan
/// dibaca sekali lagi lebih dekat, karena foto utuh harus diperkecil dan huruf notanya ikut mengecil.
/// Nota bertabel yang hasilnya masih ragu dibaca lagi dengan cara khusus tulisan tangan.
/// </summary>
/// <param name="tulisan">Pembaca khusus tulisan tangan; null berarti tidak dipakai.</param>
public sealed class PembacaNota(Func<Mat, List<KotakTeks>> ocr, Func<Mat, DateOnly, HasilTulisan?>? tulisan = null)
{
    const double PerbesaranMaks = 4;

    /// <param name="koreksiToko">Mengembalikan nama toko hasil koreksi pengguna untuk hasil baca yang sama, atau null.</param>
    public HasilBaca Baca(Mat foto, IReadOnlyCollection<string> tokoDikenal, Func<string, string?> koreksiToko, DateOnly hariIni)
    {
        var sudut = DeteksiNota.Cari(foto);
        using var lurus = sudut is null ? foto.Clone() : DeteksiNota.Luruskan(foto, sudut);
        var (kotak, skala) = BacaTeks(lurus);
        if (sudut is null && AreaTulisan(kotak, skala, foto.Size()) is { } area)
        {
            using var dekat = foto.SubMat(area);
            var (ulang, _) = BacaTeks(dekat);
            if (Nilai(ulang) > Nilai(kotak)) kotak = ulang;
        }
        var baris = PenyusunBaris.Susun(kotak);
        var hasil = PenguraiNota.Urai(baris, tokoDikenal, hariIni);
        if (tulisan is not null && (hasil.Total is null || hasil.RaguTotal || hasil.Item.Count == 0) && PembacaTulisan.AdaTabel(kotak) && tulisan(foto, hariIni) is { } t)
            Terapkan(hasil, t);
        if (hasil.NamaToko is { } nama && koreksiToko(nama) is { } benar)
        {
            hasil.NamaToko = benar;
            hasil.RaguToko = false;
        }
        return new(hasil, baris);
    }

    /// <summary>
    /// Bacaan tulisan tangan menggantikan barang dan total hanya kalau punya bukti lebih: hitungannya cocok dengan total yang tertulis,
    /// atau ada barang yang belum terbaca. Hasilnya selalu ditandai ragu, karena hitungan yang cocok pun bisa salah.
    /// </summary>
    static void Terapkan(HasilEkstraksi h, HasilTulisan t)
    {
        if (t.Tanggal is not null && (h.Tanggal is null || h.RaguTanggal)) (h.Tanggal, h.RaguTanggal) = (t.Tanggal, !t.TanggalYakin);
        if (t.NamaToko is not null && (h.NamaToko is null || h.RaguToko)) (h.NamaToko, h.RaguToko) = (t.NamaToko, true);
        if (t.Item.Count == 0 || !(t.Cocok || h.Item.Count == 0 || h.TotalDihitung && t.Item.Count > h.Item.Count)) return;
        (h.Item, h.Penyesuaian, h.Total) = (t.Item, t.Potongan, t.Total);
        (h.RaguTotal, h.TotalDihitung) = (true, !t.TotalTertulis);
        // Pajak tadi dihitung terhadap barang dan total yang baru saja diganti.
        (h.Pajak, h.PajakTermasuk, h.RaguPajak) = (0, false, false);
        h.RaguBayar |= h.Bayar - (h.Kembali ?? 0) != h.Total && h.Bayar is not null;
    }

    /// <summary>OCR tidak memperbesar gambar sendiri, padahal huruf kecil jauh lebih terbaca setelah diperbesar.</summary>
    (List<KotakTeks> Kotak, double Skala) BacaTeks(Mat gambar)
    {
        double skala = Math.Min((double)MesinOcr.SisiMaks / Math.Max(gambar.Width, gambar.Height), PerbesaranMaks);
        if (skala <= 1) return (ocr(gambar), 1);
        using var besar = new Mat();
        Cv2.Resize(gambar, besar, new Size(), skala, skala, InterpolationFlags.Cubic);
        return (ocr(besar), skala);
    }

    /// <summary>Kotak di foto asli yang memuat semua tulisan, atau null kalau membacanya ulang tidak membuat huruf lebih besar.</summary>
    static Rect? AreaTulisan(List<KotakTeks> kotak, double skala, Size foto)
    {
        var yakin = kotak.Where(k => k.Yakin >= 0.5 && k.Teks.Length >= 2).ToList();
        if (yakin.Count < 3) return null;
        double x0 = yakin.Min(k => k.X0) / skala, x1 = yakin.Max(k => k.X1) / skala;
        double y0 = yakin.Min(k => k.Y - k.Tinggi / 2) / skala, y1 = yakin.Max(k => k.Y + k.Tinggi / 2) / skala;
        double tepi = 0.1 * Math.Max(x1 - x0, y1 - y0); // tulisan pudar di pinggir mungkin terlewat pada bacaan pertama
        var area = Rect.FromLTRB((int)Math.Max(0, x0 - tepi), (int)Math.Max(0, y0 - tepi), (int)Math.Min(foto.Width, x1 + tepi), (int)Math.Min(foto.Height, y1 + tepi));
        return area.Width > 0 && area.Height > 0 && Math.Max(foto.Width, foto.Height) >= 1.25 * Math.Max(area.Width, area.Height) ? area : null;
    }

    static double Nilai(List<KotakTeks> kotak) => kotak.Sum(k => k.Teks.Length * k.Yakin);
}
