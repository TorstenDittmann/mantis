using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Hounds;
using MantisProject.Island;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The hunt in the hall of roots: the only one that is won by looking away. Nineteen people did not starve, because she gave of her own flesh. They promised to bury her, dug the grave, and were hungry again.
/// One reads their names aloud, and she opens her eyes. The fight is in <see cref="Nurse"/>.
/// Facts: roots.half when she has once torn herself loose, roots.called when the names have been read aloud, roots.paid when one has given back what one took, roots.begun counts the beginnings.
/// </summary>
internal sealed class Promise : Hunt
{
    /// <summary>What the scroll keeps of it. Tale.</summary>
    public override (string Name, string Picture, string Said)? Page(string ending) => ("The root woman", "nurse", ending switch { "killed" => "The hill is hungry again.", "bound" => "On this page she still looks for her grave.", _ => "The promise was forty years late." });
    public override string Id => "roots";
    public override string Title => "What they promised";
    public override Place Where => Isle.Of("roots");
    public override Step[] Steps { get; } = [new("wakes", Wakes), new("fight", Fight)];
    public override bool Ready(ProjectGame w) => w.Fact("roots.called") != "" && w.Fact("roots.grave") == "" && Far(w.Hunter.Feet, Roots.Middle) < (w.Fact("rest.roots") == "fight" ? 9 : 12) && w.Hunter.Feet.Y < Roots.Middle.Y + 3;

    internal sealed class Now { public Nurse? It; public int Age, Wait, Strokes, Laid = -1, Pit, Patted; public Vector3 From; public long Threw = -9999; public Care Last; public int Cuts, Plan, Dodge; /* what this one player is like today, so that a hundred tested fights are not the same four */ public float Quirk = 9, Off; public readonly int[] Aware = new int[6]; public Verdict Wish, Close; public float Earth, EarthBefore; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    /// <summary>Her, from the end of the first step to the beginning of the second.</summary>
    private static readonly ConditionalWeakTable<ProjectGame, Now> Goes = [];
    public override void Clear(ProjectGame w) { base.Clear(w); if (Of(w) is { It: { Mood: Care.Sleeps, Age: > 800 } } same) Goes.AddOrUpdate(w, same); else Goes.Remove(w); w.Bound = 0; Games.Remove(w); var n = Roots.Of(w); n.Snap = false; n.Light = .62f; n.Rate = .16f; Array.Clear(n.Shut); }

    private static Nurse Comes(ProjectGame w) { Goes.Remove(w); var n = new Now(); Games.AddOrUpdate(w, n); int begun = (int.TryParse(w.Fact("roots.begun"), out int k) ? k : 0) + 1; w.Facts["roots.begun"] = begun.ToString(); w.Dog.Go(Dogs.Away); var it = n.It = new Nurse(w, 83 + 7 * w.Falls) { Patient = w.Lost >= 2 }; it.Health = MathF.Max(12, w.Kept(100)); w.Foes.Add(it); return it; }
    private static readonly Vector3 South = new(0, 0, 1);
    private static Vector3 InWall => Roots.Bed(0, -11.05f);

    private static IEnumerable<Func<bool>> Wakes(ProjectGame w)
    {
        var it = Comes(w); it.Place(InWall, South, Care.Sleeps); var h = w.Hunter; if (Far(h.Feet, Roots.Middle) > 12 || h.Feet.Y > Roots.Middle.Y + 3) { h.Place(Roots.Bed(1.5f, 3.2f), new(-.12f, 0, -1)); h.Feet = h.FeetBefore = Roots.Bed(1.5f, 3.2f); } w.Speak("“Sen,” you read. “Kume. Denzo. Kyubei. Umeno.” At the ninth name the light in the roots stops for one beat.", 330);
        yield return () => it.Age > 640 || it.Cuts > 0; w.Speak("“Have you eaten?” somebody asks.", 260); yield return () => it.Age > 1300 || it.Cuts > 0 && it.Age > 900; if (it.Cuts == 0) w.Once("What you look at stands still.", 260); yield return () => it.Cuts > 0 && it.Age > 900 || it.Age > 2600;
    }
    private static IEnumerable<Func<bool>> Fight(ProjectGame w)
    {
        if (Goes.TryGetValue(w, out var kept)) { Goes.Remove(w); Games.AddOrUpdate(w, kept); w.Foes.Add(kept.It!); } var n = Of(w); if (n.It is not { Mood: Care.Sleeps }) { bool falls = w.Falls > 0 && Far(w.Hunter.Feet, Roots.Middle) > 9; var it = Comes(w); it.Place(InWall, South, Care.Wall); if (w.Fact("roots.half") != "") it.Halfway(); if (falls || w.Hunter.Feet.Y > Roots.Middle.Y + 3) { var h = w.Hunter; h.Place(Roots.Bed(1.5f, 3.2f), new(-.12f, 0, -1)); h.Feet = h.FeetBefore = Roots.Bed(1.5f, 3.2f); } n = Of(w); } else n.It.Go(Care.Wall);
        yield return () => false;
    }

    private static readonly string[] Names = ["“Sen.”", "“Kume. Denzo.”", "“Kyubei. Umeno.”", "“Otsugi, Rihei, Tora.”", "“Matsu. Yahachi.”", "“Kiku, Gohei, Ofuji.”", "“Tome. Shozo. Little Bun.”", "“Hatsu, Jubei, Ito.” Nineteen."];
    private static void End(ProjectGame w, Verdict verdict)
    {
        var n = Of(w); var it = n.It!; n.Close = verdict; Blade.Hands.Learns(w, "rope", Blade.Hands.How(verdict)); if (verdict == Verdict.Killed) { w.Bones++; w.Cue("roots-cut", it.Heart, 1.4f); w.Cue("roots-tear", it.Heart, 1.2f); w.Quake(it.Feet, .7f); it.Go(Care.Falls); } else if (verdict == Verdict.Bound) { w.Pictures++; w.Cue("bound", it.Heart, 1.2f); it.Go(Care.Gone); w.Finish(verdict); } else { w.Friends++; w.Facts["roots.grave"] = "closed"; it.Go(Care.Gone); w.Finish(verdict); }
        w.Speak(verdict switch { Verdict.Killed => "She does not hold up her hands. All through the hill something cracks, further and further away.", Verdict.Bound => "On the page an old woman looks down into something. The hollow is empty, and the grave is open.", _ => "You pat the earth with the back of the spade. For the first time in forty years nobody in this hall is hungry." }, 460);
    }
    public override bool Asks(ProjectGame w) => Of(w) is { It: { Mood: Care.Stops, Ticks: > 60 } };
    public override (string Do, string Then)[]? Choices(ProjectGame w) => null;
    public override bool Met(ProjectGame w, Foe foe, int part, float force, Vector3 at) { if (foe is not Nurse { Mood: Care.Stops } s) return false; if (s.Ticks > 60) End(w, Verdict.Killed); return true; }
    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Of(w) is not { It: { } it } n) yield break;
        if (it.Mood == Care.Stops && it.Ticks > 60)
        {
            bool owes = w.Fact("roots.took") != "" && w.Fact("roots.paid") == ""; yield return new("promise.spade", Roots.Spade_, "Take the spade", g => { if (owes) { g.Cue("twig", Roots.Spade_, 1); g.Tell("The root does not let go of the handle. You have eaten here, and not asked.", 380); } else Lay(g); }) { Reach = 2.4f };
            if (owes) yield return new("promise.pay", Roots.Spade_ + new Vector3(0, -.45f, 0), "Give back what you took", g => { g.Facts["roots.paid"] = "1"; g.Hunter.Bitten(MathF.Min(33, g.Hunter.Health - 1), Roots.Spade_, "gift"); g.Cue("cut", g.Hunter.Eyes, .8f); g.Tell("You hold your arm over the root. It drinks for a moment, and then it lets go of the spade.", 420); }) { Reach = 2.4f };
        }
        if (it.Mood == Care.Lies && n.Strokes < 8 && it.Ticks > 100) yield return new("promise.earth", Earth_, n.Strokes == 0 ? "Fill the grave" : "Go on", g => { if (n.Wait > 0) return; n.Wait = 44; g.Cue("dig", Roots.Grave, 1.1f); g.Speak(Names[n.Strokes++], 150); }) { Reach = 3.4f };
    }
    /// <summary>What is left to do when the fight is over and the spade is out: eight times earth, and the grave is full. Null before that.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w) => w.Fact("hunt.roots") == "fight" && Of(w) is { It: { Mood: Care.Lies }, Strokes: < 8 } n ? ("[look] " + (n.Strokes == 0 ? "Fill the grave" : "Go on, until the grave is full"), Earth_) : null;
    /// <summary>Whoever has begun with it needs no words above it. They come back when nothing has gone on for six seconds.</summary>
    internal static bool Quiet(ProjectGame w) => w.Running is Promise && Of(w) is { It.Mood: Care.Lies } n && (n.Strokes is > 0 and < 8 && w.Tick - n.Threw < 360 || n.Strokes >= 8);
    private static Vector3 Bedside => Roots.Bed(1.05f, -2.85f);
    /// <summary>The dog stays with her until you go.</summary>
    internal static void Goes_(ProjectGame w) { var d = w.Dog; if (w.Running is not Promise && d.Lies && d.Goes is { } lay && Far(lay, Bedside) < .1f && Far(w.Hunter.Feet, Bedside) > 7) { d.Lies = false; d.Leave(); } }
    private static Vector3 Earth_ => Roots.Grave + new Vector3(-1.05f, .3f, 0);
    /// <summary>The light goes out once more, and when it comes back she has lain down.</summary>
    private static void Lay(ProjectGame w) { var n = Of(w); n.Laid = 0; w.Cue("wood", Roots.Spade_, 1); w.Cue("sap-stops", Roots.Middle, 1); n.It!.Go(Care.Lies); w.Facts["promise.spade"] = "1"; }

    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        if (Of(w).It is not { Mood: Care.Stops } s) return false; if (s.Ticks < 60) return true; if ((input.Pressed & PlayerButtons.Interact) != 0 && w.Offer != null) return false; if ((input.Held & (PlayerButtons.Reload | PlayerButtons.Inventory)) != 0) { if ((w.Bound += 1 / 75f) >= 1) { w.Bound = 0; End(w, Verdict.Bound); } } else w.Bound = 0;
        if ((input.Pressed & PlayerButtons.Interact) != 0) w.Tell("She looks down, and waits. A spade stands in the heap of earth behind you.", 320); return true;
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Age++; n.EarthBefore = n.Earth; if (n.Wait > 0 && n.It?.Mood == Care.Lies) n.Wait--; if (n.It is not { } it) return; var dog = w.Dog; if (it.Mood != Care.Lies) dog.Go(Dogs.Away); var h = w.Hunter; var o = h.Feet - Roots.Middle; var r = Roots.Of(w);
        if (it.Mood is not (Care.Falls or Care.Lies or Care.Gone) && n.Age > 60 && (Length(Flat(o)) > 16 || o.Y > 4)) { w.Rest(it.Mood == Care.Sleeps ? "wakes" : "fight"); return; }
        // It is not dug for you.
        if (it.Hostile && o.Y < -.55f && MathF.Abs(o.X) < 1 && MathF.Abs(o.Z) < 1.8f) { if (++n.Pit % 70 == 60) { h.Bitten(5, h.Feet - h.Ahead, "root"); w.Cue("roots-grow", h.Feet, 1.2f); w.Once("“That is not your bed.”", 220); } } else n.Pit = 0;
        if (it.Mood == Care.Lies)
        {
            n.Laid++; // Now it dares to come in, and lies down on the other side of the grave.
            if (n.Laid == 50) { dog.Place(Roots.Bed(3.4f, 4.6f), Dogs.Heel); dog.Lies = true; dog.Visit(Bedside, Roots.Grave); } r.Snap = true; r.Light = n.Laid < 90 ? 0 : .42f; r.Rate = .10f; if (n.Laid == 50) { if (Roots.Pit(w) is { } rim) h.Feet = rim; it.Down = true; it.Place(Roots.Grave + new Vector3(0, -1.16f, 1.12f), new(0, 0, -1), Care.Lies); w.Cue("cloth", Roots.Grave, 1); } n.Earth += (n.Strokes / 8f - n.Earth) * .06f;
            // The earth leaves the blade. With every name the hall gets a little brighter, and once, when her hand comes out, it holds its breath.
            if (n.Wait == Spade.Stroke - Spade.Throws) { n.From = Spade.Blade_(w); n.Threw = w.Tick; w.Cue("dig", Roots.Grave, .7f); } if (n.Laid >= 90) r.Light = n.Strokes == 3 && n.Wait is > 2 and < 30 ? .08f : .34f + .085f * n.Strokes;
            // Eight times earth, and then the back of the spade, twice, before one looks at it.
            if (n.Strokes >= 8 && n.Wait <= 0) { n.Patted++; if (n.Patted is 20 or 62) w.Cue("dig", Roots.Grave, .5f); if (n.Patted > Spade.Pats) End(w, Verdict.Settled); }
        }
        if (it.Mood == Care.Falls) { r.Snap = true; r.Light = it.Ticks < 260 ? 0 : .10f; if (it.Ticks is 40 or 90 or 150 or 210) w.Cue("roots-tear", h.Feet + new Vector3(SinCos(it.Ticks).Sin * 9, 2, SinCos(it.Ticks).Cos * 9), 1.1f - it.Ticks / 300f); if (it.Ticks > 520) { it.Go(Care.Gone); w.Finish(n.Close); } }
    }
    public override void Draw(ProjectGame w, Canvas canvas) { var n = Of(w); if (n.It is { } it) RootsPicture.Crumbs(canvas, w, it); if (Buries(w, canvas.Blend) is { } much) { RootsPicture.Fill(canvas, Math.Min(1, much / .78f)); RootsPicture.Thrown(canvas, n.From, (w.Tick - n.Threw + canvas.Blend) / 60, n.Strokes, float.Lerp(-1.42f, .02f, Math.Min(1, much / .78f))); } }
    /// <summary>How much of the heap is in the grave, from 0 to 1. Null as long as nobody has taken the spade.</summary>
    internal static float? Buries(ProjectGame w, float blend) => w.Running is Promise && Of(w) is { It.Mood: Care.Lies, Laid: > 50 } n ? float.Lerp(n.EarthBefore, n.Earth, blend) : null;
    /// <summary>How many of the nineteen have been named, with the ticks since the last names.</summary>
    internal static (int Named, float Since) Told(ProjectGame w, float blend) { if (w.Fact("roots.grave") == "closed") return (19, 9999); if (Buries(w, blend) == null) return default; var n = Of(w); return (Many[n.Strokes], n.Wait > 0 ? Spade.Stroke - n.Wait + blend : 9999); }
    internal static readonly int[] Many = [0, 1, 3, 5, 8, 10, 13, 16, 19];
    /// <summary>Where her voice comes from.</summary>
    /// <summary>The names are read by the hunter, and not by anybody in front of him.</summary>
    internal static bool Reads(string text) => text.StartsWith("“Sen,” you read") || Names.Contains(text);
    public static Vector3? Voice(ProjectGame w, string text) => w.Running is Promise && (text.StartsWith("“Have you") || text.StartsWith("“It is late") || text.StartsWith("“That is not") || text.StartsWith("“Do not look") || text.StartsWith("“I said, do") || text.StartsWith("“Then not")) && Of(w).It is { Here: true } it ? it.Head : null;

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill) => PromisePilot.Guide(w, Of(w), random, skill);
}
