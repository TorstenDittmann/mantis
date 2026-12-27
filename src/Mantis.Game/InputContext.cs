namespace Mantis.Game;

/// <summary>
/// Let a higher-priority context (menu, map or dialog) read a frame and consume selected actions
/// before the next context builds its command. A consumed held button stays blocked through release.
/// A new press after release passes through even if both events fall in the same sample.
/// Chain contexts in priority order using separate output frames. Reset on map replacement.
/// </summary>
public sealed class InputContext
{
    private readonly bool[] _blocked;
    // Negative hides the whole action. Positive skips that many payloads of the old hold.
    private readonly int[] _skip;

    public InputContext(int actions)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(actions);
        _blocked = new bool[actions];
        _skip = new int[actions];
    }

    public void Filter(ActionFrame input, ActionFrame output, ReadOnlySpan<int> consume = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        if (input == output || input.Count != _blocked.Length || output.Count != input.Count)
            throw new ArgumentException("Use distinct frames for the same action map.");
        Array.Clear(_skip);
        foreach (int index in consume)
        {
            if ((uint)index >= input.Count) throw new ArgumentOutOfRangeException(nameof(consume));
            _skip[index] = -1;
        }
        output.ClearTriggers();
        for (int i = 0; i < input.Count; i++)
        {
            var state = input.States[i];
            if (_skip[i] < 0 || (_blocked[i] && !state.PressedAgain))
            {
                _skip[i] = -1;
                _blocked[i] = state.Held;
                output.States[i] = default;
            }
            else if (_blocked[i])
            {
                // Only the old release belongs to the menu. The new press may itself be a tap.
                _skip[i] = state.EarlierTriggers;
                _blocked[i] = false;
                output.States[i] = new() { Held = state.Held, Pressed = true, Released = state.ReleasedAgain, Axis = state.Axis };
            }
            else output.States[i] = state;
        }
        for (int i = 0; i < input.Triggers.Count; i++)
        {
            var trigger = input.Triggers[i];
            ref int skip = ref _skip[trigger.Action];
            if (skip == 0) output.Add(trigger);
            else if (skip > 0) skip--;
        }
    }

    public void Reset() => Array.Clear(_blocked);
    public bool[] Save() => (bool[])_blocked.Clone();
    public void Restore(ReadOnlySpan<bool> blocked)
    {
        if (blocked.Length != _blocked.Length) throw new ArgumentException("Expected one flag per action.", nameof(blocked));
        blocked.CopyTo(_blocked);
    }
}
