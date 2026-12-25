using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BacaNota.Core;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;
using OpenCvSharp;

namespace BacaNota.App.Layar;

public partial class FotoLayar : UserControl, ILayar
{
    readonly MainWindow utama;
    readonly Layanan layanan;
    Kamera? kamera;
    WriteableBitmap? pratinjau;
    int sedangTampil; // 1 selama satu pratinjau masih menunggu digambar, supaya antrean tidak menumpuk
    bool ditutup, dibekukan;
    Mat? hasilFoto;

    public FotoLayar(MainWindow utama)
    {
        this.utama = utama;
        layanan = utama.Layanan;
        InitializeComponent();
        Loaded += async (_, _) => await CariKamera();
        utama.PreviewKeyDown += TombolDitekan;
        int belum = layanan.Gudang.Daftar(status: StatusNota.Baru).Count + layanan.Gudang.Daftar(status: StatusNota.PerluReview).Count;
        if (belum > 0) Ringkas.Text = $"{belum} nota di Daftar nota masih perlu diperiksa.";
    }

    public void Tutup()
    {
        ditutup = true;
        utama.PreviewKeyDown -= TombolDitekan;
        kamera?.Dispose();
        kamera = null;
        hasilFoto?.Dispose();
        hasilFoto = null;
    }

    async Task CariKamera()
    {
        TampilkanPesan("Mencari kamera…");
        var daftar = await Task.Run(DaftarKamera.Ambil);
        if (ditutup) return;
        PilihanKamera.SelectionChanged -= KameraDipilih;
        PilihanKamera.ItemsSource = daftar;
        PilihanKamera.Tag = daftar.Count == 0 ? "Tidak ada kamera" : "Pilih";
        PilihanKamera.SelectedIndex = daftar.Count == 0 ? -1 : Math.Max(0, daftar.IndexOf(layanan.Pengaturan.Kamera ?? ""));
        PilihanKamera.SelectionChanged += KameraDipilih;
        if (daftar.Count == 0) TampilkanPesan("Kamera tidak terdeteksi.\nSambungkan kamera USB lalu pilih \"Cari kamera lagi\", atau gunakan \"Pilih file foto\".");
        else await Nyalakan();
    }

    async Task Nyalakan()
    {
        TombolJepret.IsEnabled = false;
        if (kamera is { } lama) { kamera = null; await lama.Hentikan(); }
        if (ditutup || PilihanKamera.SelectedIndex < 0) return;
        TampilkanPesan("Menyalakan kamera…");
        pratinjau = null;
        var p = layanan.Pengaturan;
        kamera = new Kamera(PilihanKamera.SelectedIndex, p.TinggiKamera, p.KameraJpeg, p.Putaran, TerimaPratinjau,
            pesan => Dispatcher.BeginInvoke(() => { if (!ditutup) { TombolJepret.IsEnabled = false; TampilkanPesan(pesan + "\nPilih kamera lain, coba \"Cari kamera lagi\", atau gunakan \"Pilih file foto\"."); } }));
    }

    void TerimaPratinjau(Mat m, OpenCvSharp.Size asli)
    {
        if (Interlocked.Exchange(ref sedangTampil, 1) == 1) return;
        var salinan = m.Clone();
        Dispatcher.BeginInvoke(() =>
        {
            using (salinan)
                if (!ditutup && !dibekukan) { Gambarkan(salinan); PeriksaUkuran(asli); }
            Interlocked.Exchange(ref sedangTampil, 0);
        });
    }

    void Gambarkan(Mat m)
    {
        int lebar = m.Width, tinggi = m.Height;
        if (pratinjau is null || pratinjau.PixelWidth != lebar || pratinjau.PixelHeight != tinggi)
        {
            pratinjau = new WriteableBitmap(lebar, tinggi, 96, 96, PixelFormats.Bgr24, null);
            Gambar.Source = pratinjau;
            // Nota umumnya tinggi dan sempit, jadi bingkainya 3:5 dan setinggi mungkin.
            Bingkai.Height = Math.Min(tinggi * 0.94, lebar * 0.94 / 0.6);
            Bingkai.Width = Bingkai.Height * 0.6;
        }
        long langkah = m.Step();
        pratinjau.WritePixels(new Int32Rect(0, 0, lebar, tinggi), m.Data, (int)(langkah * tinggi), (int)langkah);
        if (dibekukan) return;
        PesanGambar.Visibility = Visibility.Collapsed;
        KotakGambar.Visibility = Bingkai.Visibility = Visibility.Visible;
        TombolJepret.IsEnabled = true;
    }

    /// <summary>Sebagian kamera mengabaikan ukuran yang diminta, jadi yang diperiksa adalah gambar yang benar-benar datang.</summary>
    void PeriksaUkuran(OpenCvSharp.Size asli)
    {
        bool kecil = PemeriksaKualitas.KameraTerlaluKecil(asli);
        PesanUkuran.Visibility = kecil ? Visibility.Visible : Visibility.Collapsed;
        if (kecil) PesanUkuran.Text = $"Gambar kamera ini hanya {asli.Width} × {asli.Height}, terlalu kecil untuk membaca nota. Pilih kamera lain di daftar.";
    }

    void TampilkanPesan(string pesan)
    {
        PesanGambar.Text = pesan;
        PesanGambar.Visibility = Visibility.Visible;
        KotakGambar.Visibility = PesanUkuran.Visibility = Visibility.Collapsed;
    }

    async void KameraDipilih(object s, SelectionChangedEventArgs e)
    {
        if (PilihanKamera.SelectedItem is not string nama) return;
        layanan.Pengaturan.Kamera = nama;
        layanan.SimpanPengaturan();
        await Nyalakan();
    }

    async void Putar(object s, RoutedEventArgs e)
    {
        layanan.Pengaturan.Putaran = (layanan.Pengaturan.Putaran + 1) % 4;
        layanan.SimpanPengaturan();
        await Nyalakan();
    }

    async void CariLagi(object s, RoutedEventArgs e) => await CariKamera();

    void TombolDitekan(object s, KeyEventArgs e)
    {
        if (e.Key != Key.Space || !TombolJepret.IsEnabled || PanelKamera.Visibility != Visibility.Visible || e.OriginalSource is ComboBox or ComboBoxItem) return;
        e.Handled = true;
        Jepret(s, e);
    }

    async void Jepret(object s, RoutedEventArgs e)
    {
        if (dibekukan || kamera?.Jepret() is not { } foto) return;
        await Periksa(foto);
    }

    async void PilihFile(object s, RoutedEventArgs e)
    {
        var d = new OpenFileDialog { Title = "Pilih foto nota", Filter = "Foto (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
        if (d.ShowDialog(utama) != true) return;
        try { await Periksa(await Task.Run(() => Foto.Muat(d.FileName))); }
        catch (Exception x) when (x is IOException or InvalidDataException or UnauthorizedAccessException) { Dialog.Beritahu(utama, "Foto tidak bisa dibuka", x.Message); }
    }

    /// <summary>Membekukan gambar, memeriksa kualitasnya, lalu lanjut atau meminta foto ulang.</summary>
    async Task Periksa(Mat foto)
    {
        dibekukan = true;
        hasilFoto = foto;
        TombolJepret.IsEnabled = false;
        KualitasFoto? k = null;
        try { k = await Task.Run(() => PemeriksaKualitas.Periksa(foto, DeteksiNota.Cari(foto))); }
        catch (Exception e) { App.Catat(layanan.Folder, e); } // pemeriksaan hanya bantuan; fotonya tetap bisa dipakai
        if (ditutup) return;

        double skala = Math.Min(1, 960.0 / Math.Max(foto.Width, foto.Height));
        using (var kecil = new Mat())
        {
            Cv2.Resize(foto, kecil, new OpenCvSharp.Size(), skala, skala, InterpolationFlags.Area);
            Gambarkan(kecil);
        }
        PesanGambar.Visibility = Bingkai.Visibility = Visibility.Collapsed;
        KotakGambar.Visibility = Visibility.Visible;

        if (k is null || k.Lolos) { Lanjut(); return; }
        var masalah = new List<string>();
        if (k.Gelap) masalah.Add("Foto terlalu gelap. Tambah cahaya atau pindah ke tempat yang lebih terang.");
        if (k.Buram) masalah.Add("Foto buram. Pastikan nota tidak bergerak dan kamera sudah fokus.");
        if (k.Terpotong) masalah.Add("Sebagian nota keluar dari foto. Geser nota sampai semua tepinya terlihat.");
        TampilkanMasalah("Foto kurang jelas", string.Join("\n\n", masalah));
    }

    void TampilkanMasalah(string judul, string pesan)
    {
        JudulMasalah.Text = judul;
        TeksMasalah.Text = pesan;
        PanelKamera.Visibility = Visibility.Collapsed;
        PanelMasalah.Visibility = Visibility.Visible;
        TombolUlang.Focus();
    }

    async void FotoUlang(object s, RoutedEventArgs e)
    {
        hasilFoto?.Dispose();
        hasilFoto = null;
        dibekukan = false;
        PanelMasalah.Visibility = Visibility.Collapsed;
        PanelKamera.Visibility = Visibility.Visible;
        if (kamera is null) await CariKamera();
        else TampilkanPesan("Menunggu gambar kamera…");
    }

    void TetapPakai(object s, RoutedEventArgs e) => Lanjut();

    /// <summary>Foto disimpan dan dicatat sebagai nota baru sebelum dibaca, supaya tidak hilang kalau proses berikutnya gagal.</summary>
    void Lanjut()
    {
        if (hasilFoto is not { } foto) return;
        Nota nota;
        try
        {
            string? nama = null;
            try { nama = layanan.Foto.Simpan(Foto.KeJpeg(foto, layanan.Pengaturan.KualitasFoto)); }
            catch (DiskPenuhException x) { Dialog.Beritahu(utama, "Foto tidak disimpan", x.Message + "\n\nIsi nota tetap bisa dibaca dan dicatat tanpa foto."); }
            nota = nama is null ? new Nota() : layanan.Gudang.Ambil(layanan.Gudang.TambahNotaBaru(nama))!;
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException or SqliteException)
        {
            // Fotonya masih dipegang layar ini, jadi pengguna bisa mencoba lagi.
            App.Catat(layanan.Folder, x);
            TampilkanMasalah("Foto belum tersimpan", $"{x.Message}\n\nPilih \"Tetap pakai foto ini\" untuk mencoba lagi.");
            return;
        }
        hasilFoto = null; // sekarang milik layar review
        utama.Buka(new ReviewLayar(utama, nota, foto, dariKamera: true));
    }
}
