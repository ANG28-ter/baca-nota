namespace BacaNota.Core;

public enum Tingkat
{
    /// <summary>Nota tidak boleh disimpan.</summary>
    Blokir,
    /// <summary>Boleh disimpan setelah pengguna memastikan.</summary>
    Konfirmasi,
    /// <summary>Boleh disimpan, tetapi berstatus perlu review.</summary>
    Review,
}

public sealed record Masalah(Tingkat Tingkat, string Pesan);

public static class Validasi
{
    public static List<Masalah> Periksa(Nota nota, DateOnly hariIni, long toleransi)
    {
        var masalah = new List<Masalah>();
        void Tambah(Tingkat t, string pesan) => masalah.Add(new(t, pesan));

        if (nota.Tanggal is not { } tanggal) Tambah(Tingkat.Blokir, "Isi tanggal nota.");
        else if (tanggal > hariIni) Tambah(Tingkat.Blokir, "Tanggal nota ada di masa depan. Periksa lagi tanggalnya.");
        else if (tanggal < hariIni.AddYears(-2)) Tambah(Tingkat.Konfirmasi, $"Tanggal nota ({tanggal.ToString("d MMMM yyyy", Angka.Indonesia)}) lebih dari 2 tahun lalu.");

        for (int i = 0; i < nota.Item.Count; i++)
        {
            var item = nota.Item[i];
            var sebut = string.IsNullOrWhiteSpace(item.Nama) ? $"Item ke-{i + 1}" : $"\"{item.Nama}\"";
            if (string.IsNullOrWhiteSpace(item.Nama)) Tambah(Tingkat.Blokir, $"{sebut} belum punya nama barang.");
            if (item.Jumlah <= 0) Tambah(Tingkat.Blokir, $"{sebut}: banyaknya harus lebih dari nol.");
            if (item.HargaSatuan <= 0 || item.Subtotal <= 0) Tambah(Tingkat.Blokir, $"{sebut}: harga harus lebih dari nol.");
        }

        if (nota.Total is not > 0) Tambah(Tingkat.Blokir, "Isi total yang tertulis di nota.");
        else if (Math.Abs(nota.Total.Value - nota.JumlahHitungan) > toleransi)
            Tambah(Tingkat.Review, $"Total nota Rp {Angka.Rupiah(nota.Total.Value)}, tetapi jumlah itemnya Rp {Angka.Rupiah(nota.JumlahHitungan)}.");
        return masalah;
    }
}
