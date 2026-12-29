using System.ComponentModel;
using Android.Graphics;
using Android.Text;
using Android.Text.Method;
using Android.Util;
using Android.Views;
using Android.Widget;
using BacaNota.Core;
using OpenCvSharp;
using View = Android.Views.View;

namespace BacaNota.Ponsel;

/// <summary>Membaca foto nota, lalu menampilkan hasilnya untuk dicocokkan, dibetulkan, dan disimpan.</summary>
public sealed class PeriksaNota : Layar
{
    readonly Func<string>? ambilFoto;
    readonly bool dariDaftar;
    Nota nota;
    FormNota? form;
    List<Kategori> kategori = [];
    Bacaan? bacaan;
    bool mengisi;

    FrameLayout badan = null!;
    LinearLayout item = null!;
    TextView masalah = null!, cocok = null!, tanggal = null!, kategoriSemua = null!, hitungan = null!, jumlahBarang = null!, cocokBayar = null!;
    EditText toko = null!;
    KotakRupiah total = null!, penyesuaian = null!, pajak = null!, bayar = null!, kembali = null!;
    CheckBox termasuk = null!;

    /// <summary>Foto baru dari kamera atau galeri.</summary>
    public PeriksaNota(MainActivity utama, Func<string> ambilFoto) : base(utama) => (this.ambilFoto, nota) = (ambilFoto, new());
    /// <summary>Nota yang sudah tercatat.</summary>
    public PeriksaNota(MainActivity utama, Nota nota) : base(utama) => (this.nota, dariDaftar) = (nota, true);

    public override bool DenganNavigasi => false;

    public override View Buat()
    {
        // Kembali dari foto layar penuh: tampilan yang sama dipasang lagi supaya isian tidak hilang.
        if (badan is not null)
        {
            (badan.Parent as ViewGroup)?.RemoveView(badan);
            return badan;
        }
        badan = new FrameLayout(Utama);
        if (ambilFoto is not null || nota.Status == StatusNota.Baru) _ = Baca();
        else PasangForm(null, []);
        return badan;
    }

    // ---- Membaca ----

    async Task Baca()
    {
        Menunggu();
        HasilEkstraksi hasil = Kosong();
        var pesan = new List<string>();
        try
        {
            var (b, kualitas) = await Task.Run(() =>
            {
                using var foto = Foto.Muat(ambilFoto is not null && nota.Id == 0 ? ambilFoto() : Layanan.Foto.PathLengkap(nota.PathFoto!));
                if (nota.Id == 0)
                {
                    // Foto dicatat dulu, jadi tidak hilang walau aplikasi ditutup di tengah jalan.
                    nota.PathFoto = Layanan.Foto.Simpan(Foto.KeJpeg(foto, Layanan.Pengaturan.KualitasFoto));
                    nota.Id = Layanan.Gudang.TambahNotaBaru(nota.PathFoto);
                }
                Layanan.SiapkanModel(Utama);
                Layanan.Panaskan();
                return (Layanan.BacaFoto(foto), PemeriksaKualitas.Periksa(foto, DeteksiNota.Cari(foto)));
            });
            (bacaan, hasil) = (b, b.Hasil);
            if (kualitas.Buram) pesan.Add("Fotonya buram, jadi hasilnya mungkin kurang tepat.");
            if (kualitas.Gelap) pesan.Add("Fotonya gelap, jadi hasilnya mungkin kurang tepat.");
            if (kualitas.Terpotong) pesan.Add("Sebagian nota keluar dari foto. Periksa apakah semua barang dan totalnya ada.");
            if (hasil.Total is null) pesan.Add("Total tidak terbaca. Isi sesuai notanya, atau hapus nota ini lalu potret ulang lebih dekat dengan cahaya cukup.");
        }
        catch (Exception e)
        {
            Log.Error("BacaNota", e.ToString());
            pesan.Add(e is InvalidDataException or DiskPenuhException ? e.Message : "Foto gagal dibaca. Isi nota ini sendiri, atau potret ulang.");
        }
        if (!Utama.IsDestroyed) PasangForm(hasil, pesan);
    }

    static HasilEkstraksi Kosong() => new() { RaguTanggal = true, RaguToko = true, RaguTotal = true };

    void Menunggu()
    {
        badan.RemoveAllViews();
        var l = Ui.Tegak(Utama);
        l.SetPadding(Utama.Dp(16), Utama.Dp(24), Utama.Dp(16), 0);
        l.AddView(Ui.Teks(Utama, "Membaca nota…", 24, Ui.Tinta, true));
        l.AddView(new ProgressBar(Utama, null, Android.Resource.Attribute.ProgressBarStyleHorizontal) { Indeterminate = true }, Ui.Tata(Ui.Penuh, Ui.Pas, Utama.Dp(12)));
        badan.AddView(l);
    }

    // ---- Formulir ----

    void PasangForm(HasilEkstraksi? hasil, List<string> pesan)
    {
        // Kategori nonaktif tetap ditampilkan jika masih dipakai nota ini.
        kategori = Layanan.Gudang.DaftarKategori(true).Where(k => k.Aktif || nota.Item.Any(i => i.KategoriId == k.Id)).ToList();
        var bawaan = hasil?.NamaToko is { } n ? Layanan.Gudang.KategoriUntukToko(n) : null;
        form = new FormNota(nota, hasil, bawaan, Layanan.Pengaturan.Toleransi);
        form.PropertyChanged += FormBerubah;

        var c = Utama;
        var akar = Ui.Tegak(c);
        var bilah = Ui.Datar(c);
        bilah.SetPadding(c.Dp(4), c.Dp(4), c.Dp(16), c.Dp(4));
        bilah.AddView(Ui.TombolIkon(c, Resource.Drawable.kembali, "Kembali", () => Utama.OnBackPressed()), Ui.Tata(c.Dp(48), c.Dp(48)));
        bilah.AddView(Ui.Teks(c, "Periksa nota", 20, Ui.Tinta, true), Ui.Tata(0, Ui.Pas, bobot: 1));
        if (nota.PathFoto is not null) bilah.AddView(Ui.Tautan(c, "Lihat foto", () => Utama.Buka(new FotoPenuh(Utama, this, Layanan.Foto.PathLengkap(nota.PathFoto!)))));
        akar.AddView(bilah);

        var isi = Ui.Tegak(c);
        isi.SetPadding(c.Dp(16), c.Dp(4), c.Dp(16), c.Dp(24));
        masalah = Ui.Kotak(c, "", Ui.MerahJambu, Ui.Marun);
        isi.AddView(masalah, new LinearLayout.LayoutParams(Ui.Penuh, Ui.Pas) { BottomMargin = c.Dp(12) });
        TampilkanMasalah(pesan);

        isi.AddView(Kepala(bawaan));
        isi.AddView(Barang(), Ui.Tata(Ui.Penuh, Ui.Pas, c.Dp(12)));
        isi.AddView(Jumlah(), Ui.Tata(Ui.Penuh, Ui.Pas, c.Dp(12)));
        isi.AddView(Pembayaran(), Ui.Tata(Ui.Penuh, Ui.Pas, c.Dp(12)));
        if (bacaan is not null) TambahTulisan(isi);
        isi.AddView(Ui.Tautan(c, "Hapus nota", Hapus, Ui.Marun), Ui.Tata(Ui.Pas, Ui.Pas, c.Dp(8)));
        akar.AddView(Ui.Gulung(c, isi), Ui.Tata(Ui.Penuh, 0, bobot: 1));

        var bawah = Ui.Tegak(c);
        bawah.SetBackgroundColor(Ui.Kertas);
        bawah.SetPadding(c.Dp(16), c.Dp(8), c.Dp(16), c.Dp(8));
        bawah.AddView(Ui.Tombol(c, "Simpan nota", true, () => Simpan(false)), Ui.Tata(Ui.Penuh, c.Dp(52)));
        akar.AddView(bawah);

        badan.RemoveAllViews();
        badan.AddView(akar);
        IsiItem();
        Hitung();
    }

    View Kepala(long? bawaan)
    {
        var c = Utama;
        var l = Ui.Lembar(c);
        l.AddView(Ui.Teks(c, "Nama toko", 14, Ui.Pudar));
        toko = Ui.Isian(c, "Nama toko");
        toko.InputType = InputTypes.ClassText | InputTypes.TextFlagCapWords;
        toko.Text = form!.NamaToko;
        toko.JadikanIsian(form.RaguToko && form.NamaToko.Length > 0);
        toko.AfterTextChanged += (_, _) => { form.NamaToko = toko.Text ?? ""; toko.JadikanIsian(form.RaguToko); };
        toko.FocusChange += (_, e) =>
        {
            // Nama toko dibetulkan: pakai kategori yang sudah dipelajari untuk toko itu, kalau barangnya belum berkategori.
            if (!e.HasFocus && form.Item.All(i => i.KategoriId is null) && Layanan.Gudang.KategoriUntukToko(form.NamaToko) is { } k) TerapkanKategori(k);
        };
        l.AddView(toko, Ui.Tata(Ui.Penuh, Ui.Pas));

        l.AddView(Ui.Teks(c, "Tanggal nota", 14, Ui.Pudar), Ui.Tata(Ui.Pas, Ui.Pas, c.Dp(12)));
        tanggal = Pilihan(PilihTanggal);
        l.AddView(tanggal, Ui.Tata(Ui.Penuh, Ui.Pas));
        TampilkanTanggal();

        l.AddView(Ui.Teks(c, "Kategori semua barang", 14, Ui.Pudar), Ui.Tata(Ui.Pas, Ui.Pas, c.Dp(12)));
        kategoriSemua = Pilihan(() => PilihKategori(TerapkanKategori));
        l.AddView(kategoriSemua, Ui.Tata(Ui.Penuh, Ui.Pas));
        return l;
    }

    TextView Pilihan(Action klik) => Ui.Pilihan(Utama, klik);

    void TampilkanTanggal()
    {
        tanggal.Text = form!.Tanggal is { } t ? Ui.Tanggal(DateOnly.FromDateTime(t)) : "Pilih tanggal";
        tanggal.SetTextColor(form.Tanggal is null ? Ui.Marun : Ui.Tinta);
        tanggal.JadikanIsian(form.RaguTanggal && form.Tanggal is not null);
    }

    void PilihTanggal() => Ui.PilihTanggal(Utama, form!.Tanggal is { } t ? DateOnly.FromDateTime(t) : null, t =>
    {
        form.Tanggal = t.ToDateTime(TimeOnly.MinValue);
        form.RaguTanggal = false;
        TampilkanTanggal();
    });

    void PilihKategori(Action<long> dipilih)
    {
        var nama = kategori.Select(k => k.Nama).Append("Tambah kategori baru…").ToArray();
        new AlertDialog.Builder(Utama).SetTitle("Pilih kategori")!.SetItems(nama, (_, e) =>
        {
            if (e.Which < kategori.Count) { dipilih(kategori[e.Which].Id); return; }
            var kotak = Ui.Isian(Utama, "Nama kategori");
            kotak.InputType = InputTypes.ClassText | InputTypes.TextFlagCapSentences;
            new AlertDialog.Builder(Utama).SetTitle("Kategori baru")!.SetView(Bungkus(kotak))!.SetPositiveButton("Tambah", (_, _) =>
            {
                try
                {
                    var id = Layanan.Gudang.TambahKategori(kotak.Text ?? "");
                    if (kategori.All(k => k.Id != id)) kategori = Layanan.Gudang.DaftarKategori();
                    dipilih(id);
                }
                catch (ArgumentException x) { Utama.Beritakan(x.Message); }
            })!.SetNegativeButton("Batal", (_, _) => { })!.Show();
        })!.Show();
    }

    View Bungkus(View isi)
    {
        var l = Ui.Tegak(Utama);
        l.SetPadding(Utama.Dp(20), Utama.Dp(8), Utama.Dp(20), 0);
        l.AddView(isi, Ui.Tata(Ui.Penuh, Ui.Pas));
        return l;
    }

    void TerapkanKategori(long id)
    {
        form!.TerapkanKategori(id);
        IsiItem();
    }

    string NamaKategori(long? id) => kategori.Find(k => k.Id == id)?.Nama ?? "";

    // ---- Barang ----

    View Barang()
    {
        var c = Utama;
        var l = Ui.Lembar(c);
        l.SetPadding(0, c.Dp(16), 0, c.Dp(4));
        jumlahBarang = Ui.Teks(c, "", 18, Ui.Tinta, true);
        jumlahBarang.SetPadding(c.Dp(16), 0, c.Dp(16), c.Dp(4));
        l.AddView(jumlahBarang);
        item = Ui.Tegak(c);
        l.AddView(item);
        var aksi = Ui.Datar(c);
        aksi.SetPadding(c.Dp(16), 0, c.Dp(16), 0);
        aksi.AddView(Ui.Tautan(c, "Tambah barang", () =>
        {
            form!.TambahItem();
            UbahBarang(form.Item[^1], true);
        }), Ui.Tata(Ui.Pas, Ui.Pas, kanan: c.Dp(24)));
        aksi.AddView(Ui.Tautan(c, "Jadikan satu barang", SatuBarang));
        l.AddView(aksi);
        return l;
    }

    void IsiItem()
    {
        var c = Utama;
        item.RemoveAllViews();
        jumlahBarang.Text = form!.Item.Count == 0 ? "Belum ada barang" : $"{form.Item.Count} barang";
        foreach (var i in form.Item)
        {
            var baris = Ui.Datar(c);
            baris.SetPadding(c.Dp(16), c.Dp(10), c.Dp(16), c.Dp(10));
            baris.SetBackgroundColor(i.Ragu ? Ui.Kuning : Ui.Kertas);
            var kiri = Ui.Tegak(c);
            kiri.AddView(Ui.Teks(c, i.Nama.Length > 0 ? i.Nama : "Tanpa nama", 16, i.Nama.Length > 0 ? Ui.Tinta : Ui.Marun));
            var rinci = $"{Angka.JumlahTeks(i.Jumlah)} × {Angka.Rupiah(i.HargaSatuan)}";
            if (NamaKategori(i.KategoriId) is { Length: > 0 } k) rinci += $", {k}";
            kiri.AddView(Ui.Teks(c, i.Ragu ? $"{rinci}. Periksa." : rinci, 14, i.Ragu ? Ui.Tinta : Ui.Pudar), Ui.Tata(Ui.Pas, Ui.Pas, c.Dp(2)));
            baris.AddView(kiri, Ui.Tata(0, Ui.Pas, bobot: 1, kanan: c.Dp(12)));
            baris.AddView(Ui.Teks(c, Angka.Rupiah(i.Subtotal), 16, Ui.Tinta, true));
            baris.DapatDisentuh(() => UbahBarang(i, false));
            item.AddView(baris);
            item.AddView(Ui.Pembatas(c, Ui.Meja), Ui.Tata(Ui.Penuh, c.Dp(1)));
        }
        var beda = form.Item.Select(i => i.KategoriId).Distinct().ToList();
        kategoriSemua.Text = beda is [{ } satu] ? NamaKategori(satu) : beda.Count > 1 ? "Berbeda tiap barang" : "Pilih kategori";
        kategoriSemua.SetTextColor(beda is [null] or [] ? Ui.Pulpen : Ui.Tinta);
    }

    void UbahBarang(BarisItem i, bool baru)
    {
        var c = Utama;
        var l = Ui.Tegak(c);
        void Judul(string t) => l.AddView(Ui.Teks(c, t, 14, Ui.Pudar), Ui.Tata(Ui.Pas, Ui.Pas, c.Dp(8)));
        Judul("Nama barang");
        var nama = Ui.Isian(c, "Nama barang");
        nama.InputType = InputTypes.ClassText | InputTypes.TextFlagCapWords;
        nama.Text = i.Nama;
        l.AddView(nama, Ui.Tata(Ui.Penuh, Ui.Pas));
        Judul("Banyaknya");
        var banyak = Ui.Isian(c, "Banyaknya");
        banyak.KeyListener = DigitsKeyListener.GetInstance("0123456789,./");
        banyak.SetRawInputType(InputTypes.ClassNumber | InputTypes.NumberFlagDecimal);
        banyak.SetSelectAllOnFocus(true);
        banyak.Text = Angka.JumlahTeks(i.Jumlah);
        l.AddView(banyak, Ui.Tata(Ui.Penuh, Ui.Pas));
        Judul("Harga satuan");
        var harga = new KotakRupiah(c, "Harga satuan");
        harga.Isi(i.HargaSatuan == 0 ? null : i.HargaSatuan);
        l.AddView(harga, Ui.Tata(Ui.Penuh, Ui.Pas));
        Judul("Jumlah harga");
        var jumlah = new KotakRupiah(c, "Jumlah harga");
        jumlah.Isi(i.Subtotal == 0 ? null : i.Subtotal);
        l.AddView(jumlah, Ui.Tata(Ui.Penuh, Ui.Pas));

        // Isian dicoba di salinan dulu, jadi "Batal" benar-benar membatalkan. Harga dan jumlahnya saling menyesuaikan seperti di PC.
        var coba = new BarisItem { Jumlah = i.Jumlah, HargaSatuan = i.HargaSatuan };
        coba.Subtotal = i.Subtotal;
        banyak.AfterTextChanged += (_, _) =>
        {
            if (!Angka.CobaJumlah(banyak.Text ?? "", out var n) || n <= 0) return;
            coba.Jumlah = n;
            jumlah.Isi(coba.Subtotal);
        };
        harga.Diubah += v => { coba.HargaSatuan = v ?? 0; jumlah.Isi(coba.Subtotal); };
        jumlah.Diubah += v => { coba.Subtotal = v ?? 0; harga.Isi(coba.HargaSatuan); };

        Judul("Kategori");
        long? pilihan = i.KategoriId;
        TextView kat = null!;
        kat = Pilihan(() => PilihKategori(id => { pilihan = id; kat.Text = NamaKategori(id); }));
        kat.Text = NamaKategori(pilihan) is { Length: > 0 } k ? k : "Pilih kategori";
        l.AddView(kat, Ui.Tata(Ui.Penuh, Ui.Pas));

        var bingkai = Ui.Gulung(c, Bungkus(l));
        var d = new AlertDialog.Builder(c).SetTitle(baru ? "Tambah barang" : "Ubah barang")!.SetView(bingkai)!
            .SetPositiveButton("Selesai", (_, _) =>
            {
                i.Jumlah = coba.Jumlah;
                i.HargaSatuan = coba.HargaSatuan;
                i.Subtotal = coba.Subtotal;
                i.Nama = (nama.Text ?? "").Trim();
                i.KategoriId = pilihan;
                i.Ragu = false;
                IsiItem();
            })!
            .SetNegativeButton("Batal", (_, _) => { if (baru) form!.HapusItem(i); IsiItem(); })!;
        if (!baru) d.SetNeutralButton("Hapus barang", (_, _) => { form!.HapusItem(i); IsiItem(); });
        d.SetCancelable(false)!.Show();
    }

    void SatuBarang()
    {
        if (form!.Total is not > 0) { TampilkanMasalah(["Isi dulu total yang tertulis di nota."]); return; }
        void Ganti() { form.CatatSebagaiSatuItem(); IsiItem(); }
        if (form.Item.Count <= 1) Ganti();
        else Ui.Tanya(Utama, "Ganti dengan satu barang?", $"{form.Item.Count} barang di nota ini diganti satu baris \"Belanja\" seharga totalnya.", "Ganti", "Batal", Ganti);
    }

    // ---- Jumlah ----

    LinearLayout Baris(string teks, View kanan, bool tebal = false)
    {
        var b = Ui.Datar(Utama);
        b.AddView(Ui.Teks(Utama, teks, tebal ? 18 : 16, tebal ? Ui.Tinta : Ui.Pudar, tebal), Ui.Tata(0, Ui.Pas, bobot: 1, kanan: Utama.Dp(12)));
        b.AddView(kanan, Ui.Tata(Utama.Dp(150), Ui.Pas));
        return b;
    }

    View Jumlah()
    {
        var c = Utama;
        var l = Ui.Lembar(c);
        pajak = new KotakRupiah(c, "PPN atau pajak");
        pajak.Isi(form!.Pajak);
        pajak.Diubah += n => form.Pajak = n ?? 0;
        l.AddView(Baris("PPN / Pajak", pajak));
        termasuk = new CheckBox(c) { Text = "Pajak sudah termasuk harga barang", Checked = form.PajakTermasuk };
        termasuk.SetTextSize(ComplexUnitType.Sp, 14);
        termasuk.SetTextColor(Ui.Tinta);
        termasuk.SetMinHeight(c.Dp(48));
        termasuk.ButtonTintList = Android.Content.Res.ColorStateList.ValueOf(Ui.Pulpen);
        termasuk.CheckedChange += (_, e) => form.PajakTermasuk = e.IsChecked;
        l.AddView(termasuk);
        penyesuaian = new KotakRupiah(c, "Diskon, biaya, pembulatan", true);
        penyesuaian.Isi(form.PenyesuaianLain);
        penyesuaian.Diubah += n => form.PenyesuaianLain = n ?? 0;
        l.AddView(Baris("Diskon, biaya, pembulatan", penyesuaian));
        hitungan = Ui.Teks(c, "", 18, Ui.Tinta);
        hitungan.Gravity = GravityFlags.End;
        hitungan.SetPadding(c.Dp(4), c.Dp(8), c.Dp(4), c.Dp(8));
        l.AddView(Baris("Hitungan dari barang", hitungan));
        total = new KotakRupiah(c, "Total di nota");
        total.SetTextSize(ComplexUnitType.Sp, 22);
        total.Tebalkan();
        total.Isi(form.Total);
        total.Diubah += n => { mengisi = true; form.Total = n; mengisi = false; };
        l.AddView(Baris("Total di nota, Rp", total, true));
        cocok = Ui.Teks(c, "", 14, Ui.Pudar);
        l.AddView(cocok, Ui.Tata(Ui.Penuh, Ui.Pas, c.Dp(8)));
        return l;
    }

    View Pembayaran()
    {
        var c = Utama;
        var l = Ui.Lembar(c);
        l.AddView(Ui.Teks(c, "Pembayaran", 18, Ui.Tinta, true));
        bayar = new KotakRupiah(c, "Uang bayar");
        bayar.Isi(form!.Bayar);
        bayar.Diubah += n => form.Bayar = n;
        l.AddView(Baris("Uang bayar", bayar));
        kembali = new KotakRupiah(c, "Kembali");
        kembali.Isi(form.Kembali);
        kembali.Diubah += n => form.Kembali = n;
        l.AddView(Baris("Kembali", kembali));
        cocokBayar = Ui.Teks(c, "", 14, Ui.Pudar);
        l.AddView(cocokBayar, Ui.Tata(Ui.Penuh, Ui.Pas, c.Dp(8)));
        return l;
    }

    void FormBerubah(object? s, PropertyChangedEventArgs e) => Hitung();

    void Hitung()
    {
        if (form is null) return;
        hitungan.Text = Angka.Rupiah(form.JumlahHitungan);
        if (!mengisi && total.Nilai != form.Total) total.Isi(form.Total);
        total.JadikanIsian(form.RaguTotal && form.Total is not null);
        (cocok.Text, var baik) = form switch
        {
            { TotalDihitung: true } => ("Tidak ada baris total yang terbaca, jadi angka ini dijumlahkan dari barang. Cocokkan nama dan harga tiap barang dengan notanya.", false),
            { TotalCocok: true, RaguTotal: true } => ("Hitungannya cocok, tetapi tulisannya kurang jelas. Cocokkan harga dan total dengan notanya, termasuk banyaknya nol.", false),
            { TotalCocok: true } => ("Total cocok dengan jumlah barang.", true),
            { Total: null } => ("Total belum diisi.", false),
            { Selisih: > 0 } => ($"Total lebih besar {Ui.Rp(form.Selisih)} dari hitungan. Mungkin ada barang atau pajak yang belum tercatat.", false),
            { Pajak: > 0, PajakTermasuk: false } when -form.Selisih == form.Pajak => ("Total lebih kecil tepat sebesar pajaknya. Kalau pajaknya sudah termasuk harga barang, beri centang di atas.", false),
            _ => ($"Total lebih kecil {Ui.Rp(-form.Selisih)} dari hitungan. Mungkin ada diskon atau harga yang salah baca.", false),
        };
        cocok.SetTextColor(baik ? Ui.Pulpen : Ui.Marun);

        termasuk.Visibility = form.Pajak != 0 ? ViewStates.Visible : ViewStates.Gone;
        pajak.JadikanIsian(form.RaguPajak);
        bayar.JadikanIsian(form.RaguBayar && form.Bayar is not null);
        kembali.JadikanIsian(form.RaguBayar && form.Kembali is not null);
        (cocokBayar.Text, baik) = form switch
        {
            { Bayar: null, Kembali: null } => ("Tidak tertulis di nota. Boleh dikosongkan.", true),
            { Bayar: null } => ("Uang bayar belum diisi.", false),
            { Total: null } => ("Belum bisa dicocokkan karena totalnya belum diisi.", false),
            { BayarCocok: true, RaguBayar: true } => ("Hitungannya cocok, tetapi tulisannya kurang jelas. Cocokkan dengan notanya.", false),
            { BayarCocok: true } => ("Cocok dengan total di nota.", true),
            _ when form.Bayar >= form.Total => ($"Dengan total di nota, kembaliannya seharusnya {Ui.Rp(form.Bayar.Value - form.Total.Value)}.", false),
            _ => ("Uang bayar lebih kecil dari total di nota.", false),
        };
        cocokBayar.SetTextColor(!baik ? Ui.Marun : form.Bayar is null ? Ui.Pudar : Ui.Pulpen);
    }

    void TambahTulisan(LinearLayout isi)
    {
        var c = Utama;
        var mentah = Ui.Teks(c, string.Join("\n", bacaan!.Baris.Select(b => b.Teks)), 13, Ui.Tinta);
        mentah.SetTypeface(Typeface.Monospace, TypefaceStyle.Normal);
        mentah.SetTextIsSelectable(true);
        mentah.Visibility = ViewStates.Gone;
        isi.AddView(Ui.Teks(c, $"Dibaca dalam {(bacaan.Milidetik / 1000.0).ToString("0.0", Angka.Indonesia)} detik.", 14, Ui.Pudar), Ui.Tata(Ui.Penuh, Ui.Pas, c.Dp(12)));
        TextView lihat = null!;
        lihat = Ui.Tautan(c, "Lihat semua tulisan yang terbaca", () =>
        {
            bool buka = mentah.Visibility == ViewStates.Gone;
            mentah.Visibility = buka ? ViewStates.Visible : ViewStates.Gone;
            lihat.Text = buka ? "Tutup tulisan" : "Lihat semua tulisan yang terbaca";
        });
        isi.AddView(lihat);
        isi.AddView(mentah);
    }

    // ---- Simpan, hapus, dan kembali ----

    void TampilkanMasalah(IReadOnlyCollection<string> pesan)
    {
        masalah.Text = string.Join("\n", pesan);
        masalah.Visibility = pesan.Count > 0 ? ViewStates.Visible : ViewStates.Gone;
        if (pesan.Count > 0) masalah.RequestRectangleOnScreen(new Android.Graphics.Rect(0, 0, 1, 1));
    }

    void Simpan(bool sudahPasti)
    {
        if (form is null) return;
        var hasil = form.KeNota();
        var temuan = Validasi.Periksa(hasil, Layanan.HariIni, Layanan.Pengaturan.Toleransi);
        var blokir = temuan.Where(m => m.Tingkat == Tingkat.Blokir).Select(m => m.Pesan).ToList();
        TampilkanMasalah(blokir);
        if (blokir.Count > 0) return;
        if (!sudahPasti && temuan.Find(m => m.Tingkat == Tingkat.Konfirmasi) is { } k)
        {
            Ui.Tanya(Utama, "Tanggalnya sudah benar?", k.Pesan, "Ya, simpan", "Periksa lagi", () => Simpan(true));
            return;
        }
        if (temuan.Find(m => m.Tingkat == Tingkat.Review) is { } r)
        {
            Ui.Tanya(Utama, "Total belum cocok", r.Pesan + "\n\nNota tetap bisa disimpan, tetapi belum dihitung di Beranda sampai totalnya cocok.", "Simpan saja", "Periksa lagi", () => Tulis(hasil, StatusNota.PerluReview));
            return;
        }
        Tulis(hasil, StatusNota.Selesai);
    }

    void Tulis(Nota hasil, StatusNota status)
    {
        hasil.Status = status;
        Layanan.Gudang.Simpan(hasil, form!.HitungKoreksi());
        // Nota lama masuk ke minggunya sendiri, jadi Beranda langsung dibuka di minggu itu supaya hasilnya terlihat.
        Utama.Beritakan(status == StatusNota.Selesai ? $"Nota tersimpan di minggu {Ui.Minggu(GudangData.Senin(hasil.Tanggal!.Value))}." : "Nota tersimpan, tetapi totalnya belum cocok.");
        Utama.Buka(dariDaftar ? new DaftarNota(Utama) : new Beranda(Utama, GudangData.Senin(hasil.Tanggal!.Value)));
    }

    void Hapus() => Ui.Tanya(Utama, "Hapus nota ini?", "Nota, isinya, dan fotonya dihapus dari HP ini. Tindakan ini tidak bisa dibatalkan.", "Hapus nota", "Batal", () =>
    {
        Layanan.Hapus(nota);
        Utama.Beritakan("Nota dihapus.");
        Tinggalkan();
    });

    void Tinggalkan() => Utama.Buka(dariDaftar ? new DaftarNota(Utama) : new Beranda(Utama));

    public override bool Kembali()
    {
        if (form is null || nota.Status != StatusNota.Baru && form.HitungKoreksi().Count == 0) Tinggalkan();
        else if (nota.Status == StatusNota.Baru) Ui.Tanya(Utama, "Nota belum disimpan", "Fotonya tetap ada di daftar Nota dan bisa dibaca lagi nanti. Isian di sini tidak disimpan.", "Tinggalkan", "Lanjut memeriksa", Tinggalkan);
        else Ui.Tanya(Utama, "Perubahan belum disimpan", "Kalau ditinggalkan, perubahan di nota ini hilang.", "Tinggalkan", "Lanjut memeriksa", Tinggalkan);
        return true;
    }
}

/// <summary>Foto nota layar penuh. Bisa diperbesar dengan dua jari dan digeser.</summary>
public sealed class FotoPenuh(MainActivity utama, Layar asal, string berkas) : Layar(utama)
{
    public override bool DenganNavigasi => false;

    public override View Buat()
    {
        var l = new FrameLayout(Utama);
        l.SetBackgroundColor(Ui.Tinta);
        if (File.Exists(berkas)) l.AddView(new Gambar(Utama, BitmapFactory.DecodeFile(berkas)!), new FrameLayout.LayoutParams(Ui.Penuh, Ui.Penuh));
        else l.AddView(Ui.Kotak(Utama, "Berkas foto nota ini tidak ditemukan.", Ui.MerahJambu, Ui.Marun));
        l.AddView(Ui.Tombol(Utama, "Kembali ke isian", false, () => Kembali()), new FrameLayout.LayoutParams(Ui.Pas, Utama.Dp(48), GravityFlags.Bottom | GravityFlags.CenterHorizontal) { BottomMargin = Utama.Dp(16) });
        return l;
    }

    public override bool Kembali()
    {
        Utama.Buka(asal);
        return true;
    }

    sealed class Gambar : ImageView
    {
        readonly Bitmap foto;
        readonly ScaleGestureDetector cubit;
        readonly Matrix letak = new();
        float skala = 1, x, y;
        int penunjuk = -1;

        public Gambar(Android.Content.Context c, Bitmap foto) : base(c)
        {
            this.foto = foto;
            ContentDescription = "Foto nota";
            SetScaleType(ScaleType.Matrix);
            SetImageBitmap(foto);
            cubit = new ScaleGestureDetector(c, new Cubit(this));
        }

        protected override void OnSizeChanged(int w, int h, int lamaW, int lamaH)
        {
            base.OnSizeChanged(w, h, lamaW, lamaH);
            skala = 1;
            float s = Math.Min((float)w / foto.Width, (float)h / foto.Height);
            letak.SetScale(s, s);
            letak.PostTranslate((w - foto.Width * s) / 2, (h - foto.Height * s) / 2);
            ImageMatrix = letak;
        }

        public override bool OnTouchEvent(MotionEvent? e)
        {
            cubit.OnTouchEvent(e!);
            if (e!.ActionMasked == MotionEventActions.Move && e.GetPointerId(0) == penunjuk && !cubit.IsInProgress)
            {
                letak.PostTranslate(e.GetX(0) - x, e.GetY(0) - y);
                ImageMatrix = letak;
            }
            (penunjuk, x, y) = (e.GetPointerId(0), e.GetX(0), e.GetY(0));
            return true;
        }

        void Perbesar(float kali, float px, float py)
        {
            kali = Math.Clamp(skala * kali, 1, 8) / skala;
            skala *= kali;
            letak.PostScale(kali, kali, px, py);
            ImageMatrix = letak;
        }

        sealed class Cubit(Gambar g) : ScaleGestureDetector.SimpleOnScaleGestureListener
        {
            public override bool OnScale(ScaleGestureDetector d)
            {
                g.Perbesar(d.ScaleFactor, d.FocusX, d.FocusY);
                return true;
            }
        }
    }
}
