# FinStat-MCP

**Financial Statements MCP** — a read-only [Model Context Protocol](https://modelcontextprotocol.io)
server that lets LLM clients (Claude Code, Codex, anything speaking MCP over streamable
HTTP) browse companies and their unified annual financial statements stored in
PostgreSQL.

The server exposes four tools:

| Tool | Purpose |
|---|---|
| `list_companies` | Paginated company list with search / country / sector filters |
| `get_company` | Full profile by id, exact registration number, or name fragment (ambiguity returns candidates), plus the fiscal years that have statements |
| `get_financial_statement` | One company + one fiscal year → income statement, balance sheet and cash flow, grouped, in USD thousands |
| `list_metric_definitions` | The 33-metric catalog: code, statement, display name, meaning, sign convention |

The database schema is owned by this repo (numbered SQL scripts applied by DbUp at
server startup) and currently ships internally consistent **mock data** for five
fictional companies (2022–2024). Ingestion of real data is a future, separate process.
Decisions are recorded in [`docs/adr/`](docs/adr/).

## Prerequisites

- .NET 10 SDK
- Docker Desktop (Windows)

## Run locally

```powershell
./startdev.ps1                          # starts Docker Desktop if needed + Postgres
dotnet run --project src/FinStat.Mcp    # migrates+seeds, serves http://localhost:5080/mcp
```

Development config uses the composed Postgres (`finstat`/`finstat`) and `Auth:Mode=None`.

Connect Claude Code:

```powershell
claude mcp add finstat --transport http http://localhost:5080/mcp
```

Codex (`~/.codex/config.toml`):

```toml
[mcp_servers.finstat]
url = "http://localhost:5080/mcp"
```

Stop dependencies with `./stopdev.ps1` (data survives in `c:\docker-storage\finstat-mcp-postgres`).

## Run the deployment artifact locally

The same Dockerfile the pipeline builds:

```powershell
docker build -t finstat-mcp:local .
docker run -p 8080:8080 `
  -e "ConnectionStrings__FinStatDb=Host=host.docker.internal;Port=5432;Database=finstat;Username=finstat;Password=finstat" `
  -e "Auth__Mode=ApiKey" -e "Auth__ApiKey=dev-key" `
  finstat-mcp:local
```

Then connect with header `Authorization: Bearer dev-key` against `http://localhost:8080/mcp`.

## Tests

```powershell
dotnet test tests/FinStat.Mcp.Tests.Unit           # pure code, no Docker
dotnet test tests/FinStat.Mcp.Tests.Integration    # Testcontainers: real Postgres,
                                                   # full migration replay, all tools E2E
```

## Configuration

| Setting | Meaning |
|---|---|
| `ConnectionStrings:FinStatDb` | PostgreSQL connection string (required) |
| `Auth:Mode` | `ApiKey` or `None` — **must** be set explicitly; the server refuses to boot otherwise |
| `Auth:ApiKey` | The static bearer key (required iff mode is `ApiKey`) |

## Deployment

Azure DevOps pipeline (`azure-pipelines.yml`): CI (build + both test suites + docker
build) on every PR and push to `main`; on `main` the image is pushed to Azure Container
Registry and auto-deployed to Azure Container Apps. The Azure database is an Azure
Database for PostgreSQL Flexible Server, provisioned by hand (see ADR-0007). Schema and
seed are applied by the server itself on first boot.
