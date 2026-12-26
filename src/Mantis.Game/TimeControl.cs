using Mantis.Core;

namespace Mantis.Game;

/// <summary>
/// Opt in to rewinding, instant replays and a frozen world in live play. The session keeps recent checkpoints and
/// inputs within <see cref="Rewinding"/>. See docs/rewind.md.
/// </summary>
public interface IRewindableGame : ICheckpointableGame
{
    /// <summary>How far play can go back and how much memory that may take. The session reads it when live play starts.</summary>
    RewindSettings Rewinding => RewindSettings.Default;

    /// <summary>
    /// Called before every live tick, also once the game is complete. Read the player's <see cref="TimeControl.Command"/>
    /// or <see cref="TimeControl.Input"/>, and call <see cref="TimeControl.Rewind"/>, <see cref="TimeControl.Replay"/> or
    /// <see cref="TimeControl.Hold"/>. If you call none, play goes on. Leave the simulation alone here. This is not
    /// part of the recording, and following a recording never calls it.
    /// </summary>
    void Direct(TimeControl time);

    /// <summary>Loops to hear while time goes back or stands still, such as a tape hiss. The game's own loops are silent then.</summary>
    void TimeLoops(AudioLoops loops) { }
}

/// <summary>
/// Optional game-owned deltas for the live rewind buffer. Each delta refers directly to a full
/// checkpoint, never to another delta. Include removals and reused IDs. Return null to request a
/// full checkpoint when a delta would be inefficient. Restore both the base and its changes.
/// </summary>
public interface IDeltaRewindGame : IRewindableGame
{
    byte[]? CaptureDelta(ReadOnlySpan<byte> basis);
    void RestoreDelta(ReadOnlySpan<byte> basis, ReadOnlySpan<byte> changes);
}

/// <summary>Limits of the rewind buffer.</summary>
public sealed record RewindSettings
{
    public static RewindSettings Default { get; } = new();

    /// <summary>The longest way back.</summary>
    public float Seconds { get; init; } = 10;
    /// <summary>
    /// Ticks between two checkpoints. Going back runs at most this many ticks at once to rebuild the ones in between. A
    /// smaller number costs memory, and a larger one costs time while rewinding.
    /// </summary>
    public int Interval { get; init; } = 10;
    /// <summary>For IDeltaRewindGame, retain a full snapshot every N checkpoints. One disables deltas.</summary>
    public int FullEvery { get; init; } = 8;
    /// <summary>
    /// Most bytes to keep for checkpoints and inputs, see <see cref="GameSession.RewindBytes"/>. When it is
    /// full, the oldest checkpoints go and the way back gets shorter.
    /// </summary>
    public long MaxBytes { get; init; } = 32 * 1024 * 1024;

    internal int Ticks => (int)MathF.Ceiling(Seconds * Game.TicksPerSecond);

    internal void Validate()
    {
        if (!(Seconds is > 0 and <= 600)) throw new ArgumentOutOfRangeException(nameof(Seconds), "Expected more than 0 and at most 600 seconds.");
        if (Interval is < 1 or > 600) throw new ArgumentOutOfRangeException(nameof(Interval), "Expected 1 to 600 ticks.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(FullEvery);
        ArgumentOutOfRangeException.ThrowIfNegative(MaxBytes);
    }
}

/// <summary>What time does in live play.</summary>
public enum TimeMode
{
    /// <summary>The game advances one tick at a time.</summary>
    Play,
    /// <summary>Time goes back. Play continues from wherever it stops.</summary>
    Rewind,
    /// <summary>The last seconds play again. Afterwards the game continues where it was.</summary>
    Replay,
    /// <summary>The world stands still.</summary>
    Hold
}

/// <summary>
/// Turns time in live play and tells Draw what it does. Give orders in <see cref="IRewindableGame.Direct"/> and read the
/// rest anywhere outside the simulation. Ticks must not read it, because a recording has no rewinds in it.
/// </summary>
public sealed class TimeControl
{
    public const float MaxRewindSpeed = 16, MinReplaySpeed = 1f / 16;

    internal bool Directing, WantsHold, WantsStop;
    internal float? WantsRewind;
    internal (float Seconds, float Speed)? WantsReplay;
    // Moments in ticks that the current host tick shows: from the end of the last one to its own end.
    internal double From, To;
    // Counts restarts, so the audio player knows when its memory is of another run.
    internal int Run;

    internal TimeControl() { }

    /// <summary>The player's input for the coming tick in a <see cref="CommandGame"/>, or the first player's of several.</summary>
    public PlayerCommand Command { get; internal set; }
    /// <summary>Everyone's input for the coming tick in a <see cref="PartyGame"/>. Time turns for all of them.</summary>
    public PartyCommand Party { get; internal set; }
    /// <summary>The player's input for the coming tick in a game with simple inputs.</summary>
    public GameInput Input { get; internal set; }

    public TimeMode Mode { get; internal set; }
    /// <summary>Ticks that play can go back right now. It shrinks while rewinding.</summary>
    public int Available { get; internal set; }
    /// <summary>
    /// How often the player went back since the start of the game. It counts up when a rewind begins. A rewind does not
    /// take it back, so use it to limit or show rewinds.
    /// </summary>
    public int Rewinds { get; internal set; }
    /// <summary>The first and last tick of the running replay, or of the last one.</summary>
    public int ReplayStart { get; internal set; }
    public int ReplayEnd { get; internal set; }
    /// <summary>Speed of the running rewind or replay in ticks per tick, 0 while held and 1 in play.</summary>
    public float Speed { get; internal set; } = 1;
    /// <summary>
    /// Counts jumps: the start and the end of a replay. Add it to <see cref="Mantis.Rendering.Scene.CameraShot"/> when the
    /// camera changes with them. Hosts already restart the picture's history.
    /// </summary>
    public int Cuts { get; internal set; }

    /// <summary>
    /// How far the current host tick is, from 0 to 1, also while the world stands still. Draw a <see cref="Mantis.Rendering.FreeCamera"/>
    /// with it. The world itself uses the blend that Draw receives.
    /// </summary>
    public float Blend { get; internal set; } = 1;

    /// <summary>
    /// Go back in this tick. Call it in every tick for as long as the player holds the button. A speed of 1 goes back as fast
    /// as play went, 2 twice as fast, and 0 waits. It stops at the oldest tick that is kept. During a replay it goes back
    /// from the tick where play stopped.
    /// </summary>
    public void Rewind(float speed = 1)
    {
        Check();
        if (!(speed is >= 0 and <= MaxRewindSpeed))
            throw new ArgumentOutOfRangeException(nameof(speed), $"Expected a speed from 0 to {MaxRewindSpeed}.");
        WantsRewind = speed;
    }

    /// <summary>
    /// Play the last seconds again, up to now, then return to play. One call runs the whole replay. Calling it again
    /// starts over. The simulation ends exactly where it was. Choose the camera in Draw while <see cref="Mode"/> is
    /// <see cref="TimeMode.Replay"/>.
    /// </summary>
    /// <param name="seconds">Game time to show. Shorter if less is kept.</param>
    /// <param name="speed">From 1/16 to 1, for slow motion. Sound slows down with it.</param>
    public void Replay(float seconds, float speed = 1)
    {
        Check();
        if (!(seconds > 0) || !float.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds), "Expected a finite time above zero.");
        if (!(speed is >= MinReplaySpeed and <= 1))
            throw new ArgumentOutOfRangeException(nameof(speed), $"Expected a speed from {MinReplaySpeed} to 1.");
        WantsReplay = (seconds, speed);
    }

    /// <summary>End the replay now and return to play. The rest of its ticks run at once, unseen.</summary>
    public void EndReplay()
    {
        Check();
        WantsStop = true;
    }

    /// <summary>Stand still in this tick, for a photo mode or a pause. It also pauses a replay.</summary>
    public void Hold()
    {
        Check();
        WantsHold = true;
    }

    private void Check()
    {
        if (!Directing) throw new InvalidOperationException("Give orders to time in IRewindableGame.Direct.");
    }

    internal void Restart(int tick)
    {
        Run++;
        Mode = TimeMode.Play;
        Available = Rewinds = ReplayStart = ReplayEnd = 0;
        Speed = Blend = 1;
        From = Math.Max(0, tick - 1);
        To = tick;
        Clear();
    }

    internal void Clear()
    {
        WantsRewind = null;
        WantsReplay = null;
        WantsHold = WantsStop = false;
    }
}
