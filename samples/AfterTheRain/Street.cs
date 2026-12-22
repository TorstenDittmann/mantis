using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The measurements of the street in meters. It runs toward -Z in one slow bend, so its far end only comes into
/// view on the way. Positions are given as a distance across from the middle of the street and a Z.
/// </summary>
internal static class Street
{
    public const float North = -66, South = 7, Bend = 64;
    /// <summary>Half of the cobbled lane, and of the whole street between the walls.</summary>
    public const float Lane = 2.6f, HalfWidth = 3.7f;
    /// <summary>The gate tower across the far end and the passage through it.</summary>
    public const float GateFront = -62, GateBack = -66.5f, GateHalf = 1.55f, GateSpring = 2.2f, GateCrown = GateSpring + GateHalf, GateTop = 11.5f;

    /// <summary>Where the middle of the street lies.</summary>
    public static float Middle(float z) => 1.7f * (1 - Cos(Tau * Math.Clamp(-z / Bend, 0, 1)));
    public static Vector3 At(float across, float z, float height = 0) => new(Middle(z) + across, height, z);
    /// <summary>The way the street runs at Z, as a heading. Zero faces -Z.</summary>
    public static float Heading(float z) => Atan2(Middle(z - .05f) - Middle(z + .05f), .1f);

    // ---- Lanterns

    public const int Posts = 8, Ropes = 3;
    /// <summary>The lantern that the rain put out. The traveller lights it again.</summary>
    public const int Dark = 4;
    public const float PostAcross = 2.32f, FlameHeight = 3.28f;
    public static float PostZ(int i) => -3 - 7.6f * i;
    public static Vector3 Flame(int post) => At(PostAcross, PostZ(post), FlameHeight);

    /// <summary>The ropes between the houses, each with a lantern that swings below its middle.</summary>
    public static readonly float[] RopeZ = [-14.5f, -29.8f, -45];
    public const float RopeHeight = 5.35f, RopeDrop = .75f;
    /// <summary>Two swings of different length, driven by what is left of the wind.</summary>
    public static Vector2 Sway(int rope, float seconds) => new(
        .17f * Sin(seconds * 1.9f + rope * 2.1f) + .05f * Sin(seconds * 3.1f + rope),
        .09f * Sin(seconds * 2.3f + rope * 1.3f + 1));
    /// <summary>The hanging lantern's place. Its origin is the flame.</summary>
    public static Matrix4x4 Swinging(int rope, float seconds)
    {
        var sway = Sway(rope, seconds);
        return Matrix4x4.CreateTranslation(0, -RopeDrop, 0) * Matrix4x4.CreateRotationZ(sway.X) * Matrix4x4.CreateRotationX(sway.Y) *
            Matrix4x4.CreateTranslation(At(0, RopeZ[rope], RopeHeight));
    }

    // ---- Things in the way

    /// <summary>Barrels and crates against the walls: across, Z and radius.</summary>
    public static readonly (float Across, float Z, float Radius)[] Barrels =
        [(-3.2f, -9.6f, .36f), (-3.28f, -10.4f, .34f), (3.24f, -26.2f, .36f), (-3.25f, -47.6f, .36f), (-3.2f, -48.45f, .36f), (3.25f, -60.4f, .35f)];
    public static readonly (float Across, float Z, float Size)[] Crates = [(3.2f, -8.1f, .6f), (3.24f, -8.8f, .5f), (-3.2f, -35.9f, .62f), (3.2f, -52.2f, .6f)];

    private static PhysicsBox Box(float x0, float y0, float z0, float x1, float y1, float z1) => PhysicsBox.FromBounds(new(x0, y0, z0), new(x1, y1, z1));

    public static readonly PhysicsBox[] Solids = [.. Build()];

    private static IEnumerable<PhysicsBox> Build()
    {
        yield return Box(-20, -1, North - 20, 24, 0, South + 12);
        // The walls follow the bend in slices a meter deep.
        for (float z = GateFront; z < South; z++)
        {
            float middle = Middle(z + .5f);
            yield return Box(middle - HalfWidth - 3, 0, z, middle - HalfWidth, 9, z + 1);
            yield return Box(middle + HalfWidth, 0, z, middle + HalfWidth + 3, 9, z + 1);
        }
        yield return Box(-9, 0, South, 12, 9, South + 2);
        // The tower stands on both sides of its passage. A gate closes the far end.
        yield return Box(-9, 0, GateBack, -GateHalf, GateTop, GateFront);
        yield return Box(GateHalf, 0, GateBack, 9, GateTop, GateFront);
        yield return Box(-GateHalf, GateCrown, GateBack, GateHalf, GateTop, GateFront);
        yield return Box(-GateHalf, 0, GateBack, GateHalf, GateCrown, GateBack + .3f);
        for (int i = 0; i < Posts; i++)
        {
            var p = At(PostAcross, PostZ(i));
            yield return Box(p.X - .14f, 0, p.Z - .14f, p.X + .14f, 3, p.Z + .14f);
        }
        foreach (var (across, z, r) in Barrels)
        {
            var p = At(across, z);
            yield return Box(p.X - r, 0, z - r, p.X + r, .9f, z + r);
        }
        foreach (var (across, z, s) in Crates)
        {
            var p = At(across, z);
            yield return Box(p.X - s / 2, 0, z - s / 2, p.X + s / 2, s, z + s / 2);
        }
    }

    /// <summary>Roofs that keep the rain off: the gate passage and the awning of the shop.</summary>
    public static readonly WeatherShelter[] Shelters =
        [new(new(-GateHalf - .1f, GateCrown, GateBack), new(GateHalf + .1f, GateTop, GateFront)), new(At(-HalfWidth, ShopZ - 2.1f, 2.6f), At(-HalfWidth + 1.45f, ShopZ + 2.1f, 3.1f))];

    /// <summary>The one shop that is still open, on the left.</summary>
    public const float ShopZ = -20.5f;
}
