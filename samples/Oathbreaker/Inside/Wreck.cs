using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The brittle things of one room: burnt pews and rotten coffins that a heavy blow, a thrown body or a roll goes right through, and skulls that get in the way of a
/// foot. What breaks flies and lies where it falls. The rules run this and the picture only reads it.
/// </summary>
internal sealed class Wreck(Wreck.Thing[] things, Wreck.Part[] toys, Vector3 low, Vector3 high)
{
    /// <summary>A carved piece and where it is. The tint is made of its luck, soot, dust and light, as everywhere.</summary>
    public readonly record struct Part(string Name, Matrix4x4 Place, Vector4 Tint);
    /// <summary>Something that can break: the box in which it stands, what one hears, and the parts into which it falls. Those that are tipped stand by themselves.</summary>
    public sealed record Thing(Vector3 At, float Turn, Vector3 Size, string Cue, Part[] Parts, params int[] Tipped);
    /// <summary>A part that has come loose.</summary>
    public sealed class Piece
    {
        public required Part Of; public required Matrix4x4 Shape; public int Body = -1; public Vector3 Was, At; public Quaternion Turned, Turn; public float Last; public int Slow; public bool Rests, Landed, Toy;
        public Matrix4x4 Place(float blend) => Shape * Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Turned, Turn, blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(Was, At, blend));
    }

    private readonly (int From, int To)[] _solids = new (int, int)[things.Length]; private readonly int[] _props = new int[things.Length];
    private Level _level = null!; private RigidWorld? _physics; private int _time; private uint _dice;
    public bool[] Gone { get; } = new bool[things.Length];
    public List<Piece> Pieces { get; } = [];
    public Thing[] Things => things;

    private float Dice() { _dice = _dice * 1664525 + 1013904223; return (_dice >> 8) / 16777216f; }
    private Vector3 Dice3() => new(Dice() * 2 - 1, Dice() * 2 - 1, Dice() * 2 - 1);
    private bool Holds(Vector3 at) => at.X > low.X && at.Y > low.Y && at.Z > low.Z && at.X < high.X && at.Y < high.Y && at.Z < high.Z;

    /// <summary>Set everything up again. Called after every reset.</summary>
    public void Lay(Level level)
    {
        (_level, _physics, _time, _dice) = (level, null, 0, 41); Array.Clear(Gone); Pieces.Clear();
        for (int i = 0; i < things.Length; i++) { var thing = things[i]; int from = level.Solids.Count; Crypt.Turned(level, thing.At, thing.Turn, thing.Size.X, thing.Size.Z, thing.Size.Y); _solids[i] = (from, level.Solids.Count); }
        foreach (var toy in toys)
        {
            // What would stick in a wall or in a chest is left out, but the dead lie in their coffins.
            var piece = Loosen(toy, true); bool inside = false, own = false; for (int i = 0; i < level.Solids.Count && !inside; i++) { var gap = Vector3.Abs(piece.At - level.Solids[i].Center) - level.Solids[i].HalfSize; if (Max(gap.X, Max(gap.Y, gap.Z)) > (Array.Exists(_solids, s => i >= s.From && i < s.To) ? 0 : .06f)) continue; if (Array.Exists(_solids, s => i >= s.From && i < s.To)) own = true; else inside = true; }
            if (!inside || own) Pieces.Add(piece);
        }
    }

    /// <summary>A heavy blow lands. True if there was something to break.</summary>
    public bool Smash(World world, Vector3 at, Vector3 way)
    {
        if (!Holds(at) || At(at, .15f) is not (>= 0 and int thing)) return false; Break(world, thing, at, way, 1); return true;
    }
    /// <summary>The thing that stands at a point, or -1.</summary>
    private int At(Vector3 at, float near)
    {
        for (int i = 0; i < Gone.Length; i++)
        {
            if (!Gone[i] && at.Y > things[i].At.Y - .1f && at.Y < things[i].At.Y + things[i].Size.Y + .35f && Within(things[i], at, near)) return i;
        }
        return -1;
    }
    private static bool Within(Thing thing, Vector3 at, float near = .01f)
    {
        var p = Vector3.Transform(at - thing.At, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -thing.Turn)); return Vector3.Distance(p, Vector3.Clamp(p, new(-thing.Size.X, 0, -thing.Size.Z), thing.Size)) < near;
    }

    private static Piece Loosen(in Part part, bool toy = false)
    {
        var box = Hull(part.Name); var turn = Quaternion.CreateFromRotationMatrix(part.Place); var at = Vector3.Transform(box.Middle, part.Place);
        return new() { Of = part, Shape = Matrix4x4.CreateTranslation(-box.Middle), Was = at, At = at, Turned = turn, Turn = turn, Toy = toy, Rests = toy };
    }

    private void Break(World world, int index, Vector3 at, Vector3 way, float force)
    {
        way.Y = 0; way = way.LengthSquared() > 1e-4f ? Vector3.Normalize(way) : Vector3.UnitZ; var physics = Physics(); var thing = things[index]; Gone[index] = true; for (int i = _solids[index].From; i < _solids[index].To; i++) _level.Solids[i] = Level.Nowhere; physics.SetEnabled(_props[index], false);
        world.Say(thing.Cue, at, way * .6f + Vector3.UnitY, force);
        // Whatever lies in it goes with it.
        foreach (var toy in Pieces) if (toy.Toy && toy.Rests && Within(thing, toy.At)) { float near = Math.Clamp(1.35f - .8f * Vector3.Distance(toy.At, at), .3f, 1) * force; Wake(toy, way * (1.4f + 2.2f * Dice()) * near + new Vector3(0, 1.6f + 2 * Dice(), 0) * near, Dice3() * 8 * near); }
        for (int i = 0; i < thing.Parts.Length; i++)
        {
            // What is close to the blow flies far, the rest only loses its hold.
            var piece = Loosen(thing.Parts[i]); float near = Math.Clamp(1.35f - .8f * Vector3.Distance(piece.At, at), .22f, 1) * force; var speed = way * (1.0f + 2.4f * Dice()) * near + new Vector3(0, .5f + 2.2f * Dice(), 0) * near + Dice3() * .8f * near; var spin = (Vector3.Cross(Vector3.UnitY, way) * (1 + 2 * Dice()) + Dice3() * 3) * near;
            // Ends stand on their own feet, so they are tipped away from the middle.
            if (Array.IndexOf(thing.Tipped, i) >= 0) spin += Vector3.Transform(new(0, 0, Vector3.Dot(piece.At - thing.At, Vector3.Transform(Vector3.UnitX, piece.Turn)) < 0 ? 2.4f : -2.4f), piece.Turn);
            Wake(piece, speed, spin); Pieces.Add(piece);
        }
    }
    private void Wake(Piece piece, Vector3 speed, Vector3 spin)
    {
        var physics = Physics(); if (piece.Body < 0) { var (_, half, turn, round) = Hull(piece.Of.Name); piece.Body = physics.Add(RigidMotion.Dynamic, [round > 0 ? RigidShape.Sphere(round) : RigidShape.Box(half, rotation: turn, density: .7f)], piece.At, piece.Turn, round > 0 ? .5f : .7f, round > 0 ? .25f : .06f); } else physics.SetMotion(piece.Body, RigidMotion.Dynamic);
        physics.SetVelocity(piece.Body, speed, spin); (piece.Rests, piece.Landed, piece.Slow, piece.Last) = (false, false, 0, speed.Length());
    }

    /// <summary>The smallest box around each kind of part, or a ball for what rolls.</summary>
    private static (Vector3 Middle, Vector3 Half, Quaternion Turn, float Round) Hull(string name)
    {
        if (Hulls.TryGetValue(name, out var known)) return known; var piece = Fittings.Load(name.StartsWith("skull") || name == "long_bone" ? "leavings" : "wreck")[name]; var points = piece.Levels[^1].Vertices.Select(v => v.Position).ToArray();
        if (name.StartsWith("skull")) return Hulls[name] = ((piece.Low + piece.High) / 2, default, Quaternion.Identity, (piece.High - piece.Low).X * .46f);
        (Vector3, Vector3, Quaternion, float) best = default; float least = float.MaxValue;
        foreach (var axis in (Vector3[])[Vector3.UnitY, Vector3.UnitX]) for (int degrees = -20; degrees <= 20; degrees++)
        {
            var turn = Quaternion.CreateFromAxisAngle(axis, degrees * PI / 180); var back = Quaternion.Conjugate(turn); Vector3 a = new(9), b = new(-9); foreach (var p in points) { var q = Vector3.Transform(p, back); (a, b) = (Vector3.Min(a, q), Vector3.Max(b, q)); }
            var size = b - a; float bulk = size.X * size.Y * size.Z; if (bulk < least - 1e-6f) (least, best) = (bulk, (Vector3.Transform((a + b) / 2, turn), Vector3.Max(size / 2 * new Vector3(.94f, .94f, .94f), new(.012f)), turn, 0));
        }
        return Hulls[name] = best;
    }
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (Vector3 Middle, Vector3 Half, Quaternion Turn, float Round)> Hulls = [];

    private RigidWorld Physics()
    {
        if (_physics != null) return _physics; var w = _physics = new RigidWorld { SleepVelocity = .16f, SleepSeconds = .25f, Substeps = 2, LinearDamping = .15f, AngularDamping = 1.1f, RollingResistance = .12f };
        for (int i = 0; i < _level.Solids.Count; i++)
        {
            var box = _level.Solids[i]; if (box.Center.Y < -500 || Array.Exists(_solids, s => i >= s.From && i < s.To)) continue; Vector3 a = Vector3.Max(box.Center - box.HalfSize, low - Vector3.One), b = Vector3.Min(box.Center + box.HalfSize, high + Vector3.One); if (a.X >= b.X || a.Y >= b.Y || a.Z >= b.Z) continue;
            w.Add(RigidMotion.Static, [RigidShape.Box((b - a) / 2)], (a + b) / 2, friction: .8f);
        }
        for (int i = 0; i < _props.Length; i++) { var (at, turn, size) = (things[i].At, things[i].Turn, things[i].Size); _props[i] = w.Add(RigidMotion.Static, [RigidShape.Box(size with { Y = size.Y / 2 })], at + new Vector3(0, size.Y / 2, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn), friction: .8f); if (Gone[i]) w.SetEnabled(_props[i], false); }
        return w;
    }

    public void Tick(World world)
    {
        _time++;
        foreach (var f in world.Fighters)
        {
            if (!Holds(f.Feet + new Vector3(0, .2f, 0))) continue; var speed = ((f.Feet - f.Before) * 60) with { Y = 0 }; float fast = speed.Length(); var rolls = f.Rolls; bool thrown = f.Doing is Doing.Down or Doing.Dead && f.Since < 60;
            if (fast is > .9f and < 20) foreach (var toy in Pieces)
            {
                if (!toy.Toy || !toy.Rests) continue; var off = toy.At - f.Feet; if (off.Y is < -.2f or > .5f) continue; off.Y = 0; float far = off.Length(); if (far > .27f || Vector3.Dot(off, speed) < 0) continue;
                Wake(toy, speed * (.75f + .55f * Dice()) + off / Max(far, .05f) * .9f + new Vector3(0, Min(2.2f, fast * .25f) * (.5f + Dice()), 0), Vector3.Cross(Vector3.UnitY, speed) * 4 + Dice3() * 5); world.Say("bones", toy.At, Vector3.UnitY, Math.Clamp(fast * .055f, .05f, .3f), f.Id);
            }
            // A roll breaks what lies ahead of it, not what it leaves behind.
            if (rolls != default) { var ahead = f.Feet + new Vector3(0, .45f, 0) + rolls * .25f; if (At(ahead, .32f) is >= 0 and int hit) Break(world, hit, ahead, rolls, .7f); continue; }
            if (!thrown) continue; var body = f.Joint(Rig.Chest).Position; if (At(body, .45f) is >= 0 and int thing) Break(world, thing, body, body - f.Feet, .8f);
        }
        if (_physics == null || Pieces.TrueForAll(p => p.Rests)) return; _physics.Step(); int loud = 0;
        foreach (var piece in Pieces)
        {
            (piece.Was, piece.Turned) = (piece.At, piece.Turn); if (piece.Rests) continue; var body = _physics[piece.Body]; (piece.At, piece.Turn) = (body.Position, body.Orientation); float speed = body.Velocity.Length();
            if (!piece.Landed && piece.Last - speed > 1.2f) { piece.Landed = true; if (loud++ == 0) world.Say(piece.Toy || piece.Of.Name.StartsWith("skull") ? "bones" : "timber", piece.At, Vector3.UnitY, piece.Toy ? .12f : .3f); }
            piece.Slow = body.Sleeping || speed < .4f && piece.Landed || _time > 0 && speed < .1f ? piece.Slow + 1 : 0; if (piece.Slow > 40) { _physics.SetMotion(piece.Body, RigidMotion.Static); piece.Rests = true; (piece.Was, piece.Turned) = (piece.At, piece.Turn); } piece.Last = speed;
        }
    }

    /// <summary>What has come loose, each piece at the detail that its distance asks for.</summary>
    /// <param name="sunk">How far the ground of the picture lies below that of the rules.</param>
    public void Draw(Scene scene, Dictionary<string, Carving> kit, in Sight sight, Func<float, float, float>? sunk = null)
    {
        float blend = sight.Blend; var eye = sight.Eye; _lots.Clear();
        foreach (var piece in Pieces)
        {
            float far = Vector3.Distance(piece.At, eye), fine = piece.Toy ? 3.5f : 6; int level = far < fine ? 0 : far < fine * 3 ? 1 : 2; if (piece.Toy && far > 30) continue; var place = piece.Place(blend); if (sunk != null) place.M42 -= sunk(place.M41, place.M43) * Math.Clamp(1.8f - (piece.At.Y - low.Y) * 2, 0, 1);
            if (!_lots.TryGetValue((piece.Of.Name, level), out var lot)) _lots[(piece.Of.Name, level)] = lot = []; lot.Add(new(place, piece.Of.Tint));
        }
        foreach (var ((name, level), lot) in _lots) { var levels = kit[name].Levels; scene.Batches.Add(new(levels[Math.Min(level, levels.Length - 1)], [.. lot])); }
        // The parts of what still stands are kept ready behind the eye, so that nothing has to load in the moment of the blow.
        Instance[]? hidden = null; _ready.Clear(); for (int i = 0; i < things.Length; i++) if (!Gone[i] && Vector3.DistanceSquared(things[i].At, eye) < 64) foreach (var part in things[i].Parts) if (!_lots.ContainsKey((part.Name, 0)) && _ready.Add(part.Name)) scene.Batches.Add(new(kit[part.Name].Levels[0], hidden ??= [new(Matrix4x4.CreateScale(.01f) * Matrix4x4.CreateTranslation(eye - 2 * sight.Forward), Vector4.One)]) { Passes = RenderPass.Color });
    }
    private readonly SortedDictionary<(string, int), List<Instance>> _lots = []; private readonly HashSet<string> _ready = [];
}
