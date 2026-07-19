using System.Text.Json.Serialization;

namespace Productivity.Feasibility.Browser;

[JsonSerializable(typeof(SyncProbeOperation))]
[JsonSerializable(typeof(SyncProbeOperation[]))]
internal sealed partial class SignalRJsonContext : JsonSerializerContext;
