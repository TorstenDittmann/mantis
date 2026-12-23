using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A suit of armour that armory.cs forged, dressed in its surfaces. Everyone who wears the same suit shares it.</summary>
internal sealed class Suit
{
    private static readonly Dictionary<(string, Tarnish), Suit> Made = [];
    public SkinnedModel Model { get; }
    /// <summary>What stands in for a model across a room, and at the far end of a hall. The last one casts the shadow at every distance.</summary>
    public static readonly Dictionary<SkinnedModel, (SkinnedModel Mid, SkinnedModel Far)> Lesser = [];

    /// <summary>How a suit has aged: the clean metal and its roughness, the oxide and how much of it, and edge wear, rust and soot.</summary>
    public readonly record struct Tarnish(Vector4 Bare, Vector4 Patina, Vector4 Wear)
    {
        /// <summary>The cloth under the plates, and its roughness.</summary>
        public Vector4 Cloth { get; init; } = new(.055f, .040f, .034f, .9f);
        /// <summary>The leather of hands, feet and straps, and its roughness. Then how black the mail is.</summary>
        public Vector4 Hide { get; init; } = new(.060f, .034f, .020f, .55f);
        public float Mail { get; init; }
        /// <summary>The scarf from which his cape hangs, and its roughness.</summary>
        public Vector4 Wool { get; init; } = new(.122f, .0145f, .0155f, .92f);
        /// <summary>Gilded borders instead of brass, with roughness.</summary>
        public Vector4 Gold { get; init; } = new(.62f, .40f, .17f, .32f);
        /// <summary>The engraved borders, with roughness.</summary>
        public Vector4 Latten { get; init; } = new(.62f, .40f, .17f, .30f);
        /// <summary>What the road did: the scars of weapons, mud from below, stains, and how much one plate differs from the next.</summary>
        public Vector4 Battle { get; init; }
        public static readonly Tarnish Kept = new(new(.250f, .257f, .274f, .42f), new(.040f, .035f, .031f, .95f), new(1, .80f, 0, 0)) { Battle = new(1, 1, .85f, .8f), Gold = new(.36f, .235f, .105f, .44f), Latten = new(.38f, .25f, .115f, .43f) };
        /// <summary>The lord's black: steel boiled in oil, crimson silk under it, old gold on its borders.</summary>
        public static readonly Tarnish Raven = new(new(.135f, .138f, .155f, .25f), new(.012f, .012f, .015f, .9f), new(1, 0, .15f, 0)) { Battle = new(.22f, 0, .15f, .15f), Cloth = new(.125f, .006f, .009f, .55f), Hide = new(.012f, .010f, .011f, .42f), Mail = .72f, Gold = new(.60f, .33f, .085f, .27f) };
    }

    public static Suit Of(string rig, Tarnish? tarnish = null) =>
        Made.TryGetValue((rig, tarnish ?? Tarnish.Kept), out var suit) ? suit : Made[(rig, tarnish ?? Tarnish.Kept)] = new(rig, tarnish ?? Tarnish.Kept);

    private Suit(string rig, Tarnish tarnish)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        var grain = new TextureMap(Grain.Bake(1024, 5), Anisotropy: 8);
        var steel = assets.Surface("plate").CreateMaterial(new PbrMaterial(Vector4.One, 1, .3f), Bodies.Solid).With("grain", grain).With("bare", tarnish.Bare).With("patina", tarnish.Patina).With("wear", tarnish.Wear).With("battle", tarnish.Battle).With("scars", new TextureMap(Scars.Bake(1024, 1 / 1.9f, 11), Anisotropy: 8));
        var brass = steel.With("bare", tarnish.Gold).With("patina", new Vector4(.075f, .058f, .036f, .8f)).With("wear", new Vector4(1, .05f, tarnish.Wear.Z, 0));
        var band = assets.Surface("band").CreateMaterial(new PbrMaterial(Vector4.One, 1, .3f), Bodies.Solid).With("grain", grain).With("bare", tarnish.Latten).With("oath", new TextureMap(Inscription.Bake(160), WrapS: 33071, WrapT: 33071, Anisotropy: 8));
        // A blade is wiped after every fight, so it stays brighter than the plates.
        var blade = steel.With("bare", tarnish == Tarnish.Kept ? new Vector4(.40f, .405f, .42f, .26f) : new Vector4(.52f, .525f, .54f, .17f)).With("patina", new Vector4(.075f, .070f, .066f, .7f)).With("wear", new Vector4(1, .25f * tarnish.Wear.Y, tarnish.Wear.Z, 0)).With("battle", tarnish.Battle * new Vector4(.55f, 0, .3f, 0));
        ShaderMaterial Vane(Vector4 bare, Vector4 deep, float temper) => assets.Surface("vane").CreateMaterial(new PbrMaterial(Vector4.One, 1, .3f), Bodies.Solid).With("grain", grain).With("bare", bare).With("deep", deep).With("bright", new Vector4(1, temper, temper > 0 ? 2.1f : 1.25f, 0));
        var vane = Vane(tarnish.Bare * new Vector4(1.05f, 1.05f, 1.1f, 1.05f), new(.006f, .0065f, .009f, .8f), .8f); var gilt = Vane(tarnish.Gold * new Vector4(1.35f, 1.25f, 1.1f, 1), new(.060f, .036f, .014f, .8f), 0);
        var (paint, shape) = Heraldry.Bake(1024);
        var shield = assets.Surface("shield").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f), Bodies.Solid).With("paint", new TextureMap(paint, WrapS: 33071, WrapT: 33071, Anisotropy: 8)).With("relief", new TextureMap(shape, WrapS: 33071, WrapT: 33071, Anisotropy: 8))
            .With("frame", new Vector4(Rig.At(Rig.Shield).X, Rig.At(Rig.Shield).Y + Heraldry.Top, Heraldry.Wide, Heraldry.Tall));
        var under = assets.Surface("under");
        var mail = under.CreateMaterial(new PbrMaterial(Vector4.One, 1, .4f), Bodies.Solid).With("fabric", new Vector4(0, tarnish.Mail, 0, 0));
        var cloth = under.CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), Bodies.Solid).With("fabric", new Vector4(1, 0, 0, 0)).With("tint", tarnish.Cloth);
        var leather = under.CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f), Bodies.Solid).With("fabric", new Vector4(2, 0, 0, 0)).With("tint", tarnish.Hide);
        var wool = under.CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), Bodies.Solid).With("fabric", new Vector4(3, 0, 0, 0)).With("tint", tarnish.Wool);
        Model = Dress(rig); Lesser[Model] = (Dress(rig + "_mid"), Dress(rig + "_far")); foreach (string end in (string[])["", "_mid", "_far"]) assets.ReleaseRig(rig + end);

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
                    "vane" => new Mesh(part.Mesh.Vertices, part.Mesh.Indices) { Shading = vane }, "gilt" => new Mesh(part.Mesh.Vertices, part.Mesh.Indices) { Shading = gilt },
                    "brass" => Dressed(part.Mesh, brass), "blade" => Dressed(part.Mesh, blade), "shield" => Dressed(part.Mesh, shield), "mail" => Dressed(part.Mesh, mail), "cloth" => Dressed(part.Mesh, cloth), "leather" => Dressed(part.Mesh, leather), "wool" => Dressed(part.Mesh, wool),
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
