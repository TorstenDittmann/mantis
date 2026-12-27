using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// A board for the wall: one planes it on the planks before the door, turns it over, drives in the pegs and hangs it up. On its back somebody has cut how tall a child was, year after year.
/// Then there is a place for blades and charms, and under it a stone on which one can hone. And the place of the dog, in the hollow before the door.
/// </summary>
internal static class OwnRack
{
    /// <summary>Planed twice, turned over, pegs, and hung on the wall.</summary>
    public const int Steps = 5, Bed = 3; private const float Long = 1.10f, High = .17f, Thick = .030f, F = Mountain.Hermit.F, X = Mountain.Hermit.X, Z = Mountain.Hermit.Z; private static float Dice(int k) => Maker.Dice(k, 2640);
    /// <summary>Where it is planed, where it hangs, and where the stone stands.</summary>
    public static readonly Vector3 Bench = new(-1.72f, F + .055f, Z + .44f), Wall = new(X - .045f, F + .98f, 1.02f), Hones = new(X - .34f, F, 1.02f);
    private static readonly Look Sawn = new("hinoki", new Wear(.3f, .25f) { Uneven = 1, Relief = 1.8f, Tint = new(.62f, .54f, .46f, 1) }), Planed = new("hinoki", new Wear(0, .02f) { Uneven = .15f, Relief = .5f, Tint = new(1.08f, .88f, .66f, .85f) }), Curl = new("hinoki", new Wear(0, 0) { Uneven = .2f, Both = true, Tint = new(1.45f, 1.24f, .98f, .8f) }), Lacquer = new("lacquer", new Wear(.05f, .25f) { Uneven = .2f, Tint = new(.040f, .024f, .020f, .5f) });
    /// <summary>How tall the child was, from the left end, and each year a little less more.</summary>
    private static readonly float[] Grew = [.14f, .235f, .32f, .392f, .452f, .50f, .535f];

    /// <summary>The board lies along X, its good side up.</summary>
    /// <param name="clean">How much of it is planed: 0, 1 half, 2 whole.</param>
    private static void Board(Maker m, int clean, bool back)
    {
        Vector4 Of(float u, float v) { float edge = .5f + .10f * Maker.Wave(u * 4, v * 3, 2641); return Vector4.One * (.86f + .16f * Maker.Wave(u * 6, v * 2, 2642)) * (edge > 0 ? 1 : 1); }
        void Face(float y, bool up, bool good) { for (int k = 0; k < 2; k++) { int half = k; bool fresh = good && clean > half; m.Sheet(fresh ? Planed : Sawn, (u, v) => new((u - .5f) * Long, y + (fresh ? 0 : .0012f * Maker.Wave(u * 60, v * 9, 2643)), (half + v) * High / 2 - High / 2), 40, 5, up ? Vector3.UnitY : -Vector3.UnitY, (u, v) => new(u * Long, (half + v) * High / 2), Of); } }
        Face(Thick / 2, true, true); Face(-Thick / 2, false, false); foreach (int s in (int[])[-1, 1]) { m.Flat(clean > 1 ? Planed : Sawn, new(-Long / 2, -Thick / 2, s * High / 2), new(Long, 0, 0), new(0, Thick, 0), new(0, 0, s)); m.Flat(Sawn, new(s * Long / 2, -Thick / 2, -High / 2), new(0, 0, High), new(0, Thick, 0), new(s, 0, 0), new(.8f)); }
        // The marks are cut from the edge inward, and beside the last one there is much room.
        if (back) foreach (float g in Grew) { float x = -Long / 2 + g; int k = (int)(g * 1000); m.Quad(Looks.Dark, new(x - .0022f, -Thick / 2 - .0009f, High / 2), new(x + .0022f, -Thick / 2 - .0009f, High / 2), new(x + .0008f + .004f * (Dice(k) - .5f), -Thick / 2 - .0009f, High / 2 - .052f - .012f * Dice(k + 1)), new(x - .0006f + .004f * (Dice(k) - .5f), -Thick / 2 - .0009f, High / 2 - .052f - .012f * Dice(k + 1)), -Vector3.UnitY, Vector4.One, default, new(.02f, 0), new(.02f, .02f), new(0, .02f)); }
    }
    /// <summary>Four pegs in two pairs for blades, and three between them for what hangs on a cord. They point along Y.</summary>
    private static void Pegs(Maker m) { foreach (float x in (float[])[-.40f, .40f]) foreach (int s in (int[])[-1, 1]) m.Log(Planed, new(x, 0, s * .047f), new(x + .002f, .118f, s * .047f - .010f), .0095f, .0082f, default, new(.86f, .78f, .70f), .04f, 9); foreach (float x in (float[])[-.17f, 0, .17f]) m.Log(Planed, new(x, 0, .052f), new(x, .062f, .044f), .0070f, .0062f, default, new(.86f, .78f, .70f), .04f, 8); }

    private static readonly House[] Lies = [.. Enumerable.Range(0, 5).Select(k => new House("own-board-" + k, (m, _, _) => { var was = m.At; if (k == 3) m.At = Matrix4x4.CreateRotationX(PI) * was; Board(m, Math.Min(k, 2), true); if (k == 4) Pegs(m); m.At = was; foreach (float x in (float[])[-.36f, .36f]) m.Timber(Looks.Cedar, new(x, -.036f, -.13f), new(x + .01f, -.036f, .13f), .05f, .040f, Vector3.UnitX, new(.7f, .64f, .56f), .002f); }, .7f))];
    private static readonly House Plane = new("own-plane", (m, _, _) => { m.Box(Looks.Rubbed, new(.24f, .034f, .062f), new Vector3(0, .017f, 0), new(.92f, .72f, .52f), .003f); m.Timber(Looks.Steel, new(.012f, .008f, 0), new(.050f, .066f, 0), .044f, .005f, Vector3.UnitZ, new(.7f), .0004f); }, .3f),
        Curls = new("own-shavings", (m, _, _) =>
        {
            // Each is one stroke long and has rolled up behind the iron.
            for (int i = 0; i < 34; i++) { float a = Dice(i + 100) * Tau, r = .5f * Sqrt(Dice(i + 140)), turns = 1.2f + 2.2f * Dice(i + 180), w = .022f + .022f * Dice(i + 220), r0 = .010f + .010f * Dice(i + 260); var c = new Vector3(Cos(a) * r * 1.5f, r0 + .004f, Sin(a) * r * .55f); float t = Dice(i + 300) * Tau; var along = new Vector3(Cos(t), 0, Sin(t)); var side = new Vector3(-Sin(t), 0, Cos(t)); m.Sheet(Curl, (u, v) => { float q = u * turns * Tau, rr = r0 * (1 - .10f * u * turns); return c + side * (Cos(q) * rr) + Vector3.UnitY * (Sin(q) * rr) + along * ((v - .5f) * w + u * .03f); }, 22, 2, Vector3.UnitY, (u, v) => new(u * .3f, v * w), (u, _) => new(new Vector3(1, .95f, .88f) * (.75f + .25f * u), 1)); }
        }, .8f) { Throws = false },
        Hung = new("own-rack", (m, fine, _) =>
        {
            // Along the wall its length runs in Z, its good side looks into the room, and what hangs from it hangs along its Z.
            var was = m.At; m.At = fine.At = On * was; Board(m, 2, true); Pegs(m);
            // A sheath without its blade, the stick of a child, and on cords what one has been given on the way: a paper from the shrine, a bag against thunder, and a bell without a tongue.
            m.Sheet(Lacquer, (u, v) => { float a = v * Tau, taper = u > .985f ? .8f : 1; return new(-.50f + u * .96f, .085f + Sin(a) * .0115f * taper, -.072f - .055f * u * (1 - u) + Cos(a) * .0185f * taper); }, 50, 16, Vector3.UnitY, (u, v) => new(u, v * .1f), (_, _) => Vector4.One, (u, v, n) => { float a = v * Tau; return Vector3.Dot(n, new(0, Sin(a), Cos(a))) < 0 ? -n : n; }); for (int i = 0; i < 9; i++) m.Lash(Looks.Indigo, new(-.26f + i * .009f, .085f, -.082f), Vector3.UnitX, .0175f, .0030f, 1, false); m.Tube(Looks.Indigo, [new(-.24f, .10f, -.066f), new(-.22f, .108f, -.03f), new(-.23f, .10f, .005f), new(-.21f, .094f, .035f)], _ => .0032f, null, 6);
            void Cord(float x, float l) => m.Cord(Looks.Rope, .0016f, new(x - .006f, .056f, .044f), new(x, .058f, .040f), new(x + .006f, .056f, .044f), new(x + .002f, .050f, .044f + l), new(x - .002f, .050f, .044f + l), new(x - .006f, .056f, .044f));
            Cord(-.17f, .07f); m.Box(Looks.Sheet, new(.030f, .003f, .085f), new Vector3(-.17f, .049f, .158f), new(1.05f, 1, .92f), .001f); m.Quad(Looks.Dark, new(-.1712f, .0512f, .128f), new(-.1688f, .0512f, .128f), new(-.1685f, .0512f, .186f), new(-.1715f, .0512f, .186f), Vector3.UnitY, Vector4.One, default, new(.01f, 0), new(.01f, .05f), new(0, .05f));
            Cord(0, .055f); m.Stone(Looks.Red, new(0, .048f, .125f), new(.042f, .020f, .052f), .2f, .15f, new(.95f, .8f, .75f), 14); m.Lash(Looks.Rope, new(0, .048f, .103f), Vector3.UnitZ, .010f, .0020f, 3);
            Cord(.17f, .060f); m.Turned(Looks.Brass, new(.17f, .048f, .104f), [new(0, 0), new(.010f, .001f), new(.017f, .010f), new(.018f, .020f), new(.014f, .031f), new(.006f, .034f)], new(.75f, .68f, .55f), 18, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); m.At = fine.At = was;
        }, .7f),
        Stone_ = new("own-whetstone", (m, _, _) => { Tub(m, .15f, .13f, false, .72f); m.Timber(Looks.Hinoki, new(-.19f, .143f, 0), new(.19f, .143f, 0), .085f, .022f, Vector3.UnitZ, new(.72f, .66f, .58f), .001f); m.Sheet(Looks.Clay, (u, v) => new((u - .5f) * .20f, .186f - .007f * (1 - Pow(u * 2 - 1, 2)), (v - .5f) * .062f), 16, 4, Vector3.UnitY, (u, v) => new(u * .2f, v * .06f), (_, _) => new(.95f, .80f, .62f, 1)); foreach (int s in (int[])[-1, 1]) { m.Flat(Looks.Clay, new(-.10f, .154f, s * .031f), new(.20f, 0, 0), new(0, .032f, 0), new(0, 0, s), new(.8f, .68f, .54f)); m.Flat(Looks.Clay, new(s * .10f, .154f, -.031f), new(0, 0, .062f), new(0, .032f, 0), new(s, 0, 0), new(.8f, .68f, .54f)); } }, .4f),
        Planks = new("own-plank-stall", (m, _, _) => { m.Log(Looks.Cedar, new(-.30f, -.1f, .02f), new(-.30f, .92f, .02f), .03f, .026f, default, new(.8f, .74f, .66f), .05f, 8); Put(m, new(-.20f, .55f, .11f), 0, q => { var was = q.At; q.At = Matrix4x4.CreateRotationZ(PI / 2) * Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateRotationX(-.12f) * was; Board(q, 0, false); q.At = was; }); OwnDoor.Priced(m, new(.18f, 0, .02f), "十八文"); }, 1.0f),
        // Cotton, washed until it is soft, folded twice.
        Cottons = new("own-cotton-stall", (m, _, _) => { foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(s * .19f, 0, 0), new(s * .19f, .34f, 0), .26f, .025f, Vector3.UnitZ, new(.7f)); m.Timber(Looks.Cedar, new(-.27f, .352f, 0), new(.27f, .352f, 0), .30f, .026f, Vector3.UnitZ, new(.85f, .78f, .7f)); for (int i = 0; i < 4; i++) Folded(m, new(0, .388f + i * .044f, 0), i); OwnDoor.Priced(m, new(.40f, 0, -.04f), "十文"); }, 1.0f);
    /// <summary>The good side toward the room, up is up, and the left end toward the shelf.</summary>
    private static readonly Matrix4x4 On = new(0, 0, 1, 0, -1, 0, 0, 0, 0, -1, 0, 0, 0, 0, 0, 1);
    private static void Folded(Maker m, Vector3 at, int k) => m.Sheet(k % 2 == 0 ? Looks.Indigo : Looks.Hemp, (u, v) => { float a = v * Tau, c = Cos(a), s = Sin(a); float d = Pow(Pow(Abs(c), 5) + Pow(Abs(s), 5), -.2f); return at + new Vector3((u - .5f) * .34f + .004f * Maker.Wave(v * 5, k, 2644), .021f * s * d + .004f * Maker.Wave(u * 4, v * 3 + k, 2645), .10f * c * d); }, 16, 24, Vector3.UnitY, (u, v) => new(u * .34f, v * .4f), (_, _) => new(Vector3.One * (.75f + .2f * Dice(k + 400)), 1), (u, v, n) => { float a = v * Tau; return Vector3.Dot(n, new(0, Sin(a), Cos(a))) < 0 ? -n : n; });

    // ---------------------------------------------------------------- the place of the dog

    private static readonly Vector2 Hollow = new(1.12f, Z + Mountain.Hermit.Out + .72f); private static float Low(float x, float z) => Mountain.Hermit.Low(x, z);
    public static Vector3 Lair => new(Hollow.X, Low(Hollow.X, Hollow.Y), Hollow.Y);
    private static float Bank(float v) => .070f * Exp(-Pow((v - .80f) / .15f, 2)) + .045f * (1 - v * v);
    /// <summary>What the rain has left in it, the straw, and the cloth over the straw with the hollow of the dog in it.</summary>
    private static readonly House Pool = new("own-pool", (m, _, _) => { m.Sheet(Looks.Water, (u, v) => { float a = u * Tau; var p = Hollow + new Vector2(Cos(a) * .47f, Sin(a) * .36f) * v; return new(p.X, Low(Hollow.X, Hollow.Y) + .040f, p.Y); }, 40, 3, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * .5f, Sin(u * Tau) * v * .4f)); for (int i = 0; i < 16; i++) { float a = Dice(i + 500) * Tau, r = Sqrt(Dice(i + 520)) * .9f; var p = Hollow + new Vector2(Cos(a) * .47f, Sin(a) * .36f) * r; float t = Dice(i + 540) * Tau; m.Stalk(Looks.Grey, new(p.X, Low(Hollow.X, Hollow.Y) + .043f, p.Y), new(p.X + .07f * Cos(t), Low(Hollow.X, Hollow.Y) + .043f, p.Y + .07f * Sin(t)), .007f, new(.55f, .36f, .20f), default); } }, 1) { Throws = false },
        Strawed = new("own-dog-straw", (m, fine, _) =>
        {
            m.Sheet(Looks.Straw, (u, v) => { float a = u * Tau; var p = Hollow + new Vector2(Cos(a) * .62f, Sin(a) * .49f) * v; return new(p.X, Low(p.X, p.Y) + .02f + Bank(v) + .012f * Maker.Wave(p.X * 14, p.Y * 14, 2646) - .05f * Pow(v, 12), p.Y); }, 60, 16, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * .6f, Sin(u * Tau) * v * .5f), (u, v) => new(new Vector3(1.15f, .98f, .66f) * (.70f + .3f * Maker.Wave(u * 22, v * 7, 2647)), 1));
            for (int i = 0; i < 1300; i++) { float a = Dice(i + 600) * Tau, v = Sqrt(Dice(i + 2000)) * 1.08f, t = a + PI / 2 + 2.2f * (Dice(i + 3400) - .5f), l = .07f + .12f * Dice(i + 4800); var p = Hollow + new Vector2(Cos(a) * .62f, Sin(a) * .49f) * v; float y = Low(p.X, p.Y) + .025f + Bank(Min(v, 1)); (i % 3 == 0 ? m : fine).Stalk(Looks.Straw, new(p.X, y, p.Y), new(p.X + Cos(t) * l, y + .035f * (Dice(i + 6200) - .25f), p.Y + Sin(t) * l), .0042f, new Vector3(1.25f, 1.05f, .68f) * (.65f + .5f * Dice(i + 7600)), new(0, .012f, 0)); }
        }, 1),
        Blanket = new("own-dog-cloth", (m, _, _) => m.Sheet(Looks.Indigo, (u, v) => { float x = (u - .5f) * 1.02f, z = (v - .5f) * .78f, c = Cos(.24f), s = Sin(.24f); var p = Hollow + new Vector2(x * c - z * s, x * s + z * c); float q = Min(1.2f, Sqrt(Pow((p.X - Hollow.X) / .62f, 2) + Pow((p.Y - Hollow.Y) / .49f, 2))), fold = .010f * Sin(x * 17 + z * 9 + 2 * Maker.Wave(x * 4, z * 4, 2648)) * Smoothly(q) + .014f * Pow(Abs(Sin(x * 6 - z * 11)), 6) * Smoothly(q); return new(p.X, Low(p.X, p.Y) + .036f + (q < 1 ? Bank(q) : Bank(1) * (1.2f - q) * 5) + fold, p.Y); }, 60, 46, Vector3.UnitY, (u, v) => new(u * 1.02f, v * .78f), (u, v) => new(new Vector3(1.05f, 1.0f, .95f) * (Abs(u - .5f) > .485f || Abs(v - .5f) > .48f ? 1.5f : .95f + .15f * Maker.Wave(u * 5, v * 5, 2649)), 1)), 1);
    private static float Smoothly(float q) => Math.Clamp(q * 1.2f, 0, 1);
    public static House[] Pieces => [.. Lies, Plane, Curls, Hung, Stone_, Planks, Cottons, Pool, Strawed, Blanket];
    public static House Offers(bool plank) => plank ? Planks : Cottons;

    /// <param name="stroke">Ticks since the last stroke of the plane.</param>
    public static void Draw(Canvas canvas, Matrix4x4 here, int done, bool bought, float stroke, float hones)
    {
        if (done >= Steps) { Hung.Draw(canvas, Matrix4x4.CreateTranslation(Wall) * here, RenderPass.Color); Stone_.Draw(canvas, Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateTranslation(Hones + new Vector3(0, .002f, 0)) * here, RenderPass.Color); _ = hones; return; }
        if (!bought) return; var at = Matrix4x4.CreateTranslation(Bench) * here; float turns = done == 3 && stroke < 34 ? 1 - Math.Clamp(stroke / 34, 0, 1) : 0;
        Lies[done].Draw(canvas, (turns > 0 ? Matrix4x4.CreateRotationX(-PI * turns) * Matrix4x4.CreateTranslation(0, .16f * Sin(turns * PI), 0) : Matrix4x4.Identity) * at, moves: turns > 0, copy: 1);
        if (done < 3) { float s = stroke < 40 ? stroke / 40 : 1; Plane.Draw(canvas, Matrix4x4.CreateTranslation(float.Lerp(-.42f, .42f, done == 0 ? 0 : s * s * (3 - 2 * s)), Thick / 2 + .002f, done == 1 ? -.04f : done == 2 ? .04f : 0) * at, moves: stroke < 42, copy: 1); }
        if (done > 0) Curls.Draw(canvas, Matrix4x4.CreateScale(done > 1 ? 1.1f : .7f) * Matrix4x4.CreateTranslation(.1f, -.052f, .02f) * at);
    }
    public static void Den(Canvas canvas, Matrix4x4 here, int done) { if (done == 0) Pool.Draw(canvas, here, RenderPass.Color); if (done >= 2) Strawed.Draw(canvas, here); if (done >= 3) Blanket.Draw(canvas, here, RenderPass.Color); }
}
