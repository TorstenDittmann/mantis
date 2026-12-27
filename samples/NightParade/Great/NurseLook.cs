using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using S = MantisProject.Great.SatoriBones;

namespace MantisProject.Great;

/// <summary>How she who lies in the wall holds herself. Measured on a body as tall as a person, see <see cref="NurseBones.Size"/>.</summary>
internal static class NursePose
{
    /// <summary>She stands as somebody stands who has got up at night: a little bent, her arms hanging, her head to one side.</summary>
    public static readonly SatoriPose Stand = new()
    {
        Hips = new(0, .870f, .055f), Waist = new(0, 1, -.05f), Spine = new(0, 1, -.26f), Front = new(0, -.14f, -1), Tilt = .10f, WristL = new(-.205f, .660f, -.130f), WristR = new(.215f, .690f, -.170f), AlongL = new(-.02f, -1, -.20f), AlongR = new(-.06f, -.95f, -.35f), PalmL = new(.95f, 0, .3f), PalmR = new(-.92f, 0, .4f), CurlL = .22f, CurlR = .26f,
        ElbowL = new(-.8f, -.3f, .8f), ElbowR = new(.8f, -.3f, .8f), KneeL = new(-.14f, 0, -1), KneeR = new(.16f, 0, -1), FootL = new(-.110f, 0, .060f), FootR = new(.120f, 0, .000f), TurnL = .16f, TurnR = .22f, Mouth = 0, Lids = .6f
    };
    /// <summary>In the wall: upright between the ribs, her chin on her breast, her arms spread a little and taken up by the wood.</summary>
    public static readonly SatoriPose Wall = Stand with { Hips = new(0, .890f, .060f), Waist = new(0, 1, .03f), Spine = new(0, 1, -.06f), Front = new(0, -.62f, -1), Tilt = .20f, WristL = new(-.575f, 1.385f, .085f), WristR = new(.575f, 1.385f, .085f), AlongL = new(-.62f, .78f, -.12f), AlongR = new(.74f, .62f, -.20f), PalmL = new(0, .15f, -1), PalmR = new(0, .2f, -1), CurlL = .16f, CurlR = .28f, ElbowL = new(-.4f, -1, .3f), ElbowR = new(.4f, -1, .3f), FootL = new(-.085f, 0, .060f), FootR = new(.090f, 0, .060f) };
    /// <summary>One hand has come out of the wall and is held out to somebody, palm up. So she has done it nineteen times a day.</summary>
    public static readonly SatoriPose Gives = Wall with { Front = new(.10f, -.20f, -1), Spine = new(.05f, 1, -.22f), Twist = -.22f, WristR = new(.130f, 1.080f, -.500f), AlongR = new(-.05f, -.10f, -1), PalmR = new(-.1f, 1, -.05f), CurlR = .20f, ElbowR = new(.6f, -.8f, .1f) };
    /// <summary>Both hands before her, open, on her way.</summary>
    public static readonly SatoriPose Walk = Stand with { Spine = new(0, 1, -.36f), Front = new(0, -.30f, -1), WristL = new(-.150f, .960f, -.330f), WristR = new(.160f, 1.000f, -.350f), AlongL = new(.10f, -.35f, -1), AlongR = new(-.10f, -.35f, -1), PalmL = new(.2f, -1, .3f), PalmR = new(-.2f, -1, .3f), ElbowL = new(-.8f, -.6f, .3f), ElbowR = new(.8f, -.6f, .3f) };
    /// <summary>She has found it: at the edge, her hands before her breast, looking down.</summary>
    public static readonly SatoriPose Looks = Stand with { Waist = new(0, 1, -.16f), Spine = new(0, 1, -.52f), Front = new(0, -1.15f, -1), Tilt = .06f, WristL = new(-.060f, 1.080f, -.230f), WristR = new(.055f, 1.050f, -.250f), AlongL = new(.55f, .55f, -.35f), AlongR = new(-.60f, .45f, -.35f), PalmL = new(.45f, -.1f, .9f), PalmR = new(-.45f, -.1f, .9f), CurlL = .42f, CurlR = .46f, ElbowL = new(-.9f, -.8f, .1f), ElbowR = new(.9f, -.8f, .1f) };
}

/// <summary>Hangs her into a pose, and her cloth with her.</summary>
internal sealed class NurseMotion() : RobedMotion(NurseBones.Body, NurseBones.SleevePiece, NurseBones.HemPiece, r => NurseBones.Out(r, 0), .105f, .070f)
{
    /// <summary>What the renderer keeps for this one.</summary>
    public readonly SkinPose?[] Bodies = new SkinPose?[3]; public Folk.Likeness? Face_;
    /// <summary>How far her eyes are shut, how much she smiles, and how far her mouth stands open.</summary>
    public float Shut, Smile, Says; public Vector2 Looks;
}

/// <summary>The model of her who lies in the wall, read when somebody first comes near, and the turntable.</summary>
internal static class NurseLook
{
    private static readonly string[] Names = ["near", "middle", "far"]; private static readonly SkinnedModel?[] Models = new SkinnedModel?[3]; private static readonly Lock Making = new();
    public static IEnumerable<Action> Parts() { for (int l = 0; l < 3; l++) { int level = l; yield return () => Body(level); } yield return () => Folk.Likeness.Faces("nurse"); }
    public static SkinnedModel Body(int level)
    {
        if (Models[level] is { } made) return made;
        lock (Making)
        {
            if (Models[level] is { } other) return other; var stock = Assets.Load(typeof(ProjectGame).Assembly); ShaderMaterial Of(bool both) => stock.Surface("great_nurse").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f) , new MaterialState { Blend = MaterialBlend.Opaque, Cull = both ? MaterialCull.None : MaterialCull.Back }); var skin = Of(false); var rest = Of(true);
            using var file = Assets.Open(typeof(ProjectGame).Assembly, $"Great/nurse-{Names[level]}.cast") ?? throw new InvalidDataException("She who lies in the wall is missing under Assets/Great. Run Art/recipes.cs.");
            return Models[level] = new([.. Cast.Load(file).Select(p => p.Part(NurseBones.At, p.Name switch { "shade" => null, "skin" => skin, _ => rest }, null))], NurseBones.Body.Rest, []);
        }
    }

    /// <summary>Put her into the picture, between her last two ticks. <paramref name="sap"/> is how bright it runs in her, and <paramref name="dry"/> how far she has dried out.</summary>
    public static void Draw(Canvas canvas, NurseMotion motion, Vector3 at, Quaternion turn, float sap = 0, float dry = 0, int? detail = null, float wall = 0, bool gives = false)
    {
        const float Size = NurseBones.Size; var place = Matrix4x4.CreateScale(Size) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at); var middle = Vector3.Transform(motion.Now[S.Chest].Translation, place); if (!canvas.Sees(middle, 3, 200)) return;
        float far = Vector3.Distance(middle, canvas.Eye); int level = detail ?? (far < 5 ? 0 : far < 14 ? 1 : 2); var pose = motion.Bodies[level] ??= Body(level).CreatePose(SkinningMode.Gpu);
        var bones = new Mantis.Rendering.Bone[motion.Now.Length]; for (int i = 0; i < bones.Length; i++) bones[i] = Mantis.Rendering.Bone.Lerp(motion.Was[i], motion.Now[i], canvas.Blend);
        pose.SetLocal(bones, []); int first = canvas.Scene.Batches.Count; pose.AddTo(canvas.Scene, place, new(sap, dry, wall, 0)); int last = canvas.Scene.Batches.Count - 1; for (int i = first; i <= last; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { Passes = i == last ? RenderPass.Shadow : RenderPass.Color };
        if (gives) { var palm = NurseBones.Body.OnHand(new Vector3(0, .085f, .042f)); var rest = NurseBones.Body.Rest; Matrix4x4.Invert(Matrix4x4.CreateFromQuaternion(rest[S.Hand + 1].Rotation) * Matrix4x4.CreateTranslation(rest[S.Hand + 1].Translation), out var back); var hand = Matrix4x4.CreateFromQuaternion(bones[S.Hand + 1].Rotation) * Matrix4x4.CreateTranslation(bones[S.Hand + 1].Translation); NurseGift.Draw(canvas, Matrix4x4.CreateTranslation(palm) * back * hand * place, true); }
        if (!Folk.Likeness.Here("nurse")) return;
        // Her head: a face as the people have, on the bone of her skull.
        var she = motion.Face_ ??= new("nurse"); float shut = motion.Shut, smile = motion.Smile; she["eyeBlinkLeft"] = she["eyeBlinkRight"] = shut; she["mouthSmileLeft"] = she["mouthSmileRight"] = .75f * smile; she["cheekSquintLeft"] = she["cheekSquintRight"] = .5f * smile; she["browInnerUp"] = .45f; she["jawOpen"] = motion.Says; she["eyeLookDownLeft"] = she["eyeLookDownRight"] = MathF.Max(0, -motion.Looks.Y); she.Gaze = motion.Looks;
        // The makers of the people build looking south (+Z), a metre and a half above the ground.
        var skull = Matrix4x4.CreateFromQuaternion(bones[S.Skull].Rotation) * Matrix4x4.CreateTranslation(bones[S.Skull].Translation); she.Alone(canvas, Matrix4x4.CreateTranslation(0, -Middle, -.030f) * Matrix4x4.CreateScale(NurseBones.HeadSize) * Matrix4x4.CreateRotationY(MathF.PI) * skull * place, Size);
    }
    private const float Middle = 1.41f;

    /// <summary>"nurse" stands, "nurse-wall" is in the wall, "nurse-gives" holds out a hand, "nurse-walk" comes and "nurse-looks" stands at the edge.</summary>
    public static void Show()
    {
        foreach (var (name, how) in ((string, SatoriPose)[])[("nurse", NursePose.Stand), ("nurse-wall", NursePose.Wall), ("nurse-gives", NursePose.Gives), ("nurse-walk", NursePose.Walk), ("nurse-looks", NursePose.Looks)])
            for (int l = 0; l < 3; l++) { int level = l; NurseMotion? shown = null; MantisProject.Show.Add(l == 0 ? name : $"{name}-level{l}", canvas => { if (shown == null) { shown = new() { Shut = name == "nurse-wall" ? .9f : .25f, Smile = .35f }; for (int i = 0; i < 80; i++) shown.Tick(how, i < 1); } Draw(canvas, shown, default, Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI), .2f, 0, level); }); }
    }
}
