using Mantis.Rendering;
using MantisProject.Great;

namespace MantisProject.Hounds;

/// <summary>What Art/hounds/bake.cs has made ahead, in the small files of <see cref="Cast"/>: a fifth of what a model file needs.</summary>
internal static class Kept
{
    /// <summary>The number of a material is stored as a share of 16, see <see cref="DogCoat.Grow"/>.</summary>
    public static void Save(string path, IEnumerable<SkinPart> parts) => Cast.Save(path, parts.Select(p =>
    {
        float kinds = p.Name == "body" ? 16 : 1;
        return new Cast(p.Name, [.. p.Mesh.Vertices.ToArray().Select(v => v with { Color = v.Color with { Z = v.Color.Z / kinds } })], [.. p.Mesh.Indices], [.. p.Influences], [.. p.Palette], []);
    }));

    /// <param name="name">Such as dog-near.</param>
    public static SkinPart[] Load(string name)
    {
        using var file = Mantis.Game.Assets.Open(typeof(Kept).Assembly, $"Hounds/{name}.cast") ?? throw new InvalidDataException($"{name} is missing under Assets/Hounds. Run Art/recipes.cs.");
        return [.. Cast.Load(file).Select(p => p.Part(_ => System.Numerics.Matrix4x4.Identity, null, null))];
    }
}
