using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Hounds;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>Where Isaku fishes in the morning: a hole that he keeps open, a board with a mat, a screen of straw against the wind, a pot of embers, and what he has caught. It says without a word that the ice holds here, and no further.</summary>
internal static class Fishing
{
    private static Look Bare(PbrMaterial of) => new("ash", default) { Own = () => Assets.Load(typeof(ProjectGame).Assembly).Surface("pass_bare").CreateMaterial(of) };
    private static readonly Look Black = Bare(new(new(.004f, .009f, .012f, 1), 0, .04f)), Silver = Bare(new(new(.50f, .54f, .55f, 1), .12f, .24f)), Back = Bare(new(new(.09f, .12f, .11f, 1), .3f, .3f)), Ember = Bare(new(new(.08f, .02f, .01f, 1), 0, 1, new(1.5f, .17f, .018f)));
    private static readonly float Turn = Atan2(Tarn.Middle.X - Tarn.Hole.X, Tarn.Middle.Z - Tarn.Hole.Z);
    /// <summary>The top of the ice. Z looks out over the lake, away from the shore.</summary>
    private static readonly Matrix4x4 Place = Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(Tarn.Hole with { Y = Tarn.Level + .035f });
    private static Vector3 On(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), Place);
    private static readonly Vector3 Seat = new(.05f, .115f, -.86f), Pot = new(.62f, 0, -.42f);
    private const float Round = .165f;
    private static float Dice(int i) => Maker.Dice(i, 91);

    public static Vector3 Mouth => On(Seat.X, .74f, Seat.Z + .16f); public static Vector3 Out => Vector3.TransformNormal(Vector3.Normalize(new Vector3(0, -.2f, 1)), Place);
    /// <summary>He is here from the morning until noon. Before that he sits at his fire, see Rooms.Sits.</summary>
    public static bool Here(ProjectGame w) => w.Hour is > 7.4f and < 12.5f;

    private static readonly Lazy<(House House, Mesh Snow)> Made = new(() =>
    {
        var snow = new Snow(); Pile(snow, default, Round, 1); Pile(snow, new(-1.75f, 0, .55f), Round * .92f, 2);
        // The wind has laid a drift against the screen, and a little stays on its edge.
        snow.Load(-1.45f, 1.45f, -2.25f, -1.40f, (_, _) => -.03f, .24f, 1401, (x, z) => .45f + .55f * Maker.Wave(x * .9f, z, 1402) * .5f + .25f, .42f);
        snow.Sheet(40, 12, (u, v) => { float a = u * Tau, rough = Maker.Wave(Cos(a) * 1.6f, Sin(a) * 1.6f, 1403), d = v * (.27f + .07f * rough); return new(.03f + Cos(a) * d, .20f * Pow(Cos(v * PI / 2), 1.5f) * (1 + .3f * Maker.Wave(Cos(a) * v * 3, Sin(a) * v * 3, 1404)) - .006f, 1.12f + Sin(a) * d); }, (_, v) => new(.05f, .25f, 0, .9f));
        return (new House("yunomori-ice", (m, fine, _) => Build(m, fine), 2.4f), snow.Done());
    });

    public static void Ahead() { while (Made.Value.House.Ahead()) { } }

    /// <summary>What he has cut out and scooped away lies round the hole as a wall of wet snow, which has frozen again and again.</summary>
    private static void Pile(Snow snow, Vector3 at, float r, int seed)
    {
        const float wide = .34f; snow.Sheet(110, 18, (u, v) =>
        {
            float a = u * Tau, c = Cos(a), s = Sin(a), rough = Maker.Wave(c * 2.1f, s * 2.1f, 1410u + (uint)seed), fine = Maker.Wave(c * 6 + v * 5, s * 6, 1420u + (uint)seed), w = wide * (1 + .35f * rough);
            // It is steep inside, where the water licks at it, and runs out flat.
            float d = v * v * w, high = (.075f + .028f * rough) * (v < .22f ? Sin(v / .22f * PI / 2) : Pow(1 - (v - .22f) / .78f, 1.6f)) + .012f * fine * (1 - v); return at + new Vector3(c * (r * (1 + .04f * rough) + d), v < .02f ? -.004f : high - .004f, s * (r * (1 + .04f * rough) + d));
        }, (_, v) => new(v < .25f ? .34f - v : .05f, .75f - .4f * v, 0, .8f));
    }

    private static void Build(Maker m, Maker fine)
    {
        // Open water, and the hole of yesterday with new ice in it.
        void Disc(Look look, Vector3 at, float r, Vector4 color) => m.Sheet(look, (u, v) => at + new Vector3(Cos(u * Tau) * r * v, 0, Sin(u * Tau) * r * v), 36, 3, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * r * v, Sin(u * Tau) * r * v), (_, _) => color);
        Disc(Black, new(0, .010f, 0), Round * 1.08f, Vector4.One); Disc(Snow.Ice, new(-1.75f, .014f, .55f), Round, new(.30f, .30f, .30f, 1));
        for (int i = 0; i < 46; i++) { float a = 2.2f + 2.6f * Dice(i), d = .27f + .42f * Dice(i + 50), size = .018f + .045f * Dice(i + 100) * Dice(i + 150); m.Stone(Snow.Ice, new(Cos(a) * d, size * .3f + .03f * Max(0, 1 - (d - .27f) / .2f), Sin(a) * d), new(size * 1.6f, size, size * 1.2f), Dice(i + 200) * Tau, .95f, new(.35f + .5f * Dice(i + 250)), 8); }
        // The board he sits on has runners, so that he can pull everything home on it.
        foreach (int s in (int[])[-1, 1]) m.Timber(BathYard.Old, new(Seat.X + s * .30f, .025f, Seat.Z - .42f), new(Seat.X + s * .30f, .025f, Seat.Z + .40f), .05f, .05f, Vector3.UnitX, null, .004f, default, .008f);
        for (int i = 0; i < 5; i++) m.Timber(BathYard.Old, new(Seat.X - .40f, .062f, Seat.Z - .32f + i * .155f), new(Seat.X + .40f + .03f * Dice(i), .062f, Seat.Z - .32f + i * .155f), .148f, .024f, Vector3.UnitZ, new Vector3(.8f + .4f * Dice(i + 5)), .003f, default, .006f);
        m.Sheet(Looks.Straw, (u, v) => new(Seat.X + (u - .5f) * .74f, .080f + .022f * Pow(1 - Pow(Abs(u * 2 - 1), 6), .5f) + .004f * Sin(v * 60) + .006f * Maker.Wave(u * 4, v * 4, 1430), Seat.Z + (v - .5f) * .66f), 26, 44, Vector3.UnitY, (u, v) => new(u * 1.2f, v * 1.1f), (_, v) => new(new Vector3(.80f, .70f, .50f) * (.8f + .25f * Sin(v * 60)), 1));
        // Three poles in the ice and a mat that is tied to them: it keeps the wind from his back.
        static float Bow(float x) => -1.40f + .20f * x * x; Vector3 Mat(float u, float v) { float x = (u - .5f) * 2.3f; return new(x, .04f + v * (1.16f + .05f * Sin(x * 3)), Bow(x) - .03f + .05f * v + .018f * Sin(v * 9 + x * 2) * (1 - v)); }
        foreach (float x in (float[])[-1.02f, 0, 1.02f]) { m.Log(Looks.Bamboo, new(x, -.05f, Bow(x)), new(x + .03f, 1.40f, Bow(x) + .06f), .021f, .017f, new(0, .0f, .02f), null, .02f, 8); foreach (float y in (float[])[.34f, 1.08f]) m.Lash(Looks.Rope, new(x, y, Bow(x) - .005f), Vector3.UnitY, .026f, .006f, 3); }
        // Every reed has its own length and colour, and five cords hold them.
        const int reeds = 150; for (int i = 0; i < reeds; i++)
        {
            float u = (i + .5f) / reeds, long_ = 1 + .09f * (Dice(i + 700) - .6f) - (Dice(i + 900) < .05f ? .16f * Dice(i + 930) : 0); if (Dice(i + 960) < .02f) continue; var p = new Vector3[5]; for (int k = 0; k < 5; k++) p[k] = Mat(u, k / 4f * long_) + new Vector3(.006f * (Dice(i * 5 + k + 1000) - .5f), 0, .008f * (Dice(i * 5 + k + 1800) - .5f));
            float r = .0072f + .0026f * Dice(i + 1200); m.Tube(Looks.Straw, p, _ => r, Vector3.Lerp(new(1.25f, 1.05f, .70f), new(.62f, .50f, .34f), Dice(i + 1400)) * (.8f + .4f * Dice(i + 1500)), 5);
        }
        foreach (float v in (float[])[.08f, .28f, .50f, .72f, .91f]) foreach (int side in (int[])[-1, 1]) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 61).Select(k => Mat(k / 60f, v) + new Vector3(0, .003f * Sin(k * 1.9f), side * .0105f))], _ => .0032f, new Vector3(.8f), 5);
        // The rod is as long as an arm. It lies in a fork, with its line in the middle of the hole.
        Vector3 fork = new(.10f, .27f, -.36f), tip = new(.012f, .37f, .01f), grip = fork + (fork - tip) * .72f; m.Log(Looks.Cedar, new(.10f, 0, -.36f), new(.10f, .23f, -.36f), .010f, .008f, default, null, .1f, 6); foreach (int s in (int[])[-1, 1]) m.Log(Looks.Cedar, new(.10f, .225f, -.36f), new(.10f + s * .028f, .285f, -.36f), .007f, .005f, new(s * .006f, 0, 0), null, .1f, 6);
        m.Tube(Looks.Bamboo, [grip, fork, Vector3.Lerp(fork, tip, .6f) + new Vector3(0, .012f, 0), tip], t => .0085f - .0062f * t, null, 8); m.Lash(Looks.Rope, Vector3.Lerp(grip, fork, .25f), Vector3.Normalize(tip - grip), .010f, .0035f, 9); fine.Cord(Looks.Rope, .0011f, tip, new Vector3(.004f, .18f, .004f), new Vector3(0, .008f, 0)); fine.Stone(Looks.Red, new(.001f, .034f, .001f), new(.016f, .026f, .016f), 0, .1f, null, 10);
        // An iron on a long pole, with which he opens the hole every morning, stands in a heap of snow. A basket on a stick takes the splinters out.
        m.Log(BathYard.Old, new(.03f, .34f, 1.12f), new(.20f, 1.62f, 1.18f), .019f, .017f, new(.01f, 0, 0), new(1.2f, 1.05f, .9f), .03f, 8); m.Log(Looks.Iron, new(-.02f, -.04f, 1.10f), new(.036f, .38f, 1.121f), .011f, .023f, default, null, .02f, 8);
        Vector3 ring = new(-.60f, .035f, .05f); m.Tube(Looks.Bamboo, [.. Enumerable.Range(0, 25).Select(i => ring + new Vector3(Cos(i * Tau / 24) * .085f, .006f * Sin(i * .8f), Sin(i * Tau / 24) * .085f))], _ => .0055f, null, 6); m.Log(Looks.Bamboo, ring + new Vector3(-.03f, .004f, -.08f), ring + new Vector3(-.20f, .012f, -.62f), .009f, .008f, default, null, .02f, 7);
        for (int i = -3; i <= 3; i++) { float o = i * .023f, l = Sqrt(.085f * .085f - o * o); fine.Cord(Looks.Rope, .0022f, ring + new Vector3(o, 0, -l), ring + new Vector3(o, -.024f, 0), ring + new Vector3(o, 0, l)); fine.Cord(Looks.Rope, .0022f, ring + new Vector3(-l, 0, o), ring + new Vector3(0, -.021f, o), ring + new Vector3(l, 0, o)); }
        // The bucket, and small fish. They froze where they fell, some still bent.
        Put(m, new(-.62f, 0, -.72f), .5f, q => Tub(q, .15f, .24f, true, .19f)); for (int i = 0; i < 9; i++) { float a = 2.5f + .9f * Dice(i + 400), d = .50f + .24f * Dice(i + 420); Fish(fine, new(-Abs(Cos(a)) * d - .02f, .012f, -.16f - .30f * Dice(i + 440)), Dice(i + 460) * Tau, .105f + .035f * Dice(i + 480), i); }
        // Embers in a pot of clay, for the fingers.
        m.Turned(Looks.Clay, Pot, [new(0, .012f), new(.085f, .012f), new(.092f, 0), new(.105f, .02f), new(.128f, .15f), new(.140f, .20f), new(.128f, .208f), new(.112f, .17f), new(.10f, .135f), new(0, .135f)], new(.75f, .66f, .60f), 28, null, .006f);
        for (int i = 0; i < 9; i++) { float a = i * 2.4f, d = .075f * Sqrt(i / 9f); fine.Stone(i % 3 == 1 ? Back : Ember, Pot + new Vector3(Cos(a) * d, .150f + .008f * Dice(i + 500), Sin(a) * d), new(.045f, .032f, .036f), a, .8f, null, 9); }
    }

    private static void Fish(Maker m, Vector3 at, float turn, float l, int seed) => Put(m, at, turn, q =>
    {
        float bend = (Dice(seed + 520) - .5f) * .9f; Vector3 P(float t) => new(l * (t - .5f), 0, bend * l * (t - .5f) * (t - .5f)); Vector3[] line = [.. Enumerable.Range(0, 9).Select(i => P(i / 8f))];
        float Body(float t) => l * .085f * Pow(Sin(PI * Min(1, .08f + t * .92f)), .7f) * (t > .8f ? .75f : 1) + .0012f; q.Tube(Silver, line, Body, new Vector3(.9f + .2f * Dice(seed + 540)), 10); q.Tube(Back, [.. line.Select(p => p + new Vector3(0, .0030f, -.0040f))], t => Body(t) * .70f, null, 8);
        var tail = P(.93f); foreach (int s in (int[])[-1, 1]) q.Quad(Silver, tail - new Vector3(.004f, 0, 0), tail + new Vector3(l * .15f, .002f, s * l * .10f), tail + new Vector3(l * .12f, .002f, s * l * .01f), tail + new Vector3(-.004f, 0, s * .002f), Vector3.UnitY, new(.7f, .72f, .7f, 1), default, new(.1f, 0), new(.1f, .1f), new(0, .1f)); q.Stone(Looks.Dark, P(.10f) + new Vector3(0, .0052f, .002f), new(.0045f), 0, .1f, null, 7);
    });

    public static void Solids(Plan plan) { Vector4 none = new(1, 1, 1, 0); plan.Box(On(0, 0, -1.36f), new(2.3f, 1.2f, .22f), Turn, none); plan.Box(On(Seat.X, 0, Seat.Z), new(.8f, .10f, .8f), Turn, none); plan.Post(On(Pot.X, 0, Pot.Z), .14f, .22f); plan.Post(On(-.62f, 0, -.72f), .15f, .3f); }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(On(0, .5f, -.4f), 2.6f, 120)) return; float far = Vector3.Distance(canvas.Eye, On(0, 0, 0)); var (house, snow) = Made.Value; house.Draw(canvas, Place);
        canvas.Scene.Batches.Add(new(snow, [new(Place, Vector4.One)]) { StaticTransforms = true, Id = "yunomori-ice-snow", Passes = RenderPass.Color, Layers = Shades.Fine }); if (far > 40) return;
        if (!Here(w)) return; float t = canvas.Time, flicker = 1 + .06f * Sin(t * 5.3f) + .04f * Sin(t * 13.1f); canvas.Lights.Add(LocalLight.Point(On(Pot.X, .30f, Pot.Z), new Vector3(1, .40f, .13f) * .065f * flicker, 2.6f));
        // He watches the line, until somebody comes closer than one comes by chance.
        var line = On(0, .05f, 0); var to = canvas.Eye; var head = On(Seat.X, .9f, Seat.Z); bool looks = far is > 1.2f and < 5 && Vector3.Dot(Vector3.Normalize(to - head), Vector3.TransformNormal(Vector3.UnitZ, Place)) > .1f;
        Folk.People.Draw(canvas, new("isaku", On(Seat.X, Seat.Y, Seat.Z), Vector3.TransformNormal(Vector3.UnitZ, Place), looks ? to : line, true));
    }

    /// <summary>Hands get warm over the pot of embers while he is here.</summary>
    public static bool Warm(ProjectGame w, Vector3 at) => Here(w) && Vector3.Distance(at, On(Pot.X, 0, Pot.Z)) < 1.5f;
}
