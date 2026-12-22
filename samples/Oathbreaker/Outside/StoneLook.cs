using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The surfaces of stone and rock that the whole castle shares. The functions and their inputs are described in
/// Art/outside/stone.glsl and rock.glsl. Make a variant with <c>With("tone", ...)</c>, once, at load.
/// </summary>
internal static class StoneLook
{
    private static readonly Assets Store = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly Dictionary<string, TextureMap> Tiles = Store.Scene("outside_maps").Primitives.ToDictionary(p => p.MeshName, p => new TextureMap(p.Mesh.Maps!.MetallicRoughness!.Image, Anisotropy: 8));
    /// <summary>Relief of a face dressed with the chisel: slope in RG, height in B, tone in A.</summary>
    public static TextureMap Ashlar => Tiles["ashlar"];
    /// <summary>Relief of broken rock.</summary>
    public static TextureMap Cliff => Tiles["cliff"];

    private static ShaderMaterial Make(string surface) => Store.Surface(surface).CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f)).With("ashlar", Ashlar);
    /// <summary>Weathered stone under the open sky, with snow, frost, moss and stains.</summary>
    public static readonly ShaderMaterial Weathered = Make("outside_stone");
    /// <summary>The same stone where no snow falls: gate passage, crypt, chapel and hall. Smoother, darker and drier.</summary>
    public static readonly ShaderMaterial Sheltered = Weathered.With("coat", new Vector4(0, .25f, 0, 1)).With("tone", new Vector4(.185f, .175f, .16f, .78f)).With("other", new Vector4(.235f, .21f, .175f, .6f));
    /// <summary>Plain faces whose joints are painted, for the parts of the castle that nobody reaches. UV is metres along the wall and up.</summary>
    public static readonly ShaderMaterial Courses = Make("outside_courses");
    public static readonly ShaderMaterial Rock = Make("outside_rock").With("cliff", Cliff);
    /// <summary>Ground under snow. The vertex color says how deep it lies and whether setts are below.</summary>
    public static readonly ShaderMaterial Ground = Store.Surface("outside_snow").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f)).With("ashlar", Ashlar).With("cliff", Cliff);
}
