#if UJI
using Android.Content;
using Android.Util;
using BacaNota.Core;

namespace BacaNota.Ponsel;

/// <summary>Kait pengujian lewat adb. Hanya ikut di paket emulator, tidak ada di paket untuk HP.</summary>
public partial class MainActivity
{
    protected override void OnNewIntent(Intent? i)
    {
        base.OnNewIntent(i);
        Uji(i);
    }

    void Uji(Intent? i)
    {
        if (i?.GetStringExtra("foto") is { } f) Buka(new PeriksaNota(this, () => Path.Combine(FilesDir!.AbsolutePath, f)));
        if (i?.GetBooleanExtra("contoh", false) == true && Layanan.Gudang.Daftar().Count == 0) { IsiContoh(); Buka(new Beranda(this)); }
        if (i?.GetStringExtra("folder") is { } d) Task.Run(() => BacaFolder(Path.Combine(FilesDir!.AbsolutePath, d)));
    }

    static void IsiContoh()
    {
        var acak = new Random(7);
        var kategori = Layanan.Gudang.DaftarKategori();
        (string Toko, string Barang, int Kategori)[] contoh = [("Pasar Sayur Bu Rini", "Cabai merah", 0), ("Toko Plastik Jaya", "Gelas plastik", 3), ("Agen Gas Makmur", "Gas 3 kg", 4), ("Grosir Sembako Sari", "Minyak goreng", 1), ("Depot Es Segar", "Es kristal", 2)];
        for (int h = 56; h >= 0; h -= 2)
        {
            var (toko, barang, k) = contoh[acak.Next(contoh.Length)];
            long harga = acak.Next(8, 60) * 1000, n = acak.Next(1, 7);
            bool salah = h == 4;
            Layanan.Gudang.Simpan(new Nota { Tanggal = Layanan.HariIni.AddDays(-h), NamaToko = toko, Total = harga * n + 15000 + (salah ? 5000 : 0), Pajak = h % 6 == 0 ? harga * n / 10 : 0, PajakTermasuk = true, Bayar = harga * n + 20000, Kembali = 5000, Status = salah ? StatusNota.PerluReview : StatusNota.Selesai,
                Item = [new() { Nama = barang, Jumlah = n, HargaSatuan = harga, Subtotal = harga * n, KategoriId = kategori[k].Id }, new() { Nama = "Kantong plastik", Jumlah = 1, HargaSatuan = 15000, Subtotal = 15000, KategoriId = kategori[3].Id }] }, []);
        }
    }

    void BacaFolder(string akar)
    {
        using var ke = new StreamWriter(Path.Combine(akar, "hasil.txt"));
        try
        {
            Layanan.SiapkanModel(this);
            Layanan.Panaskan();
            foreach (var f in Directory.GetFiles(akar, "*.jpg").Order())
            {
                using var foto = Foto.Muat(f);
                var b = Layanan.BacaFoto(foto);
                var h = b.Hasil;
                // Format yang sama dengan alat uji di PC, supaya bisa dibandingkan baris demi baris.
                ke.WriteLine($"{Path.GetFileName(f)} [{b.Milidetik} ms] {h.Tanggal:dd/MM/yyyy}{(h.RaguTanggal ? "?" : "")} | {h.NamaToko ?? "-"}{(h.RaguToko ? "?" : "")} | {string.Join(" ; ", h.Item.Select(i => $"{i.Jumlah}x {i.Nama} = {i.Subtotal}{(i.Ragu ? "?" : "")}"))} | sesuai {h.Penyesuaian} total {h.Total}{(h.RaguTotal ? "?" : "")}{(h.TotalDihitung ? " (dijumlahkan)" : "")}");
                ke.Flush();
            }
            ke.WriteLine("SELESAI");
        }
        catch (Exception e) { Log.Error("BacaNota", e.ToString()); ke.WriteLine(e); }
    }
}
#endif
