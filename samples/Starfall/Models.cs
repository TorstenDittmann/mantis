using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

internal static class Models
{
    public static readonly Mesh Fighter = Ship("fighter");
    public static readonly Mesh Raider = Ship("raider");
    public static readonly Mesh Crown = Ship("crown");

    public static Vector4 Ink(int rgb, float alpha = 1) =>
        new((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

    private static Mesh Ship(string id)
    {
        var mesh = Assets.Load(typeof(ProjectGame).Assembly).Mesh(id);
        // Rotate the Y-up GLB onto the flight plane. Bake cool shadows and bright
        // bevels once so banking never hides a ship against the nebula.
        static Vector3 Flight(Vector3 v) => new(v.X, -v.Z, v.Y);
        Vector3 sun = Vector3.Normalize(new(-.57f, .86f, .8f));
        return new Mesh(Array.ConvertAll(mesh.Vertices, v =>
        {
            float diffuse = Math.Max(0, Vector3.Dot(Flight(v.Normal), sun));
            Vector4 light = new(.6f + .63f * diffuse, .56f + .72f * diffuse, .8f + .34f * diffuse, 1);
            return new Vertex(Flight(v.Position), Vector3.Zero, v.Color * light, Sky.Solid.Vertices[0].UV);
        }), mesh.Indices);
    }
}
