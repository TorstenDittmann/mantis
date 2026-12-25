using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>What one can do in the street of Momiji on any day: the board with contracts, the smith's stone, a bed until evening, and money.</summary>
internal static class Town
{
    /// <summary>Points of the street, in the measures of <see cref="Wake.On"/>: along it into the town, and to the right.</summary>
    public static Vector3 Board(float along = 0, float up = 1.45f) => Wake.On(13.3f + along, 4.6f, up);
    public static Vector3 Suma => Wake.On(2.6f, -4.1f);
    public static Vector3 Head => Wake.On(38.5f, -1.6f);
    public static Vector3 Tea => Wake.On(9.6f, 4.0f);
    public static Vector3 Smith => Wake.On(-27, -3.6f);
    /// <summary>The way out of the door of Granny Suma, or of the headman, whose house closes the street.</summary>
    public static Vector3 Out(bool suma) => suma ? Right(Wake.Along) : Scale(Wake.Along, -1);

    public static int Mon(ProjectGame w) => int.TryParse(w.Fact("mon"), out int m) ? m : 0;
    /// <summary>Coins come or go. One can owe, and somebody writes it under a table.</summary>
    public static void Pay(ProjectGame w, int mon) { w.Facts["mon"] = (Mon(w) + mon).ToString(); w.Cue("bell", w.Hunter.Eyes, .12f); }

    /// <summary>The strips on the board. Some are contracts, and some only wait.</summary>
    private static readonly (float X, float Up, string Text)[] Strips =
    [
        (-.62f, 1.62f, "“Is anybody left?” Rain has taken the rest, and most of the paper."),
        (-.36f, 1.30f, "“For the thing on the mountain, one hundred mon.” Somebody has drawn a neat line through it."),
        (.40f, 1.58f, "“Lost on the mountain road: one sandal, left. Jinbei.”"),
        (.66f, 1.28f, "“Who walks behind me on the mill road at night? I do not want to know. I want it to walk in front.”")
    ];

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Running is Wake || Far(w.Hunter.Feet, Wake.On(5, 0)) > 50) yield break;
        foreach (var (x, up, text) in Strips) yield return new("board." + text.Length, Board(x, up), "Read", g => { g.Tell(text, 230); g.Cue("paper", Board(), .3f); }) { Reach = 2.2f };
        if (w.Fact("hunt.mill") is "" or "asked" && w.Fact("mill.terms") == "")
        {
            // The same paper, and two ways to take it. The price hangs on one word.
            yield return new("board.mill", Board(0, 1.50f), "Take it: “The mill pond. Dead, forty mon.”", g => { g.Facts["mill.terms"] = "dead"; g.Cue("paper", Board(), .9f); g.Tell("The nail stays in the wood. It is the same nail as in all the others.", 240); }) { Reach = 2.2f };
            yield return new("board.word", Board(.02f, 1.12f), "Strike out “dead”, write “quiet”", g => { g.Facts["mill.terms"] = "quiet"; g.Cue("brush", Board(), .9f); g.Tell("Behind you somebody reads along. “For quiet he pays twenty,” says the woman with the jug.", 260); }) { Reach = 2.2f };
        }
        // It hangs there as soon as the contract with the id "otama" can be played.
        if (w.Fact("otama") == "" && Hunt.Of("otama") != null) yield return new("board.face", Board(-.10f, 1.80f), "Take it: “A face at the windows. Thirty mon for a name.”", g => { g.Facts["otama"] = "asked"; g.Cue("paper", Board(), .9f); }) { Reach = 2.2f };
        if (w.Fact("ground") == "" && w.Hour is > 5.5f and < 20) yield return new("smith.grind", Ground.On(Smith, .7f), Mon(w) >= 30 ? "Have the blade ground, thirty mon" : "The stone is wet. It costs thirty mon", g =>
        {
            if (Mon(g) < 30) { g.Speak("“Steel can wait,” says the smith. “It is better at it than we are.”", 220); return; }
            Pay(g, -30); g.Facts["ground"] = "1"; g.Hour += .5f; g.Cue("block", Smith, .5f); g.Speak("He holds it to his ear afterwards, and nods. “Now it says one thing at a time.”", 260);
        }) { Reach = 2.4f };
        if (w.Running == null && w.Hour is > 5.5f and < 18) yield return new("tea.bed", Wake.On(4.6f, 4.4f, 1.0f), "Sleep until the evening, five mon", g =>
        {
            bool owes = Mon(g) < 5; Pay(g, -5); g.Hour = 18.6f; g.Hunter.Health = 100; g.Facts["slept"] = "1"; g.Speak(owes ? "She writes it under the table, with chalk." : "Two mats, a window to the mountain, and a bowl for the dog that was already there.", 260);
        }) { Reach = 2.4f };
    }

    /// <summary>What the miller pays when it is over. He pays for the word on the paper, and not for what one did.</summary>
    public static int Owed(ProjectGame w) => (w.Fact("mill.terms"), w.Fact("hunt.mill")) switch { ("quiet", _) => 20, (_, "killed") => 40, (_, "bound") => 20, _ => 0 };

    public static void Draw(ProjectGame w, Canvas canvas) => TownPicture.Draw(w, canvas);
}

/// <summary>
/// The first bride comes home after forty-nine years, and nobody knows her face. She walks with the hunter as long as the hunter walks with her.
/// One can bring her to the comb maker, to the headman, or back up the road, or leave her standing in the street.
/// </summary>
internal sealed class Homecoming : Hunt
{
    public override string Id => "home";
    public override string Title => "Page one";
    public override Place Where => Isle.Of("momiji");
    public override Step[] Steps { get; } = [new("street", Street)];
    public override bool Ready(ProjectGame w) => w.Fact("hunt.wake") == "none" && w.Hour is > 5.4f and < 19.5f && Far(w.Hunter.Feet, Wake.On(14, 0)) < 26;

    internal sealed class Now { public Wake.Guest? Old, Other; public bool With, Shut; public int Knocked = -1, Wait, Pick = -1, Stuck, Aside, Ticks; public string Door = ""; public Vector3 Was; public readonly List<Vector3> Trail = []; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); Games.Remove(w); }

    private static IEnumerable<Func<bool>> Street(ProjectGame w)
    {
        var n = Of(w); var old = n.Old = new("oyuki", 0, 0, false); old.Feet = old.Before = Wake.On(12, -1.2f); old.Look = Town.Suma; old.Ahead = Unit(Flat(Town.Suma - old.Feet)); int t = 0;
        yield return () => n.With; n.Trail.Clear(); w.Facts["met.oyuki"] = "1"; w.Speak("“They paid me with a comb,” she says. “Where does one go with a comb?”", 280);
        // On the way she says one thing. It depends on how the night ended.
        yield return () => n.Door != "" || ++t > 420 && Far(old.Feet, w.Hunter.Feet) < 5;
        if (n.Door == "") w.Speak(w.Fact("hunt.ape") switch { "killed" => "“It never understood the one with the two monks,” she says. “It laughed all the same.”", "bound" => "“Is it warm in there?” she asks. “It was always cold in the mornings.”", _ => "“Tonight it sits at the edge of the wood,” she says, “and pretends that it does not wait.”" }, 320);
        yield return () => n.Door != "" || Wake.Along is var u && Dot(w.Hunter.Feet - Wake.On(0, 0), u) < -20 && Dot(old.Feet - Wake.On(0, 0), u) < -16 || Far(old.Feet, w.Hunter.Feet) > 30;
        if (n.Door == "")
        {
            bool road = Far(old.Feet, w.Hunter.Feet) <= 30; n.With = false; w.Facts["oyuki.home"] = road ? "den" : "street";
            if (road) { old.Goal = null; old.Look = w.Hunter.Feet; w.Speak("“Yes,” she says. “I thought so too.” She walks on alone, and not slowly.", 330); old.Goal = Wake.Lantern; t = 0; yield return () => ++t > 900 || Far(old.Feet, w.Hunter.Feet) > 25; }
            w.Finish(Verdict.None); yield break;
        }
        n.With = false; bool friend = n.Door == "suma"; var door = friend ? Town.Suma : Town.Head; var street = Town.Out(friend); old.Goal = Ground.On(door + Scale(street, 1.3f)); old.Look = door;
        t = 0; yield return () => ++t > 170; var o = n.Other = new(friend ? "suma" : "tadasuke", 0, 0, false); o.Feet = o.Before = door; o.Ahead = street; o.Look = old.Feet; w.Cue("door", door, .7f);
        if (friend)
        {
            // Two old women look at each other. Then the door closes, and what comes after that needs its time.
            t = 0; yield return () => { o.Look = old.Feet; return ++t > 260; }; n.Other = null; n.Shut = true; w.Cue("door", door, 1); t = 0; yield return () => { if (++t == 310) w.Cue("drawer", door, 1); return t > 560; };
            n.Shut = false; n.Other = o; w.Cue("door", door, .6f); t = 0; yield return () => ++t > 80; w.Speak("“You are late,” says Granny Suma.", 260); t = 0; yield return () => ++t > 240; old.Goal = door; t = 0; yield return () => ++t > 120; n.Old = n.Other = null; w.Cue("door", door, .6f);
            w.Facts["oyuki.home"] = "suma"; t = 0; yield return () => ++t > 300; if (Far(w.Hunter.Feet, door) < 9) { w.Cue("old-laugh", door, .8f); w.Speak("Behind the door somebody laughs. It has not been used for a long time, that laugh.", 300); }
        }
        else
        {
            t = 0; yield return () => ++t > 60; w.Speak("“And who is this?” asks the headman.", 200); t = 0; yield return () => ++t > 250; w.Speak("“Page one,” says Oyuki.", 220);
            t = 0; yield return () => ++t > 260; n.Other = null; t = 0; yield return () => { if (++t is 60 or 135 or 235) w.Cue("page", door, t == 60 ? 1 : t == 135 ? .9f : .8f); return t > 360; }; n.Other = o; t = 0; yield return () => ++t > 70;
            w.Speak("He has the account book in his hand, open at the front. He steps aside, and it takes him a while.", 330); t = 0; yield return () => ++t > 300; old.Goal = door; t = 0; yield return () => ++t > 130; n.Old = n.Other = null; w.Facts["oyuki.home"] = "headman";
        }
        t = 0; yield return () => ++t > 200; w.Finish(Verdict.None);
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Ticks++; if (n.Old is not { } old) return;
        if (n.With)
        {
            // She walks where the hunter walked. So no corner of a house can come between them.
            var trail = n.Trail; if (trail.Count == 0 || Far(trail[^1], w.Hunter.Feet) > .7f) trail.Add(w.Hunter.Feet);
            while (trail.Count > 1 && Far(trail[0], old.Feet) < .6f) trail.RemoveAt(0);
            old.Look = w.Hunter.Feet; old.Goal = Far(old.Feet, w.Hunter.Feet) > 2.3f ? trail[0] : null;
        }
        old.Tick(); if (n.With && Far(old.Feet, w.Hunter.Feet) > 4) old.Feet = Ground.Walk(old.Feet, Scale(old.Ahead, .8f / 60), .22f); n.Other?.Tick();
    }

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.Old is not { } old || n.Door != "") yield break;
        if (!n.With) { yield return new("home.with", old.Feet + new Vector3(0, 1.35f, 0), "Walk with her", g => Of(g).With = true) { Reach = 2.8f }; yield break; }
        if (Far(old.Feet, Town.Suma) < 5) yield return new("home.suma", Ground.On(Town.Suma, 1.3f), "Knock for her", g => Knock(g, "suma")) { Reach = 2.6f };
        if (Far(old.Feet, Town.Head) < 5) yield return new("home.head", Ground.On(Town.Head, 1.3f), "Knock for her", g => Knock(g, "head")) { Reach = 2.6f };
    }
    private static void Knock(ProjectGame w, string door) { Of(w).Door = door; w.Cue("knock", door == "suma" ? Town.Suma : Town.Head, .9f); }

    public override void Draw(ProjectGame w, Canvas canvas) { var n = Of(w); if (n.Old is { } a) WakePicture.Body(canvas, a, w); if (n.Other is { } b) WakePicture.Body(canvas, b, w); }

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Pick < 0) n.Pick = random.Value() is var v && v < .45f ? 0 : v < .8f ? 1 : 2;
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to)
        {
            n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 40 : -40; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside);
            return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0));
        }
        PlayerCommand Use_(string id, Vector3 at) => Far(at, h.Feet) > 1.9f ? Walk(at) : Look(at, w.Offer?.Id == id && w.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        if (n.Old is not { } old || n.Door != "") return default; if (!n.With) return Use_("home.with", old.Feet + new Vector3(0, 1.35f, 0));
        if (Far(old.Feet, h.Feet) > 6) return default; return n.Pick switch { 0 => Use_("home.suma", Ground.On(Town.Suma, 1.3f)), 1 => Use_("home.head", Ground.On(Town.Head, 1.3f)), _ => Walk(Wake.On(-26, 0)) };
    }
}

/// <summary>The board under the eave: posts, a small roof, and strips of paper that move a little.</summary>
internal static class TownPicture
{
    private static readonly Dictionary<string, Mesh> Made = [];
    private static Mesh Make(string name, Func<Mesh> make) => Made.TryGetValue(name, out var known) ? known : Made[name] = make();
    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (w.Chapter != Chapter.Free || !canvas.Sees(Town.Board(), 2, 140)) return; var u = Wake.Along; var back = Right(u); var foot = Town.Board(0, 0);
        void Put(Mesh mesh, Vector3 at, float turn = 0) => canvas.Scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateRotationZ(turn) * Matrix4x4.CreateRotationY(MathF.Atan2(-u.Z, u.X)) * Matrix4x4.CreateTranslation(foot + Vector3.Transform(at, Matrix4x4.CreateRotationY(MathF.Atan2(-u.Z, u.X)))), Vector4.One)]));
        // Along the street is X, and the back of the board is Z.
        var post = Make("post", () => Matter.Dress(Solid.RoundedBox(new(.10f, 2.25f, .10f), .012f, 2).Mesh, Matter.Of("cedar", new Wear(.5f, .8f, .3f)), 3, true)); foreach (float x in (float[])[-1.0f, 1.0f]) Put(post, new(x, 1.0f, .10f));
        for (int i = 0; i < 5; i++) { int k = i; Put(Make("plank" + i, () => Matter.Dress(Solid.RoundedBox(new(1.94f, .195f, .026f), .006f, 2).Mesh, Matter.Of("cedar", new Wear(.35f, .6f)), k * 5)), new(.004f * (i % 2), .96f + i * .20f, .055f + .003f * (i % 3))); }
        foreach (int s in (int[])[-1, 1]) canvas.Scene.Batches.Add(new(Make("roof", () => Matter.Dress(Solid.RoundedBox(new(2.4f, .035f, .42f), .008f, 2).Mesh, Matter.Of("cedar", new Wear(.7f, .9f, .6f)), 12)), [new(Matrix4x4.CreateRotationX(s * .42f) * Matrix4x4.CreateRotationY(MathF.Atan2(-u.Z, u.X)) * Matrix4x4.CreateTranslation(foot + new Vector3(0, 2.18f, 0) + back * (.10f + s * .175f)), Vector4.One)]));
        float wind = canvas.Time; (float X, float Up, int Age)[] papers = [(-.62f, 1.62f, 2), (-.36f, 1.30f, 1), (.40f, 1.58f, 0), (.66f, 1.28f, 0), (-.10f, 1.66f, 2), (.16f, 1.18f, 2)];
        foreach (var (x, up, age) in papers) Paper(x, up, age); if (w.Fact("mill.terms") == "" && w.Fact("hunt.mill") is "" or "asked") Paper(0, 1.46f, 0);
        if (w.Fact("otama") == "" && Hunt.Of("otama") != null) Paper(-.10f, 1.80f, 0);
        void Paper(float x, float up, int age)
        {
            var sheet = Make("paper" + age, () => Matter.Dress(Solid.RoundedBox(new(age == 2 ? .10f : .135f, age == 2 ? .20f : .30f, .0016f), .0005f, 1).Mesh, Matter.Of("washi", new Wear(.2f + .3f * age, .4f) { Tint = age == 2 ? new(.80f, .80f, .78f, .8f) : new(.92f, .84f, .66f, .9f) }), age)); float turn = .05f * MathF.Sin(x * 37) + .012f * MathF.Sin(wind * 2.1f + x * 9);
            Put(sheet, new(x, up, .036f), turn); if (age == 2) return; int lines = 3;
            for (int i = 0; i < lines; i++) Put(Make("ink" + i, () => Solid.Text("山水夜"[i].ToString() + "", Assets.Load(typeof(ProjectGame).Assembly).Font("brush"), .055f, .0006f, true).With(new PbrMaterial(new(.012f, .010f, .009f, 1), 0, .8f))), new(x, up + .055f - i * .068f, .0345f), turn + MathF.PI * 0);
        }
    }
}
