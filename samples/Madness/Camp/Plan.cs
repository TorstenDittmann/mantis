using System.Numerics;

namespace MantisProject;

/// <summary>
/// Where everything stands in Lake's camp, for chapters 3, 4, 6, 11 and 14. Metres from the middle of the camp. North is -Z, where the mountains
/// are and where the wind comes from, and heights come from the ground.
/// </summary>
internal static class Plan
{
    public static readonly Vector3 Lab = new(-14, 0, -20), Mess = new(0, 0, -17), Wireless = new(-20, 0, -6), Stores = new(8, 0, -6), Fuel = new(24, 0, 34), Corral = new(34, 0, 14), Cairn = new(-30, 0, -14), Flag = new(-2, 0, 0);
    public const float CorralRadius = 7;
    /// <summary>The men sleep in these four.</summary>
    public static readonly Vector3[] Bunks = [new(-27, 0, 3), new(-20, 0, 9), new(-11, 0, 13), new(-2, 0, 14)];
    /// <summary>The eight that are whole lie here under a tarpaulin, and the broken ones beside them.</summary>
    public static Vector3 Specimen(int i) => new(-26 - i % 4 * 2.2f, 0, -26 - i / 4 * 3);
    /// <summary>Two and two behind their wall, with their noses to the north. A wing is 27 metres.</summary>
    public static Vector3 Plane(int i) => new(-15 + i % 2 * 29 + i / 2 * 14, 0, 47 + i / 2 * 22);
    /// <summary>The way to the boring is marked with poles.</summary>
    public static readonly Vector3[] Poles = [.. Enumerable.Range(1, 11).Select(i => new Vector3(-24 - i * 11.6f, 0, -22 - i * 18.4f))];
    /// <summary>The way of the last sledge in chapter 4: around the broken ice, from the south, so that whoever pulls has the mountains before him all the way.</summary>
    public static readonly Vector3[] Trail = [.. Enumerable.Range(0, 8).Select(i => new Vector3(-104 + i * 8.6f, 0, 184 - i * 23)), new(-36, 0, 3), new(-27, 0, -9.5f), new(-22, 0, -20)];
    /// <summary>The poles with flags stand to the right of the way, a few steps behind each of its bends, so that no sledge drives over them and none hides what one sees.</summary>
    public static readonly Vector3[] Flags = [.. Trail[..^3].Select((at, i) => { var way = Vector3.Normalize(Trail[i + 1] - at); return at + way * 5.5f + new Vector3(-way.Z, 0, way.X) * 2.6f; })];
    /// <summary>Six graves behind the camp.</summary>
    public static Vector3 Grave(int i) => new(-40 - i % 3 * 5, 0, -34 - i / 3 * 6);
}

/// <summary>A tent that one can stand in: a ridge along its length, walls of canvas between poles, and a door.</summary>
/// <param name="Turn">Which way its length runs, in radians to the right of east.</param>
/// <param name="Door">The sheet that is the door, such as "b1" or "e".</param>
internal sealed record TentPlan(string Name, Vector3 At, float Long, float Wide, float Turn, string Door, int Bays)
{
    public const float Wall = 1.8f, Ridge = 2.95f;
    public static readonly TentPlan Lab = new("lab", Plan.Lab, 6, 4.6f, MathF.PI / 2, "e", 2), Mess = new("mess", Plan.Mess, 9, 5.2f, 0, "b1", 3), Wireless = new("wireless", Plan.Wireless, 3.4f, 3.2f, 0, "e", 1);
    public static readonly TentPlan[] All = [Lab, Mess, Wireless];
    /// <summary>From the tent's own frame, where X runs along the ridge and Z to the long side "b", into the camp's.</summary>
    public Vector3 Out(Vector3 at) { var (s, c) = Exact.SinCos(Turn); return At + new Vector3(at.X * c - at.Z * s, at.Y, at.X * s + at.Z * c); }
    /// <summary>The walls: "a" is the long side to the north or east, "b" the other, "w" and "e" the ends. From one foot to the other, seen from outside left to right.</summary>
    public IEnumerable<(string Name, Vector3 From, Vector3 To)> Walls()
    {
        float x = Long / 2, z = Wide / 2, bay = Long / Bays;
        for (int i = 0; i < Bays; i++) { yield return ($"a{i}", Out(new(-x + (i + 1) * bay, 0, -z)), Out(new(-x + i * bay, 0, -z))); yield return ($"b{i}", Out(new(-x + i * bay, 0, z)), Out(new(-x + (i + 1) * bay, 0, z))); }
        yield return ("w", Out(new(-x, 0, -z)), Out(new(-x, 0, z))); yield return ("e", Out(new(x, 0, z)), Out(new(x, 0, -z)));
    }
}

/// <summary>A wall of snow blocks that grows by courses. The men build it in chapter 4, and what is left of it stands in chapter 6.</summary>
internal sealed record WallPlan(string Name, Vector3[] Path)
{
    public const int Most = 5; public const float Course = .38f, Thick = .46f;
    private static Vector3 Ring(float degrees) { var (s, c) = Exact.SinCos(degrees * Math.PI / 180); return Plan.Corral + new Vector3(s * Plan.CorralRadius, 0, -c * Plan.CorralRadius); }
    /// <summary>The corral is open to the south, where a sledge closes it. The walls for the tents and the planes stand to the north of them.</summary>
    public static readonly WallPlan Dogs = new("dogs", [.. Enumerable.Range(0, 15).Select(i => Ring(-155 + i * 310 / 14f))]), Tents = new("tents", [new(-20, 0, -25), new(-13, 0, -26), new(-6, 0, -24), new(1, 0, -23), new(7.5f, 0, -21.5f)]), Planes = new("planes", [new(-22, 0, 37), new(-16, 0, 34), new(-6, 0, 33.4f), new(4, 0, 33.4f), new(14, 0, 34), new(20, 0, 37)]);
    public static readonly WallPlan[] All = [Dogs, Tents, Planes];
    /// <summary>Where the blocks for a wall are cut.</summary>
    public static Vector3 Quarry(string wall) => wall switch { "dogs" => new(29, 0, 2), "tents" => new(-2, 0, -29), _ => new(6, 0, 28) };
    /// <summary>How many metres along the wall the point lies that is nearest to a place. Its last half metre is left out.</summary>
    public float Along(Vector3 to)
    {
        float best = float.MaxValue, found = 0, gone = 0; for (int i = 0; i + 1 < Path.Length; i++) { float x = Path[i + 1].X - Path[i].X, z = Path[i + 1].Z - Path[i].Z, far = MathF.Sqrt(x * x + z * z), t = Math.Clamp(((to.X - Path[i].X) * x + (to.Z - Path[i].Z) * z) / (far * far), 0, 1), dx = Path[i].X + x * t - to.X, dz = Path[i].Z + z * t - to.Z; if (dx * dx + dz * dz < best) (best, found) = (dx * dx + dz * dz, gone + far * t); gone += far; }
        return Math.Clamp(found, .5f, gone - .5f);
    }
    public Vector3 At(float along)
    {
        for (int i = 0; i + 1 < Path.Length; i++) { var way = Path[i + 1] - Path[i]; float far = Exact.Length(way); if (along <= far || i + 2 == Path.Length) return Path[i] + Exact.Scale(way, Math.Clamp(along / far, 0, 1)); along -= far; } return Path[0];
    }
    public Vector3 Middle => Path[Path.Length / 2];
    /// <summary>How many courses stand by what has happened.</summary>
    public int Courses(HashSet<string> facts) { for (int n = Most; n > 0; n--) if (facts.Contains($"walls.{Name}.{n}")) return n; return facts.Contains("night.walls") ? 3 : facts.Contains("night.hauled") || facts.Contains("night.cut") ? 1 : 0; }
}
