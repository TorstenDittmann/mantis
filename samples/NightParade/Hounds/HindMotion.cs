using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.HindBody;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>What the hind means to do. All shares are from 0 to 1.</summary>
/// <param name="Graze">Her mouth is in the grass.</param>
/// <param name="Alert">She has seen something: the neck is high, the ears stand forward and nothing moves.</param>
/// <param name="Skid">She slides: the forelegs are stemmed against it, and she sits on her haunches.</param>
/// <param name="Flight">The white hair of the mirror spreads, and the tail stands up.</param>
internal readonly record struct HindIntent(Vector3 Feet, float Yaw, float Graze, float Alert, float Flight, Vector3? Watch, float Skid = 0);

/// <summary>Moves the bones of the hind, one tick after the other.</summary>
internal sealed class HindMotion
{
    public readonly Bone[] Before = [.. HindBody.Frame.Rest], Bones = [.. HindBody.Frame.Rest];
    public (Vector3 At, float Turn) Place { get; private set; }
    public (Vector3 At, float Turn) PlaceBefore { get; private set; }
    /// <summary>The hooves that came down in this tick.</summary>
    public List<(Vector3 At, bool Right)> Landed { get; } = [];

    private struct Hoof { public Vector3 Down, From, At; public float Step; public bool Air; }
    private readonly Hoof[] _hooves = new Hoof[4]; private readonly float[] _ears = new float[2];
    /// <summary>How far down her mouth is, from 0 to 1, in this tick and in the one before.</summary>
    public float Grazed => _graze; public float GrazedBefore { get; private set; }
    private bool _started; private int _tick; private float _speed, _phase, _go, _graze, _alert, _flight, _look, _up, _stamp, _skid;
    private static readonly float[] Walks = [.75f, .25f, .5f, 0], Bounds = [.42f, .50f, 0, .07f];
    private static float Turned(float a) => a - Round(a / Tau) * Tau;
    private static Vector3 Way(float yaw, float up) { var (s, c) = SinCos(yaw); var (h, f) = SinCos(up); return new(s * f, h, -c * f); }
    private static Vector3 Right(float yaw) => new(Cos(yaw), 0, Sin(yaw));
    private static float Up(Vector3 a, Vector3 b) => Atan2(b.Y - a.Y, a.Z - b.Z);
    private static readonly float NeckUp = Up(Withers, Bend), ThroatUp = Up(Bend, Nape), SkullUp = Up(Nape, Snout), ChestUp = Up(Heart, Withers), BackUp = Up(Middle, Heart), RumpUp = Up(Root, Middle);

    public void Tick(HindIntent it, Func<Vector3, Vector3> floor)
    {
        _tick++; GrazedBefore = _graze; Landed.Clear(); Bones.CopyTo(Before.AsSpan()); PlaceBefore = Place; bool jumped = !_started || Vector3.Distance(it.Feet, Place.At) > 1.5f; _started = true;
        var moved = jumped ? default : it.Feet - Place.At; Place = (it.Feet, it.Yaw); if (jumped) PlaceBefore = Place;
        float time = _tick / 60f, pace = new Vector2(moved.X, moved.Z).Length() * 60; void To(ref float x, float want, float share) => x = jumped ? want : x + (want - x) * share;
        To(ref _skid, it.Skid, .22f); if (it.Skid > .1f) pace = 0;
        To(ref _speed, pace, .15f); To(ref _go, pace > .08f ? 1 : 0, .12f); To(ref _graze, it.Graze * (1 - _go * .8f), it.Alert > .5f ? .16f : .035f); To(ref _alert, it.Alert, .12f); To(ref _flight, it.Flight, .14f);
        float look = 0, up = 0; if (it.Watch is { } what) { var way = what - it.Feet - new Vector3(0, 1.15f, 0); look = Math.Clamp(Turned(Atan2(way.X, -way.Z) - it.Yaw), -2.3f, 2.3f); up = Math.Clamp(Atan2(way.Y, new Vector2(way.X, way.Z).Length()), -.4f, .5f); }
        To(ref _look, look, .085f); To(ref _up, up, .10f);

        // ---- Hooves: a slow walk in four beats, or bounds in which all four leave the ground
        float run = Smooth(2.4f, 3.6f, _speed), stride = float.Lerp(.55f + .42f * Min(1.6f, _speed), 1.15f + .25f * _speed, run), duty = Min(float.Lerp(.66f, .26f, run), float.Lerp(1, .50f / stride, run)), beat = pace / 60 / stride; _phase = (_phase + beat) % 1;
        // One foreleg is lifted now and then while she looks, and comes down hard: that is how deer ask who you are.
        float turn_ = time % 5.2f; _stamp = _alert > .8f && _go < .1f ? turn_ < 1.1f ? Smooth(0, .8f, turn_) : turn_ < 1.2f ? 1 - (turn_ - 1.1f) * 10 : 0 : _stamp * .8f;
        for (int l = 0; l < 4; l++)
        {
            bool fore = l < 2; ref var hoof = ref _hooves[l]; float side = l % 2 == 0 ? -1 : 1; var j = Joints[l / 2][3];
            Vector3 Home(Vector3 feet) => feet + Right(it.Yaw) * (side * (j.X * (1 - .35f * _go) + (fore ? .05f * _graze : 0))) + Way(it.Yaw, 0) * (-j.Z + (fore ? .10f * _graze * side : 0));
            var home = floor(Home(it.Feet)); if (Abs(home.Y - it.Feet.Y) > .6f) home.Y = it.Feet.Y; if (jumped) { hoof = new() { Down = home, At = home }; continue; }
            if (it.Skid > .1f) { hoof.Air = false; home = floor(Home(it.Feet) + Way(it.Yaw, 0) * ((fore ? .26f : .20f) + (side > 0 ? .07f : 0)) * _skid); if (Abs(home.Y - it.Feet.Y) > .6f) home.Y = it.Feet.Y; hoof.Down = hoof.At = Vector3.Lerp(hoof.At + moved, home, .25f); continue; }
            float when = (_phase + float.Lerp(Walks[l], Bounds[l], run)) % 1, off = new Vector2(hoof.Down.X - home.X, hoof.Down.Z - home.Z).Length(); bool gait = pace > .2f;
            if (!hoof.Air && (gait ? when >= duty && when < duty + (1 - duty) * .5f || off > stride * .6f : off > .07f && !_hooves[l ^ 1].Air && !_hooves[(l + 2) % 4].Air)) { hoof.Air = true; hoof.From = hoof.Down; hoof.Step = 0; }
            if (!hoof.Air) { hoof.At = hoof.Down; continue; }
            float rate = gait ? Max(beat / (1 - duty), .02f) : 1 / 20f; hoof.Step = Min(1, hoof.Step + rate); float rest = (1 - hoof.Step) / rate / 60, half = gait ? stride * duty * .5f / Max(.3f, pace) : 0;
            var to = floor(Home(it.Feet + new Vector3(moved.X, 0, moved.Z) * 60 * (rest + half))); if (Abs(to.Y - it.Feet.Y) > .6f) to.Y = it.Feet.Y; float u = hoof.Step;
            hoof.At = Vector3.Lerp(hoof.From, to, u * u * (3 - 2 * u)) + new Vector3(0, (gait ? float.Lerp(.09f, .24f, run) : .04f) * Sin(PI * Pow(u, .8f)), 0); if (u >= 1) { hoof.Air = false; hoof.Down = hoof.At = to; Landed.Add((to, side > 0)); }
        }
        Solve(time, run, floor); if (jumped) Bones.CopyTo(Before.AsSpan());
    }

    private void Solve(float time, float run, Func<Vector3, Vector3> floor)
    {
        void Put(int i, Vector3 at, Quaternion turn, float sy = 1, float s = 1) => Bones[i] = Bones[i] with { Translation = at, Rotation = Quaternion.Normalize(turn), Scale = new(s, s * sy, s) };
        void Set(int i, (Vector3 At, Quaternion Turn) f, float sy = 1, float s = 1) => Put(i, f.At, f.Turn, sy, s);
        float slope = Atan2(floor(World(new(0, 0, -.28f))).Y - floor(World(new(0, 0, .40f))).Y, .68f), rock = Cos(Tau * (_phase - .10f)), leap = Sin(Tau * _phase), sway = Sin(Tau * _phase) * _go * (1 - run), breath = Sin(time * (1.6f + 5 * run));
        // Grazing she leans on her forelegs, in a bound the whole back is a spring.
        float pitch = slope - .085f * _graze + run * .17f * rock + .26f * _skid, high = -.13f * _skid - .035f * _graze + run * (.09f * leap + .07f) + .006f * Sin(Tau * 2 * _phase) * _go * (1 - run), fold = run * .17f * leap;
        var middle = new Vector3(sway * .012f, Middle.Y + high, Middle.Z); var heart = middle + Way(0, BackUp + pitch) * Vector3.Distance(Middle, Heart); var withers = heart + Way(0, ChestUp + pitch + fold * .3f) * Vector3.Distance(Heart, Withers); var root = middle - Way(0, RumpUp + pitch - fold) * Vector3.Distance(Middle, Root);
        Vector3 Lean(float a) => new(Cos(a), Sin(a), 0); var chest = DogBody.Frame(heart, withers, Lean(sway * .03f)); var hip = DogBody.Frame(middle, root, Lean(-sway * .06f));
        Set(Chest, chest, 1, 1 + .012f * breath); Set(Loin, DogBody.Frame(middle, heart, Vector3.UnitX)); Set(Pelvis, hip);

        // ---- The neck: first the lower half turns, then the upper one, then the head
        float graze = Smooth(0, 1, _graze), bite = _graze * .10f * Sin(time * 5.5f) * (.5f + .5f * Sin(time * .7f)), roam = _graze * .35f * Sin(time * .45f), nod = _go * (1 - run) * .05f * Sin(Tau * 2 * _phase + 1), yaw = _look * (1 - graze) + roam;
        float neck = float.Lerp(NeckUp + .12f * _alert + pitch * .3f + nod - run * .25f, -.98f, graze), throat = float.Lerp(ThroatUp + .10f * _alert + nod - run * .25f, -1.12f, graze), nose = float.Lerp(SkullUp + _up * .7f + .06f * Sin(time * .6f) * (1 - _alert), -1.30f + bite, graze);
        // To look back she lays the neck round in a bow.
        float one = yaw * .30f, two = yaw * .62f, three = yaw; var bend = withers + Way(one, neck) * Vector3.Distance(Withers, Bend); var nape = bend + Way(two, throat) * Vector3.Distance(Bend, Nape); var snout = Way(three, nose);
        // The mouth stays above the ground.
        float under = Local(floor(World(nape + snout * .235f))).Y + .035f - (nape + snout * .235f).Y; if (under > 0) { bend.Y += under * .5f; nape.Y += under; }
        Set(Neck, DogBody.Frame(withers, bend, Right(one)), Vector3.Distance(withers, bend) / Vector3.Distance(Withers, Bend)); Set(Throat, DogBody.Frame(bend, nape, Right(two)), Vector3.Distance(bend, nape) / Vector3.Distance(Bend, Nape));
        var skull = DogBody.Frame(nape, nape + snout, Right(three)); Set(Skull, skull); var turn = Quaternion.Normalize(skull.Turn * Quaternion.Conjugate(Bind[Skull].Turn)); Vector3 On(Vector3 at) => nape + Vector3.Transform(at - Bind[Skull].At, turn);
        float chew = _graze > .5f ? .10f + .08f * Sin(time * 11) : .035f * Max(0, Sin(time * 6.5f)) * (1 - _alert) * Smooth(-.2f, .3f, Sin(time * .5f)); Put(Jaw, On(Hinge), turn * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -chew) * Bind[Jaw].Turn);
        for (int s = 0; s < 2; s++)
        {
            float to = s == 0 ? 1 : -1, wander = Grain.At(new(Floor(time * .8f + s * .37f) * 1.7f, s * 9, 3)) * 2 - 1, flick = Sin(time * 1.3f + s * 2.1f) > .96f ? .5f : 0; float want = float.Lerp(.45f + .75f * wander, -.10f, _alert) + run * .9f + flick; _ears[s] += (want - _ears[s]) * .20f;
            // Outward they stand, and each listens for itself.
            Put(Ear + s, On(DogBody.Side(EarAt, s)), turn * Quaternion.CreateFromYawPitchRoll(to * _ears[s], .25f * run + .10f, to * (.52f + .25f * Max(0, _ears[s]))));
            float blink = (time + 1.3f) % 5.7f, shut = blink < .16f ? Sin(blink / .16f * PI) : 0; var eye = On(DogBody.Side(EyeAt, s)); var hinge = Vector3.Normalize(new Vector3(.42f, 0, to * -1)); Put(Lid + s, eye, turn * Quaternion.CreateFromAxisAngle(hinge * (s == 0 ? 1 : -1), (s == 0 ? -1 : 1) * (1.0f - shut * 1.9f)), 1, .94f + .06f * shut); Put(Eye + s, eye, turn);
        }
        var rump = Quaternion.Normalize(hip.Turn * Quaternion.Conjugate(Bind[Pelvis].Turn)); Put(Tail, hip.At + Vector3.Transform(TailAt - Bind[Pelvis].At, rump), rump * Quaternion.CreateFromYawPitchRoll(0, -1.9f * _flight - .12f * _go, .35f * (1 - _flight) * (Sin(time * 2.1f) > .7f ? Sin(time * 22) : 0)), 1, 1 + .35f * _flight);

        // ---- Legs
        for (int l = 0; l < 4; l++)
        {
            bool fore = l < 2; int s = l % 2; var j = Joints[l / 2]; var hub = fore ? chest : hip; var home = Bind[fore ? Chest : Pelvis]; var from = hub.At + Vector3.Transform(Vector3.Transform(DogBody.Side(j[0], s) - home.At, Quaternion.Conjugate(home.Turn)), hub.Turn);
            var foot = Local(_hooves[l].At); foot.Y += j[3].Y; if (run > 0) foot.Z = float.Lerp(foot.Z, Math.Clamp(foot.Z, j[3].Z - (fore ? .42f : .30f), j[3].Z + (fore ? .30f : .17f)), run); float air = _hooves[l].Air ? Sin(PI * _hooves[l].Step) : 0; if (l == 1 && _stamp > .01f) { foot += new Vector3(0, .17f, -.03f) * _stamp; air = Max(air, _stamp); }
            float reach = Math.Clamp(j[3].Z - foot.Z, -.5f, .5f); from.Z -= reach * (fore ? .20f : .08f);
            var bone = DogBody.Side(j[2] - j[3], s); float tip = fore ? -(air * float.Lerp(.85f, 1.25f, Max(run, _stamp)) + Max(0, -reach) * .35f) : air * .55f + reach * .75f * (1 - air * .4f); var wrist = foot + Vector3.Transform(bone, Quaternion.CreateFromAxisAngle(Vector3.UnitX, fore ? -tip * -1 : -tip * -1));
            // A leg is never longer than it is: a hoof that falls behind is carried along.
            float upper = Vector3.Distance(j[0], j[1]), lower = Vector3.Distance(j[1], j[2]); { var way = wrist - from; float far = way.Length(), most = (upper + lower) * .985f; if (far > most) { var back = way * (1 - most / far); wrist -= back; foot -= back; } } var pole = fore ? new Vector3(s == 0 ? -.12f : .12f, -.2f, 1) : new Vector3(s == 0 ? -.25f : .25f, .25f, -1); var knee = Knee(from, wrist, upper, lower, pole);
            int b = Leg + l * 4; Set(b, DogBody.Frame(from, knee, Vector3.UnitX), Vector3.Distance(from, knee) / upper); Set(b + 1, DogBody.Frame(knee, wrist, Vector3.UnitX), Vector3.Distance(knee, wrist) / lower); Set(b + 2, DogBody.Frame(wrist, foot, Vector3.UnitX), Vector3.Distance(wrist, foot) / Vector3.Distance(j[2], j[3]));
            var toe = Vector3.Transform(DogBody.Side(j[4] - j[3], s), Quaternion.CreateFromAxisAngle(Vector3.UnitX, -air * .9f)); Set(b + 3, DogBody.Frame(foot, foot + toe, Vector3.UnitX));
        }
    }
    internal static Vector3 Knee(Vector3 from, Vector3 to, float one, float two, Vector3 pole)
    {
        var way = to - from; float far = Math.Clamp(way.Length(), Abs(one - two) + .002f, one + two - .0005f); way = Vector3.Normalize(way); float a = (one * one - two * two + far * far) / (2 * far), h = Sqrt(Max(0, one * one - a * a)); pole -= way * Vector3.Dot(pole, way); return from + way * a + Vector3.Normalize(pole) * h;
    }
    private Vector3 Local(Vector3 at) => Vector3.Transform(at - Place.At, Quaternion.CreateFromAxisAngle(Vector3.UnitY, Place.Turn));
    private Vector3 World(Vector3 at) => Vector3.Transform(at, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -Place.Turn)) + Place.At;
    /// <summary>Where a bone is in the world.</summary>
    public Vector3 Point(int bone) => World(Bones[bone].Translation);
}
