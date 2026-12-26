using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>What the coat needs to know of a body: its bones, how far the hair stands off the skin, and a last push of every point.</summary>
internal sealed record Frame(Bone[] Rest, Func<int, Matrix4x4> At, Func<Vector3, float> Stand, Func<Vector3, Vector3> Mould);

/// <summary>Puts the bodies that Art/hounds/bake.cs has cast on their bones. Only this is done when the game begins.</summary>
internal static class DogCoat
{
    /// <summary>The longest fur and the widest hair, in metres. The baked numbers are shares of them.</summary>
    public const float Longest = .075f, Widest = .008f, Broadest = .032f;

    /// <summary>A direction along the skin as two numbers, and back.</summary>
    public static Vector2 Flat(Vector3 lie, Vector3 n) { var (x, y) = Axes(n); return new(.5f + .5f * Vector3.Dot(lie, x), .5f + .5f * Vector3.Dot(lie, y)); }
    private static (Vector3, Vector3) Axes(Vector3 n) { var x = Vector3.Normalize(Vector3.Cross(n, Abs(n.Y) < .9f ? Vector3.UnitY : Vector3.UnitX)); return (x, Vector3.Cross(n, x)); }

    public static SkinnedModel Grow(IReadOnlyList<SkinPart> cast, ShaderMaterial skin, Frame? frame = null)
    {
        frame ??= new(DogBody.Rest, DogBody.At, DogBody.Stand, DogBody.Mould); var body = cast.First(p => p.Name == "body");
        // The material's number was put between 0 and 1 to be stored.
        return new([Hold(frame, "body", new Mesh([.. body.Mesh.Vertices.ToArray().Select(v => v with { Color = v.Color with { Z = Round(v.Color.Z * 160) / 10 } })], body.Mesh.Indices) { Shading = skin }, [.. Enumerable.Range(0, body.Influences.Count).Select(i => On(body, i))])], frame.Rest, []);
    }

    /// <summary>One part held by the dog's own bones. The influences count the bones themselves here, not a palette.</summary>
    private static SkinPart Hold(Frame frame, string name, Mesh mesh, SkinWeights[] weights)
    {
        int[] bones = [.. weights.SelectMany(w => (int[])[w.A, w.B, w.C, w.D]).Distinct().Order()]; var slot = new int[frame.Rest.Length]; for (int i = 0; i < bones.Length; i++) slot[bones[i]] = i;
        return new(name, mesh, bones, [.. bones.Select(b => { Matrix4x4.Invert(frame.At(b), out var m); m.M14 = m.M24 = m.M34 = 0; m.M44 = 1; return m; })], [.. weights.Select(w => new SkinWeights(slot[w.A], slot[w.B], slot[w.C], slot[w.D], w.Weights))]);
    }
    private static SkinWeights On(SkinPart part, int vertex) { var w = part.Influences[vertex]; return new(part.Palette[w.A], part.Palette[w.B], part.Palette[w.C], part.Palette[w.D], w.Weights); }
}
