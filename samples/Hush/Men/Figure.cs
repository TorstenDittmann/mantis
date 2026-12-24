using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

internal enum Hat { Cap, Bowler, Brim, Top, None }

/// <summary>
/// One figure in the clothes of eight men. Every man gets a body of his own from it: his girth, his nose and jaw, his
/// beard, his coat and his hat. Far away and in shadows he has fewer triangles.
/// </summary>
internal static class Figure
{
    public static readonly SkinnedModel Model = Assets.Load(typeof(ProjectGame).Assembly).Rig("man");
    public static readonly Bone[] Bind = [.. Model.Bones];
    private static readonly Matrix4x4[] Rest = World(Bind);
    public static readonly Dictionary<string, MotionClip> Clips = Model.Clips.ToDictionary(c => c.Name);
    public static readonly int Pelvis = B("pelvis"), Neck = B("neck_01"), Head = B("head"), HandL = B("hand_l"), HandR = B("hand_r"), ArmL = B("upperarm_l"), ArmR = B("upperarm_r"), ForeL = B("lowerarm_l"), ForeR = B("lowerarm_r"), ClavL = B("clavicle_l"), ClavR = B("clavicle_r");
    public static readonly int[] Back = [B("spine_01"), B("spine_02"), B("spine_03"), Neck, Head];
    public static readonly bool[] Left = Under("clavicle_l"), Right = Under("clavicle_r"), Top = Under("spine_01");
    public static readonly Dictionary<string, float> Pace = new[] { "walk", "jog", "run" }.ToDictionary(n => n, Measure);

    private static int B(string name) => Model.FindBone(name);
    public static Vector3 At(int bone) => Rest[bone].Translation;
    private static bool[] Under(string name)
    {
        int top = B(name);
        return [.. Enumerable.Range(0, Bind.Length).Select(i => { for (int b = i; b >= 0; b = Bind[b].Parent) if (b == top) return true; return false; })];
    }

    public static Matrix4x4[] World(ReadOnlySpan<Bone> pose)
    {
        var world = new Matrix4x4[pose.Length];
        World(pose, world);
        return world;
    }
    public static void World(ReadOnlySpan<Bone> pose, Matrix4x4[] world)
    {
        for (int i = 0; i < pose.Length; i++)
        {
            var m = Matrix4x4.CreateFromQuaternion(pose[i].Rotation) with { Translation = pose[i].Translation };
            world[i] = pose[i].Parent < 0 ? m : m * world[pose[i].Parent];
        }
    }

    /// <summary>How fast a walk goes: the speed at which its lower foot moves back.</summary>
    private static float Measure(string name)
    {
        var clip = Clips[name];
        var pose = Bind.ToArray();
        int l = B("foot_l"), r = B("foot_r");
        const int n = 60;
        float sum = 0, count = 0;
        Vector3 lastL = default, lastR = default;
        for (int i = 0; i <= n; i++)
        {
            clip.Sample(pose, clip.Duration * i / n * .9999f);
            var world = World(pose);
            Vector3 a = world[l].Translation, b = world[r].Translation;
            if (i > 0)
            {
                float speed = a.Y < b.Y ? lastL.Z - a.Z : lastR.Z - b.Z;
                if (speed > 0) { sum += speed; count++; }
            }
            (lastL, lastR) = (a, b);
        }
        return sum / count * n / clip.Duration;
    }

    // ---- The parts

    /// <summary>A body for one man.</summary>
    /// <param name="Near">All parts with their pictures.</param>
    public sealed record Body(SkinnedModel Near, SkinnedModel Far, SkinnedModel Shade, ShaderMaterial Cloth);

    private static readonly Lazy<Dictionary<string, Mesh>> Looks = new(() => Assets.Load(typeof(ProjectGame).Assembly).Scene("dress").Primitives.ToDictionary(p => p.MaterialName!, p => p.Mesh));
    private static readonly Lazy<TextureMap> Weave = new(() => new(Tiles.Weave(512, 5), Anisotropy: 8));
    private static readonly Lazy<SkinPart[]> Coarse = new(() => [.. Model.Parts.AsParallel().AsOrdered().Select(p => p.Name is "brows" or "lashes" or "eyes" ? p : Reduce(p, p.Name == "boots" ? .12f : .3f))]);
    private static readonly Lazy<SkinPart[]> Plain = new(() => [.. Model.Parts.Where(p => p.Name is not ("brows" or "lashes" or "eyes" or "hair")).AsParallel().AsOrdered().Select(p => Reduce(p, p.Name == "boots" ? .05f : .12f))]);

    /// <summary>Fewer triangles between the same vertices, so that the weights of what is left still fit.</summary>
    private static SkinPart Reduce(SkinPart part, float share)
    {
        var mesh = part.Mesh;
        var less = MeshReducer.Simplify(new Mesh(mesh.Vertices, mesh.Indices), (int)(mesh.IndexCount / 3 * share));
        var places = new Dictionary<(Vector3, Vector2), int>();
        for (int i = 0; i < mesh.VertexCount; i++) places.TryAdd((mesh.Vertices[i].Position, mesh.Vertices[i].UV), i);
        var weights = less.Vertices.Select(v => part.Influences[places[(v.Position, v.UV)]]).ToArray();
        return new(part.Name, new Mesh(less.Vertices, less.Indices), [.. part.Palette], [.. part.Palette.Select(Inverse)], weights);
    }
    private static Matrix4x4 Inverse(int bone) { Matrix4x4.Invert(Rest[bone], out var m); return m; }

    private static float Bump(float x, float at, float wide) { x = (x - at) / wide; return Exp(-x * x); }

    /// <summary>Move a point of the figure to where this man has it.</summary>
    private static Vector3 Form(Vector3 p, Person who)
    {
        float body = 1 - Turn.Smooth(.19f, .26f, Abs(p.X)), front = Turn.Smooth(-.02f, .12f, p.Z);
        float belly = who.Girth * Bump(p.Y, 1.10f, .17f) * body;
        p.X *= 1 + .30f * belly;
        p.Z += belly * (.02f + .16f * front) * Sign(p.Z + .02f);
        if (p.Y > 1.55f)
        {
            // Below the eyes only, so that lids and lashes stay where they are.
            float nose = Bump(p.Y, 1.647f, .016f) * Bump(p.X, 0, .014f) * Turn.Smooth(.13f, .165f, p.Z), jaw = Bump(p.Y, 1.592f, .026f) * Turn.Smooth(.02f, .10f, p.Z);
            p.Z += who.Nose * .014f * nose;
            p.Y -= who.Nose * .004f * nose;
            p.X *= 1 + .16f * who.Jaw * jaw;
            p.Z += .008f * who.Jaw * jaw * Bump(p.X, 0, .03f);
        }
        return p;
    }

    private static float Grain(Vector3 p) { float n = Sin(p.X * 913.1f + p.Y * 1717.3f + p.Z * 2311.7f) * 43758.55f; return n - Floor(n); }

    public static Body Dress(Person who)
    {
        SkinPart Wear(SkinPart part, bool plain)
        {
            float beard = who.Beard;
            var vertices = Array.ConvertAll(part.Mesh.Vertices, v =>
            {
                var p = Form(v.Position, who);
                var tint = Vector3.One;
                if (part.Name == "skin" && v.Position.Y > 1.5f)
                {
                    tint = who.Skin;
                    var q = v.Position;
                    // Along the jaw, over the lip, and not on it.
                    float chin = Turn.Smooth(1.632f, 1.606f, q.Y - .55f * Max(0, Abs(q.X) - .035f)) * Turn.Smooth(.035f, .085f, q.Z) * Turn.Smooth(1.545f, 1.562f, q.Y), lip = Bump(q.Y, 1.6285f, .0055f) * Turn.Smooth(.14f, .155f, q.Z) * Turn.Smooth(.034f, .024f, Abs(q.X)), mouth = Bump(q.Y, 1.6145f, .0065f) * Bump(q.X, 0, .022f) * Turn.Smooth(.14f, .15f, q.Z);
                    float hair = Math.Clamp(Max(chin * (1 - mouth), lip) * Min(1, beard * 1.6f), 0, 1);
                    tint = Vector3.Lerp(tint, who.Hair * (.5f + .9f * Grain(q)), hair * .92f);
                    if (beard > .5f) p += v.Normal * (.004f + .022f * (beard - .5f) * (.5f + Grain(q))) * hair + new Vector3(0, -.03f * (beard - .5f) * chin * Bump(q.X, 0, .04f), 0);
                }
                else if (part.Name == "skin") tint = who.Skin * .8f;
                else if (part.Name is "hair" or "brows") tint = who.Hair * 2.2f;
                else if (part.Name == "clothes") tint = Vector3.Lerp(who.Trousers * who.Trousers / new Vector3(.09f, .045f, .023f), who.Coat * who.Coat / new Vector3(.10f, .085f, .036f), who.Skirt > 0 ? Turn.Smooth(1.0f - who.Skirt, 1.05f - who.Skirt, v.Position.Y) : Turn.Smooth(.97f, 1.0f, v.Position.Y));
                else if (part.Name == "cap") tint = who.Cap * who.Cap / new Vector3(.05f, .034f, .022f);
                else if (part.Name == "boots") tint = new(.55f, .5f, .45f);
                return v with { Position = p, Color = new(tint, 1) };
            });
            Mesh mesh;
            if (plain) mesh = new(vertices, part.Mesh.Indices);
            else
            {
                var look = Looks.Value[part.Name];
                mesh = new(vertices, part.Mesh.Indices) { Surface = look.Surface, Material = look.Material, Maps = look.Maps, Uv1 = Array.ConvertAll(vertices, v => v.UV) };
            }
            return new(part.Name, mesh, [.. part.Palette], [.. part.Palette.Select(Inverse)], [.. part.Influences]);
        }
        bool Shown(string name) => name == "cap" ? who.Hat == Hat.Cap : name != "hair" || who.Hat != Hat.None || who.Name != "oakes";
        var cloth = Assets.Load(typeof(ProjectGame).Assembly).Surface("cloth").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), new MaterialState { DepthWrite = true }).With("weave", Weave.Value)
            .With("thread", new Vector4(who.Coat * who.Coat * .75f, .93f)).With("span", new Vector4(26, .8f, .35f, .3f)).With("dirt", new Vector4(.035f, .026f, .018f, .5f)).With("look", new Vector4(0, 0, 0, .8f));
        SkinnedModel Whole(IEnumerable<SkinPart> parts, bool plain, int fine)
        {
            var all = parts.Where(p => Shown(p.Name)).Select(p => Wear(p, plain)).ToList();
            if (who.Skirt > 0) all.Add(Skirt(who, plain ? null : cloth, fine));
            return new([.. all], [.. Bind], []);
        }
        return new(Whole(Model.Parts, false, 3), Whole(Coarse.Value, false, 2), Whole(Plain.Value, true, 1), cloth);
    }

    /// <summary>The skirt of a long coat. It hangs from the waist, follows both thighs and is open in front.</summary>
    private static SkinPart Skirt(Person who, ShaderMaterial? cloth, int fine)
    {
        int around = 12 * fine, down = 4 * fine;
        bool open = who.Name != "harrow";
        int[] bones = [Pelvis, B("thigh_l"), B("thigh_r"), B("calf_l"), B("calf_r")];
        var vertices = new List<Vertex>();
        var weights = new List<SkinWeights>();
        var indices = new List<uint>();
        float low = 1.03f - who.Skirt;
        Vector3 P(float u, float v)
        {
            // It begins and ends in front. The left side lies over the right one.
            float gap = open ? .10f + .16f * v : -.05f, a = gap + (Tau - 2 * gap) * u;
            float wave = .014f * v * Sin(a * 9 + 1) + .008f * v * Sin(a * 17), rx = .192f + .070f * v + wave, rz = .148f + .074f * v + wave;
            return Form(new Vector3(Sin(a) * rx, 1.03f - who.Skirt * v, .012f + Cos(a) * rz + .02f * (1 - v)), who with { Girth = who.Girth * 1.15f });
        }
        foreach (int side in (int[])[1, -1])
            for (int j = 0; j <= down; j++)
            for (int i = 0; i <= around; i++)
            {
                float u = i / (float)around, v = j / (float)down;
                var p = P(u, v);
                var n = Vector3.Normalize(Vector3.Cross(P(u, v + .02f) - p, P(u + .01f, v) - p));
                if (Vector3.Dot(n, p with { Y = 0 }) < 0) n = -n;
                float left = Turn.Smooth(-.13f, .13f, p.X), thigh = .75f * Turn.Smooth(.02f, .35f, v * who.Skirt), calf = .55f * Turn.Smooth(.50f, .95f, v * who.Skirt);
                float l = left * thigh, r = (1 - left) * thigh;
                vertices.Add(new(p - n * (side < 0 ? .004f : 0), n * side, new(u * 1.25f, v * who.Skirt, .1f + p.Y * .8f, 12.5f), new(side > 0 ? 1 : .25f, 0)));
                // Four at most: the hips, both thighs and the calf on this side.
                float c = (left > .5f ? l : r) * calf;
                weights.Add(new(0, 1, 2, left > .5f ? 3 : 4, new(1 - thigh, left > .5f ? l - c : l, left > .5f ? r : r - c, c)));
                if (i == 0 || j == 0) continue;
                uint k = (uint)vertices.Count - 1, up = k - (uint)around - 1;
                var face = Vector3.Cross(vertices[(int)k - 1].Position - vertices[(int)up - 1].Position, vertices[(int)k].Position - vertices[(int)up - 1].Position);
                bool turn = Vector3.Dot(face, vertices[(int)k].Normal) < 0;
                indices.AddRange(turn ? [up - 1, k, k - 1, up - 1, up, k] : [up - 1, k - 1, k, up - 1, k, up]);
            }
        return new("skirt", new Mesh([.. vertices], [.. indices]) { Shading = cloth }, bones, [.. bones.Select(Inverse)], [.. weights]);
    }

    // ---- What he wears and carries that does not bend

    /// <summary>A hat in the frame of the head.</summary>
    public static Mesh? Cover(Person who)
    {
        var m = new Joiner(3);
        var c = who.Cap * who.Cap;
        var foot = new Vector3(0, .098f, .012f);
        switch (who.Hat)
        {
            case Hat.Bowler:
                m.Turn(Stuff.Wax, foot, 40, c, false, (.092f, -.004f), (.131f, .008f), (.136f, .016f), (.130f, .014f), (.100f, .004f), (.0975f, .012f), (.0985f, .03f), (.098f, .055f), (.088f, .082f), (.062f, .100f), (.03f, .107f), (.0005f, .108f));
                m.Turn(Stuff.Wax, foot, 40, c * .35f, false, (.0985f, .006f), (.1000f, .008f), (.1005f, .026f), (.0985f, .028f));
                break;
            case Hat.Brim:
                m.Turn(Stuff.Wax, foot, 48, c, false, (.092f, -.002f), (.165f, -.006f), (.205f, .004f), (.207f, .009f), (.165f, .000f), (.100f, .005f), (.0975f, .014f), (.097f, .05f), (.089f, .072f), (.05f, .084f), (.0005f, .086f));
                m.Turn(Stuff.Wax, foot, 40, c * 2.2f, false, (.0975f, .007f), (.0995f, .009f), (.0995f, .024f), (.0975f, .026f));
                break;
            case Hat.Top:
                m.Turn(Stuff.Wax, foot, 40, c, false, (.092f, -.002f), (.138f, .006f), (.143f, .014f), (.136f, .011f), (.100f, .004f), (.0965f, .012f), (.093f, .08f), (.0985f, .152f), (.097f, .157f), (.05f, .159f), (.0005f, .159f));
                m.Turn(Stuff.Wax, foot, 40, c * .3f, false, (.097f, .006f), (.099f, .008f), (.0975f, .034f), (.0955f, .036f));
                break;
            default: return null;
        }
        var mesh = m.Single(Stuff.Wax);
        return new(mesh.Vertices, mesh.Indices) { Material = new(Vector4.One, 0, .82f) };
    }

    /// <summary>An iron bar with a claw, or a pistol. The grip is at zero, the business end points along +Z and up is +Y.</summary>
    public static Mesh? Weapon(Arm arm)
    {
        if (arm == Arm.None) return null;
        var m = new Joiner(9);
        Vector3 iron = new(.10f, .10f, .105f), wood = new(.13f, .062f, .028f), brass = new(.55f, .38f, .14f);
        if (arm == Arm.Crowbar)
        {
            m.Tube(Stuff.Wax, [new(0, 0, -.12f), new(0, 0, .1f), new(0, 0, .36f), new(0, .012f, .43f), new(0, .045f, .462f), new(0, .085f, .455f), new(0, .105f, .43f)], [.0095f, .0095f, .0095f, .0095f, .0095f, .008f, .003f], 8, iron, 0);
            m.Beam(Stuff.Wax, new(0, 0, -.12f), new(0, .008f, -.17f), .024f, .006f, iron);
        }
        else
        {
            m.Tube(Stuff.Wax, [new(0, .052f, .0f), new(0, .052f, .06f), new(0, .052f, .225f)], [.0125f, .0115f, .0095f], 10, iron, 0);
            m.Tube(Stuff.Wax, [new(0, .052f, .222f), new(0, .052f, .232f)], [.0118f, .0118f], 10, brass, 0);
            m.Tube(Stuff.Wax, [new(0, .036f, .16f), new(0, .038f, .05f), new(0, .036f, .0f), new(0, .012f, -.028f), new(0, -.03f, -.036f), new(0, -.052f, -.03f)], [.009f, .013f, .017f, .0165f, .0155f, .018f], 10, wood, 0);
            m.Beam(Stuff.Wax, new(0, .066f, -.008f), new(0, .092f, -.024f), .008f, .008f, iron, .002f);
            m.Tube(Stuff.Wax, [new(0, .022f, .035f), new(0, -.002f, .028f), new(0, -.004f, .004f), new(0, .012f, -.012f)], [.002f, .002f, .002f, .002f], 6, brass, 0);
        }
        var mesh = m.Single(Stuff.Wax);
        return new(mesh.Vertices, mesh.Indices) { Material = new(Vector4.One, .85f, .42f) };
    }

    // ---- How he falls

    public static RagdollPart[] Limbs()
    {
        var parts = new List<RagdollPart>
        {
            new("pelvis", RigidShape.Box(new(.15f, .1f, .1f), new(0, .97f, 0))),
            new("spine_01", RigidShape.Box(new(.14f, .09f, .1f), new(0, 1.13f, 0))) { Swing = .4f, Twist = .3f },
            new("spine_03", RigidShape.Box(new(.17f, .13f, .11f), new(0, 1.36f, 0))) { Swing = .4f, Twist = .35f },
            new("head", RigidShape.Sphere(.1f, new(0, 1.70f, .05f))) { Swing = .75f, Twist = .8f },
        };
        foreach (string side in (string[])["l", "r"])
        {
            float x = side == "l" ? 1 : -1;
            Vector3 hip = At(B("thigh_" + side)), knee = At(B("calf_" + side)), foot = At(B("foot_" + side)), arm = At(B("upperarm_" + side)), elbow = At(B("lowerarm_" + side)), hand = At(B("hand_" + side)), tips = At(B("middle_02_" + side));
            parts.Add(RagdollPart.Limb("thigh_" + side, hip, Vector3.Lerp(hip, knee, .96f), .065f, .065f) with { Swing = 1.1f, Twist = .4f, Cone = new(.25f * x, -.75f, .65f) });
            parts.Add(RagdollPart.Limb("calf_" + side, knee, foot, .05f, .052f) with { Axis = Vector3.UnitX, Lower = -.1f, Upper = 2.3f });
            parts.Add(new("foot_" + side, RigidShape.Box(new(.045f, .038f, .125f), foot + new Vector3(0, -.03f, .075f))) { Swing = .5f, Twist = .25f, Along = -Vector3.UnitY });
            parts.Add(RagdollPart.Limb("upperarm_" + side, arm, Vector3.Lerp(arm, elbow, .95f), .045f, .045f) with { Swing = 1.5f, Twist = .9f, Cone = Vector3.Normalize(new(.75f * x, -.45f, .55f)) });
            var along = Vector3.Normalize(hand - elbow);
            parts.Add(RagdollPart.Limb("lowerarm_" + side, elbow, tips, .038f, .038f) with { Axis = Vector3.Normalize(Vector3.Cross(along, new Vector3(-x * .6f, .5f, .6f))), Lower = -.7f, Upper = 1.6f });
        }
        return [.. parts];
    }
}
