using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>XYZ, normal (zero for unlit), linear RGBA tint, texture coordinates (origin top left).</summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Vertex(Vector3 Position, Vector3 Normal, Vector4 Color, Vector2 UV);

[StructLayout(LayoutKind.Sequential)]
public readonly record struct Instance(Matrix4x4 Model, Vector4 Color);

/// <summary>Immutable geometry. Reuse a mesh across frames to upload it only once.</summary>
public sealed class Mesh(Vertex[] vertices, uint[] indices)
{
    public Vertex[] Vertices { get; } = vertices;
    public uint[] Indices { get; } = indices;
}

public sealed class Atlas(int width, int height, byte[] pixels)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    public byte[] Pixels { get; } = pixels;
    public static Atlas White { get; } = new(1, 1, [255, 255, 255, 255]);
}

/// <summary>Set a fresh array when changing instance data. Hosts cache immutable arrays by identity.</summary>
public readonly record struct Batch(Mesh Mesh, Instance[] Instances);

/// <summary>One ordered draw list with an immutable RGBA8 nearest/clamped atlas.</summary>
public sealed class Scene
{
    public Vector4 ClearColor { get; set; } = new(.045f, .065f, .13f, 1);
    public Matrix4x4 ViewProjection { get; set; } = Matrix4x4.Identity;
    public Atlas Texture { get; set; } = Atlas.White;
    public List<Batch> Batches { get; } = [];
    public void Add(Mesh mesh, Instance[] instances) => Batches.Add(new(mesh, instances));
    public void Add(Mesh mesh, Matrix4x4 model, Vector4 color) => Add(mesh, [new Instance(model, color)]);
}
