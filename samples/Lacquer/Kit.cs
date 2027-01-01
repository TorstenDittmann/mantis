using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>How a part looks: color, surface kind, roughness and metal, as Art/room.glsl reads them.</summary>
internal readonly record struct Finish(float R, float G, float B, float Roughness, float Metal = 0, int Kind = 0);

/// <summary>Merges parts into one mesh, so that a whole set of them costs one draw.</summary>
internal sealed class Kit
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];

    public void Add(Mesh mesh, in Matrix4x4 place, in Finish finish)
    {
        uint start = (uint)_vertices.Count;
        Invert(place, out var back);
        back = Transpose(back);
        foreach (ref readonly var v in mesh.Vertices.AsSpan())
            _vertices.Add(new(Vector3.Transform(v.Position, place), Vector3.Normalize(Vector3.TransformNormal(v.Normal, back)),
                new(finish.R, finish.G, finish.B, finish.Kind), new(finish.Roughness, finish.Metal)));
        foreach (uint i in mesh.Indices) _indices.Add(start + i);
    }

    public void Add(Solid solid, in Matrix4x4 place, in Finish finish) => Add(solid.Mesh, place, finish);

    /// <summary>A box between two corners.</summary>
    public void Box(Vector3 from, Vector3 to, in Finish finish) =>
        Add(Geometry.Cube, CreateScale(to - from) * CreateTranslation((from + to) / 2), finish);

    public Mesh Finish(ShaderMaterial shading) => new([.. _vertices], [.. _indices]) { Shading = shading };
}
