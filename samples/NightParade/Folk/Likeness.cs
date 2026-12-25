using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// What one sees of a person: the head with its face, hair and eyes. It is only for the picture, and nothing in the game reads it.
/// Art/folk makes the models from numbers.
/// </summary>
internal sealed class Likeness
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly SurfaceMaps Portrait = Files.Scene("folk_looks").Primitives.First(p => p.MaterialName == "oyuki_face").Mesh.Maps!;
    private static readonly MaterialState Solid_ = new() { Blend = MaterialBlend.Opaque };
    private static readonly ShaderMaterial Skin = Files.Surface("folk_face").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Scatter = new(.38f, .21f, .15f), ScatterDepth = .0030f }, Solid_).With("portrait", Portrait.BaseColor!).With("facts", Portrait.MetallicRoughness!);
    private static readonly ShaderMaterial Eye = Files.Surface("folk_eyes").CreateMaterial(new PbrMaterial(Vector4.One, 0, .06f), Solid_);
    private static readonly ShaderMaterial Strand = Files.Surface("folk_hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f) { Hair = new HairShading(Depth: .006f, Backlight: .8f) }, Solid_);
    private static readonly ShaderMaterial Bristle = Strand.With("grey", new Vector4(.24f, .23f, .22f, .35f));
    private static readonly PbrMaterial Tooth = new(new(.50f, .40f, .27f, 1), 0, .22f) { Scatter = new(.2f, .16f, .10f), ScatterDepth = .002f };
    private static readonly ShaderMaterial Tongue = Files.Surface("folk_hand").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Scatter = new(.3f, .16f, .13f), ScatterDepth = .003f }, Solid_).With("tone", new Vector4(.34f, .10f, .085f, 1));

    /// <summary>Near, across a room, and far away. The parts of the near one keep their shapes.</summary>
    private static readonly Lazy<SkinnedModel>[] Heads = [new(() => Dress(0)), new(() => Dress(1)), new(() => Dress(2))];
    private static SkinnedModel Dress(int level)
    {
        var from = Files.Rig(level switch { 0 => "folk_oyuki_head", 1 => "folk_oyuki_head_mid", _ => "folk_oyuki_head_far" }); var parts = new List<SkinPart>();
        foreach (var part in from.Parts) parts.Add(Wear(from, part, part.Name switch { "skin" => m => new(m.Vertices, m.Indices) { Shading = Skin }, "eyes" => m => new(m.Vertices, m.Indices) { Shading = Eye }, "bristles" => m => new(Hairy(m), m.Indices) { Shading = Bristle }, "tongue" => m => new([.. m.Vertices.Select(v => v with { Color = new(v.Color.X * .34f * Math.Clamp((v.Position.Z - .085f + .040f) / .034f, 0, 1), .45f, 0, 1) })], m.Indices) { Shading = Tongue }, _ => m => new(Plain(m), m.Indices) { Material = Tooth } }));
        int head = from.FindBone("head"); Matrix4x4.Invert(Worlds([.. from.Bones])[head], out var rest); var hair = Comb(level); parts.Add(new("hair", hair, [head], [rest], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), hair.Vertices.Length)], [])); return new([.. parts], [.. from.Bones], []);
    }
    // Red says how open a place is, which plain materials take as their tint.
    private static Vertex[] Plain(Mesh m) => [.. m.Vertices.Select(v => v with { Color = new(v.Color.X, v.Color.X, v.Color.X, 1) })];
    private static Vertex[] Hairy(Mesh m) => [.. m.Vertices.Select(v => v with { Color = new(v.UV.X, 0, 0, 1) })];

    /// <summary>The same part in another material. Its shapes are read back from a pose.</summary>
    private static SkinPart Wear(SkinnedModel of, SkinPart part, Func<Mesh, Mesh> look, string? name = null)
    {
        int index = 0; while (of.Parts[index] != part) index++; var shapes = new List<MorphTarget>();
        if (part.Morphs.Count > 0)
        {
            var pose = of.CreatePose(); var weights = new float[of.Morphs.Count];
            foreach (string shape in part.Morphs) { Array.Clear(weights); weights[of.FindMorph(shape)] = 1; pose.SetMorphs(weights); var moved = pose.Meshes[index].Vertices; shapes.Add(new(shape, [.. moved.Select((v, i) => v.Position - part.Mesh.Vertices[i].Position is var d && d.LengthSquared() > 1e-10f ? d : default)], [.. moved.Select((v, i) => v.Position == part.Mesh.Vertices[i].Position ? default : v.Normal - part.Mesh.Vertices[i].Normal)])); }
        }
        var rest = Worlds([.. of.Bones]); return new(name ?? part.Name, look(part.Mesh), [.. part.Palette], [.. part.Palette.Select(b => Matrix4x4.Invert(rest[b], out var undo) ? undo : throw new InvalidDataException("A bone has no size."))], [.. part.Influences], [.. shapes]);
    }
    public static Matrix4x4[] Worlds(ReadOnlySpan<Bone> bones)
    {
        var to = new Matrix4x4[bones.Length]; for (int i = 0; i < bones.Length; i++) { var b = bones[i]; var own = Matrix4x4.CreateFromQuaternion(b.Rotation) * Matrix4x4.CreateTranslation(b.Translation); to[i] = b.Parent < 0 ? own : own * to[b.Parent]; } return to;
    }

    /// <summary>Strands lie in the model as rows of points. Fewer and thicker ones do from farther away.</summary>
    private static Mesh Comb(int level) => Strands("folk_oyuki_hair", level);
    private static Mesh Strands(string rig, int level)
    {
        const int Points = 12; var rows = Files.Rig(rig).Parts[0].Mesh.Vertices; var strands = new List<HairStrand>(); float keep = level switch { 0 => 1, 1 => .3f, _ => .05f };
        for (int i = 0; i * Points < rows.Length; i++)
        {
            var line = new Vector3[Points]; for (int k = 0; k < Points; k++) line[k] = rows[i * Points + k].Position; var facts = rows[i * Points].UV; var tint = new Vector3(facts.X, SeededNoise.At((int)(line[0].X * 90) + 50, (int)(line[0].Z * 90) + 50), 0); strands.Add(new(line, facts.Y / 1000) { Root = tint, Tip = tint });
        }
        var mesh = HairStrands.Build(strands, new PbrMaterial(Vector4.One, 0, .4f), keep, level switch { 0 => 0, 1 => 7, _ => 4 }); return new(mesh.Vertices, mesh.Indices) { Shading = Strand };
    }

    private static ShaderMaterial Worn(string name, bool both = false, PbrMaterial? of = null) => Files.Surface(name).CreateMaterial(of ?? new PbrMaterial(Vector4.One, 0, .7f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = both ? MaterialCull.None : MaterialCull.Back });
    /// <summary>Her on her heels, in the kimono in which they gave her away. The cloth was draped once, and moves only as far as breath moves it.</summary>
    private static readonly Lazy<SkinnedModel> Sitting = new(() =>
    {
        var from = Files.Rig("folk_oyuki_seat"); var flesh = Worn("folk_hand", false, new PbrMaterial(Vector4.One, 0, .5f) { Scatter = new(.38f, .21f, .15f), ScatterDepth = .0030f }); var silk = Worn("folk_silk", true); var belt = Worn("folk_belt"); var cord = Worn("folk_cord"); var cotton = Worn("folk_cotton", true); var wood = Worn("folk_wood"); var parts = new List<SkinPart>();
        foreach (var part in from.Parts) parts.Add(Wear(from, part, m => new(m.Vertices, m.Indices) { Shading = part.Name switch { "silk" => silk, "belt" or "knot" => belt, "cord" => cord, "sock" or "shirt" => cotton, "comb" => wood, _ => flesh } }));
        // What throws the shadow lies a little below what is seen, or the threads would saw the edge of every fold.
        var worn = from.Parts.Single(p => p.Name == "silk"); parts.Add(Wear(from, worn, m => new([.. m.Vertices.Select(v => v with { Position = v.Position - v.Normal * .007f })], m.Indices) { Shading = silk }, "shade"));
        // Three sides of a tube stand for each point of a strand, and go with its bones.
        var tail = Files.Rig("folk_oyuki_tail").Parts[0]; var hair = Strands("folk_oyuki_tail", 0); parts.Add(new("tail", hair, [.. tail.Palette], [.. Undo(from, tail)], [.. Enumerable.Range(0, hair.Vertices.Length).Select(i => tail.Influences[i / 3])], []));
        return new([.. parts], [.. from.Bones], []);
    });
    private static IEnumerable<Matrix4x4> Undo(SkinnedModel of, SkinPart part) { var rest = Worlds([.. of.Bones]); return part.Palette.ToArray().Select(b => Matrix4x4.Invert(rest[b], out var undo) ? undo : throw new InvalidDataException("A bone has no size.")); }

    private SkinPose? _sits;
    /// <summary>Draw all of her as she sits. Breath goes from 0 to 1.</summary>
    public void Sit(Canvas canvas, in Matrix4x4 place, float breath)
    {
        var model = Sitting.Value; Bone[] bones = [.. model.Bones]; int neck = model.FindBone("neck"), head = model.FindBone("head"), chest = model.FindBone("chest"), spine = model.FindBone("spine"); var rest = Worlds(bones);
        bones[chest] = bones[chest] with { Translation = bones[chest].Translation + new Vector3(0, .0016f, .0010f) * breath, Rotation = Quaternion.CreateFromYawPitchRoll(Turn.X * .04f, -.012f * breath, 0) }; bones[spine] = bones[spine] with { Rotation = Quaternion.CreateFromYawPitchRoll(Turn.X * .04f, .004f * breath, 0) };
        var turn = Quaternion.CreateFromYawPitchRoll(Turn.X * .5f, -Turn.Y * .5f, Turn.Z * .5f); bones[neck] = bones[neck] with { Rotation = turn }; bones[head] = bones[head] with { Rotation = turn }; var now = Worlds(bones);
        var pose = _sits ??= model.CreatePose(SkinningMode.Gpu); pose.SetLocal(bones); for (int i = 0; i < pose.Meshes.Count; i++) canvas.Scene.Batches.Add(new(pose.Meshes[i], [new(place, Vector4.One)]) { Passes = model.Parts[i].Name switch { "silk" => RenderPass.Color, "shade" => RenderPass.Shadow, _ => RenderPass.Both } });
        // The head was made on a standing body, so it is moved to where the neck is now.
        Draw(canvas, Matrix4x4.CreateTranslation(-Worlds([.. Full.Bones])[Full.FindBone("neck")].Translation) * Matrix4x4.CreateFromQuaternion(Quaternion.CreateFromRotationMatrix(now[chest])) * Matrix4x4.CreateTranslation(now[neck].Translation) * place);
    }

    private readonly SkinPose?[] _poses = new SkinPose?[3];
    internal static readonly SkinnedModel Full = Heads[0].Value;
    private readonly Bone[] _bones = [.. Full.Bones]; private readonly float[] _shape = new float[Full.Morphs.Count];

    /// <summary>One shape of the face, from 0 to 1.</summary>
    public float this[string shape] { set => _shape[Full.FindMorph(shape)] = value; }
    public float this[int shape] { set => _shape[shape] = value; }
    /// <summary>Where the eyes look, to the left and up, in radians.</summary>
    public Vector2 Gaze { get; set; }
    /// <summary>How the head is turned on the neck: to the left, up, and to the side.</summary>
    public Vector3 Turn { get; set; }

    public void Draw(Canvas canvas, in Matrix4x4 place)
    {
        float far = Vector3.Distance(canvas.Eye, place.Translation + new Vector3(0, 1.4f, 0)); int level = far < 1.9f ? 0 : far < 9 ? 1 : 2; var model = Heads[level].Value; var pose = _poses[level] ??= model.CreatePose(SkinningMode.Gpu);
        int neck = Full.FindBone("neck"), head = Full.FindBone("head"); var turn = Quaternion.CreateFromYawPitchRoll(Turn.X * .5f, -Turn.Y * .5f, Turn.Z * .5f); _bones[neck] = _bones[neck] with { Rotation = turn }; _bones[head] = _bones[head] with { Rotation = turn };
        // The middle and the far head have fewer bones than the near one.
        var worn = level == 0 ? _bones : [.. model.Bones.Select(b => _bones[Full.FindBone(b.Name)])]; if (model.Morphs.Count > 0) { Span<float> few = stackalloc float[model.Morphs.Count]; for (int i = 0; i < few.Length; i++) few[i] = _shape[Full.FindMorph(model.Morphs[i])]; pose.SetLocal(worn, few); } else pose.SetLocal(worn);
        float blink = MathF.Max(_shape[Full.FindMorph("eyeBlinkLeft")], .4f * _shape[Full.FindMorph("eyeLookDownLeft")]);
        for (int i = 0; i < pose.Meshes.Count; i++) canvas.Scene.Batches.Add(new(pose.Meshes[i], [new(place, model.Parts[i].Name == "eyes" ? new(Gaze.X, Gaze.Y, blink, 1) : Vector4.One)]) { Passes = model.Parts[i].Name == "bristles" ? RenderPass.Color : RenderPass.Both });
    }

    public static void Shows()
    {
        var she = new Lazy<Likeness>(() => new());
        // As bright as the hour asks for, so that a portrait can be taken by day and by night.
        void Under(Canvas canvas, float key, float lift = 0)
        {
            key *= Pow(2, -(canvas.Scene.HdrExposure ?? 0)) * (canvas.Scene.HdrExposure > 1.5f ? 1 : .35f); canvas.Lights.Add(LocalLight.Point(new(.95f, 1.78f + lift, 1.0f), new Vector3(1, .82f, .64f) * .95f * key, 6, shadows: true));
            canvas.Lights.Add(LocalLight.Point(new(-.8f, 1.7f + lift, -.7f), new Vector3(.55f, .72f, 1) * .42f * key, 6)); canvas.Lights.Add(LocalLight.Point(new(-.9f, 1.3f + lift, 1.5f), new Vector3(.8f, .88f, 1) * .10f * key, 6));
        }
        Show.Add("oyuki", c => { Under(c, 1); she.Value.Draw(c, Matrix4x4.Identity); });
        // "oyuki-says" is her first line from its beginning. The seconds since then are the ticks of the picture.
        Show.Add("oyuki-says", c => { Under(c, 1); var place = Matrix4x4.CreateRotationY(-.25f); Matrix4x4.Invert(place, out var back); var mien = new Mien(she.Value, 4); float since = c.Time - .5f; mien.At(c.Time, Vector3.Transform(c.Eye, back), since > 0 ? "“They paid me with a comb.”" : null, since); she.Value.Draw(c, place); });
        Show.Add("oyuki-sits", c => { Under(c, 1, -.58f); Matrix4x4 place = Matrix4x4.Identity; var mien = new Mien(she.Value, 4) { Eye = new(0, .815f, .19f) }; float since = c.Time - .5f; mien.At(c.Time, c.Eye, since > 0 ? "“They paid me with a comb.”" : null, since); she.Value.Sit(c, place, .5f + .5f * Sin(c.Time * Tau / 4.6f)); });
        // The same by a fire, as a guest sees her: the hearth between you, a paper lamp behind her shoulder.
        Mesh[]? room = null;
        Show.Add("oyuki-hearth", c =>
        {
            room ??= [Homes.Matter.Dress(Solid.Box(new(6, .02f, 5)).Mesh, Homes.Matter.Of("tatami", new Homes.Wear(.35f, .3f))), Homes.Matter.Dress(Solid.Box(new(6, 3, .05f)).Mesh, Homes.Matter.Of("clay", new Homes.Wear(.6f, .3f))), Homes.Matter.Dress(Solid.RoundedBox(new(.14f, 3, .14f), .012f).Mesh, Homes.Matter.Of("smoked", new Homes.Wear(.4f, .6f)), 3, true), Homes.Matter.Dress(Solid.RoundedBox(new(1.0f, .09f, .10f), .010f).Mesh, Homes.Matter.Of("smoked", new Homes.Wear(.3f, .8f)), 5), Homes.Matter.Dress(Solid.Box(new(.9f, .02f, .8f)).Mesh, Homes.Matter.Of("ash", new Homes.Wear(.2f, 0)))];
            void Lay(int i, float x, float y, float z) => c.Scene.Add(room[i], Matrix4x4.CreateTranslation(x, y, z), Vector4.One);
            Lay(0, 0, .005f, 0); Lay(1, 0, 1.5f, -1.5f); Lay(2, -1.05f, 1.5f, -1.42f); Lay(2, 1.25f, 1.5f, -1.42f); Lay(3, .1f, .02f, .62f); Lay(3, .1f, .02f, 1.45f); Lay(4, .1f, .018f, 1.03f);
            float flicker = 1 + .06f * Sin(c.Time * 11) + .04f * Sin(c.Time * 23); c.Lights.Add(LocalLight.Point(new(.42f, .26f, .95f), new Vector3(1, .50f, .20f) * .075f * flicker, 7, shadows: true)); c.Lights.Add(LocalLight.Point(new(.85f, 1.05f, .25f), new Vector3(1, .72f, .44f) * .085f, 5, shadows: true)); c.Lights.Add(LocalLight.Point(new(-1.3f, 1.4f, -.5f), new Vector3(.45f, .62f, 1) * .030f, 6)); c.Glow(new Vector3(.16f, .045f, 1.03f), .05f); c.Glow(new Vector3(.08f, .04f, .99f), .035f);
            var mien = new Mien(she.Value, 4) { Eye = new(0, .815f, .19f) }; float since = c.Time - .5f; mien.At(c.Time, c.Eye, since > 0 ? "“They paid me with a comb.”" : null, since); she.Value.Sit(c, Matrix4x4.Identity, .5f + .5f * Sin(c.Time * Tau / 4.6f));
        });
        foreach (string name in Full.Morphs) Show.Add("oyuki-" + name, c => { Under(c, 1); she.Value[name] = 1; if (name.EndsWith("Left")) she.Value[name[..^4] + "Right"] = 1; she.Value.Draw(c, Matrix4x4.Identity); });
    }
}
