using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What the places below the ice are made of. Photographs from Poly Haven under Art/deep/stone.glsl.</summary>
internal static class DeepFinish
{
    /// <summary>A photographed surface: colour, and the slope in red and green with the height in blue. There are "stone", "rock", "debris" and "grit".</summary>
    public static (TextureMap Color, TextureMap Data) Picture(string name)
    {
        foreach (var part in Stock.Of("deep").Scene("deep_surfaces").Primitives) if (part.MaterialName == name) return (part.Mesh.Maps!.BaseColor! with { Anisotropy = 8 }, part.Mesh.Maps!.MetallicRoughness! with { Anisotropy = 8 });
        throw new ArgumentException($"There is no surface '{name}'.");
    }

    /// <summary>Stone with what lies and grows on it.</summary>
    /// <param name="look">Frost, damp, dust and ice on the ground, each from 0 to 1.</param>
    /// <param name="over">How much grit lies on level places.</param>
    /// <param name="polish">How smooth something has rubbed it.</param>
    public static ShaderMaterial Stone(Vector4 look, float over = .3f, float polish = 0, string picture = "stone", string lies = "debris", float repeat = 2.4f, float relief = 1)
    {
        var (color, data) = Picture(picture); var (top, topData) = Picture(lies);
        return Stock.Of("deep").Surface("deep_stone").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back })
            .With("stone", color).With("stonedata", data).With("over", top).With("overdata", topData).With("look", look).With("grain", new Vector4(repeat, relief, over, polish));
    }

    /// <summary>Living rock, for shapes without texture coordinates. Red in the vertex colour is polish, green litter, blue a fresh break.</summary>
    /// <param name="look">Frost, damp, dust, and nothing yet.</param>
    public static ShaderMaterial Rock(Vector4 look, float repeat = 2.6f, float relief = 1, float bright = 1)
    {
        var (color, data) = Picture("rock"); var (top, topData) = Picture("grit"); (top, topData) = (top with { Anisotropy = 4 }, topData with { Anisotropy = 4 });
        return Stock.Of("deep").Surface("deep_rock").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back })
            .With("rock", color with { Anisotropy = 4 }).With("rockdata", data with { Anisotropy = 4 }).With("over", top).With("overdata", topData).With("look", look).With("grain", new Vector4(repeat, relief, bright, 0));
    }
}
