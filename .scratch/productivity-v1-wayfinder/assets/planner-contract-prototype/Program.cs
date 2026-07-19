using PlannerContractPrototype;

var planner = new DeterministicPlanner();
var originals = Scenarios.All();

if (args.Contains("--all", StringComparer.Ordinal))
{
    for (var index = 0; index < originals.Count; index++)
    {
        Render(originals[index], index, originals.Count, planner, clear: false);
        Console.WriteLine();
    }
    return;
}

var currentIndex = 0;
var current = originals[currentIndex];
var showDetails = false;
while (true)
{
    Render(current, currentIndex, originals.Count, planner, clear: true, showDetails);
    var key = Console.ReadKey(intercept: true).KeyChar;
    if (key is 'q' or 'Q') break;
    if (key is 'n' or 'N')
    {
        currentIndex = (currentIndex + 1) % originals.Count;
        current = originals[currentIndex];
    }
    else if (key is 'p' or 'P')
    {
        currentIndex = (currentIndex - 1 + originals.Count) % originals.Count;
        current = originals[currentIndex];
    }
    else if (key is 'b' or 'B')
    {
        var originalBuffer = originals[currentIndex].Snapshot.CapacityBufferPercent;
        current = Scenarios.WithBuffer(current, current.Snapshot.CapacityBufferPercent == 0 ? originalBuffer : 0);
    }
    else if (key is 'r' or 'R') current = Scenarios.ReverseActions(current);
    else if (key is 'd' or 'D') showDetails = !showDetails;
    else if (key == '+') current = Scenarios.AddWork(current, 30);
    else if (key == '0') current = originals[currentIndex];
}

static void Render(Scenario scenario, int index, int count, IDeterministicPlanner planner, bool clear, bool showDetails = false)
{
    if (clear) Console.Clear();
    Console.WriteLine($"\u001b[1mPLANNER CONTRACT — THROWAWAY PROTOTYPE\u001b[0m   scenario {index + 1}/{count}");
    Console.WriteLine($"\u001b[1m{scenario.Name}\u001b[0m");
    Console.WriteLine($"\u001b[2mProbe: {scenario.Probe}\u001b[0m");
    Console.WriteLine();
    Console.WriteLine("\u001b[1mINPUT SNAPSHOT\u001b[0m");
    Console.WriteLine($"  operation={scenario.Operation}  now={scenario.Snapshot.PlanningInstant:ddd HH:mm zzz}  zone={scenario.Snapshot.PlanningTimeZone}  buffer={scenario.Snapshot.CapacityBufferPercent}%");
    var visibleDays = scenario.Snapshot.Horizon
        .Where(day => day.Availability.Count > 0 || day.BusyPeriods.Count > 0)
        .OrderBy(day => day.Date)
        .ToList();
    foreach (var day in visibleDays)
    {
        var windows = string.Join(", ", day.Availability.Select(segment => $"{segment.Range.Start:HH:mm}-{segment.Range.End:HH:mm}/{segment.Energy}"));
        var busy = day.BusyPeriods.Count == 0 ? "none" : string.Join(",", day.BusyPeriods.Select(period => $"{period.Start:HH:mm}-{period.End:HH:mm}"));
        Console.WriteLine($"  {day.Date:ddd dd}: availability {windows}; Busy Periods {busy}");
    }
    foreach (var action in scenario.Snapshot.Actions)
    {
        var contexts = action.RequiredExecutionContexts.Count == 0 ? "any" : string.Join('+', action.RequiredExecutionContexts);
        var deadline = action.Deadline is null ? "—" : action.Deadline.DueAt.ToString("ddd HH:mm");
        var preferred = action.PreferredDay?.ToString("ddd") ?? "—";
        var blocked = action.Blockers.Count == 0 ? "" : $" blocked={string.Join('+', action.Blockers)}";
        Console.WriteLine($"  {action.Id,-10} {action.EstimatedMinutes?.ToString() ?? "?",3}m {action.Importance}/{action.EnergyDemand} ctx={contexts} deadline={deadline} preferred={preferred} neglect={action.NeglectCount}{blocked}");
    }

    Console.WriteLine();
    Console.WriteLine("\u001b[1mOUTPUT\u001b[0m");
    switch (scenario.Operation)
    {
        case ScenarioOperation.Plan:
            RenderPlan(planner.ProposeDay(scenario.Snapshot, scenario.Snapshot.Horizon[0].Date), showDetails);
            break;
        case ScenarioOperation.Replan:
            RenderReplan(planner.ProposeReplan(scenario.Snapshot, scenario.ConfirmedPlan!, scenario.Trigger!), showDetails);
            break;
        case ScenarioOperation.Forecast:
            RenderForecast(planner.Forecast(scenario.Snapshot), showDetails);
            break;
    }

    if (clear)
    {
        Console.WriteLine();
        Console.WriteLine("[n] next  [p] previous  [d] details  [b] buffer  [r] reverse input  [+] add 30m  [0] reset  [q] quit");
    }
}

static void RenderPlan(PlanProposal result, bool details)
{
    PrintCapacity(result.Capacity);
    Console.WriteLine("  proposal (selection order):");
    foreach (var action in result.Proposed)
    {
        Console.WriteLine($"    + {action.ActionId,-10} {Slot(action.ActionSlot)}  {Codes(action.Reasons)}");
        if (details) PrintExplanations(action.Reasons);
    }
    foreach (var action in result.Omitted)
        Console.WriteLine($"    - {action.ActionId,-10} {action.Reason.Code}: {action.Reason.Summary}");
    PrintConflicts(result.Conflicts, details);
}

static void RenderReplan(ReplanProposal result, bool details)
{
    Console.WriteLine($"  trigger: {result.Trigger}");
    PrintCapacity(result.RemainingCapacity);
    foreach (var action in result.Retain)
    {
        Console.WriteLine($"    keep  {action.ActionId,-10} {Slot(action.ActionSlot)}  {Codes(action.Reasons)}");
        if (details) PrintExplanations(action.Reasons);
    }
    foreach (var action in result.SuggestDeferring)
        Console.WriteLine($"    defer {action.ActionId,-10} {action.Reason.Code}: {action.Reason.Summary}");
    PrintConflicts(result.Conflicts, details);
    Console.WriteLine($"  rule: {result.ConfirmationRule}");
}

static void RenderForecast(CapacityForecast result, bool details)
{
    foreach (var day in result.Days)
        Console.WriteLine($"  {day.Date:ddd dd}: projected={day.ProjectedMinutes}m / usable={day.Capacity.UsableMinutes}m pressure={day.Pressure} (gross={day.Capacity.GrossMinutes}, busy={day.Capacity.BusyMinutes}, buffer={day.Capacity.BufferMinutes})");
    foreach (var item in result.Unplaced)
        Console.WriteLine($"    unplaced {item.Evidence.GetValueOrDefault("actionId", "?")}: {item.Code} — {item.Summary}");
    PrintConflicts(result.Conflicts, details);
}

static void PrintCapacity(CapacityTotals capacity) =>
    Console.WriteLine($"  capacity: gross={capacity.GrossMinutes}m busy={capacity.BusyMinutes}m buffer={capacity.BufferMinutes}m usable={capacity.UsableMinutes}m");

static void PrintConflicts(IReadOnlyList<CapacityConflict> conflicts, bool details)
{
    if (conflicts.Count == 0) Console.WriteLine("  conflicts: none");
    foreach (var conflict in conflicts)
    {
        Console.WriteLine($"  ! {conflict.Code}: {conflict.Summary} [{string.Join(',', conflict.ActionIds)}]");
        if (details && conflict.Evidence.Count > 0)
            Console.WriteLine($"      evidence: {string.Join(", ", conflict.Evidence.Select(pair => $"{pair.Key}={pair.Value}"))}");
    }
}

static void PrintExplanations(IReadOnlyList<Explanation> explanations)
{
    foreach (var explanation in explanations)
    {
        var evidence = explanation.Evidence.Count == 0
            ? ""
            : $" ({string.Join(", ", explanation.Evidence.Select(pair => $"{pair.Key}={pair.Value}"))})";
        Console.WriteLine($"        {explanation.Code}: {explanation.Summary}{evidence}");
    }
}

static string Slot(TimeRange? range) => range is null ? "no slot    " : $"{range.Start:HH:mm}-{range.End:HH:mm}";
static string Codes(IReadOnlyList<Explanation> reasons) => string.Join(',', reasons.Select(reason => reason.Code));
