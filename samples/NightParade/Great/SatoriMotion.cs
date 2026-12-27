using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using B = MantisProject.Great.SatoriBones;
using Joint = Mantis.Rendering.Bone;

namespace MantisProject.Great;

/// <summary>How Satori holds itself, seen from itself: it looks north (-Z) and stands on the height 0.</summary>
internal struct SatoriPose
{
    /// <summary>Where the hips are, and which way the lower and the upper back go from there.</summary>
    public Vector3 Hips, Waist, Spine;
    /// <summary>How far the shoulders are turned to the right, in radians.</summary>
    public float Twist;
    /// <summary>Where the face looks, and how far the head leans to its right shoulder, in radians.</summary>
    public Vector3 Front; public float Tilt;
    /// <summary>Wrists, the way the fingers go, and the way out of the palm. Left, then right.</summary>
    public Vector3 WristL, WristR, AlongL, AlongR, PalmL, PalmR; public float CurlL, CurlR;
    /// <summary>Where the elbows and the knees point.</summary>
    public Vector3 ElbowL, ElbowR, KneeL, KneeR;
    public Vector3 FootL, FootR; public float TurnL, TurnR;
    /// <summary>How far the mouth stands open and the eyes are, from 0 to 1.</summary>
    public float Mouth, Lids;

    public static readonly SatoriPose Stand = new()
    {
        Hips = new(0, .860f, .070f), Waist = new(0, 1, -.10f), Spine = new(0, 1, -.46f), Front = new(0, -.10f, -1), Tilt = .20f, WristL = new(-.235f, .640f, -.110f), WristR = new(.215f, .760f, -.260f), AlongL = new(-.05f, -1, -.18f), AlongR = new(-.15f, -.75f, -.65f), PalmL = new(.9f, 0, .3f), PalmR = new(-.75f, -.2f, .4f), CurlL = .30f, CurlR = .38f,
        ElbowL = new(-.6f, -.3f, 1), ElbowR = new(.7f, -.4f, 1), KneeL = new(-.18f, 0, -1), KneeR = new(.22f, 0, -1), FootL = new(-.115f, 0, .095f), FootR = new(.130f, 0, -.020f), TurnL = .22f, TurnR = .30f, Mouth = 0, Lids = .55f
    };
    /// <summary>It squats at the fire with its knees beside its breast and both hands round a bowl.</summary>
    public static readonly SatoriPose Squat = new()
    {
        Hips = new(0, .215f, .160f), Waist = new(0, 1, -.42f), Spine = new(0, 1, -.62f), Front = new(0, -.04f, -1), Tilt = .30f, WristL = new(-.098f, .475f, -.345f), WristR = new(.098f, .475f, -.345f), AlongL = new(.42f, .10f, -.9f), AlongR = new(-.42f, .10f, -.9f), PalmL = new(.95f, .25f, .35f), PalmR = new(-.95f, .25f, .35f), CurlL = .42f, CurlR = .42f,
        ElbowL = new(-1, -.7f, .2f), ElbowR = new(1, -.7f, .2f), KneeL = new(-.52f, .75f, -1), KneeR = new(.52f, .75f, -1), FootL = new(-.150f, 0, -.030f), FootR = new(.150f, 0, -.030f), TurnL = .42f, TurnR = .42f, Mouth = 0, Lids = .55f
    };

    public static SatoriPose Mix(in SatoriPose a, in SatoriPose b, float t)
    {
        Vector3 V(Vector3 x, Vector3 y) => Vector3.Lerp(x, y, t); float F(float x, float y) => x + (y - x) * t;
        return new() { Hips = V(a.Hips, b.Hips), Waist = V(a.Waist, b.Waist), Spine = V(a.Spine, b.Spine), Twist = F(a.Twist, b.Twist), Front = V(a.Front, b.Front), Tilt = F(a.Tilt, b.Tilt), WristL = V(a.WristL, b.WristL), WristR = V(a.WristR, b.WristR), AlongL = V(a.AlongL, b.AlongL), AlongR = V(a.AlongR, b.AlongR), PalmL = V(a.PalmL, b.PalmL), PalmR = V(a.PalmR, b.PalmR), CurlL = F(a.CurlL, b.CurlL), CurlR = F(a.CurlR, b.CurlR), ElbowL = V(a.ElbowL, b.ElbowL), ElbowR = V(a.ElbowR, b.ElbowR), KneeL = V(a.KneeL, b.KneeL), KneeR = V(a.KneeR, b.KneeR), FootL = V(a.FootL, b.FootL), FootR = V(a.FootR, b.FootR), TurnL = F(a.TurnL, b.TurnL), TurnR = F(a.TurnR, b.TurnR), Mouth = F(a.Mouth, b.Mouth), Lids = F(a.Lids, b.Lids) };
    }
}

/// <summary>Hangs the body of Satori into a pose. It breathes, blinks and flicks its ears by itself, and never answers back to the rules.</summary>
internal class SatoriMotion(Physique body)
{
    public SatoriMotion() : this(B.Body) { }
    /// <summary>What it has lost in the fight, from 0 to 2, see <see cref="Toll"/>.</summary>
    public int Lost;
    public readonly Joint[] Now = [.. body.Rest], Was = [.. body.Rest];
    public readonly float[] Face = new float[SatoriFace.Shapes.Length], FaceWas = new float[SatoriFace.Shapes.Length];
    /// <summary>What the face goes to. It gets there in a few ticks.</summary>
    public readonly float[] Want = new float[SatoriFace.Shapes.Length];
    /// <summary>Where the blind eyes stand. They wander and never meet yours.</summary>
    public Vector2 Gaze;
    /// <summary>How far each ear is turned forward, in radians.</summary>
    public float EarL, EarR;
    private int _age, _blink = 160;

    protected static Vector3 Unit(Vector3 v, Vector3 or) => v.LengthSquared() < 1e-9f ? or : Vector3.Normalize(v);
    protected void Set(int bone, (Vector3 At, Quaternion Turn) f) => Now[bone] = Now[bone] with { Translation = f.At, Rotation = f.Turn, Scale = new(body.Size(bone)) };
    private void Ride(int bone, int on, Quaternion? more = null)
    {
        var (a, b) = (body.Bind[on], body.Bind[bone]); var back = Quaternion.Conjugate(a.Turn); Now[bone] = Now[bone] with { Translation = Now[on].Translation + Vector3.Transform(Vector3.Transform(b.At - a.At, back) * body.Size(on), Now[on].Rotation), Rotation = Quaternion.Normalize(Now[on].Rotation * (back * b.Turn) * (more ?? Quaternion.Identity)), Scale = new(body.Size(bone)) };
    }
    private static Quaternion Spin(Vector3 axis, float by) => Quaternion.CreateFromAxisAngle(axis, by);
    private static Quaternion Turned(Vector3 x, Vector3 y, Vector3 z) => Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1));

    /// <summary>Two bones from a to c with the joint between them on the side of the pole. What is too far is reached for.</summary>
    private static (Vector3 Joint, Vector3 End) Reach(Vector3 a, Vector3 c, float one, float two, Vector3 pole)
    {
        var way = c - a; float far = Math.Clamp(way.Length(), Abs(one - two) + .01f, one + two - .002f); way = Unit(way, -Vector3.UnitY); float along = (one * one - two * two + far * far) / (2 * far), off = Sqrt(Max(0, one * one - along * along)); return (a + way * along + Unit(pole - way * Vector3.Dot(pole, way), Vector3.UnitZ) * off, a + way * far);
    }

    /// <summary>One tick later, in this pose.</summary>
    public virtual void Tick(in SatoriPose p, bool cut = false)
    {
        Now.CopyTo(Was, 0); Face.CopyTo(FaceWas, 0); _age++; float breath = Sin(_age * .045f);
        var x = Vector3.UnitX; var waist = Unit(p.Waist, Vector3.UnitY); var spine = Unit(p.Spine + new Vector3(0, 0, .010f * breath), Vector3.UnitY); var back = p.Hips + waist * Vector3.Distance(body.Hips, body.Back); var top = back + spine * Vector3.Distance(body.Back, body.Top) + new Vector3(0, .0020f * breath, 0); var (sin, cos) = SinCos(p.Twist); var right = new Vector3(cos, 0, sin);
        Set(B.Pelvis, Frame(p.Hips, back, x)); Set(B.Loin, Frame(back, top, Unit(x + right, x))); Now[B.Loin] = Now[B.Loin] with { Scale = new(1 + .008f * breath, 1, 1 + .012f * breath) };
        // The breast bends as the back does, a little less.
        var bind = Unit(body.Top - body.Back, default); var up = Vector3.Transform(new Vector3(0, 1, -.2f), Between(bind, spine)); Set(B.Chest, Frame(top, top + up, right));

        // The head sits on a thin neck. Its own turn decides nothing about where it is, only the back does.
        var front = Unit(p.Front, -Vector3.UnitZ); var reach = body.Head - body.Top; var lean = Unit(spine * .55f + Vector3.UnitY * .45f, spine); var skull = top + Vector3.Transform(reach, Between(Vector3.UnitY, lean) * Spin(Vector3.UnitY, -Atan2(front.X, -front.Z) * .35f)) + new Vector3(Sin(p.Tilt) * .030f, .10f * (body.HeadSize - 1), 0);
        var z = -front; var side = Unit(Vector3.Cross(Vector3.UnitY, z), x); var y = Vector3.Cross(z, side); var tilt = Spin(front, p.Tilt); side = Vector3.Transform(side, tilt); y = Vector3.Transform(y, tilt); Set(B.Skull, (skull, Turned(side, y, z))); Set(B.Neck, Frame(top, skull, Unit(right + side * .6f, x)));
        if (--_blink < 0) _blink = 150 + _age * 37 % 260; float shut = _blink < 14 ? 1 - Abs(_blink - 7) / 7f : 0, lids = Min(p.Lids, 1 - shut); Ride(B.Jaw, B.Skull, Spin(Vector3.UnitX, body.Open * (1 - p.Mouth * 2.2f)));
        for (int s = 0; s < 2; s++)
        {
            Ride(B.Eye + s, B.Skull, Spin(Vector3.UnitY, Gaze.X) * Spin(Vector3.UnitX, Gaze.Y)); Ride(B.Lid + s * 2, B.Skull, Spin(Vector3.UnitX, -.42f + 1.04f * lids + Gaze.Y * .5f)); Ride(B.Lid + s * 2 + 1, B.Skull, Spin(Vector3.UnitX, -.10f - .42f * lids + Gaze.Y * .4f));
            int age = (_age + s * 71) % (227 + s * 38); float flick = age < 12 ? .22f * Sin(age * PI / 6) * (1 - age / 12f) : 0; Ride(B.Ear + s, B.Skull, Spin(Vector3.UnitY, (s == 0 ? -1 : 1) * ((s == 0 ? EarL : EarR) + flick)));

            float sign = s == 0 ? -1 : 1; var (wrist, along, palm, curl, pole) = s == 0 ? (p.WristL, p.AlongL, p.PalmL, p.CurlL, p.ElbowL) : (p.WristR, p.AlongR, p.PalmR, p.CurlR, p.ElbowR);
            // The shoulder comes along when the arm goes up or forward.
            Ride(B.Collar + s, B.Chest); var joint = Now[B.Chest].Translation + Vector3.Transform(Vector3.Transform(Side(body.Shoulder, s) - body.Bind[B.Chest].At, Quaternion.Conjugate(body.Bind[B.Chest].Turn)), Now[B.Chest].Rotation); joint += Vector3.Clamp((wrist - joint) * .07f, new(-.03f), new(.03f)); Set(B.Collar + s, Frame(Now[B.Collar + s].Translation, joint, Vector3.Transform(Vector3.Transform(Vector3.UnitZ, Quaternion.Conjugate(body.Bind[B.Chest].Turn)), Now[B.Chest].Rotation)));
            var (elbow, hand) = Reach(joint, wrist, body.UpperArm, body.LowerArm, pole); Vector3 bindA = Side(body.Shoulder, s), bindB = Side(body.Elbow, s), bindC = Side(body.Wrist, s); var bound = Vector3.Normalize(Vector3.Cross(bindB - bindA, bindC - bindB)); var hinge = Unit(Vector3.Cross(elbow - joint, hand - elbow), bound);
            Quaternion Bent(Vector3 from, Vector3 to, Vector3 bf, Vector3 bt, int bone) => Quaternion.Normalize(Frame(from, to, hinge).Turn * Quaternion.Conjugate(Frame(bf, bt, bound).Turn) * body.Bind[bone].Turn);
            Set(B.Arm + s, (joint, Bent(joint, elbow, bindA, bindB, B.Arm + s))); var ay = Unit(along, -Vector3.UnitY); var az = Unit(palm - ay * Vector3.Dot(palm, ay), x) * sign; var ax = Vector3.Cross(ay, az); Set(B.Hand + s, (hand, Turned(ax, ay, az)));
            var own = Vector3.Transform(Vector3.UnitX, Bent(elbow, hand, bindB, bindC, B.Fore + s)); Set(B.Fore + s, Frame(elbow, hand, Unit(own + ax * (Vector3.Dot(own, ax) > -.8f ? 1 : .2f), own)));
            for (int f = 0; f < 4; f++) { float c = curl * (1 + .06f * (f - 1.5f)) + .03f * Sin(_age * .021f + f * 1.9f + s); Ride(B.Piece(s, f, 0), B.Hand + s, Spin(Vector3.UnitZ, (1 - curl) * (f - 1.5f) * -.07f * sign) * Spin(Vector3.UnitX, c * 1.15f * sign)); Ride(B.Piece(s, f, 1), B.Piece(s, f, 0), Spin(Vector3.UnitX, c * 1.30f * sign)); Ride(B.Piece(s, f, 2), B.Piece(s, f, 1), Spin(Vector3.UnitX, c * .80f * sign)); }
            Ride(B.Piece(s, 4, 0), B.Hand + s, Spin(Vector3.UnitX, curl * .35f * sign)); Ride(B.Piece(s, 4, 1), B.Piece(s, 4, 0), Spin(Vector3.UnitX, curl * .60f * sign));

            var (foot, turn, knee) = s == 0 ? (p.FootL, p.TurnL, p.KneeL) : (p.FootR, p.TurnR, p.KneeR); var hip = p.Hips + Side(body.Hip - body.Hips, s); var ankle = foot + new Vector3(0, body.Ankle.Y * body.Size(B.Foot), 0); var (bend, end) = Reach(hip, ankle, Vector3.Distance(body.Hip, body.Knee), Vector3.Distance(body.Knee, body.Ankle), knee); var toes = Spin(Vector3.UnitY, -turn * sign); var wide = Vector3.Transform(x, toes);
            Set(B.Thigh + s, Frame(hip, bend, wide)); Set(B.Shin + s, Frame(bend, end, wide)); Set(B.Foot + s, (end, toes)); Ride(B.Toes + s, B.Foot + s);
        }
        for (int i = 0; i < Face.Length; i++) Face[i] += (Want[i] - Face[i]) * .30f;
        if (cut) { Want.CopyTo(Face, 0); Now.CopyTo(Was, 0); Face.CopyTo(FaceWas, 0); }
    }

    /// <summary>The shortest turn from one way to another.</summary>
    private static Quaternion Between(Vector3 a, Vector3 b) { a = Vector3.Normalize(a); b = Vector3.Normalize(b); var axis = Vector3.Cross(a, b); return Quaternion.Normalize(new Quaternion(axis, 1 + Vector3.Dot(a, b))); }
}
