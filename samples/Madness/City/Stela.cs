using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The standing stone at the edge of a roof. It is ten metres high, and the alley behind it is eight wide. Whoever leans on it grinds it to the brink, where it
/// tips over under its own weight, breaks a stone off the far edge and lies there as a bridge. The side that has never seen the sun then looks up: Art/city/stela.cs.
/// </summary>
/// <param name="brink">Where the foot stands when it tips: the middle of its northern edge, on the roof.</param>
/// <param name="gap">How far from there the far edge is. Both roofs are equally high.</param>
/// <param name="down">How far below the roof the alley lies.</param>
internal sealed class Stela(Vector3 brink, float gap, float down, string lies) : Place
{
    public const float Wide = .7f, High = 5, Thick = .3f, Way = 1.3f; private const float Sink = .035f;
    private enum Doing { Stands, Falls, Rocks, Lies }
    private Doing _doing; private Slab? _slab; private int _body = -1, _edge = -1, _since; private float _was, _sway, _sways, _angle, _spin, _given, _ground; private int _gave; private bool _handed; private (Vector3 At, Quaternion Turn) _now, _before; private Vector3 _corbel; private readonly List<Bit> _bits = [];
    /// <summary>It has come to rest, and one can walk over it.</summary>
    public bool Lies => _doing == Doing.Lies;
    private sealed class Bit { public Vector3 At, Was, Speed, Axis, Half; public float Turn, WasTurn, Spin; public bool Rests; }

    // The solid is what is drawn: straight, with a foot and a head that are thinner on the carved side.
    private static readonly Lazy<RigidShape[]> Shape = new(() =>
    {
        RigidShape Part(params float[] at) { var points = new List<Vector3>(); foreach (float y in at) { var (w, front, back) = Cross(y); foreach (float s in (float[])[-1, 1]) { points.Add(new(s * w, y, front)); points.Add(new(s * w, y, back)); } } return RigidShape.Convex(ConvexHull.FromPoints([.. points])); }
        return [RigidShape.Box(new(Wide, 4.4f, Thick)), Part(-High, -4.4f), Part(4.4f, 4.75f, High)];
    });
    // Half the width, and where the front and the back are, at a height.
    private static (float Wide, float Front, float Back) Cross(float y) { float head = Math.Clamp((y - 4.4f) / .6f, 0, 1), foot = Math.Clamp((-4.4f - y) / .6f, 0, 1); return (Wide * (1 - .30f * head * head) * (1 - .05f * foot), Thick - .20f * head - .34f * foot, -Thick + .10f * head); }

    public override void Lay(World world, Level level)
    {
        int now = Array.FindIndex(world.Chapter.Beats, b => b.Name == world.Beat.Name), then = Array.FindIndex(world.Chapter.Beats, b => b.Name == lies);
        (_doing, _since, _was, _sway, _sways, _angle, _spin, _given, _ground, _gave, _handed, _edge) = (now > then ? Doing.Lies : Doing.Stands, 0, 0, 0, 0, 0, 0, 0, 0, 0, false, -1); _bits.Clear(); _marks.Clear(); _live.Clear(); _corbel = brink + new Vector3(.12f, .02f, -gap + .55f);
        var middle = brink + new Vector3(0, High, Thick); var way = new Vector3(0, 0, -1); if (Lies) _angle = MathF.PI / 2; _now = _before = Pose(Lies ? 1 : 0); _body = level.Rigid.Add(RigidMotion.Kinematic, Shape.Value, _now.At, _now.Turn, friction: .8f); level.Made(_body, Stuff.Stone);
        _slab = new("slab", _body, middle - Scale(way, Way), middle, new(Wide, High, Thick), 2.8f) { Shows = (_, _) => { } }; if (Lies) { _slab.Share = 1; _gave = 99; return; }
        level.Toys.Slabs.Add(_slab); _edge = level.Box(_corbel - new Vector3(.62f, .22f, .30f), _corbel + new Vector3(.62f, .22f, .30f));
    }
    /// <summary>Let the player lean on it. Its handle is done when it tips.</summary>
    public void Offer(World world, string text) { if (_slab is { } slab && _doing == Doing.Stands) { _handed = true; world.Level.Add(new(slab.Id, Hand, text, w => w.Be(new Push(slab))) { Again = true, When = _ => slab.Share < 1, Reach = 2.4f, Grip = "push" }); } }
    private Vector3 Hand => _slab!.At + new Vector3(0, -High + 1.35f, Thick);

    // It turns about the edge of its foot that touches the roof, and comes to lie a little crooked.
    private (Vector3, Quaternion) Pose(float share)
    {
        float t = Math.Clamp(_angle / (MathF.PI / 2), 0, 1), fell = t * t * t; var foot = brink + new Vector3(_given, Sink * fell, Way * (1 - share)); var turn = Mul(Turn(Vector3.UnitY, -.034 * fell), Mul(Turn(Vector3.UnitX, -(_angle + _sway)), Turn(Vector3.UnitY, (.040 + _ground) * fell)));
        bool leans = _angle > 0 || _sway >= 0; return (foot + (leans ? default : new Vector3(0, 0, 2 * Thick - .34f)) - Rotate(new(0, -High, leans ? -Thick : Thick - .34f), turn), turn);
    }

    public override void Tick(World world)
    {
        if (_slab is not { } slab || _body < 0) return; _since++; var level = world.Level; _before = _now; foreach (var bit in _bits) Fall(world, bit);
        if (_doing == Doing.Stands)
        {
            // Each heave sets it rocking, and what lies on it comes down.
            float gone = (slab.Share - _was) * Way, speed = gone / World.Dt, more = speed - _spin; _was = slab.Share; _spin = speed; _sways += MathF.Max(0, more) * .15f - (_sway * 21 + _sways * 1.1f) * World.Dt; _sway = Math.Clamp(_sway + _sways * World.Dt, -.012f, .030f); if (speed < .01f && MathF.Abs(_sway) < .0004f && MathF.Abs(_sways) < .002f) _sway = _sways = 0;
            if (more > .2f) { world.Say("snowfall", _now.At + new Vector3(0, High, 0), -Vector3.UnitY, .7f, "slab", "snow"); if (slab.Share > .35f) world.Say("creak", slab.At + new Vector3(0, 1 - High, 0), Vector3.UnitY, .6f, "bridge", "stone"); }
            if (speed > .02f) { Mark("sift", world.Tick); Mark("grit", world.Tick); Aside(world); }
            if (_handed && level.Handle(slab.Id) is { } handle) handle.At = Hand;
            if (slab.Share >= 1) { (_doing, _since, _angle, _sway) = (Doing.Falls, 0, MathF.Max(.012f, _sway), 0); _spin = .10f; world.Say("creak", brink, Vector3.UnitY, 1, "bridge", "stone"); }
        }
        else if (_doing is Doing.Falls or Doing.Rocks)
        {
            // A rod that turns about its foot.
            _spin += 1.45f * SinCos(_angle).Sin * World.Dt; _angle += _spin * World.Dt; Aside(world); if (_doing == Doing.Falls && _angle > .10f) Mark("trail", world.Tick); if (_doing == Doing.Falls && _since % 14 == 7 && _angle < .5f) world.Say("grind", brink, Vector3.UnitY, .5f + _angle, "slab", "stone");
            if (_doing == Doing.Falls && _angle > .55f && _angle - _spin * World.Dt <= .55f) world.Say("whoosh", _now.At, -Vector3.UnitY, 2, "slab", "stone");
            if (_angle >= MathF.PI / 2)
            {
                float hit = _spin; _angle = MathF.PI / 2; if (_doing == Doing.Falls) { Strike(world); (_doing, _since) = (Doing.Rocks, 0); } else if (hit > .06f) world.Say("thud", brink + new Vector3(0, 0, -gap), -Vector3.UnitY, hit, "slab", "stone"); _spin = -.13f * hit; if (hit < .05f && _since > 70) (_doing, _since, _spin, _ground) = (Doing.Lies, 0, 0, 0);
            }
            if (_doing == Doing.Rocks) { float t = _since / 60f; _ground = .035f * MathF.Exp(-3.2f * t) * SinCos(t * 13).Sin * MathF.Max(0, 1 - t / 1.1f); }
        }
        else if (_gave < 40)
        {
            // Once, under the first who walks over it, it gives a hand's width.
            var at = world.Hero.Feet - brink; if (_gave == 0 && (at.Z > -3.3f || at.Z < -6 || MathF.Abs(at.X) > 1 || at.Y < .1f)) goto put;
            if (_gave++ == 0) { world.Say("grind", world.Hero.Feet, Vector3.UnitX, 1, "slab", "stone"); world.Say("creak", world.Hero.Feet, Vector3.UnitY, .8f, "bridge", "stone"); world.Hero.Stumble(.4f, .35f); Mark("dust", world.Tick, brink + new Vector3(0, -.05f, -.1f)); Mark("dust", world.Tick, brink + new Vector3(0, -.05f, -gap)); } float s = _gave / 40f; _given = .085f * s * s * (3 - 2 * s);
        }
        put: _now = Pose(slab.Share); level.Rigid.SetPose(_body, _now.At, _now.Turn);
    }

    private void Strike(World world)
    {
        var far = brink + new Vector3(0, 0, -gap); world.Say("slam", far, -Vector3.UnitY, 3, "slab", "stone"); foreach (string what in (string[])["burst", "cloud", "chips"]) Mark(what, world.Tick, far); Mark("puffs", world.Tick, brink + new Vector3(0, .1f, -.4f)); world.Level.Racket = (far, 90, world.Tick);
        float near = Length(world.Hero.Feet - brink); if (near < 16) world.Hero.Stumble(.35f, .5f * (1 - near / 24)); if (_edge >= 0) { world.Level.Rigid.Remove(_edge); _edge = -1; }
        for (int i = 0; i < 9; i++) { float H(int k) => Masonry.Hash(i, k, 4801); bool whole = i == 0; _bits.Add(new() { At = _corbel + (whole ? default : new Vector3((H(1) - .5f) * 1.2f, .1f * H(2), .3f * H(3))), Was = _corbel, Speed = whole ? new(.25f, .3f, .55f) : new((H(4) - .5f) * 2.6f, 2.2f * H(5), .5f + 2.4f * H(6)), Axis = Vector3.Normalize(new(1, H(7) - .5f, whole ? .25f : H(8) - .5f)), Spin = whole ? 1.7f : 3 + 7 * H(9), Half = whole ? new(.60f, .21f, .29f) : new Vector3(.10f + .08f * H(10), .05f + .05f * H(11), .06f + .07f * H(12)) }); }
    }
    // Down into the alley. One hears late how deep it is.
    private void Fall(World world, Bit bit)
    {
        (bit.Was, bit.WasTurn) = (bit.At, bit.Turn); if (bit.Rests) return; bit.Speed.Y -= 9.81f * World.Dt; bit.At += Scale(bit.Speed, World.Dt); bit.Turn += bit.Spin * World.Dt; float floor = brink.Y - down + bit.Half.Y * .8f; if (bit.At.Y > floor) return;
        bit.At.Y = floor; if (bit.Speed.Y < -6) { world.Say(bit.Half.X > .3f ? "thud" : "clatter", bit.At, Vector3.UnitY, 1, "alley", "stone"); if (bit.Half.X > .3f) Mark("cloud", world.Tick, bit.At); } bit.Speed = new(bit.Speed.X * .4f, -.18f * bit.Speed.Y, bit.Speed.Z * .4f); bit.Spin *= .3f; bit.Rests = MathF.Abs(bit.Speed.Y) < .5f;
    }
    // Whoever stands where it goes steps out of its way.
    private void Aside(World world)
    {
        float south = _slab!.At.Z + Thick + .30f, north = brink.Z - 1; Vector3? Off(Vector3 feet, float girth) { float x = feet.X - brink.X, most = Wide + girth; return MathF.Abs(x) < most && feet.Z > north && feet.Z < (_doing == Doing.Stands ? _slab.At.Z : south) && MathF.Abs(feet.Y - brink.Y) < 1.5f ? new Vector3(x < 0 ? -.035f : .035f, 0, 0) : null; }
        foreach (var being in world.Beings) if (being is Person && Off(being.Feet, .35f) is { } step) being.Put(being.Feet + step, being.Yaw, world);
    }

    // ---- How it looks

    // A ring of points at each height, from the middle of the back round the right side. The front keeps its face, and everything else is rough.
    private static (Vertex[], uint[]) Hew(int rows, Func<float, (float Wide, float Front, float Back)> cross, float high, int seed, bool carved)
    {
        var sides = new List<(float X, float Z)>(); void Line(float x0, float z0, float x1, float z1, int n) { for (int i = 0; i < n; i++) sides.Add((float.Lerp(x0, x1, (float)i / n), float.Lerp(z0, z1, (float)i / n))); }
        Line(0, -1, -1, -1, 12); Line(-1, -1, -1, 1, 14); Line(-1, 1, 1, 1, 44); Line(1, 1, 1, -1, 14); Line(1, -1, 0, -1, 12); sides.Add((0, -1)); int around = sides.Count; var net = new Vector3[around * (rows + 1)]; var points = new Vertex[net.Length + 2 * around]; var order = new List<uint>(); var run = new float[around];
        for (int j = 0; j <= rows; j++)
        {
            float y = high * (2f * j / rows - 1); var (w, front, back) = cross(y); float middle = (front + back) / 2, half = (front - back) / 2;
            for (int i = 0; i < around; i++)
            {
                // Round the corners by as much as they have lost there.
                var (a, b) = sides[i]; float x = a * w, z = b * half, r = .04f + .20f * MathF.Pow(Range.Noise(y * 1.7f + seed + a, b * 3 + 9), 2.2f) + .03f * Range.Noise(y * 9 + a * 5, seed + b); r = MathF.Min(r, MathF.Min(w, half) * .8f); float cx = MathF.Abs(x) - (w - r), cz = MathF.Abs(z) - (half - r);
                if (cx > 0 && cz > 0) { float l = MathF.Sqrt(cx * cx + cz * cz); if (l > r) { x = MathF.Sign(x) * (w - r + cx * r / l); z = MathF.Sign(z) * (half - r + cz * r / l); } }
                bool face = carved && b >= .999f && MathF.Abs(x) < .64f; float rough = face ? 0 : .050f * (Range.Noise(x * 2.1f + y * 1.3f + seed, y * 2.7f + z * 3) - .6f) + .012f * (Range.Noise(x * 9 + z * 7, y * 8 + seed) - .5f); var out_ = new Vector2(x / w, z / half); out_ /= MathF.Max(.3f, out_.Length()); x += out_.X * rough; z += out_.Y * rough;
                // Head and foot are broken and not cut.
                float end = Math.Clamp((MathF.Abs(y) - (high - .12f)) / .12f, 0, 1), yy = y + end * MathF.Sign(y) * .05f * (Range.Noise(x * 4 + seed, z * 5 + 3) - .7f); net[j * around + i] = new(x, yy, z + middle);
            }
        }
        for (int i = 1; i < around; i++) { var (p, q) = (net[rows / 2 * around + i], net[rows / 2 * around + i - 1]); run[i] = run[i - 1] + MathF.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Z - q.Z) * (p.Z - q.Z)); } float zero = 0; for (int i = 1; i < around; i++) if (sides[i].Z >= .999f && sides[i].X >= 0 && sides[i - 1].X < 0) zero = run[i] - net[rows / 2 * around + i].X;
        for (int j = 0, n = 0; j <= rows; j++) for (int i = 0; i < around; i++, n++)
        {
            var u = net[j * around + (i + 1 < around ? i + 1 : 1)] - net[j * around + (i > 0 ? i - 1 : around - 2)]; var v = net[Math.Min(j + 1, rows) * around + i] - net[Math.Max(j - 1, 0) * around + i]; var p = net[n]; var normal = Vector3.Normalize(Vector3.Cross(u, v)); bool face = carved && sides[i].Z >= .999f; float cut = face ? Range.Smooth(.69f, .655f, MathF.Abs(p.X)) * Range.Smooth(4.62f, 4.52f, p.Y) * Range.Smooth(-4.5f, -4.4f, p.Y) : 0;
            points[n] = new(p, normal, new(1, cut, face ? 1 : .45f, 1), new(face ? p.X : run[i] - zero, p.Y)); if (j < rows && i + 1 < around) { uint a = (uint)n, b = a + 1, c = a + (uint)around, d = c + 1; order.AddRange([a, b, d, a, d, c]); }
        }
        // The two ends are fans about their middle.
        foreach (int end in (int[])[0, 1])
        {
            int from = end * rows * around, first = net.Length + end * around; var middle = default(Vector3); for (int i = 0; i + 1 < around; i++) middle += net[from + i] / (around - 1); var up = new Vector3(0, end == 0 ? -1 : 1, 0); for (int i = 0; i + 1 < around; i++) { var p = net[from + i]; points[first + i] = new(p, Vector3.Normalize(up + .4f * Vector3.Normalize(p - middle)), new(1, 0, .4f, 1), new(p.X, p.Z)); } points[first + around - 1] = new(middle + up * .015f, up, new(.9f, 0, .4f, 1), new(middle.X, middle.Z));
            for (uint i = 0; i + 1 < around; i++) { uint a = (uint)first + i, b = (uint)first + (i + 1) % (uint)(around - 1), m = (uint)(first + around - 1); order.AddRange(end == 0 ? [a, m, b] : [a, b, m]); }
        }
        return (points, [.. order]);
    }
    // Snow that lies in a heap, half as wide as the unit.
    private static (Vertex[], uint[]) Heap(int seed)
    {
        const int N = 22; var v = new List<Vertex>(); var o = new List<uint>(); float Y(float x, float z) { float r = 1 - x * x - z * z; return r <= 0 ? -.12f : MathF.Pow(r, .7f) * (.62f + .6f * Range.Noise(x * 2.3f + seed, z * 2.1f)); }
        for (int j = 0; j <= N; j++) for (int i = 0; i <= N; i++) { float x = 2f * i / N - 1, z = 2f * j / N - 1; const float e = .05f; var n = Vector3.Normalize(new(Y(x - e, z) - Y(x + e, z), 2 * e, Y(x, z - e) - Y(x, z + e))); v.Add(new(new(x, Y(x, z), z), n, Vector4.One, new(x, z))); if (i < N && j < N) { uint a = (uint)(j * (N + 1) + i), b = a + 1, c = a + N + 1, d = c + 1; o.AddRange([a, c, d, a, d, b]); } }
        return ([.. v], [.. o]);
    }

    private Mesh? _stone, _bit, _heap; private ShaderMaterial? _look;
    public override IEnumerable<float> Load(World world) { Look(); yield return .2f; _bit = Make(Hew(8, y => (.6f, .21f, -.21f), .29f, 40, false)); yield return .4f; _stone = Make(Hew(220, Cross, High, 7, true)); yield return .9f; Heaped(); yield return 1; }
    private Mesh Make((Vertex[], uint[]) of) => new(of.Item1, of.Item2) { Shading = Look() };
    private void Heaped() { var (v, o) = Heap(5); _heap = new(v, o) { Shading = Matter.Of("glacier", new(0, 0) { Snow = 1, Hard = .3f }) }; }
    private ShaderMaterial Look()
    {
        if (_look != null) return _look; var stone = Matter.Pictures("sandstone"); return _look = Stock.Of("c08").Surface("city_stone").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1) { Scatter = new(.10f, .13f, .17f), ScatterDepth = .012f }).With("weave", new Vector4(stone.Tile, 0, 0)).With("relief", Stock.Of("c08").Scene("city_stela").Primitives[0].Mesh.Maps!.MetallicRoughness! with { Anisotropy = 8 }).With("picture", stone.Color).With("facts", stone.Facts);
    }

    private static readonly Vector3 White = new(.86f, .90f, .95f), Dust = new(.21f, .19f, .165f);
    private static readonly Dictionary<string, ParticleEffect> Effects = new()
    {
        // Powder that runs off its head and its edges while it is pushed, and grit that is ground out from under it.
        ["sift"] = new() { Capacity = 420, Rate = 120, Lifetime = new(1.1f, 2.6f), Shape = ParticleShape.Box, ShapeSize = new(.60f, .05f, .24f), Direction = -Vector3.UnitY, Spread = .5f, Speed = new(.2f, 1.2f), Gravity = new(.7f, -3.4f, .3f), Drag = .8f, Size = new(.05f, .26f), SizeCurve = new(.5f, 1.2f, 2.2f, 3.2f), Opacity = new(.75f, .55f, .28f, 0), StartColor = White, EndColor = White, Look = ParticleLook.Puff, SoftDistance = .2f },
        ["grit"] = new() { Capacity = 260, Rate = 110, Lifetime = new(.5f, 1.5f), Shape = ParticleShape.Box, ShapeSize = new(.68f, .02f, .05f), Direction = new(0, .5f, -1), Spread = .7f, Speed = new(.3f, 1.5f), Gravity = new(0, -6, 0), Drag = .5f, Size = new(.012f, .05f), Opacity = new(1, 1, .8f, 0), StartColor = Dust, EndColor = Dust, Look = ParticleLook.Lit },
        ["trail"] = new() { Capacity = 700, Rate = 210, Lifetime = new(1.2f, 3.2f), Shape = ParticleShape.Box, ShapeSize = new(.6f, .4f, .4f), Direction = Vector3.UnitY, Spread = 1.2f, Speed = new(.2f, 1.6f), Gravity = new(.9f, -1.1f, .4f), Drag = 1.4f, Size = new(.10f, .42f), SizeCurve = new(.5f, 1.2f, 2.2f, 3.2f), Opacity = new(.7f, .5f, .22f, 0), StartColor = White, EndColor = White, Look = ParticleLook.Puff, SoftDistance = .3f },
        // Where it strikes, the snow of the far roof goes up in a wall, and the wind takes it.
        ["burst"] = new() { Capacity = 260, Bursts = [new(0, 190), new(.06f, 60)], Lifetime = new(1.4f, 4.4f), Shape = ParticleShape.Box, ShapeSize = new(1.3f, .1f, 1.3f), Direction = Vector3.UnitY, Spread = 1.35f, Speed = new(1.5f, 7.5f), Gravity = new(.9f, -2.4f, .5f), Drag = 1.7f, Size = new(.3f, 1.7f), SizeCurve = new(.4f, 1.3f, 2.4f, 3.4f), Opacity = new(.62f, .42f, .17f, 0), StartColor = White, EndColor = White, Look = ParticleLook.Puff, SoftDistance = .5f },
        ["puffs"] = new() { Capacity = 90, Bursts = [new(0, 80)], Lifetime = new(.9f, 2.4f), Shape = ParticleShape.Box, ShapeSize = new(.9f, .05f, .5f), Direction = Vector3.UnitY, Spread = 1.4f, Speed = new(.6f, 2.8f), Gravity = new(.7f, -1.6f, .4f), Drag = 2, Size = new(.14f, .45f), SizeCurve = new(.5f, 1.1f, 1.9f, 2.6f), Opacity = new(.6f, .4f, .18f, 0), StartColor = White, EndColor = White, Look = ParticleLook.Puff, SoftDistance = .3f },
        ["cloud"] = new() { Capacity = 60, Bursts = [new(0, 55)], Lifetime = new(1.2f, 3.6f), Shape = ParticleShape.Box, ShapeSize = new(.8f, .1f, .2f), Direction = new(0, -.4f, 1), Spread = 1.2f, Speed = new(.8f, 4), Gravity = new(.3f, -.8f, .1f), Drag = 2.2f, Size = new(.25f, .8f), SizeCurve = new(.4f, 1.1f, 1.9f, 2.6f), Opacity = new(.6f, .45f, .2f, 0), StartColor = Dust * 1.5f, EndColor = Dust * 1.7f, Look = ParticleLook.Puff, SoftDistance = .3f },
        ["dust"] = new() { Capacity = 60, Bursts = [new(0, 26), new(.2f, 20)], Lifetime = new(.8f, 2.2f), Shape = ParticleShape.Box, ShapeSize = new(.7f, .02f, .15f), Direction = -Vector3.UnitY, Spread = .9f, Speed = new(.1f, .8f), Gravity = new(.4f, -2.6f, .2f), Drag = 1.2f, Size = new(.05f, .22f), SizeCurve = new(.5f, 1.1f, 1.9f, 2.6f), Opacity = new(.6f, .45f, .2f, 0), StartColor = White * .8f, EndColor = White * .8f, Look = ParticleLook.Puff, SoftDistance = .15f },
        ["chips"] = new() { Capacity = 320, Bursts = [new(0, 300)], Lifetime = new(1, 2.6f), Shape = ParticleShape.Box, ShapeSize = new(.8f, .1f, .3f), Direction = new(0, 1, .5f), Spread = 1.1f, Speed = new(1.5f, 7), Gravity = new(0, -9.4f, 0), Drag = .25f, Size = new(.012f, .055f), Opacity = new(1, 1, 1, 0), StartColor = Dust, EndColor = Dust, Look = ParticleLook.Lit },
    };
    // What happened when. A picture may ask for it much later than the tick it happened in.
    private readonly List<(string What, int First, int Last, Vector3 At)> _marks = []; private readonly Dictionary<int, ParticleEmitter> _live = [];
    private void Mark(string what, int tick, Vector3 at = default)
    {
        if (Effects[what].Rate > 0) for (int i = _marks.Count - 1; i >= 0; i--) if (_marks[i].What == what) { if (tick - _marks[i].Last < 12) { _marks[i] = _marks[i] with { Last = tick }; return; } break; } _marks.Add((what, tick, tick, at));
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_slab == null || !Stock.Core.Groups.Contains(Matter.Pack("sandstone"))) return; float b = sight.Blend; _bit ??= Make(Hew(8, y => (.6f, .21f, -.21f), .29f, 40, false)); _stone ??= Make(Hew(220, Cross, High, 7, true)); if (_heap == null) Heaped();
        var turn = Quaternion.Normalize(Quaternion.Slerp(_before.Turn, _now.Turn, b)); var at = Vector3.Lerp(_before.At, _now.At, b); var place = Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at); bool stands = _doing == Doing.Stands; float snow = _doing switch { Doing.Lies => .42f, Doing.Rocks => .42f * Math.Clamp(_since / 60f, 0, 1), _ => 0 };
        scene.Batches.Add(new(_stone, [new(place, new(snow, 1, 1, 1))]) { Id = "stela" });
        // Snow sits on its head until it has tipped so far that it slides. A drift lies about its foot, and what the foot pushes along grows before it.
        float share = _slab.Share, slid = Math.Clamp(_angle / .5f, 0, 1); var heaps = new List<Instance>(); void Lay(Vector3 where, Vector3 size, float yaw = 0) => heaps.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(where), Vector4.One));
        if (slid < 1) heaps.Add(new(Matrix4x4.CreateScale(.50f * (1 - .5f * slid), .26f * (1 - .5f * share) * (1 - slid), .22f * (1 - .5f * slid)) * Matrix4x4.CreateTranslation(.05f * slid, High - .03f, -.03f - .2f * slid) * place, Vector4.One));
        float start = brink.Z + Way; float y = brink.Y; Lay(new(brink.X - .80f, y - .01f, start + .02f), new(.42f, .085f, .60f), .1f); Lay(new(brink.X + .82f, y - .01f, start + .06f), new(.36f, .07f, .52f), -.12f);
        if (stands || _angle < 1.2f) Lay(new(brink.X + .04f, y - .01f, float.Lerp(start, brink.Z, share) - .12f), new Vector3(.86f, .12f + .16f * share, .24f + .14f * share) * (1 - Math.Clamp((_angle - .8f) / .4f, 0, 1)));
        if (share > .1f) foreach (int side in (int[])[-1, 1]) Lay(new(brink.X + side * .84f, y - .01f, start - Way * share * .5f), new(.17f, .05f, .12f + Way * share * .5f), side * .03f);
        // Where the head came down, it has thrown up the snow of the far roof on both sides.
        if (_doing is Doing.Rocks or Doing.Lies) { float tip = brink.Z - 2 * High; Lay(new(brink.X - .55f, y - .02f, tip + .55f), new(.42f, .24f, .85f), .15f); Lay(new(brink.X + 1.22f, y - .02f, tip + .75f), new(.36f, .20f, .75f), -.1f); Lay(new(brink.X + .35f, y - .02f, tip - .20f), new(.80f, .22f, .34f), .06f); }
        scene.Batches.Add(new(_heap!, [.. heaps]) { Id = "stela snow" });
        if (_edge >= 0) scene.Batches.Add(new(_bit, [new(Stone(_corbel, default, 0, new(.60f, .21f, .29f)), new(.9f, 1, 1, 1))]) { Id = "stela edge" });
        if (_bits.Count > 0) scene.Batches.Add(new(_bit, [.. _bits.Select(p => new Instance(Stone(Vector3.Lerp(p.Was, p.At, b), p.Axis, float.Lerp(p.WasTurn, p.Turn, b), p.Half), new(.5f, 1, 1, 1)))]) { Id = "stela edge" });
        for (int i = 0; i < _marks.Count; i++)
        {
            var (what, first, last, where) = _marks[i]; var effect = Effects[what]; if ((world.Tick - last) / 60f > effect.MaxLifetime + 1) { _live.Remove(i); continue; }
            if (effect.Rate > 0) where = what == "grit" ? new(brink.X, brink.Y + .05f, float.Lerp(start, brink.Z, share) - .03f) : Vector3.Transform(new(0, High * .96f, 0), place); if (!_live.TryGetValue(i, out var live)) _live[i] = live = new(effect, (uint)(91 + i * 7), where, sight.Seconds - (world.Tick - 1 + b - first) / 60);
            live.Position = where; if (effect.Rate > 0 && live.Stopped == null && world.Tick - last > 12) live.Stop(MathF.Max(live.Time, sight.Seconds)); live.Advance(MathF.Max(live.Time, sight.Seconds)); live.Draw(scene);
        }
    }
    // The hewn piece lies on its side: what was high in the making runs along the edge of the roof.
    private static Matrix4x4 Stone(Vector3 at, Vector3 axis, float turn, Vector3 half) => Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateScale(half.X / .60f, half.Y / .21f, half.Z / .29f) * (turn == 0 ? Matrix4x4.Identity : Matrix4x4.CreateFromAxisAngle(axis, turn)) * Matrix4x4.CreateTranslation(at);
}
