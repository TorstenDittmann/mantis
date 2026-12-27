using System.Numerics;
using Mantis.Rendering;

namespace Mantis.TestSupport;

// The benchmark and both rendering probes drive the same route. Scramble the grid so
// visible buildings rarely form contiguous runs in the original instance buffer.
public sealed class ResidentDistrict
{
    private readonly Scene _scene = new();
    private readonly ResidentScene _district = new();
    private readonly RenderTexture[] _feeds = [new(96, 64), new(96, 64), new(96, 64), new(96, 64)];
    private readonly Hud _hud = new(384, 256);
    private readonly int _landmark;

    public ResidentDistrict(int side)
    {
        var cube = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(Vector4.One, 0, .8f) };
        var buildings = new Instance[side * side];
        for (int i = 0; i < buildings.Length; i++)
        {
            int at = i * 7919 % buildings.Length;
            float x = at % side - side / 2 + .5f, z = at / side - side / 2 + .5f;
            float height = .4f + (at * 13 % 17) * .12f;
            buildings[i] = new(Matrix4x4.CreateScale(.63f, height, .63f) * Matrix4x4.CreateTranslation(x, height / 2, z),
                new(.18f + i % 7 * .08f, .28f + i % 5 * .1f, .5f, 1));
        }
        _district.Add(new Batch(cube, buildings) { Passes = RenderPass.Color });
        _landmark = _district.Add(new Batch(cube, [new(Matrix4x4.CreateScale(.8f, 5, .8f)
            * Matrix4x4.CreateTranslation(0, 2.5f, 0), new(1, .06f, .02f, 1))]) { Id = "tower" });
        _scene.SunShadows = new() { Cascades = 1, Distance = 30, Resolution = 256 };
    }

    public Scene Frame(int frame, int views)
    {
        // Advance down the street, turn through 180 degrees and cut back to the tower.
        float angle = frame < 30 ? 0 : frame < 38 ? (frame - 30) * MathF.PI / 8 : frame < 50 ? MathF.PI : 0;
        var forward = new Vector3(MathF.Sin(angle), -.28f, -MathF.Cos(angle));
        var eye = new Vector3(frame < 50 ? frame * .09f : (frame - 50) * -.04f, 3, frame < 50 ? 7 : 6);
        if (frame >= 70) _district.Remove(_landmark);
        _scene.Views.Clear();
        _scene.Batches.Clear();
        _scene.ViewProjection = Look(eye, forward);
        _scene.Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default);
        _district.AppendTo(_scene);
        _hud.Begin(1.5f);
        for (int i = 0; i < views; i++)
        {
            var position = i switch { 0 => eye + Vector3.UnitX, 1 => eye, 2 => new(32, 4, 28), _ => new(-25, 5, -30) };
            var direction = i == 1 ? new Vector3(-forward.X, forward.Y, -forward.Z) : forward;
            _scene.Views.Add(new(_feeds[i], Look(position, direction), position));
            _hud.Image(new(i * 96, 192, 96, 64), _feeds[i]);
        }
        _hud.AppendTo(_scene);
        return _scene;

        static Matrix4x4 Look(Vector3 from, Vector3 direction) =>
            Matrix4x4.CreateLookAt(from, from + direction, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(.9f, 1.5f, .1f, 21);
    }
}
