using System.Numerics;
using Mantis.Rendering;
using Mantis.Game;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Workshop
{
    private void Book(ShaderMaterial material)
    {
        static TextureMap Art(string file)
        {
            using var image = Open(file);
            return new(Assets.ReadPng(image), WrapS: 33071, WrapT: 33071, Anisotropy: 4);
        }
        var stock = material.With("tooling", Art("cover.png")).With("plate", Art("plate.png"));
        // Red marks the two board faces, blue the outer one.
        var cube = Geometry.Cube;
        var vertices = cube.Vertices.Select(v => v with
        {
            UV = new(.5f + v.Position.X, .5f - v.Position.Y),
            Color = v.Normal.Z < 0 ? new(1, 0, 0, 1) : v.Normal.Z > 0 ? Vector4.One : new(0, 0, 1, 1)
        }).ToArray();
        var block = new Mesh(vertices, cube.Indices) { Shading = stock };
        _scene.Batches.Add(_cover.Bind(block));
        Instance Box(int kind, Vector3 size, Vector3 center) =>
            new(CreateScale(size) * CreateTranslation(center), new(kind, 0, 0, 1));
        _scene.Batches.Add(new(block, [
            Box(0, new(50, 40, .5f), new(0, 0, -.85f)),
            Box(3, new(9.6f, 6.6f, .14f), new(0, 0, -.53f)),
            Box(3, new(.16f, 6.6f, .65f), new(-4.76f, 0, -.23f)),
            Box(1, new(9.35f, 6.34f, .46f), new(0, 0, -.23f)),
            Box(4, new(.34f, 1.16f, .018f), new(2.97f, -3.45f, -.26f))
        ]) { StaticTransforms = true });

        // Turned lacquer fountain pen lying to the right of the page.
        var pen = new Lathe();
        void Barrel(float y, float end, float radius, int color) =>
            pen.Tube(Brass, Y * y, Y * end, radius, color, 28);
        const int lacquer = 0x193232;
        Barrel(-2.08f, 2.19f, .146f, lacquer);
        Barrel(-2.25f, -2.02f, .103f, Honey);
        Barrel(1.05f, 2.13f, .158f, lacquer);
        pen.Orb(Brass, 2.15f * Y, new(.148f), lacquer);
        foreach (float y in new[] { -2.1f, -1.97f, -1.43f, .86f, 1.04f, 1.11f, 2.1f })
            Barrel(y, y + .045f, .162f, Gold);
        pen.Tube(Brass, 2.13f * Y + .14f * Z, 1.34f * Y + .18f * Z, .04f, Gold);
        pen.Orb(Brass, 1.34f * Y + .18f * Z, new(.056f), Gold);
        pen.Grid(Brass, 18, 16, (u, v) =>
        {
            float x = 2 * u - 1;
            float width = (.09f + .12f * v) * (1 - v * v);
            return new(new(width * x, -2.21f - .62f * v, .068f * (1 - x * x) * (1 - v)),
                Vector3.Normalize(new(x, 0, 1)), Dye(v > .35f && MathF.Abs(x) < .08f ? lacquer : Gold), default);
        });
        var penModel = CreateRotationZ(-.264f) * CreateTranslation(6.21f, .03f, -.431f);
        foreach (var mesh in pen.Finish())
            _scene.Batches.Add(new(Geometry.RemoveDegenerateTriangles(new Mesh(mesh.Vertices, mesh.Indices) { Shading = stock }),
                [new(penModel, new(5, 0, 0, 1))]) { StaticTransforms = true });
    }
}
