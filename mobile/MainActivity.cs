using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Provider;
using Android.Util;
using Android.Views;
using Android.Widget;
using BacaNota.Core;
using AFile = Java.IO.File;
using Path = System.IO.Path;

namespace BacaNota.Ponsel;

[ContentProvider([MainActivity.Penyedia], Exported = false, GrantUriPermissions = true)]
[MetaData("android.support.FILE_PROVIDER_PATHS", Resource = "@xml/jalur")]
public class PenyediaFoto : AndroidX.Core.Content.FileProvider;

/// <summary>Satu layar penuh. Dibuat baru setiap kali dibuka, jadi isinya selalu dari data terakhir.</summary>
public abstract class Layar(MainActivity utama)
{
    protected MainActivity Utama { get; } = utama;
    public virtual bool DenganNavigasi => true;
    public abstract View Buat();
    /// <summary>Menangani tombol kembali. False berarti kembali ke Beranda.</summary>
    public virtual bool Kembali() => false;
}

[Activity(Name = "id.bacanota.ponsel.MainActivity", Label = "Baca Nota Uji", MainLauncher = true, Exported = true, LaunchMode = LaunchMode.SingleTop, WindowSoftInputMode = SoftInput.AdjustResize,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation)]
public partial class MainActivity : Activity
{
    public const string Penyedia = "id.bacanota.ujicoba.foto";
    const int Memotret = 1, Memilih = 2;

    FrameLayout wadah = null!;
    LinearLayout navigasi = null!;
    TextView keBeranda = null!, keDaftar = null!;
    Layar? layar;

    string Jepretan => Path.Combine(CacheDir!.AbsolutePath, "foto", "jepretan.jpg");

    protected override void OnCreate(Bundle? s)
    {
        base.OnCreate(s);
        Directory.CreateDirectory(Path.GetDirectoryName(Jepretan)!);
        Susun();
        try { Layanan.Buka(this); }
        catch (Exception e)
        {
            Log.Error("BacaNota", e.ToString());
            navigasi.Visibility = ViewStates.Gone;
            wadah.AddView(Ui.Kotak(this, $"Data nota tidak bisa dibuka: {e.Message}", Ui.MerahJambu, Ui.Marun));
            return;
        }
        Buka(new Beranda(this));
        Task.Run(() =>
        {
            try { Layanan.SiapkanModel(this); Layanan.Panaskan(); }
            catch (Exception e) { Log.Error("BacaNota", e.ToString()); }
        });
#if UJI
        Uji(Intent);
#endif
    }

    void Susun()
    {
        var akar = Ui.Tegak(this);
        akar.SetBackgroundColor(Ui.Meja);
        wadah = new FrameLayout(this);
        akar.AddView(wadah, Ui.Tata(Ui.Penuh, 0, bobot: 1));

        navigasi = Ui.Datar(this);
        navigasi.SetBackgroundColor(Ui.Kertas);
        navigasi.SetPadding(this.Dp(8), this.Dp(8), this.Dp(8), this.Dp(8));
        keBeranda = Tab("Beranda", Resource.Drawable.rumah, () => Buka(new Beranda(this)));
        keDaftar = Tab("Nota", Resource.Drawable.nota, () => Buka(new DaftarNota(this)));
        var potret = Ui.Tombol(this, "Potret nota", true, Potret);
        var ikon = GetDrawable(Resource.Drawable.kamera)!.Mutate();
        ikon.SetTint(Ui.Kertas);
        ikon.SetBounds(0, 0, this.Dp(24), this.Dp(24));
        potret.SetCompoundDrawables(ikon, null, null, null);
        potret.CompoundDrawablePadding = this.Dp(8);
        navigasi.AddView(keBeranda, Ui.Tata(0, this.Dp(56), bobot: 1));
        navigasi.AddView(potret, Ui.Tata(Ui.Pas, this.Dp(52)));
        navigasi.AddView(keDaftar, Ui.Tata(0, this.Dp(56), bobot: 1));
        akar.AddView(navigasi, Ui.Tata(Ui.Penuh, Ui.Pas));
        akar.SetOnApplyWindowInsetsListener(new Tepi());
        SetContentView(akar);
    }

    TextView Tab(string teks, int ikon, Action klik)
    {
        var t = Ui.Teks(this, teks, 13, Ui.Pudar);
        t.Gravity = GravityFlags.Center;
        var g = GetDrawable(ikon)!.Mutate();
        g.SetBounds(0, 0, this.Dp(24), this.Dp(24));
        t.SetCompoundDrawables(null, g, null, null);
        t.CompoundDrawablePadding = this.Dp(2);
        t.SetPadding(0, this.Dp(4), 0, 0);
        t.DapatDisentuh(klik);
        return t;
    }

    static void Tandai(TextView tab, bool dipilih)
    {
        tab.SetTextColor(dipilih ? Ui.Pulpen : Ui.Pudar);
        tab.SetTypeface(Typeface.Create(dipilih ? "sans-serif-medium" : "sans-serif", TypefaceStyle.Normal), TypefaceStyle.Normal);
        tab.GetCompoundDrawables()[1]?.SetTint(dipilih ? Ui.Pulpen : Ui.Pudar);
        tab.Selected = dipilih;
    }

    /// <summary>Sejak Android 15 aplikasi digambar sampai ke balik bilah sistem dan papan ketik.</summary>
    sealed class Tepi : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View v, WindowInsets i)
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(30)) return v.OnApplyWindowInsets(i)!;
            var t = i.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout() | WindowInsets.Type.Ime());
            v.SetPadding(t.Left, t.Top, t.Right, t.Bottom);
            return WindowInsets.Consumed!;
        }
    }

    public void Buka(Layar tujuan)
    {
        (GetSystemService(InputMethodService) as Android.Views.InputMethods.InputMethodManager)?.HideSoftInputFromWindow(wadah.WindowToken, 0);
        layar = tujuan;
        wadah.RemoveAllViews();
        wadah.AddView(tujuan.Buat(), new FrameLayout.LayoutParams(Ui.Penuh, Ui.Penuh));
        navigasi.Visibility = tujuan.DenganNavigasi ? ViewStates.Visible : ViewStates.Gone;
        Tandai(keBeranda, tujuan is Beranda);
        Tandai(keDaftar, tujuan is DaftarNota);
    }

    public bool Terbuka(Layar l) => ReferenceEquals(layar, l) && !IsDestroyed;
    public void Beritakan(string pesan) => Toast.MakeText(this, pesan, ToastLength.Long)!.Show();

#pragma warning disable CA1422, CS0672 // Gerakan kembali bawaan dimatikan di manifest, jadi cara lama ini masih berlaku di semua versi Android.
    public override void OnBackPressed()
    {
        if (layar is null or Beranda) base.OnBackPressed();
        else if (!layar.Kembali()) Buka(new Beranda(this));
    }
#pragma warning restore CA1422, CS0672

    // ---- Mengambil foto ----

    public void Potret()
    {
        try
        {
            File.Delete(Jepretan);
            var ke = AndroidX.Core.Content.FileProvider.GetUriForFile(this, Penyedia, new AFile(Jepretan));
            var i = new Intent(MediaStore.ActionImageCapture).PutExtra(MediaStore.ExtraOutput, ke)!;
            i.AddFlags(ActivityFlags.GrantWriteUriPermission | ActivityFlags.GrantReadUriPermission);
            StartActivityForResult(i, Memotret);
        }
        catch (ActivityNotFoundException) { Beritakan("Aplikasi kamera tidak ditemukan. Gunakan \"Pilih foto\" di layar Nota."); }
    }

    public void PilihFoto() => StartActivityForResult(new Intent(Intent.ActionGetContent).SetType("image/*")!.AddCategory(Intent.CategoryOpenable), Memilih);

    protected override void OnActivityResult(int kode, Result hasil, Intent? data)
    {
        base.OnActivityResult(kode, hasil, data);
        if (hasil != Result.Ok) return;
        if (kode == Memotret && File.Exists(Jepretan) && new FileInfo(Jepretan).Length > 0) Buka(new PeriksaNota(this, () => Jepretan));
        else if (kode == Memilih && data?.Data is { } uri) Buka(new PeriksaNota(this, () => Salin(uri)));
    }

    string Salin(Android.Net.Uri uri)
    {
        var ke = Path.Combine(CacheDir!.AbsolutePath, "foto", "pilihan.jpg");
        using (var dari = ContentResolver!.OpenInputStream(uri)!) using (var tujuan = File.Create(ke)) dari.CopyTo(tujuan);
        try { using var _ = Foto.Muat(ke); }
        catch (Exception) when (OperatingSystem.IsAndroidVersionAtLeast(28))
        {
            // Format HEIC tidak dikenal OpenCV, tetapi Android bisa membukanya.
            using var b = ImageDecoder.DecodeBitmap(ImageDecoder.CreateSource(ContentResolver!, uri), new DekodeBiasa());
            using var tujuan = File.Create(ke);
            b.Compress(Bitmap.CompressFormat.Jpeg!, 95, tujuan);
        }
        return ke;
    }

    /// <summary>Bitmap biasa di memori, karena bitmap perangkat keras tidak bisa disimpan ulang ke JPEG.</summary>
    [System.Runtime.Versioning.SupportedOSPlatform("android28.0")]
    sealed class DekodeBiasa : Java.Lang.Object, ImageDecoder.IOnHeaderDecodedListener
    {
        public void OnHeaderDecoded(ImageDecoder d, ImageDecoder.ImageInfo i, ImageDecoder.Source s) => d.Allocator = ImageDecoderAllocator.Software;
    }
}
