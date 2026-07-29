# ADR-0008: Two-tier testing — pure unit tests + Testcontainers integration tests

## Status

Accepted (2026-07-29)

## Context

A read-only server with four tools breaks in exactly three places: the SQL, the
migration chain, and the protocol wiring. Unit tests that mock the database cover none
of them.

## Decision

Two test projects, both run in CI:

- **Unit** (`FinStat.Mcp.Tests.Unit`): pure code only, no database and no mocks of the
  database — auth settings resolution (fail-closed matrix), API key comparison, paging
  normalization, statement response grouping.
- **Integration** (`FinStat.Mcp.Tests.Integration`): Testcontainers spins up a real
  `postgres:17`, the **real DbUp chain** runs (doubling as a migration-replay test on
  every CI run), then all four tools are exercised end-to-end through the MCP SDK
  client against the in-memory-hosted server. Includes: migration idempotency
  (replayed twice), every accounting identity in the seed data (income statement
  chain, balance sheet balance, cash flow chain, cross-year cash and equity
  continuity), auth 401/200 behavior, and refusal to start on unconfigured auth.

## Consequences

- The pipeline's green tick means "schema replays from zero and the tools work",
  not "it compiles".
- Database-mocking unit tests are explicitly rejected; if a test needs the DB, it is
  an integration test with the real one.
