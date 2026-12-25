using System.Numerics;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The wish tablet from the first gate: “Not Momiji.”, with the seal of the headman. Whoever has taken it down can show it to him and give it back, or hang it on the board in the street, where everybody can read it.
/// Then the next morning a second one hangs beside it, in another hand: “Nor the mill.” Whoever only carries it around has decided something as well.
/// Facts: "gate.seal" is taken as long as one carries it (it belongs to the gate), "seal.shown" that he has seen it, "seal.given" is him or board, "seal.nights" how many nights it has hung there.
/// Nobody says what one asks for up there, and nobody says that he did wrong.
/// </summary>
internal static class Tablet
{
    internal static int Nights(ProjectGame w) => w.Fact("seal.given") == "board" && int.TryParse(w.Fact("seal.nights"), out int n) ? n : 0;

    public static void Tick(ProjectGame w)
    {
        if (w.Fact("seal.given") != "board") return; if (w.Hour is > 20.5f or < 4.5f) w.Facts["seal.dark"] = "1"; else if (w.Hour is > 5.5f and < 20 && w.Fact("seal.dark") != "") { w.Facts.Remove("seal.dark"); w.Facts["seal.nights"] = (Nights(w) + 1).ToString(); }
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Fact("gate.seal") != "taken" || w.Running is Wake or Homecoming || Bride.Waits(w) || Far(w.Hunter.Feet, Wake.On(20, 0)) > 60) yield break; string given = w.Fact("seal.given");
        if (given == "")
        {
            if (w.Souls.FirstOrDefault(s => s.Id == "tadasuke") is { Here: true } head)
            {
                var hands = head.Feet + new Vector3(0, .98f, 0) + Scale(head.Ahead, .25f);
                if (w.Fact("seal.shown") == "") yield return new("seal.show", hands, "Show him the tablet", g => { g.Facts["seal.shown"] = "1"; g.Cue("wood", hands, .3f); g.Speak("“It is an old one,” says the headman. The ink comes off on his thumb.", 330); }) { Reach = 2.8f };
                else if (w.VoiceTicks <= 60) yield return new("seal.give", hands, "Give it to him", g => { g.Facts["seal.given"] = "him"; Town.Pay(g, 40); g.Speak("He counts forty mon into your hand. “For the way,” says the headman.", 300); }) { Reach = 2.8f };
            }
            yield return new("seal.hang", Town.Board(.04f, 1.33f), "Hang the tablet among the others", g => { g.Facts["seal.given"] = "board"; g.Facts["seal.nights"] = "0"; g.Cue("wood", Town.Board(), .6f); }) { Reach = 2.2f };
            yield break;
        }
        if (given != "board") yield break;
        yield return new("seal.back", Town.Board(.04f, 1.33f), "Take the tablet down", g => { g.Facts.Remove("seal.given"); g.Facts.Remove("seal.nights"); g.Cue("wood", Town.Board(), .5f); }) { Reach = 2.0f };
        if (Nights(w) > 0) yield return new("seal.second", Town.Board(-.15f, 1.21f), "Read", g => { g.Tell("“Nor the mill.” It is another hand, and the ink is wet.", 270); g.Cue("wood", Town.Board(), .2f); }) { Reach = 2.2f };
    }

    /// <summary>What the headman and his daughter say about it afterwards, each of them once.</summary>
    internal static string? Says(ProjectGame w, string id)
    {
        if (Bride.Waits(w) || w.Fact("seal.given") is not { Length: > 0 } given || w.Fact("said.seal." + id) == given) return null;
        string? text = (id, given) switch
        {
            ("tadasuke", "him") => "“Which tablet?” says the headman.",
            ("tadasuke", "board") when Nights(w) > 0 => "“Everybody has gone by there today,” says the headman. “Nobody has said good morning.”",
            ("chiyo", "board") => "“It is very short,” says Chiyo. “He always writes so much.”",
            _ => null
        };
        if (text != null) w.Facts["said.seal." + id] = given; return text;
    }

    // ---------------------------------------------------------------- the picture

    /// <summary>A tablet of thin wood with a small roof, and a cord to hang it by. Ahead is Z.</summary>
    private static House Made(string id, int seed, bool seal, Vector3 tint) => new(id, (m, fine, _) =>
    {
        var wood = new Look("hinoki", new Wear(.45f, .35f) { Uneven = .8f, Tint = new(tint, .8f) }); const float X = .075f, Low = -.055f, High = .035f;
        m.Slab(wood, new(0, (Low + High) / 2, 0), new(2 * X, High - Low, .009f), 0, null, 9); foreach (int s in (int[])[-1, 1]) m.Timber(wood, new(s * (X + .006f), High - .004f, 0), new(0, High + .034f, 0), .013f, .012f, Vector3.UnitZ, null, .0010f, default, .003f);
        m.Sheet(wood, (u, v) => new((u - .5f) * 2 * X * (1 - v), High - .004f + .036f * v, .0040f), 8, 4, Vector3.UnitZ, (u, v) => new(u * .15f, v * .04f));
        for (int c = 0; c < 3; c++) Brushed.Scrawl(m, new(.040f - c * .030f - .012f, .022f, .0052f), new(.019f, 0, 0), new(0, -.018f, 0), seed + c, c == 2 ? 2 : 3);
        if (seal) m.Sheet(new Look("ash", default) { Plain = new(new(.42f, .030f, .018f, 1), 0, .7f) }, (u, v) => new(-.056f + .019f * u, -.028f - .019f * v, .0054f), 2, 2, Vector3.UnitZ, (u, v) => new(u, v));
        fine.Cord(Looks.Rope, .0022f, new Vector3(-.018f, High + .024f, .003f), new Vector3(0, High + .085f, .002f), new Vector3(.018f, High + .024f, .003f)); m.Log(Looks.Iron, new(0, High + .082f, -.006f), new(0, High + .084f, .012f), .0030f, .0024f);
    }, .2f);
    private static readonly House First = Made("seal-tablet", 11, true, new(1.02f, .90f, .70f)), Second = Made("seal-tablet-second", 24, false, new(.88f, .80f, .68f));

    internal static void Draw(ProjectGame w, Canvas canvas)
    {
        if (w.Chapter != Chapter.Free || w.Fact("seal.given") != "board" || !canvas.Sees(Town.Board(), 2, 90)) return; var u = Wake.Along; float turn = MathF.Atan2(-u.Z, u.X) + MathF.PI;
        void Hang(House what, float x, float up, float lean) => what.Draw(canvas, Matrix4x4.CreateRotationZ(lean + .008f * MathF.Sin(canvas.Time * 1.7f + x * 20)) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(Town.Board(x, up)));
        Hang(First, .04f, 1.33f, .02f); if (Nights(w) > 0) Hang(Second, -.15f, 1.21f, -.04f);
    }
}
