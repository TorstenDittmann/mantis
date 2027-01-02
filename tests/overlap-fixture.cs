using System.Numerics;
using System.Text.Json;
using Mantis.Native;
using Mantis.Rendering;

namespace Mantis.Probe;

// A red plate lies a small gap above a green floor. A camera looks at it from a distance and at an angle, and moves a
// little from frame to frame. Every green pixel inside the plate lost the depth test that the gap should have won.
internal static class Program
{
    private const int Width = 320, Height = 200, Frames = 6;

    private static Mesh Quad(float size, Vector4 color, bool turned)
    {
        Vertex V(float x, float z) => new(new(x * size, 0, z * size), Vector3.UnitY, color, default);
        // Another diagonal and other corners, as two objects that were built apart have.
        return turned ? new([V(-1, 1), V(1, 1), V(1, -1), V(-1, -1)], [0, 1, 2, 0, 2, 3]) : new([V(-1, 1), V(1, 1), V(1, -1), V(-1, -1)], [1, 2, 3, 1, 3, 0]);
    }

    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "Overlap", "standard");
        Mesh floor = Quad(1, new(0, 1, 0, 1), false), plate = Quad(1, new(1, 0, 0, 1), true);
        int shot = 0;
        foreach (string arg in args)
        {
            // Distance, angle between the view and the floor in degrees, gap.
            float[] f = [.. arg.Split(',').Select(t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture))];
            float angle = f[1] * MathF.PI / 180;
            bool found = false;
            for (int i = 0; i < Frames; i++)
            {
                var target = new Vector3(37.3f, 1.7f, -21.9f);
                var eye = target + f[0] * (1 + .0137f * i) * Vector3.Normalize(new(.31f * MathF.Cos(angle), MathF.Sin(angle), .95f * MathF.Cos(angle)));
                var scene = new Scene
                {
                    ViewProjection = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.9f, (float)Width / Height, .1f, 4000)
                };
                var model = Matrix4x4.CreateRotationY(.37f) * Matrix4x4.CreateTranslation(target);
                // The plate first, so that the floor wins every pixel with equal depth.
                scene.Add(plate, Matrix4x4.CreateScale(f[0] * .3f) * model * Matrix4x4.CreateTranslation(0, f[2], 0), Vector4.One);
                scene.Add(floor, Matrix4x4.CreateScale(f[0] * .9f) * model, Vector4.One);
                string file = $"{shot++}.png";
                host.Draw(scene, file);
                found |= SurfaceOverlaps.Find(scene, Width, Height).Total > 0;
            }
            Console.WriteLine(JsonSerializer.Serialize(new { distance = f[0], angle = f[1], gap = f[2], found }));
        }
    }
}
