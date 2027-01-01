using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Great;

/// <summary>How the lord holds himself. The poses are measured on a body as tall as a man, see <see cref="LordBones.Size"/>. His hands follow the sword: <see cref="Held"/>.</summary>
internal static class LordPose
{
    /// <summary>Both hands on the hilt. <paramref name="guard"/> is where the guard is, <paramref name="blade"/> the way to the point, and <paramref name="edge"/> where the edge looks.</summary>
    public static SatoriPose Held(in SatoriPose p, Vector3 guard, Vector3 blade, Vector3 edge)
    {
        blade = Vector3.Normalize(blade); edge = Vector3.Normalize(edge - blade * Vector3.Dot(edge, blade)); var palm = Vector3.Cross(blade, edge);
        // The thumb lies toward the blade, and the fingers go round the hilt toward the edge.
        return p with { WristR = guard - blade * .080f - edge * .085f - palm * .030f, WristL = guard - blade * .330f - edge * .085f + palm * .030f, AlongR = edge, AlongL = edge, PalmR = palm, PalmL = -palm, CurlR = .92f, CurlL = .92f };
    }

    /// <summary>A piece of the way from one pose to another. The sword turns round the hands at a pace that one can follow: mixed like the rest, it would jump to the other side in a single moment when it has to go from low to high.</summary>
    public static SatoriPose Toward(in SatoriPose was, in SatoriPose to, float t, float most = .17f)
    {
        var p = SatoriPose.Mix(was, to, t); if (!Both(was, out var a, out var from) || !Both(to, out var b, out var goal)) return p;
        float apart = 2 * MathF.Acos(Math.Clamp(MathF.Abs(Quaternion.Dot(a, b)), 0, 1)), turn = t >= .5f ? t : MathF.Min(t, most / MathF.Max(.001f, apart)); var q = Quaternion.Slerp(a, b, turn);
        return Held(p, Vector3.Lerp(from, goal, t), Vector3.Transform(Vector3.UnitX, q), Vector3.Transform(Vector3.UnitY, q));
    }
    /// <summary>How the sword lies, X to the point and Y to the edge, and where its guard is, when both hands are on the hilt.</summary>
    private static bool Both(in SatoriPose p, out Quaternion lies, out Vector3 guard)
    {
        (lies, guard) = (Quaternion.Identity, default); if (Vector3.Distance(p.AlongL, p.AlongR) > .05f || Vector3.Distance(p.PalmL, -p.PalmR) > .05f || p.AlongR.LengthSquared() < .01f) return false;
        var edge = Vector3.Normalize(p.AlongR); var palm = Vector3.Normalize(p.PalmR - edge * Vector3.Dot(p.PalmR, edge)); var blade = Vector3.Cross(edge, palm); guard = p.WristR + blade * .080f + edge * .085f + palm * .030f;
        lies = Quaternion.CreateFromRotationMatrix(new(blade.X, blade.Y, blade.Z, 0, edge.X, edge.Y, edge.Z, 0, palm.X, palm.Y, palm.Z, 0, 0, 0, 0, 1)); return true;
    }

    /// <summary>He stands with the sword before him, its point low.</summary>
    public static readonly SatoriPose Stand = Held(SatoriPose.Stand with { Twist = 0, Hips = new(0, .860f, .050f), Waist = new(0, 1, -.02f), Spine = new(0, 1, -.08f), Front = new(0, -.10f, -1), Tilt = 0, ElbowL = new(-1, -.35f, .2f), ElbowR = new(1, -.35f, .2f), KneeL = new(-.30f, 0, -1), KneeR = new(.30f, 0, -1), FootL = new(-.255f, 0, -.110f), FootR = new(.270f, 0, .150f), TurnL = .25f, TurnR = .60f, Mouth = 0, Lids = 1 }, new(.050f, .990f, -.400f), new(-.10f, -.40f, -1), new(0, -1, .1f));
    /// <summary>The sword high over his head.</summary>
    public static readonly SatoriPose High = Held(Stand with { Hips = new(0, .900f, .060f), Spine = new(0, 1, .06f), Front = new(0, -.18f, -1) }, new(.060f, 1.740f, -.120f), new(.10f, .62f, .78f), new(0, .62f, -.55f));
    /// <summary>He sits on his board, one fist on his thigh, the other on the sword that stands beside him.</summary>
    public static readonly SatoriPose Sit = Stand with { Hips = new(0, .610f, .150f), Waist = new(0, 1, -.06f), Spine = new(0, 1, -.14f), Front = new(0, -.22f, -1), WristL = new(-.250f, .720f, -.140f), AlongL = new(.35f, -.25f, -1), PalmL = new(.1f, -1, .2f), CurlL = .85f, WristR = new(.420f, .800f, -.160f), AlongR = new(-.35f, -.2f, -1), PalmR = new(-1, 0, .3f), ElbowL = new(-1, 0, .4f), ElbowR = new(1, 0, .5f), KneeL = new(-.55f, .5f, -1), KneeR = new(.55f, .5f, -1), FootL = new(-.260f, 0, -.260f), FootR = new(.260f, 0, -.220f), TurnL = .35f, TurnR = .45f };
    /// <summary>On one knee, his weight on the sword that stands before him with its point in the floor.</summary>
    public static readonly SatoriPose Knee = Held(Stand with { Hips = new(0, .400f, .120f), Waist = new(0, 1, -.22f), Spine = new(0, 1, -.42f), Front = new(0, -.55f, -1), KneeL = new(-.35f, .4f, -1), KneeR = new(.35f, -.5f, -1), FootL = new(-.200f, 0, -.260f), FootR = new(.190f, .05f, .420f) }, new(.130f, .560f, -.400f), new(-1, .02f, -.10f), new(-.10f, 0, -1)) with { ElbowL = new(-1, -.3f, .3f), ElbowR = new(1, -.2f, .3f) };
}

/// <summary>Hangs the body of the lord into a pose, and the plates of his skirt with it.</summary>
internal sealed class LordMotion() : RobedMotion(LordBones.Body, TenguBones.SleevePiece, LordBones.HemPiece, r => LordBones.Out(r, 0), .118f, .075f)
{
    /// <summary>What the renderer keeps for this one.</summary>
    public readonly SkinPose?[] Bodies = new SkinPose?[3];
}

/// <summary>The model of the lord of the castle in the ice, read when somebody first sees it, and the turntable.</summary>
internal static class LordLook
{
    private static readonly string[] Names = ["near", "middle", "far"];
    private static readonly SkinnedModel?[] Models = new SkinnedModel?[3]; private static readonly Lock Making = new();
    public static IEnumerable<Action> Parts() { for (int l = 0; l < 3; l++) { int level = l; yield return () => Body(level); } }
    public static SkinnedModel Body(int level)
    {
        if (Models[level] is { } made) return made;
        lock (Making)
        {
            if (Models[level] is { } other) return other; var look = Assets.Load(typeof(ProjectGame).Assembly).Surface("great_lord").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None });
            using var file = Assets.Open(typeof(ProjectGame).Assembly, $"Great/lord-{Names[level]}.cast") ?? throw new InvalidDataException("The lord is missing under Assets/Great. Run Art/recipes.cs.");
            return Models[level] = new([.. Cast.Load(file).Select(p => p.Part(LordBones.At, p.Name == "shade" ? null : look, null))], LordBones.Body.Rest, []);
        }
    }

    /// <summary>Put him into the picture, between his last two ticks. <paramref name="ice"/> has a bit for each piece of the winter that is still on him: 1 shoulders, 2 breast, 4 helmet.</summary>
    public static void Draw(Canvas canvas, LordMotion motion, Vector3 at, Quaternion turn, int ice = 7, float eyes = 0, float thaw = 0, int? detail = null)
    {
        var place = Matrix4x4.CreateScale(LordBones.Size) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at); var middle = Vector3.Transform(motion.Now[SatoriBones.Chest].Translation, place); if (!canvas.Sees(middle, 4, 600)) return;
        float far = Vector3.Distance(middle, canvas.Eye); int level = detail ?? (far < 6.5f ? 0 : far < 20 ? 1 : 2); var pose = motion.Bodies[level] ??= Body(level).CreatePose(SkinningMode.Gpu);
        var bones = new Mantis.Rendering.Bone[motion.Now.Length]; for (int i = 0; i < bones.Length; i++) bones[i] = Mantis.Rendering.Bone.Lerp(motion.Was[i], motion.Now[i], canvas.Blend);
        pose.SetLocal(bones, []); int first = canvas.Scene.Batches.Count; pose.AddTo(canvas.Scene, place, new(eyes, 0, thaw, 0)); int last = canvas.Scene.Batches.Count - 1;
        Eyes(canvas, bones, place, eyes);
        // Armour first, then the three pieces of ice, and at last the body that casts the shadow.
        for (int i = last; i >= first; i--) { int piece = i - first - 1; if (piece is >= 0 and < 3 && i < last && (ice >> piece & 1) == 0) canvas.Scene.Batches.RemoveAt(i); else canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { Passes = i == last ? RenderPass.Shadow : RenderPass.Color }; }
    }

    private static readonly Mesh Spark = Solid.Sphere(1, 8, 6).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(1.1f, 2.3f, 3.6f)));
    /// <summary>What is left of him looks out of the iron. From afar one sees it before one sees that there is a face.</summary>
    private static void Eyes(Canvas canvas, ReadOnlySpan<Mantis.Rendering.Bone> bones, Matrix4x4 place, float much)
    {
        if (much < .05f) return; var front = Vector3.Normalize(Vector3.TransformNormal(Vector3.Transform(-Vector3.UnitZ, bones[SatoriBones.Skull].Rotation), place)); var both = new List<Instance>();
        for (int s = 0; s < 2; s++) { var eye = Vector3.Transform(bones[SatoriBones.Eye + s].Translation, place); var to = canvas.Eye - eye; float far = to.Length(); to /= MathF.Max(.01f, far); float sees = Math.Clamp((Vector3.Dot(front, to) - .15f) / .4f, 0, 1) * much; if (sees > .04f) both.Add(new(Matrix4x4.CreateScale((.0130f + .0026f * far) * (.5f + .5f * sees)) * Matrix4x4.CreateTranslation(eye + front * .030f + to * .020f), Vector4.One)); }
        if (both.Count > 0) canvas.Scene.Batches.Add(new(Spark, [.. both]) { Passes = RenderPass.Color });
    }

    /// <summary>"lord" stands, "lord-bare" stands without the ice, "lord-high" has lifted his sword and "lord-sit" sits on his board.</summary>
    public static void Show()
    {
        foreach (var (name, how, ice) in ((string, SatoriPose, int)[])[("lord", LordPose.Stand, 7), ("lord-bare", LordPose.Stand, 0), ("lord-high", LordPose.High, 7), ("lord-sit", LordPose.Sit, 7)])
            for (int l = 0; l < 3; l++) { int level = l; LordMotion? shown = null; MantisProject.Show.Add(l == 0 ? name : $"{name}-level{l}", canvas => { if (shown == null) { shown = new(); for (int i = 0; i < 60; i++) shown.Tick(how, i < 1); } Draw(canvas, shown, default, Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI), ice, .3f, 0, level); }); }
    }
}
