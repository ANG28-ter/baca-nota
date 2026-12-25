using System.Windows;
using System.Windows.Controls;
using BacaNota.Core;

namespace BacaNota.App.Layar;

public partial class PengaturanLayar : UserControl, ILayar
{
    readonly Layanan layanan;
    readonly bool siap;

    public PengaturanLayar(MainWindow utama)
    {
        layanan = utama.Layanan;
        InitializeComponent();
        var p = layanan.Pengaturan;
        Resolusi.SelectedIndex = p.TinggiKamera == 720 ? 1 : 0;
        Jpeg.IsChecked = p.KameraJpeg;
        Kualitas.Value = p.KualitasFoto;
        AngkaKualitas.Text = $"{p.KualitasFoto}%";
        Toleransi.Text = Angka.Rupiah(p.Toleransi);
        LetakData.Text = $"Semua data disimpan di komputer ini: {layanan.Folder.Akar}";
        siap = true;
    }

    void Berubah(object s, RoutedEventArgs e)
    {
        if (!siap) return;
        var p = layanan.Pengaturan;
        p.TinggiKamera = Resolusi.SelectedIndex == 1 ? 720 : 1080;
        p.KameraJpeg = Jpeg.IsChecked == true;
        p.KualitasFoto = (int)Kualitas.Value;
        AngkaKualitas.Text = $"{p.KualitasFoto}%";
        layanan.SimpanPengaturan();
    }

    void ToleransiSelesai(object s, RoutedEventArgs e) => SimpanToleransi();
    public void Tutup() => SimpanToleransi();

    void SimpanToleransi()
    {
        if (Angka.CobaRupiah(Toleransi.Text, out var n) && n is >= 0 and <= 10_000)
        {
            layanan.Pengaturan.Toleransi = n;
            layanan.SimpanPengaturan();
        }
        Toleransi.Text = Angka.Rupiah(layanan.Pengaturan.Toleransi);
    }
}
