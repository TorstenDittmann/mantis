using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Blade;

using Bone = Mantis.Rendering.Bone;

/// <summary>What fingers can do. A pose is how far each joint bends in radians, and how far the fingers spread. The hand comes from Madness.</summary>
internal static class Curls
{
    // Thumb: around the palm, toward it, and its two joints. Then three joints for each finger, and how far they spread.
    public const int Size = 17;
    private static readonly Dictionary<string, float[]> Poses = new()
    {
        ["loose"] = [.35f, .10f, .20f, .20f, .25f, .35f, .20f, .32f, .42f, .24f, .38f, .48f, .28f, .42f, .52f, .30f, .55f],
        ["open"] = [-.10f, -.25f, .02f, .05f, .02f, .10f, .05f, .0f, .10f, .05f, .02f, .12f, .06f, .05f, .14f, .08f, 1.25f],
        ["flat"] = [-.05f, .05f, .02f, .05f, .02f, .05f, .02f, .02f, .05f, .02f, .02f, .05f, .02f, .02f, .05f, .02f, .55f],
        // Around the grip of the katana. The little finger holds, the index finger only touches.
        ["right"] = [.98f, .02f, .38f, .42f, .78f, 1.02f, .52f, .98f, 1.20f, .62f, 1.08f, 1.26f, .66f, 1.14f, 1.28f, .70f, .05f],
        ["left"] = [.98f, .06f, .42f, .48f, .92f, 1.12f, .58f, 1.02f, 1.22f, .64f, 1.08f, 1.26f, .66f, 1.14f, 1.28f, .70f, .02f],
        // The moment before a blow lands: every finger wrings the silk.
        ["wring"] = [1.04f, .08f, .48f, .56f, 1.00f, 1.20f, .62f, 1.08f, 1.26f, .66f, 1.13f, 1.30f, .68f, 1.18f, 1.32f, .72f, 0],
        ["strip"] = [.95f, .12f, .30f, .20f, .35f, .42f, .20f, .55f, .62f, .32f, .92f, 1.02f, .60f, 1.05f, 1.10f, .66f, .12f],
        ["handle"] = [.90f, .15f, .45f, .50f, 1.10f, 1.30f, .72f, 1.14f, 1.34f, .74f, 1.18f, 1.36f, .74f, 1.22f, 1.36f, .74f, 0],
    };
    public static IEnumerable<string> Names => Poses.Keys;
    public static float[] Of(string pose) => Poses.TryGetValue(pose, out var found) ? found : Poses["loose"];
    private static readonly float[] Fan = [-42, -9, -2, 5, 13];

    public static void Fill(Bone[] bones, ReadOnlySpan<float> curl)
    {
        float spread = curl[16];
        // The thumb swings around the ball of the hand, and bends in a plane of its own.
        var way = new Vector3(-.649f, -.242f, -.721f); var up = new Vector3(-.62f, .78f, 0); up = Vector3.Normalize(up - way * Vector3.Dot(up, way)); var bend = Vector3.Cross(way, up);
        bones[4] = bones[4] with { Rotation = Turn(Vector3.UnitZ, curl[0] * .85f) * Turn(Vector3.UnitY, -curl[1]) * Turn(bend, -.25f * curl[0]) };
        bones[5] = bones[5] with { Rotation = Turn(bend, -curl[2]) }; bones[6] = bones[6] with { Rotation = Turn(bend, -curl[3]) };
        for (int f = 1; f < 5; f++)
        {
            float fan = Fan[f] * MathF.PI / 180; var side = new Vector3(MathF.Cos(fan), 0, MathF.Sin(fan)); int b = 4 + f * 3, k = 1 + f * 3;
            bones[b] = bones[b] with { Rotation = Turn(Vector3.UnitY, fan * (1 - spread)) * Turn(side, -curl[k]) }; bones[b + 1] = bones[b + 1] with { Rotation = Turn(side, -curl[k + 1]) }; bones[b + 2] = bones[b + 2] with { Rotation = Turn(side, -curl[k + 2]) };
        }
    }
    private static Quaternion Turn(Vector3 axis, float angle) => Quaternion.CreateFromAxisAngle(axis, angle);
}
