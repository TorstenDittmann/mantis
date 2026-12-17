using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Square
{
    private Mesh _shell = null!, _wicks = null!, _halo = null!;

    private void MakeLantern()
    {
        // Build in the frame of the oil reservoir. The chain, cage and flame share one
        // rigid transform. Nothing in the enclosure shadows its own point source.
        var metal = _metal.Mesh.Material!.Value;
        var turned = Surface(Turn(24, (0, -.55f), (.058f, -.55f), (.084f, -.49f), (.066f, -.43f),
            (.29f, -.342f), (.309f, -.295f), (.286f, -.259f), (0, -.259f)), metal);
        Box(turned, Vector3.Zero, Vector3.One, Brass);
        var crown = Surface(Turn(24, (0, .285f), (.389f, .285f), (.388f, .315f), (.302f, .334f),
            (.183f, .439f), (.133f, .535f), (.142f, .587f), (.063f, .597f), (0, .642f)), metal);
        Box(crown, Vector3.Zero, Vector3.One, 0x5c8b85);
        var cage = Surface(Brick, metal);
        foreach (float height in new[] { -.35f, -.27f, .289f, .325f, .529f, .584f })
        {
            float r = height < 0 ? .296f : height < .5f ? .378f : .144f;
            Arc(cage, height * Y, r * X, r * Z, .029f, Brass);
        }
        for (int i = 0; i < 8; i++)
        {
            var d = Radial(i * Tau / 8);
            var next = Radial((i + 1) * Tau / 8);
            var low = .278f * d - .283f * Y;
            var high = .332f * d + .29f * Y;
            var middle = .306f * d;
            var split = .151f * (d + next);
            Bar(cage, low, high, .039f, 0x42251c);
            Bar(cage, high, .123f * d + .537f * Y, .03f, Brass);
            foreach (int side in Signs)
            {
                var center = split + side * Y * .128f;
                Bar(cage, middle, center, .018f, Brass);
                Bar(cage, .306f * next, center, .018f, Brass);
            }
            Box(cage, middle, new(.066f), Brass, i * Tau / 8);
        }

        Arc(cage, Y * .704f, X * .108f, Y * .119f, .035f, Brass, 18);
        for (int i = 0; i < 15; i++)
        {
            var across = i % 2 == 0 ? X : Z;
            Arc(cage, (.86f + i * .116f) * Y, across * .044f, .073f * Y, .017f, Iron, 10);
        }
        _shell = Combine(metal, turned, crown, cage);
        _wicks = Turn(8, (0, -.27f), (.255f, -.27f), (.309f, .29f), (0, .29f));
        Vertex Point(float x, float y) => new(new(x, y, 0), Z, Vector4.One, new((x + 1) / 2, (y + 1) / 2));
        _halo = new([Point(-1, -1), Point(1, -1), Point(1, 1), Point(-1, 1)], [0, 1, 2, 0, 2, 3]);
    }

    private static Mesh Combine(PbrMaterial material, params Group[] groups)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        foreach (var group in groups)
        foreach (var item in group.Items)
        {
            uint start = (uint)vertices.Count;
            Matrix4x4.Invert(item.Model, out var inverse);
            var normal = Transpose(inverse);
            foreach (var v in group.Mesh.Vertices)
                vertices.Add(new(Vector3.Transform(v.Position, item.Model),
                    Vector3.Normalize(Vector3.TransformNormal(v.Normal, normal)), v.Color * item.Color, v.UV));
            foreach (uint i in group.Mesh.Indices) indices.Add(start + i);
        }
        return new(vertices.ToArray(), indices.ToArray()) { Material = material };
    }

    private void SwingLantern(Shot shot)
    {
        var pose = CreateRotationZ(shot.Swing) * CreateRotationY(Shot.Bearing) * CreateTranslation(shot.Lamp);
        var glass = new Mesh(_wicks.Vertices, _wicks.Indices)
        {
            Material = new(new(.08f, .075f, .046f, 1), .15f, .38f, shot.Amber * new Vector3(14, 4.91f, .52f))
        };
        Instance[] moving = [new(pose, Vector4.One)];
        _scene.Batches.Add(new(_shell, moving) { Passes = RenderPass.Color });
        _scene.Batches.Add(new(glass, moving) { Passes = RenderPass.Color });
        var glow = new Mesh(_halo.Vertices, _halo.Indices)
        {
            Material = new(Vector4.One, 0, 1, shot.Amber * new Vector3(1.22f, .386f, .074f), Region: _bloom)
        };
        var forward = Vector3.Normalize(shot.Eye - shot.Lamp);
        var facing = CreateWorld(shot.Lamp + forward * .39f, -forward, Y);
        _scene.Batches.Add(new(glow, [new(CreateScale(1.89f) * facing, new(1, 1, 1, .63f * shot.Amber))])
            { Passes = RenderPass.Transparent });
    }

    private void Fountain()
    {
        var baseStone = Surface(Turn(16, (0, 0), (1.14f, 0), (1.14f, .098f), (1.09f, .145f),
            (.989f, .173f), (.989f, .34f), (1.07f, .39f), (1.07f, .457f), (.83f, .457f),
            (.812f, .15f), (0, .15f)), _slab.Mesh.Material!.Value, RenderPass.Both);
        Box(baseStone, Well, Vector3.One, Chalk);
        _groups.Add(baseStone);
        var water = Surface(Turn(24, (.86f, .361f), (0, .361f)), new(new(.014f, .165f, .178f, 1), .28f, .16f));
        Box(water, Well, Vector3.One, 0xffffff);
        _groups.Add(water);
        var plinth = Surface(Turn(12, (0, .349f), (.304f, .349f), (.304f, .46f), (.186f, .49f),
            (.107f, .79f), (.336f, .93f), (.438f, 1.047f), (.43f, 1.118f), (.33f, 1.079f), (0, 1.06f)),
            _metal.Mesh.Material!.Value, RenderPass.Both);
        Box(plinth, Well, Vector3.One, 0xcc995d);
        _groups.Add(plinth);
        const int sides = 10;
        // Pierced gallery. Keep the actual moving shadow silhouette in a small caster batch.
        for (int i = 0; i < sides; i++)
        {
            float a = Tau * i / sides + PI / sides;
            var p = Well + .96f * Radial(a);
            var q = Well + .96f * Radial(a + Tau / sides);
            var mid = (p + q) * .5f + .756f * Y;
            Box(_casting, p + Y * .782f, new(.075f, .711f, .075f), Iron, a);
            Box(_stud, p + Y * 1.127f, new(.135f, .18f, .135f), Brass, a);
            Box(_metal, p + Y * .498f, new(.131f, .077f, .131f), Brass, a);
            Bar(_casting, p + Y * 1.012f, q + Y * 1.012f, .076f, 0x473327);
            Bar(_metal, p + Y * .534f, q + Y * .534f, .038f, Brass);
            foreach (int side in Signs)
            foreach (int end in Signs)
                Bar(_casting, mid + Y * (.24f * side), mid + (p - q) * (.406f * end), .046f, 0x473327);
            Bar(_metal, mid - Y * .236f, mid + Y * .236f, .023f, Brass);
            Box(_stud, mid, new(.129f), Brass, a);
        }
        Arc(_metal, Well + .414f * Y, X * 1.075f, Z * 1.075f, .024f, Brass, 16);
    }
}
