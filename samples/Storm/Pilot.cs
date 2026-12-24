using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>Sails the crossing with the same controls as a player. The replay, the tests and the demo use it.</summary>
public sealed class Pilot
{
    /// <summary>The way from the wheel to the door of the wing, and from the deck door across the ship to the breaker.</summary>
    private static readonly Vector2[] Inside = [new(-66.4f, 1.2f), new(-66.8f, 12.6f), new(-68.2f, 14.4f)];
    private static readonly Vector2[] Outside = [new(-58.8f, 13.4f), new(Plan.Bay(2) + 7.1f, 13.7f), new(Plan.Bay(2) + 7.1f, -13.7f), new(Plan.Bay(5) + 2, -13.7f)];
    private int _next, _since;
    private bool _deck;
    private float _course;

    public PlayerCommand Sail(ProjectGame game)
    {
        ref readonly var now = ref game.Now;
        if (now.IntroLeft > 0 || now.Cut > 0 || now.Stage is Stage.Lost or Stage.Home)
        {
            (_next, _since) = (0, 0);
            return default;
        }
        ref readonly var walker = ref now.Walker;
        if (walker.AtHelm) return now.Power ? Steer(game) : Press(PlayerButtons.Interact);
        if (_deck != walker.OnDeck) (_deck, _next) = (walker.OnDeck, 0);
        if (walker.OnDeck && game.WaveIn is > -1.6f and < 1.5f) return new(Held: PlayerButtons.Jump);
        var path = walker.OnDeck ? Outside : Inside;
        var at = new Vector2(walker.Feet.X, walker.Feet.Z);
        if (_next < path.Length && Vector2.DistanceSquared(at, path[_next]) < .45f * .45f) _next++;
        if (_next >= path.Length)
        {
            if (game.Within == ProjectGame.Reach.Breaker) return new(LookX: Turn(walker, new(0, 1)), Held: PlayerButtons.Interact);
            return _since++ % 20 == 0 ? Press(PlayerButtons.Interact) : default;
        }
        var way = Vector2.Normalize(path[_next] - at);
        var ahead = walker.Ahead;
        float straight = Vector2.Dot(way, ahead), side = ahead.X * way.Y - ahead.Y * way.X;
        return new(Math.Clamp(side, -1, 1), Math.Clamp(straight, -1, 1), Turn(walker, way), 0, Held: PlayerButtons.Sprint);
    }

    private static PlayerCommand Press(PlayerButtons button) => new(Held: button, Pressed: button);
    private static double Turn(in Walker walker, Vector2 way) => Math.Clamp(Sea.Wrap(Sea.Angle(way.Y, way.X) - walker.Yaw) * .12f, -.09f, .09f);

    /// <summary>Tries several courses against everything the radar shows and takes the one with the least trouble.</summary>
    private PlayerCommand Steer(ProjectGame game)
    {
        ref readonly var ship = ref game.Now.Ship;
        if (game.Now.Clock % 12 == 0)
        {
            float best = float.MaxValue;
            for (int i = -8; i <= 8; i++)
            {
                float course = i * .13f, cost = Trouble(game, course) + MathF.Abs(course - _course) * 3;
                if (cost < best) (best, _course) = (cost, course);
            }
        }
        float off = Sea.Wrap(_course - ship.Heading);
        ref readonly var walker = ref game.Now.Walker;
        float look = Watch(game) - walker.Yaw;
        return new(Math.Clamp(off * 3.2f - ship.Turning * 45, -1, 1), game.Now.Lever < .95f ? 1 : 0, Math.Clamp(look * .03f, -.014f, .014f), Math.Clamp((-.03f - walker.Pitch) * .03f, -.01f, .01f));
    }

    /// <summary>Where the pilot looks while steering: at the wave, the fire or the nearest waterspout.</summary>
    private static float Watch(ProjectGame game)
    {
        ref readonly var now = ref game.Now;
        var ship = now.Ship;
        float To(Vector2 at) => Sea.Wrap(Sea.Angle(at.Y - ship.Place.Y, at.X - ship.Place.X) - ship.Heading);
        float wall = game.WallBearing;
        if (float.IsFinite(wall)) return Math.Clamp(wall * .8f, -.7f, .7f);
        if (now.Stage == Stage.Wrecks && Vector2.Distance(ship.Place, Tanker.Place) is > 90 and < 620) return Math.Clamp(To(Tanker.Place) * .85f, -.95f, .95f);
        if (now.Stage == Stage.Spouts)
        {
            float best = 420, look = 0;
            for (int i = 0; i < Spouts.Count; i++)
            {
                var at = Spouts.Place(i, now.Clock);
                if (Vector2.Distance(at, ship.Place) is var d && d < best && MathF.Abs(To(at)) < 1.05f) (best, look) = (d, To(at) * .8f);
            }
            return Math.Clamp(look, -1.1f, 1.1f);
        }
        return 0;
    }

    private static float Trouble(ProjectGame game, float course)
    {
        ref readonly var now = ref game.Now;
        var at = now.Ship.Place;
        float heading = now.Ship.Heading, cost = 0, speed = MathF.Max(now.Ship.Ahead, 5);
        // Meet a wall of water with the bow.
        float wall = game.WallBearing;
        if (float.IsFinite(wall)) cost += 75 * MathF.Abs(Sea.Wrap(wall + heading - course));
        else cost += 20 * MathF.Abs(course);
        const float Step = 2.5f;
        for (int i = 1; i <= 14; i++)
        {
            heading += Math.Clamp(Sea.Wrap(course - heading), -.035f * Step, .035f * Step);
            Vector2 way = new(Sea.Cos(heading), Sea.Sin(heading));
            at += way * speed * Step;
            float fade = 1 - i * .045f;
            cost += .24f * MathF.Abs(at.Y - Harbour.Route(at.X)) * fade;
            foreach (ref readonly var box in game.Cargo.Boxes.AsSpan(Cargo.Slots))
            {
                if (box.Hold != Hold.Afloat || box.Struck) continue;
                var to = new Vector2(box.At.X, box.At.Z) - at;
                float along = Math.Clamp(Vector2.Dot(to, way), -100, 100);
                cost += 220 * fade * Sea.Smooth(38, 22, Vector2.Distance(to, way * along));
            }
            for (int e = -1; e <= 1; e++)
            {
                var p = at + way * (85 * e);
                if (p.X is > 1300 and < 1800)
                {
                    cost += 500 * Sea.Smooth(60, 15, Tanker.Distance(p));
                    cost += 200 * Sea.Smooth(160, 130, Vector2.Distance(p, Tanker.Slick));
                }
                if (now.Stage is Stage.Wrecks or Stage.Spouts)
                    for (int s = 0; s < Spouts.Count; s++)
                        cost += 120 * fade * Sea.Smooth(170, 60, Vector2.Distance(p, Spouts.Place(s, now.Clock + (int)(i * Step * 60))));
                if (p.X > 3700) cost += 400 * Sea.Smooth(-55, -15, Harbour.Land(p));
            }
        }
        return cost;
    }
}
