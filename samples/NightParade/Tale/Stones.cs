using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// Somebody is one day ahead of you. Beside the road stands a parasol, under it lie two cushions, and between them a board with a game that two have begun. One cushion is empty, and it is your move.
/// You put down one stone and go on. At another place on the island the same parasol stands again, and the answer already lies on the board. Under your cup lies something from the place where it will be next.
/// Five in a row ends it. Then the board stands at the teacher's hut, and whoever walks ahead in the last night knows you. Nobody ever says who it is, and nobody is ever seen under the parasol.
/// Facts: "stones.at" is where it stands, "stones.next" where it will be, "stones.board" the 81 crossings ("." empty, "b" theirs, "w" yours), "stones.last" the newest of theirs, "stones.n" how many you have put down, "stones.used" where it has been, "stones.wait" while you have made your move here, "stones.end" won or lost.
/// </summary>
internal static class Stones
{
    internal const int Wide = 9; private const float Cell = .062f, Top = .30f; private const string Home = "hermit";
    /// <summary>Where it can stand, and what then lies under the cup at the place before.</summary>
    private static readonly (string Id, string Lies)[] Places =
    [
        ("charcoal", "A piece of charcoal, wrapped in paper."), ("reeds", "A reed, folded into a boat."), ("umbrellas", "A rib of an umbrella, split very thin."), ("salt", "One grain of salt, as large as a tooth."),
        ("silk", "A thread of silk, wound round a cherry twig."), ("tea", "A leaf of tea, smoothed out with a thumb."), ("terraces", "An ear of rice, and no grain is missing."), ("dolls", "A very small sleeve."), ("bamboo", "A slip of bamboo. It hums when one breathes on it."),
        ("icefall", "A drop of ice. It does not melt in the hand."), ("gatehouse", "A splinter from a very old beam."), ("smithy", "A nail, new and cold."), ("watch", "A bit of candle, burnt down to the hour of the ox."), ("northshore", "A piece of wood that the sea has made round."),
    ];
    private const string Soot = "Soot, from a beam that you know.";
    /// <summary>What two have played before you came. It is your move.</summary>
    internal const string Begun = "........." + "........." + "........." + "....b...." + "...bw...." + "....w...." + "........." + "........." + ".........";

    // ---------------------------------------------------------------- the game

    private static char At(string board, int x, int y) => x is < 0 or >= Wide || y is < 0 or >= Wide ? '#' : board[y * Wide + x]; private static readonly (int X, int Y)[] Ways = [(1, 0), (0, 1), (1, 1), (1, -1)];
    /// <summary>The five in a row of one colour, or nothing.</summary>
    internal static int[]? Five(string board, char who) { for (int i = 0; i < 81; i++) foreach (var (dx, dy) in Ways) if (Enumerable.Range(0, 5).All(k => At(board, i % Wide + dx * k, i / Wide + dy * k) == who)) return [.. Enumerable.Range(0, 5).Select(k => i + k * (dx + dy * Wide))]; return null; }
    /// <summary>How much a crossing is worth to one of the two: every row of five that is still open there counts, and the longer it is the more.</summary>
    private static int Worth(string board, int at, char who, bool slants = true)
    {
        int sum = 0; foreach (var (dx, dy) in Ways) for (int from = -4; from <= 0; from++) { int own = 0; bool open = true; for (int k = from; k < from + 5; k++) { char c = At(board, at % Wide + dx * k, at / Wide + dy * k); if (c == who) own++; else if (c != '.') { open = false; break; } } if (open) sum += own switch { 0 => 1, 1 => 8, 2 => slants || dx * dy == 0 ? 60 : 4, 3 => slants || dx * dy == 0 ? 420 : 20, _ => 60000 }; } return sum;
    }
    /// <summary>Until you have put down so many, they leave the last stone of a five away. Whoever looks closely sees that they could have won, and did not want to yet.</summary>
    private const int Lets = 7;
    /// <summary>What they answer. They look along the lines and across them, and seldom at a slant: whoever notices that wins.</summary>
    internal static int Answer(string board, char who = 'b', bool lets = false, bool slants = true) { char other = who == 'b' ? 'w' : 'b'; int best = -1, most = -1; for (int i = 0; i < 81; i++) { if (board[i] != '.' || lets && Five(Put(board, i, who), who) != null) continue; int own = Worth(board, i, who), his = Worth(board, i, other, slants), worth = lets ? his * 9 + Math.Min(own, 40) + (i * 37 % 7) : own * 11 + his * 9 + (i * 37 % 7); if (worth > most) (best, most) = (i, worth); } return best; }
    internal static string Put(string board, int at, char who) => board[..at] + who + board[(at + 1)..];

    // ---------------------------------------------------------------- where it stands

    private static readonly Lazy<Dictionary<string, (Vector3 At, Vector3 Front)>> Spots = new(() => Places.Select(p => p.Id).Append(Home).ToDictionary(id => id, id =>
    {
        // Beside the road shortly before the place, where the ground is flat. One sees it from the road, and the board lies across to it.
        var place = Isle.Of(id); (float Bad, Vector3 At, Vector3 Front) best = (1e9f, place.At, new(0, 0, 1)); foreach (var bed in Isle.Beds) for (int i = 1; i + 1 < bed.Count; i++)
        {
            float far = Far(bed[i], place.At); if (far < place.Radius + 5 || far > place.Radius + 60) continue; var on = Unit(Flat(bed[i + 1] - bed[i - 1])); foreach (int side in (int[])[1, -1])
            {
                var at = bed[i] + Scale(Right(on), side * 4.2f); if (Isle.RoadOff(at.X, at.Z) < 3.2f || Isle.Places.Any(q => Far(q.At, at) < q.Radius + 2) || Stands(at)) continue; float low = 1e9f, high = -1e9f; for (int k = 0; k < 9; k++) { float h = Ground.Height(at.X + (k % 3 - 1) * 1.3f, at.Z + (k / 3 - 1) * 1.3f); (low, high) = (MathF.Min(low, h), MathF.Max(high, h)); }
                float bad = (high - low) * 60 + MathF.Abs(far - place.Radius - 18) * .25f + MathF.Abs(Ground.Height(bed[i].X, bed[i].Z) - low) * 12 + (low < .4f && place.At.Y > 1 ? 40 : 0); if (bad < best.Bad) best = (bad, new(at.X, (low + high) / 2 + .02f, at.Z), Scale(Right(on), -side));
            }
        }
        return (best.At, best.Front);
    }));
    /// <summary>Whether something else stands there already: a hut, a find beside the road, or another site.</summary>
    private static bool Stands(Vector3 at) { for (int k = 0; k < 9; k++) { var p = at + new Vector3((k % 3 - 1) * 2.4f, 0, (k / 3 - 1) * 2.4f); if (Wayside.Open(p)) return true; foreach (var s in Sites.All.Each) if (s.Id != "stones" && s.Open?.Invoke(p) == true) return true; } return false; }
    internal static IEnumerable<(string Id, Vector3 At, Vector3 Eye)> Everywhere => Spots.Value.Select(s => (s.Key, s.Value.At, On(s.Key, .5f, 1.7f, 2.9f)));
    internal static bool Open(Vector3 p) => Near(p, 3.6f); internal static bool Bare(Vector3 p) => Near(p, 1.5f);
    private static bool Near(Vector3 p, float far) { foreach (var (at, _) in Spots.Value.Values) { float x = p.X - at.X, z = p.Z - at.Z; if (x * x + z * z < far * far) return true; } return false; }
    /// <summary>A point beside the board: x to the right of whoever sits on your side, z towards them.</summary>
    private static Vector3 On(string id, float x, float y, float z) { var (at, f) = Spots.Value[id]; return at + new Vector3(f.Z * x + f.X * z, y, -f.X * x + f.Z * z); }

    // ---------------------------------------------------------------- how it goes on

    private sealed class Now { public float Lit = 1, LitBefore = 1; public int Ghost = -1; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static int Count(ProjectGame w) => int.TryParse(w.Fact("stones.n"), out int n) ? n : 0; private static bool Over(ProjectGame w) => w.Fact("stones.end") != "";
    /// <summary>It begins once one has been to the mill and has gone home with somebody, and ends with the last night.</summary>
    private static bool Begins(ProjectGame w) => w.Fact("hunt.mill") is "killed" or "bound" or "settled" && w.Fact("roads.first") != "" && w.Fact("parade.end") == "" && !Eve.Cut(w) && !Bride.Waits(w);
    private static bool Used(ProjectGame w, string id) => w.Fact("stones.used").Split(',').Contains(id);
    private static bool Seen(ProjectGame w, Vector3 at) => Far(at, w.Hunter.Feet) < 170 && Dot(Unit(at - w.Hunter.Eyes), w.Hunter.Sight) > .3f;
    /// <summary>The next place: the nearest one where it has not been. When the teacher's hut is waiting, it is there.</summary>
    private static string After(ProjectGame w, string here, float least)
    {
        if (here != Home && (Over(w) || Eve.Called(w) && Count(w) > 1)) return Home; var from = here == "" ? w.Hunter.Feet : Spots.Value[here].At; if (Places.All(p => p.Id == here || Used(w, p.Id))) w.Facts["stones.used"] = here;
        return Places.Where(p => p.Id != here && !Used(w, p.Id) && Far(Spots.Value[p.Id].At, from) > least).DefaultIfEmpty(Places[0]).MinBy(p => Far(Spots.Value[p.Id].At, from)).Id;
    }
    private static string Lies(string id) { foreach (var p in Places) if (p.Id == id) return p.Lies; return Soot; }
    /// <summary>Where somebody could go who wants to see the answer, or nothing.</summary>
    internal static string? Calls(ProjectGame w) => Over(w) || w.Fact("stones.n") == "" ? null : w.Fact("stones.wait") != "" ? w.Fact("stones.next") : w.Fact("stones.at");

    internal static void Tick(ProjectGame w)
    {
        var n = Of(w); string at = w.Fact("stones.at"); n.LitBefore = n.Lit; if (at != "") { float close = Far(Spots.Value[at].At, w.Hunter.Feet); bool lit = close > 26; if (!lit && n.Lit >= 1 && Dark(w) && Count(w) > 1) w.Cue("breath", On(at, .55f, .5f, -.6f), .5f); n.Lit = Math.Clamp(n.Lit + (lit ? .05f : -.05f), 0, 1); }
        if (w.Tick % 60 != 7 || w.Chapter != Chapter.Free || w.Running != null || w.Rival != null || !Begins(w)) return;
        if (at == "") { string first = After(w, "", 70); if (Seen(w, Spots.Value[first].At)) return; w.Facts["stones.board"] = Begun; w.Facts["stones.at"] = first; w.Facts["stones.used"] = first; return; }
        var spot = Spots.Value[at].At; float far = Far(spot, w.Hunter.Feet);
        if (w.Fact("stones.wait") != "")
        {
            // Whoever has gone finds the answer elsewhere.
            if (far < 75 || Seen(w, spot)) return; w.Facts.Remove("stones.wait"); if (!Over(w)) { string board = w.Fact("stones.board"); int answer = Answer(board, lets: Count(w) < Lets, slants: Count(w) < 3); if (answer >= 0) { w.Facts["stones.board"] = Put(board, answer, 'b'); w.Facts["stones.last"] = answer.ToString(System.Globalization.CultureInfo.InvariantCulture); } } Moves(w, w.Fact("stones.next") is { Length: > 0 } next ? next : After(w, at, 200)); return;
        }
        // What lay under the cup is true: there it waits. Only who has not begun, or has been away for more than a day, comes upon it somewhere else.
        if (at == Home || far < 420 || w.Fact("stones.n") != "" && w.Tick - (long.TryParse(w.Fact("stones.since"), out long since) ? since : w.Tick) < 9000 * 30) return; foreach (var p in Places) { var there = Spots.Value[p.Id].At; float off = Far(there, w.Hunter.Feet); if (p.Id == at || Used(w, p.Id) || off is < 90 or > 260 || Seen(w, there)) continue; if (w.Fact("told." + at) == Lies(at)) w.Facts.Remove("told." + at); Moves(w, p.Id); return; }
    }
    private static void Moves(ProjectGame w, string to) { w.Facts["stones.at"] = to; w.Facts["stones.used"] += "," + to; w.Facts.Remove("stones.next"); }

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        string at = w.Fact("stones.at"); var n = Of(w); n.Ghost = -1; if (at == "" || w.Running != null || w.Rival != null || Far(Spots.Value[at].At, w.Hunter.Feet) > 6) yield break; string board = w.Fact("stones.board"); var middle = On(at, 0, Top, 0);
        if (Over(w)) { if (at == Home && w.Fact("stones.tea") == "") yield return new("stones.tea", On(at, .52f, .1f, .52f), "Drink the tea", g => { g.Facts["stones.tea"] = "1"; g.Cue("cup", On(at, .52f, .1f, .52f), .8f); g.Tell("It is still warm.", 240); }) { Reach = 2.4f }; yield break; }
        if (w.Fact("stones.wait") != "") yield break;
        if (w.Fact("stones.n") == "" && w.Fact("stones.read") == "") yield return new("stones.edge", On(at, 0, .19f, .32f), "Read the edge of the board", g => { g.Facts["stones.read"] = "1"; g.Tell("“Five in a row. No hurry.”", 300); }) { Reach = 2.5f };
        if (Five(board, 'b') != null) { yield return new("stones.bow", middle, "Take your stones from the board", g => { g.Facts["stones.end"] = "lost"; g.Facts["stones.wait"] = "1"; g.Facts["stones.next"] = Home; g.Cue("go-stone", middle, .8f); g.Tell("Five of theirs. They have waited for you to see it.", 300); Heard.Mind(g, Home, Soot); }) { Reach = 2.6f }; yield break; }
        // The crossing that one looks at. Whoever looks past the board is offered the free one next to its middle.
        var h = w.Hunter; float t = h.Sight.Y < -.05f ? (middle.Y - h.Eyes.Y) / h.Sight.Y : -1; int best = -1; float least = 1e9f; var aim = t > 0 ? h.Eyes + h.Sight * t : middle; bool on = Far(aim, middle) < Cell * 6.4f; if (!on) aim = middle;
        for (int i = 0; i < 81; i++) if (board[i] == '.' && Far(Cross(at, i), aim) is var off && off < least) (best, least) = (i, off); if (best < 0) yield break; if (on && Far(h.Eyes, middle) < 2.7f) n.Ghost = best;
        yield return new("stones.board", Cross(at, best), "Put down a stone", g => Plays(g, at, best)) { Reach = 2.7f };
    }
    private static Vector3 Cross(string at, int i) => On(at, (i % Wide - 4) * Cell, Top, (i / Wide - 4) * Cell);
    internal static void Plays(ProjectGame w, string at, int cross)
    {
        string board = Put(w.Fact("stones.board"), cross, 'w'); w.Facts["stones.board"] = board; w.Facts["stones.n"] = (Count(w) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture); w.Facts["stones.wait"] = "1"; w.Facts["stones.since"] = w.Tick.ToString(System.Globalization.CultureInfo.InvariantCulture); w.Cue("go-stone", Cross(at, cross), 1);
        if (Five(board, 'w') != null) { w.Facts["stones.end"] = "won"; w.Facts["stones.next"] = Home; w.Tell("Five.", 260); Heard.Mind(w, Home, Soot); return; }
        string next = After(w, at, 200); w.Facts["stones.next"] = next; w.Tell("Under your cup lies something.\n" + Lies(next), 330); Heard.Mind(w, next, Lies(next));
    }
    /// <summary>Whether whoever walks ahead in the last night has sat at the same board often enough to know you.</summary>
    internal static bool Knows(ProjectGame w) => Over(w) || Count(w) >= 3;
    /// <summary>What two people say who have come by there.</summary>
    internal static string? Says(ProjectGame w, string who)
    {
        if (w.Fact("stones.at") == "" || Over(w)) return null; string? text = who switch { "kinu" when w.Fact("stones.n") == "" => "“A parasol beside the road, and nobody under it,” says Kinu. “I said good day all the same.”", "shichi" when Count(w) > 1 => "“Somebody has bought tea for two,” says Shichi. “He takes one cup along and leaves one standing.”", _ => null };
        return text != null && w.Facts.TryAdd("stones." + who, "1") ? text : null;
    }

    // ---------------------------------------------------------------- the picture

    private static float Dice(int i, uint k) => Maker.Dice(i, 6360 + k);
    private static bool Dark(ProjectGame w) => w.Hour is > 18.2f or < 5.8f;
    // Under the parasol lies no snow, and one has to read the board from above: so all of this is plain colour.
    private static Look Of(float r, float g, float b, float rough = .8f) => new("ash", default) { Plain = new(new(r, g, b, 1), 0, rough) };
    private static readonly Look Straw = Of(.30f, .27f, .13f), Wood = Of(.46f, .29f, .13f, .6f), Line = Of(.05f, .035f, .025f), Blue = Of(.045f, .075f, .17f), Plum = Of(.16f, .05f, .085f), Pale = Of(.80f, .77f, .68f, .35f), Night = Of(.018f, .020f, .032f, .35f);
    private static readonly House Board = new("stones-board", (m, _, _) =>
    {
        // A straw mat, two cushions, and the thick board on four feet that are cut like buds.
        m.Box(Straw, new(1.9f, .05f, 2.3f), new Vector3(0, .015f, 0), null, .01f); foreach (int s in (int[])[1, -1]) m.Box(Blue, new(.05f, .056f, 2.3f), new Vector3(s * .94f, .015f, 0), null, .008f);
        foreach (int s in (int[])[1, -1]) m.Turned(s > 0 ? Blue : Plum, new(0, .04f, s * .74f), (Vector2[])[new(0, 0), new(.27f, 0), new(.32f, .04f), new(.27f, .085f), new(0, .075f)], null, 12);
        m.Box(Wood, new(.62f, .17f, .62f), new Vector3(0, Top - .09f, 0), null, .012f); foreach (int x in (int[])[1, -1]) foreach (int z in (int[])[1, -1]) m.Turned(Looks.Smoked, new(x * .22f, .04f, z * .22f), (Vector2[])[new(0, 0), new(.035f, 0), new(.06f, .05f), new(.045f, .10f)], null, 6);
        for (int i = 0; i < Wide; i++) { float o = (i - 4) * Cell; m.Box(Line, new(Cell * 8, .003f, .005f), new Vector3(0, Top - .004f, o), null, 0); m.Box(Line, new(.005f, .003f, Cell * 8), new Vector3(o, Top - .004f, 0), null, 0); }
        // Beside each of them a bowl for the stones and a cup.
        foreach (int s in (int[])[1, -1]) { m.Turned(Looks.Smoked, new(-s * .50f, .04f, s * .42f), (Vector2[])[new(0, .01f), new(.07f, 0), new(.115f, .06f), new(.095f, .12f), new(.082f, .115f), new(.09f, .07f), new(0, .07f)], null, 9); m.Turned(Looks.Celadon, new(s * .52f, .04f, s * .52f), (Vector2[])[new(0, .004f), new(.032f, 0), new(.048f, .04f), new(.046f, .085f), new(.040f, .085f), new(.040f, .06f), new(0, .055f)], null, 8); }
        for (int k = 0; k < 6; k++) foreach (int s in (int[])[1, -1]) m.Turned(s > 0 ? Pale : Night, new(-s * .50f + .040f * MathF.Sin(k * 2.4f), .115f + .008f * (k % 3), s * .42f + .045f * MathF.Cos(k * 2.4f)), (Vector2[])[new(0, -.01f), new(.028f, 0), new(0, .01f)], null, 6);
    }, 1.4f);
    private static readonly House White = new("stones-white", (m, _, _) => m.Turned(Pale, default, (Vector2[])[new(0, 0), new(.020f, .003f), new(.0285f, .010f), new(.020f, .017f), new(0, .020f)], null, 12), .1f), Black = new("stones-black", (m, _, _) => m.Turned(Night, default, (Vector2[])[new(0, 0), new(.020f, .003f), new(.0285f, .010f), new(.020f, .017f), new(0, .020f)], null, 12), .1f);
    /// <summary>A large parasol of oiled paper in ochre with one indigo ring. One knows it again from far away: nothing else on the island has this shape.</summary>
    private static readonly House Shade = new("stones-shade", (m, _, _) =>
    {
        m.Bamboo(Looks.Bamboo, new(0, 0, 0), new(0, 2.55f, 0), .024f, new(1.1f, .8f, .5f), 7); const int ribs = 16; Vector3 Rim(float a, float r) => new(MathF.Cos(a) * r, 2.50f - .50f * MathF.Pow(r / 1.55f, 1.35f), MathF.Sin(a) * r);
        m.Sheet(Looks.Glow, (u, v) => { float a = u * MathF.Tau, r = .02f + 1.53f * v, fold = 1 - .035f * v * MathF.Abs(MathF.Sin(a * ribs / 2)); return Rim(a, r * fold); }, ribs * 2, 10, Vector3.UnitY, (u, v) => new(u * 6, v * 1.5f), (u, v) => { float panel = .82f + .30f * Dice((int)(u * ribs - .001f), 3) - .22f * MathF.Max(0, v - .8f) * 5; return v is > .55f and < .75f ? new(.06f * panel, .09f * panel, .22f * panel, 1) : v < .14f ? new(.12f, .10f, .10f, 1) : new(.64f * panel, .40f * panel, .20f * panel, 1); });
        for (int i = 0; i < ribs; i++) { float a = i / (float)ribs * MathF.Tau; m.Tube(Looks.Smoked, [Rim(a, .05f) - new Vector3(0, .02f, 0), Rim(a, .8f) - new Vector3(0, .02f, 0), Rim(a, 1.56f) - new Vector3(0, .012f, 0)], _ => .007f, null, 3); m.Tube(Looks.Smoked, [new(0, 1.95f, 0), Rim(a, .75f) - new Vector3(0, .02f, 0)], _ => .005f, null, 3); }
        m.Turned(Looks.Dark, new(0, 2.48f, 0), (Vector2[])[new(.06f, 0), new(.05f, .06f), new(0, .12f)], null, 8);
    }, 1.8f);
    private static readonly House Furled = new("stones-furled", (m, _, _) => { m.Bamboo(Looks.Bamboo, new(0, 0, 0), new(0, 2.55f, 0), .024f, new(1.1f, .8f, .5f), 7); m.Turned(Looks.Glow, new(0, .95f, 0), (Vector2[])[new(.10f, 0), new(.13f, .25f), new(.10f, .9f), new(.05f, 1.5f), new(0, 1.6f)], new(1.0f, .62f, .22f), 9); m.Turned(Looks.Indigo, new(0, 1.35f, 0), (Vector2[])[new(.133f, 0), new(.128f, .22f)], null, 9); }, 1.4f);
    internal static IEnumerable<Action> Parts() { foreach (var h in (House[])[Board, White, Black, Shade, Furled]) yield return () => { while (h.Ahead()) { } }; }

    /// <summary>In winter no snow lies under the parasol, and one can read the board. The box begins low, because wind carries flakes far to the side.</summary>
    internal static WeatherShelter? Roof(Canvas canvas, ProjectGame w) { string at = w.Fact("stones.at"); if (at == "" || canvas.Scene.Weather is not { } falls || falls.SnowCover + falls.Snow <= 0) return null; var spot = Spots.Value[at].At; return Vector3.DistanceSquared(canvas.Eye, spot) > 60 * 60 ? null : new(spot + new Vector3(-1.35f, .42f, -1.35f), spot + new Vector3(1.35f, 2.6f, 1.35f)); }

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        string at = w.Fact("stones.at"); if (at == "" || w.Chapter != Chapter.Free || w.Running is Parade || Eve.Cut(w) && at != Home) return; var (spot, front) = Spots.Value[at]; if (!canvas.Sees(spot + new Vector3(0, 1.3f, 0), 3, 220)) return; var n = Of(w); float far = Vector3.Distance(canvas.Eye, spot), time = canvas.Time;
        var place = Matrix4x4.CreateRotationY(MathF.Atan2(front.X, front.Z)) * Matrix4x4.CreateTranslation(spot); bool over = Over(w); Board.Draw(canvas, place); if (over && at == Home) Furled.Draw(canvas, Matrix4x4.CreateRotationZ(1.50f) * Matrix4x4.CreateRotationY(.3f) * Matrix4x4.CreateTranslation(1.2f, .14f, -1.25f) * place); else Shade.Draw(canvas, Matrix4x4.CreateRotationX(.10f + .008f * MathF.Sin(time * .9f)) * Matrix4x4.CreateRotationZ(.05f + .008f * MathF.Sin(time * .7f)) * Matrix4x4.CreateTranslation(-.62f, -.05f, -.98f) * place, moves: true);
        if (far < 26)
        {
            string board = w.Fact("stones.board"); var white = new List<Instance>(); var black = new List<Instance>(); for (int i = 0; i < board.Length; i++) if (board[i] != '.') { var to = Cross(at, i) + new Vector3(.003f * MathF.Sin(i * 7), 0, .003f * MathF.Cos(i * 5)); (board[i] == 'w' ? white : black).Add(new(Matrix4x4.CreateTranslation(to), Vector4.One)); }
            if (n.Ghost >= 0 && w.Fact("stones.wait") == "") white.Add(new(Matrix4x4.CreateTranslation(Cross(at, n.Ghost) + new Vector3(0, .055f + .006f * MathF.Sin(time * 3), 0)), Vector4.One)); 
            // Whoever has won finds one of theirs on the own cushion.
            if (at == Home && w.Fact("stones.end") == "won") black.Add(new(Matrix4x4.CreateTranslation(On(at, .06f, .118f, .70f)), Vector4.One)); if (white.Count > 0) White.Many(canvas, [.. white], "all"); if (black.Count > 0) Black.Many(canvas, [.. black], "all");
        }
        // By night a small lantern hangs under it. It goes out as soon as somebody is near.
        float lit = float.Lerp(n.LitBefore, n.Lit, canvas.Blend); if (!Dark(w) || lit < .02f || over) return; var lamp = On(at, -.35f, 1.62f, -.70f); canvas.Glow(Matrix4x4.CreateScale(.085f, .13f, .085f) * Matrix4x4.CreateTranslation(lamp)); canvas.Lights.Add(LocalLight.Point(lamp, new Vector3(1, .47f, .16f) * (9 * lit * Skies.Candle.Flicker(time)), 9) with { Scatter = .12f });
    }

    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        // stones:PLACE, and then: answer (some stones later), won, lost, far.
        string at = words.Length > 1 && Spots.Value.ContainsKey(words[1]) ? words[1] : "charcoal"; foreach (var (fact, value) in (Dictionary<string, string>)new() { ["hunt.ape"] = "settled", ["ape.name"] = "Hihi", ["hunt.wake"] = "none", ["hunt.home"] = "none", ["otama"] = "told", ["hunt.otama"] = "none", ["hunt.night"] = "none", ["hunt.mill"] = "settled", ["mill.paid"] = "1", ["roads.first"] = "tokuji", ["stones.at"] = at, ["stones.used"] = at, ["stones.board"] = Begun }) w.Facts[fact] = value;
        if (words.Contains("answer") || words.Contains("won") || words.Contains("lost")) { string board = Begun; int k = 0; char wins = words.Contains("lost") ? 'b' : 'w'; while (k < 20 && Five(board, 'w') == null && Five(board, 'b') == null && (k < 3 || !words.Contains("answer"))) { k++; board = Put(board, wins == 'w' ? Answer(board, 'w') : Enumerable.Range(0, 81).First(i => board[i] == '.'), 'w'); if (Five(board, 'w') == null) board = Put(board, Answer(board, slants: false), 'b'); } w.Facts["stones.board"] = board; w.Facts["stones.n"] = k.ToString(); if (words.Contains("won")) w.Facts["stones.end"] = "won"; }
        var (spot, _) = Spots.Value[at]; var from = words.Contains("far") ? On(at, 9, 0, 14) : On(at, .25f, 0, 1.45f); from = Ground.On(from); return (from, Math.Atan2(from.X - spot.X, from.Z - spot.Z));
    }
}
