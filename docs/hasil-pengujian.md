# Hasil pengujian versi 0.1.5

Diuji 25 dan 26 Desember 2026 di laptop pengembangan: Ryzen 5 5600H, RAM 16 GB, Windows 11. **Ini bukan PC spesifikasi rendah yang menjadi target**, jadi angka waktu di bawah belum membuktikan target PRD.

## Akurasi baseline

50 foto struk dari CORD v2 (bagian test, nomor 50–99). Kumpulan ini tidak dipakai untuk menulis atau menyetel pembaca nota, tetapi sudah diukur sekali di setiap versi.

| Ukuran | 0.1.0 | 0.1.1 | 0.1.2 sampai 0.1.4 | 0.1.5 |
| --- | --- | --- | --- | --- |
| Total benar | 40/48 (83%) | 42/48 (88%) | 42/48 (88%) | 43/48 (90%) |
| Item ditemukan | 101/113 (89%) | 98/113 (87%) | 99/113 (88%) | 99/113 (88%) |
| Item yang dibaca memang benar | 101/127 (80%) | 98/123 (80%) | 99/123 (80%) | 99/123 (80%) |
| Banyaknya benar, dari item yang ditemukan | 86/95 (91%) | 85/93 (91%) | 86/94 (91%) | 86/94 (91%) |
| Nota yang ditandai perlu diperiksa | 30/50 (60%) | 29/50 (58%) | 29/50 (58%) | 29/50 (58%) |
| **Total salah tanpa tanda** | **1/50 (2%)** | **0/50** | **0/50** | **0/50** |
| Banyaknya salah tanpa tanda | 7/95 (7%) | 7/93 (8%) | 7/94 (7%) | 7/94 (7%) |
| Tepi nota ditemukan | 19/50 (38%) | 19/50 (38%) | 19/50 (38%) | 19/50 (38%) |

Pada nota yang dipakai menyetel parser, total yang benar mencapai 46/48. Selisihnya dengan 43/48 menunjukkan parser sebagian terbiasa dengan data penyetelan, jadi pakailah angka di tabel.

Kalau tepi nota tidak ditemukan, foto dibaca tanpa diluruskan. Banyak foto CORD memang terpotong atau tepinya tidak kontras. Nota di atas alas gelap dengan kamera tetap seharusnya lebih mudah, tetapi itu belum diukur.

### Tanggal dan nama toko

CORD menyamarkan tanggal dan nama toko, jadi keduanya baru terukur di 0.1.2 dengan 70 foto struk dan faktur Indonesia dari pencarian gambar di internet. Separuhnya dipakai untuk menyusun aturan. Tabel ini hanya memuat separuh yang lain, yang kesalahannya tidak pernah dilihat satu per satu.

| 35 nota yang disisihkan | 0.1.1 | 0.1.2 |
| --- | --- | --- |
| Tanggal benar | 28/34 (82%) | 31/34 (91%) |
| Nama toko benar | 21/32 (66%) | 32/32 (100%) |
| Total benar | 31/33 (94%) | 33/33 (100%) |
| Tanggal salah tanpa tanda | 3 | 0 |
| Nama toko salah tanpa tanda | 5 | 0 |
| Total salah tanpa tanda | 1 | 0 |

Pada separuh yang dipakai menyusun aturan, hasil 0.1.2 adalah tanggal 28/31 (90%), toko 29/33 (88%), dan total 28/32 (88%). Angka ini yang lebih aman dijadikan patokan. Alasannya:

- Contohnya sedikit, jadi satu nota menggeser hasil sekitar 3%.
- Jaringan ritel seperti Indomaret dan Alfamart ada di kedua separuh, dan aplikasi memang mengenali namanya.
- Labelnya dibuat satu orang, yaitu pembuat aplikasi, tanpa pemeriksa kedua.
- Foto yang diunggah orang ke internet biasanya cukup jelas.

Fotonya milik orang lain dan bisa memuat data pribadi, jadi tidak disimpan di proyek ini.

### Struk supermarket, sejak 0.1.5

Satu struk supermarket milik pengguna terbaca totalnya, tetapi tanpa satu barang pun. Nama perusahaan di kepala struk memuat kata "Mandiri" dan dikira baris pembayaran. Sebab yang sama ditemukan pada 5 dari 69 struk dan faktur dari internet.

| | 0.1.4 | 0.1.5 |
| --- | --- | --- |
| Struk pengguna, dan 11 ubahannya (geser, putar, terang, gelap, buram, derau, dan lainnya): semua barang benar | 0 dari 12 | 12 dari 12 |
| Struk yang sama: total benar | 10 dari 12, ditandai ragu | 11 dari 12, satu kosong |
| 69 struk dan faktur dari internet: tidak satu pun barang terbaca | 9 | 4 |
| 69 struk dan faktur dari internet: total benar | 60 dari 64 | 59 dari 64 |
| 150 struk CORD: total benar | 129 dari 143 | 131 dari 143 |
| Total salah tanpa tanda, di 69 struk dari internet | 0 | 0 |

- **Struk pengguna dipakai menyusun aturannya**, jadi hasilnya pasti bagus. Struk dari internet dan CORD dipakai untuk memastikan perbaikannya tidak merusak struk lain.
- **Satu faktur memburuk.** OCR salah membaca angka tunainya, dan angka itu kini masuk ke baris yang benar, sehingga dua angka yang salah tampak saling membuktikan. Totalnya tetap ditandai ragu.
- **Logo toko tetap tidak terbaca.** Yang muncul nama perusahaannya, dan bisa diganti sekali supaya diingat aplikasi.

### Pembetulan ejaan

Kosakata nota membetulkan kata yang salah baca satu atau dua huruf. Yang dihitung hanya kata yang ada di label CORD.

| | Struk penyetelan (100) | Struk yang disisihkan (50) |
| --- | --- | --- |
| Kata salah baca yang menjadi benar | 20 | 5 |
| Kata benar yang menjadi kata lain | 0 | 0 |
| Kata salah baca yang tetap salah | 34 | 20 |

Jadi kosakata ini membantu, tetapi belum membetulkan sebagian besar salah baca. Ejaan tidak baku yang memang tercetak, seperti "DONNUT", ikut diseragamkan menjadi "DONUT".

Risikonya diuji dengan 31.057 kata dari daftar kata umum Indonesia, dengan anggapan terburuk bahwa semuanya terbaca samar: 296 (1%) berubah menjadi kata lain. Sebagian lalu ditambahkan ke daftar yang tidak boleh diubah, misalnya nama kota.

### Tulisan tangan

Mulai diukur di 0.1.3, dan **contohnya hanya dua nota**. Angka ini menunjukkan arah, bukan ketelitian yang bisa dijanjikan.

| | 0.1.2 | 0.1.3 |
| --- | --- | --- |
| Nota pengguna, satu nota difoto lima kali di 640 × 480: harga benar | 1 dari 10 | 10 dari 10 |
| Nota yang sama: total benar (dijumlahkan dari barang) | 0 dari 5 | 5 dari 5 |
| Nota sayur dari internet: harga benar | 1 dari 8 | 4 dari 8 |
| Nota sayur dari internet: total | kosong | salah, ditandai |

Nota pengguna dipakai menyusun aturannya, jadi hasilnya pasti bagus. Nota sayur awalnya disisihkan, tetapi tiga kelemahan yang terlihat di sana lalu diperbaiki, jadi ia pun bukan lagi data uji yang bersih. Dari empat harga sayur yang gagal, dua muncul dengan angka salah dan tanda kuning, dan dua tidak muncul sebagai barang.

Hasil struk cetak tidak berubah. Pada 150 foto CORD, tiga struk yang total aslinya tidak terbaca kini berisi total hitungan, semuanya ditandai kuning. Setidaknya satu di antaranya salah, karena baris pembayarannya ikut terhitung sebagai barang.

Daftar nama barang dua kata atau lebih diuji pada 1.721 nama barang dari CORD, dengan anggapan semuanya terbaca samar. Setelah diperbaiki, hanya satu yang berubah: "TEA TAWAR" menjadi "TEH TAWAR".

#### Nota bertabel, sejak 0.1.4

Nota kontan bertabel yang hasilnya masih ragu kini dibaca sekali lagi dengan cara khusus (lihat [keputusan-teknis.md](keputusan-teknis.md)). "Benar" berarti semua harga, potongan, dan total benar.

| | 0.1.3 | 0.1.4 |
| --- | --- | --- |
| Nota pengguna kedua, satu nota difoto tiga kali di 640 × 480 | 0 dari 3 | 2 dari 3 |
| Nota pengguna pertama, difoto enam kali: harga benar | 12 dari 12 | 12 dari 12 |
| 24 nota rekaan acak dengan huruf tulisan tangan, angka berdempetan, foto kecil dan buram | 17 dari 24 | 24 dari 24 |
| 150 struk cetak CORD | | sama persis dengan 0.1.3 |

- **Nota pengguna dipakai menyusun aturannya.** Hanya nota rekaan yang tidak dipakai menyetel, dan huruf komputernya jauh lebih teratur daripada tulisan orang.
- **Hasilnya peka terhadap mutu foto.** Tiap foto nota kedua diubah sedikit dengan 12 cara (geser, putar, terang, kontras, ketajaman, kompresi). Yang tetap benar: 12, 10, dan 0 dari 12.
- **Foto ketiga salah dengan hitungan yang cocok**, karena satu digit hilang di harga dan total sekaligus. Karena itu tulisan tangan selalu ditandai kuning, dan pesannya meminta banyaknya nol dicocokkan dengan foto.
- **Struk kusut yang hurufnya sekitar 6 piksel** tetap tidak terbaca.

### Nota di dalam bingkai kamera

Foto CORD hampir selalu dipenuhi nota, sedangkan di gambar kamera notanya hanya sebagian. Karena itu 25 nota ditempelkan ke bingkai kamera kosong pada tiga ukuran. Ini simulasi, bukan foto kamera sungguhan.

| Gambar kamera | Total benar, 0.1.0 | Total benar, 0.1.1 |
| --- | --- | --- |
| 640 × 480 | 11/25 (44%) | 21/25 (84%) |
| 1280 × 720 | 19/25 (76%) | 23/25 (92%) |
| 1920 × 1080 | 21/25 (84%) | 22/25 (88%) |

Tidak ada total salah tanpa tanda di semua ukuran. Simulasi ini tidak diulang sejak 0.1.2, karena pengolahan gambarnya tidak berubah.

Simulasi ini lebih mudah daripada kenyataan. Tiga foto asli pertama dari kamera 640 × 480, dengan nota kusut yang dipegang dan cahaya dari belakang, **tetap tidak terbaca** di 0.1.1, dan versi sesudahnya tidak mengubahnya. Untuk foto seperti itu aplikasi hanya bisa mencegahnya: ada peringatan kalau gambar kamera di bawah 720 px.

### Yang belum terukur

- **Nota Anda sendiri.** Rencana PRD adalah 50 nota berlabel milik sendiri. Caranya ada di [evaluasi/README.md](../evaluasi/README.md).
- **Tulisan tangan orang lain.** Tiga nota belum cukup. Model OCR ini dibuat untuk teks cetak, jadi tulisan sambung atau tidak rapi kemungkinan banyak yang salah.
- **Struk termal yang pudar.** Tidak diuji khusus.

## Kecepatan dan memori

Diukur di 0.1.1, kecuali baris nota bertabel, puncak RAM, dan ukuran pemasang yang diukur di 0.1.4.

| Ukuran | Target PRD | Hasil di laptop pengembangan |
| --- | --- | --- |
| Buka file foto sampai form terisi | < 5 detik | 1,3–3,5 detik; yang terlama adalah nota pertama setelah aplikasi dibuka |
| Nota bertabel tulisan tangan yang dibaca dua kali | < 5 detik | 2,4–4,3 detik; **6,3–6,9 detik kalau prosesornya dibatasi 2 inti** |
| Baca satu nota, 1 thread (16 foto) | | median 1,1 detik, terlama 3,1 detik |
| RAM diam, sebelum membaca nota | < 150 MB | 53–60 MB privat (151 MB termasuk pustaka bersama) |
| RAM diam, setelah OCR dilepas | < 150 MB | 89–118 MB privat (231–262 MB termasuk pustaka bersama) |
| RAM dalam 60 detik setelah membaca | | 172–222 MB privat |
| Puncak RAM saat membaca | | 485–611 MB |
| Aplikasi siap dipakai | | 0,6–0,8 detik; 1,7 detik pertama kali setelah dipasang |
| Ukuran pemasang | < 150 MB | 95 MB (279 MB setelah terpasang) |

"Privat" adalah angka di kolom Memory pada Task Manager. Di PC dengan RAM 4 GB, perhatikan puncaknya, bukan hanya angka saat diam.

## Kebutuhan fungsional

Setiap baris dicoba di aplikasi yang berjalan, selain diuji otomatis (342 tes, semua lulus). Percobaan di aplikasi dilakukan di 0.1.0 dan 0.1.1. Di 0.1.2 sampai 0.1.5 yang diulang hanya alur foto sampai simpan, dengan kamera tiruan; di 0.1.4 notanya nota bertabel tulisan tangan, dan di 0.1.5 struk supermarket.

| Kode | Yang diperiksa | Hasil |
| --- | --- | --- |
| FR-01 | Daftar kamera, pratinjau dengan bingkai, jepret lewat tombol dan spasi | Lulus dengan kamera virtual di 0.1.0, dan kamera tiruan di 0.1.1 |
| FR-02 | Deteksi tepi dan pelurusan | Lulus; pada foto CORD tepi ditemukan 38% |
| FR-03 | Foto buram dan gelap ditolak dengan saran foto ulang | Lulus |
| FR-04 | Tanggal, toko, barang, dan total terisi otomatis | Lulus; akurasinya di atas |
| FR-05 | Semua isian bisa diubah sebelum disimpan | Lulus |
| FR-06 | Total yang tidak cocok ditandai dan masuk perlu review | Lulus |
| FR-07 | Tambah, ubah, hapus kategori; nama ganda ditolak | Lulus |
| FR-08 | Kategori toko diingat, termasuk saat namanya salah baca ("WARUNG 4O4") | Lulus |
| FR-09 | Total mingguan per kategori | Lulus |
| FR-10 | Ekspor CSV dan XLSX untuk rentang tanggal | Lulus; berkasnya belum dibuka di Excel |
| FR-11 | Cadangan database dan foto dalam satu ZIP | Lulus |
| FR-12 | Pulihkan dari ZIP; data sebelumnya dicadangkan otomatis | Lulus |

## Kondisi gagal

| Kondisi | Yang terjadi |
| --- | --- |
| Kamera hanya memberi 640 × 480 (disimulasikan) | Peringatan muncul di bawah pilihan kamera, dan hilang saat kamera lain dipilih |
| Total tertulis tetapi tidak terbaca | Pesan menyarankan mengisi sendiri atau memotret ulang, beserta caranya |
| Tidak ada baris total yang terbaca | Total dijumlahkan dari barang, ditandai kuning, dan pengguna diminta mencocokkan barangnya |
| Tidak ada kamera (disimulasikan) | Pesan muncul, foto bisa dipilih dari file |
| Disk hampir penuh (disimulasikan) | Foto tidak disimpan, pengguna diberi tahu, nota tetap bisa dicatat |
| Database rusak, ada cadangan | Ditawarkan pulih; nota kembali, berkas rusak disimpan |
| Database rusak, tanpa cadangan | Ditawarkan mulai dari data kosong; berkas rusak disimpan |
| Berkas yang dipilih bukan foto | Pesan jelas, aplikasi tetap berjalan |
| Pindah layar sebelum menyimpan | Ditanya dulu; Enter memilih tetap di form |

Versi terpasang tidak membuka koneksi jaringan saat dipakai membaca nota.

## Yang masih harus diuji di perangkat asli

1. Kamera USB sungguhan di lengan penyangga, termasuk kabel yang dicabut saat dipakai.
2. PC spesifikasi rendah yang menjadi target, untuk waktu di bawah 5 detik.
3. Pemasangan di Windows 10 yang bersih.
4. Perbandingan waktu dengan pencatatan manual, bersama pengguna uji.
