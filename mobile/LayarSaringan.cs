using Android.Views;
using Android.Widget;
using BacaNota.Core;

namespace BacaNota.Ponsel;

/// <summary>Semua saringan daftar nota dalam satu layar. Tombol di bawah selalu menunjukkan berapa nota yang akan tampil.</summary>
public sealed class LayarSaringan(MainActivity utama) : Layar(utama)
{
    const string SemuaTanggal = "Semua tanggal", RentangSendiri = "Pilih tanggal sendiri", SemuaToko = "Semua toko", SemuaKategori = "Semua kategori", SemuaNota = "Semua nota";
    static readonly string[] NamaUrutan = ["Tanggal terbaru", "Tanggal terlama", "Total terbesar", "Total terkecil"];

    readonly List<Nota> nota = Layanan.Gudang.Daftar();
    readonly List<Kategori> kategori = Layanan.Gudang.DaftarKategori(true);
    SaringanNota s = DaftarNota.Saringan;
    bool rentang;
    TextView periode = null!, dari = null!, sampai = null!, toko = null!, kat = null!, status = null!, pajak = null!, urutan = null!, salah = null!;
    LinearLayout kotakRentang = null!;
    KotakRupiah min = null!, maks = null!;
    Button tampilkan = null!;

    public override bool DenganNavigasi => false;

    /// <summary>Saringan yang sedang dipakai dalam kata-kata, atau null kalau tidak ada.</summary>
    public static string? Ringkasan(SaringanNota s, List<Kategori> kategori)
    {
        var isi = new List<string>();
        if (s.Dari is not null || s.Sampai is not null) isi.Add(NamaPeriode(s) ?? (s.Dari, s.Sampai) switch
        {
            ({ } a, { } b) when a == b => Ui.Tanggal(a),
            ({ } a, { } b) => $"{Ui.Tanggal(a)} sampai {Ui.Tanggal(b)}",
            ({ } a, _) => $"sejak {Ui.Tanggal(a)}",
            (_, var b) => $"sampai {Ui.Tanggal(b)}",
        });
        if (s.Toko is not null) isi.Add(s.Toko);
        if (NamaKategori(s, kategori) is { } k) isi.Add(k);
        if (s.Selesai is { } selesai) isi.Add(selesai ? "sudah selesai" : "belum selesai");
        if (s.AdaPajak is { } p) isi.Add(p ? "ada pajak" : "tanpa pajak");
        if (s.TotalMin is not null || s.TotalMaks is not null) isi.Add((s.TotalMin, s.TotalMaks) switch
        {
            ({ } a, { } b) => $"total {Ui.Rp(a)} sampai {Ui.Rp(b)}",
            ({ } a, _) => $"total mulai {Ui.Rp(a)}",
            (_, var b) => $"total paling banyak {Ui.Rp(b!.Value)}",
        });
        if (s.Urutan != UrutanNota.Terbaru) isi.Add($"urut {char.ToLower(NamaUrutan[(int)s.Urutan][0])}{NamaUrutan[(int)s.Urutan][1..]}");
        if (isi.Count == 0) return null;
        var t = string.Join(", ", isi);
        return char.ToUpper(t[0]) + t[1..];
    }

    static string? NamaPeriode(SaringanNota s) => SaringanNota.Periode(Layanan.HariIni).FirstOrDefault(p => p.Dari == s.Dari && p.Sampai == s.Sampai).Nama;
    static string? NamaKategori(SaringanNota s, List<Kategori> kategori) => s.TanpaKategori ? GudangData.NamaTanpaKategori : kategori.Find(k => k.Id == s.KategoriId)?.Nama;

    public override View Buat()
    {
        var c = Utama;
        rentang = (s.Dari is not null || s.Sampai is not null) && NamaPeriode(s) is null;
        var akar = Ui.Tegak(c);
        var bilah = Ui.Datar(c);
        bilah.SetPadding(c.Dp(4), c.Dp(4), c.Dp(16), c.Dp(4));
        bilah.AddView(Ui.TombolIkon(c, Resource.Drawable.kembali, "Kembali", () => Kembali()), Ui.Tata(c.Dp(48), c.Dp(48)));
        bilah.AddView(Ui.Teks(c, "Saring nota", 20, Ui.Tinta, true), Ui.Tata(0, Ui.Pas, bobot: 1));
        bilah.AddView(Ui.Tautan(c, "Kosongkan", () => { DaftarNota.Saringan = new() { Cari = s.Cari }; Utama.Buka(new LayarSaringan(Utama)); }));
        akar.AddView(bilah);

        var l = Ui.Lembar(c);
        void Judul(string t, LinearLayout? ke = null, int atas = 12) => (ke ?? l).AddView(Ui.Teks(c, t, 14, Ui.Pudar), Ui.Tata(Ui.Pas, Ui.Pas, c.Dp(atas)));
        TextView Isian(string judul, Action klik, int atas = 12)
        {
            Judul(judul, null, atas);
            var t = Ui.Pilihan(c, klik);
            l.AddView(t, Ui.Tata(Ui.Penuh, Ui.Pas));
            return t;
        }
        LinearLayout Dua(string kiri, View a, string kanan, View b)
        {
            var d = Ui.Datar(c);
            foreach (var (judul, v, jarak) in new[] { (kiri, a, 16), (kanan, b, 0) })
            {
                var kolom = Ui.Tegak(c);
                Judul(judul, kolom, 0);
                kolom.AddView(v, Ui.Tata(Ui.Penuh, Ui.Pas));
                d.AddView(kolom, Ui.Tata(0, Ui.Pas, bobot: 1, kanan: c.Dp(jarak)));
            }
            return d;
        }

        periode = Isian("Tanggal nota", PilihPeriode, 0);
        dari = Ui.Pilihan(c, () => Ui.PilihTanggal(c, s.Dari, t => Ubah(s with { Dari = t })));
        sampai = Ui.Pilihan(c, () => Ui.PilihTanggal(c, s.Sampai, t => Ubah(s with { Sampai = t })));
        kotakRentang = Dua("Dari", dari, "Sampai", sampai);
        l.AddView(kotakRentang, Ui.Tata(Ui.Penuh, Ui.Pas, c.Dp(12)));

        toko = Isian("Toko", () =>
        {
            var nama = nota.Where(n => n.NamaToko.Length > 0).GroupBy(n => n.NamaToko, StringComparer.OrdinalIgnoreCase).Select(g => g.First().NamaToko).Order(StringComparer.CurrentCultureIgnoreCase).ToList();
            Pilih("Toko", [SemuaToko, .. nama], i => Ubah(s with { Toko = i == 0 ? null : nama[i - 1] }));
        });
        kat = Isian("Kategori barang", () =>
        {
            var ada = kategori.Where(k => k.Aktif || nota.Any(n => n.Item.Any(i => i.KategoriId == k.Id))).ToList();
            Pilih("Kategori barang", [SemuaKategori, .. ada.Select(k => k.Nama), GudangData.NamaTanpaKategori],
                i => Ubah(s with { KategoriId = i > 0 && i <= ada.Count ? ada[i - 1].Id : null, TanpaKategori = i > ada.Count }));
        });
        status = Isian("Pemeriksaan", () => Pilih("Pemeriksaan", [SemuaNota, "Sudah selesai", "Belum selesai"], i => Ubah(s with { Selesai = i == 0 ? null : i == 1 })));
        pajak = Isian("PPN / Pajak", () => Pilih("PPN / Pajak", [SemuaNota, "Ada pajak", "Tanpa pajak"], i => Ubah(s with { AdaPajak = i == 0 ? null : i == 1 })));

        min = new KotakRupiah(c, "Total paling sedikit");
        maks = new KotakRupiah(c, "Total paling banyak");
        min.Isi(s.TotalMin);
        maks.Isi(s.TotalMaks);
        min.Diubah += n => Ubah(s with { TotalMin = n });
        maks.Diubah += n => Ubah(s with { TotalMaks = n });
        l.AddView(Dua("Total mulai, Rp", min, "Total sampai, Rp", maks), Ui.Tata(Ui.Penuh, Ui.Pas, c.Dp(12)));
        urutan = Isian("Urutkan", () => Pilih("Urutkan", NamaUrutan, i => Ubah(s with { Urutan = (UrutanNota)i })));

        var isi = Ui.Tegak(c);
        isi.SetPadding(c.Dp(16), c.Dp(4), c.Dp(16), c.Dp(24));
        salah = Ui.Kotak(c, "", Ui.MerahJambu, Ui.Marun);
        isi.AddView(salah, new LinearLayout.LayoutParams(Ui.Penuh, Ui.Pas) { BottomMargin = c.Dp(12) });
        isi.AddView(l);
        akar.AddView(Ui.Gulung(c, isi), Ui.Tata(Ui.Penuh, 0, bobot: 1));

        var bawah = Ui.Tegak(c);
        bawah.SetBackgroundColor(Ui.Kertas);
        bawah.SetPadding(c.Dp(16), c.Dp(8), c.Dp(16), c.Dp(8));
        tampilkan = Ui.Tombol(c, "", true, () => { DaftarNota.Saringan = s; Utama.Buka(new DaftarNota(Utama)); });
        bawah.AddView(tampilkan, Ui.Tata(Ui.Penuh, c.Dp(52)));
        akar.AddView(bawah);
        Ubah(s);
        return akar;
    }

    void Pilih(string judul, string[] nama, Action<int> dipilih) =>
        new AlertDialog.Builder(Utama).SetTitle(judul)!.SetItems(nama, (_, e) => dipilih(e.Which))!.Show();

    void PilihPeriode()
    {
        var siap = SaringanNota.Periode(Layanan.HariIni);
        Pilih("Tanggal nota", [SemuaTanggal, .. siap.Select(p => p.Nama), RentangSendiri], i =>
        {
            rentang = i > siap.Length;
            if (i == 0) Ubah(s with { Dari = null, Sampai = null });
            else if (!rentang) Ubah(s with { Dari = siap[i - 1].Dari, Sampai = siap[i - 1].Sampai });
            else Ubah(s);
        });
    }

    void Ubah(SaringanNota baru)
    {
        s = baru;
        static void Isi(TextView t, string? nilai, string kosong)
        {
            t.Text = nilai ?? kosong;
            t.SetTextColor(nilai is null ? Ui.Pudar : Ui.Tinta);
        }
        Isi(periode, rentang ? RentangSendiri : NamaPeriode(s), SemuaTanggal);
        kotakRentang.Visibility = rentang ? ViewStates.Visible : ViewStates.Gone;
        Isi(dari, s.Dari is { } a ? Ui.Tanggal(a) : null, "Paling awal");
        Isi(sampai, s.Sampai is { } b ? Ui.Tanggal(b) : null, "Hari ini");
        Isi(toko, s.Toko, SemuaToko);
        Isi(kat, NamaKategori(s, kategori), SemuaKategori);
        Isi(status, s.Selesai is { } selesai ? selesai ? "Sudah selesai" : "Belum selesai" : null, SemuaNota);
        Isi(pajak, s.AdaPajak is { } p ? p ? "Ada pajak" : "Tanpa pajak" : null, SemuaNota);
        Isi(urutan, NamaUrutan[(int)s.Urutan], "");
        salah.Text = s.Dari > s.Sampai ? "Tanggal awalnya sesudah tanggal akhir, jadi tidak ada nota yang cocok." : s.TotalMin > s.TotalMaks ? "Total awalnya lebih besar dari total akhir, jadi tidak ada nota yang cocok." : "";
        salah.Visibility = salah.Text.Length > 0 ? ViewStates.Visible : ViewStates.Gone;
        int cocok = s.Terapkan(nota).Count;
        tampilkan.Text = cocok == 0 ? "Tidak ada nota yang cocok" : $"Tampilkan {cocok} nota";
    }

    public override bool Kembali()
    {
        Utama.Buka(new DaftarNota(Utama));
        return true;
    }
}
