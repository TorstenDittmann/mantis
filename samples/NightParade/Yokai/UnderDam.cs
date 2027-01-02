using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Tale;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>
/// The house of the kappa under the hill behind the mill pond: a hole in the bank below the water, a dark way, and a dry room. It keeps the sandals of the miller's son there, who drowned three years ago. Every year it has made them longer.
/// “You may have what stands at my door in the evening” still holds. So whoever puts the sandals before the miller's door lets him see who comes for them, and if his daughter lives in the pond in the evenings, she is free.
/// Nothing here belongs to a contract, and one can leave everything as it is.
/// Facts: under.been. under.turned: one has looked at the soles. under.has: the sandals are with you. under.at: "door" or "stone". under.end: "fetched", "kept" (the miller has them) or "stone". under.lent: it has let you take them.
/// </summary>
internal static class UnderDam
{
    // ---------------------------------------------------------------- the shape. U leads out of the pond, S to its side, Y up from the surface of the water.

    private static readonly Vector3 Out = SinCos(195 * Math.PI / 180) is var (s, c) ? new(s, 0, c) : default, Side = new(Out.Z, 0, -Out.X);
    internal static Vector3 At(float u, float s, float y) => MillPond.Middle + Scale(Out, u) + Scale(Side, s) + new Vector3(0, y, 0);
    internal static Vector3 In(Vector3 p) { var d = p - MillPond.Middle; return new(Dot(d, Out), d.Y, Dot(d, Side)); }
    internal static readonly Matrix4x4 Place = new(Side.X, 0, Side.Z, 0, 0, 1, 0, 0, Out.X, 0, Out.Z, 0, MillPond.Middle.X, MillPond.Middle.Y, MillPond.Middle.Z, 1);

    /// <summary>The middle of the way, from the hole to below the pool: U, Y, S.</summary>
    internal static readonly Vector3[] Way = [new(5.5f, -1.05f, 0), new(7.2f, -1.10f, .05f), new(9.4f, -1.35f, .55f), new(12.0f, -1.62f, .85f), new(14.6f, -1.70f, .35f), new(17.0f, -1.62f, -.45f), new(19.4f, -1.50f, -.40f), new(21.4f, -1.30f, 0), new(22.5f, -1.05f, 0)];
    internal const float Mouth_ = 5.7f, Tube = .52f, Swims = .30f, PoolU = 22.6f, Pool = .78f, RoomU = 26.0f, RoomLong = 2.9f, RoomWide = 2.35f, Floor = .28f, High = 2.12f;

    /// <summary>1 on the wall of the room, less inside.</summary>
    internal static float Ring(float u, float s) { float a = (u - RoomU) / RoomLong, b = s / RoomWide; return (float)Math.Sqrt(a * a + b * b); }
    private static float OverPool(Vector3 q) => (float)Math.Sqrt((q.X - PoolU) * (q.X - PoolU) + q.Z * q.Z);
    /// <summary>How far a point is from the middle of the way, and which point of the way that is.</summary>
    private static (float Off, Vector3 On) Nearest(Vector3 q)
    {
        float best = float.MaxValue; Vector3 on = default; for (int i = 0; i + 1 < Way.Length; i++) { var d = Way[i + 1] - Way[i]; var p = Way[i] + Scale(d, Math.Clamp(Dot(q - Way[i], d) / Dot(d, d), 0, 1)); float far = Length(q - p); if (far < best) (best, on) = (far, p); } return (best, on);
    }
    /// <summary>Whether a point lies in the way, in the pool or in the room, and not in the pond.</summary>
    internal static bool Within(Vector3 p)
    {
        var q = In(p); if (q.X < Mouth_ || q.X > RoomU + RoomLong + .2f || q.Y < -2.4f || q.Y > Floor + High + .2f) return false;
        return Nearest(q).Off < Tube + .05f || OverPool(q) < Pool + .1f || q.Y > -.4f && Ring(q.X, q.Z) < 1.04f;
    }
    internal static bool Dry(Vector3 p) => OverPool(In(p)) > Pool;
    /// <summary>The water stands in the pool as high as in the pond.</summary>
    internal static float? Water(ProjectGame w, Vector3 p) => Within(p) ? MillPond.Level : null;
    /// <summary>Where somebody may be who swims from one point to another, or nothing where the land and the pond decide.</summary>
    internal static Vector3? Dives(ProjectGame w, Vector3 from, Vector3 to)
    {
        var a = In(from); var q = In(to); bool inside = Within(from) || a.X > Way[0].X - .05f && Nearest(a).Off < Tube; if (!inside && !(q.X >= Way[0].X && a.X < Way[0].X + .3f && Nearest(q).Off < Tube)) return null; if (inside && q.X < Way[0].X) return null;
        // Up the pool one comes free of the way, and at its mouth too. Both widen little by little, and whichever lets one stay nearer decides, so nobody is pushed.
        float over = OverPool(q), up = Math.Clamp((q.Y - Way[^1].Y + .1f) / .5f, 0, 1), room = Mix(Tube - Swims, Pool - Swims, up); var (off, on) = Nearest(q); float free = Mix(Tube, Tube - Swims, Math.Clamp((q.X - Way[0].X) / 1.2f, 0, 1));
        float tight = Math.Max(0, off - free), wide = up > 0 ? Math.Max(0, over - room) : 99; if (tight > 0 && wide > 0) q = wide < tight ? new(PoolU + (q.X - PoolU) * room / over, q.Y, q.Z * room / over) : on + Scale(q - on, free / off); return At(q.X, q.Z, q.Y);
    }

    // ---------------------------------------------------------------- in the room

    internal sealed class Now { public bool Dry; public Neighbour? It; public int Drips = 999, Head = -1, Rises = -1, Falls = -1, Up, Stands, Asks = -1, Waits; public bool Greets, Bowed, Girl; public float Lid, LidBefore; public string How = ""; public Vector3 From; public float Tall; public bool Lifted; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) { if (Of(w).Dry && w.Hunter is { } h) h.Deck = null; Games.Remove(w); }

    internal static readonly Vector3 Bench = new(27.75f, Floor, .15f), Rushes = new(26.7f, Floor, -1.35f), Sits = new(26.55f, Floor, .55f), Beside = new(26.2f, Floor, -.35f), Edge = new(23.75f, Floor, 0), Row = new(26.3f, Floor, 1.72f);
    private static Vector3 To(Vector3 q) => At(q.X, q.Z, q.Y);

    /// <summary>What has become of the contract, in one word.</summary>
    internal static string End(ProjectGame w) => w.Fact("hunt.mill") == "settled" && w.Fact("mill.suzu") is { Length: > 0 } how ? how : w.Fact("hunt.mill") is "killed" or "bound" or "settled" ? w.Fact("hunt.mill") : "";
    private static bool Lives(ProjectGame w) => End(w) is "settled" or "free" or "given";
    /// <summary>By day it is at home, and while the wheel wants it, it is not.</summary>
    internal static bool Home(ProjectGame w) => Lives(w) && w.Fact("under.at") != "door" && (End(w) == "given" || (End(w) == "free" ? w.Hour is > 5.2f and < 19.6f : w.Hour is < 17.9f or > 20.3f));
    /// <summary>In the evenings she sits here, since nobody has held her hand.</summary>
    internal static bool Hers(ProjectGame w) => End(w) == "given" && w.Hour is >= 19.95f or < 5.2f;
    internal static bool Has(ProjectGame w) => w.Fact("under.has") != "";
    /// <summary>Where the sandals are, if they are here.</summary>
    internal static bool Lie(ProjectGame w) => !Has(w) && w.Fact("under.at") == "" && w.Fact("under.end") is "" or "fetched";

    /// <summary>Out of the pool and onto the floor: both hands on the edge, and then a knee.</summary>
    internal static void Climb(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; var q = In(h.Eyes); h.Climb(At(q.X, q.Z, q.Y - .3f)); (n.Drips, n.Rises, n.From) = (0, 0, h.Feet); Stay(w, n); w.Facts["under.been"] = "1"; w.Cue("splash", h.Feet, .6f);
    }
    private const int Climbs = 72, Drops = 56; private const float Sat = .72f;
    /// <summary>The land lies above this room, so the feet ask it and not the island.</summary>
    private static void Stay(ProjectGame w, Now n) { var h = w.Hunter; n.Dry = true; n.Stands = 0; n.Falls = -1; h.Deck = by => n.Rises >= 0 || n.Falls >= 0 ? h.Feet : Walk(h.Feet, by); w.Facts["under.in"] = "1"; }
    /// <summary>Whoever steps into the pool goes down in it, and swims as soon as the eyes are at the water.</summary>
    private static void Leave(ProjectGame w, Now n)
    {
        var h = w.Hunter; if (n.Falls == 0) (n.From, n.Tall) = (h.Feet, h.Eye); float t = Math.Min(1, ++n.Falls / (float)Drops); var q = In(n.From);
        // One sits down on the edge first, because the roof is low there, and then lets go.
        float sits = Easing.Smooth(Math.Min(1, t / .5f)), on = Easing.Smooth(Math.Clamp((t - .30f) / .5f, 0, 1)), down = Math.Clamp((t - .45f) / .55f, 0, 1); if (n.Falls == (int)(Drops * .72f)) w.Cue("splash", h.Feet, .7f);
        h.Eye = Mix(n.Tall, Sat, sits); h.Feet = At(Mix(q.X, PoolU, on), Mix(q.Z, 0, on), Mix(q.Y, .15f - Sat, down * down)); if (n.Falls < Drops) return;
        n.Dry = false; n.Falls = -1; w.Facts.Remove("under.in"); h.Deck = null; n.It = null; n.Greets = false; n.Asks = -1; h.Dive(h.Eyes);
    }
    /// <summary>What stands in the room, as rounds: the bench, the bed of rushes and whoever sits there.</summary>
    private static Vector3 Walk(Vector3 from, Vector3 by)
    {
        var q = In(from + Flat(by)); float ring = Ring(q.X, q.Z); const float most = .80f; if (ring > most && !(q.X is > PoolU - .2f and < 24.0f && Math.Abs(q.Z) < .55f)) { q.X = RoomU + (q.X - RoomU) * most / ring; q.Z *= most / ring; }
        foreach (var (at, wide) in ((Vector3, float)[])[(Bench, .55f), (Rushes, .62f), (Sits, .42f), (Row, .35f)]) { float dx = q.X - at.X, dz = q.Z - at.Z, far = (float)Math.Sqrt(dx * dx + dz * dz); if (far < wide && far > 1e-4f) { q.X = at.X + dx * wide / far; q.Z = at.Z + dz * wide / far; } }
        return At(q.X, q.Z, Floor);
    }

    internal static void Tick(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; n.LidBefore = n.Lid; if (n.Drips < 999) n.Drips++;
        if (w.Facts.Remove("under.way")) h.Dive(To(Way[4]));
        if (n.Head >= 0) { Sinks(w, n); return; } n.Lid = Math.Max(0, n.Lid - .02f);
        Doorstep(w, n); // A game that was saved in here goes on in here.
        if (!n.Dry && w.Fact("under.in") != "") { Stay(w, n); var q0 = In(h.Feet); h.Feet = h.FeetBefore = Ring(q0.X, q0.Z) < .82f ? At(q0.X, q0.Z, Floor) : To(Edge); }
        if (!n.Dry) return;
        if (n.Rises >= 0)
        {
            float t = ++n.Rises / (float)Climbs, up = Easing.Smooth(Math.Min(1, t * 1.6f)), on = Easing.Smooth(Math.Clamp((t - .35f) / .65f, 0, 1)); var a = In(n.From); var d = new Vector3(Edge.X - PoolU, 0, Edge.Z); h.Feet = At(Mix(a.X, PoolU + d.X, on), Mix(a.Z, d.Z, on), Mix(a.Y, Floor, up)); h.Eye = Mix(.30f, Blade.Hunter.Tall, Easing.Smooth(Math.Clamp((t - .15f) / .85f, 0, 1))); if (n.Rises >= Climbs) n.Rises = -1; return;
        }
        if (n.Falls >= 0) { Leave(w, n); return; } n.Stands++; if (n.Asks >= 0) n.Asks++; var q = In(h.Feet); if (OverPool(q) < Pool + .22f && n.Stands > 10) { n.Falls = 0; Leave(w, n); return; }
        n.Girl = Hers(w); if (!Home(w)) { n.It = null; n.Asks = -1; return; }
        var it = n.It ??= new(new(), To(Sits), To(Bench) - To(Sits)) { Act = "sews" }; it.Before = it.Feet; it.Age++; it.Since++; bool looks = n.Asks >= 0 || n.Stands is > 50 and < 420 || it.Act == "nod"; var want = looks ? h.Feet : To(Bench); it.Ahead = Turn(it.Ahead, Unit(Flat(want - it.Feet)), .05f);
        it.Motion.Full = 1; it.Motion.Tick(it.Feet, it.Ahead, it.Act, it.Since, looks ? h.Eyes : To(Bench) + new Vector3(0, .1f, 0), _ => To(Bench).Y); if (it.Act == "nod" && it.Since > 110) it.Do("sews");
        // It is at home, so it bows first.
        if (!n.Greets && n.Stands > 80) { n.Greets = true; it.Do("nod"); w.Speak(End(w) == "given" && n.Girl ? "“It asked for what stands at the door,” says Suzu. “That evening it was me.”" : "“You drip,” it says, and bows.", 300); }
        if (n.Greets && !n.Bowed && it.Act == "nod" && h.Eye < 1.35f) { n.Bowed = true; w.Facts["under.bowed"] = "1"; }
    }

    // ---------------------------------------------------------------- the head under water, once, whatever the end was

    /// <summary>One of its hands is still there, or its ink, or itself. And one stays below until one no longer wants to breathe.</summary>
    private static void Sinks(ProjectGame w, Now n)
    {
        int t = n.Head++; var h = w.Hunter; n.Lid = t < 34 ? Easing.Smooth(t / 34f) * .97f : t > 520 ? .97f * (1 - Easing.Smooth(Math.Min(1, (t - 520) / 50f))) : .97f; h.Low = t < 520 ? .45f : 1.02f;
        if (t == 20) w.Cue("splash", h.Feet, .9f); if (t is 70 or 130 or 186 or 238 or 286 or 330) w.Cue("own-heart", h.Eyes, .35f + t * .002f);
        if (t == 90) w.Speak(n.How switch { "killed" => "Its hand is cold, and does not open.", "bound" => "The ink comes off the paper and lies on your mouth.", _ => "“Count,” it says. “I stop at forty.”" }, 230);
        if (t == 390) w.Tell("Then you no longer want to breathe.", 200);
        if (t < 575) return; n.Head = -1; h.Low = 1.02f; w.Cue("splash", h.Feet, .7f); Blade.Hands.Learns(w, "breath", n.How switch { "killed" => "taken", "bound" => "bound", _ => "given" }); w.Tell("Below you, in the bank, something shines.", 260);
    }
    private static Vector3 Reeds => Ground.On(MillersDaughter.Bank);

    // ---------------------------------------------------------------- before the door

    internal static Vector3 OnStone => new(.35f, .035f, .10f);
    internal static Vector3 Step => MillHouse.On(MillHouse.Middle, 4.25f);
    /// <summary>In the evening somebody comes for what stands at the door. If nobody is left to come, the miller finds it himself.</summary>
    private static void Doorstep(ProjectGame w, Now n)
    {
        // On the evenings on which he walks on the wheel it comes before that.
        if (w.Fact("under.at") != "door" || n.Waits > Late || w.Running != null || !(End(w) == "free" ? w.Hour is > 18 and < 19.5f : w.Hour is > 20.35f or < 4.5f) || Far(w.Hunter.Feet, Step) is > 60 or < 3.4f) return; n.Waits++;
    }
    internal static bool Comes(ProjectGame w) => w.Fact("under.at") == "door" && w.Fact("under.end") == "" && Of(w).Waits > Late;
    private const int Late = 60 * 4;
    /// <summary>Since that evening the shutter stays open at night.</summary>
    internal static bool Open(ProjectGame w) => w.Fact("under.end") is "fetched" or "kept";
    internal static void Ends(ProjectGame w, string end)
    {
        w.Facts["under.end"] = end; w.Facts.Remove("under.at"); if (end == "fetched" && w.Fact("mill.suzu") == "given") { w.Facts.Remove("mill.suzu"); w.Facts["under.freed"] = "1"; }
    }

    // ---------------------------------------------------------------- the hands

    private static string Asks(string end) => end switch { "killed" => "Take the hand that floats there", "bound" => "Hold the page into the water", _ => "Give it your hand" };
    /// <summary>What one can learn at the pond after its story, and where one can use it at once. Null when there is nothing of that here.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w) => End(w) == "" || w.Fact("mill.night") == "" ? null : !Blade.Hands.Has(w, "breath") ? ("[look] " + Asks(End(w)), Reeds + new Vector3(0, .25f, 0)) : w.Fact("hands.breath.used") == "" ? ("[low] Go into the pond and dive where it is deep", At(Way[0].X, 0, -.3f)) : null;

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); string end = End(w); if (n.Head >= 0) yield break;
        if (end != "" && w.Running == null && !Blade.Hands.Has(w, "breath") && w.Fact("mill.night") != "" && Far(w.Hunter.Feet, MillPond.Middle) < 14)
            yield return new("under.head", Reeds + new Vector3(0, .25f, 0), Asks(end), g => { var m = Of(g); (m.Head, m.How) = (0, End(g)); }) { Reach = 2.8f };
        if (Has(w) && w.Running == null)
        {
            if (w.Fact("under.at") == "") yield return new("under.door", Step + new Vector3(0, .15f, 0), "Put the sandals at the door", g => { g.Facts.Remove("under.has"); g.Facts["under.at"] = "door"; Of(g).Waits = 0; g.Cue("wood", Step, .2f); if (g.Hour is > 5 and < 17.5f) g.Tell("They stand there in the sun.", 220); else if (End(g) == "free" && g.Hour is >= 19.5f or < 5) g.Tell("Nobody is at home. The wheel turns.", 240); }) { Reach = 2.6f };
            yield return new("under.stone", MillHouse.Stone + OnStone + new Vector3(0, .15f, 0), "Put the sandals on the stone", g => { g.Facts.Remove("under.has"); g.Facts["under.end"] = "stone"; g.Cue("wood", MillHouse.Stone, .15f); g.Tell("They are too large for a boy of five.", 260); }) { Reach = 2.6f };
        }
        if (!n.Dry) yield break;
        if (w.Fact("under.end") == "" && Lie(w))
        {
            if (w.Fact("under.turned") == "") yield return new("under.turn", To(Bench) + new Vector3(0, .42f, 0), "Turn the sandals over", g => { g.Facts["under.turned"] = "1"; g.Cue("cloth", To(Bench), .3f); g.Tell("A child's. Three times somebody has sewn a piece to the sole.", 300); }) { Reach = 2.2f };
            else if (n.Asks < 0) yield return new("under.take", To(Bench) + new Vector3(0, .42f, 0), "Take the sandals", g => { var m = Of(g); if (m.It == null || g.Fact("under.lent") != "") { Take(g); return; } m.Asks = 0; m.It.Do("mind"); g.Speak("“He grows,” it says, and lays a hand on them. “Every year I ask his sister for her foot.”", 380); }) { Reach = 2.2f };
        }
        if (w.Fact("under.bed") == "") yield return new("under.bed", To(Rushes) + new Vector3(0, .25f, 0), "Feel the rushes", g => { g.Facts["under.bed"] = "1"; g.Cue("cloth", To(Rushes), .3f); g.Tell("Cut this week. Nobody has lain on them.", 260); }) { Reach = 2.1f };
        if (w.Fact("under.row") == "") yield return new("under.row", To(Row) + new Vector3(0, .2f, 0), "Look at the row", g => { g.Facts["under.row"] = "1"; g.Tell(Lives(g) ? "Every second one is bitten. The others are for somebody." : "Every second one is bitten. The others have gone soft.", 280); }) { Reach = 2.1f };
    }
    private static void Take(ProjectGame w) { w.Facts["under.has"] = "1"; w.Cue("cloth", To(Bench), .4f); w.Tell("They are still a little damp.", 200); }

    internal static bool Asks(ProjectGame w) => Of(w) is { Dry: true, Asks: > 100 };
    internal static (string Do, string Then)[]? Choices(ProjectGame w) => Asks(w) ? [("[look] “His father has never seen them.”", ""), ("[fire] Leave them", "")] : null;
    internal static bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); if (n.Head >= 0) return true;
        // Whoever has the head above the pool and wants on, or up, gets out.
        if (w.Hunter is { Swims: true, Under: false } h && In(h.Eyes) is var at && at.Y > .06f && OverPool(at) < Pool + .05f && Within(h.Eyes)) { n.Up++; if (n.Up > 24 && ((input.Held & Jump) != 0 || input.MoveY > .3)) { n.Up = 0; Climb(w); return true; } } else n.Up = 0;
        if (!Asks(w)) return false;
        if ((input.Pressed & Interact) != 0) { n.Asks = -1; w.Facts["under.lent"] = "1"; w.Speak("“Then stand them at his door in the evening,” it says. “What stands there is mine. That is how he will see me.”", 420); n.It?.Do("nod"); Take(w); return true; }
        if ((input.Pressed & Fire) != 0 || Far(w.Hunter.Feet, To(Bench)) > 3.4f) { n.Asks = -1; w.Speak("“Good,” it says. “He will want them in the morning.”", 260); n.It?.Do("sews"); return true; }
        return false;
    }
    internal static Vector3? Mouth(ProjectGame w, string text) => Of(w) is not { Dry: true } n ? null : text switch
    {
        "“It asked for what stands at the door,” says Suzu. “That evening it was me.”" => To(Beside) + new Vector3(0, .8f, 0),
        "“You drip,” it says, and bows." or "“He grows,” it says, and lays a hand on them. “Every year I ask his sister for her foot.”" or "“Then stand them at his door in the evening,” it says. “What stands there is mine. That is how he will see me.”" or "“Good,” it says. “He will want them in the morning.”" => n.It?.Motion.Now.Skull, _ => null
    };
    /// <summary>For pictures: underdam:settled, free, given, killed or bound, inside, each at an hour. underdam:door:settled and so on is before the miller's door, with the sandals on it. underdam:way is in the dark way, underdam:bank is where one learns it, and underdam:goes the same place for somebody who has learnt it.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        bool door = words.Contains("door"), bank = words.Contains("bank"), goes = words.Contains("goes"); string how = words.FirstOrDefault(x => x is "killed" or "bound" or "settled" or "free" or "given") ?? "settled"; (w.Facts["hunt.wake"], w.Facts["hunt.home"], w.Facts["hunt.suzu"], w.Facts["mill.terms"]) = ("none", "none", "none", "quiet");
        (w.Facts["hunt.mill"], w.Facts["mill.night"], w.Facts["mill.paid"]) = (how is "free" or "given" ? "settled" : how, "over", "1"); if (how is "free" or "given") w.Facts["mill.suzu"] = how; if (!bank) w.Facts["hands.breath"] = how switch { "killed" => "taken", "bound" => "bound", _ => "given" };
        if (door) { w.Facts["under.at"] = "door"; var from = MillHouse.On(MillHouse.Middle - 2.6f, 9.2f); return (from, Math.Atan2(from.X - Step.X, from.Z - Step.Z)); } if (bank || goes) { var from = Reeds; return (from, Math.Atan2(from.X - MillPond.Middle.X, from.Z - MillPond.Middle.Z)); }
        if (words.Contains("way")) { w.Facts["under.way"] = "1"; return (To(Way[4]), Math.Atan2(-Out.X, -Out.Z)); }
        w.Facts["under.in"] = "1"; if (words.Contains("sandals")) w.Facts["under.turned"] = "1"; return (To(Edge), Math.Atan2(-Out.X, -Out.Z));
    }
    internal static float Lid(ProjectGame w, float blend) { var n = Of(w); return n.Head < 0 && n.Lid <= 0 && n.LidBefore <= 0 ? 0 : float.Lerp(n.LidBefore, n.Lid, blend); }
}
