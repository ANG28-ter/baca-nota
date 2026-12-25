using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BacaNota.Core;

namespace BacaNota.App.Layar;

public partial class KategoriLayar : UserControl
{
    readonly MainWindow utama;
    GudangData Gudang => utama.Layanan.Gudang;

    sealed record BarisAturan(long Id, string Toko, string Kategori);

    public KategoriLayar(MainWindow utama)
    {
        this.utama = utama;
        InitializeComponent();
        Muat();
    }

    void Muat()
    {
        var kategori = Gudang.DaftarKategori();
        DaftarKategori.ItemsSource = kategori;
        var nama = kategori.ToDictionary(k => k.Id, k => k.Nama);
        var aturan = Gudang.DaftarAturan().Select(a => new BarisAturan(a.Id, Angka.Indonesia.TextInfo.ToTitleCase(a.Pola.ToLower(Angka.Indonesia)), nama.GetValueOrDefault(a.KategoriId, ""))).ToList();
        DaftarAturan.ItemsSource = aturan;
        KosongAturan.Visibility = aturan.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void Coba(Action a)
    {
        try { a(); }
        catch (ArgumentException e) { Dialog.Beritahu(utama, "Nama tidak bisa dipakai", e.Message); }
        Muat();
    }

    void Tambah(object s, RoutedEventArgs e) => Coba(() =>
    {
        Gudang.TambahKategori(NamaBaru.Text);
        utama.Beritakan($"Kategori \"{NamaBaru.Text.Trim()}\" ditambahkan.");
        NamaBaru.Clear();
    });

    void NamaBaruDitekan(object s, KeyEventArgs e) { if (e.Key == Key.Enter) Tambah(s, e); }

    void NamaDitekan(object s, KeyEventArgs e)
    {
        var kotak = (TextBox)s;
        if (e.Key == Key.Escape) kotak.Text = ((Kategori)kotak.DataContext).Nama;
        if (e.Key is Key.Enter or Key.Escape) NamaBaru.Focus(); // memicu NamaSelesai
    }

    void NamaSelesai(object s, KeyboardFocusChangedEventArgs e)
    {
        var kotak = (TextBox)s;
        if (kotak.DataContext is not Kategori k || kotak.Text.Trim() == k.Nama) return;
        var baru = kotak.Text;
        // Ditunda: dialog dan muat ulang tidak boleh berjalan di tengah perpindahan fokus.
        Dispatcher.BeginInvoke(() => Coba(() => { Gudang.UbahKategori(k.Id, baru); utama.Beritakan("Nama kategori diubah."); }));
    }

    void Hapus(object s, RoutedEventArgs e)
    {
        var k = (Kategori)((FrameworkElement)s).DataContext;
        if (!Dialog.Tanya(utama, $"Hapus kategori \"{k.Nama}\"?", "Kategori ini tidak bisa dipilih lagi untuk nota baru. Nota dan laporan lama tidak berubah.", "Hapus kategori", "Batal", buangData: true)) return;
        Gudang.HapusKategori(k.Id);
        Muat();
    }

    void HapusAturan(object s, RoutedEventArgs e)
    {
        Gudang.HapusAturan(((BarisAturan)((FrameworkElement)s).DataContext).Id);
        Muat();
    }
}
