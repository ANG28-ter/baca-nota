# Studi kasus: mencatat nota belanja tanpa internet

*Draf. Bagian bertanda [isi] menunggu uji coba dengan pengguna.*

## Masalah

Pemilik usaha kuliner kecil belanja hampir setiap hari dan pulang membawa setumpuk nota. Mencatatnya ke buku atau spreadsheet memakan waktu, sehingga sering ditunda, dan pengeluaran mingguan akhirnya hanya dikira-kira. Aplikasi pembaca nota yang ada umumnya memerlukan internet dan mengirim foto ke server.

## Batasan

- Berjalan di PC Windows lama, tanpa internet
- Satu kamera USB di lengan penyangga
- Data tidak keluar dari komputer

## Solusi

Foto, periksa, simpan. Aplikasi meluruskan foto, membaca teksnya di komputer itu juga, lalu mengisi form yang bentuknya meniru nota kontan. Bagian yang diragukan berwarna kuning. Laporan mingguan per kategori langsung tersedia.

![Form periksa nota](gambar/review.png)

## Enam keputusan yang paling berpengaruh

**Mengukur OCR sebelum memilih.** Tesseract, pilihan yang paling umum, hanya membaca 44% angka pada 50 foto struk Indonesia. RapidOCR membaca 93%. Harganya RAM yang lebih besar, yang ditekan dengan mematikan arena memori (dari 1.292 menjadi 537 MB) dan melepas model setelah 60 detik.

**Mengutamakan kesalahan yang terlihat.** OCR pasti kadang salah. Yang berbahaya adalah salah tanpa ketahuan. Karena itu total selalu dicocokkan dengan jumlah barang, uang tunai, dan kembalian, dan nota yang tidak cocok tidak masuk laporan sebelum dibetulkan. Pada 50 nota uji, tidak ada total salah yang lolos tanpa tanda.

**Menyisihkan data uji.** Pada data yang dipakai menyetel, total yang benar 96%. Pada data yang disisihkan, 88%. Angka kedua yang dilaporkan.

**Percaya pada nota asli, bukan hanya dataset.** Versi pertama lulus semua uji, lalu gagal pada tiga foto asli pertamanya: kameranya diam-diam hanya mengirim 640 × 480. Foto di dataset selalu dipenuhi nota, jadi masalah itu tidak pernah terlihat. Uji baru menaruh nota di dalam bingkai kamera. Di 640 × 480, total yang benar naik dari 11 menjadi 21 dari 25 nota, dan aplikasi kini memperingatkan soal kamera yang terlalu kecil.

**Mengajarkan bahasa nota, bukan melatih ulang OCR.** Pengukuran menunjukkan hurufnya sebagian besar sudah terbaca, tetapi artinya belum: nama toko benar hanya 66%. Aturan tanggal, nama toko, dan kosakata disusun dari struk asli, lalu diuji pada struk yang disisihkan. Versi pertama kosakata ikut merusak kata yang benar ("ACAR" menjadi "AGAR"), sehingga kata yang terbaca jelas sekarang tidak pernah diubah.

**Mencari sebab sebelum mengganti alat.** Nota tulisan tangan pertama dari pengguna tidak terbaca, dan dugaan awalnya kamera yang terlalu kecil. Ternyata OCR membaca hampir semuanya, tetapi "Rp 17.500" menjadi "xp17-500" dan dibuang parser. Tiga model OCR lain dicoba dan tidak lebih aman, karena kadang mengubah "Rp 17.500" menjadi "917.500". Yang diperbaiki akhirnya parsernya, tanpa menambah ukuran aplikasi. Di nota itu, harga yang benar naik dari 1 menjadi 10 dari 10 bacaan.

**Menguji di luar aplikasi dulu.** Nota tulisan tangan berikutnya tetap salah jauh. Kali ini perbaikannya dicoba di luar aplikasi sampai jawabannya benar. Uji dengan variasi kecil dari foto yang sama lalu menunjukkan jawaban itu sebagian keberuntungan: hanya benar di 6 dari 12 variasi. Dua aturan yang keliru ditemukan dari situ, dan hasilnya menjadi 12 dari 12.

## Hasil

| | |
| --- | --- |
| Total terbaca benar | 90% (43 dari 48 nota) |
| Tanggal terbaca benar | 91% (31 dari 34 nota) |
| Nama toko terbaca benar | 32 dari 32 nota yang disisihkan, 29 dari 33 nota penyetelan |
| Total salah tanpa tanda | 0 dari 50 nota |
| Dari foto ke form terisi | 1,3–3,5 detik di laptop pengembangan; sampai 4,3 detik untuk nota bertabel tulisan tangan |
| RAM saat diam | 53–118 MB |
| Ukuran pemasang | 95 MB |

Di PC target: [isi]. Waktu mencatat 10 nota dibanding cara manual: [isi]. Komentar pengguna uji: [isi].

## Langkah berikutnya

- Kumpulkan 50 nota asli berlabel, terutama tulisan tangan, lalu perbaiki parser dari kesalahan yang muncul
- Perbaiki pembacaan "banyaknya", yang masih salah tanpa tanda pada 7% barang
- Uji di PC target dan dengan kamera di lengan penyangga

---

Akurasi diukur dengan dataset CORD v2 (NAVER Clova, CC BY 4.0), yang juga menjadi sumber foto nota di gambar. Tanggal dan nama toko diukur dengan 70 foto struk Indonesia dari internet, yang tidak disimpan di proyek.
