using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Square
{
    private Mesh _shell = null!, _wicks = null!, _halo = null!;
    private Mesh _drop = null!;
    private readonly DynamicInstances _spray = new(6 * 4);

    private void MakeLantern()
    {
        // Build in the frame of the oil reservoir. The chain, cage and flame share one
        // rigid transform. Nothing in the enclosure shadows its own point source.
        _shell = Model("vesper", .61f, .29f);
        _wicks = Turn(8, (0, -.31f), (.348f, -.31f), (.348f, .32f), (0, .32f));
        Vertex Point(float x, float y) => new(new(x, y, 0), Z, Vector4.One, new((x + 1) / 2, (y + 1) / 2));
        _halo = new([Point(-1, -1), Point(1, -1), Point(1, 1), Point(-1, 1)], [0, 1, 2, 0, 2, 3]);
    }

    private void SwingLantern(Shot shot)
    {
        var pose = CreateRotationZ(shot.Swing) * CreateRotationY(Shot.Bearing) * CreateTranslation(shot.Lamp);
        var glass = new Mesh(_wicks.Vertices, _wicks.Indices)
        {
            Material = new(new(.16f, .23f, .27f, 1), .35f, .25f,
                shot.Amber * new Vector3(15, 5.3f, 1.3f), Region: _chimney)
        };
        Instance[] moving = [new(pose, Vector4.One)];
        _scene.Batches.Add(new(_shell, moving) { Passes = RenderPass.Color });
        _scene.Batches.Add(new(glass, moving) { Passes = RenderPass.Color });
        var glow = new Mesh(_halo.Vertices, _halo.Indices)
        {
            Material = new(Vector4.One, 0, 1, shot.Amber * new Vector3(1.22f, .386f, .074f), Region: _bloom)
        };
        var forward = Vector3.Normalize(shot.Eye - shot.Lamp);
        // Clear the tilted skirt even when looking down from the highest camera pose.
        var facing = CreateWorld(shot.Lamp + forward * .69f, -forward, Y);
        _scene.Batches.Add(new(glow, [new(CreateScale(2.18f) * facing, new(1, 1, 1, .35f * shot.Amber))])
            { Passes = RenderPass.Transparent });
    }

    private void Fountain()
    {
        // The rim and the openwork cast shadows. Leave the jets out of the depth atlas.
        Box(Fitting("basin", .29f, .42f, RenderPass.Both), Well, Vector3.One, 0xffffff);
        Box(Fitting("gallery", .55f, .32f, RenderPass.Both), Well, Vector3.One, 0xffffff);
        Box(Fitting("spring", .23f, .16f), Well, Vector3.One, 0xffffff);
        var bead = Turn(8, (0, -1), (.73f, -.63f), (1, 0), (.73f, .63f), (0, 1));
        _drop = new(bead.Vertices, bead.Indices) { Material = new(new(.36f, .72f, .91f, 1), .08f, .11f) };
    }

    private void Spray(float phase)
    {
        // Follow the six parabolic streams in spring.sculta. Each flight
        // takes just under half a second, with a slight spread as it falls.
        for (int jet = 0; jet < 6; jet++)
        {
            float a = PI / 2 + jet * Tau / 6; // The first spout is on +X.
            var radial = Radial(a);
            var lateral = Radial(a + PI / 2);
            for (int i = 0; i < 4; i++)
            {
                float t = (phase * 33 / Tau + .25f * i + .173f * jet + .045f * Sin(i * 4 + jet)) % 1;
                float height = 1.064f + t * (.55f - 1.198f * t);
                float spread = .013f + t * (.025f + .016f * Sin(phase * 7 + jet + i * 3));
                var p = Well + radial * (.381f + .276f * t) + Y * height
                    + lateral * ((i % 2 == 0 ? 1 : -1) * spread);
                float r = .002f + .013f * Sin(PI * t);
                _spray[jet * 4 + i] = new(CreateScale(r, r * (1 + t), r) * CreateTranslation(p), Vector4.One);
            }
        }
        _scene.Batches.Add(_spray.Bind(_drop, RenderPass.Color));
    }
}
