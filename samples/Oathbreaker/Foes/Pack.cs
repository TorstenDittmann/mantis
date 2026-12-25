using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Core;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What all vampires of one world share: the map they walk by, the noises they hear, who has been told about the knight, and
/// whose turn it is to attack. One or two strike at a time. The others wait, and the longest wait and the best place win the next turn.
/// </summary>
internal sealed class Pack
{
    private static readonly ConditionalWeakTable<World, Pack> All = [];
    public static Pack Of(World world) => All.GetValue(world, w => new(w));
    /// <summary>Begin again, after the world was reset.</summary>
    public static void Forget(World world) => All.Remove(world);

    private readonly World _world; private int _tick = -1; private readonly PhysicsBox[] _solids;
    private NavMesh? _map; private NavCrowd? _crowd; private readonly Dictionary<Fighter, int> _walkers = []; private readonly Dictionary<Fighter, (Vector3 Goal, int Since)> _goals = []; private readonly Dictionary<Fighter, int> _asked = [];
    private readonly List<(Fighter Who, int Since)> _turns = []; private readonly Dictionary<Fighter, (float Score, int Waits, int Asked)> _asks = []; private int _rest;
    private readonly List<(Noise Sound, float Stirs)> _noises = [], _told = [];
    private readonly Random _luck = new(1476);
    public Ears Ears { get; } = new();

    private Pack(World world) { _world = world; _solids = [.. world.Level.Solids]; }

    /// <summary>What can be heard in this tick, and how much more than a step it stirs somebody who sleeps.</summary>
    public IReadOnlyList<(Noise Sound, float Stirs)> Noises => _noises;
    /// <summary>How many may strike at the same time.</summary>
    public int Most { get; set; } = 2;

    /// <summary>Bring everything up to this tick. The first vampire that thinks does it for all.</summary>
    public void Tick()
    {
        if (_tick == _world.Tick) return; _tick = _world.Tick; Listen(); Turns(); if (_crowd != null) Walk();
    }

    // ------------------------------------------------------------------ noises

    /// <summary>A call that the others hear, such as a shriek.</summary>
    public void Call(Vector3 at, float radius) => _told.Add((new(at, radius, _tick), 4));

    private void Listen()
    {
        _noises.Clear(); _noises.AddRange(_told); _told.Clear(); Ears.Follow(_world.Facts); var hero = _world.Hero;
        foreach (var cue in _world.Echoes.Concat(_world.Cues))
        {
            float far = cue.Name switch { "step" => 1 + 11 * Max(0, cue.Strength - .35f), "land" => 5 + 5 * cue.Strength, "swing" => 6, "clash" or "parry" or "clang" or "thud" => 16, "hit" => 11, "bell" => 90, "gate" => 40, "door" => 12, "bones" => 3 + 11 * cue.Strength, "rubble" => 25, "drink" or "heal" => 4, _ => 0 };
            if (far > 0 && (cue.Who == hero.Id || cue.By == hero.Id || cue.Who == null)) _noises.Add((new(cue.At, far, _tick), cue.Name is "clash" or "parry" or "clang" or "hit" or "swing" ? 2.4f : 1));
        }
    }

    // ------------------------------------------------------------------ turns

    /// <summary>Ask for the next turn to attack. A higher score is a better place to attack from.</summary>
    /// <returns>Whether it may attack now.</returns>
    public bool Ask(Fighter who, float score)
    {
        foreach (var turn in _turns) if (turn.Who == who) return true;
        var old = _asks.GetValueOrDefault(who); _asks[who] = (score, old.Waits + 1, _tick); return false;
    }
    public bool Has(Fighter who) { foreach (var turn in _turns) if (turn.Who == who) return true; return false; }
    /// <summary>The attack is over, or it gave up. The next one waits a moment.</summary>
    public void Done(Fighter who, int rest = 0)
    {
        if (_turns.RemoveAll(t => t.Who == who) == 0) return; _asks.Remove(who); _rest = Math.Max(_rest, rest > 0 ? rest : 16 + _luck.Next(38));
    }

    private void Turns()
    {
        if (_rest > 0) _rest--; _turns.RemoveAll(t => !t.Who.Alive || t.Who.Doing is Doing.Broken || _tick - t.Since > 260 && t.Who.Doing != Doing.Moving);
        // Nobody joins in while the knight lies on the ground or is held by somebody.
        if (_rest > 0 || _turns.Count >= Most || _world.Hero.Doing is Doing.Caught or Doing.Dead) return;
        Fighter? best = null; float most = float.NegativeInfinity;
        foreach (var (who, ask) in _asks) { if (_tick - ask.Asked > 2 || !who.Alive) continue; float score = ask.Score + ask.Waits / 90f; if (score > most) (most, best) = (score, who); }
        if (best == null) return;
        // The second one joins later than the first, so that two blows never fall in the same moment.
        if (_turns.Count > 0 && _tick - _turns[^1].Since < 48) return;
        _turns.Add((best, _tick)); _asks.Remove(best);
    }

    // ------------------------------------------------------------------ ways

    private readonly List<Fighter> _gone = [];
    public NavMesh Map
    {
        get
        {
            if (_map != null) return _map;
            return _map = new(new(new(.34f, .92f, .34f), .41f), CollectionsMarshal.AsSpan(_world.Level.Solids), CollectionsMarshal.AsSpan(_world.Level.Ramps), 6);
        }
    }

    /// <summary>Walk to a place around everything that stands in the way. Returns the direction for this tick, up to length one.</summary>
    public Vector2 Way(Fighter who, Vector3 goal, float speed)
    {
        _crowd ??= new(Map) { Horizon = .8f, ArriveDistance = .15f, PlansPerTick = 3 };
        if (!_walkers.TryGetValue(who, out int id)) _walkers[who] = id = _crowd.Add(who.Feet, speed, .42f * who.Kind.Scale);
        _asked[who] = _tick;
        // Small changes of the goal are not worth a new plan.
        if (!_goals.TryGetValue(who, out var old) || Vector3.Distance(old.Goal, goal) > .45f) { _goals[who] = (goal, _tick); _crowd.SetGoal(id, goal); }
        // A way that ends too early deserves a second look, because rubble moves and doors open.
        else if (_tick - old.Since > 40 && _crowd[id].Path is { Complete: false }) { _goals[who] = (old.Goal, _tick); _crowd.ClearGoal(id); _crowd.SetGoal(id, old.Goal); }
        _crowd.SetSpeed(id, speed); var v = _crowd[id].Velocity; var way = new Vector2(v.X, v.Z) / speed; return way.LengthSquared() > 1 ? Vector2.Normalize(way) : way;
    }
    /// <summary>Whether a walk leads there that is not much longer than it looks.</summary>
    public bool Reaches(Vector3 from, Vector3 to) => Map.Walkable(from, to) || Map.FindPath(from, to) is { Complete: true } way && way.Length < 1.6f * Vector3.Distance(from, to) + 4;
    /// <summary>Whether a straight walk leads there.</summary>
    public bool Straight(Vector3 from, Vector3 to) => Map.Walkable(from, to);

    private readonly HashSet<PhysicsBox> _before = [], _after = []; private readonly SortedDictionary<(int, int), (Vector3 Min, Vector3 Max)> _soiled = [];
    private void Soil(PhysicsBox box)
    {
        if (box.Center.Y < -500) return; var cell = ((int)Floor(box.Center.X / 5), (int)Floor(box.Center.Z / 5)); _soiled[cell] = _soiled.TryGetValue(cell, out var b) ? (Vector3.Min(b.Min, box.Min), Vector3.Max(b.Max, box.Max)) : (box.Min, box.Max);
    }

    private void Walk()
    {
        var solids = _world.Level.Solids; _before.Clear(); _after.Clear();
        for (int i = 0; i < _solids.Length && i < solids.Count; i++) if (_solids[i] != solids[i]) { _before.Add(_solids[i]); _after.Add(solids[i]); _solids[i] = solids[i]; }
        if (_after.Count > 0)
        {
            // A pillar fell or a door opened. Rubble settles as many small boxes, most of them where they were, so only the ground that really changed is drawn again, a few metres at a time.
            foreach (var box in _before) if (!_after.Contains(box)) Soil(box); foreach (var box in _after) if (!_before.Contains(box)) Soil(box);
        }
        for (int n = 0; n < 2 && _soiled.Count > 0; n++) { var (cell, bounds) = _soiled.First(); _soiled.Remove(cell); _map!.Update(PhysicsBox.FromBounds(bounds.Min, bounds.Max), CollectionsMarshal.AsSpan(solids), CollectionsMarshal.AsSpan(_world.Level.Ramps)); }
        // Whoever has not asked for a way in a while, because the knight is rooms away, needs none, and stones that fall here would only have it searched again.
        foreach (var (who, id) in _walkers) if (_goals.ContainsKey(who) && _tick - _asked[who] > 60) { _crowd!.ClearGoal(id); _goals.Remove(who); }
        _gone.Clear(); foreach (var (who, id) in _walkers) if (who.Alive) _crowd!.Place(id, who.Feet); else { _crowd!.Remove(id); _gone.Add(who); }
        foreach (var who in _gone) { _walkers.Remove(who); _goals.Remove(who); _asked.Remove(who); }
        _crowd!.Step();
    }
}
