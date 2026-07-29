# ADR-0001: Read-only MCP server over PostgreSQL; ingestion out of scope

## Status

Accepted (2026-07-29)

## Context

FinStat-MCP ("Financial Statements MCP") exposes company profiles and unified annual
financial statements to MCP clients (Claude Code, Codex, and — once published — anyone
holding an API key). The data has to live somewhere and something has to put it there.

## Decision

The MCP server is strictly read-only over PostgreSQL. Data ingestion is a separate,
future process and is out of scope for this repository's runtime. This repo owns the
schema and ships internally consistent mock seed data; the server is configurable to
point at any database that already carries the schema.

Until a real ingestion process exists, all environments — including the published Azure
deployment — serve the mock seed data.

## Consequences

- Tool latency never depends on third-party APIs; no rate limits or upstream API keys.
- The server needs exactly four read queries; no write paths, no auditing concerns.
- A future ingestion component can be added without touching the MCP surface.
- Published data is fictional until ingestion exists; this is deliberate — the server
  is the product for now.
