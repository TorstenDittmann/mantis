using System.Buffers.Binary;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using Mantis.Game;

namespace Mantis.Transport;

/// <summary>One request in flight. Start a new connection and prediction after any interrupted exchange.</summary>
public sealed class TlsPlayer<T> : IDisposable where T : struct
{
    private readonly TcpClient _socket;
    private readonly SslStream _tls;
    private readonly IStateCodec<T> _codec;
    private readonly byte[] _request = new byte[Frames.Request];
    private readonly byte[] _reply;
    private readonly int _timeout;
    private int _busy, _disposed, _last;

    private TlsPlayer(TcpClient socket, SslStream tls, TransportPolicy policy, IStateCodec<T> codec)
    {
        _socket = socket;
        _tls = tls;
        _codec = codec;
        _reply = new byte[Frames.Header + policy.MaxStateBytes];
        _timeout = policy.FrameMs;
    }

    public NetworkSnapshot<T> Initial { get; private set; }

    public static async Task<TlsPlayer<T>> ConnectAsync(IPEndPoint endpoint, string serverName, TransportPolicy policy,
        X509Certificate2 identity, X509Certificate2 trustedRoot, IStateCodec<T> codec, CancellationToken cancellation = default)
    {
        policy.Validate();
        ArgumentException.ThrowIfNullOrWhiteSpace(serverName);
        ArgumentNullException.ThrowIfNull(codec);
        if (!identity.HasPrivateKey) throw new ArgumentException("The client identity needs its private key.");
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(policy.HandshakeMs);
        var socket = new TcpClient(endpoint.AddressFamily) { NoDelay = true };
        SslStream? tls = null;
        try
        {
            await socket.ConnectAsync(endpoint, limit.Token).ConfigureAwait(false);
            tls = new SslStream(socket.GetStream());
            await tls.AuthenticateAsClientAsync(MutualTls.Client(serverName, identity, trustedRoot), limit.Token)
                .ConfigureAwait(false);
            MutualTls.Check(tls);
            await tls.WriteAsync(Frames.Hello(policy.BuildId), limit.Token).ConfigureAwait(false);
            var client = new TlsPlayer<T>(socket, tls, policy, codec);
            var welcome = await Frames.ReadAsync(tls, codec, client._reply, limit.Token).ConfigureAwait(false);
            if (welcome.Receipt != null) throw new InvalidDataException("Expected a welcome snapshot.");
            client.Initial = welcome.Snapshot;
            client._last = welcome.Snapshot.Tick;
            return client;
        }
        catch
        {
            tls?.Dispose();
            socket.Dispose();
            throw;
        }
    }

    /// <summary>A null command polls state. An accepted command is queued, not necessarily simulated yet.</summary>
    public async ValueTask<TransportReply<T>> ExchangeAsync(NetworkCommand? command = null,
        CancellationToken cancellation = default)
    {
        ObjectDisposedException.ThrowIf(_disposed != 0, this);
        if (Interlocked.Exchange(ref _busy, 1) != 0)
            throw new InvalidOperationException("Await the previous exchange before starting another.");
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            limit.CancelAfter(_timeout);
            int size = command.HasValue ? NetworkCommand.Size : 0;
            BinaryPrimitives.WriteInt32LittleEndian(_request, size);
            command?.Write(_request.AsSpan(4, size));
            await _tls.WriteAsync(_request.AsMemory(0, 4 + size), limit.Token).ConfigureAwait(false);
            var reply = await Frames.ReadAsync(_tls, _codec, _reply, limit.Token).ConfigureAwait(false);
            var frame = reply.Snapshot;
            if (reply.Receipt.HasValue != command.HasValue || frame.Peer != Initial.Peer ||
                frame.Slots != Initial.Slots || frame.Window != Initial.Window || frame.Tick < _last)
                throw new InvalidDataException("Unexpected authority snapshot.");
            _last = frame.Tick;
            return reply;
        }
        catch
        {
            Dispose();
            throw;
        }
        finally { Volatile.Write(ref _busy, 0); }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _tls.Dispose();
        _socket.Dispose();
    }
}
