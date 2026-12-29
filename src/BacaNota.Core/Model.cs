namespace BacaNota.Core;

public enum StatusNota { Baru, PerluReview, Selesai }

public sealed class Nota
{
    public long Id { get; set; }
    public DateOnly? Tanggal { get; set; }
    public string NamaToko { get; set; } = "";
    /// <summary>Total yang tertulis di nota, dalam rupiah.</summary>
    public long? Total { get; set; }
    /// <summary>Pajak, diskon, atau pembulatan di luar item. Diskon bernilai negatif.</summary>
    public long Penyesuaian { get; set; }
    /// <summary>Pajak yang tertulis di nota. Sudah ikut dihitung di Penyesuaian, kecuali PajakTermasuk.</summary>
    public long Pajak { get; set; }
    /// <summary>Pajaknya sudah termasuk harga barang.</summary>
    public bool PajakTermasuk { get; set; }
    public long? Bayar { get; set; }
    public long? Kembali { get; set; }
    public StatusNota Status { get; set; }
    /// <summary>Nama file di folder foto, atau null bila nota dicatat tanpa foto.</summary>
    public string? PathFoto { get; set; }
    public DateTime WaktuDibuat { get; set; }
    public List<ItemNota> Item { get; set; } = [];

    public long JumlahHitungan => Item.Sum(i => i.Subtotal) + Penyesuaian;
}

public sealed class ItemNota
{
    public string Nama { get; set; } = "";
    public decimal Jumlah { get; set; } = 1;
    public long HargaSatuan { get; set; }
    public long Subtotal { get; set; }
    public long? KategoriId { get; set; }
}

public sealed record Kategori(long Id, string Nama, bool Aktif = true)
{
    /// <summary>Dibaca oleh pembaca layar di kotak pilihan.</summary>
    public override string ToString() => Nama;
}
public sealed record AturanToko(long Id, string Pola, long KategoriId);
public sealed record Koreksi(string Field, string NilaiLama, string NilaiBaru);
