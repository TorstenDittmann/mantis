using System.Collections.Concurrent;
using System.Numerics;
using System.Reflection;
using Mantis.Rendering;

namespace Mantis.Game;

/// <summary>
/// Seeded detail maps baked by <c>mantis finishes</c> into <c>Assets/Finishes</c>. They are generated, not
/// committed, so <see cref="Find"/> returns null when a build has none and the game keeps its plain factors.
/// </summary>
public static class Finishes
{
    internal const string Folder = "Finishes/";
    private static readonly ConcurrentDictionary<(Assembly, string), (Atlas Color, Atlas Normal, Atlas Orm)?> Images = new();
    private static readonly ConcurrentDictionary<(Assembly, string, int), SurfaceMaps?> Cache = new();

    /// <summary>
    /// The color, normal and occlusion-roughness-metallic maps of one finish, sampled from UV1 with
    /// repeat wrapping. Base color multiplies the vertex color, so one finish suits every tint.
    /// </summary>
    public static SurfaceMaps? Find(Assembly assembly, string id, int anisotropy = 8) =>
        Cache.GetOrAdd((assembly, id, anisotropy), static key => Load(key.Item1, key.Item2) is not var (color, normal, orm) ? null :
            new SurfaceMaps(
                BaseColor: new TextureMap(color, TexCoord: 1, Anisotropy: key.Item3),
                Normal: new TextureMap(normal, TexCoord: 1, Anisotropy: key.Item3),
                MetallicRoughness: new TextureMap(orm, TexCoord: 1, Anisotropy: key.Item3),
                Occlusion: new TextureMap(orm, TexCoord: 1, Anisotropy: key.Item3)));

    // One set of images serves every anisotropy.
    private static (Atlas Color, Atlas Normal, Atlas Orm)? Load(Assembly assembly, string id) =>
        Images.GetOrAdd((assembly, id), key =>
        {
            var source = Assets.SourceOf(key.Item1);
            Atlas? Read(string suffix)
            {
                string path = $"{Folder}{key.Item2}.{suffix}.mtex";
                using var stream = source.Open(path);
                if (stream == null) return null;
                var image = new Atlas(PreparedTexture.Load(stream));
                AssetStream.Loaded(stream, image);
                return image;
            }
            return Read("color") is { } color && Read("normal") is { } normal && Read("orm") is { } orm ? (color, normal, orm) : null;
        });

    /// <summary>
    /// Give a mesh a finish. Each triangle is box-projected along its dominant normal axis, with one texture
    /// tile every <paramref name="tile"/> model units. Vertices shared by triangles facing different axes are
    /// split so every face samples without stretching. Returns the source unchanged when maps is null.
    /// </summary>
    public static Mesh Apply(Mesh source, SurfaceMaps? maps, float tile)
    {
        if (maps == null) return source;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tile);
        var vertices = new List<Vertex>(source.Vertices.Length);
        var uv1 = new List<Vector2>(source.Vertices.Length);
        var remap = new Dictionary<(uint, int), uint>();
        var indices = new uint[source.Indices.Length];
        for (int t = 0; t + 2 < source.Indices.Length; t += 3)
        {
            var a = source.Vertices[source.Indices[t]].Position;
            var b = source.Vertices[source.Indices[t + 1]].Position;
            var c = source.Vertices[source.Indices[t + 2]].Position;
            var n = Vector3.Cross(b - a, c - a);
            var m = Vector3.Abs(n);
            int axis = m.X >= m.Y && m.X >= m.Z ? 0 : m.Y >= m.Z ? 1 : 2;
            // Mirror the projection on back-facing sides so the texture is not reversed.
            int side = (axis == 0 ? n.X : axis == 1 ? n.Y : n.Z) < 0 ? 1 : 0;
            for (int k = 0; k < 3; k++)
            {
                uint index = source.Indices[t + k];
                if (!remap.TryGetValue((index, axis * 2 + side), out uint mapped))
                {
                    var v = source.Vertices[index];
                    var p = v.Position / tile;
                    var uv = axis switch { 0 => new Vector2(p.Z, -p.Y), 1 => new Vector2(p.X, -p.Z), _ => new Vector2(p.X, -p.Y) };
                    if (side == 1) uv.X = -uv.X;
                    mapped = (uint)vertices.Count;
                    vertices.Add(v);
                    uv1.Add(uv);
                    remap[(index, axis * 2 + side)] = mapped;
                }
                indices[t + k] = mapped;
            }
        }
        return new Mesh(vertices.ToArray(), indices)
        {
            Material = source.Material, Surface = source.Surface, Maps = source.Maps is { } own
                ? maps with { Alpha = own.Alpha, Cutoff = own.Cutoff, DoubleSided = own.DoubleSided } : maps,
            Uv1 = uv1.ToArray()
        };
    }
}
