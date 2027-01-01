using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Blade;
using MantisProject.Pass;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>How a tested player fights the lord.</summary>
internal static class LordPilot
{
    /// <summary>0 lets him walk into his strokes, 1 only strikes, 2 only lights fires, 3 parries as well.</summary>
    internal static int Mind;

    public static PlayerCommand Guide(ProjectGame w, Enough.Now n, SeededRandom random, float skill)
    {
        var h = w.Hunter; if (n.It is not { } it) return default; if (n.Wait > 0 && it.Mood != Order.Sits) n.Wait--; float far = Far(it.Feet, h.Feet);
        PlayerCommand Press(PlayerButtons b, int wait = 24) { n.Wait = wait; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c, double share = .18) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * share, -.14, .14), LookY = Math.Clamp((pitch - h.Pitch) * share, -.12, .12) }; }
        PlayerCommand Drift(Vector3 to, Vector3 eye, bool run = false) { var way = Scale(Unit(Flat(to - h.Feet)), .98f); return Look(eye, new(MoveX: Dot(way, Right(h.Ahead)), MoveY: Dot(way, h.Ahead), Held: run ? Sprint : None)); }
        // A post in the way: a few steps to the side, and then to the other one.
        PlayerCommand Past(PlayerCommand c) { if (w.Tick % 30 == 0) { n.Round = Far(n.Was, h.Feet) < .2f ? n.Round + 40 : Math.Max(0, n.Round - 30); n.Was = h.Feet; } return n.Round < 80 ? c : c with { MoveX = n.Round / 400 % 2 == 0 ? .95f : -.95f, MoveY = .25f }; }
        // He kneels in the way: round him by the middle of the hall, never between him and a post.
        Vector3 Round(Vector3 goal)
        {
            var way = Unit(Flat(goal - h.Feet)); var out_ = Flat(h.Feet - it.Feet); float along = -Dot(out_, way); if (along < 0 || along > Far(goal, h.Feet) || Length(out_ + Scale(way, along)) > 1.9f) return goal;
            var turn = Scale(Right(Unit(out_)), Flat(it.Feet - Castle.Hall).X > 0 ? -1 : 1); return h.Feet + Scale(Unit(turn + Scale(Unit(out_), Math.Clamp(2.1f - far, -.5f, .5f))), 1.5f);
        }
        PlayerCommand Swing(float reach = 1.95f) { if (far > reach) return Drift(it.Feet, it.Heart, far > 3); if (h.Act == Act.Ready || h.Act == Act.Recover && h.Ticks == 4) { n.Cuts++; return Look(it.Heart, new(MoveX: n.Cuts % 2 == 0 ? .5 : -.5, Held: Fire, Pressed: Fire), .25); } return Look(it.Heart, default, .25); }
        PlayerCommand Light(int most)
        {
            var fires = w.Fact("castle.fires"); int next = Enumerable.Range(0, 6).Where(i => !fires.Contains((char)('a' + i))).OrderBy(i => Far(Castle.Hall + Castle.Basins[i], h.Feet)).FirstOrDefault(-1); if (next < 0 || fires.Length >= most) return Look(it.Heart, default);
            var at = Castle.Hall + Castle.Basins[next] + new Vector3(0, 1.1f, 0); var o = h.Feet - Castle.Hall; var b = at - Castle.Hall; if (Far(at, h.Feet) > 1.45f && MathF.Abs(o.Z - b.Z) > 1.2f && (MathF.Abs(o.X) > 5.2f || MathF.Sign(o.X) != MathF.Sign(b.X))) { var lane = MathF.Abs(o.X) > 5.2f ? Castle.Hall + new Vector3(4.6f * MathF.Sign(o.X), 0, o.Z) : Castle.Hall + new Vector3(4.6f * MathF.Sign(b.X), 0, b.Z); return Drift(lane, lane, true); } return Far(at, h.Feet) > 1.45f ? Drift(at, at, true) : Look(at, w.Offer?.Id == "castle.basin" + next && w.Tick % 8 == 0 ? new(Held: Interact, Pressed: Interact) : default, .3);
        }
        // In by the door first, and only then to one of the sides.
        if (h.Feet.Z - Castle.Hall.Z > 18) { var into = Castle.Hall + new Vector3(h.Feet.Z - Castle.Hall.Z > 20.6f ? .1f : 0, 0, 16.5f); return Drift(into, into + new Vector3(0, 1.5f, 0)); }
        if (it.Mood == Order.Sits) return Light(2); if (it.Mood is Order.Rises or Order.Falls or Order.Remembers) return Look(it.Head, default, .06);
        if (it.Mood == Order.Kneels)
        {
            if (n.Wish == Verdict.None) n.Wish = w.Wishes(random); if (it.Ticks < 120) return Look(it.Heart, default, .06);
            if (n.Wish == Verdict.Settled && w.Fact("castle.letter") == "") { var letter = Castle.Hall + new Vector3(1.72f, .62f, -11.9f); return Far(letter, h.Feet) > 1.5f ? Past(Drift(Round(letter), letter)) : Look(letter, w.Offer?.Id == "castle.letter" && w.Tick % 8 == 0 ? new(Held: Interact, Pressed: Interact) : default, .3); }
            if (far > 2.0f) return Past(Drift(it.Feet, it.Heart)); return n.Wish == Verdict.Bound ? Look(it.Heart, new(Held: Reload)) : Look(it.Heart, n.Wait > 0 ? default : Press(n.Wish == Verdict.Settled ? Interact : Fire));
        }
        if (it.Mood != n.Last) { n.Last = it.Mood; n.Plan = random.Value() < skill ? 1 : 0; }
        // He gives the order: as still as they are. Who forgets it, runs on, and may still step aside.
        if (it.Guard.Soon is >= 0 and < 9 && n.Plan == 1) return Look(it.Heart, new(MoveX: 1, Held: Jump, Pressed: Jump));
        if (it.Mood == Order.Commands && n.Plan == 1 && it.Ticks > LordGuards.Warns - 16 && it.Guard.Soon < 0) return Look(it.Heart, default);
        // Who has not understood it takes the chance to walk round him.
        if (it.Mood == Order.Commands && n.Plan == 0 && it.Guard.Soon < 0 && it.Beat > 150) return Drift(h.Feet + Scale(Right(Unit(Flat(it.Feet - h.Feet))), 1.5f) + Scale(Unit(Flat(it.Feet - h.Feet)), far - 2.4f), it.Heart);
        // Never where something is about to land.
        float tall = h.Eyes.Y - h.Feet.Y + .1f; int soon = it.Beat; foreach (var s in it.Strokes) if (s.Lands >= 0) soon = 0; bool Bad(Vector3 p) => it.Strokes.Any(s => s.Gone < 0 && s.Holds(p, tall, .55f));
        int alarm = (int)(20 + 70 * skill);
        if (soon < alarm && Bad(h.Feet) && (n.Plan == 1 || skill > .5f))
        {
            var best = h.Feet; float least = 99; for (int i = 0; i < 16; i++) foreach (float r in (float[])[.8f, 1.6f, 2.4f]) { var (sin, cos) = SinCos(i * .3927); var p = h.Feet + new Vector3(sin * r, 0, cos * r); if (Bad(p)) continue; float cost = r + (Far(p, it.Feet) < 1.7f ? 2 : 0); if (Far(Ground.Walk(h.Feet, Scale(Unit(Flat(p - h.Feet)), .4f), .3f), h.Feet) < .3f) cost += 4; if (cost < least) (least, best) = (cost, p); } return Drift(best, it.Heart, true);
        }
        if (Mind == 2) return Light(6); if (it.Open) return Swing(); if (Mind == 1) return Swing(); if (it.Ice == 0 && it.Mood is Order.Walks or Order.Breathes or Order.Reels && soon > 60) return Swing();
        if (it.Mood == Order.Shoves && n.Plan == 1 && it.Ticks > 10 && far < 2.6f) return Drift(h.Feet + Unit(Flat(h.Feet - it.Feet)), it.Heart, true);
        if (it.Mood == Order.Strikes && Mind == 3 && n.Plan == 1 && it.Ticks is > 30 and < 70 && far < 3.3f) return Look(it.Heart, new(Held: it.Ticks >= it.Winding - 1 ? Aim : None, Pressed: it.Ticks == it.Winding - 1 ? Aim : None), .3);
        // Three strokes in one place. Then round them, and wait on the other side for him to come through.
        var sheets = it.Strokes.Where(s => s.Gone < 0).ToArray();
        if (it.Beat < 300 && sheets.Length > 0 && skill > .3f)
        {
            var s = sheets.OrderBy(q => Far(q.Middle, it.Feet)).First(); var mid = s.Middle; var way = Unit(Flat(mid - it.Feet)); float need = Far(it.Feet, mid) / 1.35f * 60; var wait = Ground.On(mid + Scale(way, 1.9f + .0f * need));
            return Far(wait, h.Feet) > .35f ? Drift(wait, it.Heart, true) : Look(it.Heart, default);
        }
        return far > 3.0f ? Drift(it.Feet, it.Heart) : far < 2.2f ? Drift(h.Feet + Unit(Flat(h.Feet - it.Feet)), it.Heart) : Look(it.Heart, default);
    }
}
