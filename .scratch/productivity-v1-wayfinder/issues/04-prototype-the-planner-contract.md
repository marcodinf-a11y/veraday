# Prototype the deterministic planner contract

Type: `prototype`
Status: `resolved`
Blocked by: 01

## Question

What small explainable planning interface and deterministic constraint behavior produce credible Plan Proposals, Replan Proposals, Capacity Forecasts, and Capacity Conflicts across representative and adversarial v1 scenarios?

## Answer

Adopt a small, pure C# planner boundary with three advisory queries over an immutable, normalized `PlanningSnapshot`:

- `ProposeDay(snapshot, day)` returns an ordered Plan Proposal, omissions, structured explanations, capacity totals, and Capacity Conflicts. It never creates or confirms a Daily Plan.
- `ProposeReplan(snapshot, confirmedPlan, trigger)` protects the Current Action, recommends Actions to retain or defer, explains the trade-off, and leaves the confirmed Daily Plan unchanged until explicit Owner confirmation.
- `Forecast(snapshot)` consumes exactly 14 contiguous Planning Days and returns daily projected demand, pressure, unplaced explanations, and Capacity Conflicts without creating future Daily Plans.

The caller supplies effective inherited/defaulted Action attributes, a captured planning instant, Planning Time Zone-resolved instants, local-date Deadlines resolved to the end of the applicable Availability Window, Availability segments, Busy Periods, Energy Profile bands, and Execution Contexts. The planner owns no clock, persistence, synchronization, calendar adapter, or confirmation state, so a captured snapshot always reproduces the same result offline.

### Deterministic behavior

1. Apply hard eligibility first: an Action must be open and unblocked, have an Estimated Duration, have reached Available From, have every required Execution Context, and fit one contiguous window because an Action is one focused session.
2. Union overlapping Busy Periods before subtracting them from Availability. Remove the configured Capacity Buffer from the end of otherwise usable capacity; the buffer remains visible in the returned totals.
3. Order a day proposal lexicographically, never by an opaque aggregate score: a Missed or today Deadline; a Deadline through tomorrow; a reached Preferred Day; a later Deadline; then no Deadline. Within a band use the exact Deadline, Importance, neglect count, and stable Action id. Energy matching is a soft slot-placement preference and never makes an Action ineligible.
4. Preserve a passed Deadline unchanged as a historical Missed Deadline and Capacity Conflict while keeping the active Commitment eligible. Never silently move the Deadline or relabel it as generic overdue work.
5. Forecast Deadline demand backwards from each unchanged Deadline. Report aggregate constrained Action ids, required and usable minutes, and the shortfall when combined load cannot fit. These allocations are projections, not future Daily Plans.
6. Replanning protects the Current Action, favors Deadline-constrained work, preserves confirmed position where constraints tie, and suggests the minimum visible deferrals needed to restore feasibility. A Replan Proposal never mutates the Daily Plan or automatically defers an Action.
7. Every inclusion, omission, placement, and conflict carries a stable reason code, a plain-language summary, and typed evidence such as Action ids, instants, contexts, durations, capacity, and shortfall. Stable Action ids break otherwise equal ties, making results independent of input enumeration order.

### Prototype evidence

The approved [planner contract prototype](../assets/planner-contract-prototype/README.md) exercises seven fixtures: a representative messy day using every required signal; aggregate Deadline pile-up; fragmented capacity; a historical Missed Deadline; a Current Action overrun; equal-priority Actions in reversed input order; and overlapping Busy Periods. It showed, among other evidence, that fragmented free minutes do not satisfy a longer focused Action, three 90-minute Actions create an explicit 54-minute Deadline shortfall across two buffered two-hour windows, overlapping Busy Periods are counted once, replanning suggests rather than applies a deferral, and equal inputs remain stable when their enumeration order reverses.

The Owner approved the resulting contract and behavior on 2026-07-19. The prototype source is disposable decision evidence, not production implementation; the contract above is the durable result.
