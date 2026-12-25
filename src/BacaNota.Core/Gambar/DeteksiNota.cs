using OpenCvSharp;

namespace BacaNota.Core;

/// <summary>
/// Mencari empat sudut kertas nota dan meluruskan perspektifnya. Potongan yang salah jauh lebih merugikan
/// daripada tidak memotong, jadi sudut hanya dikembalikan jika keempat sisinya terbukti batas kertas.
/// </summary>
public static class DeteksiNota
{
    const int SisiAnalisis = 640;
    static readonly double[] PengaliAmbang = [0.75, 0.88, 1, 1.1, 1.2];

    /// <returns>Sudut kiri atas, kanan atas, kanan bawah, kiri bawah; atau null jika kertas tidak ditemukan.</returns>
    public static Point2f[]? Cari(Mat foto)
    {
        double skala = Math.Min(1, (double)SisiAnalisis / Math.Max(foto.Width, foto.Height));
        using var kecil = new Mat();
        Cv2.Resize(foto, kecil, new Size(), skala, skala, InterpolationFlags.Area);
        Cv2.GaussianBlur(kecil, kecil, new Size(5, 5), 0);
        int lebar = kecil.Width, tinggi = kecil.Height;

        using var abu = new Mat();
        Cv2.CvtColor(kecil, abu, ColorConversionCodes.BGR2GRAY);
        var (netral, seimbang) = Keputihan(kecil);
        using var _1 = netral; using var _2 = seimbang;
        using var inti = Cv2.GetStructuringElement(MorphShapes.Ellipse, new Size(13, 13));

        Point2f[]? terbaik = null;
        double skorTerbaik = 0;
        foreach (var peta in new[] { netral, seimbang, abu })
        {
            peta.GetArray(out byte[] piksel);
            using var biner = new Mat();
            double otsu = Cv2.Threshold(peta, biner, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);
            foreach (var pengali in PengaliAmbang)
            {
                Cv2.Threshold(peta, biner, Math.Min(250, otsu * pengali), 255, ThresholdTypes.Binary);
                Cv2.MorphologyEx(biner, biner, MorphTypes.Close, inti); // menutup huruf di dalam kertas
                Cv2.MorphologyEx(biner, biner, MorphTypes.Open, inti);  // memutus sambungan ke benda lain
                Cv2.FindContours(biner, out Point[][] kontur, out _, RetrievalModes.External, ContourApproximationModes.ApproxNone);
                foreach (var k in kontur)
                    if (SegiEmpat(k, lebar * (double)tinggi) is { } s)
                    {
                        double skor = s.Skor * BuktiSisi(piksel, s.Sudut, lebar, tinggi);
                        if (skor > skorTerbaik) (terbaik, skorTerbaik) = (s.Sudut, skor);
                    }
            }
        }
        return terbaik is null ? null : Lebarkan(terbaik, 1.01f).Select(p => new Point2f((float)(p.X / skala), (float)(p.Y / skala))).ToArray();
    }

    /// <summary>
    /// Kertas terang dan netral; kayu dan kulit tangan berwarna. Keputihan = terang dikurangi kepekatan warna.
    /// Dibuat dua peta: terhadap putih netral, dan terhadap warna bagian paling terang (untuk lampu kekuningan).
    /// </summary>
    static (Mat Netral, Mat Seimbang) Keputihan(Mat bgr)
    {
        using var lab = new Mat();
        Cv2.CvtColor(bgr, lab, ColorConversionCodes.BGR2Lab);
        var saluran = Cv2.Split(lab);
        using var terang = saluran[0]; using var a = saluran[1]; using var b = saluran[2];
        using var palingTerang = new Mat();
        double ambang = Cv2.Threshold(terang, palingTerang, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);
        Cv2.Threshold(terang, palingTerang, Math.Min(250, ambang * 1.2), 255, ThresholdTypes.Binary);
        bool ada = Cv2.CountNonZero(palingTerang) > 0;
        double a0 = ada ? Cv2.Mean(a, palingTerang).Val0 : 128, b0 = ada ? Cv2.Mean(b, palingTerang).Val0 : 128;
        return (Peta(128, 128), Peta(Math.Clamp(a0, 120, 136), Math.Clamp(b0, 116, 140)));

        Mat Peta(double pusatA, double pusatB)
        {
            using var da = new Mat(); using var db = new Mat(); using var warna = new Mat();
            Cv2.Absdiff(a, new Scalar(pusatA), da);
            Cv2.Absdiff(b, new Scalar(pusatB), db);
            Cv2.AddWeighted(da, 3, db, 3, 0, warna);
            var hasil = new Mat();
            Cv2.Subtract(terang, warna, hasil);
            return hasil;
        }
    }

    /// <summary>Menyederhanakan kontur menjadi segi empat, atau null jika bentuknya bukan selembar kertas.</summary>
    static (Point2f[] Sudut, double Skor)? SegiEmpat(Point[] kontur, double luasFoto)
    {
        double luas = Cv2.ContourArea(kontur);
        if (luas < luasFoto * 0.06 || luas > luasFoto * 0.97) return null;
        var cangkang = Cv2.ConvexHull(kontur);
        double padat = luas / Cv2.ContourArea(cangkang);
        if (padat < 0.9) return null; // berlekuk: kertas menyatu dengan benda lain

        double keliling = Cv2.ArcLength(cangkang, true);
        Point2f[]? sudut = null;
        for (double e = 0.015; e <= 0.08 && sudut is null; e += 0.01)
        {
            var segi = Cv2.ApproxPolyDP(cangkang, keliling * e, true);
            if (segi.Length == 4) sudut = segi.Select(p => new Point2f(p.X, p.Y)).ToArray();
            else if (segi.Length < 4) break;
        }
        sudut ??= Cv2.MinAreaRect(cangkang).Points();
        sudut = Urutkan(sudut);
        if (!SudutWajar(sudut)) return null;

        // Tumpang tindih: kertas harus mengisi segi empat, dan segi empat tidak boleh keluar jauh dari kertas.
        double isi = luas / Cv2.ContourArea(sudut);
        double cocok = Math.Min(isi, 1 / isi);
        return cocok < 0.9 ? null : (sudut, Math.Sqrt(luas / luasFoto) * cocok * padat);
    }

    static bool SudutWajar(Point2f[] s)
    {
        for (int i = 0; i < 4; i++)
        {
            Point2f p = s[i], a = s[(i + 3) % 4], b = s[(i + 1) % 4];
            double x1 = a.X - p.X, y1 = a.Y - p.Y, x2 = b.X - p.X, y2 = b.Y - p.Y;
            double cos = (x1 * x2 + y1 * y2) / (Math.Sqrt(x1 * x1 + y1 * y1) * Math.Sqrt(x2 * x2 + y2 * y2) + 1e-6);
            if (Math.Abs(cos) > 0.42) return false; // sudut di luar kira-kira 65 sampai 115 derajat
        }
        return true;
    }

    /// <summary>
    /// Memeriksa beda terang antara bagian dalam dan luar di sepanjang tiap sisi. Mengembalikan 0 jika ada sisi
    /// yang tidak terbukti; sisi yang menempel tepi foto dianggap setengah terbukti (nota terpotong).
    /// </summary>
    static double BuktiSisi(byte[] piksel, Point2f[] s, int lebar, int tinggi)
    {
        var cx = s.Average(p => p.X); var cy = s.Average(p => p.Y);
        double jumlah = 0;
        int diTepi = 0;
        for (int i = 0; i < 4; i++)
        {
            Point2f a = s[i], b = s[(i + 1) % 4];
            double px = b.X - a.X, py = b.Y - a.Y, panjang = Math.Sqrt(px * px + py * py) + 1e-6;
            double nx = -py / panjang, ny = px / panjang;
            if ((cx - a.X) * nx + (cy - a.Y) * ny < 0) (nx, ny) = (-nx, -ny); // normal mengarah ke dalam
            int terbukti = 0, dicek = 0;
            const int titik = 40;
            for (int t = 1; t < titik; t++)
            {
                double x = a.X + px * t / titik, y = a.Y + py * t / titik;
                int xl = (int)(x - nx * 9), yl = (int)(y - ny * 9), xd = (int)(x + nx * 9), yd = (int)(y + ny * 9);
                if (xl < 0 || yl < 0 || xl >= lebar || yl >= tinggi || xd < 0 || yd < 0 || xd >= lebar || yd >= tinggi) continue;
                dicek++;
                if (piksel[yd * lebar + xd] - piksel[yl * lebar + xl] >= 14) terbukti++;
            }
            if (dicek < titik / 3) { diTepi++; jumlah += 0.5; continue; }
            double bukti = (double)terbukti / dicek;
            if (bukti < 0.55) return 0;
            jumlah += bukti;
        }
        return diTepi > 2 ? 0 : jumlah / 4;
    }

    public static Mat Luruskan(Mat foto, Point2f[] s)
    {
        int lebar = (int)Math.Round(Math.Max(s[0].DistanceTo(s[1]), s[3].DistanceTo(s[2])));
        int tinggi = (int)Math.Round(Math.Max(s[0].DistanceTo(s[3]), s[1].DistanceTo(s[2])));
        using var m = Cv2.GetPerspectiveTransform(s, [new(0, 0), new(lebar - 1, 0), new(lebar - 1, tinggi - 1), new(0, tinggi - 1)]);
        var hasil = new Mat();
        Cv2.WarpPerspective(foto, hasil, m, new Size(lebar, tinggi), InterpolationFlags.Linear, BorderTypes.Replicate);
        return hasil;
    }

    /// <summary>Sedikit melebihi tepi kertas, supaya huruf di pinggir tidak terpotong.</summary>
    static Point2f[] Lebarkan(Point2f[] s, float faktor)
    {
        float cx = s.Average(p => p.X), cy = s.Average(p => p.Y);
        return s.Select(p => new Point2f(cx + (p.X - cx) * faktor, cy + (p.Y - cy) * faktor)).ToArray();
    }

    static Point2f[] Urutkan(Point2f[] p)
    {
        // Diurutkan memutar dari sudut yang paling dekat ke kiri atas, supaya nota miring tidak tertukar.
        float cx = p.Average(a => a.X), cy = p.Average(a => a.Y);
        var putar = p.OrderBy(a => Math.Atan2(a.Y - cy, a.X - cx)).ToArray();
        int awal = Array.IndexOf(putar, putar.MinBy(a => a.X + a.Y));
        return Enumerable.Range(0, 4).Select(i => putar[(awal + i) % 4]).ToArray();
    }
}
