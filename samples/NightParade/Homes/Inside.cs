using System.Numerics;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>What is under the roof of the miller. The family sleeps round the hearth since the thing in the pond has bowed to the girl.</summary>
internal static partial class Farmhouse
{
    public static readonly House Made = new("farmhouse", (shell, fine, inside) => { Hounds.Few.Steps(shell, fine, inside); Shell(shell, fine); Rafters(shell, inside, Roof, X, Z); Around(fine); Frame(inside); Kitchen(inside); Hearth(inside); Chambers(inside); Lived(inside); }, 9) { Plain = 12 };

    /// <summary>The middle of the hearth, on the floor boards, and half its width.</summary>
    public static readonly Vector3 Fire = new(.95f, Raised, .25f);
    private const float Pit = .46f, Ceiling = 3.02f;

    /// <summary>What one bumps into and stands on.</summary>
    public static void Solids(Plan plan)
    {
        var h = Homestead.Mill; void Box(float x0, float x1, float z0, float z1, float low, float high) => h.Solid(plan, (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, low, high);
        const float t = .09f;
        // The floors: earth, boards, veranda, and the stone to step up.
        Box(-X, X, -Z, Z, -.4f, .11f); Box(Step, X, -Z, Z, -.4f, Raised); Box(Step - .1f, X + .12f, Z, Z + .95f, -.4f, Raised - .02f); Box(-.42f, .72f, Z + 1.02f, Z + 1.58f, -.4f, .26f); Box(Step - .46f, Step, -1.5f, 1.5f, -.4f, .29f);
        // The beaten earth round the house, higher than the yard. Nobody stands in it up to the knees.
        Box(-7.2f, 7.2f, -5.0f, 5.12f, -.9f, .09f); Box(-7.55f, 7.55f, -5.35f, 5.48f, -.9f, -.20f);
        // The walls, with the great door and the first paper door open.
        Box(-X - t, X + t, -Z - t, -Z + t, 0, Plate); Box(-X - t, -X + t, -Z, Z, 0, Plate); Box(X - t, X + t, -Z, Z, 0, Plate);
        Box(-X, -X + Ken, Z - t, Z + t, 0, Plate); Box(-X + 2 * Ken, Step + t, Z - t, Z + t, 0, Plate); Box(Step + .98f, X, Z - t, Z + t, Raised, Plate);
        Box(Rooms - t, Rooms + t, .92f, Z - .05f, Raised, Plate); Box(Rooms - t, Rooms + t, -Z, -1.75f, Raised, Plate); Box(Rooms - t, Rooms + t, -.12f, .10f, Raised, Plate); Box(Rooms, X - 1.0f, -.06f, .06f, Raised, Plate);
        Box(Step - .17f, Step + .17f, -.17f, .17f, 0, Plate); Box(Fire.X - Pit, Fire.X + Pit, Fire.Z - Pit, Fire.Z + Pit, Raised, Raised + .5f);
        // Stoves, jar, bales, chest.
        Box(3.76f, 4.80f, 2.66f, 3.06f, Raised, Raised + .34f); Box(Rooms, Rooms + .36f, 1.34f, 3.4f, Raised, Raised + 1.36f);
        Box(-5.75f, -3.55f, -3.4f, -2.50f, 0, .85f); Box(-3.35f, -2.75f, -3.4f, -2.8f, 0, .8f); Box(-X, -5.35f, 1.35f, 3.3f, 0, 1.1f); Box(-.1f, 1.2f, -3.5f, -3.0f, Raised, Raised + 1.0f); Box(-3.05f, -2.45f, 1.55f, 2.15f, 0, .55f); Box(-2.65f, -.95f, Z + .1f, Z + .62f, 0, 1.1f);
    }

    /// <summary>The same rooms as boxes, for the light that bounces. Paper stands as slats: it lets a part of the light through and throws the rest back.</summary>
    public static IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Walls()
    {
        Vector3 clay = new(.24f, .16f, .09f), wood = new(.13f, .08f, .05f), floor = new(.20f, .125f, .08f), earth = new(.11f, .085f, .06f), straw = new(.055f, .040f, .028f), paper = new(.72f, .66f, .54f), mats = new(.34f, .30f, .16f);
        (Vector3, Vector3, float, Vector3) Box(float x0, float x1, float y0, float y1, float z0, float z1, Vector3 c) => (new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new(x1 - x0, y1 - y0, z1 - z0), 0, c); const float t = .08f;
        yield return Box(-24, 24, -.5f, .03f, -24, 24, earth); yield return Box(Step, Rooms, .1f, Raised, -Z, Z, floor); yield return Box(Rooms, X, .1f, Raised, -Z, Z, mats); yield return Box(Step, X, .1f, Raised - .02f, Z, Z + .95f, floor);
        yield return Box(-X, X, 0, Plate, -Z - t, -Z + t, clay); yield return Box(X - t, X + t, 0, Plate, -Z, Z, clay); yield return Box(-X - t, -X + t, 0, 1.25f, -Z, Z, clay); yield return Box(-X - t, -X + t, 2.05f, Plate, -Z, Z, clay); yield return Box(-X - t, -X + t, 1.25f, 2.05f, -.1f, Z, clay); yield return Box(-X - t, -X + t, 1.25f, 2.05f, -Z, -1.9f, clay);
        yield return Box(-X, -X + Ken, 0, Plate, Z - t, Z + t, wood); yield return Box(-X + 2 * Ken, Step, 0, Plate, Z - t, Z + t, clay); yield return Box(-X, X, Lintel, Plate, Z - t, Z + t, clay);
        for (float x = Step + .95f; x < X - .1f; x += .45f) yield return Box(x, x + .31f, Raised, Lintel, Z - .03f, Z + .03f, paper);
        yield return Box(Rooms - .05f, Rooms + .05f, Lintel, 3.8f, -Z, Z, clay); yield return Box(Rooms - .05f, Rooms + .05f, Raised, Lintel, .92f, Z, paper); yield return Box(Rooms - .05f, Rooms + .05f, Raised, Lintel, -Z, -1.75f, wood); yield return Box(Rooms, X - 1, Raised, Ceiling, -.05f, .05f, paper); yield return Box(Rooms, X, Ceiling, Ceiling + .05f, -Z, Z, wood);
        float rise = Roof.Ridge - Roof.Eave, run = Roof.Deep, slope = Sqrt(rise * rise + run * run), pitch = Atan2(rise, run); foreach (int s in (int[])[-1, 1]) yield return (new(0, (Roof.Ridge + Roof.Eave) / 2 - .1f, s * run / 2), new(Roof.Long * 2 - 1.5f, .3f, slope), s * pitch, straw); foreach (int s in (int[])[-1, 1]) yield return Box(s * Roof.Top - .2f, s * Roof.Top + .2f, Plate + .6f, Roof.Ridge, -2.4f, 2.4f, straw); foreach (int s in (int[])[-1, 1]) yield return Box(s * 6 - 1.4f, s * 6 + 1.4f, Plate + .5f, Plate + .8f, -Z, Z, straw);
        foreach (var (x, z) in ((float, float)[])[(Step, 0), (Rooms, 0)]) yield return Box(x - .16f, x + .16f, 0, 3.6f, z - .16f, z + .16f, wood); yield return Box(-5.7f, -3.6f, 0, .72f, -3.4f, -2.55f, clay); yield return Box(-X, -5.4f, 0, 1.1f, 1.4f, 3.2f, mats);
    }

    // ---------------------------------------------------------------- the frame

    private static void Frame(Maker m)
    {
        // The pillar of the house: the thickest tree the grandfather could find, rubbed bright by every shoulder that passed.
        m.Stone(Looks.Field, new(Step, .06f, 0), new(.62f, .26f, .60f), 1, .7f); m.Timber(Looks.Pillar, new(Step, .14f, 0), new(Step, 4.05f, 0), .32f, .31f, Vector3.UnitX, null, .005f, default, .03f);
        foreach (var (x, z) in ((float, float)[])[(Rooms, 0), (Step, -Ken), (Rooms, Ken), (Rooms, -Ken)]) m.Timber(Looks.Smoked, new(x, x < 0 ? .1f : .3f, z), new(x, 3.6f, z), .15f, .15f, Vector3.UnitX, null, .004f, default, .012f);
        // Beams that grew bent, laid so that their backs carry.
        m.Log(Looks.Smoked, new(-X - .1f, 3.52f, .02f), new(X + .1f, 3.50f, -.02f), .20f, .165f, new(0, .42f, 0), null, .07f, 16);
        for (int i = 0; i < 7; i++) { float x = -X + i * Ken + (i == 0 ? .08f : 0); if (i is 0) continue; float thick = .135f + .035f * Maker.Dice(i, 161); m.Log(Looks.Smoked, new(x, Plate + .20f, -Z - .22f), new(x, Plate + .20f, Z + .22f), thick, thick * .84f, new(.06f * (Maker.Dice(i, 162) - .5f), .30f + .16f * Maker.Dice(i, 163), 0), null, .08f, 14); }
        foreach (int z in (int[])[-1, 1])
        {
            float y = Roof.Under(0, 1.85f) - .24f; m.Log(Looks.Smoked, new(-Roof.Top + .1f, y, z * 1.85f), new(Roof.Top - .1f, y, z * 1.85f), .085f, .07f, new(0, -.03f, 0), null, .06f, 10);
            for (int i = 1; i < 7; i++) { float x = -X + i * Ken; m.Timber(Looks.Smoked, new(x, Plate + .44f, z * 1.85f), new(x, y - .05f, z * 1.85f), .11f, .10f, Vector3.UnitX, null, .006f); m.Lash(Looks.Rope, new(x, y, z * 1.85f), Vector3.UnitX, .084f, .018f, 2, false); }
        }
        for (int i = 1; i < 7; i++) { float x = -X + i * Ken; m.Log(Looks.Smoked, new(x + .06f, Roof.Under(0, 1.1f) - .20f, -1.25f), new(x + .06f, Roof.Under(0, 1.1f) - .20f, 1.25f), .055f, .05f, default, null, .06f, 9); }
        m.Log(Looks.Smoked, new(-Roof.Top + .1f, Roof.Under(0, 0) - .25f, 0), new(Roof.Top - .1f, Roof.Under(0, 0) - .25f, 0), .09f, .075f, default, null, .05f, 10);

        // Boards of the great room run from front to back. The hearth is cut into them.
        int n = 12; float wide = (Rooms - Step) / n;
        for (int i = 0; i < n; i++)
        {
            float x = Step + wide * (i + .5f), y = Raised - .018f - .0015f * Maker.Dice(i, 164); var tone = new Vector3(1.35f, 1.25f, 1.15f) * (.8f + .35f * Maker.Dice(i, 165)); void Board(float a, float b) => m.Timber(Looks.Floor, new(x, y, a), new(x, y, b), wide - .0025f, .034f, Vector3.UnitX, tone, .0010f, default, .003f);
            bool cut = Abs(x - Fire.X) < Pit + .02f; float seam = cut ? 0 : -1.5f + 3 * Maker.Dice(i, 166); if (cut) { Board(-Z + .06f, Fire.Z - Pit + .02f); Board(Fire.Z + Pit - .02f, Z - .06f); } else { Board(-Z + .06f, seam); Board(seam + .002f, Z - .06f); }
        }
        m.Sheet(Looks.Dark, (u, v) => new(float.Lerp(Step, X, u), .30f, float.Lerp(-Z, Z, v)), 1, 1, Vector3.UnitY, (u, v) => new(u, v));
        // The edge where one sits down to take off the sandals, and a low step before it.
        m.Timber(Looks.Pillar, new(Step - .02f, Raised - .10f, -Z + .08f), new(Step - .02f, Raised - .10f, Z - .08f), .15f, .20f, Vector3.UnitX, null, .003f, default, .02f); m.Flat(Looks.Doma, new(Step + .02f, .05f, -Z), new(0, 0, Z * 2), new(0, .30f, 0), -Vector3.UnitX, new(.5f, .45f, .4f), 8, 2, .01f);
        for (int i = 0; i < 2; i++) m.Timber(Looks.Floor, new(Step - .17f - i * .205f, .27f - .002f * i, -1.5f), new(Step - .17f - i * .205f, .27f, 1.48f), .20f, .036f, Vector3.UnitX, new(1.6f, 1.5f, 1.35f), .002f); foreach (float z in (float[])[-1.3f, 0, 1.3f]) m.Timber(Looks.Smoked, new(Step - .45f, .17f, z), new(Step - .10f, .17f, z), .09f, .16f, Vector3.UnitZ, null, .002f);

        // The rooms: walls above the doors, and a ceiling of thin boards on slats.
        void Wall(Vector3 a, Vector3 along, Vector3 out_, float low, float high) { foreach (int s in (int[])[-1, 1]) m.Flat(Looks.Sooty, a + new Vector3(0, low, 0) + out_ * .03f * s, along, new(0, high - low, 0), out_ * s, s > 0 ? null : new(1.5f, 1.5f, 1.5f), 8, 4, .006f); }
        Wall(new(Rooms, 0, -Z), new(0, 0, 2 * Z), -Vector3.UnitX, Lintel + .08f, 3.75f); Wall(new(Rooms, 0, 0), new(X - Rooms, 0, 0), Vector3.UnitZ, Lintel + .08f, Ceiling);
        m.Timber(Looks.Smoked, new(Rooms, Lintel + .03f, -Z), new(Rooms, Lintel + .03f, Z), .13f, .11f, Vector3.UnitX, null, .002f); m.Timber(Looks.Smoked, new(Rooms, Lintel + .03f, 0), new(X, Lintel + .03f, 0), .12f, .10f, Vector3.UnitZ, null, .002f); m.Timber(Looks.Floor, new(Rooms, Raised - .022f, -Z), new(Rooms, Raised - .022f, Z), .14f, .05f, Vector3.UnitX, null, .001f); m.Timber(Looks.Floor, new(Rooms, Raised - .022f, 0), new(X, Raised - .022f, 0), .12f, .05f, Vector3.UnitZ, null, .001f);
        foreach (int side in (int[])[-1, 1]) { for (int i = 0; i < 12; i++) m.Timber(Looks.Hinoki, new(Rooms + .15f + i * .30f, Ceiling, side * .04f), new(Rooms + .15f + i * .30f, Ceiling, side * (Z - .05f)), .305f, .010f, Vector3.UnitX, new Vector3(.62f, .55f, .48f) * (.85f + .3f * Maker.Dice(i + side, 167)), .001f); for (int i = 1; i < 8; i++) m.Timber(Looks.Smoked, new(Rooms, Ceiling - .018f, side * i * .45f), new(X, Ceiling - .018f, side * i * .45f), .026f, .026f, Vector3.UnitY, null, .0008f); }
    }

    // ---------------------------------------------------------------- the kitchen

    private static void Kitchen(Maker m)
    {
        // The stove: a long loaf of clay with two mouths, black above them.
        const float x0 = -5.7f, x1 = -3.62f, zb = -3.38f, zf = -2.55f, top = .72f; float[] mouths = [-5.2f, -4.18f];
        float Mouth(float x, float y) { float d = 9; foreach (float q in mouths) d = Min(d, Sqrt(Pow((x - q) / .19f, 2) + Pow(Max(0, y - .20f) / .23f, 2))); return y < .06f ? 9 : d; }
        m.Sheet(Looks.Stove, (u, v) =>
        {
            // Up the front, over the top, and down behind.
            float x = float.Lerp(x0, x1, u), end = Pow(Abs(u * 2 - 1), 10), y, z; if (v < .45f) { float t = v / .45f; y = .08f + t * (top - .10f - .08f); z = zf - .05f * t; } else if (v < .55f) { float a = (v - .45f) / .10f * PI / 2; y = top - .10f + .10f * Sin(a); z = zf - .05f - .10f * (1 - Cos(a)); } else { float t = (v - .55f) / .45f; y = top + .02f * Sin(t * 3); z = float.Lerp(zf - .15f, zb, t); }
            y -= end * .14f * (y / top); z -= end * .10f; if (v < .47f && Mouth(x, y) < 1) z -= .30f; return new(x + .015f * Maker.Wave(y * 5, z * 5, 171), y + .014f * Maker.Wave(x * 4, z * 4, 172), z + .016f * Maker.Wave(x * 3, y * 4, 173));
        }, 110, 44, new(0, .5f, 1), (u, v) => new(u * 2.1f, v * 1.6f), (u, v) => { float x = float.Lerp(x0, x1, u), y = v < .45f ? .08f + v / .45f * .54f : .72f, d = Mouth(x, y), soot = v < .47f ? Math.Clamp(1.7f - d, 0, 1) * (d < 1 ? 1 : y > .2f ? .9f : .4f) : 0; return new(Vector3.Lerp(new(1, .95f, .88f), new(.05f, .04f, .035f), soot), 1); });
        foreach (int s in (int[])[-1, 1]) { float x = s < 0 ? x0 : x1; m.Flat(Looks.Stove, new(x, .06f, zb), new(0, 0, zf - zb - .1f), new(0, .60f, 0), new(s, 0, 0), null, 6, 5, .02f); }
        foreach (float x in mouths) { m.Sheet(Looks.Dark, (u, v) => new(x + (u - .5f) * .44f, .06f + v * .42f, zf - .33f), 1, 1, Vector3.UnitZ, (u, v) => new(u, v)); m.Sheet(Looks.Ash, (u, v) => new(x + (u - .5f) * .34f, .085f + .05f * (1 - v) * (1 - Abs(u * 2 - 1)), zf - .32f + v * .46f), 12, 10, Vector3.UnitY, (u, v) => new(u * .4f, v * .5f)); }
        Put(m, new(mouths[0], top + .015f, -2.98f), .2f, q => Kettle(q, .235f)); Put(m, new(mouths[1], top + .015f, -2.98f), 1.1f, q => Kettle(q, .19f, false)); for (int i = 0; i < 3; i++) m.Log(Looks.Cedar, new(mouths[0] - .06f + i * .06f, .10f, -2.80f), new(mouths[0] - .12f + i * .10f, .13f + i % 2 * .03f, -2.10f - .1f * i), .022f, .018f, default, new(.5f, .4f, .32f), .1f, 7);
        Put(m, new(-5.05f, .10f, -1.95f), .1f, q => Firewood(q, .62f, .34f, .42f)); Put(m, new(-3.05f, .10f, -3.08f), 0, q => Jar(q, .72f)); Put(m, new(-2.38f, .10f, -3.05f), .4f, q => Tub(q, .19f, .24f, true, .62f)); Put(m, new(-1.85f, .10f, -2.85f), 1.2f, q => Tub(q, .25f, .20f));
        // Shelves with what the family eats from.
        foreach (float y in (float[])[1.18f, 1.52f, 1.86f]) { m.Timber(Looks.Smoked, new(-X + .19f, y, .10f), new(-X + .19f, y, 1.30f), .28f, .024f, Vector3.UnitX, null, .002f); foreach (float z in (float[])[.25f, 1.15f]) m.Timber(Looks.Smoked, new(-X + .02f, y - .17f, z), new(-X + .28f, y - .012f, z), .035f, .03f, Vector3.UnitZ, null, .001f); }
        for (int i = 0; i < 9; i++) { float z = .19f + i * .127f, y = i % 2 == 0 ? 1.532f : 1.192f; int stack = 1 + (int)(4 * Maker.Dice(i, 181)); for (int k = 0; k < stack; k++) { int kk = k; Put(m, new(-X + .19f + .02f * Maker.Dice(i * 5 + k, 182), y + k * .021f, z), i + k, q => Bowl(q, i % 3 == 0 ? Looks.Red : i % 3 == 1 ? Looks.Bowl : Looks.Celadon, .062f - .002f * kk, .055f)); } }
        for (int i = 0; i < 4; i++) { float s = .17f + .09f * Maker.Dice(i, 183); Put(m, new(-X + .19f, 1.872f, .24f + i * .30f), i, q => Jar(q, s, false)); }
        // Seven bales are left of last year's rice. The miller sits on them in the evening.
        for (int row = 0; row < 3; row++) for (int k = 0; k < 3 - row; k++) { int kk = k, rr = row; Put(m, new(-5.86f + .02f * Maker.Dice(k + row * 3, 184), .09f + row * .375f, 1.62f + row * .24f + k * .50f), .04f * (Maker.Dice(kk + rr * 5, 185) - .5f), Bale); } Put(m, new(-4.75f, .09f, 3.05f), .5f, Bale);
        Put(m, new(-2.75f, .10f, 1.85f), .7f, Mortar); m.Sheet(Looks.Mat, (u, v) => { float x = -3.95f + u * 1.35f, z = -.75f + v * .95f; return new(x + .03f * v, .118f + .008f * Maker.Wave(x * 4, z * 4, 186) + (u > .93f ? (u - .93f) * .5f : 0), z + .04f * u); }, 30, 20, Vector3.UnitY, (u, v) => new(u * 1.35f, v * .95f)); Put(m, new(-3.35f, .125f, -.30f), .4f, Quern); Put(m, new(-2.85f, .125f, -.62f), 0, q => Basket(q, .17f, .10f));
        // Hats, capes, rope and a broom, each on its peg by the great door.
        Put(m, new(-1.75f, 1.05f, Z - .14f), PI, Cape); Put(m, new(-1.30f, 1.78f, Z - .06f), PI, Hat); Put(m, new(-2.20f, 1.90f, Z - .06f), PI, Hat); for (int i = 0; i < 3; i++) { float x = -2.45f; for (int k = 0; k < 3; k++) { var ring = new Vector3[25]; for (int j = 0; j <= 24; j++) { float a = j * Tau / 24; ring[j] = new(x + (.10f + .01f * k) * Sin(a) + .02f * i, 1.35f + (.17f + .012f * k) * Cos(a) - .02f * k, Z - .09f - .012f * k - .015f * i); } if (i == 0) m.Tube(Looks.Rope, ring, _ => .007f, null, 6, null, 0, false, .05f); } } Put(m, new(-2.58f, .10f, Z - .24f), .3f, Broom, .10f);
        // Before the back door: gourds, a sickle and paper on a cord. Whatever comes from the water does not like iron and gourds.
        float dx = -X + 1.5f * Ken + Ken * 0, dz = -Z + .10f; float left = X - 6 * Ken, right = left + Ken; m.Cord(Looks.Straw, .013f, new Vector3(left + .05f, 2.12f, dz), new Vector3((left + right) / 2, 1.96f, dz + .02f), new Vector3(right - .05f, 2.14f, dz)); for (int i = 0; i < 4; i++) Put(m, new(left + .30f + i * .40f, 2.02f - .035f * Sin(i * 1.05f), dz + .02f), 0, q => Strip(q, .13f)); _ = dx;
        for (int i = 0; i < 3; i++) Put(m, new(right + .15f + i * .17f, 2.18f - .12f * i, dz - .02f), i, q => Gourd(q, .10f - .012f * i)); Put(m, new((left + right) / 2 - .05f, 1.50f, dz - .02f), 0, Sickle, 0, 1.3f);
    }

    // ---------------------------------------------------------------- the great room

    /// <summary>A square hearth in the boards, with embers, a hook that slides, and a kettle.</summary>
    /// <param name="rise">How high above the floor the beam is on which the hook hangs, and where that beam runs if not over the fire.</param>
    internal static void Pithole(Maker m, Vector3 f, float rise, float? beam = null)
    {
        float high = rise - .20f;
        const float r = Pit; for (int k = 0; k < 4; k++) { float a = k * PI / 2; var o = new Vector3(Cos(a), 0, Sin(a)); var s = new Vector3(-Sin(a), 0, Cos(a)); m.Timber(Looks.Pillar, f + o * (r - .055f) - s * (r - (k % 2) * .11f) + new Vector3(0, .002f, 0), f + o * (r - .055f) + s * (r - (k % 2) * .11f) + new Vector3(0, .002f, 0), .11f, .075f, o, new(1.2f, 1.15f, 1.1f), .001f, default, .008f); m.Flat(Looks.Stove, f + o * (r - .11f) - s * r + new Vector3(0, -.30f, 0), s * r * 2, new(0, .28f, 0), -o, new(.5f, .46f, .42f), 6, 3, .008f); }
        m.Sheet(Looks.Ash, (u, v) => { float x = (u - .5f) * (r - .10f) * 2, z = (v - .5f) * (r - .10f) * 2, d = Sqrt(x * x + z * z); return f + new Vector3(x, -.13f + .055f * Exp(-Pow((d - .20f) / .09f, 2)) - .02f * Exp(-d * d * 60) + .006f * Sin(d * 75) * Math.Clamp((d - .2f) * 8, 0, 1) + .007f * Maker.Wave(x * 14, z * 14, 191), z); }, 40, 40, Vector3.UnitY, (u, v) => new(u * .7f, v * .7f));
        for (int i = 0; i < 22; i++) { float a = Maker.Dice(i, 192) * Tau, d = .13f * Sqrt(Maker.Dice(i, 193)); bool hot = i % 2 == 0; var p = f + new Vector3(d * Cos(a), -.115f + .035f * Maker.Dice(i, 194), d * Sin(a)); var way = new Vector3(Cos(a * 3), .35f * Maker.Dice(i, 195), Sin(a * 3)); m.Tube(hot ? Looks.Ember : Looks.Coal, [p - way * .035f, p, p + way * .035f], _ => .012f + .007f * Maker.Dice(i, 196), null, 7, (t, turn) => 1 + .22f * Maker.Wave(turn * 2, t * 4 + i, 197), 0, true); }
        for (int i = 0; i < 4; i++) { float a = i * PI / 2 + .5f; var d = new Vector3(Cos(a), 0, Sin(a)); m.Log(Looks.Cedar, f + d * .07f + new Vector3(0, -.07f, 0), f + d * .34f + new Vector3(0, -.075f, 0), .024f, .030f, default, new(.5f, .4f, .32f), .1f, 8); }
        // The hook that slides: a cane, an iron rod in it, and a fish of wood that holds both. It is black as tar.
        var top = f + new Vector3(0, high, 0); m.Cord(Looks.Rope, .010f, new Vector3(f.X, f.Y + high + .20f, f.Z), new Vector3(f.X, f.Y + high - .15f, f.Z), top); m.Lash(Looks.Rope, new(f.X, f.Y + high + .13f, beam ?? f.Z), Vector3.UnitX, .19f, .011f, 5); m.Bamboo(Looks.Cane, top, f + new Vector3(0, 1.05f, 0), .026f, new(.6f, .55f, .5f)); m.Tube(Looks.Iron, [f + new Vector3(0, 1.1f, 0), f + new Vector3(0, .62f, 0), f + new Vector3(.012f, .555f, 0), f + new Vector3(.034f, .545f, 0), f + new Vector3(.045f, .575f, 0)], _ => .0075f, null, 8, null, 0, true);
        m.Sheet(Looks.Pillar, (u, v) => { float x = (u - .52f) * .42f, a = v * Tau, body = .058f * Pow(Max(0, Sin(PI * Pow(u, .72f))), .7f) + (u > .86f ? (u - .86f) * .34f : 0) + .004f; return f + new Vector3(x, .92f + .035f * Sin(u * 4) + body * Cos(a), body * (u > .86f ? .22f : .44f) * Sin(a)); }, 40, 16, Vector3.UnitY, (u, v) => new(u * .4f, v * .2f), (u, v) => new(1.1f, 1, .9f, .7f + .3f * Abs(Sin(u * 50 + Sin(v * Tau) * 2))), (u, v, n) => { float a = v * Tau; return Vector3.Dot(n, new(0, Cos(a), Sin(a))) < 0 ? -n : n; });
        Put(m, f + new Vector3(.034f, .345f, 0), .5f, TeaKettle);
    }
    /// <summary>A shelf for the god of a house: a small shrine, a cord of straw with paper, and two flasks.</summary>
    internal static void Altar(Maker q)
    {
        q.Timber(Looks.Hinoki, new(-.55f, 0, 0), new(.55f, 0, 0), .34f, .024f, Vector3.UnitZ, null, .001f); foreach (float x in (float[])[-.45f, .45f]) q.Timber(Looks.Hinoki, new(x, -.20f, -.15f), new(x, -.015f, .12f), .03f, .03f, Vector3.UnitX, null, .001f);
        q.Box(Looks.Hinoki, new(.26f, .20f, .15f), new Vector3(0, .125f, -.03f)); q.Box(Looks.Dark, new(.10f, .13f, .01f), new Vector3(0, .115f, .045f)); foreach (int s in (int[])[-1, 1]) { q.Timber(Looks.Hinoki, new(s * .10f, .015f, .06f), new(s * .10f, .225f, .06f), .012f, .012f, null, null, .0004f); q.Timber(Looks.Cedar, new(-.19f, .300f, .002f + s * .004f), new(-.19f + .38f, .300f, .002f + s * .004f), .02f, .02f, null, null, .0004f); q.Flat(Looks.Cedar, new(-.18f, .305f, 0), new(.36f, 0, 0), new(0, -.09f, s * .14f), new(0, 1, s * .5f), null, 2, 2); }
        q.Cord(Looks.Straw, .014f, new Vector3(-.5f, .44f, .10f), new Vector3(0, .37f, .13f), new Vector3(.5f, .44f, .10f)); for (int i = 0; i < 4; i++) Put(q, new(-.33f + i * .20f, .38f, .13f), 0, k => Strip(k, .10f)); foreach (float x in (float[])[-.30f, .30f]) q.Turned(Looks.Bowl, new(x, .012f, .06f), [new(0, 0), new(.022f, 0), new(.034f, .03f), new(.030f, .06f), new(.012f, .085f), new(.014f, .105f), new(.010f, .105f), new(.008f, .08f)], null, 20);
    }

    private static void Hearth(Maker m)
    {
        var f = Fire; Pithole(m, f, 3.55f, 0);
        // Three have eaten. The small tray has not been touched.
        Put(m, new(f.X - .80f, Raised, f.Z + .1f), .1f, Seat); Put(m, new(f.X + .85f, Raised, f.Z - .15f), .9f, Seat); Put(m, new(f.X + .05f, Raised, f.Z - .85f), 2, Seat); Put(m, new(f.X - .1f, Raised, f.Z + .92f), 2, Seat, 0, 0, .74f); Put(m, new(f.X - 1.02f, Raised, f.Z + .60f), 1.2f, q => Tray(q, false)); Put(m, new(f.X + .98f, Raised, f.Z + .52f), -1.4f, q => Tray(q, false)); Put(m, new(f.X + .36f, Raised, f.Z + .92f), .15f, q => { Tray(q, true); q.Turned(Looks.Bowl, new(-.062f, .150f, .055f), [new(0, .030f), new(.030f, .024f), new(.045f, .006f), new(.046f, 0)], new(1.2f, 1.2f, 1.18f), 20); });
        Put(m, new(.55f, Raised, -Z + .33f), 0, q => Chest(q, 1.25f, .98f, .44f)); Put(m, new(.12f, Raised + .98f, -Z + .33f), .3f, q => Jar(q, .17f, false)); Put(m, new(2.30f, Raised, -.62f), .2f, Lamp); Put(m, new(.98f, Raised + .985f, -Z + .33f), 0, q => { for (int i = 0; i < 4; i++) q.Box(Looks.Sheet, new(.20f, .012f, .27f), Matrix4x4.CreateRotationY(.12f * (Maker.Dice(i, 198) - .5f)) * Matrix4x4.CreateTranslation(0, .007f + i * .0125f, 0), i == 3 ? new(.22f, .27f, .42f) : null, .002f); });
        // The shelf of the house's own god, high on the wall, with a cord, paper and a little sake.
        Put(m, new(1.95f, 2.42f, -Z + .22f), 0, Altar);
        // Sandals: a man's, a woman's, and one that is as long as a finger. The other is missing.
        foreach (float d in (float[])[0, .11f]) { Put(m, new(Step - .28f, .302f, .55f + d), PI + .06f - d, q => Sandal(q, .25f)); Put(m, new(Step - .30f, .302f, .95f + d * .9f), PI - .05f + d, q => Sandal(q, .22f)); } Put(m, new(Step - .27f, .302f, 1.25f), PI + .5f, q => Sandal(q, .145f));
    }

    // ---------------------------------------------------------------- the rooms with mats

    private static void Chambers(Maker m)
    {
        void Mat(float x, float z, bool along, float worn) { float w = along ? 1.8f : .9f, d = along ? .9f : 1.8f; Vector3 c = new(x + w / 2, Raised - .004f, z + d / 2); m.Sheet(Looks.Tatami, (u, v) => c + new Vector3((u - .5f) * (w - .004f), -.003f * Pow(Max(Abs(u - .5f), Abs(v - .5f)) * 2, 12), (v - .5f) * (d - .004f)), 8, 8, Vector3.UnitY, (u, v) => along ? new(v * d + x, u * w + z) : new(u * w + x, v * d + z), (_, _) => new(new Vector3(1, .97f, .9f) * worn, 1)); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Border, along ? new(w - .004f, .010f, .030f) : new(.030f, .010f, d - .004f), c + (along ? new Vector3(0, -.0035f, s * (d / 2 - .017f)) : new(s * (w / 2 - .017f), -.0035f, 0)), null, .002f); }
        void Room(float z0, uint seed) { float W(int i) => .84f + .22f * Maker.Dice(i, seed); Mat(Rooms, z0, true, W(0)); Mat(Rooms + 1.8f, z0, true, W(1)); Mat(Rooms, z0 + .9f, false, W(2)); Mat(Rooms + .9f, z0 + .9f, true, W(3)); Mat(Rooms + .9f, z0 + 1.8f, true, W(4)); Mat(Rooms + 2.7f, z0 + .9f, false, W(5)); Mat(Rooms, z0 + 2.7f, true, W(6)); Mat(Rooms + 1.8f, z0 + 2.7f, true, W(7)); } Room(0, 201); Room(-Z, 202);
        // Sliding doors of thick paper between the great room, the guest room and the room where they sleep.
        void Panel(Vector3 a, Vector3 along, Vector3 out_, bool wood) { float wide = .90f, high = Lintel - Raised - .04f; var up = Vector3.UnitY; foreach (float x in (float[])[.014f, wide - .014f]) m.Timber(Looks.Black, a + along * x, a + along * x + up * high, .028f, .030f, along, null, .0004f); foreach (float y in (float[])[.02f, high - .02f]) m.Timber(Looks.Black, a + along * .02f + up * y, a + along * (wide - .02f) + up * y, .035f, .030f, up, null, .0004f); foreach (int s in (int[])[-1, 1]) { if (wood) for (int i = 0; i < 3; i++) m.Timber(Looks.Floor, a + along * (.16f + i * .29f) + up * .03f + out_ * s * .006f, a + along * (.16f + i * .29f) + up * (high - .03f) + out_ * s * .006f, .29f, .010f, along, new(.8f, .7f, .6f), .001f); else { m.Flat(Looks.Sheet, a + along * .02f + up * .03f + out_ * s * .010f, along * (wide - .04f), up * (high - .06f), out_ * s, new(.86f, .80f, .68f), 3, 6, .001f); Reeds(m, a + along * .45f + up * .03f + out_ * s * .0116f, along, out_ * s, (int)(a.X * 13 + a.Z * 29)); } var knob = a + along * (wide - .09f) + up * .80f + out_ * s * .014f; m.Turned(Looks.Iron, knob, [new(0, .0005f), new(.020f, .0005f), new(.025f, .003f), new(.027f, 0)], null, 18, Turn(Vector3.UnitY, out_ * s)); } }
        for (int i = 0; i < 4; i++) { float z = .02f + i * .885f; if (i == 0) z += .84f; Panel(new(Rooms + (i % 2 == 0 ? .022f : -.018f), Raised + .005f, z), Vector3.UnitZ, -Vector3.UnitX, false); Panel(new(Rooms + (i % 2 == 0 ? .022f : -.018f), Raised + .005f, -.02f - (i is 0 or 1 ? 1.77f + (i == 0 ? .05f : 0) : i * .885f)), -Vector3.UnitZ, -Vector3.UnitX, true); float x = X - .06f - i * .885f; if (i == 0) x -= .82f; Panel(new(x, Raised + .005f, i % 2 == 0 ? .018f : -.018f), -Vector3.UnitX, Vector3.UnitZ, false); }
        // The alcove: a picture of a carp that climbs a waterfall, and grass from the field in a jar.
        float ax = X - .52f; m.Timber(Looks.Black, new(ax, Raised + .05f, .95f), new(ax, Raised + .05f, 3.45f), .05f, .11f, Vector3.UnitX, null, .0006f); m.Timber(Looks.Floor, new(ax + .25f, Raised + .085f, .95f), new(ax + .25f, Raised + .085f, 3.45f), .48f, .03f, Vector3.UnitX, null, .001f); m.Log(Looks.Clean, new(ax, Raised, .93f), new(ax, Ceiling, .93f), .055f, .05f, new(.03f, 0, .02f), new(.8f, .62f, .45f), .06f, 14); m.Flat(Looks.Lime, new(ax, Lintel + .05f, .95f), new(0, 0, 2.5f), new(0, Ceiling - Lintel - .05f, 0), -Vector3.UnitX, new(.75f, .7f, .6f), 6, 3, .004f); m.Timber(Looks.Smoked, new(ax, Lintel + .03f, .95f), new(ax, Lintel + .03f, 3.45f), .05f, .05f, Vector3.UnitX, null, .0006f);
        Put(m, new(X - .075f, 1.02f, 2.0f), -PI / 2, Scroll); Put(m, new(X - .27f, Raised + .10f, 2.85f), 0, q => { Jar(q, .26f, false); for (int i = 0; i < 9; i++) { float a = Maker.Dice(i, 203) * Tau, l = .5f + .25f * Maker.Dice(i, 204); var tip = new Vector3(Cos(a) * .16f - .05f, .24f + l, Sin(a) * .20f); q.Stalk(Looks.Straw, new(0, .2f, 0), tip, .0022f, new(.8f, .68f, .45f), new(Cos(a) * .05f, -.03f, Sin(a) * .05f)); if (i < 6) for (int k = 0; k < 34; k++) { float t = k / 34f; var p = tip - Vector3.Normalize(tip - new Vector3(0, .2f, 0)) * t * .17f; q.Stalk(Looks.Straw, p, p + new Vector3(Cos(a + k * 2.4f) * .03f - .015f, -.045f - .02f * t, Sin(a + k * 2.4f) * .03f), .0010f, new(1.5f, 1.4f, 1.2f)); } } });
        // Where they sleep. Two beds are folded. The child's is by the wall farthest from the pond, and thrown open.
        void Bed(Vector3 at, float turn, float s, bool open) => Put(m, at, turn, q => { q.Sheet(Looks.Hemp, (u, v) => { float e = Max(Pow(Abs(u * 2 - 1), 8), Pow(Abs(v * 2 - 1), 12)); return new((u - .5f) * .95f * s, .055f * (1 - e) + .004f + .008f * Maker.Wave(u * 5, v * 9, 205), (v - .5f) * 1.85f * s); }, 26, 44, Vector3.UnitY, (u, v) => new(u * s, v * 2 * s), (_, _) => new(1.15f, 1.08f, .95f, 1)); q.Sheet(Looks.Quilt, (u, v) => { float fold = open ? Max(0, .55f - u) : 0, x = (u - .5f) * 1.25f * s + (open ? fold * 1.55f * s : 0), y = .085f + .035f * Maker.Wave(u * 6 + v * 2, v * 5, 206) + .018f * Maker.Wave(u * 14, v * 11 + u * 5, 207) + (open ? .14f * Sin(Math.Clamp(fold / .55f, 0, 1) * PI) : 0) - .07f * Pow(Abs(u * 2 - 1), 10); return new(x, Max(y, .012f), (v - .38f) * 1.45f * s + .05f * Sin(u * 5)); }, 50, 50, Vector3.UnitY, (u, v) => new(u * 1.25f * s, v * 1.45f * s), (u, v) => new(Vector3.One * (.75f + .35f * Patch(u * 5, v * 6)), 1)); q.Tube(Looks.Hemp, [new(-.15f * s, .10f, -.78f * s), new(0, .105f, -.79f * s), new(.15f * s, .10f, -.78f * s)], t => .055f * (.8f + .2f * Sin(PI * t)), new(.6f, .5f, .42f), 14, null, 0, true); });
        Bed(new(5.55f, Raised, -1.15f), 0, .72f, true); for (int i = 0; i < 4; i++) { int k = i; Put(m, new(5.75f, Raised + i * .085f, -3.05f), .03f * i, q => q.Sheet(i % 2 == 0 ? Looks.Quilt : Looks.Hemp, (u, v) => { float a = v * Tau; float w = Pow(Abs(Cos(a)), .35f) * MathF.Sign(Cos(a)), h = Pow(Abs(Sin(a)), .6f) * MathF.Sign(Sin(a)); return new((u - .5f) * .9f, .045f + .046f * h * (1 - .30f * Pow(Abs(u * 2 - 1), 6)) + .007f * Maker.Wave(u * 6 + k, w * 3 + k * 5, 206), w * .32f * (1 + .05f * Maker.Wave(u * 4, k * 3, 207))); }, 16, 24, Vector3.UnitY, (u, v) => new(u, v * 1.4f), null, (u, v, n) => { float a = v * Tau; return Vector3.Dot(n, new(0, Sin(a), Cos(a))) < 0 ? -n : n; })); _ = k; }
        Put(m, new(3.15f, Raised, -3.28f), 0, q => Chest(q, .8f, .52f, .40f)); Put(m, new(4.6f, Raised, -.75f), .4f, Doll);
    }
    private static float Patch(float a, float b) => .5f + .5f * Maker.Wave(Floor(a) * 7.3f, Floor(b) * 5.1f, 208);
    private static Quaternion Turn(Vector3 from, Vector3 to) { var axis = Vector3.Cross(from, to); return axis.LengthSquared() < 1e-8f ? Vector3.Dot(from, to) > 0 ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI) : Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), Acos(Math.Clamp(Vector3.Dot(from, to), -1, 1))); }

    /// <summary>Grass by the water, painted on a door with a wide brush: a few strokes that thin out.</summary>
    private static void Reeds(Maker m, Vector3 at, Vector3 along, Vector3 out_, int seed)
    {
        for (int i = 0; i < 9; i++) { float x = (Maker.Dice(seed + i, 211) - .5f) * .55f, l = .35f + .75f * Maker.Dice(seed + i, 212), lean = (Maker.Dice(seed + i, 213) - .4f) * .5f, w = .004f + .006f * Maker.Dice(seed + i, 214); m.Sheet(Looks.Brush, (u, v) => at + along * (x + lean * v * v * l + (u - .5f) * w * (1.2f - v) * (.6f + Sin(PI * Min(1, v * 1.4f)))) + new Vector3(0, v * l * (1 - .25f * lean * lean * v), 0) + out_ * .0004f * i, 1, 6, out_, (u, v) => new(u * .02f, v * l), (u, v) => new(Vector3.One * (.7f + 1.6f * v), 1)); }
    }

    /// <summary>A hanging picture: paper on brocade with a rod above and below. Its back is along Z.</summary>
    private static void Scroll(Maker m)
    {
        float w = .42f, h = 1.12f; float Bow(float v) => .004f + .010f * Sin(v * 2.5f); m.Sheet(Looks.Brocade, (u, v) => new((u - .5f) * w, v * h, Bow(v)), 4, 14, Vector3.UnitZ, (u, v) => new(u * w, v * h)); m.Sheet(Looks.Sheet, (u, v) => new((u - .5f) * w * .82f, .16f + v * .74f, Bow(.15f + v * .66f) + .0012f), 4, 12, Vector3.UnitZ, (u, v) => new(u * .34f, v * .74f), (_, _) => new(.88f, .80f, .64f, 1));
        void Stroke(float w0, params Vector2[] p) { m.Sheet(Looks.Brush, (u, v) => { float t = v * (p.Length - 1); int i = Math.Min((int)t, p.Length - 2); float f = t - i; Vector2 At(int k) => p[Math.Clamp(k, 0, p.Length - 1)]; Vector2 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2), q = .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f), way = Vector2.Normalize(d - a + new Vector2(1e-5f, 0)); float s = w0 * (.25f + Sin(PI * Pow(v, .7f))); q += new Vector2(-way.Y, way.X) * (u - .5f) * s; return new(q.X, .16f + q.Y, Bow(.15f + q.Y * .9f) + .0022f); }, 2, 26, Vector3.UnitZ, (u, v) => new(u * .02f, v * .3f), (u, v) => new(Vector3.One * (.8f + 1.2f * v), 1)); }
        // Water in long lines, and the fish that bends against it.
        for (int i = 0; i < 7; i++) { float x = -.13f + i * .042f + .01f * Maker.Dice(i, 221); Stroke(.004f + .003f * Maker.Dice(i, 222), new(x, .70f), new(x + .008f, .5f), new(x - .006f, .30f + .1f * Maker.Dice(i, 223)), new(x + .012f, .12f)); }
        Stroke(.062f, new(-.02f, .20f), new(-.055f, .28f), new(-.03f, .38f), new(.035f, .46f), new(.045f, .53f)); Stroke(.020f, new(-.02f, .21f), new(.01f, .17f), new(.05f, .165f)); Stroke(.020f, new(-.02f, .21f), new(-.04f, .16f), new(-.035f, .12f)); Stroke(.014f, new(-.05f, .33f), new(-.085f, .35f), new(-.105f, .39f)); Stroke(.014f, new(.015f, .41f), new(.055f, .40f), new(.085f, .42f)); Stroke(.016f, new(-.13f, .10f), new(-.06f, .075f), new(.02f, .09f), new(.12f, .07f)); m.Box(Looks.Red, new(.016f, .016f, .001f), new Vector3(.125f, .20f, Bow(.2f) + .003f), new(2, 1.2f, 1));
        foreach (float y in (float[])[0, h]) m.Tube(Looks.Black, [new(-w / 2 - .02f, y, .012f), new(w / 2 + .02f, y, .012f)], _ => y == 0 ? .012f : .007f, null, 12, null, 0, true); m.Cord(Looks.Hemp, .002f, new Vector3(-.1f, h, .01f), new Vector3(0, h + .07f, .0f), new Vector3(.1f, h, .01f));
    }

    /// <summary>A doll from a branch with a painted face, as long as a hand.</summary>
    private static void Doll(Maker m) { m.At = Matrix4x4.CreateRotationZ(PI / 2) * Matrix4x4.CreateTranslation(0, .026f, 0) * m.At; m.Turned(Looks.Clean, default, [new(0, 0), new(.022f, 0), new(.025f, .006f), new(.021f, .06f), new(.017f, .085f), new(.012f, .092f), new(.019f, .100f), new(.025f, .116f), new(.022f, .134f), new(.010f, .144f), new(0, .145f)], null, 24); foreach (float y in (float[])[.03f, .055f, .075f]) m.Turned(Looks.Red, new(0, y, 0), [new(.0235f, 0), new(.0240f, .003f), new(.0230f, .006f)], null, 24); m.Turned(Looks.Black, new(0, .126f, 0), [new(.0255f, 0), new(.0235f, .008f), new(.012f, .0185f), new(0, .020f)], null, 24); }

    // ---------------------------------------------------------------- outside, by the walls

    private static void Around(Maker m)
    {
        // Wood for the winter against the front wall, under the roof.
        Put(m, new(-2.60f, .10f, Z + .36f), 0, q => { Firewood(q, 1.62f, 1.05f, .40f); foreach (float x in (float[])[0, 1.62f]) q.Log(Looks.Cedar, new(x, 0, 0), new(x, 1.35f, 0), .03f, .026f, default, new(.7f, .6f, .5f), .06f, 8); });
        // Persimmons under the eaves: the autumn of the whole house hangs here.
        float pz = Z + .90f, py = Roof.Under(0, pz) - .04f; m.Bamboo(Looks.Bamboo, new(-4.55f, py - .09f, pz), new(-1.10f, py - .11f, pz), .016f); for (int i = 0; i < 19; i++) { if (i is 6 or 7) continue; int k = i; Put(m, new(-2.72f + (i < 9 ? i * .105f - 1.72f : (i - 9) * .125f + .22f), py - .10f, pz), Maker.Dice(i, 231) * 6, q => Persimmons(q, .52f + .22f * Maker.Dice(k, 232), k)); }
        Put(m, new(-X - .16f, .10f, 1.10f), -PI / 2, Hoe, -.09f); Put(m, new(-X - .16f, .10f, 1.45f), -PI / 2, Hoe, -.07f, .05f); Put(m, new(-X - .09f, 1.62f, .55f), -PI / 2, Sickle, 0, .2f); Put(m, new(-X - .10f, 1.75f, 2.30f), -PI / 2, q => { for (int k = 0; k < 4; k++) { var ring = new Vector3[25]; for (int j = 0; j <= 24; j++) { float a = j * Tau / 24; ring[j] = new((.13f + .01f * k) * Sin(a), (.21f + .012f * k) * Cos(a) - .02f * k, .02f + .013f * k); } q.Tube(Looks.Rope, ring, _ => .008f, null, 6, null, 0, false, .05f); } });
        Put(m, new(-4.95f, .10f, Z + .42f), .5f, q => Tub(q, .21f, .26f, true, .7f)); Put(m, new(-5.75f, .10f, Z + .40f), 0, q => Jar(q, .52f)); Put(m, new(5.35f, Raised - .035f, Z + .50f), .4f, q => Basket(q, .20f, .13f));
        // Cucumbers in the basket. A name is cut into each, and it is always the same name.
        for (int i = 0; i < 7; i++) { float a = i * 1.9f; Vector3 c = new(5.35f + .07f * Cos(a), Raised + .055f + .022f * (i % 3), Z + .50f + .07f * Sin(a)), d = new(Cos(a * 1.7f) * .10f, .01f * (i % 2), Sin(a * 1.7f) * .10f); m.Tube(Looks.Fruit, [c - d, c - d * .8f, c - d * .4f + new Vector3(0, .008f, 0), c + d * .4f + new Vector3(0, .008f, 0), c + d * .8f, c + d], t => .021f * Pow(Max(.02f, Sin(PI * Math.Clamp(t, .03f, .97f))), .35f), new Vector3(.055f, .15f, .035f) * (.8f + .5f * Maker.Dice(i, 233)), 12, (t, turn) => 1 + .05f * Maker.Wave(t * 30, turn * 4 + i, 234), 0, true); }
        Put(m, new(3.15f, Raised - .035f, Z + .42f), .3f, q => Bowl(q, Looks.Bowl, .055f, .06f)); Put(m, new(3.42f, Raised - .035f, Z + .36f), .3f, q => Bowl(q, Looks.Celadon, .052f, .058f));
        foreach (float d in (float[])[0, .10f]) Put(m, new(.02f + d, .285f, Z + 1.30f), PI / 2 - .05f + d, q => Sandal(q, .24f));
        Put(m, new(6.0f, .09f, Z + 1.35f), 0, q => Mossy(q));
    }
    /// <summary>The basin where one washes the hands: a boulder with a hollow, full to the rim.</summary>
    private static void Mossy(Maker m) { m.Turned(Looks.Basin, default, [new(0, 0), new(.25f, 0), new(.31f, .10f), new(.32f, .26f), new(.28f, .40f), new(.235f, .445f), new(.19f, .44f), new(.165f, .40f), new(.12f, .33f), new(0, .31f)], null, 40, null, .05f); m.Sheet(Looks.Water, (u, v) => new(Cos(u * Tau) * v * .176f, .425f, Sin(u * Tau) * v * .176f), 24, 1, Vector3.UnitY, (u, v) => new(u, v)); m.Bamboo(Looks.Bamboo, new(-.30f, .452f, .07f), new(.30f, .452f, .05f), .010f); m.Bamboo(Looks.Bamboo, new(-.30f, .452f, -.04f), new(.30f, .452f, -.06f), .010f); Put(m, new(.02f, .462f, .0f), 1.4f, Ladle); }
}
