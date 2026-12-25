# Menguji, menerbitkan, dan membungkus Baca Nota menjadi satu berkas pemasang di folder dist.
#   .\build.ps1             tes + terbit + pemasang
#   .\build.ps1 -TanpaTes   lewati tes
param([switch]$TanpaTes)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

# .NET SDK 10: dari PATH, atau dari pemasangan per pengguna
$dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
if (-not $dotnet -or -not (& $dotnet --list-sdks | Select-String '^10\.')) { $dotnet = "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe" }
if (-not (Test-Path $dotnet)) { throw '.NET SDK 10 tidak ditemukan. Unduh dari https://dotnet.microsoft.com/download' }
$env:DOTNET_ROOT = Split-Path $dotnet
function Invoke-Langkah([string]$Nama, [scriptblock]$Isi) {
    Write-Host "== $Nama"
    & $Isi
    if ($LASTEXITCODE -ne 0) { throw "$Nama gagal (kode $LASTEXITCODE)" }
}

$versi = ([xml](Get-Content Directory.Build.props)).SelectSingleNode('//Version').InnerText
$app = Join-Path $PSScriptRoot 'dist\app'

if (-not $TanpaTes) { Invoke-Langkah 'Tes' { & $dotnet test --project tests\BacaNota.Tests } }

if (Test-Path $app) { Remove-Item $app -Recurse -Force }
Invoke-Langkah 'Terbitkan' {
    & $dotnet publish src\BacaNota.App -c Release -r win-x64 --self-contained -p:PublishReadyToRun=true -p:DebugType=none -o $app -v quiet
}

# ONNX Runtime butuh runtime Visual C++ yang belum tentu ada di PC pengguna. Versi di bawah 14.40 bisa membuatnya crash.
foreach ($dll in 'msvcp140.dll', 'msvcp140_1.dll', 'vcruntime140.dll', 'vcruntime140_1.dll') {
    $asal = "$env:WINDIR\System32\$dll"
    if (-not (Test-Path $asal) -or [version](Get-Item $asal).VersionInfo.FileVersion -lt [version]'14.40') {
        throw "$dll versi 14.40 ke atas tidak ada. Pasang Visual C++ Redistributable x64 terbaru di PC ini dulu."
    }
    Copy-Item $asal $app
}

Invoke-Langkah 'Siapkan Inno Setup' { & $dotnet restore pemasang\alat.csproj -v quiet }
$paket = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { "$env:USERPROFILE\.nuget\packages" }
Invoke-Langkah 'Buat pemasang' { & "$paket\tools.innosetup\7.1.1\tools\ISCC.exe" /Qp "/DVersi=$versi" "/DSumber=$app" pemasang\BacaNota.iss }

$hasil = Get-Item "dist\BacaNota-$versi-pasang.exe"
$mb = [math]::Round($hasil.Length / 1MB, 1)
Write-Host "== Selesai: $($hasil.FullName) ($mb MB)"
if ($mb -ge 150) { throw 'Pemasang melewati batas 150 MB dari PRD.' }
