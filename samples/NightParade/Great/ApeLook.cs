using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Great;

/// <summary>The materials and the models of the giant ape, made once and shared.</summary>
internal static class ApeLook
{
    private static readonly Assets Stock = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly MaterialState Solid = new() { Blend = MaterialBlend.Opaque };
    private static ShaderMaterial Skin => field ??= Stock.Surface("great_skin").CreateMaterial(new PbrMaterial(Vector4.One, 0, .55f) { Scatter = new(.42f, .16f, .10f), ScatterDepth = .009f }, Solid);
    private static ShaderMaterial Hair => field ??= Stock.Surface("great_hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .44f) { Hair = new HairShading(Depth: .05f, Backlight: .7f) }, Solid);
    private static SurfaceMaps Tufts => field ??= new(new TextureMap(ApeCoat.Tufts(), WrapS: 33071, WrapT: 33071, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .34f, DoubleSided: true);
    private static readonly SkinnedModel?[] Models = new SkinnedModel?[3];

    /// <summary>0 up close, 1 across a clearing, 2 far away.</summary>
    public static SkinnedModel Model(int level) => Models[level] ??= ApeBody.Build(Skin, Hair, Tufts, level switch { 0 => 1, 1 => 2, _ => 4 });
}
