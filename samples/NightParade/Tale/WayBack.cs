using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The road from the pond to the town in the dark. What one did on it by day is there again: who kept the sandals meets their owner, always a little further on and
/// a little nearer to the road. Who fed the otter has somebody ahead with a light. And the water has been at the stone.
/// </summary>
internal static class WayBack
{
    private sealed class Now { public int Stand; public Vector3 At, Face; public bool Set, Home, Trapped; public Kawauso? Lead; public int Leg, Point, Lost, Wait, Calls; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); }
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());

    /// <summary>The pond is behind the hunter, and it is dark.</summary>
    public static bool Dark(ProjectGame w) => w.Chapter == Chapter.Free && w.Hour is > 18.4f or < 5.4f && w.Fact("hunt.mill") is "killed" or "bound" or "settled";

    // Where it stands, one after the other: metres along the road and beside it. First between the trunks, last below the window of the inn.
    private static readonly (float S, float Off)[] Stands = [(122, 4.6f), (97, 2.7f), (52, .5f), (19, 3.4f)];
    private const float Leaves = 27;

    /// <summary>Where the last hunter stands tonight, or nothing while it is where it was put.</summary>
    public static (Vector3 At, Vector3 Face)? Crow(ProjectGame w) { if (!Dark(w)) return null; var n = Of(w); return n.Set && !n.Home ? (n.At, n.Face) : null; }
    public static Kawauso? Leader(ProjectGame w) => Of(w).Lead;
    public static Vector3? LightAt(ProjectGame w) => Of(w).Lead is { Shows: true } l ? l.Feet : null;

    /// <summary>Somewhere in the town a mother counts her children. Whether she sees a light out there depends on whether there is one.</summary>
    public const string Lit = "“Kichi! Come in, and bring that light with you!”", Unlit = "“Kichi! Come in! Who is still out there?”";
    /// <summary>From the town, as near as it takes to understand it.</summary>
    public static Vector3? Caller(ProjectGame w, string text) => text is Lit or Unlit ? w.Hunter.Eyes + Scale(Unit(Flat(Wake.On(14, 0) - w.Hunter.Eyes)), 16) + new Vector3(0, 1, 0) : null;

    public static void Tick(ProjectGame w)
    {
        if (!Dark(w)) { if (Games.TryGetValue(w, out _)) Games.Remove(w); return; }
        var n = Of(w); var h = w.Hunter; float you = Yokai.Walker.On(h.Feet).S; bool Sees(Vector3 p) => Dot(Unit(Flat(p - h.Feet)), h.Ahead) > .15f && Far(p, h.Feet) < 60;
        void Put(int stand) { n.Stand = stand; var (s, off) = Stands[stand]; var on = Unit(Flat(Yokai.Walker.At(s + 1) - Yokai.Walker.At(s - 1))); var road = Yokai.Walker.At(s); n.At = Ground.On(road + Scale(Right(on), off)); n.Face = Unit(Flat(Yokai.Walker.At(s + 7) - n.At)); n.Set = true; }
        if (!n.Set && !n.Home) { int first = Array.FindIndex(Stands, p => p.S < you - 14); if (w.Fact("sandals") == "1" && first >= 0) Put(first); else n.Home = w.Fact("sandals") == "back"; }
        // It never moves while anybody looks. One hears only that bamboo is set down somewhere ahead.
        else if (n.Set && !n.Home && !Sees(n.At))
        {
            if (w.Fact("sandals") == "back") n.Home = Far(n.At, h.Feet) > 7;
            else if (n.Stand + 1 < Stands.Length && you < Stands[n.Stand].S - 5 && Yokai.Walker.On(h.Feet).Off < 6) { Put(n.Stand + 1); w.Cue("wood", n.At, .35f); }
        }
        if (n.Lead == null && w.Fact("otter") is "fed" or "even" && w.Fact("otter.led") == "" && you is < 150 and > 60 && w.Rival == null) { n.Lead = new(); n.Lead.Light(Yokai.Walker.At(you - 11), h.Feet); w.Cue("brush", n.Lead.Feet, .5f); }
        // Some steps after the scroll has been rolled up, while the pond is still behind you.
        if (w.Fact("evening.call") == "" && w.Fact("under.at") == "" && w.Fresh == "" && !w.Reading && w.Rival == null && you > 40 && w.LineTicks == 0 && w.VoiceTicks == 0 && ++n.Calls > 420) { w.Facts["evening.call"] = "1"; w.Speak(w.Fact("otter") is "fed" or "even" ? Lit : Unlit, 260); }
        if (n.Lead is not { } lead) return;
        if (lead.Now == Kawauso.Does.Leads && n.Leg < 4 && Aside(w, n, lead, you)) return;
        if (lead.Now == Kawauso.Does.Leads)
        {
            // It goes ahead, and it does not go past that one alone.
            float s = Yokai.Walker.On(lead.Feet).S, goal = Math.Max(Leaves, you - 8.5f); if (n.Set && !n.Home && w.Fact("sandals") == "1" && s > Stands[n.Stand].S) goal = Math.Max(goal, you > Stands[n.Stand].S + 1 ? Stands[n.Stand].S + 4.5f : goal);
            if (n.Wait > 0)
            {
                // Where the houses begin it puts its light down for you.
                lead.Stand(h.Feet, OtterAct.Sets, n.Wait++); if (n.Wait == OtterMotion.Down + 1) { w.Facts["otter.led"] = lead.Place(); w.Cue("wood", lead.Feet, .15f); } if (n.Wait > OtterMotion.Done) lead.Go(w); return;
            }
            lead.Lead(w, s - goal > .5f ? Yokai.Walker.At(s - 1.2f) : null, Mix(1.7f, 5.2f, Math.Clamp((s - you + 9) / 5, 0, 1)));
            if (n.Wait == 0 && s < Leaves + 1.5f && Far(lead.Feet, h.Feet) < 9) n.Wait = 1;
        }
        else lead.Tick(w, false);
    }

    /// <summary>
    /// Before the second place where that one stands it leaves the road, and goes over the dike to the bed. It waits for whoever follows. Who stays on the road has it back
    /// there before long. What it does at the bed depends on what became of the one who tended it.
    /// </summary>
    private static bool Aside(ProjectGame w, Now n, Kawauso lead, float you)
    {
        var way = Bed.Way.Value; var h = w.Hunter; float far = Far(lead.Feet, h.Feet); void Leg(int to) => (n.Leg, n.Lost, n.Wait) = (to, 0, 0);
        switch (n.Leg)
        {
            case 0: if (Yokai.Walker.On(lead.Feet).S > 105.5f) return false; Leg(1); n.Point = 1; return true;
            case 1:
                // Gone on along the road, or standing there: it gives up and comes after.
                bool stays = Yokai.Walker.On(h.Feet) is { Off: < 5 } on && (on.S < 97 || far > 13); n.Lost = stays ? n.Lost + 1 : 0; if (n.Lost > 420 || stays && you < 88) { Leg(3); n.Point = Math.Min(n.Point, way.Length - 1); return true; }
                if (n.Point > Trap.Point && !n.Trapped) { if (Trap.Of(w).Tick(w, lead)) return true; n.Trapped = true; }
                if (Far(lead.Feet, way[n.Point]) < .5f && ++n.Point >= way.Length) { Leg(2); w.Facts["otter.bed"] = "1"; return true; }
                lead.Lead(w, far > 8.5f ? null : way[n.Point], Mix(3.4f, 2.1f, Math.Clamp((far - 3) / 4, 0, 1))); return true;
            case 2:
                if (n.Wait == 125) w.Hush();
                bool near = Far(h.Feet, way[^1]) < 6; if (near || n.Wait > 0) n.Wait++; else if (++n.Lost > 1200) { Leg(3); n.Point = way.Length - 1; return true; }
                string end = w.Fact("hunt.mill"); int sets = n.Wait - 92, bows = n.Wait - 130;
                lead.Stand(n.Wait < 90 || end == "killed" ? Bed.At.Value : h.Feet, end == "killed" && sets > 0 ? OtterAct.Sets : end == "bound" && bows is > 0 and < 200 ? OtterAct.Bows : OtterAct.Leads, end == "killed" ? sets : bows);
                if (end == "killed") { if (sets == OtterMotion.Down) { w.Facts["otter.dark"] = lead.Place(); w.Cue("wood", lead.Feet, .12f); } if (n.Wait == Out) w.Cue("breath", lead.Feet, .25f); if (n.Wait == 250) { w.Facts["otter.led"] = "dark"; n.Leg = 9; lead.Go(w); } return true; }
                if (n.Wait > 380) { Leg(3); n.Point = way.Length - 1; } return true;
            case 3:
                if (Far(lead.Feet, way[n.Point]) < .5f && --n.Point < 0) { Leg(4); return false; }
                lead.Lead(w, far > 9 && Far(h.Feet, way[0]) > 14 ? null : way[Math.Max(0, n.Point)], far > 12 ? 5 : Mix(3.4f, 2.1f, Math.Clamp((far - 3) / 4, 0, 1))); return true;
        }
        return false;
    }
    /// <summary>Where somebody goes who follows the light, while it is off the road.</summary>
    public static Vector3? Follow(ProjectGame w) => Dark(w) && Of(w) is { Leg: > 0 and < 4, Lead: { Shows: true } l } && Far(l.Feet, w.Hunter.Feet) > 2.6f ? l.Feet : null;
    public static bool Shown(ProjectGame w) => Dark(w) && Of(w) is { Leg: 2, Wait: > 0 };

    /// <summary>What a curious player still has to do on the way back.</summary>
    public static (string Id, Vector3 Stand, Vector3 Look)? Next(ProjectGame w, bool gives)
    {
        if (!Dark(w)) return null; var h = w.Hunter;
        if (gives && w.Fact("sandals") == "1" && Of(w) is { Set: true, Home: false } n && Far(n.At, h.Feet) < 14) return ("road.barefoot", n.At + Scale(n.Face, 1.2f), n.At + new Vector3(0, .42f, 0));
        return w.Fact("stone.wet") == "" && Far(Byway.Post, h.Feet) < 12 ? ("road.wetstone", Byway.Post + Scale(Unit(Flat(Yokai.Walker.At(78) - Byway.Post)), 1.2f), Byway.Post + new Vector3(0, .75f, 0)) : null;
    }

    /// <summary>For pictures: somebody who walks home along the road and looks at who stands there.</summary>
    public static Mantis.Game.PlayerCommand Guide(ProjectGame w)
    {
        var h = w.Hunter; var on = Yokai.Walker.On(h.Feet);
        if (Trap.Next(w, w.Fact("hunt.mill") != "settled", w.Fact("hunt.mill") == "bound") is { } eel) return Turned(Far(h.Feet, eel.Stand) > .7f ? eel.Stand + new Vector3(0, .6f, 0) : eel.Look, Far(h.Feet, eel.Stand) > .7f ? .5 : 0) with { Pressed = eel.Now && w.Offer?.Id == eel.Id && w.Tick % 12 == 0 ? Mantis.Game.PlayerButtons.Interact : default };
        if (Trap.Of(w).Shown && LightAt(w) is { } eats) return Turned(eats + new Vector3(0, .4f, 0), 0);
        if (Shown(w)) return Turned(Bed.At.Value + new Vector3(0, .35f, 0), Far(h.Feet, Bed.At.Value) > 3 ? .5 : 0); if (Follow(w) is { } light) return Turned(light + new Vector3(0, .9f, 0), Far(light, h.Feet) > 4 ? 1 : 0); if (on.Off > 4) return Turned(Yokai.Walker.At(on.S) + new Vector3(0, 1, 0), 1);
        if (Crow(w) is { } c && Far(c.At, h.Feet) < 9 && Dot(Unit(Flat(c.At - h.Feet)), Unit(Flat(Yokai.Walker.At(on.S - 2) - h.Feet))) > .3f) return Turned(c.At + new Vector3(0, 1.1f, 0), .75);
        return on.S > 14 ? Turned(Yokai.Walker.At(on.S - 5) + new Vector3(0, 1.2f, 0), 1) : default;
        Mantis.Game.PlayerCommand Turned(Vector3 at, double go) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return new(MoveY: go < 1 && Far(at with { Y = 0 }, h.Feet with { Y = 0 }) < 2.6f ? .4 : go, LookX: -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .08, -.05, .05), LookY: Math.Clamp((pitch - h.Pitch) * .08, -.05, .05)); }
    }

    /// <summary>When the light at the bed goes out.</summary>
    private const int Out = 232;
    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (w.Chapter == Chapter.Free) { Bed.Draw(canvas); Trap.Draw(w, canvas); } if (w.Fact("otter.dark") is { Length: > 0 } dark) Kawauso.Left(canvas, dark, Dark(w) && Of(w) is { Leg: 2, Wait: < Out }); if (!Dark(w)) return; Of(w).Lead?.Draw(canvas);
        // It has put its light down where the houses begin.
        if (w.Fact("otter.led") is { } led && led.Contains(',')) Kawauso.Left(canvas, led, true);
    }
}

/// <summary>Five frogs round the mill pond. When what lives in it comes up, they stop, one after the other, and the last one is the nearest.</summary>
internal static class Frogs
{
    private static readonly ConditionalWeakTable<ProjectGame, int[]> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); }
    public static void Tick(ProjectGame w)
    {
        var said = Games.GetValue(w, _ => new int[2]); bool up = w.Fact("hunt.mill") is "dusk"; said[0] = up ? said[0] + 1 : 0; if (w.Hour < 17.2f || w.Fact("hunt.mill") == "fight" || Far(w.Hunter.Feet, Yokai.MillPond.Middle) > 60) return;
        int left = up ? 5 - said[0] / 34 : 5; for (int i = 0; i < left; i++) { int gap = 74 + i * 13; if ((w.Tick + i * 31 + SeededNoise.At(i, w.Tick / 400, 5) * 40) % gap < 1) w.Cue("frog", Spot(i), .55f + .1f * (i % 3)); }
    }
    private static Vector3 Spot(int i) { float a = 1.15f + (4 - i) * 1.15f; return Yokai.MillPond.Middle + Scale(new Vector3(MathF.Sin(a), 0, MathF.Cos(a)), Yokai.MillPond.Wide + .3f + 2 * (4 - i) * .5f); }
}
