using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The surface functions of Art/ with their photographed pictures. Each surface has two: color with the height in alpha,
/// and the normal, roughness and occlusion. They are read once, when the first mesh needs them.
/// </summary>
internal static class Finishes
{
    private static readonly Assets Prepared = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly string[] Names = ["brick", "plaster", "rough", "planed", "rust", "ground", "soil"];
    // Lazy, because the workers that read the pictures would wait for a static constructor.
    private static readonly Lazy<Dictionary<Stuff, ShaderMaterial>> Made = new(Make);

    /// <summary>The finish of a material, or null for the few plain ones.</summary>
    public static ShaderMaterial? Of(Stuff stuff) => Made.Value.GetValueOrDefault(stuff);

    public static Atlas Picture(string path)
    {
        using var file = Assets.Open(typeof(ProjectGame).Assembly, path) ?? throw new FileNotFoundException(path);
        return Assets.ReadJpeg(file);
    }

    private static Dictionary<string, (TextureMap Color, TextureMap Data)> Read()
    {
        var maps = new (TextureMap, TextureMap)[Names.Length];
        Parallel.For(0, Names.Length, i =>
        {
            Atlas color = Picture($"surfaces/{Names[i]}-color.jpg"), normal = Picture($"surfaces/{Names[i]}-normal.jpg"), data = Picture($"surfaces/{Names[i]}-data.jpg");
            byte[] c = color.Pixels, n = normal.Pixels, d = data.Pixels;
            for (int k = 0; k < c.Length; k += 4) (c[k + 3], n[k + 2], n[k + 3]) = (d[k], d[k + 1], d[k + 2]);
            maps[i] = (new(color, Anisotropy: 8), new(normal, Anisotropy: 8));
        });
        return Names.Zip(maps).ToDictionary(p => p.First, p => p.Second);
    }

    private static Dictionary<Stuff, ShaderMaterial> Make()
    {
        var pictures = Read();
        ShaderMaterial Two(string surface, string first, string second, float metallic = 0, float roughness = 1)
        {
            var (a, b) = (pictures[first], pictures[second]);
            return One(surface, first, metallic, roughness).With(second, b.Color).With(second + "data", b.Data);
        }
        ShaderMaterial One(string surface, string name, float metallic, float roughness) =>
            Prepared.Surface(surface).CreateMaterial(new PbrMaterial(Vector4.One, metallic, roughness), new MaterialState { Blend = MaterialBlend.Opaque })
                .With(name, pictures[name].Color).With(name + "data", pictures[name].Data);
        ShaderMaterial Wood(string surface, float rough, float deep, float gloss) => Two(surface, "rough", "planed").With("look", new Vector4(rough, deep, gloss, 0));
        ShaderMaterial Metal(float metallic, float roughness, float chips, float scratches, float dust, Vector4 under) =>
            One("metal", "rust", metallic, roughness).With("chips", new Vector4(chips, scratches, dust, 0)).With("under", under);
        return new()
        {
            [Stuff.Brick] = Two("wall", "brick", "plaster"),
            [Stuff.Yard] = Two("wall", "brick", "plaster").With("wall", new Vector4(1, 11, 0, 0)),
            [Stuff.Floor] = Wood("floor", .42f, .004f, .85f),
            [Stuff.Timber] = Wood("wood", .66f, .009f, 1),
            [Stuff.Bench] = Wood("bench", .3f, .004f, .8f),
            [Stuff.Fine] = Wood("wood", .08f, 0, .6f),
            [Stuff.Painted] = Wood("painted", .55f, .005f, 1).With("coat", new Vector4(.085f, .15f, .125f, .58f)),
            [Stuff.Ground] = Two("ground", "ground", "soil"),
            [Stuff.Iron] = Metal(.85f, .5f, .4f, 1, .5f, new(.5f, .42f, .4f, .15f)),
            [Stuff.Brass] = Metal(.95f, .3f, .3f, .8f, .4f, new(.28f, .22f, .12f, .7f)),
            [Stuff.Enamel] = Metal(0, .26f, .3f, .5f, .9f, new(.45f, .4f, .38f, .1f))
        };
    }
}
