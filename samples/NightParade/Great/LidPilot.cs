using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Blade;
using MantisProject.Coast;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>How a tested player fights in the drowned temple.</summary>
internal static class LidPilot
{
    /// <summary>0 calls the water and waits beside a voice, 1 walks up to it and cuts, 2 never strikes the drum and only stands still, 3 runs.</summary>
    internal static int Mind;

    public static PlayerCommand Guide(ProjectGame w, TheLid.Now n, SeededRandom random, float skill)
    {
        var h = w.Hunter; if (n.It is not { } it) return default; if (n.Wait > 0) n.Wait--; int late = (int)(26 * (1 - skill)); float far = Far(it.Nose, h.Feet);
        PlayerCommand Look(Vector3 at, PlayerCommand c, double share = .18) { double most = .055 + .09 * skill; var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * share, -most, most), LookY = Math.Clamp((pitch - h.Pitch) * share, -.12, .12) }; }
        Vector3 Round(Vector3 to)
        {
            // Whoever has got behind the hall goes round it, because its back is a wall.
            var l = Sunken.In(h.Feet); if (l.Z < -4.6f && (l.Z < -5.4f || MathF.Abs(l.X) > 6.4f) && Sunken.In(to).Z > -5.5f) { float s = l.X < 0 ? -7.6f : 7.6f; to = MathF.Abs(l.X) < 7.2f ? Sunken.On(s, 0, MathF.Min(-6.6f, l.Z)) : Sunken.On(s, 0, -3.6f); }
            var way = Unit(Flat(to - h.Feet)); foreach (int x in (int[])[-6, -2, 2, 6]) foreach (float z in (float[])[-5.1f, 0, 5.1f]) { if (z == 0 && Math.Abs(x) < 6) continue; var o = Flat(Sunken.On(x, 0, z) - h.Feet); float b = Dot(o, way), off = Dot(o, Right(way)); if (b > 0 && b < 1.6f && MathF.Abs(off) < .62f) way = Unit(way + Scale(Right(way), off > 0 ? -.9f : .9f)); }
            // Nor through it.
            for (int i = 1; i < (it.Mood == Deep.Stops ? 5 : 9); i++) { var o = Flat(Mix(it.Body[i].A, it.Body[i].B, .5f) - h.Feet); float b = Dot(o, way), off = Dot(o, Right(way)); if (b > -.2f && b < 2.0f && MathF.Abs(off) < 1.15f && Far(to, h.Feet) > 1.4f) way = Unit(way + Scale(Right(way), off > 0 ? -1.2f : 1.2f)); } return way;
        }
        PlayerCommand Drift(Vector3 to, Vector3 eye, PlayerButtons how = None) { var way = Scale(Round(to), .98f); return Look(eye, new(MoveX: Dot(way, Right(h.Ahead)), MoveY: Dot(way, h.Ahead), Held: how)); }
        PlayerCommand Uses(string id, Vector3 at, PlayerButtons how = None) => Far(at, h.Feet) > 1.35f && !(id == "lid.sit" && w.Offer?.Id == id) /* One may already reach the place from the other side of a robe. */ ? Drift(at, at, how) : Look(at, w.Offer?.Id == id && w.Tick % 8 == 0 ? new(Held: Interact | how, Pressed: Interact) : new(Held: how), .3);
        PlayerCommand Strike(Vector3 at) => h.Act == Act.Ready || h.Act == Act.Recover && h.Ticks == 4 ? Look(at, new(MoveX: n.Cuts++ % 2 == 0 ? .5 : -.5, Held: Fire, Pressed: Fire), .3) : Look(at, default, .3);
        PlayerCommand Aside(Vector3 from) { var way = Unit(Flat(h.Feet - from)); var side = Right(it.Ahead); if (Dot(side, way) < 0) side = Scale(side, -1); way = Scale(Unit(side + Scale(way, .5f)), .98f); return Look(it.Head, new(MoveX: Dot(way, Right(h.Ahead)), MoveY: Dot(way, h.Ahead), Held: Jump, Pressed: n.Wait == 0 ? Jump : None)); }
        var drum = Sunken.On(Sunken.Drum.X, Sunken.Floor + .25f, Sunken.Drum.Z); if (it.Mood is Deep.Falls or Deep.Turns or Deep.Home) return Look(it.Heart, default, .06); if (it.Mood == Deep.Rises) return Look(it.Head + new Vector3(0, .6f, 0), default, .06);
        if (it.Mood == Deep.Stops)
        {
            if (n.Wish == Verdict.None) n.Wish = (Verdict)(1 + (int)(random.Value() * 2.999f)); if (it.Ticks < 100) return Look(it.Heart, default, .06); if (n.Sits) return Look(drum, n.Beat == 82 + late ? new(Held: Interact, Pressed: Interact) : default, .1); if (n.Wish == Verdict.Settled && it.Ticks % 900 > 600 && Far(h.Feet, Sunken.On(Sunken.Seat.X, 0, Sunken.Seat.Z)) > 1.6f) { var by = Sunken.On(it.Ticks / 900 % 2 == 0 ? 4.4f : -4.4f, Sunken.Floor, it.Ticks % 900 > 760 ? -4.0f : 1.5f); return Drift(by, by); } /* Straight on lies the bell, or it. So round one side, and next time round the other. */ if (n.Wish == Verdict.Settled) return Uses("lid.sit", Sunken.On(Sunken.Seat.X, Sunken.Floor + .2f, Sunken.Seat.Z)); if (Far(it.Heart, h.Feet) > (n.Wish == Verdict.Bound ? 3.6f : 2.1f)) return Drift(it.Heart, it.Heart); return n.Wish == Verdict.Bound ? Look(it.Heart, new(Held: Reload)) : Strike(it.Heart);
        }
        // Without the bell its bite can be turned, and whoever leaps aside is heard and bitten again.
        if (it.CanTurn && it.Soon is >= 0 and var bites && far < 4.2f && skill > .5f) { if (bites == 9 + late / 6) n.Guards = random.Value() < .35f + .6f * skill; return Look(it.Head, bites < 9 + late / 6 && n.Guards ? new(Held: Aim) : default); }
        // It draws back its head: whoever has watched it steps aside at the last moment.
        if (it.Mood == Deep.Draws && far < 4.2f) { int most = n.Level > Sunken.Floor + .45f ? Hanzaki.Quick : Hanzaki.Draws_; if (it.Ticks >= most - 6 + late / 3 && random.Value() < .25f + skill) return Aside(it.Feet); return Look(it.Head, default); }
        if (it.Stuck) { float d = Far(it.Heart, h.Feet); if (it.Ticks > Hanzaki.Blow + 6 + late && d < 1.9f) return Strike(it.Heart); if (d < 3.6f && it.Ticks < Hanzaki.After - 24) return Drift(it.Heart + Scale(Right(it.Ahead), Dot(Flat(h.Feet - it.Heart), Right(it.Ahead)) > 0 ? 1.3f : -1.3f), it.Heart); }
        if (it.Mood == Deep.Snaps && it.Ticks < 5 && far < 2.6f && random.Value() < skill * .5f) return Aside(it.Feet); if (it.Mood == Deep.Rolls && it.Ticks > 10 + late && Far(it.Middle, h.Feet) < 3.4f) return Drift(h.Feet + Scale(Unit(Flat(h.Feet - it.Middle)), 3), it.Middle, Sprint);
        if (it.Wave >= 0 && Mind != 3) { float left = Far(h.Feet, it.WaveFrom) - it.Wave; if (left is > -.6f and < 2.2f && skill > .3f) return Look(it.Head, new(Held: Crouch)); }
        if (it.Mood == Deep.Waits) { if (it.Ticks < 60 + late * 3) return Look(Hanzaki.Hole, default, .06); var l = Sunken.In(h.Feet); var dry = Sunken.On(l.X > 0 ? 4.3f : -4.6f, Sunken.Floor, .1f); if (skill < .4f && n.Plan % 2 == 0) return Look(it.LaneFrom, default, .05); return Far(dry, h.Feet) > .4f ? Drift(dry, it.LaneFrom + new Vector3(0, 1, 0)) : Look(it.LaneFrom + new Vector3(0, 1, 0), default, .06); }
        if (it.Mood == Deep.Bursts) return Look(it.Head, default); if (it.Mood == Deep.Reels) return far < 2.3f ? Strike(it.Heart) : Drift(it.Heart, it.Heart, far > 4 ? Sprint : None);
        if (Mind == 3) { var l = Sunken.In(h.Feet); var spot = Sunken.On(4.2f * SinCos(w.Tick * .004).Sin, 0, 3.6f * SinCos(w.Tick * .004).Cos); return Drift(spot, spot + new Vector3(0, 1, 0), Sprint); }
        if (Mind == 1) { var part = Mix(it.Body[4].A, it.Body[4].B, .5f); return Far(part, h.Feet) > 1.75f ? Drift(part, part) : Strike(part); }
        // The throat is up. Whoever stands close goes in low and cuts.
        if (it.Open) { var throat = it.Heart; float d = Far(throat, h.Feet); if (d < 1.75f && it.Ticks > Hanzaki.Lifts + late) return Strike(throat); if (d < 5) { var by = throat + Scale(Right(it.Ahead), Dot(Flat(h.Feet - throat), Right(it.Ahead)) > 0 ? 1.35f : -1.35f); return Drift(by, throat, d > 2.6f && skill < .4f ? None : Crouch); } }
        if (Mind == 2) return Look(it.Head, default, .05);
        int want = skill > .5f ? 6 : 4; bool enough = n.Voices >= want || n.Called > .75f; float toDrum = Far(drum, it.Nose);
        if (!enough && n.Called < .8f && (toDrum > 3.4f || Far(drum, h.Feet) < 1.6f && toDrum > 2.7f + 2 * (1 - skill))) { if (Far(drum, h.Feet) > 1.25f && w.Offer?.Id != "lid.drum") return Drift(drum + new Vector3(0, 0, 0), drum, it.Since < 60 || Far(h.Feet, it.Nose) < 6 ? Crouch : None); return Look(drum, n.Struck > 44 + (int)(random.Value() * 20 * (1 - skill)) && w.Offer?.Id == "lid.drum" ? new(Held: Interact, Pressed: Interact) : default, .3); }
        // Away from the drum, low, and beside the voice that it will go to.
        int next = it.Voice; if (next == 0) { float least = 99; for (int i = 1; i < Sunken.Voices; i++) if (n.Full[i] > .5f && !n.Dull(i)) { var k = Sunken.Kneels(i).At; float d = Far(Sunken.On(k.X, 0, k.Z), it.Nose); if (d < least) (next, least) = (i, d); } }
        if (next == 0) { if (far < 3.2f && it.Mood is Deep.Listens or Deep.Comes) return Drift(h.Feet + Scale(Unit(Flat(h.Feet - it.Nose)), 2) + Scale(Right(it.Ahead), 1), it.Head, Crouch); return Look(it.Head, default, .06); }
        var at = Sunken.Kneels(next).At; var robe = Sunken.On(at.X, Sunken.Floor, at.Z); var come = Unit(Flat(robe - it.Nose)); var beside = robe - Scale(come, 1.9f); var side_ = Right(come); if (Dot(Flat(h.Feet - beside), side_) < 0) side_ = Scale(side_, -1); var spot_ = beside + Scale(side_, 2.0f); if (Far(spot_, h.Feet) > .7f) return Drift(spot_, it.Head, far < 5 || skill > .5f ? Crouch : None); return Look(it.Head, new(Held: far < 3 ? Crouch : None), .1);
    }
}
