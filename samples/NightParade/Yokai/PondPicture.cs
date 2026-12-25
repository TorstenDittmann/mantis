using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>The water of the mill pond as one sees it: brown and deep, with rings around whatever moves in it and red leaves on top. It follows the ticks and changes nothing.</summary>
internal sealed class PondPicture
{
    private static readonly ConditionalWeakTable<ProjectGame, PondPicture> All = [];
    public static PondPicture Of(ProjectGame w) => All.GetValue(w, _ => new());

    private static readonly WaterLook Brown = WaterLook.River with { Absorption = new(1.6f, 1.05f, 1.9f), Scatter = new(.008f, .014f, .005f), Turbidity = 7, Foam = 0 };
    private readonly Water _water; private readonly WaterGeometry _drawn; private long _tick = -1; private Vector3 _hunter, _kappa;
    private readonly (Vector2 At, float Turn, float Size, float Tint)[] _leaves;

    private PondPicture()
    {
        var m = MillPond.Middle; _water = new(MillPond.Level, bed: new WaterBed(new(m.X - 20, m.Z - 20), 40, (x, z) => Exact.Far(new(x, 0, z), m) > MillPond.Yard + 1.6f ? MillPond.Level + 2 : Ground.Height(x, z), 161)) { Ripples = new(224, .10f) { Fade = 1.6f, WaveSpeed = 1.5f, Focus = new(m.X, m.Z) } };
        _drawn = new(_water) { Sea = Brown, Rivers = Brown, Distance = 40, Spray = false };
        // The wind has pushed them together at the northern side.
        _leaves = [.. Enumerable.Range(0, 340).Select(i => { float a = Noise.Dice(i, 1, 5) * Tau, r = MillPond.Wide * Pow(Noise.Dice(i, 2, 5), .42f); var at = new Vector2(m.X + Sin(a) * r, m.Z + Cos(a) * r * .95f - .8f * Noise.Dice(i, 6, 5)); return (at, Noise.Dice(i, 3, 5) * Tau, .035f + .035f * Noise.Dice(i, 4, 5), Noise.Dice(i, 5, 5)); }).Where(l => MillPond.Depth(new(l.at.X, 0, l.at.Y), 0) > .02f)];
    }

    public void Draw(Canvas canvas, ProjectGame w, Kappa? k)
    {
        if (_tick < 0 || w.Tick < _tick) _tick = w.Tick - 1;
        for (int n = (int)Math.Min(4, w.Tick - _tick); n > 0; n--)
        {
            _water.Level = MillPond.Level + (k?.Risen ?? 0); Wade(w.Hunter.Feet, ref _hunter, .20f, .10f);
            if (k is { Here: true }) { Wade(k.Feet, ref _kappa, .22f, .10f); if (k.Mood == KappaMood.Under && k.Age % 5 == 0) Splash(k.Feet + k.Ahead * .35f, .34f, .13f); if (k.Mood == KappaMood.Dip && k.Ticks == 34 || k.Mood == KappaMood.Flood && k.Ticks % 48 == 0) Splash(k.Motion.Now.Skull, .45f, .22f); if (k.Motion.Now.Spill > .004f) Splash(k.Motion.Now.Lip, .12f, .05f); if (k.Age % 70 == 0) Splash(k.Motion.Now.Skull, .17f, .032f); if (k.Motion.Trod >= 0) Splash((k.Motion.Trod == 0 ? k.Motion.Now.LeftLeg : k.Motion.Now.RightLeg).C, .13f, .07f); }
            _water.Step();
        }
        // Still water is a mirror of what stands around it: without the trees in it, it would only be a hole full of sky.
        if (Vector3.Distance(canvas.Eye, MillPond.Middle) < 48 && canvas.Scene.LiveReflections.Count == 0) canvas.Scene.LiveReflections.Add((k?.Risen ?? 0) < .20f ? Mirror : High);
        // The moon lies on the flood, and whatever breaks the surface catches it: the shell, and the three places that stay dry.
        if (k is { Here: true, Risen: > .1f })
        {
            float share = Math.Min(1, k.Risen / .3f); var pale = new Vector3(.62f, .78f, 1) * share; var shell = k.Feet with { Y = _water.Level }; var toward = canvas.Eye - shell; toward.Y = 0; if (toward.LengthSquared() > .01f) toward = Vector3.Normalize(toward);
            canvas.Lights.Add(LocalLight.Point(shell - toward * .9f + new Vector3(0, 1.5f, 0), pale * .55f, 3.8f, false) with { Falloff = 1.3f, Scatter = 0 }); canvas.Lights.Add(LocalLight.Point(Ground.On(MillPond.Knoll) + new Vector3(-.7f, 2.4f, -.8f), pale * .26f, 5, false) with { Falloff = 1.3f, Scatter = 0 });
        }
        var here = Matrix4x4.CreateTranslation(MillPond.Middle with { Y = 0 }); float risen = _water.Level - MillPond.Level; if (risen < .02f && _tick < 1) _soaked = false; if (risen > MillPond.Flood - .06f) _soaked = true; canvas.Scene.Batches.Add(new(_soaked ? WetHigh : Wet, [new(here, Vector4.One)]) { Passes = RenderPass.Transparent, Id = "pond-wet" }); Rim.Draw(canvas, here);
        _tick = w.Tick; _drawn.Append(canvas.Scene, canvas.Blend); var list = new Instance[_leaves.Length];
        for (int i = 0; i < list.Length; i++) { var (at, turn, size, tint) = _leaves[i]; float drift = canvas.Time * .02f + i; float x = at.X + .10f * Sin(drift), z = at.Y + .10f * Cos(drift * 1.3f); var up = _water.Sample(x, z, out var s) ? s.Normal : Vector3.UnitY; float y = (s.Depth > 0 ? s.Height : MillPond.Level) - (i % 3 == 2 ? .10f * size : 0); var side = Vector3.Normalize(Vector3.Cross(up, new(Sin(turn), 0, Cos(turn)))); var front = Vector3.Cross(side, up); list[i] = new(new Matrix4x4(side.X * size, side.Y * size, side.Z * size, 0, up.X * size, up.Y * size, up.Z * size, 0, front.X * size, front.Y * size, front.Z * size, 0, x, y + .004f, z, 1), Vector4.Lerp(new(.34f, .045f, .012f, 1), new(.52f, .20f, .03f, 1), tint * tint)); }
        canvas.Scene.Batches.Add(risen > MillPond.Flood - .01f ? new(Drowned, [new(here, Vector4.One)]) : new(Murk, [new(Matrix4x4.CreateTranslation(MillPond.Middle.X, _water.Level - .13f, MillPond.Middle.Z), Vector4.One)])); for (int kind = 0; kind < 3; kind++) { int of = kind; canvas.Scene.Batches.Add(new(Leaves[kind], [.. list.Where((_, i) => i % 3 == of)])); } canvas.Scene.SortTransparent(canvas.Eye);
    }
    private void Wade(Vector3 at, ref Vector3 was, float radius, float depth) { float went = Exact.Far(at, was); was = at; if (went is > .008f and < .5f && MillPond.Depth(at, _water.Level - MillPond.Level) > .05f) Splash(at, radius, depth * Math.Min(1, went * 18)); }
    private void Splash(Vector3 at, float radius, float depth) { if (Exact.Far(at, MillPond.Middle) < 11) _water.Ripples!.Splash(new(at.X, at.Z), radius, depth); }

    /// <summary>
    /// A hand below the surface the pond is only mud. That hides what stands in it, as in a real mill pond.
    /// It also keeps the mist right: mist counts up to the first solid thing, and without this it would count through the water and show everything under it as a pale shape.
    /// </summary>
    private static Mesh Murk => field ??= Disc();
    private static Mesh Disc()
    {
        const int n = 64; float wide = MillPond.Yard + 1.5f; var v = new List<Vertex> { new(default, Vector3.UnitY, Vector4.One, default) }; var f = new List<uint>();
        for (int i = 0; i < n; i++) { var (s, c) = SinCos(i * Tau / n); v.Add(new(new(s * wide, 0, c * wide), Vector3.UnitY, Vector4.One, default)); f.AddRange([0, (uint)i + 1, (uint)((i + 1) % n) + 1]); }
        return new([.. v], [.. f]) { Material = new PbrMaterial(new(.030f, .034f, .016f, 1), 0, 1) };
    }

    // The island's ground is made of large triangles. Where the flood ends on the flat yard, they would cut its edge into a saw, so the drowned yard has its own fine ground.
    private static Mesh Drowned => field ??= Basin(MillPond.Level + MillPond.Flood);
    private static Mesh Basin(float level)
    {
        const int around = 220, rows = 70; float to = MillPond.Yard + 1.5f; var m = MillPond.Middle; var v = new List<Vertex>(); var f = new List<uint>(); Vector3 P(float x, float z) => new(x, Math.Max(Ground.Height(m.X + x, m.Z + z) + .022f, level - .13f), z);
        for (int j = 0; j <= rows; j++) for (int i = 0; i <= around; i++)
        {
            var (s, c) = SinCos(i * Tau / around); float r = to * j / rows; var at = P(s * r, c * r); float under = Math.Clamp((level - at.Y) / .13f, 0, 1);
            var n = Vector3.Normalize(new(P(at.X - .1f, at.Z).Y - P(at.X + .1f, at.Z).Y, .2f, P(at.X, at.Z - .1f).Y - P(at.X, at.Z + .1f).Y)); if (at.Y > level + .01f) at.Y -= .10f * Math.Min(1, (at.Y - level - .01f) / .03f);
            v.Add(new(at, n, new(Vector3.Lerp(new(.046f, .034f, .021f), new(.030f, .034f, .016f), under), 1), new(at.X, at.Z)));
        }
        for (uint j = 0; j < rows; j++) for (uint i = 0; i < around; i++) { uint a = j * (around + 1) + i, b = a + around + 1; f.AddRange([a, b, a + 1, a + 1, b, b + 1]); }
        return new([.. v], [.. f]) { Material = new PbrMaterial(Vector4.One, 0, .8f) };
    }

    private static LiveReflection Mirror => field ??= Mirrors(LiveReflection.Floor(MillPond.Middle, new(14, .45f, 14), 1, 512));
    // A mirror stands at one height. While the water climbs, the nearer one of two serves: it is a hand too high or too low, and waves hide that.
    private static LiveReflection High => field ??= Mirrors(LiveReflection.Floor(MillPond.Middle + new Vector3(0, MillPond.Flood, 0), new(18, .28f, 18), 1, 512));
    // Waves hide which trees behind the house are simple ones.
    private static LiveReflection Mirrors(LiveReflection one) { one.Layers = Shades.Mirrored; one.LodError = 4; return one; }
    /// <summary>Where the water has been the mud is dark and shines, and it dries over the width of two hands.</summary>
    private static Mesh Wet => field ??= Soaked(0);
    private static Mesh WetHigh => field ??= Soaked(MillPond.Flood);
    private bool _soaked;
    private static Mesh Soaked(float risen)
    {
        const int around = 150, rows = 34; float from = 5.5f, to = risen > 0 ? 18 : 13; var m = MillPond.Middle; var v = new List<Vertex>(); var f = new List<uint>(); float H(float x, float z) => Ground.Height(m.X + x, m.Z + z);
        for (int j = 0; j <= rows; j++) for (int i = 0; i <= around; i++)
        {
            var (s, c) = SinCos(i * Tau / around); float r = from + (to - from) * j / rows, x = s * r, z = c * r, h = H(x, z), over = h - MillPond.Level - risen + .05f * (Noise.Dice(i / 3, j / 2, 61) - .5f), a = over < -.02f ? 1 : 1 - Math.Clamp((over + .02f) / .20f, 0, 1);
            var n = Vector3.Normalize(new(H(x - .1f, z) - H(x + .1f, z), .2f, H(x, z - .1f) - H(x, z + .1f))); v.Add(new(new(x, h + .014f, z), n, new(1, 1, 1, .88f * a * a * (3 - 2 * a)), new(x, z)));
        }
        for (uint j = 0; j < rows; j++) for (uint i = 0; i < around; i++) { uint a = j * (around + 1) + i, b = a + around + 1; f.AddRange([a, b, a + 1, a + 1, b, b + 1]); }
        return new([.. v], [.. f]) { Material = new PbrMaterial(new(.046f, .034f, .021f, 1), 0, .24f) };
    }
    /// <summary>Stones of all sizes lie where the water ends, as somebody once set them, and rushes stand between them.</summary>
    private static readonly Homes.House Rim = new("pond-rim", (shell, fine, _) =>
    {
        var m = MillPond.Middle; Vector3 Edge(float a, float over) { var (s, c) = SinCos(a); float r = 5; while (r < 12 && Ground.Height(m.X + s * r, m.Z + c * r) < MillPond.Level + over) r += .05f; return new(s * r, Ground.Height(m.X + s * r, m.Z + c * r), c * r); } float D(int i, int k) => Noise.Dice(i, k, 63);
        for (int i = 0; i < 120; i++)
        {
            float a = i * Tau / 120 + .04f * D(i, 0); if (MathF.Abs(MathF.IEEERemainder(a - 1.22f, Tau)) < .42f || D(i / 7, 9) < .30f) continue; float size = .10f + .34f * D(i, 1) * D(i, 2); var at = Edge(a, -.07f + .12f * D(i, 3));
            shell.Stone(Homes.Looks.Field, at + new Vector3(0, size * .10f, 0), new Vector3(size * 1.5f, size * .8f, size * 1.15f), a + D(i, 4) * 3, .55f, new Vector3(.40f, .39f, .35f) * (.7f + .6f * D(i, 5)), 14);
        }
        for (int i = 0; i < 26; i++)
        {
            float a = 2.5f + 3.6f * D(i, 11); var at = Edge(a, -.16f + .14f * D(i, 12)); for (int k = 0; k < 12; k++) { int q = i * 31 + k; float turn = D(q, 13) * Tau, l = .55f + .75f * D(q, 14); var o = new Vector3(Sin(turn), 0, Cos(turn)); var foot = at + o * (.16f * D(q, 15)); fine.Timber(D(q, 16) > .5f ? Homes.Looks.Straw : Homes.Looks.Green, foot - new Vector3(0, .05f, 0), foot + o * l * .22f + new Vector3(0, l, 0), .007f, .003f, null, null, 0, o * l * -.05f); }
        }
    }, 13);

    /// <summary>A leaf of a red maple: seven fingers, a little curled at the tips.</summary>
    private static Mesh[] Leaves => field ??= [Maple([.50f, .85f, 1.05f, 1.15f, 1.05f, .85f, .50f], .72f, 0, .42f), Maple([.62f, .98f, 1.2f, 1.02f, .70f], .80f, .22f, .30f), Maple([.42f, .92f, .88f, 1.05f, 1.12f, .60f, .30f], .66f, -.17f, .12f)];
    /// <param name="curl">How far the rim bends up, or down into the water.</param>
    private static Mesh Maple(float[] tip, float apart, float curl, float rough)
    {
        var v = new List<Vertex> { new(new(0, .06f, 0), Vector3.UnitY, Vector4.One, default) }; var f = new List<uint>();
        for (int i = 0; i < tip.Length; i++) { float a = (i - (tip.Length - 1) / 2f) * apart; void P(float turn, float r, float y) => v.Add(new(new(Sin(a + turn) * r, y + curl * r * r * (.6f + .4f * Sin(i * 2.3f)), -Cos(a + turn) * r), Vector3.Normalize(new(Sin(a) * .25f, 1, -Cos(a) * .25f)), Vector4.One, default)); P(-.36f, .30f, .04f); P(-.13f, tip[i] * .62f, .05f); P(0, tip[i], .16f); P(.13f, tip[i] * .62f, .05f); }
        uint n = (uint)v.Count - 1; for (uint i = 1; i < n; i++) f.AddRange([0, i + 1, i, 0, i, i + 1]); return new([.. v], [.. f]) { Material = new PbrMaterial(rough < .2f ? new(.42f, .36f, .34f, 1) : Vector4.One, 0, rough) { Translucency = new(rough < .2f ? .1f : .4f) } };
    }
}
