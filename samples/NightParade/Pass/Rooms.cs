using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Pass;

/// <summary>
/// The two houses of Yunomori whose doors stand open. In the dressing room of the bath eleven baskets stand on the shelf, and one of them has not been emptied for eight years.
/// In the house of the fishermen a rabbit of snow sits beside the fire, on the pillow of the child, and does not melt.
/// X runs along the front of the house, Z out to the street, and Y up from the ground, from the middle of the house.
/// </summary>
internal static class Rooms
{
    /// <summary>The boards by the door, where one leaves the shoes, and the floor on which one lives.</summary>
    private const float Entry = .30f, Top = 2.60f, Lintel = 2.18f, Ken = Townhouse.Ken;
    internal const float Raised = .60f;
    private static float Dice(int k) => Maker.Dice(k, 1040);

    /// <summary>One ground floor that is a single room.</summary>
    /// <param name="Doors">The bays that stand open on their left half.</param>
    private sealed record Plot(Cottage House, float Edge, int[] Doors)
    {
        public float X => House.House.X - .09f; public float Z => House.House.Z - .10f; public (float From, float To) Gap(int bay) => (-House.House.X + bay * Ken + .07f, -House.House.X + bay * Ken + .92f);
    }

    // ---------------------------------------------------------------- what every room has

    private static Vector4 Smoke(Vector3 p, float dark) { float w = .5f + .5f * Maker.Wave(p.X * 1.3f + p.Z * 1.7f, p.Y * 1.4f, 1041), high = Math.Clamp((p.Y - 1.3f + .3f * w) / 1.3f, 0, 1); return new(new Vector3(1.25f, 1.17f, 1.05f) * (.84f + .22f * w) * (1 - dark * high * high), 1); }
    private static void Box(Maker m, Plot at, float dark, Look walls)
    {
        float x = at.X, z = at.Z; var front = at.House.House.Front;
        void Wall(Vector3 a, Vector3 b, float low, float high, Vector3 toward) { var way = b - a; float wide = way.Length(); m.Flat(walls, a + new Vector3(0, low, 0), way, new(0, high - low, 0), toward, null, Math.Max(2, (int)(wide / .25f)), Math.Max(2, (int)((high - low) / .25f)), .006f, p => Smoke(p, dark)); }
        Wall(new(x, 0, -z), new(x, 0, z), 0, Top + .1f, -Vector3.UnitX); Wall(new(-x, 0, -z), new(-x, 0, z), 0, Top + .1f, Vector3.UnitX); Wall(new(-x, 0, -z), new(x, 0, -z), 0, Top + .1f, Vector3.UnitZ);
        // The front from within: boards under the paper, and the light of the street in it.
        for (int i = 0; i < front.Length; i++)
        {
            float a = -at.House.House.X + i * Ken; if (front[i] == Opening.Wall) { Wall(new(a, 0, z), new(a + Ken, 0, z), 0, Top + .1f, -Vector3.UnitZ); continue; }
            m.Flat(Looks.Sheet, new(a + .05f, Lintel + .10f, z + .01f), new(Ken - .1f, 0, 0), new(0, Top - Lintel - .08f, 0), -Vector3.UnitZ, new(.50f, .46f, .40f), 4, 2, .002f); m.Timber(Looks.Smoked, new(a, Lintel + .05f, z - .02f), new(a + Ken, Lintel + .05f, z - .02f), .12f, .11f, Vector3.UnitY, null, .003f);
            bool door = front[i] == Opening.Door, open = at.Doors.Contains(i); float low = door ? .88f : .68f, from = open ? a + .90f : a + .05f, l = a + Ken - .05f - from; Wall(new(from, 0, z), new(from + l, 0, z), 0, low, -Vector3.UnitZ); m.Flat(Looks.Sheet, new(from, low, z), new(l, 0, 0), new(0, Lintel - low, 0), -Vector3.UnitZ, new(.56f, .51f, .44f), 5, 7, .002f);
            for (float q = 0; q <= l + .01f; q += l / Round(l / .28f)) m.Timber(Looks.Hinoki, new(from + q, low, z - .012f), new(from + q, Lintel, z - .012f), .018f, .02f, Vector3.UnitX, new(.62f, .54f, .46f), .0006f); for (float y = low; y < Lintel; y += .325f) m.Timber(Looks.Hinoki, new(from, y, z - .014f), new(from + l, y, z - .014f), .018f, .018f, Vector3.UnitY, new(.62f, .54f, .46f), .0006f);
        }
        for (int i = 0; i <= front.Length; i++) foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(Math.Clamp(-at.House.House.X + i * Ken, -x + .02f, x - .02f), 0, s * (z - .02f)), new(Math.Clamp(-at.House.House.X + i * Ken, -x + .02f, x - .02f), Top, s * (z - .02f)), .13f, .13f, Vector3.UnitX, null, .004f, default, .009f);
        // The ceiling: boards, joists, and one trunk that was never quite straight.
        int boards = (int)(x * 2 / .30f); float w = x * 2 / boards; for (int i = 0; i < boards; i++) m.Timber(Looks.Smoked, new(-x + (i + .5f) * w, Top + .11f, -z), new(-x + (i + .5f) * w, Top + .11f, z), w - .004f, .02f, Vector3.UnitX, new Vector3(1.3f, 1.2f, 1.1f) * (.7f + .5f * Dice(i + 20)), .001f); for (float q = -x + .45f; q < x; q += .95f) m.Log(Looks.Smoked, new(q, Top + .045f, -z), new(q, Top + .045f, z), .052f, .046f, default, null, .05f, 10); m.Log(Looks.Smoked, new(-x, Top - .09f, .32f), new(x, Top - .06f, .22f), .12f, .105f, new(0, .07f, 0), null, .06f, 16);
        // A board at the foot of the walls keeps the snow out.
        foreach (int s in (int[])[-1, 1]) foreach (var (from, to, y) in ((float, float, float)[])[(-z, at.Edge, Raised), (at.Edge, z, Entry)]) m.Timber(Looks.Smoked, new(s * (x + .002f), y + .045f, from), new(s * (x + .002f), y + .045f, to), .17f, .045f, Vector3.UnitX, null, .002f);
        m.Timber(Looks.Smoked, new(-x, Raised + .045f, -z - .002f), new(x, Raised + .045f, -z - .002f), .17f, .045f, Vector3.UnitZ, null, .002f);
        // Two floors. The lower one is grey from snow that people carry in.
        void Floor(float a, float b, float y, Vector3 tint, float wet) { int n = (int)Round((b - a) / .235f); float d = (b - a) / n; for (int i = 0; i < n; i++) { float at_ = a + (i + .5f) * d, seam = x * (Dice(i + 60 + (int)(y * 100)) - .5f); foreach (var (q0, q1) in ((float, float)[])[(-x, seam - .002f), (seam + .002f, x)]) m.Timber(Looks.Floor, new(q0, y - .018f, at_), new(q1, y - .018f, at_), d - .003f, .036f, Vector3.UnitZ, tint * (.78f + .35f * Dice(i * 2 + (q0 < seam ? 1 : 0) + 90)) * (1 - wet * Dice(i + 130)), .0012f); } }
        Floor(at.Edge, z, Entry, new(.80f, .74f, .68f), .3f); Floor(-z, at.Edge, Raised, new(.80f, .84f, .80f), 0); m.Timber(Looks.Pillar, new(-x, Raised - .075f, at.Edge + .01f), new(x, Raised - .075f, at.Edge + .01f), .15f, .14f, Vector3.UnitZ, new(1.2f, 1.05f, .92f), .003f, default, .016f); m.Flat(Looks.Dark, new(-x, Entry, at.Edge), new(x * 2, 0, 0), new(0, .2f, 0), Vector3.UnitZ);
    }
    private static void Solids(Plot at, Plan plan)
    {
        var home = at.House.At; float x = at.X, z = at.Z, out_ = at.House.House.X + .05f, face = at.House.House.Z + .05f; void Box(float x0, float x1, float z0, float z1, float low, float high) => home.Solid(plan, (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, low, high);
        Box(-out_, -x, -face, face, -.3f, at.House.House.Plate); Box(x, out_, -face, face, -.3f, at.House.House.Plate); Box(-x, x, -face, -z, -.3f, at.House.House.Plate); Box(-x, x, -z, z, Top + .1f, at.House.House.Plate);
        float last = -x; foreach (int bay in at.Doors) { var (a, b) = at.Gap(bay); Box(last, a, z, face, -.3f, at.House.House.Plate); Box(a, b, z, face, Lintel, at.House.House.Plate); last = b; } Box(last, x, z, face, -.3f, at.House.House.Plate);
        Box(-x, x, at.Edge, face, -.3f, Entry); Box(-x, x, -z, at.Edge + .08f, -.3f, Raised);
    }
    private static IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Walls(Plot at)
    {
        Vector3 clay = new(.24f, .18f, .12f), wood = new(.12f, .075f, .045f), floor = new(.20f, .135f, .09f), snow = new(.6f, .65f, .7f); float x = at.X, z = at.Z; const float t = .12f; (Vector3, Vector3, float, Vector3) Box(float x0, float x1, float y0, float y1, float z0, float z1, Vector3 c) => (new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new(x1 - x0, y1 - y0, z1 - z0), 0, c);
        yield return Box(-9, 9, -.4f, .03f, -9, 9, snow); yield return Box(-x, x, 0, Entry, -z, z, floor); yield return Box(-x, x, 0, Raised, -z, at.Edge, floor); yield return Box(-x, x, Top + .1f, Top + .3f, -z, z, wood); yield return Box(x, x + t, 0, Top + .2f, -z, z, clay); yield return Box(-x - t, -x, 0, Top + .2f, -z, z, clay); yield return Box(-x, x, 0, Top + .2f, -z - t, -z, clay);
        float last = -x; foreach (int bay in at.Doors) { var (a, b) = at.Gap(bay); yield return Box(last, a, 0, Top + .2f, z, z + t, clay); yield return Box(a, b, Lintel, Top + .2f, z, z + t, clay); last = b; } yield return Box(last, x, 0, Top + .2f, z, z + t, clay);
    }

    // ---------------------------------------------------------------- the dressing room of the bath

    /// <summary>The grey basket on the shelf that nobody has emptied: see Homes/Reasons.cs.</summary>
    internal static Vector3 Hers => new(-Bath.X + .30f, Raised + .90f, Screen + 1.54f);
    private const float Screen = -.55f, Arch = 1.18f; private static readonly Vector3 Lamp = new(-.35f, 2.02f, .95f), Stones = new(2.55f, Raised, .35f);
    private static readonly Vector3 Old = new(.36f, .40f, .40f);
    private static readonly Look Towel = new("canvas", new Wear(.10f, 0) { Both = true, Uneven = .4f, Tint = new(.80f, .77f, .70f, .35f) });
    /// <summary>A cloth in four layers.</summary>
    private static void Folded(Maker m, float wide, float deep, Look look, Vector3 tint, int layers = 4)
    {
        for (int i = 0; i < layers; i++) { int k = i; m.Sheet(look, (u, v) => { float a = v * Tau, c = Cos(a), s = Sin(a); return new((u - .5f) * wide * (1 - .02f * k), .012f + k * .020f + Sign(s) * Pow(Abs(s), .5f) * .010f + .006f * Maker.Wave(u * 4 + k, c * 2, 1042), Sign(c) * Pow(Abs(c), .35f) * deep / 2); }, 10, 26, Vector3.UnitY, (u, v) => new(u * wide, v * deep * 3), (_, _) => new(tint, 1), (u, v, n) => { var o = new Vector3(0, Sin(v * Tau), Cos(v * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; }); }
    }
    private static void Dressing(Maker m, Maker fine)
    {
        var at = Bath; float x = at.X, z = at.Z; Box(m, at, .55f, Looks.Room);
        // The wall between the clothes and the water, and in it a gate so low that one has to bow. That keeps the steam where it belongs.
        foreach (int s in (int[])[-1, 1]) { m.Flat(Looks.Room, new(s * Arch, Raised, Screen), new(s * (x - Arch), 0, 0), new(0, Top - Raised, 0), Vector3.UnitZ, null, 9, 8, .006f, p => Smoke(p, .5f)); m.Timber(Looks.Bar, new(s * (Arch + .03f), Raised, Screen + .02f), new(s * (Arch + .03f), Top, Screen + .02f), .17f, .17f, Vector3.UnitX, Old, .003f, default, .012f); for (int i = 0; i < 8; i++) m.Timber(Looks.Smoked, new(s * (Arch + .26f + i * .27f), Raised, Screen + .02f), new(s * (Arch + .26f + i * .27f), Raised + .86f, Screen + .02f), .262f, .02f, Vector3.UnitX, new Vector3(1.1f) * (.8f + .4f * Dice(i + 150)), .001f); m.Timber(Looks.Smoked, new(s * Arch, Raised + .89f, Screen + .03f), new(s * x, Raised + .89f, Screen + .03f), .06f, .04f, Vector3.UnitY, null, .002f); }
        m.Flat(Looks.Black, new(-Arch, 1.72f, Screen + .01f), new(Arch * 2, 0, 0), new(0, Top - 1.72f, 0), Vector3.UnitZ, null, 6, 4, .003f); m.Timber(Looks.Bar, new(-Arch - .2f, 1.72f, Screen + .03f), new(Arch + .2f, 1.72f, Screen + .03f), .15f, .19f, Vector3.UnitY, Old, .003f, new(0, .05f, 0), .012f);
        // White linen hangs in the gate, and on it stands what is behind it: hot water.
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Linen, (u, v) => new(s * (.02f + u * (Arch - .10f)), 1.70f - v * (.44f - .05f * u), Screen + .13f + .022f * Sin(u * 13 + s) * v), 14, 6, Vector3.UnitZ, (u, v) => new(u, v * .4f), (u, v) => new(new Vector3(1.10f, 1.04f, .92f) * (.92f + .1f * Sin(u * 13 + s + 1)), 1)); m.Bamboo(Looks.Bamboo, new(-Arch, 1.70f, Screen + .13f), new(Arch, 1.70f, Screen + .13f), .014f, null, 7); foreach (int s in (int[])[-1, 1]) Brushed.Write(fine, "湯", new(s * .56f - .15f, 1.665f, Screen + .158f), new(.30f, 0, 0), new(0, -.30f, 0), .13f);
        // On the black boards over it waves are painted in gold, and one crane.
        for (int r = 0; r < 3; r++) for (int i = 0; i < 9 - r; i++) for (int k = 0; k < 3; k++) { float cx = -1.0f + r * .125f + i * .25f, cy = 1.83f + r * .10f, rad = .115f - k * .033f; fine.Tube(Looks.Leaf, [.. Enumerable.Range(0, 11).Select(q => { float a = q / 10f * PI; return new Vector3(cx + Cos(a) * rad, cy + Sin(a) * rad, Screen + .018f); })], _ => .0045f, null, 5); }
        // Behind it the great tub: cedar, black with water, and one lamp that nobody can see for steam.
        float back = -z + .25f, high = Raised + .52f; foreach (int s in (int[])[-1, 1]) { for (int i = 0; i < 9; i++) m.Timber(Looks.Damp, new(-2.6f + i * .65f, Raised - .02f, s < 0 ? back : Screen - .62f), new(-2.6f + i * .65f, high, s < 0 ? back : Screen - .62f), .645f, .07f, Vector3.UnitX, new Vector3(1) * (.75f + .3f * Dice(i + 170)), .002f); m.Timber(Looks.Pillar, new(-2.95f, high + .02f, s < 0 ? back : Screen - .62f), new(2.95f, high + .02f, s < 0 ? back : Screen - .62f), .15f, .06f, Vector3.UnitZ, new(1.1f, .95f, .8f), .003f, default, .012f); }
        // The shelf along the left wall: two rows of six places. Whoever bathes leaves his day here.
        for (int r = 0; r < 3; r++) m.Timber(Looks.Hinoki, new(-x + .24f, Raised + .22f + r * .50f, Screen + .18f), new(-x + .24f, Raised + .22f + r * .50f, 1.95f), .46f, .03f, Vector3.UnitX, new(.85f, .74f, .62f), .002f); for (int i = 0; i <= 6; i++) m.Timber(Looks.Hinoki, new(-x + .24f, Raised, Screen + .20f + i * .383f), new(-x + .24f, Raised + 1.40f, Screen + .20f + i * .383f), .46f, .024f, Vector3.UnitX, new(.8f, .70f, .58f), .002f);
        for (int i = 0; i < 12; i++)
        {
            if (i == 7) continue; int k = i; float y = Raised + .235f + i / 6 * .50f, q = Screen + .39f + i % 6 * .383f; bool hers = i == 9; Put(fine, new(-x + .25f, y, q), i, b => Basket(b, .155f, .13f, hers ? Looks.Grey : null)); if (!hers && Dice(i + 190) < .35f) continue;
            // Hers holds a white robe, folded as on the first day, and dust lies on it like snow.
            if (hers) { Put(fine, new(-x + .25f, y + .100f, q), PI / 2 + .1f, b => Folded(b, .24f, .24f, Towel, new(1.6f, 1.65f, 1.75f), 7)); continue; } var dye = ((Look, Vector3)[])[(Looks.Indigo, new(2.2f, 2.2f, 2.2f)), (Looks.Hemp, new(1.1f, .92f, .70f)), (Looks.Plum, new(2, 2, 2)), (Looks.Quilt, new(1.4f, 1.3f, 1.1f))]; var (cloth, tint) = dye[(int)(Dice(i + 200) * 3.99f)]; Put(fine, new(-x + .25f, y + .095f, q), PI / 2 + .6f * (Dice(i + 210) - .5f), b => Folded(b, .20f, .20f, cloth, tint, 5 + (int)(2 * Dice(k + 220)))); Put(fine, new(-x + .29f, y + .095f + .024f * (5 + (int)(2 * Dice(k + 220))), q), i, b => b.Tube(Looks.Rope, [.. Enumerable.Range(0, 16).Select(s => new Vector3(Cos(s * .8f) * (.03f + s * .003f), .004f * (s % 3), Sin(s * .8f) * (.03f + s * .003f)))], _ => .006f, null, 6));
        }
        Put(fine, new(-x + .95f, Raised, 1.82f), .35f, q => Things.Lamp(q));
        // To the right the high seat of the keeper, with a box for the coins and a cushion with a hollow.
        m.Box(Looks.Pillar, new(1.05f, .92f, .85f), new Vector3(x - .62f, Raised + .46f, 1.42f), new(.95f, .82f, .70f), .012f); m.Box(Looks.Hinoki, new(1.13f, .05f, .93f), new Vector3(x - .62f, Raised + .945f, 1.42f), new(.95f, .82f, .68f), .010f); Put(fine, new(x - .60f, Raised + .97f, 1.46f), .3f, Seat); fine.Box(Looks.Ebony, new(.22f, .13f, .15f), new Vector3(x - 1.02f, Raised + 1.035f, 1.20f), null, .006f, .1f); Put(fine, new(x - .98f, Raised + .97f, 1.68f), .4f, q => { for (int i = 0; i < 3; i++) Put(q, new(0, i * .085f, 0), .1f * i, b => Folded(b, .30f, .17f, Towel, Vector3.One)); }); Put(fine, new(x - .17f, Raised + .97f, 1.20f), 0, q => Flask(q, .20f, Looks.Celadon));
        // A trough of sand and glowing coal, in which stones lie. Each house takes one home, wrapped in a cloth.
        var s0 = Stones; m.Stone(Looks.Mill, s0 + new Vector3(0, .13f, 0), new(1.0f, .40f, .72f), 0, .9f, new(.7f, .66f, .62f), 26); fine.Sheet(Looks.Ash, (u, v) => { float a = u * Tau; return s0 + new Vector3(Cos(a) * v * .40f, .335f + .02f * Maker.Wave(Cos(a) * v * 4, Sin(a) * v * 4, 1043) - .03f * v * v, Sin(a) * v * .27f); }, 30, 8, Vector3.UnitY, (u, v) => new(u, v)); for (int i = 0; i < 26; i++) { float a = Dice(i + 230) * Tau, d = Sqrt(Dice(i + 260)) * .30f; var p = s0 + new Vector3(Cos(a) * d, .345f, Sin(a) * d * .66f); fine.Tube(i % 3 == 0 ? Looks.Coal : Looks.Ember, [p, p + new Vector3(.03f * Cos(a * 3), .010f, .03f * Sin(a * 3)), p + new Vector3(.055f * Cos(a * 3), .002f, .055f * Sin(a * 3))], _ => .012f, null, 7, null, 0, true); }
        for (int i = 0; i < 7; i++) { float a = i * 2.4f, d = .06f + .035f * i; fine.Stone(Looks.Pebble, s0 + new Vector3(Cos(a) * d, .385f, Sin(a) * d * .62f), new Vector3(.125f, .085f, .10f) * (.85f + .3f * Dice(i + 290)), i, .25f, new(.48f, .45f, .44f), 14); } { // Wrapped stones for the way home lie on a stand between the door and the coals. The large one goes into a sleeve: Homes/Reasons.cs.
            var stand = Reasons.Bundle with { Y = Raised }; foreach (int u in (int[])[-1, 1]) foreach (int v in (int[])[-1, 1]) m.Timber(Looks.Bar, stand + new Vector3(u * .31f, 0, v * .13f), stand + new Vector3(u * .31f, .41f, v * .13f), .045f, .045f, null, null, .001f); m.Timber(Looks.Hinoki, stand + new Vector3(-.40f, .415f, 0), stand + new Vector3(.40f, .415f, 0), .38f, .03f, Vector3.UnitZ, new(1.05f, .92f, .76f), .002f); m.Timber(Looks.Bar, stand + new Vector3(-.31f, .16f, 0), stand + new Vector3(.31f, .16f, 0), .03f, .03f, null, null, .001f);
            foreach (int u in (int[])[-1, 1]) Put(fine, stand + new Vector3(u * .27f, .43f, .03f * u), u, q => Reasons.Knotted(q, 1.0f, u < 0 ? new(.35f, .50f, .95f) : new(1.25f, 1.15f, .98f))); } Put(fine, new(s0.X + .36f, Raised + .40f, s0.Z + .16f), 2.3f, q => { foreach (int s in (int[])[-1, 1]) q.Tube(Looks.Steel, [new(-.17f, 0, s * .016f), new(.12f, .02f, s * .010f), new(.19f, .02f, 0)], _ => .0045f, null, 6, null, 0, true); });
        // Tubs, stools and a row of shoes by the door, where they drip.
        for (int r = 0; r < 3; r++) for (int i = 0; i < 4 - r; i++) Put(m, new(1.52f + (i + r * .5f) * .31f, Raised + r * .165f, Screen + .24f), i + r, q => Tub(q, .14f, .16f)); for (int i = 0; i < 2; i++) Put(m, new(.95f + i * .42f, Raised, 1.35f - i * .5f), .3f + i, q => { q.Timber(Looks.Hinoki, new(-.16f, .19f, 0), new(.16f, .19f, 0), .22f, .03f, Vector3.UnitZ, null, .002f); foreach (int s in (int[])[-1, 1]) q.Timber(Looks.Hinoki, new(s * .12f, 0, 0), new(s * .12f, .18f, 0), .19f, .025f, Vector3.UnitZ, new(.85f, .8f, .7f), .002f); }); for (int i = 0; i < 5; i++) foreach (int s in (int[])[-1, 1]) Put(fine, new(-3.05f + i * .30f + s * .055f, Entry, at.Edge + .34f + .05f * Dice(i + 300)), PI + .16f * (Dice(i * 3 + s + 310) - .5f), q => Sandal(q, .24f));
        m.Slab(Looks.Pillar, new(-.05f, Entry + .06f, at.Edge + .27f), new(2.3f, .13f, .36f), 0, new(.95f, .85f, .74f), 7); Put(m, new(-x + .35f, Entry, z - .35f), .2f, q => Jar(q, .62f)); Put(m, new(x - .4f, Entry, z - .30f), .4f, Broom, -.10f);
        // Mats on which one dries, the tea that everybody gets, and the coats of those who are in the water.
        foreach (var (mx, mz, l, w, turn) in ((float, float, float, float, float)[])[(-.15f, .75f, 2.5f, 1.05f, .02f), (-2.25f, .78f, 1.0f, 2.0f, -.03f)]) m.Slab(Looks.Mat, new(mx, Raised + .008f, mz), new(l, .018f, w), turn, null, 14); Put(fine, new(-.75f, Raised + .018f, .55f), .3f, q => { q.Slab(Looks.Black, new(0, .10f, 0), new(.52f, .022f, .34f), 0, null, 9); foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) q.Box(Looks.Black, new(.03f, .10f, .03f), new Vector3(a * .20f, .05f, b * .12f)); Put(q, new(-.10f, .20f, 0), .5f, TeaKettle); for (int i = 0; i < 3; i++) Put(q, new(.09f + .07f * (i % 2), .112f, -.09f + i * .08f), i, b => Bowl(b, Looks.Celadon, .034f, .045f)); });
        m.Bamboo(Looks.Bamboo, new(1.45f, 2.0f, Screen + .20f), new(x - .1f, 2.0f, Screen + .20f), .018f); for (int i = 0; i < 4; i++) { int k = i; float px = 1.68f + i * .48f, l = .92f + .15f * Dice(i + 800); var coats = ((Look, Vector3)[])[(Looks.Hemp, new(.50f, .42f, .33f)), (Looks.Indigo, new(1.2f, 1.1f, 1)), (Looks.Plum, new(.8f, .8f, .8f)), (Looks.Quilt, new(1.2f, 1.2f, 1.2f))]; var (look, tint) = coats[k]; fine.Sheet(look, (u, v) => new(px + (u - .5f) * (.40f + .05f * v) + .012f * Sin(v * 5 + k), 2.02f - v * l, Screen + .235f + .026f * Sin(u * 12 + k) * Min(1, v * 4) + .05f * v), 30, 24, Vector3.UnitZ, (u, v) => new(u * .4f, v * l), (u, v) => new(tint * (1.05f - .25f * v), 1)); }
        // Lamps in a row stand ready on the shelf by the door for whoever goes home in the dark.
        m.Timber(Looks.Smoked, new(1.98f, 1.62f, z - .15f), new(x, 1.62f, z - .15f), .22f, .03f, Vector3.UnitZ, null, .002f); for (int i = 0; i < 4; i++) Dress.Lantern(fine, new(2.18f + i * .36f, 1.79f, z - .15f), .10f, Looks.Pane, .02f);
        // Eleven woven baskets are half of all that is in here.
        fine.Less(fine.Coarse ? .35f : .6f);
    }
    /// <summary>The water behind the gate.</summary>
    private static readonly Lazy<Mesh> Tub_ = new(() =>
    {
        float back = -Bath.Z + .28f, front = Screen - .66f; const int n = 24; var v = new List<Vertex>(); var ix = new List<uint>(); var aside = new Vector3(.96f, .28f, 0); for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++) v.Add(new(new(-2.9f + 5.8f * i / n, Raised + .44f, float.Lerp(back, front, j / (float)n)), aside, new(.1f, 1, 0, 1), new(.02f, .01f)));
        for (uint j = 0; j < n; j++) for (uint i = 0; i < n; i++) { uint q = j * (n + 1) + i, r = q + n + 1; ix.AddRange([q, r, q + 1, q + 1, r, r + 1]); } return new([.. v], [.. ix]) { Shading = Snow.Spring };
    });

    // ---------------------------------------------------------------- the house of the fishermen

    private static readonly Vector3 Fire = new(.75f, Raised, -.55f), Bed = new(2.35f, Raised, -1.55f), Rabbit = new(1.55f, Raised, .12f);
    private static void Fishers(Maker m, Maker fine)
    {
        var at = Isaku; float x = at.X, z = at.Z; Box(m, at, .78f, Looks.Room); var f = Fire; const float r = .46f;
        for (int k = 0; k < 4; k++) { float a = k * PI / 2; var o = new Vector3(Cos(a), 0, Sin(a)); var s = new Vector3(-Sin(a), 0, Cos(a)); m.Timber(Looks.Pillar, f + o * (r - .05f) - s * (r - k % 2 * .10f) + new Vector3(0, .008f, 0), f + o * (r - .05f) + s * (r - k % 2 * .10f) + new Vector3(0, .008f, 0), .10f, .07f, o, new(1.2f, 1.1f, 1), .001f, default, .008f); }
        fine.Sheet(Looks.Ash, (u, v) => { float px = (u - .5f) * (r - .09f) * 2, pz = (v - .5f) * (r - .09f) * 2, d = Sqrt(px * px + pz * pz); return f + new Vector3(px, .016f + .040f * Exp(-Pow((d - .20f) / .08f, 2)) + .006f * Maker.Wave(px * 14, pz * 14, 1044), pz); }, 34, 34, Vector3.UnitY, (u, v) => new(u * .7f, v * .7f));
        for (int i = 0; i < 22; i++) { float a = Dice(i + 400) * Tau, d = .12f * Sqrt(Dice(i + 430)); var p = f + new Vector3(d * Cos(a), .032f + .03f * Dice(i + 460), d * Sin(a)); var way = new Vector3(Cos(a * 3), .3f * Dice(i + 490), Sin(a * 3)); fine.Tube(i % 2 == 0 ? Looks.Ember : Looks.Coal, [p - way * .03f, p, p + way * .03f], _ => .012f, null, 7, null, 0, true); }
        // Three cushions at the fire. The fourth lies by the door, where it is coldest.
        Put(m, f + new Vector3(-.86f, 0, -.05f), .2f, Seat); Put(m, f + new Vector3(0, 0, -.88f), 1.4f, Seat); Put(m, f + new Vector3(.98f, 0, -.42f), 2.2f, Seat); Put(m, new(-2.55f, Raised, at.Edge - .45f), .5f, Seat, 0, 0, .8f);
        // Smoked char and radish hang under the beam, a whole winter of them.
        for (int row = 0; row < 2; row++) { float q = -1.15f - row * .55f; m.Bamboo(Looks.Bamboo, new(-3.2f, 2.28f, q), new(.1f, 2.30f, q), .015f); for (int i = 0; i < 17; i++) { float px = -3.05f + i * .185f, l = .20f + .07f * Dice(i + row * 30 + 520); fine.Tube(Looks.Rope, [new(px, 2.29f, q), new(px, 2.20f, q)], _ => .003f, null, 5); if (row == 0) Fish(fine, new(px, 2.21f, q), new(px + .01f, 2.21f - l, q), .026f, new Vector3(.40f, .27f, .15f) * (.8f + .4f * Dice(i + 580))); else fine.Tube(Looks.Rubbed, [new(px, 2.21f, q), new(px + .01f, 2.21f - l * .6f, q), new(px, 2.21f - l * 1.3f, q)], t => .024f * (1.05f - .85f * t * t), new Vector3(1.35f, 1.1f, .70f), 10, null, 0, true); } }
        // What one needs on the ice: a chisel, a saw, reels, a stool with a cloth, and a sledge.
        for (int i = 0; i < 3; i++) { float px = -3.1f + i * .24f; m.Log(Looks.Hinoki, new(px, Raised, -z + .32f), new(px + .03f, Raised + 1.55f - .15f * i, -z + .08f), .017f, .015f, default, new(.8f, .7f, .58f), .03f, 8); m.Box(Looks.Steel, new(.06f, .24f, .012f), new Vector3(px, Raised + .12f, -z + .335f), null, .003f); } for (int i = 0; i < 6; i++) Put(fine, new(-2.1f + i * .26f, 1.52f, -z + .16f), i, q => { q.Turned(Looks.Hinoki, default, [new(0, 0), new(.05f, 0), new(.05f, .012f), new(.022f, .016f), new(.022f, .056f), new(.05f, .060f), new(.05f, .072f), new(0, .072f)], new(.8f, .68f, .55f), 20); q.Turned(Looks.Rope, new(0, .016f, 0), [new(.03f, 0), new(.034f, .02f), new(.03f, .040f)], null, 16); }); m.Timber(Looks.Smoked, new(-2.4f, 1.50f, -z + .14f), new(-.5f, 1.50f, -z + .14f), .24f, .03f, Vector3.UnitZ, null, .002f);
        Put(fine, new(-1.9f, 1.95f, -z + .06f), 0, Cape); Put(fine, new(-1.25f, 1.95f, -z + .05f), 0, Hat); Put(m, new(-3.0f, Raised, -.30f), .2f, q => Chest(q, .80f, .72f, .42f)); Put(fine, new(-3.02f, Raised + .72f, -.32f), .3f, q => Things.Lamp(q)); Put(m, new(-2.35f, Entry, z - .45f), .1f, q => Firewood(q, .95f, .70f, .36f)); Put(m, new(1.1f, Entry, z - .4f), .5f, q => Tub(q, .24f, .34f, true, .7f)); m.Slab(Looks.Pillar, new(-1.3f, Entry + .06f, at.Edge + .25f), new(1.4f, .13f, .34f), 0, new(.95f, .85f, .74f), 7); for (int i = 0; i < 3; i++) foreach (int s in (int[])[-1, 1]) Put(fine, new(-.35f + i * .32f + s * .055f, Entry, at.Edge + .30f), PI + .2f * (Dice(i + s + 600) - .5f), q => Sandal(q, i == 2 ? .16f : .25f));
        // The bed of the child: a thick quilt thrown back. All others sleep at the fire, and hers stands at the coldest wall.
        var b = Bed; m.Box(Looks.Tatami, new(1.0f, .05f, 1.75f), b + new Vector3(0, .025f, 0), null, .01f); fine.Sheet(Looks.Linen, (u, v) => b + new Vector3((u - .5f) * .84f, .06f + .055f * Pow(1 - Pow(Abs(u * 2 - 1), 6), .5f) * Pow(1 - Pow(Abs(v * 2 - 1), 10), .5f) + .008f * Maker.Wave(u * 5, v * 7, 1045), (v - .5f) * 1.55f), 24, 34, Vector3.UnitY, (u, v) => new(u * .9f, v * 1.6f)); fine.Sheet(Looks.Quilt, (u, v) => { float e = Max(Pow(Abs(u * 2 - 1), 5), Pow(Abs(v * 2 - 1), 5)); return b + new Vector3((u - .5f) * .98f + .06f * Sin(v * 5), .10f + .11f * (1 - e) + .022f * Maker.Wave(u * 6, v * 6, 1046) + .05f * Exp(-Pow((v - .1f) / .09f, 2)) - .05f * e, -.12f + v * .92f); }, 44, 44, Vector3.UnitY, (u, v) => new(u, v), (u, v) => { float c = Abs((u * 6 % 1) - .5f) + Abs((v * 6 % 1) - .5f); return new(c < .20f ? new(5, 4.2f, 3) : new(1.1f, 1.1f, 1.1f), 1); });
        fine.Tube(Looks.Indigo, [b + new Vector3(-.19f, .15f, -.66f), b + new Vector3(0, .155f, -.67f), b + new Vector3(.19f, .15f, -.66f)], t => .062f * Pow(Max(.05f, Sin(PI * Math.Clamp(t, .02f, .98f))), .25f), new(1.5f, 1.4f, 1.3f), 14, null, 0, true); m.Slab(Looks.Hinoki, Rabbit + new Vector3(0, .012f, 0), new(.44f, .022f, .36f), .3f, new(.62f, .46f, .32f));
    }
    /// <summary>What stands and hangs over the glow. The flames go round it, so it throws no shadow, or half of the room would be black.</summary>
    private static readonly House Over = new("yunomori-over", (m, fine, _) =>
    {
        var f = Fire;
        // Fish on sticks lean toward the glow, and stones for the beds lie at its edge.
        for (int i = 0; i < 5; i++) { float a = -.5f + i * .42f + PI / 2; var foot = f + new Vector3(Cos(a) * .25f, .03f, Sin(a) * .25f); var tip = foot + new Vector3(-Cos(a) * .07f, .36f, -Sin(a) * .07f); fine.Tube(Looks.Hinoki, [foot, tip], _ => .004f, new(.6f, .45f, .32f), 6); Fish(fine, foot + (tip - foot) * .82f, foot + (tip - foot) * .28f, .030f, new(.62f, .46f, .30f)); } for (int i = 0; i < 3; i++) fine.Stone(Looks.Pebble, f + new Vector3(-.27f + i * .12f, .055f, -.29f), new(.12f, .08f, .10f), i, .25f, new(.5f, .47f, .45f), 14);
        m.Bamboo(Looks.Cane, new(f.X, Top, f.Z), new(f.X, f.Y + .92f, f.Z), .023f, new(.6f, .55f, .5f)); m.Tube(Looks.Iron, [f + new Vector3(0, .96f, 0), f + new Vector3(0, .60f, 0), f + new Vector3(.012f, .525f, 0), f + new Vector3(.034f, .515f, 0), f + new Vector3(.045f, .545f, 0)], _ => .007f, null, 8, null, 0, true); Put(fine, f + new Vector3(.034f, .36f, 0), .8f, TeaKettle);
    }, 1.5f) { Layers = Shades.Fine };
    private static void Fish(Maker m, Vector3 head, Vector3 tail, float r, Vector3 tint) => m.Tube(Looks.Bowl, [head, Vector3.Lerp(head, tail, .3f), Vector3.Lerp(head, tail, .65f), Vector3.Lerp(head, tail, .86f), tail], t => r * (t < .86f ? .35f + 1.0f * Sin(PI * Pow(t / .92f, .7f)) : .30f + (t - .86f) * 5), tint, 10, (_, a) => .55f + .45f * Abs(Cos(a)), 0, true);
    /// <summary>A rabbit of snow with ears of leaves and two red berries. It sits an arm's length from the fire and is not even wet.</summary>
    private static readonly House Hare = new("yunomori-hare", (m, _, _) =>
    {
        m.Sheet(Looks.Flour, (u, v) => { float a = u * Tau, q = v * PI / 2, long_ = 1 + .25f * Cos(a); return new(Cos(a) * Sin(q) * .062f * long_, .074f * Cos(q) + .003f * Maker.Wave(Cos(a) * Sin(q) * 5, Sin(a) * Sin(q) * 5, 1047), Sin(a) * Sin(q) * .052f); }, 34, 16, Vector3.UnitY, (u, v) => new(u * .3f, v * .1f), (_, _) => new(1.9f, 2.0f, 2.2f, 1), (u, v, n) => { var o = new Vector3(Cos(u * Tau) * Sin(v * PI / 2), Cos(v * PI / 2), Sin(u * Tau) * Sin(v * PI / 2)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        foreach (int s in (int[])[-1, 1]) { m.Sheet(Looks.Leafy, (u, v) => new(.030f - v * .090f, .068f + .020f * Sin(v * PI) + .034f * v, s * .014f + (u - .5f) * .030f * Sin(PI * Clamp(v, .04f, .97f)) + s * .012f * v), 6, 12, Vector3.UnitY, (u, v) => new(u * .02f, v * .06f), (_, _) => new(.50f, .95f, .32f, 1)); m.Add(Looks.Fruit, Solid.Sphere(.0085f, 10, 8).Mesh, Matrix4x4.CreateTranslation(.060f, .046f, s * .022f), new(1.2f, .15f, .10f)); }
    }, 1);
    private static float Clamp(float x, float a, float b) => Math.Clamp(x, a, b);

    // ---------------------------------------------------------------- the two of them

    private static Plot? _bath, _isaku;
    private static Plot Bath => _bath ??= new(Yunomori.Hall_, 2.05f, [2, 3]); private static Plot Isaku => _isaku ??= new(Yunomori.Fishers, 1.35f, [1]);
    private static Homestead Made(string id, Plot at, Action<Maker, Maker> build, Homestead house) => new() { House = new House(id, (shell, fine, _) => build(shell, fine), at.X) { Plain = 16, Casts = 0, FineLayer = Shades.Fine }, At = house.At, Turn = house.Turn, Walls = () => Walls(at), Room = new(at.X, 0, at.Z), Near = 12, Shut = true, Hearth = house.Hearth, Lamps = house.Lamps, Late = id == "yunomori-dressing" ? 3 : 1 };
    /// <summary>Added to the other homes, which follow light through their rooms and open the eyes of whoever comes in.</summary>
    public static readonly Homestead[] All =
    [
        Made("yunomori-dressing", Bath, Dressing, new() { House = null!, At = Bath.House.At.At, Turn = Bath.House.At.Turn, Lamps = [(Lamp + new Vector3(0, -.08f, 0), new Vector3(1, .58f, .27f) * 2.6f, 12, true), (Stones + new Vector3(0, .62f, 0), new Vector3(1, .36f, .12f) * .34f, 4, false), (new(0, 1.55f, -1.9f), new Vector3(1, .60f, .30f) * .22f, 5, false), (new(-Bath.X + 1.15f, Raised + .75f, 1.55f), new Vector3(1, .60f, .30f) * .20f, 5, false)] }),
        Made("yunomori-fishers", Isaku, Fishers, new() { House = null!, At = Isaku.House.At.At, Turn = Isaku.House.At.Turn, Hearth = Fire + new Vector3(0, -.08f, 0), Lamps = [(Fire + new Vector3(.02f, .42f, .02f), new Vector3(1, .50f, .20f) * .95f, 10, true), (new(-2.92f, Raised + 1.02f, -.22f), new Vector3(1, .60f, .28f) * .26f, 7, false)] })
    ];
    public static void Ahead() { foreach (var home in All) while (home.House.Ahead()) { } _ = Tub_.Value; foreach (var thing in (House[])[Over, Hare, Hangs]) while (thing.Ahead()) { } TwoHares.Ahead(); }
    public static void Solids(Plan plan)
    {
        foreach (var plot in (Plot[])[Bath, Isaku]) Solids(plot, plan); var at = Bath.House.At; float x = Bath.X; at.Solid(plan, 0, Screen - .12f, x * 2, .30f, Raised, Top); at.Solid(plan, -x + .24f, .75f, .50f, 2.5f, Raised, 2.0f); at.Solid(plan, x - .62f, 1.42f, 1.1f, .9f, Raised, 1.6f); at.Solid(plan, Stones.X, Stones.Z, 1.0f, .75f, Raised, .95f); at.Solid(plan, Reasons.Bundle.X, Reasons.Bundle.Z, .80f, .38f, Raised, 1.05f); at.Solid(plan, 2.0f, Screen + .24f, 1.3f, .32f, Raised, 1.1f);
        at = Isaku.House.At; at.Solid(plan, Fire.X, Fire.Z, .92f, .92f, Raised, .85f); at.Solid(plan, -3.0f, -.30f, .8f, .45f, Raised, 1.3f); at.Solid(plan, -2.35f, Isaku.Z - .45f, .95f, .40f, Entry, 1.0f); at.Solid(plan, Bed.X, Bed.Z, 1.0f, 1.75f, Raised, .72f);
    }

    private static readonly House Hangs = new("yunomori-room-lamp", (m, _, _) => Dress.Lantern(m, default, .16f, Looks.Lit, .36f), 1);
    private static readonly PuffField Mist = new(90, new PuffStyle { Erosion = .45f, Translucency = .8f, Billows = 1.4f, Strokes = 1 });
    /// <summary>What moves in the rooms, and who is there.</summary>
    /// <summary>The map of what falls is too coarse for a wall of paper, and the wind would leave a line of snow at its foot. Whoever is inside sees a dry floor.</summary>
    public static WeatherShelter? Roof(Canvas canvas, Weather weather)
    {
        const float high = .9f; if (!Within(canvas)) return null;
        var home = All.MinBy(h => Vector3.DistanceSquared(canvas.Eye, h.On(0, 1, 0)))!; var floor = home.On(0, Raised, 0); var low = floor; var top = floor;
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) { var p = home.On(x * home.Room.X, Raised, z * home.Room.Z); low = Vector3.Min(low, p); top = Vector3.Max(top, p); }
        // The way of a flake is slanted, so the roof reaches as far into the wind as it needs.
        var way = weather.Wind / weather.FallSpeed * (high + Raised); var into = new Vector3(-way.X, 0, -way.Y); var rim = new Vector3(.12f, 0, .12f);
        return new(Vector3.Min(low, low + into) - rim + new Vector3(0, high, 0), Vector3.Max(top, top + into) + rim + new Vector3(0, high + .1f, 0));
    }
    /// <summary>Whether the eye is in one of the two rooms, from where only a doorway of the village is seen.</summary>
    public static bool Within(Canvas canvas) => All.Any(h => { var p = canvas.Eye - h.On(0, 0, 0); return Abs(p.X) < h.Room.X && Abs(p.Z) < h.Room.Z && p.Y < Top + .6f; });
    /// <summary>Where Shino sits, and whether she does.</summary>
    public static Vector3 Shino => Bath.House.At.On(Bath.X - .60f, Raised + .985f, 1.46f);
    public static bool Counts(ProjectGame w) => w.Hour is > 6 and < 22.5f && !ColdWater.Night(w);
    /// <summary>Whether the fishers are in their house, and whether the old man is at his fire. In the morning he sits on the ice, but whoever wakes in his house sees him before he goes.</summary>
    internal static bool Home(ProjectGame w) => w.Hour is not (> 15 and < 21.5f) and not (> 1 and < 6) && !ColdWater.Night(w);
    internal static bool Sits(ProjectGame w) => Home(w) && !Fishing.Here(w);
    internal static Vector3 AtFire => Isaku.House.At.On(Fire.X - .86f, Raised + .028f, Fire.Z - .05f);
    public static void Draw(Canvas canvas, ProjectGame game)
    {
        var bath = Bath.House.At; float far = Vector3.Distance(canvas.Eye, bath.On(0, 1, 0)); if (far < 40)
        {
            Hangs.Draw(canvas, Matrix4x4.CreateTranslation(Lamp) * bath.Place, RenderPass.Color, light: float.Lerp(Homestead.Glow(canvas) * .5f, .14f, Math.Clamp((5 - far) / 3, 0, 1)));
            canvas.Scene.Batches.Add(new(Tub_.Value, [new(bath.Place, Vector4.One)]) { StaticTransforms = true, Id = "yunomori-tub", Passes = RenderPass.Color, Layers = Shades.Fine }); Mist.Clear(); float time = canvas.Time;
            for (int i = 0; i < 60; i++) { float life = 5 + 3 * Dice(i + 700), clock = time / life + Dice(i + 720), age = clock - Floor(clock), a = Dice(i * 31 + (int)clock * 17), size = float.Lerp(.5f, 1.3f, age); bool slips = i % 4 == 0; var p = bath.On((a - .5f) * (slips ? 1.9f : 5), Raised + .55f + (slips ? .45f : 1.1f) * age, slips ? float.Lerp(-1.2f, .35f, age) : float.Lerp(-3.0f, -1.2f, Dice(i + 740))); float seen = (slips ? .16f : .26f) * Sin(age * PI) * Math.Clamp((Vector3.Distance(p, canvas.Eye) - size * .5f) / 1.2f, 0, 1); if (seen > .01f) Mist.Add(new Puff(p, size, new(.60f, .62f, .64f), seen, a, 0, .3f + .6f * age, time - age * life, size * 1.4f)); }
            if (Mist.Count > 0) Mist.Draw(canvas.Scene);
            // Shino sits where everybody has to pass, and counts. Whoever comes in with a blade she looks at, all the way to the shelf.
            if (far < 16 && Counts(game))
            {
                var seat = Shino; var over = Vector3.Normalize(bath.On(-1, 0, -.18f) - bath.On(0, 0, 0)); // While she still owes something she looks up from the counting as soon as somebody stands in the door.
                bool owes = Tale.Givers.Waits(game, "shino"), sees = Vector3.Distance(canvas.Eye, seat) < (owes ? 11 : 5.5f) && Vector3.Dot(Vector3.Normalize(canvas.Eye - seat), over) > (owes ? -.6f : -.2f);
                Folk.People.Draw(canvas, new("shino", seat, over, sees ? canvas.Eye : bath.On(.2f, Raised + .3f, .9f), true, Neighbours.Says(game, "shino").Text, Neighbours.Says(game, "shino").Since, Within: true));
            }
        }
        var home = Isaku.House.At; if (Vector3.Distance(canvas.Eye, home.On(0, 1, 0)) > 30) return; Over.Draw(canvas, home.Place, RenderPass.Color); TwoHares.Draw(canvas, game, Hare);
        if (!Home(game)) return; Vector3 Way(float x, float z) => Vector3.Normalize(home.On(x, 0, z) - home.On(0, 0, 0)); var fire = home.On(Fire.X, Raised + .3f, Fire.Z);
        var (says, since) = TwoHares.Isaku(game); if (says == null) (says, since) = Neighbours.Says(game, "isaku"); if (Sits(game)) Folk.People.Draw(canvas, new("isaku", AtFire, Way(1, 0), says != null && !says.Contains("Seven winters") ? canvas.Eye : fire, true, says, since, Within: true)); if (!Tale.Parting.Abroad(game)) Folk.People.Draw(canvas, new("tokuji", home.On(Fire.X, Raised + .028f, Fire.Z - .88f), Way(0, 1), home.On(Fire.X - .86f, Raised + .8f, Fire.Z), true, Within: true));
    }
}
