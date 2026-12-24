using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Random numbers for gameplay. The same seed gives the same numbers on every runtime, and the whole generator is one
/// number, <see cref="State"/>, which a checkpoint or a save can keep. Create it in OnReset from the game's seed and
/// draw from it in OnTick only: a draw in Draw or in a sound would change what the next tick gets.
/// </summary>
public sealed class SeededRandom
{
    /// <param name="seed">Any number.</param>
    /// <param name="stream">
    /// Separate generators for separate jobs, such as loot and weather, so one more draw for one leaves the other alone.
    /// </param>
    public SeededRandom(int seed, int stream = 0) => State = Mix(Mix((uint)seed + Step) ^ (uint)stream * 0xD6E8FEB86659FD93);

    /// <summary>Everything the generator remembers. Every value is valid. JSON readers may round it, so save it as text or bytes.</summary>
    public ulong State { get; set; }

    private const ulong Step = 0x9E3779B97F4A7C15;

    // SplitMix64.
    private static ulong Mix(ulong z)
    {
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return z ^ (z >> 31);
    }

    /// <summary>64 random bits.</summary>
    public ulong NextBits() => Mix(State = unchecked(State + Step));

    /// <summary>A whole number from 0 up to but excluding <paramref name="count"/>, each equally likely.</summary>
    public int Next(int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        // Reject the few values that would make low numbers more likely.
        uint limit = uint.MaxValue - (uint.MaxValue % (uint)count + 1) % (uint)count;
        uint value;
        do value = (uint)(NextBits() >> 32);
        while (value > limit);
        return (int)(value % (uint)count);
    }

    /// <summary>A whole number from <paramref name="low"/> up to but excluding <paramref name="high"/>.</summary>
    public int Next(int low, int high)
    {
        long count = (long)high - low;
        if (count is < 1 or > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(high), "Expected high above low, by at most int.MaxValue.");
        return low + Next((int)count);
    }

    /// <summary>A number from 0 up to but excluding 1.</summary>
    public float Value() => (NextBits() >> 40) / 16777216f;

    /// <summary>A number from <paramref name="low"/> to <paramref name="high"/>.</summary>
    public float Range(float low, float high)
    {
        if (!float.IsFinite(low) || !float.IsFinite(high)) throw new ArgumentOutOfRangeException(nameof(low), "Expected a finite range.");
        return low + (high - low) * Value();
    }

    /// <summary>True with a probability from 0, never, to 1, always. It draws one number either way.</summary>
    public bool Chance(float probability)
    {
        if (!(probability is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(probability), "Expected a probability from 0 to 1.");
        return Value() < probability;
    }

    /// <summary>One of the items, each equally likely.</summary>
    public T Pick<T>(ReadOnlySpan<T> items) =>
        items.IsEmpty ? throw new ArgumentException("Expected at least one item.", nameof(items)) : items[Next(items.Length)];

    /// <summary>An index, chosen in proportion to its weight. An index with weight zero never comes up.</summary>
    public int PickWeighted(ReadOnlySpan<float> weights)
    {
        double total = 0;
        int last = -1;
        for (int i = 0; i < weights.Length; i++)
        {
            if (!(weights[i] >= 0) || !float.IsFinite(weights[i])) throw new ArgumentException("Expected finite weights of zero or more.", nameof(weights));
            total += weights[i];
            if (weights[i] > 0) last = i;
        }
        if (last < 0) throw new ArgumentException("Expected at least one weight above zero.", nameof(weights));
        double at = Value() * total;
        for (int i = 0; i < last; i++)
            if ((at -= weights[i]) < 0) return i;
        return last;
    }

    /// <summary>Put the items in a random order, each order equally likely.</summary>
    public void Shuffle<T>(Span<T> items)
    {
        for (int i = items.Length - 1; i > 0; i--)
        {
            int j = Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    /// <summary>A point inside a circle of radius 1, spread evenly.</summary>
    public Vector2 InCircle()
    {
        while (true)
        {
            float x = Value() * 2 - 1, y = Value() * 2 - 1;
            if (x * x + y * y <= 1) return new(x, y);
        }
    }

    /// <summary>A point inside a sphere of radius 1, spread evenly.</summary>
    public Vector3 InSphere()
    {
        while (true)
        {
            float x = Value() * 2 - 1, y = Value() * 2 - 1, z = Value() * 2 - 1;
            if (x * x + y * y + z * z <= 1) return new(x, y, z);
        }
    }

    /// <summary>A direction of length 1, every one equally likely.</summary>
    public Vector3 Direction()
    {
        while (true)
        {
            var p = InSphere();
            float square = p.X * p.X + p.Y * p.Y + p.Z * p.Z;
            if (square <= 1e-4f) continue;
            float length = MathF.Sqrt(square);
            return new(p.X / length, p.Y / length, p.Z / length);
        }
    }
}
