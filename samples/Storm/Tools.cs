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

    // The upper plate rotates around its hinge. The fingers hook underneath
    // the fixed lower handle, so only the heel of the hand follows the squeeze.
    public static SkinPose Extinguisher(Mesh glove)
    {
        var parts = new List<SkinPart>();
        var pivot = new Vector3(-.008f, .623f, .03f);
        foreach (var mesh in Models.Part("way", "bottle"))
        {
            var ready = CreateRotationZ(-.51f, pivot);
            var pressed = CreateRotationZ(-.64f, pivot);
            Vertex Lever(Vertex v)
            {
                var p = v.Position;
                if (p.Y < .627f || p.X < 0) return v;
                return v with { Position = Vector3.Transform(p, ready), Normal = Vector3.TransformNormal(v.Normal, ready) };
            }
            Vector3 Travel(Vertex v) => v.Position.Y < .627f || v.Position.X < 0 ? Vector3.Zero
                : Vector3.Transform(v.Position, pressed) - Vector3.Transform(v.Position, ready);
            var held = new Mesh([.. mesh.Vertices.Select(Lever)], mesh.Indices)
            {
                Material = mesh.Material, Maps = mesh.Maps, Uv1 = mesh.Uv1
            };
            parts.Add(SkinPart.Rigid("bottle", held, 0, new MorphTarget("press", [.. mesh.Vertices.Select(Travel)])));
        }

        Vector3 Squeeze(Vertex v)
        {
            // Both meshes share the same pressure curve. The little finger
            // end of the lever travels farther than the end near the valve.
            var p = v.Position;
            float travel = (.010f - .115f * p.X) * Sea.Smooth(-.014f, .019f, p.Y);
            return new(0, -travel, travel * .28f);
        }
        parts.Add(SkinPart.Rigid("grip", glove, 0, new MorphTarget("press", [.. glove.Vertices.Select(Squeeze)])));
        return new SkinnedModel([.. parts], [new("handle", -1, Vector3.Zero, Quaternion.Identity, Vector3.One)], []).CreatePose();
    }

    // Turn the torch around its beam. The thumb switch sits just behind the
    // flared, ribbed rubber guard around the lens, on the side facing the hand.
    public const float Lens = .158f;

    public static Mesh[] Torch()
    {
        var profile = Solid.Turned([
            new(0, -66), new(13, -66), new(14, -68), new(18, -68), new(21, -65),
            new(21, -56), new(20, -54), new(19, -53), new(19, -51), new(17, -50), new(17, 54),
            new(21, 56), new(21, 60), new(20, 61), new(20, 64), new(23, 65), new(24, 69), new(24, 78),
            new(27, 84), new(27, 86), new(29, 87), new(32, 95), new(38, 100), new(38, 112), new(37, 114), new(37, 118), new(39, 119), new(41, 121),
            new(41, 125), new(40, 127), new(40, 130), new(42, 132), new(42, 149), new(43, 150),
            new(43, 156), new(41, 158), new(35, 158), new(34, 155), new(33, 154), new(0, 154)
        ], 64, 36).Mesh;
        Vertex Finish(Vertex v)
        {
            var p = v.Position;
            float r = new Vector2(p.X, p.Z).Length();
            bool tread = p.Y is >= 132 and <= 149 || p.Y is >= -65 and <= -56;
            float ridge = tread ? MathF.Cos(MathF.Atan2(p.Z, p.X) * 26) : 0;
            Vector3 dye = p.Y switch
            {
                -66 when r < 14 => new(.054f, .062f, .069f),
                -53 or -51 or >= 65 and <= 78 or >= 87 and <= 112 => new(.66f, .346f, .026f),
                84 or 86 => new(.168f, .072f, .008f),
                114 or 118 => new(.20f, .23f, .22f),
                154 => new(.70f, .79f, .80f),
                _ => new(.024f, .031f, .037f)
            };
            var q = new Vector3(p.X, 0, p.Z);
            if (tread) p += Vector3.Normalize(q) * ridge * 1.5f;
            return v with { Position = p * .001f, Color = new(dye * (1 + ridge * .45f), 1) };
        }
        var button = Solid.Turned([new(0, 12), new(12, 12), new(12, 18), new(10, 21), new(8, 21),
            new(8, 23), new(6, 24), new(0, 24)], 24).Mesh;
        var seat = CreateRotationZ(MathF.PI / 2) * CreateRotationY(-.39f) * CreateTranslation(0, .045f, 0);
        Vertex Switch(Vertex v) => v with
        {
            Position = Vector3.Transform(v.Position * .001f, seat), Normal = Vector3.TransformNormal(v.Normal, seat),
            Color = v.Position.Y > 21 ? new(.64f, .077f, .012f, 1) : new(.016f, .021f, .022f, 1)
        };
        return [
            new([.. profile.Vertices.Select(Finish)], profile.Indices) { Material = new PbrMaterial(Vector4.One, .12f, .57f) },
            new([.. button.Vertices.Select(Switch)], button.Indices) { Material = new PbrMaterial(Vector4.One, 0, .81f) }
        ];
    }
}
