using BacaNota.Core;
using Microsoft.Data.Sqlite;

namespace BacaNota.Tests;

public class PajakBayarTests : FolderSementara
{
    static readonly DateOnly HariIni = new(2026, 12, 29);
    static HasilEkstraksi Urai(string teks, double yakin = 0.99) => PenguraiNota.Urai([.. teks.Split('\n').Select(t => Baris.Dari(t, yakin))], [], HariIni);

    [Theory]
    [InlineData("PPN 11% 11.000")]
    [InlineData("PPN 11.000")]
    [InlineData("P.P.N 11% : 11.000")]
    [InlineData("PPM 11% 11.000")]
    [InlineData("Pajak Resto 11.000")]
    [InlineData("PB1 (11%) Rp 11.000")]
    [InlineData("PBJT 11.000")]
    [InlineData("PB-1 11% 11.000")]
    [InlineData("P.Rest 11 % 11.000")]
    [InlineData("FB1: 11.000")]
    [InlineData("VAT 11,000")]
    [InlineData("PPN 11%\n11.000")]
    public void Pajak_dibaca_terpisah(string baris)
    {
        var h = Urai($"Kopi bubuk 100.000\nSubtotal 100.000\n{baris}\nTotal 111.000");
        Assert.Equal((11000, false, 11000, 111000), (h.Pajak, h.PajakTermasuk, h.Penyesuaian, h.Total));
        Assert.Single(h.Item);
        Assert.False(h.RaguTotal);
    }

    [Theory]
    [InlineData("Beras 111.000\nTotal 111.000\nDPP 100.000\nPPN 11.000")]
    [InlineData("Beras 111.000\nSubtotal 111.000\nDPP 100.000\nPPN 11.000\nTotal 111.000")]
    [InlineData("Beras 111.000\nTotal 111.000\nTotal PPN 11.000")]
    public void Pajak_yang_sudah_termasuk_harga_ditandai(string teks)
    {
        var h = Urai(teks);
        Assert.Equal((11000, true, 0, 111000), (h.Pajak, h.PajakTermasuk, h.Penyesuaian, h.Total));
        Assert.Single(h.Item);
    }

    // Struk minimarket mencetak rincian pajak setelah kembalian; pajaknya selalu sudah termasuk harga.
    [Theory]
    [InlineData("PPN ( 9,910)", 9910)]
    [InlineData("PPN DPP: 90,090 PPN: 9,910", 9910)]
    [InlineData("PPN : DPP= 90,090 PPN= 9,910\nNON PPN : DPP= 36,500", 9910)]
    [InlineData("PPN : DPP= 90,090 PPN= 9,910\nPPN DIBEBASKAN : DPP= 14,208\nPPN=1,705", 9910)]
    [InlineData("PPN : DPP= 90,090 PPN= 9,910\nPPN DIBEBASKAN : DPP= 14,208 PPN= 1,705", 9910)]
    [InlineData("PPN : DPP= 40,000 PPN= 4,400\nPJK RST.: DPP= 20,000 PJK= 2,000", 6400)]
    [InlineData("NON PPN : DPP= 100,000", 0)]
    public void Rincian_pajak_minimarket(string baris, int pajak)
    {
        var h = Urai($"BERAS 5KG 1 100,000 100,000\nTOTAL 100,000\nTUNAI 100,000\nKEMBALI 0\n{baris}");
        Assert.Equal((pajak, pajak > 0, 0, 100000, false), (h.Pajak, h.PajakTermasuk, h.Penyesuaian, h.Total, h.RaguTotal));
        Assert.Single(h.Item);
    }

    [Fact]
    public void Pajak_tidak_hilang_di_balik_banyak_potongan()
    {
        var potongan = string.Join("\n", Enumerable.Range(1, 7).Select(i => $"Diskon -{i}00"));
        var h = Urai($"Beras 100.000\n{potongan}\nTotal 97.200\nDPP : 87.568 PPN : 9.632");
        Assert.Equal((9632, true), (h.Pajak, h.PajakTermasuk));
    }

    [Fact]
    public void Kode_barang_DPP_tetap_barang() => Assert.Single(Urai("Kantong refill SPI-ER-DPP 25.000\nTotal 25.000").Item);

    [Fact]
    public void Pajak_dan_diskon_dipisah()
    {
        var h = Urai("Bakso 50.000\nSubtotal 50.000\nDiskon -5.000\nPB1 10% 4.500\nTotal 49.500");
        Assert.Equal((4500, false, -500), (h.Pajak, h.PajakTermasuk, h.Penyesuaian));
    }

    [Fact]
    public void Pajak_tetap_terbaca_walau_ada_barang_terlewat()
    {
        var h = Urai("Bakso 50.000\nSubtotal 70.000\nPB1 10% 7.000\nTotal 77.000");
        Assert.Equal((7000, false, 7000, true), (h.Pajak, h.PajakTermasuk, h.Penyesuaian, h.RaguTotal));
    }

    [Fact]
    public void Pajak_tanpa_total_dan_barang_tidak_menggagalkan_pembacaan() => Assert.Equal(11000, Urai("SUBTOTAL ?\nPPN 11.000").Pajak);

    [Theory]
    [InlineData("NPWP 01.234.567")]
    [InlineData("No Pajak 12.345")]
    [InlineData("Faktur Pajak 12.345")]
    public void Nomor_pajak_bukan_nilai_pajak(string baris) => Assert.Equal(0, Urai($"{baris}\nBeras 50.000\nTotal 50.000").Pajak);

    [Theory]
    [InlineData("TUNAI 100.000\nKEMBALI 15.000", 100000, 15000)]
    [InlineData("Bayar : Rp 100.000\nKembalian : Rp 15.000", 100000, 15000)]
    [InlineData("CASH 100,000\nCHANGE 15,000", 100000, 15000)]
    [InlineData("TUNAI 100.000 KEMBALI 15.000", 100000, 15000)]
    [InlineData("BAYAR\n100.000\nKEMBALI\n15.000", 100000, 15000)]
    [InlineData("TUNAI 85.000\nKEMBALI 0", 85000, 0)]
    [InlineData("QRIS 85.000", 85000, null)]
    [InlineData("Debit BCA 85.000", 85000, null)]
    public void Bayar_dan_kembali_dibaca(string baris, int bayar, int? kembali)
    {
        var h = Urai($"Beras 85.000\nTotal 85.000\n{baris}");
        Assert.Equal((bayar, (long?)kembali, false, 85000), (h.Bayar, h.Kembali, h.RaguBayar, h.Total));
    }

    // Labelnya rusak atau tidak dikenal, tetapi angkanya persis uang bayar atau kembalian yang dibutuhkan.
    [Theory]
    [InlineData("CASH 100.000\nCHANSE 15.000", 100000, 15000)]
    [InlineData("CASH 100.000\nC 15.000", 100000, 15000)]
    [InlineData("CATEND 100.000\nCHANGE 15.000", 100000, 15000)]
    [InlineData("Tendered: 100.000\nKembali 15.000", 100000, 15000)]
    [InlineData("Pay Cash 100.000 85.000\nChange 15.000", 100000, 15000)]
    [InlineData("Lainnya 85.000", 85000, null)]
    public void Label_rusak_dibuktikan_lewat_hitungan(string baris, int bayar, int? kembali)
    {
        var h = Urai($"Beras 85.000\nTotal 85.000\n{baris}");
        Assert.Equal((bayar, (long?)kembali, false, 85000), (h.Bayar, h.Kembali, h.RaguBayar, h.Total));
    }

    // Kasir membulatkan uang tunai ke ratusan terdekat.
    [Theory]
    [InlineData("Total 26.620\nBayar 30.000\nKembali 3.300", 30000, 3300, false)]
    [InlineData("Total 33.503\nTUNAI 50.000\nKEMBALI 16.500", 50000, 16500, false)]
    [InlineData("Total 33.503\nTUNAI 50.000\nKEMBALI 16.300", 50000, 16300, true)]
    public void Pembulatan_tunai_tidak_diragukan(string baris, int bayar, int kembali, bool ragu)
    {
        var h = Urai(baris);
        Assert.Equal((bayar, kembali, ragu), (h.Bayar, h.Kembali, h.RaguBayar));
    }

    [Theory]
    [InlineData("CASH 85.000 INT")]
    [InlineData("Z 5804 CREDIT CAR: 85.000 Z")]
    public void Tulisan_di_kanan_uang_bayar_diabaikan(string baris) => Assert.Equal(85000, Urai($"Beras 85.000\nTotal 85.000\n{baris}").Bayar);

    [Fact]
    public void Baris_lain_setelah_total_tidak_dianggap_pembayaran()
    {
        var h = Urai("Beras 85.000\nTotal 85.000\nPoin Anda 12.000\nNo Antrian 45.000");
        Assert.Equal((null, null, false), (h.Bayar, h.Kembali, h.RaguBayar));
    }

    [Fact]
    public void Bayar_yang_tidak_cocok_ditandai_ragu() => Assert.True(Urai("Beras 85.000\nTotal 85.000\nTUNAI 100.000\nKEMBALI 16.000").RaguBayar);

    [Fact]
    public void Kembali_yang_angkanya_hilang_dihitung_dan_ditandai()
    {
        var h = Urai("Beras 85.000\nTotal 85.000\nTUNAI 100.000\nKEMBALI ?");
        Assert.Equal((15000, true), (h.Kembali, h.RaguBayar));
    }

    [Fact]
    public void Nota_tanpa_rincian_bayar_dibiarkan_kosong()
    {
        var h = Urai("Beras 85.000\nTotal 85.000\nTerima kasih, datang kembali");
        Assert.Equal((null, null, false, 0), (h.Bayar, h.Kembali, h.RaguBayar, h.Pajak));
    }

    [Fact]
    public void Form_menghitung_ulang_saat_pajak_diubah()
    {
        var f = new FormNota(new(), Urai("Kopi 100.000\nSubtotal 100.000\nDiskon -1.000\nPPN 11.000\nTotal 110.000\nTunai 120.000\nKembali 10.000"), null, 100);
        Assert.Equal((11000, -1000, true), (f.Pajak, f.PenyesuaianLain, f.TotalCocok));
        f.Pajak = 12000;
        Assert.Equal((12000, -1000, 111000), (f.Pajak, f.PenyesuaianLain, f.JumlahHitungan));
        f.PajakTermasuk = true;
        Assert.Equal((99000, -1000), (f.JumlahHitungan, f.PenyesuaianLain));
        var n = f.KeNota();
        Assert.Equal((12000, true, 120000, 10000), (n.Pajak, n.PajakTermasuk, n.Bayar, n.Kembali));
    }

    [Fact]
    public void Pajak_dan_bayar_tersimpan_dan_data_lama_tetap_terbaca()
    {
        using (var db = new SqliteConnection($"Data Source={Folder.Database};Pooling=False"))
        {
            db.Open();
            using var c = db.CreateCommand();
            // Skema 0.1.5
            c.CommandText = """
                CREATE TABLE kategori (id INTEGER PRIMARY KEY, nama TEXT NOT NULL UNIQUE COLLATE NOCASE, aktif INTEGER NOT NULL DEFAULT 1);
                CREATE TABLE nota (id INTEGER PRIMARY KEY, tanggal TEXT, nama_toko TEXT NOT NULL DEFAULT '', total INTEGER, penyesuaian INTEGER NOT NULL DEFAULT 0, status INTEGER NOT NULL DEFAULT 0, path_foto TEXT, waktu_dibuat TEXT NOT NULL);
                CREATE TABLE item_nota (id INTEGER PRIMARY KEY, nota_id INTEGER NOT NULL REFERENCES nota(id) ON DELETE CASCADE, nama TEXT NOT NULL, jumlah TEXT NOT NULL, harga_satuan INTEGER NOT NULL, subtotal INTEGER NOT NULL, kategori_id INTEGER REFERENCES kategori(id));
                CREATE TABLE aturan_toko (id INTEGER PRIMARY KEY, pola TEXT NOT NULL UNIQUE, kategori_id INTEGER NOT NULL);
                CREATE TABLE koreksi (id INTEGER PRIMARY KEY, nota_id INTEGER NOT NULL, field TEXT NOT NULL, nilai_lama TEXT NOT NULL, nilai_baru TEXT NOT NULL, waktu TEXT NOT NULL);
                INSERT INTO nota(tanggal, nama_toko, total, penyesuaian, status, waktu_dibuat) VALUES ('2026-12-01', 'Toko Lama', 5000, 500, 2, '2026-12-01T08:00:00');
                PRAGMA user_version = 1;
                """;
            c.ExecuteNonQuery();
        }
        var g = new GudangData(Folder);
        var lama = Assert.Single(g.Daftar());
        Assert.Equal(("Toko Lama", 5000, 500, 0, null), (lama.NamaToko, lama.Total, lama.Penyesuaian, lama.Pajak, lama.Bayar));
        var id = g.Simpan(new Nota { Tanggal = HariIni, Total = 111000, Penyesuaian = 11000, Pajak = 11000, PajakTermasuk = true, Bayar = 120000, Kembali = 9000 }, []);
        var n = new GudangData(Folder).Ambil(id)!;
        Assert.Equal((11000, true, 120000, 9000), (n.Pajak, n.PajakTermasuk, n.Bayar, n.Kembali));
    }
}
