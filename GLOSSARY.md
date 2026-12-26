# Cloud FinOps Governance

Multi-cloud financial operations (FinOps) engine that normalizes provider billing data into the FOCUS schema, tracks cost allocation across organizational units, detects spend anomalies, enforces monthly budgets, and surfaces actionable optimization savings.

## Billing & Normalization

**Cost Line Item**:
A single normalized cloud usage and charge entry conforming to the FinOps FOCUS specification for a specific resource, service, and billing period.
_Avoid_: Cost Record, Billing Row, Charge Entry

**Billed Cost**:
The raw invoice amount charged by a cloud provider for a **Cost Line Item** before amortization of upfront commitments or discounts.
_Avoid_: Invoice Cost, Raw Cost

**Effective Cost**:
The amortized, USD-normalized cost of a **Cost Line Item** used for cross-provider comparison, **Budget** evaluation, and **Efficiency Grade** scoring.
_Avoid_: Net Cost, Amortized Spend

**Import Batch**:
An idempotent ingestion unit grouping a set of **Cost Line Items** imported from a single billing export or cloud connector run.
_Avoid_: Upload Job, Ingestion Run

**Cloud Account**:
A provider-specific billing account or subscription mapped to a single **Cost Center** and deployment environment.
_Avoid_: Subscription, Project, Tenant

**FX Rate Snapshot**:
A dated currency conversion rate translating a non-USD billing currency into USD so historical **Effective Cost** values remain reproducible.
_Avoid_: Currency Rate, Spot Rate

## Organization & Allocation

**Cost Center**:
An organizational budget unit with a unique code, department, and owner to which **Cloud Accounts**, **Cost Line Items**, and **Budgets** are attributed.
_Avoid_: Team, Department, Billing Unit

**Showback**:
Visibility reporting that attributes **Effective Cost** and **Optimization Recommendations** to each **Cost Center** for awareness without internal financial transfer.
_Avoid_: Cost Visibility, Reporting Only

**Chargeback**:
Internal financial allocation that bills a **Cost Center** for its attributed **Effective Cost** and commitment usage based on **Governance Policy** rules.
_Avoid_: Cross-Charge, Internal Billing

## Budgets, Forecasting & Anomalies

**Budget**:
A monthly USD spending limit configured for a **Cost Center** with warning and breach percentage thresholds.
_Avoid_: Spend Cap, Quota

**Budget Governance Status**:
The threshold state of a **Budget** — Healthy, Warning, or Breach — determined by comparing actual or projected spend against its configured thresholds.
_Avoid_: Budget State, Compliance Status

**Budget Alert**:
A governance notification emitted when a **Cost Center** crosses a **Budget** warning, breach, or critical burn-rate threshold.
_Avoid_: Spend Alert, Threshold Notification

**Anomaly Window**:
The rolling historical daily spend series for a cloud provider and service used to compute the statistical mean and standard deviation baseline.
_Avoid_: Lookback Period, Baseline Window

**Spend Anomaly**:
A daily spend observation whose Z-score exceeds the configured statistical deviation threshold relative to its **Anomaly Window**.
_Avoid_: Cost Spike, Outlier

**Monthly Spend Forecast**:
An end-of-month USD projection for a billing period combining month-to-date **Effective Cost**, weighted daily **Burn Rate**, and remaining days in the month.
_Avoid_: Spend Estimate, EOM Projection

**Burn Rate**:
The daily pace of **Effective Cost** consumption over elapsed days of a billing period, used to project **Monthly Spend Forecast** and simulate threshold breaches.
_Avoid_: Daily Run Rate, Spend Velocity

## Optimization & Commitments

**Optimization Recommendation**:
An actionable remediation item identifying idle, orphaned, or underutilized cloud resources with estimated monthly and annual USD savings.
_Avoid_: Saving Tip, Cost Finding

**Waste Ratio**:
The percentage of a **Cost Center**'s **Effective Cost** represented by pending **Optimization Recommendations**.
_Avoid_: Inefficiency Percentage, Idle Ratio

**Efficiency Grade**:
A letter tier (A, B, C, or D) assigned to a **Cost Center** based on its **Waste Ratio** to rank cloud financial discipline.
_Avoid_: Efficiency Score, Health Rating

**Capture Rate**:
The percentage of addressable monthly optimization savings that has been realized through applied **Optimization Recommendations**.
_Avoid_: Realization Rate, Savings Rate

**Governance Policy**:
A declarative FinOps rule defining thresholds, approval requirements, or automated enforcement actions across **Budgets**, **Commitments**, and **Optimization Recommendations**.
_Avoid_: FinOps Rule, Compliance Rule

**Commitment**:
A contractual cloud discount instrument — such as a Reserved Instance or Savings Plan — that exchanges a fixed hourly or monthly spend obligation for discounted compute rates.
_Avoid_: Reservation, Discount Plan

**Commitment Utilization**:
The percentage of a **Commitment**'s purchased capacity actually consumed by eligible workloads; the unused remainder represents commitment waste.
_Avoid_: RI Usage, Plan Fill Rate

**Commitment Coverage**:
The percentage of eligible cloud spend covered by active **Commitments** rather than billed at on-demand rates.
_Avoid_: Discount Coverage, RI Coverage
