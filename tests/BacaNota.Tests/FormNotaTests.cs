public class FormNotaTests
{
    static HasilEkstraksi Hasil() => new()
    {
        Tanggal = new(2026, 11, 3), NamaToko = "T0KO MAJU", Total = 50000, RaguToko = true, RaguTotal = true,
        Item = [new("Gula", 2, 17500, 35000, false), new("Teh", 1, 10000, 10000, true)],
    };
    static FormNota Form() => new(new Nota { Id = 7, PathFoto = "a.jpg" }, Hasil(), kategoriDefault: 3, toleransi: 100);

    [Fact]
    public void Hasil_ekstraksi_mengisi_form_dan_kategori_default()
    {
        var f = Form();
        Assert.Equal("T0KO MAJU", f.NamaToko);
        Assert.Equal([3L, 3L], f.Item.Select(i => i.KategoriId!.Value));
        Assert.Equal(45000, f.JumlahHitungan);
        Assert.Equal(5000, f.Selisih);
        Assert.False(f.TotalCocok);
        Assert.True(f.RaguToko);
        Assert.True(f.Item[1].Ragu);
    }

    [Fact]
    public void Mengubah_jumlah_atau_harga_menghitung_ulang_subtotal_dan_total()
    {
        var f = Form();
        var berubah = new List<string?>();
        f.PropertyChanged += (_, e) => berubah.Add(e.PropertyName);
        f.Item[1].HargaSatuan = 15000;
        Assert.Equal(15000, f.Item[1].Subtotal);
        Assert.True(f.TotalCocok);
        Assert.Contains(nameof(FormNota.JumlahHitungan), berubah);
        Assert.Contains(nameof(FormNota.TotalCocok), berubah);
    }

    [Fact]
    public void Mengubah_subtotal_menyesuaikan_harga_satuan()
    {
        var f = Form();
        f.Item[0].Subtotal = 40000;
        Assert.Equal(20000, f.Item[0].HargaSatuan);
        Assert.Equal(2, f.Item[0].Jumlah);
    }

    [Fact]
    public void Mengoreksi_field_menghapus_tanda_ragu()
    {
        var f = Form();
        f.NamaToko = "Toko Maju"; f.Total = 45000; f.Item[1].Nama = "Teh celup";
        Assert.False(f.RaguToko);
        Assert.False(f.RaguTotal);
        Assert.False(f.Item[1].Ragu);
    }

    [Fact]
    public void Koreksi_hanya_mencatat_field_yang_berubah()
    {
        var f = Form();
        f.NamaToko = "Toko Maju"; f.Item[1].Nama = "Teh celup";
        Assert.Equal([new("nama_toko", "T0KO MAJU", "Toko Maju"), new("item[2].nama", "Teh", "Teh celup")], f.HitungKoreksi());
    }

    [Fact]
    public void Mengganti_kategori_default_dicatat_sebagai_koreksi()
    {
        var f = Form();
        f.TerapkanKategori(5);
        Assert.Equal([new("item[1].kategori", "3", "5"), new("item[2].kategori", "3", "5")], f.HitungKoreksi());
    }

    [Fact]
    public void Item_ditambah_dan_dihapus_ikut_dihitung()
    {
        var f = Form();
        f.TambahItem();
        f.Item[2].Nama = "Garam"; f.Item[2].HargaSatuan = 5000;
        Assert.Equal(1, f.Item[2].Jumlah);
        Assert.Equal(3, f.Item[2].KategoriId);
        Assert.True(f.TotalCocok);
        f.HapusItem(f.Item[0]);
        Assert.Equal(15000, f.JumlahHitungan);
    }

    [Fact]
    public void Satu_item_dari_total()
    {
        var f = Form();
        f.CatatSebagaiSatuItem();
        var i = Assert.Single(f.Item);
        Assert.Equal((1m, 50000L, 50000L), (i.Jumlah, i.HargaSatuan, i.Subtotal));
        Assert.True(f.TotalCocok);
    }

    [Fact]
    public void Jadi_nota_untuk_disimpan()
    {
        var n = Form().KeNota();
        Assert.Equal((7L, "a.jpg", new DateOnly(2026, 11, 3), 50000L), (n.Id, n.PathFoto, n.Tanggal!.Value, n.Total!.Value));
        Assert.Equal(35000, n.Item[0].Subtotal);
    }

    [Fact]
    public void Nota_tersimpan_dibuka_lagi_tanpa_tanda_ragu()
    {
        var n = new Nota { Id = 1, Tanggal = new(2026, 1, 2), NamaToko = "Pasar", Total = 3333, Item = [new() { Nama = "Tahu", Jumlah = 3, HargaSatuan = 1111, Subtotal = 3333 }] };
        var f = new FormNota(n, null, null, 100);
        Assert.False(f.RaguTotal || f.RaguTanggal || f.RaguToko || f.Item[0].Ragu);
        Assert.Empty(f.HitungKoreksi());
    }

    static FormNota TanpaTotal() => new(new Nota(), new HasilEkstraksi
    {
        Item = [new("Gula pasir", 1, 17500, 17500, true), new("Kopi bubuk", 2, 12000, 24000, false)],
        Total = 41500, RaguTotal = true, TotalDihitung = true,
    }, null, 0);

    [Fact]
    public void Total_yang_dihitung_mengikuti_perbaikan_barang()
    {
        var f = TanpaTotal();
        f.Item[0].Subtotal = 18500;
        Assert.Equal((42500L, true, true), (f.Total!.Value, f.TotalCocok, f.TotalDihitung));
        f.HapusItem(f.Item[1]);
        Assert.Equal(18500, f.Total);
    }

    [Fact]
    public void Total_yang_diisi_pengguna_tidak_berubah_lagi()
    {
        var f = TanpaTotal();
        f.Total = 50000;
        f.Item[0].Subtotal = 18500;
        Assert.Equal((50000L, false, false), (f.Total!.Value, f.TotalCocok, f.TotalDihitung));
    }

    [Fact]
    public void Nota_tanpa_total_bisa_dicatat_sebagai_satu_barang()
    {
        var f = TanpaTotal();
        f.CatatSebagaiSatuItem();
        Assert.Equal((41500L, 41500L, true), (f.Item.Single().Subtotal, f.Total!.Value, f.TotalCocok));
    }
}
