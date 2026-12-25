public abstract class FolderSementara : IDisposable
{
    protected readonly FolderData Folder = new(Path.Combine(Path.GetTempPath(), "bacanota-tes-" + Guid.NewGuid().ToString("N")));
    public void Dispose() { Directory.Delete(Folder.Akar, true); GC.SuppressFinalize(this); }

    protected static Nota Nota(string toko, DateOnly tanggal, long harga, long? kategori, StatusNota status = StatusNota.Selesai) => new()
    {
        Tanggal = tanggal, NamaToko = toko, Total = harga, Status = status,
        Item = [new() { Nama = "Barang", Jumlah = 1, HargaSatuan = harga, Subtotal = harga, KategoriId = kategori }],
    };
}
