using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

namespace Mantis.TestSupport;

/// <summary>
/// A TCP relay on loopback that behaves like a long, lossy line. Bytes arrive after a delay with jitter and in order.
/// TCP resends a lost packet, so the application sees a loss as a pause: everything behind it waits as well.
/// </summary>
public sealed class SlowLink : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly IPEndPoint _target;
    private readonly int _delay, _jitter, _resend;
    private readonly double _loss;
    private readonly Random _random;
    private readonly List<TcpClient> _open = [];
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _run;
    private int _lost, _accepted;

    /// <param name="delay">Milliseconds one way.</param>
    /// <param name="loss">Share of the chunks that are lost once and arrive <paramref name="resend"/> ms later.</param>
    public SlowLink(IPEndPoint target, int delay, int jitter = 0, double loss = 0, int resend = 200, int seed = 1)
    {
        (_target, _delay, _jitter, _loss, _resend, _random) = (target, delay, jitter, loss, resend, new Random(seed));
        _listener.Start();
        _run = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
    public int Lost => Volatile.Read(ref _lost);
    public int Accepted => Volatile.Read(ref _accepted);

    /// <summary>Break every open connection without a goodbye. New ones still work.</summary>
    public void Cut()
    {
        lock (_open)
        {
            foreach (var client in _open)
            {
                try { client.LingerState = new(true, 0); }
                catch (Exception e) when (e is SocketException or ObjectDisposedException or NullReferenceException) { }
                client.Dispose();
            }
            _open.Clear();
        }
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
            {
                var near = await _listener.AcceptTcpClientAsync(_stop.Token);
                Interlocked.Increment(ref _accepted);
                var far = new TcpClient { NoDelay = true };
                near.NoDelay = true;
                await far.ConnectAsync(_target, _stop.Token);
                lock (_open) _open.AddRange([near, far]);
                _ = Relay(near, far);
                _ = Relay(far, near);
            }
        }
        catch (OperationCanceledException) { }
    }

    private async Task Relay(TcpClient from, TcpClient to)
    {
        var line = Channel.CreateUnbounded<(DateTime At, byte[] Bytes)>();
        var write = Write();
        try
        {
            var source = from.GetStream();
            var buffer = new byte[16384];
            for (int size; (size = await source.ReadAsync(buffer, _stop.Token)) > 0;)
            {
                double wait;
                lock (_random)
                {
                    wait = _delay + _random.NextDouble() * _jitter;
                    if (_random.NextDouble() < _loss) { wait += _resend; _lost++; }
                }
                line.Writer.TryWrite((DateTime.UtcNow.AddMilliseconds(wait), buffer[..size]));
            }
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException or InvalidOperationException) { }
        line.Writer.TryComplete();
        await write;

        async Task Write()
        {
            try
            {
                var target = to.GetStream();
                await foreach (var (at, bytes) in line.Reader.ReadAllAsync(_stop.Token))
                {
                    var left = at - DateTime.UtcNow;
                    if (left > TimeSpan.Zero) await Task.Delay(left, _stop.Token);
                    await target.WriteAsync(bytes, _stop.Token);
                }
                to.Client.Shutdown(SocketShutdown.Send);
            }
            catch (Exception e) when (e is IOException or SocketException or OperationCanceledException or ObjectDisposedException or InvalidOperationException) { }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        _listener.Stop();
        await _run.ContinueWith(_ => { });
        Cut();
    }
}
