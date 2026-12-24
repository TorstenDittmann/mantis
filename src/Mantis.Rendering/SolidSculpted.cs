using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

public sealed partial class Solid
{
    /// <summary>
    /// A shape that is blended, carved and roughened from others, such as a rock, a stump or a creature. Its surface is found
    /// on a grid, so edges are round by about half a cell and details below two cells disappear.
    /// </summary>
    /// <param name="shape">What to build, in the frame of the mesh. It needs an end.</param>
    /// <param name="cells">Cells along its longest side, from 4 to 256. The triangles grow with the square of it.</param>
    /// <param name="palette">Linear RGBA for a material as the vertex color, mixed where materials meet. White by default.</param>
    /// <param name="parts">
    /// The most hulls of the collider. One is enough for a pebble. More follow hollows and arms, and <see cref="ColliderError"/>
    /// tells how well.
    /// </param>
    public static Solid Sculpted(Sculpture shape, int cells = 48, Func<byte, Vector4>? palette = null, int parts = 8)
    {
        ArgumentNullException.ThrowIfNull(shape);
        if (cells is < 4 or > 256) throw new ArgumentOutOfRangeException(nameof(cells));
        if (parts is < 1 or > 64) throw new ArgumentOutOfRangeException(nameof(parts));
        var (min, max) = shape.Bounds;
        var wide = max - min;
        float size = MathF.Max(wide.X, MathF.Max(wide.Y, wide.Z));
        if (!float.IsFinite(size) || !(size > 0)) throw new ArgumentException("A solid needs an end. Keep the shape within another one.", nameof(shape));
        var colors = new Vector4[256];
        for (int i = 0; i < 256; i++) colors[i] = palette?.Invoke((byte)i) ?? Vector4.One;
        // The parts do not need every detail.
        var fit = new Lazy<(RigidShape[] Parts, double Error)>(() => SculptedParts.Of(shape, size / Math.Min(cells, 40), parts));
        return new(detail => SculptedMesh(shape, size / Math.Max(4, (int)(cells * detail)), colors), () => fit.Value.Parts, () => fit.Value.Error, size);
    }

    private static MeshLevel SculptedMesh(Sculpture shape, float cell, Vector4[] palette)
    {
        // Ground with cells of one unit, so that chunks meet exactly.
        var ground = new SculptedGround(shape.Stretch(new(1 / cell)), 1, int.MaxValue);
        var (min, max) = ground.Shape.Bounds;
        GroundChunk low = ground.ChunkAt(min - Vector3.One), high = ground.ChunkAt(max + Vector3.One);
        var mesh = new SolidMesh();
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        // A corner between sides that look along different axes needs texture coordinates for each. On a sharp edge each face
        // also keeps its own normal.
        var places = new Dictionary<(GroundChunk, int, int, int), uint>();
        for (int z = low.Z; z <= high.Z; z++)
            for (int y = low.Y; y <= high.Y; y++)
                for (int x = low.X; x <= high.X; x++)
                {
                    var chunk = new GroundChunk(x, y, z);
                    var data = ground.Look(chunk);
                    if (data.Distances == null) continue;
                    var (surface, colors) = GroundMesher.Build(data.Distances, data.Materials!, 0, palette);
                    var origin = ground.Origin(chunk);
                    for (int i = 0; i < surface.Indices.Length; i += 3)
                    {
                        Vector3 a = surface.Positions[surface.Indices[i]], b = surface.Positions[surface.Indices[i + 1]], c = surface.Positions[surface.Indices[i + 2]];
                        var face = Vector3.Cross(b - a, c - a);
                        float wide = MathF.Abs(face.X), tall = MathF.Abs(face.Y), deep = MathF.Abs(face.Z);
                        int side = tall >= wide && tall >= deep ? face.Y > 0 ? 2 : 3 : wide >= deep ? face.X > 0 ? 0 : 1 : face.Z > 0 ? 4 : 5;
                        face = Vector3.Normalize(face);
                        for (int k = 0; k < 3; k++)
                        {
                            int corner = surface.Indices[i + k];
                            var normal = SculptedGeometry.Normal(data.Distances, surface.Positions[corner]);
                            bool sharp = Vector3.Dot(face, normal) < .6f;
                            var key = (chunk, corner, side, sharp ? i : -1);
                            if (!places.TryGetValue(key, out uint at))
                            {
                                var p = (origin + surface.Positions[corner]) * cell;
                                // Right and down on each side, as on a box.
                                var uv = side switch
                                {
                                    0 => new Vector2(-p.Z, -p.Y),
                                    1 => new(p.Z, -p.Y),
                                    2 => new(p.X, p.Z),
                                    3 => new(p.X, -p.Z),
                                    4 => new(p.X, -p.Y),
                                    _ => new(-p.X, -p.Y)
                                };
                                places.Add(key, at = (uint)vertices.Count);
                                vertices.Add(new(p, sharp ? face : normal, colors[corner], uv));
                            }
                            indices.Add(at);
                        }
                    }
                }
        if (indices.Count == 0) throw new ArgumentException("The shape has no part that is large enough for its cells.", nameof(shape));
        mesh.Triangles(vertices, indices);
        return mesh.Finish();
    }
}
