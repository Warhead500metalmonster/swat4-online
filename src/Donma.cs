// Oyun yarim dakika hic cevap vermezse ne yaptigini kucuk bir dokume yazar.
// Oyunun kendi logu donmada yarim kaliyor; sebep ancak buradan gorulur. Dosya bu bilgisayarda kalir.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

static class Donma
{
    [DllImport("dbghelp.dll", SetLastError = true)]
    static extern bool MiniDumpWriteDump(IntPtr surec, int no, IntPtr dosya, int tur, IntPtr a, IntPtr b, IntPtr c);

    public static string Dosya { get { return Path.Combine(Yama.Veri, "donma.dmp"); } }

    public static void Izle(int no)
    {
        new Thread(() =>
        {
            try
            {
                using (var p = Process.GetProcessById(no))
                    for (int ust = 0; !p.WaitForExit(3000); )
                    {
                        p.Refresh();
                        ust = p.Responding ? 0 : ust + 1;
                        if (ust == 10) Yaz(p);      // en az 30 sn: harita yuklemesi de 15-20 sn cevapsiz kalabiliyor
                    }
            }
            catch (Exception) { }     // oyun kapandi ya da dokum alinamadi: oyunu etkilemesin
        }) { IsBackground = true }.Start();
    }

    static void Yaz(Process p)
    {
        using (var f = File.Create(Dosya))      // is parcaciklari, bosaltilmis moduller, yigindan gosterilen bellek
            MiniDumpWriteDump(p.Handle, p.Id, f.SafeFileHandle.DangerousGetHandle(), 0x1000 | 0x20 | 0x40, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
    }
}
