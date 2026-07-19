namespace PlannerContractPrototype;

public enum Importance { Low, Medium, High }
public enum EnergyLevel { Low, Medium, High }
public enum DeadlineKind { LocalDateEndOfAvailability, ExactInstant }

public sealed record TimeRange(DateTimeOffset Start, DateTimeOffset End)
{
    public int Minutes => Math.Max(0, (int)(End - Start).TotalMinutes);
}

public sealed record CapacitySegment(
    TimeRange Range,
    EnergyLevel Energy,
    IReadOnlyList<string> ExecutionContexts);

public sealed record PlanningDay(
    DateOnly Date,
    IReadOnlyList<CapacitySegment> Availability,
    IReadOnlyList<TimeRange> BusyPeriods);

public sealed record ActionDeadline(DateTimeOffset DueAt, DeadlineKind Kind);

public sealed record PlanningAction(
    string Id,
    string Title,
    int? EstimatedMinutes,
    Importance Importance,
    EnergyLevel EnergyDemand,
    IReadOnlyList<string> RequiredExecutionContexts,
    DateTimeOffset? AvailableFrom = null,
    DateOnly? PreferredDay = null,
    ActionDeadline? Deadline = null,
    int NeglectCount = 0,
    IReadOnlyList<string>? BlockedBy = null)
{
    public IReadOnlyList<string> Blockers => BlockedBy ?? Array.Empty<string>();
}

public sealed record PlanningSnapshot(
    DateTimeOffset PlanningInstant,
    string PlanningTimeZone,
    int CapacityBufferPercent,
    IReadOnlyList<PlanningDay> Horizon,
    IReadOnlyList<PlanningAction> Actions);

public sealed record ConfirmedPlanEntry(
    string ActionId,
    int Position,
    int? RemainingMinutes = null,
    bool IsCurrent = false);

public sealed record ConfirmedDailyPlan(
    DateOnly Date,
    IReadOnlyList<ConfirmedPlanEntry> Entries);

public sealed record Explanation(
    string Code,
    string Summary,
    IReadOnlyDictionary<string, string> Evidence);

public sealed record ProposedAction(
    string ActionId,
    string Title,
    int Minutes,
    TimeRange? ActionSlot,
    IReadOnlyList<Explanation> Reasons);

public sealed record OmittedAction(
    string ActionId,
    string Title,
    Explanation Reason);

public sealed record CapacityTotals(int GrossMinutes, int BusyMinutes, int BufferMinutes, int UsableMinutes);

public sealed record CapacityConflict(
    string Code,
    string Summary,
    IReadOnlyList<string> ActionIds,
    IReadOnlyDictionary<string, string> Evidence);

public sealed record PlanProposal(
    DateOnly Date,
    CapacityTotals Capacity,
    IReadOnlyList<ProposedAction> Proposed,
    IReadOnlyList<OmittedAction> Omitted,
    IReadOnlyList<CapacityConflict> Conflicts);

public sealed record ReplanProposal(
    DateOnly Date,
    string Trigger,
    CapacityTotals RemainingCapacity,
    IReadOnlyList<ProposedAction> Retain,
    IReadOnlyList<OmittedAction> SuggestDeferring,
    IReadOnlyList<CapacityConflict> Conflicts,
    string ConfirmationRule);

public sealed record ForecastDay(
    DateOnly Date,
    CapacityTotals Capacity,
    int ProjectedMinutes,
    string Pressure);

public sealed record CapacityForecast(
    DateOnly StartsOn,
    int HorizonDays,
    IReadOnlyList<ForecastDay> Days,
    IReadOnlyList<CapacityConflict> Conflicts,
    IReadOnlyList<Explanation> Unplaced);

public interface IDeterministicPlanner
{
    PlanProposal ProposeDay(PlanningSnapshot snapshot, DateOnly day);
    ReplanProposal ProposeReplan(PlanningSnapshot snapshot, ConfirmedDailyPlan plan, string trigger);
    CapacityForecast Forecast(PlanningSnapshot snapshot);
}

public sealed class DeterministicPlanner : IDeterministicPlanner
{
    public const int ForecastHorizonDays = 14;

    public PlanProposal ProposeDay(PlanningSnapshot snapshot, DateOnly day)
    {
        var planningDay = RequiredDay(snapshot, day);
        var capacity = BuildCapacity(planningDay, snapshot.PlanningInstant, snapshot.CapacityBufferPercent);
        var free = capacity.Slots.ToList();
        var proposed = new List<ProposedAction>();
        var omitted = new List<OmittedAction>();
        var conflicts = MissedDeadlineConflicts(snapshot).ToList();

        var candidates = snapshot.Actions
            .OrderBy(action => PlanOrder(action, day))
            .ThenBy(action => action.Deadline?.DueAt ?? DateTimeOffset.MaxValue)
            .ThenByDescending(action => action.Importance)
            .ThenByDescending(action => action.NeglectCount)
            .ThenBy(action => action.Id, StringComparer.Ordinal)
            .ToList();

        foreach (var action in candidates)
        {
            var ineligible = IneligibleReason(action, planningDay, snapshot.PlanningInstant);
            if (ineligible is not null)
            {
                omitted.Add(new(action.Id, action.Title, ineligible));
                continue;
            }

            var duration = action.EstimatedMinutes!.Value;
            DateTimeOffset? deadline = action.Deadline?.DueAt > snapshot.PlanningInstant
                ? action.Deadline.DueAt
                : null;
            var placement = TakeBestSlot(free, action, duration, deadline)
                ?? TakeBestSlot(free, action, duration, null);

            if (placement is null)
            {
                var code = HasContextWindow(action, capacity.UnbufferedSlots)
                    ? "INSUFFICIENT_CAPACITY"
                    : "NO_CONTIGUOUS_CONTEXT_WINDOW";
                omitted.Add(new(action.Id, action.Title, Explain(code,
                    code == "INSUFFICIENT_CAPACITY"
                        ? "It does not fit after higher-order Actions use the remaining capacity."
                        : "No single available window is long enough with every required Execution Context.",
                    ("requiredMinutes", duration.ToString()),
                    ("usableMinutes", capacity.Totals.UsableMinutes.ToString()))));

                if (action.Deadline is not null && action.Deadline.DueAt <= EndOf(planningDay))
                {
                    conflicts.Add(Conflict("DEADLINE_CAPACITY",
                        $"{action.Title} cannot fit before its unchanged Deadline.",
                        [action.Id],
                        ("deadline", action.Deadline.DueAt.ToString("O")),
                        ("requiredMinutes", duration.ToString())));
                }
                continue;
            }

            proposed.Add(new(action.Id, action.Title, duration, placement,
                InclusionReasons(action, day, placement)));
            if (deadline is not null && placement.End > deadline && deadline <= EndOf(planningDay))
            {
                conflicts.Add(Conflict("DEADLINE_CAPACITY",
                    $"{action.Title} can be proposed today only after its unchanged Deadline.",
                    [action.Id],
                    ("deadline", deadline.Value.ToString("O")),
                    ("proposedEnd", placement.End.ToString("O"))));
            }
        }

        return new(day, capacity.Totals, proposed, omitted, DistinctConflicts(conflicts));
    }

    public ReplanProposal ProposeReplan(PlanningSnapshot snapshot, ConfirmedDailyPlan plan, string trigger)
    {
        var planningDay = RequiredDay(snapshot, plan.Date);
        var capacity = BuildCapacity(planningDay, snapshot.PlanningInstant, snapshot.CapacityBufferPercent);
        var free = capacity.Slots.ToList();
        var byId = snapshot.Actions.ToDictionary(action => action.Id, StringComparer.Ordinal);
        var retain = new List<ProposedAction>();
        var defer = new List<OmittedAction>();
        var conflicts = MissedDeadlineConflicts(snapshot).ToList();

        var entries = plan.Entries
            .OrderBy(entry => entry.IsCurrent ? 0 : 1)
            .ThenBy(entry => byId.TryGetValue(entry.ActionId, out var action) ? PlanOrder(action, plan.Date) : int.MaxValue)
            .ThenBy(entry => entry.Position)
            .ThenBy(entry => entry.ActionId, StringComparer.Ordinal)
            .ToList();

        var totalRequired = entries.Sum(entry =>
            entry.RemainingMinutes ?? (byId.TryGetValue(entry.ActionId, out var action) ? action.EstimatedMinutes ?? 0 : 0));

        if (totalRequired > capacity.Totals.UsableMinutes)
        {
            conflicts.Add(Conflict("CONFIRMED_PLAN_EXCEEDS_REMAINING_CAPACITY",
                "The confirmed Daily Plan no longer fits, but remains unchanged until the Owner confirms a Replan Proposal.",
                entries.Select(entry => entry.ActionId).ToArray(),
                ("remainingPlanMinutes", totalRequired.ToString()),
                ("usableMinutes", capacity.Totals.UsableMinutes.ToString())));
        }

        foreach (var entry in entries)
        {
            if (!byId.TryGetValue(entry.ActionId, out var action))
            {
                conflicts.Add(Conflict("UNKNOWN_CONFIRMED_ACTION",
                    $"Confirmed entry {entry.ActionId} is absent from the planning snapshot.",
                    [entry.ActionId]));
                continue;
            }

            var remaining = entry.RemainingMinutes ?? action.EstimatedMinutes;
            if (remaining is null)
            {
                defer.Add(new(action.Id, action.Title,
                    Explain("MISSING_ESTIMATE", "A remaining duration is required before replanning.")));
                continue;
            }

            var placement = TakeBestSlot(free, action, remaining.Value, null, preferEnergy: !entry.IsCurrent);
            if (placement is not null)
            {
                var reasons = new List<Explanation>();
                if (entry.IsCurrent)
                    reasons.Add(Explain("PROTECT_CURRENT_ACTION", "The Current Action is never automatically interrupted or deferred."));
                reasons.AddRange(InclusionReasons(action, plan.Date, placement));
                retain.Add(new(action.Id, action.Title, remaining.Value, placement, reasons));
                continue;
            }

            if (entry.IsCurrent)
            {
                retain.Add(new(action.Id, action.Title, remaining.Value, null,
                    [Explain("PROTECT_CURRENT_ACTION", "The Current Action stays retained even though it no longer fits a contiguous remaining window.")]));
                conflicts.Add(Conflict("CURRENT_ACTION_CANNOT_FIT",
                    "The Current Action exceeds every remaining contiguous window; the Owner must decide how to proceed.",
                    [action.Id], ("remainingMinutes", remaining.Value.ToString())));
            }
            else
            {
                defer.Add(new(action.Id, action.Title,
                    Explain("SUGGEST_DEFER", "Deferring this Action restores feasibility while preserving more constrained work.",
                        ("remainingMinutes", remaining.Value.ToString()))));
            }
        }

        return new(plan.Date, trigger, capacity.Totals, retain, defer, DistinctConflicts(conflicts),
            "Advisory only: the confirmed Daily Plan changes only after explicit Owner confirmation.");
    }

    public CapacityForecast Forecast(PlanningSnapshot snapshot)
    {
        var horizon = snapshot.Horizon.OrderBy(day => day.Date).Take(ForecastHorizonDays).ToList();
        if (horizon.Count != ForecastHorizonDays ||
            horizon.Where((day, index) => day.Date != horizon[0].Date.AddDays(index)).Any())
        {
            throw new ArgumentException($"A Capacity Forecast requires {ForecastHorizonDays} contiguous Planning Days.");
        }

        var capacities = horizon
            .OrderBy(day => day.Date)
            .Select(day => (Day: day, Capacity: BuildCapacity(day, snapshot.PlanningInstant, snapshot.CapacityBufferPercent)))
            .ToList();
        var allSlots = capacities.SelectMany(pair => pair.Capacity.Slots).OrderBy(slot => slot.Range.Start).ToList();
        var projectedByDay = capacities.ToDictionary(pair => pair.Day.Date, _ => 0);
        var conflicts = MissedDeadlineConflicts(snapshot).ToList();
        conflicts.AddRange(DeadlineLoadConflicts(snapshot, allSlots));
        var unplaced = new List<Explanation>();

        foreach (var action in snapshot.Actions
                     .OrderBy(action => action.Deadline?.DueAt ?? DateTimeOffset.MaxValue)
                     .ThenBy(action => action.PreferredDay?.DayNumber ?? int.MaxValue)
                     .ThenByDescending(action => action.Importance)
                     .ThenByDescending(action => action.NeglectCount)
                     .ThenBy(action => action.Id, StringComparer.Ordinal))
        {
            var ineligible = IneligibleReason(action, capacities.Last().Day, snapshot.PlanningInstant, ignoreDayContext: true);
            if (ineligible is not null)
            {
                unplaced.Add(ineligible with { Evidence = With(ineligible.Evidence, "actionId", action.Id) });
                continue;
            }

            var duration = action.EstimatedMinutes!.Value;
            var placement = action.Deadline is null
                ? TakeBestSlot(allSlots, action, duration, null)
                : TakeLatestSlot(allSlots, action, duration, action.Deadline.DueAt);
            if (placement is null)
            {
                var code = action.Deadline is null ? "HORIZON_CAPACITY" : "DEADLINE_CAPACITY";
                var summary = action.Deadline is null
                    ? $"{action.Title} does not fit anywhere in the forecast horizon."
                    : $"{action.Title} does not fit before its unchanged Deadline.";
                var evidence = new List<(string, string)> { ("requiredMinutes", duration.ToString()) };
                if (action.Deadline is not null) evidence.Add(("deadline", action.Deadline.DueAt.ToString("O")));
                var coveredByAggregateConflict = action.Deadline is not null && conflicts.Any(conflict =>
                    conflict.Code == "DEADLINE_LOAD_EXCEEDS_CAPACITY" && conflict.ActionIds.Contains(action.Id));
                if (!coveredByAggregateConflict)
                    conflicts.Add(Conflict(code, summary, [action.Id], evidence.ToArray()));
                unplaced.Add(Explain(code, summary, evidence.ToArray()) with
                {
                    Evidence = With(Explain(code, summary, evidence.ToArray()).Evidence, "actionId", action.Id)
                });
                continue;
            }

            projectedByDay[DateOnly.FromDateTime(placement.Start.DateTime)] += duration;
        }

        var days = capacities.Select(pair =>
        {
            var projected = projectedByDay[pair.Day.Date];
            var usable = pair.Capacity.Totals.UsableMinutes;
            var ratio = usable == 0 ? (projected == 0 ? 0 : 1) : (double)projected / usable;
            var pressure = ratio >= .9 ? "high" : ratio >= .65 ? "watch" : "comfortable";
            return new ForecastDay(pair.Day.Date, pair.Capacity.Totals, projected, pressure);
        }).ToList();

        return new(capacities.First().Day.Date, ForecastHorizonDays, days, DistinctConflicts(conflicts), unplaced);
    }

    private static int PlanOrder(PlanningAction action, DateOnly day)
    {
        var dayEnd = day.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Unspecified);
        if (action.Deadline?.DueAt.DateTime <= dayEnd) return 0;
        if (action.Deadline?.DueAt.DateTime <= dayEnd.AddDays(1)) return 1;
        if (action.PreferredDay <= day) return 2;
        if (action.Deadline is not null) return 3;
        return 4;
    }

    private static Explanation? IneligibleReason(
        PlanningAction action,
        PlanningDay day,
        DateTimeOffset now,
        bool ignoreDayContext = false)
    {
        if (action.EstimatedMinutes is null)
            return Explain("MISSING_ESTIMATE", "An Estimated Duration is required for a Plannable Action.");
        if (action.Blockers.Count > 0)
            return Explain("BLOCKED_ACTION", "Unresolved prerequisites make the Action ineligible.",
                ("blockedBy", string.Join(",", action.Blockers)));
        if (action.AvailableFrom > EndOf(day))
            return Explain("NOT_AVAILABLE_YET", "Available From falls after this planning window.",
                ("availableFrom", action.AvailableFrom.Value.ToString("O")));
        if (!ignoreDayContext && !day.Availability.Any(segment => HasContexts(action, segment)))
            return Explain("MISSING_EXECUTION_CONTEXT", "Not every required Execution Context is available that day.",
                ("requiredContexts", string.Join(",", action.RequiredExecutionContexts)));
        return null;
    }

    private static IReadOnlyList<Explanation> InclusionReasons(PlanningAction action, DateOnly day, TimeRange placement)
    {
        var reasons = new List<Explanation>();
        if (action.Deadline is not null)
        {
            var missed = action.Deadline.DueAt < placement.Start;
            reasons.Add(Explain(missed ? "MISSED_DEADLINE_ACTIVE" : "DEADLINE_PRESSURE",
                missed ? "Its Deadline passed, but the active Commitment remains eligible." : "Its unchanged Deadline constrains when it should be done.",
                ("deadline", action.Deadline.DueAt.ToString("O"))));
        }
        if (action.PreferredDay <= day)
            reasons.Add(Explain("PREFERRED_DAY_REACHED", "Its soft Preferred Day has been reached."));
        if (action.Importance != Importance.Medium)
            reasons.Add(Explain("IMPORTANCE", $"Owner-set Importance is {action.Importance.ToString().ToLowerInvariant()}.",
                ("importance", action.Importance.ToString().ToLowerInvariant())));
        if (action.NeglectCount > 0)
            reasons.Add(Explain("NEGLECT", "Repeated omission or deferral raises it within the same constraint band.",
                ("neglectCount", action.NeglectCount.ToString())));
        reasons.Add(Explain("ENERGY_PLACEMENT", "The selected window minimizes mismatch with the Action's Energy Demand.",
            ("energyDemand", action.EnergyDemand.ToString().ToLowerInvariant()),
            ("slotStart", placement.Start.ToString("HH:mm"))));
        return reasons;
    }

    private static IEnumerable<CapacityConflict> MissedDeadlineConflicts(PlanningSnapshot snapshot) =>
        snapshot.Actions
            .Where(action => action.Deadline?.DueAt < snapshot.PlanningInstant)
            .OrderBy(action => action.Deadline!.DueAt)
            .ThenBy(action => action.Id, StringComparer.Ordinal)
            .Select(action => Conflict("MISSED_DEADLINE",
                $"{action.Title} has a historical Missed Deadline; the Deadline is not moved and the Commitment remains active.",
                [action.Id], ("deadline", action.Deadline!.DueAt.ToString("O"))));

    private static IEnumerable<CapacityConflict> DeadlineLoadConflicts(
        PlanningSnapshot snapshot,
        IReadOnlyList<Slot> slots)
    {
        foreach (var deadline in snapshot.Actions
                     .Where(action => action.Deadline is not null && action.EstimatedMinutes is not null && action.Blockers.Count == 0)
                     .Select(action => action.Deadline!.DueAt)
                     .Distinct()
                     .OrderBy(value => value))
        {
            var constrained = snapshot.Actions
                .Where(action => action.Deadline?.DueAt <= deadline && action.EstimatedMinutes is not null && action.Blockers.Count == 0)
                .OrderBy(action => action.Id, StringComparer.Ordinal)
                .ToList();
            var required = constrained.Sum(action => action.EstimatedMinutes!.Value);
            var usable = slots.Sum(slot =>
            {
                var end = slot.Range.End < deadline ? slot.Range.End : deadline;
                return end > slot.Range.Start ? (int)(end - slot.Range.Start).TotalMinutes : 0;
            });
            if (required <= usable) continue;

            yield return Conflict("DEADLINE_LOAD_EXCEEDS_CAPACITY",
                $"The combined Action load cannot fit before {deadline:ddd HH:mm}.",
                constrained.Select(action => action.Id).ToArray(),
                ("deadline", deadline.ToString("O")),
                ("requiredMinutes", required.ToString()),
                ("usableMinutesBeforeDeadline", usable.ToString()),
                ("shortfallMinutes", (required - usable).ToString()));
        }
    }

    private static bool HasContextWindow(PlanningAction action, IReadOnlyList<Slot> slots) =>
        action.EstimatedMinutes is not null && slots.Any(slot =>
            HasContexts(action, slot.Contexts) && slot.Range.Minutes >= action.EstimatedMinutes.Value);

    private static bool HasContexts(PlanningAction action, CapacitySegment segment) => HasContexts(action, segment.ExecutionContexts);

    private static bool HasContexts(PlanningAction action, IReadOnlyList<string> contexts) =>
        action.RequiredExecutionContexts.All(required => contexts.Contains(required, StringComparer.Ordinal));

    private static TimeRange? TakeBestSlot(
        List<Slot> slots,
        PlanningAction action,
        int minutes,
        DateTimeOffset? finishBy,
        bool preferEnergy = true)
    {
        var candidate = slots
            .Select((slot, index) => new { Slot = slot, Index = index })
            .Where(item => HasContexts(action, item.Slot.Contexts))
            .Select(item => new
            {
                item.Slot,
                item.Index,
                Start = action.AvailableFrom > item.Slot.Range.Start
                    ? action.AvailableFrom.Value
                    : item.Slot.Range.Start
            })
            .Where(item => item.Start.AddMinutes(minutes) <= item.Slot.Range.End)
            .Where(item => finishBy is null || item.Start.AddMinutes(minutes) <= finishBy)
            .OrderBy(item => preferEnergy ? Math.Abs((int)item.Slot.Energy - (int)action.EnergyDemand) : 0)
            .ThenBy(item => item.Start)
            .FirstOrDefault();
        if (candidate is null) return null;

        var placement = new TimeRange(candidate.Start, candidate.Start.AddMinutes(minutes));
        slots.RemoveAt(candidate.Index);
        var insertion = candidate.Index;
        if (candidate.Slot.Range.Start < placement.Start)
        {
            slots.Insert(insertion++, candidate.Slot with
            {
                Range = new TimeRange(candidate.Slot.Range.Start, placement.Start)
            });
        }
        if (placement.End < candidate.Slot.Range.End)
        {
            slots.Insert(insertion, candidate.Slot with
            {
                Range = new TimeRange(placement.End, candidate.Slot.Range.End)
            });
        }
        return placement;
    }

    private static TimeRange? TakeLatestSlot(
        List<Slot> slots,
        PlanningAction action,
        int minutes,
        DateTimeOffset finishBy)
    {
        var candidate = slots
            .Select((slot, index) => new { Slot = slot, Index = index })
            .Where(item => HasContexts(action, item.Slot.Contexts))
            .Select(item => new
            {
                item.Slot,
                item.Index,
                End = item.Slot.Range.End < finishBy ? item.Slot.Range.End : finishBy
            })
            .Select(item => new { item.Slot, item.Index, item.End, Start = item.End.AddMinutes(-minutes) })
            .Where(item => item.Start >= item.Slot.Range.Start)
            .Where(item => action.AvailableFrom is null || item.Start >= action.AvailableFrom)
            .OrderBy(item => Math.Abs((int)item.Slot.Energy - (int)action.EnergyDemand))
            .ThenByDescending(item => item.End)
            .FirstOrDefault();
        if (candidate is null) return null;

        var placement = new TimeRange(candidate.Start, candidate.End);
        slots.RemoveAt(candidate.Index);
        var insertion = candidate.Index;
        if (candidate.Slot.Range.Start < placement.Start)
        {
            slots.Insert(insertion++, candidate.Slot with
            {
                Range = new TimeRange(candidate.Slot.Range.Start, placement.Start)
            });
        }
        if (placement.End < candidate.Slot.Range.End)
        {
            slots.Insert(insertion, candidate.Slot with
            {
                Range = new TimeRange(placement.End, candidate.Slot.Range.End)
            });
        }
        return placement;
    }

    private static CapacityBuild BuildCapacity(PlanningDay day, DateTimeOffset now, int bufferPercent)
    {
        var busyPeriods = Union(day.BusyPeriods);
        var unbuffered = new List<Slot>();
        var gross = 0;
        foreach (var segment in day.Availability.OrderBy(segment => segment.Range.Start))
        {
            var start = segment.Range.Start < now ? now : segment.Range.Start;
            if (start >= segment.Range.End) continue;
            var effective = new TimeRange(start, segment.Range.End);
            gross += effective.Minutes;
            foreach (var range in Subtract(effective, busyPeriods))
                unbuffered.Add(new(range, segment.Energy, segment.ExecutionContexts));
        }

        var unbufferedMinutes = unbuffered.Sum(slot => slot.Range.Minutes);
        var busy = gross - unbufferedMinutes;
        var buffer = (int)Math.Ceiling(unbufferedMinutes * Math.Clamp(bufferPercent, 0, 100) / 100d);
        var buffered = unbuffered.Select(slot => slot with { }).ToList();
        var toRemove = buffer;
        for (var index = buffered.Count - 1; index >= 0 && toRemove > 0; index--)
        {
            var slot = buffered[index];
            if (slot.Range.Minutes <= toRemove)
            {
                toRemove -= slot.Range.Minutes;
                buffered.RemoveAt(index);
            }
            else
            {
                buffered[index] = slot with
                {
                    Range = new TimeRange(slot.Range.Start, slot.Range.End.AddMinutes(-toRemove))
                };
                toRemove = 0;
            }
        }

        return new(new(gross, busy, buffer, buffered.Sum(slot => slot.Range.Minutes)), buffered, unbuffered);
    }

    private static IReadOnlyList<TimeRange> Union(IEnumerable<TimeRange> ranges)
    {
        var ordered = ranges.OrderBy(range => range.Start).ThenBy(range => range.End).ToList();
        var result = new List<TimeRange>();
        foreach (var range in ordered)
        {
            if (result.Count == 0 || range.Start > result[^1].End)
                result.Add(range);
            else if (range.End > result[^1].End)
                result[^1] = new(result[^1].Start, range.End);
        }
        return result;
    }

    private static IEnumerable<TimeRange> Subtract(TimeRange source, IReadOnlyList<TimeRange> cuts)
    {
        var cursor = source.Start;
        foreach (var cut in cuts.Where(cut => cut.End > source.Start && cut.Start < source.End))
        {
            if (cut.Start > cursor) yield return new(cursor, cut.Start < source.End ? cut.Start : source.End);
            if (cut.End > cursor) cursor = cut.End;
            if (cursor >= source.End) yield break;
        }
        if (cursor < source.End) yield return new(cursor, source.End);
    }

    private static PlanningDay RequiredDay(PlanningSnapshot snapshot, DateOnly date) =>
        snapshot.Horizon.SingleOrDefault(day => day.Date == date)
        ?? throw new ArgumentException($"Snapshot has no capacity for {date}.");

    private static DateTimeOffset EndOf(PlanningDay day) =>
        day.Availability.Select(segment => segment.Range.End).DefaultIfEmpty().Max();

    private static Explanation Explain(string code, string summary, params (string Key, string Value)[] evidence) =>
        new(code, summary, evidence.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal));

    private static CapacityConflict Conflict(string code, string summary, IReadOnlyList<string> actionIds, params (string Key, string Value)[] evidence) =>
        new(code, summary, actionIds, evidence.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal));

    private static IReadOnlyList<CapacityConflict> DistinctConflicts(IEnumerable<CapacityConflict> conflicts) =>
        conflicts.GroupBy(conflict => $"{conflict.Code}:{string.Join(',', conflict.ActionIds)}", StringComparer.Ordinal)
            .Select(group => group.First()).ToList();

    private static IReadOnlyDictionary<string, string> With(IReadOnlyDictionary<string, string> source, string key, string value)
    {
        var result = source.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        result[key] = value;
        return result;
    }

    private sealed record Slot(TimeRange Range, EnergyLevel Energy, IReadOnlyList<string> Contexts);
    private sealed record CapacityBuild(CapacityTotals Totals, IReadOnlyList<Slot> Slots, IReadOnlyList<Slot> UnbufferedSlots);
}
