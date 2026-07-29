# ADR-0002: Streamable HTTP transport only, official C# SDK

## Status

Accepted (2026-07-29)

## Context

MCP supports two transports: stdio (client launches the server as a child process) and
streamable HTTP (server is an ordinary web app). The target hosting is Azure Container
Apps, and local clients are Claude Code and Codex.

## Decision

Streamable HTTP only; stdio is not implemented. The server is a plain ASP.NET Core app
using the official `ModelContextProtocol.AspNetCore` SDK (pinned version), stateless
transport mode, endpoint mapped at `/mcp`.

The SDK version is pinned and bumped deliberately; pre-1.0/2.x breaking changes are the
accepted price of MCP being young.

## Consequences

- One code path serves localhost and Azure identically; stdio would be meaningless on
  Azure anyway.
- Clients attach with a URL (plus `Authorization` header when auth is on).
- Protocol plumbing (JSON-RPC, session handling, tool schema generation) is the SDK's
  problem, not ours.

## Tool surface

Four tools, fixed in the grilling session: `list_companies` (search/country/sector
filters, paginated), `get_company` (id, exact registration number, or name fragment;
ambiguity returns candidates; includes available statement years),
`get_financial_statement` (companyId + required year), `list_metric_definitions`.
