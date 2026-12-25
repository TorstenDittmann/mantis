using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// Two old men sit in the teahouse of Momiji, each for himself, and ask for nothing. On a morning after the first hunt both go home, in opposite directions, and one can walk with only one of them.
/// There is no question and no answer: whoever is still beside a man at the last house has chosen him. The dog can go with the other one.
/// Facts: "roads.first" is whom one walked with, "roads.lost" who walked alone, "dog.with" whom the dog goes with.
/// </summary>
internal sealed class Parting : Hunt
{
    public override string Id => "roads";
    public override string Title => "Two roads";
    public override Place Where => Isle.Of("momiji");
    public override Step[] Steps { get; } = [new("street", Street)];

    /// <summary>What comes after the last house is not built yet, so the game does not offer it. The studio does: "hunt:roads" is the morning, "men" the day before.</summary>
    private static bool Offered(ProjectGame w) => (w.Staged ?? Show.Stage) is { } stage && (stage.StartsWith("hunt:roads", StringComparison.Ordinal) || stage.StartsWith("men", StringComparison.Ordinal));

    public override bool Ready(ProjectGame w) => Offered(w) && w.Fact("hunt.ape") is "killed" or "bound" or "settled" && w.Fact("hunt.wake") == "none" && w.Fact("hunt.home") == "none" && w.Fact("roads.sat") != "" && w.Hour is > 5.4f and < 10.5f && Far(w.Hunter.Feet, Middle) < 34;

    // ---------------------------------------------------------------- the two

    /// <summary>One of them: his road, how far he is on it, and what he does there.</summary>
    internal sealed class Man(string id, int road, float shop, float seat)
    {
        public readonly string Id = id; public readonly Wake.Guest Body = new(id, 0, 0, true) { Holds = true }; public readonly IReadOnlyList<Vector3> Road = Isle.Beds.ElementAt(road);
        /// <summary>Metres along his road, how long he has stood and waited, and how long somebody has walked beside him.</summary>
        public float S; public int Waited, Beside; public bool Goes, Gone;
        /// <summary>The cushion in the shop: he looks out into the street.</summary>
        public Vector3 Seat { get { var (h, at) = Homes.Momiji.Tea; return at.On(shop * Townhouse.Ken - h.X + seat, Townhouse.Raised + .05f, h.Z - 1.02f); } }
        public Vector3 Along(float s)
        {
            for (int i = 0; i + 1 < Road.Count; i++) { float one = Far(Road[i], Road[i + 1]); if (s <= one) return Ground.On(Mix(Road[i], Road[i + 1], s / one)); s -= one; }
            return Road[^1];
        }
        /// <summary>How far along his road somebody stands, if they are near it at all.</summary>
        public float Of(Vector3 p) { float best = 9, at = -1, s = 0; for (int i = 0; i + 1 < Road.Count && s < 160; i++) { float far = Far(Road[i], p); if (far < best) (best, at) = (far, s); s += Far(Road[i], Road[i + 1]); } return at; }
    }
    internal sealed class Now
    {
        public readonly Man Tokuji = new("tokuji", 4, 1, .52f), Genpachi = new("genpachi", 3, 2, 1.37f); public bool Sit, Both; public string With = ""; public int Pick = -1, Stuck, Aside, Ticks; public Vector3 Was;
        public Man[] Men => [Tokuji, Genpachi]; public Man Other(Man m) => m == Tokuji ? Genpachi : Tokuji;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); if (w.Dog is { } dog) dog.Lent = null; }
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); if (w.Fact("roads.first") == "") { Games.Remove(w); w.Dog.Lent = null; w.Dog.Leave(); } }

    /// <summary>Under the old maple the roads go apart.</summary>
    internal static Vector3 Middle => Isle.Beds.ElementAt(4)[0];
    private const float Begins = 4.5f, Halt = 34, Turns = 46, Last = 74, Lost = 120;

    /// <summary>By day both sit in the teahouse, as long as neither has gone home.</summary>
    private static bool Sits(ProjectGame w) => Offered(w) && w.Chapter == Chapter.Free && w.Hour is > 6.6f and < 19.5f && w.Fact("hunt.roads") == "" && (Bride.Waits(w) || w.Fact("hunt.wake") == "none") && Wake.Leaving(w).Count == 0;

    /// <summary>Tokuji is not at Isaku's fire while he is in Momiji, and never again when he walked alone.</summary>
    internal static bool Abroad(ProjectGame w) => Offered(w) && w.Fact("roads.first") == "" || w.Fact("roads.lost") == "tokuji";

    // ---------------------------------------------------------------- the morning

    private static IEnumerable<Func<bool>> Street(ProjectGame w)
    {
        var n = Of(w); var (t, g) = (n.Tokuji, n.Genpachi); int wait = 0; w.Facts.Remove("dog.with");
        foreach (var m in n.Men) { m.S = Begins; m.Body.Feet = m.Body.Before = m.Along(Begins); m.Body.Sits = false; m.Body.Ahead = Unit(Flat(Middle - m.Body.Feet)); m.Body.Look = n.Other(m).Along(Begins); }
        yield return () => Far(w.Hunter.Feet, Middle) < 13; w.Dog.Visit(Mix(Middle, w.Hunter.Feet, .35f), t.Body.Feet);
        t.Body.Look = w.Hunter.Feet; w.Speak("“Three dead at home,” says Tokuji. “I go back tonight.”", 280);
        yield return () => { t.Body.Look = w.Hunter.Feet; return ++wait > 300; }; w.Dog.Visit(Mix(Middle, w.Hunter.Feet, .35f), g.Body.Feet);
        wait = 0; w.Speak("“It stops raining tomorrow,” says Genpachi, much too loudly. “Come, or do not.”", 300);
        yield return () => { g.Body.Look = w.Hunter.Feet; return ++wait > 280; }; w.Dog.Leave(); t.Goes = g.Goes = true;
        yield return () => n.With != "" || n.Men.All(m => m.Gone);
        if (n.With == "")
        {
            // Nobody came. They go tomorrow, and nothing is lost by it.
            Games.Remove(w); w.Dog.Lent = null; w.Finish(Verdict.None); w.Facts.Remove("hunt.roads"); w.Facts.Remove("roads.sat"); yield break;
        }
        var with = n.Men.First(m => m.Id == n.With); var other = n.Other(with);
        // The one who said little says something on the way, and the one who hears nothing hears something.
        yield return () => with.S > Turns; wait = 0;
        if (with == t) w.Speak("“You walk like somebody who gets paid,” says Tokuji, and laughs until he has to stand still.", 330);
        else
        {
            // A bowl breaks far behind both of you. He turns round, and then he sees that you have seen it.
            var town = Wake.On(8, 2); w.Cue("bowl-far", with.Body.Feet + Scale(Unit(Flat(town - with.Body.Feet)), 14) + new Vector3(0, 1, 0), 1); yield return () => ++wait > 22; with.Goes = false; with.Body.Goal = null; with.Body.Look = town;
            yield return () => ++wait > 120; yield return () => { with.Body.Look = w.Hunter.Feet; return ++wait > 330; }; with.Goes = true;
        }
        yield return () => with.S > Last;
        w.Facts["roads.first"] = with.Id; if (w.Dog.Lent != null && w.Fact("dog.with") == other.Id) { } else w.Facts["roads.lost"] = other.Id;
        w.Finish(Verdict.None);
    }

    /// <summary>One tick for both, also when nothing runs: they sit in the shop by day, and on the road they go on when the story has ended.</summary>
    internal static void Walk(ProjectGame w)
    {
        if (!Offered(w) || w.Chapter != Chapter.Free) return; var n = Of(w); n.Ticks++; var h = w.Hunter;
        if (w.Fact("roads.sat") == "" && w.Hour > 18.6f && w.Fact("hunt.home") == "none") w.Facts["roads.sat"] = "1";
        bool sits = w.Running is not Parting && Sits(w);
        if (sits) foreach (var m in n.Men) { var b = m.Body; b.Sits = true; b.Feet = b.Before = m.Seat; b.Ahead = Wake.Across; b.Look = m == n.Tokuji ? Far(h.Feet, b.Feet) < 7 ? h.Feet : Wake.On(3, 0) : b.Feet + Scale(b.Ahead, 9) + new Vector3(0, n.Ticks % 700 < 420 ? 9 : 0, 0); }
        n.Sit = sits; if (sits || !n.Men.Any(m => m.Goes)) { if (w.Running is Parting) foreach (var m in n.Men) m.Body.Tick(); return; }
        foreach (var m in n.Men)
        {
            var b = m.Body; if (m.Gone) continue; float near = Far(b.Feet, h.Feet); bool alone = n.With != "" && n.With != m.Id;
            if (m.Goes)
            {
                // Alone he stops once, looks back, and then he goes on. With somebody he waits for them.
                bool holds = alone ? false : n.With == m.Id ? near > 9 && m.Of(h.Feet) < m.S : m.S > Halt && near > 9 && ++m.Waited < 900;
                if (holds) { b.Goal = null; b.Look = h.Feet; }
                else { if (Far(b.Feet, m.Along(m.S)) < 1.4f) m.S += 1.5f / 60; b.Goal = m.Along(m.S + .6f); b.Hurry = 1.15f; b.Look = m.Along(m.S + 6); }
            }
            b.Tick(); if (m.S > Lost || near > 95) { if (n.With != m.Id || w.Running == null) m.Gone = true; }
            m.Beside = near < 8 && m.Of(h.Feet) > 20 ? m.Beside + 1 : 0; if (n.With == "" && m.Beside > 100) { n.With = m.Id; if (w.Fact("dog.with") == m.Id) { w.Dog.Lent = null; w.Facts.Remove("dog.with"); w.Dog.Go(Dogs.Heel); } }
        }
    }

    // ---------------------------------------------------------------- the hands

    public static IEnumerable<Handle> Hands(ProjectGame w)
    {
        if (!Offered(w)) yield break; var n = Of(w); var (t, g) = (n.Tokuji, n.Genpachi);
        if (n.Sit)
        {
            yield return new("men.parcel", Parcel(t), "Look closely", x => x.Tell("Ice on the cord. The mat under it is dry.", 240)) { Reach = 3.2f };
            yield return new("men.tokuji", t.Seat + new Vector3(0, .85f, 0), "Talk to the old man who laughs", x => { bool first = x.Facts.TryAdd("met.tokuji", "1"); x.Speak(first ? "“Is it always this hot here?” he asks, and laughs about it for a long time." : "He laughs before you have said anything.", 280); }) { Reach = 3.4f };
            yield return new("men.genpachi", g.Seat + new Vector3(0, .85f, 0), "Talk to the old man with the net", x => { bool first = x.Facts.TryAdd("met.genpachi", "1"); x.Speak(first ? "“What?” says the old man with the net, and looks at the sky." : "“What?” says the old man with the net.", 240); }) { Reach = 3.4f };
        }
        else if (w.Running is Parting && t.Goes && w.Dog.Lent == null && n.Men.All(m => !m.Gone)) foreach (var m in n.Men) if (m.S < 60) yield return new("roads.dog." + m.Id, m.Body.Feet + new Vector3(0, 1.25f, 0), "Send the dog with him", x => Lend(x, m)) { Reach = 3 };
    }

    /// <summary>The dog goes with somebody else. A whistle calls it back as long as it hears one.</summary>
    private static void Lend(ProjectGame w, Man m)
    {
        w.Facts["dog.with"] = m.Id; w.Cue("whine", w.Dog.Feet, .7f); w.Dog.Leave(); w.Dog.Lent = () => m.Gone || Far(m.Body.Feet, w.Hunter.Feet) > 80 ? null : (m.Body.Feet, m.Body.Ahead);
    }

    // ---------------------------------------------------------------- the picture

    private static Vector3 Parcel(Man m) => m.Seat + Scale(Right(Wake.Across), -.66f) + Scale(Wake.Across, .16f) + new Vector3(0, .13f, 0);
    private static readonly House Box = new("roads-parcel", (m, fine, _) =>
    {
        // A box in an indigo cloth, tied twice across and once along, and on the cord it is winter: a skin of ice, thick where water stood, and drops that froze on their way down.
        const float X = .155f, Y = .125f, Z = .115f, Up = Y + .004f; m.Slab(Looks.Indigo, new(0, Up, 0), new(2 * X, 2 * Y, 2 * Z), 0, null, 11); m.Slab(Looks.Indigo, new(0, 2 * Y + .006f, 0), new(.17f, .022f, .13f), .5f, null, 5); m.Slab(Looks.Indigo, new(.01f, 2 * Y + .010f, .01f), new(.12f, .024f, .17f), .9f, null, 5);
        Vector3 On(float t, float x, bool over, float off) { float a = t * MathF.Tau, c = MathF.Cos(a), s = MathF.Sin(a), k = MathF.Pow(MathF.Pow(MathF.Abs(c), 9) + MathF.Pow(MathF.Abs(s), 9), -1 / 9f); return over ? new(x + .004f * MathF.Sin(a * 2 + x * 40), Up + s * k * (Y + off), c * k * (Z + off)) : new(c * k * (X + off), Up + s * k * (Y + off), x + .003f * MathF.Sin(a * 3)); }
        uint seed = 0; foreach (var (x, over) in ((float, bool)[])[(-.082f, true), (.074f, true), (.006f, false)])
        {
            m.Tube(Looks.Rope, [.. Enumerable.Range(0, 65).Select(i => On(i / 64f, x, over, .004f))], _ => .0050f, null, 7); seed += 100;
            for (int i = 0; i < 9; i++)
            {
                float from = (i + .55f * Maker.Dice(i, seed)) / 9, wide = .030f + .055f * Maker.Dice(i, seed + 1), thick = .0062f + .0034f * Maker.Dice(i, seed + 2);
                fine.Tube(Pass.Snow.Ice, [.. Enumerable.Range(0, 11).Select(k => On(from + wide * k / 10, x, over, .0045f))], t => thick * (.25f + .75f * MathF.Pow(MathF.Sin(MathF.PI * Math.Clamp(t, .02f, .98f)), .6f)) * (1 + .13f * MathF.Sin(t * 27 + i)), new(.10f + .40f * Maker.Dice(i, seed + 3), 1, 1), 8);
            }
        }
        // They hang where the cord turns over the upper edge and runs along the side, never in a row.
        for (int i = 0; i < 11; i++)
        {
            bool front = i < 7; float x = front ? (i % 2 == 0 ? -.082f : .074f) + .016f * (Maker.Dice(i, 5) - .5f) : (Maker.Dice(i, 6) - .5f) * .012f, down = .012f + .036f * Maker.Dice(i, 7) * Maker.Dice(i, 8), y = Up + Y * (.80f - .5f * Maker.Dice(i, 9)); var at = front ? new Vector3(x, y, Z + .009f) : new Vector3((i % 2 == 0 ? 1 : -1) * (X + .009f), y, x);
            fine.Turned(Pass.Snow.Ice, at, [new(0, -down), new(.0011f, -down * .8f), new(.0026f, -down * .35f), new(.0046f, 0), new(.0030f, .006f), new(0, .009f)], new(.25f + .3f * Maker.Dice(i, 10), 1, 1), 7);
        }
    }, .4f);
    private static readonly House Net = new("roads-net", (m, fine, _) =>
    {
        // Over the knees and down on both sides, and the bamboo needle with which he mends it.
        Vector3 At(float u, float v) { float x = (u - .5f) * .74f, z = .10f + v * .52f, heap = .235f * MathF.Exp(-x * x * 9) * MathF.Exp(-(z - .22f) * (z - .22f) * 16); return new(x + .018f * MathF.Sin(v * 23 + u * 9), .018f + heap + .014f * MathF.Sin(u * 31 + v * 7) + .010f * MathF.Sin(v * 37), z + .016f * MathF.Sin(u * 27)); }
        foreach (int side in (int[])[-1, 1]) for (int i = -12; i < 26; i++) { var line = new List<Vector3>(); for (int k = 0; k <= 34; k++) { float v = k / 34f, u = i / 25f + (side > 0 ? v * .5f : (1 - v) * .5f); if (u is >= 0 and <= 1) line.Add(At(u, v) + new Vector3(0, side * .0012f, 0)); } if (line.Count > 2) m.Tube(Looks.Hemp, [.. line], _ => .0017f, new(.21f, .155f, .11f), 4); }
        for (int i = 0; i < 9; i++) m.Turned(Looks.Jar, At(i / 8f, 1) + new Vector3(0, .004f, .012f), [new(0, -.012f), new(.011f, -.006f), new(.012f, .006f), new(0, .012f)], null, 8);
        fine.Slab(Looks.Bamboo, At(.62f, .35f) + new Vector3(0, .012f, 0), new(.022f, .006f, .17f), .7f, null, 4);
    }, .6f);
    private static readonly House Bundle = new("roads-net-carried", (m, _, _) =>
    {
        // Folded in loops and hung over both hands: soaked in persimmon juice, which makes a net brown and lets it last.
        for (int i = 0; i < 54; i++)
        {
            float a = i * 2.39996f, r = .062f * MathF.Sqrt((i + .5f) / 54), long_ = .19f + .05f * Maker.Dice(i, 91), drop = .10f + .07f * Maker.Dice(i, 92); var line = new Vector3[17];
            for (int k = 0; k < 17; k++) { float t = k / 8f - 1, far = MathF.Abs(t); line[k] = new(t * long_ * (1 - .25f * far * far), r * MathF.Sin(a + t * 1.7f) * (1 - .25f * far) - drop * far * far * far + .02f, r * MathF.Cos(a + t * 1.7f) * (1.1f + .2f * far) + .004f * MathF.Sin(t * 19 + i)); }
            m.Tube(Looks.Hemp, line, _ => .0030f, new(.15f + .06f * Maker.Dice(i, 93), .115f, .085f), 5);
        }
        for (int i = 0; i < 7; i++) m.Turned(Looks.Jar, new((i % 2 == 0 ? 1 : -1) * (.13f + .03f * Maker.Dice(i, 94)), -.10f - .03f * Maker.Dice(i, 95), .055f * (Maker.Dice(i, 96) * 2 - 1)), [new(0, -.013f), new(.012f, -.007f), new(.013f, .006f), new(0, .013f)], null, 8);
        m.Lash(Looks.Rope, new(.01f, .02f, 0), Vector3.UnitX, .066f, .005f, 4);
    }, .5f);

    public static void Picture(ProjectGame w, Canvas canvas)
    {
        if (!Offered(w)) return; var n = Of(w); if (!n.Sit && w.Running is not Parting && w.Fact("roads.first") == "") return;
        foreach (var m in n.Men)
        {
            if (m.Gone || !n.Sit && !m.Goes && w.Running is not Parting || !canvas.Sees(m.Body.Feet, 2, 120)) continue; WakePicture.Body(canvas, m.Body, w); float turn = MathF.Atan2(m.Body.Ahead.X, m.Body.Ahead.Z); bool parcel = m == n.Tokuji;
            if (n.Sit) (parcel ? Box : Net).Draw(canvas, Matrix4x4.CreateRotationY(turn + (parcel ? .25f : 0)) * Matrix4x4.CreateTranslation(parcel ? Parcel(m) - new Vector3(0, .13f, 0) : m.Body.Feet));
            else { var held = Folk.People.Held(m.Id); (parcel ? Box : Bundle).Draw(canvas, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(held.Translation - new Vector3(0, parcel ? .10f : 0, 0) + Scale(m.Body.Ahead, .06f)), moves: true); }
        }
    }

    // ---------------------------------------------------------------- the pilot

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Pick < 0) n.Pick = Environment.GetEnvironmentVariable("NIGHT_PICK") is { Length: 1 } own ? own[0] - (char)48 : (int)(random.Value() * 4.999f);
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Go(Vector3 to, float until) { if (Far(to, h.Feet) < until) { n.Stuck = 0; return Look(to + new Vector3(0, 1.2f, 0), default); } n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 40 : -40; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); return Look(to with { Y = h.Eyes.Y - .2f }, new(MoveX: side, MoveY: 1)); }
        // Zero and one go with a man, two and three send the dog with the other one first, and four stays where it is.
        if (!n.Tokuji.Goes && n.With == "") return Go(Middle, 5); if (n.Pick == 4) return default; var with = n.Men[n.Pick % 2]; var other = n.Other(with);
        if (n.Pick > 1 && w.Fact("dog.with") == "" && !other.Gone && other.S < 58) return Far(other.Body.Feet, h.Feet) > 2 ? Go(other.Body.Feet, 1.6f) : Look(other.Body.Feet + new Vector3(0, 1.25f, 0), w.Offer?.Id == "roads.dog." + other.Id && w.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        return Go(with.Body.Feet, 3);
    }
}
