using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using BacaNota.Core;

namespace BacaNota.App;

public partial class App : Application
{
    Mutex? penanda;
    FolderData? folder;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Tanggal dan angka tampil dengan format Indonesia apa pun pengaturan Windows-nya.
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("id-ID")));
        Thread.CurrentThread.CurrentCulture = Angka.Indonesia;
        // Tanpa perangkat Direct3D: hemat sekitar 50 MB RAM, dan tampilan sesederhana ini tidak butuh GPU.
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        // Pindah kotak dengan Tab langsung memilih isinya, supaya koreksi tinggal ketik.
        EventManager.RegisterClassHandler(typeof(TextBox), UIElement.GotKeyboardFocusEvent, new RoutedEventHandler((s, _) => ((TextBox)s).SelectAll()));
        DispatcherUnhandledException += TanganiGalat;
        ShutdownMode = ShutdownMode.OnExplicitShutdown; // dialog sebelum jendela utama tidak boleh menutup aplikasi

        // Data ada di LocalAppData, bukan Documents, karena Documents sering disinkronkan OneDrive ke luar komputer.
        folder = new FolderData(Environment.GetEnvironmentVariable("BACANOTA_DATA")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AplikasiNota"));

        penanda = new Mutex(true, "BacaNota-" + NamaToko.Normal(folder.Akar).Replace(' ', '-'), out bool pertama);
        if (!pertama)
        {
            Dialog.Beritahu(null, "Baca Nota sudah terbuka", "Aplikasi ini hanya bisa dibuka satu kali. Cari jendelanya di bilah tugas.");
            Shutdown();
            return;
        }

        if (BukaData(folder) is not { } gudang) { Shutdown(); return; }
        MainWindow = new MainWindow(new Layanan(folder, gudang));
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        MainWindow.Show();
    }

    static GudangData? BukaData(FolderData folder)
    {
        while (true)
        {
            try { return new GudangData(folder); }
            catch (DatabaseRusakException)
            {
                if (Cadangan.Terakhir(folder) is { } c)
                {
                    if (!Dialog.Tanya(null, "Data nota rusak", $"Database tidak bisa dibaca. Cadangan terakhir dibuat {c.LastWriteTime.ToString("d MMMM yyyy, HH:mm", Angka.Indonesia)}. Berkas yang rusak tetap disimpan.", "Pulihkan cadangan", "Tutup aplikasi"))
                        return null;
                    try { Cadangan.Pulihkan(folder, c.FullName); continue; }
                    catch (Exception e) when (e is IOException or InvalidDataException) { Dialog.Beritahu(null, "Cadangan tidak bisa dipulihkan", e.Message); return null; }
                }
                if (!Dialog.Tanya(null, "Data nota rusak", $"Database tidak bisa dibaca dan belum ada cadangan di {folder.Cadangan}. Anda bisa mulai dengan data kosong. Berkas yang rusak tetap disimpan.", "Mulai data kosong", "Tutup aplikasi"))
                    return null;
                File.Move(folder.Database, Path.Combine(folder.Akar, $"database.rusak-{DateTime.Now:yyyyMMdd-HHmmss}.sqlite"));
                File.Delete(folder.Database + "-journal");
            }
            catch (InvalidOperationException e)
            {
                Dialog.Beritahu(null, "Data tidak bisa dibuka", e.Message);
                return null;
            }
        }
    }

    void TanganiGalat(object s, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        Catat(folder, e.Exception);
        Dialog.Beritahu(MainWindow, "Terjadi kesalahan", $"{e.Exception.Message}\n\nData yang sudah disimpan tidak berubah. Rinciannya dicatat di galat.log dalam folder data.");
    }

    public static void Catat(FolderData? folder, Exception galat)
    {
        if (folder is null) return;
        try { File.AppendAllText(Path.Combine(folder.Akar, "galat.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {galat}\n\n"); }
        catch (IOException) { } // disk penuh: pesan di layar sudah cukup
    }

    protected override void OnExit(ExitEventArgs e)
    {
        (MainWindow as MainWindow)?.Layanan.Dispose();
        penanda?.Dispose();
        base.OnExit(e);
    }
}
