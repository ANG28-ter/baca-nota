using System.Windows;
using System.Windows.Controls;

namespace BacaNota.App;

/// <summary>Dialog dengan tombol yang menyebut tindakannya, bukan "Yes/No" bawaan Windows.</summary>
public static class Dialog
{
    public static void Beritahu(Window? pemilik, string judul, string pesan) => Buka(pemilik, judul, pesan, "Mengerti", null);

    /// <param name="buangData">Tindakannya menghapus atau membuang isian: Enter memilih <paramref name="batal"/>, bukan melanjutkan.</param>
    public static bool Tanya(Window? pemilik, string judul, string pesan, string lanjut, string batal, bool buangData = false) => Buka(pemilik, judul, pesan, lanjut, batal, buangData);

    static bool Buka(Window? pemilik, string judul, string pesan, string lanjut, string? batal, bool buangData = false)
    {
        var w = new Window
        {
            Title = "Baca Nota", Width = 460, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            Style = (Style)Application.Current.FindResource("Jendela"), Background = (System.Windows.Media.Brush)Application.Current.FindResource("Kertas"),
            ShowInTaskbar = pemilik is null,
            WindowStartupLocation = pemilik is { IsVisible: true } ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
        };
        if (pemilik is { IsVisible: true }) w.Owner = pemilik;

        var tombol = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 24, 0, 0) };
        if (batal is not null) tombol.Children.Add(new Button { Content = batal, IsCancel = true, IsDefault = buangData, Margin = new(0, 0, 8, 0) });
        var ya = new Button { Content = lanjut, IsDefault = !buangData, IsCancel = batal is null, Style = (Style)Application.Current.FindResource("TombolUtama") };
        ya.Click += (_, _) => w.DialogResult = true;
        tombol.Children.Add(ya);

        w.Content = new StackPanel
        {
            Margin = new(24),
            Children =
            {
                new TextBlock { Text = judul, Style = (Style)Application.Current.FindResource("Judul2"), Margin = new(0, 0, 0, 8) },
                new TextBlock { Text = pesan, TextWrapping = TextWrapping.Wrap, LineHeight = 21 },
                tombol,
            },
        };
        return w.ShowDialog() == true;
    }
}
