using System.Numerics;
using System.Runtime.InteropServices;
using static MantisProject.Exact;
using static MantisProject.Yokai.LanternBody;

namespace MantisProject.Yokai;

/// <summary>What a lantern wants to look like at one moment. All of it is reached through springs, because paper and split bamboo are one.</summary>
internal record struct LanternPose
{
    /// <summary>How far the mouth stands open, in radians.</summary>
    public float Open;
    /// <summary>How far apart the hoops stand: 1 as it was built, .15 folded flat, 3 as far as the paper lets it.</summary>
    public float Long = 1;
    /// <summary>How far it bows forward from foot to lid, and how much it is turned on itself, in radians.</summary>
    public float Front, Wrung;
    /// <summary>How far the tongue hangs out, from 0 to 1, how it curls up at the tip, and where it licks.</summary>
    public float Tongue, Curl, Lick;
    /// <summary>The flame: 0 out, 1 a candle, 3 a torch.</summary>
    public float Flame = 1;
    /// <summary>0: it hangs from something that nobody sees. 1: it stands on its foot.</summary>
    public float Stand;
    /// <summary>The shadow in the paper: how clear it is, and how far its hands reach.</summary>
    public float Shade = .35f, Reach;
    /// <summary>How wide the coals are awake.</summary>
    public float Awake = 1;
    /// <summary>How stiff the springs are. A snap is 3.</summary>
    public float Quick = 1;
    public LanternPose() { }

    private static float S(double a) => SinCos(a).Sin;
    private static float Soft(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Hill(float a, float b, float c, float d, float x) => Soft(a, b, x) * (1 - Soft(c, d, x));

    /// <param name="since">Ticks since the act began.</param>
    public static LanternPose Of(string act, int since)
    {
        var p = new LanternPose(); float t = since / 60f;
        switch (act)
        {
            // Carried along the road by nobody. One sees a lantern, and thinks of a person.
            case "carried": p.Awake = 0; p.Shade = .12f; break;
            // It has seen you. Whoever carried it stands still.
            case "still": p.Awake = Soft(.7f, 1.5f, t); p.Shade = .2f + .8f * Soft(.2f, 1.2f, t); p.Reach = Soft(1.0f, 2.4f, t); p.Flame = 1 - .35f * Hill(.1f, .3f, .5f, .9f, t); break;
            // The paper gives way, slowly, and the tongue falls out.
            case "gape": { float o = Soft(.1f, 1.5f, t); p.Open = .18f * Soft(0, .25f, t) + .50f * o; p.Front = -.10f * o; p.Tongue = Soft(.8f, 1.25f, t); p.Shade = 1 - o * .7f; p.Reach = 1 - o; p.Flame = 1 + .5f * o; p.Lick = .5f * S(t * 1.7); break; }
            case "laugh": { float beat = S(t * 43), on = Hill(0, .2f, 1.6f, 2.0f, t); p.Open = (.45f + .16f * beat) * on; p.Long = 1 + .09f * beat * on; p.Front = -.16f * on; p.Tongue = .55f * on; p.Curl = .5f; p.Flame = 1.2f + .3f * beat; p.Quick = 2.4f; p.Shade = .3f; break; }
            // It drops to the ground and folds up, until only a disc with light in its cracks is left. Then it is everywhere.
            case "spring":
                if (t < .16f) { p.Long = 1.25f; p.Stand = 0; p.Awake = 1; }
                else if (t < .78f) { p.Stand = 1; p.Long = .17f + .015f * S(t * 90) * Soft(.4f, .75f, t); p.Front = 1.5f * Soft(.40f, .70f, t); p.Quick = 2.2f; p.Flame = .55f; p.Shade = 0; }
                else if (t < 1.02f) { p.Stand = 1; p.Long = 2.7f; p.Front = 2.2f; p.Open = .60f; p.Tongue = 1; p.Curl = .3f; p.Quick = 5; p.Flame = 2.6f; }
                else if (t < 1.16f) { p.Stand = 1; p.Long = 2.5f; p.Front = 1.95f; p.Open = -.04f; p.Quick = 7; p.Flame = 1.6f; }
                else { p.Stand = 1 - Soft(1.45f, 1.8f, t); p.Long = 1.5f - .5f * Soft(1.2f, 1.7f, t); p.Front = .25f * (1 - Soft(1.2f, 1.6f, t)); p.Quick = .8f; }
                break;
            // It breathes in until the paper cracks, and out comes the fire.
            case "spit": { float in_ = Hill(0, .55f, .62f, .70f, t), out_ = Hill(.64f, .72f, 1.15f, 1.5f, t); p.Long = 1 + .22f * in_ - .14f * out_; p.Front = -.34f * in_ + .42f * out_; p.Open = .10f * in_ + .80f * out_; p.Flame = 1 - .5f * in_ + 2.4f * out_; p.Quick = 2; p.Shade = .2f; p.Tongue = .25f * out_; break; }
            // It rises, leans back and breathes in with the whole mouth, so that one sees the fire flutter down in its throat. Then the mouth shuts.
            case "swallow":
                if (t < .97f) { float o = Soft(.06f, .34f, t); p.Open = 1.05f * o + .03f * S(t * 40) * o; p.Long = 1 + .30f * o; p.Front = -.34f * o; p.Tongue = .15f * o; p.Curl = .8f; p.Flame = 1 + .45f * Soft(0, .2f, t) - .85f * Soft(.25f, .95f, t) + .12f * S(t * 37) * o; p.Shade = 0; p.Awake = 1; p.Quick = 2.4f; p.Reach = 1 - o; }
                else { p.Open = -.04f + .20f * Soft(1.3f, 1.7f, t); p.Long = .74f + .26f * Soft(1.2f, 1.7f, t); p.Front = .30f * (1 - Soft(1.2f, 1.6f, t)); p.Flame = 1.7f; p.Quick = 5; }
                break;
            // A cut: it shrieks, and the wind comes in.
            case "hurt": { float on = Hill(0, .05f, .2f, .75f, t); p.Open = .7f * on; p.Front = -.5f * on; p.Wrung = .9f * on; p.Long = 1 + .3f * on; p.Tongue = .6f * on; p.Curl = 1; p.Quick = 3; p.Flame = 1 - .75f * on; p.Shade = .1f; break; }
            // Hardly a spark is left. It hangs there and breathes.
            case "gutter": p.Long = 1.10f + .03f * S(t * 5); p.Front = .24f; p.Open = .16f + .06f * S(t * 5 + 1); p.Tongue = .7f; p.Flame = .16f + .10f * Math.Max(0, S(t * 13)) * Math.Max(0, S(t * 3.1)); p.Shade = 0; p.Awake = .35f; p.Quick = .7f; break;
            // Out. An old thing made of paper.
            case "dark": p.Flame = 0; p.Shade = 0; p.Awake = 0; p.Front = .10f; p.Open = .05f; p.Quick = .5f; break;
            // The flame has left it and the paper is off: the hoops sink into each other. Then an ember, and it looks up.
            case "spent": p.Stand = 1; p.Long = .50f; p.Front = .34f; p.Open = .30f; p.Wrung = .35f; p.Flame = 0; p.Shade = 0; p.Awake = 0; p.Quick = .8f; break;
            case "ember": p.Stand = 1; p.Long = .62f + .02f * S(t * 3); p.Front = .10f; p.Open = .34f; p.Wrung = .35f; p.Flame = .55f + .08f * S(t * 5); p.Shade = 0; p.Awake = .8f; p.Quick = .5f; break;
            case "lick": { float on = Hill(0, .5f, 2.4f, 3, t); p.Open = .5f * on; p.Tongue = on; p.Curl = .9f * S(t * 2.6) * on; p.Lick = S(t * 1.3) * on; p.Front = .18f * on; p.Shade = .5f; break; }
        }
        return p;
    }
}

/// <summary>Where the parts of a lantern are in the world. A picture between two ticks lies between two of these.</summary>
internal struct LanternJoints
{
    /// <summary>For each hoop its middle, and the directions right, up and back.</summary>
    public Hoops Hoop; public Frame Tip, HandleAt; public Licks Tongue;
    public float Flame, Shade, ShadeTurn, Reach, Awake, Open, Long, Stand; public Vector3 Watch, Fire, Out;
    internal struct Frame { public Vector3 At, Right, Up, Back; public float Wide; }
    [System.Runtime.CompilerServices.InlineArray(Gaps + 1)] internal struct Hoops { private Frame _first; }
    [System.Runtime.CompilerServices.InlineArray(Tongues)] internal struct Licks { private Frame _first; }

    public static LanternJoints Between(in LanternJoints a, in LanternJoints b, float t)
    {
        var c = a; var other = b; var x = MemoryMarshal.Cast<LanternJoints, float>(MemoryMarshal.CreateSpan(ref c, 1)); var y = MemoryMarshal.Cast<LanternJoints, float>(MemoryMarshal.CreateSpan(ref other, 1));
        for (int i = 0; i < x.Length; i++) x[i] += (y[i] - x[i]) * t; return c;
    }
}

/// <summary>
/// Moves a lantern: a chain of hoops with paper between them, that hangs from a hand which is not there and swings after it, or stands on its foot and springs.
/// The rules ask it where the mouth is, so it runs in the tick, on plain arithmetic.
/// </summary>
internal sealed class LanternMotion
{
    public LanternJoints Now, Before; public LanternPose Pose = new();
    private float _open, _openGo, _long = 1, _longGo, _front, _frontGo, _wrung, _wrungGo, _stand, _tongue, _tongueGo; private Vector3 _swing, _swingGo, _hook, _hookGo, _lick, _lickGo; private bool _made; private int _tick;
    // Each hoop goes when the one before it has gone, and none goes as far as the next.
    private readonly float[] _gap = new float[Gaps], _gapGo = new float[Gaps], _asked = new float[16]; private float _dip;
    private static float Uneven(int i) => .62f + .76f * (SeededHash(i) % 1000 / 1000f); private static uint SeededHash(int i) { uint h = (uint)(i + 7) * 0x9E3779B9; h ^= h >> 15; h *= 0x85EBCA6B; return h ^ h >> 13; }
    /// <summary>How many hoops snapped open or shut in this tick. Each one is a sound of paper.</summary>
    public int Snaps { get; private set; }
    /// <summary>A blow or a gust: it swings.</summary>
    public void Push(Vector3 by) => _swingGo += by;

    /// <param name="hook">Where the invisible hand is. When it stands, its foot is below that, on the floor.</param>
    public void Tick(Vector3 hook, Vector3 ahead, string act, int since, Vector3 watch, float floor)
    {
        Before = Now; _tick++; var want = Pose = LanternPose.Of(act, since); const float dt = 1 / 60f; if (!_made) { _hook = hook; _long = want.Long; _open = want.Open; Array.Fill(_gap, want.Long); Array.Fill(_asked, want.Long); }
        static void Spring(ref float x, ref float v, float to, float stiff, float damp) { v += ((to - x) * stiff - v * damp) * dt; x += v * dt; }
        float q = want.Quick; Spring(ref _open, ref _openGo, want.Open, 190 * q, 11 * MathF.Sqrt(q)); Spring(ref _long, ref _longGo, want.Long, 260 * q, 12 * MathF.Sqrt(q)); Spring(ref _front, ref _frontGo, want.Front, 150 * q, 11 * MathF.Sqrt(q)); Spring(ref _wrung, ref _wrungGo, want.Wrung, 170 * q, 9 * MathF.Sqrt(q)); Spring(ref _tongue, ref _tongueGo, want.Tongue, 90 * q, 9);
        _open = Math.Clamp(_open, -.06f, 1.5f); _long = Math.Clamp(_long, .13f, 3.6f); _stand += Math.Clamp(want.Stand - _stand, -.06f, .11f);
        _asked[_tick % 16] = want.Long; Snaps = 0;
        for (int i = 0; i < Gaps; i++)
        {
            float asked = _asked[(_tick - i * 11 / Gaps + 32) % 16], own = asked > 1.15f ? 1 + (asked - 1) * Uneven(i) : asked < .8f ? asked * (.7f + .5f * Uneven(i)) : asked, was = _gap[i];
            Spring(ref _gap[i], ref _gapGo[i], own, 330 * q, 10 * MathF.Sqrt(q)); _gap[i] = Math.Clamp(_gap[i], .10f, 4.2f); if (was < 1.7f && _gap[i] >= 1.7f || was > .45f && _gap[i] <= .45f) Snaps++;
        }
        // The hand moves, and the lantern swings after it.
        var go = Scale(hook - _hook, 1 / dt); var pull = Scale(go - _hookGo, _made ? 1 : 0); _hookGo = _made ? go : default; _hook = hook; _dip = Math.Max(_dip * .90f, Math.Min(1, Math.Abs(pull.Y) * 2.6f)); _swingGo += Scale(Flat(pull), 1.1f) + Scale(_swing, -21 * dt) + Scale(_swingGo, -1.1f * dt); _swing += Scale(_swingGo, dt); float most = Length(_swing); if (most > .9f) _swing = Scale(_swing, .9f / most);
        // Its own small unrest: a candle never lets paper hang quite still.
        var side = Right(ahead); var sway = Scale(_swing + Scale(side, .018f * SinCos(_tick * .031).Sin) + Scale(ahead, .014f * SinCos(_tick * .023 + 1).Sin), 1 - _stand);
        var up = Unit(new Vector3(0, 1, 0) + sway); var right = Unit(side - Scale(up, Dot(side, up))); var back = Cross(right, up);
        Vector3 Out(Vector3 v) => Scale(right, v.X) + Scale(up, v.Y) + Scale(back, v.Z);

        // Hoop upon hoop, first in the plane in which it bows. Above the mouth everything turns about the back of the tear.
        float tilt = .42f * Math.Max(0, _open) * (1 - .4f * _stand), y = 0, z = 0; var (sin, cos) = SinCos(tilt); LanternJoints.Hoops hoops = default; float thin = _long < 1 ? 1 + .07f * (1 - _long) : 1 / (1 + .16f * (_long - 1));
        for (int i = 0; i <= Gaps; i++)
        {
            // Near the lid and the foot the paper is short, so the middle does most of the work.
            float t = i / (float)Gaps, k = 2 * t - 1, free = 1 - k * k * k * k, wide = 1 + (thin - 1) * free + (_open > 0 && i is >= Tear - 1 and <= Tear + 2 ? .03f * _open : 0);
            var h = new LanternJoints.Frame { At = new(0, y, z), Up = new(0, cos, -sin), Back = new(0, sin, cos), Wide = wide }; var (ts, tc) = SinCos(_wrung * t); h.Right = new Vector3(tc, 0, 0) + Scale(h.Back, ts); h.Back = Scale(h.Back, tc) - new Vector3(ts, 0, 0); hoops[i] = h;
            if (i == Gaps) break; float step = Rise * _gap[i] * (.72f + .42f * free);
            if (i == Tear)
            {
                float r = Wide(t) * wide * .97f; Vector3 hinge = new(0, y + sin * r, z + cos * r); float ny = y + cos * step - hinge.Y, nz = z - sin * step - hinge.Z; var (os, oc) = SinCos(-_open); y = hinge.Y + ny * oc + nz * os; z = hinge.Z + nz * oc - ny * os; tilt -= _open; (sin, cos) = SinCos(tilt);
            }
            else { y += cos * step; z -= sin * step; tilt += _front / Gaps * (_long > 1.6f && i < Tear ? .5f : 1.12f); (sin, cos) = SinCos(tilt); }
        }
        var lid = hoops[Gaps]; var grip = lid.At + Scale(lid.Up, LidHigh * .6f + .118f);
        // Hanging, the grip is in the hand. Standing, the foot is on the floor below.
        var stand = new Vector3(hook.X, floor + .042f, hook.Z); var start = Mix(hook - Out(grip), stand, _stand); LanternJoints.Frame World(LanternJoints.Frame f) => f with { At = start + Out(f.At), Right = Out(f.Right), Up = Out(f.Up), Back = Out(f.Back) };
        for (int i = 0; i <= Gaps; i++)
        {
            // Pulled apart, no hoop sits straight on the one below, and no two are equally wide.
            float loose = i is 0 or Gaps ? 0 : Math.Clamp((_gap[i - 1] + _gap[Math.Min(Gaps - 1, i)]) / 2 - 1.2f, 0, 1.4f) / 1.4f, a = Uneven(i + 31) - 1, b = Uneven(i + 67) - 1; var hoop = hoops[i];
            if (loose > 0) { hoop.Wide *= 1 + .24f * a * loose; hoop.Up = Unit(hoop.Up + Scale(hoop.Right, .75f * b * loose) + Scale(hoop.Back, .75f * a * loose)); hoop.Right = Unit(hoop.Right - Scale(hoop.Up, Dot(hoop.Right, hoop.Up))); hoop.Back = Cross(hoop.Right, hoop.Up); hoop.At += Scale(hoop.Right, .030f * a * loose) + Scale(hoop.Back, .022f * b * loose); }
            Now.Hoop[i] = World(hoop);
        }
        var top = Now.Hoop[Gaps]; Now.Tip = top; var hangs = _stand > .5f ? top.Up : Unit(hook - top.At); Now.HandleAt = new() { At = top.At + Scale(top.Up, LidHigh * .55f), Right = top.Right, Up = hangs, Back = Cross(top.Right, hangs), Wide = 1 };
        // The tongue is a rope with a will: each piece hangs down from the one before it, and the tip is late.
        var jaw = Now.Hoop[Tear]; _lickGo += Scale(new Vector3(want.Lick, want.Curl, 0) - _lick, .10f) - Scale(_lickGo, .16f); _lick += _lickGo; float slope = -.10f, turn = 0; var at = jaw.At + Scale(jaw.Up, .006f * _long + .030f) + Scale(jaw.Back, .135f); float out_ = Math.Max(.02f, _tongue);
        for (int i = 0; i < Tongues; i++)
        {
            float t = i / (Tongues - 1f); slope += (i < 3 ? .02f : -.24f) * (1 - .6f * want.Stand) - _lick.Y * .75f * t * t; turn += _lick.X * .20f + .13f * SinCos(_tick * .23 - i * .8).Sin; var (ss, sc) = SinCos(slope); var (us, uc) = SinCos(turn); var front = Scale(jaw.Back, -1); var way = Unit(Scale(front, sc * uc) + Scale(jaw.Right, us) - Scale(jaw.Up, ss)); var r = Unit(Cross(way, jaw.Up)); if (Dot(r, jaw.Right) < 0) r = Scale(r, -1);
            Now.Tongue[i] = new() { At = at, Right = r, Back = Scale(way, -1), Up = Cross(Scale(way, -1), r), Wide = .55f + .45f * out_ }; at += Scale(way, TongueStep * (i < 5 ? Math.Max(.40f, out_) : out_ * 1.06f + .02f));
        }
        var foot = Now.Hoop[0]; Now.Out = Scale(jaw.Back, -1); Now.Fire = foot.At + Scale(foot.Up, .085f); float breath = 1 + .05f * SinCos(_tick * .37).Sin + .04f * SinCos(_tick * .83 + 2).Sin; Now.Flame += (want.Flame * breath * (1 - .5f * _dip) - Now.Flame) * .22f; Now.Shade += (want.Shade - Now.Shade) * .10f; Now.Reach += (want.Reach - Now.Reach) * .06f; Now.Awake += (want.Awake - Now.Awake) * .12f; Now.Open = _open; Now.Stand = _stand; Now.Long = _long; Now.Watch = _made ? Mix(Now.Watch, watch, .2f) : watch;
        // The shadow in the paper turns to whoever is there. It is quicker than the lantern.
        var to = Unit(Flat(watch - foot.At)); float x = Dot(to, side), f = Dot(to, ahead); Now.ShadeTurn += (Math.Clamp(x / (.5f + Math.Abs(f)), -1.2f, 1.2f) * (f < 0 ? 1.5f : .8f) - Now.ShadeTurn) * .07f;
        if (!_made) Before = Now; _made = true;
    }
}
