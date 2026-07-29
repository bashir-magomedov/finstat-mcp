# ADR-0005: Explicit auth mode, fail-closed at startup

## Status

Accepted (2026-07-29)

## Context

Locally the server should run without credentials; the published Azure deployment is
open to anyone holding an API key. An "auth disables itself when no key is configured"
default was considered and rejected: forgetting to set the key in Azure would silently
ship an open server.

## Decision

Configuration must make an explicit per-environment choice:

- `Auth:Mode=ApiKey` with a non-empty `Auth:ApiKey` — every request must carry
  `Authorization: Bearer <key>`; validated in middleware with a constant-time
  comparison; failures get 401.
- `Auth:Mode=None` — deliberate opt-out (local dev); a loud warning is logged at
  startup.
- Anything else — including an unset mode, an ApiKey mode without a key, or a None
  mode with a leftover key — **refuses to boot** with an error explaining the choice.

v1 is a single static key stored as a Container Apps secret. No per-user keys, no
issuance, no OAuth 2.1 (the MCP spec's full auth story) — that machinery arrives only
if this becomes a product.

## Consequences

- No environment can be accidentally open or accidentally locked; misconfiguration is
  a startup failure, not a silent behavior.
- Key rotation = update the secret, tell the users.
- Claude Code and Codex both support attaching a bearer header to an HTTP MCP server,
  so the cheap scheme is also the compatible one.
