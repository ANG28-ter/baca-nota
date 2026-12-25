# Mengukur akurasi

Alat ini menjalankan pembaca nota yang sama dengan aplikasinya pada satu folder foto berlabel, lalu menghitung akurasi per field, waktu, dan RAM.

## 1. Siapkan foto dan label

Taruh foto dan label dengan nama yang sama di satu folder, misalnya `evaluasi/data/`. Folder itu sudah masuk `.gitignore` karena nota asli berisi data pribadi.

```
evaluasi/data/pasar-01.jpg
evaluasi/data/pasar-01.json
```

Isi label:

```json
{
  "tanggal": "2026-12-20",
  "toko": "Toko Sembako Jaya",
  "total": 113000,
  "item": [
    { "nama": "Beras 5 kg", "jumlah": 1, "subtotal": 74000 },
    { "nama": "Minyak goreng 1 L", "jumlah": 2, "subtotal": 39000 }
  ]
}
```

Field yang tidak ada di nota boleh dihilangkan, dan tidak ikut dihitung. Kumpulkan 50 nota yang mewakili keadaan sebenarnya: struk termal, nota pasar, nota kusut, dan nota tulisan tangan.

## 2. Jalankan

```powershell
dotnet run --project src/BacaNota.Evaluasi -c Release -- evaluasi/data
```

| Opsi | Gunanya |
| --- | --- |
| `--rinci` | Menampilkan nota yang salah baca beserta labelnya |
| `--teks` | Bersama `--rinci`, menampilkan teks mentah hasil OCR |
| `--thread 1` | Meniru PC yang intinya sedikit |
| `--lewati N --ambil N` | Hanya sebagian foto |

Ringkasannya tampil di layar, dan hasil per foto ditulis ke `hasil-evaluasi.csv` di folder yang sama.

## Cara membaca hasil

- **Total salah tanpa tanda** adalah angka terpenting: totalnya salah, tetapi pengguna tidak diminta memeriksa.
- **Item ditemukan** berarti subtotalnya sama persis dan namanya paling sedikit 60% mirip.
- **Nama toko benar** berarti paling sedikit 80% mirip.
- Jangan menyetel parser memakai kumpulan nota yang dipakai untuk melaporkan hasil akhir. Sisihkan sebagian nota yang tidak pernah dilihat selama penyetelan.

## Data contoh dari CORD

Sebelum nota sendiri terkumpul, pakai CORD v2, yaitu foto struk restoran Indonesia berlabel (NAVER Clova, CC BY 4.0). Nama toko dan tanggal di dataset ini disamarkan, jadi kedua field itu tidak bisa diukur dengannya.

```powershell
python evaluasi/ambil_cord.py evaluasi/data/cord --bagian test --mulai 50 --banyak 50
```
