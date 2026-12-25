public class GudangDataTests : FolderSementara
{
    static readonly DateOnly Rabu = new(2026, 12, 23);

    [Fact]
    public void Nota_tersimpan_utuh_dan_bisa_dibaca_lagi_setelah_dibuka_ulang()
    {
        var g = new GudangData(Folder);
        var kat = g.DaftarKategori()[0].Id;
        var n = Nota("Pasar Induk", Rabu, 12500, kat);
        n.Item[0].Jumlah = 0.25m; n.Penyesuaian = -500; n.PathFoto = "abc.jpg";
        var id = g.Simpan(n, [new("total", "1", "2")]);

        var baca = new GudangData(Folder).Ambil(id)!;
        Assert.Equal(("Pasar Induk", Rabu, 12500L, -500L, StatusNota.Selesai, "abc.jpg"), (baca.NamaToko, baca.Tanggal!.Value, baca.Total!.Value, baca.Penyesuaian, baca.Status, baca.PathFoto));
        Assert.Equal((0.25m, 12500L, (long?)kat), (baca.Item[0].Jumlah, baca.Item[0].Subtotal, baca.Item[0].KategoriId));
        Assert.Equal([new("total", "1", "2")], g.DaftarKoreksi(id));
    }

    [Fact]
    public void Foto_baru_dicatat_sebagai_nota_baru_lalu_dilengkapi()
    {
        var g = new GudangData(Folder);
        var id = g.TambahNotaBaru("abc.jpg");
        Assert.Equal(StatusNota.Baru, g.Ambil(id)!.Status);
        var n = Nota("Pasar", Rabu, 1000, null); n.Id = id; n.PathFoto = "abc.jpg";
        Assert.Equal(id, g.Simpan(n, []));
        g.Simpan(n, []);
        Assert.Single(g.Ambil(id)!.Item);
        Assert.Single(g.Daftar());
    }

    [Fact]
    public void Daftar_disaring_menurut_tanggal_status_dan_kata()
    {
        var g = new GudangData(Folder);
        g.Simpan(Nota("Toko A", Rabu, 1000, null), []);
        g.Simpan(Nota("Toko B", Rabu.AddDays(-10), 2000, null, StatusNota.PerluReview), []);
        g.TambahNotaBaru("x.jpg");
        Assert.Equal(3, g.Daftar().Count);
        Assert.Equal("Toko A", Assert.Single(g.Daftar(dari: Rabu.AddDays(-1), sampai: Rabu)).NamaToko);
        Assert.Equal("Toko B", Assert.Single(g.Daftar(status: StatusNota.PerluReview)).NamaToko);
        Assert.Equal("Toko B", Assert.Single(g.Daftar(cari: "ko b")).NamaToko);
        Assert.Equal(2, g.Daftar(cari: "barang").Count);
        Assert.Empty(g.Daftar(cari: "100%"));
    }

    [Fact]
    public void Hapus_nota_mengembalikan_foto_yang_tidak_dipakai_lagi()
    {
        var g = new GudangData(Folder);
        var a = g.TambahNotaBaru("sama.jpg"); var b = g.TambahNotaBaru("sama.jpg");
        Assert.Null(g.Hapus(a));
        Assert.Equal("sama.jpg", g.Hapus(b));
        Assert.Empty(g.Daftar());
    }

    [Fact]
    public void Kategori_dibuat_diubah_dan_dihapus()
    {
        var g = new GudangData(Folder);
        Assert.NotEmpty(g.DaftarKategori());
        var id = g.TambahKategori("Es batu");
        g.UbahKategori(id, "Es");
        Assert.Contains(g.DaftarKategori(), k => k.Id == id && k.Nama == "Es");
        g.HapusKategori(id);
        Assert.DoesNotContain(g.DaftarKategori(true), k => k.Id == id);
        Assert.Throws<ArgumentException>(() => g.TambahKategori(g.DaftarKategori()[0].Nama.ToUpperInvariant()));
        Assert.Throws<ArgumentException>(() => g.TambahKategori("  "));
    }

    [Fact]
    public void Kategori_default_yang_dihapus_tidak_muncul_lagi()
    {
        var g = new GudangData(Folder);
        foreach (var k in g.DaftarKategori()) g.HapusKategori(k.Id);
        Assert.Empty(new GudangData(Folder).DaftarKategori());
    }

    [Fact]
    public void Kategori_yang_sudah_dipakai_dinonaktifkan_dan_laporan_lama_tetap_benar()
    {
        var g = new GudangData(Folder);
        var id = g.TambahKategori("Es batu");
        g.Simpan(Nota("Depot Es", Rabu, 5000, id), []);
        g.HapusKategori(id);
        Assert.DoesNotContain(g.DaftarKategori(), k => k.Id == id);
        Assert.Contains(g.DaftarKategori(true), k => k.Id == id && !k.Aktif);
        Assert.Contains(g.RingkasanMinggu(GudangData.Senin(Rabu)), r => r is { Nama: "Es batu", Total: 5000 });
        Assert.Null(g.KategoriUntukToko("Depot Es"));
        Assert.Equal(id, g.TambahKategori("Es batu")); // dibuat lagi: diaktifkan kembali
    }

    [Fact]
    public void Aturan_toko_dipelajari_dan_diperbaiki_oleh_koreksi()
    {
        var g = new GudangData(Folder);
        var k = g.DaftarKategori();
        Assert.Null(g.KategoriUntukToko("Toko Plastik Jaya"));
        g.Simpan(Nota("Toko Plastik Jaya", Rabu, 5000, k[0].Id), []);
        Assert.Equal(k[0].Id, g.KategoriUntukToko("TOKO PLASTIK JAYA."));
        g.Simpan(Nota("Toko Plastik Jaya", Rabu, 5000, k[1].Id), []);
        Assert.Equal(k[1].Id, g.KategoriUntukToko("Toko Plastik Jaya"));
        Assert.Equal(k[1].Id, g.KategoriUntukToko("T0KO PLASTIK JAYA"));
        Assert.Null(g.KategoriUntukToko("Warung Lain"));
        g.HapusAturan(Assert.Single(g.DaftarAturan()).Id);
        Assert.Null(g.KategoriUntukToko("Toko Plastik Jaya"));
    }

    [Fact]
    public void Koreksi_nama_toko_dipakai_untuk_nota_berikutnya()
    {
        var g = new GudangData(Folder);
        g.Simpan(Nota("Toko Maju Jaya", Rabu, 5000, null), [new("nama_toko", "TK MJU JY", "Toko Maju Jaya")]);
        Assert.Equal("Toko Maju Jaya", g.KoreksiNamaToko("TK MJU JY"));
        Assert.Null(g.KoreksiNamaToko("PASAR INDUK"));
        Assert.Equal(["Toko Maju Jaya"], g.TokoDikenal());
    }

    [Fact]
    public void Ringkasan_minggu_per_kategori_hanya_dari_nota_selesai()
    {
        var g = new GudangData(Folder);
        var k = g.DaftarKategori();
        var campur = Nota("A", Rabu, 10000, k[0].Id);
        campur.Item.Add(new() { Nama = "Kresek", Jumlah = 1, HargaSatuan = 3000, Subtotal = 3000, KategoriId = k[1].Id });
        campur.Item.Add(new() { Nama = "Lain", Jumlah = 1, HargaSatuan = 1000, Subtotal = 1000 });
        campur.Penyesuaian = -2000; campur.Total = 12000;
        g.Simpan(campur, []);
        g.Simpan(Nota("B", new(2026, 12, 27), 5000, k[0].Id), []);          // Minggu, masih minggu yang sama
        g.Simpan(Nota("C", new(2026, 12, 28), 7000, k[0].Id), []);          // Senin berikutnya
        g.Simpan(Nota("D", Rabu, 99000, k[0].Id, StatusNota.PerluReview), []);

        var senin = GudangData.Senin(Rabu);
        Assert.Equal(new DateOnly(2026, 12, 21), senin);
        Assert.Equal([(k[0].Nama, 15000L), (k[1].Nama, 3000L), ("Tanpa kategori", 1000L), ("Pajak, diskon, dan pembulatan", -2000L)],
            g.RingkasanMinggu(senin).Select(r => (r.Nama, r.Total)));
        Assert.Equal([new(senin.AddDays(-7), 0), new(senin, 17000), new(senin.AddDays(7), 7000)], g.TotalPerMinggu(senin.AddDays(7), 3));
    }

    [Theory]
    [InlineData("ini bukan database sama sekali, hanya teks biasa yang cukup panjang untuk dibaca sebagai kepala berkas sqlite")]
    [InlineData("SQLite format 3\0rusak setelah kepala")]
    public void Database_rusak_dikenali(string isi)
    {
        File.WriteAllText(Folder.Database, isi);
        Assert.Throws<DatabaseRusakException>(() => new GudangData(Folder));
    }
}
