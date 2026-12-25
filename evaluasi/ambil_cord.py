"""Mengunduh contoh nota berlabel dari dataset CORD v2 (NAVER Clova, CC BY 4.0) untuk mengukur akurasi.

Pakai:  python evaluasi/ambil_cord.py <folder> [--bagian test] [--mulai 50] [--banyak 50]

Hanya untuk pengembangan. Aplikasinya sendiri tidak pernah memakai internet.
"""
import argparse
import json
import pathlib
import urllib.request
from concurrent.futures import ThreadPoolExecutor

p = argparse.ArgumentParser()
p.add_argument("folder", type=pathlib.Path)
p.add_argument("--bagian", default="test", choices=["train", "validation", "test"])
p.add_argument("--mulai", type=int, default=50)
p.add_argument("--banyak", type=int, default=50, help="paling banyak 100")
a = p.parse_args()


def ambil(url):
    permintaan = urllib.request.Request(url, headers={"User-Agent": "curl/8"})
    return urllib.request.urlopen(permintaan, timeout=60).read()


def baris():
    galat = None
    for config in ("naver-clova-ix--cord-v2", "default"):  # namanya berbeda antar versi server
        try:
            return json.loads(ambil(
                "https://datasets-server.huggingface.co/rows?dataset=naver-clova-ix%2Fcord-v2"
                f"&config={config}&split={a.bagian}&offset={a.mulai}&length={a.banyak}"))["rows"]
        except OSError as e:
            galat = e
    raise SystemExit(f"Dataset tidak bisa diunduh: {galat}")


def simpan(r):
    nama = a.folder / f"{r['row_idx']:03d}"
    nama.with_suffix(".jpg").write_bytes(ambil(r["row"]["image"]["src"]))
    label = json.loads(r["row"]["ground_truth"])["gt_parse"]
    nama.with_suffix(".json").write_text(json.dumps(label, ensure_ascii=False, indent=1), encoding="utf-8")


a.folder.mkdir(parents=True, exist_ok=True)
with ThreadPoolExecutor(8) as ex:
    print(len(list(ex.map(simpan, baris()))), "nota disimpan di", a.folder)
