// Mengukur akurasi dan waktu baca pada folder foto berlabel (PRD bagian 13).
//   BacaNota.Evaluasi <folder> [--rinci] [--teks] [--thread N] [--lewati N] [--ambil N]
// Setiap foto (jpg/png) butuh label JSON bernama sama. Lihat evaluasi/README.md.
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using BacaNota.Core;

if (args.Length == 0 || !Directory.Exists(args[0]))
{
    Console.Error.WriteLine("Pakai: BacaNota.Evaluasi <folder> [--rinci] [--teks] [--thread N] [--lewati N] [--ambil N]");
    return 1;
}
bool rinci = args.Contains("--rinci"), teks = args.Contains("--teks");
int Opsi(string nama, int bawaan) => Array.IndexOf(args, nama) is >= 0 and var i ? int.Parse(args[i + 1]) : bawaan;

var foto = Directory.EnumerateFiles(args[0]).Where(f => Path.GetExtension(f).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png")
    .Where(f => File.Exists(Path.ChangeExtension(f, ".json"))).Order().Skip(Opsi("--lewati", 0)).Take(Opsi("--ambil", int.MaxValue)).ToList();
if (foto.Count == 0) { Console.Error.WriteLine("Tidak ada foto yang punya label JSON di folder ini."); return 1; }

using var mesin = new MesinOcr(thread: Array.IndexOf(args, "--thread") >= 0 ? Opsi("--thread", 0) : null);
var pembaca = new PembacaNota(mesin.Baca, PembacaTulisan.Baca);
var hariIni = DateOnly.FromDateTime(DateTime.Now);
var total = new Hitung(); var tanggal = new Hitung(); var toko = new Hitung(); var ingat = new Hitung(); var tepat = new Hitung(); var banyak = new Hitung();
int diamDiam = 0, banyakDiam = 0, review = 0, tepi = 0, buram = 0, gelap = 0, terpotong = 0;
var waktu = new List<double>();
var proses = Process.GetCurrentProcess();
var csv = new List<string> { "foto;total_benar;total_baca;total_cocok;item_benar;item_baca;item_cocok;perlu_review;ketajaman;kecerahan;ms" };

using (var pemanasan = Foto.Muat(foto[0])) mesin.Baca(pemanasan); // waktu muat model tidak dihitung per foto

foreach (var f in foto)
{
    var label = Label.Baca(Path.ChangeExtension(f, ".json"));
    using var gambar = Foto.Muat(f);
    var jam = Stopwatch.StartNew();
    var sudut = DeteksiNota.Cari(gambar);
    var kualitas = PemeriksaKualitas.Periksa(gambar, sudut);
    var hasil = pembaca.Baca(gambar, [], _ => null, hariIni);
    waktu.Add(jam.Elapsed.TotalMilliseconds);

    var h = hasil.Ekstraksi;
    if (sudut is not null) tepi++;
    if (kualitas.Buram) buram++;
    if (kualitas.Gelap) gelap++;
    if (kualitas.Terpotong) terpotong++;
    if (label.Total is { } t) total.Catat(h.Total == t);
    if (label.Tanggal is { } tgl) tanggal.Catat(h.Tanggal == tgl);
    if (label.Toko is { } nama) toko.Catat(NamaToko.Kemiripan(h.NamaToko ?? "", nama) >= 0.8);

    var sisa = h.Item.ToList();
    int cocok = 0;
    foreach (var i in label.Item)
    {
        var pas = sisa.FirstOrDefault(s => s.Subtotal == i.Subtotal && NamaToko.Kemiripan(s.Nama, i.Nama) >= 0.6);
        ingat.Catat(pas is not null);
        if (pas is null) continue;
        if (i.Jumlah is { } j)
        {
            banyak.Catat(pas.Jumlah == j);
            if (pas.Jumlah != j && !pas.Ragu) banyakDiam++;
        }
        sisa.Remove(pas);
        cocok++;
    }
    for (int i = 0; i < h.Item.Count; i++) tepat.Catat(i < cocok);

    bool perluReview = h.RaguTotal || h.Item.Count == 0 || h.Item.Any(i => i.Ragu);
    if (perluReview) review++;
    else if (label.Total is not null && h.Total != label.Total) diamDiam++; // kesalahan yang tidak terlihat pengguna
    csv.Add(FormattableString.Invariant($"{Path.GetFileName(f)};{label.Total};{h.Total};{(label.Total is null ? "" : label.Total == h.Total ? "ya" : "tidak")};{label.Item.Count};{h.Item.Count};{cocok};{(perluReview ? "ya" : "tidak")};{kualitas.Ketajaman:F1};{kualitas.Kecerahan:F0};{waktu[^1]:F0}"));

    bool salah = label.Total is not null && h.Total != label.Total || cocok != label.Item.Count || sisa.Count > 0;
    if (rinci && salah)
    {
        Console.WriteLine($"--- {Path.GetFileName(f)}  total {h.Total} (label {label.Total})  tajam {kualitas.Ketajaman:F1} terang {kualitas.Kecerahan:F0} tepi {(sudut is null ? "tidak" : "ya")}");
        Console.WriteLine("  baca : " + string.Join(" | ", h.Item.Select(i => $"{i.Nama} {i.Jumlah}x{i.HargaSatuan}={i.Subtotal}")));
        Console.WriteLine("  label: " + string.Join(" | ", label.Item.Select(i => $"{i.Nama} {i.Subtotal}")));
        if (teks) foreach (var b in hasil.Baris) Console.WriteLine($"      {b.Yakin:F2}  {b.Teks}");
    }
}

waktu.Sort();
proses.Refresh();
Console.WriteLine($"""

    Foto diuji                 : {foto.Count}
    Total benar                : {total}
    Tanggal benar              : {tanggal}
    Nama toko benar            : {toko}
    Item ditemukan (recall)    : {ingat}
    Item yang benar (presisi)  : {tepat}
    Banyaknya benar            : {banyak}, salah tanpa tanda {banyakDiam}
    Nota perlu review          : {review}/{foto.Count} ({100.0 * review / foto.Count:F0}%)
    Total salah tanpa tanda    : {diamDiam}/{foto.Count}
    Tepi nota ditemukan        : {tepi}/{foto.Count}
    Peringatan kualitas        : buram {buram}, gelap {gelap}, terpotong {terpotong}
    Waktu per foto             : median {waktu[waktu.Count / 2]:F0} ms, terlama {waktu[^1]:F0} ms
    Puncak RAM                 : {proses.PeakWorkingSet64 >> 20} MB
    """);
File.WriteAllLines(Path.Combine(args[0], "hasil-evaluasi.csv"), csv);
return 0;

sealed class Hitung
{
    int benar, semua;
    public void Catat(bool ya) { semua++; if (ya) benar++; }
    public override string ToString() => semua == 0 ? "tidak ada label" : $"{benar}/{semua} ({100.0 * benar / semua:F0}%)";
}

/// <summary>Label manual. Format sendiri: tanggal, toko, total, item[]. Format dataset CORD juga dikenali.</summary>
sealed record Label(DateOnly? Tanggal, string? Toko, long? Total, List<(string Nama, long Subtotal, decimal? Jumlah)> Item)
{
    public static Label Baca(string path)
    {
        using var dok = JsonDocument.Parse(File.ReadAllText(path));
        var r = dok.RootElement;
        if (r.TryGetProperty("menu", out var menu) | r.TryGetProperty("sub_total", out var sub) | r.TryGetProperty("total", out var tot) && tot.ValueKind != JsonValueKind.Number)
        {
            var item = new List<(string, long, decimal?)>();
            foreach (var m in menu.ValueKind == JsonValueKind.Array ? menu.EnumerateArray().ToList() : menu.ValueKind == JsonValueKind.Object ? [menu] : [])
                if (Teks(m, "nm") is { } nm && Uang(m, "price") is > 0 and { } harga) item.Add((nm, harga, Regex.Match(Teks(m, "cnt") ?? "", @"\d+") is { Success: true } c ? int.Parse(c.Value) : null));
            return new(null, null, Uang(tot, "total_price"), item);
        }
        return new(
            Teks(r, "tanggal") is { } t ? DateOnly.ParseExact(t, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
            Teks(r, "toko"),
            r.TryGetProperty("total", out var n) && n.ValueKind == JsonValueKind.Number ? n.GetInt64() : null,
            r.TryGetProperty("item", out var daftar) ? daftar.EnumerateArray().Select(i => (Teks(i, "nama") ?? "", i.GetProperty("subtotal").GetInt64(), i.TryGetProperty("jumlah", out var j) ? j.GetDecimal() : default(decimal?))).ToList() : []);
    }

    static string? Teks(JsonElement e, string nama) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(nama, out var v) ? v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.Array => string.Join(' ', v.EnumerateArray().Select(x => x.ToString())),
            _ => null,
        } : null;

    static long? Uang(JsonElement e, string nama) => Teks(e, nama) is { } t && Angka.CobaRupiah(t, out var n) ? n : null;
}
