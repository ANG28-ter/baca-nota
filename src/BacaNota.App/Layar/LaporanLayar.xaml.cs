using System.Windows;
using System.Windows.Controls;
using BacaNota.Core;

namespace BacaNota.App.Layar;

public partial class LaporanLayar : UserControl
{
    const int BanyakMinggu = 8;
    readonly MainWindow utama;
    readonly DateOnly mingguIni = GudangData.Senin(Layanan.HariIni);
    DateOnly pilihan, ujung; // minggu yang dirinci, dan minggu paling kanan di grafik

    sealed record BatangMinggu(DateOnly Senin, string Minggu, string Label, double Tinggi, bool Dipilih, string Sebutan);
    sealed record BarisRincian(string Nama, string Total, string Bagian, double Panjang);

    public LaporanLayar(MainWindow utama)
    {
        this.utama = utama;
        InitializeComponent();
        pilihan = ujung = mingguIni;
        Muat();
    }

    void Muat()
    {
        var g = utama.Layanan.Gudang;
        if (pilihan > ujung) ujung = pilihan;
        if (pilihan <= ujung.AddDays(-7 * BanyakMinggu)) ujung = pilihan.AddDays(7 * (BanyakMinggu - 1));
        TombolMaju.IsEnabled = pilihan < mingguIni;

        // Satu minggu ekstra di depan supaya minggu paling kiri pun punya pembanding.
        var minggu = g.TotalPerMinggu(ujung, BanyakMinggu + 1);
        double maks = Math.Max(1, minggu.Skip(1).Max(m => m.Total));
        Batang.ItemsSource = minggu.Skip(1).Select(m => new BatangMinggu(m.Senin, m.Senin.ToString("d MMM", Angka.Indonesia), m.Total == 0 ? "" : Ringkas(m.Total),
            m.Total <= 0 ? 0 : Math.Max(3, m.Total / maks * 112), m.Senin == pilihan, $"{Rentang(m.Senin)}: Rp {Angka.Rupiah(m.Total)}")).ToList();

        long total = minggu.Find(m => m.Senin == pilihan)!.Total;
        long lalu = minggu.Find(m => m.Senin == pilihan.AddDays(-7))!.Total;
        JudulMinggu.Text = pilihan == mingguIni ? $"Minggu ini, {Rentang(pilihan)}" : Rentang(pilihan);
        TotalMingguIni.Text = $"Rp {Angka.Rupiah(total)}";
        Banding.Text = lalu == 0 ? "" : total == lalu ? "Sama dengan minggu sebelumnya."
            : $"Rp {Angka.Rupiah(Math.Abs(total - lalu))} {(total > lalu ? "lebih besar" : "lebih kecil")} dari minggu sebelumnya (Rp {Angka.Rupiah(lalu)}).";

        var rincian = g.RingkasanMinggu(pilihan);
        double terbesar = Math.Max(1, rincian.Select(r => r.Total).DefaultIfEmpty().Max());
        long positif = rincian.Where(r => r.Total > 0).Sum(r => r.Total);
        Rincian.ItemsSource = rincian.Select(r => new BarisRincian(r.Nama, Angka.Rupiah(r.Total), r.Total > 0 ? $"{100.0 * r.Total / positif:F0}%" : "", Math.Max(0, r.Total / terbesar * 300))).ToList();
        KosongMinggu.Visibility = rincian.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var review = g.Daftar(pilihan, pilihan.AddDays(6), StatusNota.PerluReview);
        KotakReview.Visibility = review.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        TeksReview.Text = $"{review.Count} nota senilai Rp {Angka.Rupiah(review.Sum(n => n.Total ?? 0))} masih perlu review dan belum dihitung di sini.";
    }

    static string Rentang(DateOnly senin)
    {
        var minggu = senin.AddDays(6);
        return $"{senin.ToString(senin.Month == minggu.Month ? "%d" : "d MMMM", Angka.Indonesia)} sampai {minggu.ToString("d MMMM yyyy", Angka.Indonesia)}";
    }

    static string Ringkas(long n) => Math.Abs(n) switch
    {
        >= 1_000_000 => (n / 1_000_000m).ToString("0.#", Angka.Indonesia) + " jt",
        >= 1_000 => (n / 1_000m).ToString("0", Angka.Indonesia) + " rb",
        _ => Angka.Rupiah(n),
    };

    void Mundur(object s, RoutedEventArgs e) { pilihan = pilihan.AddDays(-7); Muat(); }
    void Maju(object s, RoutedEventArgs e) { pilihan = pilihan.AddDays(7); Muat(); }
    void PilihMinggu(object s, RoutedEventArgs e) { pilihan = ((BatangMinggu)((FrameworkElement)s).DataContext).Senin; Muat(); }
    void LihatDaftar(object s, RoutedEventArgs e) => utama.Buka("daftar");
}
