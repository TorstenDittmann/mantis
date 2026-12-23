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
    /// <summary>Oak and fir that stood in the weather for a century, and the iron on it. <see cref="Timber"/> lays the grain into the UV.</summary>
    public static readonly ShaderMaterial Wood = Store.Surface("outside_timber").CreateMaterial(new PbrMaterial(Vector4.One, 0, .85f));
    public static readonly ShaderMaterial Iron = Store.Surface("outside_iron").CreateMaterial(new PbrMaterial(Vector4.One, 1, .5f));
    /// <summary>Iron that holds a fire and casts no shadow, the small one that it casts instead, and the soft dark painted on the ground around it. Lights are points here, flames are not.</summary>
    public static readonly ShaderMaterial Kettle = Iron.With("coat", new Vector4(1, 0, .6f, .7f)), Shade = Iron.With("coat", Vector4.Zero), Gloom = Store.Surface("outside_gloom").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Fog = false });
    public static readonly ShaderMaterial Bark = Wood.With("tone", new Vector4(.052f, .042f, .036f, .9f)).With("other", new Vector4(.085f, .082f, .08f, .8f));
    public static readonly ShaderMaterial Rope = Wood.With("tone", new Vector4(.13f, .10f, .07f, .95f)).With("other", new Vector4(.17f, .15f, .125f, .8f));
    /// <summary>Hay that has lain for a winter.</summary>
    public static readonly ShaderMaterial Hay = Wood.With("tone", new Vector4(.46f, .36f, .18f, .95f)).With("other", new Vector4(.34f, .29f, .19f, .8f)).With("coat", new Vector4(.25f, 0, .5f, .4f));
    /// <summary>Oak that went through a fire, and the pale shafts of arrows.</summary>
    public static readonly ShaderMaterial Charred = Wood.With("tone", new Vector4(.022f, .019f, .018f, .8f)).With("other", new Vector4(.055f, .052f, .05f, .6f));
    public static readonly ShaderMaterial Shaft = Wood.With("tone", new Vector4(.30f, .25f, .18f, .8f)).With("other", new Vector4(.36f, .34f, .30f, .6f)).With("coat", new Vector4(0, 0, .3f, .2f));
    /// <summary>Cloth in the lord's red, and waxed leather.</summary>
    public static readonly ShaderMaterial Banner = Store.Surface("outside_cloth").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f));
    /// <summary>The same cloth where the wind moves it, see Art/outside/flag.vert.glsl. Lay the UV down from the seam.</summary>
    public static readonly ShaderMaterial Flag = Store.Surface("outside_flag").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f));
    /// <summary>The lord's standard: his raven in black on red, between two black hems.</summary>
    public static readonly ShaderMaterial Standard = Store.Surface("outside_standard").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f)).With("device", new TextureMap(Device(256), WrapS: 33071, WrapT: 33071, Anisotropy: 4));
    // The distance to the raven's outline: a half on it, more inside.
    private static Atlas Device(int size)
    {
        var data = new byte[size * size * 4]; Parallel.For(0, size, y => { for (int x = 0; x < size; x++) { byte near = (byte)(255 * Math.Clamp(.5f - 4 * Heraldry.Raven(new Vector2(x + .5f, y + .5f) / size), 0, 1)); int i = 4 * (y * size + x); (data[i], data[i + 1], data[i + 2], data[i + 3]) = (near, near, near, 255); } });
        return new(size, size, data);
    }
    public static readonly ShaderMaterial Leather = Banner.With("tone", new Vector4(.035f, .026f, .021f, .62f)).With("other", new Vector4(.10f, .085f, .07f, .8f)).With("coat", new Vector4(1, 0, .5f, .7f));
    /// <summary>Blood that lies on whatever stands behind it, see Art/night/mark.glsl.</summary>
    public static readonly ShaderMaterial Mark = Store.Surface("night_mark").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, DepthTest = false, Cull = MaterialCull.Front, Order = -11 });
    /// <summary>Words that are cut into whatever stands behind them, see Art/outside/carving.glsl.</summary>
    public static readonly ShaderMaterial Words = Store.Surface("outside_carving").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, DepthTest = false, Cull = MaterialCull.Front, Order = -11 }).With("words", new TextureMap(Carvings.Bake(Store.Font("story_capitals")), WrapS: 33071, WrapT: 33071, Anisotropy: 8));
    /// <summary>Leaded glass with candles behind it, see Art/outside/glass.glsl.</summary>
    public static readonly ShaderMaterial Glass = Store.Surface("outside_glass").CreateMaterial(new PbrMaterial(Vector4.One, 0, .2f));
    public static readonly ShaderMaterial Ice = Store.Surface("outside_ice").CreateMaterial(new PbrMaterial(Vector4.One, 0, .1f));
    public static readonly ShaderMaterial Wax = Ice.With("ice", new Vector4(.60f, .47f, .29f, .34f));
    /// <summary>A raven and its joints, see Art/outside/raven.vert.glsl.</summary>
    public static readonly ShaderMaterial Plumage = Store.Surface("outside_raven").CreateMaterial(new PbrMaterial(Vector4.One, 0, .45f));
    /// <summary>Fir needles, nearly black under their snow.</summary>
    public static readonly ShaderMaterial Needle = Banner.With("tone", new Vector4(.010f, .016f, .013f, .95f)).With("other", new Vector4(.030f, .036f, .026f, .6f)).With("coat", new Vector4(1, 0, 1, .6f));
    /// <summary>Rose canes that have dried and gone grey under frost.</summary>
    public static readonly ShaderMaterial Cane = Wood.With("tone", new Vector4(.13f, .095f, .07f, .85f)).With("other", new Vector4(.24f, .225f, .20f, .8f)).With("coat", new Vector4(1, .3f, 1, .4f));
    /// <summary>Petals of roses that dried on the stem.</summary>
    public static readonly ShaderMaterial Petal = Banner.With("tone", new Vector4(.26f, .012f, .018f, .8f)).With("other", new Vector4(.15f, .035f, .022f, .6f)).With("coat", new Vector4(.8f, 0, .8f, .5f));
    /// <summary>Field stones and rough blocks, darker and with more moss than the castle's ashlar.</summary>
    public static readonly ShaderMaterial Rubble = Weathered.With("tone", new Vector4(.145f, .145f, .145f, .9f)).With("other", new Vector4(.19f, .175f, .15f, .8f)).With("coat", new Vector4(1, .9f, .8f, 1));
    public static readonly ShaderMaterial Slate = Weathered.With("tone", new Vector4(.062f, .066f, .078f, .66f)).With("other", new Vector4(.085f, .078f, .08f, .9f)).With("coat", new Vector4(1.15f, .5f, .9f, .6f));
    /// <summary>Earth that a spade has cut.</summary>
    public static readonly ShaderMaterial Earth = Rock.With("tone", new Vector4(.060f, .046f, .035f, .95f)).With("other", new Vector4(.095f, .078f, .058f, .8f)).With("coat", new Vector4(1, .15f, .5f, .8f)).With("span", new Vector4(3.2f, .9f, 1, 0));
    public static readonly ShaderMaterial Coal = Rock.With("tone", new Vector4(.018f, .016f, .015f, .8f)).With("other", new Vector4(.05f, .045f, .04f, .7f)).With("coat", Vector4.Zero);
    /// <summary>Bell bronze that has gone green, with the words that stand around it, and the same for the bell that fell.</summary>
    public static readonly ShaderMaterial Bronze = Store.Surface("outside_bronze").CreateMaterial(new PbrMaterial(Vector4.One, 1, .4f)).With("legend", new TextureMap(Lettering.Bell(Store.Font("story_capitals")), WrapT: 33071, Anisotropy: 8)), Cracked = Bronze.With("girdle", new Vector4(.03f, .30f, .0032f, 1));
    /// <summary>Ground under snow. The vertex color says how deep it lies and whether setts are below.</summary>
    public static readonly ShaderMaterial Ground = Store.Surface("outside_snow").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f)).With("ashlar", Ashlar).With("cliff", Cliff);
}
