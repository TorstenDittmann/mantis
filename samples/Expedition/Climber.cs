using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The climber: her rig, the graph that plays its clips, what she wears and her hair. Art/climber.py and Art/motion.py build
/// the rig. Rig space is Y up and faces +Z, with her left at +X. Walking feet move back at exactly the clip's speed.
/// </summary>
internal static class Climber
{
    public const float WalkSpeed = 1.4f, RunSpeed = 3;
    /// <summary>The pull up onto the summit: its length, and how the clip divides the way up and forward.</summary>
    public const float MantleSeconds = 1.7f, MantlePath = 2.02f, MantleRise = 1.55f;
    /// <summary>How far the soles stand from the wall in the climbing poses.</summary>
    public const float Reach = .235f;

    public static readonly SkinnedModel Model = Scenes.Rig("climber");
    public static readonly AnimatorGraph Graph = Behavior();
    public static readonly FaceRig Faces = new(Model, Expressions());
    public static readonly int Head = Model.FindBone("head"), Chest = Model.FindBone("spine_03"), Neck = Model.FindBone("neck_01"),
        EyeL = Model.FindBone("eye_l"), EyeR = Model.FindBone("eye_r"), Pelvis = Model.FindBone("pelvis");

    public static int Part(string name)
    {
        for (int i = 0; i < Model.Parts.Count; i++) if (Model.Parts[i].Name == name) return i;
        throw new ArgumentException($"No part '{name}'.");
    }

    private static (string, float)[] Both(string name, float weight) => [($"{name}Left", weight), ($"{name}Right", weight)];

    private static Dictionary<string, FaceShape> Expressions() => new()
    {
        ["blink"] = new(Both("eyeBlink", 1)),
        // Teeth together and brows down: the last meters of a climb.
        ["strain"] = new([.. Both("browDown", .75f), .. Both("eyeSquint", .6f), .. Both("noseSneer", .35f), .. Both("mouthPress", .45f), .. Both("mouthStretch", .3f), .. Both("cheekSquint", .3f)]),
        // The sun stands right in front of her.
        ["dazzled"] = new([.. Both("eyeSquint", .8f), .. Both("cheekSquint", .45f), .. Both("browDown", .35f), ("browInnerUp", .2f), ("jawOpen", .06f)]),
        ["breath"] = new([("jawOpen", .17f), .. Both("mouthLowerDown", .12f), ("browInnerUp", .25f), .. Both("eyeSquint", .15f)]),
        ["wonder"] = new([("browInnerUp", .65f), .. Both("browOuterUp", .38f), .. Both("eyeWide", .28f), ("jawOpen", .11f), .. Both("mouthSmile", .14f)]),
        ["smile"] = new([.. Both("mouthSmile", .62f), .. Both("cheekSquint", .5f), .. Both("eyeSquint", .32f), .. Both("mouthDimple", .25f), ("browInnerUp", .2f)]),
    };

    private static AnimatorGraph Behavior()
    {
        var move = new BlendSpace("vx", "vz", [new("idle", default), new("walk", new(0, WalkSpeed)), new("run", new(0, RunSpeed))]) { MatchSpeed = true };
        var wall = new BlendSpace("lean", "vx", [new("wall_r", new(-1, 0)), new("wall", default), new("wall_l", new(1, 0))]) { Mode = BlendSpaceMode.Cartesian };
        var haul = new BlendSpace("pull", "vx", [new("haul0", default), new("haul1", new(1, 0))]) { Mode = BlendSpaceMode.Cartesian };
        Condition climbing = Condition.IsTrue("climbing"), mantling = Condition.IsTrue("mantling"), hauling = Condition.IsTrue("hauling"),
            free = Condition.IsFalse("climbing"), done = Condition.IsFalse("mantling"), idle = Condition.IsFalse("hauling");
        var body = new AnimatorLayer("body",
        [
            new("move", move), new("wall", wall), new("mantle", new ClipMotion("mantle")) { Loop = false }, new("haul", haul)
        ],
        [
            new("move", "wall", .35f, climbing), new("wall", "mantle", .2f, mantling), new("wall", "move", .35f, free, done),
            new("mantle", "move", .3f, done), new("move", "haul", .45f, hauling), new("haul", "move", .5f, idle)
        ]);
        return new(Model,
        [
            new("vx", ParameterKind.Float), new("vz", ParameterKind.Float), new("lean", ParameterKind.Float), new("pull", ParameterKind.Float),
            new("climbing", ParameterKind.Bool), new("mantling", ParameterKind.Bool), new("hauling", ParameterKind.Bool)
        ], [body]);
    }

    // ---- What she wears

    private readonly record struct Fabric(string Weave, float Tiles, float Relief, float Rough, Vector3 Tint, float Thread = 1, float Wear = .5f, float Fuzz = .6f, float Polish = .05f,
        float Mud = .6f, float Spread = 1, string? Paint = null);

    private static readonly Vector3 Loden = new(.040f, .078f, .112f), Crimson = new(.20f, .028f, .026f);

    private static readonly Dictionary<string, Fabric> Wardrobe = new()
    {
        ["coat"] = new("wool", 3.6f, .85f, .9f, Loden, .9f, .55f, .9f),
        ["skirt"] = new("wool", 3.6f, .85f, .9f, Loden, .9f, .55f, .9f),
        ["scarf"] = new("knit", 5.5f, 2.0f, .93f, Crimson, .9f, .4f, 1.3f, Mud: .15f),
        ["tail0"] = new("knit", 5.5f, 2.0f, .93f, Crimson, .9f, .4f, 1.3f, Mud: .15f),
        ["tail1"] = new("knit", 5.5f, 2.0f, .93f, Crimson, .9f, .4f, 1.3f, Mud: .15f),
        ["hat"] = new("knit", 5.5f, 1.3f, .94f, new(.50f, .43f, .32f), .9f, .3f, 1.3f, Mud: .2f),
        ["canvas"] = new("canvas", 4, 1, .88f, new(.105f, .115f, .062f), .8f, .9f, .25f, Mud: .75f),
        ["blanket"] = new("tweed", 3.2f, 1.1f, .95f, new(.30f, .25f, .20f), 1, .3f, 1, Mud: .35f),
        ["trousers"] = new("twill", 8, 1, .88f, new(.052f, .048f, .046f), .8f, .7f, .5f, Mud: .85f, Spread: 2),
        ["leather"] = new("leather", 3, 1.1f, .55f, new(.095f, .040f, .018f), .7f, 1.1f, 0, .2f, Mud: .3f, Spread: 3),
        ["gloves"] = new("leather", 1.3f, 1.2f, .58f, new(.105f, .052f, .026f), .7f, 1, 0, .2f, Mud: .45f, Spread: .5f),
        ["rope"] = new("canvas", 6, 1.6f, .9f, new(.42f, .34f, .22f), .9f, .3f, .4f, Mud: .4f),
        ["boots"] = new("leather", 1.6f, 1.1f, .62f, new(.80f, .66f, .56f), .7f, 1.2f, 0, .2f, Mud: .95f, Spread: .6f, Paint: "boots.jpg"),
    };

    /// <summary>
    /// The pose's meshes with their materials. A rig carries no images, so each part finds its look by name. The skin is
    /// deformed on the GPU, and the parts share the pose's buffers. Cloth and hair are drawn elsewhere.
    /// </summary>
    public static List<(string Name, Mesh Mesh, RenderPass Passes)> Dress(SkinPose pose, Assets assets)
    {
        var parts = new List<(string, Mesh, RenderPass)>();
        for (int i = 0; i < pose.Meshes.Count; i++)
        {
            string name = Model.Parts[i].Name;
            var bare = pose.Meshes[i];
            if (name is "scalp" or "skirt" or "tail0" or "tail1") continue;
            var (mesh, passes) = name switch
            {
                "skin" => (Shaded(bare, Skin(assets)), RenderPass.Both),
                "eyes" => (Shaded(bare, assets.Surface("eyes").CreateMaterial(new PbrMaterial(Vector4.One, 0, .07f)).With("ball", Scenes.Look("eyes.jpg"))), RenderPass.Both),
                "teeth" => (Mapped(bare, "teeth.jpg", new(new(.72f, .68f, .62f, 1), 0, .25f), AlphaMode.Opaque), RenderPass.Both),
                "brows" => (Mapped(bare, "brows.png", new(new(.35f, .3f, .27f, 1), 0, .7f), AlphaMode.Blend), RenderPass.Transparent),
                "lashes" => (Mapped(bare, "lashes.png", new(new(.2f, .17f, .16f, 1), 0, .7f), AlphaMode.Blend), RenderPass.Transparent),
                "brass" => (new Mesh(bare.Vertices, bare.Indices) { Skin = bare.Skin, Material = new(new(.52f, .37f, .16f, 1), 1, .42f) }, RenderPass.Both),
                _ => (Shaded(bare, Cloth(name, assets)), RenderPass.Both)
            };
            parts.Add((name, mesh, passes));
        }
        return parts;
    }

    private static Mesh Shaded(Mesh bare, ShaderMaterial look) => new(bare.Vertices, bare.Indices) { Skin = bare.Skin, Shading = look };

    private static Mesh Mapped(Mesh bare, string picture, PbrMaterial look, AlphaMode alpha) => new(bare.Vertices, bare.Indices)
    {
        Skin = bare.Skin, Material = look, Uv1 = Array.ConvertAll(bare.Vertices, v => v.UV),
        Maps = new(Scenes.Look(picture), Alpha: alpha, DoubleSided: alpha == AlphaMode.Blend)
    };

    public static ShaderMaterial Cloth(string name, Assets assets, TextureMap? paint = null)
    {
        var f = Wardrobe[name];
        paint ??= f.Paint is { } file ? Scenes.Look(file) : null;
        var look = assets.Surface(paint == null ? "cloth" : "painted").CreateMaterial(new PbrMaterial(Vector4.One, 0, f.Rough))
            .With("look", new Vector4(f.Tiles, f.Relief, f.Rough, f.Spread)).With("tint", new Vector4(f.Tint, f.Thread))
            .With("wear", new Vector4(f.Wear, f.Fuzz, f.Polish, 0)).With("soil", new Vector4(.135f, .115f, .095f, f.Mud))
            .With("weave", Scenes.Look(f.Weave + ".jpg")).With("relief", Scenes.Look(f.Weave + "-relief.jpg"));
        return paint == null ? look : look.With("paint", paint);
    }

    private static ShaderMaterial Skin(Assets assets) => assets.Surface("skin").CreateMaterial(new PbrMaterial(Vector4.One, 0, .45f)
    {
        Scatter = new(.52f, .21f, .12f), ScatterDepth = .0045f
    }).With("look", new Vector4(.80f, .74f, .70f, 0)).With("portrait", Scenes.Look("skin.jpg"));

    // ---- Hair

    /// <summary>
    /// Shoulder-length strands that come out below the hat and end in the scarf, in the space of the rig at rest. They move
    /// with the bone of the head.
    /// </summary>
    public static Mesh Hair(Assets assets, float keep)
    {
        var scalp = Model.Parts[Part("scalp")].Mesh;
        var roots = HairStrands.Scatter(scalp, 9000, 5);
        var strands = new List<HairStrand>();
        // The lowest edge of the hat around the head. Hair above it stays below the wool.
        const int Sides = 48;
        var brim = new float[Sides];
        Array.Fill(brim, float.MaxValue);
        foreach (var v in Model.Parts[Part("hat")].Mesh.Vertices) brim[Side(v.Position)] = Min(brim[Side(v.Position)], v.Position.Y);
        static int Side(Vector3 p) => (int)((Atan2(p.X, p.Z) / Tau + .5f) * Sides) % Sides;
        Vector3 skull = new(0, 1.712f, .018f), size = new(.083f, .118f, .103f);
        foreach (var root in roots)
        {
            var p = root.Position;
            // What starts under the crown of the hat never shows.
            if (p.Y > 1.785f) continue;
            float r = root.Random, turn = Atan2(p.X, p.Z), behind = .5f - .5f * Cos(turn);
            float tress = Floor(turn * 7 + p.Y * 40), clump = Sin(turn * 23) * .6f + Sin(turn * 41 + 1.3f) * .4f, wave = tress * 2.4f + r * .9f;
            float length = .165f + .05f * behind + .03f * Sin(r * 91) + .012f * clump;
            const int Joints = 8;
            var points = new Vector3[Joints];
            points[0] = p;
            var way = Vector3.Normalize(root.Normal * .3f + new Vector3(p.X * 2.2f, -1.1f, p.Z - .02f));
            var at = p;
            for (int j = 1; j < Joints; j++)
            {
                float t = j / (Joints - 1f);
                // Strands part in front and fall beside the face.
                var side = new Vector3(Sign(p.X) * .55f * Max(0, Cos(turn)) * (1 - t), 0, -.35f * Max(0, Cos(turn)) * (1 - t));
                var curl = new Vector3(Sin(wave + t * 5.5f + clump), 0, Cos(wave * 1.7f + t * 4.7f)) * (.30f + .08f * clump);
                way = Vector3.Normalize(way * .55f + new Vector3(0, -.62f, 0) + side * .3f + curl * .35f);
                at += way * (length / (Joints - 1));
                // Stay outside the head and the neck, in locks of different depth.
                bool hidden = at.Y > brim[Side(at)] - .004f;
                float shell = hidden ? .90f : 1.0f + .035f * r + .02f * clump;
                var out_ = (at - skull) / (size * (1.0f + .035f * r + .02f * clump));
                float d = out_.Length();
                if (d < 1) at = skull + out_ / d * size * shell;
                else if (hidden && d > shell) at = skull + out_ / d * size * shell;
                var neck = new Vector2(at.X, at.Z + .005f);
                float around = neck.Length(), clear = .064f + .012f * r;
                if (at.Y < 1.64f && around < clear) (at.X, at.Z) = (neck.X / around * clear, neck.Y / around * clear - .005f);
                points[j] = at;
            }
            strands.Add(new(points, .00055f + .0002f * r) { Root = new(r, r, r), Tip = new(r, r, r) });
        }
        var shading = assets.Surface("hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Hair = new(Depth: .02f, Backlight: .12f) })
            .With("tone", new Vector4(.020f, .010f, .0055f, .5f));
        var mesh = HairStrands.Build(strands, shading.Factors, keep, keep < .5f ? 4 : 0);
        return new(mesh.Vertices, mesh.Indices) { Shading = shading };
    }
}
