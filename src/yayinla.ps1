# Yeni surum yayinlar. Once Pencere.cs icindeki AssemblyVersion'i yukselt ve commit'le.
# Kullanim: .\src\yayinla.ps1 "Bu surumde ne degisti"
param([Parameter(Mandatory)][string]$Not)
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot\.."
if (git status --porcelain) { throw 'Commit edilmemis degisiklik var.' }
$v = [regex]::Match((Get-Content src\Pencere.cs -Raw), 'AssemblyVersion\("(\d+\.\d+\.\d+)\.0"\)').Groups[1].Value
powershell -NoProfile -ExecutionPolicy Bypass -File src\derle.ps1
if ($LASTEXITCODE) { throw 'Derlenemedi.' }
Compress-Archive -Force SWAT4-Online.exe, READ-ME.txt, OKU-BENI.txt, LICENSE SWAT4-Online.zip
git push
if ($LASTEXITCODE) { throw 'Push olmadi.' }
$n = New-TemporaryFile; [IO.File]::WriteAllText($n, $Not)
gh release create "v$v" SWAT4-Online.zip SWAT4-Online.exe --target (git rev-parse HEAD) --title "SWAT 4 Online $v" --notes-file $n
