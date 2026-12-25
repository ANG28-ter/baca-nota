using BacaNota.Core;
using OpenCvSharp;

namespace BacaNota.App;

/// <summary>Bagian-bagian aplikasi yang dipakai bersama oleh semua layar.</summary>
public sealed class Layanan : IDisposable
{
    readonly MesinOcr mesin = new();
    readonly PembacaNota pembaca;

    public Layanan(FolderData folder, GudangData gudang)
    {
        Folder = folder;
        Gudang = gudang;
        Foto = new PenyimpanFoto(folder);
        Pengaturan = Pengaturan.Muat(folder);
        pembaca = new PembacaNota(mesin.Baca, PembacaTulisan.Baca);
    }

    public FolderData Folder { get; }
    public GudangData Gudang { get; private set; }
    public PenyimpanFoto Foto { get; }
    public Pengaturan Pengaturan { get; }
    public static DateOnly HariIni => DateOnly.FromDateTime(DateTime.Today);

    public HasilEkstraksi BacaFoto(Mat foto) => pembaca.Baca(foto, Gudang.TokoDikenal(), Gudang.KoreksiNamaToko, HariIni).Ekstraksi;

    public void Pulihkan(string arsip)
    {
        Cadangan.Pulihkan(Folder, arsip);
        Gudang = new GudangData(Folder);
    }

    public void SimpanPengaturan() => Pengaturan.Simpan(Folder);
    public void Dispose() => mesin.Dispose();
}

/// <summary>Layar di area utama. Bisa menahan perpindahan (misalnya ada isian yang belum disimpan).</summary>
public interface ILayar
{
    bool BolehTutup() => true;
    void Tutup() { }
}
