namespace BacaNota.Core;

/// <summary>
/// Menilai semua harga dari Rp 500 sampai Rp 999.900 terhadap satu tulisan, bukan hanya menerima teks yang paling mungkin.
/// Harga tulisan tangan sering terbaca "22.80" atau "Ep.5-000"; peluang tiap digit di keluaran model tetap menyimpan jawaban
/// yang benar, dan hitungan nota bisa memilih di antara beberapa calon.
/// </summary>
/// <remarks>
/// Menilai hampir 10.000 harga satu per satu butuh beberapa detik. Di sini bagian ribuan dihitung maju, tiga digit belakang
/// dihitung mundur, lalu keduanya digabung di tiap bingkai. Hasilnya sama, dan selesai dalam milidetik.
/// </remarks>
public static class PenilaiHarga
{
    /// <summary>Banyaknya simbol: 0 kosong, 1-10 digit, 11 pemisah ribuan, 12 awalan rupiah.</summary>
    public const int Simbol = 13;
    public const int Banyak = 9995;
    const int Pemisah = 11, Awalan = 12;

    // Huruf yang bentuknya mirip digit di tulisan tangan ikut dihitung dengan bobot lebih kecil.
    static readonly string[] MiripDigit = ["oOQDcCaeuUn6", "lIi|/tJ", "zZ?", "", "yuA", "sS", "bGc", "T?Y", "B&", "gqy"];
    const double BobotMirip = 0.35;

    static readonly double TanpaPemisah = Math.Exp(-1), KurangNol = Math.Exp(-2.5), BerawalanRupiah = Math.Exp(-0.7);
    static readonly double[] Kebiasaan = [.. Enumerable.Range(0, Banyak).Select(i => (Harga(i) % 1000 == 0 ? 0 : Harga(i) % 500 == 0 ? -1.0 : -2.0) - (Harga(i) < 1000 ? 2 : 0))];

    public static long Harga(int indeks) => 500 + 100L * indeks;
    public static int Indeks(long harga) => harga >= 500 && harga % 100 == 0 && harga <= Harga(Banyak - 1) ? (int)(harga / 100 - 5) : -1;

    /// <summary>Jumlah log-peluang tiap harga dari beberapa potongan gambar atau model, ditambah kebiasaan harga bulat.</summary>
    public static double[] Nilai(IEnumerable<Bingkai> potongan)
    {
        var total = (double[])Kebiasaan.Clone();
        foreach (var b in potongan)
        {
            var (awal, akhir) = b.Isi();
            if (akhir <= awal) continue;
            var s = Nilai(Emisi(b, awal, akhir));
            for (int i = 0; i < Banyak; i++) total[i] += s[i];
        }
        return total;
    }

    public static List<(long Harga, double Selisih)> Terbaik(double[] nilai, int banyak)
    {
        var urut = Enumerable.Range(0, nilai.Length).OrderByDescending(i => nilai[i]).Take(banyak).ToList();
        return [.. urut.Select(i => (Harga(i), nilai[i] - nilai[urut[0]]))];
    }

    static double[,] Emisi(Bingkai b, int awal, int akhir)
    {
        var a = b.Abjad;
        int[] hiasan = a.Kelompok("RpPxXEkKfF$~_*="), pemisah = a.Kelompok(".,-·:' "), awalan = a.Kelompok("RrEFKSLMXPpfkA$xH"), angka = a.Kelompok("0123456789");
        var mirip = MiripDigit.Select(a.Kelompok).ToArray();
        var digit = Enumerable.Range(0, 10).Select(d => a.Kelompok(d.ToString())).ToArray();
        var e = new double[akhir - awal, Simbol];
        for (int t = awal; t < akhir; t++)
        {
            int u = t - awal;
            const double lantai = 2e-4;
            e[u, 0] = lantai + b.Peluang(t, 0) + b.Peluang(t, hiasan);
            for (int d = 0; d < 10; d++) e[u, d + 1] = lantai + b.Peluang(t, digit[d]) + BobotMirip * b.Peluang(t, mirip[d]);
            e[u, Pemisah] = lantai + b.Peluang(t, pemisah);
            e[u, Awalan] = lantai + b.Peluang(t, awalan) + 0.3 * b.Peluang(t, angka); // "Rp." kadang terbaca "2p."
        }
        return e;
    }

    /// <summary>Log-peluang tiap harga dari peluang simbol per bingkai.</summary>
    public static double[] Nilai(double[,] emisi)
    {
        var e = (double[,])emisi.Clone();
        double log = Ctc.Ratakan(e);
        int waktu = e.GetLength(0);
        var balik = new double[waktu, Simbol];
        for (int t = 0; t < waktu; t++) for (int s = 0; s < Simbol; s++) balik[waktu - 1 - t, s] = e[t, s];

        // Mundur: peluang sisa bingkai mulai t menulis ".r00", "r00", dan bentuk yang kurang satu nol.
        var bertitik = new double[waktu, 10];
        var polos = new double[waktu, 10];
        var polosKurang = new double[waktu, 10]; // "21200" untuk 212.000; tidak berlaku untuk "700", yang memang tujuh ratus
        var ratusan = new double[waktu, 10];
        var mulai = new double[waktu];
        for (int r = 0; r < 10; r++)
        {
            void Tambah(double[,] ke, double bobot, params ReadOnlySpan<int> urutan)
            {
                Ctc.Jumlahkan(balik, urutan, mulai);
                for (int t = 0; t < waktu; t++) ke[t, r] += bobot * mulai[waktu - 1 - t];
            }
            Tambah(ratusan, 1, 1, 1, r + 1);
            Tambah(polos, 1, 1, 1, r + 1);
            Tambah(polosKurang, KurangNol, 1, r + 1);
            Tambah(bertitik, 1, 1, 1, r + 1, Pemisah);
            Tambah(bertitik, KurangNol, 1, r + 1, Pemisah);
        }

        // Maju: pohon digit 1-999. Induk n adalah n / 10, jadi memperbarui dari belakang masih memakai nilai bingkai sebelumnya.
        var hasil = new double[1000 * 10];
        double[] huruf = new double[1000], kosong = new double[1000];
        Span<double> h = stackalloc double[6], k = stackalloc double[6]; // awalan R . dan R R .
        h.Clear(); k.Clear();
        double hampa = 1; // semua bingkai sejauh ini kosong
        for (int t = 0; t < waktu; t++)
        {
            if (t > 0)
            {
                for (int n = 0; n < 1000; n++)
                {
                    double b = n == 0 ? 0 : kosong[n], a = n == 0 ? 0 : huruf[n], ab = a + b;
                    if (ab <= 0) continue;
                    int akhir = n % 10, dasar = n * 10;
                    for (int r = 0; r < 10; r++)
                        hasil[dasar + r] += ab * bertitik[t, r] + TanpaPemisah * (n < 10 ? polos[t, r] : polos[t, r] + polosKurang[t, r]) * (akhir == r ? b : ab);
                }
            }
            for (int r = 5; r < 10; r++) hasil[r] += hampa * ratusan[t, r]; // di bawah Rp 1.000

            double gerbang = hampa + BerawalanRupiah * (h[1] + k[1] + h[4] + k[4]);
            for (int n = 999; n >= 1; n--)
            {
                int d = n % 10, induk = n / 10;
                double masuk = induk == 0 ? gerbang : kosong[induk] + (induk % 10 != d ? huruf[induk] : 0);
                kosong[n] = e[t, 0] * (kosong[n] + huruf[n]);
                huruf[n] = e[t, d + 1] * (huruf[n] + masuk);
            }
            Maju(h, k, 0, [Awalan, Pemisah], hampa, e, t);
            Maju(h, k, 2, [Awalan, Awalan, Pemisah], hampa, e, t);
            hampa *= e[t, 0];
        }
        var nilai = new double[Banyak];
        for (int i = 0; i < Banyak; i++) nilai[i] = Math.Log(Math.Max(hasil[i + 5], Ctc.Terkecil)) + log;
        return nilai;
    }

    static void Maju(Span<double> h, Span<double> k, int dari, ReadOnlySpan<int> urutan, double hampa, double[,] e, int t)
    {
        for (int i = urutan.Length - 1; i >= 0; i--)
        {
            double masuk = i == 0 ? hampa : k[dari + i - 1] + (urutan[i] != urutan[i - 1] ? h[dari + i - 1] : 0);
            k[dari + i] = e[t, 0] * (k[dari + i] + h[dari + i]);
            h[dari + i] = e[t, urutan[i]] * (h[dari + i] + masuk);
        }
    }
}
