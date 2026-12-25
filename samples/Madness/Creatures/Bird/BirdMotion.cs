using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.BirdBody;

namespace MantisProject;

/// <summary>What a penguin is about in a tick, as far as its body shows it. <paramref name="Hark"/> is where the last sound came from, in the world.</summary>
internal readonly record struct BirdIntent(Vector3 Feet, float Yaw, string? Doing, int Since, Vector3? Hark, bool Dead, bool Blind);

/// <summary>Moves one penguin. It waddles, because its legs are short and it has weight: each step throws the whole bird to one side. Nothing here reaches the rules.</summary>
internal sealed class BirdMotion(int seed)
{
    public Bone[] Bones { get; } = [.. Rest]; public Bone[] Before { get; } = [.. Rest];
    public (Vector3 At, float Turn) Place { get; private set; } public (Vector3 At, float Turn) PlaceBefore { get; private set; }
    private readonly Quaternion[] _turn = [.. Enumerable.Repeat(Quaternion.Identity, BirdBody.Bones)], _want = new Quaternion[BirdBody.Bones]; private Vector3 _root, _speed, _jolt; private bool _started; private float _cycle = seed * .37f % 1, _pace, _bill, _lie; private int _tick = seed * 733; private Vector3 _idea = new(0, 0, -1);
    private static float Soft(float a, float b, float t) => Grain.Smooth(a, b, t);
    private float Dice(int salt) { uint h = (uint)(_tick * 374761393 + salt * 668265263 + seed * 1440662683); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }
    /// <summary>Turns about the axes of the bird: X nods up, Y turns to its left, Z tips it to its left.</summary>
    private static Quaternion Q(float x, float y = 0, float z = 0) => Quaternion.CreateFromYawPitchRoll(y, x, z);
    public void Jolt(Vector3 way) => _jolt = way;

    public void Tick(in BirdIntent it, Func<Vector3, Vector3> floor)
    {
        _tick++; Bones.CopyTo(Before.AsSpan()); PlaceBefore = Place; bool jumped = !_started || Vector3.Distance(it.Feet, Place.At) > 1.5f; float spin = jumped ? 0 : it.Yaw - Place.Turn; spin -= Round(spin / Tau) * Tau; var moved = jumped ? default : (it.Feet - Place.At) * 60; Place = (it.Feet, it.Yaw); if (jumped) PlaceBefore = Place;
        if (it.Dead && it.Since > 240 && !jumped) return; float time = _tick / 60f, own = seed * 1.7f; _speed = Vector3.Lerp(_speed, moved, .15f); _jolt *= .92f; float flat = Sqrt(_speed.X * _speed.X + _speed.Z * _speed.Z), goes = flat + Abs(spin) * 60 * .22f; _pace += (goes - _pace) * .12f; string? act = it.Dead ? "dead" : it.Doing;
        float walk = Soft(.05f, .45f, _pace), hurry = Soft(1.1f, 2.6f, _pace); _cycle = (_cycle + _pace / 60 / float.Lerp(.46f, .95f, hurry)) % 1; float beat = Sin(_cycle * Tau), breath = Sin(time * 1.7f + own); Array.Fill(_want, Quaternion.Identity); var root = new Vector3(-.030f * beat * walk, .012f * Abs(Cos(_cycle * Tau)) * walk - .010f, 0); float bill = 0, lie = 0, quick = .16f;
        // ---- The waddle: the bird falls from one leg to the other, the head stays level and the flippers keep the balance.
        _want[Hips] = Q(-.05f - .30f * hurry, .16f * Cos(_cycle * Tau) * walk, .150f * beat * walk); _want[Belly] = Q(.02f + .01f * breath, -.05f * Cos(_cycle * Tau) * walk, -.035f * beat * walk); _want[Chest] = Q(.03f + .012f * breath, 0, -.03f * beat * walk); _want[Neck] = Q(.04f + .10f * hurry + .02f * Sin(time * .7f + own), -.05f * Cos(_cycle * Tau) * walk, -.04f * beat * walk); _want[Nape] = Q(-.06f + .10f * hurry, 0, -.04f * beat * walk); _want[Tail] = Q(.05f, .10f * beat * walk + .22f * Max(0, Sin(time * .31f + own) - .93f) * 14 * Sin(time * 19), 0);
        for (int s = 0; s < 2; s++) { float side = s == 0 ? -1 : 1, open = .07f + .24f * walk + .55f * hurry + .05f * Sin(time * .9f + s + own), swing = .16f * beat * side * walk; int f = Flipper + s * FlipperCount; _want[f] = Q(swing + .25f * hurry, 0, side * open); _want[f + 1] = Q(.03f, side * -.10f, side * (.05f + .15f * open)); _want[f + 2] = Q(0, side * -.08f, side * .10f * open); }
        // ---- It listens. Without eyes it turns one side of the head to a sound, and then the other, to find out how far it is.
        if (_tick % 1 == 0 && Dice(1) < (it.Blind ? .010f : .022f)) _idea = new((Dice(2) - .5f) * 2.0f, (Dice(3) - .55f) * .8f, -1);
        var to = Vector3.Normalize(_idea); bool heard = false; if (it.Hark is { } hark) { var p = Vector3.Transform(hark - it.Feet, Quaternion.CreateFromAxisAngle(Vector3.UnitY, it.Yaw)) - new Vector3(0, 1.6f, 0); if (p.LengthSquared() > .04f) { to = Vector3.Normalize(p); heard = true; } } float turn = Math.Clamp(Atan2(-to.X, -to.Z), -1.25f, 1.25f), up = Math.Clamp(Asin(Math.Clamp(to.Y, -1, 1)), -.6f, .6f);
        if (heard && it.Blind) { float ear = Sin(time * 1.15f + own) > 0 ? 1 : -1; turn = Math.Clamp(turn + .55f * ear, -1.45f, 1.45f); _want[Skull] = Q(up * .5f + .10f, turn * .45f, .32f * ear); } else _want[Skull] = Q(up * .6f, turn * .45f, .10f * Sin(time * .5f + own)); _want[Neck] = Q(0, turn * .25f) * _want[Neck]; _want[Nape] = Q(up * .3f, turn * .30f) * _want[Nape];
        float t = it.Since / 60f;
        switch (act)
        {
            case "call": { float swell = Soft(0, .5f, t), cry = Soft(.45f, .6f, t) * (.65f + .35f * Sin(t * 31)); _want[Belly] = Q(.10f * swell); _want[Chest] = Q(.12f * swell); _want[Neck] = Q(.35f * swell); _want[Nape] = Q(.38f * swell, 0, .05f * Sin(t * 9)); _want[Skull] = Q(.30f * swell + .04f * cry); bill = .50f * cry; for (int s = 0; s < 2; s++) { float side = s == 0 ? -1 : 1; _want[Flipper + s * FlipperCount] = Q(-.45f * swell, 0, side * (.55f + .10f * Sin(t * 23)) * swell); } break; }
            case "fear": _want[Hips] = Q(-.10f + .012f * Sin(time * 37)); _want[Neck] = Q(-.30f, 0, .02f * Sin(time * 41)); _want[Nape] = Q(-.35f); _want[Skull] = Q(.20f, .3f * Sin(time * .8f + own)); root.Y -= .05f; for (int s = 0; s < 2; s++) _want[Flipper + s * FlipperCount] = Q(-.10f, 0, (s == 0 ? -1 : 1) * -.02f); break;
            // It has heard something: up with the head, everything else is still. One is a little later than the other.
            case "hark": { float late = seed % 7 * .035f, rise = Soft(late, late + .22f, t); _want[Hips] = Q(.05f * rise); _want[Belly] = Q(.03f * rise); _want[Chest] = Q(.05f * rise); _want[Neck] = Q(.10f * rise, turn * .45f); _want[Nape] = Q(.06f * rise, turn * .45f); _want[Skull] = Q(-.16f * rise, turn * .35f, .16f * rise * (Sin(time * .9f + own) > 0 ? 1 : -1)); for (int s = 0; s < 2; s++) _want[Flipper + s * FlipperCount] = Q(-.04f, 0, (s == 0 ? -1 : 1) * .02f); root.Y += .025f * rise; quick = .30f;
                // Every few seconds one of them shivers.
                float cold = Soft(.965f, 1, Sin(time * 1.3f + own * 3.1f)); if (cold > 0) { _want[Hips] = Q(.05f, 0, .02f * cold * Sin(time * 47)) * _want[Hips]; for (int s = 0; s < 2; s++) _want[Flipper + s * FlipperCount] = Q(-.04f, 0, (s == 0 ? -1 : 1) * (.03f + .05f * cold * Sin(time * 43 + s))); quick = .6f; }
                break; }
            case "sleep": _want[Neck] = Q(-.25f, .5f); _want[Nape] = Q(-.35f, .8f); _want[Skull] = Q(-.45f, .9f); _want[Hips] = Q(-.02f + .012f * breath, 0, .03f * Sin(time * .4f + own)); quick = .05f; break;
            case "peck": { float hit = Pow(Max(0, Sin(t * 5.2f + own)), 6); _want[Hips] = Q(-.30f - .10f * hit); _want[Belly] = Q(-.14f); _want[Chest] = Q(-.15f); _want[Neck] = Q(-.45f - .25f * hit); _want[Nape] = Q(-.40f); _want[Skull] = Q(-.25f - .3f * hit); bill = .22f * (1 - hit); quick = .3f; break; }
            case "bite": { float back = Soft(0, .16f, t) * (1 - Soft(.18f, .28f, t)), go = Soft(.18f, .28f, t) * (1 - Soft(.4f, .7f, t)); _want[Hips] = Q(.10f * back - .35f * go); _want[Neck] = Q(.40f * back - .55f * go); _want[Nape] = Q(.35f * back - .25f * go); _want[Skull] = Q(.1f * back + .30f * go); bill = .55f * back + .1f * go; for (int s = 0; s < 2; s++) _want[Flipper + s * FlipperCount] = Q(.2f * go, 0, (s == 0 ? -1 : 1) * (.9f * back + .4f * go)); quick = .45f; break; }
            case "preen": { float rub = Sin(time * 6.5f + own); _want[Neck] = Q(-.15f, -.7f); _want[Nape] = Q(-.45f, -.75f); _want[Skull] = Q(-.65f + .10f * rub, -.35f + .08f * rub); bill = .10f + .08f * rub; _want[Flipper + FlipperCount] = Q(0, 0, .45f); break; }
            // The feet go from under it. It slides on its belly, rows with its flippers, looks about and gets up again as if nothing had happened.
            case "slip": { lie = Soft(.02f, .28f, t) * (1 - Soft(2.3f, 3.1f, t)); float row = Sin(t * 13) * (1 - Soft(.9f, 1.5f, t)), about = Sin((t - 1.4f) * 3.4f) * Soft(1.4f, 1.7f, t) * (1 - Soft(2.3f, 2.6f, t)); _want[Neck] = Q(.55f * lie, .25f * about); _want[Nape] = Q(.45f * lie, .5f * about); _want[Skull] = Q(.35f * lie, .45f * about); for (int s = 0; s < 2; s++) _want[Flipper + s * FlipperCount] = Q(.35f * row, 0, (s == 0 ? -1 : 1) * (.25f + 1.0f * Soft(0, .2f, t) * (1 - Soft(1.2f, 2.0f, t)))); bill = .25f * Soft(0, .1f, t) * (1 - Soft(.5f, .8f, t)); quick = .35f; break; }
            // Two that know each other stand breast to breast, bow, and throw their heads up together.
            case "bow": { float round = t % 2.8f, down = Soft(.1f, .7f, round) * (1 - Soft(1.1f, 1.5f, round)), high = Soft(1.2f, 1.7f, round) * (1 - Soft(2.2f, 2.7f, round)), sway = high * .16f * Sin(t * 7); _want[Hips] = Q(-.10f * down + .05f * high); _want[Chest] = Q(-.10f * down + .08f * high); _want[Neck] = Q(-.50f * down + .35f * high, sway); _want[Nape] = Q(-.45f * down + .30f * high, sway); _want[Skull] = Q(-.10f * down + .22f * high, sway); bill = .16f * high; for (int s = 0; s < 2; s++) _want[Flipper + s * FlipperCount] = Q(-.25f * high, 0, (s == 0 ? -1 : 1) * (.10f + .32f * high)); quick = .22f; break; }
            case "dead": { lie = Soft(.15f, .75f, t); float slack = Soft(.5f, 1.3f, t); _want[Neck] = Q(-.10f * slack, .25f * slack); _want[Nape] = Q(-.12f * slack, .35f * slack); _want[Skull] = Q(.1f, .3f * slack, .25f * slack); bill = .20f * slack; for (int s = 0; s < 2; s++) _want[Flipper + s * FlipperCount] = Q(-.15f, 0, (s == 0 ? -1 : 1) * (1.0f * Soft(.1f, .5f, t) * (1 - .55f * slack))); quick = .4f; break; }
        }
        if (_jolt.LengthSquared() > .001f) { var j = Vector3.TransformNormal(_jolt, Matrix4x4.CreateRotationY(it.Yaw)); _want[Hips] = Q(j.Z * .4f, 0, -j.X * .4f) * _want[Hips]; for (int s = 0; s < 2; s++) _want[Flipper + s * FlipperCount] = Q(0, 0, (s == 0 ? -1 : 1) * .9f * _jolt.Length()) * _want[Flipper + s * FlipperCount]; }
        if (jumped) quick = 1; _bill += (bill - _bill) * Math.Min(1, quick * 2); _lie = act is "dead" or "slip" ? lie : _lie + (0 - _lie) * .1f; _root = Vector3.Lerp(_root, root, Math.Min(1, quick * 2)); _want[Jaw] = Q(-_bill); for (int i = 0; i < _turn.Length; i++) _turn[i] = Quaternion.Normalize(Quaternion.Slerp(_turn[i], _want[i], i is Jaw ? 1 : quick)); _started = true;

        // ---- Bones: each hangs from its parent. A dead bird lies on its belly.
        var fall = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -1.50f * _lie) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, .30f * _lie); var world = new Quaternion[BirdBody.Bones]; var at = new Vector3[BirdBody.Bones];
        for (int i = 0; i < BirdBody.Bones; i++)
        {
            if (i is >= Leg and < Tail) continue; int from = Parent[i]; if (from < 0) { world[i] = Quaternion.Normalize(fall * _turn[i]); at[i] = _root + Vector3.Lerp(Joint[i], new(0, .27f, .35f), _lie); } else { world[i] = Quaternion.Normalize(world[from] * _turn[i]); at[i] = at[from] + Vector3.Transform(Joint[i] - Joint[from], world[from]); }
            float swell = i is Belly or Chest ? 1 + .012f * breath * (1 - _lie) : 1; Bones[i] = Bones[i] with { Translation = at[i], Rotation = world[i], Scale = new(swell, 1, swell) };
        }
        for (int s = 0; s < 2; s++)
        {
            float phase = (_cycle + (s == 0 ? .25f : .75f)) % 1, swing = Soft(.58f, 1, phase), stance = Math.Min(1, phase / .58f), stride = Math.Min(.21f, .10f + .08f * _pace) * walk * Math.Clamp(flat / Max(.05f, _pace), .15f, 1), along = phase < .58f ? float.Lerp(-stride, stride, stance) : float.Lerp(stride, -stride, swing), lift = (phase < .58f ? 0 : Sin(PI * (phase - .58f) / .42f)) * .075f * walk; var foot = Joint[Foot + s] + new Vector3(0, lift, along);
            if (!jumped) { var here = Vector3.Transform(foot with { Y = 0 }, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -it.Yaw)) + it.Feet; foot.Y += Math.Clamp(floor(here).Y - it.Feet.Y, -.12f, .12f); } var toes = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (s == 0 ? 1 : -1) * .22f) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -4.5f * lift);
            var hip = at[Hips] + Vector3.Transform(Joint[Leg + s] - Joint[Hips], world[Hips]); if (_lie > 0) { foot = Vector3.Lerp(foot, hip + new Vector3((s == 0 ? -1 : 1) * .05f, -.10f, .27f), _lie); foot.Y = Max(foot.Y, .05f); toes = Quaternion.Slerp(toes, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -2.6f), _lie); }
            var way = foot - hip; float far = way.Length(); var bone = Between(-Vector3.UnitY, way / Max(far, 1e-4f)); Bones[Leg + s] = Bones[Leg + s] with { Translation = hip, Rotation = bone, Scale = new(1, far / (Hip - Ankle), 1) }; Bones[Foot + s] = Bones[Foot + s] with { Translation = foot, Rotation = toes };
        }
        if (jumped) Bones.CopyTo(Before.AsSpan());
    }
    private static Quaternion Between(Vector3 a, Vector3 b) { var axis = Vector3.Cross(a, b); float s = axis.Length(); return s < 1e-5f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(axis / s, Atan2(s, Vector3.Dot(a, b))); }
}
