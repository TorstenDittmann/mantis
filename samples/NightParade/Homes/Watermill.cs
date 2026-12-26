using System.Numerics;
using Mantis.Rendering;
using MantisProject.Island;
using MantisProject.Yokai;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The mill on the dam of the pond: a hut of boards, a wheel as high as two men, a channel with a gate, and what the child has put on a stone. X runs along the dam,
/// Z away from the pond, and the axle of the wheel lies along X. The post with the tally carries its outer end.
/// </summary>
internal static class Watermill
{
    private static readonly Vector3 Away = Vector3.Normalize(new(14.2f, 0, 9.2f));
    private static readonly Vector3 Post = MillPond.Middle + new Vector3(14.2f, 0, 9.2f);
    /// <summary>The place of the tally post, turned with its front away from the pond.</summary>
    private static readonly Homestead Spot = new() { House = null!, At = Post, Turn = (float)Math.Atan2(Away.X, Away.Z) };
    private static readonly Townhouse Hut = new(43, [Opening.Bars, Opening.Door]) { Deep = 2, Boards = Looks.Damp, Wall = Looks.Clay };
    private const float Radius = 1.55f, Axle = 1.84f, Wheel = .88f, HutX = 3.55f, HutZ = .35f, HutY = .12f;
    private static float Dice(int k) => Maker.Dice(k, 480);

    private static readonly House Walls = new("watermill", (shell, fine, _) =>
    {
        Hut.Coarse = shell.Coarse; shell.At = Matrix4x4.CreateTranslation(HutX, HutY, HutZ); var night = new Maker(); Hut.Build(shell, fine, shell, night); shell.At = Matrix4x4.Identity; Race(shell); Stones(shell, fine); Yard(shell, fine);
    }, 6) { Plain = 45 }, Lit = new("watermill-lit", (shell, _, _) => { shell.At = Matrix4x4.CreateTranslation(HutX, HutY, HutZ + .002f); Hut.Coarse = false; Hut.Build(new(), new(), new(), shell); }, 6), Turning = new("wheel", (shell, _, _) => Round(shell), 2) { Plain = 25 }, Lock = new("lock", (shell, _, _) => { shell.Box(Looks.Iron, new(.09f, .12f, .04f), new Vector3(0, 0, 0), new(1.2f), .008f); shell.Tube(Looks.Iron, [new(-.03f, .05f, 0), new(-.03f, .11f, 0), new(0, .135f, 0), new(.03f, .11f, 0), new(.03f, .05f, 0)], _ => .007f, null, 7); }, 1);

    /// <summary>The wheel: two rings, eight arms on each side, sixteen blades. Water has polished the lower side of a blade, and something with small hands the upper.</summary>
    private static void Round(Maker m)
    {
        m.Log(Looks.Damp, new(-Wheel / 2 - .42f, 0, 0), new(Wheel / 2 + .9f, 0, 0), .115f, .115f, default, new(.8f, .74f, .66f), .02f, 12); foreach (int s in (int[])[-1, 1])
        {
            float x = s * Wheel / 2; for (int i = 0; i < 16; i++) { float a = i * Tau / 16, b = (i + 1) * Tau / 16; Vector3 P(float q, float r) => new(x, Cos(q) * r, Sin(q) * r); // Sawn in a curve out of broad boards, so the rim is round.
                var tone = new Vector3(.82f, .78f, .70f) * (.8f + .4f * Dice(i + s * 20)); for (int part = 0; part < 4; part++) { float q = float.Lerp(a, b, part / 4f), w = float.Lerp(a, b, (part + 1) / 4f) + (part == 3 ? -.004f : .012f); m.Timber(Looks.Damp, P(q, Radius - .17f), P(w, Radius - .17f), .045f, .17f, Vector3.UnitX, tone, .003f); } if (i % 2 == 0) { m.Timber(Looks.Damp, P(a, .09f), P(a, Radius - .10f), .05f, .095f, Vector3.UnitX, new Vector3(.8f, .75f, .68f) * (.85f + .3f * Dice(i + s * 40)), .004f); m.Turned(Looks.Iron, P(a, Radius - .19f) + new Vector3(s * .024f, 0, 0), [new(.014f, 0), new(.012f, .008f), new(0, .010f)], null, 8, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -s * PI / 2)); } }
        }
        for (int i = 0; i < 16; i++) { float a = (i + .5f) * Tau / 16; var o = new Vector3(0, Cos(a), Sin(a)); var t = new Vector3(0, -Sin(a), Cos(a)); m.Timber(Looks.Damp, o * (Radius - .02f) + new Vector3(-Wheel / 2 + .02f, 0, 0), o * (Radius - .02f) + new Vector3(Wheel / 2 - .02f, 0, 0), .34f, .030f, o, new Vector3(.72f, .70f, .62f) * (.8f + .3f * Dice(i + 90)), .003f); foreach (int s in (int[])[-1, 1]) m.Flat(Looks.Rubbed, o * (Radius + .02f) + t * .0165f + new Vector3(s * .19f - .10f, 0, 0), new(.20f, 0, 0), o * .115f, t, new(.62f, .56f, .46f), 4, 3); }
    }

    /// <summary>The trough stands level on short legs. A hollow log out of the dam feeds it when the stream runs. X is its middle.</summary>
    private const float Trough = .75f, Floor = .06f;
    private static void Race(Maker m)
    {
        const float x = Trough; for (int i = 0; i < 3; i++) m.Timber(Looks.Grime, new(x - .37f + i * .37f, Floor, -3.35f), new(x - .37f + i * .37f, Floor, 2.75f), .365f, .05f, Vector3.UnitX, new Vector3(1.7f, 1.6f, 1.35f) * (.8f + .3f * Dice(i + 3)), .003f);
        foreach (int s in (int[])[-1, 1])
        {
            for (int i = 0; i < 2; i++) m.Timber(Looks.Damp, new(x + s * .58f, Floor + .10f + i * .235f, -3.4f), new(x + s * .58f, Floor + .10f + i * .235f, 2.8f), .05f, .23f, Vector3.UnitX, new Vector3(.80f, .78f, .66f) * (.8f + .3f * Dice(i + s * 5)), .006f);
            for (int i = 0; i < 6; i++) { float z = -3.2f + i * 1.17f; m.Timber(Looks.Damp, new(x + s * .645f, -.5f, z), new(x + s * .645f, Floor + .52f, z), .085f, .085f, null, new Vector3(.68f, .66f, .58f) * (.85f + .3f * Dice(i + s * 9)), .005f); if (s > 0 && i is not (2 or 3)) m.Timber(Looks.Damp, new(x - .72f, Floor + .50f, z), new(x + .72f, Floor + .50f, z), .07f, .055f, null, new(.72f, .70f, .60f), .005f); }
            m.Timber(Looks.Damp, new(x + s * .49f, Floor, -2.55f), new(x + s * .49f, Floor + 1.72f, -2.55f), .12f, .13f, null, new(.8f, .76f, .68f), .006f);
        }
        m.Timber(Looks.Cedar, new(x - .74f, Floor + 1.68f, -2.55f), new(x + .74f, Floor + 1.68f, -2.55f), .12f, .15f, null, new(.7f, .64f, .56f), .006f); for (int i = 0; i < 3; i++) m.Timber(Looks.Grime, new(x - .43f, Floor + .50f + i * .175f, -2.55f), new(x + .43f, Floor + .50f + i * .175f, -2.55f), .045f, .17f, Vector3.UnitZ, new Vector3(1.6f, 1.5f, 1.25f) * (.8f + .3f * Dice(i + 60)), .004f);
        m.Timber(Looks.Floor, new(x, Floor + .55f, -2.62f), new(x, Floor + 2.15f, -2.62f), .085f, .045f, Vector3.UnitX, new(1.1f, .95f, .8f), .003f); m.Log(Looks.Floor, new(x - .32f, Floor + 2.1f, -2.62f), new(x + .32f, Floor + 2.1f, -2.62f), .024f, .022f, default, new(1.2f, 1.0f, .84f), .02f, 8); m.Lash(Looks.Rope, new(x, Floor + 1.80f, -2.62f), Vector3.UnitY, .055f, .008f, 4);
        // The hollow log, with moss on its back, and the black of its mouth.
        Vector3 from = new(x + 1.35f, -.42f, -5.3f), to = new(x, Floor + .33f, -3.25f); m.Log(new Look("cedar", new Wear(.6f, .3f, .75f, .3f)), from, to, .27f, .24f, default, new(.75f, .72f, .62f), .07f, 18); var way = Vector3.Normalize(to - from); m.Turned(Looks.Dark, to + way * .004f, [new(0, -.003f), new(.178f, -.003f), new(.178f, .003f), new(0, .003f)], null, 18, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2 - Asin(way.Y)));
        for (int i = 0; i < 26; i++) { int s = i % 2 * 2 - 1; m.Stone(Looks.Field, new(x + s * (.84f + .55f * Dice(i) * Dice(i + 70)), -.03f, -3.7f + i * .26f + .5f * Dice(i + 50)), new Vector3(.46f, .30f, .38f) * (.35f + .95f * Dice(i + 20) * Dice(i + 90)), i * 2.4f, .75f, new Vector3(.62f, .60f, .54f) * (.7f + .5f * Dice(i + 110)), 12); }
        for (int i = 0; i < 14; i++) m.Stone(Looks.Field, new(x + (Dice(i + 200) - .5f) * 1.5f, .0f, 3.0f + 1.0f * Dice(i + 220)), new Vector3(.40f, .24f, .36f) * (.5f + .7f * Dice(i + 240)), i * 1.9f, .7f, new(.6f, .58f, .52f), 12);
        // The outer end of the axle lies in a fork. Forty strokes in the post, and low down something that was scratched out.
        m.Timber(Looks.Cedar, new(0, -.5f, 0), new(0, Axle + .30f, 0), .22f, .24f, Vector3.UnitX, new(.78f, .70f, .62f), .008f, default, .018f); m.Timber(Looks.Cedar, new(0, Axle - .30f, .17f), new(0, Axle + .28f, .17f), .20f, .07f, Vector3.UnitX, new(.7f, .64f, .56f), .005f); for (int i = 0; i < 40; i++) { int g = i / 5, k = i % 5; var at = new Vector3(-.075f + g % 2 * .085f, 1.18f - g / 2 * .115f, .127f); if (k < 4) m.Box(Looks.Comb, new(.0045f, .072f, .004f), at + new Vector3(k * .016f, .004f * Dice(i), 0), new(1.1f, .95f, .8f), .001f); else m.Timber(Looks.Comb, at + new Vector3(-.010f, -.026f, .002f), at + new Vector3(.060f, .026f, .002f), .005f, .004f, Vector3.UnitZ, new(1.1f, .95f, .8f), .0002f); }
        for (int i = 0; i < 26; i++) { var p = new Vector3(-.07f + .14f * Dice(i + 130), .60f + .10f * Dice(i + 150), .128f); m.Timber(Looks.Comb, p, p + new Vector3(.05f * (Dice(i + 170) - .5f), .05f * (Dice(i + 190) - .5f), 0), .004f, .004f, Vector3.UnitZ, new(.9f, .78f, .65f), .0002f); }
    }

    /// <summary>What stands away from the mill is drawn at its own place, or it would be gone as soon as the mill is out of view.</summary>
    private static Func<float, float, float, Vector3> From(Vector2 own) { var o = Ground.On(MillPond.Middle + new Vector3(own.X, 0, own.Y)); return (x, z, up) => Ground.On(MillPond.Middle + new Vector3(x, 0, z), up) - o; }
    private static readonly House Dry = new("mill-sluice", (m, _, _) => Gate(m, From(MillersDaughter.Sluice)), 9) { Plain = 15 };
    // A lantern hangs where one reads the tally. When the wheel runs the wrong way, it swings, and one sees from everywhere what shakes there.
    private static readonly House Arm = new("mill-lamp-arm", (m, _, _) => { m.Timber(Looks.Grime, new(0, 0, 0), new(-.52f, .10f, 0), .045f, .040f, Vector3.UnitZ); m.Cord(Looks.Rope, .005f, new Vector3(-.05f, .09f, 0), new Vector3(-.48f, .12f, 0)); }, 1), Hangs = new("mill-lamp", (m, _, _) => Dress.Lantern(m, new(0, -.42f, 0), .13f, Looks.Pane, .22f), 1), Burns = new("mill-lamp-lit", (m, _, _) => Dress.Lantern(m, new(0, -.42f, 0), .13f, Looks.Lit, .22f), 1);
    private static void Swinging(Canvas canvas, ProjectGame game)
    {
        var at = Ground.On(MillPond.Middle + new Vector3(14.2f, 0, 9.2f), 1.86f); float t = canvas.Time; bool back = Backward(game), lit = game.Hour is > 17.6f or < 6; Arm.Draw(canvas, Matrix4x4.CreateTranslation(at)); float far = back ? .46f : .03f;
        var hook = at + new Vector3(-.48f, .10f, 0); var swing = Matrix4x4.CreateRotationZ(far * Sin(t * 4.1f)) * Matrix4x4.CreateRotationX(far * .5f * Sin(t * 5.3f + 1)) * Matrix4x4.CreateTranslation(hook); (lit ? Burns : Hangs).Draw(canvas, swing, lit ? RenderPass.Color : RenderPass.Both);
        if (lit) canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new(0, -.42f, 0), swing), new Vector3(1, .56f, .24f) * (back ? .34f : .16f), back ? 9 : 6, back) with { Scatter = .25f, Falloff = 1.4f });
    }
    private static void Apart(Canvas canvas, bool tracks) { var at = MillersDaughter.Sluice; Dry.Draw(canvas, Matrix4x4.CreateTranslation(Ground.On(MillPond.Middle + new Vector3(at.X, 0, at.Y)))); DryBed.Draw(canvas, tracks); }

    /// <summary>What lies beside the mill: the bench, and a few boards out over the mud.</summary>
    private static void Stones(Maker m, Maker fine)
    {
        Vector3 In(float x, float z, float up = 0) { var p = Ground.On(MillPond.Middle + new Vector3(x, 0, z), up) - Spot.On(0, 0, 0); var (s, c) = SinCos(Spot.Turn); return new(p.X * c - p.Z * s, p.Y, p.X * s + p.Z * c); }
        Put(m, In(10.6f, 6.6f), Spot.Turn * 0 + .55f, q => Bench(q, 1.4f, .42f)); var pier = In(6.7f, 5.0f); for (int i = 0; i < 11; i++) { if (i == 8) continue; float t = 7.1f + i * .258f; var c = In(.8f * t, .6f * t); m.Timber(Looks.Damp, new Vector3(c.X - .52f, pier.Y + .26f, c.Z), new Vector3(c.X + .52f, pier.Y + .26f, c.Z), .24f, .04f, Vector3.UnitZ, new Vector3(.95f, .9f, .8f) * (.8f + .35f * Dice(i + 40)), .004f); if (i % 4 == 0) foreach (int s in (int[])[-1, 1]) m.Log(Looks.Damp, new(c.X + s * .44f, pier.Y - .8f, c.Z), new(c.X + s * .44f, pier.Y + .40f, c.Z), .055f, .05f, default, new(.75f, .72f, .64f), .06f, 8); }
    }
    /// <summary>
    /// The gate where the stream should come in: two posts, a board that is pulled up as far as it goes, and behind it a channel of stones without any water. The mud in it has
    /// dried to plates. So who turned the wheel?
    /// </summary>
    private static void Gate(Maker m, Func<float, float, float, Vector3> In)
    {
        var o = MillersDaughter.Sluice; var way = Vector2.Normalize(o); var side = new Vector2(-way.Y, way.X); Vector3 P(float along, float across, float up = 0) => In(o.X + way.X * along + side.X * across, o.Y + way.Y * along + side.Y * across, up);
        foreach (int s in (int[])[-1, 1])
        {
            m.Timber(Looks.Damp, P(0, s * .52f, -.35f), P(0, s * .52f, 1.32f), .15f, .15f, null, new(.78f, .74f, .66f), .007f, default, .01f); for (int i = 0; i < 2; i++) m.Timber(Looks.Damp, P(-1.5f, s * .60f, .06f + i * .20f), P(1.7f, s * .60f, .06f + i * .20f), .20f, .045f, Vector3.UnitY, new Vector3(.75f, .72f, .62f) * (.8f + .3f * Dice(i + 700 + s)), .006f);
            for (int i = 0; i < 15; i++) m.Stone(Looks.Field, P(1.7f + i * .42f, s * (.62f + .16f * Dice(i + 710 + s * 20)), .02f), new Vector3(.44f, .30f, .36f) * (.6f + .7f * Dice(i + 730 + s * 20)), i * 2.1f, .7f, new Vector3(.62f, .60f, .54f) * (.7f + .5f * Dice(i + 750)), m.Coarse ? 6 : 9);
        }
        m.Timber(Looks.Cedar, P(0, -.72f, 1.26f), P(0, .72f, 1.26f), .13f, .12f, null, new(.72f, .66f, .58f), .006f); for (int i = 0; i < 2; i++) m.Timber(Looks.Grime, P(.05f, -.45f, .82f + i * .19f), P(.05f, .45f, .82f + i * .19f), .045f, .185f, null, new Vector3(1.6f, 1.5f, 1.25f) * (.8f + .3f * Dice(i + 760)), .005f); m.Timber(Looks.Floor, P(.09f, 0, .75f), P(.09f, 0, 1.72f), .08f, .045f, null, new(1.1f, .95f, .8f), .003f);
        for (int i = 0; i < (m.Coarse ? 24 : 56); i++) { float a = -1.6f + 9.4f * Dice(i + 800), c = -.46f + .92f * Dice(i + 900), size = .14f + .16f * Dice(i + 1000); m.Slab(Looks.Loam, P(a, c, .012f + .012f * Dice(i + 1100)), new(size * 1.3f, .022f, size), Dice(i + 1200) * 3, new Vector3(1.25f, 1.16f, 1.0f) * (.66f + .5f * Dice(i + 1300)), 3.2f, null, m.Coarse ? 6 : 8); }
    }
    /// <summary>At the wall of the hut: the old millstone, bales that nobody has fetched, and what one needs for flour. Rushes stand on the far side of the pond.</summary>
    private static float Low(float x, float z) { var p = Spot.On(x, 0, z); return Ground.Height(p.X, p.Z) - Spot.On(0, 0, 0).Y; }
    private static void Yard(Maker m, Maker fine)
    {
        float front = HutZ + Hut.Z; Millstone(m, new(HutX - 1.55f, .46f + Low(HutX - 1.55f, front + .2f), front + .20f), .50f, .16f, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2 - .20f)); Millstone(m, new(HutX - 2.35f, .02f + Low(HutX - 2.35f, front + .95f), front + .95f), .46f, .15f, Quaternion.CreateFromYawPitchRoll(.4f, .06f, .10f), true);
        for (int i = 0; i < 3; i++) Put(fine, new(HutX + 2.35f + (i == 2 ? .02f : .0f), (i == 2 ? .60f : .20f) + Low(HutX + 2.35f, front + .5f), front + .35f + (i == 1 ? .50f : i == 2 ? .24f : 0)), PI / 2 + .1f * (Dice(i + 300) - .5f), Bale); Put(fine, new(HutX + 1.55f, Low(HutX + 1.55f, front + .16f), front + .16f), .3f, Broom, .16f); Put(fine, new(HutX - .55f, Low(HutX - .55f, front + .75f), front + .75f), .2f, q => Tub(q, .24f, .30f));
        Vector3 In(float x, float z) { var p = Ground.On(MillPond.Middle + new Vector3(x, 0, z), -.03f) - Spot.On(0, 0, 0); var (s, c) = SinCos(Spot.Turn); return new(p.X * c - p.Z * s, p.Y, p.X * s + p.Z * c); }
        for (int i = 0; i < 46; i++)
        {
            float a = PI * (.80f + 1.02f * Dice(i + 400)), r = 8.0f + 1.5f * Dice(i + 440); var at = In(Cos(a) * r, Sin(a) * r); int many = 9 + (int)(9 * Dice(i + 480));
            for (int k = 0; k < many; k++) { uint seed = 483; int q = i * 31 + k; float turn = Maker.Dice(q, seed) * Tau, l = 1.0f + 1.0f * Maker.Dice(q, seed + 1), off = .22f * Maker.Dice(q, seed + 2); var o = new Vector3(Cos(turn), 0, Sin(turn)); bool dry = Maker.Dice(q, seed + 3) > .62f; var tip = at + o * (off + l * .22f) + new Vector3(0, l, 0); fine.Stalk(dry ? Looks.Straw : Looks.Green, at + o * off, tip, .008f, dry ? new(.85f, .72f, .48f) : new(.62f, .85f, .55f), new Vector3(-o.X, 0, -o.Z) * .10f * l); if (k % 6 == 0) fine.Turned(Looks.Comb, tip - new Vector3(0, .10f, 0), [new(0, 0), new(.012f, .012f), new(.013f, .09f), new(.004f, .105f), new(.002f, .16f), new(0, .161f)], new(.55f, .36f, .22f), 7); }
        }
    }
    private static void Millstone(Maker m, Vector3 at, float r, float high, Quaternion lean, bool broken = false)
    {
        var was = m.At; m.At = Matrix4x4.CreateFromQuaternion(lean) * Matrix4x4.CreateTranslation(at) * was; m.Turned(Looks.Granite, default, [new(.07f, 0), new(r - .02f, 0), new(r, .02f), new(r * .995f, high - .03f), new(r - .03f, high), new(.09f, high - .012f), new(.07f, high - .03f), new(.07f, 0)], new(.92f, .90f, .86f), 40, null, .012f); m.Turned(Looks.Dark, new(0, .02f, 0), [new(0, 0), new(.072f, 0), new(.072f, .004f), new(0, .004f)], null, 14);
        // Furrows in eight fields drive the flour outward. The broken one has a crack across it.
        for (int i = 0; i < 8; i++) for (int k = 0; k < 4; k++) { float a = i * Tau / 8 + k * .16f; var way = new Vector3(Cos(i * Tau / 8 + .24f), 0, Sin(i * Tau / 8 + .24f)); var from = new Vector3(Cos(a + .1f), 0, Sin(a + .1f)) * (r - .045f); float l = (r - .16f) * (1 - k * .22f); m.Timber(Looks.Dark, from + new Vector3(0, high - .003f, 0), from - way * l + new Vector3(0, high - .010f, 0), .011f, .007f, Vector3.UnitX + new Vector3(.01f, 0, 0), new(1, 1, 1), .0002f); }
        if (broken) { Vector3 last = new(-r, high + .001f, .05f); for (int i = 1; i <= 7; i++) { var next = new Vector3(-r + 2 * r * i / 7f, high + .001f, .05f + .10f * (Dice(i + 330) - .5f)); m.Timber(Looks.Dark, last, next, .016f, .004f, Vector3.UnitZ, null, .0002f); last = next; } }
        m.At = was;
    }

    /// <summary>The stream has come back: water in the trough, off its end, and a bowl filled to the brim on the pier.</summary>
    private static readonly House Water = new("mill-water", (m, _, _) =>
    {
        m.Sheet(Looks.Water, (u, v) => new(Trough + (u - .5f) * 1.10f, Floor + .27f - .05f * v + .006f * Maker.Wave(u * 5, v * 24, 485), float.Lerp(-3.3f, 2.72f, v)), 8, 60, Vector3.UnitY, (u, v) => new(u, v * 6)); m.Sheet(Looks.Water, (u, v) => { float s = v * 1.05f; return new(Trough + (u - .5f) * (1.06f - .1f * v) , Floor + .22f - .62f * v * v, 2.72f + .42f * s + .02f * Sin(u * 19)); }, 10, 8, Vector3.UnitZ, (u, v) => new(u, v)); 
    }, 5);

    internal static void Cucumber(Maker m, float l, bool bitten)
    {
        var path = new Vector3[9]; for (int i = 0; i < 9; i++) { float t = i / 8f; path[i] = new(.03f * Sin(t * PI), 0, (t - .5f) * l); } m.Tube(Looks.Leafy, path, t => .0165f * Pow(Sin(PI * Math.Clamp(t * .92f + .04f, .02f, .98f)), .32f) * (bitten && t > .8f ? .6f : 1), new(.55f, 1.25f, .8f), 10, (t, a) => 1 + .05f * Sin(a * 5) + .05f * Maker.Wave(t * 30, a * 3, 482), 0, true); if (bitten) m.Turned(Looks.Cake, path[7] + new Vector3(0, 0, .004f), [new(0, 0), new(.013f, 0), new(.011f, .004f), new(0, .003f)], new(.55f, .62f, .35f), 9, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2));
    }
    internal static void Fish(Maker m) { m.Turned(Looks.Celadon, default, [new(0, -.13f), new(.012f, -.125f), new(.026f, -.08f), new(.030f, -.02f), new(.022f, .06f), new(.009f, .11f), new(.006f, .13f), new(0, .131f)], new(.75f, .75f, .8f), 12, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); foreach (int s in (int[])[-1, 1]) m.Quad(Looks.Leafy, new(0, .002f, .12f), new(s * .036f, .004f, .17f), new(s * .020f, .003f, .165f), new(0, .002f, .14f), Vector3.UnitY, new(4, 3.4f, 5, 1), default, default, default, default); }

    /// <summary>Wet prints from the pond to the house and back, as long as a hand, with four toes.</summary>
    private static readonly House Prints = new("mill-prints", (m, _, _) =>
    {
        for (int i = 0; i < 9; i++)
        {
            float t = i * .34f; Vector3 way = Vector3.Normalize(new(.94f, 0, .34f)), side = new(-way.Z, 0, way.X); int s = i % 2 * 2 - 1; var p = Ground.On(MillPond.Middle + new Vector3(8.4f, 0, 3.0f) + way * t + side * (s * .075f), .008f) - MillPond.Middle; float wet = 1 - i * .05f; var up = Vector3.UnitY;
            void Blot(Vector3 at, float wide, float l) => m.Sheet(Looks.Water, (u, v) => { float a = u * Tau; var q = at + (side * (Cos(a) * wide) + way * (Sin(a) * l)) * v; return Ground.On(MillPond.Middle + q, .010f - .004f * v) - MillPond.Middle; }, 12, 2, up, (_, _) => default, (_, _) => new(wet, wet, wet, 1));
            Blot(p, .030f, .052f); for (int k = 0; k < 4; k++) Blot(p + way * (.070f + .012f * Sin(k * 1.05f)) + side * ((k - 1.5f) * .021f), .0085f, .017f);
        }
    }, 4);


    public static void Solids(Plan plan)
    {
        // One stands on the pier and not in it.
        float boards = Ground.On(MillPond.Middle + new Vector3(6.7f, 0, 5.0f), .28f).Y; for (int i = 0; i < 11; i++) { float t = 7.1f + i * .258f; plan.Box((MillPond.Middle + new Vector3(.8f * t, 0, .6f * t)) with { Y = boards - .10f }, new(1.04f, .10f, .27f), Spot.Turn, new(1, 1, 1, 0)); }
        Spot.Solid(plan, HutX, HutZ, Hut.X * 2 + .1f, Hut.Z * 2 + .1f, -.4f, Hut.Plate); Spot.Solid(plan, Trough, 0, 1.15f, 3.3f, -.4f, Axle + Radius); Spot.Solid(plan, Trough, -.3f, 1.35f, 6.3f, -.4f, Floor + .5f); Spot.Solid(plan, HutX - 2.35f, HutZ + Hut.Z + .95f, .9f, .9f, -.4f, .26f); Spot.Solid(plan, HutX + 2.35f, HutZ + Hut.Z + .6f, .75f, 1.05f, -.4f, .8f); Spot.Solid(plan, 0, 0, .26f, .28f, -.4f, Axle + .3f); Spot.Solid(plan, Trough, -2.55f, 1.2f, .3f, -.4f, 1.9f);
    }

    /// <summary>The middle of the wheel, how far it turns in a second, and whether one sees it turn.</summary>
    /// <summary>For whoever walks on it: the top of the rim, which way one looks there, and a place beside it, along the axle and away from the pond.</summary>
    internal static Vector3 Top => Spot.On(Trough, Axle + Radius + .02f, 0); internal static Vector3 Faces => -Away; internal static Vector3 Beside(float along, float out_) => Ground.On(Spot.On(along, 0, out_));
    internal static Vector3 Hub => Spot.On(Trough, Axle, 0);
    internal const float Speed = .42f; internal const int Blades = 16;
    internal static bool Turns(ProjectGame game) => game.Fact("hunt.mill") is var how && how == "settled" && (game.Fact("mill.suzu") != "free" || MillHouse.Of(game).Treads > 0) || !MillHouse.Waits(game) && how is not ("killed" or "bound") && Air.Dark(game) && (Backward(game) || game.Foes.All(f => f is not Kappa { Second: true }));
    /// <summary>The kappa lets the pond go: the wheel runs the wrong way and lifts water over the bank, until somebody rams a wedge under it.</summary>
    internal static bool Backward(ProjectGame game) => game.Foes.Any(f => f is Kappa { Second: true, Stopped: false, Hostile: true });

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        var at = Spot.Place; float far = Vector3.Distance(canvas.Eye, at.Translation); if (far > 260) return; Walls.Draw(canvas, at); if (far < 60) Swinging(canvas, game); if (far < 110) Apart(canvas, game.Fact("hunt.mill") is "signs" or "asked" or "evening"); if (game.Hour is > 16.6f or < 6) Lit.Draw(canvas, at, RenderPass.Color, light: .8f * Homestead.Glow(canvas));
        if (far < 50 && (game.Hour is > 17.2f or < 6)) canvas.Lights.Add(LocalLight.Point(Spot.On(HutX - .5f, 1.35f, HutZ + Hut.Z + .55f), new Vector3(1, .56f, .24f) * .26f * Math.Clamp(Homestead.Glow(canvas) * 1.6f, .45f, 1), 6, false) with { Scatter = .25f, Falloff = 1.4f }); string how = game.Fact("hunt.mill");
        // By day it does not turn while the stream is dry. At dusk it turns, and one asks oneself who does it.
        bool turns = Turns(game); float angle = turns ? (game.Clock + canvas.Blend) / 60 * (Backward(game) ? -2.6f : 1) * Speed : .19f; if (how == "settled" && game.Fact("mill.suzu") != "free") Water.Draw(canvas, at); Turning.Draw(canvas, Matrix4x4.CreateRotationX(angle) * Matrix4x4.CreateTranslation(Trough, Axle, 0) * at, RenderPass.Both, true);
        if (how == "bound") Lock.Draw(canvas, Matrix4x4.CreateTranslation(HutX + Townhouse.Ken * .5f - .02f, 1.02f + HutY, HutZ + Hut.Z + .06f) * at); if (far > 60 || how is not ("signs" or "evening") && !(game.Fact("mill.suzu") == "given" && game.Hour is > 5 and < 11)) return;
        Prints.Draw(canvas, Matrix4x4.CreateTranslation(MillPond.Middle));
    }
}
