using System.Numerics;
using static MantisProject.Exact;
using static MantisProject.Yokai.KappaBody;

namespace MantisProject.Yokai;

/// <summary>Where the joints of a kappa are in the world. A picture between two ticks lies between two of these.</summary>
internal struct KappaJoints
{
    public Vector3 Root, Waist, Heart, Nape, Skull;
    /// <summary>The directions right, up and ahead of the hips, the chest and the head.</summary>
    public Vector3 HipRight, HipUp, ChestRight, ChestUp, HeadRight, HeadUp;
    public Limb LeftArm, RightArm, LeftLeg, RightLeg;
    /// <summary>The upper side of the water in the dish, and what the eyes look at.</summary>
    public Vector3 Level, Watch;
    public float Jaw, Shut, Puff, Curl, Spread, Breath, Full, Tremble;
    /// <summary>The lowest point of the rim, and how much ran over it in this tick.</summary>
    public Vector3 Lip; public float Spill;
    internal struct Limb { public Vector3 A, B, C, D; public float Long; }

    public static KappaJoints Between(in KappaJoints a, in KappaJoints b, float t)
    {
        var c = a; var other = b; var x = System.Runtime.InteropServices.MemoryMarshal.Cast<KappaJoints, float>(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref c, 1)); var y = System.Runtime.InteropServices.MemoryMarshal.Cast<KappaJoints, float>(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref other, 1));
        for (int i = 0; i < x.Length; i++) x[i] += (y[i] - x[i]) * t; return c;
    }
}

/// <summary>
/// Moves a kappa: poses that flow into each other, feet that stay where they stand, and a head that keeps still while the body under it
/// walks, because of the water it carries. The rules ask it where the joints are, so it runs in the tick, on plain arithmetic.
/// </summary>
internal sealed class KappaMotion
{
    public KappaJoints Now, Before;
    /// <summary>How far the water stands off the rim of the dish, 0 still and 1 over the edge.</summary>
    public float Slosh { get; private set; }
    /// <summary>How full the dish is.</summary>
    public float Full = 1;
    public KappaPose Pose => _now;

    private static readonly float UpperArm = Length(ArmAt[1] - ArmAt[0]), Forearm = Length(ArmAt[2] - ArmAt[1]), Thigh = Length(LegAt[1] - LegAt[0]), Shin = Length(LegAt[2] - LegAt[1]);
    private KappaPose _now; private bool _started; private int _tick; private float _speed;
    private Vector3 _head, _was, _wave, _drift, _skull, _pushed; private float _look, _nod;
    private readonly Vector3[] _foot = new Vector3[2], _from = new Vector3[2]; private readonly int[] _step = new int[2]; private readonly int[] _long = [1, 1];

    /// <summary>A blow goes through the water in the dish.</summary>
    public void Jolt(Vector3 by) { _wave += Flat(by); _owed = Math.Min(.6f, _owed + Math.Max(0, Length(Flat(by)) - .05f) * 2.4f); }
    private float _owed;
    /// <summary>A foot came down in this tick: 0 left, 1 right, or -1.</summary>
    public int Trod { get; private set; }

    /// <param name="act">A name out of <see cref="KappaPose.Of"/>, and for how many ticks it has gone on.</param>
    /// <param name="watch">What it looks at, or null.</param>
    /// <param name="floor">How high the ground is.</param>
    public void Tick(Vector3 feet, Vector3 ahead, string act, int since, Vector3? watch, Func<Vector3, float> floor)
    {
        _tick++; Trod = -1; Before = Now; bool jumped = !_started || Length(feet - _was) > 1.2f; var moved = jumped ? default : feet - _was; _was = feet; _speed = Mix(_speed, Length(Flat(moved)) * 60, jumped ? 1 : .2f);
        var want = KappaPose.Of(act, since / 60f); float go = Math.Clamp(_speed / .5f, 0, 1) * (1 - want.Swim), fast = Math.Clamp((_speed - 1.4f) / 1.8f, 0, 1);
        // Walking: the knees out, the weight from side to side, arms that swing low. Running it goes nearly on all fours.
        want.Lean += go * (.10f + .34f * fast); want.Sink += go * (.020f + .045f * fast); float side = (_foot[1] - _foot[0]) is var gap && _step[0] > 0 ? 1 : _step[1] > 0 ? -1 : 0; want.Sway += go * side * .035f * (1 - .5f * fast); want.Tilt += go * side * .06f;
        if (act is "stand" or "stalk" or "peek" or "mind") { float swing = Math.Clamp(Dot(_foot[1] - _foot[0], ahead) / .30f, -1, 1) * go; want.RightAhead -= .11f * swing; want.LeftAhead += .11f * swing; want.Twist += .16f * swing; want.RightUp -= .10f * fast * go; want.LeftUp -= .10f * fast * go; want.RightAhead += .10f * fast; want.LeftAhead += .10f * fast; }
        _now = jumped ? want : KappaPose.Mix(_now, want, KappaPose.Pace(act)); var p = _now; _started = true; float time = _tick / 60f, breath = SinCos(time * 2.2 * Math.Max(.4f, p.Breath)).Sin * Math.Min(1, p.Breath), tremble = p.Shake * SinCos(time * 57).Sin;

        var up = Vector3.UnitY; var right = Right(ahead); Vector3 L(float x, float y, float z) => feet + Scale(right, x) + Scale(up, y) + Scale(ahead, z);
        // ---- The back: three pieces that each lean a little more
        var hips = L(p.Sway, .405f - p.Sink + .004f * breath, p.Shift - .055f);
        var (hr, hu, ha) = Turned(right, up, ahead, p.Lean * .30f, p.Twist * -.15f, p.Tilt); var (br, bu, ba) = Turned(right, up, ahead, p.Lean * .62f, p.Twist * .4f, p.Tilt * .7f); var (cr, cu, ca) = Turned(right, up, ahead, p.Lean + p.Bend + .012f * breath, p.Twist, p.Tilt * .35f);
        var waist = hips + Scale(hu, .095f) + Scale(ha, .020f); var heart = waist + Scale(bu, .100f) + Scale(ba, .025f); var nape = heart + Scale(cu, .135f) + Scale(ca, .050f);
        // ---- The head hangs from its own weight in the air. What the body does reaches it late and little.
        float yaw = p.Look, nod = p.Nod; if (watch is { } what) { var to = what - nape; var flat = Flat(to); float far = Length(flat); if (far > .05f) { var w = Scale(flat, 1 / far); float a = (float)Math.Clamp(Dot(w, right), -1, 1); if (Dot(w, ahead) < 0) a = a < 0 ? -1.2f : 1.2f; float free = Math.Clamp(1 - (Math.Abs(p.Nod) - .4f) * 2, 0, 1); _look = Mix(_look, Math.Clamp(a * 1.1f, -1.15f, 1.15f) * free, .09f); _nod = Mix(_nod, Math.Clamp((nape.Y + .1f - what.Y) / Math.Max(.6f, far), -.55f, .45f) * free * .10f, .09f); } } else { _look = Mix(_look, 0, .06f); _nod = Mix(_nod, 0, .06f); }
        yaw += _look; nod += _nod; var stiff = Scale(cu, .110f + p.Up) + Scale(ca, .035f + p.Fore); var still = Scale(up, .112f + p.Up) + Scale(ahead, .060f + p.Fore + .10f * p.Lean); var hold = nape + Mix(stiff, still, p.Level); float follow = 1 - .86f * p.Level;
        if (jumped) _head = hold - feet; else { var on = hold - feet; float off = Dot(_head - on, up), over = Dot(_head - on, right); _head = on + Scale(up, off * (1 - follow * .5f - .06f)) + Scale(right, over * (1 - follow * .5f - .06f)); } var skull = feet + _head; var neck = skull - nape; float l = Length(neck); if (l > .185f) skull = nape + Scale(neck, .185f / l); else if (l < .06f) skull = nape + Scale(Unit(neck), .06f);
        var (kr, ku, ka) = Turned(right, up, ahead, nod, yaw, p.Cock + p.Tilt * .4f * (1 - p.Level)); if (tremble != 0) skull += Scale(kr, tremble * .0022f);
        // ---- The water wants to lie flat, and is late for everything
        var pace = jumped ? default : skull - _skull; var jerk = jumped ? default : pace - _drift; _drift = pace; _skull = skull; if (jumped) _pushed = _wave = default; _wave += Scale(Flat(jerk), -9.5f) - Scale(_pushed, .042f); _wave = Scale(_wave, .955f); _pushed += _wave; float high = Length(_pushed); if (high > .5f) _pushed = Scale(_pushed, .5f / high); var level = Unit(up + _pushed); float tall = Dot(up, ku), low = MathF.Sqrt(Math.Max(0, 1 - tall * tall)), tip = low, room = tall <= 0 ? 0 : (1 - .080f * tip / MathF.Sqrt(.0064f * tip * tip + .0013f * tall * tall)) / .88f, spill = 0;
        // More than the dish can hold at this angle runs over the lower side of the rim. This is all the kappa fears.
        if (Full > room) { spill = Math.Min((Full - room) * .10f + .001f, Math.Min(Full, .021f)); Full -= spill; }
        // Its own steps never spill a drop, it has practised for centuries. What a blow has set in motion runs over by and by.
        if (_owed > 0) { float more = Math.Min(Math.Min(_owed, Full), .018f); _owed = Full <= 0 ? 0 : Math.Max(0, _owed - .018f); spill += more; Full -= more; } Slosh = Math.Clamp(1 - (room - Full) / .6f, 0, 1); var down = up - Scale(ku, tall); var lip = skull + Scale(ku, .150f * KappaShape.HeadLarge) + Scale(Unit(low > .02f ? Scale(down, -1) : _pushed), .083f * KappaShape.HeadLarge);

        // ---- Arms that are one arm: what one side gains the other one loses
        KappaJoints.Limb Arm(int s)
        {
            float o = s == 0 ? -1 : 1, long_ = 1 + .62f * p.Slide * o; var a0 = ArmAt[0] - KappaBody.Heart; var from = heart + Scale(cr, a0.X * o * (1 + .10f * p.Slide * o)) + Scale(cu, a0.Y) + Scale(ca, -a0.Z); float x = s == 0 ? p.LeftOut : p.RightOut, y = s == 0 ? p.LeftUp : p.RightUp, z = s == 0 ? p.LeftAhead : p.RightAhead, h = s == 0 ? p.LeftHand : p.RightHand;
            var to = L(p.Sway * .6f + x * o, y + tremble * .003f, z); float under = floor(to) + .03f - to.Y; if (under > 0 && p.Swim < .5f) to.Y += under; float a = UpperArm * long_, b = Forearm * long_; var way = to - from; float d = Length(way), most = (a + b) * .995f; if (d > most) { to = from + Scale(way, most / d); d = most; }
            var bend = Unit(Scale(cr, o * (.25f + .75f * p.Elbows)) - Scale(ca, .55f) - Scale(up, .55f)); var elbow = Knee(from, to, a, b, d, bend); var (hs, hc) = SinCos(h); var fingers = Unit(Scale(ahead, hc) - Scale(up, hs) + Scale(right, o * .22f) + Scale(Unit(to - elbow), .55f)); return new() { A = from, B = elbow, C = to, D = to + Scale(fingers, .0766f), Long = long_ };
        }
        // ---- Feet stay where they stand until the body has gone too far
        KappaJoints.Limb Leg(int s)
        {
            float o = s == 0 ? -1 : 1; var home = L(o * (.172f + p.Apart), 0, -.035f + p.Stagger * o * .5f); float stride = .15f + .11f * Math.Min(3, _speed), lead = _speed / 60 * Swing(_speed) * .5f; var drift = _speed > .2f ? Scale(Unit(Flat(moved)), stride * .5f + lead) : default;
            bool stamps = act == "sumo" && s == 1; float raise = 0;
            if (stamps) { float k = since / 60f % 3.2f; raise = Math.Clamp((k - .35f) / .55f, 0, 1) * (1 - Math.Clamp((k - 1.20f) / .16f, 0, 1)); if (since % 192 == 81) Trod = 1; _foot[s] = home with { Y = floor(home) }; }
            else if (jumped) { _foot[s] = home with { Y = floor(home) }; _step[s] = 0; }
            else if (_step[s] > 0) { _step[s]--; float t = 1 - _step[s] / (float)_long[s]; var aim = home + drift; aim.Y = floor(aim); _foot[s] = Mix(_from[s], aim, t * t * (3 - 2 * t)); if (_step[s] == 0) Trod = s; }
            else { var off = home - _foot[s]; float behind = Length(Flat(off)); if ((behind > (_speed > .2f ? stride * .5f : .055f)) && (_step[1 - s] == 0 || fast > .5f && _step[1 - s] < _long[1 - s] * .4f)) { _from[s] = _foot[s]; _long[s] = _step[s] = Swing(_speed); } if (behind > .6f) _foot[s] = home with { Y = floor(home) }; }
            float t2 = _step[s] > 0 ? _step[s] / (float)_long[s] : 0, lift = 4 * t2 * (1 - t2) * (.055f + .05f * fast); var from = hips + Scale(hr, LegAt[0].X * o) + Scale(hu, LegAt[0].Y - KappaBody.Root.Y) - Scale(ha, LegAt[0].Z - KappaBody.Root.Z); var ankle = _foot[s] + new Vector3(0, .075f + lift + .30f * raise, 0) + Scale(right, .16f * raise * o); var toe = Unit(ahead + Scale(right, .22f * o) - Scale(up, .62f + 2.4f * lift + .5f * raise)); float flat = 1;
            if (p.Swim > .01f) { float k = SinCos(time * 5.7).Sin; var kick = hips - Scale(cu, .40f - .10f * k) + Scale(hr, o * (.13f + .10f * (k + 1) * .5f)) - Scale(up, .02f); ankle = Mix(ankle, kick, p.Swim); toe = Unit(Mix(toe, Unit(Scale(cu, -1) + Scale(hr, o * .35f)), p.Swim)); flat = 1 - p.Swim; }
            var way = ankle - from; float d = Length(way), most = (Thigh + Shin) * .99f; if (d > most) { ankle = from + Scale(way, most / d); d = most; } var knee = Knee(from, ankle, Thigh, Shin, d, Unit(Scale(ahead, .85f) + Scale(right, o * (.75f + 2 * p.Sink)) + Scale(up, .25f))); return new() { A = from, B = knee, C = ankle, D = ankle + Scale(toe, .1228f), Long = flat };
        }
        Now = new()
        {
            Root = hips, Waist = waist, Heart = heart, Nape = nape, Skull = skull, HipRight = hr, HipUp = hu, ChestRight = cr, ChestUp = cu, HeadRight = kr, HeadUp = ku, LeftArm = Arm(0), RightArm = Arm(1), LeftLeg = Leg(0), RightLeg = Leg(1), Level = level, Watch = watch ?? skull + Scale(ka, 3),
            Jaw = p.Jaw, Shut = Math.Max(p.Shut, Blink(time)), Puff = p.Puff + .35f * breath, Curl = p.Curl, Spread = p.Spread, Breath = breath, Full = Full, Lip = lip, Spill = spill, Tremble = high * 1.6f + p.Shake * .15f
        };
        if (jumped) Before = Now;
    }
    private static int Swing(float speed) => speed < .3f ? 13 : Math.Clamp((int)(15 - speed * 3), 6, 13);
    private static float Blink(float time) { float k = time % 4.3f; return k < .13f ? 1 - Math.Abs(k / .065f - 1) : 0; }
    /// <summary>Right, up and ahead after leaning ahead, turning right and tilting to the right.</summary>
    private static (Vector3, Vector3, Vector3) Turned(Vector3 right, Vector3 up, Vector3 ahead, float lean, float turn, float tilt)
    {
        var (ts, tc) = SinCos(turn); var a = Scale(ahead, tc) + Scale(right, ts); var r = Scale(right, tc) - Scale(ahead, ts); var (ls, lc) = SinCos(lean); var u = Scale(up, lc) + Scale(a, ls); a = Scale(a, lc) - Scale(up, ls); var (os, oc) = SinCos(tilt); return (Scale(r, oc) - Scale(u, os), Scale(u, oc) + Scale(r, os), a);
    }
    private static Vector3 Knee(Vector3 from, Vector3 to, float a, float b, float far, Vector3 bend)
    {
        far = Math.Max(far, Math.Abs(a - b) + .002f); var way = Unit(to - from); float along = (a * a - b * b + far * far) / (2 * far), off = MathF.Sqrt(Math.Max(0, a * a - along * along)); var side = Unit(bend - Scale(way, Dot(bend, way))); return from + Scale(way, along) + Scale(side, off);
    }
}
