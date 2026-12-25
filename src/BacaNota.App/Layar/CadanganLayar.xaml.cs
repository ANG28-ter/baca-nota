using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using BacaNota.Core;
using Microsoft.Win32;

namespace BacaNota.App.Layar;

public partial class CadanganLayar : UserControl, ILayar
{
    readonly MainWindow utama;
    bool sibuk;
    Layanan Layanan => utama.Layanan;

    public CadanganLayar(MainWindow utama)
    {
        this.utama = utama;
        InitializeComponent();
        var hari = DateTime.Today;
        Dari.SelectedDate = new DateTime(hari.Year, hari.Month, 1);
        Sampai.SelectedDate = hari;
        TampilkanTerakhir();
    }

    public bool BolehTutup()
    {
        if (sibuk) Dialog.Beritahu(utama, "Tunggu sebentar", "Proses masih berjalan. Aplikasi bisa dipakai lagi setelah selesai.");
        return !sibuk;
    }

    void TampilkanTerakhir() => TeksTerakhir.Text = Cadangan.Terakhir(Layanan.Folder) is { } c
        ? $"Cadangan terakhir di komputer ini: {c.LastWriteTime.ToString("d MMMM yyyy, HH:mm", Angka.Indonesia)}."
        : "Belum pernah dicadangkan.";

    List<Nota> NotaDalamRentang() => Dari.SelectedDate is { } d && Sampai.SelectedDate is { } s
        ? Layanan.Gudang.Daftar(DateOnly.FromDateTime(d), DateOnly.FromDateTime(s)) : [];

    void RentangBerubah(object? s, SelectionChangedEventArgs e)
    {
        if (!IsInitialized) return;
        var nota = NotaDalamRentang();
        int review = nota.Count(n => n.Status != StatusNota.Selesai);
        IsiRentang.Text = nota.Count == 0 ? "Tidak ada nota di rentang tanggal ini."
            : $"{nota.Count} nota akan diekspor{(review > 0 ? $", termasuk {review} yang masih perlu review" : "")}.";
        TombolXlsx.IsEnabled = TombolCsv.IsEnabled = nota.Count > 0;
    }

    void EksporXlsx(object s, RoutedEventArgs e) => EksporKe("xlsx", "Excel (*.xlsx)|*.xlsx", Ekspor.Xlsx);
    void EksporCsv(object s, RoutedEventArgs e) => EksporKe("csv", "CSV (*.csv)|*.csv", Ekspor.Csv);

    async void EksporKe(string akhiran, string saringan, Action<string, IReadOnlyList<Nota>, IReadOnlyList<Kategori>> tulis)
    {
        var d = new SaveFileDialog
        {
            Title = "Simpan hasil ekspor", Filter = saringan, DefaultExt = akhiran, InitialDirectory = Layanan.Folder.Ekspor,
            FileName = $"nota-{Dari.SelectedDate:yyyy-MM-dd}-sampai-{Sampai.SelectedDate:yyyy-MM-dd}.{akhiran}",
        };
        if (d.ShowDialog(utama) != true) return;
        var nota = NotaDalamRentang();
        var kategori = Layanan.Gudang.DaftarKategori(true);
        await Kerjakan(() => tulis(d.FileName, nota, kategori), $"{nota.Count} nota diekspor ke {Path.GetFileName(d.FileName)}.", "Ekspor gagal");
    }

    async void BuatCadangan(object s, RoutedEventArgs e)
    {
        var d = new SaveFileDialog
        {
            Title = "Simpan cadangan", Filter = "Arsip ZIP (*.zip)|*.zip", DefaultExt = "zip", InitialDirectory = Layanan.Folder.Cadangan,
            FileName = $"cadangan-nota-{DateTime.Now:yyyy-MM-dd-HHmm}.zip",
        };
        if (d.ShowDialog(utama) != true) return;
        await Kerjakan(() => Cadangan.Buat(Layanan.Folder, d.FileName), "Cadangan selesai dibuat.", "Cadangan gagal dibuat");
        TampilkanTerakhir();
    }

    async void Pulihkan(object s, RoutedEventArgs e)
    {
        var d = new OpenFileDialog { Title = "Pilih cadangan", Filter = "Arsip ZIP (*.zip)|*.zip", InitialDirectory = Layanan.Folder.Cadangan };
        if (d.ShowDialog(utama) != true) return;
        if (!Dialog.Tanya(utama, "Ganti data dengan cadangan ini?", $"Data sekarang diganti isi {Path.GetFileName(d.FileName)}. Sebelum diganti, data sekarang dicadangkan otomatis ke folder backup.", "Pulihkan", "Batal", buangData: true)) return;
        await Kerjakan(() => Layanan.Pulihkan(d.FileName), "Data dipulihkan dari cadangan.", "Data tidak dipulihkan");
        TampilkanTerakhir();
        RentangBerubah(null, null!);
    }

    async Task Kerjakan(Action kerja, string berhasil, string gagal)
    {
        sibuk = true;
        IsEnabled = false;
        try
        {
            await Task.Run(kerja);
            utama.Beritakan(berhasil);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Dialog.Beritahu(utama, gagal, e.Message + "\n\nKalau berkasnya sedang terbuka di aplikasi lain, tutup dulu lalu coba lagi.");
        }
        finally { sibuk = false; IsEnabled = true; }
    }

    void BukaFolder(object s, RoutedEventArgs e) => Process.Start(new ProcessStartInfo(Layanan.Folder.Akar) { UseShellExecute = true });
}
