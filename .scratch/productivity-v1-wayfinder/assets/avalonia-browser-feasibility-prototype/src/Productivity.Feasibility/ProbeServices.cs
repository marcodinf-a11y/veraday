namespace Productivity.Feasibility;

public interface IProbeServices
{
    Task<string?> LoadSnapshotAsync();
    Task<double> SaveSnapshotAsync(string json);
    Task<double> MarkUsableAsync();
    Task<string> InspectCapabilitiesAsync();
    Task<string> MeasureFramesAsync();
    Task<string> MeasureTransferAndMemoryAsync();
    Task<string> ShowManualChecklistAsync();
    Task<string> ShowNotificationAsync();
    Task<string> ActivateUpdateAsync();
    Task<string> RunSignalRProbeAsync(Action<string> reportProgress);
}

public static class ProbeServices
{
    public static IProbeServices Current { get; set; } = new MissingProbeServices();

    private sealed class MissingProbeServices : IProbeServices
    {
        private static Task<T> Missing<T>() =>
            Task.FromException<T>(new InvalidOperationException("Browser probe services were not initialized."));

        public Task<string?> LoadSnapshotAsync() => Missing<string?>();
        public Task<double> SaveSnapshotAsync(string json) => Missing<double>();
        public Task<double> MarkUsableAsync() => Missing<double>();
        public Task<string> InspectCapabilitiesAsync() => Missing<string>();
        public Task<string> MeasureFramesAsync() => Missing<string>();
        public Task<string> MeasureTransferAndMemoryAsync() => Missing<string>();
        public Task<string> ShowManualChecklistAsync() => Missing<string>();
        public Task<string> ShowNotificationAsync() => Missing<string>();
        public Task<string> ActivateUpdateAsync() => Missing<string>();
        public Task<string> RunSignalRProbeAsync(Action<string> reportProgress) => Missing<string>();
    }
}

public sealed record SyncProbeOperation(long Cursor, string OperationId, string Payload);
