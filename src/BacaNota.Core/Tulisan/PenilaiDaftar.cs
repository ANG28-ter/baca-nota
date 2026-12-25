namespace BacaNota.Core;

/// <summary>Menilai daftar jawaban yang mungkin (tanggal, tahun, ukuran ban, nama) terhadap tulisan.</summary>
public static class PenilaiDaftar
{
    static readonly Dictionary<char, string> Mirip = new()
    {
        ['0'] = "oOQDcCaeuUn6", ['1'] = "lIi|/tJ", ['2'] = "zZ", ['4'] = "yuA", ['5'] = "sS9", ['6'] = "bGc", ['7'] = "T?Y9", ['8'] = "B&", ['9'] = "gqy5",
    };
    const string MiripGaris = "17l|I(2)J-!f"; // garis miring tulisan tangan hampir selalu terbaca sebagai angka atau huruf tegak

    /// <summary>Calon terurut dari yang terbaik. Selisih adalah jarak log-peluang ke calon terbaik.</summary>
    public static List<(T Nilai, double Selisih)> Nilai<T>(IEnumerable<Bingkai> potongan, IReadOnlyList<(string Teks, T Nilai, double Bobot)> daftar) where T : notnull
    {
        char[] huruf = [.. daftar.SelectMany(d => d.Teks).Distinct()];
        var urutan = daftar.Select(d => d.Teks.Select(c => Array.IndexOf(huruf, c) + 1).ToArray()).ToArray();
        var total = new Dictionary<T, double>();
        foreach (var d in daftar) total[d.Nilai] = 0;
        foreach (var b in potongan)
        {
            var (awal, akhir) = b.Isi();
            if (akhir <= awal) continue;
            var e = Emisi(b, awal, akhir, huruf);
            Ctc.Ratakan(e);
            var satu = total.ToDictionary(x => x.Key, _ => 0.0);
            for (int i = 0; i < daftar.Count; i++) satu[daftar[i].Nilai] += Math.Exp(daftar[i].Bobot) * Ctc.Jumlahkan(e, urutan[i]);
            foreach (var (v, p) in satu) total[v] += Math.Log(Math.Max(p, Ctc.Terkecil));
        }
        double maks = total.Values.Max();
        return [.. total.OrderByDescending(x => x.Value).Select(x => (x.Key, x.Value - maks))];
    }

    static double[,] Emisi(Bingkai b, int awal, int akhir, char[] huruf)
    {
        var a = b.Abjad;
        var kelompok = huruf.Select(c => (Asli: a.Kelompok(c.ToString()), Mirip: a.Kelompok(c == '/' ? MiripGaris : Mirip.GetValueOrDefault(c, "")))).ToArray();
        int[] spasi = a.Kelompok(" ");
        var e = new double[akhir - awal, huruf.Length + 1];
        for (int t = awal; t < akhir; t++)
        {
            e[t - awal, 0] = 3e-4 + b.Peluang(t, 0);
            for (int i = 0; i < huruf.Length; i++)
                e[t - awal, i + 1] = 3e-4 + b.Peluang(t, kelompok[i].Asli) + (huruf[i] == '/' ? 0.7 : 0.35) * b.Peluang(t, kelompok[i].Mirip) + (huruf[i] == '/' ? 0.35 * b.Peluang(t, spasi) : 0);
        }
        return e;
    }

    /// <summary>Log-peluang satu teks persis seperti tertulis, dijumlahkan dari semua potongan.</summary>
    public static double NilaiTeks(IEnumerable<Bingkai> potongan, string teks)
    {
        char[] huruf = [.. teks.Distinct()];
        var urutan = teks.Select(c => Array.IndexOf(huruf, c) + 1).ToArray();
        double jumlah = 0;
        foreach (var b in potongan)
        {
            var nomor = huruf.Select(b.Abjad.Nomor).ToArray();
            if (nomor.Contains(-1)) { jumlah -= 60; continue; } // model ini tidak mengenal salah satu hurufnya
            var e = new double[b.Waktu, huruf.Length + 1];
            for (int t = 0; t < b.Waktu; t++)
            {
                e[t, 0] = 1e-4 + b.Peluang(t, 0);
                for (int i = 0; i < huruf.Length; i++) e[t, i + 1] = 1e-4 + b.Peluang(t, nomor[i]);
            }
            double log = Ctc.Ratakan(e);
            jumlah += log + Math.Log(Math.Max(Ctc.Jumlahkan(e, urutan), Ctc.Terkecil));
        }
        return jumlah;
    }

    /// <summary>Semua penulisan tanggal dari <paramref name="hariIni"/> sampai 400 hari ke belakang; makin lama makin kecil kemungkinannya. Tahun 0 berarti tidak tertulis.</summary>
    public static List<(string Teks, (int Hari, int Bulan, int Tahun) Nilai, double Bobot)> Tanggal(DateOnly hariIni)
    {
        var d = new List<(string, (int, int, int), double)>();
        for (int i = 0; i < 400; i++)
        {
            var t = hariIni.AddDays(-i);
            foreach (var h in new[] { $"{t.Day}", $"{t.Day:00}" }.Distinct())
                foreach (var b in new[] { $"{t.Month}", $"{t.Month:00}" }.Distinct())
                {
                    d.Add(($"{h}/{b}", (t.Day, t.Month, 0), -i / 200.0));
                    d.Add(($"{h}/{b}/{t.Year % 100:00}", (t.Day, t.Month, t.Year), -i / 200.0));
                    d.Add(($"{h}/{b}/{t.Year}", (t.Day, t.Month, t.Year), -i / 200.0));
                }
        }
        return d;
    }

    /// <summary>Tahun terakhir yang membuat tanggal itu tidak di masa depan.</summary>
    public static int TahunWajar(int hari, int bulan, DateOnly hariIni) => (bulan, hari).CompareTo((hariIni.Month, hariIni.Day)) <= 0 ? hariIni.Year : hariIni.Year - 1;

    static readonly HashSet<(int, int)> BanLazim = [(70, 90), (80, 90), (90, 90), (80, 80), (90, 80), (100, 80), (110, 70), (100, 90), (110, 80), (120, 70)];

    /// <summary>Ukuran ban motor. Garis miringnya hampir selalu terbaca sebagai angka: "80/90-17" menjadi "8019017".</summary>
    public static readonly IReadOnlyList<(string Teks, string Nilai, double Bobot)> UkuranBan =
        [.. from l in new[] { 50, 60, 70, 80, 90, 100, 110, 120, 130, 140 }
            from t in new[] { 60, 70, 80, 90, 100 }
            from p in new[] { 10, 12, 13, 14, 16, 17, 18 }
            select ($"{l}/{t}/{p}", $"{l}/{t}-{p}", BanLazim.Contains((l, t)) ? 0.0 : -2.0)];
}
