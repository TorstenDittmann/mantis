using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The five things that Danforth lays out beside the plane at the edge of the city, half in the snow, of which three fit in the bag. What was taken is gone,
/// and what was left behind lies there still in the evening, with more snow on it.
/// </summary>
/// <param name="laid">The place from which <see cref="Things"/> counts.</param>
/// <param name="evening">Hours later, in chapter 14.</param>
internal sealed class Bagfuls(Vector2 laid, bool evening = false) : Place
{
    /// <summary>What a chapter names in its <see cref="Chapter.Packs"/> when they lie there. Their pictures are small, because a page is nearly full in chapter 14.</summary>
    public static string[] Packs => ["c03", "bag"];
    /// <summary>From the plane to the things, in the morning and in the evening: the two stand there when chapter 8 begins.</summary>
    public static readonly Vector2 Off = new(11.3f, -8.6f);
    /// <summary>What it is called in the facts of the story, where it lies, and how high the hand takes it.</summary>
    public static readonly (string Id, Vector3 At)[] Things = [("rifle", new(3.80f, .42f, 2.5f)), ("rounds", new(4.60f, .10f, 2.95f)), ("flares", new(5.30f, .10f, 3.35f)), ("dynamite", new(5.95f, .20f, 4)), ("furs", new(2.80f, .20f, 3.05f))];
    /// <summary>Where one takes hold of a thing.</summary>
    public static Vector3 Spot(Level level, Vector2 laid, string id) { var at = Things.First(t => t.Id == id).At; return level.On(laid.X + at.X, laid.Y + at.Z) + new Vector3(0, at.Y, 0); }

    private static readonly Vector3 Hide = Maker.Tone(0x6b4c33), Pale = Maker.Tone(0xa8977c), Belt = Maker.Tone(0x5a3820), Loop = Maker.Tone(0x4a2d1a), Roll = Maker.Tone(0xb9a87c), Deal = Maker.Tone(0xb09a78), Dust = Maker.Tone(0xc9ab78), Hemp = Maker.Tone(0xb8a888);
    private readonly Dictionary<string, Standing> _lies = []; private readonly Dictionary<string, Matrix4x4[]> _bits = []; private bool _up;
    /// <summary>How much deeper they lie in the evening.</summary>
    private float Sunk => evening ? .045f : 0;

    /// <summary>Everything lies in a hollow of its own in the soft snow, and whoever laid it there has walked from one to the next.</summary>
    public override void Lay(World world, Level level)
    {
        _up = false; Vector2 On(float x, float z) => new(laid.X + x, laid.Y + z); foreach (var (id, at) in Things)
        {
            var (half, turn, wide) = id switch { "rifle" => (.06f, .4f, .09f), "rounds" => (.24f, -.18f, .13f), "flares" => (.17f, .22f, .20f), "dynamite" => (.12f, .45f, .28f), _ => (.12f, -.35f, .30f) }; var (s, c) = SinCos(turn);
            level.Pressed.Add(new(On(at.X - c * half, at.Z - s * half), On(at.X + c * half, at.Z + s * half), wide, evening ? .7f : .95f, Press.Kind.Body, at.X));
            for (int i = 0; i < 4; i++) { float a = -.5f + i * .36f + .2f * Sin(at.X * 5 + i), far = .62f + .12f * (i % 2); var heel = On(at.X + Sin(a) * far, at.Z + Cos(a) * far); level.Pressed.Add(new(heel, heel + new Vector2(-Sin(a * .6f), -Cos(a * .6f)) * .29f, .058f, evening ? .3f : .6f, Press.Kind.Boot, i % 2)); }
        }
    }
    public override IEnumerable<float> Load(World world)
    {
        _lies.Clear(); _bits.Clear(); _up = false; int done = 0;
        foreach (var (id, spot) in Things)
        {
            var ground = world.Level.On(laid.X + spot.X, laid.Y + spot.Z); var (maker, lie) = id switch { "rifle" => Rifle(), "rounds" => Rounds(), "flares" => Flares(), "dynamite" => Dynamite(), _ => Furs() };
            var at = lie * Matrix4x4.CreateTranslation(ground - new Vector3(0, Sunk, 0)); var all = new Maker().Join(maker, at); if (_bits.TryGetValue(id, out var bits)) for (int i = 0; i < bits.Length; i++) bits[i] *= at;
            var one = _lies[id] = new(); one.Add("bag-" + id, all, false, inside: id is not ("rifle" or "dynamite")); yield return ++done / (float)Things.Length;
        }
    }

    /// <summary>A box of the ship, sunk to half its height, on which the rifle leans with its butt in the snow.</summary>
    private (Maker, Matrix4x4) Rifle()
    {
        var m = new Maker().Join(Wares.Of("crate", new(.30f, .20f, .20f), 8), Matrix4x4.CreateFromYawPitchRoll(.25f, .05f, -.07f) * Matrix4x4.CreateTranslation(-.42f, -.13f, -.20f));
        // It lies on its side a little, so that one sees the bolt.
        _bits["rifle"] = [Matrix4x4.CreateRotationZ(-.5f) * Matrix4x4.CreateRotationX(.52f) * Matrix4x4.CreateRotationY(1.12f) * Matrix4x4.CreateTranslation(-.02f, .19f, .03f)]; return (m, Matrix4x4.Identity);
    }

    /// <summary>A belt of leather with twelve loops, and a round in each.</summary>
    private (Maker, Matrix4x4) Rounds()
    {
        var m = new Maker(); const int n = 12; const float step = .0245f; Vector3 On(float x, float z, float y) { float bend = .55f * x * x; return new(x, .012f * Sin(x * 13) + y, z + bend); }
        m.Sheet(Finish.Leather, (u, v) => On(-.31f + .62f * u, .030f - v * .060f, .003f), new(.62f, .06f), 90, 4, Belt).Sheet(Finish.Leather, (u, v) => On(-.31f + .62f * u, -.030f + v * .060f, -.001f), new(.62f, .06f), 60, 2, Belt * .6f);
        var bits = new Matrix4x4[n]; for (int i = 0; i < n; i++)
        {
            float x = (i - (n - 1) / 2f) * step; bits[i] = Matrix4x4.CreateRotationY(-.55f * 2 * x) * Matrix4x4.CreateTranslation(On(x, .021f, .0105f));
            m.Sheet(Finish.Leather, (u, v) => { float a = PI * (1.12f - 1.24f * u); return On(x + .0098f * Cos(a), .013f - v * .026f, .0105f + .0092f * Sin(a)); }, new(.035f, .026f), 12, 2, Loop);
        }
        // The buckle, and the holes at the other end.
        foreach (float z in (ReadOnlySpan<float>)[-.031f, .031f]) m.Add(Finish.Brass, Solid.Tube(Curve.Line(On(-.335f, z, .007f), On(-.293f, z, .007f)), .0028f, sides: 8), Matrix4x4.Identity, Pale); foreach (float x in (ReadOnlySpan<float>)[-.335f, -.314f, -.293f]) m.Add(Finish.Brass, Solid.Tube(Curve.Line(On(x, -.031f, .007f), On(x, .031f, .007f)), .0026f, sides: 8), Matrix4x4.Identity, Pale);
        for (int i = 0; i < 4; i++) m.Add(Finish.Dark, Solid.Cylinder(.0030f, .0008f, 10), Matrix4x4.CreateTranslation(On(.205f + i * .022f, 0, .0034f)), Vector3.One * .01f);
        _bits["rounds"] = bits; return (m, Matrix4x4.CreateRotationX(.28f) * Matrix4x4.CreateRotationY(.18f) * Matrix4x4.CreateTranslation(0, .035f, 0));
    }

    /// <summary>A roll of canvas, laid open, with six flares in its pockets.</summary>
    private (Maker, Matrix4x4) Flares()
    {
        var m = new Maker(); const float step = .040f; Vector3 On(float x, float z, float y) { float end = MathF.Max(0, Abs(x) - .14f); return new(x, y + .006f * Sin(x * 17 + z * 9) + (x > 0 ? 2.2f : .4f) * end * end * 4, z); }
        m.Sheet(Finish.Tarp, (u, v) => On(-.21f + .42f * u, .13f - v * .26f, .002f), new(.42f, .26f), 60, 24, Roll).Sheet(Finish.Tarp, (u, v) => On(-.21f + .42f * u, -.13f + v * .26f, -.003f), new(.42f, .26f), 40, 12, Roll * .7f);
        var bits = new Matrix4x4[6]; for (int i = 0; i < 6; i++)
        {
            float x = (i - 2.5f) * step; bits[i] = Matrix4x4.CreateRotationZ(i * 1.3f) * Matrix4x4.CreateRotationY(.05f * Sin(i * 2.3f)) * Matrix4x4.CreateTranslation(On(x, .055f - .006f * (i % 3), .0165f));
            m.Sheet(Finish.Tarp, (u, v) => { float a = PI * (1.12f - 1.24f * u); return On(x + .0165f * Cos(a), .036f - v * .085f, .0145f + .0158f * Sin(a)); }, new(.055f, .085f), 14, 5, Roll * 1.1f);
        }
        // The tapes that tie it.
        m.Sheet(Finish.Tarp, (u, v) => new(.20f + .20f * u, .05f * (1 - u) * (1 - u) + .012f * Sin(u * 9), .02f + .05f * Sin(u * 4) + (v - .5f) * .016f), new(.2f, .016f), 24, 1, Pale).Sheet(Finish.Tarp, (u, v) => new(.20f + .20f * u, .05f * (1 - u) * (1 - u) + .012f * Sin(u * 9) - .001f, .02f + .05f * Sin(u * 4) - (v - .5f) * .016f), new(.2f, .016f), 24, 1, Pale);
        _bits["flares"] = bits; return (m, Matrix4x4.CreateRotationX(.24f) * Matrix4x4.CreateRotationY(-.22f) * Matrix4x4.CreateTranslation(0, .045f, 0));
    }

    /// <summary>An open box with sawdust, and three sticks on it.</summary>
    private (Maker, Matrix4x4) Dynamite()
    {
        var m = new Maker(); const float x = .19f, z = .13f, h = .20f, t = .016f; for (int row = 0; row < 2; row++)
        {
            float y = .05f + row * .10f; foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Beam(Finish.Planks, new(-x, y, s * z), new(x, y, s * z), t, .097f, Deal * (.85f + .1f * row)).Beam(Finish.Planks, new(s * (x - t / 2), y, -z + t / 2), new(s * (x - t / 2), y, z - t / 2), t, .097f, Deal * (.92f - .1f * row));
        }
        foreach (float a in (ReadOnlySpan<float>)[-1, 1]) foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Beam(Finish.Timber, new(a * (x - .03f), .004f, s * (z + .014f)), new(a * (x - .03f), h - .004f, s * (z + .014f)), .034f, .013f, Deal * .8f);
        // The sawdust is heaped in the corners and damp in the middle.
        m.Sheet(Finish.Timber, (u, v) => { float a = u * 2 - 1, b = 1 - v * 2; return new(a * (x - t), .118f + .030f * (a * a + b * b) * .6f + .004f * Sin(a * 5 + b * 3), b * (z - t / 2)); }, new(.35f, .25f), 40, 30, Dust);
        // The lid stands against it, with the nails still in it.
        for (int i = 0; i < 3; i++) m.Beam(Finish.Planks, new(.235f + i * .012f, .00f + i * .088f, -.15f), new(.235f + i * .012f, .00f + i * .088f, .15f), .014f, .084f, Deal * (.8f + .08f * i), .13f);
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) { m.Beam(Finish.Timber, new(.246f, -.03f, s * .11f), new(.272f, .20f, s * .11f), .036f, .012f, Deal * .7f); for (int i = 0; i < 3; i++) m.Add(Finish.Iron, Solid.Cylinder(.0016f, .034f, 6), Matrix4x4.CreateRotationZ(PI / 2 - .2f) * Matrix4x4.CreateTranslation(.222f + i * .012f, .0f + i * .088f, s * .11f), Maker.Tone(0x5a5654)); }
        Matrix4x4 Stick(float turn, float px, float py, float pz, float up) => Matrix4x4.CreateRotationZ(PI / 2 - up) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(px, py, pz);
        _bits["dynamite"] = [Stick(.10f, .02f, .150f, -.050f, .04f), Stick(-.12f, .00f, .148f, .012f, -.03f), Stick(.32f, .02f, .172f, .055f, .10f)]; return (m, Matrix4x4.CreateFromYawPitchRoll(-.45f, .13f, .08f) * Matrix4x4.CreateTranslation(0, -.045f, 0));
    }

    /// <summary>The second set of furs: a coat and breeches, folded, with the hood on top and a rope around them.</summary>
    private static (Maker, Matrix4x4) Furs()
    {
        var m = new Maker(); (float X, float Y, float Z, float Wide, float High, float Deep, float Turn)[] folds = [(0, .035f, 0, .27f, .050f, .20f, .03f), (.01f, .105f, .005f, .26f, .047f, .19f, -.05f), (-.01f, .170f, -.005f, .245f, .045f, .185f, .06f)];
        for (int k = 0; k < folds.Length; k++)
        {
            var f = folds[k]; int seed = k; Vector3 Hull(float u, float v)
            {
                // A pillow with flat sides. The way around is u, and v runs from one end to the other.
                float a = u * Tau, e = MathF.Sqrt(MathF.Max(0, 1 - Pow(Abs(v * 2 - 1), 5))), c = Cos(a), s = Sin(a), x = Sign(c) * Pow(Abs(c), .55f) * f.Wide * (.90f + .10f * e), y = Sign(s) * Pow(Abs(s), .8f) * f.High * e, z = (v * 2 - 1) * f.Deep; float rope = Exp(-Pow(x / .030f, 2)) + Exp(-Pow(z / .028f, 2));
                float fold = .013f * Sin(x * 19 + seed * 2 + 2.6f * Sin(z * 13 + seed)) * e + .007f * Sin(z * 31 + x * 17 + seed) * e; y += (y > 0 ? 1 : .3f) * fold - (y > 0 ? .016f : 0) * MathF.Min(1, rope) * e; var (sn, cs) = SinCos(f.Turn); return new(f.X + x * cs + z * sn, f.Y + y, f.Z - x * sn + z * cs);
            }
            var tone = Hide * (.9f + .12f * k); m.Sheet(Finish.Fur, (u, v) => Hull(1 - u, v), new(1.1f, .42f), 72, 40, tone);
            // The pelt: short hairs that all lie one way, some of them lighter at the tip.
            const int many = 5200; var hairs = new Vertex[many * 3]; var corners = new uint[many * 6]; for (int i = 0; i < many; i++)
            {
                float H(int n) => Maker.Hash(i, 40 + k * 10 + n); float u = H(0), v = .02f + .96f * H(1); var at = Hull(u, v); var normal = Vector3.Cross(Hull(u, v + .004f) - at, Hull(u + .004f, v) - at); normal = normal.LengthSquared() > 1e-14f ? Vector3.Normalize(normal) : Vector3.UnitY; if (Vector3.Dot(normal, at - new Vector3(f.X, f.Y, f.Z)) < 0) normal = -normal;
                var lie = Vector3.Normalize(new Vector3(H(2) - .5f, -.25f, .75f + .3f * H(3)) + normal * .62f); var side = Vector3.Normalize(Vector3.Cross(normal, lie)) * .0016f; float far = .014f + .014f * H(4); var bright = tone * (.55f + 1.1f * H(5) * H(5));
                hairs[i * 3] = new(at - side, normal, new(bright * .7f, 0), new(u * 9, v * 4)); hairs[i * 3 + 1] = new(at + side, normal, new(bright * .7f, 0), new(u * 9 + .01f, v * 4)); hairs[i * 3 + 2] = new(at + lie * far, normal, new(bright * 1.3f, 0), new(u * 9, v * 4 + .02f));
                uint n0 = (uint)i * 3; (corners[i * 6], corners[i * 6 + 1], corners[i * 6 + 2], corners[i * 6 + 3], corners[i * 6 + 4], corners[i * 6 + 5]) = (n0, n0 + 1, n0 + 2, n0, n0 + 2, n0 + 1);
            }
            m.Join(new Mesh(hairs, corners), Finish.Fur);        }
        // The hood, with its rim of pale fur, lies on top.
        var rim = new Vector3[29]; for (int i = 0; i <= 28; i++) { var (s, c) = SinCos(i * Tau / 28); rim[i] = new(.105f + .092f * c, .222f + .006f * Sin(i * 1.9f), .06f + .078f * s); }
        for (int i = 0; i < 28; i++) for (int k = 0; k < 40; k++)
        {
            // Each hair is a thin blade that bends outward and down.
            float H(int n) => Maker.Hash(i * 31 + k, 700 + n); var at = Vector3.Lerp(rim[i], rim[i + 1], H(1)); var away = Vector3.Normalize(at - new Vector3(.105f, .19f, .06f) + new Vector3(H(2) - .5f, H(3) - .35f, H(4) - .5f) * .09f); float far = .020f + .020f * H(5); var tip = at + away * far - new Vector3(0, far * .35f, 0); m.Beam(Finish.Fur, at - away * .006f, tip, .0034f, .0016f, Pale * (.55f + .8f * H(6)));
        }
        m.Add(Finish.Fur, Solid.Tube(Curve.Through(rim), .013f, sides: 10), Matrix4x4.Identity, Pale * .7f);
        // One rope the long way and one across, with a knot on top.
        Vector3 Long(float t) { var (s, c) = SinCos(t * Tau); return new(Sign(c) * Pow(Abs(c), .35f) * .278f, .095f + Sign(s) * Pow(Abs(s), .5f) * (s > 0 ? .112f : .13f), .004f * Sin(t * 20)); }
        Vector3 Across(float t) { var (s, c) = SinCos(t * Tau); return new(.004f * Sin(t * 17), .095f + Sign(s) * Pow(Abs(s), .5f) * (s > 0 ? .114f : .13f), Sign(c) * Pow(Abs(c), .35f) * .208f); }
        foreach (var way in (Func<float, Vector3>[])[Long, Across]) m.Add(Finish.Rope, Solid.Tube(Curve.Through([.. Enumerable.Range(0, 41).Select(i => way(i / 40f))]), .0055f, sides: 8), Matrix4x4.Identity, Hemp);
        m.Add(Finish.Rope, Solid.Sphere(.014f, 14, 10), Matrix4x4.CreateScale(1.3f, .8f, 1) * Matrix4x4.CreateTranslation(0, .212f, 0), Hemp).Add(Finish.Rope, Solid.Tube(Curve.Through([new(0, .212f, 0), new(-.04f, .222f, .03f), new(-.075f, .212f, .07f), new(-.10f, .208f, .10f)]), .005f, sides: 8), Matrix4x4.Identity, Hemp).Add(Finish.Rope, Solid.Tube(Curve.Through([new(0, .212f, 0), new(-.035f, .224f, -.03f), new(-.085f, .212f, -.045f), new(-.12f, .206f, -.03f)]), .005f, sides: 8), Matrix4x4.Identity, Hemp);
        return (m, Matrix4x4.CreateFromYawPitchRoll(.35f, .07f, -.09f) * Matrix4x4.CreateTranslation(0, -.045f, 0));
    }

    // Whoever begins with chapter 14 has taken the first three. The rifle that he left is the one that he takes up in the fight beside the plane.
    private bool Here(World world, string id) => !world.Facts.Contains("city.took." + id) && !(evening && (id == "rifle" && _up || !Things.Any(t => world.Facts.Contains("city.took." + t.Id)) && id is not ("dynamite" or "furs")));
    public override void Tick(World world) => _up |= evening && world.Arms.Count(Weapon.Rifle) > 0;
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Vector2.Distance(new(sight.Eye.X, sight.Eye.Z), laid) > 70) return; float frost = evening ? .85f : .4f;
        foreach (var (id, lies) in _lies)
        {
            // The boxes stay where they are, and only what was in them is gone.
            bool here = Here(world, id); if (here || id is "rifle" or "dynamite") lies.AppendTo(scene); if (!here || !_bits.TryGetValue(id, out var bits)) continue;
            foreach (var bit in bits) if (id == "rifle") Armory.Add(scene, "rifle", bit, new(0, 0, 0, 0, 0, -1), 5, 0, new(frost, 0)); else if (id == "dynamite") Charge.Draw(scene, bit, 1, false, frost); else Armory.Round(scene, id == "rounds" ? "revolver" : "flare", bit, false);
        }
    }
}
