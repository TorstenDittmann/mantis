using System.Buffers.Text;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace Mantis.Transport;

/// <summary>
/// Where a player joins and the ticket that admits them, written as wss://play.example/room#ticket. A ticket is 32
/// random bytes and works like a password for one slot, so send each player their own over a private channel. In a page
/// address the invitation belongs behind the #, which browsers never send to a server.
/// </summary>
public sealed class Invitation
{
    public const int TicketSize = 32;

    public Invitation(Uri address, string ticket)
    {
        ArgumentNullException.ThrowIfNull(address);
        // Unencrypted sockets only reach this machine, for development and for a TLS proxy beside the authority.
        if (!address.IsAbsoluteUri || address.Scheme != "wss" && !(address.Scheme == "ws" && address.IsLoopback) ||
            address.UserInfo.Length != 0)
            throw new FormatException("An invitation needs a wss:// address. Only this machine can use ws://.");
        if (!TryDecode(ticket, out _)) throw new FormatException("The invitation has no valid ticket.");
        Address = new UriBuilder(address) { Fragment = "" }.Uri;
        Ticket = ticket;
    }

    public Uri Address { get; }
    public string Ticket { get; }
    /// <summary>The text to give to the player. It contains the ticket.</summary>
    public string Link => $"{Address.AbsoluteUri}#{Ticket}";

    public static Invitation Parse(string link)
    {
        int split = link.IndexOf('#');
        if (split < 0 || !Uri.TryCreate(link[..split], UriKind.Absolute, out var address))
            throw new FormatException("Expected an invitation such as wss://play.example/room#ticket.");
        return new(address, link[(split + 1)..]);
    }

    /// <summary>A new ticket from the system's secure random source.</summary>
    public static string NewTicket() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TicketSize));

    /// <summary>The address without the ticket, so a log never holds one by accident.</summary>
    public override string ToString() => Address.AbsoluteUri;

    internal static bool TryDecode(string? ticket, [NotNullWhen(true)] out byte[]? secret)
    {
        secret = new byte[TicketSize];
        // 43 characters are exactly 32 bytes without padding.
        if (ticket is { Length: 43 } && Base64Url.TryDecodeFromChars(ticket, secret, out int size) && size == TicketSize)
            return true;
        secret = null;
        return false;
    }
}

/// <summary>Slot assignment is a server decision. The authority keeps only the ticket's SHA-256 hash.</summary>
public readonly record struct TicketGrant(string Ticket, int Slot);
