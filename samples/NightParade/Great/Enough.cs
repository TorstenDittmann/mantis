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
/// The hunt in the castle in the ice. The lord asked the winter for help, and has forgotten the word that sends it home. It stands in the letter beside his seat, as the last word: enough.
/// One lights a basin, and behind the ice an eye has moved. One lights a second, and he gets up. The fight is in <see cref="Lord"/>.
/// Facts: castle.rose when he has got up once, castle.begun counts the beginnings, castle.ice is what is left of his ice.
/// </summary>
internal sealed class Enough : Hunt
{
    public override string Id => "lord";
    public override string Title => "Enough";
    public override Place Where => Isle.Of("castle");
    public override Step[] Steps { get; } = [new("wakes", Wakes), new("fight", Fight)];
    /// <summary>Whoever knows the word of the gate and lays a hand on the great door.</summary>
    public override bool Ready(ProjectGame w) => Far(w.Hunter.Feet, Castle.Hall) < 25 && w.Fact("castle.end") == "" && w.Fact("gate.word") != "" && w.Fact("castle.knock") != "";

    internal sealed class Now { public Lord? It; public int Age, Wait, Rose = -1, Lit; public Order Last; public int Cuts, Plan; public System.Numerics.Vector3 Was; public int Round; public Verdict Wish, Close; public bool Fought; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); w.Bound = 0; w.Facts.Remove("castle.awake"); w.Facts.Remove("castle.fires"); Games.Remove(w); }

    private static Vector3 Floor(float x, float z) => Castle.Hall + new Vector3(x, 0, z);
    private static Vector3 Seat => new(Castle.Hall.X, Castle.Hall.Y + .28f, Castle.Hall.Z + Castle.Seat.Z + .45f);
    private static Lord Comes(ProjectGame w) { var n = new Now(); Games.AddOrUpdate(w, n); int begun = (int.TryParse(w.Fact("castle.begun"), out int k) ? k : 0) + 1; w.Facts["castle.begun"] = begun.ToString(); w.Facts["castle.open"] = "1"; w.Dog.Go(Dogs.Away); var it = n.It = new Lord(w, 61 + 7 * w.Falls) { Patient = w.Lost >= 2 }; it.Health = MathF.Max(24, w.Kept(100)); w.Foes.Add(it); return it; }
    /// <summary>You stand in the hall, before the great door, and look at his seat.</summary>
    private static void Puts(ProjectGame w, float z) { var h = w.Hunter; h.Place(Floor(0, z), new(0, 0, -1)); h.Feet = h.FeetBefore = Floor(0, z); }

    private static IEnumerable<Func<bool>> Wakes(ProjectGame w)
    {
        var it = Comes(w); it.Place(Seat, new(0, 0, 1), Order.Sits); w.Facts["castle.fires"] = ""; if (w.Fact("castle.knock") == "") Puts(w, 9); else w.Cue("gate-opens", w.Hunter.Eyes + Scale(w.Hunter.Ahead, 2), 1); var n = Of(w); yield return () => n.Rose >= 0 && n.Age - n.Rose > 230;
    }
    private static IEnumerable<Func<bool>> Fight(ProjectGame w)
    {
        var n = Of(w); if (n.It == null || n.Rose < 0 || n.Fought) { var it = Comes(w); w.Facts["castle.awake"] = "1"; Puts(w, 5); it.Place(Floor(0, -8), new(0, 0, 1), Order.Walks); n = Of(w); } bool again = !n.Fought && w.Lost >= 2; n.Fought = true; n.It!.Begins(); if (w.Fact("castle.fires") == "") w.Facts["castle.fires"] = n.It.Late && w.Lost >= 2 ? "abcf" : "cf"; if (again) w.Tell(w.Lost >= 4 ? "Behind you the way out is no longer white." : n.It.Late ? "Somebody has lit two more basins." : "What has broken from his ice has not grown again.", 260); w.Facts["castle.rose"] = "1"; yield return () => false;
    }

    private static void End(ProjectGame w, Verdict verdict)
    {
        w.Facts.Remove("castle.ice"); Blade.Hands.Learns(w, "guard", Blade.Hands.How(verdict)); var n = Of(w); var it = n.It!; if (verdict == Verdict.Killed) { w.Bones++; w.Cue("cut", it.Heart, 1.4f); w.Cue("flesh", it.Heart, 1); } else if (verdict == Verdict.Bound) { w.Pictures++; w.Cue("bound", it.Heart, 1.2f); } else { w.Friends++; w.Cue("breath", it.Head, .8f); w.Facts["castle.fires"] = "abcdef"; w.Cue("kindle", it.Head, 1); }
        if (verdict == Verdict.Bound) { it.Go(Order.Gone); w.Finish(verdict); } else { n.Close = verdict; it.Go(verdict == Verdict.Killed ? Order.Falls : Order.Remembers); }
        w.Speak(verdict switch
        {
            Verdict.Killed => "The armour stands a moment longer than the man. Then it begins to rain in the hall.",
            Verdict.Bound => "On the page a man sits behind a sheet of white. Outside nobody breathes any more.",
            _ => "“Enough,” you read to him. He says it after you, to the small door. Somebody goes out by it."
        }, 460);
    }
    public override bool Asks(ProjectGame w) => Of(w).It is { Mood: Order.Kneels, Ticks: > 60 };
    public override bool Met(ProjectGame w, Foe foe, int part, float force, Vector3 at) { if (foe is not Lord { Mood: Order.Kneels } s) return false; if (s.Ticks > 60) End(w, Verdict.Killed); return true; }
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        if (Of(w).It is not { Mood: Order.Kneels } s) return false; if (s.Ticks < 60) return true; bool uses = (input.Pressed & PlayerButtons.Interact) != 0; if (uses && w.Offer?.Id == "castle.letter") return false;
        if ((input.Held & (PlayerButtons.Reload | PlayerButtons.Inventory)) != 0) { if ((w.Bound += 1 / 75f) >= 1) { w.Bound = 0; End(w, Verdict.Bound); } } else w.Bound = 0;
        if (uses && Far(w.Hunter.Feet, s.Feet) < 3.6f) { if (w.Fact("castle.letter") != "") End(w, Verdict.Settled); else w.Tell("He waits for a word. You do not know which. Something is written beside his seat.", 320); } return true;
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Age++; if (n.It is not { } it) return; w.Dog.Go(Dogs.Away); var h = w.Hunter;
        if (it.Mood == Order.Sits)
        {
            if (n.Age == 200 && !Favour.None && Castle.Day(w) > .5f) w.Once("Where the sun lies on the floor, the ice is wet.", 300);
            // He has sat there for four hundred years. Whoever goes out again finds him as he was.
            if (n.Age > 60 && Far(h.Feet, Castle.Hall) > 34) { w.Rest("wakes"); return; }
            int fires = w.Fact("castle.fires").Length; it.Wakes = Mix(it.Wakes, Math.Min(1, fires * .5f), .02f); if (fires > n.Lit) { n.Lit = fires; w.Cue(fires == 1 ? "ice-crack" : "ice-swell", it.Heart, 1); if (fires == 1) w.Once("Behind the ice an eye has moved.", 220); }
            if (fires >= 2 && ++n.Wait > 80) { n.Rose = n.Age; it.Go(Order.Rises); w.Facts["castle.awake"] = "1"; w.Cue("ice-break", it.Heart, 1.5f); w.Cue("ice-breath", it.Heart, 1); w.Quake(it.Feet, 1); w.Speak("“Who has opened my gate?”", 200); }
        }
        // He does not let anybody go who has opened his gate. But whoever has fallen before him four times, he has let go in his mind already.
        else if (w.Lost >= 4) { if (it.Hostile && Far(h.Feet, Castle.Hall) > 34) { w.Rest("fight"); return; } }
        else if (h.Feet.Z > Castle.Hall.Z + 16.6f && it.Mood is not (Order.Gone or Order.Falls or Order.Remembers)) { h.Feet = h.Feet with { Z = Castle.Hall.Z + 16.6f }; if (n.Age - n.Rose > 60) w.Once("The way out is white, and as hard as the wall.", 220); }
        // While one blinks, the ice leaves the hall and the court.
        if (it.Mood is Order.Falls or Order.Remembers && it.Ticks == Blinks) { w.Facts["castle.end"] = "thaw"; w.Cue("icefall", it.Head, 1.2f); }
        if (it.Mood is Order.Falls or Order.Remembers && it.Ticks > 620) { it.Go(Order.Gone); w.Finish(n.Close); }
    }
    private const int Blinks = 330;
    public static float Lid(ProjectGame w, float blend) { if (w.Running is not Enough || Of(w).It is not { Mood: Order.Falls or Order.Remembers } it) return 0; float t = it.Ticks + blend; return Easing.Smooth((t - Blinks + 16) / 13) * (1 - Easing.Smooth((t - Blinks - 10) / 26)); }
    /// <summary>Where his voice comes from.</summary>
    public static Vector3? Voice(ProjectGame w, string text) => w.Running is Enough && text.StartsWith('“') && Of(w).It is { Here: true } it ? it.Head : null;

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill) => LordPilot.Guide(w, Of(w), random, skill);
}
