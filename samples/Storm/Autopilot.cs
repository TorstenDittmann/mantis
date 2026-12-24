using System.Numerics;

namespace MantisProject;

/// <summary>Sails the ship. It tries several courses against everything the radar shows and takes the one with the least trouble.</summary>
public static class Autopilot
{
    /// <summary>What it does with the wheel, from -1 to 1. The course that it chose stays in the crossing.</summary>
    public static float Steer(ProjectGame game, ref Crossing now)
    {
        ref readonly var ship = ref now.Ship;
        if (now.Clock % 12 == 0)
        {
            float best = float.MaxValue, from = now.Course;
            for (int i = -8; i <= 8; i++)
            {
                float course = i * .13f, cost = Trouble(game, course) + MathF.Abs(course - from) * 3;
                if (cost < best) (best, now.Course) = (cost, course);
            }
        }
        return Math.Clamp(Sea.Wrap(now.Course - ship.Heading) * 3.2f - ship.Turning * 45, -1, 1);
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
