using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>What a body does to the view and to what the hands hold. It follows the rules and never changes them.</summary>
internal sealed class Feel
{
    private static readonly Spring Give = new(Hertz: 2.6f, Damping: .55f), Turn = new(Hertz: 3.4f, Damping: .7f);
    private Vector3 _at, _speed, _turn, _spin, _wasAt, _wasTurn; private (double Yaw, double Pitch) _look; private float _runs, _low, _wasBob, _wasTilt, _breath;
    /// <summary>Half steps since the body was put here. Whole numbers are heels on the ground, even ones on the right.</summary>
    public float Stride { get; set; }
    /// <summary>How far the head is above its rest, and how far it leans.</summary>
    public float Bob { get; private set; }
    public float Tilt { get; private set; }
    /// <summary>The wind on the body in metres per second, in its own frame: to the right, and from ahead.</summary>
    public Vector2 Wind { get; private set; }

    /// <summary>A shove to the hands: metres and radians per tick, in the space of the eyes.</summary>
    public void Push(Vector3 at, Vector3 turn) { _speed += at * 14; _spin += turn * 14; }

    public void Tick(World world)
    {
        var hero = world.Hero; float t = world.Time / 60f, dt = World.Dt; if (world.Cut) (_at, _speed, _turn, _spin, _look, _wasAt, _wasTurn) = (default, default, default, default, (hero.Yaw, hero.Pitch), default, default);
        foreach (var cue in world.Cues)
            if (cue.Name == "land" && cue.Who == "hero") Push(new(0, -.09f * MathF.Min(2, cue.Strength), 0), new(-.10f * MathF.Min(2, cue.Strength), 0, 0)); else if (cue.Name == "wound") Push(new(.03f, -.05f, .02f), new(-.12f, .06f, .14f));
            else if (cue.Name == "blast" && Vector3.Distance(cue.At, hero.Eye) is < 40 and var far) Push(new(0, .03f, .05f), new Vector3(.12f, .04f, .08f) * (1 - far / 40) * cue.Strength);
        // The hands come late when the head turns.
        float yaw = (float)Math.IEEERemainder(hero.Yaw - _look.Yaw, Math.Tau), pitch = (float)(hero.Pitch - _look.Pitch); _look = (hero.Yaw, hero.Pitch);
        float walks = hero.Grounded && !hero.Slides ? Math.Clamp(hero.Speed / 2, 0, 1) : 0, runs = Math.Clamp((hero.Speed - 2.6f) / 1.4f, 0, 1); _runs += (runs - _runs) * .1f; float swing = MathF.Sin(Stride * MathF.PI), heel = MathF.Abs(MathF.Cos(Stride * MathF.PI));
        var (s, c) = (MathF.Sin((float)hero.Yaw), MathF.Cos((float)hero.Yaw)); float shelter = world.Level.Room(hero.Feet)?.Shelter ?? 0; var wind = world.Air.Wind * Weather.Gust(world) * (1 - shelter); Wind = new(wind.X * c + wind.Y * s, -(wind.X * s - wind.Y * c));
        float tired = 1 - world.Needs.Breath, blows = Math.Clamp((wind.Length() - 5) / 20, 0, 1), shakes = hero.Shake; _breath += dt * (1.5f + 3.6f * tired + 1.4f * shakes);
        float N(float hertz, uint seed) => SeededNoise.Gradient(t * hertz, seed);
        var rest = new Vector3(swing * (.011f + .020f * _runs) * walks, -heel * (.010f + .016f * _runs) * walks - .05f * _runs, .02f * _runs) + new Vector3(0, MathF.Sin(_breath) * (.0035f + .010f * tired), 0);
        rest += new Vector3(N(5, 1) + .6f * N(13, 2), N(6, 3) + .6f * N(15, 4), 0) * (.004f * shakes + .012f * blows * blows) + new Vector3(Math.Clamp(Wind.X * .0016f, -.03f, .03f), 0, MathF.Max(0, Wind.Y) * .0011f);
        var lean = new Vector3(MathF.Sin(_breath + .6f) * (.006f + .02f * tired) - .10f * _runs, swing * .012f * walks, -swing * (.014f + .03f * _runs) * walks) + new Vector3(N(7, 5) + .7f * N(17, 6), N(8, 7), N(6, 8)) * (.022f * shakes + .02f * blows * blows);
        lean += new Vector3(Math.Clamp(-pitch * 1.5f, -.09f, .09f), Math.Clamp(yaw * 1.5f, -.10f, .10f), Math.Clamp(yaw * .9f, -.06f, .06f)); if (!hero.Grounded) rest.Y += .02f;
        (_wasAt, _wasTurn, _wasBob, _wasTilt) = (_at, _turn, Bob, Tilt);
        Step(Give, ref _at.X, ref _speed.X, rest.X); Step(Give, ref _at.Y, ref _speed.Y, rest.Y); Step(Give, ref _at.Z, ref _speed.Z, rest.Z); Step(Turn, ref _turn.X, ref _spin.X, lean.X); Step(Turn, ref _turn.Y, ref _spin.Y, lean.Y); Step(Turn, ref _turn.Z, ref _spin.Z, lean.Z);
        float calm = world.Settings.Shake; _low += ((hero.Grounded ? 0 : .01f) - _low) * .2f; Bob = calm * ((.5f - heel) * (.022f + .030f * _runs) * walks + _at.Y * .35f + _low + MathF.Sin(_breath) * .004f * tired); Tilt = calm * (swing * .0035f * walks * (1 + _runs) + Math.Clamp(Wind.X * .0011f, -.03f, .03f) + _turn.Z * .15f + (hero.Slides ? N(4, 9) * .03f : 0));
        static void Step(Spring spring, ref float value, ref float speed, float to) => spring.Step(ref value, ref speed, to, World.Dt);
    }

    /// <summary>The motion of the hands in the space of the eyes, between the last two ticks.</summary>
    public Matrix4x4 At(float blend)
    {
        var at = Vector3.Lerp(_wasAt, _at, blend); var turn = Vector3.Lerp(_wasTurn, _turn, blend); return Matrix4x4.CreateFromYawPitchRoll(turn.Y, turn.X, turn.Z) * Matrix4x4.CreateTranslation(at);
    }
}

/// <summary>The wind that a body feels.</summary>
internal static class Weather
{
    /// <summary>How strong it blows now, around 1. Rules may read it: it is a function of the tick.</summary>
    public static float Gust(World world) => MathF.Max(0, 1 + world.Air.Gusts * (1.1f * SeededNoise.Gradient(world.Tick * (1 / 150f), 3) + .5f * SeededNoise.Gradient(world.Tick * (1 / 37f), 4)));
}
