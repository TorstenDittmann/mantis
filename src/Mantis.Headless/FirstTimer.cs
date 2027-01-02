using System.Diagnostics;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Headless;

/// <summary>
/// Somebody who plays the game for the first time. This player reads <see cref="Game.Game.CurrentGoal"/> a little late, sees where
/// the own character is and which way the camera looks, and knows nothing else: not the level, not what a button does and
/// not the recording. Walls are learned by walking into them. The same number plays the same way again.
/// </summary>
internal sealed class FirstTimer
{
    private const int Second = Game.Game.TicksPerSecond, Sample = 5;
    /// <summary>How long a player follows one goal without coming closer before the game counts as unclear there.</summary>
    internal const int LostTicks = 90 * Second, StuckTicks = 20 * Second, SilentTicks = 30 * Second, BackTicks = 60 * Second;
    internal const int Players = 3, MostTicks = 10 * 60 * Second;
    private const int MostDeaths = 8, FallTicks = 5 * Second, StepPause = 10;

    /// <summary>One thing that went wrong for one player.</summary>
    internal sealed record Trouble(string Code, int Tick, string Goal, Vector3? At, int Ticks, int Times = 1);

    internal sealed record Story(int Player, int Ticks, string Ended, int SetBacks, List<Trouble> Troubles, List<JsonNode> Inputs);

    private readonly Game.Game _game;
    private readonly GameSession _session;
    private readonly SeededRandom _random;
    private readonly int _number, _most;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly TimeSpan _patience;
    private readonly List<JsonNode> _inputs = [];
    private readonly List<Trouble> _troubles = [];

    // The character and the picture.
    private string? _me;
    private PlayView _view;
    private Vector3 _at;
    private bool _placed;

    // The goal, as far as this player has read it.
    private PlayerGoal? _goal;
    private string? _coming;
    private int _notice, _nearSince, _silentSince;
    private float _nearest;
    private readonly Dictionary<string, int> _shown = [];
    private readonly Dictionary<string, (int Times, int Since)> _failed = [];
    private string _lastText = "", _task = "";

    // Where the player has been. A place that was thrown away counts from its last visit.
    private readonly List<(int Tick, Vector2 At)> _trail = [];
    private readonly List<float> _strides = [];
    private int _worstBack, _setBacks, _checkBack;
    private Vector2 _thrownFrom;
    private string _thrownGoal = "";
    private (Vector2 At, int Since) _camp;
    private int _falling;
    private Vector3 _fellFrom;
    private (int Tick, Vector3 From) _lastFall;

    // What the player has learned about the way. A cell is what a quarter of a second of walking covers.
    private float _cell;
    private readonly Dictionary<((int X, int Y) From, (int X, int Y) To), int> _walls = [];
    private readonly Dictionary<(int X, int Y), int> _seen = [], _deadly = [];
    private readonly List<(int X, int Y)> _path = [];
    private (int X, int Y) _here;
    private int _hereSince, _tries, _bumped = -1000, _leap, _delay, _retreat = -1000;
    private Vector2 _wobble;
    private readonly Dictionary<(int X, int Y), (float? Floor, bool Wall)> _sight = [];

    // The hands.
    private PlayerButtons _held;
    private int _pressed;
    private double _side = 1, _yaw, _pitch;
    private float _lastYaw;
    private int _away, _noTurn;
    private readonly Dictionary<GameInput, Vector2> _moves = [];
    private GameInput _asked;
    private Vector2 _askedAt;

    // Something that is steered goes where its bow points, and not where the player pushes.
    private Vector2 _bow, _pushed, _turnedAt;
    private int _apart, _steerUntil, _steerSince, _helm = 1, _wrongWay, _aground;
    private bool _asksRight, _boat;

    private FirstTimer(Game.Game game, int number, int most, TimeSpan patience)
    {
        (_game, _number, _most, _patience) = (game, number, most, patience);
        int seed = game.Seed;
        _session = game is CommandGame ? new(game, seed, commands: new([])) : new(game, seed, new Replay<GameInput>([]));
        _session.ConfigureCheckpoints(maxCount: 0);
        _random = new(number, 7919);
    }

    /// <summary>Why nobody can play this game for the first time, or null.</summary>
    public static string? Unable(Game.Game game) => game.Cinematic ? "The game plays by itself." : game is PartyGame ? "First-time players play alone, and this game is for several." : null;

    private Story Play()
    {
        string? ended = null;
        while (ended == null)
        {
            if (_game.Tick % Sample == 0) Look();
            Read();
            if ((ended = Judge()) != null) break;
            bool went = _game is CommandGame ? Command() : Input();
            if (_game.IsComplete) ended = _game.Succeeded ? "finished" : "defeated";
            else if (!went || _game.Tick >= _most) ended = "time";
            else if (_clock.Elapsed > _patience) ended = "slow";
        }
        CloseBack();
        return new(_number, _game.Tick, ended, _setBacks, _troubles, _inputs);
    }

    // ---------------------------------------------------------------- what the player sees

    private void Look()
    {
        bool eyes = _cell > 0 && !_view.Flat && _game is CommandGame && _game.Tick % (Second / 2) == 0;
        if (_game.Tick % (2 * Sample) == 0) _view = PlayView.Of(_game);
        var state = _game.State;
        if (_me == null || state[_me] == null) _me = Me(state, _view.Flat);
        if (_me == null || PlayView.Place(state[_me], _view.Flat, out _) is not { } at) { _placed = false; return; }
        var (before, now) = (Ground(_at), Ground(at));
        float step = Vector2.Distance(before, now);
        bool had = _placed;
        // Half a second of falling covers more than a meter. Stairs and slopes are slower.
        if (!had || (_view.Flat ? at.Y - _at.Y < .1f * _cell : _at.Y - at.Y < .4f))
        {
            if (_game.Tick - _falling > 15) _lastFall = (_falling, _fellFrom);
            (_falling, _fellFrom) = (_game.Tick, at);
        }
        (_at, _placed) = (at, true);
        if (!had) { _camp = (now, _game.Tick); Enter(now); return; }

        // A jump that no walk explains: a new try, or a door to somewhere else.
        float usual = _strides.Count < 6 ? 0 : _strides.Order().ElementAt(_strides.Count * 9 / 10);
        if (usual > 0 && step > MathF.Max(6 * usual, 3 * _cell)) Thrown(before, now, usual);
        else if (step > 1e-3f && _strides.Count < 400) _strides.Add(step);
        if (_cell == 0 && _strides.Count >= 6) _cell = _strides.Order().ElementAt(_strides.Count * 3 / 4) * 3;
        _trail.Add((_game.Tick, now));
        if (Vector2.Distance(now, _camp.At) > MathF.Max(_cell, 1e-3f)) _camp = (now, _game.Tick);
        Enter(now);
        if (eyes) See(now);
    }

    // The floor, the steps and the walls that the picture shows from here. A later look replaces an earlier one.
    private void See(Vector2 now)
    {
        _game.Output = new(1280, 720);
        var scene = _game.Draw(true, 16f / 9f, 0).Shown.First();
        var look = new Dictionary<(int X, int Y), (float? Floor, bool Wall)>();
        foreach (var seen in ScenePicker.Seen(scene, 64, 36))
        {
            if (seen is not { } surface) continue;
            var (at, level) = surface;
            var place = Ground(at);
            // The own body is no wall, and what hangs overhead is in nobody's way.
            if (Vector2.Distance(place, now) < 1.5f * _cell || at.Y - _at.Y is > 6 or < -12) continue;
            var cell = Cell(place);
            var old = look.GetValueOrDefault(cell);
            look[cell] = level ? (MathF.Max(old.Floor ?? float.MinValue, at.Y), old.Wall) : (old.Floor, old.Wall || at.Y - _at.Y is > .6f and < 2);
        }
        foreach (var (cell, shows) in look) _sight[cell] = (shows.Floor ?? (_sight.TryGetValue(cell, out var known) ? known.Floor : null), shows.Wall);
    }

    // How much somebody who saw this step would rather take another one.
    private float Effort((int X, int Y) from, (int X, int Y) to)
    {
        if (_view.Flat || _game is not CommandGame) return 0;
        if (!_sight.TryGetValue(to, out var there)) return _seen.ContainsKey(to) ? 0 : 2;
        float rise = there.Floor is { } floor ? floor - Height(from) : 0;
        return rise > 1.6f ? 30 : rise > .5f ? 3 : rise < -4 ? 12 : rise < -1.5f ? 3 : there.Wall && rise < .5f ? 15 : 0;
    }

    private float Height((int X, int Y) cell) => cell != _here && _sight.TryGetValue(cell, out var seen) && seen.Floor is { } floor ? floor : _at.Y;

    private static string? Me(JsonObject state, bool flat)
    {
        string[] placed = [.. state.Where(p => PlayView.Place(p.Value, flat, out _) != null).Select(p => p.Key)];
        return PlaytestRun.Names.Select(n => placed.FirstOrDefault(p => p.Equals(n, StringComparison.OrdinalIgnoreCase))).FirstOrDefault(p => p != null)
            ?? (placed.Length == 1 ? placed[0] : null);
    }

    private Vector2 Ground(Vector3 at) => _view.Flat ? new(at.X, at.Y) : new(at.X, at.Z);

    // Numbers count up without the goal being another one.
    private static string Kind(string text) => string.Concat(text.Where(c => !char.IsDigit(c)));

    private void Read()
    {
        var shown = _game.CurrentGoal;
        // "Press Jump to try again" is a page and not what somebody failed at.
        if (_goal != null && !(_goal.At == null && _goal.Press != 0)) _task = _goal.Text;
        int tick = _game.Tick;
        if (shown == null)
        {
            if (_goal != null) (_goal, _coming, _silentSince) = (null, null, tick);
            return;
        }
        if (shown.Text == _lastText && _goal != null)
        {
            _goal = shown;
            _shown[shown.Text] = tick;
            return;
        }
        // It takes a moment until somebody notices a new line.
        if (_coming != shown.Text) (_coming, _notice) = (shown.Text, tick + 30 + _random.Next(60));
        if (tick < _notice) return;
        bool same = Kind(shown.Text) == Kind(_lastText);
        (_goal, _lastText, _coming) = (shown, shown.Text, null);
        _shown[shown.Text] = tick;
        (_nearSince, _nearest, _pressed) = (tick, float.MaxValue, tick);
        if (same) return;
        _walls.Clear();
        _path.Clear();
    }

    // Thrown back, or carried on? Only a place and a goal from before are a step back.
    private void Thrown(Vector2 from, Vector2 to, float usual)
    {
        CloseBack();
        _path.Clear();
        _walls.Clear();
        int last = -1;
        for (int i = _trail.Count - 1; i >= 0 && last < 0; i--)
            if (Vector2.Distance(_trail[i].At, to) < 4 * usual) last = _trail[i].Tick;
        if (last < 0) return;
        (_checkBack, _worstBack, _thrownFrom, _thrownGoal) = (_game.Tick + 2 * Second, _game.Tick - last, from, _task);
    }

    private void CloseBack()
    {
        if (_checkBack == 0) return;
        int thrown = _checkBack - 2 * Second;
        _checkBack = 0;
        // Reaching something new also moves players around.
        if (_game.CurrentGoal is not { } now || !_shown.TryGetValue(now.Text, out int last) || _shown.Count == 0) return;
        int lost = Math.Max(_worstBack, now.Text == _thrownGoal ? 0 : thrown - last);
        if (lost < Second) return;
        _setBacks++;
        var failed = _failed.GetValueOrDefault(Kind(_thrownGoal), (0, thrown));
        _failed[Kind(_thrownGoal)] = (failed.Item1 + 1, failed.Item2);
        // Whoever fell remembers the edge, and not the bottom.
        var deadly = Cell(thrown - _lastFall.Tick < 2 * Second ? Ground(_lastFall.From) : _thrownFrom);
        _delay = _random.Next(15);
        if (_cell > 0) _deadly[deadly] = _deadly.GetValueOrDefault(deadly) + 1;
        if (lost >= BackTicks) _troubles.Add(new("thrownBack", thrown, _thrownGoal, Space(_thrownFrom), lost));
    }

    private Vector3 Space(Vector2 at) => _view.Flat ? new(at, 0) : new(at.X, _at.Y, at.Y);

    // ---------------------------------------------------------------- whether it goes on

    private string? Judge()
    {
        int tick = _game.Tick;
        if (_checkBack > 0 && tick >= _checkBack) CloseBack();
        if (_goal == null)
        {
            if (tick - _silentSince < SilentTicks) return null;
            // Told once is enough. The player goes on exploring.
            if (!_troubles.Exists(t => t.Code == "noGoalShown")) _troubles.Add(new("noGoalShown", _silentSince, _lastText, _placed ? _at : null, SilentTicks));
            return tick - _silentSince < LostTicks ? null : "lost";
        }
        if (_goal.At is { } place && _placed)
        {
            float far = Vector2.Distance(Ground(place), Ground(_at));
            if (far < _nearest - MathF.Max(_cell, .1f)) (_nearest, _nearSince) = (far, tick);
        }
        foreach (var (goal, (times, since)) in _failed)
            if (times >= MostDeaths)
            {
                _troubles.Add(new("keepsFailing", tick, _thrownGoal, Space(_thrownFrom), tick - since, times));
                return "gave up";
            }
        if (!_view.Flat && _placed && tick - _falling > FallTicks)
        {
            _troubles.Add(new("fellOut", _falling, _lastText, _fellFrom, tick - _falling));
            return "fell";
        }
        if (tick - _nearSince < LostTicks) return null;
        bool stuck = _placed && _goal.At != null && tick - _camp.Since > StuckTicks && Vector2.Distance(Ground(_goal.At.Value), Ground(_at)) > MathF.Max(_goal.Reach, _cell);
        _troubles.Add(new(stuck ? "cannotLeave" : "lost", _nearSince, _lastText, _placed ? _at : null, tick - (stuck ? _camp.Since : _nearSince)));
        return stuck ? "stuck" : "lost";
    }

    // ---------------------------------------------------------------- the way

    private (int X, int Y) Cell(Vector2 at) => _cell > 0 ? ((int)MathF.Floor(at.X / _cell), (int)MathF.Floor(at.Y / _cell)) : default;
    private Vector2 Middle((int X, int Y) cell) => new((cell.X + .5f) * _cell, (cell.Y + .5f) * _cell);

    private void Enter(Vector2 at)
    {
        if (_cell == 0) return;
        var cell = Cell(at);
        if (cell == _here && _seen.Count > 0) return;
        (_here, _hereSince, _tries) = (cell, _game.Tick, 0);
        _seen[cell] = _game.Tick;
        int passed = _path.IndexOf(cell);
        if (passed >= 0) _path.RemoveRange(0, passed + 1);
        else _path.Clear();
        _wobble = new Vector2(_random.Range(-.3f, .3f), _random.Range(-.3f, .3f)) * _cell;
    }

    private static readonly (int X, int Y)[] Eight = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];

    private bool Closed((int X, int Y) from, (int X, int Y) to) => _walls.TryGetValue((from, to), out int until) && until > _game.Tick;

    // The shortest way through what is not known to be closed. Without a target, to the nearest place not seen yet.
    private void Plan((int X, int Y)? target, bool straight)
    {
        _path.Clear();
        var from = new Dictionary<(int X, int Y), (int X, int Y)> { [_here] = _here };
        var cost = new Dictionary<(int X, int Y), float> { [_here] = 0 };
        var open = new PriorityQueue<(int X, int Y), float>();
        open.Enqueue(_here, 0);
        (int X, int Y)? end = null;
        var closest = _here;
        float least = float.MaxValue;
        while (open.TryDequeue(out var cell, out _) && from.Count < 12_000)
        {
            if (target is { } t)
            {
                float left = Far(cell, t);
                if (left < least) (least, closest) = (left, cell);
                if (cell == t) { end = cell; break; }
            }
            // Somewhere new, but not over the edge as long as there is ground to look at.
            else if (!_seen.ContainsKey(cell) && (cost[cell] > 60 || _sight.Count == 0 || _sight.ContainsKey(cell))) { end = cell; break; }
            foreach (var (x, y) in straight ? Eight.AsSpan(0, 4) : Eight)
            {
                (int X, int Y) next = (cell.X + x, cell.Y + y);
                if (Closed(cell, next)) continue;
                // Around a corner one needs both sides.
                if (x != 0 && y != 0 && (Closed(cell, (cell.X + x, cell.Y)) || Closed(cell, (cell.X, cell.Y + y)))) continue;
                float sum = cost[cell] + (x != 0 && y != 0 ? 1.414f : 1) + 8 * (_deadly.GetValueOrDefault(next) / 2) + Effort(cell, next)
                    // Somebody who explores keeps going the way they are looking.
                    + (target == null && Vector2.Dot(new(x, y), _heading) < 0 ? 1 : 0);
                if (cost.TryGetValue(next, out float old) && old <= sum) continue;
                (cost[next], from[next]) = (sum, cell);
                open.Enqueue(next, sum + (target is { } g ? Far(next, g) : 0));
            }
        }
        var at = end ?? closest;
        for (; at != _here; at = from[at]) _path.Insert(0, at);

        static float Far((int X, int Y) a, (int X, int Y) b)
        {
            int x = Math.Abs(a.X - b.X), y = Math.Abs(a.Y - b.Y);
            return Math.Max(x, y) + .414f * Math.Min(x, y);
        }
    }

    private Vector2 _heading;

    private bool Arrived => _goal is { At: { } place } && _placed && Vector2.Distance(Ground(place), Ground(_at)) <= _goal.Reach && !Elsewhere(place);

    // Below a platform or above a cellar one is not there yet. Markers hang a little over their place.
    private bool Elsewhere(Vector3 place) => !_view.Flat && place.Y != 0 && place.Y - _at.Y is > 2.5f or < -1.5f;

    // Where to go: the place, or somewhere new when nobody said where, or when it is on another floor.
    private int _search;
    private (int X, int Y)? Target(Vector2 now)
    {
        if (_goal?.At is not { } place) return null;
        if (Elsewhere(place) && Vector2.Distance(Ground(place), now) < MathF.Max(_goal.Reach, _cell))
        {
            _search = _game.Tick + (8 + 4 * _random.Next(4)) * Second;
            _seen.Clear();
        }
        return _game.Tick < _search ? null : Cell(Ground(place));
    }

    // ---------------------------------------------------------------- the hands

    private bool Command()
    {
        int tick = _game.Tick;
        PlayerButtons down = 0;
        Vector2 way = default;
        if (_goal is { Press: PlayerButtons.Fire, At: { } threat } && tick - _retreat > 90 && Vector2.Distance(Ground(threat), Ground(_at)) < MathF.Min(1.3f * _cell, .5f * _goal.Reach)) _retreat = tick;
        bool told = _goal?.Press > 0, here = _goal != null && (Arrived || told && _goal.At == null);
        if (tick - _retreat < 45 && _goal?.At is { } close)
            // Too close. Step back first, and a little to the side.
            way = Ground(_at) - Ground(close) + .6f * Swing(Ground(_at) - Ground(close), 1 + _retreat % 2);
        else if (here && told)
        {
            // Presses, and waits to see what comes of it.
            bool fights = _goal!.Press == PlayerButtons.Fire;
            if (tick - _pressed > (fights ? 14 : 40)) (_pressed, down) = (tick, _goal.Press);
            else if (tick - _pressed < 6) down = _held;
            // Whoever fights faces the other one.
            if (fights && _goal.At is { } foe) way = Ground(foe) - Ground(_at);
        }
        else
        {
            // Nobody said which button. After a while people try them all.
            bool idle = _goal == null || _goal.At == null || Arrived;
            if (idle && !told && tick - _pressed > 90 + 30 * (_number % 3)) (_pressed, down) = (tick, _random.Pick<PlayerButtons>([PlayerButtons.Interact, PlayerButtons.Use, PlayerButtons.Jump, PlayerButtons.Fire]));
            if (!Arrived || _goal!.Reach > _cell) way = Walk(ref down);
        }
        if (_goal is { At: not null } && Arrived && !told) way *= .5f;
        Turn(way);
        var stick = way.LengthSquared() < 1e-10f ? default : _view.Stick(_view.Flat ? new(way, 0) : new(way.X, 0, way.Y), MathF.Max(1e-6f, way.Length()));
        var command = new PlayerCommand(stick.X, stick.Y, Math.Round(_yaw, 5), Math.Round(_pitch, 5), 0, down, down & ~_held, _held & ~down);
        if (Steering(way) is { } helm) command = command with { MoveX = helm.X, MoveY = helm.Y, LookX = 0, LookY = 0 };
        _held = down;
        bool went = _session.StepCommand(command);
        if (went) _inputs.Add(command.ToJson());
        return went;
    }

    // Whoever pushes a boat to where they want to go only turns it. After a while people try it as a boat: ahead, and
    // to the side that the bow has to go. It lasts while it brings them closer, and otherwise they walk again.
    private Vector2? Steering(Vector2 way)
    {
        int tick = _game.Tick;
        if (_view.Flat || !_placed || _cell == 0 || _goal?.At is not { } place || Arrived) { if (_steerUntil > tick) (_steerUntil, _boat) = (tick, _nearSince > _steerSince); return null; }
        if (tick % Second == 0)
        {
            int back = _trail.FindLastIndex(t => t.Tick <= tick - Second);
            var moved = back < 0 ? default : Ground(_at) - _trail[back].At;
            bool goes = moved.Length() > .3f * _cell;
            if (goes)
            {
                moved = Vector2.Normalize(moved);
                // Around a corner everybody changes direction. Only a second of the same push counts.
                if (_pushed != default && way != default && Vector2.Dot(Vector2.Normalize(way), _pushed) > .8f)
                    _apart = Vector2.Dot(moved, _pushed) < .5f ? _apart + 1 : Math.Max(0, _apart - 2);
                // The tiller of a real boat turns it the other way.
                if (tick < _steerUntil && _turnedAt != default)
                {
                    float turned = Cross(_turnedAt, moved);
                    if (MathF.Abs(turned) > .05f) _wrongWay = turned > 0 == _asksRight ? 0 : _wrongWay + 1;
                    if (_wrongWay == 2) (_helm, _wrongWay) = (-_helm, 0);
                }
                _bow = moved;
            }
            _aground = goes || tick >= _steerUntil || _aground < 0 ? Math.Min(0, _aground + 1) : _aground + 1;
            // Nothing moves any more: back off for three seconds.
            if (_aground > 4) _aground = -3;
            _pushed = way == default ? default : Vector2.Normalize(way);
            if (tick >= _steerUntil && _apart >= 8 && tick - Math.Max(_nearSince, _steerUntil) > 12 * Second) (_steerSince, _steerUntil, _apart) = (tick, tick + 20 * Second, 0);
        }
        // The next goal begins in the same boat. On foot again it shows soon.
        if (_boat) (_boat, _steerSince, _steerUntil) = (false, tick, tick + 10 * Second);
        if (tick >= _steerUntil) return null;
        if (_nearSince > _steerSince) _steerUntil = Math.Max(_steerUntil, _nearSince + 20 * Second);
        if (_aground < 0) return new(0, -1);
        if (_bow == default) return new(0, 1);
        var want = Ground(place) - Ground(_at);
        // The path is as wide as a walker, so only a wall that has been met bends the course.
        if (_walls.Count > 0 && _path.Count > 0) want = Middle(_path[Math.Min(3, _path.Count - 1)]) - Ground(_at);
        float off = MathF.Atan2(Cross(_bow, want), Vector2.Dot(_bow, want));
        // Straight behind, either side is right. Keep to the one that was begun.
        if (MathF.Abs(off) > 2.5f && _turnedAt != default) off = _asksRight ? MathF.Abs(off) : -MathF.Abs(off);
        (_turnedAt, _asksRight) = MathF.Abs(off) > .3f ? (_bow, off > 0) : default;
        return new(Math.Clamp(1.5f * off, -1, 1) * _helm, 1);

        static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
    }

    // Which way to push the stick, on the ground of the world.
    private Vector2 Walk(ref PlayerButtons down)
    {
        int tick = _game.Tick;
        // In a page or a menu there is nobody to move yet, and pushing would only choose another line.
        if (!_placed || _goal == null && tick - _silentSince < 4 * Second && _strides.Count == 0) return default;
        var now = Ground(_at);
        if (_cell == 0)
        {
            // The first steps show how fast the character is.
            var first = _goal?.At is { } aim ? Ground(aim) - now : new Vector2(_view.Ahead.X, _view.Ahead.Z);
            if (_view.Flat && _goal?.At == null) first = Vector2.UnitX;
            return Swing(first, tick / 180 % 4);
        }
        if (_path.Count == 0)
        {
            Plan(Target(now), false);
            // Everything around is closed. Perhaps something has opened since.
            if (_path.Count == 0) { _walls.Clear(); return _goal?.At is { } last ? Ground(last) - now : Swing(_heading == default ? Vector2.UnitX : _heading, _random.Next(4)); }
        }
        var next = _path[0];
        int stay = tick - _hereSince;
        bool deadly = (_view.Flat
            // Seen from the side, only how far it is counts.
            ? _deadly.Keys.Any(c => (c.X - _here.X) * MathF.Sign(_heading.X) is 0 or 1)
            : _path.Take(2).Prepend(_here).Any(c => _deadly.GetValueOrDefault(c) % 2 == 1))
            // A step that is too high to walk up.
            || !_view.Flat && _sight.TryGetValue(next, out var step) && step.Floor - _at.Y is > .3f and < 2;
        if (stay > 25)
        {
            // Something is in the way: jump, then try the button for doors, then look for another way.
            (_hereSince, _apart) = (tick, 0);
            // The same wall again, one step further along.
            if (tick - _bumped < 3 * Second) _tries = 2;
            switch (_tries++)
            {
                case 0: down |= PlayerButtons.Jump; break;
                case 1: down |= PlayerButtons.Interact; break;
                default:
                    // A wall is wider than one step.
                    foreach (var (x, y) in Eight)
                        if (Vector2.Dot(Vector2.Normalize(new(x, y)), Vector2.Normalize(new(next.X - _here.X, next.Y - _here.Y))) > .6f) _walls[(_here, (_here.X + x, _here.Y + y))] = tick + 60 * Second;
                    _path.Clear();
                    (_tries, _bumped) = (0, tick);
                    break;
            }
            _wobble = new Vector2(_random.Range(-.4f, .4f), _random.Range(-.4f, .4f)) * _cell;
        }
        else if (_tries == 1 && stay < 20) down |= _held & PlayerButtons.Jump;
        // Whoever fell in here once jumps the next time.
        if (!deadly) _leap = tick;
        else if ((tick - _leap - _delay) % 45 is > 0 and < 35) down |= PlayerButtons.Jump;
        var way = Middle(next) + _wobble - now;
        if (way.LengthSquared() > 1e-8f) _heading = Vector2.Normalize(way);
        // The last cell is only a cell. Go to the place itself.
        return _path.Count == 1 && _goal?.At is { } end && Cell(Ground(end)) == next ? Ground(end) - now : way;
    }

    private static Vector2 Swing(Vector2 way, int quarter) => quarter switch { 0 => way, 1 => new(-way.Y, way.X), 2 => new(way.Y, -way.X), _ => -way };

    // Look at the place when it is near or in sight, otherwise where the way goes.
    private void Turn(Vector2 way)
    {
        if (_view.Flat || _view.Eye == default || _noTurn > 30 || !_placed) { (_yaw, _pitch) = (0, 0); return; }
        if (_game.Tick % (2 * Sample) != 0) return;
        Vector3? look = _goal?.At is { } place && (Arrived || way == default) ? place : way != default ? _at + 8 * Vector3.Normalize(new(way.X, 0, way.Y)) + new Vector3(0, _view.Eye.Y - _at.Y, 0) : null;
        if (look is not { } point) { (_yaw, _pitch) = (0, 0); return; }
        var (yaw, pitch) = _view.Turn(point);
        if (Math.Abs(_yaw) > .01)
        {
            // Some cameras turn the other way, and some do not turn at all.
            float change = MathF.Abs(yaw) - MathF.Abs(_lastYaw);
            _away = change > .02f ? _away + 1 : 0;
            if (_away == 4) (_side, _away) = (-_side, 0);
            _noTurn = MathF.Abs(change) < .002f && MathF.Abs(yaw) > .3f ? _noTurn + 1 : 0;
        }
        _lastYaw = yaw;
        _yaw = Math.Clamp(yaw / 15, -.05, .05) * _side;
        // Only at the place itself does the height matter. Third-person cameras look down by themselves.
        _pitch = Arrived ? Math.Clamp(pitch / 20, -.03, .03) : 0;
    }

    // A game that moves in steps: find out what each of the four inputs does, then use them.
    private bool Input()
    {
        var input = GameInput.None;
        if (_game.Tick % StepPause == 0)
        {
            var now = Ground(_at);
            if (_asked is >= GameInput.North and <= GameInput.West && _placed)
            {
                var moved = now - _askedAt;
                if (moved.LengthSquared() > 1e-6f)
                {
                    _moves[_asked] = moved;
                    if (_cell == 0) { _cell = MathF.Max(MathF.Abs(moved.X), MathF.Abs(moved.Y)); Enter(now); }
                }
                else if (_moves.TryGetValue(_asked, out var known) && _cell > 0)
                {
                    var from = Cell(now);
                    _walls[(from, Cell(now + known))] = _game.Tick + 60 * Second;
                    _path.Clear();
                }
            }
            input = Choose(now);
            (_asked, _askedAt) = (input, now);
        }
        bool went = _session.Step(input);
        if (went) _inputs.Add(JsonValue.Create(input.ToString().ToLowerInvariant())!);
        return went;
    }

    private GameInput Choose(Vector2 now)
    {
        bool told = _goal?.Press > 0;
        if (told && (_goal!.At == null || Arrived) || Arrived && _random.Chance(.5f) || !_placed) return GameInput.Use;
        if (_goal == null && _random.Chance(.15f)) return GameInput.Use;
        GameInput[] unknown = [.. Enumerable.Range(1, 4).Select(i => (GameInput)i).Where(i => !_moves.ContainsKey(i))];
        if (unknown.Length > 0 && (_cell == 0 || _random.Chance(.4f))) return _random.Pick<GameInput>(unknown);
        if (_path.Count == 0) Plan(Target(now), true);
        if (_path.Count == 0) { _walls.Clear(); return _random.Pick<GameInput>([GameInput.North, GameInput.East, GameInput.South, GameInput.West, GameInput.Use]); }
        var way = Middle(_path[0]) - Middle(_here);
        foreach (var (input, moved) in _moves)
            if (Vector2.Dot(Vector2.Normalize(moved), Vector2.Normalize(way)) > .9f) return input;
        return unknown.Length > 0 ? _random.Pick<GameInput>(unknown) : (GameInput)(1 + _random.Next(4));
    }

    // ---------------------------------------------------------------- the report

    /// <summary>Let several players try, one after another, and sum up what they met. Null with a reason if nobody can play.</summary>
    public static JsonObject? Run(Game.Game game, int players, int most, string? files, List<PlaytestFault> faults, out string? unable)
    {
        unable = Unable(game);
        if (unable != null) return null;
        var stories = new List<Story>();
        bool goal = false;
        for (int n = 1; n <= players; n++)
        {
            Story story;
            var player = new FirstTimer(game, n, most, TimeSpan.FromSeconds(40));
            try { story = player.Play(); }
            catch (Exception e)
            {
                var crash = PlaytestCommand.Crash(e, game, " while somebody played it for the first time");
                (crash.Evidence!["player"], crash.Evidence["file"]) = (n, Save(player._inputs, n));
                // The tick is one of that player's, not of the replay.
                crash.Evidence["playerTick"] = game.Tick;
                faults.Add(crash with { Tick = null });
                story = new(n, game.Tick, "crash", player._setBacks, player._troubles, player._inputs);
            }
            goal |= player._shown.Count > 0;
            if (!goal)
            {
                unable = "The game does not say what the player has to do. Return the goal that the picture shows from CurrentGoal, with its place if a marker shows one. See docs/playtest.md.";
                return null;
            }
            if (player._me == null && !game.IsComplete)
            {
                unable = "State has no object that is the player. Add one, such as hero, with x, y and z.";
                return null;
            }
            stories.Add(story);
            if (story.Ended != "crash") Save(story.Inputs, n);
        }

        foreach (var group in stories.SelectMany(s => s.Troubles.Select(t => (Story: s, Trouble: t))).GroupBy(t => (t.Trouble.Code, Goal: Kind(t.Trouble.Goal))))
        {
            var worst = group.MaxBy(t => t.Trouble.Ticks);
            int[] who = [.. group.Select(t => t.Story.Player).Distinct()];
            faults.Add(Tell(worst.Trouble, worst.Story.Player, who, players, files));
        }
        return new()
        {
            ["players"] = players, ["finished"] = stories.Count(s => s.Ended == "finished"),
            ["runs"] = new JsonArray([.. stories.Select(s => (JsonNode)new JsonObject
            {
                ["player"] = s.Player, ["ended"] = s.Ended, ["seconds"] = PlaytestFault.Round((double)s.Ticks / Second, 1), ["setBacks"] = s.SetBacks,
                ["file"] = files == null ? null : File(files, s.Player)
            })])
        };

        string? Save(List<JsonNode> inputs, int n)
        {
            if (files == null) return null;
            Directory.CreateDirectory(files);
            string path = File(files, n);
            FirstTimer.Save(path, game.Seed, inputs);
            return path;
        }
    }

    /// <summary>Write the inputs of each tick as a file that mantis play --steps repeats.</summary>
    internal static void Save(string path, int seed, List<JsonNode> inputs)
    {
        var raw = new JsonArray();
        for (int i = 0; i < inputs.Count;)
        {
            int first = i;
            while (++i < inputs.Count && JsonNode.DeepEquals(inputs[i], inputs[first])) { }
            raw.Add((JsonNode)new JsonObject { ["ticks"] = i - first, ["input"] = inputs[first].DeepClone() });
        }
        System.IO.File.WriteAllText(path, RecordedPlay.Write(seed, [new JsonObject { ["inputs"] = raw }], inputs,
            input => input is JsonObject { Count: 0 } || input is JsonValue v && v.TryGetValue(out string? text) && text == "none"));
    }

    private static string File(string folder, int player) => Path.Combine(folder, $"first-time-player-{player}.json");

    private static PlaytestFault Tell(Trouble t, int player, int[] who, int players, string? files)
    {
        string some = who.Length == players ? players == 1 ? "The first-time player" : $"All {players} first-time players" : $"{who.Length} of {players} first-time players";
        string goal = t.Goal.Length == 0 ? "the start" : $"\"{t.Goal}\"";
        int seconds = t.Ticks / Second;
        // One player can be clumsy. All of them together are a stranger with the same question.
        string severity = who.Length == players && t.Code is not ("keepsFailing" or "noGoalShown") ? PlaytestFault.Fault : PlaytestFault.Warning;
        var (message, fix) = t.Code switch
        {
            "lost" => ($"{some} got lost at {goal}. In {seconds} seconds nothing brought them closer.",
                "Follow the player's file to that tick and look at the picture. Show the place with a marker, name the button, or open the way. After a minute without progress, let the line say it more plainly. If the goal takes time, count it down in the line."),
            "cannotLeave" => ($"{some} could not leave one place at {goal} and stood there for {seconds} seconds.",
                "Capture that tick with draw set to colliders to see what holds the player. Give every hole a way out."),
            "fellOut" => ($"{some} fell out of the level at {goal} and kept falling.",
                "Close the edge with something that shows it, or bring the player back when they fall."),
            "noGoalShown" => ($"{some} had nothing to do for {seconds} seconds after {goal}.",
                "Show the next goal as soon as the last one is reached. If the game does show one, return it from CurrentGoal."),
            "thrownBack" => ($"{some} lost {seconds} seconds of play by one failure at {goal}.",
                "Let the next try begin closer to the failure. Save when a goal is reached and before each danger."),
            _ => ($"{some} failed {t.Times} times at {goal} and gave up. This player is clumsy, so see whether a careful one passes.",
                "Show the danger before it hits, let the first meeting cost nothing, or make it easier after some failures.")
        };
        var evidence = new JsonObject { ["goal"] = t.Goal, ["players"] = PlaytestFault.List(who), ["player"] = player, ["playerTick"] = t.Tick, ["playerTime"] = PlaytestFault.Time(t.Tick), ["seconds"] = seconds };
        if (t.At is { } at) evidence["position"] = PlaytestFault.List([PlaytestFault.Round(at.X), PlaytestFault.Round(at.Y), PlaytestFault.Round(at.Z)]);
        if (files != null) evidence["file"] = File(files, player);
        return new("firstTime" + char.ToUpperInvariant(t.Code[0]) + t.Code[1..], severity, null, message, fix, evidence);
    }
}
