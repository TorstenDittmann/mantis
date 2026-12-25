using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.HoundBody;

namespace MantisProject;

/// <summary>How a dog holds itself. Every number can run from one act to the next. Angles are in radians, up and right are positive.</summary>
internal struct HoundPose
{
    /// <summary>Height of the heart and how the chest and the two halves of the back slope from there. 0 is standing.</summary>
    public float Heart, Ahead, Rise, Loin, Rump;
    /// <summary>The way of the neck and the nose, up from level, and to the side. Tilt lays the head on one shoulder.</summary>
    public float Neck, Nose, Look, Tilt, Jaw;
    /// <summary>Ears laid back, 0 to 1. Lids shut, 0 to 1. The tail: 0 hangs, 1 over the back, -1 between the legs. Wag is how wide it swings.</summary>
    public float Ears, Shut, Tail, Wag;
    /// <summary>Where the paws rest against standing: fore ones ahead and flat, hind ones ahead and flat, all apart.</summary>
    public float Fore, ForeFlat, Hind, HindFlat, Apart;
    /// <summary>Curled up to the right, rolled onto its left side, breath, and trembling.</summary>
    public float Curl, Roll, Pant, Shake;
    /// <summary>Held in the air, with legs that hang and kick, and how much of the white of its eyes one sees. Both from 0 to 1.</summary>
    public float Hang, Dread;

    public static HoundPose Stand => new() { Neck = .82f, Nose = -.05f, Tail = .85f, Jaw = .02f, Wag = .04f };
    public static HoundPose Mix(in HoundPose a, in HoundPose b, float t)
    {
        var c = a; var x = System.Runtime.InteropServices.MemoryMarshal.Cast<HoundPose, float>(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref c, 1)); var other = b; var y = System.Runtime.InteropServices.MemoryMarshal.Cast<HoundPose, float>(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref other, 1)); for (int i = 0; i < x.Length; i++) x[i] += (y[i] - x[i]) * t; return c;
    }

    /// <summary>What an act looks like after a time in seconds. <paramref name="own"/> is a number from 0 to 1 that differs from dog to dog.</summary>
    public static HoundPose Of(string? act, float t, float own)
    {
        var p = Stand; float beat = t * (1 + own * .15f) + own * 3;
        switch (act)
        {
            case "sit": p.Heart = .035f; p.Rise = .62f; p.Loin = .98f; p.Rump = .75f; p.Hind = .10f; p.HindFlat = 1; p.Fore = .02f; p.Neck = 1.0f; p.Tail = .1f; p.Wag = .25f; break;
            case "lie": p.Heart = -.375f; p.Loin = -.05f; p.Rump = -.06f; p.Fore = .20f; p.ForeFlat = 1; p.Hind = .04f; p.HindFlat = 1; p.Apart = .035f; p.Neck = .95f; p.Tail = 0; break;
            case "sleep": p.Heart = -.385f; p.Rump = -.02f; p.Fore = .12f; p.ForeFlat = 1; p.Hind = .10f; p.HindFlat = 1; p.Curl = 1; p.Neck = -.12f; p.Nose = -.22f; p.Shut = 1; p.Ears = .3f; p.Tail = -.15f; p.Wag = 0; break;
            case "howl": { float up = Grain.Smooth(0, 1.4f, t % 6) * (1 - Grain.Smooth(4.6f, 5.8f, t % 6)); p = Mix(Of("sit", t, own), p, 0); p.Neck = 1.0f + .25f * up; p.Nose = -.05f + 1.15f * up; p.Jaw = .05f + .30f * up; p.Ears = .75f * up; p.Shut = .7f * up; p.Wag = 0; break; }
            case "bark": { float b = beat * 2.1f % 1, on = Sin(PI * Math.Min(1, b * 3)); p.Neck = .72f; p.Nose = .05f + .20f * on; p.Jaw = .08f + .42f * on; p.Heart = .012f * on; p.Rise = .07f * on; p.Tail = .9f; p.Fore = -.02f * on; break; }
            case "growl": p.Heart = -.06f; p.Rise = -.10f; p.Loin = .02f; p.Neck = .18f; p.Nose = -.10f; p.Jaw = .13f + .02f * Sin(t * 50); p.Ears = .85f; p.Tail = .45f; p.Wag = 0; p.Apart = .02f; p.Shake = .25f; break;
            case "fear": p.Heart = -.10f; p.Loin = .20f; p.Rump = .55f; p.Hind = .06f; p.Neck = .10f; p.Nose = -.05f; p.Ears = 1; p.Tail = -1; p.Wag = 0; p.Shake = 1; p.Fore = .04f; p.Jaw = .03f; p.Dread = 1; break;
            // In somebody's arms or in a harness over nothing: it makes itself small, pants in between, and looks away.
            case "hang": { float pants = Grain.Smooth(.1f, .5f, Sin(beat * .9f)); p.Rise = .62f + .08f * Sin(beat * 2.3f); p.Loin = .85f + .10f * Sin(beat * 1.7f); p.Rump = .55f + .12f * Sin(beat * 2.9f); p.Neck = .42f + .10f * Sin(beat * .8f); p.Nose = -.05f + .08f * Sin(beat * 1.3f); p.Look = .55f * Sin(beat * .55f); p.Jaw = .01f; p.Pant = .8f * pants; p.Ears = 1.1f; p.Tail = -1; p.Wag = 0; p.Shake = .7f; p.Hang = 1; p.Dread = 1; break; }
            case "eat": p.Heart = -.07f; p.Rise = -.42f; p.Neck = -.86f + .06f * Sin(beat * 7); p.Nose = -1.0f; p.Jaw = .12f + .12f * Sin(beat * 14); p.Tail = .5f; p.Wag = .3f; p.Apart = .02f; break;
            case "sniff": p.Heart = -.06f; p.Rise = -.35f; p.Neck = -.80f; p.Nose = -.85f + .05f * Sin(beat * 9); p.Look = .3f * Sin(beat * 1.1f); p.Tail = .6f; break;
            case "pull": p.Heart = -.035f; p.Rise = -.16f; p.Loin = -.08f; p.Rump = .10f; p.Neck = .22f; p.Nose = -.10f; p.Tail = .55f; p.Pant = 1; p.Fore = -.03f; p.Hind = -.05f; break;
            case "listen": p.Neck = 1.0f; p.Nose = .08f; p.Tilt = .42f * Grain.Smooth(.25f, .55f, Sin(t * 1.1f + own) * .5f + .5f); p.Ears = -.25f; p.Tail = .7f; p.Wag = 0; break;
            case "greet": p.Heart = -.02f; p.Neck = .85f; p.Nose = .28f; p.Ears = .55f; p.Tail = .75f; p.Wag = 1; p.Pant = .8f; break;
            case "play": p.Heart = -.24f; p.Loin = -.62f; p.Rump = -.25f; p.Rise = -.05f; p.Fore = .16f; p.ForeFlat = .85f; p.Neck = 1.05f; p.Nose = .2f; p.Tail = .95f; p.Wag = 1; p.Pant = .6f; p.Apart = .04f; break;
            case "dig": p.Heart = -.09f; p.Rise = -.38f; p.Neck = -.6f; p.Nose = -.8f; p.Tail = .8f; break;
            case "bite" or "snap": { float on = Grain.Smooth(0, .12f, t % .8f) * (1 - Grain.Smooth(.18f, .4f, t % .8f)); p.Heart = -.03f; p.Rise = .12f * on; p.Neck = .30f + .25f * on; p.Nose = .1f * on; p.Jaw = .55f * Grain.Smooth(.02f, .10f, t % .8f) * (1 - Grain.Smooth(.15f, .20f, t % .8f)) + .1f; p.Ears = 1; p.Tail = .5f; p.Wag = 0; break; }
            case "dead": p.Heart = -.43f; p.Roll = 1; p.Fore = .10f; p.Hind = -.06f; p.Neck = .25f; p.Nose = -.1f; p.Jaw = .16f; p.Shut = .55f; p.Tail = 0; p.Wag = 0; break;
        }
        return p;
    }
}

/// <summary>What a dog is about in a tick, as far as its body shows it.</summary>
internal readonly record struct HoundIntent(Vector3 Feet, float Yaw, string? Doing, int Since, Vector3? Watch, bool Dead, float Fond);

/// <summary>Moves the body of one dog. Paws stand still on the ground while they carry it: a walk, a trot and a gallop come from how fast it goes. Nothing here reaches the rules.</summary>
internal sealed class HoundMotion(int seed, int head = 0)
{
    /// <summary>Heads as wide, as long and as high as the one that was built, times this. The first is Juno's: hers stays as it is. Then the fox, long and narrow, the bear, short and broad, and the old one with a heavy muzzle. The last number is for the ears.</summary>
    private static readonly Vector4[] Heads = [new(1, 1, 1, 1), new(.90f, 1.09f, .95f, 1.10f), new(1.13f, .92f, 1.05f, .84f), new(1.05f, 1.05f, 1.10f, .94f)];
    private readonly Vector3 _head = Heads[head % Heads.Length].AsVector3(); private readonly float _ears = Heads[head % Heads.Length].W;
    public Bone[] Bones { get; } = (Bone[])Rest.Clone(); public Bone[] Before { get; } = (Bone[])Rest.Clone();
    public (Vector3 At, float Turn) Place { get; private set; } public (Vector3 At, float Turn) PlaceBefore { get; private set; }
    private readonly float _own = seed * .618034f % 1; private bool _started; private int _tick = seed * 531; private HoundPose _now = HoundPose.Stand; private float _speed, _turn, _phase, _go, _look, _peer, _fore, _hind, _wag, _jolt; private Vector3 _hit;
    private static float Soft(float a, float b, float x) => Grain.Smooth(a, b, x);
    public void Jolt(Vector3 way) => (_jolt, _hit) = (1, way);
    /// <summary>How frightened its eyes are, from 0 to 1.</summary>
    public float Dread => _now.Dread;

    public void Tick(in HoundIntent it, Func<Vector3, Vector3> floor)
    {
        _tick++; Bones.CopyTo(Before.AsSpan()); PlaceBefore = Place; bool jumped = !_started || Vector3.Distance(it.Feet, Place.At) > 1.5f; var moved = jumped ? default : it.Feet - Place.At; float turned = jumped ? 0 : it.Yaw - Place.Turn; turned -= Round(turned / Tau) * Tau; Place = (it.Feet, it.Yaw); if (jumped) PlaceBefore = Place;
        if (it.Dead && it.Since > 90 && !jumped && _jolt < .01f) return;
        float time = _tick / 60f, pace = new Vector2(moved.X, moved.Z).Length() * 60; _speed += (pace - _speed) * (jumped ? 1 : .15f); _turn += (Math.Clamp(turned * 60, -4, 4) - _turn) * .12f; _jolt *= .9f; _go += ((pace > .08f && !it.Dead ? 1 : 0) - _go) * .14f;
        string? act = it.Dead ? "dead" : it.Doing; bool rests = act is "sit" or "lie" or "sleep" or "howl" or "dead"; float still = 1 - _go; var want = HoundPose.Of(rests && _go > .5f ? null : act, it.Since / 60f, _own);
        // ---- Alive while it does nothing: it looks around, its ears turn, it shifts its weight
        if (act is null or "sit" or "lie" or "listen")
        {
            float Wander(float every, int salt) { float x = time / every + _own * 17; int i = (int)x; float A(int n) => Grain.At(new(n * 1.37f + salt, _own * 91, salt * 2.3f)) * 2 - 1; return float.Lerp(A(i), A(i + 1), Soft(0, .22f, x - i)); }
            want.Look += Wander(2.6f, 1) * .9f * still; want.Nose += Wander(3.4f, 2) * .22f * still; want.Ears += Math.Max(0, Wander(1.3f, 3)) * .5f; want.Loin += Wander(4.1f, 4) * .02f * still; if (it.Fond > 0) { want.Wag += it.Fond * .8f; want.Pant += it.Fond * .4f; want.Ears += .25f * it.Fond; }
        }
        // ---- Eyes on what it watches
        float peer = 0, up = 0; if (it.Watch is { } what && act is not ("sleep" or "eat" or "sniff" or "dig" or "dead" or "howl")) { var way = what - it.Feet - new Vector3(0, .8f + want.Heart, 0); float side = Atan2(way.X, -way.Z) - it.Yaw; side -= Round(side / Tau) * Tau; if (Abs(side) < 2.2f) { peer = Math.Clamp(side, -1.35f, 1.35f); up = Math.Clamp(Atan2(way.Y, new Vector2(way.X, way.Z).Length()), -.7f, .8f); want.Look *= .15f; } }
        _look += (peer - _look) * .10f; _peer += (up - _peer) * .10f; want.Look += _look; want.Nose += _peer * .8f;
        // ---- Gaits
        float run = Soft(4.6f, 6.0f, _speed), trot = Soft(1.1f, 1.8f, _speed) * (1 - run), walk = 1 - run - trot; float stride = walk * (.45f + .35f * Math.Min(1.3f, _speed)) + trot * (.62f + .20f * _speed) + run * (1.0f + .17f * _speed), duty = walk * .64f + trot * .48f + run * .30f; _phase = (_phase + pace / 60 / stride + Abs(_turn) * .0035f * still) % 1; float go = Math.Max(_go, Math.Min(.5f, Abs(_turn) * .25f)) * (rests && _go < .5f ? 0 : 1);
        float two = Sin(Tau * 2 * _phase), one = Sin(Tau * _phase); want.Heart += _go * (trot * .012f * two + walk * .006f * two + run * .035f * one - trot * .015f - run * .04f); want.Rise += _go * run * .16f * Cos(Tau * _phase); want.Loin += _go * run * -.24f * Cos(Tau * _phase + .5f); want.Rump += _go * run * -.30f * Cos(Tau * _phase + .9f); want.Neck -= _go * (.22f * trot + .52f * run) + run * _go * .10f * Cos(Tau * _phase); want.Nose += _go * (.05f * two * walk - .02f); want.Ears += _go * run * .7f; want.Tail -= run * _go * .35f; want.Pant += _go * (trot * .5f + run);
        float rate = it.Dead ? .10f : act is "bark" or "bite" or "snap" ? .4f : act == "sleep" ? .05f : .11f; _now = jumped ? want : HoundPose.Mix(_now, want, rate); if (jumped) { _look = peer; _started = true; }
        var p = _now; float breath = Sin(time * (p.Pant > .3f ? 14 : act == "sleep" ? 1.5f : 2.6f) + _own * 6); p.Jaw += Math.Min(1, p.Pant) * (.17f + .04f * breath); if (p.Shake > .01f) { p.Heart += p.Shake * .003f * Sin(time * 61); p.Look += p.Shake * .02f * Sin(time * 53); }
        float blink = (time + _own * 5) % 3.7f; p.Shut = Math.Clamp(Math.Max(p.Shut, blink < .16f ? Sin(blink / .16f * PI) : 0), 0, 1); _wag += .10f + .28f * Math.Min(1, p.Wag);
        // ---- The ground
        var ahead = new Vector3(Sin(it.Yaw), 0, -Cos(it.Yaw)); var right = new Vector3(-ahead.Z, 0, ahead.X); float ground = it.Feet.Y; float Rise(Vector3 at) { float y = floor(at).Y - ground; return Abs(y) > .5f ? 0 : y; } if (jumped || _tick % 2 == seed % 2) { float a = Rise(it.Feet + ahead * .27f), b = Rise(it.Feet - ahead * .30f); _fore = jumped ? a : _fore + (a - _fore) * .3f; _hind = jumped ? b : _hind + (b - _hind) * .3f; }
        Solve(p, time, go, duty, stride, walk, trot, run, breath, right);
        if (jumped) Bones.CopyTo(Before.AsSpan());
    }

    private static Vector3 Way(float yaw, float up) { var (s, c) = SinCos(yaw); var (h, f) = SinCos(up); return new(s * f, h, -c * f); }
    private static Vector3 Right(float yaw) => new(Cos(yaw), 0, Sin(yaw));
    private static Vector3 Knee(Vector3 from, Vector3 to, float one, float two, Vector3 pole)
    {
        var way = to - from; float far = Math.Clamp(way.Length(), Abs(one - two) + .002f, one + two - .0005f); way = Vector3.Normalize(way); float a = (one * one - two * two + far * far) / (2 * far), h = Sqrt(Max(0, one * one - a * a)); pole -= way * Vector3.Dot(pole, way); return from + way * a + (pole.LengthSquared() < 1e-8f ? default : Vector3.Normalize(pole)) * h;
    }
    private static readonly float[] Sixth = [.75f, .25f, .5f, 0], Pairs = [.5f, 0, 0, .5f], Leaps = [.50f, .62f, 0, .12f];

    private void Solve(in HoundPose p, float time, float go, float duty, float stride, float walk, float trot, float run, float breath, Vector3 right)
    {
        // Dead dogs lie on their side: the whole body turns over at the end.
        var roll = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, p.Roll * 1.45f); var low = new Vector3(p.Roll * -.12f, p.Roll * -.0f, 0); void Put(int i, Vector3 at, Quaternion turn, Vector3 size) => Bones[i] = Bones[i] with { Translation = Vector3.Transform(at, roll) + low, Rotation = Quaternion.Normalize(roll * turn), Scale = size };
        void Set(int i, (Vector3 At, Quaternion Turn) f, float sx = 1, float sy = 1) => Put(i, f.At, f.Turn, new(sx, sy, sx));
        float slope = Atan2(_fore - _hind, .57f) * (1 - p.Hang), sway = go * walk * .035f * Sin(Tau * _phase), bend = Math.Clamp(_turn * .10f, -.35f, .35f), curl = p.Curl; float high = p.Roll > .01f ? float.Lerp(.56f, .56f - .43f + .43f, p.Roll) : .56f; float drop = p.Roll > 0 ? float.Lerp(p.Heart, -.45f, p.Roll) : p.Heart;
        var heart = new Vector3(sway * .4f + curl * -.10f, high + (p.Roll > .5f ? -.45f : drop) + _fore * .55f + _hind * .45f, -.10f - p.Ahead); if (_jolt > .01f) heart.Y -= .05f * _jolt;
        // The way of the chest runs up and right by its angles, the back runs the other way.
        float chest = .1808f + p.Rise + slope, chestYaw = bend + curl * .55f, back = -.0749f + p.Loin + slope, backYaw = -bend + curl * -.75f, rump = -.0370f + p.Rump + slope, rumpYaw = backYaw - bend + curl * -.75f;
        var withers = heart + Way(chestYaw, chest) * Vector3.Distance(Heart, Withers); var middle = heart - Way(backYaw, back) * Vector3.Distance(Heart, Middle); var root = middle - Way(rumpYaw, rump) * Vector3.Distance(Middle, Root); float full = 1 + .022f * breath;
        var chestAt = Frame(heart, withers, Right(chestYaw)); var hipAt = Frame(middle, root, Right(rumpYaw)); Set(Chest, chestAt, full); Set(Loin, Frame(middle, heart, Right(backYaw)), 1 + .012f * breath); Set(Pelvis, hipAt);
        // ---- Neck and head share a look
        float neckYaw = chestYaw + p.Look * .45f + curl * 1.05f, headYaw = neckYaw + p.Look * .55f + curl * .75f; var nape = withers + Way(neckYaw, p.Neck + slope * .3f + p.Rise * .35f) * Vector3.Distance(Withers, Nape); Set(Neck, Frame(withers, nape, Right(neckYaw)));
        // The skull was built with its line to the snout a little down.
        var nose = Way(headYaw, p.Nose - .0713f); var face = Quaternion.CreateFromAxisAngle(nose, p.Tilt); var skull = Frame(nape, nape + nose, Vector3.Transform(Right(headYaw), face)); Put(Skull, skull.At, skull.Turn, _head); var bind = Bind[Skull]; var turn = Quaternion.Normalize(skull.Turn * Quaternion.Conjugate(bind.Turn)); Vector3 On(Vector3 at) => nape + Vector3.Transform(Vector3.Transform(at - bind.At, Quaternion.Conjugate(bind.Turn)) * _head, skull.Turn);
        var side = Vector3.Transform(Vector3.UnitX, turn); var open = Quaternion.CreateFromAxisAngle(side, -p.Jaw); Put(Jaw, On(Hinge), Quaternion.Normalize(open * turn * Bind[Jaw].Turn), _head);
        for (int s = 0; s < 2; s++)
        {
            float flick = Max(0, Sin(time * 1.7f + s * 2.6f + _own * 20) - .93f) * 6, laid = Math.Clamp(p.Ears, -.4f, 1.2f); var q = Quaternion.CreateFromYawPitchRoll((s == 0 ? 1 : -1) * (laid * .55f + flick * .3f), laid * 1.05f, (s == 0 ? 1 : -1) * (.10f + laid * .25f)); Put(Ear + s, On(Side(EarAt, s)), Quaternion.Normalize(turn * q), new(_ears));
            Put(Lid + s, On(Side(EyeAt, s)), Quaternion.Normalize(turn * Quaternion.CreateFromAxisAngle(Vector3.UnitX, .72f - p.Shut * 1.72f)), new(_head.X, _head.Z, _head.Y));
        }
        // ---- The tail is a chain that bends over the back, hangs or hides
        var at = root; float tailUp = p.Tail < 0 ? float.Lerp(-1.15f, -1.75f, -p.Tail) : float.Lerp(-1.15f, .55f, p.Tail), curlUp = p.Tail < 0 ? -p.Tail * -.42f : p.Tail * p.Tail * .52f - (1 - p.Tail) * -.12f, tailYaw = rumpYaw + curl * -.35f; for (int k = 0; k < TailCount; k++)
        {
            float swing = p.Wag * .55f * Sin(_wag - k * .55f) * (.5f + k * .2f) + curl * -.42f * k, u = tailUp + curlUp * k; var way = -Way(tailYaw - swing, -u); var next = at + way * TailPiece; Set(Tail + k, Frame(at, next, Right(tailYaw - swing))); at = next;
        }
        // ---- Legs
        for (int l = 0; l < 4; l++)
        {
            bool fore = l < 2; int s = l % 2; float outward = s == 0 ? -1 : 1; var j = Joints[l / 2]; var hub = fore ? chestAt : hipAt; var home = Bind[fore ? Chest : Pelvis]; var from = hub.At + Vector3.Transform(Vector3.Transform(Side(j[0], s) - home.At, Quaternion.Conjugate(home.Turn)), hub.Turn);
            float when = (_phase + walk * Sixth[l] + trot * Pairs[l] + run * Leaps[l]) % 1, swing = 0, step; if (when < duty) step = .5f - when / duty; else { float u = (when - duty) / (1 - duty); step = -.5f + u * u * (3 - 2 * u); swing = Sin(PI * u); } float reach = step * stride * duty * go; swing *= go;
            float flat = fore ? p.ForeFlat : p.HindFlat, along = fore ? p.Fore : p.Hind; var paw = Side(j[3], s) + new Vector3(outward * p.Apart, 0, -along - reach); paw.X *= 1 - .45f * go * (trot * .6f + run); paw.Y += swing * (.05f * walk + .085f * trot + .13f * run) + (fore ? _fore : _hind); if (curl > .01f) { var pivot = heart with { Y = 0 }; var turned = Quaternion.CreateFromAxisAngle(Vector3.UnitY, fore ? curl * -.55f : curl * 1.1f); paw = pivot + Vector3.Transform(paw - pivot, turned); }
            if (p.Roll > .01f) { var lies = from + new Vector3(0, -.40f, fore ? -.12f : .06f) + new Vector3(0, .02f * l, -.03f * l); paw = Vector3.Lerp(paw, lies, p.Roll); }
            if (p.Hang > .01f)
            {
                // Legs hang half drawn up, and every few seconds they run in the air, the hind ones harder.
                float kick = Grain.Smooth(.15f, .7f, Sin(time * 1.35f + _own * 9)) * (fore ? .6f : 1), beat = time * 15 + Sixth[l] * Tau; var hangs = from + (fore ? Way(chestYaw, 0) : -Way(rumpYaw, 0)) * (.03f + .11f * kick * Sin(beat)) + new Vector3(outward * .015f, -(fore ? .37f : .35f) + .09f * kick * Cos(beat), 0); paw = Vector3.Lerp(paw, hangs, p.Hang);
            }
            // The hock and the wrist fold while the paw is in the air, and lie down with a dog that rests.
            var bone = Side(j[2] - j[3], s); float fold = fore ? swing * (.75f + .75f * run) * (step < 0 ? 1 : .55f) - reach * .55f * (1 - swing) : swing * .55f - reach * .9f; fold = fore ? fold + flat * 1.45f : fold * .8f + flat * 1.22f; var tip = Quaternion.CreateFromAxisAngle(Right(fore ? chestYaw : rumpYaw), fore ? fold : fold);
            var wrist = paw + Vector3.Transform(bone, tip); var pole = fore ? Way(chestYaw, 0) * -1 + new Vector3(outward * .15f, -.2f, 0) : Way(rumpYaw, .25f) + new Vector3(outward * (.12f + .5f * flat), 0, 0); float one = Vector3.Distance(j[0], j[1]), two = Vector3.Distance(j[1], j[2]); var knee = Knee(from, wrist, one, two, pole);
            float up = Vector3.Distance(knee, wrist) / two; int b = Leg + l * 4; var x = Right(fore ? chestYaw : rumpYaw); Set(b, Frame(from, knee, x)); Set(b + 1, Frame(knee, wrist, x), 1, up); Set(b + 2, Frame(wrist, paw, x));
            var toes = Vector3.Transform(Side(j[4] - j[3], s), Quaternion.CreateFromAxisAngle(x, fore ? -swing * .9f : -swing * .7f + Max(0, -reach) * -.6f)); toes = Vector3.Transform(toes, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -(fore ? chestYaw : rumpYaw))); Set(b + 3, Frame(paw, paw + toes, x));
        }
    }
}
