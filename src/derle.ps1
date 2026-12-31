# Windows'un kendi C# derleyicisiyle tek exe uretir; ek kurulum gerekmez.
$k = $PSScriptRoot
if (-not (Test-Path "$k\steam_api64.dll")) { throw "steam_api64.dll eksik: Steamworks SDK 1.62+ icinden src klasorune koy." }
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:"$k\simge.ico" `
  /out:"$k\..\SWAT4-Online.exe" /resource:"$k\steam_api64.dll,steam_api64.dll" /resource:"$k\d3d9.dll,d3d9.dll" /resource:"$k\arka.jpg,arka.jpg" `
  /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll "$k\Yama.cs" "$k\Api.cs" "$k\Steam.cs" "$k\Guncelle.cs" "$k\Donma.cs" "$k\Tasarim.cs" "$k\Dil.cs" "$k\Pencere.cs"
exit $LASTEXITCODE
