using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Places, the ways between them and the keys that open those ways. <see cref="Explore"/> plays through it like a
/// player who picks up every key. The generators check their levels with it, and a level made by hand can too.
/// </summary>
public sealed class LevelGraph
{
    private readonly List<(string Name, List<int> Keys, List<int> Links)> _places = [];
    private readonly List<(int A, int B, int Lock)> _links = [];

    public int Count => _places.Count;

    /// <summary>Returns the number of the place, counted from 0.</summary>
    /// <param name="name">Names the place when it cannot be reached.</param>
    public int AddPlace(string name, params ReadOnlySpan<int> keys)
    {
        ArgumentNullException.ThrowIfNull(name);
        _places.Add((name, [], []));
        foreach (int key in keys) AddKey(_places.Count - 1, key);
        return _places.Count - 1;
    }

    /// <summary>Lay a key in a place. It opens every link with the same lock and is never used up.</summary>
    public void AddKey(int place, int key)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(key);
        _places[Checked(place)].Keys.Add(key);
    }

    /// <summary>Join two places in both directions.</summary>
    /// <param name="key">The key that this way needs, or -1 for none.</param>
    public void Link(int a, int b, int key = -1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(key, -1);
        _places[Checked(a)].Links.Add(_links.Count);
        _places[Checked(b)].Links.Add(_links.Count);
        _links.Add((a, b, key));
    }

    private int Checked(int place) =>
        (uint)place < (uint)_places.Count ? place : throw new ArgumentOutOfRangeException(nameof(place), "No such place.");

    /// <summary>Walk from a place through everything that is open, and through locked ways once their key was found.</summary>
    public LevelReach Explore(int start)
    {
        Checked(start);
        var steps = new int[_places.Count];
        Array.Fill(steps, -1);
        steps[start] = 0;
        List<int> order = [start], keys = [];
        var waiting = new List<(int To, int Key, int Steps)>();
        for (int i = 0; i < order.Count; i++)
        {
            int at = order[i];
            foreach (int key in _places[at].Keys)
            {
                if (keys.Contains(key)) continue;
                keys.Add(key);
                foreach (var way in waiting)
                    if (way.Key == key) Enter(way.To, way.Steps);
            }
            foreach (int link in _places[at].Links)
            {
                var (a, b, key) = _links[link];
                int to = a == at ? b : a;
                if (key < 0 || keys.Contains(key)) Enter(to, steps[at] + 1);
                else waiting.Add((to, key, steps[at] + 1));
            }
        }
        var missing = new List<string>();
        for (int i = 0; i < _places.Count; i++)
        {
            if (steps[i] >= 0) continue;
            int needed = -1;
            foreach (var way in waiting)
                if (way.To == i && !keys.Contains(way.Key)) needed = way.Key;
            missing.Add(needed < 0 ? _places[i].Name : $"{_places[i].Name}, behind lock {needed}");
        }
        return new(steps, order, keys, missing);

        void Enter(int place, int distance)
        {
            if (steps[place] >= 0) return;
            steps[place] = distance;
            order.Add(place);
        }
    }
}

/// <summary>Where a player can get to.</summary>
public sealed class LevelReach
{
    private readonly int[] _steps;

    internal LevelReach(int[] steps, List<int> order, List<int> keys, List<string> missing) => (_steps, Order, Keys, Missing) = (steps, order, keys, missing);

    /// <summary>Every place can be reached.</summary>
    public bool Complete => Missing.Count == 0;
    /// <summary>The places in the order in which they open up.</summary>
    public IReadOnlyList<int> Order { get; }
    /// <summary>The keys in the order in which they are found.</summary>
    public IReadOnlyList<int> Keys { get; }
    /// <summary>The names of the places that stay out of reach, with the lock in front of them if there is one.</summary>
    public IReadOnlyList<string> Missing { get; }

    public bool Reached(int place) => _steps[place] >= 0;
    /// <summary>Ways to walk from the start, without detours for keys, or -1 out of reach.</summary>
    public int Steps(int place) => _steps[place];
}

/// <summary>A place on the floor of a level, for the feet.</summary>
public readonly record struct LevelGoal(string Name, Vector3 Position);

/// <summary>A level as boxes and ramps, for physics, navigation and simple drawing.</summary>
public sealed class LevelShell
{
    internal LevelShell(PhysicsBox[] floors, PhysicsBox[] walls, WalkRamp[] ramps, PhysicsBox[] doors, LevelGoal[] goals) =>
        (Floors, Walls, Solids, Ramps, Doors, Goals) = (floors, walls, [.. floors, .. walls], ramps, doors, goals);

    public PhysicsBox[] Floors { get; }
    public PhysicsBox[] Walls { get; }
    /// <summary>Floors and walls.</summary>
    public PhysicsBox[] Solids { get; }
    public WalkRamp[] Ramps { get; }
    /// <summary>What fills each doorway while its door is shut, in the order of the level's doors. Not part of <see cref="Solids"/>.</summary>
    public PhysicsBox[] Doors { get; }
    /// <summary>A place to stand in everything that must be reached. The first one is the start.</summary>
    public LevelGoal[] Goals { get; }

    public NavMesh BuildNavMesh(NavBody body) => new(body, Solids, Ramps);

    /// <summary>
    /// The goals that a body cannot walk to from the first one. Run it with the body of the game in a test, because a wide
    /// body does not fit through every door.
    /// </summary>
    public IReadOnlyList<LevelGoal> Unreachable(NavMesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        if (Goals.Length == 0) return [];
        var reached = mesh.Reaches(Goals[0].Position, [.. Goals.Select(g => g.Position)]);
        return [.. Goals.Where((_, i) => !reached[i])];
    }
}
