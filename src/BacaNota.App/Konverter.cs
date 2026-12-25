using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using BacaNota.Core;

namespace BacaNota.App;

/// <summary>long atau long? ke teks "12.500" dan sebaliknya. Isian yang bukan angka ditolak dan kotaknya diberi garis merah.</summary>
public sealed class RupiahKonverter : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) => value is long n ? Angka.Rupiah(n) : "";
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c)
    {
        var teks = (value as string)?.Trim() ?? "";
        if (teks.Length == 0) return t == typeof(long?) ? null : 0L;
        return Angka.CobaRupiah(teks, out var n) ? n : DependencyProperty.UnsetValue;
    }
}

public sealed class JumlahKonverter : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) => value is decimal n ? Angka.JumlahTeks(n) : "";
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        Angka.CobaJumlah(value as string ?? "", out var n) ? n : DependencyProperty.UnsetValue;
}

/// <summary>true menjadi terlihat. Parameter "balik" untuk kebalikannya.</summary>
public sealed class TampilKonverter : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c)
    {
        bool ya = value switch { bool b => b, int n => n > 0, null => false, string s => s.Length > 0, _ => true };
        return ya ^ (p as string == "balik") ? Visibility.Visible : Visibility.Collapsed;
    }
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) => Binding.DoNothing;
}

/// <summary>Warna rangkap nota: putih selesai, kuning perlu review, merah jambu baru.</summary>
public sealed class WarnaStatusKonverter : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) => (Brush)Application.Current.FindResource(value switch
    {
        StatusNota.PerluReview => "Kuning",
        StatusNota.Baru => "MerahJambu",
        _ => "Kertas",
    });
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) => Binding.DoNothing;
}
