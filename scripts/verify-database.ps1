param(
    [string]$Server = "(localdb)\MSSQLLocalDB",
    [string]$SqlCmdPath = "c:\Program Files\Microsoft SQL Server\110\Tools\Binn\SQLCMD.EXE"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$dbDir = Join-Path $repoRoot "database"

foreach ($run in 1..2) {
    Write-Host "=== Idempotency Run $run on $Server ==="
    foreach ($script in @("01_schema_finops.sql", "02_views_and_procs.sql", "03_seed_data.sql")) {
        $path = Join-Path $dbDir $script
        & $SqlCmdPath -S $Server -I -b -i $path
        if ($LASTEXITCODE -ne 0) {
            throw "SQLCMD failed on $script (run $run) with exit code $LASTEXITCODE."
        }
    }
}

Write-Host "All SQL scripts verified 2x consecutively with 0 errors."
