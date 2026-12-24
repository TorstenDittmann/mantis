using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// All the snow of the game. <see cref="Ground"/> is for land, <see cref="Block"/> for things made of snow or covered by it. Surface functions of other
/// pieces get the same snow with the line "//+ ../sky/snow.lib.glsl", see that file.
/// </summary>
internal static class Snow
{
    // Light that enters snow comes out again a little further on, more of the blue than of the red.
    private static readonly PbrMaterial Body = new(Vector4.One, 0, .8f) { Scatter = new(.10f, .13f, .17f), ScatterDepth = .012f };
    /// <summary>Land out of snow, ice and rock. The vertex color says what lies there: snow in R, how hard it is in G, ice in B. See <see cref="Shade"/>.</summary>
    public static ShaderMaterial Ground { get; } = Stock.Core.Surface("sky_ground").CreateMaterial(Body);
    /// <summary>Things: walls of snow blocks, drifts, mounds, a crust on a crate. Instance color: how hard in R (0 is fresh), how dirty in G, blood in B.</summary>
    public static ShaderMaterial Block { get; } = Stock.Core.Surface("sky_block").CreateMaterial(Body);

    /// <summary>The vertex color that <see cref="Ground"/> wants for a kind of ground.</summary>
    public static Vector4 Shade(Stuff stuff) => stuff switch { Stuff.Snow => new(1, .35f, 0, 1), Stuff.Packed => new(1, 1, 0, 1), Stuff.Ice => new(.12f, 1, 1, 1), _ => new(0, 0, 0, 1) };
}
