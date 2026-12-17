$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$imageArchive = Join-Path $projectRoot 'BarberOS-windows-images.tar'
Set-Location $projectRoot

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker Desktop nuk u gjet. Instalojeni dhe niseni përpara se të hapni BarberOS.'
}

& docker info *> $null
if ($LASTEXITCODE -ne 0) {
    throw 'Docker Desktop nuk është aktiv. Hapeni Docker Desktop dhe provoni përsëri.'
}

if (Test-Path -LiteralPath $imageArchive) {
    & docker load --input $imageArchive
    if ($LASTEXITCODE -ne 0) {
        throw 'Imazhet e paketës BarberOS nuk mund të ngarkoheshin nga USB-ja.'
    }
}

$composeArgs = @('compose', 'up', '-d')
if (Test-Path -LiteralPath (Join-Path $projectRoot 'Dockerfile')) {
    $composeArgs += '--build'
}
& docker @composeArgs
if ($LASTEXITCODE -ne 0) {
    throw 'BarberOS nuk mund të nisej. Kontrolloni Docker Desktop dhe hapësirën e lirë në disk.'
}

$ready = $false
for ($attempt = 0; $attempt -lt 60; $attempt++) {
    try {
        $response = Invoke-WebRequest -Uri 'http://localhost:5173/health' -TimeoutSec 2
        if ($response.StatusCode -eq 200) {
            $ready = $true
            break
        }
    } catch {
        Start-Sleep -Seconds 2
    }
}

if (-not $ready) {
    & docker compose logs --tail=60 app db
    throw 'BarberOS nuk u bë gati brenda 2 minutave. Shihni regjistrat e mësipërm.'
}

Start-Process 'http://localhost:5173'
Write-Host 'BarberOS u hap në shfletuesin tuaj. Të dhënat ruhen në Docker në këtë kompjuter.'
