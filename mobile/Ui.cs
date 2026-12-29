using Android.Content;
using ColorStateList = Android.Content.Res.ColorStateList;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Text;
using Android.Text.Method;
using Android.Util;
using Android.Views;
using Android.Widget;
using BacaNota.Core;
using Color = Android.Graphics.Color;

namespace BacaNota.Ponsel;

/// <summary>Warna dan potongan tampilan yang dipakai berulang. Warnanya sama dengan versi PC.</summary>
public static class Ui
{
    public static readonly Color Meja = Color.ParseColor("#E4EAF0"), Kertas = Color.White, Tinta = Color.ParseColor("#1B2747"), Pudar = Color.ParseColor("#52607F"),
        Pulpen = Color.ParseColor("#2446A8"), PulpenMuda = Color.ParseColor("#9DB0E3"), Garis = Color.ParseColor("#B4C3E2"), Kuning = Color.ParseColor("#FFEFA3"),
        Marun = Color.ParseColor("#8C1D40"), MerahJambu = Color.ParseColor("#F9D5DE"), Sentuh = Color.Argb(40, 27, 39, 71);
    static readonly Typeface Sedang = Typeface.Create("sans-serif-medium", TypefaceStyle.Normal)!;

    public const int Penuh = ViewGroup.LayoutParams.MatchParent, Pas = ViewGroup.LayoutParams.WrapContent;

    public static int Dp(this Context c, double v) => (int)Math.Round(v * c.Resources!.DisplayMetrics!.Density);

    public static LinearLayout.LayoutParams Tata(int lebar, int tinggi, int atas = 0, float bobot = 0, int kanan = 0) => new(lebar, tinggi, bobot) { TopMargin = atas, RightMargin = kanan };

    public static TextView Teks(Context c, string teks, float ukuran, Color warna, bool tebal = false)
    {
        var t = new TextView(c) { Text = teks };
        t.SetTextSize(ComplexUnitType.Sp, ukuran);
        t.SetTextColor(warna);
        if (tebal) t.SetTypeface(Sedang, TypefaceStyle.Normal);
        return t;
    }

    public static void Tebalkan(this TextView t) => t.SetTypeface(Sedang, TypefaceStyle.Normal);

    /// <summary>Kotak isian: garis di bawahnya menandakan bisa diubah, kuning berarti isinya masih diragukan.</summary>
    public static void JadikanIsian(this View v, bool ragu = false)
    {
        int kiri = v.PaddingLeft, atas = v.PaddingTop, kanan = v.PaddingRight, bawah = v.PaddingBottom;
        var latar = new LayerDrawable([new ColorDrawable(PulpenMuda), new ColorDrawable(ragu ? Kuning : Kertas)]);
        latar.SetLayerInset(1, 0, 0, 0, v.Context!.Dp(1));
        v.Background = Riak(latar);
        v.SetPadding(kiri, atas, kanan, bawah);
    }

    public static LinearLayout Tegak(Context c) => new(c) { Orientation = Orientation.Vertical };
    public static LinearLayout Datar(Context c)
    {
        var l = new LinearLayout(c) { Orientation = Orientation.Horizontal };
        l.SetGravity(GravityFlags.CenterVertical);
        return l;
    }

    /// <summary>Lembar putih seperti kertas nota.</summary>
    public static LinearLayout Lembar(Context c)
    {
        var l = Tegak(c);
        l.SetBackgroundColor(Kertas);
        l.SetPadding(c.Dp(16), c.Dp(16), c.Dp(16), c.Dp(16));
        return l;
    }

    static RippleDrawable Riak(Drawable? isi, Drawable? topeng = null) => new(ColorStateList.ValueOf(Sentuh), isi, topeng);

    public static Button Tombol(Context c, string teks, bool utama, Action klik)
    {
        var b = new Button(c) { Text = teks, StateListAnimator = null };
        b.SetAllCaps(false);
        b.SetTextSize(ComplexUnitType.Sp, 16);
        b.Tebalkan();
        b.SetTextColor(utama ? Kertas : Pulpen);
        b.SetPadding(c.Dp(16), 0, c.Dp(16), 0);
        var latar = new GradientDrawable();
        latar.SetCornerRadius(c.Dp(6));
        latar.SetColor(utama ? Pulpen : Kertas);
        if (!utama) latar.SetStroke(c.Dp(1), Garis);
        b.Background = Riak(latar);
        b.Click += (_, _) => klik();
        return b;
    }

    /// <summary>Tombol tanpa bingkai untuk tindakan yang lebih jarang.</summary>
    public static TextView Tautan(Context c, string teks, Action klik, Color? warna = null)
    {
        var t = Teks(c, teks, 16, warna ?? Pulpen, true);
        t.SetMinHeight(c.Dp(48));
        t.Gravity = GravityFlags.CenterVertical;
        t.DapatDisentuh(klik);
        return t;
    }

    public static void DapatDisentuh(this View v, Action klik)
    {
        v.Background = v.Background is { } b ? Riak(b) : Riak(null, new ColorDrawable(Color.White));
        v.Clickable = v.Focusable = true;
        v.Click += (_, _) => klik();
    }

    public static ImageButton TombolIkon(Context c, int ikon, string sebutan, Action klik)
    {
        var b = new ImageButton(c) { ContentDescription = sebutan };
        b.SetImageResource(ikon);
        b.Background = Riak(null);
        b.Click += (_, _) => klik();
        return b;
    }

    public static View Pembatas(Context c, Color? warna = null)
    {
        var g = new View(c);
        g.SetBackgroundColor(warna ?? Garis);
        return g;
    }

    public static TextView Kotak(Context c, string teks, Color latar, Color warna)
    {
        var t = Teks(c, teks, 16, warna);
        t.SetBackgroundColor(latar);
        t.SetPadding(c.Dp(12), c.Dp(10), c.Dp(12), c.Dp(10));
        return t;
    }

    public static ScrollView Gulung(Context c, View isi)
    {
        var s = new ScrollView(c) { FillViewport = true };
        s.AddView(isi);
        return s;
    }

    public static EditText Isian(Context c, string sebutan)
    {
        var e = new EditText(c) { ContentDescription = sebutan };
        Rapikan(e, sebutan);
        return e;
    }

    /// <summary>Isian yang dipilih dari daftar atau kalender, bukan diketik.</summary>
    public static TextView Pilihan(Context c, Action klik)
    {
        var t = Teks(c, "", 18, Tinta);
        t.SetPadding(c.Dp(4), 0, c.Dp(4), 0);
        t.SetMinHeight(c.Dp(48));
        t.Gravity = GravityFlags.CenterVertical;
        t.JadikanIsian();
        t.Clickable = t.Focusable = true;
        t.Click += (_, _) => klik();
        return t;
    }

    public static void PilihTanggal(Context c, DateOnly? awal, Action<DateOnly> dipilih)
    {
        var t = awal ?? DateOnly.FromDateTime(DateTime.Today);
        var d = new DatePickerDialog(c, (_, e) => dipilih(DateOnly.FromDateTime(e.Date)), t.Year, t.Month - 1, t.Day);
        d.DatePicker.MaxDate = Java.Lang.JavaSystem.CurrentTimeMillis();
        d.Show();
    }

    public static void Rapikan(EditText e, string sebutan)
    {
        e.ContentDescription = sebutan;
        e.SetTextSize(ComplexUnitType.Sp, 18);
        e.SetTextColor(Tinta);
        e.SetPadding(e.Context!.Dp(4), e.Context!.Dp(10), e.Context!.Dp(4), e.Context!.Dp(10));
        e.JadikanIsian();
    }

    public static string Tanggal(DateOnly? t) => t?.ToString("d MMMM yyyy", Angka.Indonesia) ?? "Belum ada tanggal";

    /// <summary>"21 sampai 27 Desember", ditambah tahun kalau bukan tahun ini.</summary>
    public static string Minggu(DateOnly senin)
    {
        var minggu = senin.AddDays(6);
        var tahun = minggu.Year == DateTime.Today.Year ? "" : " yyyy";
        return senin.Month == minggu.Month
            ? $"{senin.Day} sampai {minggu.ToString("d MMMM" + tahun, Angka.Indonesia)}"
            : $"{senin.ToString("d MMM", Angka.Indonesia)} sampai {minggu.ToString("d MMM" + tahun, Angka.Indonesia)}";
    }

    /// <summary>Spasinya tidak bisa dipotong, supaya "Rp" tidak terpisah baris dari angkanya.</summary>
    public static string Rp(long n) => $"Rp\u00A0{Angka.Rupiah(n)}";

    public static string Ringkas(long n) => Math.Abs(n) switch
    {
        >= 1_000_000 => (n / 1_000_000m).ToString("0.#", Angka.Indonesia) + " jt",
        >= 1_000 => (n / 1_000m).ToString("0", Angka.Indonesia) + " rb",
        _ => Angka.Rupiah(n),
    };

    public static void Tanya(Context c, string judul, string pesan, string ya, string tidak, Action lanjut) =>
        new AlertDialog.Builder(c).SetTitle(judul)!.SetMessage(pesan)!.SetPositiveButton(ya, (_, _) => lanjut())!.SetNegativeButton(tidak, (_, _) => { })!.Show();
}

/// <summary>Kotak isian rupiah yang memberi titik ribuan sambil diketik.</summary>
public sealed class KotakRupiah : EditText
{
    bool mengisi;
    public event Action<long?>? Diubah;

    public KotakRupiah(Context c, string sebutan, bool bolehMinus = false) : base(c)
    {
        Ui.Rapikan(this, sebutan);
        KeyListener = DigitsKeyListener.GetInstance(bolehMinus ? "0123456789.-" : "0123456789.");
        SetRawInputType(InputTypes.ClassNumber | (bolehMinus ? InputTypes.NumberFlagSigned : 0));
        SetFilters([new InputFilterLengthFilter(16)]);
        Gravity = GravityFlags.End;
        SetSelectAllOnFocus(true);
        AfterTextChanged += (_, _) =>
        {
            if (mengisi) return;
            var t = Text ?? "";
            int sesudah = t[Math.Clamp(SelectionEnd, 0, t.Length)..].Count(char.IsAsciiDigit);
            var n = Nilai;
            if (n is not null)
            {
                Isi(n);
                int p = Text!.Length;
                for (int digit = 0; p > 0 && digit < sesudah; p--) if (char.IsAsciiDigit(Text![p - 1])) digit++;
                SetSelection(p);
            }
            Diubah?.Invoke(n);
        };
    }

    public long? Nilai
    {
        get
        {
            var t = Text ?? "";
            var digit = string.Concat(t.Where(char.IsAsciiDigit));
            return digit.Length is 0 or > 12 ? null : t.StartsWith('-') ? -long.Parse(digit) : long.Parse(digit);
        }
    }

    public void Isi(long? n)
    {
        mengisi = true;
        Text = n is { } v ? Angka.Rupiah(v) : "";
        mengisi = false;
    }
}
