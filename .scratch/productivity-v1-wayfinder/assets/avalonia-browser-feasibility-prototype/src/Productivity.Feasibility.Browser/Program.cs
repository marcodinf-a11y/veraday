using System.Runtime.InteropServices.JavaScript;
using Avalonia;
using Avalonia.Browser;
using Productivity.Feasibility;
using Productivity.Feasibility.Browser;

internal sealed partial class Program
{
    private static async Task Main(string[] args)
    {
        await JSHost.ImportAsync("ProbeInterop", "../probe.js");
        ProbeServices.Current = new BrowserProbeServices();
        await BuildAvaloniaApp().StartBrowserAppAsync("out");
    }

    private static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>();
}
