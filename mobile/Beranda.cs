using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using BacaNota.Core;

namespace BacaNota.Ponsel;

/// <summary>Pengeluaran per minggu: totalnya, grafik delapan minggu, rincian kategori, dan nota terakhir.</summary>
public sealed class Beranda(MainActivity utama, DateOnly? minggu = null) : Layar(utama)
{
    const int BanyakMinggu = 8;
    static DateOnly MingguIni => GudangData.Senin(Layanan.HariIni);
    DateOnly pilihan = minggu ?? MingguIni, ujung = MingguIni;
    LinearLayout isi = null!;

    public override View Buat()
    {
        isi = Ui.Tegak(Utama);
        isi.SetPadding(Utama.Dp(16), Utama.Dp(16), Utama.Dp(16), Utama.Dp(24));
        Muat();
        return Ui.Gulung(Utama, isi);
    }

    void Muat()
    {
        isi.RemoveAllViews();
        var g = Layanan.Gudang;
        var terakhir = g.Daftar();
        if (terakhir.Count == 0) { Kosong(); return; }

        if (pilihan > ujung) ujung = pilihan;
        if (pilihan <= ujung.AddDays(-7 * BanyakMinggu)) ujung = pilihan.AddDays(7 * (BanyakMinggu - 1));
        // Satu minggu ekstra di depan supaya minggu paling kiri pun punya pembanding.
        var semua = g.TotalPerMinggu(ujung, BanyakMinggu + 1);
        long total = semua.Find(m => m.Senin == pilihan)!.Total, lalu = semua.Find(m => m.Senin == pilihan.AddDays(-7))!.Total;

        Peringatan();
        Ringkasan(total, lalu, semua.Skip(1).ToList());
        Rincian(g.RingkasanMinggu(pilihan));
        Terakhir(terakhir);
    }

    void Kosong()
    {
        isi.AddView(Ui.Teks(Utama, "Belum ada nota", 24, Ui.Tinta, true));
        isi.AddView(Ui.Teks(Utama, "Potret nota belanja pertama Anda. Setelah disimpan, pengeluaran per minggu dan per kategori muncul di sini.", 16, Ui.Pudar), Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(8)));
        isi.AddView(Ui.Tautan(Utama, "Pilih foto dari galeri", Utama.PilihFoto), Ui.Tata(Ui.Pas, Ui.Pas, Utama.Dp(8)));
    }

    void Peringatan()
    {
        var perlu = Layanan.PerluDiperiksa();
        if (perlu.Count == 0) return;
        long nilai = perlu.Sum(n => n.Total ?? 0);
        var k = Ui.Kotak(Utama, $"{perlu.Count} nota{(nilai > 0 ? $" ({Ui.Rp(nilai)})" : "")} belum selesai diperiksa, jadi belum dihitung. Ketuk untuk membukanya.", Ui.Kuning, Ui.Tinta);
        k.DapatDisentuh(() => { DaftarNota.Saringan = new() { Selesai = false }; Utama.Buka(new DaftarNota(Utama)); });
        isi.AddView(k, new LinearLayout.LayoutParams(Ui.Penuh, Ui.Pas) { BottomMargin = Utama.Dp(12) });
    }

    void Ringkasan(long total, long lalu, List<TotalMinggu> minggu)
    {
        var lembar = Ui.Lembar(Utama);
        var atas = Ui.Datar(Utama);
        var judul = Ui.Tegak(Utama);
        judul.AddView(Ui.Teks(Utama, pilihan == MingguIni ? "Pengeluaran minggu ini" : "Pengeluaran", 16, Ui.Pudar));
        judul.AddView(Ui.Teks(Utama, Ui.Minggu(pilihan), 16, Ui.Tinta, true));
        atas.AddView(judul, Ui.Tata(0, Ui.Pas, bobot: 1));
        atas.AddView(Ui.TombolIkon(Utama, Resource.Drawable.kiri, "Minggu sebelumnya", () => Pindah(-7)), Ui.Tata(Utama.Dp(48), Utama.Dp(48)));
        var maju = Ui.TombolIkon(Utama, Resource.Drawable.kanan, "Minggu berikutnya", () => Pindah(7));
        maju.Enabled = pilihan < MingguIni;
        maju.Alpha = maju.Enabled ? 1 : 0.3f;
        atas.AddView(maju, Ui.Tata(Utama.Dp(48), Utama.Dp(48)));
        lembar.AddView(atas);

        lembar.AddView(Ui.Teks(Utama, $"{Ui.Rp(total)}", 34, Ui.Tinta, true), Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(8)));
        if (lalu != 0)
            lembar.AddView(Ui.Teks(Utama, total == lalu ? "Sama dengan minggu sebelumnya." : $"{Ui.Rp(Math.Abs(total - lalu))} {(total > lalu ? "lebih besar" : "lebih kecil")} dari minggu sebelumnya.", 14, Ui.Pudar), Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(2)));

        var batang = new LinearLayout(Utama) { Orientation = Orientation.Horizontal };
        batang.SetGravity(GravityFlags.Bottom);
        double maks = Math.Max(1, minggu.Max(m => m.Total));
        foreach (var m in minggu) batang.AddView(Batang(m, maks), Ui.Tata(0, Utama.Dp(152), bobot: 1));
        lembar.AddView(batang, Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(16)));
        lembar.AddView(Ui.Teks(Utama, "Delapan minggu. Ketuk batang untuk melihat minggu itu.", 13, Ui.Pudar), Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(8)));
        isi.AddView(lembar);
    }

    LinearLayout Batang(TotalMinggu m, double maks)
    {
        bool dipilih = m.Senin == pilihan;
        var kolom = Ui.Tegak(Utama);
        kolom.SetGravity(GravityFlags.Bottom | GravityFlags.CenterHorizontal);
        kolom.ContentDescription = $"{Ui.Minggu(m.Senin)}, {Ui.Rp(m.Total)}";
        TextView Label(string teks, bool tebal)
        {
            var t = Ui.Teks(Utama, teks, 11, tebal ? Ui.Tinta : Ui.Pudar, tebal);
            t.Gravity = GravityFlags.CenterHorizontal;
            t.SetMaxLines(1);
            return t;
        }
        kolom.AddView(Label(m.Total == 0 ? "" : Ui.Ringkas(m.Total), dipilih), Ui.Tata(Ui.Penuh, Ui.Pas));
        var bentuk = new GradientDrawable();
        float r = Utama.Dp(4);
        bentuk.SetCornerRadii([r, r, r, r, 0, 0, 0, 0]);
        bentuk.SetColor(dipilih ? Ui.Pulpen : Ui.PulpenMuda);
        kolom.AddView(new View(Utama) { Background = bentuk }, Ui.Tata(Utama.Dp(22), m.Total <= 0 ? 0 : Math.Max(Utama.Dp(3), (int)(m.Total / maks * Utama.Dp(100))), Utama.Dp(4)));
        kolom.AddView(Ui.Pembatas(Utama), Ui.Tata(Ui.Penuh, Utama.Dp(1)));
        kolom.AddView(Label(m.Senin.ToString("d MMM", Angka.Indonesia), dipilih), Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(4)));
        kolom.DapatDisentuh(() => { pilihan = m.Senin; Muat(); });
        return kolom;
    }

    void Pindah(int hari)
    {
        pilihan = pilihan.AddDays(hari);
        Muat();
    }

    void Rincian(List<RingkasanKategori> rincian)
    {
        var lembar = Ui.Lembar(Utama);
        lembar.AddView(Ui.Teks(Utama, "Per kategori", 18, Ui.Tinta, true));
        if (rincian.Count == 0) lembar.AddView(Ui.Teks(Utama, "Belum ada nota selesai di minggu ini.", 16, Ui.Pudar), Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(8)));
        double terbesar = Math.Max(1, rincian.Select(r => r.Total).DefaultIfEmpty().Max());
        foreach (var r in rincian)
        {
            var baris = Ui.Datar(Utama);
            baris.AddView(Ui.Teks(Utama, r.Nama, 16, Ui.Tinta), Ui.Tata(0, Ui.Pas, bobot: 1, kanan: Utama.Dp(12)));
            baris.AddView(Ui.Teks(Utama, Angka.Rupiah(r.Total), 16, Ui.Tinta, true));
            lembar.AddView(baris, Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(14)));
            if (r.Total <= 0) continue;
            var bentuk = new GradientDrawable();
            float s = Utama.Dp(4);
            bentuk.SetCornerRadii([0, 0, s, s, s, s, 0, 0]);
            bentuk.SetColor(Ui.Pulpen);
            var jalur = Ui.Datar(Utama);
            float bagian = (float)Math.Max(0.01, r.Total / terbesar);
            jalur.AddView(new View(Utama) { Background = bentuk }, Ui.Tata(0, Utama.Dp(10), bobot: bagian));
            jalur.AddView(new Space(Utama), Ui.Tata(0, Utama.Dp(10), bobot: 1 - bagian));
            lembar.AddView(jalur, Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(6)));
        }
        isi.AddView(lembar, Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(12)));
    }

    void Terakhir(List<Nota> semua)
    {
        var lembar = Ui.Lembar(Utama);
        lembar.SetPadding(0, Utama.Dp(16), 0, Utama.Dp(4));
        var judul = Ui.Teks(Utama, "Nota terakhir", 18, Ui.Tinta, true);
        judul.SetPadding(Utama.Dp(16), 0, Utama.Dp(16), Utama.Dp(4));
        lembar.AddView(judul);
        foreach (var n in semua.OrderByDescending(n => n.Id).Take(4)) lembar.AddView(DaftarNota.Baris(Utama, n));
        var lihat = Ui.Tautan(Utama, $"Lihat semua ({semua.Count})", () => { DaftarNota.Saringan = new(); Utama.Buka(new DaftarNota(Utama)); });
        lihat.SetPadding(Utama.Dp(16), 0, Utama.Dp(16), 0);
        lembar.AddView(lihat, Ui.Tata(Ui.Penuh, Ui.Pas));
        isi.AddView(lembar, Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(12)));
    }
}
