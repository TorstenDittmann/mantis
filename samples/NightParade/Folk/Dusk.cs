using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Folk;

/// <summary>
/// The end of the day. Nobody is simply gone when it gets late: they walk to their own door with what they had in the hands, push it open, go in, and it falls shut behind them.
/// Before that some of them sit down on a mat beside a small lantern and eat. That happens in the street, where one sees it from far away.
/// </summary>
internal static class Dusk
{
    /// <summary>Who lives behind which door, when they go in, and how fast they walk. The mill has no number.</summary>
    private static readonly (string Who, int House, float In, float Pace)[] Homes_ =
    [
        ("suma", 23, 18, .75f), ("tadasuke", 31, 18, .95f), ("chiyo", 31, 19, 1.15f), ("oyuki", 15, 19.5f, .7f), ("kichi", 24, 19.55f, 1.9f), ("jinbei", 24, 20, 1.1f), ("genzo", 22, 20, 1.15f), ("shichi", 15, 20, 1.0f), ("miller", 0, 20, 1.0f), ("suzu", 0, 20, 1.2f)
    ];
    /// <summary>Who eats outside: from when, until when, and on which mat.</summary>
    private static readonly (string Who, float From, float To, int Mat, float Side)[] Meals = [("jinbei", 18.55f, 20, 0, -.42f), ("kichi", 18.5f, 19.55f, 0, .46f), ("genzo", 18.7f, 20, 1, 0)];

    /// <summary>The mats: beside the door of Jinbei's house, and before the fire of the smith.</summary>
    internal static (Vector3 At, Vector3 Out) Mat(int which)
    {
        if (which == 1) return (Ground.On(Tale.Wake.On(-25.2f, -2.5f)), Right(Tale.Wake.Along));
        var (at, out_) = Tale.Doors.Step(24); return (Ground.On(at + Scale(Right(out_), 1.75f) + Scale(out_, .35f)), out_);
    }

    private static bool Quiet(ProjectGame w) => w.Chapter == Chapter.Free && w.Running == null && !Tale.Quiet.Here(w);
    /// <summary>Where somebody eats just now. As long as the village is afraid nobody eats outside.</summary>
    public static Vector3? Seat(ProjectGame w, string who)
    {
        foreach (var m in Meals) if (m.Who == who && w.Hour > m.From && w.Hour < m.To && !w.Wetted && !Tale.Bride.Waits(w) && !Marked.Fears(w) && !Dimmed.Early(w) && Quiet(w)) { var (at, out_) = Mat(m.Mat); return Ground.On(at + Scale(Right(out_), m.Side)); }
        return null;
    }
    public static bool Eats(ProjectGame w, Soul soul) => Seat(w, soul.Id) is { } at && Far(soul.Feet, at) < .35f;
    public static Vector3 Out(string who) => Mat(Array.Find(Meals, m => m.Who == who).Mat).Out;

    // ---------------------------------------------------------------- the way home

    /// <summary>How much earlier they go where the road stays dark: whoever would be out after six goes before it is night.</summary>
    private static float Sooner(ProjectGame w, float at) => at > 18.2f && Dimmed.Early(w) ? at - 17.9f - (at - 18.2f) * .25f : 0;
    /// <summary>Whether this one has gone in already although it is not late.</summary>
    public static bool Early(ProjectGame w, string who) { foreach (var h in Homes_) if (h.Who == who) return Sooner(w, h.In) > 0 && w.Hour > h.In - Sooner(w, h.In); return false; }

    private sealed class Now { public readonly Dictionary<int, int> Doors = []; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) { Games.Remove(w); }
    /// <summary>How far a door stands open because somebody of the house comes home.</summary>
    public static float Width(ProjectGame w, int house) => Games.TryGetValue(w, out var n) && n.Doors.TryGetValue(house, out int until) && until - w.Tick is > 0 and <= 45 ? .62f : MathF.Max(MathF.Max(Dimmed.Width(w, house), Pasted.Width(w, house)), Noodles.Width(w, house));

    private static float S(Vector3 p) => Dot(p - Tale.Wake.On(0, 0), Tale.Wake.Along);
    /// <summary>The next point on the way to somewhere in the street: along its middle, round the maple, and across only when one is there.</summary>
    public static Vector3 Toward(Vector3 from, Vector3 to) { float a = S(from), b = S(to), left = b - a; return MathF.Abs(left) < 2.2f ? to : Tale.Doors.On(a + (left > 0 ? 2 : -2)); }

    /// <summary>One step on the way home. False if this one has no home here, or it is not the hour for it, or the way was too long: then they are simply gone.</summary>
    public static bool Goes(ProjectGame w, Soul soul, ref int since)
    {
        var h = Array.Find(Homes_, h => h.Who == soul.Id); float late = soul.Id == "chiyo" && Tale.Bride.Waits(w) ? 1 : 0; h.In -= Sooner(w, h.In); if (h.Who == null || w.Hour < h.In - (soul.Id == "kichi" ? 1.1f : 0) || w.Hour > h.In + late + .7f || !Quiet(w) && !(w.Running is Tale.Upstairs && !Tale.Quiet.Here(w)) || ++since > 80 * 60) return false;
        // Oyuki goes where somebody has taken her in.
        if (h.Who == "oyuki") h.House = w.Fact("oyuki.home") switch { "suma" => 23, "headman" => 31, _ => 15 };
        var (step, out_) = h.House == 0 ? (Ground.On(Yokai.MillHouse.Board), Unit(Flat(soul.Feet - Yokai.MillHouse.Board))) : Tale.Doors.Step(h.House);
        // Whoever speaks with them is not left standing.
        if (w.VoiceTicks > 0 && Far(soul.Feet, w.Hunter.Feet) < 3 && Dot(soul.Feet - step, out_) > .1f) { soul.Ahead = Turn(soul.Ahead, Unit(Flat(w.Hunter.Feet - soul.Feet)), .05f); return true; }
        float far = Far(soul.Feet, step), deep = Dot(soul.Feet - step, out_); var doors = Games.GetValue(w, _ => new()).Doors;
        if (h.House != 0 && far < 1.7f) { if (Width(w, h.House) == 0) w.Cue("door", step, .5f); doors[h.House] = w.Tick + 45; }
        bool sill = far < .3f || deep < 0 && far < 1.6f; if (h.House == 0 && far < .9f) { w.Cue("door", step, .5f); return false; }
        if (sill)
        {
            // Over the sill nothing stands in the way. One step inside it is dark.
            soul.Ahead = Turn(soul.Ahead, Scale(out_, -1), .12f); soul.Feet += Scale(out_, -.9f / 60); if (deep > -.95f) return true; w.Cue("door", step, .4f); return false;
        }
        var to = h.House == 0 ? step : Toward(soul.Feet, step); soul.Ahead = Turn(soul.Ahead, Unit(Flat(to - soul.Feet)), .08f); soul.Feet = Ground.Walk(soul.Feet, Scale(soul.Ahead, h.Pace / 60), .3f); return true;
    }

    // ---------------------------------------------------------------- the mats

    private static readonly House Straw = new("dusk-mat", (m, _, _) =>
    {
        m.Box(Looks.Straw, new(1.9f, .022f, .92f), Matrix4x4.CreateTranslation(0, .012f, .06f), new(1.25f, 1.08f, .74f), .006f); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Hemp, new(.055f, .026f, .94f), Matrix4x4.CreateTranslation(s * .93f, .013f, .06f), new(.13f, .17f, .30f), .006f);
    }, 1.4f), Tray = new("dusk-tray", (m, _, _) =>
    {
        // A pot with a lid, a dish with pickles and a cup, all on one board.
        m.Box(Looks.Hinoki, new(.44f, .022f, .30f), Matrix4x4.CreateTranslation(0, .055f, 0), new(.62f, .30f, .20f), .006f); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Hinoki, new(.03f, .045f, .28f), Matrix4x4.CreateTranslation(s * .17f, .024f, 0), new(.52f, .25f, .17f), .004f);
        m.Turned(Looks.Iron, new(-.09f, .066f, 0), [new(0, 0), new(.070f, .002f), new(.100f, .045f), new(.095f, .085f), new(.040f, .108f), new(.014f, .112f), new(.018f, .130f), new(0, .134f)], null, 14); m.Turned(Looks.Celadon, new(.10f, .066f, .06f), [new(0, .004f), new(.035f, .004f), new(.062f, .022f), new(.056f, .022f), new(0, .010f)], null, 12);
        m.Turned(Looks.Fruit, new(.10f, .076f, .06f), [new(0, 0), new(.030f, 0), new(.022f, .014f), new(0, .020f)], new(.95f, .70f, .10f), 8); m.Turned(Looks.Celadon, new(.12f, .066f, -.07f), [new(0, .004f), new(.026f, 0), new(.036f, .060f), new(.031f, .060f), new(0, .012f)], null, 10);
    }, 1), Lamp = new("dusk-lamp", (m, _, _) => Dress.Lantern(m, new(0, .20f, 0), .13f, Looks.Pane, .05f), 1), Burns = new("dusk-lamp-lit", (m, _, _) => Dress.Lantern(m, new(0, .20f, 0), .13f, Looks.Lit, .05f), 1);
    public static IEnumerable<Action> Ahead() { foreach (var h in (House[])[Straw, Tray, Lamp, Burns]) yield return () => { while (h.Ahead()) { } }; }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        Chores.Plays = Answers.Ball(w);
        for (int i = 0; i < 2; i++)
        {
            var (at, out_) = Mat(i); if (Vector3.Distance(at, canvas.Eye) > 60) continue; var place = Matrix4x4.CreateRotationY(MathF.Atan2(out_.X, out_.Z)) * Matrix4x4.CreateTranslation(at); Straw.Draw(canvas, place); int mat = i;
            bool eats = false; foreach (var m in Meals) eats |= m.Mat == mat && w.Hour > m.From - .15f && Seat(w, m.Who) != null; if (!eats) continue;
            Tray.Draw(canvas, Matrix4x4.CreateTranslation(i == 1 ? .42f : .02f, 0, .72f) * place); var stands = new Vector3(i == 1 ? -.62f : 1.12f, 0, .52f); Burns.Draw(canvas, Matrix4x4.CreateTranslation(stands) * place, light: Homestead.Glow(canvas));
            canvas.Lights.Add(LocalLight.Point(Vector3.Transform(stands + new Vector3(0, .34f, .12f), place), new Vector3(1, .56f, .24f) * (.075f + .004f * MathF.Sin(canvas.Time * 9.1f)), 4.6f, false) with { Falloff = 1.3f });
        }
    }
}
