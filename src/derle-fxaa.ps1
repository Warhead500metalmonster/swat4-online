# fxaa.hlsl -> fxaa.h (Windows'un kendi golgelendirici derleyicisiyle). Yalnizca .hlsl degisince gerekir.
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class Hlsl {
  [DllImport("d3dcompiler_47.dll")] static extern int D3DCompile(byte[] k, IntPtr n, string ad, IntPtr m, IntPtr i, string giris, string hedef, uint f1, uint f2, out IntPtr cikti, out IntPtr hata);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate IntPtr F(IntPtr t);
  static byte[] Al(IntPtr b) { IntPtr v = Marshal.ReadIntPtr(b); var p = (F)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(v, 3 * IntPtr.Size), typeof(F)); var n = (F)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(v, 4 * IntPtr.Size), typeof(F)); var r = new byte[(int)n(b)]; Marshal.Copy(p(b), r, 0, r.Length); return r; }
  public static byte[] Derle(byte[] k, string hedef) { IntPtr c, h; int s = D3DCompile(k, (IntPtr)k.Length, "fxaa", IntPtr.Zero, IntPtr.Zero, "main", hedef, 1 << 15, 0, out c, out h); if (s < 0) throw new Exception(System.Text.Encoding.ASCII.GetString(Al(h))); return Al(c); }
}
"@
$b = [Hlsl]::Derle([IO.File]::ReadAllBytes("$PSScriptRoot\fxaa.hlsl"), 'ps_2_b')
$s = for ($i = 0; $i -lt $b.Length; $i += 4) { '0x{0:X8}' -f [BitConverter]::ToUInt32($b, $i) }
$satir = for ($i = 0; $i -lt $s.Count; $i += 10) { '    ' + (($s[$i..([Math]::Min($i + 9, $s.Count - 1))]) -join ', ') }
[IO.File]::WriteAllText("$PSScriptRoot\fxaa.h", "// fxaa.hlsl'den uretildi (derle-fxaa.ps1)`nstatic const U fxaa[] = {`n" + ($satir -join ",`n") + "`n};`n")
"$($b.Length) bayt"
