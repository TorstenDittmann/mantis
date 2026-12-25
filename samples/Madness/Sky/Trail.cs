using System.Numerics;

namespace MantisProject;

/// <summary>
/// The hero's steps in the snow as foes and men can read them. Wind and falling snow fill them, slower in the lee, at the pace at which the picture shows it.
/// A foe that has lost sight of the hero asks <see cref="Next"/> and walks from step to step.
/// </summary>
internal sealed class Trail
{
    /// <param name="Kept">What is left of it, from 1 for a new step to 0.</param>
    /// <param name="Lee">How well something keeps the wind off it.</param>
    public readonly record struct Step(Vector3 At, int Tick, float Kept, float Lee);
    private const int Most = 600;
    private readonly List<Step> _steps = []; private Vector3 _last; private int _turn;
    /// <summary>From the oldest to the newest.</summary>
    public IReadOnlyList<Step> Steps => _steps;

    public void Reset() { _steps.Clear(); _last = new(1e9f); _turn = 0; }

    public void Tick(World world)
    {
        // A tenth of them in every tick, so each is looked at six times a second.
        float fill = Gale.Fill(world.Air) * World.Dt * 10; _turn = (_turn + 1) % 10; bool gone = false;
        for (int i = _turn; i < _steps.Count; i += 10) { var s = _steps[i]; float kept = s.Kept - fill * (1 - .8f * s.Lee); _steps[i] = s with { Kept = kept }; gone |= kept <= 0; }
        if (gone) _steps.RemoveAll(s => s.Kept <= 0);
        var feet = world.Hero.Feet; if (!world.Hero.Grounded || world.Role is not Walk || Flat(feet, _last) < .8f * .8f) return; _last = feet;
        if (!Holds(world, feet)) return; if (_steps.Count >= Most) _steps.RemoveAt(0); _steps.Add(new(feet, world.Tick, 1, Gale.Lee(world, feet)));
    }

    /// <summary>Whether the ground at a point takes a print: snow, and not rock, ice or a floor.</summary>
    public static bool Holds(World world, Vector3 at) => world.Level.Ground is { } land && MathF.Abs(land.Height(at.X, at.Z) - at.Y) < .35f && world.Level.Lies(at) is Stuff.Snow or Stuff.Packed;

    /// <summary>
    /// The step to go to next for somebody at a point: the newest one within reach that is newer than the last one it followed. Null when the trail is lost.
    /// Keep the tick of the step and hand it in again.
    /// </summary>
    /// <param name="after">The tick of the last step it followed, or -1 to find the trail.</param>
    /// <param name="reach">How far away it notices a print. Three metres for a man, eight for a nose.</param>
    public Step? Next(Vector3 from, int after = -1, float reach = 3)
    {
        for (int i = _steps.Count - 1; i >= 0; i--) { var s = _steps[i]; if (s.Tick <= after) return null; if (s.Kept > .12f && Flat(from, s.At) < reach * reach && MathF.Abs(from.Y - s.At.Y) < 3) return s; }
        return null;
    }
    private static float Flat(Vector3 a, Vector3 b) { float x = a.X - b.X, z = a.Z - b.Z; return x * x + z * z; }
}
