# ADR-002: Multi-currency handling and anomaly engine

Status: Accepted

## Context
Billing arrives in many currencies, and cost spikes must be detected early.

## Decision
- Store original amount and currency alongside a USD-converted amount using dated exchange rates; reporting and metrics (e.g. `finops_billing_cost_ingested_USD_total`) use USD.
- Anomaly engine compares each period's cost against a rolling historical baseline (statistical deviation threshold) per service/account, raising alerts that feed budget alerting.

## Consequences
- Consistent cross-provider comparison; history is reproducible via stored rates.
- Needs exchange-rate sourcing, and thresholds need tuning to limit false positives.
