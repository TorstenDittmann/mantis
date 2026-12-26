using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Great.ApeBones;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.TenguBones;

namespace MantisProject.Great;

/// <summary>How the abbot holds himself. The poses are measured on a body as tall as a man, see <see cref="B.Size"/>.</summary>
internal static class TenguPose
{
    /// <summary>Bent and narrow, his hands before his belly in his sleeves, his head forward like that of a bird that has seen something.</summary>
    public static readonly SatoriPose Stand = new()
    {
        Hips = new(0, .850f, .070f), Waist = new(0, 1, -.06f), Spine = new(0, 1, -.42f), Front = new(0, -.16f, -1), Tilt = .10f, WristL = new(-.050f, .930f, -.270f), WristR = new(.060f, .900f, -.290f), AlongL = new(1, -.10f, -.25f), AlongR = new(-1, -.10f, -.25f), PalmL = new(.2f, 0, 1), PalmR = new(-.2f, 0, 1), CurlL = .35f, CurlR = .35f,
        ElbowL = new(-1, -.5f, .45f), ElbowR = new(1, -.5f, .45f), KneeL = new(-.22f, 0, -1), KneeR = new(.22f, 0, -1), FootL = new(-.120f, 0, .050f), FootR = new(.125f, 0, -.010f), TurnL = .16f, TurnR = .20f, Mouth = 0, Lids = .78f
    };
    /// <summary>He leans down to somebody, much too near, his hands on his knees.</summary>
    public static readonly SatoriPose Lean = Stand with
    {
        Hips = new(0, .790f, .180f), Waist = new(0, 1, -.70f), Spine = new(0, .55f, -1), Front = new(0, -.10f, -1), Tilt = .38f, WristL = new(-.170f, .560f, -.130f), WristR = new(.170f, .560f, -.130f), AlongL = new(.25f, -.55f, -.8f), AlongR = new(-.25f, -.55f, -.8f), PalmL = new(.15f, -1, .3f), PalmR = new(-.15f, -1, .3f), CurlL = .30f, CurlR = .30f, ElbowL = new(-1, .1f, .5f), ElbowR = new(1, .1f, .5f), FootR = new(.125f, 0, .030f), Mouth = .10f, Lids = 1
    };
    /// <summary>Lower still, his face before yours, his arms behind him like a crow that looks into a bowl.</summary>
    public static readonly SatoriPose Near = Lean with { Hips = new(0, .74f, .26f), Waist = new(0, .55f, -1), Spine = new(0, .06f, -1), WristL = new(-.17f, .50f, -.16f), WristR = new(.17f, .50f, -.16f), ElbowL = new(-.7f, -.1f, .7f), ElbowR = new(.7f, -.1f, .7f) };
    /// <summary>As he sits on the ridge: squatting like a crow, his knees beside his ears.</summary>
    public static readonly SatoriPose Sit = Stand with
    {
        Hips = new(0, .270f, .150f), Waist = new(0, 1, -.50f), Spine = new(0, 1, -.95f), Front = new(0, -.30f, -1), Tilt = -.20f, WristL = new(-.130f, .400f, -.300f), WristR = new(.130f, .400f, -.300f), AlongL = new(.5f, -.6f, -.6f), AlongR = new(-.5f, -.6f, -.6f), PalmL = new(.6f, -.3f, .6f), PalmR = new(-.6f, -.3f, .6f), KneeL = new(-.50f, .75f, -1), KneeR = new(.50f, .75f, -1), FootL = new(-.130f, 0, -.010f), FootR = new(.130f, 0, -.010f), TurnL = .30f, TurnR = .30f
    };
    /// <summary>In the air he lies on his breast, his legs behind him, his hands at his belt.</summary>
    public static readonly SatoriPose Fly = Stand with
    {
        Hips = new(0, .820f, .180f), Waist = new(0, .42f, -1), Spine = new(0, .30f, -1), Front = new(0, -.12f, -1), Tilt = 0, WristL = new(-.130f, .660f, -.090f), WristR = new(.130f, .660f, -.090f), AlongL = new(.5f, -.2f, -1), AlongR = new(-.5f, -.2f, -1), PalmL = new(.3f, 1, .1f), PalmR = new(-.3f, 1, .1f), CurlL = .55f, CurlR = .55f, ElbowL = new(-1, -.1f, .9f), ElbowR = new(1, -.1f, .9f), KneeL = new(-.15f, -1, -.2f), KneeR = new(.15f, -1, -.2f), FootL = new(-.095f, .560f, .860f), FootR = new(.105f, .500f, .800f), Lids = .7f
    };
}

/// <summary>Hangs the body of the abbot into a pose, his habit and his wings with it.</summary>
internal sealed class TenguMotion() : RobedMotion(B.Body, B.SleevePiece, B.HemPiece, r => B.Out(r, 0), .108f, .070f)
{
    public readonly WingMotion Wings = new();
    /// <summary>What the renderer keeps for this one.</summary>
    public readonly SkinPose?[] Bodies = new SkinPose?[3], Spread = new SkinPose?[3];

    public void Tick(in SatoriPose p, in WingPose left, in WingPose right, float wind = 0, bool cut = false) { Tick(p, cut); Wings.Tick(left, right, wind, cut); }

    /// <summary>Where the wings grow out of the back, on the small body, and how they are turned. A bent back turns them half as much as itself, or they would point at the ground whenever he bows.</summary>
    public (Vector3 At, Quaternion Turn) Yoke(float blend)
    {
        var bind = B.Body.Bind[S.Chest]; var bone = Mantis.Rendering.Bone.Lerp(Was[S.Chest], Now[S.Chest], blend); var turn = Quaternion.Normalize(bone.Rotation * Quaternion.Conjugate(bind.Turn)); return (bone.Translation + Vector3.Transform(B.Yoke - bind.At, turn), Quaternion.Slerp(Quaternion.Identity, turn, .5f));
    }
}
