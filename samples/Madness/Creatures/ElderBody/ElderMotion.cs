using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Elderly;

namespace MantisProject;

/// <summary>What an Old One is about in a tick, as far as its body shows it.</summary>
/// <param name="Turned">How the body stands: the way of side 0, in radians clockwise from north. It has no front, so it seldom turns.</param>
/// <param name="Doing">An act, a move of a fight or null, and the ticks since it began.</param>
/// <param name="Phase">In a fight "windup", "strike", "recover" or "none", and how much of it is over.</param>
/// <param name="Target">What the arms are after, in the world.</param>
/// <param name="Watch">What some of the eyes follow, in the world.</param>
internal readonly record struct ElderIntent(Vector3 Feet, float Turned, string? Doing, int Since, string Phase, float Share, Vector3? Target, Vector3? Watch, bool Angry, bool Dead);

/// <summary>
/// Moves the body of one Old One. It glides on five paddles that step in a wave, leans into its way, watches with each eye by itself and never
/// comes to rest all over. Nothing here reaches the rules.
/// </summary>
internal sealed class ElderMotion(int seed)
{
    private readonly ElderPose _want = new(), _now = new(), _from = new();
    public Bone[] Bones { get; } = new Bone[Elderly.Bones]; public Bone[] Before { get; } = new Bone[Elderly.Bones];
    public (Vector3 At, float Turn) Place { get; private set; } public (Vector3 At, float Turn) PlaceBefore { get; private set; }
    /// <summary>It died on the ground, while it crawled, so it does not fall any more. It only lets go.</summary>
    public bool Laid { get; private set; }
    private bool _started; private string? _was; private float _fade = 1, _fadeFor = 1, _run, _hit; private Vector3 _speed, _shove, _fall, _drag; private float _pulls, _pulling; private int _tick = seed * 977;
    private readonly (Vector3 At, Vector3 From, Vector3 To, float Step)[] _feet = new (Vector3, Vector3, Vector3, float)[Sides], _hands = new (Vector3, Vector3, Vector3, float)[Sides];
    private readonly Vector3[] _gaze = new Vector3[Sides], _idea = new Vector3[Sides]; private readonly int[] _until = new int[Sides]; private readonly float[] _lids = [.8f, .8f, .8f, .8f, .8f];
    /// <summary>What is left of each arm and eye, for wounds that show.</summary>
    public float[] ArmLeft { get; } = [1, 1, 1, 1, 1]; public float[] EyeLeft { get; } = [1, 1, 1, 1, 1];
    public float Head { get; set; } = 1;
    /// <summary>How angry its eyes glow, from 0 to 1.</summary>
    public float Glow { get; private set; }

    /// <summary>What has changed about the body on the table, see <see cref="ElderActs.Stray"/>.</summary>
    public int Stray { get; set; } private int _stray;
    /// <summary>How high the table is that it lies on, in metres.</summary>
    public float Bench { get; set; } = 1;

    /// <summary>A blow or a bullet pushed it.</summary>
    public void Shove(Vector3 way, float much) { _shove += way * much; _hit = 1; _fall = way; }

    private float Dice(int salt) { uint h = (uint)(_tick * 374761393 + salt * 668265263 + seed * 1440662683); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }
    private Vector3 In(Vector3 world) => Vector3.Transform(world - Place.At, Quaternion.CreateFromAxisAngle(Vector3.UnitY, Place.Turn));
    private Vector3 Outside(Vector3 local) => Vector3.Transform(local, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -Place.Turn)) + Place.At;
    private static float Soft(float t) => Grain.Smooth(0, 1, t);

    public void Tick(in ElderIntent it, Func<Vector3, Vector3> floor)
    {
        _tick++; Bones.CopyTo(Before.AsSpan()); PlaceBefore = Place; bool jumped = !_started || Vector3.Distance(it.Feet, Place.At) > 1.5f; var moved = jumped ? default : (it.Feet - Place.At) * 60; Place = (it.Feet, it.Turned); if (jumped) PlaceBefore = Place;
        // A body that lies still costs nothing.
        if (Stray != _stray) { _stray = Stray; jumped = true; }
        if (!jumped && moved == default && _fade >= 1 && _hit < .01f && it.Since > (it.Dead ? 300 : 90) && (it.Dead || it.Doing is "frozen" or "lying" or "cut" or "headless")) return;
        _speed = jumped ? default : Vector3.Lerp(_speed, moved, .12f); _shove *= .90f; _hit *= .93f; Glow += ((it.Angry ? 1 : 0) - Glow) * .04f; float time = _tick / 60f; var speed = Vector3.TransformNormal(_speed, Matrix4x4.CreateRotationY(Place.Turn)); float flat = Sqrt(speed.X * speed.X + speed.Z * speed.Z);
        bool flies = it.Doing == "fly" || it.Doing == "drop" && it.Phase is not ("windup" or "recover"), crawls = it.Doing == "crawl" && !it.Dead, rises = it.Doing == "rise", lies = rises || crawls || it.Dead || it.Doing is "dead" or "headless" or "cut" or "lying" or "frozen"; _run += ((flat > 2.9f && !flies && !lies ? Grain.Smooth(2.7f, 4.2f, flat) : 0) - _run) * .08f;
        // ---- What the act asks for
        _want.Calm(time + seed * 13.7f); if (!lies) { if (!flies) Walk(speed, flat); Arms(speed, flat); Gaze(it, jumped); } else if (rises || crawls) Gaze(it, jumped); string? act = it.Phase != "none" ? it.Doing + "." + it.Phase : it.Dead ? "dead" : it.Doing; float t = it.Since / 60f; if (!it.Dead) Laid = false; else if (_was == "crawl") Laid = true; if (Laid) t += 6; ElderActs.Play(_want, it.Dead ? "dead" : it.Doing, it.Phase, it.Share, t, time + seed * 5.1f, it.Target is { } target ? In(target) : null, speed, Laid ? _drag : Vector3.TransformNormal(_fall, Matrix4x4.CreateRotationY(Place.Turn)), Bench);
        if (crawls)
        {
            // The pulls follow the way over the snow, so that no hand slides.
            if (it.Since < 2 || _drag == default) _drag = flat > .1f ? new Vector3(speed.X, 0, speed.Z) / flat : -Vector3.UnitZ; if (flat > .15f) { var on = Vector3.Lerp(_drag, new Vector3(speed.X, 0, speed.Z) / flat, .06f); if (on.LengthSquared() > 1e-4f) _drag = Vector3.Normalize(on); } _pulls += flat / 60 / .55f; _pulling += ((flat > .12f ? 1 : 0) - _pulling) * .06f; ElderActs.Crawl(_want, _drag, _pulls, _pulling, time + seed * 5.1f);
        }
        if (it.Doing == "cut" && Stray > 0) ElderActs.Stray(_want, Stray, it.Watch is { } seen ? In(seen) : null, Bench);
        // ---- Paddles stay where they stand
        if (!lies && !flies) Step(_feet, floor, jumped, .98f, .17f, flat, speed, 0); if (_run > .05f && !lies) Step(_hands, floor, jumped, 1.10f, .34f, flat, speed, 2); else for (int s = 0; s < Sides; s++) _hands[s] = (Outside(Out(Way(s)) * 1.1f), default, default, 0);
        if (!lies && !flies && it.Doing is not "asleep") for (int s = 0; s < Sides; s++) { var foot = In(_feet[s].At); float swing = _feet[s].Step > 0 ? Sin(PI * _feet[s].Step) : 0; _want.Feet[s] = new(foot, Vector3.UnitY, swing * (.07f + .06f * Math.Min(1, flat / 3))); }
        if (_run > .05f && it.Phase == "none" && !lies && !flies) for (int s = 0; s < Sides; s++) { var hand = In(_hands[s].At) + new Vector3(0, .30f + .35f * Sin(PI * _hands[s].Step), 0); var run = new Limb(hand, Out(Way(s)) * .12f + new Vector3(0, .30f, 0), .75f, -.25f, 1.05f, .2f); _want.Arms[s] = Limb.Lerp(_want.Arms[s], run, _run); }
        // ---- A blow shakes all of it
        if (!lies) { var push = Vector3.TransformNormal(_shove, Matrix4x4.CreateRotationY(Place.Turn)); _want.Lean = Quaternion.Normalize(Tilt(push * .35f) * _want.Lean); _want.Bend += new Vector2(-push.Z, push.X) * -.5f; _want.Points -= _hit * 1.4f; for (int s = 0; s < Sides; s++) { _want.Lids[s] *= 1 - .8f * _hit; _want.Arms[s] = _want.Arms[s] with { Curl = _want.Arms[s].Curl + .9f * _hit }; } }
        _want.Head = Head; for (int s = 0; s < Sides; s++) { _want.ArmLeft[s] = ArmLeft[s]; _want.EyeLeft[s] = EyeLeft[s]; if (EyeLeft[s] < .5f) _want.Lids[s] = .1f; }
        // ---- From one act to the next without a jump
        if (act != _was) { _from.Copy(_now); (_fade, _fadeFor, _was) = (0, (Laid ? 1.8f : ElderActs.Fade(it.Doing, it.Phase, it.Dead)) * 60, act); } if (jumped) _fade = 1; _fade = Math.Min(1, _fade + 1 / Math.Max(1, _fadeFor)); if (_fade < 1) { _from.Time = _want.Time; _now.Mix(_from, _want, Soft(_fade)); } else _now.Copy(_want);
        _now.Ground = flies || it.Doing is "climb" or "lying" or "frozen" ? float.NegativeInfinity : 0; _now.Board = rises || it.Doing == "cut" ? Bench : 0;
        if (!_started) { ElderSkin.Rest.CopyTo(Bones, 0); _started = true; } _now.Solve(Bones); if (jumped) Bones.CopyTo(Before.AsSpan());
    }

    /// <summary>It stands somewhere else than its rules thought, such as beside the table that it lay on. Nobody sees a difference.</summary>
    public void Rebase(Vector3 feet)
    {
        var by = In(feet); _now.Move(-by); _from.Move(-by); Place = (feet, Place.Turn); PlaceBefore = Place; for (int s = 0; s < Sides; s++) _feet[s] = (Outside(_now.Feet[s].At), default, default, 0); _speed = default; _now.Solve(Bones); Bones.CopyTo(Before.AsSpan());
    }
    /// <summary>Which point of the resting barrel is at a place in the world: the angle around it from 0 to 1 as the skin counts it, and the height in metres above its lower end.</summary>
    public Vector2 Rest(Vector3 at) { var p = Vector3.Transform(In(at) - new Vector3(0, Low, 0) - _now.Shift, Quaternion.Conjugate(_now.Lean)); float u = -Atan2(p.X, -p.Z) / Tau; return new(u - Floor(u), Math.Clamp(p.Y, .12f, High - Low - .12f)); }

    /// <summary>The turn that leans the Y axis toward a direction, by its length in radians.</summary>
    public static Quaternion Tilt(Vector3 way) { float a = Sqrt(way.X * way.X + way.Z * way.Z); return a < 1e-5f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(new(way.Z / a, 0, -way.X / a), a); }

    private void Walk(Vector3 speed, float flat)
    {
        // It leans into its way and trails its top, like something carried by water. On its arms it goes almost flat.
        var way = flat > .01f ? new Vector3(speed.X, 0, speed.Z) / flat : default; _want.Lean = Quaternion.Normalize(Tilt(way * (Math.Min(flat, 3) * .055f + .72f * _run)) * _want.Lean); _want.Bend += new Vector2(way.Z, -way.X) * (.05f * Math.Min(flat, 3) - .45f * _run); _want.Shift += new Vector3(0, -.05f * Math.Min(1, flat) - .02f * _run, 0) - way * .30f * _run; _want.Depth = 1 + flat * .4f; _want.Breath = _tick / 60f * (.21f + .1f * _run) % 1; _want.Stand();
    }
    private void Arms(Vector3 speed, float flat)
    {
        var trail = new Vector3(speed.X, 0, speed.Z) * -.05f; trail = trail.Length() > .14f ? Vector3.Normalize(trail) * .14f : trail; for (int s = 0; s < Sides; s++) { var a = _want.Arms[s]; _want.Arms[s] = a with { Wrist = _want.Shoulder(s) + (a.Wrist - _want.Shoulder(s)) + trail, Bow = a.Bow + trail * .5f, Splay = a.Splay - .1f * Math.Min(1, flat) }; }
    }

    private void Gaze(in ElderIntent it, bool jumped)
    {
        // The two nearest eyes watch what matters. The others look around by themselves, each at its own time.
        var watch = it.Watch is { } w ? In(w) : (Vector3?)null; for (int s = 0; s < Sides; s++)
        {
            var from = Out(Way(s)) * .36f + new Vector3(0, 2.48f, 0); bool near = watch is { } at && Vector3.Dot(Vector3.Normalize(at - from), Out(Way(s))) > (it.Angry ? -.35f : .30f);
            if (_tick >= _until[s]) { _until[s] = _tick + 25 + (int)(130 * Dice(s)); float turn = Way(s) + 1.5f * (Dice(s + 9) - .5f), high = .55f * (Dice(s + 20) - .62f); _idea[s] = Vector3.Normalize(Out(turn) + new Vector3(0, high, 0)); }
            var goal = near ? Vector3.Normalize(watch!.Value - from) : _idea[s]; _gaze[s] = jumped ? goal : Vector3.Normalize(Vector3.Lerp(_gaze[s], goal, near ? .16f : .22f) + new Vector3(0, 1e-5f, 0)); _want.Gaze[s] = _gaze[s]; _want.Stalk[s] = near ? .80f : .42f;
            float open = near ? .80f : .58f; if (Dice(s + 40) < .004f) _lids[s] = 0; _lids[s] += (open - _lids[s]) * .14f; _want.Lids[s] = _lids[s];
        }
        if (it.Angry) _want.Points += .75f;
    }

    // Each paddle has a home that goes along with the body. Whoever is farthest from home steps next, and its neighbours wait.
    private void Step((Vector3 At, Vector3 From, Vector3 To, float Step)[] feet, Func<Vector3, Vector3> floor, bool jumped, float wide, float slack, float flat, Vector3 speed, int salt)
    {
        float quick = 1 / (60 * float.Lerp(.42f, .17f, Math.Min(1, flat / 4))); var ahead = _speed * (.17f + .5f / 60 / quick / 6); ahead.Y = 0; if (salt == 2) ahead *= 1.5f;
        for (int s = 0; s < Sides; s++)
        {
            var home = Outside(Out(Way(s)) * wide) ; ref var foot = ref feet[s]; if (jumped || foot.At == default || Vector3.Distance(foot.At, home) > 2.6f) { foot = (floor(home), default, default, 0); continue; }
            if (foot.Step > 0) { foot.Step += quick; if (foot.Step >= 1) { foot.At = foot.To; foot.Step = 0; } else { foot.To = Vector3.Lerp(foot.To, floor(home + ahead), .12f); foot.At = Vector3.Lerp(foot.From, foot.To, Soft(foot.Step)); } continue; }
            float off = Vector2.Distance(new(foot.At.X, foot.At.Z), new(home.X, home.Z)); if (off < slack * (1 + .5f * Math.Min(1, flat / 4)) * (flat < .1f ? .7f : 1)) continue; if (feet[(s + 1) % Sides].Step > 0 || feet[(s + 4) % Sides].Step > 0) if (off < slack * 2.6f) continue; int busy = 0; foreach (var f in feet) if (f.Step > 0) busy++; if (busy >= 2 && off < slack * 3) continue;
            foot = (foot.At, foot.At, floor(home + ahead), quick);
        }
    }
}
