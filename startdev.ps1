# Brings up local dev dependencies: starts Docker Desktop if needed, then docker compose.
$ErrorActionPreference = 'Stop'

docker ps *> $null
if ($LASTEXITCODE -ne 0) {
    Write-Host 'Docker engine is not running — starting Docker Desktop...'
    Start-Process 'C:\Program Files\Docker\Docker\Docker Desktop.exe'
    $deadline = (Get-Date).AddMinutes(3)
    while ($true) {
        Start-Sleep -Seconds 3
        docker ps *> $null
        if ($LASTEXITCODE -eq 0) { break }
        if ((Get-Date) -gt $deadline) { throw 'Docker engine did not become ready within 3 minutes.' }
    }
    Write-Host 'Docker engine is up.'
}

docker compose -f "$PSScriptRoot/docker-compose.yml" up -d --wait
if ($LASTEXITCODE -ne 0) { throw 'docker compose up failed.' }

Write-Host 'Dependencies are up. Postgres: localhost:5432, database finstat (finstat/finstat).'
Write-Host 'Run the server with: dotnet run --project src/FinStat.Mcp'
