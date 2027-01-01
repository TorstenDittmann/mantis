using System.Numerics;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>Watches where the player goes and when something happens. It reads only the inputs, the events and State.</summary>
internal sealed class PlaytestRun(bool cinematic)
{
    /// <summary>How often State is read.</summary>
    public const int Stride = 15;
    private const int StuckSamples = 4 * Game.TicksPerSecond / Stride, QuietTicks = 20 * Game.TicksPerSecond;
    /// <summary>What games call the object that the player moves, the most telling name first.</summary>
    internal static readonly string[] Names = ["player", "hero", "you", "me", "captain", "character", "avatar", "walker", "pilot", "driver", "car", "ship", "boat"];

    private sealed class Track
    {
        public readonly List<(int Sample, Vector3 At)> Points = [];
    }

    private readonly Dictionary<string, Track> _tracks = [];
    private readonly List<(int Tick, bool Moving)> _samples = [];
    private readonly List<(int From, int To, bool Changed)> _quiet = [];
    private int _pushed, _seen, _lastEvent, _events, _refused, _refusedFrom;
    private string? _state, _quietState;

    /// <summary>Record a tick after it ran. Moving is whether the player asked to go somewhere.</summary>
    public void Tick(int tick, bool moving, bool step, ReadOnlySpan<GameEvent> events, Func<JsonObject> state, List<PlaytestFault> faults)
    {
        _seen++;
        if (moving) _pushed++;
        if (events.Length > 0)
        {
            _events += events.Length;
            Quiet(tick);
            _lastEvent = tick;
        }
        bool sample = tick % Stride == 0;
        if (!sample && !(step && moving)) return;
        var now = state();
        // A game that moves in steps changes at once or not at all.
        if (step && moving)
        {
            string text = now.ToJsonString();
            if (text != _state) _refused = 0;
            else if (_refused++ == 0) _refusedFrom = tick;
            if (_refused == 6)
                faults.Add(new("playerStuck", PlaytestFault.Fault, _refusedFrom, "Six moves in a row changed nothing in State.",
                    "Look at the picture of this tick. Either the way is blocked or the replay no longer fits the level.",
                    new() { ["moves"] = _refused }, tick));
            _state = text;
        }
        else if (step) _state = now.ToJsonString();
        if (!sample) return;
        if (_events == 0 || tick - _lastEvent >= Stride) _quietState ??= now.ToJsonString();
        foreach (var (id, value) in now)
            if (value is JsonObject item && Position(item) is { } at)
            {
                if (!_tracks.TryGetValue(id, out var track))
                {
                    if (_tracks.Count >= 64) continue;
                    _tracks[id] = track = new();
                }
                track.Points.Add((_samples.Count, at));
            }
        _samples.Add((tick, _pushed >= .8 * _seen));
        _pushed = _seen = 0;
        _latest = now;
    }

    private JsonObject? _latest;

    private void Quiet(int tick)
    {
        if (tick - _lastEvent >= QuietTicks)
            _quiet.Add((_lastEvent, tick, _quietState == null || _latest == null || _latest.ToJsonString() != _quietState));
        _quietState = null;
    }

    public JsonObject Finish(int last, List<PlaytestFault> faults)
    {
        Quiet(last);
        if (!cinematic && _quiet.Count > 0)
        {
            var longest = _quiet.MaxBy(q => q.To - q.From);
            faults.Add(new("nothingHappens", PlaytestFault.Note, longest.From,
                $"No event for {(longest.To - longest.From) / Game.TicksPerSecond} seconds. The player may be bored or lost there."
                    + (longest.Changed ? "" : " State did not change either."),
                "Give the stretch a goal, a danger or something to find, shorten it, or emit events for what happens in it.",
                new() { ["stretches"] = _quiet.Count, ["stateChanged"] = longest.Changed, ["events"] = _events }, longest.To));
        }
        string? player = Player();
        if (player != null) Stuck(player, faults);
        return new() { ["events"] = _events, ["player"] = player, ["movingSeconds"] = _samples.Count(s => s.Moving) * Stride / Game.TicksPerSecond };
    }

    // The object that moves when the player asks it to. A telling name decides, then the inputs.
    private string? Player()
    {
        foreach (string name in Names)
            foreach (var (id, track) in _tracks)
                if (id.Equals(name, StringComparison.OrdinalIgnoreCase) && Travels(track)) return id;
        string? best = null;
        double most = .5;
        foreach (var (id, track) in _tracks)
        {
            int with = 0, moved = 0, idle = 0, drifted = 0;
            for (int i = 1; i < track.Points.Count; i++)
            {
                bool changed = Vector3.Distance(track.Points[i].At, track.Points[i - 1].At) > .01f;
                if (_samples[track.Points[i].Sample].Moving) { with++; if (changed) moved++; }
                else { idle++; if (changed) drifted++; }
            }
            if (with < 4) continue;
            double score = (double)moved / with - (idle == 0 ? 0 : (double)drifted / idle);
            if (score > most) (most, best) = (score, id);
        }
        return best;
    }

    private static bool Travels(Track track) => track.Points.Count > 1 && track.Points.Exists(p => Vector3.Distance(p.At, track.Points[0].At) > .5f);

    private void Stuck(string id, List<PlaytestFault> faults)
    {
        var points = _tracks[id].Points;
        // What this player covers in a quarter of a second while free to go.
        var steps = new List<float>();
        for (int i = 1; i < points.Count; i++)
            if (_samples[points[i].Sample].Moving && Vector3.Distance(points[i].At, points[i - 1].At) is > .01f and var step) steps.Add(step);
        if (steps.Count < 4) return;
        steps.Sort();
        float usual = steps[steps.Count / 2] * StuckSamples;
        var found = new List<(int From, int To)>();
        for (int start = 0; start + StuckSamples < points.Count; start++)
        {
            int end = start;
            // Everything the player reaches stays within a twentieth of the usual way.
            while (end + 1 < points.Count && _samples[points[end + 1].Sample].Moving
                && Vector3.Distance(points[end + 1].At, points[start].At) < .05f * usual) end++;
            if (end - start < StuckSamples) continue;
            found.Add((start, end));
            start = end;
        }
        if (found.Count == 0) return;
        var (from, to) = found.MaxBy(f => f.To - f.From);
        var at = points[from].At;
        int first = _samples[points[from].Sample].Tick, last = _samples[points[to].Sample].Tick;
        faults.Add(new("playerStuck", PlaytestFault.Fault, first,
            $"\"{id}\" stays in one place for {(last - first) / Game.TicksPerSecond} seconds while the inputs keep moving it.",
            "Capture this tick with draw set to colliders to see what blocks the way.",
            new()
            {
                ["object"] = id, ["position"] = PlaytestFault.List([PlaytestFault.Round(at.X), PlaytestFault.Round(at.Y), PlaytestFault.Round(at.Z)]),
                ["times"] = found.Count
            }, last));
    }

    /// <summary>The position an object of State reports, as x, y and z or as a list of two or three numbers.</summary>
    internal static Vector3? Position(JsonObject item)
    {
        if (Axes(item) is { } own) return own;
        foreach (string name in (string[])["at", "position", "pos", "feet", "location"])
            if (item[name] is { } value && Read(value) is { } at) return at;
        return null;

        static Vector3? Read(JsonNode value) => value switch
        {
            JsonObject inner => Axes(inner),
            JsonArray { Count: 2 or 3 } list when list.All(v => Number(v) != null) =>
                new(Number(list[0])!.Value, Number(list[1])!.Value, list.Count == 3 ? Number(list[2])!.Value : 0),
            _ => null
        };
        static Vector3? Axes(JsonObject item) => Number(item["x"]) is { } x && (Number(item["y"]) ?? Number(item["z"])) != null
            ? new(x, Number(item["y"]) ?? 0, Number(item["z"]) ?? 0) : null;
    }

    private static float? Number(JsonNode? node)
    {
        if (node is not JsonValue value) return null;
        if (value.TryGetValue(out double d)) return (float)d;
        if (value.TryGetValue(out float f)) return f;
        if (value.TryGetValue(out int i)) return i;
        if (value.TryGetValue(out long l)) return l;
        return value.TryGetValue(out decimal m) ? (float)m : null;
    }

    /// <summary>Whether the last tick's input asked the player to go somewhere, and whether the game moves in steps.</summary>
    public static (bool Moving, bool Step) Wants(GameSession session)
    {
        static bool Moves(PlayerCommand c) => Math.Abs(c.MoveX) + Math.Abs(c.MoveY) > .3;
        return session.Game switch
        {
            PartyGame => (Moves(session.LastParty.One), false),
            CommandGame => (Moves(session.LastCommand), false),
            _ => (session.LastInput is GameInput.North or GameInput.East or GameInput.South or GameInput.West, true)
        };
    }
}
