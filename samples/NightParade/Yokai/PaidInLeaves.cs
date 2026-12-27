using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Hounds;
using MantisProject.Island;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;
using static MantisProject.Yokai.SixStones;
using Town = MantisProject.Tale.Town;

namespace MantisProject.Yokai;

/// <summary>What the buyer does. Day: nobody is there yet. Comes: he walks to the stall. Pays. Goes: away again, as far as the stone figures. Stone: he is the seventh of them. Runs: on four legs to the next thing. Post, Kettle and Stump he is then.
/// Kappa: what he believes that one fears. Tired: it is over. Shown: he sits before you, and one may choose. Follows: he comes along to the stall. Both: there are two of them. Away: he is insulted and does not come back tonight.</summary>
internal enum Trick { Day, Comes, Pays, Goes, Stone, Runs, Post, Kettle, Stump, Kappa, Tired, Shown, Follows, Both, Away }

/// <summary>
/// "Paid in leaves." A stout man sells charcoal beside the road and wants to be rid of a buyer who pays with leaves. The buyer is a tanuki, and so is he.
/// After the old rules: it becomes whatever it likes and always gets one thing wrong, its money is leaves by the next morning, and when somebody knocks twice it has to answer on its belly, even if that betrays it.
/// Facts: "leaves" asked, "leaves.told" one has heard the seller, "leaves.two" one knows what he is, "leaves.heads" which stone heads lie on the ground, "leaves.name", "leaves.paid": fresh as long as it looks like money, then leaves,
/// "leaves.sign.*" what one has seen, "hunt.leaves" how it ended.
/// </summary>
internal sealed class PaidInLeaves : Hunt
{
    /// <summary>What the scroll keeps of it. Tale.</summary>
    public override (string Name, string Picture, string Said)? Page(string ending) => ("Tanuki", "tanuki", ending switch { "killed" => "The leaf on this page is still green.", "bound" => "This page is warm, like a kettle.", _ => "On some days seven stones stand beside that road." });
    public override string Id => "leaves"; public override string Title => "Paid in leaves";
    private static readonly Lazy<Place> Here_ = new(() => { var at = Homes.Stall.Middle; return new("leaves-stall", "the charcoal stall", Region.Red, at.X, at.Z, 14, "hunt"); }); public override Place Where => Here_.Value;
    public override Step[] Steps { get; } = [new("dusk", Dusk)];
    public override bool Ready(ProjectGame w) => w.Fact("leaves") == "asked" && (Far(w.Hunter.Feet, Homes.Stall.Middle) < 26 || Of(w).Staged is not ("" or "done" or "six"));
    private static IEnumerable<Func<bool>> Dusk(ProjectGame w) { w.Facts["leaves"] = "asked"; yield return () => Of(w).Ends != Verdict.None; w.Finish(Of(w).Ends); }

    internal sealed class Now
    {
        public Trick Mood; public int Ticks, Age; public float S, SBefore; public Vector3 Feet, FeetBefore, Ahead = new(0, 0, 1), Goal; public FoxAct Act; public int Since; public int Slot = -1; public readonly int[] Knocks = new int[Six + 2];
        public Vector3 PuffAt; public int Puff = -1; public int Pon = -1, PonDue = -1, Second = -1; public Vector3 PonAt; public string Pose = "stalk"; public int Posed, Misses, Hits, Bowed; public Vector3 Way; public bool Touched; public (Vector3 From, Vector3 To, int Ticks)? Leaf;
        public Verdict Ends; public string Staged = ""; public int Late, Told, Cold; public float Hour = -1; public bool Slept, Poses; public int Plan = -1, Wait, Stuck, Aside, Seek; public Vector3 Trod;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    public override void Clear(ProjectGame w) { base.Clear(w); var n = Of(w); if (n.Ends == Verdict.None) { Games.Remove(w); Of(w).Staged = n.Staged; } }

    // ---------------------------------------------------------------- what is

    public static bool Over(ProjectGame w) => w.Fact("hunt.leaves") is "killed" or "bound" or "settled";
    private static bool Late(ProjectGame w) => w.Hour is > 18.2f or < 5; private static bool Has(ProjectGame w, string sign) => w.Fact("leaves.sign." + sign) != "";
    /// <summary>The seller stands beside his stall as long as he wants something. Afterwards he is there only if there are two of them, and then by day.</summary>
    public static bool Sells(ProjectGame w) => !Tale.Quiet.Here(w) && w.Fact("leaves") == "asked" && (!Over(w) || w.Fact("hunt.leaves") == "settled" ? !Over(w) || !Late(w) : w.Fact("leaves.paid") is "" or "fresh" && !Late(w));
    public static Vector3 Seller => Ground.On(Homes.Stall.Middle + Scale(Way_, 1.42f) - Scale(Right(Way_), 0)); private static Vector3 Way_ => Unit(Flat(Roadside.On(Road, 358) - Roadside.On(Road, 356)));
    public static Vector3 Buyer => Ground.On(Homes.Stall.Middle - Scale(Way_, 1.42f)); public static Vector3 Front => On(357, -1.15f); private const float From = 385;
    /// <summary>The post of the stall that one knocks on.</summary>
    internal static Vector3 Beam => Homes.Stall.Middle + Scale(Way_, .86f) + Scale(Unit(Flat(Front - Homes.Stall.Middle)), .5f) + new Vector3(0, 1.1f, 0);
    /// <summary>He is the one of the seven who was not there by day.</summary>
    public static Vector3 False(Now n) => At(n.Slot);
    /// <summary>Whose mouth it comes from: the seller behind his coal, or the one who pays, whatever he is at the moment.</summary>
    public static Vector3? Voice(ProjectGame w, string text)
    {
        if (Far(w.Hunter.Feet, Homes.Stall.Middle) > 90) return null; bool Says(string words) => text.StartsWith(words, StringComparison.Ordinal);
        if (text.Contains("the seller", StringComparison.OrdinalIgnoreCase) || text == Left_) return Seller + new Vector3(0, 1.38f, 0); if (Says("“One sack,”")) return Buyer + new Vector3(0, 1.1f, 0);
        return Says("“There is another one,”") || Says("“He began with it,”") || Says("“To the signpost,”") || Says("“Work,”") ? Thing(Of(w)) + new Vector3(0, .5f, 0) : null;
    }
    public static Vector3 Thing(Now n) => n.Mood switch { Trick.Stone => False(n), Trick.Post => On(Post.S, Post.Side), Trick.Kettle => On(Kettle.S, Kettle.Side), Trick.Stump => On(Stump.S, Stump.Side), _ => n.Feet };
    public static bool Fell(ProjectGame w, int i) => w.Fact("leaves.heads").Contains((char)('0' + i));
    public static bool Hidden(Trick m) => m is Trick.Stone or Trick.Post or Trick.Kettle or Trick.Stump;

    private static void Go(Now n, Trick mood) => (n.Mood, n.Ticks) = (mood, 0);
    private static void Do(Now n, FoxAct act) { if (n.Act != act) (n.Act, n.Since) = (act, 0); }
    private static void Smoke(ProjectGame w, Now n, Vector3 at) { (n.PuffAt, n.Puff) = (at, 0); w.Cue("pon-puff", at + new Vector3(0, .5f, 0), .9f); }
    /// <summary>He cannot help it. A moment later his belly answers, and one hears from where.</summary>
    private static void Knock(ProjectGame w, Vector3 at, string on)
    {
        var n = Of(w); if (n.PonDue >= 0 || n.Cold > 0) return; n.Cold = 70; w.Cue(on, at, .9f); if (Hidden(n.Mood) || n.Mood is Trick.Kappa or Trick.Follows or Trick.Shown) { n.PonDue = 38; n.PonAt = Thing(n) + new Vector3(0, .4f, 0); }
        if (Sells(w) && Far(at, Seller) < 12) n.Second = n.PonDue >= 0 ? 62 : 38;
    }

    // ---------------------------------------------------------------- sixty times a second

    public static void Step(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var n = Of(w); var h = w.Hunter; if (n.Staged != "" && (w.Running is PaidInLeaves || n.Staged is "done" or "six")) Poses(w, n);
        n.Age++; n.Ticks++; n.Since++; n.FeetBefore = n.Feet; n.SBefore = n.S; if (n.Puff >= 0 && ++n.Puff > 90) n.Puff = -1; if (n.Cold > 0) n.Cold--; if (n.Leaf is { } leaf) n.Leaf = leaf.Ticks > 200 ? null : leaf with { Ticks = leaf.Ticks + 1 };
        if (n.PonDue >= 0 && --n.PonDue < 0) { n.Pon = n.Age; w.Cue("pon", n.PonAt, 1); } if (n.Second >= 0 && --n.Second < 0) Betrayed(w, n);
        if (w.Running is not PaidInLeaves) { if (!Over(w)) n.Mood = Trick.Day; return; }
        float far = Far(h.Feet, On(405)); if (far > 150 && n.Mood != Trick.Both) { w.Rest("dusk"); return; }
        if (Has(w, "feet") || w.Fact("leaves.told") != "") n.Told++;
        switch (n.Mood)
        {
            case Trick.Day: if (Late(w) && w.Fact("leaves.told") != "" && Far(h.Feet, Homes.Stall.Middle) < 40) { n.S = n.SBefore = From; Go(n, Trick.Comes); }
                // Whoever has loaded a game further down the road hears where the evening goes on.
                else if (Late(w) && w.Fact("leaves.told") != "" && n.Ticks % 2700 == 240) w.Tell("The seller sets his scale down hard. One hears it all along the road.", 260); break;
            case Trick.Comes: Walks(w, n, 357.6f, Trick.Pays); break;
            case Trick.Pays:
                if (n.Ticks == 40) w.Speak("“One sack,” says the man. “Of the black kind.”", 200); if (n.Ticks == 170) { w.Cue("leaves", Homes.Stall.Middle + new Vector3(0, .7f, 0), .7f); w.Facts["leaves.sign.bowl"] = "1"; } if (n.Ticks == 250) w.Tell("He pays, and thanks the scale. The sack he leaves where it is.", 260); if (n.Ticks > 330) Go(n, Trick.Goes); break;
            case Trick.Goes: Walks(w, n, First + Six * Apart + .4f, Trick.Stone); break;
            case Trick.Stone:
                n.Feet = False(n); if (n.Ticks == 300) w.Tell("Round the bend there is nobody. Beside the road stand the stone figures, as always.", 300); if (n.Ticks == 2400 && !Has(w, "seven")) w.Tell("One could knock. Twice, he said.", 220); break;
            case Trick.Runs: Runs(w, n, h); break;
            case Trick.Post: case Trick.Kettle: case Trick.Stump: n.Feet = Thing(n); if (n.Ticks == 1500) { n.PonDue = 1; n.PonAt = n.Feet + new Vector3(0, .4f, 0); } if (n.Ticks > 2600) n.Ticks = 1499 - 900; break;
            case Trick.Kappa: Frightens(w, n, h); break;
            case Trick.Tired: Do(n, FoxAct.Begs); Turns(n, h.Feet, .2f); if (n.Ticks == 70) w.Tell("Something as large as a rice bag sits there and holds its paws before its belly.", 260); if (n.Ticks > 100) Go(n, Trick.Shown); break;
            case Trick.Shown: Do(n, n.Age - n.Pon < 40 && n.Pon >= 0 ? FoxAct.Drums : FoxAct.Begs); Turns(n, h.Feet, .06f); if (Far(h.Feet, n.Feet) > 28) { Smoke(w, n, n.Feet); Go(n, Trick.Away); w.Tell("When you look round, he is gone. Leaves lie on the road.", 240); } break;
            case Trick.Follows: Follows(w, n, h); break;
            case Trick.Both: Two(w, n, h); break;
            case Trick.Away: if (!Late(w) || n.Ticks > 60 * 60 * 3) { w.Facts.Remove("leaves.name"); Games.Remove(w); } break;
        }
        // A blade that meets him in any shape at all is an answer too.
        if (h.JustSwung && Dot(h.Ahead, Unit(Flat(Thing(n) - h.Feet))) > .5f && Far(Thing(n), h.Feet) < 2.4f || n.Mood == Trick.Shown && h.Bow.Flown.Any(a => Length(a.At - Thing(n) - new Vector3(0, .4f, 0)) < .7f)) Cut(w, n); // An arrow as well.
    }

    private static void Walks(ProjectGame w, Now n, float to, Trick then)
    {
        float left = to - n.S; n.S += Math.Clamp(left, -1.25f / 60, 1.25f / 60); n.Feet = On(n.S, Mix(-.75f, n.S > First - 2 ? 1.2f : -.75f, Math.Clamp((n.S - First + 3) / 6, 0, 1))); n.Ahead = Unit(Flat(On(n.S + Math.Sign(left)) - On(n.S)));
        if (MathF.Abs(left) > .05f) return; if (then != Trick.Stone) { Go(n, then); return; }
        // Not while somebody looks at him from close by. He scratches himself and waits, but he is not patient.
        n.Late++; bool seen = Dot(w.Hunter.Sight, Unit(n.Feet - w.Hunter.Feet)) > .75f && Far(w.Hunter.Feet, n.Feet) < 9; if (seen && n.Late < 300) return; Smoke(w, n, n.Feet); n.Slot = (w.Falls + (int)(w.Hour * 7)) % 2 == 0 ? -1 : Six; Go(n, Trick.Stone);
    }

    private static void Turns(Now n, Vector3 to, float share) { var way = Flat(to - n.Feet); if (Length(way) > .1f) n.Ahead = Unit(Mix(n.Ahead, Unit(way), share)); }
    private static void Flees(ProjectGame w, Now n, Vector3 to, string says)
    {
        Smoke(w, n, Thing(n)); w.Cue("yip", Thing(n) + new Vector3(0, .4f, 0), 1); n.Feet = n.FeetBefore = Thing(n); n.Goal = to; Go(n, Trick.Runs); Do(n, FoxAct.Goes); n.Ahead = Unit(Flat(to - n.Feet)); if (says != "") w.Tell(says, 240); n.Seek++;
    }
    private static void Runs(ProjectGame w, Now n, Hunter h)
    {
        // On the road he is quicker than you, and he looks round once too often.
        var (s, side) = Roadside.Along(Road, n.Feet); var (goal, _) = Roadside.Along(Road, n.Goal); bool there = Far(n.Feet, n.Goal) < 5 || MathF.Abs(goal - s) < 3; var to = there ? n.Goal : On(s + 4 * Math.Sign(goal - s), .5f); Turns(n, to, .16f); float pace = n.Ticks < 14 ? 2 : 7.4f; Do(n, FoxAct.Goes);
        n.Feet = Ground.Walk(n.Feet, Scale(n.Ahead, MathF.Min(pace / 60, Far(n.Feet, n.Goal))), .16f); if (Far(n.Feet, n.Goal) > .5f && n.Ticks < 60 * 14) return;
        n.Feet = n.FeetBefore = n.Goal; Smoke(w, n, n.Feet); Go(n, n.Goal == On(Post.S, Post.Side) ? Trick.Post : n.Goal == On(Kettle.S, Kettle.Side) ? Trick.Kettle : Trick.Stump);
    }

    // ---------------------------------------------------------------- what he believes that you fear

    private static void Pose(Now n, string pose) => (n.Pose, n.Posed) = (pose, 0);
    private static void Frightens(ProjectGame w, Now n, Hunter h)
    {
        n.Posed++; float far = Far(h.Feet, n.Feet); var to = Unit(Flat(h.Feet - n.Feet)); if (n.Ticks == 24) w.Cue("kappa-cry", n.Feet + new Vector3(0, 1, 0), .8f); if (n.Ticks == 90) w.Tell(Known(w) ? "It is the one from the mill pond. In its dish lies a leaf." : "It is as large as a child, and wet, and green. In the dish on its head lies a leaf.", 280);
        // Whoever is bowed to has to bow. That is true even of somebody who only looks like it.
        n.Bowed = h.Crouched && h.Pitch < -.5 && far < 8 && Dot(h.Ahead, Scale(to, -1)) > .75f ? n.Bowed + 1 : 0; if (n.Bowed == 26 && n.Pose is not ("bow" or "push")) { Pose(n, "bow"); w.Facts["leaves.sign.bow"] = "1"; w.Hush(); }
        switch (n.Pose)
        {
            case "bow": if (n.Posed == 96) Drops(w, n, "It bows, because you have bowed. The leaf slides out of the dish."); if (n.Posed > 150) Ends(w, n); break;
            case "sumo": Turns(n, h.Feet, .10f); if (n.Posed == 80) w.Cue("kappa-fall", n.Feet, .6f); if (n.Posed > 118) { n.Way = Unit(Flat(h.Feet - n.Feet)); n.Ahead = n.Way; n.Touched = false; Pose(n, "push"); w.Cue("kappa-sumo", n.Feet + new Vector3(0, 1, 0), 1); } break;
            case "push":
                if (n.Posed is > 27 and < 66)
                {
                    n.Feet = Ground.Walk(n.Feet, Scale(n.Way, 7.2f / 60), .3f);
                    if (!n.Touched && Far(n.Feet, h.Feet) < 1.0f) { n.Touched = true; var got = h.Struck(0, n.Feet, true, "sumo"); if (got == Answer.Hit) { n.Hits++; Smoke(w, n, n.Feet + new Vector3(0, .5f, 0)); w.Tell(n.Hits == 1 ? "It weighs as much as a cushion. You sit on the road, and nothing hurts." : "Again. It smells of wet dog.", 220); } else if (got != Answer.Miss) n.Misses += 2; }
                }
                if (n.Posed == 72 && n.Hits == 0 | !n.Touched) n.Misses++;
                if (n.Posed > 80) { if (n.Misses >= 2 || n.Hits >= 4) { Drops(w, n, n.Hits >= 4 ? "It laughs until the leaf falls off its head." : "It runs past you, stumbles over its own tail, and loses the leaf."); Pose(n, "hurt"); } else Pose(n, "stalk"); } break;
            case "hurt": if (n.Posed > 60) Ends(w, n); break;
            default: Turns(n, h.Feet, .08f); if (far > 3.6f) n.Feet = Ground.Walk(n.Feet, Scale(to, 1.5f / 60), .3f); if (n.Posed > 90 && far < 7 && n.Ticks > 150 && h.Act != Act.Down && h.Act != Act.Thrown) Pose(n, "sumo"); if (far > 30) { Smoke(w, n, n.Feet); Go(n, Trick.Stump); } break;
        }
    }
    private static bool Known(ProjectGame w) => w.Fact("hunt.mill") is "killed" or "bound" or "settled";
    /// <summary>Where the leaf lies on him just now, in metres over his feet.</summary>
    private static void Drops(ProjectGame w, Now n, string says) { var from = n.Feet + new Vector3(0, 1.22f, 0); n.Leaf = (from, Ground.On(n.Feet + Scale(Right(n.Ahead), .7f)) + new Vector3(0, .02f, 0), 0); w.Facts["leaves.sign.leaf"] = "1"; if (says != "") w.Tell(says, 280); }
    private static void Ends(ProjectGame w, Now n) { Smoke(w, n, n.Feet); w.Cue("yip", n.Feet, .7f); Go(n, Trick.Tired); }

    private static void Cut(ProjectGame w, Now n)
    {
        switch (n.Mood)
        {
            case Trick.Comes: case Trick.Pays: case Trick.Goes: Drops(w, n, ""); Flees(w, n, On(Post.S, Post.Side), "Where the man stood, a leaf comes down in two halves."); break;
            case Trick.Stone: Flees(w, n, On(Post.S, Post.Side), "The stone squeals."); break; case Trick.Post: Flees(w, n, On(Kettle.S, Kettle.Side), ""); break; case Trick.Kettle: Flees(w, n, On(Stump.S, Stump.Side), ""); break;
            case Trick.Stump: Rises(w, n); break;
            case Trick.Kappa when n.Pose is not ("hurt" or "bow"): Drops(w, n, "The blade goes through it as through smoke, and takes the leaf along."); Pose(n, "hurt"); break;
            case Trick.Shown when n.Ticks > 70: case Trick.Tired: case Trick.Follows: Kills(w, n); break;
        }
    }
    private static void Rises(ProjectGame w, Now n) { n.Feet = n.FeetBefore = On(Stump.S, -1.6f); Turns(n, w.Hunter.Feet, 1); Smoke(w, n, n.Feet); Go(n, Trick.Kappa); Pose(n, "stalk"); (n.Misses, n.Hits, n.Bowed) = (0, 0, 0); }

    // ---------------------------------------------------------------- the ends

    private static void Kills(ProjectGame w, Now n) { w.Bones++; w.Cue("flesh", n.Feet + new Vector3(0, .3f, 0), 1); w.Cue("whimper", n.Feet, .7f); n.Ends = Verdict.Killed; w.Facts["leaves.at"] = FormattableString.Invariant($"{n.Feet.X:0.00},{n.Feet.Z:0.00},{MathF.Atan2(n.Ahead.X, n.Ahead.Z):0.00}"); w.Tell("It was only a small animal. The leaf is still on its head.", 330); }
    private static void Binds(ProjectGame w, Now n)
    {
        if (w.Fact("leaves.name") == Names[0].Id) { w.Pictures++; w.Cue("bound", n.Feet + new Vector3(0, .5f, 0), 1.1f); Smoke(w, n, n.Feet); n.Ends = Verdict.Bound; w.Tell("He tries once more, and then he cannot get out of it. You carry a kettle home, and it is warm.", 340); return; }
        if (w.Fact("leaves.name") == "") { w.Tell("The paper stays empty. You have not written down what he is.", 220); return; }
        string said = Names.First(m => m.Id == w.Fact("leaves.name")).Name; w.Facts.Remove("leaves.name"); w.Facts["leaves.fined"] = "1"; int cost = Math.Min(10, Town.Mon(w)); if (cost > 0) Town.Pay(w, -cost); Flees(w, n, On(Post.S, Post.Side), $"“{said}?” He has never been so insulted. He takes {(cost > 0 ? $"{cost} mon" : "a sandal")} out of your bag and runs.");
    }
    private static void Follows(ProjectGame w, Now n, Hunter h)
    {
        var goal = Far(h.Feet, Seller) < 6 ? Buyer : h.Feet - Scale(h.Ahead, 1.3f); float far = Far(n.Feet, goal); if (far > (Far(goal, Buyer) < .1f ? .3f : 1.6f)) { Do(n, FoxAct.Goes); Turns(n, goal, .12f); n.Feet = Ground.Walk(n.Feet, Scale(n.Ahead, Math.Clamp(far * 1.3f, 1.2f, 6.4f) / 60), .16f); } else { Do(n, FoxAct.Begs); Turns(n, Far(h.Feet, Seller) < 6 ? Front : h.Feet, .1f); }
        if (n.Ticks == 200 && w.Fact("leaves.two") == "") w.Speak("“There is another one,” he says. “He began with it.”", 280);
        if (Far(h.Feet, Homes.Stall.Middle) < 4.5f && Far(n.Feet, Buyer) < .6f && w.Fact("leaves.two") != "" && n.PonDue < 0 && n.Second < 0) Go(n, Trick.Both);
        if (Far(h.Feet, Homes.Stall.Middle) < 4 && Far(n.Feet, Buyer) < .6f && n.Told > 0 && n.Ticks % 900 == 600 && w.Fact("leaves.two") == "") w.Speak("“I have never seen him before,” says the seller.", 240);
    }
    private static void Betrayed(ProjectGame w, Now n)
    {
        w.Cue("pon", Seller + new Vector3(0, .8f, 0), .9f); bool first = w.Fact("leaves.two") == ""; w.Facts["leaves.two"] = "1"; if (first) w.Tell(n.Mood == Trick.Follows ? "Two have answered." : "It came from under the seller's cape. He coughs, but it was not a cough.", 280);
    }
    private static void Two(ProjectGame w, Now n, Hunter h)
    {
        Do(n, n.Ticks is > 60 and < 250 ? FoxAct.Drums : FoxAct.Begs); Turns(n, Seller, .1f); if (n.Ticks == 20) { Smoke(w, n, Seller); } if (n.Ticks > 60 && n.Ticks < 250) { int beat = n.Ticks % FoxMotion.Beat; if (beat == 0) w.Cue("pon", Buyer + new Vector3(0, .5f, 0), .8f); if (beat == FoxMotion.Beat / 2) w.Cue("pon", Seller + new Vector3(0, .5f, 0), .8f); }
        if (n.Ticks == 270) w.Speak("“He began with it,” they say, both at once.", 240); if (n.Ticks == 540) w.Tell("From tomorrow on they work it off. One holds the left pan and one the right, so that nobody can cheat.", 360);
        if (n.Ticks > 620) { w.Friends++; Town.Pay(w, 20); n.Ends = Verdict.Settled; }
    }

    /// <summary>What he pays is money until the sun has risen once. Everybody's purse is asked, wherever one is.</summary>
    public static void Morning(ProjectGame w)
    {
        if (w.Fact("leaves.paid") != "fresh") return; var n = Of(w); if (Late(w)) n.Slept = true; if (!n.Slept || w.Hour is < 5.2f or > 17) return; w.Facts["leaves.paid"] = "leaves"; int lost = Math.Min(30, Town.Mon(w)); Town.Pay(w, -lost); w.Tell("In your purse lie thirty leaves. They are oak, and very well chosen.", 320);
    }

    // ---------------------------------------------------------------- the hands

    private const string Wants_ = "“Somebody buys my charcoal with leaves,” says the seller. “Thirty mon if he never comes back. I am an honest man.”", Dusks = "“He comes at dusk,” says the seller. “And never knock twice when he is near. Such a creature has to answer.” He thinks about that.",
        Dead = "“Dead,” says the seller. He looks along the road for a long time. Then he counts out thirty mon.", Bound_ = "“In there?” The seller puts his ear to the lid. He counts out thirty mon, and does not say what he heard.", Left_ = "“Left is mine,” says the one. “Right is mine,” says the other. A leaf lies among your change.";
    private static string Says(ProjectGame w) => w.Fact("hunt.leaves") switch { "killed" => Dead, "bound" => Bound_, "settled" => Left_, _ => w.Fact("leaves.told") == "" ? Wants_ : Dusks };
    private static void Talk(ProjectGame w)
    {
        string says = Says(w); w.Speak(says, 150 + says.Length * 3); if (w.Running is PaidInLeaves) { if (w.Fact("leaves.told") == "") w.Facts["leaves.told"] = "1"; } if (w.Fact("hunt.leaves") == "settled") w.Facts["leaves.paid"] = "said"; if (w.Fact("hunt.leaves") is "killed" or "bound" && w.Fact("leaves.paid") == "") { w.Facts["leaves.paid"] = "fresh"; Of(w).Slept = Late(w); Town.Pay(w, 30); }
    }
    public static IEnumerable<Handle> Handles_(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Fact("leaves") != "asked") yield break; var n = Of(w); var h = w.Hunter; bool runs = w.Running is PaidInLeaves; if (n.Mood is Trick.Shown or Trick.Tired or Trick.Both or Trick.Kappa) yield break;
        if (Sells(w))
        {
            var head = Seller + new Vector3(0, 1.38f, 0); yield return new("leaves.seller", head, "Talk to the seller", Talk) { Reach = 2.6f }; if (!Has(w, "feet")) yield return new("leaves.feet", Seller + new Vector3(0, .12f, 0) + Scale(Unit(Flat(Front - Seller)), .16f), "Look at his sandals", g => { g.Facts["leaves.sign.feet"] = "1"; g.Tell("The left one is on the right foot, and the right one on the left. He stands very well in them.", 280); }) { Reach = 2.6f };
            // Only whoever goes round him finds this.
            if (runs && w.Fact("leaves.two") == "" && Dot(Unit(Flat(h.Feet - Seller)), Unit(Flat(Seller - Front))) > .25f) yield return new("leaves.tail", Seller + new Vector3(0, .25f, 0) + Scale(Unit(Flat(Seller - Front)), .22f), "Pull at what hangs below his coat", g => { var m = Of(g); if (m.Second < 0) { m.Second = 30; g.Cue("yip", Seller + new Vector3(0, .9f, 0), .8f); } }) { Reach = 2.4f };
            if (runs) yield return new("leaves.post", Beam, "Knock on the post, twice", g => Knock(g, Homes.Stall.Middle + new Vector3(0, 1.1f, 0), "knock-twice")) { Reach = 2.3f };
            if (runs && n.Mood == Trick.Day && !Late(w) && w.Fact("leaves.told") != "") yield return new("leaves.dusk", Homes.Stall.Middle + new Vector3(0, .5f, 0), "Sit down behind the sacks until dusk", g => { g.Hour = 18.4f; g.Cue("cloth", g.Hunter.Feet, .5f); }) { Reach = 2.5f };
        }
        for (int i = 0; i < Six; i++)
        {
            int k = i; if (Far(h.Feet, At(i)) > 2.2f) continue; if (Fell(w, i)) { yield return new("leaves.head." + i, Lies(i), "Put the head back on", g => { g.Facts["leaves.heads"] = g.Fact("leaves.heads").Replace(((char)('0' + k)).ToString(), ""); g.Facts["leaves.mended"] = "1"; g.Cue("stone", Lies(k), .5f); Of(g).Knocks[k] = 0; }) { Reach = 2.2f }; continue; }
            yield return new("leaves.stone." + i, At(i) + new Vector3(0, .74f, 0), "Knock on the stone, twice", g => Tock(g, k)) { Reach = 2.2f };
        }
        if (!runs) yield break;
        if (n.Mood == Trick.Stone) yield return new("leaves.false", False(n) + new Vector3(0, .74f, 0), "Knock on the stone, twice", g => { var m = Of(g); g.Facts["leaves.sign.seven"] = "1"; g.Cue("knock-twice", False(m), .6f); g.Cue("pon", False(m), 1); m.Pon = m.Age; Flees(g, m, On(Post.S, Post.Side), "Pon, says the stone."); }) { Reach = 2.3f };
        if (n.Mood == Trick.Post) yield return new("leaves.sign", Thing(n) + new Vector3(.1f, 1.4f, 0), "Read the signpost", g => { g.Facts["leaves.sign.post"] = "1"; Flees(g, Of(g), On(Kettle.S, Kettle.Side), "“To the signpost,” it says. The wood begins to giggle."); }) { Reach = 2.5f };
        if (n.Mood == Trick.Kettle) yield return new("leaves.kettle", Thing(n) + new Vector3(0, .4f, 0), "Lift the kettle off the road", g => { g.Facts["leaves.sign.kettle"] = "1"; Flees(g, Of(g), On(Stump.S, Stump.Side), "It is warm, and no fire is near. Then it finds its feet."); }) { Reach = 2.5f };
        if (n.Mood == Trick.Stump) yield return new("leaves.stump", Thing(n) + new Vector3(0, .42f, 0), "Sit down on the stump", g => { g.Facts["leaves.sign.stump"] = "1"; g.Cue("yip", Thing(Of(g)), 1); Rises(g, Of(g)); }) { Reach = 2.5f };
        // What one always has with one. It is in reach whenever nothing else is.
        if (n.Mood is Trick.Post or Trick.Kettle or Trick.Stump && Far(h.Feet, Thing(n)) > 3 && n.Cold == 0) yield return new("leaves.sheath", h.Eyes + Scale(h.Sight, .7f), "Knock on the scabbard, twice", g => Knock(g, g.Hunter.Eyes + Scale(g.Hunter.Ahead, .3f) - new Vector3(0, .6f, 0), "knock-twice")) { Reach = 1.2f };
    }
    private static void Tock(ProjectGame w, int i)
    {
        var n = Of(w); if (n.Cold > 0) return; n.Cold = 50; w.Cue("knock-twice", At(i), .7f); if (++n.Knocks[i] < 2) { if (n.Mood == Trick.Stone) w.Tell("Stone.", 90); return; }
        w.Facts["leaves.heads"] = w.Fact("leaves.heads") + (char)('0' + i); w.Cue("stone", Lies(i), 1); w.Tell("The head comes off and rolls before your feet. It looks at you, and is not angry.", 260);
    }
    public override bool Asks(ProjectGame w) => Of(w) is { Mood: Trick.Shown, Ticks: > 70 };
    public override (string Do, string Then)[]? Choices(ProjectGame w) => [("[fire] End it", "It is as large as a rice bag."), ("[scroll] Hold: bind it", "It stays what it was last. It will be warm."), ("[look] “You will work it off”", "Somebody has to hold the scale.")];
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); if (n.Mood != Trick.Shown || n.Ticks <= 70) return false; bool Pressed(PlayerButtons b) => (input.Pressed & b) != 0;
        if ((input.Held & (Reload | Inventory)) != 0 && !w.Reading) { w.Bound += 1 / 75f; if (w.Bound >= 1) { w.Bound = 0; Binds(w, n); } } else w.Bound = 0;
        if (Pressed(Interact) && Far(w.Hunter.Feet, n.Feet) < 5) { Go(n, Trick.Follows); w.Speak("“Work,” says the tanuki, as if it were the name of a sickness. But he gets up.", 300); return true; }
        return (input.Held & (Reload | Inventory)) != 0;
    }

    private static readonly (string Id, string Name, string Called, string Book)[] Names =
    [
        ("tanuki", "Tanuki", "the one with the drum", "He becomes whatever he likes, and forgets one thing each time. When somebody knocks he answers on his belly, and his money is leaves in the morning."),
        ("kitsune", "Kitsune", "a fox", "She wears a face for years and nobody notices. When she goes, something is missing in the house, and it is never money."),
        ("kawauso", "Kawauso", "an otter", "It stands on the bank with a hat and asks for a light. Whoever answers has wet feet in the morning.")
    ];
    public override Tale.Riddle? Riddle(ProjectGame w)
    {
        var found = new List<(string, string)>(); foreach (var (id, words) in ((string, string)[])[("feet", "Left is right"), ("bowl", "He forgot the sack"), ("seven", "Six, and one more"), ("post", "To the signpost"), ("kettle", "Warm without a fire"), ("leaf", "A leaf on the head")]) if (Has(w, id) && found.Count < 5) found.Add(("leaves_" + id, words));
        return new([.. found], [.. Names.Select(n => (n.Name, n.Called, n.Book))], Array.FindIndex(Names, n => n.Id == w.Fact("leaves.name")), found.Count < 2 ? "Two things are not yet a name." : "", i => { w.Facts["leaves.name"] = Names[i].Id; w.Reading = false; w.Cue("brush", w.Hunter.Eyes, .8f); });
    }

    /// <summary>For the studio: leaves:six, seller, comes, seven, post, kettle, stump, kappa, shown, both, done, guide.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string how = words.Length > 1 ? words[1] : "seller"; w.Facts["leaves"] = "asked"; var n = Of(w); n.Staged = how; if (how is not ("guide" or "seller")) w.Facts["leaves.told"] = "1"; if (how == "done") w.Facts["hunt.leaves"] = "settled"; if (how is "both") w.Facts["leaves.two"] = "1";
        var (from, to) = how switch { "six" or "seven" => (On(371.6f, -2.6f), On(371.4f, 2.6f)), "seller" or "done" => (On(359.6f, .5f), Seller), "both" => (On(357, .9f), Homes.Stall.Middle), "comes" => (On(355.5f, .4f), On(368, -.7f)), "post" => (On(Post.S - 2.6f, .2f), On(Post.S, Post.Side)), "kettle" => (On(Kettle.S - 2.6f, -.1f), On(Kettle.S, Kettle.Side)), "stump" => (On(Stump.S - .4f, Stump.Side + 2.3f), On(Stump.S, Stump.Side)), "kappa" or "shown" => (On(Stump.S - 2.4f, .5f), On(Stump.S, -1.6f)), _ => (On(346, 0), On(357, -1)) };
        var way = to - from; return (from, Math.Atan2(-way.X, -way.Z));
    }
    // The hunter does not stand there yet when a stage is chosen.
    private static void Poses(ProjectGame w, Now n)
    {
        string how = n.Staged; n.Staged = ""; n.Poses = how is not ("guide" or "seller"); var h = w.Hunter; if (how is "seven" or "kettle" or "stump" or "shown") h.Pitch = h.PitchBefore = -.22; if (how is "both") h.Pitch = h.PitchBefore = -.12; n.Slot = Six;
        switch (how) { case "comes": n.S = n.SBefore = 372; Go(n, Trick.Comes); break; case "seven": Go(n, Trick.Stone); break; case "post": Go(n, Trick.Post); break; case "kettle": Go(n, Trick.Kettle); break; case "stump": Go(n, Trick.Stump); break; case "kappa": Rises(w, n); break; case "shown": n.Feet = n.FeetBefore = On(Stump.S, -1.6f); Turns(n, h.Feet, 1); Go(n, Trick.Tired); break; case "both": n.Feet = n.FeetBefore = Buyer; Go(n, Trick.Both); break; }
    }

    // ---------------------------------------------------------------- the pilot

    /// <summary>It goes by what one can see: who walked where, a thing that was not there before, a leaf.</summary>
    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Poses) return default; if (n.Wait > 0) n.Wait--; PlayerCommand Press(PlayerButtons b, int rest = 26) { n.Wait = rest; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to, bool quick = false) { n.Stuck = Far(n.Trod, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Trod = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 34 : -34; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: quick ? Sprint : None)); }
        PlayerCommand Use_(string id, Vector3 at, float near = 1.7f) => Far(h.Feet, at) > near ? Walk(at, Far(h.Feet, at) > 9) : Look(at, w.Offer?.Id == id && n.Wait == 0 ? Press(Interact) : default); PlayerCommand Rests() => default; PlayerCommand Home() { var (s, _) = Roadside.Along(Road, h.Feet); return MathF.Abs(s - 353) > 5 ? Walk(On(s - 4 * Math.Sign(s - 353), 0)) : Walk(On(353, 1.5f)); }
        if (n.Plan < 0) n.Plan = w.Leans != Verdict.None ? w.Wishes(random) switch { Verdict.Killed => 2, Verdict.Bound => 1, _ => 0 } : random.Value() is var v && v < .5f ? 0 : v < .78f ? 1 : 2;
        switch (n.Mood)
        {
            case Trick.Day: if (w.Fact("leaves.told") == "") return Use_("leaves.seller", Seller + new Vector3(0, 1.38f, 0)); if (skill > .5f && !Has(w, "feet")) return Use_("leaves.feet", Seller + new Vector3(0, .12f, 0) + Scale(Unit(Flat(Front - Seller)), .16f)); return Late(w) ? Far(h.Feet, Homes.Stall.Middle) > 12 && n.Ticks > 300 ? Home() : Rests() : Far(h.Feet, On(357, -.9f)) > .5f && Far(h.Feet, Homes.Stall.Middle) > 2 ? Walk(On(357, -.9f)) : Use_("leaves.dusk", Homes.Stall.Middle + new Vector3(0, .5f, 0), 2.4f);
            case Trick.Comes: case Trick.Pays: return Far(h.Feet, On(353, 1.5f)) > .8f ? Walk(On(353, 1.5f)) : Look(n.Feet + new Vector3(0, 1.2f, 0), default);
            case Trick.Goes: { var (s, _) = Roadside.Along(Road, h.Feet); return n.S - s > 13 ? Walk(On(s + 3, -.4f)) : Look(n.Feet + new Vector3(0, 1.2f, 0), default); }
            case Trick.Stone:
                if (n.Ticks < 60 * (1 + (1 - skill) * 9)) return Rests(); // Whoever has counted knows where the seventh stands. The others knock from one end to the other.
                if (skill > .6f || n.Knocks.Count(k => k > 0) >= 4) return Use_("leaves.false", False(n) + new Vector3(0, .74f, 0)); int next = Array.FindIndex(n.Knocks, 0, Six, k => k == 0); return next < 0 ? Use_("leaves.false", False(n) + new Vector3(0, .74f, 0)) : Use_("leaves.stone." + next, At(next) + new Vector3(0, .74f, 0));
            case Trick.Runs: return Walk(n.Feet, true);
            case Trick.Post: return Use_("leaves.sign", Thing(n) + new Vector3(.1f, 1.4f, 0), 2.1f); case Trick.Kettle: return Use_("leaves.kettle", Thing(n) + new Vector3(0, .4f, 0)); case Trick.Stump: return Use_("leaves.stump", Thing(n) + new Vector3(0, .42f, 0), 1.9f);
            case Trick.Kappa:
                if (h.Act is Act.Down or Act.Thrown) return Rests(); if (skill > .8f && n.Pose != "push") return Look(h.Eyes + Scale(Unit(Flat(n.Feet - h.Feet)), 1) - new Vector3(0, .75f, 0), new(Held: Crouch)); if (skill < .4f && Far(h.Feet, n.Feet) < 2 && n.Wait == 0) return Look(n.Feet + new Vector3(0, 1, 0), Press(Fire, 60));
                return Look(n.Feet + new Vector3(0, .9f, 0), new(MoveX: n.Pose == "push" || n.Pose == "sumo" && n.Posed > 112 && random.Chance(skill) ? 1 : 0));
            case Trick.Shown:
                if (n.Ticks < 100) return Look(n.Feet + new Vector3(0, .5f, 0), default); if (n.Plan == 1) { if (w.Fact("leaves.name") == "" && n.Wait == 0) { n.Wait = 30; w.Facts["leaves.name"] = random.Chance(skill) || w.Fact("leaves.fined") != "" ? "tanuki" : "kitsune"; } return Look(n.Feet + new Vector3(0, .5f, 0), new(Held: Reload)); }
                if (Far(h.Feet, n.Feet) > 1.7f) return Walk(n.Feet); if (Far(h.Feet, n.Feet) < .8f) return Look(n.Feet + new Vector3(0, .5f, 0), new(MoveY: -.6)); return Look(n.Feet + new Vector3(0, .5f, 0), n.Wait == 0 ? Press(n.Plan == 2 ? Fire : Interact, 60) : default);
            case Trick.Follows: if (Far(n.Feet, Buyer) < .7f && w.Fact("leaves.two") == "" && Far(h.Feet, Front) < 2.6f) return Use_("leaves.post", Beam, 2.0f); { var (s, _) = Roadside.Along(Road, h.Feet); return Far(h.Feet, On(357.8f, -.9f)) < .7f ? Look(n.Feet + new Vector3(0, .5f, 0), default) : MathF.Abs(s - 357.8f) > 5 ? Walk(On(s - 4 * Math.Sign(s - 357.8f), 0)) : Walk(On(357.8f, -.9f)); }
            default: return Rests();
        }
    }
}
