using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// The contract "Lend me a ladle". Isa pays for an end of the knocking, and says that it rained that night and nobody heard a thing. The signs lie along the whole coast: a boat full of water without a hole and a nail that shines, at the
/// pier; ladles without a bottom, at the frame above the drowned temple; and with the umbrella maker the sixth of six umbrellas, which nobody has fetched, and somebody who says that it did not rain. In the first calm night one sits in the boat, see <see cref="Bout"/>.
/// In the end one sinks them, binds them, or opens the umbrella that one of them has ordered, climbs over and bails with them, until the others come at last.
/// Facts: "ladle.asked", "ladle.sign.*", "ladle.name", "ladle.kasa" (one has the sixth umbrella), "ladle.tries", "ladle.end" and "hunt.ladle" = killed, bound or settled.
/// </summary>
internal sealed class Lend : Hunt
{
    public override string Id => "ladle";
    public override string Title => "Lend me a ladle";
    public override Place Where => Isle.Of("amagaura");
    public override Step[] Steps { get; } = [new("signs", Signs), new("fight", Fight), new("after", After)];
    public override bool Ready(ProjectGame w) => w.Fact("ladle.asked") != "" && (w.Fact("rest.ladle") is "fight" or "after" || Near(w, 140));
    /// <summary>One walks from sign to sign as one likes. Whatever beast is on the road has nothing to do with it.</summary>
    public override bool LetsGo => false;
    private static bool Near(ProjectGame w, float far) => Far(w.Hunter.Feet, Isle.Of("amagaura").At) < far || Far(w.Hunter.Feet, Isle.Of("umbrellas").At) < far * .6f || Far(w.Hunter.Feet, Isle.Of("temple").At) < far * .7f;

    /// <summary>What one game remembers of a step that runs.</summary>
    internal sealed class Now
    {
        public int Ticks, Sat, Kneels = -1, Fails = -1, Bails, Lights = -1, Wait, Stuck, Aside, Pick = -1; public bool Shuts, With, Landed; public float Lid, LidWas, From = -1; public Vector3 Was; public Verdict Wish; public Bout? Bout; public string How = "";
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) { Games.Remove(w); Bags.Remove(w); }
    public override void Clear(ProjectGame w)
    {
        base.Clear(w); var last = Of(w); if (last.Bout != null) { Knocks.Of(w).Quits(); w.Hunter.Lamp.Unhook(); w.Facts["ladle.dawn"] = "1"; if (Skiff.Of(w).Aboard) Skiff.Of(w).Lands(w); } if (w.Hunter.Seated) w.Hunter.Seated = false; Games.Remove(w); var n = Of(w); (n.Lid, n.LidWas, n.Pick, n.Wish) = (last.Lid, last.Lid, last.Pick, last.Wish); w.Bound = 0;
    }
    private static string Step_(ProjectGame w) => w.Running is Lend ? w.Fact("hunt.ladle") : "";
    /// <summary>The night of the contract: its sky is its own, and nobody else knocks.</summary>
    public static bool Night(ProjectGame w) => Step_(w) is "fight" or "after";
    /// <summary>Whether the rain does what the contract wants.</summary>
    internal static bool Weathers(ProjectGame w) => Night(w) || w.Fact("ladle.dawn") != "" || w.Running is Lend && w.Fact("ladle.night") != "";
    /// <summary>How it has ended, or empty.</summary>
    public static string Done(ProjectGame w) => w.Fact("hunt.ladle") is ("killed" or "bound" or "settled") and var how ? how : "";
    internal static void Rain(ProjectGame w, bool rains, bool atOnce = false) => Tale.Seat.Rains(w, rains, atOnce);
    internal static float Lid(ProjectGame w, float blend) => Easing.Smooth(float.Lerp(Of(w).LidWas, Of(w).Lid, blend));

    private static Func<bool> For(int ticks) { int t = 0; return () => ++t > ticks; }
    private static IEnumerable<Func<bool>> Shut(ProjectGame w, Action then, int dark = 30) { var n = Of(w); n.Shuts = true; yield return () => n.Lid >= 1; then(); yield return For(dark); n.Shuts = false; }

    // ---------------------------------------------------------------- what one finds

    /// <summary>The place at the end of the pier where one waits, and where the ladles hang on the frame above the temple.</summary>
    internal static Vector3 Bench => Amagaura.On(.9f, .1f, -.55f);
    internal static readonly Vector3 Row = new(-10.2f, Sunken.Brim + 2.65f, 45.25f), Sixth = new(.95f, 2.02f, Workshop.Front + .10f);
    private static readonly (string Id, Func<Vector3> At, string Look, string Text, string Noted, float Reach)[] Clues =
    [
        ("rail", () => Amagaura.On(Pier.Moored.X + .85f, -.42f, Pier.Moored.Z + .4f), "Look at the rail of the full boat", "It is full to the brim, and it has no hole. The rail is scraped, from the outside, by many ladles.", "Scraped from outside", 3.1f),
        ("nail", () => Amagaura.On(Pier.Ladle.X + .1f, 1.42f, Pier.Ladle.Z), "Look at the nail", "It shines like silver. Every still evening a new cord hangs on it.", "A nail that shines", 2.6f),
        ("open", () => Sunken.On(Row.X, Row.Y - .3f, Row.Z), "Look at the ladles", "None of them has a bottom. On the board stands: give this one, if you are asked at sea.", "No bottom in any", 3.0f),
        ("sixth", () => Workshop.On(Sixth.X, 1.65f, Sixth.Z), "Look at the one with the paper tag", "“Six were ordered, for one boat,” says the umbrella maker. “Five have walked home. This one was never fetched.”", "The sixth of six", 2.5f)
    ];
    private static readonly (string Id, string Name, string Called, string Book)[] Names =
    [
        ("nureonna", "Nure-onna", "the wet woman", "She stands on the shore and holds out a child. Whoever takes it cannot let it go again."),
        ("umibozu", "Umibozu", "the monk of the sea", "Large and black, and always alone. He asks for a barrel. One puts out the light and says nothing."),
        ("funayurei", "Funayurei", "the ghosts of a boat", "They were not fetched. They ask for a ladle, and fill the boat of whoever gives them a whole one. They go to a light.")
    ];
    private static bool Has(ProjectGame w, string sign) => w.Fact("ladle.sign." + sign) != ""; private static int Found(ProjectGame w) => Clues.Count(c => Has(w, c.Id));
    private static bool Right_(ProjectGame w) => w.Fact("ladle.name") == "funayurei";
    public override Tale.Riddle? Riddle(ProjectGame w) => Step_(w) is "" or "after" ? null : new([.. Clues.Where(c => Has(w, c.Id)).Select(c => ("ladle_" + c.Id, c.Noted))], [.. Names.Select(n => (n.Name, n.Called, n.Book))], Array.FindIndex(Names, n => n.Id == w.Fact("ladle.name")), Found(w) < 2 ? "One thing is not yet a name." : "", i => { w.Facts["ladle.name"] = Names[i].Id; w.Reading = false; w.Cue("brush", w.Hunter.Eyes, .8f); });
    public override (string Name, string Picture, string Said)? Page(string ending) => ("Funayurei", "boat", ending switch { "killed" => "Nobody claps in Amagaura any more. It is only calm.", "bound" => "When the rain stops, this page knocks three times.", _ => "The shed has six boats again, and they are all in use." });

    private static IEnumerable<Func<bool>> Signs(ProjectGame w)
    {
        yield return () => w.VoiceTicks < 60; if (Found(w) == 0) w.Tell("On your map there are three new marks: the pier, the frame above the temple, the umbrella maker.", 330);
        yield return () => w.Fact("ladle.night") != "" || Found(w) >= 2 && w.LineTicks < 20; if (w.Fact("ladle.night") == "" && w.Fact("ladle.name") == "") w.Tell("[scroll] Write down what it is", 240);
        var n = Of(w); yield return () =>
        {
            if (w.Fact("ladle.night") == "") return false; var h = w.Hunter;
            // Whoever sits there sees the evening go in six seconds, and with it the rain.
            if (!h.Seated) { h.Seated = true; h.Low = .80f; h.Feet = h.FeetBefore = Bench; h.Face(Amagaura.On(-3, 0, 60)); n.From = w.Hour; Rain(w, true); }
            if (n.From is > 20 or < 4) return ++n.Sat > 200; w.Hour = Math.Max(w.Hour, Mix(n.From, 20, Easing.Smooth(++n.Sat / 360f))); if (n.Sat == 200) Rain(w, false); return n.Sat >= 520;
        };
        foreach (var part in Shut(w, () => { w.Hunter.Seated = false; w.Facts.Remove("ladle.night"); }, 10)) yield return part;
    }

    // ---------------------------------------------------------------- the night

    private static IEnumerable<Func<bool>> Fight(ProjectGame w)
    {
        var n = Of(w); n.Lid = n.LidWas = 1; if (w.Hour is > 4.2f and < 20) w.Hour = 20; string at = w.Fact("ladle.shown"); w.Facts.Remove("ladle.shown"); Rain(w, false, true); int tries = int.TryParse(w.Fact("ladle.tries"), out int t) ? t : 0; w.Facts["ladle.tries"] = $"{tries + 1}";
        Skiff.Of(w).Cast(w, 0); w.Dog.Place(Skiff.Landing, Hounds.Dogs.Sit); n.Bout = new(!Right_(w), tries); Knocks.Of(w).Begins(n.Bout, tries > 0 || at != "", at != ""); n.Bout.Tick(w, Skiff.Of(w)); if (at != "") n.Bout.Shown(w, at);
        yield return For(at == "" ? 40 : 1); if (tries == 0 && at == "") w.Tell("Nobody goes further than the rope.", 200); yield return () => false;
    }
    /// <summary>The last ladle is gone. It stops raining, and their boat comes up beside yours.</summary>
    internal static void Kneels(ProjectGame w) { var n = Of(w); n.Kneels = 0; Rain(w, false); w.Hush(); w.Cue("boat-rises", Skiff.Of(w).To(new(2.35f, 0, 0)), 1); }
    /// <summary>A boat has gone down. One comes to the end of the pier again, and it is still the same night.</summary>
    internal static bool Fails(ProjectGame w, string text) { if (Step_(w) == "after") return true; if (Step_(w) != "fight") return false; var n = Of(w); if (n.Fails >= 0 || n.Kneels >= 0) return true; n.Fails = 0; w.Speak(text, 260); w.Cue("boat-sinks", w.Hunter.Feet, 1); return true; }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Ticks++; if (n.Bout is { } lamp && Skiff.Of(w).Aboard && !n.Landed) lamp.Hangs(w, Skiff.Of(w)); n.LidWas = n.Lid; n.Lid = Math.Clamp(n.Lid + (n.Shuts || n.Fails > 50 ? 1 : -1) / 34f, 0, 1); string step = Step_(w);
        if (step == "signs" && !Near(w, 330)) { w.Rest("signs"); return; }
        if (n.Fails >= 0 && n.Fails >= 130 && int.TryParse(w.Fact("ladle.tries"), out int lost) && lost % 3 == 0) { Morning(w); return; }
        if (n.Fails >= 0 && ++n.Fails > 130) { w.Tell(w.Fact("ladle.tries") switch { "1" => "They go where the lantern hangs. [look] Move it, and you have a moment to bail.", "2" => "[guard] Pull a ladle out of a hand, and it does not come back.", _ => "Bail when nobody pours. Pull when a ladle is over the rail." }, 330); w.Open("fight"); return; }
        if (n.Kneels >= 0) n.Kneels++; if (step == "fight" && n.Kneels < 0) Lessons(w, n);
        if (n.Kneels == 150) w.Speak("“Good evening,” says the man in the bow. “We are nearly done.”", 330);
    }
    /// <summary>Whoever has gone down three times is let go: it gets light, they stand on the pier, and hear what they have not looked at yet.</summary>
    private static void Morning(ProjectGame w)
    {
        w.Open("signs"); Of(w).Lid = Of(w).LidWas = 1; w.Hour = 5;
        w.Tell(!Has(w, "open") ? "It gets light, and they are gone. On the frame above the temple hang ladles that nobody gives away." : !Has(w, "sixth") ? "It gets light, and they are gone. The umbrella maker has one that nobody has fetched." : !Right_(w) ? "It gets light, and they are gone. You still do not know what they are called." : "It gets light, and they are gone. In the evening they come again.", 420);
    }
    private static void Lessons(ProjectGame w, Now n)
    {
        if (n.Bout is not { Since: > 200 } b || w.LineTicks > 0) return; var boat = Skiff.Of(w);
        if (!w.Hunter.Hook.Out && b.Taken == 0) w.Once("The boat hook lies on the beams.", 220); else if (b.Taken == 0 && b.Since > 900) w.Once("[guard] Reach out and pull the ladle over the rail", 260); if (w.LineTicks > 0) return;
        if (boat.Full > .30f) w.Once("They go where the lantern hangs. When it moves, they need a moment.", 260); if (w.LineTicks > 0) return; if (b.Hers > .12f) w.Once("Your lantern shows them her boat.", 220);
    }

    // ---------------------------------------------------------------- the hands

    /// <summary>What the hands can do because of this contract, wherever the hunter is. Isa speaks of it once one has sat in her house.</summary>
    public static IEnumerable<Handle> Hands_(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) yield break; string step = w.Fact("hunt.ladle"); var n = Of(w);
        if (w.Fact("ladle.asked") == "" && w.Running == null && (w.Fact("coast.clap") != "" || w.Fact("coast.knocks") != "") && Neighbours.Of(w)["isa"] is { Settled: true } isa && Far(isa.Feet, w.Hunter.Feet) < 4)
            yield return new("ladle.ask", isa.Feet + new Vector3(0, .8f, 0), "Ask Isa what knocks", g => { g.Facts["ladle.asked"] = "1"; g.Speak("“It rained that night,” says Isa. “Nobody heard a thing.” She counts sixty mon onto the mat. “Make it stop.”", 480); }) { Reach = 3 };
        if (step == "signs")
        {
            foreach (var c in Clues) if (!Has(w, c.Id) && Far(c.At(), w.Hunter.Feet) < 6) yield return new("ladle." + c.Id, c.At(), c.Look, g => { g.Facts["ladle.sign." + c.Id] = "1"; if (c.Id == "sixth") g.Speak(c.Text, 420); else g.Tell(c.Text, 330); g.Cue(c.Id == "open" ? "wood" : "brush", c.At(), .5f); }) { Reach = c.Reach };
            if (Has(w, "open") && Knocks.Ladle(w) == "") yield return new("ladle.lend", Sunken.On(Row.X, Row.Y - .3f, Row.Z), "Take a ladle without a bottom", g => { g.Facts["coast.ladle"] = "open"; g.Cue("wood", g.Hunter.Eyes, .5f); }) { Reach = 3 };
            if (Has(w, "sixth") && w.Fact("ladle.kasa") == "") yield return new("ladle.kasa", Workshop.On(Sixth.X, 1.65f, Sixth.Z), "Ask for the sixth umbrella", g => { g.Facts["ladle.kasa"] = "1"; g.Cue("cloth", g.Hunter.Eyes, .6f); g.Speak("“It did not rain that night,” says the umbrella maker. “I heard them up here, until morning. I thought somebody down there would go.”", 520); }) { Reach = 2.5f };
            if (w.Fact("ladle.night") == "") yield return new("ladle.wait", Bench, w.Hour is > 20 or < 4 ? "Sit down and listen" : "Sit down and wait until the rain stops", g => { g.Facts["ladle.night"] = "1"; g.Cue("wood", g.Hunter.Feet, .4f); }) { Reach = 2.4f };
        }
        if (step == "fight" && n.Bout is { } b && n.Kneels < 0) foreach (var h in b.Handles(Skiff.Of(w))) yield return h;
    }

    public override bool Asks(ProjectGame w) => Step_(w) == "fight" && Of(w).Kneels > 240;
    public override (string Do, string Then)[]? Choices(ProjectGame w) => [("[fire] Push the hook through their boat", "Its bone goes into your blade."), ("[scroll] Hold: bind them", Right_(w) ? "They will fight for you once." : "It needs their name, and what you wrote down is not it."), Right_(w) && w.Fact("ladle.kasa") != "" ? ("[look] Open the sixth umbrella", "They will remember you.") : ("[look] Ask what they want", "They answer. It ends nothing.")];
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); if (Step_(w) != "fight") return false; if (n.Kneels < 0) return false; if (n.Kneels <= 240 || n.How != "") return true; bool Pressed(PlayerButtons b) => (input.Pressed & b) != 0;
        if ((input.Held & (Reload | Inventory)) != 0) { w.Bound += 1 / 75f; if (w.Bound >= 1) { w.Bound = 0; if (Right_(w)) End(w, "bound"); else w.Tell("The paper stays empty. That is not their name.", 180); } } else w.Bound = 0;
        if (Pressed(Fire)) End(w, "killed");
        else if (Pressed(Interact))
        {
            if (!Right_(w)) w.Tell("You ask what they want. They look at each other. That is not what they are called.", 230);
            else if (w.Fact("ladle.kasa") == "") w.Speak("“Only a ladle,” they say. “Nobody is coming. Nobody has heard us.”", 330); else End(w, "settled");
        }
        return true;
    }
    private static void End(ProjectGame w, string how) { var n = Of(w); n.How = how; w.Facts["ladle.end"] = how; if (how == "killed") { w.Bones++; w.Cue("bar-break", Skiff.Of(w).To(new(2, .3f, 0)), 1.2f); } else if (how == "bound") { w.Pictures++; w.Cue("bound", Skiff.Of(w).To(new(2, .5f, 0)), 1.2f); } else { w.Friends++; w.Cue("cloth", w.Hunter.Eyes, 1); } w.Hush(); w.Open("after"); }

    // ---------------------------------------------------------------- what comes after

    private static IEnumerable<Func<bool>> After(ProjectGame w)
    {
        var n = Of(w); string how = w.Fact("ladle.end"); if (w.Hour is > 4.2f and < 20) w.Hour = 20.4f; Rain(w, false, true); var boat = Skiff.Of(w); n.How = how; n.Bout = new(false, 0); n.Lid = n.LidWas = 1; w.Hunter.Lamp.Lit = true;
        if (how == "settled")
        {
            // Their boat is yours now. It is full to the rail, and six people sit in it who have bailed for nine years.
            n.With = true; boat.Cast(w, .44f); yield return For(60); w.Speak("“It is his umbrella,” says one of them. “He said that he would have it before the rain.”", 400); yield return () => boat.Thrown >= 1 || w.VoiceTicks < 40; w.Once("[look] Throw out the water", 240);
            int most = 0; yield return () => boat.Thrown >= 4 || ++most > 40 * 60; w.Speak("“It is not enough,” says the man in the bow, just as friendly. “It is never enough.”", 330); most = 0; yield return () => boat.Thrown >= 7 || ++most > 25 * 60;
            // On the shore the noise stops, house by house. Then there are lights on the water, and the first of them is Isa.
            n.Lights = 0; w.Cue("coast-conch", Amagaura.On(0, 1, -34), 1); yield return For(300); w.Tell("The noise in the village has stopped.", 240); most = 0; yield return () => n.Lights > 900 && (boat.Thrown >= 10 || ++most > 20 * 60);
            w.Speak("“Move over,” says Isa, and has a ladle in her hand. “All of you. Bail.”", 340); most = 0; yield return () => ++most > 560; w.Speak("“It did not rain,” says Isa.", 240); yield return For(270);
            foreach (var part in Shut(w, () => Dawn(w), 60)) yield return part; w.Speak("A boat has run up on the beach. It is dry, and nobody is in it.", 330); yield return For(420); Close(w, Verdict.Settled, "“It is light enough,” says Isa, and pushes the first one out."); yield break;
        }
        boat.Cast(w, .05f); int t = 0;
        if (how == "bound") { yield return For(150); w.Speak("Six strokes of ink, side by side. The page is heavy, and it drips.", 330); yield return For(340); }
        else { yield return () => ++t > 300; w.Speak("It goes down without a sound. The ladles stay on the water for a while, all with their cups up.", 400); yield return For(400); }
        foreach (var part in Shut(w, () => Dawn(w), 60)) yield return part; Close(w, how == "bound" ? Verdict.Bound : Verdict.Killed, how == "bound" ? "“It is quiet,” says Isa. In your bag something knocks, three times." : "On the beach they burn the mats of the spare seats. Nami does not carve today.");
    }
    private static void Dawn(ProjectGame w) { var n = Of(w); w.Hunter.Lamp.Unhook(); Skiff.Of(w).Lands(w); w.Hour = 6.5f; n.With = false; n.Lights = -1; n.Landed = true; var h = w.Hunter; h.Place(Ground.On(Amagaura.On(1.6f, 0, -35)), Flat(Amagaura.On(5.5f, 0, -27) - Amagaura.On(1.6f, 0, -35))); w.Dog.Place(Ground.On(Amagaura.On(-.2f, 0, -36)), Hounds.Dogs.Heel); }
    private static void Close(ProjectGame w, Verdict verdict, string last) { w.Facts.Remove("coast.ladle"); w.Finish(verdict); if (w.Fresh == "ladle") w.FreshTicks = -300; w.Speak(last, 460); }

    /// <summary>For whoever has bound them: whenever it stops raining, something in the bag knocks three times.</summary>
    internal static void Bag(ProjectGame w)
    {
        // The contract ends while the eyes are still closed, and after it nobody else opens them.
        if (w.Running is not Lend) { var n = Of(w); n.LidWas = n.Lid; n.Lid = MathF.Max(0, n.Lid - 1 / 34f); }
        // This one morning is dry until the nets are out.
        if (w.Fact("ladle.dawn") != "" && w.Hour is > 9 or < 4.6f && !Night(w)) w.Facts.Remove("ladle.dawn");
        if (w.Tick % 60 == 0 && Beached(w) && Done(w) != "" && (w.Hour is > 10 or < 5 || Far(w.Hunter.Feet, Isle.Of("amagaura").At) > 250)) w.Facts["ladle.shed"] = "1";
        if (Done(w) != "bound" || w.Chapter != Chapter.Free) return; float rain = Skies.Air.Over(w, w.Hunter.Feet).Rain; var b = Bags.GetValue(w, _ => new()); if (rain > .16f) b.Wet = true; else if (rain < .05f && b.Wet) { b.Wet = false; b.Left = 41 * 3; } if (b.Left > 0 && --b.Left % 41 == 0) w.Cue("hull-knock", w.Hunter.Feet - Scale(w.Hunter.Ahead, .4f) + new Vector3(0, .9f, 0), .35f);
    }
    private sealed class Bagged { public bool Wet; public int Left; } private static readonly ConditionalWeakTable<ProjectGame, Bagged> Bags = [];

    // ---------------------------------------------------------------- the picture

    private static readonly Look Weed = new("rope", new Wear(.3f, 0) { Uneven = .8f, Tint = new(.055f, .085f, .040f, .8f) });
    private static readonly Look Wet = new("ash", default) { Plain = new(new(.012f, .016f, .017f, 1), 0, .05f) };
    /// <summary>Water that stands in a boat, at the height zero.</summary>
    private static readonly House Bilge = new("coast-bilge", (m, _, _) => m.Sheet(Wet, (u, v) => { float t = .08f + u * .80f; var p = Boat.Line(t, 1); return new((v * 2 - 1) * (p.X - .02f), 0, Boat.Half * (2 * t - 1)); }, 30, 4, Vector3.UnitY, (u, v) => new(u * 6, v), (_, _) => Vector4.One, (_, _, n) => n.Y < 0 ? -n : n), 3);
    internal static void Water(Canvas canvas, in Matrix4x4 boat, float high) => Bilge.Draw(canvas, Matrix4x4.CreateTranslation(0, high, 0) * boat, moves: true);
    /// <summary>The boat of the six: black, with weed on its rail, and with scrapes.</summary>
    private static readonly House Old = new("coast-old", (m, fine, _) =>
    {
        Boat.Build(m, fine, 0, false, scoop: false); for (int i = 0; i < 70; i++) { float t = .10f + .82f * Maker.Dice(i, 1501); int s = i % 2 * 2 - 1; var p = Boat.Line(t, 2); var a = new Vector3(s * (p.X + .02f), p.Y + .02f, Boat.Half * (2 * t - 1)); float l = .12f + .34f * Maker.Dice(i, 1502); m.Tube(Weed, [a, a + new Vector3(s * .035f, -l * .4f, .02f), a + new Vector3(s * .02f, -l, .05f * (Maker.Dice(i, 1503) - .5f))], q => .009f * (1.1f - q), null, 5, null, 0, true); }
    }, 3.6f);
    // The ladles on the frame above the temple, on a cord between its posts, and a small board.
    private static readonly House Given = new("ladle-row", (m, fine, _) =>
    {
        m.Cord(Looks.Rope, .006f, new Vector3(-1.45f, .02f, 0), new Vector3(1.45f, .02f, 0)); for (int i = 0; i < 9; i++) { float x = -1.2f + .29f * i + (i > 4 ? .10f : 0); int k = i; Things.Put(m, new(x, -.02f + .01f * Maker.Dice(i, 1510), 0), .5f * (Maker.Dice(k, 1511) - .5f), q => Pier.Dip(q, true)); } m.Timber(Looks.Smoked, new(.10f, .06f, .03f), new(.10f, -.50f, .03f), .16f, .02f, Vector3.UnitX, new(1.5f, 1.35f, 1.15f), .003f);
    }, 1.8f) { Plain = 30 };
    private static readonly House Tag = new("umbrella-tag", (m, _, _) => { m.Cord(Looks.Rope, .002f, new Vector3(0, 0, 0), new Vector3(.03f, -.16f, .05f)); m.Sheet(Looks.Paper, (u, v) => new(.03f + (u - .5f) * .055f, -.16f - v * .17f, .05f + .008f * MathF.Sin(v * 4)), 2, 8, Vector3.UnitZ, (u, v) => new(u * .06f, v * .17f), (_, v) => new(new Vector3(.95f, .88f, .72f) * (.8f + .2f * v), 1), null); void Dash(float x, float y, float x2, float y2) => m.Tube(Wet, [new(.03f + x * .001f, -.18f - y * .001f, .0548f), new(.03f + (x + x2) * .0005f, -.18f - (y + y2) * .0005f - .001f, .0556f), new(.03f + x2 * .001f, -.18f - y2 * .001f, .0548f)], q => .0021f * (1.25f - .7f * q), null, 5); foreach (int k in (int[])[0, 1, 2]) { float y = 4 + 46 * k; Dash(-14, y + 6, 13, y + 4 - k); Dash(-1 + k, y, -2, y + 34); Dash(-3, y + 17, -15, y + 31); Dash(1, y + 16, 15, y + 29 + 2 * k); if (k != 1) Dash(-10, y + 17, 9, y + 16); } }, .3f) { Plain = 14 };

    public static IEnumerable<Action> Parts() { foreach (var part in Cressets.Parts().Concat(Drift.Parts())) yield return part; foreach (var one in (House[])[Bilge, Old, Given, Tag, Bout.Cane]) yield return () => { while (one.Ahead()) { } }; foreach (var body in People.Ahead([.. Six.Select(i => (i, Likeness.Kind.Out, true)), .. Rowers.Select(r => (r.Id, Likeness.Kind.Out, true)), ("nami/boat", Likeness.Kind.Out, true)])) yield return body; }
    private static readonly string[] Six = ["drowned/1", "drowned/2", "drowned/3", "drowned/4", "drowned/5", "drowned/6"];
    private static readonly (string Id, float X, float Z)[] Rowers = [("isa/boat", -3.0f, .4f), ("heita/boat", -4.6f, -5.2f), ("haru/boat", 4.4f, -3.4f), ("tome/boat", 6.6f, 1.0f), ("genpachi/coast/boat", 1.2f, -7.6f)];

    private static readonly House Nail = new("show-nail", (m, _, _) => { m.Timber(Looks.Damp, new(0, .75f, -.02f), new(0, 1.72f, -.02f), .16f, .16f, Vector3.UnitX, null, .006f); m.Log(Looks.Damp, new(.07f, 1.42f, -.02f), new(.17f, 1.44f, -.02f), .008f, .008f, default, null, 0, 8); }, 1.8f);
    // A piece of the rail, with the furrows that all these cups have left in it.
    private static readonly House Board = new("show-rail", (m, _, _) => { m.Timber(Looks.Smoked, new(-.62f, .30f, 0), new(.62f, .34f, 0), .035f, .40f, Vector3.UnitZ, null, .004f); m.Timber(Looks.Damp, new(-.66f, .52f, 0), new(.66f, .56f, 0), .10f, .045f, Vector3.UnitZ, null, .004f); for (int i = 0; i < 13; i++) { float x = -.52f + .086f * i, l = .10f + .16f * Maker.Dice(i, 1530); m.Tube(Wet, [new(x, .50f, .022f), new(x + .012f, .50f - l * .5f, .023f), new(x + .02f, .50f - l, .020f)], q => .006f * (1.15f - q), null, 6); } }, 1.4f);
    /// <summary>For the drawings on the scroll: show:ladle-boat, -rail, -nail, -open and -sixth.</summary>
    internal static void Shows()
    {
        Show.Add("ladle-boat", c => { var turn = Matrix4x4.CreateRotationX(.42f) * Matrix4x4.CreateRotationY(-.24f) * Matrix4x4.CreateTranslation(0, 2.4f, 0); Old.Draw(c, turn); for (int i = 0; i < 6; i++) People.Draw(c, new(Six[i], Vector3.Transform(i switch { 0 => new Vector3(0, .30f, 2.05f), 1 => new(-.38f, .22f, 1.15f), 2 => new(.38f, .22f, 1.0f), 3 => new(-.36f, .20f, -.25f), 4 => new(.36f, .20f, -.45f), _ => new(0, .24f, -1.75f) }, turn), Vector3.TransformNormal(Vector3.UnitZ, turn), Sits: true, Still: 1)); });
        Show.Add("ladle-rail", c => { Board.Draw(c, Matrix4x4.Identity); Pier.Whole.Draw(c, Matrix4x4.CreateRotationZ(-1.25f) * Matrix4x4.CreateRotationY(-MathF.PI / 2 - .5f) * Matrix4x4.CreateTranslation(.05f, .86f, .35f)); });
        Show.Add("ladle-nail", c => { var turn = Matrix4x4.CreateRotationY(-.8f); Pier.Fresh.Draw(c, Matrix4x4.CreateTranslation(-Pier.Ladle) * turn); Nail.Draw(c, turn); });
        Show.Add("ladle-open", c => { for (int i = 0; i < 3; i++) Pier.Open.Draw(c, Matrix4x4.CreateRotationY(.5f + 1.3f * i) * Matrix4x4.CreateTranslation(-.32f + .32f * i, .7f, 0), copy: i); });
        Show.Add("ladle-sixth", c => { Workshop.Closed[0].Draw(c, Matrix4x4.CreateTranslation(0, .1f, 0), light: 0); Tag.Draw(c, Matrix4x4.CreateTranslation(0, .1f + Workshop.Long - .05f, .06f)); });
    }
    /// <summary>In the first morning their boat lies on the beach. Later it has its place in the shed.</summary>
    private static bool Beached(ProjectGame w) => w.Fact("ladle.end") == "settled" && w.Fact("ladle.shed") == "" && (Of(w).Landed || Done(w) != ""); internal static bool Six_(ProjectGame w) => w.Fact("ladle.shed") != "";
    /// <summary>What stands on the coast for this contract, all day and with every ending.</summary>
    public static void Around(Canvas canvas, ProjectGame w)
    {
        var row = Sunken.On(Row.X, Row.Y, Row.Z); if (canvas.Sees(row, 2, 70)) Given.Draw(canvas, Sunken.Place(Row));
        if (w.Fact("ladle.kasa") == "" && canvas.Sees(Workshop.On(Sixth.X, 1.7f, Sixth.Z), 1, 60)) { var hook = Workshop.On(Sixth.X, Sixth.Y, Sixth.Z); Workshop.Closed[0].Draw(canvas, Matrix4x4.CreateTranslation(0, -Workshop.Long - .055f, 0) * Matrix4x4.CreateTranslation(hook), copy: 77, light: 0); Tag.Draw(canvas, Matrix4x4.CreateTranslation(hook + new Vector3(0, -.10f, .06f))); }
        if (Beached(w)) { var at = Ground.On(Amagaura.On(5.5f, 0, -27.5f)); if (canvas.Sees(at, 4, 200)) Old.Draw(canvas, Matrix4x4.CreateRotationZ(.10f) * Matrix4x4.CreateRotationX(.05f) * Matrix4x4.CreateRotationY(Amagaura.Turn + MathF.PI + .25f) * Matrix4x4.CreateTranslation(at + new Vector3(0, .02f, 0))); }
    }

    public override void Draw(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); var skiff = Skiff.Of(w); if (!Night(w) || !skiff.Aboard) return; var boat = Skiff.At(skiff, canvas.Blend); float t = canvas.Time; if (n.Bout is { } b && Step_(w) == "fight") b.Draw(canvas, w, boat);
        if (n.With) Sit(boat, .92f, w.Hunter.Feet, true);
        else if (n.Kneels >= 0 || n.Bout != null && Step_(w) == "after" && w.Fact("ladle.end") == "killed" && !n.Landed)
        {
            // It comes up slowly, still full, and nothing in it moves but the hands. If one has sunk it, it goes the same way back.
            float up = Easing.Smooth(Math.Clamp((n.Kneels + canvas.Blend) / 200f, 0, 1)); if (Step_(w) == "after") up = 1 - Easing.Smooth(Math.Clamp((n.Ticks - 30) / 260f, 0, 1)); if (up <= 0) return;
            var old = Matrix4x4.CreateRotationZ(.05f * MathF.Sin(t * .5f)) * Matrix4x4.CreateRotationY(.10f) * Matrix4x4.CreateTranslation(2.35f, -.42f - 1.7f * (1 - up), .2f) * boat; int first = canvas.Scene.Batches.Count; Old.Draw(canvas, old, moves: true); if (up > .5f) Water(canvas, old, .56f); Sit(old, up, skiff.To(new(0, 1, 0)), false); if (Step_(w) == "fight") Great.Binding.Keep(canvas, w, n, [.. ((float[])[-3.0f, 0, 2.9f]).Select(z => (Vector3.Transform(new(0, .55f, z), old), .55f))], first);
        }
        if (n.Lights >= 0)
        {
            for (int i = 0; i < Rowers.Length; i++)
            {
                var r = Rowers[i]; float come = Easing.Smooth(Math.Clamp((n.Lights + canvas.Blend - 90 * i) / 900f, 0, 1)); if (come <= 0) continue; var goal = skiff.To(new(r.X, 0, r.Z)); var from = Amagaura.On(-3 + 2.2f * i, 0, 3); var at = Vector3.Lerp(from, goal, come) with { Y = Tides.Level(w) - .15f + .03f * MathF.Sin(t * 1.1f + i) }; var way = Unit(Flat(goal - from)); var hull = Matrix4x4.CreateRotationZ(.04f * MathF.Sin(t * .8f + i)) * Matrix4x4.CreateRotationY(MathF.Atan2(way.X, way.Z)) * Matrix4x4.CreateTranslation(at);
                Skiff.Shell.Draw(canvas, hull, moves: true, copy: 3 + i); People.Draw(canvas, new(r.Id, Vector3.Transform(new(0, .36f, -.4f), hull), way, Look: skiff.To(new(0, .9f, 1)), Sits: true)); var lamp = Vector3.Transform(new(.1f, 1.15f, 2.1f), hull); Shed.Paper.Draw(canvas, Matrix4x4.CreateTranslation(lamp), RenderPass.Color, light: Homestead.Glow(canvas)); canvas.Lights.Add(LocalLight.Point(lamp, new Vector3(1, .56f, .24f) * .26f, 8, false) with { Scatter = .25f, Falloff = 1.4f });
            }
        }
        void Sit(in Matrix4x4 hull, float up, Vector3 look, bool own)
        {
            // Two and two on the beams, one in the bow and one at the stern. Where the hunter stands nobody sits.
            var ahead = Unit(Flat(Vector3.TransformNormal(Vector3.UnitZ, hull))); for (int i = 0; i < 6; i++) { var p = i switch { 0 => new Vector3(0, .30f, 2.05f), 1 => new(-.38f, .22f, 1.15f), 2 => new(.38f, .22f, 1.0f), 3 => new(-.36f, .20f, own ? -1.75f : -.25f), 4 => new(.36f, .20f, own ? -1.65f : -.45f), _ => new Vector3(0, .24f, -2.35f) }; bool back = own && i < 3; People.Draw(canvas, new(Six[i], Vector3.Transform(p, hull), back ? Scale(ahead, -1) : ahead, Look: look, Sits: true, Still: .8f, Nod: .12f * MathF.Max(0, MathF.Sin(t * 1.1f + i * .5f)))); }
        }
    }
    /// <summary>Lights come over the water, one after another.</summary>
    internal static void Rows(ProjectGame w) { var n = Of(w); if (n.Lights < 0 || !Skiff.Of(w).Aboard) return; n.Lights++; if (n.Lights is > 0 and < 900 && n.Lights % 40 == 0) w.Cue("oars", Skiff.Of(w).To(new(n.Lights % 80 == 0 ? -4 : 5, 0, -24 + n.Lights * .022f)), 1); }

    // ---------------------------------------------------------------- the player who tests it

    public override int Wants(ProjectGame w) => 2;
    private static readonly (string Id, Func<Vector3> Stands)[] Way = [("rail", () => Amagaura.On(-2.0f, 0, Pier.Moored.Z + .4f)), ("nail", () => Amagaura.On(Pier.Ladle.X + .9f, 0, Pier.Ladle.Z)), ("sixth", () => Workshop.On(Sixth.X, 0, Workshop.Front + 1.2f)), ("open", () => Sunken.On(Row.X, 0, Row.Z + 1.9f))];
    /// <summary>For whoever plays it through: which sign is next and from where one sees it, and at last the end of the pier. Whoever has to write the name first stays where they are.</summary>
    internal static Vector3? Goal(ProjectGame w) => Step_(w) != "signs" || w.Hunter.Seated ? null : Next(w) is { } next ? next.Stands() : w.Fact("ladle.name") == "" ? null : Bench;
    /// <summary>Where the pier begins, and whether somebody stands on it: beside it the water soon gets too deep to walk.</summary>
    internal static Vector3 Shore => Amagaura.On(0, 0, -Pier.Long - 3);
    internal static Vector3 Boards => Amagaura.On(0, 0, -Pier.Long + 4);
    /// <summary>Whether somebody stands on the boards. In the shallow water beside them one is not on the pier, however near it is.</summary>
    internal static bool Stands(Vector3 feet) => Out(feet) && feet.Y > Amagaura.On(0, 0, 0).Y - .7f && Beside(feet) < Pier.Wide + .4f;
    /// <summary>How far to the side of the middle of the pier, in metres.</summary>
    internal static float Beside(Vector3 p) => MathF.Abs(Dot(Flat(p - Shore), Right(Unit(Flat(Boards - Shore)))));
    internal static bool Out(Vector3 p) => Far(p, Amagaura.On(0, 0, -Pier.Long * .5f)) < Pier.Long * .5f + 1;
    private static (string Id, Func<Vector3> Stands)? Next(ProjectGame w) { foreach (var c in Way) if (!Has(w, c.Id) || c.Id == "sixth" && w.Fact("ladle.kasa") == "") return c; return null; }
    /// <summary>A third of them only thrusts, a third only bails, and the rest pulls when a ladle is up and moves the lantern. Whoever went down three times has read by then what helps.</summary>
    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Wait > 0) n.Wait--; string step = Step_(w); PlayerCommand Press(PlayerButtons b) { if (n.Wait > 0) return default; n.Wait = 24; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c, double share = .20) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * share, -.14, .14), LookY = Math.Clamp((pitch - h.Pitch) * share, -.14, .14) }; }
        if (step == "signs")
        {
            if (h.Seated) return default; var sign = Next(w); if (sign == null && w.Fact("ladle.name") == "") return w.LineTicks > 0 ? default : Press(Reload); var stands = sign?.Stands() ?? Bench; string id = sign is { } s ? s.Id == "sixth" && Has(w, "sixth") ? "ladle.kasa" : "ladle." + s.Id : "ladle.wait";
            if (Hands_(w).FirstOrDefault(x => x.Id == id) is { } at && Far(stands, h.Feet) < .9f) return Look(at.At, w.Offer?.Id == id ? Press(Interact) : default); return Look(stands with { Y = h.Eyes.Y - .2f }, new(MoveY: 1));
        } var boat = Skiff.Of(w); if (!boat.Aboard || n.Lid > .5f) return default;
        PlayerCommand Use_(string id) => Hands_(w).Concat(Skiff.Handles(w)).FirstOrDefault(x => x.Id == id) is { } on ? Look(on.At, w.Offer?.Id == id ? Press(Interact) : default) : default;
        if (!boat.Aboard) return default; if (step == "after") return n.With && boat.Bailing == 0 ? Use_("skiff.bail") : default; if (n.Bout is not { } b) return default;
        if (n.Kneels >= 0) { if (n.Wish == Verdict.None) n.Wish = w.Wishes(random); return n.Kneels < 300 ? default : n.Wish == Verdict.Bound && Right_(w) ? new(Held: Reload) : Press(n.Wish == Verdict.Settled && Right_(w) && w.Fact("ladle.kasa") != "" ? Interact : Fire); }
        if (boat.Bailing > 0) return default; bool told = int.TryParse(w.Fact("ladle.tries"), out int went) && went >= 3, cuts = !told && skill < .33f, bails = !told && skill is >= .33f and < .5f; int side = b.Round < MathF.PI / 2 ? 1 : -1; bool there = b.Comes > 380;
        if (there && b.Peg == side) n.Aside++; else n.Aside = 0; if (!cuts && there && n.Aside > 60 + 260 * (1 - skill)) return Use_("ladle.peg"); if (bails && boat.Full > .06f) return Use_("skiff.bail"); if (!cuts && !there && boat.Full > .30f && b.Moved > 420) return Use_("ladle.peg"); if (!cuts && b.Moved < 330 && boat.Full > .05f) return Use_("skiff.bail"); if (bails) return default;
        if (!h.Hook.Out) return h.Hook.Change == 0 ? Use_("skiff.hook") : default; if (h.Hook.Does != Blade.Hooks.Rests) { n.Stuck = (int)(20 + 70 * (1 - skill) + 40 * random.Value()); return default; } if (n.Stuck > 0) { n.Stuck--; return default; } var k = Knocks.Of(w); var up = k.Up(Blade.Hook.Catches + 2, !cuts).Select(boat.To).OrderBy(p => Far(p, h.Eyes)).FirstOrDefault(); if (up == default) return default;
        if (h.Hook.Out && n.Wait == 0 && random.Value() < (1 - skill) * .05f) { n.Stuck = 50; return default; } var d = Unit(up - h.Eyes); return Look(up, Dot(d, h.Sight) > .995f && n.Wait == 0 ? Press(cuts ? Fire : Aim) : default, .35);
    }
}
