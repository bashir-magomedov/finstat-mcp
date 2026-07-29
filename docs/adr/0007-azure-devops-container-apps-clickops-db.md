# ADR-0007: Azure DevOps Pipelines → ACR → Container Apps; click-ops database

## Status

Accepted (2026-07-29)

## Context

The infrastructure is a personal Azure subscription (unrelated to any employer). The
repo lives in Azure DevOps.

## Decision

- **CI** (every PR and every push to `main`): build, unit tests, Testcontainers
  integration tests on a Linux hosted agent, `docker build` to prove the artifact
  assembles.
- **Publish** (`main` only): push the image to **Azure Container Registry**, tagged
  with the build number and `latest`.
- **Deploy** (`main` only): update the **Azure Container Apps** app to the new tag.
  Auto-deploy with no manual gate — the PR *is* the gate; code that reaches `main` is
  by definition ready to ship. Rollback is redeploying the previous tag.
- Database: **Azure Database for PostgreSQL — Flexible Server**, provisioned once by
  hand in the portal. **No IaC** — one database does not justify Bicep.
- Secrets (connection string, API key) are Container Apps secrets surfaced as env vars
  (`ConnectionStrings__FinStatDb`, `Auth__Mode`, `Auth__ApiKey`).

## Consequences

- AKS and App Service were considered and rejected (overkill / no scale-to-zero).
- The pipeline needs a Docker-capable hosted agent (ubuntu-latest has one) and service
  connections to ACR and the subscription.
- Infrastructure knowledge lives in this ADR and the portal, not in code — accepted
  for a one-database project.
