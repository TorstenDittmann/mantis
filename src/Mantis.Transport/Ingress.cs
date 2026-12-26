using System.Net;
using System.Net.Sockets;

namespace Mantis.Transport;

/// <summary>
/// Accept loop shared by the authorities. It bounds concurrent sockets, including unfinished handshakes, and
/// admissions per second. Excess connections close before any TLS work.
/// </summary>
internal sealed class Ingress
{
    private readonly TransportPolicy _policy;
    private readonly Func<TcpClient, Task> _serve;
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _shutdown = new();
    private long _full, _throttled;
    private int _disposed;

    internal Ingress(IPEndPoint bind, TransportPolicy policy, Func<TcpClient, Task> serve)
    {
        _policy = policy;
        _serve = serve;
        _listener = new(bind);
        _listener.Start(policy.MaxSessions);
        EndPoint = (IPEndPoint)_listener.LocalEndpoint;
        Shutdown = _shutdown.Token;
    }

    internal IPEndPoint EndPoint { get; }
    internal CancellationToken Shutdown { get; }
    internal Task Completion { get; private set; } = Task.CompletedTask;
    internal long Full => Interlocked.Read(ref _full);
    internal long Throttled => Interlocked.Read(ref _throttled);
    internal bool Disposed => _disposed != 0;

    /// <summary>Call once the owner can serve.</summary>
    internal void Start() => Completion = AcceptAsync();

    private async Task AcceptAsync()
    {
        var tasks = new Task[_policy.MaxSessions];
        Array.Fill(tasks, Task.CompletedTask);
        var admissions = new TokenBucket(_policy.AdmissionsPerSecond);
        try
        {
            while (!Shutdown.IsCancellationRequested)
            {
                var socket = await _listener.AcceptTcpClientAsync(Shutdown).ConfigureAwait(false);
                int free = Array.FindIndex(tasks, task => task.IsCompleted);
                if (free < 0 || !admissions.Take())
                {
                    if (free < 0) Interlocked.Increment(ref _full);
                    else Interlocked.Increment(ref _throttled);
                    socket.Dispose();
                    continue;
                }
                if (tasks[free].IsFaulted)
                {
                    socket.Dispose();
                    await tasks[free].ConfigureAwait(false);
                }
                tasks[free] = _serve(socket);
            }
        }
        catch (OperationCanceledException) when (Shutdown.IsCancellationRequested) { }
        // Windows can report the canceled wait as an aborted one.
        catch (SocketException e) when (e.SocketErrorCode == SocketError.OperationAborted && Shutdown.IsCancellationRequested) { }
        finally
        {
            _shutdown.Cancel();
            _listener.Stop();
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }
    }

    internal async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            await Completion.ConfigureAwait(false);
            return;
        }
        _shutdown.Cancel();
        try { await Completion.ConfigureAwait(false); }
        finally { _shutdown.Dispose(); }
    }
}
