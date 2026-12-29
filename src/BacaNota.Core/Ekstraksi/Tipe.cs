namespace BacaNota.Core;

/// <summary>Satu potongan teks dari OCR. Y adalah titik tengah vertikal; Kemiringan adalah dy/dx sisi atasnya.</summary>
public sealed record KotakTeks(string Teks, double X0, double X1, double Y, double Tinggi, double Kemiringan, double Yakin);

public sealed record Baris(IReadOnlyList<KotakTeks> Kotak)
{
    public string Teks { get; } = string.Join(' ', Kotak.SelectMany(k => k.Teks.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
    /// <summary>Teks yang kata-katanya sudah dibetulkan memakai kosakata nota.</summary>
    public string TeksBaku { get; } = string.Join(' ', Kotak.SelectMany(k => Kosakata.Betulkan(k.Teks, k.Yakin).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
    /// <summary>Keyakinan potongan yang paling meragukan. Tanda baca yang berdiri sendiri tidak dihitung, karena tidak mengubah isi baris.</summary>
    public double Yakin { get; } = Kotak.Where(k => k.Teks.Any(char.IsLetterOrDigit)).Select(k => k.Yakin).DefaultIfEmpty(Kotak.Count == 0 ? 0 : Kotak.Min(k => k.Yakin)).Min();
    public double Tinggi { get; } = Kotak.Count == 0 ? 0 : Kotak.Max(k => k.Tinggi);

    public static Baris Dari(string teks, double yakin = 0.99, double tinggi = 20) =>
        new([new KotakTeks(teks, 0, 100, 0, tinggi, 0, yakin)]);
}

public sealed record ItemHasil(string Nama, decimal Jumlah, long HargaSatuan, long Subtotal, bool Ragu);

public sealed class HasilEkstraksi
{
    public DateOnly? Tanggal { get; set; }
    public string? NamaToko { get; set; }
    public List<ItemHasil> Item { get; set; } = [];
    /// <summary>Semua yang ditambahkan ke jumlah barang: pajak, biaya, diskon, pembulatan.</summary>
    public long Penyesuaian { get; set; }
    /// <summary>PPN, PB1, atau pajak lain yang tertulis di nota.</summary>
    public long Pajak { get; set; }
    /// <summary>Pajaknya sudah termasuk harga barang, jadi tidak ikut di Penyesuaian.</summary>
    public bool PajakTermasuk { get; set; }
    /// <summary>Uang yang dibayarkan, atau null bila tidak tertulis.</summary>
    public long? Bayar { get; set; }
    public long? Kembali { get; set; }
    public long? Total { get; set; }
    public bool RaguTanggal { get; set; }
    public bool RaguToko { get; set; }
    public bool RaguTotal { get; set; }
    public bool RaguPajak { get; set; }
    public bool RaguBayar { get; set; }
    /// <summary>Nota tidak memuat baris total, jadi totalnya dijumlahkan dari barang.</summary>
    public bool TotalDihitung { get; set; }
}
