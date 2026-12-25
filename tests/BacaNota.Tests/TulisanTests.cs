/// <summary>Penilaian tulisan tangan dari keluaran mentah model, tanpa memuat model.</summary>
public class TulisanTests
{
    static readonly Abjad Huruf = new([.. "0123456789.,-/ RpEPDozZlIBSMaxisTthcelup".Select(c => c.ToString())]);

    /// <summary>Satu unsur per bingkai: "2=0.6 z=0.3". Sisa peluangnya jatuh ke kosong; "" berarti kosong.</summary>
    static Bingkai Buat(params string[] bingkai)
    {
        int n = Huruf.Jumlah;
        var p = new float[bingkai.Length * n];
        for (int t = 0; t < bingkai.Length; t++)
        {
            float sisa = 1;
            foreach (var u in bingkai[t].Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                float q = float.Parse(u[2..], System.Globalization.CultureInfo.InvariantCulture);
                p[t * n + Huruf.Nomor(u[0])] = q;
                sisa -= q;
            }
            p[t * n] = sisa;
        }
        return new(p, bingkai.Length, Huruf);
    }

    static Bingkai Jelas(string teks) => Buat([.. teks.SelectMany(c => new[] { $"{c}=0.95", "" })]);
    static long Terbaik(params Bingkai[] b) => PenilaiHarga.Terbaik(PenilaiHarga.Nilai(b), 1)[0].Harga;

    [Theory]
    [InlineData("17.500", 17500)]
    [InlineData("212.000", 212000)]
    [InlineData("8000", 8000)]
    [InlineData("Rp.5.000", 5000)]
    [InlineData("Ep.5-000", 5000)]
    [InlineData("36.00", 36000)] // satu nol hilang karena ditulis bersambung
    [InlineData("700", 700)]
    public void Harga_dibaca_dalam_berbagai_penulisan(string teks, long harga)
    {
        Assert.Equal(harga, Terbaik(Jelas(teks)));
    }

    [Fact]
    public void Huruf_yang_mirip_angka_ikut_dihitung() => Assert.Equal(12000, Terbaik(Buat("l=0.6|1=0.3", "z=0.5|2=0.4", "-=0.9", "o=0.6|0=0.3", "", "o=0.6|0=0.3", "", "D=0.6|0=0.2", "")));

    [Fact]
    public void Rp_yang_terbaca_angka_tidak_menjadi_digit() => Assert.Equal(5000, Terbaik(Buat("2=0.6|R=0.3", "p=0.9", ".=0.9", "5=0.9", ".=0.8", "0=0.9", "", "0=0.9", "", "0=0.9", "")));

    [Fact]
    public void Beberapa_potongan_saling_melengkapi()
    {
        var a = Buat("3=0.5|8=0.45", "", "5=0.9", ".=0.9", "0=0.9", "", "0=0.9", "", "0=0.9", "");
        var b = Buat("8=0.7|3=0.1", "", "5=0.9", ".=0.9", "0=0.9", "", "0=0.9", "", "0=0.9", "");
        Assert.Equal(35000, Terbaik(a));
        Assert.Equal(85000, Terbaik(a, b));
    }

    /// <summary>Penilai cepat harus sama dengan menjumlahkan semua jalur satu per satu.</summary>
    [Fact]
    public void Penilai_harga_sama_dengan_penjumlahan_semua_jalur()
    {
        const int T = 7;
        int[] simbol = [0, 1, 2, 6, 11, 12]; // kosong, digit 0, 1, 5, pemisah, awalan
        var acak = new Random(7);
        var e = new double[T, PenilaiHarga.Simbol];
        for (int t = 0; t < T; t++) foreach (int s in simbol) e[t, s] = acak.NextDouble();

        var peluang = new Dictionary<string, double>();
        void Jalan(int t, int lalu, string hasil, double p)
        {
            if (t == T) { peluang[hasil] = peluang.GetValueOrDefault(hasil) + p; return; }
            foreach (int s in simbol) Jalan(t + 1, s, s != 0 && s != lalu ? hasil + "_0123456789.R"[s] : hasil, p * e[t, s]);
        }
        Jalan(0, 0, "", 1);
        double P(string s) => peluang.GetValueOrDefault(s);

        var skor = PenilaiHarga.Nilai(e);
        int diperiksa = 0;
        foreach (long v in new long[] { 500, 1000, 1500, 5000, 5500, 10000, 11000, 15000, 50000, 51500, 55000, 100000, 101000, 105500, 110000, 111100 })
        {
            string ribu = v < 1000 ? "" : (v / 1000).ToString();
            char r = (char)('0' + v % 1000 / 100);
            double harap = ribu == "" ? P($"{r}00") : new[] { ($"{r}00", 0.0), ($"{r}0", -2.5) }.Sum(b => Math.Exp(b.Item2) *
                new[] { ("", 0.0), ("R.", -0.7), ("RR.", -0.7) }.Sum(a => Math.Exp(a.Item2) * (P($"{a.Item1}{ribu}.{b.Item1}") + (ribu.Length == 1 && b.Item1.Length == 2 ? 0 : Math.Exp(-1) * P($"{a.Item1}{ribu}{b.Item1}")))));
            if (harap <= 0) continue;
            diperiksa++;
            Assert.Equal(Math.Log(harap), skor[PenilaiHarga.Indeks(v)], 6);
        }
        Assert.True(diperiksa >= 12);
    }

    [Fact]
    public void Tanggal_dengan_garis_miring_yang_terbaca_angka()
    {
        var hari = new DateOnly(2026, 12, 25);
        var b = Buat("1=0.9", "", "4=0.9", "", "1=0.6|l=0.3", "", "1=0.8", "", "1=0.8", ""); // 14/11
        Assert.Equal((14, 11), PenilaiDaftar.Nilai([b], PenilaiDaftar.Tanggal(hari))[0].Nilai is var (h, bl, _) ? (h, bl) : default);
    }

    [Fact]
    public void Tahun_yang_tidak_tertulis_memakai_tanggal_terakhir_yang_sudah_lewat()
    {
        var hari = new DateOnly(2026, 2, 10);
        Assert.Equal(2026, PenilaiDaftar.TahunWajar(8, 2, hari));
        Assert.Equal(2025, PenilaiDaftar.TahunWajar(14, 11, hari));
    }

    [Fact]
    public void Ukuran_ban_dikenali_dari_deretan_angka() =>
        Assert.Equal("70/90-14", PenilaiDaftar.Nilai([Jelas("7019014")], PenilaiDaftar.UkuranBan)[0].Nilai);

    [Fact]
    public void Nama_dipilih_dari_peluang_semua_potongan()
    {
        Bingkai[] b = [Jelas("Teh celup"), Jelas("Teh celup")];
        Assert.True(PenilaiDaftar.NilaiTeks(b, "Teh celup") > PenilaiDaftar.NilaiTeks(b, "Teh cep") + 5);
    }

    // ---- hitungan ----

    static double[] Skor(params (long Harga, double Nilai)[] calon)
    {
        var s = Enumerable.Repeat(-60.0, PenilaiHarga.Banyak).ToArray();
        foreach (var (h, n) in calon) s[PenilaiHarga.Indeks(h)] = n;
        return s;
    }

    [Fact]
    public void Harga_yang_hitungannya_cocok_dipilih_walau_bukan_calon_pertama()
    {
        var h = PencocokHitungan.Cari([Skor((24000, 0), (34000, -1)), Skor((6000, 0))], Skor((40000, 0), (30500, -1)), null);
        Assert.True(h.Cocok);
        Assert.Equal([34000L, 6000L], h.Harga);
        Assert.Equal((0L, 40000L), (h.Potongan, h.Total));
    }

    [Fact]
    public void Potongan_yang_sulit_dibaca_diambil_dari_selisih()
    {
        var h = PencocokHitungan.Cari([Skor((165000, 0))], Skor((150000, 0)), Skor((600, 0)));
        Assert.True(h.Cocok);
        Assert.Equal((-15000L, 150000L), (h.Potongan, h.Total));
    }

    [Fact]
    public void Potongan_yang_kabur_tidak_mengalahkan_harga_dan_total_yang_jelas()
    {
        // Tulisan potongannya tidak terbaca (600), kebetulan sedikit lebih mirip 4.000 daripada 14.000.
        var h = PencocokHitungan.Cari([Skor((314000, -0.5), (34000, -4))], Skor((300000, 0), (30000, -0.5)), Skor((600, 0), (4000, -3.5), (14000, -40)));
        Assert.Equal((-14000L, 300000L), (h.Potongan, h.Total));
    }

    [Fact]
    public void Selisih_tanpa_baris_potongan_tidak_dianggap_cocok() =>
        Assert.False(PencocokHitungan.Cari([Skor((165000, 0))], Skor((150000, 0)), null).Cocok);

    [Fact]
    public void Tanpa_baris_total_harga_dijumlahkan()
    {
        var h = PencocokHitungan.Cari([Skor((9000, 0)), Skor((4500, 0))], null, null);
        Assert.Equal((13500L, false), (h.Total, h.Cocok));
    }
}
