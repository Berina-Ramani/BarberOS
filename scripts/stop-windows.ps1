$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Set-Location $projectRoot

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker Desktop nuk u gjet.'
}

& docker compose stop
if ($LASTEXITCODE -ne 0) {
    throw 'Shërbimet BarberOS nuk mund të ndaleshin.'
}

Write-Host 'BarberOS u ndal. Databaza lokale u ruajt.'
