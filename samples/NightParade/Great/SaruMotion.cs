using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.SaruBones;

namespace MantisProject.Great;

/// <summary>How Sarugami holds itself. The poses are measured on a body as tall as a man, see <see cref="B.Size"/>.</summary>
internal static class SaruPose
{
    /// <summary>It stands as priests stand: straight, its hands folded in its sleeves, its chin a little down.</summary>
    public static readonly SatoriPose Stand = new()
    {
        Hips = new(0, .880f, .050f), Waist = new(0, 1, .02f), Spine = new(0, 1, -.16f), Front = new(0, -.16f, -1), Tilt = 0, WristL = new(-.150f, .860f, -.300f), WristR = new(.150f, .830f, -.330f), AlongL = new(1, -.10f, -.30f), AlongR = new(-1, -.10f, -.30f), PalmL = new(.2f, 0, 1), PalmR = new(-.2f, 0, 1), CurlL = .35f, CurlR = .35f,
        ElbowL = new(-1, -.35f, .35f), ElbowR = new(1, -.35f, .35f), KneeL = new(-.18f, 0, -1), KneeR = new(.18f, 0, -1), FootL = new(-.120f, 0, .060f), FootR = new(.120f, 0, .040f), TurnL = .25f, TurnR = .25f, Mouth = 0, Lids = .40f
    };
    /// <summary>It sits on a beam in the dark, its knees wide, and holds on with both hands between its feet.</summary>
    public static readonly SatoriPose Perch = new()
    {
        Hips = new(0, .290f, .140f), Waist = new(0, 1, -.62f), Spine = new(0, .62f, -1), Front = new(0, -.75f, -1), Tilt = .12f, WristL = new(-.120f, .060f, -.150f), WristR = new(.120f, .060f, -.150f), AlongL = new(.12f, -.70f, -.5f), AlongR = new(-.12f, -.70f, -.5f), PalmL = new(.1f, -.6f, .8f), PalmR = new(-.1f, -.6f, .8f), CurlL = .60f, CurlR = .60f,
        ElbowL = new(-1, .30f, -.2f), ElbowR = new(1, .30f, -.2f), KneeL = new(-.95f, .70f, -.8f), KneeR = new(.95f, .70f, -.8f), FootL = new(-.260f, 0, .010f), FootR = new(.260f, 0, .010f), TurnL = .55f, TurnR = .55f, Mouth = 0, Lids = .62f
    };
    /// <summary>It hangs from the beam by its feet and its left hand, and the right one goes down as far as it reaches. The numbers of the right hand are those of a chest on the floor below, see Offering.</summary>
    public static readonly SatoriPose Reach = Perch with { Hips = new(0, .130f, -.080f), Waist = new(.06f, -.20f, -1), Spine = new(.14f, -1, -.62f), Twist = -.25f, Front = new(0, -.80f, -.80f), Tilt = .20f, WristL = new(-.40f, .030f, .010f), AlongL = new(0, .35f, .9f), PalmL = new(0, -1, .3f), CurlL = .75f, ElbowL = new(-1, .2f, -.5f), WristR = new(0, -1.372f, -.530f), AlongR = new(.05f, -.015f, -1), PalmR = new(0, -1, .06f), CurlR = .10f, ElbowR = new(1, .1f, .1f) };
}

/// <summary>Hangs the body of Sarugami into a pose, and lets its robes follow by their own weight.</summary>
internal sealed class SaruMotion() : SatoriMotion(B.Body)
{
    private const int Chains = B.SleeveChains + B.HemChains, Points = B.Pieces + 1;
    private readonly Vector3[] _at = new Vector3[Chains * Points], _was = new Vector3[Chains * Points];
    private bool _hung;
    /// <summary>What the cloth feels besides its weight, in the measures of the body: wind, or the other way when the god starts to move.</summary>
    public Vector3 Blown;

    private Vector3 On(int bone, Vector3 built) { var b = B.Body.Bind[bone]; return Now[bone].Translation + Vector3.Transform(Vector3.Transform(built - b.At, Quaternion.Conjugate(b.Turn)), Now[bone].Rotation); }
    private Vector3 Way(int bone, Vector3 built) => Vector3.Transform(Vector3.Transform(built, Quaternion.Conjugate(B.Body.Bind[bone].Turn)), Now[bone].Rotation);

    public override void Tick(in SatoriPose p, bool cut = false)
    {
        base.Tick(p, cut); if (cut || !_hung) { _hung = true; Lay(); for (int i = 0; i < 90; i++) Fall(); } Fall(); Hang(); if (cut) Now.CopyTo(Was, 0);
    }

    private static (int Bone, Vector3 From, Vector3 To) Built(int chain, int piece) { var (from, to) = B.Body.More[chain * B.Pieces + piece]; return (chain < B.SleeveChains ? S.Fore + chain / 2 : S.Pelvis, from, to); }
    private void Lay() { for (int c = 0; c < Chains; c++) for (int k = 0; k < Points; k++) { var (bone, from, to) = Built(c, Math.Min(k, B.Pieces - 1)); _at[c * Points + k] = _was[c * Points + k] = On(bone, k == B.Pieces ? to : from); } }

    private void Fall()
    {
        for (int c = 0; c < Chains; c++)
        {
            bool sleeve = c < B.SleeveChains; float piece = sleeve ? B.SleevePiece : B.HemPiece; int first = c * Points; var (bone, root, next) = Built(c, 0); var way = Way(bone, Vector3.Normalize(next - root)); var along = sleeve ? Way(bone, Side(S.Along, c / 2)) : default;
            _at[first] = _was[first] = On(bone, root);
            for (int k = 1; k < Points; k++) { int i = first + k; var go = (_at[i] - _was[i]) * .955f; _was[i] = _at[i]; _at[i] += go + new Vector3(0, -.00115f, 0) + Blown * (k * .4f); }
            for (int turn = 0; turn < 4; turn++) for (int k = 1; k < Points; k++)
            {
                int i = first + k; var from = _at[i - 1]; var to = _at[i] - from; to = to.LengthSquared() < 1e-10f ? way : Vector3.Normalize(to);
                if (sleeve) { float a = Vector3.Dot(to, along); if (Abs(a) > .62f) { var off = to - along * a; off = off.LengthSquared() < 1e-6f ? way : Vector3.Normalize(off); to = off * .785f + along * (.62f * Sign(a)); } to = Vector3.Normalize(to + way * .05f); }
                else to = Vector3.Normalize(to + way * (.035f / k));
                var at = from + to * piece; if (!sleeve) for (int s = 0; s < 2; s++) { at = Off(at, Now[S.Thigh + s].Translation, Now[S.Shin + s].Translation, .130f); at = Off(at, Now[S.Shin + s].Translation, Now[S.Foot + s].Translation, .095f); }
                _at[i] = at;
            }
        }
    }
    private static Vector3 Off(Vector3 p, Vector3 a, Vector3 b, float r) { var w = b - a; float t = Math.Clamp(Vector3.Dot(p - a, w) / w.LengthSquared(), 0, 1); var o = p - a - w * t; float d = o.Length(); return d >= r || d < 1e-5f ? p : p + o * ((r - d) / d); }

    private void Hang()
    {
        for (int c = 0; c < Chains; c++)
        {
            var turn = Quaternion.Identity; for (int k = 0; k < B.Pieces; k++)
            {
                var (bone, from, to) = Built(c, k); int i = B.Sleeve + c * B.Pieces + k; var bind = B.Body.Bind[bone].Turn; if (k == 0) turn = Now[bone].Rotation * Quaternion.Conjugate(bind); var now = Vector3.Transform(Vector3.Normalize(to - from), turn); var want = _at[c * Points + k + 1] - _at[c * Points + k]; want = want.LengthSquared() < 1e-10f ? now : Vector3.Normalize(want);
                float dot = Vector3.Dot(now, want); if (dot > -.9999f) turn = Quaternion.Normalize(new Quaternion(Vector3.Cross(now, want), 1 + dot) * turn); Set(i, (_at[c * Points + k], Quaternion.Normalize(turn * B.Body.Bind[i].Turn)));
            }
        }
    }
}
