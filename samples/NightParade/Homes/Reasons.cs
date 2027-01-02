using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;
using Rooms = MantisProject.Pass.Rooms;

namespace MantisProject.Homes;

/// <summary>
/// What makes it worth to go into a house that nobody sends you to. Art/rooms.cs walks into every room of the island and says where the hands find nothing.
/// At the lamp lighter's one fills the lantern with good oil: the next throw burns twice as long and wounds twice as much. In the bath of Yunomori hot stones lie ready in a cloth, and one keeps the hands warm for ten minutes of snow.
/// In the miller's house the kettle hangs over the fire, and on the floor lies what his daughter has drawn: how one meets a kappa.
/// In the room behind his hearth stands a tray for the son who does not come home, and in the one before it lies the book with the bags.
/// Facts: "mill.tray" and "mill.book", "lamp.oil" as long as the good oil is in the lantern, "stone.warm" the seconds for which the stone still is, "mill.drawing".
/// </summary>
internal static class Reasons
{
    // ---------------------------------------------------------------- the stone from the bath

    private const int Stays = 600;
    /// <summary>Whether a warm stone lies in the sleeve.</summary>
    public static bool Warms(ProjectGame w) => w.Fact("stone.warm") != "";
    public static void Tick(ProjectGame w)
    {
        if (w.Tick < 40 && (w.Staged ?? Show.Stage)?.StartsWith("reasons:") == true) (w.Hunter.Pitch, w.Hunter.PitchBefore, w.Hunter.Health) = (_tilt, _tilt, 40);
        if (w.Since % 600 != 0 || !Warms(w)) return; int left = (int.TryParse(w.Fact("stone.warm"), out int n) ? n : 0) - 10; if (left > 0) { w.Facts["stone.warm"] = left.ToString(); return; }
        w.Facts.Remove("stone.warm"); w.Cue("stone", w.Hunter.Feet, .4f); if (w.LineTicks <= 0) w.Tell("The stone in your sleeve is cold. You leave it by the road.", 260);
    }

    // ---------------------------------------------------------------- what the hands do

    /// <summary>The drawing hangs over the chest, straight across from the door, where the light of the hearth falls. The stone lies on a stand between the door and the coals, and the oil stands under the board of the lamp lighter.</summary>
    private static readonly Vector3 Drawn = new(.62f, 1.98f, -Farmhouse.Z + .125f); internal static readonly Vector3 Bundle = new(1.45f, Rooms.Raised + .43f, .20f);
    /// <summary>Counted from the edge of the boards and from the back wall.</summary>
    internal static readonly Vector3 Feast = new(1.12f, Dwelling.Earth + .62f, .34f);
    private static bool Near(Vector3 eye, Vector3 at, float far) => Vector3.DistanceSquared(eye, at) < far * far;
    /// <summary>Whether the sandals from below the pond have come home, or whoever wears them has been there.</summary>
    private static bool Fetched(ProjectGame w) => w.Fact("under.end") is "fetched" or "kept";
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null) yield break; var feet = w.Hunter.Feet; var mill = Homestead.Mill;
        if (Near(feet, mill.At with { Y = feet.Y }, 9))
        {
            if (w.Fact("mill.drawing") == "") yield return new("mill.drawing", mill.On(Drawn.X, Drawn.Y, Drawn.Z + .02f), "Look at the drawing", g => { g.Facts["mill.drawing"] = "1"; g.Cue("paper", g.Hunter.Eyes, .5f); g.Tell("A child has drawn it. She bows, and the green one has to bow too. Its head is a bowl, and the water runs out.", 420); }) { Reach = 2.6f };
            bool home = Fetched(w); yield return new("mill.tray", mill.On(Farmhouse.Tray.X, Farmhouse.Tray.Y + .1f, Farmhouse.Tray.Z), home ? "Look at the small bed" : "Look at the small tray", g => { bool first = g.Fact("mill.tray") == ""; g.Facts["mill.tray"] = "1"; g.Cue(home ? "cloth" : "wood", g.Hunter.Eyes, .3f); g.Tell(home ? "Nobody sets a tray here any more. The cover has a hollow beside the jacket, where somebody has sat for a long time." : first ? "Rice, and it still steams. The chopsticks are for a small hand, but the bed has not been slept in for a long time." : "Somebody sets it anew each morning.", first || home ? 420 : 240); }) { Reach = 2.0f };
            yield return new("mill.book", mill.On(Farmhouse.Ledger.X, Farmhouse.Ledger.Y, Farmhouse.Ledger.Z), "Read the miller's book", g => { g.Facts["mill.book"] = "1"; g.Cue("paper", g.Hunter.Eyes, .5f); g.Tell("A stroke for each bag. Nineteen in the month of the rains, and forty in the seventh, when the brook was dry.", 400); }) { Reach = 2.0f };
            if (w.Hunter.Health < 100) yield return new("mill.kettle", mill.On(Farmhouse.Fire.X, Farmhouse.Raised + .46f, Farmhouse.Fire.Z), "Drink from the kettle", g => { g.Hunter.Health = 100; g.Cue("pour", g.Hunter.Eyes, .7f); g.Cue("gulp", g.Hunter.Eyes, .5f); g.Tell("Barley, roasted nearly black. It goes down into your fingers, and nothing hurts any more.", 300); }) { Reach = 2.3f };
        }
        var bath = Rooms.All[0]; if (Near(feet, bath.At with { Y = feet.Y }, 7)) yield return new("bath.basket", bath.On(Rooms.Hers.X, Rooms.Hers.Y, Rooms.Hers.Z), "Look into the grey basket", g => { g.Cue("cloth", g.Hunter.Eyes, .4f); bool first = g.Fact("bath.basket") == ""; g.Facts["bath.basket"] = "1"; g.Tell(first ? "A white robe, folded small. The dust on it lies as thick as snow, and all the other baskets are wiped each evening." : "The white robe. Nobody has come back for it.", first ? 420 : 240); }) { Reach = 2.0f };
        if (!Warms(w) && Near(feet, bath.At with { Y = feet.Y }, 7)) yield return new("bath.stone", bath.On(Bundle.X, Bundle.Y + .12f, Bundle.Z), "Put a hot stone into your sleeve", g => { g.Facts["stone.warm"] = Stays.ToString(); g.Cue("stone", g.Hunter.Eyes, .5f); g.Cue("cloth", g.Hunter.Eyes, .7f); g.Tell("Each house takes one home at night. As long as it is warm, the snow does not get into your hands.", 360); }) { Reach = 2.2f };
    }

    /// <summary>At the lamp lighter's, where three jars stand on the bench.</summary>
    public static void Oil(ProjectGame g) { g.Facts["lamp.oil"] = "1"; g.Cue("pour", g.Hunter.Eyes, .8f); g.Tell("Good oil, the one for feast days. The next time you throw your lantern, it burns twice as hot.", 340); }

    /// <summary>"reasons:oil", "reasons:stone", "reasons:basket", "reasons:drawing" and "reasons:kettle" stand before each of them.</summary>
    private static float _tilt;
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string which = words.Length > 1 ? words[1] : "oil"; var a = Three.All[0];
        var (home, from, to) = which switch { "stone" => (Rooms.All[0], new Vector3(1.0f, .6f, 1.65f), Bundle), "basket" => (Rooms.All[0], Rooms.Hers with { X = Rooms.Hers.X + 1.15f, Y = .6f }, Rooms.Hers), "drawing" => (Homestead.Mill, new(.30f, Farmhouse.Raised, -1.35f), Drawn), "tray" => (Homestead.Mill, new(3.25f, Farmhouse.Raised, -.55f), new(4.7f, 1.35f, -3.0f)), "toys" => (Homestead.Mill, new(4.0f, Farmhouse.Raised, -1.3f), new(6.2f, 1.3f, -1.8f)), "book" => (Homestead.Mill, new(5.4f, Farmhouse.Raised, .75f), new(3.7f, 1.1f, 3.1f)), "kettle" => (Homestead.Mill, new(-.30f, Farmhouse.Raised, 1.75f), Farmhouse.Fire), _ => (a.Home, new Vector3(a.Edge + .85f, Dwelling.Earth, -.30f), new Vector3(a.Edge + Feast.X, 1.1f, -a.Z + Feast.Z)) };
        // "reasons:stone:door" and so on: the first look into the room, one step behind the threshold.
        if (words.Contains("door")) (from, to) = which switch { "stone" => (new Vector3(.45f, .3f, Rooms.All[0].Room.Z - .45f), new Vector3(.9f, 1.3f, 0)), "oil" => (new(a.Left + .5f, Dwelling.Earth, a.Z - .45f), new(a.Left + .7f, 1.3f, -a.Z)), _ => (new(-.42f, Farmhouse.Raised, Farmhouse.Z + .55f), new(.3f, 1.5f, -Farmhouse.Z)) };
        var at = home.On(from.X, from.Y, from.Z); var way = home.On(to.X, 0, to.Z) - home.On(from.X, 0, from.Z); _tilt = -Atan2(from.Y + 1.55f - to.Y, new Vector2(way.X, way.Z).Length()); return (at, Atan2(-way.X, -way.Z));
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Look Colour = new("washi", new Wear(.1f, 0) { Uneven = .5f, Both = true, Tint = new(1, 1, 1, .1f) });
    /// <summary>Two who bow to each other, painted with a brush that is too thick, on paper that has been folded once.</summary>
    private static readonly House Drawing = new("mill-drawing", (m, _, _) =>
    {
        const float wide = .46f, deep = .33f; static float Up(float x, float z) => .003f + .010f * Exp(-x * x * 900) + .018f * Pow(Max(0, x / .23f), 8) * (z < 0 ? 1 : .4f);
        m.Sheet(Looks.Sheet, (u, v) => { float x = (u - .5f) * wide, z = (v - .5f) * deep; return new(x, Up(x, z), z); }, 30, 14, Vector3.UnitY, (u, v) => new(u * wide, v * deep), (_, _) => new(1.08f, 1.02f, .90f, 1)); int layer = 0;
        // A stroke through points of the paper: X to the right, and the second number up. It is thick where the child has pressed.
        void Stroke(Vector3 ink, float thick, params (float X, float Y)[] way)
        {
            float over = .0008f + .0003f * layer++; Vector2 P(int i) { var (x, y) = way[Math.Clamp(i, 0, way.Length - 1)]; return new(x, -y); }
            Vector2 On(float t) { t *= way.Length - 1; int i = Math.Min((int)t, way.Length - 2); float f = t - i; Vector2 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2); return .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f); }
            m.Sheet(Colour, (u, v) => { var p = On(v); var to = On(Min(1, v + .02f)) - On(Max(0, v - .02f)); to = Vector2.Normalize(to); float w = thick * (.62f + .38f * Sin(PI * Min(1, v * 1.15f + .12f))) * (1 + .12f * Maker.Wave(v * 9, layer * 3.1f, 5571)); var q = p + new Vector2(-to.Y, to.X) * (u - .5f) * w; return new(q.X, Up(q.X, q.Y) + over, q.Y); }, 2, 6 * way.Length, Vector3.UnitY, (u, v) => new(u * .02f, v * .2f), (u, v) => new(ink * (.86f + .28f * Maker.Dice((int)(v * 40) + layer * 50, 5572)), 1));
        }
        Vector3 green = new(.20f, .36f, .13f), blue = new(.12f, .25f, .46f), black = new(.05f, .045f, .045f), plum = new(.40f, .16f, .26f);
        // The pond behind them.
        Stroke(blue * 1.7f, .012f, (.03f, -.110f), (.07f, -.100f), (.11f, -.112f), (.15f, -.100f), (.20f, -.108f)); Stroke(blue * 1.7f, .010f, (.05f, -.132f), (.09f, -.124f), (.13f, -.134f), (.18f, -.124f));
        // The girl: a kimono like a tent, folded forward in the middle, and hair.
        Stroke(plum, .050f, (-.135f, -.095f), (-.140f, -.040f), (-.130f, .015f)); Stroke(plum, .040f, (-.130f, .010f), (-.105f, .030f), (-.070f, .030f)); Stroke(black, .036f, (-.074f, .042f), (-.056f, .038f), (-.044f, .022f)); Stroke(black, .007f, (-.092f, .020f), (-.090f, -.010f), (-.084f, -.036f)); Stroke(black, .008f, (-.148f, -.100f), (-.148f, -.122f)); Stroke(black, .008f, (-.122f, -.100f), (-.122f, -.122f));
        // The green one bows lower. Its back is a shell, its head a bowl, and what was in it runs down in blue drops.
        Stroke(green, .052f, (.160f, -.080f), (.168f, -.030f), (.150f, .020f)); Stroke(green * .6f, .026f, (.186f, -.060f), (.196f, -.010f), (.172f, .040f)); Stroke(green, .034f, (.150f, .018f), (.118f, .030f), (.086f, .014f)); Stroke(green, .042f, (.078f, .014f), (.060f, .000f), (.050f, -.014f)); Stroke(green, .010f, (.112f, .010f), (.108f, -.026f), (.102f, -.056f)); Stroke(green, .010f, (.176f, -.084f), (.180f, -.104f)); Stroke(green, .010f, (.150f, -.084f), (.146f, -.104f));
        Stroke(black, .006f, (.064f, .040f), (.040f, .022f), (.030f, -.006f)); Stroke(blue, .013f, (.056f, .042f), (.030f, .026f), (.020f, -.006f), (.018f, -.040f)); foreach (var (x, y) in ((float, float)[])[(.012f, -.060f), (.026f, -.074f), (.008f, -.090f)]) Stroke(blue, .010f, (x, y + .008f), (x, y - .006f));
        // Beside them, in signs as large as a child writes them: bow.
        Stroke(black, .007f, (-.205f, .130f), (-.175f, .134f)); Stroke(black, .007f, (-.190f, .148f), (-.191f, .100f)); Stroke(black, .007f, (-.208f, .112f), (-.174f, .114f));
    }, .5f) { Joined = 0 }, Wrapped = new("bath-stone", (m, _, _) => Knotted(m, 1.45f, new(1.9f, 1.15f, .30f)), .4f) { Casts = 1 };

    /// <summary>A stone in a cloth whose four corners are knotted on top.</summary>
    internal static void Knotted(Maker m, float s, Vector3 tint)
    {
        m.Turned(Cloth, default, [new(0, 0), new(.072f * s, .004f), new(.096f * s, .032f * s), new(.084f * s, .070f * s), new(.034f * s, .092f * s), new(.024f * s, .100f * s), new(0, .104f * s)], tint, 26, null, .012f);
        for (int k = 0; k < 4; k++) { float a = k * PI / 2 + .5f; var o = new Vector3(Cos(a), 0, Sin(a)); var side = new Vector3(-o.Z, 0, o.X); m.Sheet(Cloth, (u, v) => new Vector3(0, (.098f + .050f * Sin(v * 2.2f)) * s, 0) + o * (.090f * v * s) + side * ((u - .5f) * .075f * s * Sin(PI * Min(1, .25f + v * .8f)) * (1.05f - v)), 4, 8, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, v) => new(tint * (.9f + .2f * v), 1)); }
    }
    private static readonly Look Cloth = new("canvas", new Wear(.10f, 0) { Both = true, Uneven = .4f });

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var mill = Homestead.Mill; if (Near(canvas.Eye, mill.At with { Y = canvas.Eye.Y }, 16)) Drawing.Draw(canvas, Matrix4x4.CreateScale(1.9f, 1, 1.9f) * Matrix4x4.CreateRotationX(PI / 2) * Matrix4x4.CreateRotationZ(-.03f) * Matrix4x4.CreateTranslation(Drawn) * mill.Place, RenderPass.Color);
        if (!Fetched(w) && Near(canvas.Eye, mill.At with { Y = canvas.Eye.Y }, 12)) Farmhouse.Meal.Draw(canvas, Matrix4x4.CreateTranslation(Farmhouse.Tray) * mill.Place);
        var bath = Rooms.All[0]; if (!Warms(w) && Near(canvas.Eye, bath.At with { Y = canvas.Eye.Y }, 14)) Wrapped.Draw(canvas, Matrix4x4.CreateRotationY(1) * Matrix4x4.CreateTranslation(Bundle) * bath.Place);
    }
}
