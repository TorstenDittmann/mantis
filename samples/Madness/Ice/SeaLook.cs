using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>How the sea of chapter 1 looks: water, floes, brash ice, the boats, the pack out to the horizon, and what passes below.</summary>
internal sealed class SeaLook(Sea sea)
{
    private WaterGeometry? _water; private readonly List<(Floe Floe, Mesh Mesh)> _drift = []; private readonly List<Mesh> _held = []; private readonly Mesh[] _far = new Mesh[5]; private readonly Instance[][] _pack = new Instance[5][];
    private readonly Mesh[] _bits = new Mesh[4]; private readonly List<(Vector3 At, float Size, float Turn, int Kind)> _brash = []; private Mesh? _below;

    public IEnumerable<float> Load(World world)
    {
        _drift.Clear(); _held.Clear(); _brash.Clear(); BoatLook.Load(); yield return .1f;
        // The closed pack does not move, so it is one mesh for every sixty floes.
        var shape = new Shape(); int n = 0; foreach (var floe in sea.Floes.ToArray()) { if (!floe.Held) { _drift.Add((floe, Cake(floe))); continue; } shape.Frame = floe.Pose(1); Cake(shape, floe.Rim, floe.Thick, floe.Seed, 1); if (++n % 60 == 0) { _held.Add(shape.Build(Looks.Ice)); shape = new(); yield return .2f; } }
        if (shape.Triangles > 0) _held.Add(shape.Build(Looks.Ice)); yield return .3f;
        for (int k = 0; k < 5; k++)
        {
            var rim = new Vector2[11]; for (int i = 0; i < 11; i++) { float a = -i * MathF.Tau / 11 - .15f * SeededNoise.At(i, k, 1, 5), r = 5.2f + 2.4f * SeededNoise.At(i, k, 2, 5); rim[i] = new(MathF.Cos(a) * r, MathF.Sin(a) * r); }
            var one = new Shape(); Cake(one, rim, 1.2f, (uint)k + 7, 0); _far[k] = one.Build(Looks.Ice); _pack[k] = Pack(k);
        }
        yield return .4f;
        for (int k = 0; k < 4; k++) { var bit = new Shape { Tone = new(k == 0 ? .2f : .8f, .55f, 0, 1) }; bit.Lump(default, new(.5f, .3f, .42f), (uint)k + 3, .42f, 9, 6, .55f); _bits[k] = bit.Build(Looks.Ice); }
        // Brash lies where floes grind on each other.
        for (int j = 0; j < 460; j++) for (int i = 0; i < 260; i++)
        {
            float x = -86 + (i + SeededNoise.At(i, j, 1, 91)) * .72f, z = -30 + (j + SeededNoise.At(i, j, 2, 91)) * .72f; if (SeededNoise.At(i, j, 3, 91) > .5f * MathF.Pow(SeededNoise.Value(new Vector2(x, z) / 7, 92), 2.2f)) continue; var (far, half, _) = South.Find(x, z); if (far > 76 || far < half * .55f) continue;
            var at = new Vector3(x, 0, z); float gap = 99; foreach (var floe in sea.Floes) gap = MathF.Min(gap, Sea.Gap(floe, at)); if (gap is < .05f or > 1.6f) continue; float s = SeededNoise.At(i, j, 4, 91); _brash.Add((at, .16f + .75f * s * s * MathF.Min(1, gap), SeededNoise.At(i, j, 5, 91) * MathF.Tau, (int)(SeededNoise.At(i, j, 6, 91) * 4)));
        }
        yield return .5f;
        var deep = new Shape(); deep.Lump(default, new(1, 1, 1), 9, .10f, 20, 14); _below = deep.Build(Looks.Tar); _water = new(sea.Water) { Distance = 9000, Sea = new WaterLook(new(.42f, .125f, .085f), new(.0035f, .0155f, .0225f), .035f, .55f, .5f) }; yield return .6f;
    }

    // ---- A cake of ice: trodden snow with a raised rim above, a waist at the waterline, and a blue foot below it.

    private static Mesh Cake(Floe floe) { var shape = new Shape(); Cake(shape, floe.Rim, floe.Thick, floe.Seed, 2); return shape.Build(Looks.Ice); }
    /// <param name="fine">0 for the distance, 2 for what one can step on.</param>
    private static void Cake(Shape shape, Vector2[] rim, float thick, uint seed, int fine)
    {
        // The outline with its corners rounded.
        var line = new List<Vector2>(); float step = fine == 0 ? 3 : fine == 1 ? 1.4f : .7f;
        for (int i = 0; i < rim.Length; i++) { Vector2 a = rim[i], b = rim[(i + 1) % rim.Length]; int n = Math.Max(1, (int)MathF.Round(Vector2.Distance(a, b) / step)); for (int k = 0; k < n; k++) line.Add(Vector2.Lerp(a, b, k / (float)n)); }
        int count = line.Count; if (Sea.Area(line) > 0 && Turns(line) < 0) line.Reverse(); if (fine > 0) { var old = line.ToArray(); for (int i = 0; i < count; i++) line[i] = old[i] * .6f + (old[(i + 1) % count] + old[(i + count - 1) % count]) * .2f; }
        float top = thick / 2, sea = thick / 2 - thick * .26f; var noise = new Vector2(seed % 977, seed % 613);
        float High(Vector2 p, float r) => top + .10f * (SeededNoise.Fractal(p * .45f + noise, 3, 61) - .5f) * MathF.Min(1, (1 - r) * 6) + .055f * MathF.Exp(-(r - .93f) * (r - .93f) / .0016f) * SeededNoise.Value(p * .8f + noise, 62);
        ReadOnlySpan<float> rings = fine == 0 ? [.6f, .97f] : fine == 1 ? [.4f, .75f, .92f, .985f] : [.2f, .4f, .6f, .78f, .88f, .93f, .97f, .995f];
        uint heart = Top(default, 0), first = 0; for (int r = 0; r < rings.Length; r++) { uint row = 0; for (int i = 0; i <= count; i++) { uint id = Top(line[i % count] * rings[r], rings[r]); if (i == 0) row = id; } for (uint i = 0; i < count; i++) if (r == 0) shape.Face(heart, row + i, row + i + 1); else { shape.Face(first + i, row + i, row + i + 1); shape.Face(first + i, row + i + 1, first + i + 1); } first = row; }
        uint Top(Vector2 p, float r) { const float e = .08f; float h = High(p, r); var n = new Vector3(High(p - new Vector2(e, 0), r) - High(p + new Vector2(e, 0), r), 2 * e, High(p - new Vector2(0, e), r) - High(p + new Vector2(0, e), r)); if (r > .98f) { var o = Vector2.Normalize(p); n = Vector3.Normalize(n) + new Vector3(o.X, 0, o.Y) * .5f; } return shape.Point(new(p.X, h, p.Y), n, p + noise, new(1, .2f, 0, 1)); }
        // The side, from the rim down to the edge of the foot.
        (float Out, float Y, float Snow, float Blue, float Up)[] side = fine == 0 ? [(.99f, top - .03f, .8f, .2f, .3f), (1.0f, sea - .2f, 0, .7f, 0), (.9f, -top, 0, .9f, -.4f)] : [(.998f, top - .03f, .9f, .15f, .6f), (1.004f, top - .11f, .5f, .25f, .1f), (.992f, sea + .07f, .05f, .5f, -.15f), (.975f, sea - .02f, 0, .75f, .2f), (1.02f, sea - .14f, 0, .55f, .9f), (1.05f, sea - .34f, 0, .7f, .5f), (1.02f, -top * .55f, 0, .9f, -.3f), (.93f, -top, 0, 1, -.8f)];
        float along = 0; uint begin = 0; for (int i = 0; i <= count; i++)
        {
            var p = line[i % count]; if (i > 0) along += Vector2.Distance(p, line[i - 1]); var d = line[(i + 1) % count] - line[(i + count - 1) % count]; var o = Vector2.Normalize(new Vector2(-d.Y, d.X)); if (Vector2.Dot(o, p) < 0) o = -o; float size = p.Length(), bite = fine == 0 ? 0 : .13f * (SeededNoise.Value(new Vector2(i * 1.7f % (count * 1.7f), seed % 91), 63) - .5f);
            for (int k = 0; k < side.Length; k++) { var (out_, y, snow, blue, up) = side[k]; var q = p + o * ((out_ - 1) * 4 + (k > 0 ? bite * MathF.Min(1, k * .5f) : 0)); uint id = shape.Point(new(q.X, y + (k is > 0 and < 3 ? bite * .2f : 0), q.Y), new(o.X, up, o.Y), new(along + noise.X, y + noise.Y), new(snow, blue, 0, k > 5 ? .5f : 1)); if (i == 0 && k == 0) begin = id; }
        }
        uint rows = (uint)side.Length; for (uint i = 0; i < count; i++) for (uint k = 0; k + 1 < rows; k++) { uint a = begin + i * rows + k; shape.Face(a, a + 1, a + rows + 1); shape.Face(a, a + rows + 1, a + rows); }
    }
    private static float Turns(List<Vector2> p) { float sum = 0; for (int i = 0; i < p.Count; i++) { var (a, b) = (p[i], p[(i + 1) % p.Count]); sum += b.X * a.Y - a.X * b.Y; } return sum; }

    // The pack beyond the reach of any boat, closed in some places and open in others.
    private static Instance[] Pack(int kind)
    {
        var list = new List<Instance>();
        for (int j = -14; j < 110; j++) for (int i = -80; i < 80; i++)
        {
            float x = (i + SeededNoise.At(i, j, 1, 41)) * 13, z = (j + SeededNoise.At(i, j, 2, 41)) * 13 - 10; if (SeededNoise.Hash(i, j, 3, 41) % 5 != kind) continue; var (far, _, _) = South.Find(x, z); if (far < 86 && z > -14 || MathF.Abs(x - 10) < 40 && z is > 232 and < 300 || x * x + (z - 330) * (z - 330) < 70 * 70) continue;
            float ground = South.Height(x, z); if (ground > -1.2f || z < South.Edge(x) + 14) continue; float open = SeededNoise.Fractal(new Vector2(x, z) / 160, 3, 43); if (open < .40f + .25f * South.Smooth(250, 900, z) - .06f * SeededNoise.At(i, j, 6, 41)) continue; float s = .75f + 1.0f * SeededNoise.At(i, j, 4, 41);
            list.Add(new(Matrix4x4.CreateScale(s, .9f, s) * Matrix4x4.CreateRotationY(SeededNoise.At(i, j, 5, 41) * MathF.Tau) * Matrix4x4.CreateTranslation(x, .31f - .6f + .02f, z), Vector4.One));
        }
        return [.. list];
    }

    public void Draw(Scene scene, World world, in Sight sight)
    {
        if (_water == null) return; var still = new[] { new Instance(Matrix4x4.Identity, Vector4.One) };
        foreach (var mesh in _held) scene.Batches.Add(new(mesh, still) { StaticTransforms = true, Id = "ice_pack" }); for (int k = 0; k < 5; k++) scene.Batches.Add(new(_far[k], _pack[k]) { StaticTransforms = true, Passes = RenderPass.Color, Id = "ice_far" });
        foreach (var (floe, mesh) in _drift) if (!floe.Gone) scene.Batches.Add(new(mesh, [new(floe.Pose(sight.Blend), Vector4.One)]) { Id = "ice_floe" }); foreach (var floe in sea.Floes) if (!floe.Held && !_drift.Exists(d => d.Floe == floe)) _drift.Add((floe, Cake(floe))); _drift.RemoveAll(d => d.Floe.Gone);
        // Brash bobs, and makes way for a hull.
        var bits = new List<Instance>[] { [], [], [], [] };
        foreach (var (at, size, turn, kind) in _brash)
        {
            var p = at; float dx = p.X - sight.Eye.X, dz = p.Z - sight.Eye.Z, far = dx * dx + dz * dz; if (far > 130 * 130 || far > 45 * 45 && size < .3f) continue; float tilt = 0; if (far < 50 * 50) { float a = sea.Height(p), b = sea.Height(p + new Vector3(.4f, 0, 0)); p.Y = a; tilt = (b - a) * 2; }
            foreach (var boat in sea.Boats) { var local = boat.In(p with { Y = boat.At.Y }); float l = local.Z / (Whaleboat.Long / 2 + size), w = Whaleboat.Beam(Math.Clamp(l, -1, 1)) + size * .5f + .04f; if (MathF.Abs(l) > 1 || MathF.Abs(local.X) > w) continue; var side = boat.Out(new(local.X < 0 ? -w : w, 0, local.Z)); (p.X, p.Z) = (side.X, side.Z); }
            bits[kind].Add(new(Matrix4x4.CreateScale(size, size * .8f, size) * Matrix4x4.CreateRotationZ(tilt + .3f * MathF.Sin(turn * 7)) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(p + new Vector3(0, -.03f * size, 0)), Vector4.One));
        }
        for (int k = 0; k < 4; k++) if (bits[k].Count > 0) scene.Batches.Add(new(_bits[k], [.. bits[k]]) { Id = "ice_brash" });
        foreach (var boat in sea.Boats) BoatLook.Draw(scene, boat, sight);
        if (sea.Below is { } below && _below != null) { var chain = new Instance[15]; var side = Vector3.Normalize(Vector3.Cross(below.Way, Vector3.UnitY)); for (int k = 0; k < 15; k++) { float t = k / 14f, wide = 5.2f * MathF.Pow(MathF.Sin(MathF.Pow(1 - t, 1.5f) * 2.9f + .16f), .7f); var p = below.At - below.Way * (t * 46 - 20) + side * (MathF.Sin(t * 5 - sight.Seconds * .9f) * 3.4f * t) + new Vector3(0, -1.6f * t, 0); chain[k] = new(Matrix4x4.CreateScale(wide, wide * .55f, 3.6f) * Matrix4x4.CreateRotationY(MathF.Atan2(-below.Way.X, -below.Way.Z)) * Matrix4x4.CreateTranslation(p), new(.5f)); } scene.Batches.Add(new(_below, chain) { Id = "below" }); }
        scene.Reflections ??= new ScreenReflections(1, 60); _water.Append(scene, sight.Blend); foreach (var boat in sea.Boats) { var (at, turn) = boat.Place(sight.Blend); _water.AppendHull(scene, boat.Hull, at, turn, sight.Blend); } scene.SortTransparent(sight.Eye);
    }
}

/// <summary>A whaleboat with everything in it.</summary>
internal static class BoatLook
{
    /// <summary>The steering oar in the world. It turns around the stern, its blade lies along +X, and its loom reaches 2 metres into the boat along -X.</summary>
    public static Matrix4x4 Sweep(float steer, Matrix4x4 pose) => Matrix4x4.CreateRotationZ(-.21f) * Matrix4x4.CreateRotationY(-MathF.PI / 2 + steer * .24f) * Matrix4x4.CreateTranslation(.10f, 1.0f, Whaleboat.Long / 2 - .02f) * pose;

    private static readonly List<Mesh> Parts = []; private static Mesh? _oar, _stump, _sweep;
    public static void Load()
    {
        if (Parts.Count > 0) return; Shape boat = new(), rope = new(), sheet = new(), iron = new(), pale = new(); const float half = Whaleboat.Long / 2;
        static Vector3 Side(float t, float w, float out_ = 0) { float b = Whaleboat.Beam(t), k = Whaleboat.Keel(t), r = Whaleboat.Rim(t); var (s, c) = MathF.SinCos(w * MathF.PI / 2); return new((b + out_) * MathF.Pow(s, .8f), k + (r - k) * MathF.Pow(1 - c, 1.05f) - out_ * c, t * Whaleboat.Long / 2); }
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            // Nine strakes, each lapping over the one below.
            for (int k = 0; k < 9; k++) { float a = k / 9f, b = (k + 1) / 9f, tone = .82f + .3f * SeededNoise.At(k, s, 1, 8); boat.Sheet((u, v) => { float t = s > 0 ? 1 - 2 * u : 2 * u - 1; var p = Side(t, a + (b - a) * v, .018f * (1 - v)); return p with { X = p.X * s }; }, 26, 2, (u, v) => new(v * .16f + k * .37f, (s > 0 ? 1 - 2 * u : 2 * u - 1) * half + k * 1.7f), (_, _) => new(tone, tone, tone, 1)); }
            boat.Sheet((u, v) => { float t = (s < 0 ? 1 - 2 * u : 2 * u - 1) * .985f; var p = Side(t, v, -.03f); return new(p.X * s, p.Y + .02f * (1 - v), p.Z); }, 26, 10, (u, v) => new(v * 1.4f, (u * 2 - 1) * half), (_, v) => new(.85f, .85f, .85f, .55f + .45f * v));
            // Rail, ribs, the board that carries the thwarts, rowlocks.
            boat.Tube([.. Enumerable.Range(0, 33).Select(i => { var p = Side(i / 16f - 1, 1); return new Vector3(p.X * s, p.Y + .012f, p.Z); })], _ => .034f, 8); boat.Tube([.. Enumerable.Range(0, 25).Select(i => { var p = Side((i / 12f - 1) * .82f, .72f, -.05f); return new Vector3(p.X * s, p.Y, p.Z); })], _ => .022f, 6);
            for (int i = -9; i <= 9; i++) boat.Tube([.. Enumerable.Range(0, 7).Select(j => { var p = Side(i * .098f, .08f + j * .15f, -.042f); return new Vector3(p.X * s, p.Y, p.Z); })], _ => .016f, 5, false);
            foreach (int oar in (ReadOnlySpan<int>)[0, 1, 2, 3]) if (Whaleboat.Side(oar) == s) { float z = Whaleboat.Thwarts[oar]; var p = Side(z / half, 1); boat.Box(new(p.X * s, p.Y + .04f, z), new(.07f, .06f, .3f)); foreach (float d in (ReadOnlySpan<float>)[-.055f, .055f]) iron.Tube(new(p.X * s, p.Y + .05f, z + d), new(p.X * s, p.Y + .17f, z + d), .011f, 6); }
        }
        foreach (float e in (ReadOnlySpan<float>)[-1, 1]) boat.Tube([new(0, Whaleboat.Keel(e) - .04f, e * half * .985f), new(0, .4f, e * (half + .02f)), new(0, Whaleboat.Rim(e) + .16f, e * (half + .05f))], _ => .045f, 8); boat.Box(new(0, -.33f, 0), new(.07f, .09f, Whaleboat.Long * .86f));
        for (int i = -2; i <= 2; i++) boat.Box(new(i * .17f, -.165f, 0), new(.155f, .025f, 5.6f), seed: (uint)(i + 20)); foreach (float z in Whaleboat.Thwarts) boat.Box(new(0, .235f, z + .0f), new(Whaleboat.Beam(z / half) * 1.86f, .04f, .25f), seed: (uint)(z * 9 + 60)); foreach (float z in (ReadOnlySpan<float>)[-3.1f, 2.35f]) boat.Box(new(0, .28f, z), new(Whaleboat.Beam(z / half) * 1.84f, .04f, .3f), seed: (uint)(z * 9 + 60));
        // What goes ashore first.
        for (int k = 0; k < 5; k++) rope.Tube([.. Enumerable.Range(0, 25).Select(i => { var (sn, c) = MathF.SinCos(i * MathF.Tau / 24); float r = .23f - .012f * k; return new Vector3(sn * r, -.12f + k * .035f, -3.45f + c * r); })], _ => .018f, 6, false); rope.Rope(new(0, .75f, -4.2f), new(.12f, -.05f, -3.55f), .016f, .08f);
        Arkham.Crate(pale, iron, new(-.18f, .06f, 1.72f), new(.62f, .38f, .44f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, .06f), 3); sheet.Lump(new(.30f, .02f, 1.75f), new(.26f, .20f, .32f), 4, .22f, 16, 10, .35f); sheet.Lump(new(-.25f, .0f, -2.75f), new(.3f, .2f, .3f), 6, .25f, 16, 10, .3f); boat.Tube(new(.62f, .34f, -2.9f), new(.80f, .36f, 1.4f), .018f, 6); iron.Tube([new(.62f, .34f, -2.9f), new(.61f, .34f, -3.05f), new(.57f, .36f, -3.1f), new(.55f, .39f, -3.03f)], t => .014f - .006f * t, 6);
        iron.Tube(new(.38f, -.13f, 2.55f), new(.38f, .10f, 2.55f), .13f, 14); iron.Tube([.. Enumerable.Range(0, 13).Select(i => { var (sn, c) = MathF.SinCos(i * MathF.PI / 12); return new Vector3(.38f - c * .13f, .10f + sn * .13f, 2.55f); })], _ => .006f, 5, false);
        foreach (var (shape, look) in new[] { (boat, Looks.Boat), (rope, Looks.Rope), (sheet, Looks.Canvas), (iron, Looks.Iron), (pale, Looks.Wood) }) Parts.Add(shape.Build(look));
        // An oar points along +X from its rowlock. Its flat blade stands upright.
        var oar_ = new Shape(); oar_.Tube([new(-.95f, 0, 0), new(-.75f, 0, 0), new(0, 0, 0), new(2.0f, 0, 0)], t => t < .1f ? .019f : .029f - .006f * t, 8); Blade(oar_, 1.95f, .75f, .085f); oar_.Tube(new(-.12f, 0, 0), new(.12f, 0, 0), .034f, 8); _oar = oar_.Build(Looks.Spar);
        var stump = new Shape(); stump.Tube([new(-.95f, 0, 0), new(0, 0, 0), new(.7f, 0, 0), new(.95f, .01f, 0)], t => t < .1f ? .019f : t > .9f ? .008f : .028f, 7); _stump = stump.Build(Looks.Spar);
        var sweep = new Shape(); sweep.Tube([new(-2.05f, 0, 0), new(-1f, 0, 0), new(0, 0, 0), new(2.8f, 0, 0)], t => .024f + .010f * MathF.Sin(t * 3), 8); Blade(sweep, 2.7f, 1.1f, .10f); _sweep = sweep.Build(Looks.Spar);
        static void Blade(Shape s, float from, float length, float wide) { for (int f = -1; f <= 1; f += 2) s.Sheet((u, v) => { float t = f > 0 ? u : 1 - u, w = wide * MathF.Pow(MathF.Sin(Math.Clamp(t * .75f + .06f, 0, 1) * MathF.PI * .62f), .8f), y = (v * 2 - 1) * w; return new(from + t * length, y, f * (.013f * (1 - .6f * t)) * (1 - .7f * MathF.Pow(MathF.Abs(v * 2 - 1), 3))); }, 10, 6, (u, v) => new(v * wide * 2, u * length)); }
    }

    /// <summary>Where an oar is: it swings through the water in the first part of the stroke, and comes back over it. Shipped oars lie along the boat.</summary>
    public static Matrix4x4 Oar(Whaleboat boat, int i, float blend)
    {
        int side = Whaleboat.Side(i); float t = boat.Stroke, dip, swing; if (t < Whaleboat.Drive) { float k = t / Whaleboat.Drive; swing = -.62f + 1.20f * (k * k * (3 - 2 * k)); dip = .235f - .02f * MathF.Sin(k * MathF.PI); if (k < .1f) dip = .235f * k * 10; } else { float k = (t - Whaleboat.Drive) / (1 - Whaleboat.Drive); swing = .58f - 1.20f * (k * k * (3 - 2 * k)); dip = .235f - .33f * MathF.Pow(MathF.Sin(MathF.Min(1, k * 1.02f) * MathF.PI), .45f); }
        if (MathF.Abs(boat.Pull) < .1f && t < .002f) (swing, dip) = (0, .02f); if (boat.Pull < 0) swing = -swing; if (boat.Jammed(i)) (swing, dip) = (.75f, .12f); float ship = 1 - boat.Spread; swing = swing * (1 - ship) + 1.42f * ship; dip = dip * (1 - ship) - .06f * ship;
        // The rower sits on the other side of his oar, so the loom reaches over the middle of the boat.
        var turn = Matrix4x4.CreateRotationZ(-dip) * Matrix4x4.CreateRotationY(-swing); if (side < 0) turn *= Matrix4x4.CreateScale(-1, 1, 1); return turn * Matrix4x4.CreateTranslation(side * Whaleboat.Beam(Whaleboat.Thwarts[i] / Whaleboat.Long * 2), .66f, Whaleboat.Thwarts[i]) * boat.Pose(blend);
    }

    public static void Draw(Scene scene, Whaleboat boat, in Sight sight)
    {
        var pose = boat.Pose(sight.Blend); foreach (var part in Parts) scene.Batches.Add(new(part, [new(pose, Vector4.One)]) { Id = "whaleboat" });
        List<Instance> whole = [], broken = []; for (int i = 0; i < 4; i++) if (boat.Men[i]) (boat.Oars[i] ? whole : broken).Add(new(Oar(boat, i, sight.Blend), Vector4.One)); if (whole.Count > 0) scene.Batches.Add(new(_oar!, [.. whole]) { Id = "oars" }); if (broken.Count > 0) scene.Batches.Add(new(_stump!, [.. broken]) { Id = "stumps" });
        // The steering oar over the stern.
        var sweep = Sweep(boat.Swings(sight.Blend), pose); scene.Batches.Add(new(_sweep!, [new(sweep, Vector4.One)]) { Id = "steering-oar" });
    }
}
