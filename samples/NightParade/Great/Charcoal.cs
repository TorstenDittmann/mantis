using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Great;

/// <summary>
/// The charcoal burner's place, high in the wood: a hut of poles and bark that is open to one side, a fire before it, a kiln of clay, and sacks. Nobody has been here since the first snow, and the fire burns.
/// X is east and Z is south, in metres from the fire. The hut opens to the south, and whoever sits down looks into it.
/// </summary>
internal static class Charcoal
{
    private static float Dice(int k) => Maker.Dice(k, 830);
    /// <summary>The fire. As far from the road as the place goes.</summary>
    public static Vector3 Fire => field == default ? field = Ground.On(Enumerable.Range(0, 16).Select(i => { var (s, c) = Exact.SinCos(i * Math.Tau / 16); return Isle.Of("charcoal").At + new Vector3((float)s * 9, 0, (float)c * 9); }).MaxBy(p => Min(16, Isle.RoadOff(p.X, p.Z)) - 6 * Steep(p))) : field;
    private static float Steep(Vector3 p) => new[] { new Vector3(2, 0, 0), new(-2, 0, 0), new(0, 0, 2), new(0, 0, -2) }.Max(d => Abs(Ground.Height(p.X + d.X, p.Z + d.Z) - Ground.Height(p.X, p.Z)));
    public static Vector3 On(float x, float z, float up = 0) => Ground.On(Fire + new Vector3(x, 0, z), up);
    private static Vector3 P(float x, float z, float up = 0) => On(x, z, up) - Fire;
    /// <summary>Where one sits down, where the other one sits, and the two bowls.</summary>
    public static Vector3 Seat => On(0, .86f);
    public static Vector3 Other => On(.05f, -.66f);
    public static Vector3 Yours => On(.40f, .50f, .02f);
    public static Vector3 Its => On(-.40f, -.40f, .02f);

    private static readonly Look Bark = new("cedar", new Wear(.5f, .1f, .25f) { Uneven = 1, Relief = 1.6f, Tint = new(.46f, .38f, .32f, 1) }), Pole = new("cedar", new Wear(.5f, .3f, .15f) { Uneven = .9f, Tint = new(.55f, .47f, .40f, 1) }), Black = new("ash", new Wear(0, 0) { Uneven = 1, Tint = new(.05f, .048f, .046f, 1) }), Mud = new("loam", new Wear(.2f, .1f) { Uneven = 1, Relief = 1.3f, Tint = new(.34f, .27f, .22f, 1) }), Kilned = new("clay", new Wear(.6f, .2f) { Uneven = 1, Relief = 1.5f, Tint = new(.52f, .42f, .35f, 1) });

    private static readonly House Built = new("charcoal", (m, fine, _) => { Hut(m, fine); Kiln(m); Things_(m, fine); }, 8) { Plain = 26 };

    private const float Half = 1.75f, Mouth = -.42f, Back = -2.75f, Top = 2.02f, Low = .52f;
    /// <summary>The underside of the roof.</summary>
    private static float Roof(float z) => Low + (Top - Low) * (z - Back) / (Mouth - Back);

    private static void Hut(Maker m, Maker fine)
    {
        // Two forked posts carry the beam in front, two short ones the beam at the back.
        foreach (int s in (int[])[-1, 1])
        {
            var foot = P(s * Half, Mouth, -.2f); var head = new Vector3(s * (Half - .04f), Top, Mouth); m.Log(Pole, foot, head, .062f, .050f, new(.02f * s, 0, .02f), null, .10f, 8); foreach (int k in (int[])[-1, 1]) m.Log(Pole, head - new Vector3(0, .05f, 0), head + new Vector3(0, .20f, k * .12f), .038f, .026f, default, null, .08f, 7);
            m.Log(Pole, P(s * Half, Back, -.2f), new(s * Half, Low + .04f, Back), .055f, .048f, default, null, .1f, 7); fine.Lash(Looks.Rope, head + new Vector3(0, .05f, 0), new(1, .2f, .3f), .075f, .008f, 5);
        }
        m.Log(Pole, new(-Half - .45f, Top + .07f, Mouth), new(Half + .38f, Top + .11f, Mouth), .060f, .046f, new(0, -.04f, .02f), null, .10f, 8); m.Log(Pole, new(-Half - .3f, Low + .05f, Back), new(Half + .3f, Low + .03f, Back), .055f, .045f, default, null, .1f, 7);
        for (int i = 0; i < 8; i++) { float x = -Half - .15f + i * (2 * Half + .3f) / 7 + .05f * (Dice(i) - .5f); m.Log(Pole, new(x, Roof(Back - .35f) + .10f, Back - .35f), new(x + .06f * (Dice(i + 20) - .5f), Roof(Mouth + .40f + .2f * Dice(i + 40)) + .12f, Mouth + .40f + .2f * Dice(i + 40)), .044f, .032f, new(0, -.02f, 0), null, .1f, 6); }
        // Slabs of bark in four rows, each over the one below, curled and held down by poles and stones.
        for (int row = 0; row < 4; row++) for (int i = 0; i < 9; i++)
        {
            int k = row * 20 + i; float wide = .50f + .10f * Dice(k + 60), x0 = -Half - .30f + i * .46f + .12f * (Dice(k + 160) - .5f), z0 = Back - .48f + row * .72f + .10f * Dice(k + 260), deep = .98f, lift = .150f + .020f * row + .018f * (i % 2), curl = .03f + .05f * Dice(k + 360);
            m.Sheet(Bark, (u, v) => { float x = x0 + u * wide, z = z0 + v * deep, edge = Pow(Abs(u * 2 - 1), 3) * curl + .012f * Maker.Wave(x * 7, z * 4 + k, 831); return new(x + .02f * Maker.Wave(z * 5, k, 832), Roof(z) + lift + edge + .03f * (1 - v) * (row > 0 ? 1 : 0), z); }, 4, 3, new(0, 1, .3f), (u, v) => new(v * deep, u * wide), (_, _) => new(new Vector3(.75f + .5f * Dice(k + 460)), 1));
            m.Sheet(Bark, (u, v) => { float x = x0 + u * wide, z = z0 + v * deep, edge = Pow(Abs(u * 2 - 1), 3) * curl + .012f * Maker.Wave(x * 7, z * 4 + k, 831); return new(x + .02f * Maker.Wave(z * 5, k, 832), Roof(z) + lift - .014f + edge + .03f * (1 - v) * (row > 0 ? 1 : 0), z); }, 4, 3, new(0, -1, -.3f), (u, v) => new(v * deep, u * wide), (_, _) => new(new Vector3(.40f + .3f * Dice(k + 460)), 1), (_, _, n) => n.Y > 0 ? -n : n);
        }
        foreach (float z in (float[])[-2.6f, -1.75f, -.95f]) m.Log(Pole, new(-Half - .35f, Roof(z) + .26f, z), new(Half + .35f, Roof(z) + .25f, z + .06f), .024f, .018f, new(0, .02f, 0), null, .1f, 8);
        for (int i = 0; i < 6; i++) { float x = -1.6f + i * .64f + .2f * Dice(i + 500), z = -2.2f + 1.3f * Dice(i + 510); m.Stone(Looks.Field, new(x, Roof(z) + .36f, z), new Vector3(.24f, .13f, .19f) * (.8f + .5f * Dice(i + 520)), Dice(i + 530) * 6, .6f); }
        // Back and sides are brushwood, with the ends of the twigs standing out, and light comes through.
        void Wall(Vector2 a, Vector2 b, int seed)
        {
            int n = (int)(Vector2.Distance(a, b) / .062f); for (int i = 0; i < n; i++) { var p = Vector2.Lerp(a, b, (i + Dice(seed + i)) / n); float high = Roof(p.Y) + .10f - .10f * Dice(seed + i + 100); var foot = P(p.X, p.Y, -.04f); m.Log(Pole, foot, new(p.X + .10f * (Dice(seed + i + 200) - .5f), high, p.Y + .05f * (Dice(seed + i + 300) - .5f)), .021f + .017f * Dice(seed + i + 400), .012f, new(.03f * (Dice(seed + i + 500) - .5f), 0, .03f * (Dice(seed + i + 600) - .5f)), new(.6f + .5f * Dice(seed + i + 700)), .1f, 5); }
            for (int k = 0; k < 2; k++) { float t = .32f + .36f * k; m.Log(Pole, new(a.X, Roof(a.Y) * t, a.Y), new(b.X, Roof(b.Y) * t, b.Y), .032f, .027f, default, null, .1f, 6); }
        }
        Wall(new(-Half, Mouth), new(-Half, Back), 1000); Wall(new(-Half, Back), new(Half, Back), 2000); Wall(new(Half, Back), new(Half, Mouth - .6f), 3000);
        // Inside straw, a mat, and what somebody has who lives alone.
        m.Sheet(Looks.Straw, (u, v) => { float x = (Half - .04f) * (2 * u - 1), z = Back + .06f + 2.75f * v, edge = Min(1, Min(1 - v, 1) * 5) * Min(1, 9 * Min(u, 1 - u)); if (z > Mouth) x *= 1 - .30f * Pow((z - Mouth) / .5f, 2); return P(x, z, -.03f + .055f * edge + .012f * Maker.Wave(x * 5, z * 5, 836)); }, 18, 14, Vector3.UnitY, (u, v) => new(u * 3.4f, v * 2.6f), (u, v) => new(new Vector3(.62f, .54f, .42f) * (.75f + .5f * Maker.Wave(u * 9, v * 7, 837)), 1));
        for (int i = 0; i < 230; i++) { float x = (Half - .15f) * (2 * Dice(i + 4000) - 1), z = Back + .2f + 2.45f * Dice(i + 4600), a = Dice(i + 5200) * Tau, l = .18f + .30f * Dice(i + 5800); var p = P(x, z, .015f + .05f * Dice(i + 6400)); fine.Stalk(Looks.Straw, p, p + new Vector3(Cos(a) * l, .03f * Dice(i), Sin(a) * l), .0065f, new(.85f, .78f, .62f)); }
        Put(m, P(1.18f, -2.1f, .02f), .2f, q => Bale(q)); Put(fine, new(-Half + .10f, 1.28f, -1.0f), PI / 2, q => Hat(q), 1.4f); Put(fine, new(Half - .02f, 1.12f, -1.55f), -PI / 2, q => Cape(q));
        // Around the fire many feet have trodden the grass into the mud, and it never dries.
        m.Sheet(Mud, (u, v) => { float a = u * Tau, r = v * (1.50f + .22f * Maker.Wave(Cos(a) * 2, Sin(a) * 2, 851) + .10f * Maker.Wave(Cos(a) * 6, Sin(a) * 6, 852)), x = .08f + Cos(a) * r, z = .28f + Sin(a) * r; return P(x, z, .016f * (1 - v * v * v * v * 3) + .008f * Maker.Wave(x * 5, z * 5, 853)); }, 32, 7, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * 1.5f, (u, v) => new(new Vector3(.8f + .3f * Maker.Wave(u * 11, v * 5, 854)), 1));
        // Two seats of straw at the fire, and one of them is worn.
        Put(fine, Seat - Fire + new Vector3(0, .01f, 0), .3f, q => Seat_(q)); Put(fine, Other - Fire + new Vector3(0, .01f, 0), 1.1f, q => Seat_(q));
    }
    private static void Seat_(Maker q) => Things.Seat(q);

    private static void Kiln(Maker m)
    {
        // A dome of clay over a pit, cracked by its own heat, with a mouth of stones that has been walled up.
        const float cx = 4.1f, cz = -.9f, r = 1.45f;
        m.Sheet(Kilned, (u, v) => { float a = u * Tau, q = Cos(v * PI / 2), up = Sin(v * PI / 2), w = 1 + .06f * Maker.Wave(Cos(a) * 2, Sin(a) * 2 + v * 2, 833) + .02f * Maker.Wave(Cos(a) * 8, Sin(a) * 8 + v * 6, 834); var foot = P(cx + Cos(a) * r * q * w, cz + Sin(a) * r * .9f * q * w); return new(foot.X, foot.Y - .1f + 1.12f * up * w, foot.Z); }, 26, 9, Vector3.UnitY, (u, v) => new(u * 9, v * 2), (u, v) => { float a = u * Tau, soot = Exp(-Pow((a - PI * .85f) / .5f, 2)) * (1 - v) + Exp(-Pow((1 - v) / .16f, 2)); return new(new Vector3(1 - .8f * Min(1, soot)), 1); }, (u, v, n) => { float a = u * Tau; return Vector3.Dot(n, new Vector3(Cos(a), .8f, Sin(a))) < 0 ? -n : n; });
        for (int i = 0; i < 11; i++) { float t = i / 10f * PI; var p = P(cx - r * .97f, cz + .4f - .42f * Cos(t)); m.Stone(Looks.Field, p + new Vector3(0, .08f + .62f * Sin(t), 0), new Vector3(.26f, .22f, .22f) * (.8f + .4f * Dice(i + 700)), i, .7f, new(.42f, .38f, .36f)); }
        for (int i = 0; i < 14; i++) m.Stone(Looks.Field, P(cx - r * .92f, cz + .1f + .6f * Dice(i + 720)) + new Vector3(0, .08f + .42f * Dice(i + 740), 0), new Vector3(.20f, .15f, .18f) * (.7f + .5f * Dice(i + 760)), i * 2, .8f, new(.24f, .22f, .21f));
        for (int i = 0; i < 70; i++) { float a = Dice(i + 7000) * Tau, d = 1.1f * Sqrt(Dice(i + 7300)); m.Stone(Black, P(cx - 2.3f + Cos(a) * d, cz + .7f + Sin(a) * d * .8f, .01f), new Vector3(.13f, .065f, .065f) * (.4f + 1.4f * Dice(i + 7600)), a * 3, .9f, null, 6); }
    }

    private static void Things_(Maker m, Maker fine)
    {
        for (int i = 0; i < 10; i++) { float a = i * Tau / 10 + .2f * Dice(i); m.Stone(Looks.Field, P(Cos(a) * .29f, Sin(a) * .26f, .02f), new Vector3(.13f, .10f, .11f) * (.8f + .4f * Dice(i + 800)), -a, .7f, new(.40f, .37f, .35f), 9); }
        m.Sheet(new Look("ash", new Wear(.3f, 0)), (u, v) => { float a = u * Tau; return P(Cos(a) * v * .28f, Sin(a) * v * .25f, .035f * (1 - v * v) + .01f * Maker.Wave(Cos(a) * v * 6, Sin(a) * v * 6, 835) + .012f); }, 14, 4, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * .4f, (_, v) => new(new Vector3(.75f - .4f * v), 1));
        for (int i = 0; i < 6; i++) { float a = i * Tau / 6 + .5f * Dice(i + 820); var o = new Vector3(Cos(a), 0, Sin(a)); m.Log(i % 2 == 0 ? Black : Pole, o * .25f + new Vector3(0, .05f, 0), o * .03f + new Vector3(0, .12f + .04f * Dice(i + 830), 0), .024f, .018f, default, new(.35f), .2f, 9); }
        // Sacks of straw with charcoal in them, one fallen over and open. Wood that waits for the kiln.
        for (int i = 0; i < 3; i++) Put(m, P(2.35f + .10f * i, -2.85f + .62f * i, .01f), .3f + .4f * i, q => Bale(q), 0, i == 1 ? .08f : 0);
        Put(m, P(-3.05f, -1.55f, 0), .22f, q => Firewood(q, 1.5f, .85f, .8f)); Put(m, P(-2.5f, .55f, 0), 1.2f, q => Tub(q, .20f, .26f, true)); Put(m, P(-3.4f, .8f), 0, q => { q.Log(Pole, new(0, -.15f, 0), new(0, .48f, 0), .21f, .19f, default, new(.8f), .06f, 10); q.Log(Pole, new(.05f, .50f, .02f), new(.34f, .98f, .10f), .017f, .015f, default, new(1.4f, 1.2f, 1), .03f, 8); q.Box(Looks.Iron, new(.045f, .16f, .11f), new Vector3(.02f, .50f, 0), null, .008f, .3f); });
    }

    /// <summary>One bowl each. Yours is full.</summary>
    private static readonly House Cup = new("charcoal-bowl", (m, _, _) => { Bowl(m, Looks.Bowl, .066f, .062f, new(.30f, .25f, .20f)); m.Sheet(Looks.Water, (u, v) => new(Cos(u * Tau) * v * .054f, .046f, Sin(u * Tau) * v * .054f), 20, 1, Vector3.UnitY, (u, v) => new(u, v)); }, .3f);

    /// <summary>Trodden ground: nothing tall grows here.</summary>
    public static bool Tended(Vector3 p) => Exact.Far(p, Isle.Of("charcoal").At) < 24 && Exact.Far(p, Fire + new Vector3(.6f, 0, .2f)) < 5.6f || Shrine.Tended(p);

    public static void Solids(Plan plan)
    {
        plan.Box(On(0, Back), new(2 * Half + .2f, 1.0f, .2f), 0, new(1, 1, 1, 0)); foreach (int s in (int[])[-1, 1]) plan.Box(On(s * Half, (Mouth + Back) / 2), new(.2f, 1.8f, Mouth - Back), 0, new(1, 1, 1, 0));
        plan.Post(On(4.1f, -.9f), 1.35f, 1.1f); plan.Post(On(0, 0), .30f, .25f); plan.Box(On(-3.05f + .7f, -1.55f), new(1.5f, .85f, .8f), .22f, new(1, 1, 1, 0));
    }

    private static readonly Mesh Warm = Melted();
    private static Mesh Melted()
    {
        var v = new List<Vertex> { new(default, Vector3.UnitY, Vector4.One, default) }; var ix = new List<uint>(); const uint n = 40;
        for (uint i = 0; i < n; i++) { float a = i * Tau / n, r = .88f + .13f * Maker.Wave(Cos(a) * 2, Sin(a) * 2, 838) + .06f * Maker.Wave(Cos(a) * 7, Sin(a) * 7, 839); v.Add(new(new(Cos(a) * r, 0, Sin(a) * r), Vector3.UnitY, Vector4.One, default)); ix.AddRange([0, 1 + (i + 1) % n, 1 + i]); }
        return new([.. v], [.. ix]);
    }
    /// <summary>What lies between the snow and the bare ground: a wet, grey rim that crumbles, and a row of small holes where the roof drips.</summary>
    public static void Melt(SnowTracks snow)
    {
        var middle = Fire + new Vector3(.08f, 0, .28f);
        for (int i = 0; i < 420; i++)
        {
            float a = Dice(i + 8000) * Tau, t = Dice(i + 8500), r = .84f + .13f * Maker.Wave(Cos(a) * 2, Sin(a) * 2, 838) + .62f * t; var at = Ground.On(middle + new Vector3(Cos(a) * r, 0, Sin(a) * r)); snow.Press(new(0, at, at, (.05f + .15f * Dice(i + 9000)) * (1.15f - .5f * t), Math.Clamp(1.05f - .85f * t + .3f * (Dice(i + 9500) - .5f), .12f, 1)));
        }
        for (int i = 0; i < 46; i++) { var at = Ground.On(Fire + new Vector3(Drip(i % 23).X, 0, Drip(i % 23).Z) + new Vector3(.05f * (Dice(i + 600) - .5f), 0, .09f * (Dice(i + 640) - .5f))); snow.Press(new(0, at, at, .035f + .05f * Dice(i + 660), .5f + .5f * Dice(i + 680))); }
    }
    /// <summary>Where the edge of the roof lets go of its drops.</summary>
    private static Vector3 Drip(int i) => new(-Half - .28f + i * (2 * Half + .56f) / 22 + .10f * (Dice(i + 560) - .5f), Top + .16f, Mouth + .62f);
    private static readonly Mesh Drop = Solid.Sphere(1, 8, 6).With(new PbrMaterial(new(.55f, .60f, .66f, 1), 0, .06f));
    private static void Drips(Canvas canvas)
    {
        var all = new Instance[23]; for (int i = 0; i < all.Length; i++)
        {
            // It hangs, grows heavy, and falls.
            var edge = Drip(i); float every = 1.3f + 3.4f * Dice(i + 580), t = (canvas.Time + every * Dice(i + 590)) % every, falls = MathF.Max(0, t - (every - .66f)), size = .0055f * Min(1, t / (every - .66f)) + .0005f, y = edge.Y - 4.9f * falls * falls;
            all[i] = new(Matrix4x4.CreateScale(size, size * (1.3f + 5 * falls), size) * Matrix4x4.CreateTranslation(Fire + (edge with { Y = y })), Vector4.One);
        }
        canvas.Scene.Batches.Add(new(Drop, all) { Passes = RenderPass.Color });
    }
    private static ParticleEmitter[]? _fire;
    /// <param name="lies">How flat the flame lies, from 0 to 1.</param>
    public static void DrawBowl(Canvas canvas, Matrix4x4 at) => Cup.Draw(canvas, at);
    public static void Draw(Canvas canvas, float lies, bool burns, bool bowl)
    {
        if (!canvas.Sees(Fire, 9, 260)) return; float far = Vector3.Distance(canvas.Eye, Fire); Built.Draw(canvas, Matrix4x4.CreateTranslation(Fire));
        if (far < 45) Cup.Draw(canvas, Matrix4x4.CreateTranslation(Yours)); if (far < 45 && bowl) Cup.Draw(canvas, Matrix4x4.CreateRotationY(1) * Matrix4x4.CreateTranslation(Its)); if (!burns) return;
        _fire ??= [new(EffectLibrary.Flames(.20f), 3, Fire + new Vector3(0, .07f, 0), 0), new(EffectLibrary.Embers(.18f), 5, Fire + new Vector3(0, .10f, 0), 0), new(EffectLibrary.Flames(.055f), 9, Fire + new Vector3(.03f, .07f, .02f), 0)];
        for (int i = 0; i < 3; i++) { _fire[i].Advance(canvas.Time); if (i == 1 || i == 0 == lies < .5f) _fire[i].Draw(canvas.Scene); }
        if (far < 45) Drips(canvas);
        // The fire has melted the snow around it, and no flake reaches it. What keeps them off hangs so high that nobody sees its shadow.
        canvas.Scene.Batches.Add(new(Warm, [new(Matrix4x4.CreateTranslation(Fire + new Vector3(.08f, 9, .28f)), Vector4.One)]) { Passes = RenderPass.Shadow, Layers = 4 });
        float glow = (1 - .86f * lies) * (1 + .06f * Sin(canvas.Time * 9) + .04f * Sin(canvas.Time * 23)); canvas.Lights.Add(LocalLight.Point(Fire + new Vector3(.03f * Sin(canvas.Time * 7), .36f, .02f), new Vector3(1, .44f, .13f) * (1.5f * glow * (1 + 3 * Math.Clamp((far - 40) / 50, 0, 1))), 14) with { Scatter = .4f, Falloff = 1.5f, Shadows = far < 45 });
    }
}
