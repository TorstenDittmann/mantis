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
/// The road from the town to the pond by day. The miller's daughter sits at its edge with a basket that is too heavy for her. One can carry it, and she runs ahead.
/// Whoever runs with it loses what is in it. She counts what arrives, and she goes one way round that she does not explain.
/// </summary>
internal sealed class Basket : Hunt
{
    public override string Id => "suzu";
    public override string Title => "Seven cucumbers";
    public override Place Where => Isle.Of("mill");
    public override Step[] Steps { get; } = [new("road", Road)];
    private static float End => Yokai.Walker.On(Isle.Of("mill").At).S;
    /// <summary>Where she sits: past the last house, and well before one hears the wheel.</summary>
    internal static Vector3 Rests => field == default ? field = Beside(End - 80, 1.7f) : field;
    /// <summary>Where the studio puts the hunter: on the road, with her in sight.</summary>
    internal static Vector3 Starts => Yokai.Walker.At(End - 98);
    private static Vector3 Beside(float s, float off) { var a = Yokai.Walker.At(s); return Ground.On(a + Scale(Right(Unit(Flat(Yokai.Walker.At(s + 1) - a))), off)); }
    /// <summary>A mound above the pond, and the side from which she comes to it.</summary>
    private static Vector3 Mound => Ground.On(Yokai.MillPond.Middle + new Vector3(-1.2f, 0, 14.6f));
    private static Vector3 Beyond => Ground.On(Yokai.MillPond.Middle + new Vector3(.6f, 0, 15.4f));
    private static Vector3 Home => Ground.On(Isle.Of("mill").Plan.On(3.4f, 0, 6.5f));

    public override bool Ready(ProjectGame w) => w.Fact("hunt.mill") == "" && w.Fact("hunt.wake") == "none" && w.Fact("hunt.home") == "none" && w.Hour is > 5.5f and < 17.5f && Yokai.Walker.On(w.Hunter.Feet) is { Off: < 12 } on && on.S > 14 && on.S < End - 66;

    internal sealed class Now { public Wake.Guest? Girl; public readonly Kawauso Thief = new(); public bool Caught; public bool Mine, Hers; public int In = 7, Run, Wait, Ticks, Pick = -1, Stuck, Aside, Tries, Laid = -1; public Vector3 Was; public readonly List<Vector3> Lost = []; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); }
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    /// <summary>Whether the hunter has the basket in both arms.</summary>
    public static bool Carries(ProjectGame w) => w.Running is Basket && Of(w).Mine;
    public override void Clear(ProjectGame w) { base.Clear(w); Games.Remove(w); w.Dog.Leave(); }

    private static IEnumerable<Func<bool>> Road(ProjectGame w)
    {
        var n = Of(w); var g = n.Girl = new("suzu", 0, 0, true); var (at, start) = (Rests, Yokai.Walker.On(Rests).S); g.Feet = g.Before = at; g.Look = Yokai.Walker.At(start - 6); g.Ahead = Unit(Flat(g.Look - at)); int t = 0; var nose = Ground.On(at + Scale(g.Ahead, .85f));
        yield return () => Far(w.Hunter.Feet, at) < 22; w.Dog.Visit(nose, at);
        yield return () => Far(w.Hunter.Feet, at) < 5; g.Look = w.Hunter.Feet; w.Speak("“It may have the ends,” she says to the dog. “The middles are promised.”", 270);
        // Whoever goes on without her has gone on without her. She comes later, and nobody says anything about it.
        yield return () => { g.Look = w.Hunter.Feet; return n.Mine || Yokai.Walker.On(w.Hunter.Feet).S > start + 24 || Far(w.Hunter.Feet, at) > 45; };
        if (!n.Mine) { w.Facts["suzu.basket"] = "left"; w.Finish(Verdict.None); yield break; }
        w.Dog.Leave(); g.Hurry = 2.1f; float s = start; bool heard = false;
        // She is quick without it, and waits at the edge of what she can still see.
        yield return () =>
        {
            var on = Yokai.Walker.On(w.Hunter.Feet); float you = on.S; if (Far(g.Feet, w.Hunter.Feet) < 7 || you > s) s = MathF.Min(End - 20, s + 2.6f / 60);
            g.Goal = Yokai.Walker.At(s); if (Far(g.Feet, w.Hunter.Feet) > 8) { g.Goal = null; g.Look = w.Hunter.Feet; }
            return heard |= Far(w.Hunter.Feet, Yokai.MillPond.Middle) < 58 || s > End - 30;
        };
        // The wheel has knocked all the way, and now it stops (Sound does that at 62 metres). She stops too, and is not surprised.
        g.Goal = null; g.Look = Yokai.MillPond.Middle; t = 0; yield return () => ++t > 200; w.Speak("“It sleeps by day,” she says.", 190); t = 0; yield return () => ++t > 190;
        yield return () => { g.Goal = Far(g.Feet, w.Hunter.Feet) > 9 ? null : Beyond; if (g.Goal == null) g.Look = w.Hunter.Feet; return Far(g.Feet, Beyond) < .7f || ++t > 2400; };
        // One of them is not for the pond. She lays it down, and straight, and says nothing, and neither does the game.
        g.Goal = null; g.Look = Mound; g.Hurry = 1; t = 0; yield return () => ++t > 60; g.Sits = true; t = 0; yield return () => ++t > 50; if (n.In > 0) { n.In--; n.Laid = n.Ticks; w.Cue("wood", Mound, .12f); } t = 0; yield return () => ++t > 170; g.Sits = false; g.Hurry = 1.8f;
        t = 0; yield return () => { g.Goal = Far(g.Feet, w.Hunter.Feet) > 9 ? null : Home; if (g.Goal == null) g.Look = w.Hunter.Feet; return Far(g.Feet, Home) < 1 || ++t > 2400; };
        g.Goal = null; yield return () => { g.Look = w.Hunter.Feet; return n.Hers || Far(w.Hunter.Feet, g.Feet) > 40; };
        w.Facts["suzu.basket"] = n.In.ToString(); t = 0; yield return () => ++t > 290; if (w.Fact("otter") is "caught" or "fed") { w.Speak(w.Fact("otter") == "fed" ? "“It has had the ends,” she says to the dog." : "“You should not hold it,” she says. “It has a mother.”", 230); t = 0; yield return () => ++t > 240; } w.Finish(Verdict.None);
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Ticks++; if (n.Girl is not { } g) return; g.Tick(); var h = w.Hunter;
        bool road = n.Mine && Yokai.Walker.On(h.Feet).S < End - 32; if (n.Mine || n.Thief.Shows) n.Thief.Tick(w, road && !n.Caught); if (!n.Mine) return; if (n.Thief.Ends > 2 && w.Fact("otter") == "") w.Facts["otter"] = "fed";
        // It was packed by somebody of eight years. At a run it empties itself.
        n.Run = Far(h.Feet, h.FeetBefore) > 4.6f / 60 ? n.Run + 1 : Math.Max(0, n.Run - 2);
        if (n.Run > 70 && n.In > 1) { n.Run = 0; n.In--; n.Lost.Add(Ground.On(h.Feet - Scale(h.Ahead, .5f) + Scale(Right(h.Ahead), n.In % 2 * .5f - .25f), .02f)); w.Cue("wood", n.Lost[^1], .25f); }
    }

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.Girl is not { } girl) yield break;
        if (!n.Mine && !n.Hers) yield return new("suzu.carry", Stands(girl) + new Vector3(0, .25f, 0), "Carry the basket", g => { Of(g).Mine = true; g.Cue("wood", girl.Feet, .4f); }) { Reach = 2.6f };
        if (!n.Mine) yield break;
        // It gives back a whole one, which is more than it took.
        if (n.Thief.Within(w.Hunter.Feet)) yield return new("suzu.thief", n.Thief.Feet + new Vector3(0, .40f, 0), "Grab it", g => { var m = Of(g); m.Thief.Grab(g); m.Caught = true; m.In = Math.Min(8, m.In + 1); g.Facts["otter"] = "caught"; }) { Reach = 2.6f };
        for (int i = 0; i < n.Lost.Count; i++) { int k = i; yield return new("suzu.lost." + i, n.Lost[i], "Pick it up", g => { var m = Of(g); if (k < m.Lost.Count) { m.Lost.RemoveAt(k); m.In++; g.Cue("wood", g.Hunter.Feet, .2f); } }) { Reach = 2.4f }; }
        if (Far(girl.Feet, Home) < 1.5f) yield return new("suzu.give", girl.Feet + new Vector3(0, 1.0f, 0), "Give it to her", g =>
        {
            var m = Of(g); m.Mine = false; m.Hers = true; g.Cue("wood", girl.Feet, .5f);
            // Six are right: seven, and one that is not talked about.
            if (m.In >= 6) { g.Facts["cucumber"] = "1"; g.Speak("She counts, and gives you one. “You do not go to a pond with empty hands.”", 280); } else g.Speak(m.In == 5 ? "She counts. Then she counts again, and looks back along the road." : "She counts. It does not take long.", 260);
        }) { Reach = 2.6f };
    }

    // ---------------------------------------------------------------- the picture

    private static Vector3 Stands(Wake.Guest g) => Ground.On(Rests + Scale(Right(g.Ahead), .55f));
    // From nothing to eight, with none to three of them eaten at the end.
    private static readonly House[] Baskets = [.. Enumerable.Range(0, 36).Select(what => new House("cucumbers-" + what, (shell, fine, _) =>
    {
        int many = what / 4, ends = what % 4; Things.Basket(shell, .23f, .17f); for (int i = 0; i < many; i++) { int k = i; Things.Put(fine, new((k % 3 - 1) * .085f, .165f + .03f * (k / 3), (k % 2 - .5f) * .06f), .9f * (k % 4 - 1.5f), q => Cucumber.Grow(q, .27f + .02f * (k % 3), k + 1, k >= many - ends ? .13f + .03f * (k % 3) : 0), .35f + .15f * (k % 3 - 1)); }
    }, 1) { Plain = 4 })];
    internal static House[] Shown => [Baskets[0], Baskets[21]];
    private static House Full(Now n) => Baskets[Math.Min(8, n.In) * 4 + Math.Min(3, n.Thief.Ends)];
    private static readonly House One = new("cucumber", (shell, _, _) => Cucumber.Grow(shell, .24f, 3), 1);
    public override void Draw(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); if (n.Girl is not { } g) return; WakePicture.Body(canvas, g, w); var h = w.Hunter;
        if (n.Mine)
        {
            var feet = canvas.Between(h.FeetBefore, h.Feet); float hip = Easing.Smooth(float.Lerp(n.Thief.HipBefore, n.Thief.Hip, canvas.Blend)), step = .012f * MathF.Sin(h.Feet.X * 4 + h.Feet.Z * 4); float turn = MathF.Atan2(h.Ahead.X, h.Ahead.Z);
            Full(n).Draw(canvas, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(feet + Scale(h.Ahead, .50f - .16f * hip) - Scale(Right(h.Ahead), .46f * hip) + new Vector3(0, .93f + step - .16f * hip, 0)));
        }
        else Full(n).Draw(canvas, Matrix4x4.CreateTranslation(n.Hers ? Ground.On(g.Feet + Scale(g.Ahead, .4f)) : Stands(g)));
        foreach (var at in n.Lost) One.Draw(canvas, Matrix4x4.CreateRotationY(at.X * 9) * Matrix4x4.CreateTranslation(at));
        n.Thief.Draw(canvas); if (n.Laid >= 0) One.Draw(canvas, Matrix4x4.CreateRotationY(1.2f) * Matrix4x4.CreateTranslation(Mound + new Vector3(.07f, .20f, .06f)));
    }

    // ---------------------------------------------------------------- the pilot

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Girl is not { } g) return default; if (n.Pick < 0) n.Pick = random.Value() < .25f - skill * .2f ? 1 : 0; bool careless = skill < .5f;
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to, bool run)
        {
            n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 40 : -40; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside);
            return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: run ? Sprint : None));
        }
        PlayerCommand Use_(string id, Vector3 at) => Far(at, h.Feet) > 1.8f ? Walk(at, false) : Look(at, w.Offer?.Id == id && w.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        if (n.Hers) return default;
        // On the way there it looks at what stands beside the road, unless it is in a hurry.
        if (!n.Mine && n.Pick == 0 && n.Tries < 2400 && Yokai.Walker.On(h.Feet) is { S: > 40 and < 100 } && Byway.Next(w, skill is > .5f and < .9f) is { } next) { n.Tries++; return Far(Flat(h.Feet), Flat(next.Stand)) > .7f ? Walk(next.Stand, true) : Look(next.Look, w.Offer?.Id == next.Id && w.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default); }
        if (!n.Mine) { float s = Yokai.Walker.On(h.Feet).S, to = n.Pick == 1 ? End : Yokai.Walker.On(Rests).S; return n.Pick == 0 && Far(h.Feet, Rests) < 8 ? Use_("suzu.carry", Stands(g) + new Vector3(0, .25f, 0)) : Walk(Yokai.Walker.At(s + 3 * Math.Sign(to - s)), true); }
        if (n.Pick == 0 && skill > .6f && n.Thief.Now is Kawauso.Does.Eats or Kawauso.Does.Seen or Kawauso.Does.Held) return Look(n.Thief.Feet + new Vector3(0, .4f, 0), w.Offer?.Id == "suzu.thief" && w.Tick % 12 == 0 ? new(Held: Interact, Pressed: Interact) : default) is var c && n.Thief.Now == Kawauso.Does.Eats ? c with { LookX = c.LookX * 2 } : c; if (Far(g.Feet, Home) < 1.2f) return Use_("suzu.give", g.Feet + new Vector3(0, 1.0f, 0)); return Far(g.Feet, h.Feet) > 3.2f ? Walk(g.Feet, careless) : default;
    }
}
