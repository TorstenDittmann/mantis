using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using Joint = Mantis.Rendering.Bone;

namespace MantisProject.Great;

/// <summary>
/// Hangs the body on the capsules that the rules move, and adds what the rules do not need: hands that open and close, a face, a mane that swings
/// and a gaze. It ticks with the ape and never answers back, so a recorded game does not depend on it.
/// </summary>
internal sealed class ApeMotion
{
    public readonly Joint[] Now = [.. Rest], Was = [.. Rest];
    public readonly float[] Face = new float[ApeFace.Shapes.Length], FaceWas = new float[ApeFace.Shapes.Length];
    /// <summary>How bright the eyes throw light back.</summary>
    public float Glow { get; private set; }
    private const float HeadSize = 1.22f, HandSize = 1.16f;
    private float _jaw = .05f, _lid = .5f; private int _blink = 90, _age; private readonly float[] _curl = [.5f, .5f]; private readonly Vector3[] _palm = [Vector3.UnitY, Vector3.UnitY], _lock = new Vector3[ManeChains * 2], _speed = new Vector3[ManeChains * 2]; private Vector2 _gaze; private Vector3 _belly, _bellySpeed; private bool _placed;

    /// <summary>A cut that stays: where it is on its bone, how wide, and how old.</summary>
    public sealed class Gash(int bone, Vector3 at, float wide)
    {
        public int Bone => bone; public float Wide = wide; public int Age; public Vector3 Place => at;
        /// <summary>Its place in the world. The last number holds how wide it is, below one, and how far the blood has run, from 0 to 40.</summary>
        public Vector4 Now(Joint[] bones, Vector3 middle) { var b = bones[bone]; return new(middle + b.Translation + Vector3.Transform(at, b.Rotation), Math.Clamp(Wide, .02f, .30f) + MathF.Floor(40 * (1 - Exp(-Age / 260f)))); }
    }
    public readonly List<Gash> Cuts = [];
    private static int On(Part part) => part switch { Part.Head => Skull, Part.Chest => Chest, Part.Belly => Loin, Part.ArmL => Arm, Part.ForeL => Fore, Part.ArmR => Arm + 1, Part.ForeR => Fore + 1, Part.ThighL => Thigh, Part.ShinL => Shin, Part.ThighR => Thigh + 1, _ => Shin + 1 };

    private const int Winces = 20; private int _wince; private float _from, _away;
    public void Open(Part part, Vector3 at, float force, Vector3 way = default)
    {
        int bone = On(part); var local = Vector3.Transform(at - Now[bone].Translation, Quaternion.Conjugate(Now[bone].Rotation)); if (bone == Skull) local = OnSkin(bone, local); float wide = .035f + force * .0042f;
        // Steel hurts at once: the eyes shut, the lips go back and the head turns from it.
        if (_placed && force > 1.5f) (_wince, _from) = (Winces, bone == Skull || part is Part.Chest or Part.ArmL or Part.ArmR ? local.X >= 0 ? 1 : -1 : 0);
        // The gash runs the way the steel went. Its last digits say which way that is, see cut.glsl.
        if (way != default) { if (way.Y < 0) way = -way; float lean = Atan2(way.Z, way.X) / Tau; wide = (Floor(MathF.Max(wide, .062f) * 977) + lean - Floor(lean)) / 977; }
        // A second cut in the same place makes the first one worse.
        if (Cuts.Find(c => c.Bone == bone && Vector3.Distance(c.Place, local) < .09f) is { } old) { old.Wide = Min(.17f, old.Wide + wide * .5f); old.Age /= 2; return; }
        Cuts.Add(new(bone, local, wide)); if (Cuts.Count > 14) Cuts.Remove(Cuts.MinBy(c => c.Wide)!);
    }

    private static readonly Lazy<Clay> Shape = new(() => ApeClay.HeadClay(false));
    // The hunt knows only capsules. On the bare face the wound belongs where the skin really is, elsewhere the coat is as thick as the capsule.
    private static Vector3 OnSkin(int bone, Vector3 local)
    {
        const float size = HeadSize; var clay = Shape.Value; var p = Bind[bone].At + Vector3.Transform(local / size, Bind[bone].Turn);
        for (int i = 0; i < 5; i++)
        {
            float d = clay.Distance(p); const float e = .004f; if (Abs(d) < .002f) break;
            p -= Unit(new(clay.Distance(p + new Vector3(e, 0, 0)) - d, clay.Distance(p + new Vector3(0, e, 0)) - d, clay.Distance(p + new Vector3(0, 0, e)) - d), default) * Math.Clamp(d, -.12f, .12f);
        }
        return Vector3.Transform(p - Bind[bone].At, Quaternion.Conjugate(Bind[bone].Turn)) * size;
    }

    /// <summary>Begin anew after a jump to another place, so that no hair flies across the forest.</summary>
    public void Cut() => _placed = false;

    private static Vector3 Unit(Vector3 v, Vector3 or) => v.LengthSquared() < 1e-9f ? or : Vector3.Normalize(v);
    private static float To(float a, float b, float t) => a + (b - a) * t;
    /// <summary>How far its left hand has closed round the blade.</summary>
    private float _grasp;
    private void Set(int bone, (Vector3 At, Quaternion Turn) f, float size = 1) => Now[bone] = Now[bone] with { Translation = f.At, Rotation = f.Turn, Scale = new(size) };
    /// <summary>A bone that rides on another one as it was built, turned by a little more.</summary>
    private void Ride(int bone, int on, Quaternion? more = null, float size = 1)
    {
        var (a, b) = (Bind[on], Bind[bone]); var back = Quaternion.Conjugate(a.Turn); var at = Vector3.Transform(b.At - a.At, back) * size; var turn = back * b.Turn;
        Now[bone] = Now[bone] with { Translation = Now[on].Translation + Vector3.Transform(at, Now[on].Rotation), Rotation = Quaternion.Normalize(Now[on].Rotation * turn * (more ?? Quaternion.Identity)), Scale = new(size) };
    }
    private static Quaternion Spin(Vector3 axis, float by) => Quaternion.CreateFromAxisAngle(axis, by);

    public void Tick(Ape ape, Vector3 watch)
    {
        Now.CopyTo(Was, 0); Face.CopyTo(FaceWas, 0); _age++; foreach (var c in Cuts) c.Age++;
        var body = ape.Body; Bone B(Part p) => body[(int)p];
        var ahead = ape.Ahead; var right = Exact.Right(ahead); Vector3 hips = B(Part.Belly).A, top = B(Part.Chest).A, up = Unit(top - hips, Vector3.UnitY), middle = Vector3.Lerp(hips, top, .5f);
        var across = Unit(B(Part.ArmR).A - B(Part.ArmL).A, right); var seat = Unit(B(Part.ThighR).A - B(Part.ThighL).A, right); var waist = Unit(across + seat, right);
        Set(Pelvis, Frame(hips, middle, seat)); 
        // The belly is heavy. It comes after the bones and swings on when they stop.
        if (!_placed) { _belly = middle; _bellySpeed = default; } _bellySpeed += (middle - _belly) * .16f - _bellySpeed * .20f; _belly += _bellySpeed; var sag = _belly - middle; float most = .085f; if (sag.Length() > most) sag *= most / sag.Length(); var soft = Vector3.Transform(sag, Quaternion.Identity) * .75f;
        var loin = Frame(middle + soft, top, waist); float press = Math.Clamp(-soft.Y * 2.2f, -.10f, .14f); Set(Loin, loin); Now[Loin] = Now[Loin] with { Scale = new(1 + press * .7f, 1 - press * .4f, 1 + press) }; Set(Chest, Frame(top, top + up, across));

        // ---- Head and gaze
        var skull = B(Part.Head).A; var front = Unit(B(Part.Head).B - skull, ahead); var sideways = Unit(Vector3.Cross(front, Vector3.UnitY), right); sideways = Unit(sideways + across * .25f, right); var z = -front; sideways = Unit(sideways - z * Vector3.Dot(sideways, z), right); var y = Vector3.Cross(z, sideways);
        _away = To(_away, _wince > 5 ? .55f * _from : 0, _wince > 5 ? .5f : .14f); if (Abs(_away) > .005f) { var turn = Spin(Vector3.UnitY, _away); front = Vector3.Transform(front, turn); sideways = Vector3.Transform(sideways, turn); z = -front; y = Vector3.Cross(z, sideways); }
        Set(Skull, (skull, Quaternion.CreateFromRotationMatrix(new(sideways.X, sideways.Y, sideways.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1))), HeadSize);
        Set(Neck, Frame(top, skull, across)); Expression(ape, out float open, out float lid, out float curl, out Vector3 palm, out bool flat);
        _jaw = To(_jaw, open, .30f); float shut = _blink < 7 ? 1 - Abs(_blink - 3) / 4f : 0; if (--_blink < 0) _blink = 70 + _age * 37 % 190; _lid = To(_lid, lid, _wince > 0 ? .6f : .3f); float lids = Min(_lid, 1 - shut);
        Ride(Jaw, Skull, Spin(Vector3.UnitX, ApeBones.Open * (1 - _jaw)), HeadSize);
        var see = Vector3.Transform(watch - skull, Quaternion.Conjugate(Now[Skull].Rotation)); see = Unit(see, -Vector3.UnitZ); var gaze = see.Z < -.1f ? new Vector2(Math.Clamp(Atan2(-see.X, -see.Z), -.5f, .5f), Math.Clamp(Asin(see.Y), -.35f, .35f)) : default; _gaze = Vector2.Lerp(_gaze, gaze, .35f);
        for (int s = 0; s < 2; s++)
        {
            Ride(Eye + s, Skull, Spin(Vector3.UnitY, _gaze.X) * Spin(Vector3.UnitX, _gaze.Y), HeadSize);
            Ride(Lid + s * 2, Skull, Spin(Vector3.UnitX, To(-.42f, .62f, lids) + _gaze.Y * .5f), HeadSize); Ride(Lid + s * 2 + 1, Skull, Spin(Vector3.UnitX, To(-.10f, -.52f, lids) + _gaze.Y * .4f), HeadSize);
            float flick = _age % (151 + s * 38) < 6 ? .25f : 0; Ride(Ear + s, Skull, Spin(Vector3.UnitY, (s == 0 ? 1 : -1) * (flick - .35f * Face[0])), HeadSize);
        }

        // ---- Arms and hands
        for (int s = 0; s < 2; s++)
        {
            float sign = s == 0 ? -1 : 1; Bone a = B(s == 0 ? Part.ArmL : Part.ArmR), f = B(s == 0 ? Part.ForeL : Part.ForeR); Vector3 bindA = Side(Shoulder, s), bindB = Side(Elbow, s), bindC = Side(Fist, s);
            Ride(Collar + s, Chest); Set(Collar + s, Frame(Now[Collar + s].Translation, a.A, Vector3.Transform(Vector3.Transform(Vector3.UnitZ, Quaternion.Conjugate(Bind[Chest].Turn)), Now[Chest].Rotation)));
            // The elbow says how the arm is turned.
            Quaternion Bent(Vector3 from, Vector3 to, Vector3 hinge, Vector3 bf, Vector3 bt, Vector3 bh, int bone) => Quaternion.Normalize(Frame(from, to, hinge).Turn * Quaternion.Conjugate(Frame(bf, bt, bh).Turn) * Bind[bone].Turn);
            var hinge = Unit(Vector3.Cross(a.B - a.A, f.B - f.A), right * sign); var bound = Vector3.Normalize(Vector3.Cross(bindB - bindA, bindC - bindB)); Set(Arm + s, (a.A, Bent(a.A, a.B, hinge, bindA, bindB, bound, Arm + s)));
            var way = Unit(f.B - f.A, -Vector3.UnitY); var want = palm; bool grasps = s == 0 && ape.Grasps; if (s == 0) _grasp = To(_grasp, grasps ? 1 : 0, .35f); if (want == default) want = -ahead - right * sign * .35f; else want = ahead * want.Z + right * (sign * want.X) + new Vector3(0, want.Y, 0); _palm[s] = Unit(Vector3.Lerp(_palm[s], want, .25f), want);
            // On its knuckles the hand stands under the arm, otherwise it goes on along it.
            var wrist = f.A + way * .64f; var along = flat ? Unit(way + new Vector3(0, -.6f, 0), way) : way; var zed = _palm[s] - along * Vector3.Dot(_palm[s], along); zed = Unit(zed, right) * sign; var x = Unit(Vector3.Cross(along, zed), right);
            if (grasps) { var (at, to, inside) = ape.Hold; wrist = Vector3.Lerp(wrist, at, _grasp); along = Unit(Vector3.Lerp(along, to, _grasp), to); x = Unit(Vector3.Lerp(x, Vector3.Cross(to, inside * sign), _grasp), x); x = Unit(x - along * Vector3.Dot(x, along), x); }
            Set(Hand + s, Frame(wrist, wrist + along, x), HandSize); var turned = Bent(f.A, f.B, hinge, bindB, bindC, bound, Fore + s); var own = Vector3.Transform(Vector3.UnitX, turned); var half = Unit(own + x * (Vector3.Dot(own, x) > -.8f ? 1 : .2f), own); Set(Fore + s, Frame(f.A, wrist, half));
            _curl[s] = To(_curl[s], grasps ? _grasp > .8f ? .92f : .15f : curl, grasps ? .4f : .28f); float c = _curl[s];
            for (int i = 0; i < 4; i++) { int b = Finger + s * 8 + i * 2; float spread = (1 - c) * (i - 1.5f) * -.10f * sign, bend = c * (1.35f + .08f * i) - .12f; Ride(b, Hand + s, Spin(Vector3.UnitZ, spread) * Spin(Vector3.UnitX, bend * sign), HandSize); Ride(b + 1, b, Spin(Vector3.UnitX, (c * 1.55f - .05f) * sign), HandSize); }
            int t = Thumb + s * 2; Ride(t, Hand + s, Spin(Vector3.UnitX, c * .55f * sign), HandSize); Ride(t + 1, t, Spin(Vector3.UnitX, c * .75f * sign), HandSize);

            // ---- Legs
            Bone h = B(s == 0 ? Part.ThighL : Part.ThighR), n = B(s == 0 ? Part.ShinL : Part.ShinR); var ankle = n.B + new Vector3(0, .045f, 0); Set(Thigh + s, Frame(h.A, h.B, right)); Set(Shin + s, Frame(n.A, ankle, right));
            float ground = Ground.Height(ankle.X, ankle.Z), high = Math.Clamp(ankle.Y - ground - .145f, 0, .8f), tip = Min(.85f, high * 4.2f); var toe = Unit(ahead + right * sign * .38f, ahead); var hang = new Vector3(0, -tip, 0);
            // Flat on the ground, and hanging down from the ankle in the air. It follows the slope.
            float slope = high > .1f ? 0 : (Ground.Height(ankle.X + toe.X * .25f, ankle.Z + toe.Z * .25f) - ground) / .25f; toe = Unit(toe + hang + new Vector3(0, Math.Clamp(slope, -.7f, .7f), 0), ahead); var fz = -toe; var fx = Unit(Vector3.Cross(Vector3.UnitY, fz), right); var fy = Vector3.Cross(fz, fx);
            Set(Foot + s, (ankle, Quaternion.CreateFromRotationMatrix(new(fx.X, fx.Y, fx.Z, 0, fy.X, fy.Y, fy.Z, 0, fz.X, fz.Y, fz.Z, 0, 0, 0, 0, 1))), 1.14f); Ride(Toes + s, Foot + s, Spin(Vector3.UnitX, high < .16f ? tip * .9f : -tip * .4f), 1.14f);
        }
        Hair(up, top, ahead, body);
        if (!_placed) { _placed = true; Now.CopyTo(Was, 0); Face.CopyTo(FaceWas, 0); }
    }

    /// <summary>What the face and the hands do in each mood. A palm is given to the right, up and ahead, for the right hand.</summary>
    private void Expression(Ape ape, out float open, out float lid, out float curl, out Vector3 palm, out bool flat)
    {
        Span<float> want = stackalloc float[Face.Length]; float quick = .22f, breath = .5f + .5f * Sin(_age * .07f); (open, lid, curl, palm, flat) = (.04f + .05f * breath, .74f, .45f, default, false); int t = ape.Ticks;
        float glow = ape.Fury > 0 || ape.Rage ? .75f : .28f; ref float brow = ref want[0]; ref float lift = ref want[1]; ref float snarl = ref want[2]; ref float grin = ref want[3]; ref float pout = ref want[4];
        if (ape.Rage || ape.Fury > 0) { brow = .7f; snarl = .45f; lid = .8f; }
        switch (ape.Mood)
        {
            case Mood.Prowl or Mood.Stalk: brow = Max(brow, .45f); snarl = Max(snarl, .18f + .15f * breath); if (ape.Mood == Mood.Prowl) { pout = .5f + .5f * Sin(_age * .11f); flat = true; curl = .95f; if (ape.Above) (flat, curl, palm) = (false, .34f + .26f * Sin(_age * .13f), new(0, .1f, -1)); if (ape.Deep >= 0) { pout = snarl = brow = 0; lift = 1; lid = 1; open = ape.Deep is > 1 and < 8 ? .22f : 0; pout = ape.Deep < 6 ? .7f : 0; curl = .3f; quick = .6f; } } break;
            case Mood.Approach or Mood.Flee: flat = true; curl = .95f; brow = .8f; snarl = .6f; open = .35f; lid = .85f; break;
            case Mood.Rest: lid = .05f; open = .10f + .08f * breath; curl = .35f; glow = 0; brow = 0; break;
            case Mood.Climb or Mood.Evade: brow = .8f; snarl = .5f; open = .2f; curl = .3f; break;
            case Mood.Perch: brow = .9f; snarl = .7f; open = .4f; curl = t % 92 is > 14 and < 63 ? .75f : .3f; break;
            case Mood.Hold: open = t % 42 is > 12 and < 31 ? 1 : .45f; snarl = 1; brow = 1; curl = .72f; palm = new(-1, 0, .2f); lid = 1; quick = .4f; break;
            case Mood.Reel when ape.Deep >= 0:
                bool comes = ape.Deep is >= ProjectGame.Comes and < ProjectGame.Comes + 12; open = comes ? .75f : 1; snarl = 1; brow = comes ? 1 : .3f; lift = comes ? 0 : .8f; grin = .3f; lid = comes ? 1 : ape.Deep < ProjectGame.Comes ? .12f : .5f; curl = ape.Deep < ProjectGame.Comes ? .15f : .85f; quick = .5f; break;
            case Mood.Reel: open = .8f; lift = .9f; grin = .4f; lid = t < 12 ? 0 : .5f; curl = .15f; quick = .4f; break;
            case Mood.Fall when ape.Finished: float knows = Grain.Smooth(10, 30, t); open = To(.75f, .22f, knows); lift = .8f; grin = .25f * (1 - knows); lid = To(.05f, .5f, knows); curl = To(.05f, .35f, knows); brow = snarl = 0; glow = To(.5f, .1f, knows); quick = .3f; break;
            case Mood.Fall: open = .55f; lift = .5f; grin = .3f; lid = .2f; curl = .4f; flat = false; break;
            case Mood.Stuck: open = .7f + .2f * Sin(t * .5f); brow = 1; snarl = 1; lid = .9f; curl = .55f + .3f * Sin(t * .4f); break;
            case Mood.Harried: open = .8f; brow = .8f; snarl = .9f; lid = .4f; curl = .2f; break;
            case Mood.Kneel: lift = .8f; lid = .42f; open = .10f + .06f * breath; brow = 0; snarl = 0; curl = .35f; glow = .1f; break;
            case Mood.Washes: float aches = Grain.Smooth(70, 84, t % 170) * Grain.Smooth(140, 112, t % 170); lid = .55f - .45f * aches; brow = 0; snarl = 0; lift = .35f + .65f * aches; grin = .35f * aches; pout = .3f * (1 - aches); open = .06f + .10f * aches; curl = .42f; palm = t % 170 < 50 ? new(-.2f, 1, 0) : new(-.3f, .1f, -1); break;
            case Mood.Dead: lid = .12f; open = .4f; curl = .4f; glow = 0; brow = snarl = 0; break;
            case Mood.Laugh:
                // First it grins, then the lip rolls up over the eyes, and it stays blind until the laugh is out of it.
                float on = Grain.Smooth(6, 24, t) * Grain.Smooth(105, 88, t), ha = .5f + .5f * Sin(t * .63f); grin = 1; brow = snarl = 0; open = .62f + .38f * ha * on; want[5] = on < .5f ? on * 2 : 2 - on * 2; want[6] = Max(0, on * 2 - 1); lid = To(.6f, .05f, on); lift = 1 - on; curl = .35f; palm = new(-1, .2f, -.2f); quick = .55f; break;
            case Mood.Attack when ape.Blow is { } b:
                float threat = Math.Clamp(t / (float)ape.Wind(b), 0, 1); bool after = t > ape.Wind(b) + b.Strike; brow = 1; snarl = after ? .4f : .6f + .4f * threat; open = after ? .25f : b.Name is "slam" or "leap" ? .35f + .65f * threat : .2f + .4f * threat; lid = 1; quick = .35f;
                (curl, palm) = b.Name switch { "slam" => (.98f, new Vector3(-1, 0, 0)), "leap" => (threat < 1 ? .9f : .3f, new(0, -.5f, .8f)), "grab" => (after ? .6f : .10f, new(-1, 0, .25f)), "throw" => (after || t > ape.Wind(b) + 4 ? .1f : .7f, new(-.2f, .3f, 1)), "backhand" => (.6f, new(-.6f, 0, -.7f)), _ => (.42f, new(-1, -.1f, .35f)) }; if (b.Name == "leap" && threat < 1) flat = true;
                // Before a first blow the hand opens like a fan and closes to a claw, and the teeth come slowly.
                if (ape.Teaches && !after && b.Name is "hook") curl = threat < .55f ? To(.42f, .02f, Grain.Smooth(.1f, .4f, threat)) : To(.02f, .80f, Grain.Smooth(.55f, .85f, threat)); if (ape.Teaches && !after) open = .10f + .85f * Grain.Smooth(.35f, 1, threat); break;
        }
        if (ape.Calmed && ape.Mood == Mood.Stalk) { float since = ape.Breathes; bool lets = since is > 14 and < 40; brow = .12f; snarl = 0; pout = lets ? .75f : 0; open = lets ? .30f : .03f; lid = since is > 4 and < 34 ? .30f : .66f; curl = .30f; (palm, flat) = (default, false); }
        if (_wince > 0) { _wince--; if (ape.Mood is not (Mood.Dead or Mood.Laugh)) { brow = 1; snarl = 1; grin = .5f; lift = 0; pout = 0; lid = 0; open = .30f; quick = .55f; } }
        for (int i = 0; i < Face.Length; i++) Face[i] = To(Face[i], Math.Clamp(want[i], 0, 1), quick);
        Glow = To(Glow, glow * lid * (1 - Face[6]), .2f);
    }

    /// <summary>Locks of the mane are points on strings. They want to hang as they were combed, and the body pushes them out.</summary>
    private void Hair(Vector3 up, Vector3 top, Vector3 ahead, Bone[] body)
    {
        var turn = Now[Chest].Rotation * Quaternion.Conjugate(Bind[Chest].Turn); Vector3 a = top + up * .02f, b = top - up * .55f;
        for (int i = 0; i < ManeChains; i++)
        {
            var root = top + Vector3.Transform(Locks[i].At - Top, turn); var combed = Vector3.Normalize(Vector3.Transform(Locks[i].Way, turn) * .75f + new Vector3(0, -.75f, 0)); var from = root;
            for (int k = 0; k < 2; k++)
            {
                int n = i * 2 + k; var rest = from + combed * LockPiece; if (!_placed) { _lock[n] = rest; _speed[n] = default; }
                var before = _lock[n]; var p = before + _speed[n] * .90f + new Vector3(0, -.0011f, 0) + (rest - before) * (k == 0 ? .16f : .09f); 
                foreach (var (c, d, r) in ((Vector3, Vector3, float)[])[(a, b, .36f), (body[(int)Part.ArmL].A, body[(int)Part.ArmL].B, .17f), (body[(int)Part.ArmR].A, body[(int)Part.ArmR].B, .17f)]) { var w = d - c; var near = c + w * Math.Clamp(Vector3.Dot(p - c, w) / w.LengthSquared(), 0, 1); var off = p - near; float l = off.Length(); if (l < r && l > 1e-4f) p = near + off / l * r; }
                p = from + Unit(p - from, combed) * LockPiece; _speed[n] = p - before; _lock[n] = p; Set(Mane + n, Frame(from, p, Vector3.Transform(Vector3.UnitX, turn))); from = p;
            }
        }
    }
}
