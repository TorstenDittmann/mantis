using static MantisProject.Finishing;
using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Studio
{
    private void BuildStand()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        var back = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Material = new(new(.009f, .016f, .025f, 1), .73f, 1, new(.002f, .0035f, .006f))
        };
        _scene.Add(back, CreateScale(46, 35, .1f) * CreateTranslation(0, 0, -1.53f), Vector4.One);
        // The pressure gauges face each other on the edges of the cabinet.
        var rail = CreateTranslation(0, 0, -1);
        Install(Dress(assets.Scene("regulator"), "brushed", .3f), [rail, CreateRotationZ(PI) * rail]);

        // Project socket centers onto the same rays as the samples, one unit behind them.
        float setback = (Eye.Z + 1) / Eye.Z;
        List<Matrix4x4> sockets = [];
        List<Instance> lit = [], unlit = [];
        for (int row = 0; row < 3; row++)
        for (int column = 0; column < 3; column++)
        {
            var position = CreateTranslation((column - 1) * PitchX * setback, (1 - row) * PitchY * setback, -1);
            sockets.Add(position);
            for (int k = 0; k < 50; k++)
            {
                float angle = -k * Tau / 50;
                var mark = CreateScale(.081f, k % 5 == 0 ? .103f : .067f, .027f)
                    * CreateTranslation(0, 1.137f, .021f) * CreateRotationZ(angle) * position;
                var arc = k < Round(50 * Roughness[column]) ? lit : unlit;
                arc.Add(new(mark, Vector4.One));
            }
        }
        Install(Dress(assets.Scene("socket"), "cast", .3f), sockets);
        Marks(lit, new(new(.94f, .56f, .132f, 1), .28f, .54f, new(1, .48f, .095f)));
        Marks(unlit, new(new(.079f, .115f, .134f, 1), .51f, .44f, new(.019f, .024f, .032f)));

        void Marks(List<Instance> marks, PbrMaterial finish) =>
            _scene.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = finish }, marks.ToArray());
    }

    // Submit all copies of a given part together, preserving its authored transform and finish.
    private void Install(ModelScene scene, List<Matrix4x4> placements)
    {
        foreach (var part in scene.Primitives)
        {
            var local = scene.Nodes[part.NodeIndex].World;
            _scene.Add(part.Mesh, placements.Select(p => new Instance(local * p, Vector4.One)).ToArray());
        }
    }
}
