using System.Buffers.Binary;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Mantis.Game;
using Mantis.Transport;

// Test peer for deliberately malformed requests. Even the probe verifies the server name and CA.
internal static class Probe
{
    public static async Task Run(IPEndPoint endpoint, X509Certificate2 root, X509Certificate2? client,
        TransportPolicy policy, string scenario, string serverName = "localhost")
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = timeout.Token;
        using var socket = new TcpClient(AddressFamily.InterNetwork) { NoDelay = true };
        await socket.ConnectAsync(endpoint, token);
        using var tls = new SslStream(socket.GetStream());
        await tls.AuthenticateAsClientAsync(new()
        {
            TargetHost = serverName, AllowTlsResume = false, AllowRenegotiation = false,
            ApplicationProtocols = [new SslApplicationProtocol(scenario == "alpn" ? "other/1" : "mantis/1")],
            EnabledSslProtocols = SslProtocols.Tls13,
            ClientCertificates = client == null ? null : new X509CertificateCollection { client },
            CertificateChainPolicy = new X509ChainPolicy
            {
                TrustMode = X509ChainTrustMode.CustomRootTrust, CustomTrustStore = { root },
                RevocationMode = X509RevocationMode.NoCheck, DisableCertificateDownloads = true
            }
        }, token);
        byte[] hello = new byte[22];
        "MTS1"u8.CopyTo(hello);
        hello[4] = scenario == "version" ? (byte)255 : NetworkCommand.Version;
        hello[5] = 60;
        policy.BuildId.TryWriteBytes(hello.AsSpan(6), bigEndian: true, out _);
        await tls.WriteAsync(hello, token);
        byte[] reply = new byte[29 + sizeof(int)];
        await tls.ReadExactlyAsync(reply, token);
        if (scenario is "anonymous" or "alpn" or "version")
            throw new InvalidOperationException($"Unexpected welcome for {scenario}.");

        var peer = new NetworkPeer(reply[5], new Guid(reply.AsSpan(13, 16), bigEndian: true));
        if (scenario == "flood")
        {
            // Send several polls at once, then a command. The rate limit must close before the command.
            byte[] batch = new byte[4 * 5 + NetworkCommand.Size];
            BinaryPrimitives.WriteInt32LittleEndian(batch.AsSpan(16), NetworkCommand.Size);
            new NetworkCommand(peer, 1, new(MoveX: 1)).Write(batch.AsSpan(20));
            await tls.WriteAsync(batch, token);
        }
        else
        {
            byte[] request = new byte[4 + NetworkCommand.Size];
            BinaryPrimitives.WriteInt32LittleEndian(request, NetworkCommand.Size);
            new NetworkCommand(peer, 1, new(MoveX: 1)).Write(request.AsSpan(4));
            BinaryPrimitives.WriteDoubleLittleEndian(request.AsSpan(4 + 32), double.NaN);
            await tls.WriteAsync(request, token);
            await tls.ReadExactlyAsync(reply, token);
            if (reply[4] != (byte)CommandReceipt.Invalid)
                throw new InvalidOperationException("Non-finite movement was not rejected.");
            BinaryPrimitives.WriteInt32LittleEndian(request, int.MaxValue);
            await tls.WriteAsync(request.AsMemory(0, 4), token);
        }
        // Wait for rejection, allowing the first poll reply to arrive before the close.
        try
        {
            while (await tls.ReadAsync(reply, token) != 0) { }
        }
        catch (IOException) { }
    }
}
