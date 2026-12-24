using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>A body that physics moves, with its place in the last two ticks for drawing.</summary>
internal class Adrift(int body, RigidWorld rigid)
{
    public int Body { get; } = body;
    public Vector3 At { get; private set; } = rigid[body].Position;
    public Quaternion Turn { get; private set; } = rigid[body].Orientation;
    private Vector3 _at = rigid[body].Position; private Quaternion _turn = rigid[body].Orientation;
    public void Follow(RigidWorld rigid) { var now = rigid[Body]; (_at, _turn, At, Turn) = (At, Turn, now.Position, now.Orientation); }
    public Matrix4x4 Pose(float blend) => Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(Quaternion.Slerp(_turn, Turn, blend))) * Matrix4x4.CreateTranslation(Vector3.Lerp(_at, At, blend));
    public (Vector3 At, Quaternion Turn) Place(float blend) => (Vector3.Lerp(_at, At, blend), Quaternion.Normalize(Quaternion.Slerp(_turn, Turn, blend)));
    public Vector3 Out(Vector3 local) => At + Rotate(local, Turn);
    public Vector3 In(Vector3 world) => Rotate(world - At, Back(Turn));
}

/// <summary>A cake of sea ice. It floats, tilts under weight, grinds on its neighbours and breaks.</summary>
internal sealed class Floe(int body, RigidWorld rigid, Vector2[] rim, float thick, uint seed, bool held) : Adrift(body, rigid)
{
    /// <summary>Its outline from above around <see cref="Adrift.At"/>, convex, clockwise seen from above.</summary>
    public Vector2[] Rim { get; } = rim;
    public float Thick { get; } = thick;
    public uint Seed { get; } = seed;
    /// <summary>Part of the closed pack beside the lead, which does not move.</summary>
    public bool Held { get; } = held;
    /// <summary>Where the pack wants it to be.</summary>
    public Vector2 Home { get; set; } = new(rigid[body].Position.X, rigid[body].Position.Z);
    public float Radius { get; } = rim.Max(p => MathF.Sqrt(p.X * p.X + p.Y * p.Y));
    public bool Gone { get; set; }
    /// <summary>Somebody walks on it, so it is drawn as flat as it is.</summary>
    public bool Flat { get; init; }
    /// <summary>Which way it moves when the ice breathes, and when.</summary>
    public Vector2 Sway { get; init; }
    public float Phase { get; init; }
}

/// <summary>The sea of chapter 1 with its ice: water that carries boats and floes, the pack that opens and closes, and what swims below.</summary>
internal sealed class Sea : Place
{
    public Water Water { get; private set; } = null!;
    public Buoyancy Floats { get; private set; } = null!;
    public List<Floe> Floes { get; } = [];
    public List<Whaleboat> Boats { get; } = [];
    /// <summary>How hard the pack presses together, from 0 to 1. The leads are narrower then.</summary>
    public float Press { get; set; }
    /// <summary>The wave of the falling cliff: where its crest is on Z, and how high. It runs south.</summary>
    public float Wave { get; private set; } = float.NaN;
    private RigidWorld _rigid = null!; private Level _level = null!;

    public const int IceLayer = 3, BoatLayer = 4;

    public override void Lay(World world, Level level)
    {
        (_level, _rigid) = (level, level.Rigid);
        var bed = new WaterBed(new(-320, -140), 640, level.Ground!.Height, 321);
        Water = new(0, new WaterWaves(new(.25f, -1), 19, .22f, choppiness: .4f), bed) { Ripples = new(160, .4f) { WaveSpeed = 4.2f, Fade = 5 } };
        Floats = new(_rigid, Water) { Drag = 1 }; Freeze();
    }

    // The pack is a pattern of cells like the cracks of a dry lake. The lead is cut through it.
    private void Freeze()
    {
        const float cell = 12.5f; const uint seed = 77; var cells = new Dictionary<(int, int), Vector2>();
        Vector2 Seed(int i, int j) { if (!cells.TryGetValue((i, j), out var p)) cells[(i, j)] = p = new((i + .12f + .76f * SeededNoise.At(i, j, 0, seed)) * cell, (j + .12f + .76f * SeededNoise.At(i, j, 1, seed)) * cell); return p; }
        for (int j = -3; j < 26; j++) for (int i = -12; i < 12; i++)
        {
            var middle = Seed(i, j); var (far, half, _) = South.Find(middle.X, middle.Y); float loose = SeededNoise.At(i, j, 2, seed), open = SeededNoise.Value(middle / 60, 31);
            if (Near(middle, new(South.Brig.X, South.Brig.Z)) || middle.Y < -14 || far > 78) continue;
            // Cells near the lead keep their shape up to its edge, so the way through is as wide as the map says.
            if (far < half + 1.6f || open < .20f && loose < .8f) continue;
            var shape = new List<Vector2> { new(-cell, -cell), new(cell, -cell), new(cell, cell), new(-cell, cell) };
            for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) if (a != 0 || b != 0) { var to = Seed(i + a, j + b) - middle; float length = MathF.Sqrt(to.X * to.X + to.Y * to.Y); Cut(shape, to / length, length / 2 - (.22f + .5f * loose)); }
            // The nearest point of the lead cuts too.
            var at = South.At(South.Find(middle.X, middle.Y).Along); var way = new Vector2(at.X, at.Z) - middle; float gap = MathF.Sqrt(way.X * way.X + way.Y * way.Y); Cut(shape, way / gap, gap - half);
            // Corners are ground off.
            for (int c = 0; c < 3; c++) { float turn = SeededNoise.At(i, j, 5 + c, seed) * MathF.Tau; var (s, k) = SinCos(turn); var edge = new Vector2(k, s); float reach = shape.Max(p => p.X * edge.X + p.Y * edge.Y); Cut(shape, edge, reach - .9f); }
            if (Area(shape) < 9) continue; bool held = far > half + 30; Add(shape, middle, 1.0f + .5f * SeededNoise.At(i, j, 3, seed), SeededNoise.Hash(i, j, 9, seed), held, way / gap * (.5f + .5f * loose), SeededNoise.At(i, j, 4, seed));
        }
        static bool Near(Vector2 p, Vector2 brig) => MathF.Abs(p.X - brig.X) < 34 && MathF.Abs(p.Y - brig.Y) < 18;
    }

    internal static float Area(IReadOnlyList<Vector2> p) { float sum = 0; for (int i = 0; i < p.Count; i++) { var (a, b) = (p[i], p[(i + 1) % p.Count]); sum += a.X * b.Y - b.X * a.Y; } return MathF.Abs(sum) / 2; }
    /// <summary>Keep the part of a convex outline on the near side of a line.</summary>
    internal static void Cut(List<Vector2> shape, Vector2 normal, float far)
    {
        var old = shape.ToArray(); shape.Clear();
        for (int i = 0; i < old.Length; i++)
        {
            Vector2 a = old[i], b = old[(i + 1) % old.Length]; float da = a.X * normal.X + a.Y * normal.Y - far, db = b.X * normal.X + b.Y * normal.Y - far; if (da <= 0) shape.Add(a);
            if (da < 0 && db > 0 || da > 0 && db < 0) { float t = da / (da - db); shape.Add(new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t)); }
        }
    }

    private Floe? Add(List<Vector2> shape, Vector2 middle, float thick, uint seed, bool held, Vector2 sway, float phase, bool flat = false, Quaternion? turn = null, float height = float.NaN)
    {
        for (int i = shape.Count - 1; i >= 0; i--) { var d = shape[i] - shape[(i + 1) % shape.Count]; if (d.X * d.X + d.Y * d.Y < .09f) shape.RemoveAt(i); } if (shape.Count < 3) return null;
        // Around the middle of the area, so that it lies level.
        Vector2 sum = default; float whole = 0; for (int i = 0; i < shape.Count; i++) { var (a, b) = (shape[i], shape[(i + 1) % shape.Count]); float cross = a.X * b.Y - b.X * a.Y; whole += cross; sum += (a + b) * cross; } sum /= 3 * whole; var rim = shape.Select(p => p - sum).ToArray(); middle += sum;
        const float density = .74f; float top = thick * (1 - density); var points = new Vector3[rim.Length * 2]; for (int i = 0; i < rim.Length; i++) { points[i] = new(rim[i].X, thick / 2, rim[i].Y); points[i + rim.Length] = new(rim[i].X * .94f, -thick / 2, rim[i].Y * .94f); }
        int body = _rigid.Add(held ? RigidMotion.Static : RigidMotion.Dynamic, [RigidShape.Convex(ConvexHull.FromPoints(points), density: density)], new(middle.X, float.IsNaN(height) ? top - thick / 2 : height, middle.Y), turn, friction: .25f, layer: IceLayer);
        _level.Made(body, Stuff.Snow); var floe = new Floe(body, _rigid, rim, thick, seed, held) { Sway = sway, Phase = phase, Flat = flat }; Floes.Add(floe); return floe;
    }

    /// <summary>Put a floe somewhere, such as the ice at the edge of a beach. The outline goes around zero.</summary>
    public Floe Set(List<Vector2> rim, Vector2 middle, float thick, uint seed) => Add(rim, middle, thick, seed, false, default, 0, true)!;

    /// <summary>Break a floe along a line through a point. Returns the pieces.</summary>
    public Floe[] Break(World world, Floe floe, Vector3 at, float turn, float kick = 1)
    {
        if (floe.Gone || floe.Held) return []; floe.Gone = true; Floes.Remove(floe); var state = _rigid[floe.Body]; var local = floe.In(at); var (s, c) = SinCos(turn); var parts = new List<Floe>(); _rigid.SetEnabled(floe.Body, false);
        var lines = floe.Radius > 5 ? new[] { (new Vector2(c, s), 1), (new Vector2(-s, c), 2) } : [(new Vector2(c, s), 1)]; var shapes = new List<List<Vector2>> { floe.Rim.ToList() };
        foreach (var (normal, _) in lines) shapes = [.. shapes.SelectMany(shape => { float far = local.X * normal.X + local.Z * normal.Y; var a = shape.ToList(); Cut(a, normal, far - .06f); var b = shape.ToList(); Cut(b, -normal, -far - .06f); return new[] { a, b }; }).Where(p => p.Count > 2 && Area(p) > 1.5f)];
        foreach (var shape in shapes)
        {
            Vector2 mean = default; foreach (var p in shape) mean += p; mean /= shape.Count; var origin = floe.Out(default); var piece = Add([.. shape.Select(p => { var o = Rotate(new(p.X, 0, p.Y), Upright(state.Orientation)); return new Vector2(o.X, o.Z); })], new(origin.X, origin.Z), floe.Thick, SeededNoise.Hash((int)floe.Seed, parts.Count, 1, 5), false, floe.Sway * .3f, floe.Phase, height: origin.Y); if (piece == null) continue;
            var away = Rotate(new(mean.X, 0, mean.Y), state.Orientation); float length = MathF.Max(.5f, Length(away)); _rigid.SetVelocity(piece.Body, state.Velocity + Scale(away, kick * .9f / length) + new Vector3(0, .8f * kick, 0), Scale(new(away.Z, 0, -away.X), kick * .35f / length)); parts.Add(piece);
        }
        world.Say("crack", at, Vector3.UnitY, 1.5f * kick, "floe"); Water.Ripples!.Splash(new(at.X, at.Z), 2.5f, .6f * kick); return [.. parts];
        // Only the turn around the vertical survives in the outline.
        static Quaternion Upright(Quaternion q) { float n = MathF.Sqrt(q.Y * q.Y + q.W * q.W); return n < 1e-3f ? Quaternion.Identity : new(0, q.Y / n, 0, q.W / n); }
    }

    /// <summary>The floe under a point, or null.</summary>
    public Floe? Under(Vector3 at, float margin = 0) { foreach (var floe in Floes) if (Inside(floe, at, margin)) return floe; return null; }
    public static bool Inside(Floe floe, Vector3 at, float margin) => Gap(floe, at) < margin;
    /// <summary>How far a point is outside a floe's rim, seen from above. Negative is inside.</summary>
    public static float Gap(Floe floe, Vector3 at)
    {
        float dx = at.X - floe.At.X, dz = at.Z - floe.At.Z; if (dx * dx + dz * dz > (floe.Radius + 12) * (floe.Radius + 12)) return 99; var p = floe.In(at with { Y = floe.At.Y }); float worst = -99;
        for (int i = 0; i < floe.Rim.Length; i++) { Vector2 a = floe.Rim[i], b = floe.Rim[(i + 1) % floe.Rim.Length], d = b - a; float length = MathF.Sqrt(d.X * d.X + d.Y * d.Y); worst = MathF.Max(worst, ((p.X - a.X) * d.Y - (p.Z - a.Y) * d.X) / length); } return worst;
    }

    /// <summary>A cliff has fallen into the sea. A wave comes south from there.</summary>
    public void Surge(float from) => Wave = from;

    public override void Tick(World world)
    {
        foreach (var floe in Floes) if (!floe.Held) floe.Follow(_rigid); foreach (var boat in Boats) boat.Follow(_rigid);
        // The pack breathes: leads close and open again, slowly enough to wait for.
        foreach (var floe in Floes)
        {
            if (floe.Held) continue; var state = _rigid[floe.Body]; var (s, _) = SinCos(world.Tick / 60f / 15 * MathF.Tau + floe.Phase * 1.5f); var want = floe.Home + floe.Sway * ((.5f + .5f * s) * 1.1f * Press); float x = want.X - state.Position.X, z = want.Y - state.Position.Z, far = MathF.Sqrt(x * x + z * z), pull = state.Mass * MathF.Min(1, far) * .22f / MathF.Max(.01f, far);
            _rigid.ApplyForce(floe.Body, new(x * pull, 0, z * pull));
        }
        if (!float.IsNaN(Wave))
        {
            Wave += 7 * World.Dt; var focus = Water.Ripples!.Focus; if (world.Tick % 2 == 0 && MathF.Abs(Wave - focus.Y) < 30) for (int i = -6; i <= 6; i++) Water.Ripples.Splash(new(focus.X + i * 4.6f, Wave), 4.4f, -.30f);
            // It lifts whatever floats and carries it along.
            foreach (var floe in Floes) if (!floe.Held) Lift(floe.Body, 1.1f); foreach (var boat in Boats) Lift(boat.Body, 1.6f); if (Wave > 280) Wave = float.NaN;
        }
        Water.Step(); Floats.Step();
    }
    private void Lift(int body, float strength) { var state = _rigid[body]; float off = state.Position.Z - Wave; if (MathF.Abs(off) > 7) return; float share = 1 - MathF.Abs(off) / 7; _rigid.ApplyForce(body, new(0, state.Mass * 9.81f * .45f * share * strength, state.Mass * 2.6f * share * strength), state.Position + new Vector3(0, 0, -off * .12f)); }

    public float Height(Vector3 at) => Water.Sample(at.X, at.Z, out var here) ? here.Height : 0;

    /// <summary>What passes below: the middle of it and the way it goes.</summary>
    public (Vector3 At, Vector3 Way)? Below { get; set; }
    private SeaLook? _look;
    public override IEnumerable<float> Load(World world) => (_look = new(this)).Load(world);
    public override void Draw(Scene scene, World world, in Sight sight) => _look?.Draw(scene, world, sight);
}
