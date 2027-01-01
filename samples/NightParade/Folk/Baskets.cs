using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.White;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What Tokowa shows of him who sits in the orchard. As long as he does, the tenth basket stands ready before every door: chestnuts and dried persimmons, since the trees have borne nothing for forty years, and a wand with white paper in it, so that nobody takes one.
/// Where he was killed the baskets stand there still, for nobody, and spoil. Where he was bound they are carried up in the morning and down again in the evening, and every second one is empty. Where it was settled there are none,
/// and on a stand where the ways meet lies one pear, whole, with a knife next to it. They cannot agree on who may cut it.
/// </summary>
internal static class Baskets
{
    private static readonly Vector3 Weave = new(.86f, .64f, .40f);
    private static Vector3 Lies(int i, float r) { float a = i * 2.39996f, q = r * Sqrt((i + .5f) / 26); return new(Cos(a) * q, .33f + .075f * (1 - q * q / r / r) + .012f * Maker.Dice(i, 6301), Sin(a) * q); }
    private static void Made(Maker m) { Plain.Basket(m, .30f, .34f); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 7).Select(i => { float a = i / 6f * PI; return new Vector3(s * (.30f + .07f * Sin(a)), .30f + .05f * Sin(a), .10f * Cos(a)); })], _ => .012f, Weave * 1.3f, 5); }
    private static void Wand(Maker m)
    {
        m.Log(Looks.Hinoki, new(0, .20f, -.10f), new(.03f, 1.16f, -.16f), .013f, .011f, default, new(1.2f, 1.0f, .76f), .02f, 6);
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 4; k++) m.Flat(Looks.Sheet, new Vector3(.03f + s * (.02f + .055f * (k % 2)) - (s < 0 ? .11f : 0), 1.13f - k * .125f, -.15f + .014f * k), new(.11f, 0, 0), new(0, -.135f, .014f), Vector3.UnitZ, new(1.5f, 1.5f, 1.48f));
    }
    private static House Fill(string id, float fresh) => new(id, (m, _, _) =>
    {
        Made(m); if (fresh >= 0) for (int i = 0; i < 26; i++)
        {
            // Chestnuts, brown and shining, and between them persimmons that were peeled and dried on a string until they turned white with sugar.
            var at = Lies(i, .255f); bool dried = i % 3 == 0; var tone = dried ? Vector3.Lerp(new(.34f, .33f, .24f), new(.98f, .46f, .16f), fresh) : Vector3.Lerp(new(.20f, .19f, .15f), new(.46f, .20f, .09f), fresh); float r = dried ? .058f : .040f; m.Turned(Looks.Fruit, at, [new(0, 0), new(r * .8f, .008f), new(r, r * .5f), new(r * .6f, r * .95f), new(0, r * 1.15f)], tone * (.85f + .3f * Maker.Dice(i, 6302)), 8);
        }
        if (fresh >= 0) Wand(m); if (fresh is >= 0 and < .5f) for (int i = 0; i < 5; i++) { var at = Lies(i * 5 + 1, .24f); m.Sheet(Looks.Sheet, (u, v) => at + new Vector3(Cos(u * Tau) * .055f * v, .052f - .02f * v * v, Sin(u * Tau) * .055f * v), 9, 2, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(.62f, .68f, .58f, 1)); }
    }, 1);
    // The bench in the middle of the village: nine for the winter, and higher than they the tenth, which is his.
    private static readonly House Bench = new("baskets-bench", (m, _, _) =>
    {
        foreach (float z in (float[])[-.18f, .18f]) m.Timber(Looks.Hinoki, new(-1.95f, .34f, z), new(1.95f, .34f, z), .34f, .05f, Vector3.UnitZ, new(.92f, .76f, .58f), .005f); foreach (float x in (float[])[-1.6f, 0, 1.6f]) m.Timber(Looks.Hinoki, new(x, .0f, 0), new(x, .32f, 0), .52f, .10f, Vector3.UnitZ, new(.7f, .56f, .43f), .006f);
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Timber(Looks.Hinoki, new(2.75f + x * .32f, 0, z * .30f), new(2.75f + x * .28f, .86f, z * .26f), .07f, .07f, null, new(1.1f, .92f, .70f), .004f); m.Box(Looks.Hinoki, new(.86f, .05f, .80f), Matrix4x4.CreateTranslation(2.75f, .88f, 0), new(1.15f, .95f, .72f), .005f);
        m.Sheet(Looks.Sheet, (u, v) => new(2.75f + (u - .5f) * .66f, .91f - .52f * Max(0, v * 1.2f - .2f), .30f + .115f * Min(1, v * 5) + .02f * Sin(u * 9) * v), 10, 8, Vector3.UnitZ, (u, v) => new(u * .6f, v * .6f), (_, _) => new(1.5f, 1.5f, 1.48f, 1));
    }, 3.4f),
        Staff = new("baskets-staff", (m, _, _) =>
        {
            m.Log(Looks.Bamboo, new(0, -.4f, 0), new(.03f, 2.05f, 0), .024f, .018f, default, new(1.0f, .86f, .6f), .02f, 8); foreach (int s in (int[])[-1, 1]) for (int row = 0; row < 2; row++) for (int k = 0; k < 5; k++) m.Flat(Looks.Sheet, new Vector3(.03f + s * (.02f + .12f * (k % 2)) - (s < 0 ? .22f : 0), 2.0f - row * .16f - k * .20f, (row == 0 ? .03f : -.03f) + .02f * k), new(.22f, 0, 0), new(0, -.215f, .02f), Vector3.UnitZ, new(1.5f, 1.5f, 1.48f));
        }, 2);
    private static readonly House Full = Fill("baskets-full", 1), Old = Fill("baskets-old", 0), Empty = Fill("baskets-empty", -1),
        Pear = new("baskets-pear", (m, _, _) =>
        {
            foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Timber(Looks.Hinoki, new(x * .21f, 0, z * .16f), new(x * .19f, .70f, z * .14f), .036f, .036f, null, new(1.1f, .9f, .68f), .003f); m.Box(Looks.Hinoki, new(.56f, .030f, .44f), Matrix4x4.CreateTranslation(0, .715f, 0), new(1.15f, .94f, .70f), .004f); m.Box(Looks.Sheet, new(.36f, .004f, .36f), Matrix4x4.CreateRotationY(PI / 4) * Matrix4x4.CreateTranslation(0, .733f, 0), new(1.5f, 1.5f, 1.48f), .001f);
            foreach (int side in (int[])[1, -1]) { int e = side; m.Sheet(Looks.Sheet, (u, v) => new((u - .5f) * (.40f - .10f * v), .738f - .30f * v, e * (.222f + .030f * Sin(u * 8 + 1) * v)), 10, 5, Vector3.UnitZ * e, (u, v) => new(u * .4f, v * .3f), (_, _) => new(1.5f, 1.5f, 1.48f, 1)); }
            // As large as two fists, yellow, with a leaf on its stalk. Beside it the knife, with the edge away from everybody.
            m.Turned(Looks.Fruit, new(-.05f, .735f, 0), [new(0, 0), new(.050f, .004f), new(.092f, .045f), new(.098f, .085f), new(.074f, .135f), new(.040f, .168f), new(.022f, .180f), new(0, .176f)], new(1.25f, .96f, .30f), 18); m.Tube(Looks.Hinoki, [new(-.05f, .91f, 0), new(-.042f, .945f, 0), new(-.022f, .972f, .004f)], _ => .0055f, new(.4f, .28f, .2f), 5);
            m.Sheet(Looks.Sheet, (u, v) => new Vector3(-.035f + .115f * u, .955f + .024f * Sin(u * PI) - .03f * u * u, (v - .5f) * .062f * Sin(PI * Min(1, .08f + u * .9f))), 8, 3, Vector3.UnitY, (u, v) => new(u * .1f, v * .06f), (_, _) => new(.32f, .62f, .16f, 1));
            m.Box(Looks.Steel, new(.026f, .005f, .15f), Matrix4x4.CreateTranslation(.17f, .738f, .045f), null, .002f); m.Log(Looks.Hinoki, new(.17f, .742f, -.03f), new(.17f, .742f, -.14f), .012f, .013f, default, new(.55f, .36f, .24f), .01f, 7);
        }, 1);

    public static IEnumerable<Action> Parts() { foreach (var thing in (House[])[Full, Old, Empty, Pear, Bench, Staff]) yield return () => { while (thing.Ahead()) { } }; }

    /// <summary>The bench, and later the pear, stands where the ways meet.</summary>
    private static Vector3 Middle => Yard.On(1.8f, 4.4f);
    /// <summary>Since the pear lies there Denzo stands beside it, so that nobody begins.</summary>
    public static (Vector3 Feet, Vector3 Ahead)? Guards(ProjectGame w) => Answers.How(w, "sarugami") == "settled" ? (Yard.On(.75f, 4.0f), Vector3.Normalize(new Vector3(1, 0, .55f))) : null;

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Tale.Quiet.Here(w) || !canvas.Sees(Yard.On(0, 0), 45, 150)) return; string how = Answers.How(w, "sarugami");
        var middle = Matrix4x4.CreateRotationY(.62f) * Matrix4x4.CreateTranslation(Middle); if (how == "settled") { if (canvas.Sees(Middle, 1, 90)) Pear.Draw(canvas, Matrix4x4.CreateScale(1.25f) * middle); return; }
        if (how == "" && Tale.Givers.Fears(w, "tokowa") != "sarugami") return; bool up = w.Hour is > 6 and < 17; var houses = Tokowa.Village; House What(int i) => how switch { "killed" => Old, "bound" when i % 2 == 0 && up => Empty, _ => Full };
        if (canvas.Sees(Middle, 4, 110))
        {
            Bench.Draw(canvas, middle); for (int i = 0; i < 5; i++) What(i).Draw(canvas, Matrix4x4.CreateScale(1.12f) * Matrix4x4.CreateRotationY(i * 2.1f) * Matrix4x4.CreateTranslation(-1.52f + .76f * i, .37f, .02f) * middle, copy: 20 + i);
            What(0).Draw(canvas, Matrix4x4.CreateScale(1.3f) * Matrix4x4.CreateTranslation(2.75f, .905f, 0) * middle, copy: 29); Staff.Draw(canvas, Matrix4x4.CreateRotationZ(.02f * Sin(canvas.Time * 1.1f)) * Matrix4x4.CreateTranslation(2.75f, 1.05f, -.30f) * middle, moves: true);
        }
        for (int i = 0; i < houses.Length; i++)
        {
            var h = houses[i]; float x = (Array.IndexOf(h.House.Front, Opening.Door) + .5f) * Townhouse.Ken - h.House.X; var at = Ground.On(h.At.On(x - 1.12f, 0, h.House.Z + 1.0f)); if (!canvas.Sees(at, 1, 80)) continue;
            // What was carried up in the morning is empty until it comes back in the evening.
            What(i).Draw(canvas, Matrix4x4.CreateRotationY(h.At.Turn + .3f * (Maker.Dice(i, 6303) - .5f)) * Matrix4x4.CreateTranslation(at), copy: i);
        }
    }
}
