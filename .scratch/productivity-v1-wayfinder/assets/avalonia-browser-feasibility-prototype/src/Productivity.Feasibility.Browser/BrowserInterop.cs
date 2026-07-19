using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace Productivity.Feasibility.Browser;

[SupportedOSPlatform("browser")]
internal static partial class BrowserInterop
{
    [JSImport("loadSnapshot", "ProbeInterop")]
    internal static partial Task<string?> LoadSnapshotAsync();

    [JSImport("saveSnapshot", "ProbeInterop")]
    internal static partial Task<double> SaveSnapshotAsync(string json);

    [JSImport("markUsable", "ProbeInterop")]
    internal static partial Task<double> MarkUsableAsync();

    [JSImport("inspectCapabilities", "ProbeInterop")]
    internal static partial Task<string> InspectCapabilitiesAsync();

    [JSImport("measureFrames", "ProbeInterop")]
    internal static partial Task<string> MeasureFramesAsync();

    [JSImport("measureTransferAndMemory", "ProbeInterop")]
    internal static partial Task<string> MeasureTransferAndMemoryAsync();

    [JSImport("showManualChecklist", "ProbeInterop")]
    internal static partial Task<string> ShowManualChecklistAsync();

    [JSImport("showTestNotification", "ProbeInterop")]
    internal static partial Task<string> ShowNotificationAsync();

    [JSImport("activateUpdate", "ProbeInterop")]
    internal static partial Task<string> ActivateUpdateAsync();

    [JSImport("getOrigin", "ProbeInterop")]
    internal static partial string GetOrigin();
}
