using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What something is made of, for steps, dust, traces and sound.</summary>
internal enum Stuff { Snow, Packed, Ice, Rock, Gravel, Stone, Polished, Wood, Metal, Cloth, Water, Slime }

/// <summary>A room or an open place, for echo, weather and warmth. The last one added that holds a point counts.</summary>
/// <param name="Echo">Which room it sounds like: "open", "tent", "cabin", "cave", "hall", "vault", "tunnel", "tower", "alley".</param>
internal sealed record Zone(string Name, Vector3 Low, Vector3 High, string Echo = "open")
{
    /// <summary>How well it keeps out wind and snow, from 0 to 1.</summary>
    public float Shelter { get; init; }
    /// <summary>Degrees Celsius that it is warmer than the air outside.</summary>
    public float Warmer { get; init; }
    public bool Holds(Vector3 at) => at.X >= Low.X && at.X <= High.X && at.Y >= Low.Y && at.Y <= High.Y && at.Z >= Low.Z && at.Z <= High.Z;
}

/// <summary>Something the hands can do. The one closest to the middle of the view within reach is offered to the player.</summary>
internal sealed class Handle(string id, Vector3 at, string text, Action<World>? use = null)
{
    public string Id { get; } = id;
    public Vector3 At { get; set; } = at;
    /// <summary>What it does, as a verb and a thing: "Lift the cloth".</summary>
    public string Text { get; set; } = text;
    public Action<World>? Use { get; } = use;
    /// <summary>How far the eyes may be away.</summary>
    public float Reach { get; init; } = 2.3f;
    /// <summary>How long the button must be held, in seconds. Zero is a press.</summary>
    public float Hold { get; init; }
    /// <summary>How the hand takes it, for Hands: "touch", "take", "pull", "turn", "wipe", "write", "strike".</summary>
    public string Grip { get; init; } = "touch";
    public Func<World, bool>? When { get; init; }
    /// <summary>It needs bare fingers: a knot, a match, a page, a cartridge. The mitts come off for it, and bare hands freeze.</summary>
    public bool Fine { get; init; }
    /// <summary>It can be used again and again.</summary>
    public bool Again { get; init; }
    /// <summary>It stays when another beat begins.</summary>
    public bool Stays { get; init; }
    public bool Used { get; set; }
    public bool Open(World world) => (Again || !Used) && (When == null || When(world));
}

/// <summary>What bodies stand on and bump into in one chapter, its rooms, and what the hands can reach.</summary>
internal sealed class Level(Place[] places)
{
    public Place[] Places { get; } = places;
    /// <summary>All solids, and every body that physics moves. Characters are <see cref="CharacterCapsule"/>s in it.</summary>
    public RigidWorld Rigid { get; } = new();
    /// <summary>The ground, or null where there is none, such as in a building.</summary>
    public Terrain? Ground { get; private set; }
    public List<Zone> Zones { get; } = [];
    /// <summary>How thick mist wants to lie at a place on the floor, from 0 to 2. Without it, 1 everywhere.</summary>
    public Func<Vector3, float>? Mist { get; set; }
    public List<Handle> Handles { get; } = [];
    /// <summary>How high snow lies where there is no land, such as in a tower without a roof, or NaN where there is none. Boots leave prints in it.</summary>
    public Func<float, float, float>? Snowy { get; set; }
    /// <summary>A storm is over: which way its wind went, and how many times longer than usual its drifts reach. The drifts of a level lie along it, whatever wind blows now.</summary>
    public (Vector2 Way, float Long)? Storm { get; set; }
    /// <summary>How far the wind has swept a place bare and polished it, from 0 to 1. No loose snow lies there, and boots leave no print.</summary>
    public Func<float, float, float>? Swept { get; set; }
    /// <summary>The same as the land shows it, which knows it only at its own points and draws a line between them. What lies on the land takes this, or its edges show.</summary>
    public float Bare(float x, float z)
    {
        if (Swept is not { } swept) return 0; if (Ground is not { CellSize: var cell }) return swept(x, z); float u = MathF.Floor(x / cell), v = MathF.Floor(z / cell), a = x / cell - u, b = z / cell - v; float At(float i, float j) => swept((u + i) * cell, (v + j) * cell);
        if (a == 0 && b == 0) return At(0, 0);
        return (At(0, 0) * (1 - a) + At(1, 0) * a) * (1 - b) + (At(0, 1) * (1 - a) + At(1, 1) * a) * b;
    }
    /// <summary>The vertex color of the land at a point.</summary>
    public Vector4 Shade(Vector3 at) => Shade(at, Snow.Shade(Lies(at)));
    public Vector4 Shade(Vector3 at, Vector4 kind) => Swept != null && kind.X > .9f ? Vector4.Lerp(kind, new(1, 1, 0, 0), Bare(at.X, at.Z)) : kind;
    /// <summary>What was pressed into the snow long before anybody came. <see cref="Tracks"/> takes it.</summary>
    public List<Press> Pressed { get; } = [];
    /// <summary>Loose things, ropes, ice walls, blocks to push. By Hands.</summary>
    public Toys Toys => field ??= new(this);
    /// <summary>The last loud thing that did not come from the player: where, how many metres it carries, and the tick.</summary>
    public (Vector3 At, float Loud, int Tick) Racket { get; set; }
    /// <summary>What is still to be built. One piece a tick while the page before a chapter is open.</summary>
    public Queue<Action> Later { get; } = new();
    /// <summary>Whoever draws the ground sets this, and the grey one is gone.</summary>
    public bool GroundDrawn { get; set; }
    /// <summary>The land with the snow on it, as it is drawn. A chapter that paints its land in its own way sets another one.</summary>
    public Blanket? Blanket { get; set; }

    private readonly Dictionary<int, Stuff> _stuff = []; private readonly Dictionary<int, Func<Vector3, Stuff>> _places = [];
    private readonly List<Grey> _greys = [];
    private Func<float, float, Stuff>? _ground; private int _groundId = -1;
    /// <summary>A plain stand-in for something that a piece will build. It is solid and drawn.</summary>
    internal readonly record struct Grey(Vector3 At, Vector3 Half, Quaternion Turn, Vector3 Colour);

    public void Lay(World world, bool now)
    {
        foreach (var place in Places) Later.Enqueue(() => place.Lay(world, this));
        while (now && Later.Count > 0) Later.Dequeue()();
    }
    public bool Ready => Later.Count == 0;
    public void Step() { if (Rigid.Count > 0) Rigid.Step(); }

    // ---- Building

    /// <summary>Hills, ice and valleys from a function of X and Z. North is -Z.</summary>
    /// <param name="cell">Metres between two points. One for a place to walk, eight or more for a landscape under a plane.</param>
    public Terrain Land(Func<float, float, float> height, Vector2 middle, float radius, float cell = 1, Func<float, float, Stuff>? stuff = null, float steepest = 1.2f)
    {
        Ground = new(height, cell, 4096, maxSlope: steepest); Ground.Stream(middle, radius); _groundId = Rigid.AddTerrain(Ground, .8f); _ground = stuff ?? ((_, _) => Stuff.Snow); return Ground;
    }

    /// <summary>A solid box between two corners. It is not drawn.</summary>
    public int Box(Vector3 low, Vector3 high, Stuff stuff = Stuff.Stone) => Solid([RigidShape.Box((high - low) / 2)], (low + high) / 2, null, stuff);

    /// <summary>A solid of any shape that never moves: <see cref="RigidShape.Triangles"/> for the inside of a cave, hulls for stones.</summary>
    public int Solid(ReadOnlySpan<RigidShape> shapes, Vector3 at, Quaternion? turn, Stuff stuff) { int id = Rigid.Add(RigidMotion.Static, shapes, at, turn, friction: stuff is Stuff.Ice or Stuff.Polished or Stuff.Slime ? .2f : .8f); _stuff[id] = stuff; return id; }
    /// <summary>Say what a body is made of that was added to <see cref="Rigid"/> in another way.</summary>
    public void Made(int body, Stuff stuff) => _stuff[body] = stuff;
    /// <summary>Say what a large body is made of, place by place.</summary>
    public void Made(int body, Func<Vector3, Stuff> stuff) => _places[body] = stuff;

    /// <summary>A box as a stand-in, solid and drawn. Replace it by the real thing.</summary>
    public int Stub(Vector3 low, Vector3 high, Stuff stuff = Stuff.Stone, float turn = 0)
    {
        var way = Exact.Turn(Vector3.UnitY, -turn); _greys.Add(new((low + high) / 2, (high - low) / 2, way, Shade(stuff))); return Solid([RigidShape.Box((high - low) / 2)], (low + high) / 2, way, stuff);
    }
    /// <summary>A stand-in for a slope from one point up to another, as wide as given. The points lie on its surface.</summary>
    public int Ramp(Vector3 from, Vector3 to, float wide, Stuff stuff = Stuff.Stone, float thick = .4f, bool drawn = true)
    {
        var way = to - from; float flat = MathF.Sqrt(way.X * way.X + way.Z * way.Z), length = way.Length(); var turn = Quaternion.Normalize(Exact.Mul(Exact.Turn(Vector3.UnitY, MathF.Atan2(-way.X, -way.Z)), Exact.Turn(Vector3.UnitX, MathF.Atan2(way.Y, flat))));
        var at = (from + to) / 2 - Exact.Rotate(Vector3.UnitY, turn) * (thick / 2); var half = new Vector3(wide / 2, thick / 2, length / 2); if (drawn) _greys.Add(new(at, half, turn, Shade(stuff))); return Solid([RigidShape.Box(half)], at, turn, stuff);
    }
    /// <summary>Four walls, a floor and a roof around an empty room, as stand-ins, with doors as gaps in the north and the south wall.</summary>
    public void Room(Vector3 low, Vector3 high, Stuff stuff, float northDoor = 0, float southDoor = 0, float doorHigh = 3, bool roof = true, float thick = .6f)
    {
        Stub(low - new Vector3(thick, thick, thick), new(high.X + thick, low.Y, high.Z + thick), stuff); if (roof) Stub(new(low.X - thick, high.Y, low.Z - thick), high + new Vector3(thick), stuff);
        Stub(new(low.X - thick, low.Y, low.Z), new(low.X, high.Y, high.Z), stuff); Stub(new(high.X, low.Y, low.Z), new(high.X + thick, high.Y, high.Z), stuff);
        Wall(low.Z - thick, northDoor); Wall(high.Z, southDoor);
        void Wall(float z, float door)
        {
            if (door <= 0) { Stub(new(low.X - thick, low.Y, z), new(high.X + thick, high.Y, z + thick), stuff); return; }
            float middle = (low.X + high.X) / 2; Stub(new(low.X - thick, low.Y, z), new(middle - door / 2, high.Y, z + thick), stuff); Stub(new(middle + door / 2, low.Y, z), new(high.X + thick, high.Y, z + thick), stuff);
            if (low.Y + doorHigh < high.Y) Stub(new(middle - door / 2, low.Y + doorHigh, z), new(middle + door / 2, high.Y, z + thick), stuff);
        }
    }

    /// <summary>A straight passage between two points on its floor, open at both ends, as stand-ins. It may climb.</summary>
    public void Tunnel(Vector3 from, Vector3 to, float wide, float high, Stuff floor, Stuff walls = Stuff.Rock)
    {
        Ramp(from, to, wide + 1, floor); var up = new Vector3(0, high + .4f, 0); Ramp(from + up, to + up, wide + 1, walls); var way = to - from; way.Y = 0; way = Vector3.Normalize(way); var side = new Vector3(-way.Z, 0, way.X) * (wide / 2 + .2f);
        Ramp(from + side + up, to + side + up, .4f, walls, high + .8f); Ramp(from - side + up, to - side + up, .4f, walls, high + .8f);
    }

    public Handle Add(Handle handle) { Handles.RemoveAll(h => h.Id == handle.Id); Handles.Add(handle); return handle; }

    // ---- Asking

    public Handle? Handle(string id) { foreach (var handle in Handles) if (handle.Id == id) return handle; return null; }
    /// <summary>What a body is made of, or the ground at a point.</summary>
    public Stuff Of(int body, Vector3 at) => body == _groundId && _ground != null ? _ground(at.X, at.Z) : _places.TryGetValue(body, out var made) ? made(at) : _stuff.GetValueOrDefault(body, Stuff.Stone);
    /// <summary>What the land is made of at a point, whatever stands on it.</summary>
    public Stuff Lies(Vector3 at) => _ground?.Invoke(at.X, at.Z) ?? Stuff.Stone;
    public Zone? Room(Vector3 at) { for (int i = Zones.Count - 1; i >= 0; i--) if (Zones[i].Holds(at)) return Zones[i]; return null; }
    private static readonly RigidFilter Still = new() { Dynamic = false };
    /// <summary>The floor below a point, or the point itself where there is none.</summary>
    public Vector3 Floor(Vector3 at, float up = 1.2f, float down = 6) => Rigid.CastRay(at + new Vector3(0, up, 0), at - new Vector3(0, down, 0), out var hit, Still) ? hit.Point : at;
    public bool Sees(Vector3 from, Vector3 to) => !Rigid.CastRay(from, to, out _, Still);
    public Vector3 On(float x, float z) => new(x, Ground?.Height(x, z) ?? 0, z);

    // ---- The grey stand-ins

    private static Vector3 Shade(Stuff stuff) => stuff switch
    {
        Stuff.Snow or Stuff.Packed => new(.86f, .89f, .93f), Stuff.Ice => new(.55f, .74f, .84f), Stuff.Rock or Stuff.Gravel => new(.22f, .21f, .21f), Stuff.Wood => new(.40f, .29f, .19f),
        Stuff.Metal => new(.34f, .36f, .38f), Stuff.Cloth => new(.46f, .42f, .33f), Stuff.Water => new(.03f, .07f, .10f), Stuff.Slime => new(.02f, .03f, .02f), Stuff.Polished => new(.19f, .21f, .22f), _ => new(.27f, .29f, .30f),
    };
    private static readonly Mesh Block = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .85f) };
    // Land that no chapter paints in its own way.
    private Blanket Plain()
    {
        Vector4 Colour(Vector3 at, Vector3 _) => Shade(at, Snow.Shade(_ground!(at.X, at.Z))); var last = _last; _last = null;
        return _plain = last != null && last.Again(this, Ground!, Colour) ? last : new(this, Ground!, Colour, Snow.Ground);
    }
    private Blanket? _plain, _last;
    /// <summary>What was laid before, whose snow this one may take over.</summary>
    public Level? Before { init => _last = value?._plain; }
    /// <summary>Lay the snow on the land before anybody looks at it.</summary>
    public IEnumerable<float> Snowfall() => Ground != null && !GroundDrawn ? (Blanket ??= Plain()).Load() : [];
    public void Draw(Scene scene, World world, in Sight sight)
    {
        if (_greys.Count > 0) scene.Batches.Add(new(Block, [.. CollectionsMarshal.AsSpan(_greys).ToArray().Select(g => new Instance(Matrix4x4.CreateScale(g.Half * 2) * Matrix4x4.CreateFromQuaternion(g.Turn) * Matrix4x4.CreateTranslation(g.At), new(g.Colour, 1)))]) { Id = "grey" });
        if (Ground != null && !GroundDrawn) (Blanket ??= Plain()).Draw(scene, world, sight.Eye);
    }
}

/// <summary>Where the picture is taken from, and what lights it. Whoever draws a lamp adds it to <paramref name="Lights"/>.</summary>
internal readonly record struct Sight(Vector3 Eye, Vector3 Forward, float Tick, float Blend, List<LocalLight> Lights)
{
    public float Seconds => Tick / 60;
}

/// <summary>A part of a chapter's scenery: its solids, what moves in it and how it looks.</summary>
internal abstract class Place
{
    /// <summary>Build solids, rooms and handles that always stay, always in the same way. Put slow parts into <see cref="Level.Later"/>.</summary>
    public abstract void Lay(World world, Level level);
    public virtual void Tick(World world) { }
    /// <summary>Build meshes and read assets, one step of less than 30 ms at a time, and yield how much is done. <see cref="Draw"/> must also work without it.</summary>
    public virtual IEnumerable<float> Load(World world) => [];
    /// <summary>Add this place to the picture, and its lamps to <see cref="Sight.Lights"/>. Skip what the eye cannot see.</summary>
    public virtual void Draw(Scene scene, World world, in Sight sight) { }
    /// <summary>
    /// Add one piece of everything that this place shows only now and then or only from close by, wherever it lies. Nobody sees this picture: the hosts build the
    /// shaders for it behind the page, see <see cref="ProjectGame.Ahead"/>. Art/late.cs lists what is still missing.
    /// </summary>
    public virtual void Every(Scene scene) { }
}

/// <summary>A place out of plain boxes, for as long as nobody has built it.</summary>
internal sealed class Rough(Action<World, Level> lay) : Place { public override void Lay(World world, Level level) => lay(world, level); }
