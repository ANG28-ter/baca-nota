namespace BacaNota.Core;

/// <summary>Menyusun kotak teks OCR menjadi baris nota, dengan mengikuti kemiringan teks.</summary>
public static class PenyusunBaris
{
    public static List<Baris> Susun(IEnumerable<KotakTeks> kotak)
    {
        var semua = kotak.Where(k => k.Teks.Trim().Length > 0).ToList();
        if (semua.Count == 0) return [];

        // Kotak lebar mengukur kemiringan paling teliti, jadi median diambil dari separuh kotak terlebar.
        var miring = semua.OrderByDescending(k => k.X1 - k.X0).Take((semua.Count + 1) / 2).Select(k => k.Kemiringan).Order().ToList();
        double kemiringan = miring[miring.Count / 2];

        var baris = new List<List<KotakTeks>>();
        foreach (var k in semua.OrderBy(k => k.X0))
        {
            List<KotakTeks>? terbaik = null;
            double jarakTerbaik = double.MaxValue;
            foreach (var b in baris)
            {
                var kiri = b[^1];
                if (k.X0 < kiri.X0 + (kiri.X1 - kiri.X0) * 0.5) continue; // bertumpuk, pasti baris lain
                double yPerkiraan = kiri.Y + kemiringan * (Tengah(k) - Tengah(kiri));
                double jarak = Math.Abs(k.Y - yPerkiraan) / Math.Min(k.Tinggi, kiri.Tinggi);
                if (jarak < 0.6 && jarak < jarakTerbaik) { terbaik = b; jarakTerbaik = jarak; }
            }
            if (terbaik is null) baris.Add([k]); else terbaik.Add(k);
        }
        return baris.OrderBy(b => b.Average(k => k.Y - kemiringan * Tengah(k))).Select(b => new Baris(b)).ToList();
    }

    static double Tengah(KotakTeks k) => (k.X0 + k.X1) / 2;
}
