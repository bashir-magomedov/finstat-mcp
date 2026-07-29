# Stops local dev dependencies. Docker Desktop itself is left running.
$ErrorActionPreference = 'Stop'

docker compose -f "$PSScriptRoot/docker-compose.yml" down
