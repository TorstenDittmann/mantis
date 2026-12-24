namespace Mantis.Core;

/// <summary>Everything a <see cref="GameClock"/> remembers, for a checkpoint. Save the fields as they are.</summary>
public readonly record struct GameClockState(long Units, long Before, int Rate, int Sound, float Speed,
    int StopLeft, float StopSpeed, float SlowFrom, float SlowTo, int SlowEnter, int SlowHold, int SlowLeave, int SlowAge);

/// <summary>
/// The time of a game, or of one part of it, which can run slower than the ticks. The game still advances 60 times a
/// second. In slow motion each tick covers less game time, and in a hit stop none:
/// <code>
/// // OnTick
/// world.Advance();                             // Once per tick, before anything that uses it.
/// if (hit) world.HitStop(5);                   // From the next tick, five ticks stand still.
/// animator.Update(world.Seconds);              // Motion that takes any step.
/// for (int i = 0; i &lt; world.Ticks; i++) physics.Step();   // Whole steps only.
/// </code>
/// Give parts that slow down on their own a clock with this one as its parent. Time is counted in whole units, so it
/// never drifts and is the same on every runtime. Everything derives from ticks and the calls made in them, so a
/// replay slows down the same way.
/// </summary>
/// <param name="parent">Advance it first in every tick. This clock then runs at its own speed times the parent's.</param>
public sealed class GameClock(GameClock? parent = null)
{
    public const float TickSeconds = 1f / 60, MaxSpeed = 8;
    private const int One = 1 << 16;

    private long _units, _before;
    private int _rate = One, _sound = One, _stopLeft, _slowEnter, _slowHold, _slowLeave, _slowAge;
    private float _speed = 1, _stopSpeed, _slowFrom = 1, _slowTo = 1;

    public GameClock? Parent { get; } = parent;

    /// <summary>The lasting speed, from 0 to 8. Slow motion and hit stops multiply it. Changes take effect in the next Advance.</summary>
    public float Speed
    {
        get => _speed;
        set => _speed = Check(value);
    }

    /// <summary>How much of a tick the last <see cref="Advance"/> covered: 1 at normal speed and 0 in a full stop.</summary>
    public float Rate => _rate / (float)One;
    /// <summary>Seconds the last Advance covered. Pass it to animators, springs and anything else that takes a step.</summary>
    public float Seconds => _rate / (float)One * TickSeconds;
    /// <summary>
    /// Whole ticks to run now, for physics, timers and rules that need full steps. At
    /// normal speed it is always 1. In slow motion it is 1 now and then and otherwise 0. Draw the result at <see cref="Blend"/>.
    /// </summary>
    public int Ticks => (int)(Ceiling(_units) - Ceiling(_before));
    /// <summary>Whole ticks run since the start.</summary>
    public long WholeTicks => Ceiling(_units);
    /// <summary>Ticks of this clock since the start, with their fraction.</summary>
    public double Time => _units / (double)One;

    /// <summary>
    /// The speed for sound: slow motion and <see cref="Speed"/>, without hit stops. A stop lasts a few hundredths of a
    /// second, and the sound of the blow should ring through it. Assign it to AudioMixer.Speed in every tick.
    /// </summary>
    public float SoundSpeed => _sound / (float)One;

    /// <summary>Whether a hit stop holds the coming ticks.</summary>
    public bool Stopped => _stopLeft > 0;
    /// <summary>Whether slow motion runs, with its way in and out.</summary>
    public bool Slowed => SlowTicks > 0;
    private int SlowTicks => _slowEnter + _slowHold + _slowLeave;

    /// <summary>
    /// Hold this clock for some ticks, from the next <see cref="Advance"/>. Three to eight ticks give a blow weight. If
    /// a stop is running, the longer time and the lower speed win, so many hits at once do not add up to a freeze.
    /// </summary>
    /// <param name="ticks">Ticks of the game, not of this clock.</param>
    /// <param name="speed">Speed during the stop. A little above zero keeps a trace of motion.</param>
    public void HitStop(int ticks, float speed = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        Check(speed);
        if (ticks == 0) return;
        _stopSpeed = Stopped ? MathF.Min(_stopSpeed, speed) : speed;
        _stopLeft = Math.Max(_stopLeft, ticks);
    }

    /// <summary>
    /// Go to a speed, stay there and return to normal, from the next <see cref="Advance"/>. Calling it again while it
    /// runs continues from the current speed. All times are ticks of the game, not of this clock.
    /// </summary>
    public void SlowMotion(float speed, int hold, int enter = 6, int leave = 20)
    {
        Check(speed);
        ArgumentOutOfRangeException.ThrowIfNegative(hold);
        ArgumentOutOfRangeException.ThrowIfNegative(enter);
        ArgumentOutOfRangeException.ThrowIfNegative(leave);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((long)hold + enter + leave, int.MaxValue);
        _slowFrom = Slow();
        (_slowTo, _slowEnter, _slowHold, _slowLeave, _slowAge) = (speed, enter, hold, leave, 0);
    }

    /// <summary>End slow motion now, or over some ticks.</summary>
    public void EndSlowMotion(int leave = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(leave);
        float now = Slow();
        (_slowFrom, _slowTo, _slowEnter, _slowHold, _slowLeave, _slowAge) = (now, now, 0, 0, leave, 0);
    }

    /// <summary>Cover the next tick. Call it once per tick of the game, before anything reads it and after the parent's.</summary>
    public void Advance()
    {
        if (Slowed && ++_slowAge > SlowTicks) EndSlowMotion();
        float speed = MathF.Min(MaxSpeed, _speed * Slow());
        _sound = Scale(speed, Parent?._sound ?? One);
        if (_stopLeft > 0)
        {
            speed = MathF.Min(speed, _speed * _stopSpeed);
            _stopLeft--;
        }
        _rate = Scale(speed, Parent?._rate ?? One);
        _before = _units;
        _units += _rate;
    }

    /// <summary>The moment part of the way through the last Advance, in ticks of this clock, for motion that is a function of time.</summary>
    public double TimeAt(float blend) => (_before + (_units - _before) * (double)Math.Clamp(blend, 0, 1)) / One;

    /// <summary>
    /// The blend for something that runs whole <see cref="Ticks"/>. Keep its state from before the last whole tick, and
    /// draw this far from that state to the current one. At normal speed it returns <paramref name="blend"/>.
    /// </summary>
    public float Blend(float blend)
    {
        long to = Ceiling(_units), from = to - Math.Max(1, Ticks);
        return (float)Math.Clamp((TimeAt(blend) - from) / (to - from), 0, 1);
    }

    /// <summary>Back to time zero at normal speed. The parent stays as it is.</summary>
    public void Reset() => Restore(new(0, 0, One, One, 1, 0, 0, 1, 1, 0, 0, 0, 0));

    public GameClockState Capture() => new(_units, _before, _rate, _sound, _speed, _stopLeft, _stopSpeed,
        _slowFrom, _slowTo, _slowEnter, _slowHold, _slowLeave, _slowAge);

    /// <summary>Continue from a saved state. Restore the parent too.</summary>
    public void Restore(GameClockState state)
    {
        if (state.Before < 0 || state.Units < state.Before || state.Rate < 0 || state.Sound < 0 || state.StopLeft < 0
            || state.SlowEnter < 0 || state.SlowHold < 0 || state.SlowLeave < 0 || state.SlowAge < 0)
            throw new ArgumentOutOfRangeException(nameof(state), $"{state} is not the state of a clock.");
        (_units, _before, _rate, _sound) = (state.Units, state.Before, state.Rate, state.Sound);
        (_speed, _stopLeft, _stopSpeed) = (Check(state.Speed), state.StopLeft, Check(state.StopSpeed));
        (_slowFrom, _slowTo) = (Check(state.SlowFrom), Check(state.SlowTo));
        (_slowEnter, _slowHold, _slowLeave, _slowAge) = (state.SlowEnter, state.SlowHold, state.SlowLeave, state.SlowAge);
    }

    private float Slow()
    {
        if (!Slowed) return 1;
        int left = _slowAge - _slowEnter - _slowHold;
        if (left > 0) return _slowTo + (1 - _slowTo) * Easing.Smooth(left / (float)_slowLeave);
        return _slowAge >= _slowEnter ? _slowTo : _slowFrom + (_slowTo - _slowFrom) * Easing.Smooth(_slowAge / (float)_slowEnter);
    }

    private static int Scale(float speed, int parent) => (int)((long)MathF.Round(speed * One) * parent >> 16);
    private static long Ceiling(long units) => units + One - 1 >> 16;
    private static float Check(float speed) => speed is >= 0 and <= MaxSpeed ? speed
        : throw new ArgumentOutOfRangeException(nameof(speed), $"Expected a speed from 0 to {MaxSpeed}.");
}
