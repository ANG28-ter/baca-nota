using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BacaNota.Core;

namespace BacaNota.App.Layar;

public partial class DaftarLayar : UserControl
{
    readonly MainWindow utama;

    sealed record BarisDaftar(Nota Nota)
    {
        public string Tanggal => Nota.Tanggal?.ToString("d MMM yyyy", Angka.Indonesia) ?? "–";
        public string Toko => Nota.NamaToko.Length > 0 ? Nota.NamaToko : Nota.Status == StatusNota.Baru ? "Foto belum diperiksa" : "Tanpa nama toko";
        public string Rincian => Nota.Status == StatusNota.Baru ? $"Difoto {Nota.WaktuDibuat.ToString("d MMM yyyy, HH:mm", Angka.Indonesia)}"
            : Nota.Item.Count == 0 ? "Tanpa rincian barang" : string.Join(", ", Nota.Item.Select(i => i.Nama));
        public StatusNota Status => Nota.Status;
        public string NamaStatus => Ekspor.NamaStatus(Nota.Status);
        public string Total => Nota.Total is { } t ? Angka.Rupiah(t) : "–";
        public string Sebutan => $"{Tanggal}, {Toko}, {NamaStatus}, Rp {Total}";
    }

    public DaftarLayar(MainWindow utama)
    {
        this.utama = utama;
        InitializeComponent();
        Muat();
        Loaded += (_, _) => Cari.Focus();
    }

    void SaringanBerubah(object s, RoutedEventArgs e) { if (IsInitialized && utama is not null) Muat(); }

    void Muat()
    {
        static DateOnly? T(DatePicker d) => d.SelectedDate is { } t ? DateOnly.FromDateTime(t) : null;
        StatusNota? status = Status.SelectedIndex > 0 ? (StatusNota)(Status.SelectedIndex - 1) : null;
        var nota = utama.Layanan.Gudang.Daftar(T(Dari), T(Sampai), status, Cari.Text);
        Daftar.ItemsSource = nota.Select(n => new BarisDaftar(n)).ToList();
        bool disaring = status is not null || Cari.Text.Trim().Length > 0 || Dari.SelectedDate is not null || Sampai.SelectedDate is not null;
        Kosong.Visibility = nota.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Kosong.Text = disaring ? "Tidak ada nota yang cocok. Ubah kata pencarian, status, atau tanggalnya." : "Belum ada nota. Buka \"Foto nota\" di menu samping untuk mencatat nota pertama.";
        Jumlah.Text = nota.Count == 0 ? "" : $"{nota.Count} nota, total Rp {Angka.Rupiah(nota.Sum(n => n.Total ?? 0))}";
    }

    void Buka(object? baris)
    {
        if (baris is BarisDaftar b) utama.Buka(new ReviewLayar(utama, b.Nota, null, dariKamera: false));
    }

    void KlikBuka(object s, RoutedEventArgs e) => Buka(((FrameworkElement)s).DataContext);
    void KlikGanda(object s, MouseButtonEventArgs e) => Buka((e.OriginalSource as FrameworkElement)?.DataContext);
    void TombolDitekan(object s, KeyEventArgs e) { if (e.Key == Key.Enter) Buka(Daftar.SelectedItem); }
}
