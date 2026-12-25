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
    private sealed class Now { public int Stand; public Vector3 At, Face; public bool Set, Home; public Kawauso? Lead; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());

    /// <summary>The pond is behind the hunter, and it is dark.</summary>
    public static bool Dark(ProjectGame w) => w.Chapter == Chapter.Free && w.Hour is > 18.4f or < 5.4f && w.Fact("hunt.mill") is "killed" or "bound" or "settled";

    // Where it stands, one after the other: metres along the road and beside it. First between the trunks, last below the window of the inn.
    private static readonly (float S, float Off)[] Stands = [(122, 4.6f), (97, 2.7f), (52, .5f), (19, 3.4f)];
    private const float Leaves = 27;

    /// <summary>Where the last hunter stands tonight, or nothing while it is where it was put.</summary>
    public static (Vector3 At, Vector3 Face)? Crow(ProjectGame w) { if (!Dark(w)) return null; var n = Of(w); return n.Set && !n.Home ? (n.At, n.Face) : null; }
    public static Vector3? LightAt(ProjectGame w) => Of(w).Lead is { Shows: true } l ? l.Feet : null;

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
            else if (n.Stand + 1 < Stands.Length && you < Stands[n.Stand].S - 5) { Put(n.Stand + 1); w.Cue("wood", n.At, .35f); }
        }
        if (n.Lead == null && w.Fact("otter") is "fed" or "even" && w.Fact("otter.led") == "" && you is < 150 and > 60 && w.Rival == null) { n.Lead = new(); n.Lead.Light(Yokai.Walker.At(you - 11), h.Feet); w.Cue("brush", n.Lead.Feet, .5f); }
        if (n.Lead is not { } lead) return;
        if (lead.Now == Kawauso.Does.Leads)
        {
            // It goes ahead, and it does not go past that one alone.
            float s = Yokai.Walker.On(lead.Feet).S, goal = Math.Max(Leaves, you - 8.5f); if (n.Set && !n.Home && w.Fact("sandals") == "1" && s > Stands[n.Stand].S) goal = Math.Max(goal, you > Stands[n.Stand].S + 1 ? Stands[n.Stand].S + 4.5f : goal);
            lead.Lead(w, s - goal > .5f ? Yokai.Walker.At(s - 1.2f) : null, Mix(1.7f, 5.2f, Math.Clamp((s - you + 9) / 5, 0, 1)));
            if (s < Leaves + 1.5f && Far(lead.Feet, h.Feet) < 9) { w.Facts["otter.led"] = $"{lead.Feet.X:0.00},{lead.Feet.Z:0.00}"; w.Cue("wood", lead.Feet, .15f); lead.Go(w); }
        }
        else lead.Tick(w, false);
    }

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
        var h = w.Hunter; var on = Yokai.Walker.On(h.Feet); if (Crow(w) is { } c && Far(c.At, h.Feet) < 9 && Dot(Unit(Flat(c.At - h.Feet)), Unit(Flat(Yokai.Walker.At(on.S - 2) - h.Feet))) > .3f) return Turned(c.At + new Vector3(0, 1.1f, 0), .75);
        return on.S > 14 ? Turned(Yokai.Walker.At(on.S - 5) + new Vector3(0, 1.2f, 0), 1) : default;
        Mantis.Game.PlayerCommand Turned(Vector3 at, double go) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return new(MoveY: go < 1 && Far(at with { Y = 0 }, h.Feet with { Y = 0 }) < 2.6f ? .4 : go, LookX: -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .08, -.05, .05), LookY: Math.Clamp((pitch - h.Pitch) * .08, -.05, .05)); }
    }

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (!Dark(w)) return; Of(w).Lead?.Draw(canvas);
        // It has put its light down where the houses begin.
        if (w.Fact("otter.led") is { Length: > 3 } at) { var p = at.Split(','); Kawauso.Lamp(canvas, Ground.On(new(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), 0, float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture))) + new Vector3(0, .110f, 0)); }
    }
}

/// <summary>Five frogs round the mill pond. When what lives in it comes up, they stop, one after the other, and the last one is the nearest.</summary>
internal static class Frogs
{
    private static readonly ConditionalWeakTable<ProjectGame, int[]> Games = [];
    public static void Tick(ProjectGame w)
    {
        var said = Games.GetValue(w, _ => new int[2]); bool up = w.Fact("hunt.mill") is "dusk"; said[0] = up ? said[0] + 1 : 0; if (w.Hour < 17.2f || w.Fact("hunt.mill") == "fight" || Far(w.Hunter.Feet, Yokai.MillPond.Middle) > 60) return;
        int left = up ? 5 - said[0] / 34 : 5; for (int i = 0; i < left; i++) { int gap = 74 + i * 13; if ((w.Tick + i * 31 + SeededNoise.At(i, w.Tick / 400, 5) * 40) % gap < 1) w.Cue("frog", Spot(i), .55f + .1f * (i % 3)); }
    }
    private static Vector3 Spot(int i) { float a = 1.15f + (4 - i) * 1.15f; return Yokai.MillPond.Middle + Scale(new Vector3(MathF.Sin(a), 0, MathF.Cos(a)), Yokai.MillPond.Wide + .3f + 2 * (4 - i) * .5f); }
}
