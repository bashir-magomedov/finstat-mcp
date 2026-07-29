# ADR-0006: One Docker artifact; compose carries dependencies only

## Status

Accepted (2026-07-29)

## Context

Local development needs a fast inner loop; Azure needs a container image; the two must
not drift apart.

## Decision

- `docker-compose.yml` contains **dependencies only** (Postgres 17). The server is
  never a compose service.
- Postgres data is bind-mounted to `c:\docker-storage\finstat-mcp-postgres`, following
  the machine-wide convention that all repos keep their dev mounts under
  `c:\docker-storage`.
- `startdev.ps1` starts Docker Desktop if needed and brings compose up (with health
  wait); `stopdev.ps1` takes compose down and leaves Docker Desktop running.
- One multi-stage `Dockerfile` produces **the** deployment artifact. The same file is
  built by local `docker build` (to simulate the Azure run) and by the pipeline (for
  real deployment). No pipeline-only build magic.
- Two local run modes: `dotnet run` against composed Postgres (daily dev, debugger),
  or `docker run` of the built image against the same Postgres (Azure simulation).

## Consequences

- The image that passed local smoke testing is byte-for-byte the recipe the pipeline
  ships.
- Seed data being replayable makes the bind mount a convenience, not a treasure:
  wiping it costs one `startdev.ps1` + server start.
