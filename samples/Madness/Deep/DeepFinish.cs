using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What the places below the ice are made of. The pictures come from the foundry, and Art/deep/stone.glsl lays them.</summary>
internal static class DeepFinish
{
    /// <summary>What a chapter names in its Packs before it shows anything from below the ice.</summary>
    public static string[] Packs => ["deep", Matter.Pack("sandstone"), Matter.Pack("slate"), Matter.Pack("rubble")];

    // The foundry's stones are as dark as real ones. These walls take their tone from the vertices, so every picture is lifted to the same light.
    private static float Gain(string name) => name switch { "slate" => 6.3f, "rubble" => 5.4f, _ => 4.3f };

    /// <summary>Stone with what lies and grows on it.</summary>
    /// <param name="look">Frost, damp, dust and ice on the ground, each from 0 to 1.</param>
    /// <param name="over">How much grit lies on level places.</param>
    /// <param name="polish">How smooth something has rubbed it.</param>
    public static ShaderMaterial Stone(Vector4 look, float over = .3f, float polish = 0, string picture = "sandstone", string lies = "rubble", float repeat = 1.8f, float relief = 1)
    {
        var (color, data, _) = Matter.Pictures(picture); var (top, topData, _) = Matter.Pictures(lies);
        return Stock.Of("deep").Surface("deep_stone").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back })
            .With("stone", color).With("stonedata", data).With("over", top).With("overdata", topData).With("look", look).With("grain", new Vector4(repeat, relief, over, polish)).With("gain", new Vector4(Gain(picture), Gain(lies), 0, 0));
    }

    /// <summary>Living rock, for shapes without texture coordinates. Red in the vertex colour is polish, green litter, blue a fresh break.</summary>
    /// <param name="look">Frost, damp, dust, and nothing yet.</param>
    public static ShaderMaterial Rock(Vector4 look, float repeat = 2.4f, float relief = 1, float bright = 1)
    {
        var (color, data, _) = Matter.Pictures("slate"); var (top, topData, _) = Matter.Pictures("rubble"); (top, topData) = (top with { Anisotropy = 4 }, topData with { Anisotropy = 4 });
        return Stock.Of("deep").Surface("deep_rock").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back })
            .With("rock", color with { Anisotropy = 4 }).With("rockdata", data with { Anisotropy = 4 }).With("over", top).With("overdata", topData).With("look", look).With("grain", new Vector4(repeat, relief, bright, 0)).With("gain", new Vector4(Gain("slate"), Gain("rubble"), 0, 0));
    }
}
