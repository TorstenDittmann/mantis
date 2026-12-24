using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>Plays the captain with the same controls as a player. The replay, the tests and the demo use it.</summary>
public sealed class Pilot
{
    private int _wait;

    public PlayerCommand Play(ProjectGame game)
    {
        ref readonly var now = ref game.Now;
        if (now.IntroLeft > 0 || now.Cut > 0 || now.Stage is Stage.Lost or Stage.Home) return default;
        ref readonly var walker = ref now.Walker;
        var feet = walker.Feet;
        // Water comes: hold on to what is at hand, or run to it.
        float left = game.WaveIn;
        if (left < 90)
        {
            var grip = Route.Grip(walker);
            var near = grip ?? Route.NextGrip(walker);
            float need = Route.Far(near, feet) / 4.4f + .9f;
            if (grip is not null && left < Leg(now, feet) / 5 + .8f) return Hold(walker, now);
            if (grip is null && left < need + .4f) return Go(walker, Beside(near, feet), true);
        }
        var reach = game.Within;
        if (reach == ProjectGame.Reach.Fire) return Work(walker, Route.Fires[game.Burning] + new Vector3(0, .5f, 0));
        if (reach == ProjectGame.Reach.Door) return Work(walker, new(42, 1.2f, 3));
        // The case is within reach from the first moment. The demo steps up to it so that one sees what it takes.
        if (reach != ProjectGame.Reach.Nothing && !(reach == ProjectGame.Reach.Case && Route.Far(walker.Feet, Route.Case) >= 1.9f)) return ++_wait % 20 == 1 ? new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact) : default;
        if (Way(now, feet) is { } to) return Go(walker, to, true);
        // Watch the basket come down.
        if (now.CalmAt > 0) return new(LookX: Turn(walker, .20f), LookY: Tilt(walker, 1.15f - 1.15f * Sea.Smooth(Rescue.Arrives + 40, Rescue.Down, now.Clock - now.CalmAt)));
        return Go(walker, new(feet.X, feet.Z), false);
    }

    /// <summary>Meters to the next thing to hold on to.</summary>
    private static float Leg(in Crossing now, Vector3 feet) => now.Stage switch { Stage.Open => 11, Stage.Hold => 8, Stage.Bow => 99, _ => 4 };

    /// <summary>The next corner on the way, or nothing while it is better to wait.</summary>
    private static Vector2? Way(in Crossing now, Vector3 feet)
    {
        switch (now.Stage)
        {
            case Stage.Bridge:
                if (!now.Carrying) return feet.X < -63.4f && MathF.Abs(feet.Z - Route.Case.Z) > .4f ? new(-64, Route.Case.Z) : new(-63, Route.Case.Z);
                return feet.X > -66 && feet.Z > 10 ? new(-66.8f, feet.Z) : feet.Z < 12.4f ? new(-66.8f, 12.8f) : new(-68.2f, 14.4f);
            case Stage.Cold:
                if (feet.X < -56.4f) return new(-56, 13.8f);
                return feet.X < -27.4f ? new(-27, 13.35f) : new(-21.8f, 13.1f);
            case Stage.Fallen:
                if (feet.Z > 12) return feet.X < -21.7f ? new(-21.3f, 12.9f) : new(-20.9f, 11.6f);
                if (feet.X < -19.9f && feet.Z > -1.6f) return new(-20.9f, -2.8f);
                if (feet.X < -14.6f) return new(-14.4f, -4);
                // At the gangway: wait until the first container has gone past, or stands far off.
                if (feet.X < -13) return Clear(now.SlideA, feet.Z, 1.5f) ? new(Route.Lane, -4.3f) : null;
                if (feet.X < Route.Lane - .4f) return new(Route.Lane, feet.Z - .5f);
                if (feet.Z > -11.2f && feet.X < Route.Lane + .5f) return new(Route.Lane, -11.6f);
                if (feet.Z > -12.2f) return Clear(now.SlideB, -11.6f, 1) ? new(-4.9f, -12.9f) : null;
                return new(.4f, -13.15f);
            case Stage.Fire:
                if (!now.Armed) return new(3.2f, -13.7f);
                for (int i = 0; i < Fires.Count; i++) if (now.Fires[i].Heat > 0) return new(Route.Fires[i].X - 3.2f, -13.8f);
                return now.ShockAt > 0 ? new(26, -13.7f) : null;
            case Stage.Hold:
                if (feet.X < 42 && now.Door < 1) return feet.Y > .4f ? feet.X < 30.4f && MathF.Abs(feet.Z + 8) > .3f ? new(29.6f, -8) : new(36, -8) : feet.X < 37.4f && feet.Z < -4.5f ? new(37.4f, -4.2f) : new(41.2f, 3);
                if (feet.X < 42.6f) return new(43.2f, 3);
                if (feet.Y < .1f && (feet.Z < 7.4f || feet.X < 44.6f)) return feet.X > 45.4f ? new(44.6f, 6) : new(44.9f, 7.9f);
                return feet.X < 50.2f ? new(50.8f, 8) : new(52.2f, 7.6f);
            case Stage.Open:
                foreach (var post in Route.Posts) if (post.X > feet.X + .9f) return Beside(post, feet);
                return feet.X < 70.4f ? new(70.6f, 0) : new(78, 0);
            case Stage.Bow:
                if (now.CalmAt == 0) return Beside(Route.Mast, feet);
                if (feet.X < 84.2f && feet.Z < 9.2f) return feet.X > 80 ? new(78.8f, MathF.Min(feet.Z + 2, 4.6f)) : feet.Z < 8.6f ? new(78, 9) : new(79.6f, 10.1f);
                if (feet.X < 84.8f) return new(85, 9.8f);
                if (feet.X < 87.8f && feet.Z > 7.8f) return new(87, 7.4f);
                if (feet.X < 92.4f && feet.Z > 5) return new(93, 6.8f);
                return Route.Far(feet, Route.Circle) > .8f ? new(95, 0) : null;
            default: return null;
        }
    }

    /// <summary>A container that slides is no danger while it is far away and does not come closer.</summary>
    private static bool Clear(in Slider box, float z, float seconds)
    {
        float far = box.Z - z, soon = far + box.Speed * seconds;
        return far > 5 && soon > 5 && box.Speed > -.5f;
    }

    /// <summary>A place at arm's length on the near side.</summary>
    private static Vector2 Beside(Vector3 what, Vector3 feet)
    {
        Vector2 at = new(what.X, what.Z), off = new Vector2(feet.X, feet.Z) - at;
        return off.LengthSquared() < .01f ? at + new Vector2(-.9f, 0) : at + Vector2.Normalize(off) * .9f;
    }

    private static PlayerCommand Hold(in Walker walker, in Crossing now)
    {
        // Look at what comes.
        float to = now.Stage switch { Stage.Hold => 0, Stage.Bow => .1f, _ => 1.15f };
        return new(LookX: Turn(walker, to), LookY: Tilt(walker, .08f), Held: PlayerButtons.Jump);
    }

    private static PlayerCommand Work(in Walker walker, Vector3 at)
    {
        var look = at - walker.Eye;
        return new(LookX: Turn(walker, Sea.Angle(look.Z, look.X)), LookY: Tilt(walker, look.Y / MathF.Max(new Vector2(look.X, look.Z).Length(), .5f)), Held: PlayerButtons.Interact);
    }

    private static PlayerCommand Go(in Walker walker, Vector2 to, bool run)
    {
        var way = to - new Vector2(walker.Feet.X, walker.Feet.Z);
        float far = way.Length();
        if (far < .2f) return default;
        way /= far;
        var ahead = walker.Ahead;
        float straight = Vector2.Dot(way, ahead), side = ahead.X * way.Y - ahead.Y * way.X;
        return new(Math.Clamp(side, -1, 1), Math.Clamp(straight, -1, 1), Turn(walker, Sea.Angle(way.Y, way.X)), Tilt(walker, .02f), Held: run && far > 1.5f && straight > .5f ? PlayerButtons.Sprint : 0);
    }

    private static double Turn(in Walker walker, float yaw) => Math.Clamp(Sea.Wrap(yaw - walker.Yaw) * .10f, -.075f, .075f);
    private static double Tilt(in Walker walker, float pitch) => Math.Clamp((Math.Clamp(pitch, -.6f, 1.2f) - walker.Pitch) * .08f, -.03f, .03f);
}
