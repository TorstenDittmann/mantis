using System.Text.Json.Nodes;

namespace Mantis.Game;

public enum RoomStatus
{
    /// <summary>The first connection has no answer yet.</summary>
    Connecting,
    Playing,
    /// <summary>The connection dropped. The room asks for its slot again.</summary>
    Reconnecting,
    /// <summary>The authority turned this player away for good. See <see cref="RoomInfo.Problem"/>.</summary>
    Refused,
    /// <summary>The authority could not be reached after several attempts.</summary>
    Lost,
    /// <summary>The game ended, or this player left.</summary>
    Left
}

/// <summary>What a host shows about an online game. Hash covers the newest state that the authority confirmed.</summary>
public readonly record struct RoomInfo(RoomStatus Status, int Slot, int Tick, int ConfirmedTick, int Joins,
    string Hash, string? Problem = null)
{
    public JsonObject ToJson() => new()
    {
        ["status"] = Status.ToString().ToLowerInvariant(), ["slot"] = Slot, ["tick"] = Tick,
        ["confirmedTick"] = ConfirmedTick, ["joins"] = Joins, ["hash"] = Hash, ["problem"] = Problem
    };
}

/// <summary>
/// A command game that can join an authority. A host calls Join once, before the session resets the game. Without
/// that call the game plays offline and never opens a connection, which is what replays, reviews and headless runs do.
/// </summary>
public interface IOnlineGame
{
    /// <summary>Connect with an invitation such as wss://play.example/room#ticket.</summary>
    void Join(string invitation);
    void Leave();
    /// <summary>Null while the game plays offline.</summary>
    RoomInfo? Room { get; }
    /// <summary>Why an authority could not send the current state to its players, or null. A playtest asks after made-up commands.</summary>
    string? Unsendable => null;
}
