namespace BacaNota.Core;

public enum UrutanNota { Terbaru, Terlama, Termahal, Termurah }

/// <summary>Syarat untuk daftar nota. Yang dibiarkan kosong tidak ikut menyaring, dan semua yang diisi harus terpenuhi.</summary>
public sealed record SaringanNota
{
    public DateOnly? Dari { get; init; }
    public DateOnly? Sampai { get; init; }
    public long? KategoriId { get; init; }
    public bool TanpaKategori { get; init; }
    public string? Toko { get; init; }
    public long? TotalMin { get; init; }
    public long? TotalMaks { get; init; }
    public bool? Selesai { get; init; }
    public bool? AdaPajak { get; init; }
    public string? Cari { get; init; }
    public UrutanNota Urutan { get; init; }

    /// <summary>Banyaknya saringan yang dipakai, tanpa kata pencarian dan urutan. Satu rentang dihitung sekali.</summary>
    public int Aktif => new[]
    {
        Dari is not null || Sampai is not null, KategoriId is not null || TanpaKategori, Toko is not null,
        TotalMin is not null || TotalMaks is not null, Selesai is not null, AdaPajak is not null,
    }.Count(a => a);

    /// <summary>Rentang tanggal siap pakai. Minggu dimulai hari Senin, sama dengan Beranda dan laporan.</summary>
    public static (string Nama, DateOnly Dari, DateOnly Sampai)[] Periode(DateOnly hariIni)
    {
        var senin = GudangData.Senin(hariIni);
        var bulan = new DateOnly(hariIni.Year, hariIni.Month, 1);
        return
        [
            ("Minggu ini", senin, senin.AddDays(6)), ("Minggu lalu", senin.AddDays(-7), senin.AddDays(-1)),
            ("Bulan ini", bulan, bulan.AddMonths(1).AddDays(-1)), ("Bulan lalu", bulan.AddMonths(-1), bulan.AddDays(-1)),
            ("Tahun ini", new(hariIni.Year, 1, 1), new(hariIni.Year, 12, 31)),
        ];
    }

    public List<Nota> Terapkan(IEnumerable<Nota> semua)
    {
        var nota = semua.Where(Cocok);
        // Nota tanpa tanggal belum diperiksa: paling atas di urutan biasa, paling bawah di urutan lain.
        return [.. Urutan switch
        {
            UrutanNota.Terlama => nota.OrderBy(n => n.Tanggal ?? DateOnly.MaxValue).ThenBy(n => n.Id),
            UrutanNota.Termahal => nota.OrderByDescending(n => n.Total ?? long.MinValue).ThenByDescending(n => n.Id),
            UrutanNota.Termurah => nota.OrderBy(n => n.Total ?? long.MaxValue).ThenByDescending(n => n.Id),
            _ => nota.OrderByDescending(n => n.Tanggal ?? DateOnly.MaxValue).ThenByDescending(n => n.Id),
        }];
    }

    bool Cocok(Nota n)
    {
        var kata = Cari?.Trim();
        return (Dari is null || n.Tanggal >= Dari) && (Sampai is null || n.Tanggal <= Sampai)
            && (KategoriId is null || n.Item.Any(i => i.KategoriId == KategoriId))
            && (!TanpaKategori || n.Item.Any(i => i.KategoriId is null))
            && (Toko is null || n.NamaToko.Equals(Toko, StringComparison.OrdinalIgnoreCase))
            && (TotalMin is null || n.Total >= TotalMin) && (TotalMaks is null || n.Total <= TotalMaks)
            && (Selesai is null || n.Status == StatusNota.Selesai == Selesai)
            && (AdaPajak is null || n.Pajak != 0 == AdaPajak)
            && (string.IsNullOrEmpty(kata) || Memuat(n.NamaToko) || n.Item.Any(i => Memuat(i.Nama)));
        bool Memuat(string teks) => teks.Contains(kata!, StringComparison.OrdinalIgnoreCase);
    }
}
