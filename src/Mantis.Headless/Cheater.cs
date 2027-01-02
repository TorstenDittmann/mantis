using System.Diagnostics;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;

namespace Mantis.Headless;

/// <summary>
/// Somebody who does not use the game's own controls but sends commands that no hand can make: a button pressed on every
/// tick, a lever pulled from across the level, numbers at the edge of what a server accepts. Each trick starts at some tick of
/// the recording and is compared with what an honest player gets from the same tick, so only the advantage counts.
/// Every command passes the checks of <see cref="NetworkAuthority{TState}"/>. What it gains, the game's rules let through.
/// </summary>
internal sealed class Cheater
{
    private const int Window = 2 * Game.Game.TicksPerSecond, Moments = 6, Aftermath = 20;
    /// <summary>A trick has to bring this many times of what the fastest honest player gets, and this much more.</summary>
    private const double Advantage = 1.6, Margin = 4;
    /// <summary>Ticks between two presses of a fast finger, from 10 in a second down. A rule may accept any of these rhythms best.</summary>
    private static readonly int[] Rhythms = [6, 7, 8, 9, 10, 11];
    private const PlayerButtons Reaching = PlayerButtons.Interact | PlayerButtons.Use;
    // These open pages. Nobody loses by that, and a recording that pauses would stop the honest player but not the cheater.
    private const PlayerButtons Pages = PlayerButtons.Pause | PlayerButtons.Inventory;
    private static readonly PlayerButtons[] Buttons = [.. Enum.GetValues<PlayerButtons>().Where(b => b != 0 && (b & Pages) == 0)];

    private delegate PlayerCommand Trick(int i, PlayerCommand recorded);

    private sealed class Outcome(int moment)
    {
        public readonly int Moment = moment;
        /// <summary>How often each kind of event happened and each kind of object appeared.</summary>
        public readonly Dictionary<string, int> Effects = [];
        public readonly List<GameEvent> Events = [];
        public readonly List<JsonNode> Inputs = [];
        public double Travel;
        public PlayerGoal? Goal;
        public bool Complete;
    }

    private readonly Game.Game _game;
    private readonly GameSession _session;
    private readonly List<PlaytestFault> _faults;
    private readonly string? _files;
    private readonly TimeSpan _patience;
    private readonly Stopwatch _clock = new();
    private readonly HashSet<string> _broken = [];
    // The recorded run, by tick.
    private readonly List<PlayerCommand> _commands = [default];
    private readonly List<JsonNode> _inputs = [];
    private readonly List<Dictionary<string, Vector3>> _places = [];
    private readonly List<(int Tick, GameEvent Event)> _events = [];
    private string? _me;
    private float _second;
    private int _trials, _saved;

    private Cheater(Game.Game game, GameSession session, string? files, List<PlaytestFault> faults, TimeSpan patience) =>
        (_game, _session, _files, _faults, _patience) = (game, session, files, faults, patience);

    /// <summary>Try every trick. Null with a reason if this game has no commands to forge.</summary>
    public static JsonObject? Run(Game.Game game, GameSession session, int last, string? files, List<PlaytestFault> faults, JsonArray skipped, TimeSpan? patience = null)
    {
        if (game is not CommandGame || game.Cinematic)
        {
            Skip(game.Cinematic ? "The game plays by itself." : "The game takes one simple input per tick, so there is nothing to forge.");
            return null;
        }
        var cheater = new Cheater(game, session, files, faults, patience ?? TimeSpan.FromSeconds(30));
        // Without a recording, somebody who does nothing is the one to compare with.
        int wanted = last > 0 ? last : 10 * Game.Game.TicksPerSecond;
        int until = cheater.Record(wanted);
        bool all = until > 0 && cheater.Play(until);
        if (until < wanted && !game.IsComplete || !all)
            Skip(until == 0 ? "The recording itself already breaks the game, so there is nothing to compare with."
                : all ? $"The ticks are slow, so tricks were only tried up to tick {until} of {wanted}." : "The ticks are slow, so some tricks were not tried.");
        return new() { ["tricks"] = cheater._trials, ["until"] = until, ["player"] = cheater._me };

        void Skip(string reason) => skipped.Add((JsonNode)new JsonObject { ["part"] = "cheater", ["reason"] = reason });
    }

    // ---------------------------------------------------------------- the honest run

    // Follow the recording as far as all tricks can be tried in time. Returns the last tick that they may start from.
    private int Record(int last)
    {
        // A game that can save its state gets back to a tick without playing everything before it.
        _session.ConfigureCheckpoints();
        _session.Seek(0);
        _places.Add(Places(_game.State));
        var clock = Stopwatch.StartNew();
        while (_game.Tick < last && _session.Step())
        {
            _commands.Add(_session.LastCommand);
            _inputs.Add(Input());
            foreach (var item in _game.Events) _events.Add((_game.Tick, item));
            var state = _game.State;
            _places.Add(Places(state));
            if (Problem(state) is { } problem)
            {
                _faults.Add(new("cheaterBreaksState", PlaytestFault.Fault, _game.Tick, $"The recording already leads to a broken state, without any trick: {problem}",
                    "Look at this tick with mantis inspect."));
                return 0;
            }
            // Each of some 250 trials plays the recording up to its tick again.
            if (_game.Tick >= 600 && clock.Elapsed * 125 > _patience) break;
        }
        return _game.Tick;
    }

    private JsonNode Input() => _game is PartyGame ? _session.LastParty.ToJson() : _session.LastCommand.ToJson();

    private static Dictionary<string, Vector3> Places(JsonObject state)
    {
        var places = new Dictionary<string, Vector3>();
        foreach (var (id, value) in state)
            if (value is JsonObject item && PlaytestRun.Position(item) is { } at) places[id] = at;
        return places;
    }

    // ---------------------------------------------------------------- one trick

    private Outcome? Try(int moment, int ticks, Trick trick)
    {
        if (_clock.Elapsed > _patience) return null;
        _trials++;
        _session.Seek(moment);
        var outcome = new Outcome(moment);
        var known = new HashSet<string>(_game.State.Select(p => p.Key));
        Vector3? start = _me != null && _places[moment].TryGetValue(_me, out var at) ? at : null;
        try
        {
            for (int i = 0; i < ticks; i++)
            {
                int tick = moment + i + 1;
                var recorded = tick < _commands.Count ? _commands[tick] : default;
                var command = trick(i, recorded with { Held = recorded.Held & ~Pages, Pressed = recorded.Pressed & ~Pages, Released = recorded.Released & ~Pages });
                // Before the tick, so that the file also holds the command that breaks the game.
                outcome.Inputs.Add(_game is PartyGame ? new PartyCommand(command).ToJson() : command.ToJson());
                if (!_session.StepCommand(command)) { outcome.Inputs.RemoveAt(i); break; }
                foreach (var item in _game.Events)
                {
                    outcome.Events.Add(item);
                    // A refusal is the rule at work.
                    if (item.Kind is not ("rejected" or "refused" or "denied" or "blocked")) Count(item.Kind);
                }
                var state = _game.State;
                foreach (var (id, _) in state)
                    if (known.Add(id)) Count("new " + id.TrimEnd("0123456789-_ ".ToCharArray()));
                if (start is { } from && state[_me!] is JsonObject me && PlaytestRun.Position(me) is { } now)
                    outcome.Travel = Math.Max(outcome.Travel, Vector3.Distance(from, now));
                if (Problem(state) is { } problem)
                {
                    Broken("cheaterBreaksState", problem, "Limit every number that a command changes before it enters the state, and check lengths before you divide by them.", null);
                    break;
                }
            }
            (outcome.Goal, outcome.Complete) = (_game.CurrentGoal, _game.IsComplete);
        }
        catch (Exception e)
        {
            var cause = e.GetBaseException();
            Broken("cheaterCrash", $"{cause.GetType().Name}: {cause.Message}", "Fix the error at the first line of the stack that is in your project. On a server this error ends the room for everybody.", cause);
        }
        return outcome;

        void Count(string what) => outcome.Effects[what] = outcome.Effects.GetValueOrDefault(what) + 1;

        void Broken(string code, string what, string fix, Exception? error)
        {
            if (!_broken.Add(code)) return;
            var evidence = new JsonObject { ["cheaterTick"] = moment + outcome.Inputs.Count, ["input"] = outcome.Inputs[^1].DeepClone() };
            if (error != null) evidence["stack"] = PlaytestFault.List((error.StackTrace ?? "").Split('\n').Take(12).Select(l => l.Trim()));
            _faults.Add(new(code, PlaytestFault.Fault, moment,
                $"A player who sends made-up commands {(error != null ? "stops the game with " : "breaks its state: ")}{what}", fix, Save(outcome, evidence)));
        }
    }

    // What would go wrong for everybody else in the room.
    private string? Problem(JsonObject state) => NotFinite(state) is { } path ? $"{path} in State is not a finite number." : (_game as IOnlineGame)?.Unsendable;

    private static string? NotFinite(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject item:
                foreach (var (key, value) in item)
                    if (NotFinite(value) is { } inside) return inside.Length == 0 ? key : $"{key}.{inside}";
                return null;
            case JsonArray list:
                for (int i = 0; i < list.Count; i++)
                    if (NotFinite(list[i]) is { } inside) return inside.Length == 0 ? $"{i}" : $"{i}.{inside}";
                return null;
            case JsonValue value:
                return value.TryGetValue(out float f) && !float.IsFinite(f) || value.TryGetValue(out double d) && !double.IsFinite(d) ? "" : null;
            default: return null;
        }
    }

    // The recording up to the trick and then the trick, for mantis play --steps.
    private JsonObject Save(Outcome outcome, JsonObject evidence)
    {
        if (_files == null) return evidence;
        Directory.CreateDirectory(_files);
        string path = Path.Combine(_files, $"cheater-{++_saved}.json");
        FirstTimer.Save(path, _game.Seed, [.. _inputs.Take(outcome.Moment), .. outcome.Inputs]);
        evidence["file"] = path;
        return evidence;
    }

    // ---------------------------------------------------------------- all tricks

    private bool Play(int last)
    {
        _clock.Start();
        // The very end leaves no time for a trick to work.
        int[] moments = PlaytestCommand.Moments(Math.Max(0, last - Window / 2), Moments);
        foreach (int moment in moments) FindMe(moment);
        foreach (int moment in moments) Forge(moment);
        Reach(last);
        foreach (int moment in moments) Hurry(moment);
        Tell();
        return _clock.Elapsed <= _patience;
    }

    // The player's own object is the one that goes another way when the stick does.
    private void FindMe(int moment)
    {
        if (_me != null) return;
        var ends = new List<Dictionary<string, Vector3>>();
        foreach (int way in (int[])[1, -1])
        {
            if (Try(moment, Aftermath, (_, c) => c with { MoveX = way, MoveY = way }) == null) return;
            try { ends.Add(Places(_game.State)); }
            catch (Exception) { return; }
        }
        var apart = ends[0].Where(p => ends[1].ContainsKey(p.Key)).Select(p => (Id: p.Key, By: Vector3.Distance(p.Value, ends[1][p.Key])))
            .Where(p => p.By > .01f).OrderByDescending(p => p.By).ToArray();
        if (apart.Length == 0) return;
        // A camera or a tool swings along.
        var near = apart.Where(p => p.By > .3f * apart[0].By).ToArray();
        _me = PlaytestRun.Names.SelectMany(n => near.Where(p => p.Id.StartsWith(n, StringComparison.OrdinalIgnoreCase)).Select(p => p.Id)).FirstOrDefault() ?? apart[0].Id;
    }

    // Numbers that a server accepts although no keyboard, mouse or stick sends them.
    private void Forge(int moment)
    {
        const PlayerButtons all = (PlayerButtons)0xfff & ~Pages;
        var random = new SeededRandom(moment, 104729);
        double Any(double most) => (random.Value() * 2 - 1) * most;
        PlayerButtons Some() => (PlayerButtons)random.Next(0x1000);
        Trick[] tricks =
        [
            (_, _) => new(1, 1, Math.Tau, Math.Tau, 1, all, all, all),
            (i, _) => i % 2 == 0 ? new(1, -1, Math.Tau, -Math.Tau, 1, all, all) : new(-1, 1, -Math.Tau, Math.Tau, -1, 0, 0, all),
            (_, _) => new(Any(1), Any(1), Any(Math.Tau), Any(Math.Tau), Any(1), Some(), Some(), Some(), random.Next(2) == 0),
            (_, _) => new(-1, -1, Math.Tau, -Math.Tau, -1, AbsoluteLook: true),
            // Not zero, but its square is, so that a direction made from it has no length.
            (i, _) => new(1e-30, 1e-30, 1e-30, 1e-30, 1e-30, i % 2 == 0 ? all : 0, i % 2 == 0 ? all : 0, i % 2 == 0 ? 0 : all)
        ];
        foreach (var trick in tricks) Try(moment, Window, trick);
    }

    private static PlayerCommand With(PlayerCommand c, PlayerButtons button, bool held, bool pressed, bool released) => c with
    {
        Held = c.Held & ~button | (held ? button : 0), Pressed = c.Pressed & ~button | (pressed ? button : 0), Released = c.Released & ~button | (released ? button : 0)
    };

    private static Trick Without(PlayerButtons button) => (_, c) => With(c, button, false, false, false);
    private static Trick Once(PlayerButtons button) => (i, c) => With(c, button, i == 0, i == 0, i == 1);
    private static Trick Tap(PlayerButtons button, int rhythm) => (i, c) => With(c, button, i % rhythm < rhythm / 2, i % rhythm == 0, i % rhythm == rhythm / 2);

    // ---------------------------------------------------------------- a button on every tick

    private sealed record Gain(PlayerButtons Button, string What, double Cheater, double Person, Outcome Outcome);

    private readonly List<Gain> _gains = [];

    private void Hurry(int moment)
    {
        foreach (var button in Buttons)
        {
            Trick[] tricks = [(_, c) => With(c, button, true, true, false), (_, c) => With(c, button, false, true, true), (_, c) => With(c, button, true, true, true)];
            var fast = tricks.Select(t => Try(moment, Window, t)).OfType<Outcome>().ToArray();
            if (fast.Length == 0) return;
            // Most buttons do nothing at most moments. Only an effect is worth the many honest tries.
            if (Try(moment, Window, Without(button)) is not { } idle || !Gains(button, fast, [idle]).Any()) continue;
            Trick[] fair = [(_, c) => c, (i, c) => With(c, button, true, i == 0, false), .. Rhythms.Select(r => Tap(button, r))];
            var honest = fair.Select(t => Try(moment, Window, t)).ToArray();
            // Without all of them the best honest result is unknown.
            if (honest.Contains(null)) return;
            _gains.AddRange(Gains(button, fast, [idle, .. honest.OfType<Outcome>()]));
        }
    }

    private static IEnumerable<Gain> Gains(PlayerButtons button, Outcome[] fast, Outcome[] honest)
    {
        foreach (string what in fast.SelectMany(f => f.Effects.Keys).Distinct())
        {
            var best = fast.MaxBy(f => f.Effects.GetValueOrDefault(what))!;
            int cheater = best.Effects[what], person = honest.Max(h => h.Effects.GetValueOrDefault(what));
            if (cheater > Advantage * person && cheater >= person + Margin) yield return new(button, what, cheater, person, best);
        }
        var far = fast.MaxBy(f => f.Travel)!;
        double usual = honest.Max(h => h.Travel);
        if (far.Travel > Advantage * usual && far.Travel > usual + 1) yield return new(button, "", far.Travel, usual, far);
    }

    // One finding for each trick, although two buttons can do the same and one shot can have several effects.
    private void Tell()
    {
        foreach (var group in _gains.GroupBy(g => g.Button).Select(g => (Button: g.Key, Gains: g.GroupBy(x => x.What).Select(x => x.MaxBy(y => y.Cheater)!).OrderByDescending(x => x.What.Length > 0).ThenByDescending(x => x.Cheater).ToArray()))
            .GroupBy(g => g.Gains[0].What))
        {
            var (button, gains) = group.MaxBy(g => g.Gains[0].Cheater);
            var top = gains[0];
            string names = string.Join(" or ", group.Select(g => g.Button));
            string message = top.What.Length == 0
                ? FormattableString.Invariant($"Who presses {names} on every tick gets {top.Cheater:0.#} away in two seconds, and a person {top.Person:0.#}.")
                : $"Who presses {names} on every tick gets {top.Cheater} times \"{top.What}\" in two seconds, and a fast finger {top.Person}.";
            var effects = new JsonObject();
            foreach (var gain in gains)
                effects[gain.What.Length == 0 ? "distance" : gain.What] = new JsonObject { ["cheater"] = PlaytestFault.Round(gain.Cheater), ["person"] = PlaytestFault.Round(gain.Person) };
            _faults.Add(new("cheaterTooFast", PlaytestFault.Warning, top.Outcome.Moment, message,
                "Keep the tick of the last use in the state, and ignore the button until a pause has passed. A pause in the picture or the sound does not help, because a cheater has neither.",
                Save(top.Outcome, new() { ["buttons"] = PlaytestFault.List(group.Select(g => g.Button.ToString().ToLowerInvariant())), ["effects"] = effects })));
        }
    }

    // ---------------------------------------------------------------- a button from far away

    private void Reach(int last)
    {
        if (_me == null) return;
        float[] steps = [.. Enumerable.Range(1, last).Where(t => _places[t].ContainsKey(_me) && _places[t - 1].ContainsKey(_me))
            .Select(t => Vector3.Distance(_places[t][_me], _places[t - 1][_me])).Where(d => d > 1e-4f).Order()];
        // Who never walks is never too far away.
        if (steps.Length == 0) return;
        _second = steps[steps.Length / 2] * Game.Game.TicksPerSecond;
        var found = new HashSet<string>();
        foreach (var button in Buttons.Where(b => (b & Reaching) != 0))
        {
            // How near the recorded player went for each kind of use, and where to try it from further away.
            var usual = new Dictionary<string, float>();
            var from = new List<int>(PlaytestCommand.Moments(last, 2 * Moments));
            for (int t = 1; t <= last; t++)
            {
                if ((_commands[t].Pressed & button) == 0) continue;
                foreach (var (_, used) in _events.Where(e => e.Tick >= t && e.Tick <= t + Aftermath))
                    if (Distance(t - 1, used.ObjectId) is { } near)
                        usual[used.Kind] = Math.Max(usual.GetValueOrDefault(used.Kind), near);
            }
            for (int t = 1, uses = 0; t <= last && uses < Moments; t++)
            {
                if ((_commands[t].Pressed & button) == 0) continue;
                uses++;
                // The last tick before this use at which the player was clearly too far away.
                foreach (var (_, used) in _events.Where(e => e.Tick >= t && e.Tick <= t + Aftermath).DistinctBy(e => e.Event.ObjectId))
                    for (int before = t - 1; before >= 0; before--)
                        if (Distance(before, used.ObjectId) is { } far && Far(far, usual.GetValueOrDefault(used.Kind))) { from.Add(before); break; }
            }
            foreach (int moment in from.Distinct())
            {
                if (Try(moment, Aftermath, Once(button)) is not { } pressed) return;
                var goal = Goal(moment);
                if (pressed.Events.Count == 0 && goal == null) continue;
                if (Try(moment, Aftermath, Without(button)) is not { } idle) return;
                foreach (var use in pressed.Events.Except(idle.Events))
                    if (usual.TryGetValue(use.Kind, out float near) && Distance(moment, use.ObjectId) is { } far && Far(far, near) && found.Add(use.Kind))
                        Report($"\"{use.Kind}\" on \"{use.ObjectId}\"", far, near, "The recorded player goes");
                // The goal names its place and how near the button works.
                if (goal is { At: { } at } && goal.Press == button && _places[moment].TryGetValue(_me, out var me) && Far(Vector3.Distance(me, at), goal.Reach)
                    && (pressed.Goal?.Text != goal.Text || pressed.Complete) && idle.Goal?.Text == goal.Text && !idle.Complete && found.Count == 0 && found.Add(goal.Text))
                    Report($"the goal \"{goal.Text}\"", Vector3.Distance(me, at), goal.Reach, "The goal asks to go");

                void Report(string what, float far, float near, string who) => _faults.Add(new("cheaterReachesFar", PlaytestFault.Warning, moment,
                    FormattableString.Invariant($"{button} does {what} from {far:0.#} away. {who} as near as {near:0.#}."),
                    "Check the distance between the player and the object in the rules, and not only before you show the hint.",
                    Save(pressed, new() { ["button"] = button.ToString().ToLowerInvariant(), ["distance"] = PlaytestFault.Round(far), ["usual"] = PlaytestFault.Round(near) })));
            }
        }
    }

    // Rules allow more than the recorded player needs, so clearly too far is a second of walking more than twice as far.
    private bool Far(float distance, float usual) => distance > 2 * usual + _second;

    private PlayerGoal? Goal(int moment)
    {
        _session.Seek(moment);
        return _game.CurrentGoal;
    }

    private float? Distance(int tick, string id) =>
        id != _me && _places[tick].TryGetValue(_me!, out var me) && _places[tick].TryGetValue(id, out var at) ? Vector3.Distance(me, at) : null;
}
