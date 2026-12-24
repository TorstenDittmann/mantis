using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Track;

namespace MantisProject;

/// <summary>
/// Drives the karts that nobody sits in, and takes a kart home after the finish. It answers with the same command that a
/// player's controller gives, so a player can take over in any tick.
/// </summary>
internal static class Pilot
{
    // Each has a favorite lane, a pace and a place where they start to slide.
    private static readonly (float Lane, float Pace, float Slide)[] Habits = [(-1.6f, 1, .36f), (1.7f, .985f, .4f), (-.3f, .97f, .3f), (2.8f, .995f, .5f)];

    public static PlayerCommand Drive(ProjectGame game, int kart)
    {
        ref readonly var k = ref game.Karts[kart];
        var body = game.Vehicle(kart).Body;
        var (lane, pace, slide) = Habits[kart];
        float speed = Size(body.Velocity);
        bool home = k.Home > 0;

        // Go for a pod while it is hungry, otherwise wander around the favorite lane.
        float target = lane + (SeededNoise.Value(k.Way * .02f, (uint)kart + 3) - .5f) * 3;
        if (k.Peas == 0 && Next(PodRows, k.Way) is < 34 and > 1) target = PodLanes[(kart + game.LapOf(kart)) % PodLanes.Length];
        else for (int i = 0; i < Petals.Length; i++)
            if (Ahead(Petals[i], k.Way) is < 30 and > -2) target = PetalLanes[i];
        // Pull out behind a slower kart.
        for (int i = 0; i < ProjectGame.Field; i++)
        {
            if (i == kart) continue;
            float gap = game.Karts[i].Way - k.Way, beside = game.Karts[i].Left - k.Left;
            if (gap is > 0 and < 7 && MathF.Abs(beside) < 1.7f) target = k.Left + (beside > 0 ? -2.6f : 2.6f);
        }
        target = Math.Clamp(target, -Edge + 1.4f, Edge - 1.4f);

        float reach = 4.5f + speed * .36f;
        var to = Track.At(k.Way + reach).At(target) - body.Position;
        Vector3 forward = Rotate(body.Orientation, Vector3.UnitZ), side = Rotate(body.Orientation, Vector3.UnitX);
        float across = Dot(to, side), along = Dot(to, forward), away = MathF.Sqrt(across * across + along * along);
        // X is on the left of the kart, and a positive stick is to the right.
        float steer = -across / Math.Max(1, away) * 2.6f;
        if (along < 0) steer = across > 0 ? -1 : 1;

        // The sharpest bend that is close enough to brake for.
        float sharp = 0;
        for (float d = 2; d < 8 + speed * .7f; d += 4)
        {
            var turn = Track.At(k.Way + d + 4).Ahead - Track.At(k.Way + d - 4).Ahead;
            sharp = Math.Max(sharp, Size(turn) / 8);
        }
        float most = home ? 13 : MathF.Sqrt(30 / Math.Max(sharp, .012f)) * pace;
        float throttle = speed > most + 3 ? -.6f : speed > most ? 0 : speed > most - 1.5f ? .5f : home ? .7f : 1;
        if (Dot(body.Velocity, Track.At(k.Way).Ahead) < -1) throttle = 1;

        // Nose against something: back off for a moment.
        if (k.Stuck > 25 || along < 0 && speed < 3) return new(MoveX: across > 0 ? 1 : -1, MoveY: -1);

        var held = PlayerButtons.None;
        // Keep a slide until it is charged, and let go when the bend opens.
        if (!home && speed > 11 && MathF.Abs(steer) > (k.Slide != 0 ? .12f : slide) && k.Charge < .95f) held |= PlayerButtons.Jump;
        if (!home && k.Peas > 0 && game.Tick % 37 == kart * 9 && Target(game, kart)) held |= PlayerButtons.Fire;
        // Tenths, held for three ticks, like a hand on a stick.
        return new(MoveX: MathF.Floor(Math.Clamp(steer, -1, 1) * 10 + .5f) / 10.0, MoveY: MathF.Floor(throttle * 10 + .5f) / 10.0, Held: held, Pressed: held & PlayerButtons.Fire);
    }

    private static bool Target(ProjectGame game, int kart)
    {
        ref readonly var k = ref game.Karts[kart];
        for (int i = 0; i < ProjectGame.Field; i++)
        {
            ref readonly var other = ref game.Karts[i];
            if (i != kart && other is { Safe: 0, Home: 0 } && other.Way - k.Way is > 5 and < 34 && MathF.Abs(other.Left - k.Left) < 1.3f) return true;
        }
        return false;
    }

    // Units to a place of the lap, from half a lap behind to half a lap ahead.
    private static float Ahead(float place, float way)
    {
        float d = place - way;
        d -= MathF.Floor(d / Lap) * Lap;
        return d > Lap / 2 ? d - Lap : d;
    }

    private static float Next(float[] places, float way)
    {
        float next = float.PositiveInfinity;
        foreach (float place in places) if (Ahead(place, way) is > 0 and var d) next = Math.Min(next, d);
        return next;
    }
}
