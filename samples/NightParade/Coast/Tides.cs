using Mantis.Core;

namespace MantisProject.Coast;

/// <summary>
/// The sea falls by almost a metre twice a day, in the morning and before the evening, and stands full from dusk until dawn. It only ever falls below <see cref="Island.Isle.Sea"/>,
/// so whatever was built for the full sea stays dry.
/// </summary>
internal static class Tides
{
    /// <summary>How far it falls, in metres, and when it is lowest.</summary>
    public const float Most = .95f, Morning = 8.5f, Afternoon = 16.25f;
    /// <summary>How low it is at an hour, from 0 when it is full to 1.</summary>
    public static float Ebb(float hour) => Easing.Smooth(MathF.Max(1 - MathF.Abs(hour - Morning) / 3.9f, MathF.Max(0, 1 - MathF.Abs(hour - Afternoon) / 3.6f)) * 1.25f is var e ? Math.Clamp(e, 0, 1) : 0);
    /// <summary>How high the sea stands.</summary>
    public static float Level(float hour) => Island.Isle.Sea - Most * Ebb(hour);
    public static float Level(ProjectGame w) => Level(w.Hour);
    /// <summary>The water under a boat falls and rises. When hours have gone by at once, the boat goes with it at once.</summary>
    internal static void Lift(Water sea, RigidWorld world, int body, ProjectGame w, bool waves = true) { float to = Level(w), by = to - sea.Level; sea.Level = to; if (waves || by != 0) sea.Step(); if (MathF.Abs(by) > .03f) { /* Once more, or the water would pull with the speed of the jump. */ sea.Step(); var b = world[body]; world.SetPose(body, b.Position + new System.Numerics.Vector3(0, by, 0), b.Orientation); } }
    /// <summary>Whether it goes out, less than zero, or comes in, from -1 to 1.</summary>
    public static float Flow(float hour) => Math.Clamp((Ebb(hour - .1f) - Ebb(hour + .1f)) * 8, -1, 1);
    /// <summary>How much of the open sea reaches a place in the bay: nothing up to the red gate, all of it off the last rocks, and further out more yet.</summary>
    public static float Swell(System.Numerics.Vector3 at) => Easing.Smooth((at.Z - 715) / 140) + .4f * Easing.Smooth((at.Z - 860) / 160);
    /// <summary>The waves for that. They all have the same length, so they can grow without a jump, and at one they are those of the open sea.</summary>
    public static WaterWaves Waves(float swell) { int step = (int)(swell * 100 + .5f); return Grown[step] ??= new(new(.5f, 1), 15, .035f + .00365f * step); }
    private static readonly WaterWaves?[] Grown = new WaterWaves?[182];
}
