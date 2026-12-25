using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A whaleboat with everything in it: nine lapped strakes a side that are white where the paint has held, grey and bare inside, with rope along her sides, her name at the bow,
/// and oars that her men really hold. See Art/ice/boat.glsl.
/// </summary>
internal static class BoatLook
{
    private const float Half = Whaleboat.Long / 2;
    /// <summary>Metres across one strake in the picture.</summary>
    public const float Strake = .16f;
    /// <summary>How far an oar reaches into the boat and out of it from its rowlock, and where the middle of the two hands is on it.</summary>
    private const float Loom = 1.44f, Out = 2.9f, Grip = 1.25f;
    /// <summary>How far behind his seat, as he looks, the lock of a rower's oar is.</summary>
    private const float Lock = .52f;

    /// <summary>The steering oar in the world. It turns around the stern, its blade lies along +X, and its loom reaches 2 metres into the boat along -X.</summary>
    public static Matrix4x4 Sweep(float steer, Matrix4x4 pose) => Matrix4x4.CreateRotationZ(-.21f) * Matrix4x4.CreateRotationY(-MathF.PI / 2 + steer * .24f) * Matrix4x4.CreateTranslation(.10f, 1.0f, Half - .02f) * pose;

    private static readonly List<Mesh> Parts = []; private static Mesh? _oar, _stump, _sweep; private static object? _from;

    // A point of the side: along from -1 at the bow to 1 at the stern, up from 0 at the keel to 1 at the rail.
    private static Vector3 Side(float t, float w, float off = 0) { float b = Whaleboat.Beam(t), k = Whaleboat.Keel(t), r = Whaleboat.Rim(t); var (s, c) = MathF.SinCos(w * MathF.PI / 2); return new((b + off) * MathF.Pow(s, .8f), k + (r - k) * MathF.Pow(1 - c, 1.05f) - off * c, t * Half); }
    private static Vector3 Side(float t, float w, float off, int side) { var p = Side(t, w, off); return p with { X = p.X * side }; }

    // What a vertex says to boat.glsl: paint, height, wear, shade.
    private const float Bare = 0, Grey = .5f, White = 1;
    private static Vector4 Tone(float paint, float wear = 0, float shade = 1) => new(paint, 0, wear, shade);
    private static Mesh Finish(Shape shape, ShaderMaterial look, float lift = 0) => shape.Build(look, v => v with { Color = v.Color with { Y = Math.Clamp((v.Position.Y + lift + .5f) / 1.6f, 0, 1) } }).Drawn();

    public static IEnumerable<float> Load()
    {
        if (Parts.Count > 0 && ReferenceEquals(_from, Stock.Of("c01"))) yield break; _from = Stock.Of("c01"); Parts.Clear(); Stock.Passing(() => { _from = null; Parts.Clear(); }); Shape hull = new(), wood = new(), rope = new(), sheet = new(), iron = new(), pale = new();
        foreach (int s in (int[])[-1, 1])
        {
            // Nine strakes, each lapping over the one below. The lowest edge of each is rubbed bare first.
            for (int k = 0; k < 9; k++)
            {
                float a = k / 9f, b = (k + 1) / 9f, tone = .88f + .16f * SeededNoise.At(k, s, 1, 8), shift = k * 1.7f + s; int row = k * 5 + (s > 0 ? 3 : 0);
                hull.Sheet((u, v) => Side(s > 0 ? 1 - 2 * u : 2 * u - 1, a + (b - a) * v, .020f * (1 - v), s), 40, 4, (u, v) => new((v + row) * Strake, (s > 0 ? 1 - 2 * u : 2 * u - 1) * Half + shift), (u, v) => Tone(White, v < .1f ? .9f : v > .9f ? .25f : .08f + .5f * MathF.Pow(MathF.Abs(2 * u - 1), 6), tone * (v > .9f && k < 8 ? .62f : 1)));
                // The thickness of its edge, which throws the line of shadow.
                hull.Sheet((u, v) => Side(s > 0 ? 1 - 2 * u : 2 * u - 1, a, .020f * v, s), 40, 1, (u, v) => new((row + .01f) * Strake + v * .02f, (s > 0 ? 1 - 2 * u : 2 * u - 1) * Half + shift), (_, _) => Tone(Bare, 0, .5f));
            }
            yield return s < 0 ? .1f : .5f;
            // The inside shows the same strakes.
            for (int k = 0; k < 9; k++) { float a = k / 9f, b = (k + 1) / 9f; int row = k * 3 + 40; wood.Sheet((u, v) => { float t = (s < 0 ? 1 - 2 * u : 2 * u - 1) * .985f; var p = Side(t, a + (b - a) * v, -.028f - .012f * v, s); return p with { Y = p.Y + .02f * (1 - (a + (b - a) * v)) }; }, 30, 2, (u, v) => new((v + row) * .15f, (u * 2 - 1) * Half + k * .9f), (_, v) => Tone(Grey, .1f + (v > .9f ? .3f : 0), (.55f + .45f * (a + (b - a) * v)) * (v > .9f ? .7f : 1))); }
            // Rail with a rubbing strake under it, the board that carries the thwarts, ribs.
            wood.Tone = Tone(Bare, 0, .80f); wood.Tube([.. Enumerable.Range(0, 41).Select(i => Side(i / 20f - 1, 1, .004f, s) + new Vector3(0, .014f, 0))], _ => .036f, 10);
            wood.Tone = Tone(White, .5f, .9f); wood.Tube([.. Enumerable.Range(0, 41).Select(i => Side((i / 20f - 1) * .99f, .90f, .022f, s))], _ => .019f, 8);
            wood.Tone = Tone(Grey, .3f, .8f); wood.Tube([.. Enumerable.Range(0, 25).Select(i => Side((i / 12f - 1) * .82f, .72f, -.055f, s))], _ => .024f, 6);
            for (int i = -9; i <= 9; i++) { wood.Tone = Tone(Grey, .25f + .3f * SeededNoise.At(i, s, 2, 8), .78f); wood.Tube([.. Enumerable.Range(0, 9).Select(j => Side(i * .098f, .06f + j * .118f, -.046f, s))], _ => .017f, 6, false); }
            foreach (int oar in (ReadOnlySpan<int>)[0, 1, 2, 3]) if (Whaleboat.Side(oar) == s)
            {
                // A block of oak on the rail, two iron pins, and a turn of tarred rope that keeps the oar.
                float z = Whaleboat.Thwarts[oar] + Lock; var p = Side(z / Half, 1, 0, s); wood.Tone = Tone(Bare, 0, .7f); wood.Box(new(p.X, p.Y + .035f, z), new(.075f, .05f, .34f), seed: (uint)oar + 3); foreach (float d in (ReadOnlySpan<float>)[-.05f, .05f]) iron.Tube([new(p.X, p.Y + .04f, z + d), new(p.X, p.Y + .13f, z + d * 1.05f), new(p.X, p.Y + .175f, z + d * 1.35f)], t => .011f - .002f * t, 8);
                for (int w = 0; w < 3; w++) rope.Tube([.. Enumerable.Range(0, 13).Select(i => { var (sn, c) = MathF.SinCos(i * MathF.Tau / 12); return new Vector3(p.X + c * .052f, p.Y + .012f + sn * .058f, z + (w - 1) * .021f + .13f); })], _ => .0095f, 6, false);
            }
            yield return s < 0 ? .3f : .7f;
            // The line along her side, for whoever is in the water. Short lashings hold it at the rail.
            for (int i = -4; i < 4; i++)
            {
                float a = i * .2f, sag = .10f + .05f * SeededNoise.At(i, s, 4, 8);
                rope.Tube([.. Enumerable.Range(0, 21).Select(j => { float t = j / 20f, x = 2 * t - 1, drop = sag * (1 - (MathF.Cosh(2.2f * x) - 1) / (MathF.Cosh(2.2f) - 1)); return Side(a + .2f * t, .875f - drop * .80f, .034f + .006f * x * x, s); })], _ => .0085f, 8, false);
            }
            // It runs through eyes of iron under the rubbing strake.
            for (int i = -4; i <= 4; i++) { var at = Side(i * .2f, .875f, .036f, s); iron.Tube([.. Enumerable.Range(0, 15).Select(j => { var (sn, c) = MathF.SinCos(j * MathF.Tau / 14); return at + new Vector3(c * .017f, sn * .021f + .004f, 0); })], _ => .0045f, 6, false); }
        }
        foreach (float e in (ReadOnlySpan<float>)[-1, 1]) { hull.Tone = Tone(White, .55f, .9f); hull.Tube([new(0, Whaleboat.Keel(e) - .04f, e * Half * .985f), new(0, .15f, e * (Half + .012f)), new(0, .5f, e * (Half + .03f)), new(0, Whaleboat.Rim(e) + .16f, e * (Half + .05f))], t => .045f - .006f * t, 10); iron.Tube([new(0, .0f, e * (Half + .045f)), new(0, .4f, e * (Half + .068f)), new(0, Whaleboat.Rim(e) + .05f, e * (Half + .088f))], _ => .012f, 6); }
        hull.Tone = Tone(White, .5f, .9f); hull.Box(new(0, -.33f, 0), new(.07f, .09f, Whaleboat.Long * .86f));
        yield return .8f;
        // Boards on the bottom, thwarts that breeches have polished, knees that hold them, and a stretcher for the feet of each rower.
        for (int i = -2; i <= 2; i++) { wood.Tone = Tone(Bare, 0, .62f + .1f * SeededNoise.At(i, 3, 5, 8)); wood.Box(new(i * .17f, -.165f, 0), new(.155f, .025f, 5.6f), seed: (uint)(i + 20)); }
        foreach (float z in Whaleboat.Thwarts) { float wide = Whaleboat.Beam(z / Half); wood.Tone = Tone(Bare, 0, .92f); wood.Box(new(0, .235f, z - .02f), new(wide * 1.86f, .04f, .25f), seed: (uint)(z * 9 + 60)); wood.Tone = Tone(Bare, 0, .6f); wood.Box(new(0, -.09f, z + .66f), new(wide * 1.45f, .10f, .03f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, .5f), (uint)(z * 9 + 90)); foreach (int s in (ReadOnlySpan<int>)[-1, 1]) wood.Tube([new(s * wide * .70f, .265f, z), new(s * wide * .86f, .29f, z), new(s * wide * .93f, .40f, z), new(s * wide * .965f, .50f, z)], t => .024f - .006f * t, 6); }
        foreach (float z in (ReadOnlySpan<float>)[-3.1f, 2.35f]) { wood.Tone = Tone(Grey, .3f, .9f); wood.Box(new(0, .28f, z), new(Whaleboat.Beam(z / Half) * 1.84f, .04f, .3f), seed: (uint)(z * 9 + 60)); }
        // What goes ashore first: a coil in the bow, a case, sacks, a boat hook, a bucket, and a cask of water in its chocks.
        for (int k = 0; k < 5; k++) rope.Tube([.. Enumerable.Range(0, 25).Select(i => { var (sn, c) = MathF.SinCos(i * MathF.Tau / 24); float r = .23f - .012f * k + .012f * SeededNoise.At(i, k, 6, 8); return new Vector3(sn * r, -.12f + k * .035f, -3.45f + c * r); })], _ => .018f, 8, false); rope.Rope(new(0, .75f, -4.2f), new(.12f, -.05f, -3.55f), .016f, .08f, 14, 8);
        Arkham.Crate(pale, iron, new(-.18f, .06f, 1.72f), new(.62f, .38f, .44f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, .06f), 3); sheet.Lump(new(.30f, .02f, 1.75f), new(.26f, .20f, .32f), 4, .22f, 26, 18, .35f); sheet.Lump(new(-.25f, .0f, -2.75f), new(.3f, .2f, .3f), 6, .25f, 26, 18, .3f);
        wood.Tone = Tone(Bare, 0, .85f); wood.Tube(new(.74f, .34f, -2.9f), new(.86f, .36f, 1.4f), .018f, 8); iron.Tube([new(.74f, .34f, -2.9f), new(.73f, .34f, -3.05f), new(.69f, .36f, -3.1f), new(.67f, .39f, -3.03f)], t => .014f - .006f * t, 8);
        iron.Sheet((u, v) => { var (sn, c) = MathF.SinCos(u * MathF.Tau); float r = .105f + .025f * v; return new(.38f - c * r, -.13f + v * .23f, 2.55f + sn * r); }, 20, 2); iron.Sheet((u, v) => { var (sn, c) = MathF.SinCos(u * MathF.Tau); float r = .10f + .025f * v; return new(.38f + c * r, -.125f + v * .225f, 2.55f + sn * r); }, 20, 2); iron.Tube([.. Enumerable.Range(0, 17).Select(i => { var (sn, c) = MathF.SinCos(i * MathF.PI / 16); return new Vector3(.38f - c * .13f, .10f + sn * .13f, 2.55f); })], _ => .005f, 6, false);
        wood.Sheet((u, v) => { var (sn, c) = MathF.SinCos(u * MathF.Tau); float r = .135f + .03f * MathF.Sin(v * MathF.PI); return new(-.35f + c * r, .03f - sn * r, 2.30f + v * .52f); }, 24, 8, (u, v) => new(u * .95f, v * .52f), (_, _) => Tone(Grey, .2f, .9f)); foreach (float z in (ReadOnlySpan<float>)[2.30f, 2.82f]) wood.Tube(new(-.35f, .03f, z - .006f), new(-.35f, .03f, z + .006f), .132f, 20); foreach (float z in (ReadOnlySpan<float>)[2.36f, 2.47f, 2.65f, 2.76f]) iron.Tube([.. Enumerable.Range(0, 25).Select(i => { var (sn, c) = MathF.SinCos(i * MathF.Tau / 24); float r = .137f + .03f * MathF.Sin((z - 2.30f) / .52f * MathF.PI); return new Vector3(-.35f + c * r, .03f + sn * r, z); })], _ => .006f, 5, false);
        Parts.Add(Finish(hull, Looks.Hulk)); Parts.Add(Finish(wood, Looks.Boat)); foreach (var (shape, look) in new[] { (rope, Looks.Rope), (sheet, Looks.Canvas), (iron, Looks.Iron), (pale, Looks.Wood) }) Parts.Add(shape.Build(look).Drawn());

        // An oar points along +X from its rowlock. Its flat blade stands upright, white where the paint has held, and the loom wears leather in the lock.
        var o = new Shape(); o.Tone = Tone(Bare, 0, .95f); o.Tube([new(-Loom, 0, 0), new(-Loom + .02f, 0, 0), new(-1.05f, 0, 0), new(-.95f, 0, 0), new(0, 0, 0), new(1.4f, 0, 0), new(2.15f, 0, 0)], t => t < .1f ? .016f : t < .45f ? .019f : t < .6f ? .026f : .029f - .009f * t, 12); Blade(o, 2.08f, Out - 2.08f, .088f); o.Tone = Tone(Bare, 0, .30f); o.Tube(new(-.13f, 0, 0), new(.13f, 0, 0), .032f, 12); _oar = Finish(o, Looks.Boat, .8f);
        var stump = new Shape(); stump.Tone = Tone(Bare, 0, .95f); stump.Tube([new(-Loom, 0, 0), new(-1.05f, 0, 0), new(-.95f, 0, 0), new(0, 0, 0), new(.7f, 0, 0), new(.95f, .01f, 0)], t => t < .3f ? .019f : t > .9f ? .008f : .030f, 10); _stump = Finish(stump, Looks.Boat, .8f);
        var sweep = new Shape(); sweep.Tone = Tone(Bare, 0, .95f); sweep.Tube([new(-2.05f, 0, 0), new(-1.4f, 0, 0), new(-1.3f, 0, 0), new(0, 0, 0), new(2.8f, 0, 0)], t => t < .3f ? .020f : .023f + .008f * MathF.Sin(t * 3), 12); Blade(sweep, 2.7f, 1.1f, .10f); _sweep = Finish(sweep, Looks.Boat, .8f);
        static void Blade(Shape s, float from, float length, float wide) { for (int f = -1; f <= 1; f += 2) s.Sheet((u, v) => { float t = f > 0 ? u : 1 - u, w = wide * MathF.Pow(MathF.Sin(Math.Clamp(t * .75f + .06f, 0, 1) * MathF.PI * .62f), .8f), y = (v * 2 - 1) * w; return new(from + t * length, y, f * (.013f * (1 - .6f * t)) * (1 - .7f * MathF.Pow(MathF.Abs(v * 2 - 1), 3))); }, 14, 8, (u, v) => new(v * wide * 2, u * length), (u, v) => { float t = f > 0 ? u : 1 - u; return Tone(t < .22f ? Bare : White, .15f + .5f * MathF.Pow(MathF.Abs(v * 2 - 1), 4) + (t > .93f ? .6f : 0)); }); }
    }

    /// <summary>The names of the boats, painted with a flat brush by somebody who is better with ropes.</summary>
    public static Atlas Names()
    {
        const int wide = 1024, high = 512, row = high / 4; var pixels = new byte[wide * high * 4]; Dictionary<char, float[][]> strokes = new()
        {
            ['A'] = [[0, 0, .5f, 1], [.5f, 1, 1, 0], [.2f, .36f, .8f, .36f]], ['R'] = [[0, 0, 0, 1], [0, 1, .65f, 1], [.65f, 1, .9f, .86f], [.9f, .86f, .9f, .66f], [.9f, .66f, .65f, .52f], [.65f, .52f, 0, .52f], [.45f, .52f, .95f, 0]], ['K'] = [[0, 0, 0, 1], [.9f, 1, 0, .42f], [.3f, .6f, .95f, 0]],
            ['H'] = [[0, 0, 0, 1], [.9f, 0, .9f, 1], [0, .52f, .9f, .52f]], ['M'] = [[0, 0, .08f, 1], [.08f, 1, .55f, .25f], [.55f, .25f, 1.02f, 1], [1.02f, 1, 1.1f, 0]], ['1'] = [[.2f, .8f, .5f, 1], [.5f, 1, .5f, 0], [.2f, 0, .8f, 0]], ['2'] = [[.05f, .8f, .25f, 1], [.25f, 1, .65f, 1], [.65f, 1, .85f, .78f], [.85f, .78f, .8f, .58f], [.8f, .58f, .05f, 0], [.05f, 0, .9f, 0]],
            ['3'] = [[.05f, .9f, .3f, 1], [.3f, 1, .7f, 1], [.7f, 1, .85f, .78f], [.85f, .78f, .4f, .54f], [.4f, .54f, .88f, .34f], [.88f, .34f, .75f, .04f], [.75f, .04f, .3f, 0], [.3f, 0, .02f, .14f]], ['4'] = [[.65f, 0, .65f, 1], [.65f, 1, 0, .32f], [0, .32f, .95f, .32f]],
        };
        for (int n = 0; n < 4; n++)
        {
            string text = $"ARKHAM {n + 1}"; float pen = 60; int seen = 0;
            foreach (char c in text)
            {
                if (c == ' ') { pen += 70; continue; } seen++; float tall = 74 + 5 * SeededNoise.At(seen, n, 1, 12), lean = 3 * (SeededNoise.At(seen, n, 2, 12) - .5f), lift = 27 + 5 * (SeededNoise.At(seen, n, 3, 12) - .5f);
                foreach (var l in strokes[c]) { Vector2 a = new(pen + l[0] * 72 + l[1] * lean, lift + l[1] * tall), b = new(pen + l[2] * 72 + l[3] * lean, lift + l[3] * tall), way = b - a; float all = way.LengthSquared(), thick = MathF.Abs(way.X) > MathF.Abs(way.Y) * 2 ? 5.5f : 8.5f; for (int y = 0; y < row; y++) for (int x = (int)MathF.Min(a.X, b.X) - 12; x < MathF.Max(a.X, b.X) + 12; x++) { if (x < 0 || x >= wide) continue; var p = new Vector2(x, y); float t = Math.Clamp(Vector2.Dot(p - a, way) / all, 0, 1), d = Vector2.Distance(p, a + way * t) - 1.6f * SeededNoise.Value(new Vector2(x, y + n * 200) / 9f, 13); int at = ((n * row + row - 1 - y) * wide + x) * 4; byte v = (byte)Math.Clamp(128 + (thick - d) * 40, 0, 255); if (v > pixels[at]) pixels[at] = v; } }
                pen += c is 'M' ? 118 : 106;
            }
        }
        for (int i = 3; i < pixels.Length; i += 4) pixels[i] = 255; return new(wide, high, pixels);
    }

    /// <summary>Where an oar is: it swings through the water in the first part of the stroke, and comes back over it. Shipped oars lie along the boat.</summary>
    public static Matrix4x4 Oar(Whaleboat boat, int i, float blend)
    {
        const float high = .07f, deep = .205f; int side = Whaleboat.Side(i); float t = boat.Stroke, dip, swing; static float Ease(float k) { k = Math.Clamp(k, 0, 1); return k * k * (3 - 2 * k); }
        if (t < Whaleboat.Drive) { float k = t / Whaleboat.Drive; swing = -.31f + .57f * Ease((k - .04f) / .92f); dip = high + (deep - high) * Ease(MathF.Min(k / .12f, (1.04f - k) / .1f)); } else { float k = (t - Whaleboat.Drive) / (1 - Whaleboat.Drive); swing = .26f - .57f * Ease((k - .08f) / .86f); dip = high + (deep - high) * .4f * Ease(1 - k / .06f) - .03f * MathF.Sin(k * MathF.PI); }
        if (boat.Pull < 0) swing = -.05f - swing; if (boat.Jammed(i)) (swing, dip) = (.42f, .10f); float ship = 1 - boat.Spread; swing = swing * (1 - ship) + 1.42f * ship; dip = dip * (1 - ship) - .06f * ship; float z = Whaleboat.Thwarts[i] + Lock;
        return Matrix4x4.CreateRotationZ(-dip) * Matrix4x4.CreateRotationY(side > 0 ? -swing : MathF.PI + swing) * Matrix4x4.CreateTranslation(side * Whaleboat.Beam(z / Half), Whaleboat.Rim(z / Half) + .095f, z) * boat.Pose(blend);
    }

    /// <summary>Set a man on his thwart, with both hands on his oar as long as it is out.</summary>
    public static void Seat(World world, Whaleboat boat, int i, Person man)
    {
        int side = Whaleboat.Side(i); man.Feet = boat.Out(new(side * (Whaleboat.Beam((Whaleboat.Thwarts[i] + Lock) / Half) - Grip), -.045f, Whaleboat.Thwarts[i])); man.Yaw = boat.Yaw + MathF.PI; bool rows = boat.Spread > .55f && boat.Oars[i]; man.Act(rows ? "row" : "sit");
        float t = boat.Stroke; man.Stroke = t < Whaleboat.Drive ? t / Whaleboat.Drive * .45f : .45f + (t - Whaleboat.Drive) / (1 - Whaleboat.Drive) * .55f; if (!rows) return;
        man.Hold(world, blend => { var oar = Oar(boat, i, blend); Vector3 far = Vector3.Transform(new(-Grip - .13f, 0, 0), oar), near = Vector3.Transform(new(-Grip + .13f, 0, 0), oar); return side > 0 ? (near, far) : (far, near); });
    }
    /// <summary>Set a man at the steering oar.</summary>
    public static void Helm(World world, Whaleboat boat, Person man)
    {
        man.Feet = boat.Out(new(.46f, .30f, Half - 1.75f)); man.Yaw = boat.Yaw - .5f; man.Act("stand"); man.Hold(world, blend => { var oar = Sweep(boat.Swings(blend), boat.Pose(blend)); return (Vector3.Transform(new(-1.92f, 0, 0), oar), Vector3.Transform(new(-1.62f, 0, 0), oar)); });
    }

    // The blades come out wet. For a second they lose a string of drops, first many, then single ones.
    private static readonly ParticleEffect Drops = new() { Capacity = 60, Rate = 26, Bursts = [new(0, 16)], Duration = .95f, Lifetime = new(.22f, .36f), Shape = ParticleShape.Sphere, ShapeSize = new(.09f, .03f, .09f), Direction = -Vector3.UnitY, Spread = .5f, Speed = new(.05f, .5f), Gravity = new(0, -9.8f, 0), Size = new(.012f, .034f), Opacity = new(.9f, .9f, .9f, .5f), StartColor = new(.80f, .87f, .92f), EndColor = new(.80f, .87f, .92f), Look = ParticleLook.Lit };
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Whaleboat, (float Before, int Count, ParticleEmitter? Now)[]> Wet = new();
    private static void Drip(Scene scene, Whaleboat boat, in Sight sight)
    {
        var all = Wet.GetValue(boat, _ => new (float, int, ParticleEmitter?)[4]);
        for (int i = 0; i < 4; i++)
        {
            ref var wet = ref all[i]; if (!boat.Oars[i] || !boat.Men[i]) { wet.Now = null; continue; } var blade = Vector3.Transform(new(Whaleboat.Oar - .1f, -.06f, 0), Oar(boat, i, sight.Blend));
            if (wet.Before < Whaleboat.Drive && boat.Stroke >= Whaleboat.Drive && boat.Spread > .85f) wet.Now = new(Drops, (uint)(i * 97 + wet.Count++), blade, sight.Seconds); wet.Before = boat.Stroke;
            if (wet.Now is not { } drops) continue; if (drops.Finished(sight.Seconds)) { wet.Now = null; continue; } drops.Position = blade; drops.Advance(sight.Seconds); drops.Draw(scene);
        }
    }

    public static void Draw(Scene scene, Whaleboat boat, in Sight sight)
    {
        Drip(scene, boat, sight);
        var pose = boat.Pose(sight.Blend); var own = new Vector4(boat.Name == "ours" ? 0 : 1, 0, 0, 1); foreach (var part in Parts) scene.Batches.Add(new(part, [new(pose, ReferenceEquals(part, Parts[0]) || ReferenceEquals(part, Parts[1]) ? own : Vector4.One)]) { Id = "whaleboat" });
        List<Instance> whole = [], broken = []; for (int i = 0; i < 4; i++) if (boat.Men[i]) (boat.Oars[i] ? whole : broken).Add(new(Oar(boat, i, sight.Blend), Vector4.One)); if (whole.Count > 0) scene.Batches.Add(new(_oar!, [.. whole]) { Id = "oars" }); if (broken.Count > 0) scene.Batches.Add(new(_stump!, [.. broken]) { Id = "stumps" });
        // The steering oar over the stern.
        scene.Batches.Add(new(_sweep!, [new(Sweep(boat.Swings(sight.Blend), pose), Vector4.One)]) { Id = "steering-oar" });
    }
}
