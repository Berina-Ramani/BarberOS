param(
    [Parameter(Mandatory = $true)]
    [string]$BackupPath,

    [Parameter(Mandatory = $true)]
    [ValidatePattern('^barberos_restore_[a-z0-9_]+$')]
    [string]$TargetDatabase
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$backupDirectory = [System.IO.Path]::GetFullPath((Join-Path $projectRoot 'backups'))
$resolvedBackupPath = (Resolve-Path -LiteralPath $BackupPath).Path

if (-not $resolvedBackupPath.StartsWith($backupDirectory + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Kopja duhet të jetë brenda dosjes backups: $backupDirectory"
}
if ([System.IO.Path]::GetExtension($resolvedBackupPath) -ne '.dump') {
    throw 'Përdorni një kopje PostgreSQL në formatin .dump.'
}

$backupFile = [System.IO.Path]::GetFileName($resolvedBackupPath)
& docker compose exec -T db pg_restore --list "/backups/$backupFile" *> $null
if ($LASTEXITCODE -ne 0) {
    throw 'Kopja rezervë nuk është arkiv PostgreSQL i lexueshëm.'
}

& docker compose exec -T db createdb -U barberos $TargetDatabase
if ($LASTEXITCODE -ne 0) {
    throw "Databaza e re nuk mund të krijohej. Ajo mund të ekzistojë tashmë: $TargetDatabase"
}

& docker compose exec -T db pg_restore --no-owner --no-privileges -U barberos -d $TargetDatabase "/backups/$backupFile"
if ($LASTEXITCODE -ne 0) {
    throw "Rikthimi dështoi. Databaza e synuar u ruajt për inspektim: $TargetDatabase"
}

$tableCount = & docker compose exec -T db psql -U barberos -d $TargetDatabase -tAc "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE';"
$tableCountValue = 0
if ($LASTEXITCODE -ne 0 -or -not [int]::TryParse(($tableCount | Out-String).Trim(), [ref]$tableCountValue)) {
    throw "Databaza u rikthye, por verifikimi i tabelave dështoi. Kontrolloni: $TargetDatabase"
}
if ($tableCountValue -lt 1) {
    throw "Rikthimi nuk krijoi tabela. Kontrolloni kopjen dhe databazën: $TargetDatabase"
}

Write-Output "Kopja u rikthye në databazën e veçantë '$TargetDatabase' me $tableCountValue tabela."
Write-Output 'Databaza barberos origjinale nuk u ndryshua. Verifikoni aplikacionin me databazën e re përpara çdo kalimi.'
