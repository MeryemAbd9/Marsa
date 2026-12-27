# Marsa setup dosyasını üretir: kurulum\cikti\Marsa_Kurulum_<sürüm>.exe
# Çalıştırma (depo klasöründe PowerShell):   powershell -ExecutionPolicy Bypass -File kurulum\yayinla.ps1
#
# Adımlar: 1) testler  2) self-contained x64 yayın (hedefte .NET gerekmez)  3) Inno Setup ile tek .exe
# Veritabanına ve ortam değişkenlerine dokunmaz.
# Gerekenler: Inno Setup 6 kurulu olmalı, kurulum\SqlLocalDB.msi indirilmiş olmalı (README'ye bakın).

$ErrorActionPreference = 'Stop'
$depo     = Split-Path -Parent $PSScriptRoot
$kurulum  = $PSScriptRoot
$yayin    = Join-Path $kurulum 'cikti\yayin'
$proje    = Join-Path $depo 'Marsa.Arayuz\Marsa.Arayuz.csproj'

function Dur([string]$mesaj) { Write-Host $mesaj -ForegroundColor Red; exit 1 }

# --- Ön kontroller ---
$iscc = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { Dur 'Inno Setup 6 bulunamadı. README''deki "Setup dosyası üretme" bölümüne bakın.' }

if (-not (Test-Path (Join-Path $kurulum 'SqlLocalDB.msi'))) {
    Dur 'kurulum\SqlLocalDB.msi bulunamadı. README''deki "Setup dosyası üretme" bölümüne bakın.'
}

# Sürüm: Marsa.Arayuz.csproj içindeki <Version>
$surum = ([xml](Get-Content $proje -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $surum) { Dur 'Marsa.Arayuz.csproj içinde <Version> bulunamadı.' }
Write-Host "Marsa $surum" -ForegroundColor Cyan

# --- 1) Testler ---
Write-Host '1/3 Testler çalışıyor...' -ForegroundColor Cyan
dotnet test (Join-Path $depo 'Marsa.slnx') -c Release
if ($LASTEXITCODE -ne 0) { Dur 'Testler geçmedi; setup üretilmedi.' }

# --- 2) Yayın (self-contained, x64) ---
Write-Host '2/3 Uygulama yayınlanıyor...' -ForegroundColor Cyan
if (Test-Path $yayin) { Remove-Item $yayin -Recurse -Force }
dotnet publish $proje -c Release -r win-x64 --self-contained true -o $yayin
if ($LASTEXITCODE -ne 0) { Dur 'Yayınlama başarısız.' }

# --- 3) Setup ---
Write-Host '3/3 Setup dosyası üretiliyor...' -ForegroundColor Cyan
& $iscc "/DSurum=$surum" "/DYayinKlasoru=$yayin" (Join-Path $kurulum 'Marsa.iss')
if ($LASTEXITCODE -ne 0) { Dur 'Inno Setup derlemesi başarısız.' }

$exe = Join-Path $kurulum "cikti\Marsa_Kurulum_$surum.exe"
$mb  = [math]::Round((Get-Item $exe).Length / 1MB, 1)
Write-Host "Hazır: $exe ($mb MB)" -ForegroundColor Green
