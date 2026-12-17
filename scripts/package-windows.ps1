param(
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Set-Location $projectRoot

if (-not $OutputPath) {
    $OutputPath = Join-Path $projectRoot ("release\BarberOS-windows-" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
$OutputPath = [System.IO.Path]::GetFullPath($OutputPath)

if (Test-Path -LiteralPath $OutputPath) {
    throw "Dosja e paketimit ekziston tashmë; zgjidhni një destinacion të ri: $OutputPath"
}
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker Desktop kërkohet për të ndërtuar paketën Windows.'
}

& docker info *> $null
if ($LASTEXITCODE -ne 0) {
    throw 'Niseni Docker Desktop përpara se të krijoni paketën.'
}

& docker compose build app
if ($LASTEXITCODE -ne 0) {
    throw 'Ndërtimi i aplikacionit dështoi; paketa nuk u krijua.'
}
& docker pull postgres:17-alpine
if ($LASTEXITCODE -ne 0) {
    throw 'Imazhi i PostgreSQL nuk mund të shkarkohej; paketa nuk u krijua.'
}

New-Item -ItemType Directory -Path (Split-Path -Parent $OutputPath) -Force | Out-Null
New-Item -ItemType Directory -Path $OutputPath | Out-Null
Copy-Item -LiteralPath (Join-Path $projectRoot 'docker-compose.distribution.yml') -Destination (Join-Path $OutputPath 'docker-compose.yml')
New-Item -ItemType Directory -Path (Join-Path $OutputPath 'scripts') | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'start-windows.ps1') -Destination (Join-Path $OutputPath 'scripts')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'stop-windows.ps1') -Destination (Join-Path $OutputPath 'scripts')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'backup-postgres.ps1') -Destination (Join-Path $OutputPath 'scripts')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'restore-postgres.ps1') -Destination (Join-Path $OutputPath 'scripts')

$startShortcut = "@echo off`r`npowershell.exe -NoProfile -ExecutionPolicy Bypass -File `"%~dp0scripts\start-windows.ps1`"`r`nif errorlevel 1 pause`r`n"
$stopShortcut = "@echo off`r`npowershell.exe -NoProfile -ExecutionPolicy Bypass -File `"%~dp0scripts\stop-windows.ps1`"`r`nif errorlevel 1 pause`r`n"
Set-Content -LiteralPath (Join-Path $OutputPath 'Hap-BarberOS.cmd') -Value $startShortcut -Encoding Ascii
Set-Content -LiteralPath (Join-Path $OutputPath 'Ndalo-BarberOS.cmd') -Value $stopShortcut -Encoding Ascii
Set-Content -LiteralPath (Join-Path $OutputPath 'LEXO-PARA.txt') -Value @'
BarberOS për Windows

1. Instaloni dhe nisni Docker Desktop (kërkohet Windows me WSL 2).
2. Kopjoni këtë dosje në kompjuterin ku do të përdoret aplikacioni.
3. Klikoni dy herë Hap-BarberOS.cmd; hera e parë mund të zgjasë disa minuta.
4. Hapni faqen lokale në Microsoft Edge dhe përdorni menynë Apps > Install this site as an app, nëse dëshironi dritare të veçantë.
5. Klikoni Ndalo-BarberOS.cmd për ta ndalur; të dhënat mbeten në Docker në këtë kompjuter.

Kopjet rezervë PostgreSQL krijohen automatikisht në dosjen backups (UTC, një herë në ditë) dhe kopjet më të vjetra se 14 ditë pastrohen automatikisht. Mund të nisni edhe një kopje manuale me scripts\backup-postgres.ps1. Kopjet nuk janë të enkriptuara: mbrojeni dosjen backups dhe kopjojeni veçmas në një vend të sigurt.

Për provë rikthimi, niseni BarberOS dhe hapni PowerShell në këtë dosje. Zëvendësoni emrin e kopjes dhe caktoni një emër të ri databaze:
  .\scripts\restore-postgres.ps1 -BackupPath .\backups\barberos-YYYYMMDDTHHMMSSZ.dump -TargetDatabase barberos_restore_prove1
Skripti nuk e fshin apo mbishkruan asnjë databazë; ai krijon vetëm një databazë të re barberos_restore_*. Inspektoni/testoni atë veçmas. Pas provës, fshirja e databazës së përkohshme duhet bërë me vetëdije nga administratori.
BarberOS nuk lëshon fatura fiskale. Kjo paketë lokale përdor PostgreSQL dhe kredenciale vetëm për instalim personal/demo; nuk është konfigurim për prodhim ose shumë klientë.
'@ -Encoding UTF8

& docker save --output (Join-Path $OutputPath 'BarberOS-windows-images.tar') barberos-app:local postgres:17-alpine
if ($LASTEXITCODE -ne 0) {
    throw "Imazhet nuk u ruajtën. Skedarët e paketës mbetën te $OutputPath"
}

Write-Host "Pakoja Windows u krijua te: $OutputPath"
Write-Host 'Kopjojeni të gjithë dosjen në USB. Kërkohet Docker Desktop edhe në kompjuterin ku instalohet.'
