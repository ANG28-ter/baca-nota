public class PenguraiNotaTests
{
    static readonly DateOnly HariIni = new(2026, 12, 25);
    static HasilEkstraksi Urai(string teks, params string[] toko) =>
        PenguraiNota.Urai(teks.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(t => Baris.Dari(t)).ToList(), toko, HariIni);
    static string Ringkas(HasilEkstraksi h) => string.Join("; ", h.Item.Select(i => FormattableString.Invariant($"{i.Nama}|{i.Jumlah}|{i.HargaSatuan}|{i.Subtotal}")));

    [Fact]
    public void Struk_minimarket_satu_baris_per_item()
    {
        var h = Urai("""
            TOKO SUMBER REJEKI
            Jl. Pasar Baru No. 12
            Telp 021-5551234
            03/11/2026 14:05 Kasir 02
            GULA PASIR 1KG 2 17.500 35.000
            MINYAK GORENG 2L 1 38.000 38.000
            SUBTOTAL 73.000
            TOTAL 73.000
            TUNAI 100.000
            KEMBALI 27.000
            """);
        Assert.Equal("TOKO SUMBER REJEKI", h.NamaToko);
        Assert.Equal(new DateOnly(2026, 11, 3), h.Tanggal);
        Assert.Equal("GULA PASIR 1KG|2|17500|35000; MINYAK GORENG 2L|1|38000|38000", Ringkas(h));
        Assert.Equal(73000, h.Total);
        Assert.False(h.RaguTotal);
    }

    [Fact]
    public void Nama_di_baris_sendiri_lalu_jumlah_kali_harga()
    {
        var h = Urai("""
            WARUNG BU SRI
            AYAM POTONG
            3 x 35.000 105.000
            BAWANG MERAH
            2 x 40.000 80.000
            TOTAL Rp 185.000
            """);
        Assert.Equal("AYAM POTONG|3|35000|105000; BAWANG MERAH|2|40000|80000", Ringkas(h));
        Assert.Equal(185000, h.Total);
    }

    [Fact]
    public void Jumlah_dan_harga_satuan_ditulis_sebelum_nama()
    {
        var h = Urai("1X @11000\nDONAT GULA 11,000\n1.00xITEMs\nSUBTOTAL 11,000\nTOTAL 11,000\nCASH 11,000");
        Assert.Equal("DONAT GULA|1|11000|11000", Ringkas(h));
        Assert.Equal(11000, h.Total);
    }

    [Fact]
    public void Nota_kontan_dengan_jumlah_di_depan_dan_satuan()
    {
        var h = Urai("""
            Banyaknya Nama Barang Harga Jumlah
            2 kg Cabai merah 45.000 90.000
            0,5 kg Bawang putih 38.000 19.000
            Jumlah Rp. 109.000
            """);
        Assert.Equal("Cabai merah|2|45000|90000; Bawang putih|0.5|38000|19000", Ringkas(h));
        Assert.Equal(109000, h.Total);
    }

    [Fact]
    public void Nama_yang_terlipat_ke_baris_berikutnya_disambung()
    {
        var h = Urai("Mozarella Hot 2 38,000\nDog\nChili Pepper 1 14,000\nCroquette\nSubtotal 52,000\nTOTAL Rp. 52,000");
        Assert.Equal("Mozarella Hot Dog|2|19000|38000; Chili Pepper Croquette|1|14000|14000", Ringkas(h));
    }

    [Fact]
    public void Jumlah_di_depan_nama_tanpa_harga_satuan()
    {
        var h = Urai("2 Es Teh Manis 10.000\n1 Nasi Goreng 25.000\nTotal 35.000");
        Assert.Equal("Es Teh Manis|2|5000|10000; Nasi Goreng|1|25000|25000", Ringkas(h));
    }

    [Fact]
    public void Item_gratis_dilewati() =>
        Assert.Equal("Bakso|1|14000|14000", Ringkas(Urai("Bakso 1 14,000\nPlastik 1 0\nTOTAL 14,000")));

    [Fact]
    public void Pajak_dan_diskon_masuk_penyesuaian_jika_membuat_total_cocok()
    {
        var h = Urai("Bakso 1 50.000\nSubtotal 50.000\nDiskon -5.000\nPB1 10% 4.500\nGRAND TOTAL 49.500");
        Assert.Equal(-500, h.Penyesuaian);
        Assert.Equal(49500, h.Total);
        Assert.False(h.RaguTotal);
    }

    [Fact]
    public void Pajak_yang_sudah_termasuk_harga_tidak_ditambahkan()
    {
        var h = Urai("Tiket 2 60.000\nSubtotal 60.000\nPPN 5.455\nTotal 60.000");
        Assert.Equal(0, h.Penyesuaian);
        Assert.False(h.RaguTotal);
    }

    [Fact]
    public void Total_item_bukan_total_harga() =>
        Assert.Equal(20000, Urai("Bakso 2 20.000\nTOTAL ITEM 2\nTOTAL QTY : 200\nTOTAL 20.000").Total);

    [Fact]
    public void Kata_total_yang_salah_baca_tetap_dikenali() =>
        Assert.Equal(20000, Urai("Bakso 2 20.000\nT0TAL 20.000\nTUNAI 50.000").Total);

    [Fact]
    public void Angka_total_di_baris_berikutnya() =>
        Assert.Equal(20000, Urai("Bakso 2 20.000\nTOTAL\nRp 20.000\nTUNAI 50.000").Total);

    [Fact]
    public void Total_tidak_cocok_dengan_item_ditandai_ragu()
    {
        var h = Urai("Bakso 2 20.000\nTOTAL 28.000");
        Assert.Equal(28000, h.Total);
        Assert.True(h.RaguTotal);
    }

    [Fact]
    public void Total_tidak_terbaca_ditandai_ragu()
    {
        var h = Urai("WARUNG BU SRI\nBakso 2 20.000\nTOTAL ?#");
        Assert.Null(h.Total);
        Assert.True(h.RaguTotal);
        Assert.True(h.RaguTanggal);
    }

    [Fact]
    public void Keyakinan_ocr_rendah_membuat_field_ragu()
    {
        var h = PenguraiNota.Urai([Baris.Dari("Bakso 2 20.000", 0.6), Baris.Dari("TOTAL 20.000", 0.6)], [], HariIni);
        Assert.True(h.Item[0].Ragu);
        Assert.True(h.RaguTotal);
    }

    [Fact]
    public void Nama_toko_salah_baca_dicocokkan_ke_kamus()
    {
        var h = Urai("T0KO SUMBER REJEK1\nGula 17.500\nTOTAL 17.500", "Toko Sumber Rejeki", "Pasar Induk");
        Assert.Equal("Toko Sumber Rejeki", h.NamaToko);
        Assert.False(h.RaguToko);
    }

    // Pola di bawah ini diambil dari kegagalan nyata pada set penyetelan CORD.

    [Fact]
    public void Harga_ditulis_di_atas_nama_barang()
    {
        var h = Urai("1× 52.000 52.000\nNasi Campur Bali\n2× 11.000 22.000\nLemon\nSubTTL 74.000\nCASH 80.000");
        Assert.Equal("Nasi Campur Bali|1|52000|52000; Lemon|2|11000|22000", Ringkas(h));
    }

    [Theory]
    [InlineData("TOTAL 20 000")]
    [InlineData("TOTAL 20  000")]
    [InlineData("TOTAL !20,000")]
    [InlineData("TOTAL .20.000")]
    [InlineData("Tota] 20.000")]
    public void Total_dengan_derau_ocr_tetap_terbaca(string total) =>
        Assert.Equal(20000, Urai($"TT 20.000\n{total}\nCASH 100.000").Total);

    [Theory]
    [InlineData("Subtota] 20.000")]
    [InlineData("SUB TUTAI 20.000")]
    public void Subtotal_salah_baca_tidak_menjadi_item(string subtotal) =>
        Assert.Equal("Bakso|1|20000|20000", Ringkas(Urai($"Bakso 20.000\n{subtotal}\nTOTAL 20.000")));

    [Fact]
    public void Derau_di_depan_harga_item_diabaikan() =>
        Assert.Equal("OREO SPREAD|1|52000|52000", Ringkas(Urai("1 OREO SPREAD !52,000\nTOTAL 52,000")));

    [Fact]
    public void Baris_jumlah_item_bukan_barang()
    {
        var h = Urai("Seaweed Chicken 42,000\nITEMS :1 42,000\nTotal 42,000");
        Assert.Equal("Seaweed Chicken|1|42000|42000", Ringkas(h));
        Assert.Equal(42000, h.Total);
    }

    [Fact]
    public void Satuan_porsi_yang_menempel_pada_jumlah_dipisahkan() =>
        Assert.Equal("Sop Sui Jiao|2|16500|33000", Ringkas(Urai("2Prs Sop Sui Jiao 33,000\nTotal 33,000")));

    [Fact]
    public void Total_rusak_diisi_dari_tunai_yang_sama_dengan_jumlah_item_tapi_ragu()
    {
        var h = Urai("1 Tahu Ikan 20.000\nTOTAL 20.00\nCASH 20.000\nCHANGED 0");
        Assert.Equal(20000, h.Total);
        Assert.True(h.RaguTotal);
    }

    [Fact]
    public void Hanya_satu_baris_sambungan_dan_bukan_baris_berjumlah()
    {
        var h = Urai("1 Red Velvet 280,000\n5\n1 Large Box\nSUBTOTAL 280,000\nTOTAL 280,000");
        Assert.Equal("Red Velvet|1|280000|280000", Ringkas(h));
    }

    [Theory]
    [InlineData("Salmon 85.500\nSUBTTL 85.500\nSVC CHG 10.260\nPB1 18.126\nTOTAL 13 886", 113886)]
    [InlineData("Teh 25.000\nPermen 63.000\nTOTAL 8.000\nCASH 88.000", 88000)]
    [InlineData("Kopi 316.017\nSubtotal 316.017\nService 48.983\nTOTAL 36.500", 365000)]
    [InlineData("Nasi 325.600\nSUBTOTAL 325.600\nService 17.908\nPB1 34.351\nTOTAL 377.079", 377859)]
    public void Total_salah_digit_dibetulkan_dari_angka_lain_tapi_tetap_ragu(string teks, long harap)
    {
        var h = Urai(teks);
        Assert.Equal(harap, h.Total);
        Assert.True(h.RaguTotal);
    }

    [Fact]
    public void Total_yang_jauh_berbeda_tidak_dibetulkan_diam_diam()
    {
        var h = Urai("Bakso 2 20.000\nTOTAL 71.000\nCASH 20.000");
        Assert.Equal(71000, h.Total);
        Assert.True(h.RaguTotal);
    }

    [Fact]
    public void Kata_promo_di_nama_barang_tetap_barang() =>
        Assert.Equal("J.STB PROMO|1|17500|17500; Y.BAT|1|46000|46000", Ringkas(Urai("J.STB PROMO 17500\nY.BAT 46000\nTOTAL 63500")));

    [Fact]
    public void Total_dengan_keterangan_banyaknya_item() =>
        Assert.Equal(120000, Urai("Baju 120.000\nTOTAL (2 item) 120,000").Total);

    [Fact]
    public void Amount_due_dan_net_sales()
    {
        var h = Urai("4 BURGER 60000\nNET SALES 60000\nTAX 6000\nANOUNT DUE 66000");
        Assert.Equal("BURGER|4|15000|60000", Ringkas(h));
        Assert.Equal((66000L, 6000L, false), (h.Total!.Value, h.Penyesuaian, h.RaguTotal));
    }

    [Fact]
    public void Titik_setelah_jumlah_tidak_digabung_dengan_harga() =>
        Assert.Equal("Kupon|15|6667|100000", Ringkas(Urai("Kupon 15. 100,000\nTotal 100,000")));

    [Fact]
    public void Kode_barang_dibuang_dari_nama_dan_kolom_rusak_dilewati() =>
        Assert.Equal("TICKET CP|2|30000|60000", Ringkas(Urai("901016 -TICKET CP\n2 60.000 ?0.0O0\nTOTAL 60.000")));

    [Fact]
    public void Jumlah_ditambah_ppn_adalah_total_faktur()
    {
        var h = Urai("Plastik klip 10 5.000 50.000\nKresek hitam 4 12.500 50.000\nJumlah 100.000\nPPn 11.000\nJumlah+PPn 111.000");
        Assert.Equal((111000L, 11000L, false), (h.Total!.Value, h.Penyesuaian, h.RaguTotal));
    }

    [Theory]
    [InlineData("TOTAL PPN 1.000")]
    [InlineData("Total Pajak 1.000")]
    [InlineData("TOTAL DISKON 1.000")]
    public void Total_pajak_atau_diskon_bukan_total_nota(string baris) =>
        Assert.Equal(35000, Urai($"GULA PASIR 2 17.500 35.000\nTOTAL 35.000\n{baris}").Total);

    [Theory]
    [InlineData("12 ITEMS TOTAL : 35.000")]
    [InlineData("2 item total 35.000")]
    public void Banyaknya_item_dan_total_di_satu_baris(string baris)
    {
        var h = Urai($"GULA PASIR 2 17.500 35.000\n{baris}\nTUNAI 50.000");
        Assert.Equal((35000L, false), (h.Total!.Value, h.RaguTotal));
    }

    [Fact]
    public void Subtotal_dan_total_di_kanan_teks_lain()
    {
        // Faktur sering menaruh keterangan atau tanda tangan di kiri, dan ringkasan harga di kanan.
        var h = Urai("Kopi arabika 1 60.000 60.000\nKeterangan : Sub Total 60.000\nBiaya Lain-lain 0\nDisetujui Oleh Total 60.000");
        Assert.Equal("Kopi arabika|1|60000|60000", Ringkas(h));
        Assert.Equal((60000L, false), (h.Total!.Value, h.RaguTotal));
    }

    [Fact]
    public void Nama_barang_salah_baca_dibetulkan_dan_ditandai_ragu()
    {
        var h = PenguraiNota.Urai([Baris.Dari("HINYAK GORENG 2 17.500 35.000", yakin: 0.95), Baris.Dari("GULA PASIR 1 17.500 17.500", yakin: 0.95), Baris.Dari("TOTAL 52.500")], [], HariIni);
        Assert.Equal("MINYAK GORENG|2|17500|35000; GULA PASIR|1|17500|17500", Ringkas(h));
        Assert.Equal([true, false], h.Item.Select(i => i.Ragu));
    }

    [Fact]
    public void Sambungan_nama_yang_dibetulkan_juga_ditandai_ragu()
    {
        var h = PenguraiNota.Urai([Baris.Dari("ROTI SOBEK ISI 1 17.500 17.500"), Baris.Dari("HUSHROOM", yakin: 0.95), Baris.Dari("GULA PASIR 1 17.500 17.500"), Baris.Dari("TOTAL 35.000")], [], HariIni);
        Assert.Equal("ROTI SOBEK ISI MUSHROOM|1|17500|17500; GULA PASIR|1|17500|17500", Ringkas(h));
        Assert.Equal([true, false], h.Item.Select(i => i.Ragu));
    }

    [Fact]
    public void Ejaan_yang_hanya_beda_huruf_kembar_tidak_perlu_diperiksa()
    {
        var h = PenguraiNota.Urai([Baris.Dari("DONNUT GULA 1 17.500 17.500", yakin: 0.95), Baris.Dari("TOTAL 17.500")], [], HariIni);
        Assert.Equal("DONUT GULA|1|17500|17500", Ringkas(h));
        Assert.False(h.Item[0].Ragu);
    }

    [Fact]
    public void Kata_kunci_nota_yang_salah_baca_tetap_dikenali()
    {
        string[] baris = ["GULA PASIR 2 17.500 35.000", "D1SKON 5.000", "TOTAL 30.000", "TUNA1 50.000", "KENBALIAN 20.000"];
        var h = PenguraiNota.Urai(baris.Select(b => Baris.Dari(b, yakin: 0.95)).ToList(), [], HariIni);
        Assert.Equal("GULA PASIR|2|17500|35000", Ringkas(h));
        Assert.Equal((30000L, -5000L, false), (h.Total!.Value, h.Penyesuaian, h.RaguTotal));
    }

    [Theory]
    [InlineData("Jatuh tempo: 7 Januari 2027")]
    [InlineData("JT 07/01/27")]
    [InlineData("Voucher berlaku s/d 31-01-2027")]
    [InlineData("Tanggal Pengukuhan : 06-06-97")]
    [InlineData("02 Jan 2027")]
    public void Tanggal_di_luar_masa_nota_tidak_menjadi_barang(string baris)
    {
        var h = Urai($"24 Desember 2026\n{baris}\nGULA PASIR 2 17.500 35.000\nTOTAL 35.000");
        Assert.Equal("GULA PASIR|2|17500|35000", Ringkas(h));
        Assert.Equal((new DateOnly(2026, 12, 24), 35000L, false), (h.Tanggal!.Value, h.Total!.Value, h.RaguTotal));
    }

    /// <summary>"Rp" dan titik ribuan tulisan tangan jarang terbaca utuh.</summary>
    [Theory]
    [InlineData("Gula pasir xp17-500")]
    [InlineData("Gula pasir p17.500")]
    [InlineData("Gula pasir 0p17.500")]
    [InlineData("Gula pasir Ep.17.500")]
    [InlineData("Gula pasir Ep.17-500")]
    [InlineData("Gula pasir Ep 17.500")]
    [InlineData("Gula pasir p.17:500")]
    [InlineData("Gula pasir 17-500")]
    [InlineData("Gula pasir 17·500")]
    [InlineData("1 Gula pasir p17.500")]
    [InlineData("Gula pasir p17.500 cihe")] // tulisan dari halaman sebelah
    public void Harga_tulisan_tangan_dikenali_dan_ditandai_ragu(string baris)
    {
        var h = Urai($"{baris}\nTOTAL 17.500");
        Assert.Equal("Gula pasir|1|17500|17500", Ringkas(h));
        Assert.True(h.Item[0].Ragu);
    }

    [Theory]
    [InlineData("SOP 17.500", "SOP|1|17500|17500")]
    [InlineData("KOPI CUP 17.500", "KOPI CUP|1|17500|17500")]
    [InlineData("SODA 7 UP 17.500", "SODA 7 UP|1|17500|17500")]
    [InlineData("KERIPIK SP 17.500", "KERIPIK SP|1|17500|17500")]
    [InlineData("Gula pasir Rp 17.500", "Gula pasir|1|17500|17500")]
    [InlineData("Gula pasir Rp.17.500", "Gula pasir|1|17500|17500")]
    [InlineData("Gula pasir Rp17.500", "Gula pasir|1|17500|17500")]
    public void Kata_berakhiran_p_bukan_tanda_rupiah(string baris, string harap)
    {
        var h = Urai($"{baris}\nTOTAL 17.500");
        Assert.Equal(harap, Ringkas(h));
        Assert.False(h.Item[0].Ragu);
    }

    [Fact]
    public void Nomor_telepon_bukan_harga() => Assert.Empty(Urai("Warung Kenanga\nHP 812-345-678\nTelp 021-555-123").Item);

    [Fact]
    public void Nota_tanpa_baris_total_dijumlahkan_dari_barang_dan_ditandai_ragu()
    {
        var h = Urai("Warung Kenanga\nBanyak Nama Harga\n1 Gula pasir 17.500\n2 Kopi bubuk 24.000");
        Assert.Equal((41500L, true, true), (h.Total!.Value, h.RaguTotal, h.TotalDihitung));
    }

    [Theory]
    [InlineData("TOTAL ?#")]
    [InlineData("TUNAI 50.000")]
    public void Total_yang_tertulis_tetapi_tidak_terbaca_tidak_dihitung_sendiri(string baris)
    {
        var h = Urai($"Gula pasir 17.500\nKopi bubuk 24.000\n{baris}");
        Assert.Null(h.Total);
        Assert.False(h.TotalDihitung);
    }

    [Fact]
    public void Nama_barang_yang_menempel_dipisahkan_memakai_frasa()
    {
        var h = PenguraiNota.Urai([Baris.Dari("Gulapasir p17.500", yakin: 0.8), Baris.Dari("TOTAL 17.500")], [], HariIni);
        Assert.Equal("Gula pasir|1|17500|17500", Ringkas(h));
    }

    /// <summary>Nol yang ditulis bersambung sering terbaca kurang satu: 30.000 menjadi "30.00".</summary>
    [Theory]
    [InlineData("Buncis 30.00", 30000)]
    [InlineData("Buncis 104.00", 104000)]
    [InlineData("Buncis 30·00", 30000)]
    public void Harga_yang_kehilangan_satu_nol_dilengkapi_dan_ditandai_ragu(string baris, long harap)
    {
        var h = PenguraiNota.Urai([Baris.Dari(baris, yakin: 0.8), Baris.Dari("TOTAL ?#")], [], HariIni);
        Assert.Equal($"Buncis|1|{harap}|{harap}", Ringkas(h));
        Assert.True(h.Item[0].Ragu);
    }

    [Theory]
    [InlineData("TOTAL QTY 12.00")]
    [InlineData("Jumlah barang 12.00")]
    [InlineData("PPN 11.00")]
    [InlineData("Diskon 10.00")]
    public void Banyaknya_dan_persen_tidak_dianggap_harga_yang_kehilangan_nol(string baris)
    {
        var h = PenguraiNota.Urai([Baris.Dari("Buncis 30.000"), Baris.Dari(baris, yakin: 0.8), Baris.Dari("TOTAL 30.000")], [], HariIni);
        Assert.Equal(("Buncis|1|30000|30000", 30000L, 0L), (Ringkas(h), h.Total!.Value, h.Penyesuaian));
    }

    [Fact]
    public void Jumlah_rp_di_kaki_nota_kontan_adalah_total()
    {
        var h = Urai("Banyaknya NAMA BARANG Harga Jumlah\nBuncis 30.000\nTomat 41.000\nTanda terima Barang yang sudah dibeli Jumlah Rp. 71.000");
        Assert.Equal((71000L, false, 2), (h.Total!.Value, h.TotalDihitung, h.Item.Count));
    }

    [Fact]
    public void Nama_yang_hanya_dibetulkan_spasinya_tidak_ditandai_ragu()
    {
        var h = PenguraiNota.Urai([Baris.Dari("Gula pas ir 17.500", yakin: 0.95), Baris.Dari("TOTAL 17.500")], [], HariIni);
        Assert.Equal("Gula pasir|1|17500|17500", Ringkas(h));
        Assert.False(h.Item[0].Ragu);
    }

    [Fact]
    public void Nota_kosong_tidak_gagal()
    {
        var h = Urai("");
        Assert.Empty(h.Item);
        Assert.True(h.RaguToko);
    }

    [Fact]
    public void Nama_perusahaan_yang_memuat_nama_bank_bukan_baris_pembayaran()
    {
        var h = Urai("""
            PT. MELATI JAYA MANDIRI
            JL. KENANGA 7 - KOTA BLITAR
            KASSA : 004-02 24.12.26 [13:23]
            TISU WAJAH LEMBUT
            1,00 X @12.500 : 12.500
            SABUN CAIR LEMON
            2,00 X @20.000 : 40.000
            TOTAL :Rp 52.500
            TUNAI :Rp 52.500
            KEMBALI :Rp 0
            """);
        Assert.Equal("TISU WAJAH LEMBUT|1.00|12500|12500; SABUN CAIR LEMON|2.00|20000|40000", Ringkas(h));
        Assert.Equal("PT. MELATI JAYA MANDIRI", h.NamaToko);
        Assert.Equal(52500, h.Total);
        Assert.False(h.RaguTotal);
    }

    [Fact]
    public void Kata_tunai_tanpa_keterangan_lain_tetap_menutup_daftar_barang()
    {
        var h = Urai("CASH\n50.000\nTOTAL 50.000");
        Assert.Empty(h.Item);
    }

    [Fact]
    public void Baris_diskon_persen_yang_memuat_harga_bersih_memperbarui_barang_di_atasnya()
    {
        var h = Urai("""
            TOKO MELATI
            SABUN MUKA CERAH 50ML
            2,00 X @20.000
            Disc : 5,00% : 38.000
            TEH KOTAK 200ML
            1,00 X @4.000 : 4.000
            TOTAL :Rp 42.000
            """);
        Assert.Equal("SABUN MUKA CERAH 50ML|2.00|19000|38000; TEH KOTAK 200ML|1.00|4000|4000", Ringkas(h));
        Assert.Equal((42000L, 0L), (h.Total!.Value, h.Penyesuaian));
        Assert.False(h.RaguTotal);
    }

    [Fact]
    public void Baris_diskon_persen_yang_memuat_besar_potongan_tetap_potongan()
    {
        var h = Urai("TOKO MELATI\nSABUN MUKA CERAH\n1,00 X @20.000 20.000\nDisc 5% 1.000\nTOTAL 19.000");
        Assert.Equal("SABUN MUKA CERAH|1.00|20000|20000", Ringkas(h));
        Assert.Equal((19000L, -1000L), (h.Total!.Value, h.Penyesuaian));
    }

    [Theory]
    [InlineData("[PROMO] KERIPIK BALADO 65G")]
    [InlineData("PROMO] KERIPIK BALADO 65G")]
    public void Tanda_promo_dalam_kurung_adalah_bagian_nama_barang(string nama)
    {
        var h = Urai($"TOKO MELATI\nTEH KOTAK\n1,00 X @4.000 4.000\n{nama}\n1,00 X @8.500 8.500\nTOTAL 12.500");
        Assert.Equal($"TEH KOTAK|1.00|4000|4000; {nama}|1.00|8500|8500", Ringkas(h));
        Assert.False(h.RaguTotal);
    }

    [Fact]
    public void Potongan_setelah_total_dikurangkan_kalau_cocok_dengan_uang_yang_dibayar()
    {
        var h = Urai("TOKO MELATI\nTEH KOTAK 1 4.075 4.075\nROTI TAWAR 1 15.000 15.000\nItem : 2 TOTAL :Rp 19.075\nPOTONGAN :Rp 75\nTUNAI :Rp 20.000\nQty : 2 KEMBALI :Rp 1.000");
        Assert.Equal((19000L, -75L), (h.Total!.Value, h.Penyesuaian));
        Assert.False(h.RaguTotal);
    }

    [Theory]
    [InlineData("TISU WAJAH LEMBUT 21398 100")]
    [InlineData("SUSU KENTAL MANIS 370")]
    public void Angka_di_ujung_nama_bukan_harga_kalau_baris_bawahnya_memuat_banyaknya_kali_harga(string nama)
    {
        var h = Urai($"TOKO MELATI\n{nama}\n2,00 X @13.500 : 27.000\nTEH KOTAK\n1,00 X @4.000 : 4.000\nTOTAL 31.000");
        Assert.Equal($"{nama}|2.00|13500|27000; TEH KOTAK|1.00|4000|4000", Ringkas(h));
        Assert.False(h.RaguTotal);
    }

    [Fact]
    public void Banyaknya_kali_harga_di_atas_nama_tidak_menghapus_harga_baris_nama()
    {
        var h = Urai("1X @11.000\nDONAT GULA 11.000\n2X @5.000\nTEH MANIS 10.000\nTOTAL 21.000");
        Assert.Equal("DONAT GULA|1|11000|11000; TEH MANIS|2|5000|10000", Ringkas(h));
    }

    [Fact]
    public void Tanda_baca_yang_kurang_jelas_tidak_membuat_barang_ragu()
    {
        static KotakTeks K(string t, double x, double yakin) => new(t, x, x + 90, 0, 20, 0, yakin);
        var h = PenguraiNota.Urai([Baris.Dari("TEH KOTAK"), new([K("1,00 X @4.000", 0, 0.98), K(":", 200, 0.4), K("4.000", 300, 0.99)]), Baris.Dari("TOTAL 4.000")], [], HariIni);
        Assert.False(h.Item.Single().Ragu);
    }

    [Fact]
    public void Voucher_setelah_total_adalah_alat_bayar()
    {
        var h = Urai("TOKO MELATI\nLEM SERBAGUNA 2 19.000 38.000\nTotal Belanja 38.000\nVoucher 1.000\nTunai 100.000\nKembali 63.000");
        Assert.Equal((38000L, 0L), (h.Total!.Value, h.Penyesuaian));
    }

    [Fact]
    public void Keterangan_hemat_setelah_total_tidak_mengurangi_total()
    {
        var h = Urai("TOKO MELATI\nTEH KOTAK 1 4.000 4.000\nROTI TAWAR 1 15.000 15.000\nTOTAL 19.000\nANDA HEMAT 2.000\nTUNAI 20.000\nKEMBALI 1.000");
        Assert.Equal((19000L, 0L), (h.Total!.Value, h.Penyesuaian));
    }

    [Theory]
    [InlineData("SAMPO URANG ARING 16OML", "SAMPO URANG ARING 160ML")]
    [InlineData("MIE KUAH AYAM 7OGR", "MIE KUAH AYAM 70GR")]
    [InlineData("GULA PASIR 1OOOG", "GULA PASIR 1000G")]
    [InlineData("COCO OLIGO", "COCO OLIGO")]
    public void Huruf_O_di_dalam_ukuran_adalah_nol(string dibaca, string benar)
    {
        var h = Urai($"TOKO MELATI\n{dibaca}\n1,00 X @8.500 8.500\nTOTAL 8.500");
        Assert.Equal(benar, h.Item.Single().Nama);
        Assert.False(h.Item.Single().Ragu);
    }
}
