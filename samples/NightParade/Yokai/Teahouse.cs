using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>
/// The contract on the mill road: a light at the height of a hand that goes ahead and keeps its distance. The tea seller calls it marsh gas and says that his house was struck by lightning. It was the maid's
/// lantern, and she lit the guests home with it. One can put out one's own light and be led, or fight it, and then it moves into the lantern at one's hip. In the end one cuts it, binds it, or tells it that the last guest is home.
/// </summary>
internal sealed class Teahouse : Hunt
{
    public override string Id => "lantern";
    public override string Title => "The light that keeps its distance";
    public override Place Where => Isle.Of("teahouse");
    public override Step[] Steps { get; } = [new("road", Road), new("fight", Fight)];
    /// <summary>The one post of the house that still stands. The lantern has its nail there.</summary>
    public static Vector3 Door => field == default ? field = Ground.On(Isle.Of("teahouse").At + new Vector3(2.6f, 0, 1.2f)) : field;
    /// <summary>The next point on the way from here to the door: along the road, and then off it.</summary>
    public static Vector3 Ahead(Vector3 from) { float turn = Walker.On(Door).S, s = Walker.On(from).S; return Math.Abs(s - turn) < 3 || Far(from, Door) < 14 ? Door : Walker.At(s + 2.5f * Math.Sign(turn - s)); }

    private sealed class Now { public Spirit? Spirit; public int Wait, Pick = -1, Answer, Stuck, Aside, Plan = -1; public Verdict Wish; public SpiritMood Last; public Vector3 Was; public bool Thrown; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    /// <summary>The lantern of this hunt, while there is one.</summary>
    internal static Spirit? Living(ProjectGame w) => Games.TryGetValue(w, out var n) ? n.Spirit : null;
    public static Spirit? Now_(ProjectGame w) => Of(w).Spirit;
    /// <summary>How many stops the night is darker while it is about. When it goes out there is nothing left to see by for two seconds.</summary>
    public static float Gloom(ProjectGame w, float blend)
    {
        if (Now_(w) is not { Here: true } s) return 0; const float fight = .6f, deep = 3.4f; float t = s.Ticks + blend;
        return s.Mood switch { SpiritMood.Out => fight + (deep - fight) * Math.Clamp(t / 16, 0, 1), SpiritMood.Lodge when s.Ticks < 100 => deep + (fight - deep) * Math.Clamp((t - 30) / 70, 0, 1), _ => s.Hostile ? fight : 0 };
    }
    public override void Clear(ProjectGame w) { base.Clear(w); var n = Of(w); n.Spirit = null; n.Thrown = false; w.Bound = 0; var lamp = w.Hunter.Lamp; lamp.Taken = false; if (lamp.Where != LampAt.Lost) lamp.Take(); }

    /// <summary>At night, on the stretch between the mill and Momiji, once the pond is quiet. Never while somebody walks behind you.</summary>
    public override bool Ready(ProjectGame w) => Air.Dark(w) && w.Walker.Quiet > 2400 && w.Fact("hunt.mill") is "killed" or "bound" or "settled" && w.Fact("walker") != "" && w.Hunter.Lamp.Where != LampAt.Lost && Walker.On(w.Hunter.Feet) is { Off: < 4, S: > 72 and < 150 };

    private static IEnumerable<Func<bool>> Road(ProjectGame w)
    {
        if (!Air.Dark(w)) w.Hour = 20.4f; var n = Of(w); var h = w.Hunter; var s = n.Spirit = new Spirit(w, 31 + w.Falls * 7); w.Foes.Add(s); float at = Walker.On(h.Feet).S, turn = Walker.On(Door).S; var start = Far(h.Feet, Door) < 22 ? Walker.At(turn + 34 * (at > turn ? 1 : -1)) : Walker.At(at + 15 * Math.Sign(turn - at)); s.Place(start, start - h.Feet, SpiritMood.Lead);
        yield return () => s.Hostile || Far(h.Feet, s.Feet) < 13; if (!s.Hostile) w.Tell("A light on the road, at the height of a hand.", 170);
        yield return () => s.Hostile || s.Followed > 5; if (!s.Hostile) w.Tell("It bobs like a lantern in somebody's hand. There is nobody.", 190);
        yield return () => s.Hostile;
    }
    private static IEnumerable<Func<bool>> Fight(ProjectGame w)
    {
        if (!Air.Dark(w)) w.Hour = 20.4f; var n = Of(w); if (n.Spirit is not { Hostile: true }) { w.Foes.Clear(); n.Spirit = new Spirit(w, 5 + w.Falls * 29); w.Foes.Add(n.Spirit); n.Spirit.Place(Ground.On(w.Hunter.Feet + Scale(w.Hunter.Ahead, 6)), Scale(w.Hunter.Ahead, -1), SpiritMood.Stalk); }
        if (w.Dog.Mood != Dogs.Hurt) w.Dog.Go(Dogs.Fight); var s = n.Spirit; yield return () => s.Mood == SpiritMood.Plead; w.Dog.Go(Dogs.Sit); yield return () => false;
    }

    // ---------------------------------------------------------------- the people

    public static string Seller(ProjectGame w)
    {
        if (w.Hunter.Lamp.Where == LampAt.Lost) { w.Hunter.Lamp.Find(); return "“No light? On this road? Take that one. No, no money. Take it.”"; }
        return w.Fact("hunt.lantern") switch
        {
            "killed" => "“It is dark up there now? Good. Good. People will stay the night, then.”",
            "bound" => "“May I see the page? ... No. No, roll it up.”",
            "settled" => "He looks at your lantern, and pours you a cup, and spills it.",
            _ when w.Fact("lantern.bar") != "" => "“The bar? One bars a door. There were thieves. She never called. I would have heard her call.”",
            _ => "“I had a teahouse on the mill road. Lightning, three winters ago. Nobody was inside. What shines up there is marsh gas, and you do not follow it.”"
        };
    }

    // ---------------------------------------------------------------- the hands

    private static readonly (string Id, string Name, float X, float Z, string Text)[] Boards =
    [
        ("shichi", "Shichi", -1.6f, 1.9f, "A long board: Shichi, master of the house. Somebody has taken it out of the ash and leaned it against a stone."),
        ("rin", "Rin", 1.1f, -1.4f, "A small board, black at the edges: Rin. Below it, scratched with a nail, a lantern and seven strokes. The eighth is only begun."),
        ("maple", "The Maple Rest", -.4f, 3.0f, "The sign of the house: The Maple Rest. Tea, rice, a light for the way home.")
    ];
    private static Vector3 Board(int i) => Ground.On(Where_ + new Vector3(Boards[i].X, 0, Boards[i].Z), .25f);
    private static Vector3 Where_ => Isle.Of("teahouse").At;
    private static Vector3 Bar => Ground.On(Where_ + new Vector3(3.1f, 0, .1f), .15f);
    private static bool Right_(ProjectGame w) => w.Fact("lantern.name") == "rin";

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        for (int i = 0; i < Boards.Length; i++) { var b = Boards[i]; if (w.Fact("lantern.name") != b.Id) yield return new("lantern.name." + b.Id, Board(i), "Take the board: " + b.Name, g => { g.Facts["lantern.name"] = b.Id; g.Tell(b.Text, 420); g.Cue("wood", g.Hunter.Eyes, .5f); }) { Reach = 2.9f }; }
        if (w.Fact("lantern.bar") == "") yield return new("lantern.bar", Bar, "Look at the bar of the door", g => { g.Facts["lantern.bar"] = "1"; g.Tell("The bar is charred on one side. The side that lay against the door is still new wood. The hooks for it are outside.", 440); g.Cue("brush", g.Hunter.Eyes, .4f); }) { Reach = 2.9f };
        if (Of(w).Spirit is { Mood: SpiritMood.Wait } s) yield return new("lantern.home", s.Heart, "“The last guest is home.”", Home) { Reach = 2.9f };
    }
    private static void Home(ProjectGame w)
    {
        w.Tell("“The last guest is home.”", 120);
        if (Right_(w)) End(w, Verdict.Settled); else w.Speak(w.Fact("lantern.name") == "" ? "It waits. You have not said who may stop waiting." : "The flame draws back from that name.", 230);
    }

    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); if (n.Spirit is not { } s) return false; bool Has(PlayerButtons b) => (input.Pressed & b) != 0;
        if (s.Hostile && s.Reachable && Has(Use) && w.Fact("lantern.name") != "" && !n.Thrown)
        {
            var to = s.Heart - w.Hunter.Eyes; if (Length(to) > 10 || Dot(Unit(to), w.Hunter.Sight) < .86f) return true; n.Thrown = true; w.Cue("paper", w.Hunter.Eyes, 1); s.Named(Right_(w)); w.Speak(Right_(w) ? "“Rin,” you say. It holds still, as somebody does who is called from another room." : "It has heard that name before. It blazes.", 260); return true;
        }
        if (s.Mood != SpiritMood.Plead) return false; if (s.Ticks < 60) return true;
        if ((input.Held & (Reload | Inventory)) != 0) { w.Bound += 1 / 75f; if (w.Bound >= 1) { w.Bound = 0; if (Right_(w)) End(w, Verdict.Bound); else w.Tell("The paper stays empty. That is not its name.", 160); } } else w.Bound = 0;
        if (Has(Interact) && Far(w.Hunter.Feet, s.Feet) < 3) Home(w);
        return true;
    }
    /// <summary>It waits for its ending.</summary>
    public override bool Asks(ProjectGame w) => Of(w).Spirit is { Mood: SpiritMood.Plead, Ticks: > 60 };
    public override bool Met(ProjectGame w, Foe foe, int part, float force, Vector3 at) { if (foe is not Spirit { Mood: SpiritMood.Plead } s) return false; if (s.Ticks > 60) End(w, Verdict.Killed); return true; }

    private static void End(ProjectGame w, Verdict verdict)
    {
        var s = Of(w).Spirit!; bool led = !s.Lodged; if (verdict == Verdict.Killed) { w.Bones++; w.Cue("paper", s.Heart, 1.4f); w.Cue("cut", s.Heart, 1); } else if (verdict == Verdict.Bound) { w.Pictures++; w.Cue("bound", s.Heart, 1.2f); } else { w.Friends++; w.Cue("breath", s.Head, .8f); }
        w.Finish(verdict); if (verdict == Verdict.Killed) w.Hunter.Lamp.Lose();
        w.Speak(verdict switch
        {
            Verdict.Killed => "Two halves of a lantern, and it was yours. Now it is as dark on the road as it is.",
            Verdict.Bound => "On the page somebody small holds up a light. Your lantern is only paper again.",
            _ => led ? "The hands leave the paper. The old lantern hangs still on its nail, and goes out by itself. In yours, nobody has lit it, something shines." : "The hands leave the paper. It shuts its eyes, one after the other, and shines like any other lantern. Nearly."
        }, 480);
    }

    // ---------------------------------------------------------------- the picture: what is left of the house, until Homes builds it

    public static void DrawRuin(ProjectGame w, Canvas canvas)
    {
        var m = Where_; if (!canvas.Sees(m, 8, 160)) return; var coal = new Vector4(.012f, .010f, .009f, 1);
        void Post(float x, float z, float high) => canvas.Box(new(.15f, high, .15f), Ground.On(m + new Vector3(x, 0, z), high / 2 - .1f), coal, x * .3f);
        Post(2.6f, 1.45f, 2.5f); Post(2.6f, -2.2f, 1.1f); Post(-2.4f, 1.5f, .7f); Post(-2.5f, -2.3f, 1.6f); Post(0, -2.3f, .45f); canvas.Box(new(.09f, .09f, .5f), Ground.On(m + new Vector3(2.6f, 0, 1.25f), 2.2f), coal);
        for (int i = 0; i < 7; i++) canvas.Box(new(2.2f - .2f * i, .10f, .12f), Ground.On(m + new Vector3(-1.4f + .45f * i, 0, -1.5f + .37f * (i * 3 % 7)), .05f + .02f * i), coal, i * 1.9f); canvas.Box(new(1.5f, .07f, .10f), Bar, Canvas.Wood, .25f);
        for (int i = 0; i < 3; i++) canvas.Box(new(.16f, .5f, .03f), Board(i), w.Fact("lantern.name") == Boards[i].Id ? Canvas.Dim : Canvas.Wood, .4f + i);
    }
    public override void Draw(ProjectGame w, Canvas canvas) { }

    // ---------------------------------------------------------------- the pilot

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; var lamp = h.Lamp; if (n.Wait > 0) n.Wait--; if (n.Spirit is not { } s) return default; float far = Far(s.Feet, h.Feet); PlayerCommand Press(PlayerButtons b) { n.Wait = 24; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c, double share = .16) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * share, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * share, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to, bool run = true) { n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 40 : -40; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); return Look(to with { Y = h.Eyes.Y - .35f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: run ? Sprint : None)); }
        PlayerCommand Use_(string id, Vector3 at) => Far(at, h.Feet) > 1.4f ? Walk(at, false) : Look(at, w.Offer?.Id == id && n.Wait == 0 ? Press(Interact) : default);
        // Who is careful puts out the light and follows. The others run after it, and it lets them, as far as the door.
        if (n.Plan < 0) { n.Plan = random.Chance(.35f) ? 0 : 1; n.Pick = random.Value() < .3f + skill * .7f ? 1 : random.Chance(.5f) ? 0 : 2; n.Wish = (Verdict)(1 + (int)(random.Value() * 2.999f)); }
        PlayerCommand Tap() { n.Wait = 20; return new(Held: HandLamp.Key, Pressed: HandLamp.Key); }
        if (!s.Hostile && s.Mood != SpiritMood.Plead)
        {
            if (n.Plan == 0 && lamp.Lit && lamp.Yours && n.Wait == 0) return Tap(); if (s.Mood == SpiritMood.Lead) return far > 3 ? Walk(s.Feet, far > 9) : Look(s.Head, default);
            if (w.Fact("lantern.name") != Boards[n.Pick].Id) return Use_("lantern.name." + Boards[n.Pick].Id, Board(n.Pick)); if (n.Plan == 0 && n.Pick == 1) return Use_("lantern.home", s.Heart);
            return far > 1.5f ? Walk(s.Feet, false) : Look(s.Heart, n.Wait == 0 ? Press(Fire) : default);
        }
        if (s.Mood == SpiritMood.Plead) { var wish = Right_(w) ? n.Wish : Verdict.Killed; if (s.Ticks < 150) return Look(s.Heart, default, .06); if (far > (wish == Verdict.Killed ? 1.2f : 2)) return Walk(s.Feet, false) with { Held = None }; return Look(s.Heart, wish == Verdict.Bound ? new(Held: Reload) : n.Wait > 0 ? default : Press(wish == Verdict.Settled ? Interact : Fire)); }
        if (s.Mood == SpiritMood.Out) return Look(s.Heart, new(MoveY: far < 3 ? -.6 : 0));
        if (s.Mood == SpiritMood.Lodge) { if (!lamp.Yours) return Look(lamp.At, new(MoveY: far < 2.5f ? -.5 : 0)); if (s.Ticks < 60 + (1 - skill) * 200) return default; bool up = lamp.Where == LampAt.Hand; return Look(h.Eyes + h.Ahead + new Vector3(0, -.1f, 0), up && n.Wait == 0 ? new(Held: HandLamp.Key | Fire, Pressed: Fire) : new(Held: HandLamp.Key)); }
        if (s.Mood != n.Last) { n.Last = s.Mood; n.Answer = random.Value() < skill ? 1 : random.Chance(.5f) ? 2 : 0; }
        // It feeds on your light. Who has noticed that fights in the dark.
        if (skill > .6f && lamp.Lit && lamp.Yours && !s.Lodged && n.Wait == 0 && s.Mood == SpiritMood.Stalk) return Tap();
        PlayerCommand Swing(Vector3 at) => far > 1.3f ? Walk(s.Feet, far > 3.5f) : Look(at, h.Act == Act.Ready || h.Act == Act.Recover && h.Ticks == 4 ? new(Held: Fire, Pressed: Fire) : new(MoveY: far > 1 ? .4 : 0), .25);
        int t = s.Ticks; bool good = n.Answer == 1;
        switch (s.Mood)
        {
            case SpiritMood.Snap when t < 66: return good ? t is >= 46 and < 64 ? Look(s.Heart, new(Held: Aim), .3) : Look(s.Heart, default, .3) : n.Answer == 2 ? Look(s.Heart, new(Held: Aim)) : Look(s.Heart, new(MoveY: -.4));
            case SpiritMood.Spit when t < 72: return good && t == 36 ? Look(s.Heart, new(MoveX: 1, Held: Jump, Pressed: Jump)) : Look(s.Heart, new(MoveX: n.Answer > 0 && t > 26 ? 1 : 0));
        }
        if (s.Open) return Swing(s.Heart); if (w.Fact("lantern.name") != "" && !n.Thrown && s.Mood == SpiritMood.Stalk && far < 6 && s.Glow > .5f && skill > .5f && Dot(Unit(s.Heart - h.Eyes), h.Sight) > .93f) return Press(Use);
        return far < 2.5f && s.Mood == SpiritMood.Stalk && t % 60 < 30 ? Swing(s.Heart) : Look(s.Heart, new(MoveY: far > 3.4f ? .7 : far < 1.4f ? -.6 : 0));
    }
}
