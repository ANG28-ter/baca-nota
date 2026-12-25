using System.IO.Compression;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace BacaNota.Core;

/// <summary>Cadangan berisi database dan semua foto dalam satu arsip ZIP.</summary>
public static partial class Cadangan
{
    const string EntriDatabase = "database.sqlite";

    [GeneratedRegex(@"^foto/([0-9a-f]{64}\.jpg)$")]
    private static partial Regex EntriFoto();

    public static void Buat(FolderData folder, string tujuan)
    {
        var salinan = Path.Combine(folder.Akar, $".salinan-{Guid.NewGuid():N}.sqlite");
        var sementara = tujuan + ".tmp";
        try
        {
            // API backup SQLite menghasilkan salinan yang utuh walaupun database sedang dipakai.
            using (var asal = new SqliteConnection(GudangData.StringKoneksi(folder.Database, SqliteOpenMode.ReadWrite)))
            using (var salin = new SqliteConnection(GudangData.StringKoneksi(salinan)))
            {
                asal.Open();
                salin.Open();
                asal.BackupDatabase(salin);
            }
            File.Delete(sementara);
            using (var zip = ZipFile.Open(sementara, ZipArchiveMode.Create))
            {
                zip.CreateEntryFromFile(salinan, EntriDatabase);
                foreach (var f in Directory.EnumerateFiles(folder.Foto, "*.jpg")) // JPEG sudah terkompresi
                    zip.CreateEntryFromFile(f, "foto/" + Path.GetFileName(f), CompressionLevel.NoCompression);
            }
            File.Move(sementara, tujuan, true);
        }
        finally
        {
            File.Delete(salinan);
            File.Delete(sementara);
        }
    }

    /// <summary>
    /// Mengganti data dengan isi arsip. Arsip diperiksa dulu, data sekarang dicadangkan, dan database diganti
    /// paling akhir, sehingga kegagalan di tengah jalan tidak merusak data yang ada.
    /// </summary>
    public static void Pulihkan(FolderData folder, string arsip)
    {
        var sementara = Path.Combine(folder.Akar, $".pulih-{Guid.NewGuid():N}.sqlite");
        try
        {
            using var zip = BukaArsip(arsip);
            var db = zip.GetEntry(EntriDatabase) ?? throw new InvalidDataException("Berkas ini bukan cadangan Baca Nota.");
            db.ExtractToFile(sementara);
            if (!Sehat(sementara)) throw new InvalidDataException("Database di dalam cadangan ini rusak atau dibuat oleh versi yang lebih baru.");

            var cap = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            bool sekarangSehat = File.Exists(folder.Database) && Sehat(folder.Database);
            if (sekarangSehat) Buat(folder, Path.Combine(folder.Cadangan, $"sebelum-pulih-{cap}.zip"));

            foreach (var e in zip.Entries)
                if (EntriFoto().Match(e.FullName) is { Success: true } m)
                {
                    var foto = Path.Combine(folder.Foto, m.Groups[1].Value);
                    if (!File.Exists(foto)) e.ExtractToFile(foto);
                }

            if (!sekarangSehat && File.Exists(folder.Database))
                File.Move(folder.Database, Path.Combine(folder.Akar, $"database.rusak-{cap}.sqlite"));
            File.Delete(folder.Database + "-journal"); // jurnal lama akan merusak database yang baru
            File.Move(sementara, folder.Database, true);
        }
        finally { File.Delete(sementara); }
    }

    public static FileInfo? Terakhir(FolderData folder) =>
        new DirectoryInfo(folder.Cadangan).EnumerateFiles("*.zip").MaxBy(f => f.LastWriteTimeUtc);

    static ZipArchive BukaArsip(string arsip)
    {
        try { return ZipFile.OpenRead(arsip); }
        catch (InvalidDataException e) { throw new InvalidDataException("Berkas ini bukan arsip cadangan yang utuh.", e); }
    }

    static bool Sehat(string path)
    {
        try
        {
            using var db = new SqliteConnection(GudangData.StringKoneksi(path, SqliteOpenMode.ReadWrite));
            db.Open();
            using var c = db.CreateCommand();
            c.CommandText = "PRAGMA quick_check(1)";
            if (c.ExecuteScalar() as string != "ok") return false;
            c.CommandText = "PRAGMA user_version";
            return Convert.ToInt32(c.ExecuteScalar()) is > 0 and <= GudangData.VersiSkema;
        }
        catch (SqliteException e) when (GudangData.Rusak(e)) { return false; }
    }
}
