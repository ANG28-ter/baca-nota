namespace BacaNota.Core;

/// <summary>Menyusun kotak teks OCR menjadi baris nota, dengan mengikuti kemiringan teks.</summary>
public static class PenyusunBaris
{
    /// <summary>Banyaknya kotak terdekat yang menentukan kemiringan di satu ketinggian. Cukup banyak untuk meredam salah ukur, cukup sedikit untuk mengikuti lengkungan kertas.</summary>
    const int Tetangga = 7;

    public static List<Baris> Susun(IEnumerable<KotakTeks> kotak)
    {
        var semua = kotak.Where(k => k.Teks.Trim().Length > 0).ToList();
        if (semua.Count == 0) return [];

        // Kotak lebar mengukur kemiringan paling teliti, jadi yang dipakai hanya separuh kotak terlebar.
        var lebar = semua.OrderByDescending(k => k.X1 - k.X0).Take((semua.Count + 1) / 2).ToList();
        double rata = Median(lebar.Select(k => k.Kemiringan));
        var (baris, geser) = Kelompokkan(semua, _ => rata);

        // Kertas yang melengkung miringnya berbeda di atas dan di bawah. Kemiringan setempat lebih mudah terganggu kotak yang salah ukur,
        // jadi hanya dipakai kalau menyatukan lebih banyak potongan, atau sama banyak tetapi jelas lebih pas.
        var setempat = semua.Distinct().ToDictionary(k => k, k => MiringSetempat(lebar, k.Y));
        var (lengkung, geserLengkung) = Kelompokkan(semua, k => setempat[k]);
        bool pakai = lengkung.Count < baris.Count || lengkung.Count == baris.Count && geserLengkung < 0.8 * geser;
        double poros = (semua.Min(k => k.X0) + semua.Max(k => k.X1)) / 2;
        Func<KotakTeks, double> miring = pakai ? k => setempat[k] : _ => rata;
        return (pakai ? lengkung : baris).OrderBy(b => b.Average(k => k.Y - miring(k) * (Tengah(k) - poros))).Select(b => new Baris(b)).ToList();
    }

    /// <returns>Baris, dan jumlah selisih tinggi antara kotak dan perkiraan letaknya.</returns>
    static (List<List<KotakTeks>> Baris, double Geser) Kelompokkan(List<KotakTeks> semua, Func<KotakTeks, double> miring)
    {
        var baris = new List<List<KotakTeks>>();
        double geser = 0;
        foreach (var k in semua.OrderBy(k => k.X0))
        {
            List<KotakTeks>? terbaik = null;
            double jarakTerbaik = double.MaxValue;
            foreach (var b in baris)
            {
                var kiri = b[^1];
                if (k.X0 < kiri.X0 + (kiri.X1 - kiri.X0) * 0.5) continue; // bertumpuk, pasti baris lain
                double yPerkiraan = kiri.Y + miring(kiri) * (Tengah(k) - Tengah(kiri));
                double jarak = Math.Abs(k.Y - yPerkiraan) / Math.Min(k.Tinggi, kiri.Tinggi);
                if (jarak < 0.6 && jarak < jarakTerbaik) { terbaik = b; jarakTerbaik = jarak; }
            }
            if (terbaik is null) baris.Add([k]);
            else { terbaik.Add(k); geser += jarakTerbaik; }
        }
        return (baris, geser);
    }

    /// <summary>Kemiringan di ketinggian y menurut garis lurus lewat kotak lebar di sekitarnya, dengan median supaya tahan salah ukur.</summary>
    static double MiringSetempat(List<KotakTeks> lebar, double y)
    {
        var dekat = lebar.OrderBy(k => Math.Abs(k.Y - y)).Take(Tetangga).ToList();
        double laju = Median(from a in dekat from b in dekat where b.Y - a.Y > a.Tinggi select (b.Kemiringan - a.Kemiringan) / (b.Y - a.Y));
        return Median(dekat.Select(k => k.Kemiringan - laju * (k.Y - y)));
    }

    static double Median(IEnumerable<double> nilai)
    {
        var urut = nilai.Order().ToList();
        return urut.Count == 0 ? 0 : urut[urut.Count / 2];
    }

    static double Tengah(KotakTeks k) => (k.X0 + k.X1) / 2;
}
