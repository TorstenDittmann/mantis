using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;

namespace Mantis.Headless;

/// <summary>
/// Play a few steps, such as walking to a place or pressing a button, and say what came of it. Each call goes on where a
/// recorded run ended, or branches off earlier. The result is an ordinary recording. See docs/agent-play.md.
/// </summary>
internal static class PlayCommand
{
    private const int Patience = 90, MaxEvents = 40, DefaultHold = 30, DefaultLimit = 600;
    private const string Usage = "Expected play --steps FILE|JSON [--from TRACE [--tick N]] [--seed N] [--object ID] [--save PATH] [--route FILE].";

    private sealed record Outcome(int From, string Ended, string? Reason, JsonObject? Details);

    public static int Run(string[] args, Game.Game game, TextWriter output)
    {
        string? steps = null, from = null, player = null, save = null, route = null;
        int? tick = null, seed = null;
        for (int i = 0; i < args.Length; i += 2)
        {
            if (i + 1 == args.Length) throw new ArgumentException($"Missing value for {args[i]}. {Usage}");
            int Number() => int.TryParse(args[i + 1], CultureInfo.InvariantCulture, out int n) ? n : throw new ArgumentException($"Expected integer for {args[i]}.");
            switch (args[i])
            {
                case "--steps": steps = args[i + 1]; break;
                case "--from": from = args[i + 1]; break;
                case "--object": player = args[i + 1]; break;
                case "--save": save = args[i + 1]; break;
                case "--route": route = args[i + 1]; break;
                case "--tick": tick = Number(); break;
                case "--seed": seed = Number(); break;
                default: throw new ArgumentException($"Unknown option '{args[i]}' with --steps. {Usage}");
            }
        }
        if (steps == null) throw new ArgumentException(Usage);
        if (game is PartyGame) throw new ArgumentException("Steps play a game for one player. Record several players with run --replay, see docs/split-screen.md.");
        if (from == null && tick != null) throw new ArgumentException("--tick needs the run in --from that has this tick.");
        if (from != null && seed != null) throw new ArgumentException("A run keeps its seed. Leave --seed out with --from.");
        var todo = Steps(steps, out int? stored);
        return new Player(game, player, from, tick, seed ?? (from == null ? stored : null) ?? 0).Play(todo, save, route, output);
    }

    private static JsonArray Steps(string source, out int? seed)
    {
        seed = null;
        string text = source.TrimStart().StartsWith('[') ? source : File.ReadAllText(source);
        JsonNode? node;
        try { node = JsonNode.Parse(text, documentOptions: new() { AllowDuplicateProperties = false, MaxDepth = 32 }); }
        catch (JsonException e) { throw new ArgumentException($"The steps are not valid JSON. {e.Message}"); }
        if (node is JsonObject)
        {
            var data = RecordedPlay.Parse(text);
            seed = data["seed"]!.GetValue<int>();
            node = data["steps"];
        }
        if (node is not JsonArray list || list.Count is < 1 or > 1000 || list.Any(s => s is not JsonObject))
            throw new ArgumentException("Expected 1 to 1000 steps, such as [{\"walkTo\":\"door\"},{\"press\":[\"interact\"]}].");
        return list;
    }

    private sealed class Player
    {
        private readonly Game.Game _game;
        private readonly GameSession _session;
        private readonly bool _commands;
        private readonly JsonArray _frames = [], _steps = [], _lengths = [];
        private readonly List<JsonNode> _inputs = [];
        private readonly List<(int Tick, GameEvent Event)> _events = [];
        private readonly string? _named;
        private readonly bool _changed;
        private PlayerButtons _held;
        private PlayView _view;
        private int _seen = -1;

        public Player(Game.Game game, string? named, string? from, int? tick, int seed)
        {
            (_game, _named, _commands) = (game, named, game is CommandGame);
            JsonObject? run = null;
            Func<int, JsonObject> frame = _ => throw new InvalidOperationException();
            if (from != null)
            {
                if (Directory.Exists(from))
                {
                    var archive = new TraceArchive(from);
                    (run, frame) = (archive.Summary, archive.Frame);
                }
                else
                {
                    run = TraceData.Parse(File.ReadAllText(from));
                    frame = t => run["frames"]![t]!.AsObject();
                }
                if (run["scenario"]!.GetValue<string>() != game.Title || run["format"]!.GetValue<string>() != TraceData.FormatFor(game))
                    throw new InvalidDataException($"The run is of another game. Expected '{game.Title}'.");
                seed = run["seed"]!.GetValue<int>();
            }
            // Nothing asks for the game's own recording here, which may not exist yet.
            _session = _commands ? new(game, seed, commands: new([])) : new(game, seed, new Replay<GameInput>([]));
            _session.ConfigureCheckpoints(maxCount: 0);
            _frames.Add((JsonNode)_session.Snapshot());
            if (run == null) return;

            int last = run["tick"]!.GetValue<int>(), end = tick ?? last;
            if (end < 0 || end > last) throw new ArgumentException($"--tick must be between 0 and {last}, the end of that run.");
            for (int t = 1; t <= end && !game.IsComplete; t++) Do(frame(t)["input"]!);
            _changed = !JsonNode.DeepEquals(_frames[^1], frame(game.Tick));
            _events.Clear();
            Remember(run["play"] as JsonObject, end);
        }

        // Keep the steps that led here, so that a saved run can be played again after the game has changed.
        private void Remember(JsonObject? play, int end)
        {
            int at = 0;
            if (play?["steps"] is JsonArray steps && play["lengths"] is JsonArray lengths && steps.Count == lengths.Count)
                for (int i = 0; i < steps.Count && at < end; i++)
                {
                    int length = lengths[i]!.GetValue<int>();
                    var step = steps[i]!.DeepClone().AsObject();
                    if (at + length > end) (length, step["ticks"]) = (end - at, end - at);
                    _steps.Add((JsonNode)step);
                    _lengths.Add(length);
                    at += length;
                }
            if (at >= end) return;
            // Somebody else recorded the rest.
            var raw = new JsonArray();
            for (int i = at; i < Math.Min(end, _inputs.Count);)
            {
                int first = i;
                while (++i < _inputs.Count && JsonNode.DeepEquals(_inputs[i], _inputs[first])) { }
                raw.Add(new JsonObject { ["ticks"] = i - first, ["input"] = _inputs[first].DeepClone() });
            }
            _steps.Add(new JsonObject { ["inputs"] = raw });
            _lengths.Add(end - at);
        }

        public int Play(JsonArray todo, string? save, string? route, TextWriter output)
        {
            int began = _game.Tick;
            var report = new JsonArray();
            string? stopped = null;
            for (int i = 0; i < todo.Count && stopped == null; i++)
            {
                var step = todo[i]!.AsObject();
                Outcome done;
                try { done = Take(step); }
                catch (ArgumentException e) { throw new ArgumentException($"Step {i + 1}: {e.Message}"); }
                _steps.Add(step.DeepClone());
                _lengths.Add(_game.Tick - done.From);
                var line = new JsonObject { ["step"] = i + 1, ["from"] = done.From, ["to"] = _game.Tick, ["ended"] = done.Ended };
                if (done.Reason != null) line["reason"] = done.Reason;
                foreach (var (key, value) in done.Details ?? []) line[key] = value?.DeepClone();
                report.Add((JsonNode)line);
                // The next step counts on this one.
                if (done.Ended is "blocked" or "completed" && i + 1 < todo.Count) stopped = $"Steps {i + 2} to {todo.Count} were not played, because step {i + 1} ended with {done.Ended}.";
            }

            var state = _game.State;
            var summary = new JsonObject
            {
                ["format"] = TraceData.FormatFor(_game), ["scenario"] = _game.Title, ["runId"] = Guid.NewGuid().ToString("N"),
                ["build"] = _game.Build, ["seed"] = _game.Seed, ["ticksPerSecond"] = Game.Game.TicksPerSecond, ["tick"] = _game.Tick,
                ["completed"] = _game.IsComplete, ["succeeded"] = _game.Succeeded, ["state"] = state,
                ["play"] = new JsonObject { ["steps"] = _steps, ["lengths"] = _lengths }, ["frames"] = _frames
            };
            if (save != null)
            {
                if (_game.Tick > TraceData.MaxTick) throw new ArgumentException($"A run ends at tick {TraceData.MaxTick} at the latest.");
                using var stream = new FileStream(save, FileMode.CreateNew, FileAccess.Write);
                using var json = new Utf8JsonWriter(stream);
                summary.WriteTo(json);
            }
            // A run that got stuck must not replace one that came to the end.
            bool stuck = report.Any(line => (string?)line!["ended"] == "blocked");
            if (route != null && !stuck) File.WriteAllText(route, RecordedPlay.Write(_game.Seed, _steps, _inputs, Idle));

            summary.Remove("play");
            summary.Remove("frames");
            summary.Remove("ticksPerSecond");
            summary["from"] = began;
            summary["player"] = Me(false);
            summary["steps"] = report;
            if (stopped != null) summary["notPlayed"] = stopped;
            if (route != null) summary["saved"] = !stuck;
            if (route != null && stuck) summary["notSaved"] = "A step was blocked, so the file was left as it was. Go on from a tick before that step.";
            // Footsteps must not push out the one hit that matters: leave out the oldest of the most frequent kind first.
            var shown = _events.ToList();
            while (shown.Count > MaxEvents)
            {
                string often = shown.CountBy(e => e.Event.Kind).MaxBy(k => k.Value).Key;
                shown.RemoveAt(shown.FindIndex(e => e.Event.Kind == often));
            }
            summary["events"] = new JsonArray([.. shown.Select(e =>
            {
                var item = TraceData.Event(e.Event);
                item.Insert(0, "tick", e.Tick);
                return (JsonNode)item;
            })]);
            if (shown.Count < _events.Count)
                summary["eventCounts"] = new JsonObject(_events.CountBy(e => e.Event.Kind).Select(k => KeyValuePair.Create(k.Key, (JsonNode?)k.Value)));
            if (_changed) summary["note"] = "The game has changed since the earlier run, so its inputs led to another state than before.";
            output.WriteLine(summary.ToJsonString());
            return 0;
        }

        private bool Idle(JsonNode input) => _commands ? PlayerCommand.Parse(input) == default : TraceData.Input(input) == GameInput.None;

        private bool Do(JsonNode input) => _commands ? Do(PlayerCommand.Parse(input)) : Did(_session.Step(TraceData.Input(input)));
        private bool Do(PlayerCommand command)
        {
            _held = command.Held;
            return Did(_session.StepCommand(command));
        }

        private bool Did(bool stepped)
        {
            if (!stepped) return false;
            var frame = _session.Snapshot();
            _inputs.Add(frame["input"]!);
            _frames.Add((JsonNode)frame);
            foreach (var item in _game.Events) _events.Add((_game.Tick, item));
            return true;
        }

        private Outcome Take(JsonObject step)
        {
            foreach (var (key, _) in step)
                if (key is not ("walkTo" or "lookAt" or "within" or "move" or "turn" or "hold" or "press" or "type" or "input" or "inputs" or "ticks" or "until"))
                    throw new ArgumentException($"Unknown field '{key}'. Use walkTo, lookAt, within, move, turn, hold, press, type, input, inputs, ticks and until.");
            int from = _game.Tick;
            if (_game.IsComplete) return new(from, "completed", "The game was already over.", null);
            string? until = step["until"] == null ? null : Text(step["until"], "until");
            int? ticks = null;
            if (step["ticks"] != null)
            {
                ticks = step["ticks"] is JsonValue n && n.TryGetValue(out int count) ? count : throw new ArgumentException("ticks is a whole number.");
                if (ticks < 1 || ticks > TraceData.MaxTick) throw new ArgumentException($"ticks is 1 to {TraceData.MaxTick}.");
            }
            if (step["inputs"] is { } raw) return Raw(step, raw, ticks);
            if (!_commands)
            {
                if (step.Any(p => p.Key is not ("input" or "ticks" or "until")))
                    throw new ArgumentException("This game knows only input: north, east, south, west, use or none, with ticks to repeat it and until for an event.");
                var simple = step["input"] == null ? GameInput.None : TraceData.Input(step["input"]);
                return Hold(from, ticks ?? (until != null ? DefaultLimit : 1), until, () => Did(_session.Step(simple)));
            }
            if (step["input"] != null) throw new ArgumentException("This game takes walkTo, lookAt, move, turn, hold and press instead of input.");

            var (moveX, moveY) = Pair(step["move"], "move");
            if (Math.Abs(moveX) > 1 || Math.Abs(moveY) > 1) throw new ArgumentException("move is [right, forward], each from -1 to 1.");
            var (right, up) = Pair(step["turn"], "turn");
            PlayerButtons hold = Buttons(step["hold"], "hold"), press = Buttons(step["press"], "press");
            if (step["type"] is { } typed)
            {
                if (step.Count > 1) throw new ArgumentException("type stands alone in its step.");
                foreach (var letter in Text(typed, "type").EnumerateRunes())
                    if (!Do(new PlayerCommand { Text = letter }) || _game.IsComplete) return new(from, "completed", null, null);
                return new(from, "time", null, null);
            }

            JsonNode? walk = step["walkTo"], aim = step["lookAt"];
            if (walk != null && step["move"] != null) throw new ArgumentException("Give walkTo or move, not both.");
            if (aim != null && step["turn"] != null) throw new ArgumentException("Give lookAt or turn, not both.");
            bool lasts = step["move"] != null || step["turn"] != null || hold != 0;
            int limit = ticks ?? (walk != null || aim != null || until != null ? DefaultLimit : lasts ? DefaultHold : 1);
            double lookX = right * Math.PI / 180 / limit, lookY = up * Math.PI / 180 / limit;
            int first = 0;
            PlayerCommand Command(double x, double y, double turnX, double turnY)
            {
                var down = hold | (first++ == 0 ? press : 0);
                // The same press twice in a row is two presses.
                var fresh = down & ~_held | (first == 1 ? press : 0);
                return new(x, y, Math.Round(turnX, 5), Math.Round(turnY, 5), 0, down, fresh, _held & ~down);
            }
            if (walk == null && aim == null) return Hold(from, limit, until, () => Do(Command(moveX, moveY, lookX, lookY)));
            float? within = step["within"] is JsonValue w && w.TryGetValue(out double reach) ? (float)reach : null;
            if (step["within"] != null && !(within > 0 && within < 1e6)) throw new ArgumentException("within is a distance above 0.");
            return Go(from, limit, until, walk, aim, within, moveX, moveY, lookX, lookY, Command);
        }

        private Outcome Raw(JsonObject step, JsonNode raw, int? ticks)
        {
            if (step.Any(p => p.Key is not ("inputs" or "ticks")) || raw is not JsonArray list) throw new ArgumentException("inputs is a list of {\"ticks\":3,\"input\":...} and stands alone in its step.");
            int from = _game.Tick;
            foreach (var item in list)
            {
                int times = item is JsonObject && item["ticks"] is JsonValue n && n.TryGetValue(out int count) ? count : 1;
                if (item?["input"] is not { } input) throw new ArgumentException("Each of inputs needs an input.");
                for (int i = 0; i < times; i++)
                {
                    if (ticks is { } most && _game.Tick - from >= most) return new(from, "time", null, null);
                    if (!Do(input) || _game.IsComplete) return new(from, "completed", null, null);
                }
            }
            return new(from, "time", null, null);
        }

        private Outcome Hold(int from, int limit, string? until, Func<bool> next)
        {
            for (int i = 0; i < limit; i++)
            {
                if (!next()) break;
                if (Happened(until)) return new(from, "event", null, null);
                if (_game.IsComplete) return new(from, "completed", null, null);
            }
            return until != null ? new(from, "blocked", $"No event {until} in {limit} ticks.", null) : new(from, "time", null, null);
        }

        private bool Happened(string? kind)
        {
            foreach (var item in _game.Events)
                if (item.Kind == kind) return true;
            return false;
        }

        // Walk and look like a person: compare the picture with the goal in every tick and correct.
        private Outcome Go(int from, int limit, string? until, JsonNode? walk, JsonNode? aim, float? asked,
            double moveX, double moveY, double lookX, double lookY, Func<double, double, double, double, PlayerCommand> command)
        {
            string? me = walk == null ? null : Me(true);
            Vector3? start = null, before = null;
            // A flat game may count in pixels. Two ticks of its way are close enough unless the step says more.
            float within = asked ?? .5f;
            float best = float.MaxValue, bestAim = float.MaxValue, distance = 0, off = 0;
            float side = 1, tilt = 1, lastYaw = 0, lastPitch = 0;
            int closer = 0, nearer = 0, awayYaw = 0, awayPitch = 0;
            for (int i = 0; ; i++)
            {
                bool there = walk == null, aimed = aim == null;
                if (_seen < 0 || aim != null || _game.Tick - _seen >= 5 || i == 0) (_view, _seen) = (PlayView.Of(_game), _game.Tick);
                var state = walk != null || aim is JsonValue ? _game.State : null;
                if (walk != null)
                {
                    var at = PlayView.Place(state![me!], _view.Flat, out bool myHeight) ?? throw new ArgumentException($"\"{me}\" has no position in State any more.");
                    start ??= at;
                    if (asked == null && _view.Flat && before is { } was) within = MathF.Max(within, 2 * MathF.Abs(at.X - was.X));
                    before = at;
                    var way = Goal(walk, state, "walkTo", out bool height) - at;
                    bool level = !height || !myHeight;
                    if (level) way.Y = 0;
                    // Up is a smaller y in a flat picture.
                    float rise = _view.Flat ? -way.Y : way.Y;
                    if (!_view.Flat) way.Y = 0;
                    distance = way.Length();
                    there = distance <= within;
                    if (distance < best - .02f) (best, closer) = (distance, i);
                    bool below = _view.Flat && MathF.Abs(way.X) <= within;
                    if (!there && i - closer >= (below ? Patience / 3 : Patience))
                    {
                        bool still = i >= Patience && Vector3.Distance(at, start.Value) < .05f;
                        return new(from, "blocked", still ? $"{me} did not move. A menu may be open, or the game takes no movement now."
                            : below ? $"{me} is {(rise > 0 ? "below" : "above")} the goal. Jump, climb or take another way. A goal with only x ignores the height."
                            : $"{me} came no closer for {Patience} ticks. Something is in the way: walk around it in several steps, or jump.", Details(at, distance, rise));
                    }
                    if (there && aimed) return new(from, "arrived", null, Details(at, distance, rise));
                    (moveX, moveY) = there ? default : _view.Stick(way, within);
                    if (i >= limit) return new(from, "blocked", $"Not there after {limit} ticks. Give more ticks if it is still on its way.", Details(at, distance, rise));
                }
                if (aim != null)
                {
                    if (_view.Flat || _view.Eye == default) throw new ArgumentException("lookAt needs a camera with perspective. This picture is flat.");
                    var (yaw, pitch) = _view.Turn(Goal(aim, state, "lookAt", out _));
                    // Some players and some games turn the other way.
                    if (i > 0) (awayYaw, awayPitch) = (MathF.Abs(yaw) > MathF.Abs(lastYaw) + 1e-4f ? awayYaw + 1 : 0, MathF.Abs(pitch) > MathF.Abs(lastPitch) + 1e-4f ? awayPitch + 1 : 0);
                    if (awayYaw == 8) (side, awayYaw) = (-side, 0);
                    if (awayPitch == 8) (tilt, awayPitch) = (-tilt, 0);
                    (lastYaw, lastPitch) = (yaw, pitch);
                    off = MathF.Max(MathF.Abs(yaw), MathF.Abs(pitch));
                    aimed = off < .02f;
                    if (off < bestAim - .002f) (bestAim, nearer) = (off, i);
                    lookX = Math.Round(Math.Clamp(yaw * .2f, -.12f, .12f), 3) * side;
                    lookY = Math.Round(Math.Clamp(pitch * .2f, -.12f, .12f), 3) * tilt;
                    if (walk == null)
                    {
                        var details = new JsonObject { ["degreesOff"] = Math.Round(off * 180 / Math.PI, 1) };
                        if (aimed) return new(from, "arrived", null, details);
                        if (i - nearer >= Patience || i >= limit) return new(from, "blocked", "The camera does not turn to it. A menu may be open, or the camera has limits.", details);
                    }
                }
                if (!Do(command(moveX, moveY, lookX, lookY))) return new(from, "completed", null, null);
                if (Happened(until)) return new(from, "event", null, null);
                if (_game.IsComplete) return new(from, "completed", null, null);
            }

            static JsonObject Details(Vector3 at, float distance, float rise)
            {
                var details = new JsonObject
                {
                    ["at"] = new JsonArray(Math.Round(at.X, 2), Math.Round(at.Y, 2), Math.Round(at.Z, 2)), ["distance"] = Math.Round(distance, 2)
                };
                if (MathF.Abs(rise) > .5f) details["goalIsHigherBy"] = Math.Round(rise, 2);
                return details;
            }
        }

        // An object of State keeps its place while it moves. A point stands still.
        private Vector3 Goal(JsonNode goal, JsonObject? state, string field, out bool height)
        {
            if (goal is JsonValue name && name.TryGetValue(out string? id))
                return PlayView.Place(state![id], _view.Flat, out height) ?? throw new ArgumentException($"State has no object \"{id}\" with a position. It has {Placed(state)}.");
            return PlayView.Place(goal, _view.Flat, out height)
                ?? throw new ArgumentException($"{field} is the ID of an object in State, or a point such as {(_view.Flat ? "{\"x\":120}" : "{\"x\":4,\"y\":0,\"z\":-7}")}.");
        }

        private string Placed(JsonObject state)
        {
            string[] ids = [.. state.Where(p => PlayView.Place(p.Value, _view.Flat, out _) != null).Select(p => p.Key)];
            return ids.Length == 0 ? "none" : string.Join(", ", ids.Take(20)) + (ids.Length > 20 ? $" and {ids.Length - 20} more" : "");
        }

        /// <summary>The object that the player moves.</summary>
        private string? Me(bool needed)
        {
            var state = _game.State;
            if (_named != null) return PlayView.Place(state[_named], _view.Flat, out _) != null ? _named
                : needed ? throw new ArgumentException($"State has no object \"{_named}\" with a position. It has {Placed(state)}.") : null;
            string[] placed = [.. state.Where(p => PlayView.Place(p.Value, _view.Flat, out _) != null).Select(p => p.Key)];
            string? known = PlaytestRun.Names.Select(n => placed.FirstOrDefault(p => p.Equals(n, StringComparison.OrdinalIgnoreCase))).FirstOrDefault(p => p != null);
            return known ?? (placed.Length == 1 ? placed[0] : needed
                ? throw new ArgumentException($"Say which object of State the player moves, with object (--object). It has {Placed(state)}.") : null);
        }

        private static string Text(JsonNode? node, string field) => node is JsonValue value && value.TryGetValue(out string? text) && text.Length > 0
            ? text : throw new ArgumentException($"{field} is a text.");

        private static (double, double) Pair(JsonNode? node, string field)
        {
            if (node == null) return default;
            if (node is JsonArray { Count: 2 } list && list.All(v => v?.GetValueKind() == JsonValueKind.Number))
                return (double.Parse(list[0]!.ToJsonString(), CultureInfo.InvariantCulture), double.Parse(list[1]!.ToJsonString(), CultureInfo.InvariantCulture));
            throw new ArgumentException(field == "turn" ? "turn is [right, up] in degrees, over all ticks of the step." : "move is [right, forward], each from -1 to 1.");
        }

        private static PlayerButtons Buttons(JsonNode? node, string field)
        {
            if (node == null) return 0;
            // One button may stand without a list.
            var list = node is JsonValue ? new JsonArray(node.DeepClone()) : node.DeepClone();
            try { return PlayerCommand.Parse(new JsonObject { ["held"] = list }).Held; }
            catch (InvalidDataException)
            {
                throw new ArgumentException($"{field} is a list of buttons: {string.Join(", ", Enum.GetNames<PlayerButtons>().Skip(1).Select(n => n.ToLowerInvariant()))}.");
            }
        }
    }
}
