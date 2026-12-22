using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>A quarter of a pointed or round arch: it starts upright at the pillar, a stilt above the capital, and turns about a centre inside the span.</summary>
/// <param name="Half">Half of the span.</param>
/// <param name="Radius">Equal to Half for a round arch, larger for a pointed one.</param>
internal readonly record struct Bow(float Half, float Radius, float Stilt)
{
    /// <summary>Radians from the springing to the crown.</summary>
    public float Sweep => Acos(1 - Half / Radius);
    public float Rise => Stilt + Sqrt(Max(0, Radius * Radius - (Radius - Half) * (Radius - Half)));
    /// <summary>Height above the capital, this far from the middle of the span.</summary>
    public float Height(float fromMiddle)
    {
        float inward = Radius - Half + Abs(fromMiddle); return inward >= Radius ? 0 : Stilt + Sqrt(Radius * Radius - inward * inward);
    }
}

/// <summary>One bay of vaulting over a rectangle, seen from its middle: two crossing ribs, an arch along each side and four shells between them.</summary>
/// <param name="X">Half of its width.</param>
/// <param name="Z">Half of its depth.</param>
/// <param name="Across">The arch over the two sides that run along X.</param>
/// <param name="Along">The arch over the two sides that run along Z.</param>
internal sealed record Vault(float X, float Z, Bow Diagonal, Bow Across, Bow Along)
{
    /// <summary>Height of the shell's underside above the capitals. Works in one quarter and mirrors the others.</summary>
    public float Height(float x, float z)
    {
        x = Min(Abs(x), X); z = Min(Abs(z), Z); float u = x / X, v = z / Z, reach = Sqrt(X * X + Z * Z);
        // Toward the arch along Z the courses run between that arch and the rib at the same z, and the other way round.
        float rib = Diagonal.Height(Max(u, v) * reach), far = v >= u ? Across.Height(x) : Along.Height(z), low = Min(u, v), high = Max(u, v);
        rib = v >= u ? Diagonal.Height(u * reach) : Diagonal.Height(v * reach); float t = low >= .9999f ? 0 : (high - low) / (1 - low);
        return rib + (far - rib) * t + .16f * (1 - low) * t * (1 - t) * 4;
    }
}

/// <summary>The measures of the great hall that its stones and its rules share. Heights count from the hall's floor.</summary>
internal static class HallPlan
{
    public const float Drum = .62f, Base = 1.12f, Capital = 1.05f; public const int Drums = 13;
    /// <summary>Where the ribs leave the capitals.</summary>
    public const float Spring = Base + Drums * Drum + Capital;
    public static readonly Vault Nave = new(8, 4, new(8.9443f, 8.9443f, 0), new(8, 9, 0), new(4, 8, .5f));
    public static readonly Vault Aisle = new(3.5f, 4, new(5.3151f, 5.3151f, 1.9f), new(3.5f, 7, 1.15f), new(4, 8, .5f));
    /// <summary>The last bay, over the throne. It is deeper and rises above the others.</summary>
    public static readonly Vault Choir = new(8, 6, new(10, 10, 0), new(8, 9, 0), new(6, 9, 0));
    public static readonly Vault ChoirAisle = new(3.5f, 6, new(6.9462f, 6.9462f, .55f), new(3.5f, 7, 1.15f), new(6, 9, 0));
    /// <summary>The shell of a quarter of a bay is cut into pieces around these points, counted from the middle of the bay.</summary>
    public static readonly Dictionary<string, Vector2[]> Seeds = new()
    {
        ["nave"] = [new(1.0f, 2.9f), new(1.2f, .9f), new(3.4f, 3.2f), new(3.3f, 1.1f), new(5.6f, 3.5f), new(5.7f, .9f), new(7.2f, 2.5f)], ["aisle"] = [new(.8f, 2.9f), new(.9f, .9f), new(2.6f, 1.0f), new(2.5f, 2.9f)],
        ["choir"] = [new(1.0f, 4.4f), new(1.2f, 1.3f), new(3.4f, 4.8f), new(3.3f, 1.6f), new(5.6f, 5.2f), new(5.7f, 1.4f), new(7.1f, 3.7f)], ["choir_aisle"] = [new(.8f, 4.4f), new(.9f, 1.4f), new(2.6f, 1.5f), new(2.5f, 4.4f)],
    };
    /// <summary>Thickness of the shells.</summary>
    public const float Shell = .24f;
}
