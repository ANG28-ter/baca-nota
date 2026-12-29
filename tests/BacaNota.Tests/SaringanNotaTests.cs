using BacaNota.Core;

namespace BacaNota.Tests;

public class SaringanNotaTests
{
    static readonly List<Nota> Semua =
    [
        new() { Id = 1, Tanggal = new(2026, 12, 1), NamaToko = "Toko Sari", Total = 50000, Status = StatusNota.Selesai, Item = [new() { Nama = "Beras", KategoriId = 1 }] },
        new() { Id = 2, Tanggal = new(2026, 12, 15), NamaToko = "toko sari", Total = 90000, Pajak = 9000, Bayar = 100000, Status = StatusNota.Selesai, Item = [new() { Nama = "Gelas", KategoriId = 2 }, new() { Nama = "Gula", KategoriId = 1 }] },
        new() { Id = 3, Tanggal = new(2026, 11, 20), NamaToko = "Agen Gas", Total = 20000, Status = StatusNota.PerluReview, Item = [new() { Nama = "Gas" }] },
        new() { Id = 4, Status = StatusNota.Baru },
    ];
    static long[] Id(SaringanNota s) => [.. s.Terapkan(Semua).Select(n => n.Id)];

    [Fact] public void Tanpa_saringan_semua_tampil_terbaru_dulu() => Assert.Equal([4, 2, 1, 3], Id(new()));
    [Fact] public void Rentang_tanggal_termasuk_kedua_ujungnya() => Assert.Equal([2, 1], Id(new() { Dari = new(2026, 12, 1), Sampai = new(2026, 12, 15) }));
    [Fact] public void Kategori_cukup_di_salah_satu_barang() => Assert.Equal([2, 1], Id(new() { KategoriId = 1 }));
    [Fact] public void Barang_tanpa_kategori_bisa_dicari() => Assert.Equal([3], Id(new() { TanpaKategori = true }));
    [Fact] public void Toko_tidak_membedakan_huruf_besar() => Assert.Equal([2, 1], Id(new() { Toko = "TOKO SARI" }));
    [Fact] public void Rentang_total() => Assert.Equal([1], Id(new() { TotalMin = 30000, TotalMaks = 50000 }));
    [Fact] public void Status_belum_selesai() => Assert.Equal([4, 3], Id(new() { Selesai = false }));
    [Fact] public void Status_selesai() => Assert.Equal([2, 1], Id(new() { Selesai = true }));
    [Fact] public void Ada_pajak() => Assert.Equal([2], Id(new() { AdaPajak = true }));
    [Fact] public void Tanpa_pajak() => Assert.Equal([4, 1, 3], Id(new() { AdaPajak = false }));
    [Fact] public void Kata_dicari_di_toko_dan_barang() => Assert.Equal([2], Id(new() { Cari = " GELAS " }));
    [Fact] public void Urut_termahal_dan_termurah()
    {
        Assert.Equal([2, 1, 3, 4], Id(new() { Urutan = UrutanNota.Termahal }));
        Assert.Equal([3, 1, 2, 4], Id(new() { Urutan = UrutanNota.Termurah }));
    }
    [Fact] public void Urut_terlama() => Assert.Equal([3, 1, 2, 4], Id(new() { Urutan = UrutanNota.Terlama }));
    [Fact] public void Periode_siap_pakai_dihitung_dari_hari_ini() => Assert.Equal(
        [
            ("Minggu ini", new(2026, 12, 28), new(2027, 1, 3)), ("Minggu lalu", new(2026, 12, 21), new(2026, 12, 27)),
            ("Bulan ini", new(2026, 12, 1), new(2026, 12, 31)), ("Bulan lalu", new(2026, 11, 1), new(2026, 11, 30)), ("Tahun ini", new(2026, 1, 1), new(2026, 12, 31)),
        ], SaringanNota.Periode(new(2026, 12, 29)));
    [Fact] public void Saringan_digabung() => Assert.Equal([2], Id(new() { KategoriId = 1, AdaPajak = true, Dari = new(2026, 12, 1) }));
    [Fact] public void Banyak_saringan_aktif_dihitung() => Assert.Equal(3, new SaringanNota { Dari = new(2026, 12, 1), Sampai = new(2026, 12, 2), KategoriId = 1, TotalMin = 5, Cari = "x" }.Aktif);
}
