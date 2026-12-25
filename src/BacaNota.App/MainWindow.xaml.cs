using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using BacaNota.App.Layar;

namespace BacaNota.App;

public partial class MainWindow : Window
{
    readonly DispatcherTimer pewaktuKabar = new() { Interval = TimeSpan.FromSeconds(5) };
    string menuKini = "";
    bool menandai;

    public MainWindow(Layanan layanan)
    {
        Layanan = layanan;
        InitializeComponent();
        pewaktuKabar.Tick += (_, _) => { pewaktuKabar.Stop(); Kabar.Visibility = Visibility.Collapsed; };
        Loaded += (_, _) => Buka("foto");
    }

    public Layanan Layanan { get; }

    void PilihMenu(object s, RoutedEventArgs e)
    {
        if (menandai) return;
        // Ditunda sampai pemilihan menu selesai: dialog di tengahnya akan mengunci pembaca layar.
        var menu = (string)((RadioButton)s).Tag;
        Dispatcher.BeginInvoke(() => Buka(menu));
    }

    /// <summary>Klik pada menu yang sudah terpilih, misalnya untuk keluar dari form review ke layar foto.</summary>
    void KlikMenu(object s, RoutedEventArgs e)
    {
        if ((string)((RadioButton)s).Tag == menuKini && Isi.Content is ReviewLayar) Buka(menuKini);
    }

    public void Buka(string menu)
    {
        UserControl? layar = null;
        if (BolehPindah())
            layar = menu switch
            {
                "foto" => new FotoLayar(this),
                "daftar" => new DaftarLayar(this),
                "laporan" => new LaporanLayar(this),
                "kategori" => new KategoriLayar(this),
                "cadangan" => new CadanganLayar(this),
                _ => new PengaturanLayar(this),
            };
        if (layar is not null) { menuKini = menu; Pasang(layar); }
        TandaiMenu();
    }

    /// <summary>Membuka layar yang bukan bagian menu, misalnya form review.</summary>
    public void Buka(UserControl layar)
    {
        if (BolehPindah()) Pasang(layar);
    }

    bool BolehPindah() => Isi.Content is not ILayar l || l.BolehTutup();

    void Pasang(UserControl layar)
    {
        (Isi.Content as ILayar)?.Tutup();
        Isi.Content = layar;
    }

    void TandaiMenu()
    {
        menandai = true;
        foreach (RadioButton r in Menu.Children) r.IsChecked = (string)r.Tag == menuKini;
        menandai = false;
    }

    /// <summary>Pesan singkat di bawah layar yang hilang sendiri.</summary>
    public void Beritakan(string pesan)
    {
        TeksKabar.Text = pesan;
        Kabar.Visibility = Visibility.Visible;
        pewaktuKabar.Stop();
        pewaktuKabar.Start();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!BolehPindah()) e.Cancel = true;
        else (Isi.Content as ILayar)?.Tutup();
        base.OnClosing(e);
    }
}
