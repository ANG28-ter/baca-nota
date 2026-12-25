using System.Security.Cryptography;

namespace BacaNota.Core;

public sealed class DiskPenuhException(string pesan) : IOException(pesan);

/// <summary>Menyimpan foto JPEG dengan nama dari hash isinya, jadi foto yang sama tidak tersimpan dua kali.</summary>
public sealed class PenyimpanFoto(FolderData folder, Func<long>? ruangKosong = null)
{
    /// <summary>Sisa ruang yang dijaga supaya database masih bisa ditulis.</summary>
    public const long RuangMinimum = 100L * 1024 * 1024;

    readonly Func<long> ruangKosong = ruangKosong ?? (() => new DriveInfo(Path.GetFullPath(folder.Akar)).AvailableFreeSpace);

    public string PathLengkap(string nama) => Path.Combine(folder.Foto, nama);

    public string Simpan(byte[] jpeg)
    {
        var nama = Convert.ToHexStringLower(SHA256.HashData(jpeg)) + ".jpg";
        var tujuan = PathLengkap(nama);
        if (File.Exists(tujuan)) return nama;
        if (ruangKosong() < RuangMinimum + jpeg.Length)
            throw new DiskPenuhException("Ruang disk hampir habis, jadi foto tidak disimpan. Kosongkan ruang disk lalu coba lagi.");

        var sementara = tujuan + ".tmp";
        try
        {
            File.WriteAllBytes(sementara, jpeg);
            File.Move(sementara, tujuan, true);
        }
        catch (IOException e) when ((e.HResult & 0xFFFF) is 112 or 39) // ERROR_DISK_FULL, ERROR_HANDLE_DISK_FULL
        {
            File.Delete(sementara);
            throw new DiskPenuhException("Disk penuh, jadi foto tidak disimpan. Kosongkan ruang disk lalu coba lagi.");
        }
        return nama;
    }
}
