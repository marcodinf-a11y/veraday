# Planner contract prototype

> THROWAWAY PROTOTYPE — this is decision evidence, not production code.

## Question

Does a small, pure planner interface with explicit hard constraints, a visible lexicographic ordering policy, stable tie-breaking, and structured explanations produce credible Plan Proposals, Replan Proposals, Capacity Forecasts, and Capacity Conflicts across representative and adversarial v1 cases?

The prototype deliberately keeps all state in memory. `PlannerContract.cs` is the portable logic under examination; `Program.cs` and `Scenarios.cs` are the disposable terminal harness.

## Run

```bash
dotnet run --project .scratch/productivity-v1-wayfinder/assets/planner-contract-prototype
```

Use the single-key controls shown at the bottom of the screen. `d` reveals the full explanation evidence, `b` removes or restores the Capacity Buffer, `r` reverses the input Action order to expose unstable tie-breaking, `+` adds 30 minutes to the longest Action, and `0` resets the current scenario.

For a non-interactive dump of every baseline fixture:

```bash
dotnet run --project .scratch/productivity-v1-wayfinder/assets/planner-contract-prototype -- --all
```

## Contract under test

`IDeterministicPlanner` exposes only three pure queries over an immutable `PlanningSnapshot`:

- `ProposeDay(snapshot, day)` returns an ordered recommendation, omissions, explanations, and any conflicts. It does not create or confirm a Daily Plan.
- `ProposeReplan(snapshot, confirmedPlan, trigger)` protects the Current Action, recommends what to retain or defer, and leaves the confirmed Daily Plan unchanged.
- `Forecast(snapshot)` consumes exactly 14 contiguous Planning Days and projects capacity without creating future Daily Plans.

All outputs carry stable reason codes, plain-language summaries, and typed evidence. There is no aggregate priority score. The prototype uses this visible order:

1. hard eligibility: open, unblocked, duration-known, Available From reached, required Execution Contexts present, and one contiguous window large enough;
2. missed or today’s Deadline, then a Deadline through tomorrow;
3. Preferred Day reached;
4. later Deadline, then no Deadline;
5. Importance, neglect count, energy fit, then stable Action id.

Busy Periods are unioned before subtraction, so overlaps are not double-counted. The Capacity Buffer is removed from the end of otherwise usable capacity. Energy is a soft placement preference; it never makes an Action ineligible. A passed Deadline remains unchanged, produces a Capacity Conflict, and keeps the Action active. All proposals are advisory.

Forecasted deadline work is reserved backwards from its Deadline, which exposes pressure near the constraint instead of pretending that future allocations are confirmed Daily Plans. Aggregate deadline-load conflicts include the constrained Action ids and the minute shortfall; per-Action explanations identify what could not be placed.

The caller owns persistence and supplies a normalized snapshot: inherited Importance and default Energy Demand are already resolved, local-date Deadlines are converted to the end of their day’s Availability Window, and every instant carries its UTC offset under the confirmed Planning Time Zone. The planner owns no clock, database, synchronization, or calendar adapter.

## Verdict

Approved by the Owner on 2026-07-19 after the interactive walkthrough. The three-query boundary, advisory behavior, visible constraint order, structured explanations, stable tie-breaking, backward deadline reservation, and representative/adversarial fixture behavior are accepted for the v1 specification. The harness and implementation remain disposable; the accepted contract is recorded in the Wayfinder ticket before this prototype is deleted or absorbed.
