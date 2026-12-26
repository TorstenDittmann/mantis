namespace Mantis.Game;

/// <summary>Button events in one tick. Releasing and pressing again can produce two events.</summary>
[Flags]
public enum ButtonGesture { None = 0, Tap = 1, HoldStarted = 2, HoldReleased = 4 }

/// <summary>
/// Give a button two uses, such as tapping to pick up and holding to inspect. Keep one value per button.
/// Copy it with the input state for a checkpoint. Call Reset when cancelling input or replacing the map.
/// </summary>
public record struct TapHold
{
    public TapHold(int holdTicks)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(holdTicks, 1);
        HoldTicks = holdTicks;
    }

    public int HoldTicks { get; }
    /// <summary>Consecutive ticks down, capped at the hold threshold.</summary>
    public int HeldTicks { get; private set; }
    public readonly bool Holding => HoldTicks > 0 && HeldTicks == HoldTicks;

    public void Reset() => HeldTicks = 0;

    /// <summary>
    /// Sample once per tick. The first tick down counts. A press and release between ticks is a tap.
    /// A hold starts once at the threshold and releases without a tap.
    /// </summary>
    public ButtonGesture Advance(ActionFrame frame, int action)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (HoldTicks == 0) throw new InvalidOperationException("Set a positive hold threshold with new TapHold(holdTicks).");
        bool down = frame.Held(action);
        var gesture = ButtonGesture.None;
        if (frame.Released(action))
        {
            if (Holding) gesture = ButtonGesture.HoldReleased;
            else if (HeldTicks > 0 || frame.Pressed(action)) gesture = ButtonGesture.Tap;
            Reset();
        }
        if (!down) Reset();
        else if (HeldTicks < HoldTicks && ++HeldTicks == HoldTicks) gesture |= ButtonGesture.HoldStarted;
        return gesture;
    }
}
