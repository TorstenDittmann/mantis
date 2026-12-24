using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// One kind of camera shake. Immutable, so keep each in a static field. Its strength fades from the moment it is
/// added to a <see cref="CameraShake"/>.
/// </summary>
public sealed record Shake
{
    /// <summary>A blow or a shot: short and fast, mostly a turn.</summary>
    public static Shake Hit { get; } = new();
    /// <summary>An explosion or a landing giant: slower, longer and wider.</summary>
    public static Shake Blast { get; } = new() { Seconds = .9f, Hertz = 7, Move = new(.09f, .12f, .05f), Turn = new(.022f, .016f, .03f) };
    /// <summary>An engine, an earthquake or falling masonry. Small enough to <see cref="CameraShake.Sustain"/>.</summary>
    public static Shake Tremor { get; } = new() { Seconds = .5f, Hertz = 9, Move = new(.012f, .02f, .008f), Turn = new(.004f, .003f, .005f) };

    /// <summary>Time until it is gone.</summary>
    public float Seconds { get; init; } = .35f;
    /// <summary>Swings per second. Above about 20, a display with 60 frames per second shows noise instead of motion.</summary>
    public float Hertz { get; init; } = 14;
    /// <summary>Farthest move to the right, up and forward, in metres. Keep it below the rig's Radius, or the eye may enter a wall.</summary>
    public Vector3 Move { get; init; } = new(.02f, .03f, .02f);
    /// <summary>Farthest pitch, yaw and roll, in radians.</summary>
    public Vector3 Turn { get; init; } = new(.014f, .01f, .018f);

    internal void Validate()
    {
        if (!(Seconds > 0) || !float.IsFinite(Seconds) || !(Hertz > 0) || !float.IsFinite(Hertz))
            throw new ArgumentException("A shake needs a finite length and frequency above zero.");
        if (!CameraRig.Finite(Move) || !CameraRig.Finite(Turn) || Vector3.Abs(Turn) is not { X: <= 1, Y: <= 1, Z: <= 1 })
            throw new ArgumentException("A shake needs finite moves, and turns of at most 1 radian.");
    }
}

/// <summary>A shake that runs, for a checkpoint.</summary>
public readonly record struct RunningShake(Shake Shake, float Strength, Vector3 Push, float Age, uint Seed);

/// <summary>Everything a <see cref="CameraShake"/> remembers, for a checkpoint.</summary>
public sealed record CameraShakeState(IReadOnlyList<RunningShake> Running, RunningShake? Sustained, float SustainedBefore, float Time, float Step, uint Count);

/// <summary>
/// Shakes the picture on top of any camera. Keep one in game state:
/// <code>
/// // OnTick
/// if (hit) shake.Add(Shake.Hit, .7f, push: blow * .05f);
/// shake.Tick();
/// // Draw. The last argument is the player's setting, from 0 to 1.
/// camera.Apply(scene, aspect, blend, shake, settings.CameraShake);
/// </code>
/// Shakes that overlap mix, and together never exceed the strongest kind at full strength. The player's setting changes
/// the picture only, so a replay is the same for everyone. Let the player turn it down to 0, because some people get sick
/// from it.
/// </summary>
public sealed class CameraShake
{
    /// <summary>Shakes that run at once. Another one replaces the weakest.</summary>
    public const int Limit = 16;

    private readonly List<RunningShake> _running = new(Limit);
    private RunningShake? _sustained;
    private float _sustainedBefore, _time, _step;
    private bool _wanted;
    private uint _count;

    /// <summary>Whether nothing moves the picture.</summary>
    public bool Still => _running.Count == 0 && _sustained is null;

    /// <summary>Start a shake in this tick. Call it before <see cref="Tick"/>.</summary>
    /// <param name="shake">The kind of shake.</param>
    /// <param name="strength">From 0 to 1.</param>
    /// <param name="push">A shove in world space, in metres, that comes back at once. Point it the way the blow goes.</param>
    public void Add(Shake shake, float strength = 1, Vector3 push = default)
    {
        ArgumentNullException.ThrowIfNull(shake);
        shake.Validate();
        CheckStrength(strength);
        if (!CameraRig.Finite(push)) throw new ArgumentOutOfRangeException(nameof(push));
        if (strength == 0) return;
        if (_running.Count == Limit)
        {
            int weakest = 0;
            for (int i = 1; i < Limit; i++)
                if (Level(_running[i], _running[i].Age) < Level(_running[weakest], _running[weakest].Age)) weakest = i;
            if (Level(_running[weakest], _running[weakest].Age) > strength) return;
            _running.RemoveAt(weakest);
        }
        _running.Add(new(shake, strength, push, 0, ++_count));
    }

    /// <summary>
    /// Start a shake at a place. Its strength falls to nothing at <paramref name="reach"/> metres from the eye.
    /// </summary>
    public void AddAt(Shake shake, Vector3 place, Vector3 eye, float reach, float strength = 1)
    {
        if (!CameraRig.Finite(place) || !CameraRig.Finite(eye)) throw new ArgumentOutOfRangeException(nameof(place));
        if (!(reach > 0) || !float.IsFinite(reach)) throw new ArgumentOutOfRangeException(nameof(reach));
        float x = place.X - eye.X, y = place.Y - eye.Y, z = place.Z - eye.Z;
        float near = 1 - MathF.Min(1, MathF.Sqrt(x * x + y * y + z * z) / reach);
        Add(shake, strength * near * near);
    }

    /// <summary>
    /// Keep a shake going, such as an engine's. Call it in every tick that should have it, before <see cref="Tick"/>. One
    /// can run at a time. Change its strength from tick to tick to fade it.
    /// </summary>
    public void Sustain(Shake shake, float strength)
    {
        ArgumentNullException.ThrowIfNull(shake);
        shake.Validate();
        CheckStrength(strength);
        _sustainedBefore = _sustained is { } was && was.Shake == shake ? was.Strength : 0;
        _sustained = new(shake, strength, default, 0, 0);
        _wanted = true;
    }

    /// <summary>
    /// Move on by one tick. It takes real time, so the picture still shakes while a <see cref="GameClock"/> stands in a
    /// hit stop. Pass the clock's seconds instead to freeze the shake with it.
    /// </summary>
    public void Tick(float seconds = CameraDirector.TickSeconds)
    {
        if (!(seconds >= 0) || !float.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        _step = seconds;
        _time += seconds;
        for (int i = _running.Count - 1; i >= 0; i--)
        {
            var item = _running[i] with { Age = _running[i].Age + seconds };
            if (item.Age - seconds >= item.Shake.Seconds) _running.RemoveAt(i);
            else _running[i] = item;
        }
        if (_wanted) _wanted = false;
        // Fade out over the tick in which nobody asks for it any more.
        else if (_sustained is { Strength: > 0 } last) (_sustainedBefore, _sustained) = (last.Strength, last with { Strength = 0 });
        else (_sustained, _time) = (null, 0);
    }

    /// <summary>Drop every shake, for a reset, a respawn or a cut to another place.</summary>
    public void Clear()
    {
        _running.Clear();
        _sustained = null;
        (_sustainedBefore, _time, _step, _wanted, _count) = (0, 0, 0, false, 0);
    }

    /// <summary>
    /// A camera with the shake of this moment. Use it in Draw, on the pose at the same <paramref name="blend"/>.
    /// </summary>
    /// <param name="pose">The steady camera.</param>
    /// <param name="blend">Part of the way from the previous tick to the last one.</param>
    /// <param name="amount">The player's setting, from 0, off, to 1.</param>
    public CameraPose Apply(CameraPose pose, float blend = 1, float amount = 1)
    {
        if (!(amount is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(amount), "Expected an amount from 0 to 1.");
        if (amount == 0 || Still) return pose;
        float back = (1 - Math.Clamp(blend, 0, 1)) * _step, total = 0;
        Vector3 move = default, turn = default, push = default;
        foreach (var item in _running)
        {
            float age = MathF.Max(0, item.Age - back);
            if (age >= item.Shake.Seconds) continue;
            float level = Level(item, age);
            total += level;
            Swing(item.Shake, level, age, item.Seed, ref move, ref turn);
            // Out in the first third and back in the rest, with a peak of 1.
            float t = age / item.Shake.Seconds;
            push += item.Push * (item.Strength * 6.75f * t * (1 - t) * (1 - t));
        }
        if (_sustained is { } steady)
        {
            float level = _sustainedBefore + (steady.Strength - _sustainedBefore) * Math.Clamp(blend, 0, 1);
            total += level;
            Swing(steady.Shake, level, MathF.Max(0, _time - back), 0, ref move, ref turn);
        }
        float share = amount / MathF.Max(1, total);
        (move, turn, push) = (move * share, turn * share, push * share);

        var line = pose.Target - pose.Eye;
        float distance = line.Length();
        if (!(distance > 1e-5f)) return pose;
        var forward = line / distance;
        var right = Vector3.Normalize(Vector3.Cross(forward, MathF.Abs(forward.Y) > .9999f ? Vector3.UnitZ : Vector3.UnitY));
        var up = Vector3.Cross(right, forward);
        var eye = pose.Eye + right * move.X + up * move.Y + forward * move.Z + push;
        var ahead = Vector3.Normalize(forward + up * turn.X + right * turn.Y);
        return pose with { Eye = eye, Target = eye + ahead * distance, Roll = pose.Roll + turn.Z };
    }

    public CameraShakeState Capture() => new([.. _running], _sustained, _sustainedBefore, _time, _step, _count);

    /// <summary>Continue from a saved state.</summary>
    public void Restore(CameraShakeState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Running.Count > Limit) throw new ArgumentException($"At most {Limit} shakes run at once.", nameof(state));
        foreach (var item in state.Running) Check(item);
        if (state.Sustained is { } sustained) Check(sustained);
        CheckStrength(state.SustainedBefore);
        if (!(state.Time >= 0 && state.Step >= 0) || !float.IsFinite(state.Time + state.Step))
            throw new ArgumentException("Expected finite times of zero or more.", nameof(state));
        _running.Clear();
        _running.AddRange(state.Running);
        (_sustained, _sustainedBefore, _time, _step, _count, _wanted) =
            (state.Sustained, state.SustainedBefore, state.Time, state.Step, state.Count, false);
    }

    private static void Check(RunningShake item)
    {
        ArgumentNullException.ThrowIfNull(item.Shake);
        item.Shake.Validate();
        CheckStrength(item.Strength);
        if (!CameraRig.Finite(item.Push) || !(item.Age >= 0) || !float.IsFinite(item.Age))
            throw new ArgumentException("Expected a finite push and an age of zero or more.");
    }

    private static void CheckStrength(float strength)
    {
        if (!(strength is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(strength), "Expected a strength from 0 to 1.");
    }

    private static float Level(RunningShake item, float age)
    {
        float left = 1 - MathF.Min(1, age / item.Shake.Seconds);
        return item.Strength * left * left;
    }

    // Six independent noises. Each crosses zero twice per swing and starts there, so a new shake does not jump.
    private static void Swing(Shake shake, float level, float age, uint seed, ref Vector3 move, ref Vector3 turn)
    {
        float at = age * shake.Hertz * 2;
        float Channel(uint n) => SeededNoise.Gradient(at, seed * 8 + n) * level;
        move += new Vector3(Channel(0), Channel(1), Channel(2)) * shake.Move;
        turn += new Vector3(Channel(3), Channel(4), Channel(5)) * shake.Turn;
    }
}
