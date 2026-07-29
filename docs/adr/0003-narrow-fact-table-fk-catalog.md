# ADR-0003: Narrow fact table with FK-constrained metric catalog

## Status

Accepted (2026-07-29)

## Context

The "unified financial statement" is a closed catalog of 33 metrics (10 income
statement, 17 balance sheet, 6 cash flow), each with a code, display name, meaning and
sign convention. Candidate storage shapes: a wide table (one column per metric), an
EAV-style parameter/value table, or a narrow fact table keyed by a constrained
dimension.

A wide table physically cannot foreign-key its column *names* to a catalog table.
Free-text EAV (unconstrained parameter/value columns) was explicitly rejected.

## Decision

- `metric_definitions` — the authoritative catalog: `metric_code` PK, statement
  (IS/BS/CF), display order, display name, meaning, and `direction`
  (`addition` / `deduction` / `signed`).
- `financial_statement_values` — narrow fact table: PK `(company_id, year,
  metric_code)`, `metric_code` FK → `metric_definitions`, `value numeric not null`.
  Absent metrics are absent rows.
- All values are stored in **USD thousands**. v1 does no FX or unit conversion; tools
  return values exactly as stored and state the units in the payload.
- Sign convention lives in the catalog, not the numbers: `deduction` metrics
  (cost of sales, opex, D&A, finance costs, tax) are stored **positive**; `signed`
  metrics (cash flows) carry their natural sign.

`companies`: integer identity PK; `registration_number varchar(255)` unique per
`(country, registration_number)` — each country has its own registry format; `name`
(any language/script) and `eng_name` as `text` (Postgres text is UTF-8; there is no
nvarchar); ISO3 `country`. No parent/child company relationships in v1.

## Consequences

- Adding metric #34 is a catalog INSERT plus value rows — no migration of a wide table.
- The catalog's `meaning` text feeds tool documentation, so the LLM learns the
  semantics from `list_metric_definitions`.
- Seed data is one INSERT per value and can be asserted against accounting identities
  row-by-row (integration tests do exactly that).
