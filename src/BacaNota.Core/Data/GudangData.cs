using System.Globalization;
using Microsoft.Data.Sqlite;

namespace BacaNota.Core;

public sealed class DatabaseRusakException(string pesan, Exception? sebab = null) : Exception(pesan, sebab);
public sealed record RingkasanKategori(long? KategoriId, string Nama, long Total);
public sealed record TotalMinggu(DateOnly Senin, long Total);

/// <summary>Semua akses ke database SQLite. Setiap operasi membuka koneksi sendiri dan menulis dalam transaksi.</summary>
public sealed class GudangData
{
    public const int VersiSkema = 2;
    public const string NamaPenyesuaian = "Pajak, diskon, dan pembulatan";
    public const string NamaTanpaKategori = "Tanpa kategori";

    static readonly string[] KategoriAwal =
        ["Bahan segar", "Bahan kering dan bumbu", "Minuman", "Kemasan", "Gas dan energi", "Peralatan", "Transportasi", "Lainnya"];

    readonly string koneksi;

    public GudangData(FolderData folder)
    {
        koneksi = StringKoneksi(folder.Database);
        try
        {
            using var db = Buka();
            if (Skalar(db, "PRAGMA quick_check(1)") as string != "ok") throw new DatabaseRusakException("Pemeriksaan database gagal.");
            var versi = Convert.ToInt32(Skalar(db, "PRAGMA user_version"));
            if (versi > VersiSkema) throw new InvalidOperationException("Data ini dibuat oleh versi aplikasi yang lebih baru. Perbarui aplikasinya dulu.");
            if (versi == 0) BuatSkema(db);
            if (versi == 1) KeSkema2(db);
        }
        catch (SqliteException e) when (Rusak(e))
        {
            throw new DatabaseRusakException("Database tidak bisa dibaca.", e);
        }
    }

    // Tanpa pooling: berkas database langsung dilepas, sehingga bisa diganti saat pemulihan.
    internal static string StringKoneksi(string path, SqliteOpenMode mode = SqliteOpenMode.ReadWriteCreate) =>
        new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true, Pooling = false, Mode = mode }.ToString();

    internal static bool Rusak(SqliteException e) => e.SqliteErrorCode is 11 or 26; // SQLITE_CORRUPT, SQLITE_NOTADB

    static void BuatSkema(SqliteConnection db)
    {
        using var tx = db.BeginTransaction();
        Jalankan(db, """
            CREATE TABLE kategori (
                id INTEGER PRIMARY KEY,
                nama TEXT NOT NULL UNIQUE COLLATE NOCASE,
                aktif INTEGER NOT NULL DEFAULT 1);
            CREATE TABLE nota (
                id INTEGER PRIMARY KEY,
                tanggal TEXT,
                nama_toko TEXT NOT NULL DEFAULT '',
                total INTEGER,
                penyesuaian INTEGER NOT NULL DEFAULT 0,
                pajak INTEGER NOT NULL DEFAULT 0,
                pajak_termasuk INTEGER NOT NULL DEFAULT 0,
                bayar INTEGER,
                kembali INTEGER,
                status INTEGER NOT NULL DEFAULT 0,
                path_foto TEXT,
                waktu_dibuat TEXT NOT NULL);
            CREATE INDEX nota_tanggal ON nota(tanggal);
            CREATE TABLE item_nota (
                id INTEGER PRIMARY KEY,
                nota_id INTEGER NOT NULL REFERENCES nota(id) ON DELETE CASCADE,
                nama TEXT NOT NULL,
                jumlah TEXT NOT NULL,
                harga_satuan INTEGER NOT NULL,
                subtotal INTEGER NOT NULL,
                kategori_id INTEGER REFERENCES kategori(id));
            CREATE INDEX item_nota_nota ON item_nota(nota_id);
            CREATE TABLE aturan_toko (
                id INTEGER PRIMARY KEY,
                pola TEXT NOT NULL UNIQUE,
                kategori_id INTEGER NOT NULL REFERENCES kategori(id) ON DELETE CASCADE);
            CREATE TABLE koreksi (
                id INTEGER PRIMARY KEY,
                nota_id INTEGER NOT NULL REFERENCES nota(id) ON DELETE CASCADE,
                field TEXT NOT NULL,
                nilai_lama TEXT NOT NULL,
                nilai_baru TEXT NOT NULL,
                waktu TEXT NOT NULL);
            CREATE INDEX koreksi_nota ON koreksi(nota_id);
            """);
        foreach (var k in KategoriAwal) Jalankan(db, "INSERT INTO kategori(nama) VALUES ($n)", ("$n", k));
        Jalankan(db, $"PRAGMA user_version = {VersiSkema}");
        tx.Commit();
    }

    static void KeSkema2(SqliteConnection db)
    {
        using var tx = db.BeginTransaction();
        Jalankan(db, """
            ALTER TABLE nota ADD COLUMN pajak INTEGER NOT NULL DEFAULT 0;
            ALTER TABLE nota ADD COLUMN pajak_termasuk INTEGER NOT NULL DEFAULT 0;
            ALTER TABLE nota ADD COLUMN bayar INTEGER;
            ALTER TABLE nota ADD COLUMN kembali INTEGER;
            PRAGMA user_version = 2;
            """);
        tx.Commit();
    }

    // ---- Nota ----

    /// <summary>Mencatat foto yang belum diperiksa. Jika proses baca gagal, nota ini tetap ada dan bisa dicoba lagi.</summary>
    public long TambahNotaBaru(string? pathFoto)
    {
        using var db = Buka();
        return Convert.ToInt64(Skalar(db, "INSERT INTO nota(path_foto, waktu_dibuat) VALUES ($f, $w) RETURNING id", ("$f", pathFoto), ("$w", Waktu())));
    }

    public long Simpan(Nota nota, IReadOnlyList<Koreksi> koreksi)
    {
        using var db = Buka();
        using var tx = db.BeginTransaction();
        (string, object?)[] p =
        [
            ("$id", nota.Id), ("$t", nota.Tanggal?.ToString("yyyy-MM-dd")), ("$n", nota.NamaToko), ("$tot", nota.Total),
            ("$p", nota.Penyesuaian), ("$pj", nota.Pajak), ("$pt", nota.PajakTermasuk), ("$b", nota.Bayar), ("$k", nota.Kembali), ("$s", (int)nota.Status), ("$f", nota.PathFoto), ("$w", Waktu()),
        ];
        long id = nota.Id;
        if (id == 0)
            id = Convert.ToInt64(Skalar(db, """
                INSERT INTO nota(tanggal, nama_toko, total, penyesuaian, pajak, pajak_termasuk, bayar, kembali, status, path_foto, waktu_dibuat)
                VALUES ($t, $n, $tot, $p, $pj, $pt, $b, $k, $s, $f, $w) RETURNING id
                """, p[1..]));
        else
            Jalankan(db, "UPDATE nota SET tanggal=$t, nama_toko=$n, total=$tot, penyesuaian=$p, pajak=$pj, pajak_termasuk=$pt, bayar=$b, kembali=$k, status=$s, path_foto=$f WHERE id=$id", p[..^1]);

        Jalankan(db, "DELETE FROM item_nota WHERE nota_id=$id", ("$id", id));
        foreach (var i in nota.Item)
            Jalankan(db, "INSERT INTO item_nota(nota_id, nama, jumlah, harga_satuan, subtotal, kategori_id) VALUES ($id, $n, $j, $h, $s, $k)",
                ("$id", id), ("$n", i.Nama), ("$j", i.Jumlah.ToString(CultureInfo.InvariantCulture)), ("$h", i.HargaSatuan), ("$s", i.Subtotal), ("$k", i.KategoriId));
        foreach (var k in koreksi)
            Jalankan(db, "INSERT INTO koreksi(nota_id, field, nilai_lama, nilai_baru, waktu) VALUES ($id, $f, $l, $b, $w)",
                ("$id", id), ("$f", k.Field), ("$l", k.NilaiLama), ("$b", k.NilaiBaru), ("$w", Waktu()));
        PelajariAturan(db, nota);
        tx.Commit();
        return id;
    }

    public Nota? Ambil(long id) => Daftar("WHERE id=$id", ("$id", id)).FirstOrDefault();

    public List<Nota> Daftar(DateOnly? dari = null, DateOnly? sampai = null, StatusNota? status = null, string? cari = null)
    {
        var syarat = new List<string>();
        var p = new List<(string, object?)>();
        void Tambah(string s, string nama, object nilai) { syarat.Add(s); p.Add((nama, nilai)); }
        if (dari is { } d) Tambah("tanggal >= $dari", "$dari", d.ToString("yyyy-MM-dd"));
        if (sampai is { } s) Tambah("tanggal <= $sampai", "$sampai", s.ToString("yyyy-MM-dd"));
        if (status is { } st) Tambah("status = $status", "$status", (int)st);
        if (!string.IsNullOrWhiteSpace(cari))
            Tambah("(instr(lower(nama_toko), $cari) > 0 OR EXISTS (SELECT 1 FROM item_nota i WHERE i.nota_id = nota.id AND instr(lower(i.nama), $cari) > 0))", "$cari", cari.Trim().ToLowerInvariant());
        return Daftar(syarat.Count == 0 ? "" : "WHERE " + string.Join(" AND ", syarat), [.. p]);
    }

    List<Nota> Daftar(string syarat, params (string, object?)[] p)
    {
        using var db = Buka();
        // Nota tanpa tanggal belum diperiksa, jadi ditaruh paling atas.
        var nota = Baca(db, $"SELECT id, tanggal, nama_toko, total, penyesuaian, status, path_foto, waktu_dibuat, pajak, pajak_termasuk, bayar, kembali FROM nota {syarat} ORDER BY tanggal IS NOT NULL, tanggal DESC, id DESC", r => new Nota
        {
            Id = r.GetInt64(0),
            Tanggal = r.IsDBNull(1) ? null : DateOnly.ParseExact(r.GetString(1), "yyyy-MM-dd", CultureInfo.InvariantCulture),
            NamaToko = r.GetString(2),
            Total = r.IsDBNull(3) ? null : r.GetInt64(3),
            Penyesuaian = r.GetInt64(4),
            Status = (StatusNota)r.GetInt32(5),
            PathFoto = r.IsDBNull(6) ? null : r.GetString(6),
            WaktuDibuat = DateTime.Parse(r.GetString(7), CultureInfo.InvariantCulture),
            Pajak = r.GetInt64(8),
            PajakTermasuk = r.GetBoolean(9),
            Bayar = r.IsDBNull(10) ? null : r.GetInt64(10),
            Kembali = r.IsDBNull(11) ? null : r.GetInt64(11),
        }, p);
        var menurutId = nota.ToDictionary(n => n.Id);
        Baca(db, $"SELECT nota_id, nama, jumlah, harga_satuan, subtotal, kategori_id FROM item_nota WHERE nota_id IN (SELECT id FROM nota {syarat}) ORDER BY id", r =>
        {
            menurutId[r.GetInt64(0)].Item.Add(new ItemNota
            {
                Nama = r.GetString(1),
                Jumlah = decimal.Parse(r.GetString(2), CultureInfo.InvariantCulture),
                HargaSatuan = r.GetInt64(3),
                Subtotal = r.GetInt64(4),
                KategoriId = r.IsDBNull(5) ? null : r.GetInt64(5),
            });
            return 0;
        }, p);
        return nota;
    }

    /// <summary>Menghapus nota. Mengembalikan nama foto yang sudah tidak dipakai nota mana pun, atau null.</summary>
    public string? Hapus(long id)
    {
        using var db = Buka();
        using var tx = db.BeginTransaction();
        var foto = Skalar(db, "SELECT path_foto FROM nota WHERE id=$id", ("$id", id)) as string;
        Jalankan(db, "DELETE FROM nota WHERE id=$id", ("$id", id));
        bool dipakai = foto is not null && Convert.ToInt64(Skalar(db, "SELECT count(*) FROM nota WHERE path_foto=$f", ("$f", foto))) > 0;
        tx.Commit();
        return dipakai ? null : foto;
    }

    public List<Koreksi> DaftarKoreksi(long notaId)
    {
        using var db = Buka();
        return Baca(db, "SELECT field, nilai_lama, nilai_baru FROM koreksi WHERE nota_id=$id ORDER BY id", r => new Koreksi(r.GetString(0), r.GetString(1), r.GetString(2)), ("$id", notaId));
    }

    // ---- Kategori dan aturan toko ----

    public List<Kategori> DaftarKategori(bool termasukNonaktif = false)
    {
        using var db = Buka();
        return Baca(db, $"SELECT id, nama, aktif FROM kategori {(termasukNonaktif ? "" : "WHERE aktif=1")} ORDER BY id", r => new Kategori(r.GetInt64(0), r.GetString(1), r.GetBoolean(2)));
    }

    public long TambahKategori(string nama)
    {
        nama = NamaSah(nama);
        using var db = Buka();
        if (Skalar(db, "UPDATE kategori SET aktif=1 WHERE nama=$n AND aktif=0 RETURNING id", ("$n", nama)) is long lama) return lama;
        return NamaUnik(nama, () => (long)Skalar(db, "INSERT INTO kategori(nama) VALUES ($n) RETURNING id", ("$n", nama))!);
    }

    public void UbahKategori(long id, string nama)
    {
        nama = NamaSah(nama);
        using var db = Buka();
        NamaUnik(nama, () => Jalankan(db, "UPDATE kategori SET nama=$n WHERE id=$id", ("$n", nama), ("$id", id)));
    }

    /// <summary>Kategori yang sudah dipakai hanya dinonaktifkan supaya laporan lama tidak berubah.</summary>
    public void HapusKategori(long id)
    {
        using var db = Buka();
        using var tx = db.BeginTransaction();
        Jalankan(db, "DELETE FROM aturan_toko WHERE kategori_id=$id", ("$id", id));
        Jalankan(db, "UPDATE kategori SET aktif=0 WHERE id=$id", ("$id", id));
        Jalankan(db, "DELETE FROM kategori WHERE id=$id AND NOT EXISTS (SELECT 1 FROM item_nota WHERE kategori_id=$id)", ("$id", id));
        tx.Commit();
    }

    static string NamaSah(string nama) => nama.Trim() is { Length: > 0 } n ? n : throw new ArgumentException("Nama kategori tidak boleh kosong.");

    static T NamaUnik<T>(string nama, Func<T> tulis)
    {
        try { return tulis(); }
        catch (SqliteException e) when (e.SqliteErrorCode == 19) { throw new ArgumentException($"Kategori \"{nama}\" sudah ada.", e); }
    }

    public List<AturanToko> DaftarAturan()
    {
        using var db = Buka();
        return Baca(db, "SELECT id, pola, kategori_id FROM aturan_toko ORDER BY pola", r => new AturanToko(r.GetInt64(0), r.GetString(1), r.GetInt64(2)));
    }

    public void HapusAturan(long id)
    {
        using var db = Buka();
        Jalankan(db, "DELETE FROM aturan_toko WHERE id=$id", ("$id", id));
    }

    public long? KategoriUntukToko(string namaToko)
    {
        var aturan = DaftarAturan();
        var cocok = NamaToko.Cocokkan(namaToko, aturan.Select(a => a.Pola));
        return aturan.FirstOrDefault(a => a.Pola == cocok)?.KategoriId;
    }

    /// <summary>Kategori dengan belanja terbesar di nota terakhir menjadi kategori default toko itu.</summary>
    static void PelajariAturan(SqliteConnection db, Nota nota)
    {
        var pola = NamaToko.Normal(nota.NamaToko);
        var kategori = nota.Item.Where(i => i.KategoriId is not null).GroupBy(i => i.KategoriId).MaxBy(g => g.Sum(i => i.Subtotal))?.Key;
        if (pola.Length == 0 || kategori is null) return;
        Jalankan(db, "INSERT INTO aturan_toko(pola, kategori_id) VALUES ($p, $k) ON CONFLICT(pola) DO UPDATE SET kategori_id=excluded.kategori_id", ("$p", pola), ("$k", kategori));
    }

    public List<string> TokoDikenal()
    {
        using var db = Buka();
        return Baca(db, "SELECT nama_toko FROM nota WHERE nama_toko <> '' AND status <> 0 GROUP BY nama_toko COLLATE NOCASE ORDER BY max(id) DESC", r => r.GetString(0));
    }

    /// <summary>Nama yang pernah dikoreksi pengguna dari hasil baca yang sama atau sangat mirip.</summary>
    public string? KoreksiNamaToko(string hasilBaca)
    {
        using var db = Buka();
        var koreksi = Baca(db, "SELECT nilai_lama, nilai_baru FROM koreksi WHERE field='nama_toko' AND nilai_lama <> '' AND nilai_baru <> '' ORDER BY id DESC LIMIT 500", r => (Lama: r.GetString(0), Baru: r.GetString(1)));
        var cocok = NamaToko.Cocokkan(hasilBaca, koreksi.Select(k => k.Lama));
        return cocok is null ? null : koreksi.First(k => k.Lama == cocok).Baru;
    }

    // ---- Laporan ----

    public static DateOnly Senin(DateOnly tanggal) => tanggal.AddDays(-(((int)tanggal.DayOfWeek + 6) % 7));

    public List<RingkasanKategori> RingkasanMinggu(DateOnly senin)
    {
        using var db = Buka();
        return Baca(db, """
            WITH n AS (SELECT id, penyesuaian FROM nota WHERE status=2 AND tanggal BETWEEN $a AND $b)
            SELECT k.id, coalesce(k.nama, $kosong), sum(i.subtotal) AS jumlah, k.id IS NULL AS urut
            FROM n JOIN item_nota i ON i.nota_id = n.id LEFT JOIN kategori k ON k.id = i.kategori_id
            GROUP BY k.id
            UNION ALL
            SELECT NULL, $lain, sum(penyesuaian), 2 FROM n HAVING sum(penyesuaian) <> 0
            ORDER BY urut, jumlah DESC
            """, r => new RingkasanKategori(r.IsDBNull(0) ? null : r.GetInt64(0), r.GetString(1), r.GetInt64(2)),
            ("$a", senin.ToString("yyyy-MM-dd")), ("$b", senin.AddDays(6).ToString("yyyy-MM-dd")), ("$kosong", NamaTanpaKategori), ("$lain", NamaPenyesuaian));
    }

    public List<TotalMinggu> TotalPerMinggu(DateOnly seninTerakhir, int banyak)
    {
        var awal = seninTerakhir.AddDays(-7 * (banyak - 1));
        using var db = Buka();
        var harian = Baca(db, """
            SELECT tanggal, sum(penyesuaian) + coalesce(sum((SELECT sum(subtotal) FROM item_nota WHERE nota_id = nota.id)), 0)
            FROM nota WHERE status=2 AND tanggal BETWEEN $a AND $b GROUP BY tanggal
            """, r => (Tanggal: DateOnly.ParseExact(r.GetString(0), "yyyy-MM-dd", CultureInfo.InvariantCulture), Total: r.GetInt64(1)),
            ("$a", awal.ToString("yyyy-MM-dd")), ("$b", seninTerakhir.AddDays(6).ToString("yyyy-MM-dd")));
        var perMinggu = harian.ToLookup(h => Senin(h.Tanggal), h => h.Total);
        return Enumerable.Range(0, banyak).Select(i => awal.AddDays(7 * i)).Select(s => new TotalMinggu(s, perMinggu[s].Sum())).ToList();
    }

    // ---- Pembantu SQL ----

    SqliteConnection Buka()
    {
        var db = new SqliteConnection(koneksi);
        db.Open();
        return db;
    }

    static string Waktu() => DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

    static SqliteCommand Perintah(SqliteConnection db, string sql, (string Nama, object? Nilai)[] p)
    {
        var c = db.CreateCommand();
        c.CommandText = sql;
        foreach (var (nama, nilai) in p) c.Parameters.AddWithValue(nama, nilai ?? DBNull.Value);
        return c;
    }

    static int Jalankan(SqliteConnection db, string sql, params (string, object?)[] p)
    {
        using var c = Perintah(db, sql, p);
        return c.ExecuteNonQuery();
    }

    static object? Skalar(SqliteConnection db, string sql, params (string, object?)[] p)
    {
        using var c = Perintah(db, sql, p);
        return c.ExecuteScalar() is { } v and not DBNull ? v : null;
    }

    static List<T> Baca<T>(SqliteConnection db, string sql, Func<SqliteDataReader, T> petakan, params (string, object?)[] p)
    {
        using var c = Perintah(db, sql, p);
        using var r = c.ExecuteReader();
        var hasil = new List<T>();
        while (r.Read()) hasil.Add(petakan(r));
        return hasil;
    }
}
