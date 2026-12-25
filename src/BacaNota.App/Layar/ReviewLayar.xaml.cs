using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BacaNota.Core;
using OpenCvSharp;

namespace BacaNota.App.Layar;

/// <summary>Field yang diragukan diberi warna lembar kuning.</summary>
public sealed class RaguKeWarna : IValueConverter
{
    public static readonly RaguKeWarna Bersama = new();
    public object Convert(object? v, Type t, object? p, CultureInfo c) => v is true ? Application.Current.FindResource("Kuning") : Brushes.Transparent;
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => Binding.DoNothing;
}

public partial class ReviewLayar : UserControl, ILayar
{
    readonly MainWindow utama;
    readonly Layanan layanan;
    readonly bool dariKamera;
    readonly Nota nota;
    Mat? foto;
    FormNota? form;
    bool selesai, mengisiKategori;

    public ReviewLayar(MainWindow utama, Nota nota, Mat? foto, bool dariKamera)
    {
        this.utama = utama;
        this.nota = nota;
        this.foto = foto;
        this.dariKamera = dariKamera;
        layanan = utama.Layanan;
        InitializeComponent();
        TampilkanFoto();
        InputBindings.Add(new KeyBinding(new Perintah(() => Simpan(this, new())), Key.S, ModifierKeys.Control));
        Loaded += async (_, _) =>
        {
            if (form is not null) return;
            if (nota.Status == StatusNota.Baru) await Baca();
            else PasangForm(null);
        };
    }

    sealed class Perintah(Action jalankan) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? p) => true;
        public void Execute(object? p) => jalankan();
    }

    // ---- Foto ----

    void TampilkanFoto()
    {
        BitmapSource? gambar = null;
        if (foto is not null) gambar = KeBitmap(foto);
        else if (nota.PathFoto is { } nama && File.Exists(layanan.Foto.PathLengkap(nama)))
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.UriSource = new Uri(layanan.Foto.PathLengkap(nama));
            b.EndInit();
            gambar = b;
        }
        Gambar.Source = gambar;
        if (gambar is not null) return;
        TanpaFoto.Visibility = Visibility.Visible;
        if (nota.PathFoto is not null) TanpaFoto.Text = "Berkas foto nota ini tidak ditemukan.";
        TombolBacaUlang.Visibility = Visibility.Collapsed;
    }

    static BitmapSource KeBitmap(Mat m)
    {
        long langkah = m.Step();
        var b = BitmapSource.Create(m.Width, m.Height, 96, 96, PixelFormats.Bgr24, null, m.Data, (int)(langkah * m.Height), (int)langkah);
        b.Freeze();
        return b;
    }

    void ZumBerubah(object s, RoutedPropertyChangedEventArgs<double> e) => AturUkuran();
    void UkuranBerubah(object s, SizeChangedEventArgs e) => AturUkuran();
    void AturUkuran()
    {
        if (!IsInitialized || Gulung.ActualWidth == 0) return;
        Gambar.MaxWidth = Math.Max(1, (Gulung.ActualWidth - 2) * Zum.Value);
        Gambar.MaxHeight = Math.Max(1, (Gulung.ActualHeight - 2) * Zum.Value);
    }
    void RodaTetikus(object s, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control) return;
        Zum.Value += Math.Sign(e.Delta) * 0.25;
        e.Handled = true;
    }

    // ---- Baca dan isi form ----

    async Task Baca()
    {
        Formulir.Visibility = Visibility.Collapsed;
        SedangBaca.Visibility = Visibility.Visible;
        HasilEkstraksi hasil;
        string? galat = null;
        try
        {
            foto ??= nota.PathFoto is { } nama && File.Exists(layanan.Foto.PathLengkap(nama)) ? await Task.Run(() => Foto.Muat(layanan.Foto.PathLengkap(nama))) : null;
            var f = foto;
            hasil = f is null ? Kosong() : await Task.Run(() => layanan.BacaFoto(f));
            if (hasil.Total is null && f is not null) galat = "Total nota tidak terbaca. Isi totalnya sesuai foto. Kalau isi lainnya juga banyak yang salah, hapus nota ini lalu foto ulang: ratakan kertasnya, dekatkan sampai memenuhi bingkai, dan beri cahaya dari depan.";
        }
        catch (Exception e)
        {
            // Nota dan fotonya sudah tersimpan, jadi pengguna bisa mengisi sendiri atau membaca ulang.
            App.Catat(layanan.Folder, e);
            hasil = Kosong();
            galat = "Foto gagal dibaca. Isi nota secara manual, atau pilih \"Baca ulang foto\".";
        }
        if (selesai) return;
        PasangForm(hasil);
        TampilkanMasalah(galat is null ? [] : [galat]);
    }

    static HasilEkstraksi Kosong() => new() { RaguTanggal = true, RaguToko = true, RaguTotal = true };

    void PasangForm(HasilEkstraksi? hasil)
    {
        var kategori = layanan.Gudang.DaftarKategori(true);
        // Kategori nonaktif tetap ditampilkan jika masih dipakai nota ini.
        PilihanKategori = kategori.Where(k => k.Aktif || nota.Item.Any(i => i.KategoriId == k.Id)).ToList();
        var bawaan = hasil?.NamaToko is { } toko ? layanan.Gudang.KategoriUntukToko(toko) : null;
        if (form is not null) form.PropertyChanged -= FormBerubah;
        form = new FormNota(nota, hasil, bawaan, layanan.Pengaturan.Toleransi);
        form.PropertyChanged += FormBerubah;
        DataContext = new Isi(form, PilihanKategori);
        Formulir.DataContext = form;
        mengisiKategori = true;
        KategoriSemua.ItemsSource = PilihanKategori;
        KategoriSemua.SelectedValue = form.Item.Select(i => i.KategoriId).Distinct().ToList() is [{ } satu] ? satu : bawaan;
        mengisiKategori = false;
        TampilkanKecocokan();
        SedangBaca.Visibility = Visibility.Collapsed;
        Formulir.Visibility = Visibility.Visible;
        KotakToko.Focus();
        KotakToko.CaretIndex = KotakToko.Text.Length;
    }

    sealed record Isi(FormNota Form, List<Kategori> PilihanKategori);
    List<Kategori> PilihanKategori { get; set; } = [];

    void FormBerubah(object? s, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FormNota.TotalCocok)) TampilkanKecocokan();
    }

    void TampilkanKecocokan()
    {
        if (form is null) return;
        if (form.TotalDihitung)
        {
            TeksCocok.Text = "Tidak ada baris total yang terbaca, jadi angka ini dijumlahkan dari barang. Cocokkan nama dan harga tiap barang dengan fotonya.";
            TeksCocok.Foreground = (Brush)FindResource("Marun");
        }
        else if (form.TotalCocok && form.RaguTotal)
        {
            TeksCocok.Text = "Hitungannya cocok, tetapi angkanya dibaca dari tulisan yang kurang jelas. Cocokkan harga dan total dengan fotonya, termasuk banyaknya nol.";
            TeksCocok.Foreground = (Brush)FindResource("Marun");
        }
        else if (form.TotalCocok)
        {
            TeksCocok.Text = "Total cocok dengan jumlah barang.";
            TeksCocok.Foreground = (Brush)FindResource("Pulpen");
        }
        else
        {
            TeksCocok.Text = form.Total is null ? "Total belum diisi."
                : form.Selisih > 0 ? $"Total lebih besar Rp {Angka.Rupiah(form.Selisih)} dari hitungan. Mungkin ada barang atau pajak yang belum tercatat."
                : $"Total lebih kecil Rp {Angka.Rupiah(-form.Selisih)} dari hitungan. Mungkin ada diskon atau harga yang salah baca.";
            TeksCocok.Foreground = (Brush)FindResource("Marun");
        }
    }

    void TokoSelesai(object s, KeyboardFocusChangedEventArgs e)
    {
        // Nama toko dibetulkan: pakai kategori yang sudah dipelajari untuk toko itu, kalau barangnya belum berkategori.
        if (form is null || form.Item.Any(i => i.KategoriId is not null)) return;
        if (layanan.Gudang.KategoriUntukToko(form.NamaToko) is { } k) KategoriSemua.SelectedValue = k;
    }

    void KategoriSemuaDipilih(object s, SelectionChangedEventArgs e)
    {
        if (!mengisiKategori && KategoriSemua.SelectedValue is long id) form?.TerapkanKategori(id);
    }

    void TambahItem(object s, RoutedEventArgs e)
    {
        if (form is null) return;
        form.TambahItem();
        if (form.Item[^1].KategoriId is null && KategoriSemua.SelectedValue is long k) form.Item[^1].KategoriId = k;
        DaftarItem.UpdateLayout();
        (DaftarItem.ItemContainerGenerator.ContainerFromIndex(form.Item.Count - 1) as FrameworkElement)?.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    void HapusItem(object s, RoutedEventArgs e) => form?.HapusItem((BarisItem)((FrameworkElement)s).DataContext);
    void SatuItem(object s, RoutedEventArgs e)
    {
        SelesaikanIsian();
        if (form is null) return;
        if (form.Total is not > 0) { TampilkanMasalah(["Isi dulu total yang tertulis di nota."]); return; }
        if (form.Item.Count > 1 && !Dialog.Tanya(utama, "Ganti dengan satu barang?", $"{form.Item.Count} barang di nota ini diganti satu baris \"Belanja\" seharga totalnya.", "Ganti", "Batal", buangData: true)) return;
        form.CatatSebagaiSatuItem();
        if (form.Item[0].KategoriId is null && KategoriSemua.SelectedValue is long k) form.Item[0].KategoriId = k;
    }

    async void BacaUlang(object s, RoutedEventArgs e)
    {
        if (form?.HitungKoreksi().Count > 0 && !Dialog.Tanya(utama, "Baca ulang foto?", "Isian yang sudah Anda ubah di form ini akan diganti hasil baca yang baru.", "Baca ulang", "Batal", buangData: true)) return;
        await Baca();
    }

    // ---- Simpan ----

    /// <summary>Isian angka baru masuk ke data saat kotaknya ditinggalkan; ini memaksanya sebelum menyimpan.</summary>
    static void SelesaikanIsian()
    {
        if (Keyboard.FocusedElement is TextBox t) t.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
    }

    void TampilkanMasalah(IReadOnlyCollection<string> pesan)
    {
        TeksMasalah.Text = string.Join("\n", pesan);
        KotakMasalah.Visibility = pesan.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    static bool AdaIsianSalah(DependencyObject o)
    {
        if (Validation.GetHasError(o)) return true;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++)
            if (AdaIsianSalah(VisualTreeHelper.GetChild(o, i))) return true;
        return false;
    }

    void Simpan(object s, RoutedEventArgs e)
    {
        if (form is null || Formulir.Visibility != Visibility.Visible) return;
        SelesaikanIsian();
        if (AdaIsianSalah(Formulir)) { TampilkanMasalah(["Ada isian yang bukan angka. Betulkan kotak yang bergaris merah."]); return; }

        var hasil = form.KeNota();
        var masalah = Validasi.Periksa(hasil, Layanan.HariIni, layanan.Pengaturan.Toleransi);
        var blokir = masalah.Where(m => m.Tingkat == Tingkat.Blokir).Select(m => m.Pesan).ToList();
        TampilkanMasalah(blokir);
        if (blokir.Count > 0) return;
        foreach (var m in masalah.Where(m => m.Tingkat == Tingkat.Konfirmasi))
            if (!Dialog.Tanya(utama, "Tanggalnya sudah benar?", m.Pesan, "Ya, simpan", "Periksa lagi")) return;
        var review = masalah.Find(m => m.Tingkat == Tingkat.Review);
        if (review is not null && !Dialog.Tanya(utama, "Total belum cocok", review.Pesan + "\n\nNota bisa disimpan dengan status perlu review. Nota itu belum masuk laporan sampai totalnya cocok.", "Simpan, perlu review", "Periksa lagi")) return;

        hasil.Status = review is null ? StatusNota.Selesai : StatusNota.PerluReview;
        layanan.Gudang.Simpan(hasil, form.HitungKoreksi());
        utama.Beritakan(review is null ? "Nota tersimpan." : "Nota tersimpan dengan status perlu review.");
        Selesai();
    }

    void Hapus(object s, RoutedEventArgs e)
    {
        if (!Dialog.Tanya(utama, "Hapus nota ini?", "Nota, isinya, dan fotonya dihapus dari komputer ini. Tindakan ini tidak bisa dibatalkan.", "Hapus nota", "Batal", buangData: true)) return;
        if (nota.Id != 0 && layanan.Gudang.Hapus(nota.Id) is { } namaFoto) File.Delete(layanan.Foto.PathLengkap(namaFoto));
        utama.Beritakan("Nota dihapus.");
        Selesai();
    }

    void Kembali(object s, RoutedEventArgs e) => utama.Buka(dariKamera ? "foto" : "daftar");

    void Selesai()
    {
        selesai = true;
        utama.Buka(dariKamera ? "foto" : "daftar");
    }

    public bool BolehTutup()
    {
        if (selesai || form is null) return true;
        SelesaikanIsian();
        if (nota.Status == StatusNota.Baru)
            return Dialog.Tanya(utama, "Nota belum disimpan", nota.Id == 0
                ? "Nota ini tidak punya foto tersimpan. Kalau ditinggalkan, isinya hilang."
                : "Fotonya tetap ada di Daftar nota dan bisa dibaca lagi nanti. Isian di form ini tidak disimpan.", "Tinggalkan", "Lanjut mengisi", buangData: true);
        return form.HitungKoreksi().Count == 0 || Dialog.Tanya(utama, "Perubahan belum disimpan", "Kalau ditinggalkan, perubahan di nota ini hilang.", "Tinggalkan", "Lanjut mengisi", buangData: true);
    }

    public void Tutup()
    {
        selesai = true;
        Gambar.Source = null;
        // Mat tidak dibuang di sini: OCR mungkin masih memakainya di thread lain. Finalizer OpenCvSharp yang melepasnya.
        foto = null;
    }
}
