using System.Numerics;
using MantisProject;
using Vec = System.Numerics.Vector3;
using static System.MathF;

/// <summary>
/// The body under the plates as closed skins: distance fields of trunk, limbs, fists and feet that melt into each
/// other, turned into triangles. Wherever two plates part, this is what shows, so there is never a gap or a ball joint.
/// </summary>
static class Flesh
{
    public sealed record Skin(Vec[] Position, Vec[] Normal, int[] Index, SkinWeight[] Weights);
    public readonly record struct SkinWeight(int A, int B, int C, int D, Vector4 W);

    /// <summary>What sets one body apart from another: how the skin is reshaped after it has grown, where the skirt ends and what covers each place.</summary>
    public sealed record Build(Func<Vec, Vec> Shape, float Hem, Func<string, Vec, string> Cover)
    {
        public static readonly Build Knight = new(p => p, .742f, Flesh.Cover);
    }

    static float Section(Limb limb, Vec p, float low, float high, float round = .03f)
    {
        double y = Math.Clamp(p.Y, low, high); float dx = p.X - (float)limb.Cx.At(y), dz = p.Z - (float)limb.Cz.At(y);
        float rx = (float)(dx >= 0 ? limb.Out : limb.In).At(y), rz = (float)(dz >= 0 ? limb.Front : limb.Back).At(y);
        float length = Sqrt(dx * dx + dz * dz), k = Sqrt(dx * dx / (rx * rx) + dz * dz / (rz * rz));
        float d = length < 1e-4f ? -Min(rx, rz) : length - length / k, over = Abs(p.Y - (float)y);
        return over <= 0 ? d : Sqrt(Pow(Max(d + round, 0), 2) + over * over) - round;
    }
    static float Capsule(Vec p, Vec a, Vec b, float ra, float rb)
    {
        float t = Math.Clamp(Vec.Dot(p - a, b - a) / Vec.DistanceSquared(a, b), 0, 1); return Vec.Distance(p, Vec.Lerp(a, b, t)) - float.Lerp(ra, rb, t);
    }
    static float Melt(float a, float b, float k) { float h = Math.Clamp(.5f + .5f * (b - a) / k, 0, 1); return float.Lerp(b, a, h) - k * h * (1 - h); }

    // The left half. Points on the right are mirrored before they get here.
    static float Trunk(Vec p) => Melt(Section(Anatomy.Trunk, p, .90f, 1.50f), Capsule(p, new(0, 1.49f, -.018f), new(0, 1.65f, .002f), .064f, .056f), .045f);
    static float Arm(Vec p)
    {
        float arm = Section(Anatomy.Arm, p, .915f, 1.47f), shoulder = Capsule(p, new(.10f, 1.500f, -.014f), new(.185f, 1.468f, -.012f), .046f, .066f);
        float fist = Melt(Capsule(p, new(.195f, .905f, -.010f), new(.196f, .868f, -.010f), .027f, .030f), Capsule(p, new(.195f, .838f, -.044f), new(.195f, .838f, .026f), .0265f, .0265f), .012f);
        float thumb = Melt(Capsule(p, new(.186f, .900f, .022f), new(.164f, .872f, .037f), .0135f, .0125f), Capsule(p, new(.164f, .872f, .037f), new(.166f, .845f, .036f), .0125f, .0115f), .006f);
        return Melt(Melt(arm, shoulder, .035f), Min(fist, thumb), .014f);
    }
    static float Leg(Vec p)
    {
        float leg = Section(Anatomy.Leg, p, .100f, .955f);
        float foot = Melt(Capsule(p, new(.100f, .044f, -.034f), new(.100f, .036f, .120f), .036f, .028f), Capsule(p, new(.100f, .058f, .008f), new(.101f, .029f, .175f), .034f, .019f), .02f);
        return Melt(leg, foot, .030f);
    }
    /// <summary>
    /// The body grows in pieces that reach into each other: a trunk with the roots of all limbs, then each limb. An arm that
    /// hangs beside the ribs would melt into them otherwise. The left limbs are mirrored for the right.
    /// </summary>
    static float Torso(Vec p)
    {
        p.X = Abs(p.X); var hip = Capsule(p, new(.085f, .955f, -.005f), new(.100f, .860f, .002f), .098f, .092f);
        return Melt(Melt(Trunk(p), Capsule(p, new(.10f, 1.500f, -.014f), new(.190f, 1.470f, -.012f), .046f, .062f), .05f), hip, .04f);
    }

    static Vec Slope(Func<Vec, float> body, Vec p)
    {
        const float e = .0015f;
        return Vec.Normalize(new(body(p + new Vec(e, 0, 0)) - body(p - new Vec(e, 0, 0)), body(p + new Vec(0, e, 0)) - body(p - new Vec(0, e, 0)), body(p + new Vec(0, 0, e)) - body(p - new Vec(0, 0, e))));
    }

    public static (string Name, Skin Skin)[] Pieces(Build build) => [.. Grown(build.Hem).Select(p => (p.Name, p.Skin with { Position = [.. p.Skin.Position.Select(build.Shape)] }))];
    static (string Name, Skin Skin)[] Grown(float hem) =>
    [
        ("body_torso", Grow(Torso, TorsoWeights, new(-.31f, .72f, -.19f), new(.31f, 1.75f, .23f))),
        ("body_arm.L", Grow(Arm, ArmWeights, new(.04f, .78f, -.13f), new(.30f, 1.60f, .13f), .0075f)),
        ("body_leg.L", Grow(Leg, LegWeights, new(-.02f, -.02f, -.17f), new(.25f, 1.02f, .24f))),
        ("body_skirt", Skirt(hem)),
    ];

    /// <summary>A short skirt of mail with a dagged hem. It closes the crotch and swings with both thighs.</summary>
    static Skin Skirt(float end)
    {
        const int Columns = 144, Rows = 22;
        var position = new Vec[2 * Columns * (Rows + 1)]; var normal = new Vec[position.Length]; var weights = new SkinWeight[position.Length]; var index = new List<int>();
        Vec At(float u, float v, float inside)
        {
            float phi = u * Tau, s = Sin(phi), c = Cos(phi), hem = end + .024f * Abs(2 * (u * 18 - Floor(u * 18)) - 1), y = float.Lerp(.962f, hem, v), k = Turn.Smooth(.965f, .80f, y) + .5f * Turn.Smooth(.80f, .45f, y);
            return new((float.Lerp(.176f, .222f, k) - inside) * s, y, (c > 0 ? float.Lerp(.116f, .138f, k) : float.Lerp(.132f, .154f, k)) * c - inside * c);
        }
        for (int side = 0; side < 2; side++) for (int j = 0; j <= Rows; j++) for (int i = 0; i < Columns; i++)
        {
            float u = i / (float)Columns, v = j / (float)Rows, inside = side * .0022f; int k = (side * (Rows + 1) + j) * Columns + i; var p = position[k] = At(u, v, inside);
            normal[k] = Vec.Normalize(Vec.Cross(At(u, v + .01f, inside) - At(u, v - .01f, inside), At(u + .002f, v, inside) - At(u - .002f, v, inside))) * (side == 0 ? 1 : -1);
            float swing = .82f * Turn.Smooth(.945f, .77f, p.Y) * (.40f + .60f * Turn.Smooth(.02f, .13f, Abs(p.X))), left = Turn.Smooth(-.075f, .075f, p.X); weights[k] = new(Rig.Hips, Rig.ThighL, Rig.ThighR, 0, new(1 - swing, swing * left, swing * (1 - left), 0));
            if (j == Rows) continue;
            int n = i + 1 < Columns ? k + 1 : k + 1 - Columns, d = k + Columns, e = n + Columns; index.AddRange(side == 0 ? [k, d, n, n, d, e] : [k, n, d, n, e, d]);
        }
        return new(position, normal, [.. index], weights);
    }

    static Skin Grow(Func<Vec, float> body, Func<Vec, SkinWeight> weigh, Vec low, Vec high, float cell = .0095f)
    {
        int nx = (int)((high.X - low.X) / cell) + 1, ny = (int)((high.Y - low.Y) / cell) + 1, nz = (int)((high.Z - low.Z) / cell) + 1;
        var field = new float[nx * ny * nz]; int At(int x, int y, int z) => (z * ny + y) * nx + x;
        Parallel.For(0, nz, z => { for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) field[At(x, y, z)] = body(low + new Vec(x, y, z) * cell); });
        // Surface nets: one vertex in every cell that the skin crosses, one quad for every edge.
        var vertex = new Dictionary<int, int>(); var position = new List<Vec>(); var index = new List<int>();
        for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
        {
            int signs = 0; var sum = Vec.Zero; int count = 0;
            for (int c = 0; c < 8; c++) if (field[At(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2))] < 0) signs |= 1 << c;
            if (signs is 0 or 255) continue;
            for (int a = 0; a < 8; a++) for (int axis = 1; axis < 8; axis <<= 1)
            {
                int b = a | axis; if (b == a || (signs >> a & 1) == (signs >> b & 1)) continue;
                float fa = field[At(x + (a & 1), y + (a >> 1 & 1), z + (a >> 2))], fb = field[At(x + (b & 1), y + (b >> 1 & 1), z + (b >> 2))];
                sum += Vec.Lerp(new(a & 1, a >> 1 & 1, a >> 2), new(b & 1, b >> 1 & 1, b >> 2), fa / (fa - fb)); count++;
            }
            vertex[At(x, y, z)] = position.Count; position.Add(low + (new Vec(x, y, z) + sum / count) * cell);
        }
        for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
        {
            bool inside = field[At(x, y, z)] < 0;
            void Quad(int other, int a, int b, int c, int d)
            {
                if (field[other] < 0 == inside) return;
                int[] q = [vertex[a], vertex[b], vertex[c], vertex[d]]; if (!inside) Array.Reverse(q);
                index.AddRange(Vec.DistanceSquared(position[q[0]], position[q[2]]) < Vec.DistanceSquared(position[q[1]], position[q[3]]) ? [q[0], q[1], q[2], q[0], q[2], q[3]] : [q[0], q[1], q[3], q[1], q[2], q[3]]);
            }
            Quad(At(x + 1, y, z), At(x, y - 1, z - 1), At(x, y, z - 1), At(x, y, z), At(x, y - 1, z));
            Quad(At(x, y + 1, z), At(x - 1, y, z - 1), At(x - 1, y, z), At(x, y, z), At(x, y, z - 1));
            Quad(At(x, y, z + 1), At(x - 1, y - 1, z), At(x, y - 1, z), At(x, y, z), At(x - 1, y, z));
        }
        var points = position.ToArray(); var normals = new Vec[points.Length]; var weights = new SkinWeight[points.Length];
        Parallel.For(0, points.Length, i =>
        {
            for (int k = 0; k < 3; k++) points[i] -= Slope(body, points[i]) * body(points[i]) * .8f;
            normals[i] = Slope(body, points[i]); weights[i] = weigh(points[i]);
        });
        return new(points, normals, [.. index], weights);
    }

    /// <summary>Bones along a limb, each in full at its own mark, with a smooth passage between two marks.</summary>
    static SkinWeight Along(float x, params ReadOnlySpan<(float At, int Bone)> marks)
    {
        if (x <= marks[0].At) return new(marks[0].Bone, marks[0].Bone, 0, 0, new(1, 0, 0, 0));
        for (int i = 1; i < marks.Length; i++)
            if (x < marks[i].At) { float t = Turn.Smooth(marks[i - 1].At, marks[i].At, x); return new(marks[i - 1].Bone, marks[i].Bone, 0, 0, new(1 - t, t, 0, 0)); }
        return new(marks[^1].Bone, marks[^1].Bone, 0, 0, new(1, 0, 0, 0));
    }
    static SkinWeight TorsoWeights(Vec p)
    {
        var column = Along(p.Y, (.99f, Rig.Hips), (1.10f, Rig.Spine), (1.21f, Rig.Belly), (1.34f, Rig.Chest), (1.51f, Rig.Chest), (1.565f, Rig.Neck), (1.66f, Rig.Head));
        float side = Abs(p.X), shoulder = Turn.Smooth(.085f, .185f, side) * Turn.Smooth(1.34f, 1.45f, p.Y), hip = Turn.Smooth(.01f, .09f, side) * Turn.Smooth(.97f, .84f, p.Y) * .85f, limb = Max(shoulder, hip);
        int bone = shoulder > hip ? p.X > 0 ? Rig.CopL : Rig.CopR : p.X > 0 ? Rig.ThighL : Rig.ThighR;
        return new(column.A, column.B, bone, 0, new(column.W.X * (1 - limb), column.W.Y * (1 - limb), limb, 0));
    }
    static SkinWeight ArmWeights(Vec p) =>
        Along(-p.Y, (-1.53f, Rig.CopL), (-1.46f, Rig.LameL), (-1.38f, Rig.LameL), (-1.245f, Rig.ArmL), (-1.145f, Rig.CubitL), (-1.05f, Rig.ForeL), (-.950f, Rig.ForeL), (-.905f, Rig.HandL));
    static SkinWeight LegWeights(Vec p) => p.Y > .16f || p.Z < .05f
        ? Along(-p.Y, (-1.00f, Rig.Hips), (-.86f, Rig.ThighL), (-.565f, Rig.ThighL), (-.465f, Rig.ShinL), (-.150f, Rig.ShinL), (-.070f, Rig.FootL))
        : Along(p.Z, (.105f, Rig.FootL), (.160f, Rig.ToeL));

    /// <summary>Whether plates hide this place in every posture.</summary>
    public static bool Covered(Vec p) => Abs(p.X) > .148f && (p.Y is > .985f and < 1.105f or > 1.285f and < 1.36f) || (p.Y is > .16f and < .41f or > .62f and < .72f) || Abs(p.X) < .13f && p.Y is > 1.14f and < 1.42f;

    /// <summary>What covers this part of the skin: mail on the trunk and in the joints, quilted linen on the limbs, leather on hands and feet.</summary>
    public static string Cover(string piece, Vec p) => piece.StartsWith("body_arm") ? p.Y < .945f ? "leather" : p.Y < 1.135f ? "cloth" : "mail" : piece.StartsWith("body_leg") ? p.Y < .165f ? "leather" : p.Y < .70f ? "cloth" : "mail" : "mail";
}
