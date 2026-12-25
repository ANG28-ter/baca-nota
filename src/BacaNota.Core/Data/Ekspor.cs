using ClosedXML.Excel;
using CsvHelper;

namespace BacaNota.Core;

public static class Ekspor
{
    static readonly string[] Kolom = ["Nota", "Tanggal", "Toko", "Barang", "Banyaknya", "Harga satuan", "Jumlah", "Kategori", "Total nota", "Status"];

    public static string NamaStatus(StatusNota s) => s switch { StatusNota.Selesai => "Selesai", StatusNota.PerluReview => "Perlu review", _ => "Baru" };

    sealed record BarisEkspor(Nota Nota, string Barang, decimal? Banyaknya, long? Harga, long Jumlah, string? Kategori);

    // Penyesuaian menjadi baris tersendiri supaya kolom Jumlah bisa langsung dijumlahkan.
    static IEnumerable<BarisEkspor> Susun(IReadOnlyList<Nota> nota, IReadOnlyList<Kategori> kategori)
    {
        var nama = kategori.ToDictionary(k => k.Id, k => k.Nama);
        foreach (var n in nota)
        {
            foreach (var i in n.Item)
                yield return new(n, i.Nama, i.Jumlah, i.HargaSatuan, i.Subtotal, i.KategoriId is { } k ? nama.GetValueOrDefault(k) : null);
            if (n.Penyesuaian != 0) yield return new(n, GudangData.NamaPenyesuaian, null, null, n.Penyesuaian, null);
        }
    }

    /// <summary>CSV dengan titik koma dan koma desimal, sesuai Excel berpengaturan Indonesia.</summary>
    public static void Csv(string path, IReadOnlyList<Nota> nota, IReadOnlyList<Kategori> kategori) => TulisAman(path, tujuan =>
    {
        // Teks dari OCR bisa diawali "=" atau "-"; Injection mencegah Excel menjalankannya sebagai rumus.
        var opsi = new CsvWriterOptions { Separator = ';', WriteByteOrderMark = true, Injection = CsvInjection.Escape, FormatProvider = Angka.Indonesia };
        using var w = CsvWriter.ToFile(tujuan, opsi);
        w.WriteHeader(Kolom);
        foreach (var b in Susun(nota, kategori))
        {
            w.WriteField(b.Nota.Id);
            w.WriteField(b.Nota.Tanggal?.ToString("yyyy-MM-dd"));
            w.WriteField(b.Nota.NamaToko);
            w.WriteField(b.Barang);
            w.WriteField(b.Banyaknya is { } j ? Angka.JumlahTeks(j) : null);
            w.WriteField(b.Harga);
            w.WriteField(b.Jumlah);
            w.WriteField(b.Kategori);
            w.WriteField(b.Nota.Total);
            w.WriteField(NamaStatus(b.Nota.Status));
            w.EndRecord();
        }
    });

    public static void Xlsx(string path, IReadOnlyList<Nota> nota, IReadOnlyList<Kategori> kategori) => TulisAman(path, tujuan =>
    {
        using var wb = new XLWorkbook();
        var item = Lembar(wb, "Item", Kolom);
        int r = 2;
        foreach (var b in Susun(nota, kategori))
        {
            item.Cell(r, 1).Value = b.Nota.Id;
            item.Cell(r, 2).Value = b.Nota.Tanggal?.ToDateTime(TimeOnly.MinValue);
            item.Cell(r, 3).SetValue(b.Nota.NamaToko);
            item.Cell(r, 4).SetValue(b.Barang);
            item.Cell(r, 5).Value = b.Banyaknya;
            item.Cell(r, 6).Value = b.Harga;
            item.Cell(r, 7).Value = b.Jumlah;
            item.Cell(r, 8).SetValue(b.Kategori ?? "");
            item.Cell(r, 9).Value = b.Nota.Total;
            item.Cell(r, 10).SetValue(NamaStatus(b.Nota.Status));
            r++;
        }
        Rapikan(item, 2, 6, 7, 9);

        var ringkas = Lembar(wb, "Nota", ["Nota", "Tanggal", "Toko", "Total", "Status"]);
        r = 2;
        foreach (var n in nota)
        {
            ringkas.Cell(r, 1).Value = n.Id;
            ringkas.Cell(r, 2).Value = n.Tanggal?.ToDateTime(TimeOnly.MinValue);
            ringkas.Cell(r, 3).SetValue(n.NamaToko);
            ringkas.Cell(r, 4).Value = n.Total;
            ringkas.Cell(r, 5).SetValue(NamaStatus(n.Status));
            r++;
        }
        Rapikan(ringkas, 2, 4);
        using var berkas = File.Create(tujuan);
        wb.SaveAs(berkas);
    });

    static IXLWorksheet Lembar(XLWorkbook wb, string nama, string[] kolom)
    {
        var ws = wb.Worksheets.Add(nama);
        for (int i = 0; i < kolom.Length; i++) ws.Cell(1, i + 1).SetValue(kolom[i]);
        ws.Row(1).Style.Font.Bold = true;
        ws.SheetView.FreezeRows(1);
        return ws;
    }

    static void Rapikan(IXLWorksheet ws, int kolomTanggal, params int[] kolomUang)
    {
        ws.Column(kolomTanggal).Style.DateFormat.Format = "dd/mm/yyyy";
        foreach (var k in kolomUang) ws.Column(k).Style.NumberFormat.Format = "#,##0";
        ws.Columns().AdjustToContents(1, 200);
    }

    // Ditulis ke berkas sementara dulu, supaya ekspor yang gagal tidak merusak berkas lama.
    static void TulisAman(string path, Action<string> tulis)
    {
        var sementara = path + ".tmp";
        try
        {
            tulis(sementara);
            File.Move(sementara, path, true);
        }
        finally { File.Delete(sementara); }
    }
}
