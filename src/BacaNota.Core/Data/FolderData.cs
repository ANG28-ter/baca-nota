namespace BacaNota.Core;

/// <summary>Letak semua data aplikasi (PRD bagian 9).</summary>
public sealed class FolderData
{
    public FolderData(string akar)
    {
        Akar = akar;
        foreach (var d in new[] { Akar, Foto, Ekspor, Cadangan }) Directory.CreateDirectory(d);
    }

    public string Akar { get; }
    public string Database => Path.Combine(Akar, "database.sqlite");
    public string Foto => Path.Combine(Akar, "foto");
    public string Ekspor => Path.Combine(Akar, "ekspor");
    public string Cadangan => Path.Combine(Akar, "backup");
    public string Pengaturan => Path.Combine(Akar, "pengaturan.json");
}
