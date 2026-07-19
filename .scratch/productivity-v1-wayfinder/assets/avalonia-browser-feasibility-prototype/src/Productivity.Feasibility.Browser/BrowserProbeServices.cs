using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace Productivity.Feasibility.Browser;

internal sealed class BrowserProbeServices : IProbeServices
{
    public Task<string?> LoadSnapshotAsync() => BrowserInterop.LoadSnapshotAsync();
    public Task<double> SaveSnapshotAsync(string json) => BrowserInterop.SaveSnapshotAsync(json);
    public Task<double> MarkUsableAsync() => BrowserInterop.MarkUsableAsync();
    public Task<string> InspectCapabilitiesAsync() => BrowserInterop.InspectCapabilitiesAsync();
    public Task<string> MeasureFramesAsync() => BrowserInterop.MeasureFramesAsync();
    public Task<string> MeasureTransferAndMemoryAsync() => BrowserInterop.MeasureTransferAndMemoryAsync();
    public Task<string> ShowManualChecklistAsync() => BrowserInterop.ShowManualChecklistAsync();
    public Task<string> ShowNotificationAsync() => BrowserInterop.ShowNotificationAsync();
    public Task<string> ActivateUpdateAsync() => BrowserInterop.ActivateUpdateAsync();

    public async Task<string> RunSignalRProbeAsync(Action<string> reportProgress)
    {
        var endpoint = new Uri(new Uri(BrowserInterop.GetOrigin()), "/probeHub");
        await using var connection = new HubConnectionBuilder()
            .WithUrl(endpoint)
            .WithAutomaticReconnect([TimeSpan.Zero, TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(1)])
            .AddJsonProtocol(options =>
                options.PayloadSerializerOptions.TypeInfoResolverChain.Insert(0, SignalRJsonContext.Default))
            .Build();

        var reconnected = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Reconnecting += _ =>
        {
            reportProgress("Transport dropped; SignalR is reconnecting…");
            return Task.CompletedTask;
        };
        connection.Reconnected += _ =>
        {
            reconnected.TrySetResult(true);
            return Task.CompletedTask;
        };

        reportProgress("Testing explicit initial-connect retry…");
        await StartWithRetryAsync(connection, reportProgress);

        var operationId = $"local-{Guid.NewGuid():N}";
        var first = await connection.InvokeAsync<SyncProbeOperation>("Append", operationId, "offline capture");
        var duplicate = await connection.InvokeAsync<SyncProbeOperation>("Append", operationId, "offline capture");
        if (duplicate.Cursor != first.Cursor)
        {
            throw new InvalidOperationException("Duplicate operation was not idempotent.");
        }

        reportProgress($"Cursor {first.Cursor} acknowledged; forcing a transport loss with one unseen operation…");
        try
        {
            await connection.InvokeAsync("AbortAfterAppend", $"remote-{Guid.NewGuid():N}", "missed while disconnected");
        }
        catch
        {
            // The forced abort is expected to interrupt this invocation.
        }

        await reconnected.Task.WaitAsync(TimeSpan.FromSeconds(15));
        var caughtUp = await connection.InvokeAsync<SyncProbeOperation[]>("FetchAfter", first.Cursor);
        if (caughtUp.Length != 1 || caughtUp[0].Payload != "missed while disconnected")
        {
            throw new InvalidOperationException($"Expected one caught-up operation; received {caughtUp.Length}.");
        }

        return $"PASS · SignalR reconnected, duplicate {operationId} remained at cursor {first.Cursor}, and cursor catch-up recovered operation {caughtUp[0].Cursor}.";
    }

    private static async Task StartWithRetryAsync(HubConnection connection, Action<string> reportProgress)
    {
        Exception? last = null;
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            try
            {
                await connection.StartAsync();
                reportProgress($"Connected on initial-connect attempt {attempt}.");
                return;
            }
            catch (Exception exception)
            {
                last = exception;
                reportProgress($"Initial-connect attempt {attempt} failed; retrying…");
                await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt));
            }
        }

        throw new InvalidOperationException("Initial connection retry budget exhausted.", last);
    }
}
