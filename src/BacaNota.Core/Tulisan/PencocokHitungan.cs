namespace BacaNota.Core;

public sealed record HasilHitungan(long[] Harga, long Potongan, long Total, bool Cocok, double Nilai);

/// <summary>Memilih harga barang, potongan, dan total sekaligus, supaya hitungannya cocok. Satu angka yang kabur bisa ditolong angka lainnya.</summary>
public static class PencocokHitungan
{
    const int Calon = 60, Simpan = 400;
    /// <summary>Hitungan yang cocok tetapi sejauh ini dari tulisannya hanya kebetulan.</summary>
    const double PalingJauh = -25;

    /// <param name="barang">Nilai tiap harga (lihat <see cref="PenilaiHarga"/>) untuk setiap barang.</param>
    /// <param name="total">Null kalau nota tidak memuat baris total.</param>
    /// <param name="potongan">Null kalau tidak ada tulisan potongan di antara barang dan total.</param>
    public static HasilHitungan Cari(IReadOnlyList<double[]> barang, double[]? total, double[]? potongan)
    {
        var jumlah = new List<(long Jumlah, double Nilai, long[] Harga)> { (0, 0, []) };
        foreach (var b in barang)
        {
            var baru = new Dictionary<long, (double Nilai, long[] Harga)>();
            foreach (var (j, n, h) in jumlah)
                foreach (var (harga, s) in PenilaiHarga.Terbaik(b, Calon))
                    if (!baru.TryGetValue(j + harga, out var ada) || ada.Nilai < n + s) baru[j + harga] = (n + s, [.. h, harga]);
            jumlah = [.. baru.OrderByDescending(x => x.Value.Nilai).Take(Simpan).Select(x => (x.Key, x.Value.Nilai, x.Value.Harga))];
        }
        var teratas = jumlah[0];
        if (total is null) return new(teratas.Harga, 0, teratas.Jumlah, false, teratas.Nilai);

        double maksPotongan = potongan?.Max() ?? 0;
        HasilHitungan? terbaik = null;
        var calonTotal = PenilaiHarga.Terbaik(total, Calon);
        foreach (var (j, n, h) in jumlah)
            foreach (var (t, s) in calonTotal)
            {
                long d = j - t;
                double nilai;
                if (d == 0) nilai = n + s - (potongan is null ? 0 : 4); // ada tulisan potongan, jadi selisih nol kurang wajar
                else if (potongan is not null && d > 0 && d < j * 0.6 && d % 500 == 0 && PenilaiHarga.Indeks(d) is >= 0 and var i)
                    // Potongan biasanya ditulis paling kecil dan paling kabur, jadi tulisannya hanya memberi sedikit suara.
                    nilai = n + s + Math.Max(-3, 0.35 * (potongan[i] - maksPotongan)) - (d % 1000 == 0 ? 0 : 1);
                else continue;
                if (nilai > (terbaik?.Nilai ?? PalingJauh)) terbaik = new(h, -d, t, true, nilai);
            }
        return terbaik ?? new(teratas.Harga, 0, calonTotal[0].Harga, false, teratas.Nilai - 100);
    }
}
