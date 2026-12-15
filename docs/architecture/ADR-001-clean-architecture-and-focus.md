# ADR-001: Clean Architecture and FOCUS billing schema

Status: Accepted

## Context
The engine ingests multi-cloud billing data and must stay testable and provider-agnostic.

## Decision
- Layered Clean Architecture: Domain, Application, Infrastructure, Api. Dependencies point inward only; Domain has no external dependencies.
- Billing data is normalized to the FinOps FOCUS specification at ingestion, so providers (AWS, Azure, GCP) map into one canonical record.
- Infrastructure concerns (persistence, provider parsers, metrics) sit behind Application interfaces.

## Consequences
- Easy unit testing of domain/application logic; new providers only need an adapter.
- Some mapping boilerplate and a discipline cost keeping layers separate.
