using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The hall between the last cracked arch and the vault. Here the two turn round, and what follows them stands in the mouth of the tunnel like a train in a
/// station. The makers set three frames around that mouth, each one larger, and piers that carry the roof.
/// </summary>
internal sealed class LastHall
{
    private static Path Way => Burrows.Out;
    /// <summary>The middle of the hall in metres along the way out.</summary>
    public const float Middle = 71.4f;
    private static readonly Vector3 s_middle = Way.At(Middle), s_half = new(4.3f, 3.35f, 5.7f); private static readonly float s_slope = (Way.At(Middle + 4).Y - Way.At(Middle - 4).Y) / (Way.At(Middle + 4).Z - Way.At(Middle - 4).Z);

    /// <summary>How far a point is from the walls of the hall, less than 0 inside. Its floor climbs with the way.</summary>
    public static float Field(Vector3 p)
    {
        const float round = 1.3f; float x = MathF.Abs(p.X - s_middle.X) - s_half.X + round, z = MathF.Abs(p.Z - s_middle.Z) - s_half.Z + round, y = MathF.Abs(p.Y - s_middle.Y - s_slope * (p.Z - s_middle.Z) - s_half.Y) - s_half.Y + round, qx = MathF.Max(x, 0), qy = MathF.Max(y, 0), qz = MathF.Max(z, 0);
        return MathF.Sqrt(qx * qx + qy * qy + qz * qz) + MathF.Min(MathF.Max(x, MathF.Max(y, z)), 0) - round;
    }

    private static Marks.Block Put(float s, float x, float y, float turn, Vector3 half, float raw, float yaw = 0)
    {
        Vector3 right = Way.Right(s), way = -Way.Way(s); var (sy, cy) = SinCos(yaw); (right, way) = (Scale(right, cy) + Scale(way, sy), Scale(way, cy) - Scale(right, sy)); var (sin, cos) = SinCos(turn); var side = Way.Right(s);
        return new(Way.At(s) + Scale(side, x) + new Vector3(0, y, 0), Scale(right, cos) + new Vector3(0, sin, 0), Scale(right, -sin) + new Vector3(0, cos, 0), way, half, raw);
    }
    private static Marks.Block[]? s_blocks; private static Marks.Block[] Blocks => s_blocks ??= [.. Lie()];
    private static IEnumerable<Marks.Block> Lie()
    {
        // Three frames around the mouth, each with straight sides and a roof of two slopes, and each half a metre nearer to who looks back.
        for (int k = 0; k < 3; k++)
        {
            float s = 66.15f + k * .52f, wide = 2.42f + k * .56f, wall = 2.55f + k * .42f, top = 4.75f + k * .55f, thick = .30f; int n = 3; float jolt = k * 1.7f;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < n; i++) { float high = (wall + .5f) / n; yield return Put(s, side * (wide + thick), -.5f + high * (i + .5f), .012f * MathF.Sin(jolt + i * 2 + side), new(thick, high / 2 - .012f, .27f), (k * 5 + i * 3 + side) % 4 == 0 ? 1.4f : .4f); }
                // The slopes lean against each other over the middle.
                float run = wide + thick, rise = top - wall, length = MathF.Sqrt(run * run + rise * rise), lean = side * -MathF.Atan2(rise, run); for (int i = 0; i < 2; i++) { float at = (i + .5f) / 2; if (k == 2 && side > 0 && i == 1) continue; yield return Put(s, side * run * (1 - at), wall + thick * .6f + rise * at, lean, new(length / 4 - .012f, thick, .27f), i == 1 ? .8f : .4f); }
            }
        }
        // What is missing in the third frame lies below it.
        yield return Put(67.75f, 2.45f, .26f, .10f, new(.80f, .27f, .26f), 1.8f, .7f);
        // The piers with their beams. One pier has lost its head.
        foreach (float s in (float[])[70.3f, 74.0f]) for (int side = -1; side <= 1; side += 2)
        {
            bool broken = s > 72 && side < 0; int n = broken ? 3 : 6; for (int i = 0; i < n; i++) { float big = i == 0 ? .62f : i == 5 ? .60f : .47f - .012f * i; yield return Put(s, side * 3.35f, .30f + i * 1.05f, 0, new(big, .535f, big), broken && i == n - 1 ? 2.6f : (i + side) % 3 == 0 ? .9f : .3f, .05f * MathF.Sin(i * 2.7f + s + side)); }
            if (broken) { yield return Put(s - 1.5f, side * 2.75f, .42f, .12f, new(.45f, .52f, .45f), 2.2f, .9f); yield return Put(s + .4f, side * 2.45f, .28f, -.5f, new(.30f, .34f, .28f), 2.4f, 2.1f); }
        }
        yield return Put(70.3f, 0, 6.22f, .008f, new(3.9f, .36f, .42f), .8f);
    }

    public static void Lay(Level level)
    {
        foreach (var b in Blocks) level.Solid([RigidShape.Box(b.Half)], b.At, Quaternion.CreateFromRotationMatrix(new(b.X.X, b.X.Y, b.X.Z, 0, b.Y.X, b.Y.Y, b.Y.Z, 0, b.Z.X, b.Z.Y, b.Z.Z, 0, 0, 0, 0, 1)), Stuff.Stone);
    }

    private Batch? _stones;
    public void Draw(Scene scene, in Sight sight, ShaderMaterial rock)
    {
        if (Vector3.Distance(sight.Eye, s_middle) > 45) return;
        if (_stones == null) { var points = new List<Vertex>(); var order = new List<uint>(); int seed = 1200; foreach (var b in Blocks) Marks.Hew(points, order, b, seed++, new Vector4(.30f, 0, 0, 0)); _stones = new(new Mesh([.. points], [.. order]) { Shading = rock }, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "last-hall" }; }
        scene.Batches.Add(_stones.Value);
    }
}
