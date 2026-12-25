using System.Security.Cryptography;
using System.Text;

namespace Mantis.Transport;

/// <summary>
/// The server half of the WebSocket opening handshake in RFC 6455. It reads one bounded GET request, answers it and
/// leaves the stream at the first frame. .NET's WebSocket does the framing.
/// </summary>
internal static class WebHandshake
{
    internal const string Protocol = "mantis.1";
    private const int MaxRequest = 8192;

    internal enum Result { Accepted, Malformed, ForbiddenOrigin }

    /// <summary>Answers one upgrade request. <paramref name="refused"/> runs before the peer hears of a refusal.</summary>
    internal static async Task<Result> AcceptAsync(Stream stream, IReadOnlySet<string> origins, Action<Result> refused, CancellationToken token)
    {
        var buffer = new byte[MaxRequest];
        int count = 0, end;
        while ((end = buffer.AsSpan(0, count).IndexOf("\r\n\r\n"u8)) < 0)
        {
            int read = count == buffer.Length ? 0 : await stream.ReadAsync(buffer.AsMemory(count), token).ConfigureAwait(false);
            if (read == 0)
            {
                refused(Result.Malformed);
                if (count == buffer.Length)
                {
                    await RefuseAsync(stream, "431 Request Header Fields Too Large", token).ConfigureAwait(false);
                    // Closing with unread bytes resets the connection, and Windows then drops the answer at the client.
                    using var rest = CancellationTokenSource.CreateLinkedTokenSource(token);
                    rest.CancelAfter(250);
                    try { await stream.ReadAsync(buffer, rest.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
                }
                return Result.Malformed;
            }
            count += read;
        }
        // A client must wait for the answer before it sends frames, so nothing may follow the request.
        if (end + 4 != count || Parse(Encoding.Latin1.GetString(buffer, 0, end)) is not { } headers ||
            !headers.TryGetValue("host", out var host) || host.Length == 0 ||
            !Lists(headers, "connection", "upgrade") || !Lists(headers, "upgrade", "websocket") ||
            !Lists(headers, "sec-websocket-version", "13") || !Lists(headers, "sec-websocket-protocol", Protocol) ||
            !headers.TryGetValue("sec-websocket-key", out var key) || !IsNonce(key))
        {
            refused(Result.Malformed);
            await RefuseAsync(stream, "400 Bad Request", token).ConfigureAwait(false);
            return Result.Malformed;
        }
        // Browsers always name the page's origin and pages cannot change it. Native clients send none.
        // This keeps other sites from using a player's browser. The ticket is what admits a player.
        if (headers.TryGetValue("origin", out var origin) && !origins.Contains(origin))
        {
            refused(Result.ForbiddenOrigin);
            await RefuseAsync(stream, "403 Forbidden", token).ConfigureAwait(false);
            return Result.ForbiddenOrigin;
        }
        // The protocol fixes SHA-1 here. It proves that the server speaks WebSocket and protects nothing.
        string accept = Convert.ToBase64String(SHA1.HashData(
            Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
        await stream.WriteAsync(Encoding.ASCII.GetBytes(
            "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n" +
            $"Sec-WebSocket-Accept: {accept}\r\nSec-WebSocket-Protocol: {Protocol}\r\n\r\n"), token).ConfigureAwait(false);
        return Result.Accepted;
    }

    private static ValueTask RefuseAsync(Stream stream, string status, CancellationToken token) =>
        stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nConnection: close\r\nContent-Length: 0\r\n\r\n"), token);

    /// <summary>Lowercase names with trimmed values, or null. Repeated and folded headers are refused.</summary>
    private static Dictionary<string, string>? Parse(string request)
    {
        var lines = request.Split("\r\n");
        var start = lines[0].Split(' ');
        if (start is not ["GET", ['/', ..], "HTTP/1.1"]) return null;
        var headers = new Dictionary<string, string>();
        foreach (string line in lines.AsSpan(1))
        {
            int colon = line.IndexOf(':');
            if (colon < 1 || line.AsSpan(0, colon).ContainsAny(" \t\r\n") ||
                !headers.TryAdd(line[..colon].ToLowerInvariant(), line[(colon + 1)..].Trim(' ', '\t'))) return null;
        }
        return headers;
    }

    private static bool Lists(Dictionary<string, string> headers, string name, string value) =>
        headers.TryGetValue(name, out var list) &&
        list.Split(',', StringSplitOptions.TrimEntries).Contains(value, StringComparer.OrdinalIgnoreCase);

    private static bool IsNonce(string key)
    {
        Span<byte> nonce = stackalloc byte[18];
        return key.Length == 24 && Convert.TryFromBase64String(key, nonce, out int size) && size == 16;
    }
}
