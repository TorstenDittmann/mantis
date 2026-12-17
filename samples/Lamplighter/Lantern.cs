using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Square
{
    private Mesh _shell = null!, _wicks = null!, _halo = null!;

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
    }
}
