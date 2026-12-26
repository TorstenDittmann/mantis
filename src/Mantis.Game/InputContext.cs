namespace Mantis.Game;

/// <summary>
/// Let a higher-priority context (menu, map or dialog) read a frame and consume selected actions
/// before the next context builds its command. A consumed held button stays blocked through release.
/// Chain contexts in priority order using separate output frames. Reset on map replacement.
/// </summary>
public sealed class InputContext
{
    private readonly bool[] _blocked;
    private readonly bool[] _consumed;

    public InputContext(int actions)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(actions);
        _blocked = new bool[actions];
        _consumed = new bool[actions];
    }

    public void Filter(ActionFrame input, ActionFrame output, ReadOnlySpan<int> consume = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        if (input == output || input.Count != _blocked.Length || output.Count != input.Count)
            throw new ArgumentException("Use distinct frames for the same action map.");
        _blocked.CopyTo(_consumed, 0);
        foreach (int index in consume)
        {
            if ((uint)index >= input.Count) throw new ArgumentOutOfRangeException(nameof(consume));
            _consumed[index] = true;
        }
        output.Clear();
        for (int i = 0; i < input.Count; i++)
        {
            if (_consumed[i]) _blocked[i] = input.Held(i);
            else output.Set(i, input.Held(i), input.Pressed(i), input.Released(i), input.Axis(i));
        }
        for (int i = 0; i < input.Triggers.Count; i++)
        {
            var trigger = input.Triggers[i];
            if (!_consumed[trigger.Action]) output.Add(trigger);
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
