using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>
/// Something that pushes plants away from <paramref name="Position"/> on the ground. A strength of 1 moves a vertex by
/// the contact amount its vertex function passes to windBend, and a negative one pulls it back.
/// </summary>
public readonly record struct PlantContact(Vector3 Position, float Radius, float Strength);

/// <summary>
/// Remembers where bodies and blasts pressed plants down, so that they spring back afterwards. Call
/// <see cref="Touch"/> and <see cref="Blast"/> during a tick and <see cref="Step"/> at its end, and pass
/// <see cref="At"/> to <c>Scene.PlantContacts</c> when drawing. See docs/wind.md.
/// </summary>
public sealed class PlantContacts
{
    /// <summary>Most contacts one frame draws. <see cref="At"/> returns those nearest to the eye.</summary>
    public const int Limit = 32;
    /// <summary>Most contacts remembered. The oldest go first.</summary>
    public const int Capacity = 256;
    // Ticks a plant takes to yield to a body, and a blast to reach its radius.
    private const float Yield = 6;

    [StructLayout(LayoutKind.Sequential)]
    private record struct Print(Vector3 Position, float Radius, float Strength, int First, int Last, int Blast);

    private readonly List<Print> _prints = [];
    private readonly float _recovery;
    private int _tick;

    /// <param name="recovery">Seconds until a plant mostly stands again. It overshoots a little on the way.</param>
    public PlantContacts(float recovery = 1.2f)
    {
        if (!(recovery is > 0 and <= 600)) throw new ArgumentOutOfRangeException(nameof(recovery), "Expected seconds in (0, 600].");
        _recovery = recovery * 60;
    }

    /// <summary>Contacts that still press or recover.</summary>
    public int Count => _prints.Count;

    /// <summary>A body stands here in this tick. Call it every tick for each body near plants.</summary>
    public void Touch(Vector3 feet, float radius, float strength = 1)
    {
        Check(feet, radius, strength);
        // A slow body keeps pressing the same print. A new one starts once it is half a radius away.
        for (int i = _prints.Count - 1; i >= 0; i--)
        {
            var print = _prints[i];
            if (print.Blast != 0 || print.Last < _tick - 1 || print.Radius != radius || print.Strength != strength ||
                Vector3.DistanceSquared(print.Position, feet) > radius * radius / 4) continue;
            _prints[i] = print with { Last = _tick };
            return;
        }
        Add(new(feet, radius, strength, _tick, _tick, 0));
    }

    /// <summary>An explosion or a gust from a rotor, once, in the tick it happens.</summary>
    public void Blast(Vector3 center, float radius, float strength = 2)
    {
        Check(center, radius, strength);
        Add(new(center, radius, strength, _tick, _tick, 1));
    }

    /// <summary>End the tick.</summary>
    public void Step()
    {
        _tick++;
        for (int i = 0, kept = 0; ; i++)
        {
            if (i == _prints.Count)
            {
                _prints.RemoveRange(kept, i - kept);
                break;
            }
            if (_tick - _prints[i].Last <= 2 * _recovery + Yield) _prints[kept++] = _prints[i];
        }
    }

    public void Clear()
    {
        _prints.Clear();
        _tick = 0;
    }

    /// <summary>
    /// The contacts to draw between the previous tick (blend 0) and the current one (1), nearest to the eye first.
    /// </summary>
    public PlantContact[] At(Vector3 eye, float blend = 1)
    {
        // Step already moved on to the tick to come.
        float now = _tick - 2 + blend;
        var list = new List<(float Distance, int Order, PlantContact Contact)>(_prints.Count);
        for (int i = 0; i < _prints.Count; i++)
        {
            var print = _prints[i];
            float since = now - print.First, idle = MathF.Max(now - print.Last, 0);
            if (since <= 0) continue;
            float ramp = Smooth(since / Yield), radius = print.Radius;
            if (print.Blast != 0) radius *= .3f + .7f * ramp;
            // A damped spring that ends at zero.
            float t = idle / _recovery;
            float strength = print.Strength * ramp * MathF.Exp(-3 * t) * MathF.Cos(4.5f * t) * (1 - Smooth(t - 1));
            if (strength == 0) continue;
            float distance = MathF.Max(Vector3.Distance(eye, print.Position) - print.Radius, 0);
            list.Add((distance, i, new(print.Position, radius, strength)));
        }
        list.Sort(static (a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
        if (list.Count > Limit) list.RemoveRange(Limit, list.Count - Limit);
        return [.. list.Select(static item => item.Contact)];
    }

    /// <summary>The state for a game's checkpoint.</summary>
    public byte[] Save()
    {
        var data = new byte[4 + _prints.Count * Unsafe.SizeOf<Print>()];
        MemoryMarshal.Write(data, _tick);
        MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(_prints)).CopyTo(data.AsSpan(4));
        return data;
    }

    /// <summary>Continue from <see cref="Save"/>.</summary>
    public void Load(ReadOnlySpan<byte> data)
    {
        int size = Unsafe.SizeOf<Print>();
        if (data.Length < 4 || (data.Length - 4) % size != 0 || (data.Length - 4) / size > Capacity)
            throw new ArgumentException("Expected saved plant contacts.", nameof(data));
        _tick = MemoryMarshal.Read<int>(data);
        _prints.Clear();
        for (int at = 4; at < data.Length; at += size) _prints.Add(MemoryMarshal.Read<Print>(data[at..]));
    }

    private void Add(Print print)
    {
        if (_prints.Count == Capacity) _prints.RemoveAt(0);
        _prints.Add(print);
    }

    private static void Check(Vector3 position, float radius, float strength)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z) ||
            !(radius > 0) || !float.IsFinite(radius) || !float.IsFinite(strength))
            throw new ArgumentException("Expected a finite position and strength and a positive radius.");
    }

    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
