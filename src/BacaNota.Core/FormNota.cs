using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace BacaNota.Core;

public abstract class Teramati : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Beritahu([CallerMemberName] string? nama = null) => PropertyChanged?.Invoke(this, new(nama));
    protected bool Ubah<T>(ref T tempat, T nilai, [CallerMemberName] string? nama = null)
    {
        if (EqualityComparer<T>.Default.Equals(tempat, nilai)) return false;
        tempat = nilai;
        Beritahu(nama);
        return true;
    }
}

/// <summary>Satu baris item di form review. Subtotal dan harga satuan saling menyesuaikan.</summary>
public sealed class BarisItem : Teramati
{
    string nama = "";
    decimal jumlah = 1;
    long hargaSatuan, subtotal;
    long? kategoriId;
    bool ragu;

    public string Nama { get => nama; set { if (Ubah(ref nama, value)) Ragu = false; } }
    public decimal Jumlah { get => jumlah; set { if (Ubah(ref jumlah, value)) HitungSubtotal(); } }
    public long HargaSatuan { get => hargaSatuan; set { if (Ubah(ref hargaSatuan, value)) HitungSubtotal(); } }
    public long Subtotal
    {
        get => subtotal;
        set
        {
            if (!Ubah(ref subtotal, value)) return;
            Ragu = false;
            if (jumlah > 0) Ubah(ref hargaSatuan, (long)Math.Round(value / jumlah), nameof(HargaSatuan));
        }
    }
    public long? KategoriId { get => kategoriId; set => Ubah(ref kategoriId, value); }
    public bool Ragu { get => ragu; set => Ubah(ref ragu, value); }

    void HitungSubtotal()
    {
        Ragu = false;
        Ubah(ref subtotal, (long)Math.Round(jumlah * hargaSatuan), nameof(Subtotal));
    }

    internal static BarisItem Dari(string nama, decimal jumlah, long harga, long subtotal, long? kategori, bool ragu) =>
        new() { nama = nama, jumlah = jumlah, hargaSatuan = harga, subtotal = subtotal, kategoriId = kategori, ragu = ragu };
}

/// <summary>Isi layar review: hasil ekstraksi (atau nota tersimpan) yang sedang dikoreksi pengguna.</summary>
public sealed class FormNota : Teramati
{
    readonly Nota asal, awal;
    readonly long? kategoriDefault;
    readonly long toleransi;
    DateTime? tanggal;
    string namaToko = "";
    long? total;
    long penyesuaian, pajak;
    long? bayar, kembali;
    bool raguTanggal, raguToko, raguTotal, raguPajak, raguBayar, totalDihitung, pajakTermasuk;

    public FormNota(Nota nota, HasilEkstraksi? hasil, long? kategoriDefault, long toleransi)
    {
        asal = nota;
        this.kategoriDefault = kategoriDefault;
        this.toleransi = toleransi;
        if (hasil is null)
        {
            tanggal = nota.Tanggal?.ToDateTime(TimeOnly.MinValue);
            namaToko = nota.NamaToko;
            total = nota.Total;
            penyesuaian = nota.Penyesuaian;
            (pajak, pajakTermasuk, bayar, kembali) = (nota.Pajak, nota.PajakTermasuk, nota.Bayar, nota.Kembali);
            foreach (var i in nota.Item) Item.Add(BarisItem.Dari(i.Nama, i.Jumlah, i.HargaSatuan, i.Subtotal, i.KategoriId, false));
        }
        else
        {
            tanggal = hasil.Tanggal?.ToDateTime(TimeOnly.MinValue);
            namaToko = hasil.NamaToko ?? "";
            total = hasil.Total;
            penyesuaian = hasil.Penyesuaian;
            (pajak, pajakTermasuk, bayar, kembali) = (hasil.Pajak, hasil.PajakTermasuk, hasil.Bayar, hasil.Kembali);
            (raguPajak, raguBayar) = (hasil.RaguPajak, hasil.RaguBayar);
            (raguTanggal, raguToko, raguTotal, totalDihitung) = (hasil.RaguTanggal, hasil.RaguToko, hasil.RaguTotal, hasil.TotalDihitung);
            foreach (var i in hasil.Item) Item.Add(BarisItem.Dari(i.Nama, i.Jumlah, i.HargaSatuan, i.Subtotal, kategoriDefault, i.Ragu));
        }
        foreach (var i in Item) i.PropertyChanged += ItemBerubah;
        Item.CollectionChanged += DaftarBerubah;
        awal = KeNota();
    }

    public ObservableCollection<BarisItem> Item { get; } = [];

    public DateTime? Tanggal { get => tanggal; set { if (Ubah(ref tanggal, value)) RaguTanggal = false; } }
    public string NamaToko { get => namaToko; set { if (Ubah(ref namaToko, value)) RaguToko = false; } }
    public long? Total { get => total; set { if (Ubah(ref total, value)) { RaguTotal = TotalDihitung = false; BeritahuHitungan(); } } }
    /// <summary>Nota tidak memuat total. Totalnya mengikuti barang sampai pengguna mengisinya sendiri.</summary>
    public bool TotalDihitung { get => totalDihitung; private set => Ubah(ref totalDihitung, value); }
    public long Penyesuaian { get => penyesuaian; set { if (Ubah(ref penyesuaian, value)) { Beritahu(nameof(PenyesuaianLain)); BeritahuHitungan(); } } }
    long PajakDitambahkan => pajakTermasuk ? 0 : pajak;
    /// <summary>Diskon, biaya, dan pembulatan: penyesuaian selain pajak.</summary>
    public long PenyesuaianLain { get => penyesuaian - PajakDitambahkan; set => Penyesuaian = value + PajakDitambahkan; }
    public long Pajak
    {
        get => pajak;
        set
        {
            long lain = PenyesuaianLain;
            if (!Ubah(ref pajak, value)) return;
            RaguPajak = false;
            PenyesuaianLain = lain;
        }
    }
    public bool PajakTermasuk
    {
        get => pajakTermasuk;
        set
        {
            long lain = PenyesuaianLain;
            if (!Ubah(ref pajakTermasuk, value)) return;
            RaguPajak = false;
            PenyesuaianLain = lain;
        }
    }
    public long? Bayar { get => bayar; set { if (Ubah(ref bayar, value)) { RaguBayar = false; BeritahuHitungan(); } } }
    public long? Kembali { get => kembali; set { if (Ubah(ref kembali, value)) { RaguBayar = false; BeritahuHitungan(); } } }
    /// <summary>Uang bayar dikurangi kembalian sama dengan total, dengan selisih pembulatan di bawah Rp100. Tanpa kembalian yang tertulis, uangnya harus pas.</summary>
    public bool BayarCocok => bayar is null || total is not null && Math.Abs(bayar.Value - (kembali ?? 0) - total.Value) < 100;
    public bool RaguTanggal { get => raguTanggal; set => Ubah(ref raguTanggal, value); }
    public bool RaguToko { get => raguToko; set => Ubah(ref raguToko, value); }
    public bool RaguTotal { get => raguTotal; set => Ubah(ref raguTotal, value); }
    public bool RaguPajak { get => raguPajak; set => Ubah(ref raguPajak, value); }
    public bool RaguBayar { get => raguBayar; set => Ubah(ref raguBayar, value); }

    public long JumlahHitungan => Item.Sum(i => i.Subtotal) + penyesuaian;
    public long Selisih => (total ?? 0) - JumlahHitungan;
    public bool TotalCocok => total is not null && Math.Abs(Selisih) <= toleransi;

    public void TambahItem() => Item.Add(BarisItem.Dari("", 1, 0, 0, Item.LastOrDefault()?.KategoriId ?? kategoriDefault, false));
    public void HapusItem(BarisItem item) => Item.Remove(item);

    /// <summary>Untuk nota yang itemnya tidak perlu dirinci, misalnya nota tulisan tangan.</summary>
    public void CatatSebagaiSatuItem()
    {
        var kategori = Item.FirstOrDefault()?.KategoriId ?? kategoriDefault;
        long nilai = (total ?? 0) - penyesuaian;
        while (Item.Count > 0) Item.RemoveAt(Item.Count - 1);
        Item.Add(BarisItem.Dari("Belanja", 1, nilai, nilai, kategori, false));
    }

    public void TerapkanKategori(long? kategoriId)
    {
        foreach (var i in Item) i.KategoriId = kategoriId;
    }

    public Nota KeNota() => new()
    {
        Id = asal.Id,
        PathFoto = asal.PathFoto,
        WaktuDibuat = asal.WaktuDibuat,
        Status = asal.Status,
        Tanggal = tanggal is { } t ? DateOnly.FromDateTime(t) : null,
        NamaToko = namaToko.Trim(),
        Total = total,
        Penyesuaian = penyesuaian,
        Pajak = pajak,
        PajakTermasuk = pajakTermasuk,
        Bayar = bayar,
        Kembali = kembali,
        Item = Item.Select(i => new ItemNota { Nama = i.Nama.Trim(), Jumlah = i.Jumlah, HargaSatuan = i.HargaSatuan, Subtotal = i.Subtotal, KategoriId = i.KategoriId }).ToList(),
    };

    /// <summary>Perbedaan antara isi awal form (hasil baca) dan isi sekarang.</summary>
    public List<Koreksi> HitungKoreksi()
    {
        var baru = KeNota();
        var koreksi = new List<Koreksi>();
        void Banding(string field, string lama, string nilaiBaru) { if (lama != nilaiBaru) koreksi.Add(new(field, lama, nilaiBaru)); }
        static string T(IFormattable? n) => n?.ToString(null, CultureInfo.InvariantCulture) ?? "";

        Banding("tanggal", awal.Tanggal?.ToString("yyyy-MM-dd") ?? "", baru.Tanggal?.ToString("yyyy-MM-dd") ?? "");
        Banding("nama_toko", awal.NamaToko, baru.NamaToko);
        Banding("total", T(awal.Total), T(baru.Total));
        Banding("penyesuaian", T(awal.Penyesuaian), T(baru.Penyesuaian));
        Banding("pajak", T(awal.Pajak), T(baru.Pajak));
        Banding("pajak_termasuk", awal.PajakTermasuk ? "ya" : "tidak", baru.PajakTermasuk ? "ya" : "tidak");
        Banding("bayar", T(awal.Bayar), T(baru.Bayar));
        Banding("kembali", T(awal.Kembali), T(baru.Kembali));
        for (int i = 0; i < Math.Max(awal.Item.Count, baru.Item.Count); i++)
        {
            var a = awal.Item.ElementAtOrDefault(i);
            var b = baru.Item.ElementAtOrDefault(i);
            var f = $"item[{i + 1}]";
            Banding($"{f}.nama", a?.Nama ?? "", b?.Nama ?? "");
            Banding($"{f}.jumlah", T(a?.Jumlah), T(b?.Jumlah));
            Banding($"{f}.harga_satuan", T(a?.HargaSatuan), T(b?.HargaSatuan));
            Banding($"{f}.subtotal", T(a?.Subtotal), T(b?.Subtotal));
            Banding($"{f}.kategori", T(a?.KategoriId), T(b?.KategoriId));
        }
        return koreksi;
    }

    void DaftarBerubah(object? s, NotifyCollectionChangedEventArgs e)
    {
        foreach (BarisItem i in e.OldItems ?? Array.Empty<BarisItem>()) i.PropertyChanged -= ItemBerubah;
        foreach (BarisItem i in e.NewItems ?? Array.Empty<BarisItem>()) i.PropertyChanged += ItemBerubah;
        BeritahuHitungan();
    }

    void ItemBerubah(object? s, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BarisItem.Subtotal)) BeritahuHitungan();
    }

    void BeritahuHitungan()
    {
        if (totalDihitung) Ubah(ref total, JumlahHitungan, nameof(Total));
        Beritahu(nameof(JumlahHitungan));
        Beritahu(nameof(Selisih));
        Beritahu(nameof(TotalCocok));
        Beritahu(nameof(BayarCocok));
    }
}
