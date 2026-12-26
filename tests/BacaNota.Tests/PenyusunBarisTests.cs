public class PenyusunBarisTests
{
    static KotakTeks K(string t, double x0, double x1, double y, double miring = 0) => new(t, x0, x1, y, 20, miring, 0.9);

    [Fact]
    public void Kotak_sebaris_digabung_urut_kiri_ke_kanan()
    {
        var b = PenyusunBaris.Susun([K("25.000", 300, 360, 102), K("Nasi", 10, 80, 100), K("Teh", 10, 60, 130), K("5.000", 300, 350, 131)]);
        Assert.Equal(["Nasi 25.000", "Teh 5.000"], b.Select(x => x.Teks));
    }

    [Fact]
    public void Foto_miring_tetap_menyatukan_nama_dan_harga()
    {
        // Kemiringan 0,1: harga di x=330 berada 32 px lebih rendah daripada namanya, setinggi baris berikutnya.
        var b = PenyusunBaris.Susun([
            K("Nasi", 10, 80, 100, 0.1), K("25.000", 300, 360, 129, 0.1),
            K("Teh", 10, 60, 130, 0.1), K("5.000", 300, 350, 159, 0.1)]);
        Assert.Equal(["Nasi 25.000", "Teh 5.000"], b.Select(x => x.Teks));
    }

    [Fact]
    public void Kertas_melengkung_yang_miringnya_berubah_dari_atas_ke_bawah()
    {
        // Miring -0,18 di atas dan hampir datar di bawah, seperti struk yang ujungnya terangkat.
        var kotak = new List<KotakTeks>();
        for (int i = 0; i < 12; i++)
        {
            double y = 100 + 34 * i, m = -0.18 + 0.015 * i;
            kotak.Add(K($"BARANG NOMOR {(char)('A' + i)}", 40, 460, y, m));
            kotak.Add(K($"{i + 1}.000", 560, 660, y + m * (610 - 250), m));
        }
        Assert.Equal(Enumerable.Range(0, 12).Select(i => $"BARANG NOMOR {(char)('A' + i)} {i + 1}.000"), PenyusunBaris.Susun(kotak).Select(x => x.Teks));
    }
}
