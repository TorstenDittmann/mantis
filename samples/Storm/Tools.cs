using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The captain's tools, in their carried poses.</summary>
internal static class Tools
{
    // The two ends of the safety line pull on the flanges of a rubber handgrip.
    public static Mesh Grip()
    {
        var grip = Solid.Turned([
            new(0, -.082f), new(.019f, -.082f), new(.023f, -.078f), new(.023f, -.073f),
            new(.019f, -.071f), new(.019f, -.060f), new(.024f, -.058f), new(.024f, -.054f),
            new(.017f, -.051f), new(.017f, .051f), new(.024f, .054f), new(.024f, .058f),
            new(.019f, .060f), new(.019f, .071f), new(.023f, .073f), new(.023f, .078f),
            new(.019f, .082f), new(0, .082f)
        ], 24).Mesh;
        return new([.. grip.Vertices.Select(v => v with
        {
            Color = MathF.Abs(v.Position.Y) is > .059f and < .077f ? new(.62f, .141f, .016f, 1) : new(.027f, .034f, .038f, 1)
        })], grip.Indices) { Material = new PbrMaterial(Vector4.One, .1f, .65f) };
    }

    // The scan is displayed with the lever fully open in the rack. Pivot only the
    // upper pressing plate when picked up. Leave the fixed lower handle under the fingers.
    public static Mesh[] Extinguisher(bool spraying)
    {
        var meshes = Models.Part("way", "bottle");
        var pivot = new Vector3(-.008f, .623f, .03f);
        var press = CreateRotationZ(spraying ? -.64f : -.51f, pivot);
        Vertex Close(Vertex v)
        {
            var p = v.Position;
            if (p.Y < .627f || p.X < 0) return v;
            return v with { Position = Vector3.Transform(p, press), Normal = Vector3.TransformNormal(v.Normal, press) };
        }
        for (int i = 0; i < meshes.Length; ++i)
        {
            var mesh = meshes[i];
            meshes[i] = new([.. mesh.Vertices.Select(Close)], mesh.Indices)
            {
                Material = mesh.Material, Maps = mesh.Maps, Uv1 = mesh.Uv1
            };
        }
        return meshes;
    }

    // Turn the torch around its beam. The hand closes on the 34 mm barrel between
    // the tail switch and the flared, ribbed rubber guard around the lens.
    public const float Lens = .158f;

    public static Mesh Torch()
    {
        var profile = Solid.Turned([
            new(0, -79), new(10, -79), new(12, -76), new(13, -75), new(14, -80), new(19, -80), new(22, -77),
            new(22, -62), new(20, -60), new(19, -59), new(19, -56), new(19, -54), new(17, -53), new(17, 54),
            new(21, 56), new(21, 60), new(20, 61), new(20, 64), new(23, 65), new(24, 69), new(24, 78),
            new(27, 84), new(27, 86), new(29, 87), new(32, 95), new(38, 100), new(38, 112), new(37, 114), new(37, 118), new(39, 119), new(41, 121),
            new(41, 125), new(40, 127), new(40, 130), new(42, 132), new(42, 149), new(43, 150),
            new(43, 156), new(41, 158), new(35, 158), new(34, 155), new(33, 154), new(0, 154)
        ], 64, 36).Mesh;
        Vertex Finish(Vertex v)
        {
            var p = v.Position;
            float r = new Vector2(p.X, p.Z).Length();
            bool tread = p.Y is >= 132 and <= 149 || p.Y is >= -77 and <= -62;
            float ridge = tread ? MathF.Cos(MathF.Atan2(p.Z, p.X) * 26) : 0;
            Vector3 dye = p.Y switch
            {
                < -74 when r < 13 => new(.44f, .056f, .009f),
                -59 or -56 or >= 65 and <= 78 or >= 87 and <= 112 => new(.66f, .346f, .026f),
                84 or 86 => new(.168f, .072f, .008f),
                114 or 118 => new(.20f, .23f, .22f),
                154 => new(.70f, .79f, .80f),
                _ => new(.024f, .031f, .037f)
            };
            var q = new Vector3(p.X, 0, p.Z);
            if (tread) p += Vector3.Normalize(q) * ridge * 1.5f;
            return v with { Position = p * .001f, Color = new(dye * (1 + ridge * .45f), 1) };
        }
        return new([.. profile.Vertices.Select(Finish)], profile.Indices) { Material = new PbrMaterial(Vector4.One, .12f, .57f) };
    }
}
