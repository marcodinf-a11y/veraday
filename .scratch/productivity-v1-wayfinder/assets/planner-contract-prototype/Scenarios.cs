namespace PlannerContractPrototype;

public enum ScenarioOperation { Plan, Replan, Forecast }

public sealed record Scenario(
    string Name,
    string Probe,
    ScenarioOperation Operation,
    PlanningSnapshot Snapshot,
    ConfirmedDailyPlan? ConfirmedPlan = null,
    string? Trigger = null);

public static class Scenarios
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(2);
    private static readonly DateOnly Monday = new(2026, 7, 20);

    public static IReadOnlyList<Scenario> All() =>
    [
        RepresentativeDay(),
        DeadlinePileup(),
        FragmentedCapacity(),
        HistoricalMiss(),
        OverrunReplan(),
        StableTie(),
        OverlappingBusyPeriods()
    ];

    public static Scenario WithBuffer(Scenario scenario, int percent) =>
        scenario with { Snapshot = scenario.Snapshot with { CapacityBufferPercent = percent } };

    public static Scenario ReverseActions(Scenario scenario) =>
        scenario with { Snapshot = scenario.Snapshot with { Actions = scenario.Snapshot.Actions.Reverse().ToArray() } };

    public static Scenario AddWork(Scenario scenario, int minutes)
    {
        var longest = scenario.Snapshot.Actions
            .Where(action => action.EstimatedMinutes is not null)
            .OrderByDescending(action => action.EstimatedMinutes)
            .ThenBy(action => action.Id, StringComparer.Ordinal)
            .FirstOrDefault();
        if (longest is null) return scenario;
        var actions = scenario.Snapshot.Actions
            .Select(action => action.Id == longest.Id
                ? action with { EstimatedMinutes = action.EstimatedMinutes + minutes }
                : action)
            .ToArray();
        return scenario with { Snapshot = scenario.Snapshot with { Actions = actions } };
    }

    private static Scenario RepresentativeDay()
    {
        var day = Day(Monday,
            [Seg(Monday, 9, 0, 12, 0, EnergyLevel.High, "computer", "phone"),
             Seg(Monday, 13, 0, 17, 0, EnergyLevel.Medium, "computer", "phone")],
            [At(Monday, 10, 0, 10, 30), At(Monday, 14, 0, 15, 0)]);
        var actions = new PlanningAction[]
        {
            Act("client", "Send client proposal", 90, Importance.High, EnergyLevel.High,
                ["computer"], deadline: Deadline(Monday, 17, 0)),
            Act("bill", "Pay insurance bill", 20, Importance.Medium, EnergyLevel.Low,
                ["phone"], deadline: Deadline(Monday.AddDays(1), 17, 0)),
            Act("outline", "Draft workshop outline", 60, Importance.High, EnergyLevel.High,
                ["computer"], preferred: Monday, neglect: 2),
            Act("milk", "Buy milk", 30, Importance.Medium, EnergyLevel.Low, ["errands"]),
            Act("conference", "Plan conference", null, Importance.High, EnergyLevel.High, ["computer"]),
            Act("receipts", "File receipts", 30, Importance.Low, EnergyLevel.Low, [], neglect: 5),
            Act("blocked", "Publish release", 20, Importance.High, EnergyLevel.Medium, ["computer"], blockedBy: ["legal-review"])
        };
        return new("Representative messy day",
            "Does every required signal affect eligibility, ordering, placement, or explanation without a score?",
            ScenarioOperation.Plan,
            Snapshot(At(Monday, 8, 0), 20, [day], actions));
    }

    private static Scenario DeadlinePileup()
    {
        var days = new[]
        {
            Day(Monday, [Seg(Monday, 9, 0, 11, 0, EnergyLevel.Medium, "computer")], []),
            Day(Monday.AddDays(1), [Seg(Monday.AddDays(1), 9, 0, 11, 0, EnergyLevel.Medium, "computer")], [])
        };
        var deadline = Deadline(Monday.AddDays(1), 11, 0);
        var actions = new[]
        {
            Act("alpha", "Finish Alpha", 90, Importance.High, EnergyLevel.Medium, ["computer"], deadline: deadline),
            Act("beta", "Finish Beta", 90, Importance.High, EnergyLevel.Medium, ["computer"], deadline: deadline),
            Act("gamma", "Finish Gamma", 90, Importance.High, EnergyLevel.Medium, ["computer"], deadline: deadline)
        };
        return new("Aggregate deadline pile-up",
            "Each Action fits alone, but do the forecast and conflict make the combined impossibility obvious?",
            ScenarioOperation.Forecast,
            Snapshot(At(Monday, 8, 0), 10, ForecastHorizon(days), actions));
    }

    private static Scenario FragmentedCapacity()
    {
        var day = Day(Monday,
            [Seg(Monday, 9, 0, 12, 0, EnergyLevel.High, "computer")],
            [At(Monday, 9, 45, 10, 15), At(Monday, 11, 0, 11, 30)]);
        var action = Act("deep", "Deep design pass", 75, Importance.High, EnergyLevel.High,
            ["computer"], deadline: Deadline(Monday, 12, 0));
        return new("Fragmented capacity",
            "Is total free time correctly rejected when no contiguous context-compatible window can hold one focused Action?",
            ScenarioOperation.Plan,
            Snapshot(At(Monday, 8, 0), 0, [day], [action]));
    }

    private static Scenario HistoricalMiss()
    {
        var day = Day(Monday, [Seg(Monday, 9, 0, 12, 0, EnergyLevel.Medium, "phone")], []);
        var action = Act("tax", "Submit tax correction", 45, Importance.High, EnergyLevel.Medium,
            ["phone"], deadline: Deadline(Monday.AddDays(-2), 17, 0));
        return new("Historical Missed Deadline",
            "Does a passed Deadline remain unchanged, visible as a conflict, and active rather than becoming generic overdue work?",
            ScenarioOperation.Plan,
            Snapshot(At(Monday, 8, 0), 15, [day], [action]));
    }

    private static Scenario OverrunReplan()
    {
        var day = Day(Monday,
            [Seg(Monday, 9, 0, 17, 0, EnergyLevel.Medium, "computer", "phone")],
            [At(Monday, 15, 0, 15, 30)]);
        var actions = new[]
        {
            Act("current", "Finish incident report", 90, Importance.High, EnergyLevel.High, ["computer"]),
            Act("due", "Call supplier", 60, Importance.Medium, EnergyLevel.Medium, ["phone"], deadline: Deadline(Monday, 17, 0)),
            Act("notes", "Clean up meeting notes", 60, Importance.Low, EnergyLevel.Low, ["computer"])
        };
        var confirmed = new ConfirmedDailyPlan(Monday,
        [
            new("current", 1, RemainingMinutes: 120, IsCurrent: true),
            new("notes", 2),
            new("due", 3)
        ]);
        return new("Current Action overrun",
            "Does replanning protect the Current Action, retain constrained work, suggest a specific deferral, and avoid mutating the Daily Plan?",
            ScenarioOperation.Replan,
            Snapshot(At(Monday, 13, 0), 10, [day], actions), confirmed, "Current Action overran by 30 minutes");
    }

    private static Scenario StableTie()
    {
        var day = Day(Monday, [Seg(Monday, 9, 0, 12, 0, EnergyLevel.Medium)], []);
        var actions = new[]
        {
            Act("zulu", "Zulu", 30, Importance.Medium, EnergyLevel.Medium, []),
            Act("alpha", "Alpha", 30, Importance.Medium, EnergyLevel.Medium, []),
            Act("mike", "Mike", 30, Importance.Medium, EnergyLevel.Medium, [])
        };
        return new("Stable equal-priority tie",
            "Press r: does reversed input still produce the same Action-id order and placements?",
            ScenarioOperation.Plan,
            Snapshot(At(Monday, 8, 0), 0, [day], actions));
    }

    private static Scenario OverlappingBusyPeriods()
    {
        var day = Day(Monday,
            [Seg(Monday, 9, 0, 13, 0, EnergyLevel.Medium, "computer")],
            [At(Monday, 10, 0, 11, 0), At(Monday, 10, 30, 11, 30)]);
        var action = Act("write", "Write brief", 90, Importance.High, EnergyLevel.Medium, ["computer"]);
        return new("Overlapping Busy Periods",
            "Are overlapping Busy Periods unioned to 90 minutes rather than double-counted as 120?",
            ScenarioOperation.Forecast,
            Snapshot(At(Monday, 8, 0), 0, ForecastHorizon([day]), [action]));
    }

    private static IReadOnlyList<PlanningDay> ForecastHorizon(IReadOnlyList<PlanningDay> initial)
    {
        var days = initial.OrderBy(day => day.Date).ToList();
        while (days.Count < DeterministicPlanner.ForecastHorizonDays)
        {
            var date = days[0].Date.AddDays(days.Count);
            days.Add(Day(date, [], []));
        }
        return days;
    }

    private static PlanningSnapshot Snapshot(DateTimeOffset now, int buffer, IReadOnlyList<PlanningDay> days, IReadOnlyList<PlanningAction> actions) =>
        new(now, "Europe/Berlin", buffer, days, actions);

    private static PlanningDay Day(DateOnly date, IReadOnlyList<CapacitySegment> availability, IReadOnlyList<TimeRange> busy) =>
        new(date, availability, busy);

    private static CapacitySegment Seg(DateOnly date, int startHour, int startMinute, int endHour, int endMinute, EnergyLevel energy, params string[] contexts) =>
        new(At(date, startHour, startMinute, endHour, endMinute), energy, contexts);

    private static PlanningAction Act(
        string id, string title, int? minutes, Importance importance, EnergyLevel energy,
        IReadOnlyList<string> contexts, DateTimeOffset? availableFrom = null, DateOnly? preferred = null,
        ActionDeadline? deadline = null, int neglect = 0, IReadOnlyList<string>? blockedBy = null) =>
        new(id, title, minutes, importance, energy, contexts, availableFrom, preferred, deadline, neglect, blockedBy);

    private static ActionDeadline Deadline(DateOnly date, int hour, int minute) =>
        new(At(date, hour, minute), DeadlineKind.ExactInstant);

    private static DateTimeOffset At(DateOnly date, int hour, int minute) =>
        new(date.ToDateTime(new TimeOnly(hour, minute)), Offset);

    private static TimeRange At(DateOnly date, int startHour, int startMinute, int endHour, int endMinute) =>
        new(At(date, startHour, startMinute), At(date, endHour, endMinute));
}
