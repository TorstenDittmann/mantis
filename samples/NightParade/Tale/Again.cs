using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// After the second ending nothing is left that could want a bride. One evening the litter stands in the street all the same, and Chiyo sits in it, because it has helped every year.
/// Nobody here is wicked, and there is nobody to fight. One can go by, and in the morning everybody sees that it has helped. One can open the door, and is asked who sits in there now.
/// One can get in, or hold the door open for whoever asked.
/// Facts: "again.end" is given, open, mine or head.
/// </summary>
internal sealed class Again : Hunt
{
    public override string Id => "again";
    public override string Title => "As every year";
    public override Place Where => Island.Isle.Of("momiji");
    public override Step[] Steps { get; } = [new("evening", Evening_), new("night", Night)];
    private static bool Day(ProjectGame w) => Quiet.Here(w) && !After.First(w) && w.Fact("again.end") == "";
    public override bool Ready(ProjectGame w) => Day(w) && w.Hour is > 16 and < 23.5f && Far(w.Hunter.Feet, Bride.Stands) < 45;
    /// <summary>Whether the litter stands in the street, and whether its paper hangs on the board.</summary>
    internal static bool Stands(ProjectGame w) => w.Running is Again || Day(w) && w.Hour is > 15 and < 23.5f;
    internal static bool Paper(ProjectGame w) => Day(w);
    internal const string Text = "“For the litter: two strong backs, as every year. It has always helped.”";

    internal sealed class Now { public readonly Dictionary<string, Wake.Guest> All = []; public string End = "", Said = ""; public bool Open, Got; public int Ticks, Since, Pick = -1, Stuck, Aside; public Vector3 Was, Stood; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    /// <summary>Who is in this scene, and so not anywhere else.</summary>
    internal static bool Has(ProjectGame w, string id) => w.Running is Again && id is "chiyo" or "tadasuke" or "jinbei" && w.Running is Again;
    public override void Clear(ProjectGame w) { base.Clear(w); if (Games.TryGetValue(w, out var n) && n.Got) Rises(w, n); Games.Remove(w); }

    // The door of the litter looks out into the street.
    private static Vector3 Side => Unit(Flat(Wake.On(19.5f, .9f) - Bride.Stands));
    private static Vector3 Door => Bride.Stands + Scale(Side, .66f);
    private static Vector3 Out(float along = 0, float far = 1.75f) => Ground.On(Bride.Stands + Scale(Side, far) + Scale(Wake.Along, along));

    private static Wake.Guest Put(Now n, string id, Vector3 at, Vector3 look, bool sits = false)
    {
        var g = n.All[id] = new(id, 0, 0, sits); g.Feet = g.Before = at; g.Look = look; g.Ahead = Unit(Flat(look - at)); return g;
    }
    private static void Everybody(Now n, bool inside)
    {
        n.All.Clear(); Put(n, "tadasuke", Out(1.9f, 1.5f), Bride.Stands); Put(n, "jinbei", Out(-2.5f, .6f), Out(-1, 6));
        if (inside) Put(n, "chiyo", Bride.Stands + new Vector3(0, .20f, 0), Out(0, 5), true); else Put(n, "chiyo", Out(-.7f, 2.1f), Bride.Stands);
    }

    private static IEnumerable<Func<bool>> Evening_(ProjectGame w)
    {
        var n = Of(w); (n.End, n.Open) = ("", false); Everybody(n, true); int t = 0; bool Near() => Far(w.Hunter.Feet, Bride.Stands) < 8; bool Left() => Far(w.Hunter.Feet, Bride.Stands) > 60 || w.Hour is < 15;
        yield return () => n.Open || Near() || Left();
        if (!n.Open && !Left())
        {
            w.Speak("“It has helped every year,” says the headman. “So we do it again.”", 300); t = 0; yield return () => n.Open || Left() || ++t > 330;
            if (!n.Open && !Left()) w.Speak("“I have told them that nobody is coming,” says Chiyo in the litter.", 280); t = 0; yield return () => n.Open || Left() || ++t > 330;
            if (!n.Open && !Left()) w.Speak("“Nobody wants to carry it up there any more,” says Jinbei. “So it stands here. That has to do.”", 320);
        }
        yield return () => n.Open || Left();
        if (!n.Open) { n.End = "given"; w.Facts["again.how"] = n.End; w.Open("night"); yield return () => true; yield break; }
        var c = n.All["chiyo"]; c.Feet = c.Before = Out(0, 1.0f); c.Sits = false; c.Goal = Out(-.7f, 2.1f); c.Look = Bride.Stands; t = 0; yield return () => ++t > 150;
        w.Speak("“And who sits in there now?” asks the headman. “Somebody has to.”", 320); t = 0;
        // Whoever only stands there has answered as well.
        yield return () => n.End != "" || Left() || ++t > 60 * 50;
        if (n.End == "") { n.End = "open"; if (!Left()) { w.Speak("“Then I am going home,” says Chiyo. “It is cold.”", 260); c.Goal = Ground.On(Wake.On(9, 1.4f)); t = 0; yield return () => ++t > 420 || Left(); } }
        w.Facts["again.how"] = n.End; w.Open("night"); yield return () => true; yield break;
    }

    private static IEnumerable<Func<bool>> Night(ProjectGame w)
    {
        var n = Of(w); if (n.End == "") n.End = w.Fact("again.how") is { Length: > 0 } how ? how : "given"; w.Facts["again.how"] = n.End; int t = 0; var head = n.All.GetValueOrDefault("tadasuke");
        if (n.All.Count == 0) { Everybody(n, n.End == "given"); head = n.All["tadasuke"]; }
        if (n.End == "head")
        {
            head!.Look = Door; t = 0; yield return () => ++t > 200; w.Speak("“I?” says the headman.", 170); t = 0; yield return () => ++t > 260;
            head.Goal = Out(0, 1.1f); t = 0; yield return () => ++t > 260; Put(n, "tadasuke", Bride.Stands + new Vector3(0, .20f, 0), Out(0, 5), true); w.Cue("wood", Door, .6f); n.Open = false;
            t = 0; yield return () => ++t > 150; w.Speak("“I shall wait with you,” says Chiyo. “It is a long night to sit still.”", 300); n.All["chiyo"].Sits = true; t = 0; yield return () => ++t > 320;
        }
        if (n.End == "mine")
        {
            var h = w.Hunter; n.Got = true; n.Stood = h.Feet; h.Seated = true; h.Low = .62f; h.Feet = h.FeetBefore = Bride.Stands + new Vector3(0, .20f, 0); h.Face(Out(0, 9) + new Vector3(0, 1, 0)); w.Cue("cloth", h.Feet, .6f); w.Cue("wood", Door, .6f); n.Open = false;
            t = 0; yield return () => ++t > 240; w.Tell("Somebody has held on to these bars before.", 260); t = 0; yield return () => ++t > 200;
        }
        if (n.End is "head" or "mine")
        {
            // A whole night in the street, and it goes by as nights do in which nothing comes. One hears each step in it.
            float left = (29.8f - w.Hour) % 24, each = left / 1500; t = 0;
            yield return () => { w.Hour = (w.Hour + each) % 24; if (++t is 300 or 820) w.Cue("litter-creak", Bride.Stands, .4f); if (t == 560) w.Cue("geta", Ground.On(Wake.On(30, 1)), .5f); return t > 1500; };
        }
        else yield return () => w.Hour is > 5.6f and < 15; 
        w.Facts["again.end"] = n.End; bool near = Far(w.Hunter.Feet, Bride.Stands) < 25;
        if (n.End == "mine") { Rises(w, n); w.Speak("“Nothing came,” says the headman, and counts forty mon into your hand. “It has helped.”", 330); Town.Pay(w, 40); }
        else if (n.End == "head")
        {
            head = Put(n, "tadasuke", Out(0, 1.1f), Out(0, 5)); w.Cue("wood", Door, .6f); head.Goal = Out(.8f, 2.4f); t = 0; yield return () => ++t > 170;
            w.Speak("“One hears every step in there,” says the headman.", 260); t = 0; yield return () => ++t > 330; w.Speak("He looks at the bars. “They have all held on in the same place,” he says.", 320); n.All["chiyo"].Sits = false;
        }
        else if (near) w.Speak(n.End == "given" ? "“You see,” says the headman. “It has helped.”" : "“Nothing came,” says the headman. “We were lucky.”", 300);
        t = 0; yield return () => ++t > 400; w.Facts.Remove("again.how"); w.Finish(Verdict.None);
    }

    private static void Rises(ProjectGame w, Now n) { var h = w.Hunter; n.Got = false; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = Out(0, 1.9f); }

    public override void Tick(ProjectGame w) { var n = Of(w); n.Ticks++; foreach (var g in n.All.Values) g.Tick(); }

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.End != "" || n.All.Count == 0 || Far(w.Hunter.Feet, Bride.Stands) > 8) yield break;
        if (!n.Open) { yield return new("again.open", Door + new Vector3(0, .95f, 0), "Open the door", g => { Of(g).Open = true; g.Cue("door", Door, .7f); }) { Reach = 2.6f }; yield break; }
        yield return new("again.in", Bride.Stands + new Vector3(0, .75f, 0), "Get in", g => Of(g).End = "mine") { Reach = 2.6f };
        if (n.All.TryGetValue("tadasuke", out var head)) yield return new("again.hold", head.Feet + new Vector3(0, 1.4f, 0), "Hold the door open for him", g => { Of(g).End = "head"; g.Cue("door", Door, .6f); }) { Reach = 3 };
    }

    public override void Draw(ProjectGame w, Canvas canvas) { var n = Of(w); foreach (var g in n.All.Values) WakePicture.Body(canvas, g, w); }

    /// <summary>What becomes of it is asked in the days after.</summary>
    internal static string? Says(ProjectGame w, string id) => (w.Fact("again.end"), id) switch
    {
        ("given", "chiyo") => "“Nobody came,” says Chiyo. “They want to do it every year.”",
        ("mine", "chiyo") => "“They have paid you,” says Chiyo. “Now they will pay somebody every year.”",
        ("open", "chiyo") => "“I slept in my own bed,” says Chiyo. “Next year I shall say it myself.”",
        ("head", "chiyo") => "“He sat quite still,” says Chiyo. “I had to tell him how one does it.”",
        ("head", "jinbei") => "“He has asked me what the wood is worth,” says Jinbei. “As firewood.”",
        (not "", "jinbei") => "“I have oiled the poles,” says Jinbei. “One has to, if one does not use them.”",
        _ => null
    };

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Pick < 0) n.Pick = Environment.GetEnvironmentVariable("NIGHT_PICK") is { Length: 1 } own ? own[0] - (char)48 : random.Value() is var v && v < .3f ? 0 : v < .6f ? 1 : v < .8f ? 2 : 3;
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to)
        {
            n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 40 : -40; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside);
            return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0));
        }
        if (n.End != "" && n.End != "given") return n.End == "head" ? Look(Bride.Stands + new Vector3(0, 1, 0), default) : default;
        PlayerCommand Take(string id, Vector3 at, Vector3 from) => Far(from, h.Feet) > .7f ? Walk(from) : Look(at, w.Offer?.Id == id && w.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        if (n.Pick == 3) return Far(h.Feet, Bride.Stands) < 62 ? Walk(Ground.On(Wake.On(-60, 0))) : default;
        if (n.Pick == 4) return Look(Bride.Stands + new Vector3(0, 1, 0), default);
        if (!n.Open) return Take("again.open", Door + new Vector3(0, .95f, 0), Out(.2f, 2.2f));
        return n.Pick switch { 0 => Take("again.hold", n.All["tadasuke"].Feet + new Vector3(0, 1.4f, 0), Out(.4f, 2.6f)), 1 => Take("again.in", Bride.Stands + new Vector3(0, .75f, 0), Out(.2f, 2.2f)), _ => default };
    }
}
