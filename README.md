# Baca Nota

Aplikasi Windows untuk mencatat nota belanja usaha kuliner kecil. Foto notanya dengan kamera USB, periksa hasil bacanya, simpan, lalu lihat pengeluaran per kategori setiap minggu. Semuanya berjalan di komputer sendiri, tanpa internet.

![Form periksa nota](docs/gambar/review.png)

![Laporan mingguan](docs/gambar/laporan.png)

## Memasang

Jalankan `dist\BacaNota-0.1.4-pasang.exe` di Windows 10 (1809 ke atas) atau Windows 11 64-bit. Tidak perlu akun administrator dan tidak perlu memasang .NET.

Pemasangnya belum ditandatangani secara digital, jadi Windows bisa menampilkan "Windows protected your PC". Pilih **More info**, lalu **Run anyway**.

## Memakai

1. **Foto nota.** Ratakan nota di alas gelap, dekatkan kamera sampai nota memenuhi bingkai, lalu tekan spasi. Kalau fotonya buram, gelap, atau terpotong, aplikasi menyarankan foto ulang. Tanpa kamera pun bisa, lewat **Pilih file foto**.
2. **Periksa.** Kotak kuning adalah bagian yang diragukan aplikasi, termasuk nama barang yang ejaannya dibetulkan ("HINYAK" menjadi "MINYAK") dan harga tulisan tangan. Semua isian bisa diubah. `Ctrl+S` menyimpan.
3. **Pilih kategori.** Aplikasi mengingat kategori tiap toko untuk nota berikutnya.
4. **Lihat laporan.** Nota yang totalnya belum cocok diberi status *perlu review* dan belum dihitung sampai dibetulkan.
5. **Cadangkan.** Buat cadangan di **Ekspor dan cadangan**, lalu salin ke flashdisk.

### Kalau nota tidak terbaca

- **Periksa kameranya.** Gambar 640 × 480 hanya cukup untuk nota pendek yang hurufnya besar, dan aplikasi menampilkan peringatan merah kalau gambarnya sekecil itu. Satu ponsel atau webcam bisa muncul dengan beberapa nama di daftar, dan ukurannya bisa berbeda. Pilih yang tidak memunculkan peringatan.
- **Ratakan kertasnya** di meja. Nota yang dipegang biasanya melengkung dan kusut.
- **Penuhi bingkai** dengan nota. Makin jauh notanya, makin kecil hurufnya.
- **Beri cahaya dari depan.** Lampu atau jendela di belakang nota membuat tulisannya redup.
- **Nota tulisan tangan** paling baik dibaca kalau memakai nota kontan bertabel (ada kolom "Nama Barang" dan "Jumlah"), tetapi ketelitiannya di bawah struk cetak. Cocokkan setiap angka dengan fotonya, terutama banyaknya nol: hitungan yang cocok pun bisa salah kalau semua angkanya kurang satu digit. Kalau di nota tidak ada total, aplikasi menjumlahkan barangnya dan memberi tahu Anda.

Data ada di `%LOCALAPPDATA%\AplikasiNota`: `database.sqlite`, `foto`, `ekspor`, dan `backup`. Melepas program tidak menghapus folder ini.

## Mengembangkan

Butuh .NET SDK 10. Semua perintah dijalankan dari folder ini.

```powershell
dotnet run --project src/BacaNota.App            # jalankan aplikasi
dotnet test --project tests/BacaNota.Tests       # jalankan tes
.\build.ps1                                      # tes, terbitkan, buat pemasang di dist\
```

Kalau `dotnet` tidak dikenali karena SDK-nya dipasang per pengguna, jalankan ini dulu di terminal yang sama:

```powershell
$env:DOTNET_ROOT = "$env:LOCALAPPDATA\Microsoft\dotnet"; $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
```

Untuk mencoba tanpa menyentuh data asli, isi `$env:BACANOTA_DATA` dengan folder lain sebelum menjalankan aplikasi.

| Folder | Isinya |
| --- | --- |
| `src/BacaNota.Core` | OCR, parser nota, validasi, database, ekspor, cadangan. Tidak bergantung pada tampilan. |
| `src/BacaNota.App` | Aplikasi WPF: kamera dan semua layar |
| `src/BacaNota.Evaluasi` | Alat ukur akurasi dan waktu |
| `tests/BacaNota.Tests` | Tes otomatis untuk Core |
| `pemasang`, `build.ps1` | Pembuatan pemasang |

Kalau ada nama barang atau merek yang sering salah baca, tambahkan katanya ke [kosakata.txt](src/BacaNota.Core/Ekstraksi/kosakata.txt) (nama yang terdiri dari beberapa kata di baris berawalan `+`), lalu terbitkan ulang.

Bacaan lanjutan: [keputusan teknis](docs/keputusan-teknis.md), [hasil pengujian](docs/hasil-pengujian.md), [cara mengukur akurasi](evaluasi/README.md).

Foto nota di gambar contoh berasal dari dataset [CORD v2](https://huggingface.co/datasets/naver-clova-ix/cord-v2) (NAVER Clova, CC BY 4.0). Nama toko dan data lain di gambar adalah rekaan. Sebagian kosakata pembetul ejaan juga diolah dari dataset itu.
