using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Blade;
using MantisProject.Pass;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>How a tested player fights in the hall of roots.</summary>
internal static class PromisePilot
{
    /// <summary>0 looks away from the longest root and steps aside at the end, 1 cuts everything as soon as it can, 2 strikes only at her, 3 stares at whatever is nearest.</summary>
    internal static int Mind;

    public static PlayerCommand Guide(ProjectGame w, Promise.Now n, SeededRandom random, float skill)
    {
        var h = w.Hunter; if (n.It is not { } it) return default; if (n.Wait > 0 && it.Mood != Care.Lies) n.Wait--; float far = Far(it.Feet, h.Feet);
        PlayerCommand Look(Vector3 at, PlayerCommand c, double share = .20) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * share, -.16, .16), LookY = Math.Clamp((pitch - h.Pitch) * share, -.12, .12) }; }
        PlayerCommand Drift(Vector3 to, Vector3 eye, bool run = false) { var way = Unit(Flat(to - h.Feet)); var o = h.Feet - Roots.Middle; /* never into the grave */ var e = new Vector3(o.X / 1.7f, 0, o.Z / 2.5f); if (Length(e) < 1.12f && Dot(way, Unit(Flat(o))) < .2f) { var side = Right(Unit(new Vector3(o.X / 2.9f, 0, o.Z / 6.2f))); if (Dot(side, way) < 0) side = Scale(side, -1); way = Unit(side + Scale(Unit(Flat(o)), .35f)); } way = Scale(way, .98f); return Look(eye, new(MoveX: Dot(way, Right(h.Ahead)), MoveY: Dot(way, h.Ahead), Held: run ? Sprint : None)); }
        PlayerCommand Uses(string id, Vector3 at) => Far(at, h.Feet) > 1.7f ? Drift(at, at) : Look(at, w.Offer?.Id == id && w.Tick % 10 == 0 ? new(Held: Interact, Pressed: Interact) : default, .3);
        PlayerCommand Strike(Vector3 at) => h.Act == Act.Ready || h.Act == Act.Recover && h.Ticks == 4 ? Look(at, new(MoveX: n.Cuts++ % 2 == 0 ? .5 : -.5, Held: Fire, Pressed: Fire), .3) : Look(at, default, .3);
        if (it.Mood is Care.Sleeps or Care.Falls) return Look(it.Head, default, .06);
        if (it.Mood == Care.Lies) return it.Ticks < 110 ? Look(Roots.Grave, default, .08) : Uses("promise.earth", Roots.Grave + new Vector3(-1.75f, .2f, 0));
        if (it.Mood == Care.Stops)
        {
            if (n.Wish == Verdict.None) n.Wish = (Verdict)(1 + (int)(random.Value() * 2.999f)); if (it.Ticks < 100) return Look(it.Heart, default, .06);
            if (n.Wish == Verdict.Settled) return w.Fact("roots.took") != "" && w.Fact("roots.paid") == "" && n.Plan++ > 200 ? Uses("promise.pay", Roots.Spade_ + new Vector3(0, -.45f, 0)) : Uses("promise.spade", Roots.Spade_); var by = it.Feet + new Vector3(1.5f, 0, -.4f); if (far > 2.0f) return Drift(by, it.Heart); return n.Wish == Verdict.Bound ? Look(it.Heart, new(Held: Reload)) : Strike(it.Heart);
        }
        // Where to stand: in the south of the grave while she is in the wall, and later out of her way.
        bool late = it.Late; var stand = Roots.Bed(late && Mind == 0 && skill > .4f ? 3.6f : 1.9f, late ? .8f : 3.4f); if (Mind == 2) { if (far > 1.8f) return Drift(it.Feet + new Vector3(0, 0, 1), it.Heart); return Strike(it.Heart); }
        // Of what has come near one cuts the nearest, as late as one dares. A weak player notices it late.
        var live = it.Roots_.Where(r => r.Alive).ToArray(); var close = live.OrderBy(r => Far(r.Tip, h.Feet)).FirstOrDefault(); float dares = Mind == 1 ? 9 : 2.0f + .9f * (1 - skill); int late_ = (int)(26 * (1 - skill));
        if (close is { Mood: Creeps.Holds }) return close.Ticks < 12 + late_ ? default : Strike(close.Line[^Math.Min(2, close.Line.Count)]);
        if (it.Mood == Care.Sweeps && it.Ticks > 22 + late_ && far < 2.8f) return Drift(h.Feet + Unit(Flat(h.Feet - it.Feet)), it.Heart, true); if (it.Mood == Care.Reels && far < 2.4f && skill > .5f) return Strike(it.Heart);
        if (Mind == 1 && live.Length > 0) { var r = live.OrderBy(r => Far(r.Line[0], h.Feet)).First(); var root = Roots.Middle + Scale(r.Line[0] - Roots.Middle, .80f); return r.Meets() >= 0 ? Strike(r.Tip) : Drift(root, r.Tip, true); }
        if (close != null && Far(close.Tip, h.Feet) < dares && (close.Long > 3 || close.Mood == Creeps.Rises || Far(close.Tip, h.Feet) < 1.2f)) { n.Dodge++; if (n.Dodge > late_) return close.Meets() >= 0 && Dot(Unit(Flat(close.Tip - h.Feet)), h.Ahead) > .5f || Far(close.Tip, h.Feet) < .5f ? Strike(close.Tip) : Far(close.Tip, h.Feet) > 1.6f ? Drift(close.Tip, close.Tip) : Look(close.Tip, default, .35); return default; }
        n.Dodge = 0; if (Far(stand, h.Feet) > .6f) return Drift(stand, stand + Unit(Flat(stand - h.Feet)) + new Vector3(0, 1.2f, 0), Mind == 0 && late && skill > .7f); if (Mind == 3) return close != null ? Look(close.Tip, default) : default;
        // Look where nothing grows: away from the longest one, and see what else there is.
        var longest = live.OrderByDescending(r => r.Long).FirstOrDefault(); if (longest == null) return Look(it.Heart, default, .08); var away = Unit(Flat(h.Feet - longest.Tip)); return Look(h.Eyes + Scale(away, 3) + new Vector3(0, -.4f, 0), default, .12);
    }
}
