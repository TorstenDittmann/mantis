using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// The two landings of the reed ferry, the same boards on both shores. In the west one waits under a roof of reeds, where every crossing is scratched into a board. In the
/// east straw sandals stand on the boards in pairs, toes to the water. Numbers of a landing: Z out along the way of the boat, X to the side where the boards lie, Y from the water up.
/// </summary>
internal static class Landings
{
    public const float High = .47f, Near = 1.10f, Wide = 1.36f, From = -6.6f, To = 6.9f, Middle = Near + Wide / 2;
    internal readonly record struct End(Vector3 At, Vector3 Ahead)
    {
        public float Turn => Atan2(Ahead.X, Ahead.Z);
        public Vector3 On(float x, float y, float z) => new(At.X + Ahead.Z * x + Ahead.X * z, Lagoon.Level + y, At.Z - Ahead.X * x + Ahead.Z * z);
        public Matrix4x4 Place => Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(On(0, 0, 0));
        /// <summary>How high the land lies over the water.</summary>
        public float Low(float x, float z) { var p = On(x, 0, z); return Ground.Height(p.X, p.Z) - Lagoon.Level; }
    }
    private static End Of(Vector3 a, Vector3 b) => new(a, Exact.Unit(Exact.Flat(b - a)));
    public static readonly End West = Of(Lagoon.Way[0], Lagoon.Way[1]), East = Of(Lagoon.Way[^1], Lagoon.Way[^2]);

    private static readonly Look Trodden = new("cedar", new Wear(.45f, .30f, .20f, .8f) { Uneven = 1, Tint = new(.92f, .84f, .74f, 1) }), Pile = new("cedar", new Wear(.7f, .5f, .35f, .7f) { Uneven = 1, Relief = 1.4f, Tint = new(.44f, .40f, .35f, 1) }), Board = new("hinoki", new Wear(.45f, .4f, .04f, .3f) { Uneven = .8f, Tint = new(.50f, .47f, .42f, 1) }), Soaked = new("straw", new Wear(.2f, 0) { Uneven = .4f, Tint = new(.17f, .14f, .09f, .9f) });
    /// <summary>How far a point is from the boards of the nearer landing and from the grass before them, where the reeds are cut.</summary>
    public static float Off(float x, float z)
    {
        float best = 99; foreach (var end in (End[])[West, East]) { var (dx, dz) = (x - end.At.X, z - end.At.Z); float across = dx * end.Ahead.Z - dz * end.Ahead.X, along = dx * end.Ahead.X + dz * end.Ahead.Z, half = along < -1 ? 2.6f : Wide / 2, mid = along < -1 ? 1.1f : Middle; best = Min(best, Max(Abs(across - mid) - half, Max(From - 6 - along, along - To))); }
        return best;
    }
    private static float Dice(int k) => Maker.Dice(k, 1020);

    /// <summary>The board on which one knocks for the boat, where the lamp hangs, and the roof.</summary>
    public static readonly Vector3 Knock = new(3.05f, 1.55f, -4.6f), Lamp = new(2.86f, 2.02f, 5.75f), Roof = new(5.0f, 0, -8.6f);
    private static float Stand => Ground.Height(West.On(Roof.X, 0, Roof.Z).X, West.On(Roof.X, 0, Roof.Z).Z) - Lagoon.Level + .10f;

    public static readonly House InWest = new("ferry-west", (m, fine, _) => { Boards(m, fine, West, 0); Knocker(m, fine, West); Shelter(m, fine); if (!m.Coarse) m.Less(.6f); }, 11) { Plain = 45 };
    public static readonly House InEast = new("ferry-east", (m, fine, _) => { Boards(m, fine, East, 300); Knocker(m, fine, East); Left(m, fine); if (!m.Coarse) m.Less(.6f); }, 9) { Plain = 45 };

    public static void Solids(Plan plan)
    {
        foreach (var end in (End[])[West, East])
        {
            plan.Box(end.On(Middle, High - .35f, (From + To) / 2), new(Wide, .35f, To - From), end.Turn, default); plan.Post(end.On(Lamp.X - .30f, 0, Lamp.Z), .10f, 3); foreach (int s in (int[])[-1, 1]) plan.Post(end.On(Knock.X, 0, Knock.Z + s * .42f), .08f, 3);
        }
        float low = Stand; void Box(float x, float z, float wide, float deep, float from, float high) => plan.Box(West.On(Roof.X + x, low + from, Roof.Z + z), new(wide, high, deep), West.Turn, default);
        Box(1.02f, 0, .16f, 2.9f, -.4f, 2.4f); Box(.62f, 0, .50f, 2.3f, -.4f, .85f); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) plan.Post(West.On(Roof.X + x * 1.0f, low - .5f, Roof.Z + z * 1.45f), .09f, 2.6f);
    }

    private static void Boards(Maker m, Maker fine, End end, int seed)
    {
        float z = From; for (int k = seed; z < To - .02f; k++)
        {
            float w = Min(.14f + .13f * Dice(k), To - z), at = z + w / 2; z += w + .010f + .014f * Dice(k + 900); if (k == seed + 58) continue; float a = Near - .10f * Dice(k + 1000), b = Near + Wide + .12f * Dice(k + 1100);
            m.Timber(Trodden, new(a, High - .026f + .014f * (Dice(k + 1200) - .5f), at), new(b, High - .026f + .014f * (Dice(k + 1300) - .5f), at + .02f * (Dice(k + 1400) - .5f)), w, .046f, Vector3.UnitZ, new Vector3(1, .97f, .92f) * (.68f + .5f * Dice(k + 1500)), .0035f, default, .009f);
        }
        foreach (float x in (float[])[Near + .20f, Near + Wide - .20f]) m.Log(Pile, new(x, High - .125f, From + .1f), new(x, High - .125f, To - .1f), .065f, .058f, default, new(1.1f, 1.02f, .94f), .06f, 10);
        for (int i = 0; i < 6; i++)
        {
            float at = From + 1.5f + i * 2.42f; bool last = i == 5; foreach (int s in (int[])[0, 1])
            {
                float x = s == 0 ? Near + .06f : Near + Wide + .02f, top = last || i == 3 && s == 1 ? High + .52f + .1f * s : High - .20f, low = Min(end.Low(x, at) - .5f, -.2f); m.Log(Pile, new(x + .10f * (Dice(i * 2 + s + seed + 20) - .5f), low, at), new(x, top, at), .078f, .066f, new(.03f, 0, .02f), new Vector3(1, .96f, .9f) * (.8f + .4f * Dice(i * 2 + s + seed)), .08f, 12);
                if (top > High) { fine.Lash(Looks.Rope, new(x, High + .20f, at), Vector3.UnitY, .071f, .011f, 5); if (s == 0) fine.Lash(Looks.Rope, new(x, High + .34f, at), new(.1f, 1, 0), .069f, .009f, 3); }
            }
            m.Log(Pile, new(Near - .10f, High - .24f, at), new(Near + Wide + .16f, High - .24f, at), .058f, .050f, default, null, .06f, 9);
        }
        // The lamp hangs from a cane that somebody has bent over the water.
        m.Tube(Looks.Smoked, [new(Lamp.X - .32f, Min(end.Low(Lamp.X, Lamp.Z), 0) - .4f, Lamp.Z), new(Lamp.X - .30f, 1.2f, Lamp.Z), new(Lamp.X - .27f, 2.2f, Lamp.Z), new(Lamp.X - .16f, 2.42f, Lamp.Z), new(Lamp.X + .04f, 2.36f, Lamp.Z)], t => .036f - .018f * t, new(.9f, .84f, .76f), 9, null, 0, true); m.Cord(Looks.Rope, .003f, new Vector3(Lamp.X, 2.35f, Lamp.Z), new Vector3(Lamp.X, Lamp.Y + .16f, Lamp.Z)); fine.Lash(Looks.Rope, new(Lamp.X - .30f, High + .05f, Lamp.Z), Vector3.UnitY, .036f, .008f, 6);
    }

    /// <summary>A thick board between two posts, with a hollow that a thousand people have beaten into it, and the mallet on its cord.</summary>
    private static void Knocker(Maker m, Maker fine, End end)
    {
        var k = Knock; float low = end.Low(k.X, k.Z) - .4f; foreach (int s in (int[])[-1, 1]) m.Log(Pile, new(k.X, low, k.Z + s * .42f), new(k.X, k.Y + .48f, k.Z + s * .42f), .052f, .044f, new(0, 0, .02f), new(1.2f, 1.1f, 1), .06f, 10);
        m.Timber(Pile, new(k.X, k.Y + .40f, k.Z - .56f), new(k.X, k.Y + .40f, k.Z + .56f), .075f, .06f, Vector3.UnitY, new(1.25f, 1.15f, 1.02f), .004f, default, .01f); foreach (int s in (int[])[-1, 1]) fine.Cord(Looks.Rope, .006f, new Vector3(k.X, k.Y + .40f, k.Z + s * .19f), new Vector3(k.X, k.Y + .15f, k.Z + s * .17f));
        m.Sheet(Board, (u, v) => { float y = (v - .5f) * .32f, z = (u - .5f) * .56f, r = y * y / .0042f + z * z / .0075f; return new(k.X - .026f + .020f * Exp(-r), k.Y + y, k.Z + z); }, 28, 18, -Vector3.UnitX, (u, v) => new(u * .56f, v * .32f), (u, v) => { float y = (v - .5f) * .32f, z = (u - .5f) * .56f; return new(Vector3.One * (1 + .55f * Exp(-(y * y + z * z) / .006f)), 1); });
        m.Box(Board, new(.040f, .325f, .565f), new Vector3(k.X + .001f, k.Y, k.Z), new(.95f, .9f, .82f), .006f);
        fine.Cord(Looks.Rope, .004f, new Vector3(k.X - .03f, k.Y + .36f, k.Z + .40f), new Vector3(k.X - .06f, k.Y - .20f, k.Z + .41f)); fine.Tube(Looks.Rubbed, [new(k.X - .06f, k.Y - .18f, k.Z + .41f), new(k.X - .065f, k.Y - .48f, k.Z + .41f)], _ => .012f, null, 8, null, 0, true); fine.Tube(Looks.Rubbed, [new(k.X - .13f, k.Y - .47f, k.Z + .41f), new(k.X + .00f, k.Y - .47f, k.Z + .41f)], _ => .034f, new(.8f, .7f, .6f), 12, null, 0, true);
    }

    // ---------------------------------------------------------------- the west: where one waits

    public static readonly Vector3 Tally = new(Roof.X + .90f, 1.42f, Roof.Z + .10f);
    public static Vector3 Marks => West.On(Tally.X, Stand + Tally.Y, Tally.Z);
    private static readonly ThatchRoof Reeds = new() { Long = 5.6f, Deep = 4.6f, Eave = 5.75f, Ridge = 9.1f, Gable = 8.0f, Top = 3.1f, Thick = .62f };

    private static void Shelter(Maker m, Maker fine)
    {
        float y = Stand; var at = Matrix4x4.CreateTranslation(Roof.X, y, Roof.Z); float Low(float x, float z) => West.Low(Roof.X + x, Roof.Z + z) - y;
        foreach (var q in (Maker[])[m, fine]) q.At = at; var turned = Matrix4x4.CreateScale(.355f) * Matrix4x4.CreateRotationY(PI / 2) * at; m.At = fine.At = turned; Reeds.Build(m, fine, m.Coarse ? 0 : 160); m.At = fine.At = at;
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Log(Pile, new(x * 1.0f, Low(x, z * 1.45f) - .4f, z * 1.45f), new(x * .98f, 2.04f, z * 1.43f), .070f, .060f, new(.02f, 0, .02f), new(1.35f, 1.24f, 1.1f), .08f, 11);
        foreach (int x in (int[])[-1, 1]) m.Log(Pile, new(x * .98f, 2.02f, -1.72f), new(x * .98f, 2.02f, 1.72f), .060f, .052f, default, new(1.3f, 1.2f, 1.08f), .07f, 10); foreach (int z in (int[])[-1, 1]) m.Log(Pile, new(-1.25f, 2.10f, z * 1.43f), new(1.25f, 2.10f, z * 1.43f), .054f, .048f, default, new(1.3f, 1.2f, 1.08f), .07f, 10);
        // Three walls of standing reeds, tied to canes. The wind has eaten into them from below.
        void Wall(Vector3 a, Vector3 b, Vector3 out_, float high, int seed)
        {
            m.Sheet(Looks.Reed, (u, v) => { var p = Vector3.Lerp(a, b, u); float low = Low(p.X, p.Z) + .06f + .10f * Dice((int)(u * 30) + seed); return p with { Y = float.Lerp(low, high, v) } + out_ * (.012f * Sin(u * 95) + .02f * Maker.Wave(u * 9, v * 2, (uint)(1021 + seed))); }, 60, 8, out_, (u, v) => new(u * Vector3.Distance(a, b) * 1.4f, v * high), (u, v) => new(new Vector3(2.5f, 2.2f, 1.7f) * (.62f + .30f * Maker.Wave(u * 26, v, 1022) + .20f * v), 1));
            m.Sheet(Looks.Reed, (u, v) => { var p = Vector3.Lerp(a, b, u) - out_ * .035f; return p with { Y = float.Lerp(Low(p.X, p.Z) + .1f, high, v) }; }, 20, 3, -out_, (u, v) => new(u * Vector3.Distance(a, b) * 1.4f, v * high), (u, v) => new(new Vector3(2.1f, 1.85f, 1.45f) * (.65f + .30f * Maker.Wave(u * 26, v + 4, 1023)), 1));
            foreach (float h in (float[])[.55f, 1.25f, 1.85f]) if (h < high) foreach (int s in (int[])[-1, 1]) m.Bamboo(Looks.Cane, a with { Y = h } + out_ * s * .045f, b with { Y = h + .01f } + out_ * s * .045f, .013f, new(1.0f, 1.0f, .92f), 7);
            for (int i = 0; i < (m.Coarse ? 0 : 70); i++) { float u = Dice(i + seed + 400); var p = Vector3.Lerp(a, b, u) + out_ * .03f; float low = Low(p.X, p.Z); fine.Stalk(Looks.Straw, p with { Y = low + .35f + .4f * Dice(i + seed + 500) }, p with { Y = low - .02f } + out_ * (.03f + .09f * Dice(i + seed + 600)), .007f, new(.55f, .47f, .34f)); }
        }
        Wall(new(1.02f, 0, -1.45f), new(1.02f, 0, 1.45f), Vector3.UnitX, 2.0f, 0); foreach (int s in (int[])[-1, 1]) Wall(new(.02f, 0, s * 1.47f), new(1.0f, 0, s * 1.47f), new(0, 0, s), 2.0f, 40 + s * 9);
        // The bench, bright where people have waited.
        m.Timber(Boat.Hull, new(.60f, .44f, -1.15f), new(.60f, .44f, 1.15f), .36f, .05f, Vector3.UnitX, new(1.35f, 1.22f, 1.04f), .004f, default, .012f); foreach (int s in (int[])[-1, 1]) m.Log(Pile, new(.60f, Low(.6f, s * .85f) - .2f, s * .85f), new(.60f, .42f, s * .85f), .085f, .08f, default, new(1.2f, 1.1f, 1), .08f, 10);
        Things.Put(fine, new(.60f, .466f, -.72f), .3f, Things.Seat); Things.Put(m, new(.93f, 1.62f, -1.02f), -PI / 2, Things.Hat); Things.Put(m, new(.35f, Low(.35f, -1.15f), -1.15f), .4f, q => Things.Tub(q, .15f, .21f, true, .5f));
        Scratches(m, fine);
    }

    /// <summary>
    /// Two scratches for each crossing, one for the way there and one for the way back, from the line down as deep as the boat lay. Most pairs are equal.
    /// In some of them the second one is a hand longer. And in the oldest the first one is only a dot.
    /// </summary>
    private static void Scratches(Maker m, Maker fine)
    {
        float x = Tally.X - Roof.X, y = Tally.Y, z = Tally.Z - Roof.Z; m.Box(Board, new(.026f, .52f, 1.42f), new Vector3(x, y, z), new(1.45f, 1.38f, 1.25f), .004f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(x - .012f, y - .30f, z + s * .60f), new(x - .012f, y + .30f, z + s * .60f), .05f, .022f, Vector3.UnitZ);
        if (m.Coarse) return; for (int row = 0; row < 2; row++)
        {
            float line = y + .205f - row * .25f; fine.Box(Looks.Dark, new(.004f, .0035f, 1.26f), new Vector3(x - .0145f, line, z), null, .0005f);
            for (int i = 0; i < 26; i++)
            {
                if (row == 1 && i > 17) break; int k = row * 26 + i; float at = z + .60f - i * .047f, load = .058f + .016f * Dice(k + 700), back = k is 0 or 9 or 17 or 18 or 29 or 34 or 41 ? load + .085f + .02f * Dice(k + 760) : load; if (k == 0) load = .006f;
                void Cut(float to, float deep) => fine.Timber(Looks.Dark, new(x - .0145f, line, to), new(x - .0145f, line - deep, to + .003f * (Dice(k * 2 + (int)(to * 99) + 800) - .5f)), .0042f, .003f, Vector3.UnitZ, null, .0002f); Cut(at, load); Cut(at - .017f, back);
            }
        }
    }

    // ---------------------------------------------------------------- the east: what is left there

    /// <summary>Sandals of those who came down to the water and did not wait for the boat. The smallest pair is wet.</summary>
    private static void Left(Maker m, Maker fine)
    {
        for (int i = 0; i < 9; i++)
        {
            float z = -3.1f + i * .62f + .2f * Dice(i + 200), x = Near + .20f + .05f * Dice(i + 210), size = i == 6 ? .155f : .215f + .04f * Dice(i + 220); foreach (int s in (int[])[-1, 1]) Things.Put(fine, new(x + .02f * Dice(i * 2 + s + 230), High + .010f, z + s * size * .27f), PI + .16f * (Dice(i * 2 + s + 240) - .5f), q => { if (i == 6) Small(q, size); else Things.Sandal(q, size); });
        }
        static void Small(Maker q, float l) { q.Sheet(Soaked, (u, v) => { float w = l * .20f * (.86f + .14f * Cos(u * PI)) * Pow(Max(0, 1 - Pow(Abs(u * 2 - 1), 6)), .4f); return new((u - .5f) * l, .010f + .003f * Sin(u * l / .009f * PI) * (1 - Abs(v * 2 - 1)), (v * 2 - 1) * w); }, 34, 8, Vector3.UnitY, (u, v) => new(v * l * .4f, u * l), (_, _) => new(.95f, .9f, .8f, 1)); foreach (int s in (int[])[-1, 1]) q.Cord(Soaked, .0036f, new Vector3(l * .30f, .013f, 0), new Vector3(l * .12f, .036f, s * l * .12f), new Vector3(-l * .18f, .010f, s * l * .19f)); }
    }
}
