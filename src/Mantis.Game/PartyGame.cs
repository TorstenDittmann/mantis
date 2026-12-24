using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Mantis.Core;

namespace Mantis.Game;

/// <summary>
/// Whether someone plays in a seat. An away player joined, but their controller is unplugged. Their commands are idle
/// until they pick up a control again, and only the game decides what waits for them.
/// </summary>
public enum SeatState { Empty, Playing, Away }

/// <summary>Who plays in each of the four seats of a <see cref="PartyGame"/>.</summary>
public readonly record struct PartySeats
{
    private readonly byte _bits;
    private PartySeats(int bits) => _bits = (byte)bits;

    /// <summary>The first players in their seats and the rest empty.</summary>
    public static PartySeats Of(int players)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(players, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(players, PartyCommand.MaxPlayers);
        var seats = new PartySeats();
        for (int i = 0; i < players; i++) seats = seats.With(i, SeatState.Playing);
        return seats;
    }

    public SeatState this[int player] => (SeatState)(_bits >> 2 * PartyCommand.Checked(player) & 3);

    public PartySeats With(int player, SeatState state)
    {
        if (state is < SeatState.Empty or > SeatState.Away) throw new ArgumentOutOfRangeException(nameof(state));
        int shift = 2 * PartyCommand.Checked(player);
        return new(_bits & ~(3 << shift) | (int)state << shift);
    }

    /// <summary>Seats that are not empty, including players who are away.</summary>
    public int Count
    {
        get
        {
            int count = 0;
            for (int i = 0; i < PartyCommand.MaxPlayers; i++)
                if (this[i] != SeatState.Empty) count++;
            return count;
        }
    }

    private static readonly string[] Names = ["empty", "playing", "away"];

    /// <summary>One name per seat, without the empty seats at the end.</summary>
    public JsonArray ToJson()
    {
        int last = PartyCommand.MaxPlayers;
        while (last > 0 && this[last - 1] == SeatState.Empty) last--;
        var list = new JsonArray();
        for (int i = 0; i < last; i++) list.Add((JsonNode)Names[(int)this[i]]);
        return list;
    }

    public static PartySeats Parse(JsonNode? node)
    {
        if (node is not JsonArray { Count: <= PartyCommand.MaxPlayers } list)
            throw new InvalidDataException($"Expected a list of at most {PartyCommand.MaxPlayers} seats.");
        var seats = new PartySeats();
        for (int i = 0; i < list.Count; i++)
        {
            string name = TraceData.Required<string>(list[i], "seats");
            int state = Array.IndexOf(Names, name);
            if (state < 0) throw new InvalidDataException($"Unknown seat '{name}'. Expected empty, playing or away.");
            seats = seats.With(i, (SeatState)state);
        }
        return seats;
    }
}

/// <summary>
/// One tick of input from everyone at the same screen: a <see cref="PlayerCommand"/> for each player, as an online game
/// also takes them, and who sits where if that changed. Players without input are neutral.
/// </summary>
public readonly record struct PartyCommand(
    PlayerCommand One = default, PlayerCommand Two = default, PlayerCommand Three = default, PlayerCommand Four = default)
{
    public const int MaxPlayers = 4;

    /// <summary>Everyone's seat from this tick on. Null leaves the seats as they are.</summary>
    public PartySeats? Seats { get; init; }

    internal static int Checked(int player) => (uint)player < MaxPlayers ? player
        : throw new ArgumentOutOfRangeException(nameof(player), player, $"Expected a player from 0 to {MaxPlayers - 1}.");

    public PlayerCommand this[int player] => Checked(player) switch { 0 => One, 1 => Two, 2 => Three, _ => Four };

    public PartyCommand With(int player, PlayerCommand command) => Checked(player) switch
    {
        0 => this with { One = command },
        1 => this with { Two = command },
        2 => this with { Three = command },
        _ => this with { Four = command }
    };

    public void Validate()
    {
        for (int i = 0; i < MaxPlayers; i++) this[i].Validate();
    }

    public JsonObject ToJson()
    {
        var data = new JsonObject();
        if (Seats is { } seats) data["seats"] = seats.ToJson();
        int last = MaxPlayers;
        while (last > 0 && this[last - 1] == default) last--;
        if (last == 0) return data;
        var players = new JsonArray();
        for (int i = 0; i < last; i++) players.Add((JsonNode)this[i].ToJson());
        data["players"] = players;
        return data;
    }

    /// <summary>Parse a replay input object, such as <c>{"seats":["playing","playing"],"players":[{},{"moveY":1}]}</c>.</summary>
    public static PartyCommand Parse(JsonNode? node)
    {
        if (node is not JsonObject input) throw new InvalidDataException("Expected an object with seats or players.");
        foreach (var pair in input)
            if (pair.Key is not ("seats" or "players"))
                throw new InvalidDataException($"Unknown field '{pair.Key}'. A game for several players expects seats and players.");
        var command = new PartyCommand();
        if (input.TryGetPropertyValue("players", out var value))
        {
            if (value is not JsonArray { Count: <= MaxPlayers } players)
                throw new InvalidDataException($"Expected a list of at most {MaxPlayers} players.");
            for (int i = 0; i < players.Count; i++) command = command.With(i, PlayerCommand.Parse(players[i]));
        }
        if (input.TryGetPropertyValue("seats", out var seats)) command = command with { Seats = PartySeats.Parse(seats) };
        return command;
    }
}

/// <summary>
/// A game for one to four players at the same screen. Each player has a seat with their own controller, bindings and
/// <see cref="PlayerCommand"/>, and can join, leave or lose their controller during play. One recording holds all of it.
/// Draw a view for each player with <see cref="Mantis.Rendering.Scene.Panes"/>. See docs/split-screen.md.
/// </summary>
public abstract class PartyGame(int eventCapacity = 32) : CommandGame(eventCapacity)
{
    /// <summary>The seats of this game, from 1 to 4.</summary>
    public virtual int MaxPlayers => PartyCommand.MaxPlayers;
    /// <summary>The players who sit down when the game resets. Others join during play.</summary>
    public virtual int StartingPlayers => 1;
    /// <summary>Whether hosts let another player take an empty seat now. An away player can always come back.</summary>
    public virtual bool CanJoin => true;
    /// <summary>Project defaults for one player's live controls, such as another half of the keyboard for the second.</summary>
    public virtual CommandBindings BindingsFor(int player) => Bindings;
    /// <summary>The player whose controller a <see cref="Game.RumbleFor"/> shakes. Null shakes everyone's.</summary>
    public virtual int? PlayerFor(GameEvent item) => null;
    /// <summary>The recording of all players. Seats and commands apply once, at their tick.</summary>
    public abstract Replay<PartyCommand> PartyReplay { get; }

    /// <summary>Who plays now. It changes only at the start of a tick or through <see cref="RemovePlayer"/>.</summary>
    public PartySeats Seats { get; internal set; }

    /// <summary>
    /// One tick, with a command for each of the <see cref="MaxPlayers"/> seats, as an online rule takes them. Commands
    /// of empty seats and of players who are away are idle.
    /// </summary>
    protected abstract void OnCommands(ReadOnlySpan<PlayerCommand> players);

    /// <summary>Someone joined, left, lost their controller or came back. Called before the tick's commands.</summary>
    protected virtual void OnSeat(int player, SeatState before, SeatState after) { }

    /// <summary>Free a player's seat, for example when they choose to leave. Call it from a tick.</summary>
    protected void RemovePlayer(int player) => Seats = Seats.With(player, SeatState.Empty);

    // One player can still play a party game through a host or tool that knows a single command.
    public sealed override Replay<PlayerCommand> CommandReplay { get; } = new([]);

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    protected sealed override void OnCommand(PlayerCommand command) => Apply(new(command));

    protected sealed override void BeforeReset() => Seats = PartySeats.Of(StartingPlayers);

    public bool StepParty(PartyCommand command)
    {
        command.Validate();
        return StepValidated(Normalize(command));
    }

    /// <summary>The same tick without what cannot matter: seats that stay as they are and input from nobody.</summary>
    internal PartyCommand Normalize(PartyCommand command)
    {
        var seats = command.Seats ?? Seats;
        for (int i = 0; i < PartyCommand.MaxPlayers; i++)
        {
            if (i >= MaxPlayers && seats[i] != SeatState.Empty)
                throw new InvalidDataException($"{Title} has {MaxPlayers} seats, so nobody can sit in seat {i + 1}.");
            if (seats[i] != SeatState.Playing && command[i] != default) command = command.With(i, default);
        }
        return seats == Seats ? command with { Seats = null } : command;
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    internal bool StepValidated(PartyCommand command)
    {
        if (!BeginTick()) return false;
        Apply(command);
        return true;
    }

    // Unoptimized so that OnCommands keeps its line in crash reports, as in Simulation.Step.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private void Apply(PartyCommand command)
    {
        if (command.Seats is { } seats && seats != Seats)
        {
            var before = Seats;
            Seats = seats;
            for (int i = 0; i < MaxPlayers; i++)
                if (before[i] != seats[i]) OnSeat(i, before[i], seats[i]);
        }
        Span<PlayerCommand> players = stackalloc PlayerCommand[MaxPlayers];
        for (int i = 0; i < players.Length; i++)
            if (Seats[i] == SeatState.Playing) players[i] = command[i];
        OnCommands(players);
    }
}
