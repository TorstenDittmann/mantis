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
    /// <summary>The same as In and Out, where it is drawn between two ticks.</summary>
    public Vector3 In(Vector3 world, float blend) { var (at, turn) = Place(blend); return Rotate(world - at, Back(turn)); }
    public Vector3 Out(Vector3 local, float blend) { var (at, turn) = Place(blend); return at + Rotate(local, turn); }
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
    /// <summary>How tired the ice is of whoever stands on it, from 0 to 1. At 1 it begins to break.</summary>
    public float Worn { get; set; }
    /// <summary>The crack that runs through it: the way across it on the floe's own plane as an angle, how far from the middle it lies, where on it the crack began, and how far it is, from 0 to 1.</summary>
    public Vector4 Split { get; set; }
    /// <summary>A crack can run through the area that it has.</summary>
    public bool Large { get; } = !held && Sea.Area(rim) > 9;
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
        // The same sea is laid again when the chapter is rehearsed or begins anew.
        (_level, _rigid, Press, Wave, Surf, _until) = (level, level.Rigid, 0, float.NaN, false, 0); Floes.Clear(); Boats.Clear(); _crests.Clear();
        var bed = new WaterBed(new(-320, -140), 640, level.Ground!.Height, 321);
        Water = new(0, new WaterWaves(new(.25f, -1), 19, .22f, choppiness: .4f), bed) { Ripples = new(192, .25f) { WaveSpeed = 4.4f, Fade = 6 } };
        Floats = new(_rigid, Water) { Drag = 1 }; Freeze();
    }

    // The pack is a pattern of cells like the cracks of a dry lake. The lead is cut through it.
    private void Freeze()
    {
        const float cell = 12.5f; const uint seed = 77; var cells = new Dictionary<(int, int), Vector2>();
        Vector2 Seed(int i, int j) { if (!cells.TryGetValue((i, j), out var p)) cells[(i, j)] = p = Aside(new((i + .12f + .76f * SeededNoise.At(i, j, 0, seed)) * cell, (j + .12f + .76f * SeededNoise.At(i, j, 1, seed)) * cell)); return p; }
        // Along the channel no cell lies in the way. Those that would are its banks.
        static Vector2 Aside(Vector2 p) { var (far, half, along) = South.Find(p.X, p.Y); if (along is < 2.6f or > 5.2f || far > half + 3.2f) return p; var at = South.At(along); var off = p - new Vector2(at.X, at.Z); return new Vector2(at.X, at.Z) + (off.X < 0 ? -1 : 1) * new Vector2(half + 3.2f, 0); }
        for (int j = -3; j < 26; j++) for (int i = -12; i < 12; i++)
        {
            var middle = Seed(i, j); var (far, half, along) = South.Find(middle.X, middle.Y); float loose = SeededNoise.At(i, j, 2, seed), open = SeededNoise.Value(middle / 60, 31);
            if (Near(middle, new(South.Brig.X, South.Brig.Z)) || middle.Y < -14 || far > 78 || middle.X < -22 && middle.X > -90 && middle.Y is > -4 and < 72 || middle.X < 0 && middle.Y < 2) continue;
            // Cells near the lead keep their shape up to its edge, so the way through is as wide as the map says.
            if (far < half + 1.6f || along > 6.3f && open < .20f && loose < .8f) continue;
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

    /// <summary>
    /// Somebody stands on a floe. It leans to that side, and after a while it cracks between him and its middle. One hears that first, then sees it, then it breaks.
    /// </summary>
    /// <param name="heavy">1 for a man with empty hands.</param>
    /// <param name="landed">He came down on it just now.</param>
    public void Tread(World world, Floe floe, Vector3 at, float heavy, bool landed)
    {
        if (floe.Held || floe.Gone) return; var local = floe.In(at) with { Y = 0 }; float far = Length(local), area = Area(floe.Rim);
        // Much more than ninety kilograms would do, or nobody would feel it. The same push up in the middle keeps the floe from sinking.
        if (far > .1f) { float lean = MathF.Min(.24f, .115f * heavy * MathF.Sqrt(MathF.Sqrt(20 / area))) * MathF.Min(1, far / (floe.Radius * .8f)), push = 9.81f * area * area / (4 * MathF.PI) * lean / far; _rigid.ApplyForce(floe.Body, new(0, -push, 0), at); _rigid.ApplyForce(floe.Body, new(0, push * .9f, 0), _rigid[floe.Body].CenterOfMass); }
        if (landed) { world.Say("strain", at, Vector3.UnitY, .35f, "floe"); Water.Ripples!.Splash(new(at.X, at.Z), 2.2f, .12f); }
        if (!floe.Large || floe.Split.W > 0) return; float was = floe.Worn; floe.Worn += heavy * World.Dt / 9 * (.45f + .75f * MathF.Min(1, far / floe.Radius)) + (landed ? .12f * heavy : 0);
        if (was < .55f && floe.Worn >= .55f) world.Say("strain", floe.At - new Vector3(0, 1, 0), Vector3.UnitY, .7f, "floe");
        if (floe.Worn < 1) return; float angle = far > .3f ? MathF.Atan2(local.Z, local.X) + .5f * (SeededNoise.At((int)(floe.Seed % 9973), 1, 1, 61) - .5f) : SeededNoise.At((int)(floe.Seed % 9973), 2, 1, 61) * MathF.Tau; var (s, c) = SinCos(angle);
        floe.Split = new(angle, (local.X * c + local.Z * s) * .35f, -local.X * s + local.Z * c, .001f); world.Say("strain", at - new Vector3(0, .6f, 0), Vector3.UnitY, 1.2f, "floe");
    }
    /// <summary>Seconds from the first sound of a crack to the break.</summary>
    public const float Warning = 2.6f;
    private void Open(World world)
    {
        foreach (var floe in Floes.ToArray())
        {
            if (floe.Split.W <= 0) continue; float was = floe.Split.W, now = was + World.Dt / Warning; floe.Split = floe.Split with { W = MathF.Min(1, now) }; var (s, c) = SinCos(floe.Split.X); var on = floe.Out(new(floe.Split.Y * c, floe.Thick / 2, floe.Split.Y * s));
            if (was < .4f && now >= .4f || was < .72f && now >= .72f) world.Say("split", on, Vector3.UnitY, now, "floe"); if (now >= 1) Break(world, floe, on, floe.Split.X, .55f);
        }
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
        Water.Ripples!.Focus = new(world.Hero.Feet.X, world.Hero.Feet.Z);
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
        Break(world); Open(world); Pass();
        Water.Step(); Floats.Step();
    }
    private void Lift(int body, float strength) { var state = _rigid[body]; float off = state.Position.Z - Wave; if (MathF.Abs(off) > 7) return; float share = 1 - MathF.Abs(off) / 7; _rigid.ApplyForce(body, new(0, state.Mass * 9.81f * .45f * share * strength, state.Mass * 2.6f * share * strength), state.Position + new Vector3(0, 0, -off * .12f)); }

    /// <summary>Hold a boat with a line at a place, so that it still rocks.</summary>
    public void Moor(Whaleboat boat, Vector3 to, float yaw)
    {
        var state = _rigid[boat.Body]; var pull = Scale((to - state.Position) with { Y = 0 }, 2.2f) - Scale(state.Velocity with { Y = 0 }, 2.6f); _rigid.ApplyForce(boat.Body, Scale(pull, state.Mass)); double turn = yaw - boat.Yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau;
        _rigid.ApplyTorque(boat.Body, new(0, state.Mass * 5 * ((float)-turn * 1.6f - state.AngularVelocity.Y * 2.2f), 0));
    }
    /// <summary>Put a boat somewhere else while nobody looks.</summary>
    public void Place(Whaleboat boat, Vector3 to, float yaw) { _rigid.SetPose(boat.Body, to with { Y = .05f }, Turn(Vector3.UnitY, -yaw)); _rigid.SetVelocity(boat.Body, default, default); boat.Follow(_rigid); boat.Follow(_rigid); }

    /// <summary>Move a loose floe toward a place, about so many metres a second.</summary>
    public void Drive(Floe floe, Vector3 to, float pace) { var state = _rigid[floe.Body]; float x = to.X - state.Position.X, z = to.Z - state.Position.Z, far = MathF.Max(.5f, MathF.Sqrt(x * x + z * z)); _rigid.ApplyForce(floe.Body, new((x / far * pace - state.Velocity.X) * state.Mass * .9f, 0, (z / far * pace - state.Velocity.Z) * state.Mass * .9f)); }

    // ---- The surf

    /// <summary>Whether waves run in on the beach. They come about every seven seconds.</summary>
    public bool Surf { get; set; }
    /// <summary>Where the crests are, on Z. They run north.</summary>
    public IReadOnlyList<float> Crests => _crests;
    private readonly List<float> _crests = []; private int _until; public const float Shore = -32, Rises = 14, Runs = 4.6f;
    private void Break(World world)
    {
        if (Surf && world.Tick >= _until) { _until = world.Tick + 330; _crests.Add(Rises); }
        for (int i = _crests.Count - 1; i >= 0; i--)
        {
            float was = _crests[i], z = _crests[i] = was - Runs * World.Dt, steep = South.Smooth(Rises, -14, z), focus = Water.Ripples!.Focus.X; if (world.Tick % 2 == 0) for (int k = -6; k <= 6; k++) Water.Ripples.Splash(new(focus + k * 4.4f, z), 2.6f, -.20f * steep);
            foreach (var boat in Boats)
            {
                // Whoever pulls with it is carried along. Whoever lies across it takes it over the side.
                float off = boat.At.Z - z; if (MathF.Abs(off) > 5) continue; var state = _rigid[boat.Body]; float share = (1 - MathF.Abs(off) / 5) * steep, straight = -boat.Ahead.Z, rides = straight > .75f && boat.Speed > 1.3f && boat.Pull > .1f ? 2.7f : 1.0f;
                _rigid.ApplyForce(boat.Body, new(0, state.Mass * 9.81f * .34f * share, -state.Mass * rides * share), state.Position + new Vector3(0, 0, .3f * off)); if (off < 0 && boat.At.Z - was >= 0 && straight < .55f) { boat.Slam(world, boat.Out(new(boat.Ahead.X > 0 ? -1 : 1, .3f, 0)), new(0, .4f, -.9f), 1.4f * steep); }
            }
            foreach (var floe in Floes) if (!floe.Held && !floe.Flat && MathF.Abs(floe.At.Z - z) < 4) _rigid.ApplyForce(floe.Body, new(0, _rigid[floe.Body].Mass * 9.81f * .16f * steep, 0));
            if (was > -20 && z <= -20) world.Say("wave", new(focus, 0, -26), -Vector3.UnitZ, .5f, "surf"); if (z < Shore) _crests.RemoveAt(i);
        }
        // Between two waves the water runs back.
        if (Surf) foreach (var boat in Boats) if (boat.At.Z is < 0 and > Shore && !_crests.Exists(c => MathF.Abs(c - boat.At.Z) < 6)) _rigid.ApplyForce(boat.Body, new(0, 0, _rigid[boat.Body].Mass * .62f));
    }

    public float Height(Vector3 at) => Height(at, 1);
    /// <summary>The same between the last tick (0) and this one (1).</summary>
    public float Height(Vector3 at, float blend) => Water.Sample(at.X, at.Z, out var here) ? here.Height - here.Wave.Y * World.Dt * (1 - blend) : 0;

    /// <summary>What passes below: the middle of it and the way it goes.</summary>
    public (Vector3 At, Vector3 Way)? Below { get; set { _wasBelow = value == null ? null : field ?? value; field = value; } }
    private (Vector3 At, Vector3 Way)? _wasBelow;
    /// <summary>The same between two ticks.</summary>
    public (Vector3 At, Vector3 Way)? Under(float blend) => Below is { } now && _wasBelow is { } was ? (Vector3.Lerp(was.At, now.At, blend), now.Way) : Below;
    /// <summary>How thick it is there. 1 is the one that passes under the boat.</summary>
    public float Bulk { get; set; } = 1;
    // Ice that it touches rises a little and sinks again.
    private void Pass()
    {
        if (Below is not { } it || Bulk >= 1) return; foreach (var floe in Floes) { if (floe.Held) continue; var off = floe.At - it.At; float along = Dot(off, it.Way), side = MathF.Abs(off.X * it.Way.Z - off.Z * it.Way.X); if (along is < -26 or > 20 || side > 3.4f) continue; var at = it.At + Scale(it.Way, Math.Clamp(along, -26, 20)); _rigid.ApplyForce(floe.Body, new(0, _rigid[floe.Body].Mass * 9.81f * .10f * (1 - side / 3.4f), 0), new(at.X, floe.At.Y, at.Z)); }
    }
    private SeaLook? _look;
    public override IEnumerable<float> Load(World world) => (_look = new(this)).Load(world);
    public override void Draw(Scene scene, World world, in Sight sight) => _look?.Draw(scene, world, sight);
    public override void Every(Scene scene) => _look?.Every(scene);
}
