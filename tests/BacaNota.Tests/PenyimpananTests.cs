using System.IO.Compression;
using System.Text;
using ClosedXML.Excel;

public class PenyimpananTests : FolderSementara
{
    static readonly byte[] Jpeg = [0xFF, 0xD8, 1, 2, 3, 0xFF, 0xD9];
    static readonly DateOnly Tgl = new(2026, 12, 23);

    [Fact]
    public void Foto_dinamai_dari_hash_isinya()
    {
        var p = new PenyimpanFoto(Folder);
        var nama = p.Simpan(Jpeg);
        Assert.Equal(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Jpeg)) + ".jpg", nama);
        Assert.Equal(Jpeg, File.ReadAllBytes(p.PathLengkap(nama)));
        Assert.Equal(nama, p.Simpan(Jpeg));
        Assert.Single(Directory.GetFiles(Folder.Foto));
    }

    [Fact]
    public void Disk_hampir_penuh_menghentikan_penyimpanan_foto()
    {
        var p = new PenyimpanFoto(Folder, () => 10_000_000);
        Assert.Throws<DiskPenuhException>(() => p.Simpan(Jpeg));
        Assert.Empty(Directory.GetFiles(Folder.Foto));
    }

    (List<Nota>, List<Kategori>) Contoh()
    {
        var g = new GudangData(Folder);
        var k = g.DaftarKategori();
        var n = Nota("Toko; \"Jaya\"", Tgl, 12500, k[0].Id);
        n.Item[0].Nama = "=1+1"; n.Item[0].Jumlah = 0.5m; n.Penyesuaian = -500; n.Total = 12000;
        g.Simpan(n, []);
        return (g.Daftar(), g.DaftarKategori(true));
    }

    [Fact]
    public void Csv_bisa_dibuka_excel_indonesia()
    {
        var (n, k) = Contoh();
        var f = Path.Combine(Folder.Ekspor, "a.csv");
        Ekspor.Csv(f, n, k);
        Assert.Equal([0xEF, 0xBB, 0xBF], File.ReadAllBytes(f)[..3]);
        var baris = File.ReadAllLines(f, Encoding.UTF8);
        Assert.Equal("Nota;Tanggal;Toko;Barang;Banyaknya;Harga satuan;Jumlah;Kategori;Total nota;Status", baris[0]);
        Assert.Equal($"1;2026-12-23;\"Toko; \"\"Jaya\"\"\";\"'=1+1\";0,5;12500;12500;{k[0].Nama};12000;Selesai", baris[1]);
        Assert.Equal("1;2026-12-23;\"Toko; \"\"Jaya\"\"\";Pajak, diskon, dan pembulatan;;;-500;;12000;Selesai", baris[2]);
    }

    [Fact]
    public void Xlsx_berisi_angka_dan_tanggal_asli()
    {
        var (n, k) = Contoh();
        var f = Path.Combine(Folder.Ekspor, "a.xlsx");
        Ekspor.Xlsx(f, n, k);
        using var wb = new XLWorkbook(f);
        var item = wb.Worksheet("Item");
        Assert.Equal(new DateTime(2026, 12, 23), item.Cell(2, 2).GetDateTime());
        Assert.Equal("=1+1", item.Cell(2, 4).GetString());
        Assert.False(item.Cell(2, 4).HasFormula);
        Assert.Equal(0.5, item.Cell(2, 5).GetDouble());
        Assert.Equal(12000, item.Cell(2, 7).GetDouble() + item.Cell(3, 7).GetDouble());
        Assert.Equal(12000, wb.Worksheet("Nota").Cell(2, 4).GetDouble());
    }

    [Fact]
    public void Cadangan_memulihkan_database_dan_foto()
    {
        var g = new GudangData(Folder);
        var foto = new PenyimpanFoto(Folder).Simpan(Jpeg);
        g.TambahNotaBaru(foto);
        var zip = Path.Combine(Folder.Cadangan, "c.zip");
        Cadangan.Buat(Folder, zip);

        g.Simpan(Nota("Setelah cadangan", Tgl, 1000, null), []);
        File.Delete(Path.Combine(Folder.Foto, foto));
        Cadangan.Pulihkan(Folder, zip);

        Assert.Equal(foto, Assert.Single(new GudangData(Folder).Daftar()).PathFoto);
        Assert.Equal(Jpeg, File.ReadAllBytes(Path.Combine(Folder.Foto, foto)));
        // Data sebelum dipulihkan tetap diselamatkan.
        var penyelamat = Assert.Single(Directory.GetFiles(Folder.Cadangan, "sebelum-pulih-*.zip"));
        Cadangan.Pulihkan(Folder, penyelamat);
        Assert.Equal(2, new GudangData(Folder).Daftar().Count);
    }

    [Fact]
    public void Database_rusak_bisa_dipulihkan_dan_berkas_rusaknya_disimpan()
    {
        new GudangData(Folder).TambahNotaBaru(null);
        var zip = Path.Combine(Folder.Cadangan, "c.zip");
        Cadangan.Buat(Folder, zip);
        File.WriteAllText(Folder.Database, new string('x', 5000));
        File.WriteAllText(Folder.Database + "-journal", "sisa jurnal");
        Cadangan.Pulihkan(Folder, zip);
        Assert.Single(new GudangData(Folder).Daftar());
        Assert.False(File.Exists(Folder.Database + "-journal"));
        Assert.Single(Directory.GetFiles(Folder.Akar, "database.rusak-*.sqlite"));
    }

    [Fact]
    public void Arsip_yang_salah_ditolak_tanpa_menyentuh_data()
    {
        new GudangData(Folder).TambahNotaBaru(null);
        var kosong = Path.Combine(Folder.Cadangan, "salah.zip");
        using (var z = ZipFile.Open(kosong, ZipArchiveMode.Create)) z.CreateEntry("lain.txt");
        Assert.Throws<InvalidDataException>(() => Cadangan.Pulihkan(Folder, kosong));

        var rusak = Path.Combine(Folder.Cadangan, "rusak.zip");
        using (var z = ZipFile.Open(rusak, ZipArchiveMode.Create))
        using (var w = new StreamWriter(z.CreateEntry("database.sqlite").Open())) w.Write(new string('x', 5000));
        Assert.Throws<InvalidDataException>(() => Cadangan.Pulihkan(Folder, rusak));

        var bukanZip = Path.Combine(Folder.Cadangan, "bukan.zip");
        File.WriteAllText(bukanZip, "halo");
        Assert.Throws<InvalidDataException>(() => Cadangan.Pulihkan(Folder, bukanZip));
        Assert.Single(new GudangData(Folder).Daftar());
    }

    [Fact]
    public void Berkas_asing_di_arsip_tidak_diekstrak()
    {
        new GudangData(Folder);
        var zip = Path.Combine(Folder.Cadangan, "c.zip");
        Cadangan.Buat(Folder, zip);
        using (var z = ZipFile.Open(zip, ZipArchiveMode.Update))
        using (var w = new StreamWriter(z.CreateEntry("foto/../../jahat.jpg").Open())) w.Write("x");
        Cadangan.Pulihkan(Folder, zip);
        Assert.Empty(Directory.GetFiles(Folder.Foto));
        Assert.False(File.Exists(Path.Combine(Folder.Akar, "..", "jahat.jpg")));
        Assert.False(File.Exists(Path.Combine(Folder.Akar, "jahat.jpg")));
    }

    [Fact]
    public void Cadangan_terakhir_adalah_yang_terbaru()
    {
        Assert.Null(Cadangan.Terakhir(Folder));
        new GudangData(Folder);
        foreach (var (nama, jam) in new[] { ("a.zip", 2), ("b.zip", 1) })
        {
            var f = Path.Combine(Folder.Cadangan, nama);
            Cadangan.Buat(Folder, f);
            File.SetLastWriteTime(f, new DateTime(2026, 1, 1, jam, 0, 0));
        }
        Assert.Equal("a.zip", Cadangan.Terakhir(Folder)!.Name);
    }
}
