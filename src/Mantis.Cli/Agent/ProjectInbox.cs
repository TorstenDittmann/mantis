using System.Collections.Concurrent;
using System.Text.Json.Nodes;

namespace Mantis.Cli;

/// <summary>Keep reading cancellation notifications while one worker processes project calls in order.</summary>
internal sealed class ProjectInbox : IDisposable
{
    private readonly BlockingCollection<Action> _queue = new(64);
    private readonly Dictionary<object, CancellationTokenSource> _pending = [];
    private readonly Task _worker;

    public ProjectInbox()
    {
        _worker = Task.Factory.StartNew(() =>
        {
            foreach (var action in _queue.GetConsumingEnumerable()) action();
        }, TaskCreationOptions.LongRunning);
    }

    // A string request ID "7" must never cancel numeric request 7.
    private static object? Key(JsonNode? id) => id is not JsonValue value ? null
        : value.TryGetValue<string>(out var text) ? text
        : value.TryGetValue<long>(out long number) ? number : null;

    public void Submit(JsonNode? message, Action<JsonNode?, CancellationToken> dispatch,
        Action<JsonNode?, int, string> reject)
    {
        var request = message as JsonObject;
        var id = request?["id"];
        object? key = null;
        if (request?["jsonrpc"] is JsonValue version && version.TryGetValue<string>(out var protocol) &&
            protocol == "2.0" && request["method"] is JsonValue method && method.TryGetValue<string>(out var name))
        {
            if (name == "notifications/cancelled" && !request.ContainsKey("id"))
            {
                if (request["params"] is JsonObject args && Key(args["requestId"]) is { } target)
                    lock (_pending)
                        if (_pending.TryGetValue(target, out var pending)) pending.Cancel();
                return;
            }
            if (name == "tools/call") key = Key(id);
        }

        CancellationTokenSource? source = null;
        if (key != null)
        {
            lock (_pending)
            {
                if (_pending.ContainsKey(key))
                {
                    reject(id, -32600, "Duplicate in-flight request ID");
                    return;
                }
                _pending.Add(key, source = new());
            }
        }

        void Release()
        {
            if (key == null) return;
            lock (_pending) _pending.Remove(key);
            source!.Dispose();
        }

        if (_queue.TryAdd(() =>
        {
            try
            {
                if (source?.IsCancellationRequested != true) dispatch(message, source?.Token ?? default);
            }
            catch (OperationCanceledException) when (source?.IsCancellationRequested == true)
            {
                // MCP cancellation is a notification. Drop the cancelled response.
            }
            finally { Release(); }
        })) return;
        Release();
        if (id != null) reject(id, -32001, "Project request queue is full");
    }

    public void Dispose()
    {
        _queue.CompleteAdding();
        _worker.GetAwaiter().GetResult();
        _queue.Dispose();
    }
}
