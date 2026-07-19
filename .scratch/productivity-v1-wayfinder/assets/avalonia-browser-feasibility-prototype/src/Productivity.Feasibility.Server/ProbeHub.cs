using Microsoft.AspNetCore.SignalR;

namespace Productivity.Feasibility.Server;

public sealed class ProbeHub : Hub
{
    private static readonly Lock Gate = new();
    private static readonly List<SyncProbeOperation> Operations = [];
    private static readonly Dictionary<string, SyncProbeOperation> ById = [];

    public SyncProbeOperation Append(string operationId, string payload)
    {
        lock (Gate)
        {
            if (ById.TryGetValue(operationId, out var existing))
            {
                return existing;
            }

            var operation = new SyncProbeOperation(Operations.Count + 1, operationId, payload);
            Operations.Add(operation);
            ById.Add(operationId, operation);
            return operation;
        }
    }

    public SyncProbeOperation[] FetchAfter(long cursor)
    {
        lock (Gate)
        {
            return Operations.Where(operation => operation.Cursor > cursor).ToArray();
        }
    }

    public void AbortAfterAppend(string operationId, string payload)
    {
        Append(operationId, payload);
        Context.Abort();
    }
}
