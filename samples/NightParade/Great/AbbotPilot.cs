using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Blade;
using MantisProject.Homes;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>How a tested player argues with the abbot.</summary>
internal static class AbbotPilot
{
    /// <summary>0 mixes everything, 1 only strikes and parries, 2 only steps aside, 3 only turns fans and says nothing, 4 sits down and says that he is right.</summary>
    internal static int Mind;

    public static PlayerCommand Guide(ProjectGame w, Lesson.Now n, Abbot it, SeededRandom random, float skill)
    {
        var h = w.Hunter; if (n.Wait > 0) n.Wait--; float far = Far(it.Feet, h.Feet); PlayerCommand Press(PlayerButtons b, int wait = 24) { n.Wait = wait; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c, double share = .18) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * share, -.14, .14), LookY = Math.Clamp((pitch - h.Pitch) * share, -.12, .12) }; }
        PlayerCommand Drift(Vector3 to, Vector3 eye, bool run = false) { var way = Scale(Unit(Flat(to - h.Feet)), .98f); return Look(eye, new(MoveX: Dot(way, Right(h.Ahead)), MoveY: Dot(way, h.Ahead), Held: run ? Sprint : None)); }
        PlayerCommand Swing(float reach = 1.5f) { if (far > reach) return Drift(it.Heart, it.Heart, far > 3); if (h.Act == Act.Ready || h.Act == Act.Recover && h.Ticks == 4) { n.Cuts++; return Look(it.Heart, new(MoveX: n.Cuts % 2 == 0 ? .5 : -.5, Held: Fire, Pressed: Fire), .25); } return Look(it.Heart, default, .25); }
        if (it.Mood is Sermon.Falls or Sermon.Bows) return Look(it.Mood == Sermon.Falls ? it.Heart : it.Head, default, .06);
        if (it.Mood == Sermon.Kneels)
        {
            if (n.Wish == Verdict.None) n.Wish = w.Wishes(random); if (it.Ticks < 150) return Look(it.Heart, default, .06); if (far > 2.0f) return Drift(it.Feet, it.Heart);
            return n.Wish == Verdict.Bound ? Look(it.Heart, new(Held: Reload)) : Look(it.Heart, n.Wait > 0 ? default : Press(n.Wish == Verdict.Settled ? Interact : Fire));
        }
        if (it.Mood != n.Last) { n.Last = it.Mood; n.Answer = random.Value() < skill ? 1 : 0; n.Late = (int)((1 - skill) * 40 * random.Value()); }
        var mat = LongWind.Mat(9); if (Mind == 4) return Far(mat, h.Feet) > .9f ? Drift(mat, mat, true) : Look(mat, w.Offer?.Id == "tengu.right" && n.Wait == 0 ? Press(Interact) : default, .3);
        // Up there one crouches when he opens his wings, and creeps to him meanwhile. He does not come down for somebody who stands still.
        if (h.Act == Act.Held) return default;
        if (it.Mood == Sermon.Gales && it.Top) return it.Ticks < 8 + n.Late / 2 || n.Answer == 0 && Mind != 2 ? Look(it.Heart, default) : it.Ticks < 104 ? far > 1.5f ? Drift(it.Heart, it.Heart) with { Held = Crouch } : Look(it.Heart, new(Held: Crouch)) : Swing();
        if (it.Top && it.Mood == Sermon.Dives) return n.Answer == 1 && it.Quiet > 1 && Length(Flat(it.Heart - h.Feet)) < 2.9f ? Look(it.Heart, new(Held: Aim, Pressed: h.Guarding ? None : Aim), .3) : Look(it.Heart, default);
        if (it.Top && it.Mood == Sermon.Pecks) return it.Ticks > 28 && n.Answer == 1 ? Look(it.Heart, new(MoveY: -1, Held: it.Ticks == 31 ? Jump : None, Pressed: it.Ticks == 31 ? Jump : None)) : Look(it.Heart, default);
        if (it.Mood == Sermon.Takes) return Look(it.Heart, default);
        if (it.Top) return it.Open ? it.Ticks > n.Late / 2 ? Swing() : Look(it.Heart, default) : Look(it.Heart, default);
        // Down there steel bites. One runs to him.
        if (it.Open) return Mind != 3 && it.Mood == Sermon.Crashes ? Drift(it.Heart, it.Heart, far > 3) : it.Ticks > n.Late / 2 ? Swing() : Look(it.Heart, default);
        float near = Length(Flat(it.Heart - h.Feet)); int aside = (it.Age / 700) % 2 == 0 ? 1 : -1;
        if (it.Mood == Sermon.Dives)
        {
            if (Mind == 3 || n.Answer == 0) return Look(it.Heart, default); if (Mind == 1) return Look(it.Heart, new(Held: near < 2.9f ? Aim : None, Pressed: near < 2.9f && !h.Guarding ? Aim : None), .3);
            return near < 3.4f ? Look(it.Heart, new(MoveX: aside, Held: h.Act == Act.Ready && !h.Dodging && n.Wait == 0 ? Jump : None, Pressed: h.Act == Act.Ready && !h.Dodging && n.Wait == 0 ? Jump : None), .1) : Look(it.Heart, default);
        }
        if (it.Mood == Sermon.Pecks && it.Ticks > 28 && n.Answer == 1) return Mind == 1 ? Look(it.Head, new(Held: Aim, Pressed: h.Guarding ? None : Aim)) : Look(it.Heart, new(MoveX: aside, Held: it.Ticks == 31 ? Jump : None, Pressed: it.Ticks == 31 ? Jump : None));
        if (it.Mood == Sermon.Buffets && n.Answer == 1) return Drift(h.Feet + Unit(Flat(h.Feet - it.Feet)), it.Heart);
        if (Mind == 0 && !Favour.None && !Repairs.Rings(w) && it.Mood is Sermon.Waits or Sermon.Crouches or Sermon.Rises or Sermon.Circles or Sermon.GetsUp or Sermon.Walks) { var cord = LongWind.Home.On(9.8f, 0, -9.9f); return Far(cord, h.Feet) > .5f ? Drift(cord, Repairs.Cord, true) : Look(Repairs.Cord, w.Offer?.Id == "wind.tongue" && n.Wait == 0 ? Press(Interact) : default, .3); }
        // One fan points against the roof, a second one nearly. The last touch comes when he has already chosen where to come from.
        if (Mind is 0 or 3 && skill > .3f && it.Mood is Sermon.Crouches or Sermon.Rises or Sermon.Circles or Sermon.Hangs or Sermon.GetsUp or Sermon.Walks or Sermon.Storm)
        {
            int Tall(int i) => LongWind.Tall(w, i); int full = -1, near_ = -1; for (int i = 2; i >= 0; i--) if (Tall(i) == 2) full = i; if (full < 0) full = Enumerable.Range(0, 3).OrderBy(i => Far(LongWind.TallAt(i), h.Feet)).First(); near_ = Enumerable.Range(0, 3).Where(i => i != full).OrderBy(i => (Tall(i) is 1 or 2 ? 0 : 9) + Far(LongWind.TallAt(i), h.Feet)).First();
            bool comes = it.Mood is Sermon.Circles or Sermon.Hangs && it.Ticks > n.Late / 2 && Dot(Unit(Flat(it.Goal - h.Feet)), LongWind.Blows(w)) < -.5f; int fan = Tall(full) != 2 ? full : near_; var post = LongWind.TallAt(fan) with { Y = h.Feet.Y + 1.7f };
            if (Far(post, h.Feet) > 1.3f) return Drift(post, post, true); bool turns = fan == full ? Tall(fan) != 2 : Tall(fan) != 1 && Tall(fan) != 2 || Tall(fan) == 1 && comes || Tall(fan) == 2 && !comes && it.Mood != Sermon.Hangs; return turns ? Look(post, w.Offer?.Id == "wind.tall." + fan && n.Wait == 0 ? Press(Interact, 12) : default, .3) : Look(it.Heart, default);
        }
        if (Mind == 1 && !it.Flies && it.Mood is Sermon.Walks or Sermon.Pecks or Sermon.Buffets) return Swing();
        return it.Mood == Sermon.Walks && far < 1.6f ? Drift(h.Feet + Unit(Flat(h.Feet - it.Feet)), it.Heart) : Look(it.Heart, default);
    }
}
