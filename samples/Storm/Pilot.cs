using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>Plays the captain with the same controls as a player. The replay, the tests and the demo use it.</summary>
public sealed class Pilot
{
    /// <summary>Gaps between the bays, from the house to the bow. A captain can cross the ship in each of them.</summary>
    private const int Gaps = Plan.Bays;
    private static float Gap(int gap) => Plan.Bay(gap) - 7.1f;
    private const float Walk = 13.7f;
    private int _since;

    public PlayerCommand Play(ProjectGame game)
    {
        ref readonly var now = ref game.Now;
        if (now.IntroLeft > 0 || now.Cut > 0 || now.Stage is Stage.Lost or Stage.Home) return default;
        ref readonly var walker = ref now.Walker;
        var at = new Vector2(walker.Feet.X, walker.Feet.Z);
        if (!walker.OnDeck)
        {
            if (game.Within == ProjectGame.Reach.GoOut) return Tap();
            return Go(walker, walker.Feet.X > -66 && at.Y > 10 ? new(-66.8f, at.Y) : at.Y < 12.4f ? new(-66.8f, 12.8f) : new(-68.2f, 14.4f));
        }
        // Nothing is worth a wave without a hand on the rail.
        if (game.WaveIn is > -1.6f and < 1.5f)
        {
            float to = Sea.Wrap(Sea.Angle(-game.WaveWay.Y, -game.WaveWay.X) - now.Ship.Heading);
            return new(LookX: Turn(walker, to), LookY: Tilt(walker, .10f), Held: PlayerButtons.Jump);
        }
        var (bay, side, reach) = Job(game);
        if (reach != ProjectGame.Reach.Nothing && Vector2.Distance(at, Stand(at, bay, side, reach)) < 1.6f)
        {
            _since = game.Within == reach ? _since + 1 : 0;
            var look = reach switch { ProjectGame.Reach.Fire => new(Plan.Bay(bay) + 2.4f, 10.7f, 13.5f * side), ProjectGame.Reach.Breaker => Walker.Breaker + new Vector3(0, 1.4f, 3), _ => new Vector3(Plan.Bay(bay), 12.4f, 12 * side) } - walker.Eye;
            float flat = new Vector2(look.X, look.Z).Length();
            return new(LookX: Turn(walker, Sea.Angle(look.Z, look.X)), LookY: Tilt(walker, look.Y / MathF.Max(flat, .5f)), Held: PlayerButtons.Interact, Pressed: _since == 1 ? PlayerButtons.Interact : 0);
        }
        _since = 0;
        return Go(walker, Way(at, Stand(at, bay, side, reach), now.StruckAt > 0));
    }

    /// <summary>The most urgent work: the breaker, a fire, and then the lashings that are weakest and near.</summary>
    public static (int Bay, int Side, ProjectGame.Reach Reach) Job(ProjectGame game)
    {
        ref readonly var now = ref game.Now;
        if (!now.Power) return (5, -1, ProjectGame.Reach.Breaker);
        var feet = now.Walker.Feet;
        (int, int, ProjectGame.Reach) best = (4, feet.Z < 0 ? -1 : 1, ProjectGame.Reach.Nothing);
        float least = float.MaxValue;
        for (int i = 0; i < Fires.Count; i++)
        {
            ref readonly var fire = ref now.Fires[i];
            if (fire.Heat <= 0) continue;
            float cost = -1 - fire.Heat * .1f + Far(feet, fire.Bay, fire.Side) * .006f;
            if (cost < least) (least, best) = (cost, (fire.Bay, fire.Side, ProjectGame.Reach.Fire));
        }
        for (int b = 0; b < Plan.Bays; b++)
            for (int s = -1; s <= 1; s += 2)
            {
                float weak = game.Cargo.Weakest(b, s), cost = weak + Far(feet, b, s) * .005f;
                if (weak < ProjectGame.Slack && cost < least) (least, best) = (cost, (b, s, ProjectGame.Reach.Lashing));
            }
        return best;
    }

    private static float Far(Vector3 feet, int bay, int side) => MathF.Abs(feet.X - Plan.Bay(bay)) + (feet.Z * side < 0 ? 40 : 0);

    /// <summary>Where the captain stands for it. Nobody walks into a fire.</summary>
    private static Vector2 Stand(Vector2 at, int bay, int side, ProjectGame.Reach reach) => reach switch
    {
        ProjectGame.Reach.Breaker => new(Plan.Bay(5) + 2, -Walk),
        ProjectGame.Reach.Fire => new(Math.Clamp(Plan.Bay(bay) + 2.4f + (at.X < Plan.Bay(bay) + 2.4f ? -3.6f : 3.6f), -60, 61), Walk * side),
        _ => new(MathF.Min(Plan.Bay(bay), 61), Walk * side)
    };

    /// <summary>The next corner on the shortest way over the deck. Fallen containers close the walk at two gaps.</summary>
    public static Vector2 Way(Vector2 at, Vector2 to, bool blocked)
    {
        bool Closed(int gap, int side) => blocked && Walker.Blocks.Any(b => MathF.Abs(b.X - Gap(gap)) < 1 && b.Z * side > 0);
        bool Open(float a, float b, int side)
        {
            for (int g = 0; g < Gaps; g++) if (Gap(g) > MathF.Min(a, b) && Gap(g) < MathF.Max(a, b) && Closed(g, side)) return false;
            return true;
        }
        int from = at.Y < 0 ? -1 : 1, goal = to.Y < 0 ? -1 : 1;
        // Away from the rail and its posts.
        if (MathF.Abs(at.Y) > 14.1f && MathF.Abs(to.X - at.X) > 1) return new(at.X + MathF.Sign(to.X - at.X) * .4f, 13.4f * from);
        // Between the stacks: go on to the side that leads on.
        if (MathF.Abs(at.Y) < 12.6f)
        {
            int gap = Enumerable.Range(0, Gaps).MinBy(g => MathF.Abs(Gap(g) - at.X));
            int out0 = !Closed(gap, goal) && Open(Gap(gap), to.X, goal) ? goal : -goal;
            if (at.X < -57.5f && at.Y > 8) return new(-58.6f, Walk);
            return new(Gap(gap), Walk * out0);
        }
        if (from == goal && Open(at.X, to.X, from)) return to;
        float best = float.MaxValue;
        int cross = 0;
        for (int g = 0; g < Gaps; g++)
        {
            if (Closed(g, -1) || Closed(g, 1) || !Open(at.X, Gap(g), from) || !(from != goal ? Open(Gap(g), to.X, goal) : true)) continue;
            // The gap at the house is behind the door.
            float way = MathF.Abs(at.X - Gap(g)) + MathF.Abs(Gap(g) - to.X) + (from == goal ? 60 : 0);
            if (way < best) (best, cross) = (way, g);
        }
        return MathF.Abs(at.X - Gap(cross)) > .5f ? new(Gap(cross), Walk * from) : new(Gap(cross), -Walk * from);
    }

    private static PlayerCommand Go(in Walker walker, Vector2 to)
    {
        var way = to - new Vector2(walker.Feet.X, walker.Feet.Z);
        float far = way.Length();
        if (far < .25f) return default;
        way /= far;
        var ahead = walker.Ahead;
        float straight = Vector2.Dot(way, ahead), side = ahead.X * way.Y - ahead.Y * way.X;
        return new(Math.Clamp(side, -1, 1), Math.Clamp(straight, -1, 1), Turn(walker, Sea.Angle(way.Y, way.X)), Tilt(walker, .02f), Held: far > 1.5f ? PlayerButtons.Sprint : 0);
    }

    private static PlayerCommand Tap() => new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact);
    private static double Turn(in Walker walker, float yaw) => Math.Clamp(Sea.Wrap(yaw - walker.Yaw) * .10f, -.075f, .075f);
    private static double Tilt(in Walker walker, float pitch) => Math.Clamp((Math.Clamp(pitch, -.6f, .7f) - walker.Pitch) * .08f, -.03f, .03f);
}
