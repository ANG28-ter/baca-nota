using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace BacaNota.App;

/// <summary>
/// Nama kamera lewat DirectShow. OpenCV hanya mengenal nomor urut, dan urutannya sama dengan enumerasi di sini
/// (kategori VideoInputDevice), jadi indeks daftar ini bisa langsung dipakai untuk VideoCapture DSHOW.
/// </summary>
public static class DaftarKamera
{
    [ComImport, Guid("29840822-5B84-11D0-BD3B-00A0C911CE86"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICreateDevEnum
    {
        [PreserveSig] int CreateClassEnumerator(in Guid kategori, out IEnumMoniker? hasil, int flag);
    }

    [ComImport, Guid("55272A00-42CB-11CE-8135-00AA004BB851"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyBag
    {
        [PreserveSig] int Read([MarshalAs(UnmanagedType.LPWStr)] string nama, [MarshalAs(UnmanagedType.Struct)] ref object? nilai, IntPtr log);
        [PreserveSig] int Write([MarshalAs(UnmanagedType.LPWStr)] string nama, [MarshalAs(UnmanagedType.Struct)] ref object nilai);
    }

    static readonly Guid SystemDeviceEnum = new("62BE5D10-60EB-11d0-BD3B-00A0C911CE86");
    static readonly Guid VideoInputDevice = new("860BB310-5D01-11d0-BD3B-00A0C911CE86");

    public static List<string> Ambil()
    {
        var nama = new List<string>();
        var pembuat = (ICreateDevEnum)Activator.CreateInstance(Type.GetTypeFromCLSID(SystemDeviceEnum, true)!)!;
        try
        {
            if (pembuat.CreateClassEnumerator(VideoInputDevice, out var daftar, 0) != 0 || daftar is null) return nama; // S_FALSE: tidak ada kamera
            var satu = new IMoniker[1];
            while (daftar.Next(1, satu, IntPtr.Zero) == 0)
            {
                nama.Add(BacaNama(satu[0]) ?? $"Kamera {nama.Count + 1}");
                Marshal.ReleaseComObject(satu[0]);
            }
            Marshal.ReleaseComObject(daftar);
        }
        finally { Marshal.ReleaseComObject(pembuat); }
        return nama;
    }

    static string? BacaNama(IMoniker m)
    {
        try
        {
            var iid = typeof(IPropertyBag).GUID;
            m.BindToStorage(null!, null, ref iid, out var o);
            object? nilai = null;
            int hr = ((IPropertyBag)o).Read("FriendlyName", ref nilai, IntPtr.Zero);
            Marshal.ReleaseComObject(o);
            return hr == 0 ? nilai as string : null;
        }
        catch (COMException) { return null; } // satu perangkat bermasalah tidak boleh menyembunyikan yang lain
    }
}
