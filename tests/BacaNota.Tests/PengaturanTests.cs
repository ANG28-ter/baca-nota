public class PengaturanTests : FolderSementara
{
    [Fact]
    public void Pengaturan_tersimpan_dan_dimuat_lagi()
    {
        var p = Pengaturan.Muat(Folder);
        Assert.Null(p.Kamera);
        p.Kamera = "Iriun Webcam";
        p.Simpan(Folder);
        Assert.Equal("Iriun Webcam", Pengaturan.Muat(Folder).Kamera);
    }

    [Theory]
    [InlineData("{ rusak")]
    [InlineData("null")]
    public void Berkas_pengaturan_rusak_kembali_ke_bawaan(string isi)
    {
        File.WriteAllText(Folder.Pengaturan, isi);
        Assert.Null(Pengaturan.Muat(Folder).Kamera);
    }
}
