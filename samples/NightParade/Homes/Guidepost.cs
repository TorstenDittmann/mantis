using System.Numerics;
using Mantis.Rendering;
using MantisProject.Hounds;
using MantisProject.Island;
using Mantis.Game;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>
/// Where the roads part stands a post of chestnut wood under a small roof, and on it a board for each road, with the name of what lies at its end. They are older than the houses. Rain has rounded the letters, and
/// people have added to them with a knife. Whoever reads a board puts the place on the map, see <see cref="Tale.Heard"/>. The one in Tokowa is wrong: two of its boards have changed places, and their nails are new.
/// Facts: "post.PLACE.ROAD" when a board has been read.
/// </summary>
internal static class Guidepost
{
    /// <summary>A board: the road that it points along, whether that road begins here, the signs on it, what one reads, and what stands on the map then.</summary>
    private sealed record Arm(int Road, bool Begins, string Signs, string Text, params (string Place, string Note)[] Tells);
    private sealed record Post(string Id, Vector3 At, Arm[] Arms);
    private const string By = "\nA guide post";
    private static readonly Lazy<Post[]> All = new(() =>
    [
        new("momiji", Ground.On(new(-355.2f, 0, -282.0f)),
        [
            new(1, true, "長風寺", "“Monastery of the long wind.” The wood is hollow below it, where hands have wiped off the rain.", ("monastery", "“Monastery of the long wind.”" + By)),
            new(4, true, "湯森", "“Yunomori, hot water, over the pass.” Somebody has struck out “pass”, and later somebody has underlined “hot”.", ("yunomori", "“Hot water, over the pass.” The word “pass” is struck out." + By), ("gatehouse", "“The pass.” Struck out." + By)),
            new(2, true, "水車池", "“Mill pond.” Below it a knife has added: “By day.”", ("mill", "“By day.”" + By)),
            new(3, true, "海女浦", "“The reed ferry. Amagaura.” Over the letters somebody has carved a hat, and lines of rain.", ("amagaura", "A hat is carved over it, and lines of rain." + By), ("reeds", "“The ferry.”" + By)),
        ]),
        new("amagaura", Ground.On(new(-280.2f, 0, 578.8f)),
        [
            new(3, false, "紅葉", "“Momiji, by the ferry.” Somebody has carved a leaf that looks like a hand.", ("momiji", "“By the ferry.”" + By), ("reeds", "“The ferry.”" + By)),
            new(5, true, "沈寺", "“Temple, sixty steps.” Below it stands in fresh wood: “Down.”", ("temple", "“Sixty steps. Down.”" + By)),
            new(6, true, "常世", "“Tokowa, two days.” Below it, smaller: “Umbrellas, on the way. Bring it back.”", ("tokowa", "“Two days.”" + By), ("umbrellas", "“Bring it back.”" + By)),
        ]),
        new("foot", Ground.On(new(-778.6f, 0, 597.9f)),
        [
            new(10, true, "山", "“The mountain.” There is no distance on this board. All the others have one.", ("firstgate", "“The mountain.” It is the only board without a distance." + By)),
            new(6, false, "海女浦", "“Two roofs. Amagaura.” The rain begins on this side of the post, and one can see it on the wood.", ("ropeway", "“Two roofs.”" + By), ("amagaura", "The rain begins on that side of the post." + By)),
            new(6, true, "常世", "“Silk house. Tokowa.” A petal sticks to the wet wood.", ("silk", "“Silk house.”" + By), ("tokowa", "A petal stuck to the board." + By)),
        ]),
        new("tokowa", Ground.On(new(-1479.4f, 0, 579.1f)),
        [
            new(6, false, "絹", "“Silk house. The mountain. Amagaura.” This board has hung here longer than the others.", ("silk", "“Silk house.”" + By)),
            new(7, true, "人形橋", "“Doll bridge. Yunomori, by the tunnel.” The board is old. Its nail is new.", ("dolls", "“Doll bridge, by the road to the south-east.” The nail in the board was new." + By), ("tunnel", "“By the tunnel.”" + By)),
            new(8, true, "根堂", "“Hall of roots.” There are two nail holes in it that nobody has used, at least not here.", ("roots", "“Hall of roots, by the road to the north.” There were two holes too many in the board." + By)),
        ]),
        new("yunomori", Ground.On(new(-1476.2f, 0, -284.7f)),
        [
            new(4, false, "紅葉", "“Momiji.” Under it somebody has scratched a line for each week that the gate was shut. The post was not high enough.", ("momiji", "“Over the pass.”" + By), ("gatehouse", "One line for each week that it was shut." + By)),
            new(9, true, "氷城", "“Castle.” The board has been sawn off once, and nailed on again.", ("castle", "The board was sawn off once, and nailed on again." + By)),
            new(8, false, "春隧道", "“Tunnel. Tokowa.” Somebody has carved a blossom beside it who had not seen one for a long time.", ("tunnel", "A blossom is carved beside it, with six petals." + By), ("tokowa", "“Through the tunnel.”" + By)),
        ]),
    ]);

    private static float Dice(int i, uint of) => Maker.Dice(i, of);
    private static readonly Look Wood = new("cedar", new Wear(.55f, .5f, .30f) { Uneven = 1, Relief = 1.5f, Tint = new(.62f, .60f, .56f, .6f) }, .8f), Board = new("cedar", new Wear(.5f, .55f, .16f) { Uneven = .9f, Relief = 1.3f, Tint = new(.80f, .76f, .70f, .5f) }, .9f), Cut = new("lacquer", default) { Plain = new(new(.028f, .024f, .021f, 1), 0, .95f) }, Nail = new("castiron", new Wear(.6f, .5f));
    private const float High = 2.42f, Long = 1.02f, Wide = .235f;

    /// <summary>The way that a board points: to where its road is some steps further on.</summary>
    private static Vector3 Way(Post p, Arm a) { float all = Roadside.Along(a.Road, p.At).S, s = a.Begins ? 17 : all - 17; if (p.Id == "foot" && a.Road == 6) s = Roadside.Along(6, p.At).S + (a.Begins ? 17 : -17); return Exact.Unit(Exact.Flat(Roadside.On(a.Road, s) - p.At)); }
    /// <summary>How high it hangs, and where its middle is.</summary>
    private static float Up(int i) => 1.98f - i * .285f;
    private static Vector3 Middle(Post p, int i) => p.At + new Vector3(0, Up(i), 0) + Way(p, p.Arms[i]) * .58f;

    private static readonly Lazy<House[]> Made = new(() => [.. All.Value.Select(p => new House("guidepost-" + p.Id, (m, fine, _) =>
    {
        uint of = (uint)(3700 + p.Id.Length); float lean = .028f * (Dice(p.Id[0], 3701) - .5f);
        // Eight sides, cut with an axe, thicker at the foot and rotten there, with stones wedged round it.
        m.Log(Wood, new(0, -.5f, 0), new(lean * High, High, .4f * lean * High), .098f, .080f, new(.012f, 0, -.008f), null, .05f, 9); for (int i = 0; i < 8; i++) { float a = i * Tau / 8 + .4f * Dice(i, of), r = .17f + .05f * Dice(i, of + 1), size = .16f + .10f * Dice(i, of + 2); m.Stone(Looks.Field, new(Cos(a) * r, size * .16f, Sin(a) * r), new(size * 1.2f, size * .8f, size), a, .7f, new(.62f + .2f * Dice(i, of + 3)), 12); }
        // Two boards for a roof, so that the letters live longer.
        var top = new Vector3(lean * High, High, .4f * lean * High); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Shingle, top + new Vector3(-.30f, -.045f, s * .125f), top + new Vector3(.30f, -.045f, s * .125f), .285f, .026f, Vector3.Normalize(new Vector3(0, -.55f * s * s, 1 * s)), new(.62f), .006f, default, .006f);
        m.Log(Wood, top + new Vector3(-.33f, .045f, 0), top + new Vector3(.33f, .045f, 0), .030f, .028f, default, new(.7f), .06f, 8);
        for (int i = 0; i < p.Arms.Length; i++)
        {
            var arm = p.Arms[i]; var way = Way(p, arm); var out_ = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)); float up = Up(i), droop = .030f * (Dice(i, of + 4) - .35f), thick = .030f; var shift = out_ * .062f;
            // The plank goes past the post on one side, and its end is cut to a blunt point.
            Vector3 On(float x, float y, float z) => new Vector3(0, up + y - droop * x, 0) + way * x + shift + out_ * z;
            float from = -.17f, to = Long, half = Wide / 2, round = .010f; bool new_ = p.Id == "tokowa" && arm.Road is 7 or 8;
            float High_(float x) => x < to - .13f ? half + .006f * Sin(x * 17 + i) : half * Math.Max(0, (to - x) / .13f) * .92f + .012f; var tint = new Vector3(.86f + .24f * Dice(i, of + 5));
            foreach (int s in (int[])[-1, 1]) m.Sheet(Board, (u, v) => { float x = from + u * (to - from), h = High_(x), y = (v * 2 - 1) * h; return On(x, y, s * (thick / 2 - round * Pow(Abs(v * 2 - 1), 8)) + .0022f * Maker.Wave(x * 9, y * 40, of + 6)); }, 40, 14, out_ * s, (u, v) => new(u * 1.2f + i * .37f, v * .24f + i * .21f), (u, v) => new(tint * (.82f + .18f * (1 - Pow(Abs(v * 2 - 1), 6))), 1));
            foreach (int s in (int[])[-1, 1]) m.Sheet(Board, (u, v) => { float x = from + u * (to - from); return On(x, s * High_(x), (v - .5f) * (thick - 2 * round) * 1.35f); }, 40, 1, Vector3.UnitY * s, (u, v) => new(u * 1.2f, v * .03f), (_, _) => new(tint * .8f, 1));
            m.Sheet(Board, (u, v) => On(from, (u * 2 - 1) * High_(from), (v - .5f) * thick), 2, 1, -way, (u, v) => new(u * .24f, v * .03f), (_, _) => new(tint * .7f, 1)); m.Sheet(Board, (u, v) => On(to, (u * 2 - 1) * .012f, (v - .5f) * thick), 1, 1, way, (u, v) => new(u * .02f, v * .03f), (_, _) => new(tint * .9f, 1));
            foreach (float y in (float[])[-.055f, .055f]) fine.Stone(new_ ? Looks.Steel : Nail, On(-.005f, y, thick / 2 + .002f), new(.020f, .020f, .009f), i, .2f, null, 10);
            if (new_ && arm.Road == 8) foreach (float y in (float[])[-.02f, .06f]) fine.Stone(Cut, On(-.09f, y, thick / 2 + .0006f), new(.012f, .012f, .003f), i, .2f, null, 8);
            // The first sign stands on the right, as people wrote then, on both sides of the board.
            var font = Assets.Load(typeof(ProjectGame).Assembly).Font("brush"); int n = arm.Signs.Length; float each = Math.Min(.232f, .70f / n), size = Math.Min(.200f, each * .98f);
            foreach (int s in (int[])[-1, 1]) for (int k = 0; k < n; k++)
            {
                var face = out_ * s; var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, face)); float along = .52f + Vector3.Dot(right, way) * ((n - 1) / 2f - k) * each; var at = On(along, -.004f, 0) + face * (thick / 2 + .0018f);
                fine.Add(Cut, Solid.Text(arm.Signs[k].ToString(), font, size, .0010f, centered: true).Mesh, new Matrix4x4(right.X, right.Y, right.Z, 0, 0, 1, 0, 0, face.X, face.Y, face.Z, 0, at.X, at.Y, at.Z, 1), dress: false);
            }
        }
    }, 1.9f))]);

    public static IEnumerable<Action> Parts() { foreach (var house in Made.Value) yield return () => { while (house.Ahead()) { } }; }
    public static Vector3 First => All.Value[0].At;
    public static bool Stands(Vector3 p, float more) { foreach (var one in All.Value) { float dx = p.X - one.At.X, dz = p.Z - one.At.Z, r = .55f + more; if (dx * dx + dz * dz < r * r) return true; } return false; }
    /// <summary>What nobody can walk through.</summary>
    public static IEnumerable<Pillar> Solids() => All.Value.Select(p => new Pillar(p.At, .16f, High, Pillar.Post));
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        foreach (var p in All.Value)
        {
            if (Exact.Far(w.Hunter.Feet, p.At) > 5) continue;
            for (int i = 0; i < p.Arms.Length; i++) { var arm = p.Arms[i]; yield return new($"post.{p.Id}.{arm.Road}", Middle(p, i), "Read the board", g => { g.Facts[$"post.{p.Id}.{arm.Road}"] = "1"; g.Tell(arm.Text, 300); foreach (var (place, note) in arm.Tells) Tale.Heard.Tell(g, place, note); }) { Reach = 2.9f }; }
        }
    }
    public static void Draw(Canvas canvas, ProjectGame w) { for (int i = 0; i < All.Value.Length; i++) { var at = All.Value[i].At; if (canvas.Sees(at, 2.5f, 160)) Made.Value[i].Draw(canvas, Matrix4x4.CreateTranslation(at)); } }
    /// <summary>guidepost:PLACE some steps away from the post there.</summary>
    /// <summary>"guidepost:PLACE[:DEGREES]" stands before a post, "guidepost:board" before the board of Momiji with the papers from the other regions on it, and "guidepost:map" has the scroll open with some places that one has only heard of.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Length > 1 && words[1] is "board" or "map")
        {
            (w.Facts["hunt.ape"], w.Facts["hunt.wake"], w.Facts["hunt.home"], w.Facts["hunt.mill"], w.Facts["otama"], w.Facts["mill.terms"], w.Facts["walker"]) = ("bound", "none", "none", "bound", "told", "dead", "1"); foreach (string id in new[] { "den", "ridge", "lanterns", "momiji", "mill", "teahouse" }) w.Facts["seen." + id] = "1";
            var b = Tale.Town.Board(0, 1.45f); if (words[1] == "map") { foreach (var arm in All.Value[0].Arms) foreach (var (place, note) in arm.Tells) w.Facts["told." + place] = note; foreach (var paper in Tale.Town.Papers) if (paper.Place != "") w.Facts["told." + paper.Place] = paper.Note; w.Facts["told.last"] = "yunomori"; }
            var stands = Ground.On(Tale.Wake.On(13.3f, 3.2f)); var to = b - stands; return (stands, Math.Atan2(-to.X, -to.Z));
        }
        var p = All.Value.First(p => p.Id == (words.Length > 1 ? words[1] : "momiji")); float a = words.Length > 2 ? float.Parse(words[2], System.Globalization.CultureInfo.InvariantCulture) * PI / 180 : 0; var from = Ground.On(p.At + new Vector3(Sin(a), 0, Cos(a)) * 3); var d = p.At - from; return (from, Math.Atan2(-d.X, -d.Z));
    }
}
