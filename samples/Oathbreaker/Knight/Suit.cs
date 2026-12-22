using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A suit of armour that armory.cs forged, dressed in its surfaces. Everyone who wears the same suit shares it.</summary>
internal sealed class Suit
{
    private static readonly Dictionary<(string, Tarnish), Suit> Made = [];
    public SkinnedModel Model { get; }
    /// <summary>What stands in for a model farther away and casts its shadow.</summary>
    public static readonly Dictionary<SkinnedModel, SkinnedModel> Lesser = [];

    /// <summary>How a suit has aged: the clean metal and its roughness, the oxide and how much of it, and edge wear, rust and soot.</summary>
    public readonly record struct Tarnish(Vector4 Bare, Vector4 Patina, Vector4 Wear)
    {
        public static readonly Tarnish Kept = new(new(.44f, .445f, .46f, .25f), new(.060f, .055f, .052f, .95f), new(1, .5f, 0, 0));
    }

    public static Suit Of(string rig, Tarnish? tarnish = null) =>
        Made.TryGetValue((rig, tarnish ?? Tarnish.Kept), out var suit) ? suit : Made[(rig, tarnish ?? Tarnish.Kept)] = new(rig, tarnish ?? Tarnish.Kept);

    private Suit(string rig, Tarnish tarnish)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        var grain = new TextureMap(Grain.Bake(1024, 5), Anisotropy: 8);
        var steel = assets.Surface("plate").CreateMaterial(new PbrMaterial(Vector4.One, 1, .3f)).With("grain", grain).With("bare", tarnish.Bare).With("patina", tarnish.Patina).With("wear", tarnish.Wear);
        var brass = steel.With("bare", new Vector4(.62f, .40f, .17f, .32f)).With("patina", new Vector4(.075f, .058f, .036f, .8f)).With("wear", new Vector4(1, .05f, tarnish.Wear.Z, 0));
        var band = assets.Surface("band").CreateMaterial(new PbrMaterial(Vector4.One, 1, .3f)).With("grain", grain).With("oath", new TextureMap(Inscription.Bake(160), WrapS: 33071, WrapT: 33071, Anisotropy: 8));
        // A blade is wiped after every fight, so it stays brighter than the plates.
        var blade = steel.With("bare", new Vector4(.52f, .525f, .54f, .17f)).With("patina", new Vector4(.075f, .070f, .066f, .7f)).With("wear", new Vector4(1, .25f * tarnish.Wear.Y, tarnish.Wear.Z, 0));
        var (paint, shape) = Heraldry.Bake(1024);
        var shield = assets.Surface("shield").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f)).With("paint", new TextureMap(paint, WrapS: 33071, WrapT: 33071, Anisotropy: 8)).With("relief", new TextureMap(shape, WrapS: 33071, WrapT: 33071, Anisotropy: 8))
            .With("frame", new Vector4(Rig.At(Rig.Shield).X, Rig.At(Rig.Shield).Y + Heraldry.Top, Heraldry.Wide, Heraldry.Tall));
        var under = assets.Surface("under");
        var mail = under.CreateMaterial(new PbrMaterial(Vector4.One, 1, .4f)).With("fabric", new Vector4(0, 0, 0, 0));
        var cloth = under.CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f)).With("fabric", new Vector4(1, 0, 0, 0)).With("tint", new Vector4(.055f, .040f, .034f, .9f));
        var leather = under.CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f)).With("fabric", new Vector4(2, 0, 0, 0)).With("tint", new Vector4(.060f, .034f, .020f, .55f));
        Model = Dress(rig); Lesser[Model] = Dress(rig + "_far");

        SkinnedModel Dress(string file)
        {
            var source = assets.Rig(file); var bound = source.CreatePose(SkinningMode.Gpu);
            // The file lists its joints in the order of the skeleton, whatever order its nodes are read in.
            int[] joints = [.. Enumerable.Range(0, Rig.Count)];
            return new([.. source.Parts.Select((part, i) =>
            {
                var mesh = part.Name switch
                {
                    "band" => new Mesh(part.Mesh.Vertices, part.Mesh.Indices) { Shading = band },
                    "cap" => new Mesh([.. part.Mesh.Vertices.Select(v => v with { Color = Vector4.One })], part.Mesh.Indices) { Material = new PbrMaterial(new(.006f, .006f, .006f, 1), 0, .95f) },
                    "brass" => Dressed(part.Mesh, brass), "blade" => Dressed(part.Mesh, blade), "shield" => Dressed(part.Mesh, shield), "mail" => Dressed(part.Mesh, mail), "cloth" => Dressed(part.Mesh, cloth), "leather" => Dressed(part.Mesh, leather),
                    _ => Dressed(part.Mesh, steel),
                };
                return new SkinPart(part.Name, mesh, joints, Rig.InverseBind, bound.Meshes[i].Skin!.Weights);
            })], Rig.Bind, []);
        }
    }

    /// <summary>Hand the shader the point on the unposed armour, which its color cannot hold in a file.</summary>
    private static Mesh Dressed(Mesh source, ShaderMaterial material) => new([.. source.Vertices.Select(v => v with
    {
        Color = new(v.Position, MathF.Round(v.Color.W * 255)), UV = new(v.Color.X, v.Color.Y)
    })], source.Indices) { Shading = material };
}
