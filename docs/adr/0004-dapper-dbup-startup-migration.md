# ADR-0004: Dapper + DbUp, SQL-first, migrations run at server startup

## Status

Accepted (2026-07-29)

## Context

The schema must be fully controlled and replayable from zero against any empty
database (fresh compose volume, fresh Azure Flexible Server). EF Core code-first was
rejected: schema should be explicit SQL, not ORM-generated DDL.

## Decision

- Data access: **Dapper** over Npgsql. Reads only, four query shapes.
- Schema lifecycle: **DbUp** applying numbered `.sql` scripts embedded in the server
  assembly — `Sql/Schema/*` and `Sql/Seed/*` journaled **separately**
  (`schema_versions` / `seed_versions` tables), each script in its own transaction.
- Migrations run **at server startup**, before the app starts listening. The whole
  mechanism sits behind a single seam (`IDatabaseMigrator`, one call site in
  `Program.cs`) so it can be extracted into a standalone migrator container later
  without surgery.

## Consequences

- The SQL scripts are the single source of schema truth; replaying them from zero is
  the deployment story everywhere, and CI replays them on every run via Testcontainers.
- Startup migration + auto-deploy means a bad script ships straight to a booting
  production container. **Risk accepted for v1**; the integration tests replaying the
  full chain on every PR are the guard. Extraction into a separate migration step is
  the planned exit if the project grows.
