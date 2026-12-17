using System.Diagnostics;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Mantis.Game;

namespace Mantis.Transport;

/// <summary>Use a unique build ID for each compatible set of rules, content and snapshot schema.</summary>
public sealed record TransportPolicy(Guid BuildId, int MaxSessions = 16, int AdmissionsPerSecond = 16,
    int RequestsPerSecond = 120, int MaxStateBytes = 16384, int HandshakeMs = 5000, int FrameMs = 10000,
    int MaxSessionSeconds = 3600)
{
    internal void Validate()
    {
        if (BuildId == Guid.Empty) throw new ArgumentException("A build ID is required.");
        if (MaxSessions is < 1 or > 128) throw new ArgumentOutOfRangeException(nameof(MaxSessions));
        if (AdmissionsPerSecond is < 1 or > 256) throw new ArgumentOutOfRangeException(nameof(AdmissionsPerSecond));
        if (RequestsPerSecond is < 1 or > 1024) throw new ArgumentOutOfRangeException(nameof(RequestsPerSecond));
        if (MaxStateBytes is < 1 or > 65536) throw new ArgumentOutOfRangeException(nameof(MaxStateBytes));
        if (HandshakeMs is < 100 or > 60000) throw new ArgumentOutOfRangeException(nameof(HandshakeMs));
        if (FrameMs is < 100 or > 60000) throw new ArgumentOutOfRangeException(nameof(FrameMs));
        if (MaxSessionSeconds is < 1 or > 86400) throw new ArgumentOutOfRangeException(nameof(MaxSessionSeconds));
    }
}

/// <summary>Slot assignment is a server decision. Only the SHA-256 leaf fingerprint is retained.</summary>
public readonly record struct ClientGrant(X509Certificate2 Certificate, int Slot);

/// <summary>Codecs must be thread-safe, validate all fields and reject unsupported formats.</summary>
public interface IStateCodec<T> where T : struct
{
    int Write(T state, Span<byte> target);
    bool TryRead(ReadOnlySpan<byte> payload, out T state);
}

public readonly record struct TransportReply<T>(CommandReceipt? Receipt, NetworkSnapshot<T> Snapshot) where T : struct;

internal static class MutualTls
{
    internal static readonly SslApplicationProtocol Protocol = new("mantis/1");

    // Short-lived identities from a private CA. Never fetch issuers or revocation URLs supplied by peers.
    private static X509ChainPolicy Chain(X509Certificate2 root, string usage) => new()
    {
        TrustMode = X509ChainTrustMode.CustomRootTrust,
        CustomTrustStore = { root },
        ApplicationPolicy = { new Oid(usage) },
        RevocationMode = X509RevocationMode.NoCheck,
        DisableCertificateDownloads = true
    };

    internal static SslServerAuthenticationOptions Server(X509Certificate2 identity, X509Certificate2 root) => new()
    {
        ServerCertificate = identity,
        ClientCertificateRequired = true,
        CertificateChainPolicy = Chain(root, "1.3.6.1.5.5.7.3.2"),
        ApplicationProtocols = [Protocol],
        EnabledSslProtocols = SslProtocols.Tls13,
        AllowRenegotiation = false,
        AllowTlsResume = false
    };

    internal static SslClientAuthenticationOptions Client(string name, X509Certificate2 identity, X509Certificate2 root) => new()
    {
        TargetHost = name,
        ClientCertificates = new X509CertificateCollection { identity },
        CertificateChainPolicy = Chain(root, "1.3.6.1.5.5.7.3.1"),
        ApplicationProtocols = [Protocol],
        EnabledSslProtocols = SslProtocols.Tls13,
        AllowRenegotiation = false,
        AllowTlsResume = false
    };

    internal static void Check(SslStream tls)
    {
        if (tls.NegotiatedApplicationProtocol != Protocol || !tls.IsMutuallyAuthenticated || !tls.IsEncrypted)
            throw new AuthenticationException("Mutual TLS with mantis/1 is required.");
    }

    internal static string Fingerprint(X509Certificate certificate) => certificate.GetCertHashString(HashAlgorithmName.SHA256);
}

// One owner per bucket. A slot's allowance survives socket reconnects.
internal sealed class TokenBucket(int rate)
{
    private double _tokens = rate;
    private long _at = Stopwatch.GetTimestamp();

    public bool Take()
    {
        long now = Stopwatch.GetTimestamp();
        _tokens = Math.Min(rate, _tokens + Stopwatch.GetElapsedTime(_at, now).TotalSeconds * rate);
        _at = now;
        if (_tokens < 1) return false;
        _tokens--;
        return true;
    }
}
