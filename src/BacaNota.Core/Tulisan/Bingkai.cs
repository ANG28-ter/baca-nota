namespace BacaNota.Core;

/// <summary>Daftar huruf yang dikenal satu model pengenal. Nomor 0 berarti kosong (tidak ada huruf di bingkai itu).</summary>
public sealed class Abjad
{
    readonly Dictionary<char, int> nomor = [];

    public Abjad(IReadOnlyList<string> huruf, int? jumlah = null)
    {
        for (int i = 0; i < huruf.Count; i++) if (huruf[i].Length == 1) nomor.TryAdd(huruf[i][0], i + 1);
        Jumlah = jumlah ?? huruf.Count + 1;
        if (Jumlah == huruf.Count + 2) nomor.TryAdd(' ', Jumlah - 1); // PaddleOCR menaruh spasi di paling belakang
        Huruf = ["", .. huruf, .. Enumerable.Repeat(" ", Math.Max(0, Jumlah - huruf.Count - 1))];
    }

    public int Jumlah { get; }
    public IReadOnlyList<string> Huruf { get; }
    public int Nomor(char c) => nomor.GetValueOrDefault(c, -1);
    public int[] Kelompok(string s) => [.. s.Select(Nomor).Where(i => i >= 0).Distinct()];
}

/// <summary>
/// Keluaran mentah model pengenal untuk satu potongan gambar: peluang tiap huruf di tiap bingkai waktu, dari kiri ke kanan.
/// Teks biasa hanya memakai huruf terkuat; di sini semua peluang disimpan supaya kemungkinan lain bisa ditimbang.
/// </summary>
public sealed record Bingkai(float[] P, int Waktu, Abjad Abjad)
{
    public float Peluang(int t, int huruf) => P[t * Abjad.Jumlah + huruf];
    public double Peluang(int t, int[] kelompok)
    {
        double j = 0;
        foreach (int k in kelompok) j += P[t * Abjad.Jumlah + k];
        return j;
    }

    /// <summary>Teks dari huruf terkuat di tiap bingkai, dan rata-rata keyakinannya.</summary>
    public (string Teks, double Yakin) Terkuat()
    {
        var teks = new System.Text.StringBuilder();
        double jumlah = 0;
        int n = 0, lalu = -1;
        for (int t = 0; t < Waktu; t++)
        {
            var baris = P.AsSpan(t * Abjad.Jumlah, Abjad.Jumlah);
            int c = System.Numerics.Tensors.TensorPrimitives.IndexOfMax(baris);
            if (c != 0 && c != lalu) { teks.Append(Abjad.Huruf[c]); jumlah += baris[c]; n++; }
            lalu = c;
        }
        return (teks.ToString().Trim(), n == 0 ? 0 : jumlah / n);
    }

    /// <summary>Rentang bingkai yang berisi tulisan, ditambah satu bingkai di tiap sisi.</summary>
    public (int Awal, int Akhir) Isi()
    {
        int a = 0, b = Waktu - 1;
        while (a <= b && Peluang(a, 0) >= 0.98f) a++;
        while (b >= a && Peluang(b, 0) >= 0.98f) b--;
        return a > b ? (0, 0) : (Math.Max(0, a - 1), Math.Min(Waktu, b + 2));
    }
}

/// <summary>Penjumlahan jalur CTC: peluang model menuliskan satu urutan, dari semua cara menempatkannya di bingkai.</summary>
static class Ctc
{
    public const double Terkecil = 1e-300;

    /// <summary>Menyamakan bingkai ke nilai terbesarnya supaya hasil kali tidak habis. Mengembalikan log faktor yang dikeluarkan.</summary>
    public static double Ratakan(double[,] e)
    {
        double log = 0;
        for (int t = 0; t < e.GetLength(0); t++)
        {
            double m = 0;
            for (int s = 0; s < e.GetLength(1); s++) m = Math.Max(m, e[t, s]);
            if (m <= 0) continue;
            for (int s = 0; s < e.GetLength(1); s++) e[t, s] /= m;
            log += Math.Log(m);
        }
        return log;
    }

    /// <param name="mulai">Kalau diisi: peluang jalur yang simbol terakhirnya sedang ditulis, untuk tiap bingkai.</param>
    public static double Jumlahkan(double[,] e, ReadOnlySpan<int> urutan, double[]? mulai = null)
    {
        int n = urutan.Length, waktu = e.GetLength(0);
        Span<double> huruf = stackalloc double[n], kosong = stackalloc double[n + 1];
        huruf.Clear(); kosong.Clear();
        for (int t = 0; t < waktu; t++)
        {
            for (int i = n - 1; i >= 0; i--)
            {
                double masuk = i == 0 ? (t == 0 ? 1 : kosong[0]) : kosong[i] + (urutan[i] != urutan[i - 1] ? huruf[i - 1] : 0);
                kosong[i + 1] = e[t, 0] * (kosong[i + 1] + huruf[i]);
                huruf[i] = e[t, urutan[i]] * (huruf[i] + masuk);
            }
            kosong[0] = e[t, 0] * (t == 0 ? 1 : kosong[0]);
            if (mulai is not null) mulai[t] = huruf[n - 1];
        }
        return huruf[n - 1] + kosong[n];
    }
}
