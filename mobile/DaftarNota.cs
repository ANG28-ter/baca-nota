using Android.Views;
using Android.Widget;
using BacaNota.Core;

namespace BacaNota.Ponsel;

public sealed class DaftarNota(MainActivity utama) : Layar(utama)
{
    /// <summary>Tetap berlaku setelah membuka satu nota lalu kembali, sampai aplikasi ditutup.</summary>
    public static SaringanNota Saringan { get; set; } = new();

    readonly List<Nota> semua = Layanan.Gudang.Daftar();
    readonly List<Kategori> kategori = Layanan.Gudang.DaftarKategori(true);
    ListView daftar = null!;
    TextView kosong = null!, hasil = null!, dipakai = null!;
    LinearLayout tombol = null!, ringkasan = null!;

    public override View Buat()
    {
        var akar = Ui.Tegak(Utama);
        var atas = Ui.Tegak(Utama);
        atas.SetPadding(Utama.Dp(16), Utama.Dp(16), Utama.Dp(16), Utama.Dp(8));
        var judul = Ui.Datar(Utama);
        judul.AddView(Ui.Teks(Utama, "Nota", 24, Ui.Tinta, true), Ui.Tata(0, Ui.Pas, bobot: 1));
        judul.AddView(Ui.Tautan(Utama, "Pilih foto", Utama.PilihFoto));
        atas.AddView(judul);

        var kotak = Ui.Isian(Utama, "Cari toko atau barang");
        kotak.Hint = "Cari toko atau barang";
        kotak.SetSingleLine(true);
        kotak.ImeOptions = Android.Views.InputMethods.ImeAction.Search;
        kotak.Text = Saringan.Cari;
        kotak.AfterTextChanged += (_, _) => { Saringan = Saringan with { Cari = kotak.Text }; Muat(); };
        atas.AddView(kotak, Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(4)));
        tombol = Ui.Datar(Utama);
        atas.AddView(tombol, Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(8)));
        ringkasan = Ui.Datar(Utama);
        dipakai = Ui.Teks(Utama, "", 14, Ui.Tinta);
        ringkasan.AddView(dipakai, Ui.Tata(0, Ui.Pas, bobot: 1, kanan: Utama.Dp(12)));
        ringkasan.AddView(Ui.Tautan(Utama, "Kosongkan", () => { Saringan = new() { Cari = Saringan.Cari }; Muat(); }));
        atas.AddView(ringkasan);
        hasil = Ui.Teks(Utama, "", 14, Ui.Pudar);
        atas.AddView(hasil, Ui.Tata(Ui.Pas, Ui.Pas, Utama.Dp(8)));
        akar.AddView(atas);

        daftar = new ListView(Utama) { Divider = null };
        daftar.SetBackgroundColor(Ui.Kertas);
        kosong = Ui.Teks(Utama, "", 16, Ui.Pudar);
        kosong.SetPadding(Utama.Dp(16), Utama.Dp(8), Utama.Dp(16), 0);
        akar.AddView(kosong);
        akar.AddView(daftar, Ui.Tata(Ui.Penuh, 0, bobot: 1));
        Muat();
        return akar;
    }

    void Muat()
    {
        var s = Saringan;
        var nota = s.Terapkan(semua);
        // Hitungannya mengikuti saringan lain, supaya angka di tombol sama dengan yang muncul setelah diketuk.
        int belum = (s with { Selesai = false }).Terapkan(semua).Count;
        tombol.RemoveAllViews();
        tombol.AddView(Ui.Tombol(Utama, s.Aktif > 0 ? $"Saring ({s.Aktif})" : "Saring", s.Aktif > 0, () => Utama.Buka(new LayarSaringan(Utama))), Ui.Tata(Ui.Pas, Utama.Dp(48), kanan: Utama.Dp(8)));
        tombol.AddView(Ui.Tombol(Utama, $"Belum selesai ({belum})", s.Selesai == false, () => { Saringan = s with { Selesai = s.Selesai == false ? null : false }; Muat(); }), Ui.Tata(Ui.Pas, Utama.Dp(48)));
        dipakai.Text = LayarSaringan.Ringkasan(s, kategori);
        ringkasan.Visibility = dipakai.Text?.Length > 0 ? ViewStates.Visible : ViewStates.Gone;
        long pajak = nota.Sum(n => n.Pajak);
        hasil.Text = $"{nota.Count} nota, jumlah {Ui.Rp(nota.Sum(n => n.Total ?? 0))}" + (pajak != 0 ? $", pajak {Ui.Rp(pajak)}" : "");
        hasil.Visibility = nota.Count == 0 ? ViewStates.Gone : ViewStates.Visible;
        daftar.Adapter = new Isi(Utama, nota);
        kosong.Text = semua.Count == 0 ? "Belum ada nota. Potret nota belanja pertama Anda." : "Tidak ada nota yang cocok. Kurangi saringan atau ubah kata pencariannya.";
        kosong.Visibility = nota.Count == 0 ? ViewStates.Visible : ViewStates.Gone;
        daftar.Visibility = nota.Count == 0 ? ViewStates.Gone : ViewStates.Visible;
    }

    sealed class Isi(MainActivity utama, List<Nota> nota) : BaseAdapter<Nota>
    {
        public override Nota this[int p] => nota[p];
        public override int Count => nota.Count;
        public override long GetItemId(int p) => nota[p].Id;
        public override View GetView(int p, View? lama, ViewGroup? induk) => Baris(utama, nota[p]);
    }

    /// <summary>Satu nota: toko dan tanggal di kiri, total di kanan. Dipakai juga di Beranda.</summary>
    public static View Baris(MainActivity utama, Nota n)
    {
        var luar = Ui.Tegak(utama);
        var baris = Ui.Datar(utama);
        baris.SetPadding(utama.Dp(16), utama.Dp(12), utama.Dp(16), utama.Dp(12));
        var kiri = Ui.Tegak(utama);
        kiri.AddView(Ui.Teks(utama, n.NamaToko.Length > 0 ? n.NamaToko : n.Status == StatusNota.Baru ? "Foto belum diperiksa" : "Tanpa nama toko", 16, Ui.Tinta));
        var waktu = n.Tanggal is { } t ? Ui.Tanggal(t) : $"Difoto {n.WaktuDibuat.ToString("d MMMM, HH.mm", Angka.Indonesia)}";
        kiri.AddView(Ui.Teks(utama, n.Item.Count > 0 ? $"{waktu}, {n.Item.Count} barang" : waktu, 14, Ui.Pudar), Ui.Tata(Ui.Pas, Ui.Pas, utama.Dp(2)));
        if (n.Status != StatusNota.Selesai)
        {
            var tanda = Ui.Teks(utama, n.Status == StatusNota.Baru ? "Belum diperiksa" : "Total belum cocok", 13, Ui.Tinta);
            tanda.SetBackgroundColor(Ui.Kuning);
            tanda.SetPadding(utama.Dp(6), utama.Dp(2), utama.Dp(6), utama.Dp(2));
            kiri.AddView(tanda, Ui.Tata(Ui.Pas, Ui.Pas, utama.Dp(6)));
        }
        baris.AddView(kiri, Ui.Tata(0, Ui.Pas, bobot: 1, kanan: utama.Dp(12)));
        if (n.Total is { } total) baris.AddView(Ui.Teks(utama, Angka.Rupiah(total), 16, Ui.Tinta, true));
        baris.DapatDisentuh(() => utama.Buka(new PeriksaNota(utama, n)));
        luar.AddView(baris);
        luar.AddView(Ui.Pembatas(utama, Ui.Meja), Ui.Tata(Ui.Penuh, utama.Dp(1)));
        return luar;
    }
}
