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

    public static readonly SkinnedModel Model = Outfit(Scenes.Rig("climber"));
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
        ["breath"] = new([("jawOpen", .065f), .. Both("mouthLowerDown", .12f), ("browInnerUp", .25f), .. Both("eyeSquint", .15f)]),
        ["wonder"] = new([("browInnerUp", .65f), ("browOuterUpLeft", .45f), ("browOuterUpRight", .32f), .. Both("eyeWide", .28f), ("jawOpen", .11f), .. Both("mouthSmile", .14f)]),
        ["smile"] = new([("mouthSmileLeft", .67f), ("mouthSmileRight", .56f), .. Both("cheekSquint", .5f), .. Both("eyeSquint", .32f), ("mouthDimpleLeft", .31f), ("mouthDimpleRight", .19f), ("browInnerUp", .2f)]),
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

    // Extend the short glove under the turned wool cuff and pad the leather over the knuckles.
    // Work in the bind pose once so the lining follows the original weights as the wrist twists.
    private static SkinnedModel Outfit(SkinnedModel rig)
    {
        var parts = rig.Parts.ToArray();
        int index = Array.FindIndex(parts, p => p.Name == "gloves");
        int leather = Array.FindIndex(parts, p => p.Name == "leather");
        var glove = parts[index].Mesh;
        var vertices = glove.Vertices.ToArray();
        var straps = parts[leather].Mesh.Vertices.ToArray();
        var rest = new SkinnedModel([.. rig.Bones]).CreatePose();
        foreach (string side in (string[])["l", "r"])
        {
            Vector3 At(string bone) => rest.BoneWorld(rig.FindBone(bone + "_" + side)).Translation;
            var wrist = At("hand");
            var arm = Vector3.Normalize(wrist - At("lowerarm"));
            // The raised edge of the strap needs clearance over the rolled cuff, including
            // when the forearm turns and the wool bunches on the inside.
            foreach (ref var v in straps.AsSpan())
            {
                var offset = v.Position - wrist;
                if (offset.LengthSquared() > .1f * .1f) continue;
                var radial = offset - arm * Vector3.Dot(offset, arm);
                v = v with { Position = v.Position + radial * .06f };
            }
            foreach (ref var v in vertices.AsSpan())
            {
                if (v.Position.X * wrist.X < 0) continue;
                float at = Vector3.Dot(v.Position - wrist, arm);
                float lining = Math.Clamp((.044f - at) / .055f, 0, 1);
                float pad = .0016f + .0011f * Math.Clamp(1 - Abs(at - .105f) / .04f, 0, 1);
                var radial = v.Position - wrist - at * arm;
                v = v with
                {
                    Position = v.Position + pad * v.Normal + lining * (.39f * radial - .026f * arm),
                    Color = v.Color with { X = v.Color.X * (1 - .32f * lining) }
                };
            }
        }
        parts[index] = parts[index].With(new Mesh(vertices, glove.Indices));
        parts[leather] = parts[leather].With(new Mesh(straps, parts[leather].Mesh.Indices));
        return new(parts, [.. rig.Bones], [.. rig.Clips]);
    }

    private readonly record struct Fabric(string Weave, float Tiles, float Relief, float Rough, Vector3 Tint, float Thread = 1, float Wear = .5f, float Fuzz = .6f, float Polish = .05f,
        float Mud = .6f, float Spread = 1, string? Paint = null);

    private static readonly Vector3 Loden = new(.040f, .078f, .112f), Crimson = new(.20f, .028f, .026f);

    private static readonly Dictionary<string, Fabric> Wardrobe = new()
    {
        ["coat"] = new("wool", 3.6f, .85f, .9f, Loden, .9f, .55f, .9f),
        ["skirt"] = new("wool", 3.6f, .85f, .9f, Loden, .9f, .55f, .9f),
        ["scarf"] = new("knit", 24, 1.0f, .93f, Crimson, .9f, .4f, 1.3f, Mud: .15f),
        ["tail0"] = new("knit", 24, 1.0f, .93f, Crimson, .9f, .4f, 1.3f, Mud: .15f),
        ["tail1"] = new("knit", 24, 1.0f, .93f, Crimson, .9f, .4f, 1.3f, Mud: .15f),
        ["hat"] = new("knit", 24, 1.0f, .94f, new(.50f, .43f, .32f), .9f, .3f, 1.3f, Mud: .2f),
        ["canvas"] = new("canvas", 4, 1, .88f, new(.105f, .115f, .062f), .8f, .9f, .25f, Mud: .75f),
        ["blanket"] = new("tweed", 3.2f, 1.1f, .95f, new(.30f, .25f, .20f), 1, .3f, 1, Mud: .35f),
        ["trousers"] = new("twill", 8, 1, .88f, new(.052f, .048f, .046f), .8f, .7f, .5f, Mud: .85f, Spread: 2),
        ["leather"] = new("leather", 3, 1.1f, .55f, new(.095f, .040f, .018f), .7f, 1.1f, 0, .2f, Mud: .3f, Spread: 3),
        ["gloves"] = new("leather", 1.7f, .52f, .69f, new(.125f, .053f, .020f), .5f, .72f, .1f, .1f, Mud: .26f, Spread: .5f),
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
            if (name == "hat") Ribs(bare.Vertices);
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

    // Ribs of wool are finer than a pixel from a few steps away. Alpha tells the surface how far each of them turns to a side,
    // so that it can smooth them out there.
    private static void Ribs(Vertex[] vertices)
    {
        for (int i = 0; i < vertices.Length; i++)
        {
            var v = vertices[i];
            Vector2 out_ = Vector2.Normalize(new(v.Position.X, v.Position.Z - .01f)), n = new(v.Normal.X, v.Normal.Z);
            vertices[i] = v with { Color = v.Color with { W = .5f + .5f * Math.Clamp(out_.X * n.Y - out_.Y * n.X, -1, 1) } };
        }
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
            .With("wear", new Vector4(f.Wear, f.Fuzz, f.Polish, name == "hat" ? 1 : 0)).With("soil", new Vector4(.135f, .115f, .095f, f.Mud))
            .With("weave", Scenes.Look(f.Weave + ".jpg")).With("relief", Scenes.Look(f.Weave + "-relief.jpg"));
        return paint == null ? look : look.With("paint", paint);
    }

    private static ShaderMaterial Skin(Assets assets) => assets.Surface("skin").CreateMaterial(new PbrMaterial(Vector4.One, 0, .45f)
    {
        Scatter = new(.52f, .21f, .12f), ScatterDepth = .0045f
    }).With("look", new Vector4(.76f, .68f, .66f, 0)).With("portrait", Scenes.Look("skin.jpg"));

    // ---- Hair

    /// <summary>How far the skin of head and neck is from an upright axis, without the ears. An angle of zero is the front.</summary>
    private static class Skull
    {
        public const float Middle = .035f;
        private const int Sides = 64, Rows = 30;
        private const float Low = 1.50f, Step = .01f;
        private static readonly float[] Radius = Measure();

        private static float[] Measure()
        {
            var points = new List<Vector3>();
            foreach (var v in Model.Parts[Part("skin")].Mesh.Vertices)
            {
                var p = v.Position - new Vector3(0, 0, Middle);
                if (Abs(p.X) > .066f && p.Y is > 1.60f and < 1.705f || p.Y < Low - .02f) continue;
                points.Add(new(Atan2(p.X, p.Z), p.Y, Sqrt(p.X * p.X + p.Z * p.Z)));
            }
            var radius = new float[Sides * Rows];
            for (int j = 0; j < Rows; j++)
                for (int i = 0; i < Sides; i++)
                {
                    float sum = 0, all = 1e-20f, angle = i * Tau / Sides - PI;
                    foreach (var p in points)
                    {
                        float a = Abs(p.X - angle);
                        a = Min(a, Tau - a) * .08f;
                        float weight = Exp(-(a * a + (p.Y - Low - j * Step) * (p.Y - Low - j * Step)) / .00016f);
                        (sum, all) = (sum + weight * p.Z, all + weight);
                    }
                    radius[j * Sides + i] = sum / all;
                }
            return radius;
        }

        public static float At(float angle, float y)
        {
            float a = (angle / Tau + .5f) * Sides, b = Math.Clamp((y - Low) / Step, 0, Rows - 1.001f);
            int i = (int)Floor(a), j = (int)b;
            (a, b) = (a - i, b - j);
            float R(int k, int l) => Radius[l * Sides + (k % Sides + Sides) % Sides];
            return float.Lerp(float.Lerp(R(i, j), R(i + 1, j), a), float.Lerp(R(i, j + 1), R(i + 1, j + 1), a), b);
        }
    }

    /// <summary>
    /// Hair tied low behind her head and tucked into the scarf, with a few loose locks at the temples, in the space of the rig
    /// at rest. Nothing leaves the wool of the hat: strands start below its edge or run under it along the skull. The green
    /// of a strand says how freely the wind moves it.
    /// </summary>
    public static Mesh Hair(Assets assets, float keep)
    {
        var scalp = Model.Parts[Part("scalp")].Mesh;
        var strands = new List<HairStrand>();
        // The lowest edge of the hat around the head.
        const int Sides = 48;
        var brim = new float[Sides];
        Array.Fill(brim, float.MaxValue);
        foreach (var v in Model.Parts[Part("hat")].Mesh.Vertices) brim[Side(Atan2(v.Position.X, v.Position.Z - Skull.Middle))] = Min(brim[Side(Atan2(v.Position.X, v.Position.Z - Skull.Middle))], v.Position.Y);
        static int Side(float angle) => (int)((angle / Tau + .5f) * Sides) % Sides;
        foreach (var root in HairStrands.Scatter(scalp, 14000, 5))
        {
            var p = root.Position;
            float r = root.Random, turn = Atan2(p.X, p.Z - Skull.Middle), edge = brim[Side(turn)];
            // What starts high under the hat never shows.
            if (p.Y > edge + .022f) continue;
            float side = turn < 0 ? -1 : 1, lock_ = Floor(p.Y * 260 + Abs(turn) * 5), u = Frac(Sin(lock_ * 12.9898f) * 43758.547f), v = Frac(Sin(r * 78.233f + lock_) * 12543.17f);
            const int Joints = 10;
            var points = new Vector3[Joints];
            points[0] = p;
            // All of it runs back around the head to one place in the nape, in thin locks that lie over each other.
            float from = Abs(turn), to = PI - .10f - .22f * u, low = 1.575f - .012f * v, lift = .0015f + .0055f * u + .0035f * v;
            for (int j = 1; j < Joints; j++)
            {
                float t = j / (Joints - 1f), around = from + (to - from) * (1 - Pow(1 - t, 1.35f)), down = t * t * (.55f + .45f * t);
                float y = p.Y + (low - p.Y) * down + .004f * Sin(t * 7 + u * 6) * (1 - t);
                var way = new Vector3(side * Sin(around), 0, Cos(around));
                y = Min(y, brim[Side(side * around)] - .002f + .02f * Max(0, 1 - t * 5));
                // Close to the head under the wool, and fuller towards the knot.
                float out_ = Skull.At(around, y) + lift * Min(1, t * 4) * (1 + 1.4f * Sin(PI * t));
                points[j] = new Vector3(0, y, Skull.Middle) + way * out_;
            }
            strands.Add(new(points, .00050f + .00022f * r) { Root = new(r, 0, r), Tip = new(.35f + .5f * r, 0, r) });
        }
        // Locks that have come loose in front of the ears and curl towards the jaw.
        int seed = 0;
        foreach (var (at, count, length, spread) in ((float, int, float, float)[])[(1.08f, 34, .13f, .005f), (1.24f, 30, .10f, .004f), (.92f, 9, .10f, .003f)])
            foreach (float side in (ReadOnlySpan<float>)[-1, 1])
            {
                float bend = Hash(seed++) - .5f, own = length * (.85f + .3f * Hash(seed++));
                for (int i = 0; i < count; i++)
                {
                    float a = Hash(seed++), b = Hash(seed++), c = Hash(seed++), turn = at + .10f * (a - .5f) + .05f * bend, edge = brim[Side(side * turn)];
                    const int Joints = 11;
                    var points = new Vector3[Joints];
                    float mine = own * (.35f + .8f * b);
                    for (int j = 0; j < Joints; j++)
                    {
                        float t = j / (Joints - 1f), y = edge + .012f - mine * t, wave = Sin(t * 5.2f + bend * 5 + a * .7f);
                        // Along the side of the face, a little in front of it, thinner towards the end.
                        float around = turn + (.10f * t - .16f * t * t) * (1 + bend) + .035f * wave * t;
                        var way = new Vector3(side * Sin(around), 0, Cos(around));
                        float away = .0022f + .012f * t * (1 - .4f * t);
                        points[j] = new Vector3(spread * (c - .5f) * t, y, Skull.Middle) + way * (Skull.At(around, y) + away + spread * (b - .5f) * (.5f + t));
                    }
                    strands.Add(new(points, .00044f + .00018f * c) { Root = new(a, 0, b), Tip = new(.4f + .6f * a, 1, b) });
                }
            }
        static float Frac(float x) => x - Floor(x);
        static float Hash(int i) => Frac(Sin(i * 127.1f + 311.7f) * 43758.547f);
        var shading = assets.Surface("hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Hair = new(Depth: .02f, Backlight: .05f) })
            .With("tone", new Vector4(.040f, .019f, .009f, .55f));
        var mesh = HairStrands.Build(strands, shading.Factors, keep, keep < .5f ? 4 : 0);
        return new(mesh.Vertices, mesh.Indices) { Shading = shading };
    }
}
