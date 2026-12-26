# Keputusan teknis

Ringkasan pilihan yang memengaruhi bentuk aplikasi, dan alasannya. Angka pengukurannya ada di [hasil-pengujian.md](hasil-pengujian.md).

## OCR: RapidOCR (PP-OCRv5 Latin, ONNX Runtime), bukan Tesseract

Diuji pada 50 struk Indonesia dari CORD v2, dihitung dari angka di label yang muncul di teks OCR:

| Mesin | Angka terbaca | Total terbaca | Puncak RAM |
| --- | --- | --- | --- |
| Tesseract `ind` (fast) | 44% | 38% | tidak dicatat |
| RapidOCR 960 px | 90% | 87% | 393 MB |
| **RapidOCR 1280 px, tanpa arena** | **93%** | **89%** | **537 MB** |
| RapidOCR bawaan | 96% | 91% | 1.292 MB |

Tesseract jauh tertinggal pada foto struk yang miring atau kusut. Setelan bawaan RapidOCR sedikit lebih teliti, tetapi RAM-nya terlalu besar untuk PC target. Setelah pembaca notanya selesai ditulis, puncak RAM saat evaluasi turun ke 426–482 MB pada versi 0.1.0.

### Model lain dari keluarga yang sama

Untuk 0.1.3, tiga model pengenal PP-OCRv5 lain dicoba, karena model Latin dibuat terutama untuk teks cetak. Pencari baris, pengolahan gambar, dan parsernya sama. Struk cetaknya 25 foto CORD. Nota tulisan tangannya dua: satu nota pengguna yang difoto lima kali (10 harga), dan satu nota sayur dari internet (8 harga). Angka di contoh salah bacanya disamarkan.

| Model | Ukuran | Kata, struk cetak | Angka uang, struk cetak | "Rp" di nota pengguna |
| --- | --- | --- | --- | --- |
| **Latin mobile (dipakai)** | sudah ada | 97% | 99% | huruf "p" tersisa di semua 10 harga |
| Server | 84,5 MB | 98% | 96% | kadang menjadi angka: "20.7.500" |
| Mobile | 16,5 MB | 98% | 99% | kadang menjadi angka: "40.7.500" |
| English mobile | 7,8 MB | 98% | 99% | kadang menjadi angka: "917.500" |

Model Latin dipertahankan. Di struk cetak bedanya tidak berarti, sedangkan di tulisan tangan ketiga model lain bisa mengubah Rp 17.500 menjadi 917.500, kesalahan yang tidak bisa dikenali parser. Di model Latin huruf "p"-nya selalu tersisa, sehingga harganya masih bisa dipulihkan. Di nota sayur tidak ada model yang jelas lebih baik. Nota tulisan tangannya terlalu sedikit untuk memberi peringkat, jadi ini layak diulang kalau sudah ada lebih banyak contoh.

Sejak 0.1.4 model English mobile ikut dipakai, tetapi hanya sebagai pendapat kedua untuk nota bertabel tulisan tangan. Dua model yang kesalahannya berbeda lebih berguna daripada satu model besar.

## Foto kecil diperbesar, dan area tulisan dibaca lebih dekat

Versi 0.1.0 gagal membaca nota asli pertama dari kamera 640 × 480. Ada dua sebab di aplikasi: RapidOCR hanya mengecilkan gambar dan tidak pernah memperbesarnya, dan foto yang tepinya tidak ditemukan dibaca seluruh bingkainya, sehingga huruf nota ikut mengecil. Sejak 0.1.1:

- Gambar yang lebih kecil dari 1280 px diperbesar sebelum OCR, paling banyak 4 kali.
- Kalau tepi nota tidak ditemukan, area yang bertulisan dipotong dari foto asli dan dibaca sekali lagi. Hasil dengan teks terbanyak yang dipakai.
- Aplikasi memperingatkan kalau gambar yang benar-benar datang dari kamera lebih kecil dari 720 px di sisi pendeknya. Sebagian kamera mengabaikan ukuran yang diminta tanpa memberi tahu.

Sejak 0.1.2, jepretan yang lebih besar dari 2000 px dikecilkan dulu, sama seperti foto dari berkas. Tanpa itu, kamera yang mengirim gambar lebih besar dari permintaan membuat satu barang hilang dan total salah baca saat diuji.

Harganya adalah waktu baca yang lebih lama pada foto tanpa tepi, dan puncak RAM yang naik menjadi sekitar 530 MB. Meratakan kontras juga dicoba, tetapi tidak dipakai: total tetap tidak terbaca dan muncul barang yang tidak ada di nota.

## Masa pakai model OCR

Modelnya dimuat saat foto pertama dibaca dan dilepas setelah 60 detik tidak dipakai.

## Parser berbasis aturan, bukan model bahasa

Parser menyusun teks menjadi baris, mencari total lewat kata kunci, lalu memeriksanya dengan hitungan barang, uang tunai, dan kembalian. Kalau total salah baca tetapi dua angka lain sepakat, total diperbaiki dan **tetap ditandai** untuk diperiksa. Alasannya: ringan, bisa diuji, dan kesalahannya bisa dijelaskan. PRD juga mengecualikan model besar.

### Struk supermarket dan kertas melengkung

Struk supermarket pertama dari pengguna kehilangan semua barangnya, padahal OCR membaca hampir semua barisnya dengan benar. Sejak 0.1.5:

- Kata pembayaran yang juga nama ("Mandiri", "Dana") baru dianggap pembayaran setelah ada barang, atau kalau barisnya memang memuat angka uang.
- Kemiringan teks dihitung setempat, karena kertas yang melengkung miringnya berbeda di atas dan di bawah. Cara ini lebih mudah terganggu kotak yang salah ukur, jadi hanya dipakai kalau menyatukan lebih banyak potongan daripada satu kemiringan untuk seluruh nota, atau sama banyak tetapi jelas lebih pas.
- "Disc : 5% : 19.000" di bawah "1 X @20.000" adalah harga setelah diskon, bukan besar potongannya. Ini hanya berlaku kalau persennya membuktikan, dan harga barangnya lalu dicatat bersih.
- Potongan yang dicetak setelah total dikurangkan hanya kalau hasilnya sama dengan tunai dikurangi kembalian. Voucher dianggap alat bayar.
- Angka di ujung nama ("TISU 250 100") bukan harga kalau baris di bawahnya sudah memuat banyaknya, harga, dan jumlah yang cocok.

### Harga tulisan tangan dan nota tanpa total

Nota tulisan tangan pertama dari pengguna gagal karena parsernya, bukan OCR-nya. "Rp 17.500" terbaca "xp17-500", "p17.500", atau "Ep.17.500", dan semuanya dibuang karena bukan bentuk angka uang. Sejak 0.1.3:

- "Rp" yang salah baca, titik ribuan yang terbaca "-", ":", atau "·", dan nol yang hilang satu ("30.00") ditulis ulang menjadi harga. Hasilnya **selalu ditandai kuning**, karena ini tebakan dari bentuknya. Nol yang hilang hanya dilengkapi di baris yang terbaca samar.
- "SOP", "CUP", "SP", "7 UP", dan nomor telepon tidak dianggap "Rp".
- "Jumlah Rp." di kaki nota kontan dikenali sebagai total.
- Kalau tidak ada baris total, subtotal, atau pembayaran yang terbaca, total dijumlahkan dari barang dan form mengatakannya. Total itu ikut berubah saat barang dibetulkan, sampai pengguna mengisi totalnya sendiri. Kalau labelnya ada tetapi angkanya tidak terbaca, total tetap dikosongkan.
- Nama yang spasinya hilang dicocokkan dengan daftar nama barang yang lazim, misalnya "Gulapasir" menjadi "Gula pasir".

### Nota bertabel: menimbang kemungkinan, bukan membetulkan teks

Nota tulisan tangan kedua gagal di tempat lain. Harga seperti 314.000 terbaca "31.80": digitnya sudah hilang sebelum sampai ke parser, jadi tidak ada aturan teks yang bisa memulihkannya. Tetapi di keluaran mentah model, digit yang benar masih punya peluang. Sejak 0.1.4 (folder `Tulisan`):

- Model dijalankan langsung, dan setiap harga dari Rp 500 sampai Rp 999.900 dinilai peluangnya terhadap tulisan, dari tiga potongan dan dua model. Huruf yang mirip digit ikut dihitung. Dengan menghitung bagian ribuan dari depan dan ratusan dari belakang, hampir 10.000 harga selesai dinilai dalam hitungan milidetik.
- Harga barang, potongan, dan total dipilih **bersama-sama** supaya hitungannya cocok. Potongan yang kabur diambil dari selisihnya.
- Tanggal, tahun, dan ukuran ban dinilai dengan cara yang sama dari daftar jawaban yang mungkin, karena garis miring hampir selalu terbaca sebagai angka 1 atau 7.
- Logo toko berwarna biru dibaca dengan jendela yang digeser, karena pencari tulisan sering melewatkannya.
- Cara ini hanya jalan kalau hasil biasa masih ragu **dan** kepala tabelnya terbaca. Dari 150 struk cetak, 7 yang memenuhi syarat kedua, dan tidak satu pun hasilnya berubah.
- Hasilnya menggantikan bacaan biasa hanya kalau ada bukti lebih: cocok dengan total yang tertulis, atau menemukan barang yang terlewat. Semuanya tetap ditandai kuning.

Model server (84 MB lebih) juga dicoba. Hasilnya tidak lebih baik daripada gabungan dua model kecil, dan pemasangnya akan melewati 150 MB. Meregangkan gambar harga ke samping juga tidak menolong.

Risiko yang diterima: kalau bagian bawah struk terpotong, total hitungannya bisa salah. Total itu selalu ditandai kuning.

## Yang dilatih adalah lapisan bahasanya, bukan jaringan OCR-nya

Di 0.1.2 aplikasi belajar cara nota Indonesia ditulis. Jaringan OCR-nya tidak dilatih ulang, karena dua hal:

- Pada 100 struk penyetelan, sekitar 91% kata dan 90% angka uang sudah terbaca tepat. Kelemahan yang lebih besar ada di penafsirannya: nama toko benar hanya 48–66%.
- Melatih ulang jaringan membutuhkan GPU NVIDIA dan ribuan nota berlabel. Keduanya belum ada.

Lapisan bahasanya terdiri dari tiga bagian:

- **Tanggal** (`PenguraiTanggal`). Mengenali bentuk angka, nama bulan Indonesia dan Inggris, singkatan, dan salah baca seperti "Ju1". Tanggal jatuh tempo, pengukuhan pajak, dan masa promo dilewati. Kalau ada dua tanggal yang sama kuat, hasilnya ditandai.
- **Nama toko** (`PengenalToko`). Membedakan nama usaha dari judul dokumen, alamat, dan penerima faktur. Jaringan ritel dikenali dari nama perusahaannya, karena logonya sering tidak terbaca.
- **Nama barang** (`Kosakata`). Mencocokkan kata dengan 1.163 kata nota Indonesia. Huruf yang bentuknya mirip, seperti M dan H, dihitung lebih dekat.

Mengubah kata yang sudah benar lebih merugikan daripada melewatkan yang salah. Karena itu kosakata tidak menyentuh kata yang terbaca dengan keyakinan 0,985 ke atas, 1.862 kata sah lain yang terdaftar, dan kata yang punya dua calon sama dekat. Percobaan pertama tanpa batas itu mengubah 315 dari 13.581 kata umum, misalnya "ACAR" menjadi "AGAR".

Sumber kosakatanya adalah daftar yang ditulis untuk proyek ini dan kata dari 800 struk latih CORD v2 (CC BY 4.0). Daftar kata umum [FrequencyWords](https://github.com/hermitdave/FrequencyWords) (CC BY-SA 4.0) hanya dipakai untuk menguji, tidak ikut di aplikasi.

## Render tanpa GPU

WPF dijalankan dengan `RenderMode.SoftwareOnly`. Working set saat diam turun sekitar 50 MB (205 menjadi 153 MB), dan tampilan yang datar tidak membutuhkan GPU. Harganya adalah CPU sedikit lebih tinggi selama pratinjau kamera, jadi pratinjau dibatasi 960 px dan 15 gambar per detik.

## Data di `%LOCALAPPDATA%\AplikasiNota`

Bukan di Documents, karena folder itu sering disinkronkan OneDrive. PRD mensyaratkan data tidak keluar dari komputer. Melepas program tidak menghapus folder ini. Lokasinya bisa diganti lewat variabel lingkungan `BACANOTA_DATA`.

## Tambahan pada model data PRD: `penyesuaian`

Nota punya satu angka tambahan untuk pajak, diskon, biaya layanan, dan pembulatan. Tanpa itu, setiap nota yang memuat PPN akan selalu dianggap "total tidak cocok".

## Hanya nota berstatus Selesai yang masuk laporan

Nota yang totalnya belum cocok tetap tersimpan, tetapi tidak ikut dijumlahkan. Layar laporan menyebutkan berapa nota dan berapa rupiah yang belum dihitung.

## Jawaban untuk pertanyaan terbuka di PRD

- **Satu pengguna atau beberapa?** Satu pengguna, tanpa login.
- **Kategori bawaan?** Ada delapan, dan semuanya bisa diubah atau dihapus: Bahan segar, Bahan kering dan bumbu, Minuman, Kemasan, Gas dan energi, Peralatan, Transportasi, Lainnya.

## Pemasang

- Dipasang per pengguna, jadi tidak butuh administrator.
- .NET dan runtime Visual C++ ikut di dalamnya, jadi PC target tidak perlu memasang apa pun dan tidak perlu internet.
- Pembaca video FFmpeg bawaan OpenCV (30 MB) dibuang karena kamera USB dibaca lewat DirectShow.
- Pemasangnya belum ditandatangani secara digital. Windows SmartScreen akan menampilkan peringatan saat pertama dibuka di PC lain.
