using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Pass;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The evening in Yunomori, where the road over the pass ends. One lays down the blade, sits in the hot water among the guests and is asked how many men stood in the snow.
/// Whoever stays longer than the others sits there alone when somebody knocks at the gate. Whoever does not hears it from a bed. In the morning one door is ice, or it is not.
/// Facts: "bath.count" is what one said in the water, "water.first" how one met her: cup, sent, silent or slept. What comes after it belongs to the contract of Pass.
/// </summary>
internal sealed class Evening : Hunt
{
    public override string Id => "bath";
    public override string Title => "The last guest";
    public override Place Where => Isle.Of("yunomori");
    public override Step[] Steps { get; } = [new("yard", Yard), new("pool", Pool), new("knock", Knock), new("fire", Fire), new("ice", Ice)];
    /// <summary>One comes with Tokuji, after him, or without having met him. The guests go home at half past nine.</summary>
    public override bool Ready(ProjectGame w) => w.Hour is > 15.2f and < 20.8f && Far(w.Hunter.Feet, Middle) < 13;

    // ---------------------------------------------------------------- the places

    private const float Angle = .06f; private static Vector2 Edge => BathYard.Edge_(Angle); private static Vector2 Into => Vector2.Normalize(BathYard.Pool - Edge);
    internal static Vector3 Middle => BathYard.On(BathYard.Pool.X, BathYard.Pool.Y);
    /// <summary>Where one sits in the water, and the flat stone at the edge on which the blade lies meanwhile.</summary>
    private static Vector3 Seat => BathYard.On(Edge.X + Into.X * .80f, Edge.Y + Into.Y * .80f);
    private static Vector3 Beside => BathYard.Stand(Edge.X - Into.X * .95f, Edge.Y - Into.Y * .95f);
    private static Vector3 Stone { get { var p = Edge - Into * .50f + new Vector2(-Into.Y, Into.X) * .62f; return BathYard.On(p.X, p.Y, .255f); } }
    private static Vector3 Gate => BathYard.Stand(-1.7f, -1.45f);
    /// <summary>The flat stone between the two posts, on which the cup stands.</summary>
    private static Vector3 Bar => BathYard.On(-1.7f, -1.45f, .122f);
    private static Homestead Home => Yunomori.Fishers.At;
    private static Vector3 Mat => Home.On(.62f, .60f, .62f); private static Vector3 Sill => Home.On(-Yunomori.Fishers.House.X + 1.5f * Townhouse.Ken, 0, Yunomori.Fishers.House.Z + 1.2f);
    /// <summary>The door that is ice in the morning.</summary>
    private static Vector3 Door(float up, float out_ = 0, float aside = 0) => Yunomori.Icy.At.On(aside, up, Yunomori.Icy.House.Z + out_);

    internal static string Map => $"gate {Gate:F1} sill {Sill:F1} mat {Mat:F1} door {Home.On(-Yunomori.Fishers.House.X + 1.5f * Townhouse.Ken, 0, Yunomori.Fishers.House.Z):F1} half {Yunomori.Fishers.House.X:F1} {Yunomori.Fishers.House.Z:F1} ice {Door(0, 2):F1} lane {string.Join(" ", BathYard.Lane.Select(p => $"{p:F1}"))}";
    /// <summary>He sits down while you do. Until then his place is empty, so that nobody sees him appear in it.</summary>
    internal static bool Undresses(ProjectGame w) => w.Fact("roads.end") == "yunomori" && w.Fact("hunt.bath") is "" or "yard" && Far(w.Hunter.Feet, Middle) < 60;
    /// <summary>The way from the street into the yard, for whoever tries the game without having seen it.</summary>
    internal static Vector3? Next(ProjectGame w) { if (w.Fact("roads.end") != "yunomori" || w.Fact("hunt.bath") != "") return null; var h = w.Hunter.Feet; var turn = BathYard.On(-3.9f, -3.6f); return Far(h, Middle) < Far(turn, Middle) - .5f ? Beside : Far(h, Gate) > 1.2f && Far(h, Middle) > Far(Gate, Middle) ? Gate : turn; }
    /// <summary>For the studio: where a step begins, and where one looks.</summary>
    internal static (Vector3 At, Vector3 To) From(string step) => step switch { "fire" => (Mat, Home.On(.75f, .9f, -.55f)), "ice" => (Mat, Sill), _ => (BathYard.Stand(-5.4f, -6.7f), Middle) };

    // ---------------------------------------------------------------- what one game remembers

    internal sealed class Now
    {
        public bool Here, Leaves, Gone, In, Asks, Stays, Out, Bed, Cup, Shuts; public string Said = "", Answer = ""; public int Ticks, Heard; public float Lid, LidBefore; public (string Id, string Text, int From)? Says;
        public int Pick = -1, Stuck, Aside, Wait; public Vector3 Was;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    public override void Clear(ProjectGame w) { base.Clear(w); if (w.Hunter.Seated) Up(w, w.Hunter.Feet); float lid = Of(w).Lid; Games.Remove(w); (Of(w).Lid, Of(w).LidBefore) = (lid, lid); /* Eyes that are closed open again in the next step. */ ColdWater.Forget(w); w.Dog.Naps = false; w.Dog.Leave(); }

    /// <summary>Whether somebody sits in the water without a blade. Then the others go on talking.</summary>
    internal static bool Bathes(ProjectGame w) => w.Running is Evening && w.Hunter.Seated && w.Fact("hunt.bath") is "pool" or "yard";
    /// <summary>Whether the two in the pool have to be quiet, because one of them talks to you.</summary>
    internal static bool Talks(ProjectGame w) => w.Running is Evening && w.Fact("hunt.bath") == "pool" && Of(w) is { Out: false } n && (n.Ticks < 1500 || n.Asks || n.Says != null);
    /// <summary>Whether somebody sits there and nothing is asked of them.</summary>
    internal static bool Quiet(ProjectGame w) => w.Running is Evening && w.Fact("hunt.bath") is "yard" or "pool" && Of(w) is { Asks: false, Says: null, Out: false, Shuts: false };
    /// <summary>Whether everybody has opened their eyes.</summary>
    internal static bool Stares(ProjectGame w) => w.Running is Evening && Of(w).Said == "more";
    /// <summary>What one of the guests says to you, for their lips.</summary>
    internal static (string Text, float Since)? Lips(ProjectGame w, string id) => w.Running is Evening && Of(w).Says is { } s && s.Id == id ? (s.Text, (Of(w).Ticks - s.From) / 60f) : null;
    /// <summary>Whether this is the hour in which she stands at the gate.</summary>
    internal static bool Knocks(ProjectGame w) => w.Running is Evening && w.Fact("hunt.bath") == "knock";
    /// <summary>How far the eyes are closed, from 0 to 1.</summary>
    internal static float Lid(ProjectGame w, float blend) => w.Running is Evening ? Easing.Smooth(float.Lerp(Of(w).LidBefore, Of(w).Lid, blend)) : 0;
    internal static Vector3? Voice(ProjectGame w, string text) => w.Running is Evening && Of(w).Says is { } s && s.Text == text ? s.Id is "toyo" or "dokai" ? Bathers.Mouth(s.Id) + new Vector3(0, .1f, 0) : s.Id == "isaku" ? Home.On(-.1f, 1.5f, -.6f) : null : null;

    private static void Speak(ProjectGame w, string id, string text, int ticks) { Of(w).Says = (id, text, Of(w).Ticks); w.Speak(text, ticks); }
    private static void Down(ProjectGame w, Vector3 at, float low, Vector3 to) { var h = w.Hunter; h.Feet = h.FeetBefore = at; h.Seated = true; h.Low = low; h.Face(to); h.Pitch = -.02; }
    private static void Up(ProjectGame w, Vector3 at) { var h = w.Hunter; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = at; }
    /// <summary>The eyes close, something happens, and they open again.</summary>
    private static IEnumerable<Func<bool>> Shut(ProjectGame w, Action then, int dark = 40) { var n = Of(w); n.Shuts = true; yield return () => n.Lid >= 1; then(); int t = 0; yield return () => ++t > dark; n.Shuts = false; }

    // ---------------------------------------------------------------- the water

    private static IEnumerable<Func<bool>> Yard(ProjectGame w)
    {
        var n = Of(w); w.Dog.Visit(BathYard.Stand(Edge.X - Into.X * 1.0f + .9f, Edge.Y - Into.Y * 1.0f + .7f), Middle);
        yield return () => n.In || Away(w, 40); if (!n.In) yield break;
        foreach (var part in Shut(w, () => { Down(w, Seat, .52f, Middle); w.Cue("splash", Seat, .6f); })) yield return part;
    }

    private static IEnumerable<Func<bool>> Pool(ProjectGame w)
    {
        var n = Of(w); n.In = true; Down(w, Seat, .52f, Middle); w.Dog.Naps = true; w.Dog.Visit(BathYard.Stand(Edge.X - Into.X * 1.0f + .9f, Edge.Y - Into.Y * 1.0f + .7f), Middle); int t = 0;
        yield return () => ++t > 300;
        if (w.Fact("roads.end") == "yunomori" && w.Fact("bath.count") == "")
        {
            Speak(w, "toyo", "“How many were there today?” says Toyo, and does not mean him.", 100000); n.Asks = true; t = 0; yield return () => n.Said != "" || ++t > 1500;
            n.Asks = false; if (n.Said == "") n.Said = "silent"; w.Facts["bath.count"] = n.Said; w.Speak("", 0); n.Says = null;
            // Three of them were asleep. Now nobody is.
            t = 0; yield return () => ++t > (n.Said == "more" ? 250 : 90);
            Speak(w, "toyo", n.Said switch { "more" => "“Nobody is missing here,” says Toyo.", "forty" => "“There you are,” says Toyo, and looks at him for a long time.", _ => "“They never say it,” says Toyo." }, 260);
            t = 0; yield return () => ++t > 420;
        }
        n.Said = n.Said == "more" ? "told" : n.Said; Speak(w, "dokai", "“Three knocks,” says the pilgrim, with his eyes shut. “Never four.”", 270); t = 0; yield return () => ++t > 300; n.Says = null; n.Ticks = Math.Max(n.Ticks, 1500);
        // The guests go home one after the other, and it gets dark. Nobody has to stay.
        yield return () => n.Stays || n.Out || w.Hour > 21.2f;
        if (n.Out) { foreach (var part in Shut(w, () => Up(w, Beside), 20)) yield return part; w.Facts["water.first"] = "slept"; yield break; }
        foreach (var part in Shut(w, () => { w.Hour = MathF.Max(w.Hour, 21.7f); w.Hunter.Lamp.Lit = false; w.Hush(); }, 90)) yield return part;
    }

    // ---------------------------------------------------------------- the knock

    private static IEnumerable<Func<bool>> Knock(ProjectGame w)
    {
        if (w.Fact("water.first") == "slept") yield break;
        var n = Of(w); w.Facts.Remove("water.first"); w.Facts.Remove("water.cup"); Down(w, Seat, .52f, Middle); w.Hour = MathF.Max(w.Hour, 21.7f); w.Hunter.Lamp.Lit = false; w.Dog.Naps = false; w.Dog.Visit(BathYard.Stand(Edge.X - Into.X * 1.0f + .9f, Edge.Y - Into.Y * 1.0f + .7f), Gate); 
        yield return () => n.Here; n.Asks = true; int t = 0; yield return () => n.Answer != "" || ++t > 1100;
        n.Asks = false; if (n.Answer == "") n.Answer = "silent";
        if (n.Answer == "cup")
        {
            foreach (var part in Shut(w, () => Up(w, Beside), 20)) yield return part;
            // Whoever thinks better of it on the way to the gate has not opened either.
            t = 0; yield return () => n.Cup || ++t > 2700 || Away(w, 40);
            if (n.Cup)
            {
                // Nobody sees her take it. One blinks, a cup is set down, and it stands where it stood.
                w.Facts["water.cup"] = "full"; w.Cue("cup", Bar, .8f); t = 0; yield return () => ++t > 100; foreach (var part in Shut(w, () => { w.Facts["water.cup"] = "ice"; w.Cue("cup", Bar, .6f); Cold.Freeze(w); }, 70)) yield return part;
                w.Speak("“It is still warm,” she says, and thanks you.", 300); t = 0; yield return () => ++t > 200;
            }
            else n.Answer = "silent";
        }
        else if (n.Answer == "sent") { w.Speak("“There is none here,” you say.", 170); t = 0; yield return () => ++t > 230; w.Speak("“Then I ask next door,” she says. “Forgive me.”", 280); t = 0; yield return () => ++t > 250; }
        w.Facts["water.first"] = n.Answer; w.Facts["evening.cup"] = n.Answer == "sent" ? "away" : n.Answer; n.Leaves = true;
        if (n.Answer != "cup")
        {
            // Three knocks, but not here. A door slides, as a door slides for a guest. Whoever has got out of the water by then can still do nothing about it.
            t = 0; yield return () => ++t > 900; w.Cue("knock", Door(1.3f), 1); t = 0; yield return () => ++t > 230; w.Cue("door", Door(1), .9f); t = 0;
        }
        t = 0; yield return () => ++t > 200 && n.Gone;
        if (w.Hunter.Seated) { t = 0; yield return () => n.Out || ++t > 600; foreach (var part in Shut(w, () => Up(w, Beside), 20)) yield return part; }
    }

    // ---------------------------------------------------------------- the night, and the morning

    private static IEnumerable<Func<bool>> Fire(ProjectGame w)
    {
        var n = Of(w); int t = 0; if (w.Hour is > 5 and < 20) w.Hour = 20.9f; w.Dog.Naps = false; w.Dog.Visit(Sill, Mat); bool said = false;
        yield return () => { if (!said && Far(w.Hunter.Feet, Sill) < 6) { said = true; w.Dog.Visit(Home.On(1.5f, .60f, .75f), Mat); Speak(w, "isaku", w.Fact("water.first") == "slept" ? "“There is room by the fire,” says Isaku." : "“There is room by the fire,” says Isaku. He does not ask who knocked.", 280); } return n.Bed || Away(w, 90); };
        if (!n.Bed) yield break;
        w.Dog.Naps = true; bool slept = w.Fact("water.first") is "" or "slept"; foreach (var part in Shut(w, () => { Down(w, Mat, .34f, Home.On(.75f, .9f, -.55f)); w.Hour = 2; }, 60)) yield return part; t = 0; yield return () => ++t > 200;
        if (slept)
        {
            // One hears it from the bed, and one is glad that it is not here.
            w.Facts["water.first"] = "slept"; w.Cue("knock", Door(1.3f), 1); t = 0; yield return () => ++t > 110; w.Speak("“Forgive me. A cup of cold water.”", 240); t = 0; yield return () => ++t > 330; w.Cue("door", Door(1), .9f); t = 0; yield return () => ++t > 200;
        }
        foreach (var part in Shut(w, () => { w.Hour = 6.7f; w.Hunter.Health = 100; w.Facts["slept"] = "1"; Up(w, Mat); }, 80)) yield return part;
    }

    private static IEnumerable<Func<bool>> Ice(ProjectGame w)
    {
        bool cup = w.Fact("water.first") == "cup"; if (w.Fact("water.first") == "") yield break; w.Dog.Naps = false; if (w.Hour is < 5 or > 12) w.Hour = 6.7f;
        // Shino pays, and asks for nothing in the street. Whoever wants to hear more goes to her. The dog goes the other way, to where it happened, and stops before the threshold.
        int t = 0; yield return () => ++t > 100; if (Inside(w.Hunter.Feet)) Speak(w, "isaku", "“Shino is awake already,” says Isaku.", 230);
        w.Dog.Visit(Ground.On(cup ? Gate : Door(0, 1.6f, -1.9f)), cup ? Bar : Door(1)); yield return () => w.Fact("bath.seen") != "" || Away(w, 90); if (w.Fact("bath.seen") == "") yield break;
        t = 0; yield return () => ++t > 300; w.Finish(Verdict.None);
    }

    /// <summary>Whoever goes away in the middle of it has had this evening, and no other story waits for them.</summary>
    private static bool Away(ProjectGame w, float far) { if (Far(w.Hunter.Feet, Isle.Of("yunomori").At) < far + 25) return false; w.Finish(Verdict.None); if (w.Fact("bath.count") == "" && w.Fact("water.first") == "") w.Facts.Remove("hunt.bath"); return true; }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Ticks++; n.LidBefore = n.Lid; n.Lid = Math.Clamp(n.Lid + (n.Shuts ? 1 : -1) / 45f, 0, 1); if (Knocks(w) && !n.Gone) { n.Here = ColdWater.Visit(w, n.Leaves); n.Gone = n.Leaves && !n.Here; }
        if (n.Says is { } s && n.Ticks - s.From > 330 && !n.Asks) n.Says = null;
    }

    // ---------------------------------------------------------------- the hands

    private static readonly (PlayerButtons Press, string Text, string Does)[] Counts = [(Interact, "[look] “Forty-one.”", "more"), (Reload | Inventory, "[scroll] “Forty.”", "forty"), (Use, "[charm] Say nothing", "silent")];
    private static readonly (PlayerButtons Press, string Text, string Does)[] Waters = [(Interact, "[look] Get up and bring it to her", "cup"), (Reload | Inventory, "[scroll] “There is none here.”", "sent"), (Use, "[charm] Be quiet", "silent")];
    private static (PlayerButtons Press, string Text, string Does)[] Sayings(ProjectGame w) => Knocks(w) ? Waters : Counts;
    public override bool Asks(ProjectGame w) => Of(w).Asks;
    public override (string Do, string Then)[]? Choices(ProjectGame w) => [.. Sayings(w).Select(s => (s.Text, ""))];
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); if (!n.Asks) { n.Heard = 0; return false; } if (++n.Heard < 45) return true;
        foreach (var (press, _, does) in Sayings(w)) if ((input.Pressed & press) != 0) { if (Knocks(w)) n.Answer = does; else n.Said = does; break; }
        return true;
    }

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); string step = w.Fact("hunt.bath"); if (n.Shuts || n.Asks) yield break;
        if (step == "yard" && !n.In && Bathers.Here(w)) yield return new("bath.in", Stone, "Lay down the blade and get in", g => Of(g).In = true) { Reach = 3 };
        if (step == "pool" && w.Hunter.Seated && n.Ticks > 1500 && n.Says == null && !n.Stays && !n.Out)
        {
            yield return new("bath.out", Stone, "Take the blade and get out", g => Of(g).Out = true) { Reach = 3 };
            yield return new("bath.stay", Middle + new Vector3(0, .35f, 0), "Close your eyes for a while", g => Of(g).Stays = true) { Reach = 5 };
        }
        if (step == "knock" && n.Gone && w.Hunter.Seated) yield return new("bath.out", Stone, "Take the blade and get out", g => Of(g).Out = true) { Reach = 3 };
        if (step == "knock" && n.Answer == "cup" && !n.Cup && !w.Hunter.Seated) yield return new("water.give", Bar, "Set a cup of cold water between the posts", g => Of(g).Cup = true) { Reach = 2.6f };
        if (step == "fire" && !n.Bed && !w.Hunter.Seated) yield return new("bath.bed", Mat + new Vector3(0, .1f, 0), "Lie down by the fire", g => Of(g).Bed = true) { Reach = 2.4f };
        if (step == "ice" && w.Fact("water.first") != "cup") yield return new("ice.door", Door(1.1f), "Look closely", g => { g.Facts["bath.seen"] = "1"; g.Tell("The ice is on the inside. Somebody has set out two cups.", 270); }) { Reach = 3.2f };
    }
    /// <summary>What stays for whoever comes back: the cup in the gate.</summary>
    /// <summary>Where the eleventh towel is after everything: it still hangs in its place, or she has left it on the bench of whoever gave her water. Whoever killed her finds a dry one, like the others.</summary>
    internal static Vector3? Towel(ProjectGame w) => w.Fact("water.towel") != "" ? null : w.Fact("hunt.water") switch { "bound" => BathYard.Steams(BathYard.Frozen), "settled" => ColdWater.Bench - new Vector3(0, .34f, 0), _ => null };
    internal static IEnumerable<Handle> Left(ProjectGame w) { if (Towel(w) is { } towel && w.Running == null) yield return new("water.towel", towel, "Take the towel of ice along", g => { g.Facts["water.towel"] = "mine"; g.Cue("ice-crack", towel, .5f); g.Tell("It does not melt, not even in the sleeve.", 280); }) { Reach = 2.6f }; if (w.Fact("water.cup") == "ice" && !Knocks(w)) yield return new("ice.cup", Bar + new Vector3(0, .05f, 0), "Look closely", g => { g.Facts["bath.seen"] = "1"; g.Tell("Ice, up to the edge. It has the print of a lip.", 250); }) { Reach = 2.4f }; }

    // ---------------------------------------------------------------- the picture

    private static readonly House Cup = new("evening-cup", (m, fine, _) => m.Turned(Looks.Clay, default, [new(0, .004f), new(.026f, 0), new(.034f, .012f), new(.039f, .062f), new(.0365f, .062f), new(.032f, .014f), new(0, .012f)], null, 28), .2f);
    private static readonly House Frozen = new("evening-cup-ice", (_, fine, _) => fine.Turned(Pass.Snow.Ice, default, [new(.0365f, .050f), new(.0370f, .0625f), new(.026f, .0655f), new(0, .0650f)], null, 28), .2f);
    /// <summary>A low board for what one takes off, with a folded towel. The blade lies across it.</summary>
    private static readonly House Board = new("evening-board", (m, _, _) => { m.Slab(Looks.Damp, new(0, -.055f, 0), new(1.04f, .020f, .34f), 0); foreach (float x in (float[])[-.36f, .36f]) m.Slab(Looks.Damp, new(x, -.080f, 0), new(.06f, .040f, .32f), 0); }, 1);
    /// <summary>Ice that came through the gaps of a door from inside, ran down and froze as it ran.</summary>
    private static readonly House Iced = new("evening-door-ice", (_, fine, _) =>
    {
        // A skin of ice over the whole door, thicker towards the sill, and over it what ran down last.
        for (int i = 0; i < 13; i++)
        {
            float x = -.80f + 1.60f * (i + .5f) / 13, top = 1.25f + .75f * Maker.Dice(i, 1611) * (.6f + .4f * MathF.Sin(i * .7f)), thick = .070f + .030f * Maker.Dice(i, 1612);
            fine.Tube(Pass.Snow.Ice, [.. Enumerable.Range(0, 7).Select(k => new Vector3(x + .016f * MathF.Sin(k * 1.6f + i * 1.3f), top + (.30f - top) * k / 6f, -.022f + .020f * MathF.Pow(k / 6f, 3)))], t => thick * (.25f + .75f * MathF.Pow(t, .35f)), new(.5f, .6f, 1), 6);
        }
        for (int i = 0; i < 24; i++)
        {
            float x = -.80f + 1.60f * (i + .5f * Maker.Dice(i, 1601)) / 24, top = .62f + 1.42f * MathF.Pow(Maker.Dice(i, 1602), .6f), long_ = .25f + 1.1f * Maker.Dice(i, 1603), low = MathF.Max(.31f, top - long_), thick = .020f + .030f * Maker.Dice(i, 1604);
            fine.Tube(Pass.Snow.Ice, [.. Enumerable.Range(0, 7).Select(k => new Vector3(x + .014f * MathF.Sin(k * 1.7f + i), top + (low - top) * k / 6f, .024f + .006f * MathF.Sin(k * 3 + i * 2)))], t => thick * (.35f + .65f * MathF.Pow(MathF.Sin(MathF.PI * Math.Clamp(t, .03f, .97f)), .5f)) * (1 + .2f * MathF.Sin(t * 11 + i)), new(.05f + .4f * Maker.Dice(i, 1605), 1, 1), 6);
        }
        for (int i = 0; i < 15; i++) { float x = -.82f + 1.64f * Maker.Dice(i, 1606), l = .05f + .20f * Maker.Dice(i, 1607), r = .009f + .012f * Maker.Dice(i, 1608); fine.Turned(Pass.Snow.Ice, new(x, 2.06f, .05f + .05f * Maker.Dice(i, 1609)), [new(0, -l), new(r * .3f, -l * .8f), new(r * .7f, -l * .35f), new(r, 0), new(0, .012f)], null, 8); }
    }, 1);

    internal static House[] Shown => [Iced];
    /// <summary>What lies there whether the story runs or not.</summary>
    internal static void Stays(ProjectGame w, Canvas canvas)
    {
        if (w.Fact("water.first") is not ("" or "cup") && w.Fact("hunt.bath") != "knock" && Vector3.Distance(canvas.Eye, Door(1)) < 60) Iced.Draw(canvas, Yunomori.Icy.At.Place with { Translation = Door(0, .02f) });
        if (w.Fact("water.cup") is "full" or "ice" && Vector3.Distance(canvas.Eye, Bar) < 25) { var at = Matrix4x4.CreateTranslation(Bar); Cup.Draw(canvas, at); if (w.Fact("water.cup") == "ice") Frozen.Draw(canvas, at); }
    }
    public override void Draw(ProjectGame w, Canvas canvas)
    {
        if (Knocks(w)) Frost.Draw(w, canvas, ColdWater.Of(w));
        // The blade lies on the board, an arm's length too far away.
        if (!w.Hunter.Seated || w.Fact("hunt.bath") is not ("pool" or "knock" or "yard")) return; float turn = MathF.Atan2(Into.X, Into.Y) + 1.35f; Board.Draw(canvas, Matrix4x4.CreateRotationY(turn + MathF.PI / 2) * Matrix4x4.CreateTranslation(Stone + new Vector3(0, .03f, 0))); var place = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(Stone + new Vector3(0, .03f, 0));
        foreach (var (name, mesh) in Blade.Kit.Scabbard.Concat(Blade.Kit.Katana.Where(k => k.Name != "steel"))) canvas.Scene.Batches.Add(new(mesh, [new(place, Vector4.Zero)]) { Id = "evening-blade-" + name });
    }

    // ---------------------------------------------------------------- the pilot

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Pick < 0) n.Pick = Environment.GetEnvironmentVariable("NIGHT_PICK") is { Length: 1 } own ? own[0] - (char)48 : (int)(random.Value() * 3.999f); if (n.Wait > 0) n.Wait--; string step = w.Fact("hunt.bath");
        PlayerCommand Press(PlayerButtons b) { if (n.Wait > 0) return default; n.Wait = 24; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to) { n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = (int)((random.Value() - .5f) * 120); } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .8f ? 1 : 0)); }
        PlayerCommand Touch(string id, Vector3 at, float near, Vector3? stand = null) => Far(Flat(stand ?? at), Flat(h.Feet)) > near && !h.Seated ? Walk(stand ?? at) : Look(at, w.Offer?.Id == id ? Press(Interact) : default);
        // Zero brings the cup, one sends her away, two is quiet, and three gets out in time.
        if (n.Asks) { var say = Sayings(w)[n.Pick % 3]; return Look(Knocks(w) ? Bar : Bathers.Mouth("toyo"), Press(say.Press & (Interact | Reload | Use))); }
        if (n.Shuts) return default;
        if (step == "yard") return Touch("bath.in", Stone, 1.2f, Beside);
        if (step == "pool") return n.Pick == 3 ? Touch("bath.out", Stone, 9) : Touch("bath.stay", Middle + new Vector3(0, .35f, 0), 9);
        if (step == "knock" && n.Gone && h.Seated) return Touch("bath.out", Stone, 9);
        if (step == "knock") return n.Answer == "cup" && !n.Cup && !h.Seated ? Touch("water.give", Bar, 1.3f, Gate) : Look(Bar, default);
        if (step == "fire") return h.Seated ? default : Inside(h.Feet) ? Touch("bath.bed", Mat + new Vector3(0, .1f, 0), 1.2f) : Leads(h.Feet, Sill, Walk) ?? Walk(Home.On(-Yunomori.Fishers.House.X + 1.5f * Townhouse.Ken, 0, h.Feet.Y < Mat.Y - .5f && Far(h.Feet, Sill) > 1 ? Yunomori.Fishers.House.Z + 1.0f : 0));
        if (step == "ice")
        {
            bool cup = w.Fact("water.first") == "cup"; if (w.Fact("bath.seen") != "") return default; if (Inside(h.Feet)) return Walk(Home.On(-Yunomori.Fishers.House.X + 1.5f * Townhouse.Ken, 0, Yunomori.Fishers.House.Z + 1.6f)); var stand = cup ? Gate : Ground.On(Door(0, 1.5f, -1.0f));
            return Far(Flat(stand), Flat(h.Feet)) > 3 && Leads(h.Feet, stand, Walk) is { } way ? way : Touch(cup ? "ice.cup" : "ice.door", cup ? Bar : Door(1.1f), 1.3f, stand);
        }
        return default;
    }
    private static bool Inside(Vector3 at) { var p = at - Home.On(0, 0, 0); return MathF.Abs(p.X) < Yunomori.Fishers.House.X && MathF.Abs(p.Z) < Yunomori.Fishers.House.Z; }
    /// <summary>Out of the yard through the gate, and along the street.</summary>
    private static PlayerCommand? Leads(Vector3 from, Vector3 to, Func<Vector3, PlayerCommand> walk)
    {
        Vector3[] way = [BathYard.On(-5.4f, -6.7f), BathYard.On(-3.9f, -3.6f), .. BathYard.Lane.Reverse()]; int near = Enumerable.Range(0, way.Length).MinBy(i => Far(way[i], from)), goal = Enumerable.Range(0, way.Length).MinBy(i => Far(way[i], to));
        if (near == goal) return null; int next = near + Math.Sign(goal - near); return walk(way[next]);
    }
}
