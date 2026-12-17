using System.Text;

namespace Mantis.Game;

/// <summary>Queues committed characters while a command game is editing a line.</summary>
public sealed class TextInputQueue
{
    public const int Capacity = 256;
    private readonly Queue<Rune> _pending = new();

    internal static bool Allowed(Rune scalar) => scalar.Value is '\b' or '\n' or 27 ||
        !Rune.IsControl(scalar) && scalar.Value is not (0x2028 or 0x2029);

    /// <summary>Ignore non-printing controls in pasted text and reserve one slot for submitting or cancelling.</summary>
    public void Append(string committed)
    {
        foreach (var scalar in committed.EnumerateRunes())
        {
            if (_pending.Count >= Capacity - 1) break;
            if (!Rune.IsControl(scalar) && Allowed(scalar)) _pending.Enqueue(scalar);
        }
    }

    public void Backspace()
    {
        if (_pending.Count < Capacity - 1) _pending.Enqueue(new('\b'));
    }

    public void Submit()
    {
        if (_pending.Count < Capacity) _pending.Enqueue(new('\n'));
    }

    public void Cancel()
    {
        _pending.Clear();
        _pending.Enqueue(new(27));
    }

    public Rune Take() => _pending.TryDequeue(out var scalar) ? scalar : default;
    public void Clear() => _pending.Clear();
}
