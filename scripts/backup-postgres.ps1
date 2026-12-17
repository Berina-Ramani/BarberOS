$ErrorActionPreference = 'Stop'
$backupDirectory = Join-Path (Split-Path -Parent $PSScriptRoot) 'backups'
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$backupPath = Join-Path $backupDirectory "barberos-$timestamp.dump"

New-Item -ItemType Directory -Path $backupDirectory -Force | Out-Null
& $env:ComSpec /c "docker compose exec -T db pg_dump -U barberos -d barberos --no-owner --no-privileges --format=custom > `"$backupPath`""

if ($LASTEXITCODE -ne 0) {
    Remove-Item -LiteralPath $backupPath -ErrorAction SilentlyContinue
    throw 'PostgreSQL backup failed.'
}

Write-Output "Backup written to $backupPath"
