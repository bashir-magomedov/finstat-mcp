# FinStat-MCP

Read-only MCP server ("Financial Statements MCP" — no relation to finstat.sk) exposing
company profiles and unified annual financial statements from PostgreSQL over streamable
HTTP. .NET 10, Dapper + DbUp (SQL-first), pinned `ModelContextProtocol.AspNetCore`.

All architectural decisions are recorded in `docs/adr/` — read them before changing
anything they cover. Highlights that bite:

- **SQL-first**: `src/FinStat.Mcp/Sql/Schema` and `Sql/Seed` (embedded resources,
  journaled separately by DbUp) are the only source of schema truth. No EF, no
  code-first, no schema changes outside numbered scripts. Migrations run at server
  startup behind the `IDatabaseMigrator` seam.
- **Storage shape**: narrow fact table `financial_statement_values` FK'd to the
  `metric_definitions` catalog (33 metrics). Values in USD thousands; `deduction`
  metrics stored positive, `signed` metrics carry natural sign. Never EAV
  (free-text parameter/value), never JSONB.
- **Auth is fail-closed**: `Auth:Mode` must be explicitly `ApiKey` (+ key) or `None`,
  otherwise the app refuses to boot. Don't "helpfully" add a default.
- **Seed data must stay internally consistent**: integration tests assert every
  accounting identity. If you touch seed numbers, the identities must still hold.
- **Compose carries dependencies only**; the server runs via `dotnet run` or via the
  image from `Dockerfile` (the single artifact local and pipeline builds share).

## Commands

- `./startdev.ps1` / `./stopdev.ps1` — Postgres up/down (bind mount
  `c:\docker-storage\finstat-mcp-postgres`)
- `dotnet run --project src/FinStat.Mcp` — server on http://localhost:5080/mcp
  (Development config: local Postgres, Auth:Mode=None)
- `dotnet test tests/FinStat.Mcp.Tests.Unit` — pure unit tests, no Docker needed
- `dotnet test tests/FinStat.Mcp.Tests.Integration` — needs Docker (Testcontainers)
- `docker build -t finstat-mcp:local .` — the deployment artifact
