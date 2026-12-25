using System.Text.Json;

namespace BacaNota.Core;

public sealed class Pengaturan
{
    /// <summary>Nama perangkat kamera terakhir yang dipilih.</summary>
    public string? Kamera { get; set; }
    /// <summary>Tinggi gambar kamera: 720 (1280×720) atau 1080 (1920×1080).</summary>
    public int TinggiKamera { get; set; } = 1080;
    /// <summary>Minta kamera mengirim JPEG (MJPG). Meringankan jalur USB dan biasanya menaikkan fps.</summary>
    public bool KameraJpeg { get; set; } = true;
    /// <summary>Putaran gambar kamera dalam kelipatan 90 derajat searah jarum jam (0 sampai 3).</summary>
    public int Putaran { get; set; }
    /// <summary>Kualitas JPEG foto yang disimpan.</summary>
    public int KualitasFoto { get; set; } = 80;
    /// <summary>Selisih total dan jumlah item yang masih dianggap pembulatan, dalam rupiah.</summary>
    public long Toleransi { get; set; } = 100;

    static readonly JsonSerializerOptions Opsi = new() { WriteIndented = true };

    public static Pengaturan Muat(FolderData folder)
    {
        try
        {
            return File.Exists(folder.Pengaturan) ? JsonSerializer.Deserialize<Pengaturan>(File.ReadAllText(folder.Pengaturan)) ?? new() : new();
        }
        catch (JsonException) { return new(); }
    }

    public void Simpan(FolderData folder)
    {
        var sementara = folder.Pengaturan + ".tmp";
        File.WriteAllText(sementara, JsonSerializer.Serialize(this, Opsi));
        File.Move(sementara, folder.Pengaturan, true);
    }
}
