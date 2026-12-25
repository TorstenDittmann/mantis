using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// What the lumps do when too few of them are left: they flow together into one heap, and it tries to be a man. It has heard one and has seen his coat, no more:
/// an arm with two elbows, a head that slides into its chest, a hand with seven fingers. Each sinks back before one is sure. Bullets hardly hurt it, but for the
/// head while it shows one. Fire holds it up, and it swallows what is thrown at it, also a stick of dynamite.
/// </summary>
internal sealed class Risen(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public const int Rising = 190; private const int Windup = 54, Strike = 11, Rest = 105;
    private int _kneels, _age, _bears, _blow = -Rest, _halt, _fallen; private Vector3 _reach; private readonly List<Missile> _in = []; private bool _burst; private float _torn, _went, _up, _raised, _bows, _pain; private int _arm, _side = 1;
    public override Style Style => Style.Shed; public override float Tall => .35f + .55f * _up; public override float Girth => .95f;
    /// <summary>It lifts an arm and is about to bring it down. From 0 to 1, or below zero while it does not.</summary>
    public float Threat => _blow is >= 0 and < Windup + Strike ? Math.Min(1, _blow / (float)Windup) : -1;
    /// <summary>How often it has struck.</summary>
    public int Blows { get; private set; }
    /// <summary>It has come together and can move.</summary>
    public bool Up => _age >= Rising;
    /// <summary>What it tries to be just now: "arm", "head", "hand", "chest", or null.</summary>
    public string? Tries => _try is >= 0 and < Try ? Forms[_tries % Forms.Length] : null;
    private const int Try = 112, Between = 46; private static readonly string[] Forms = ["hand", "head", "arm", "chest", "head"]; private int _try = -30, _tries;
    private float Share => _try is >= 0 and < Try ? Soft(0, 30, _try) * (1 - Soft(76, Try, _try)) : 0;
    private static float Soft(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

    public override void Tick(World world)
    {
        _was = _is; base.Tick(world); if (_age < Rising) _age++; if (Dead) _fallen++; if (_kneels > 0) _kneels--; _torn += ((_kneels > 60 ? 1 : 0) - _torn) * (_kneels > 60 ? .2f : .035f); _up = Soft(0, 1, _age / (float)Rising) * (1 - .72f * _torn) * (1 - Soft(0, 1, _fallen / (_burst ? 16f : 110f)));
        if (!Dead && _age > 60 && _blow < 0 && _kneels == 0 && _in.Count == 0) { if (++_try >= Try) (_try, _tries) = (-Between, _tries + 1); else if (_try == 1) world.Say("tries", Head, default, 1, Id, Tries); } else if (_try >= 0) { _try = _try < 76 ? 76 + (int)(36 * (1 - Share)) : _try + 1; if (_try >= Try) (_try, _tries) = (-Between, _tries + 1); } _bows += ((_in.Count > 0 && !Dead ? 1 : 0) - _bows) * .12f; _pain = MathF.Max(Burning > 0 ? .7f : 0, _pain * .95f);
        float raise = Threat < 0 ? 0 : _blow < Windup ? Soft(0, .8f, Threat) : 1 - 2 * Soft(0, 1, (_blow - Windup) / (float)Strike); _raised += (raise - _raised) * (raise < _raised ? .6f : .25f); if (_blow < 0 && _blow > -Rest) _raised *= .94f;
        _is = new(Feet, Yaw, _up, _went, Speed, Share, _raised, _bows, _pain, Dead ? Soft(0, 1, _fallen / 60f) : 0, _in.Count > 0 ? 1 - _in[0].Left / (float)Arms.Fuse : 0); if (!_drawn) (_was, _drawn) = (_is, true);
    }

    protected override void Hunt(World world)
    {
        var hero = world.Hero; if (_age == 1) { world.Say("slam", Feet, Vector3.UnitY, .5f, Id, "snow"); world.Say("piping", Head, default, 1.2f, Id, "shed"); } if (_age == Rising - 20) world.Say("piping", Head, default, 2, Id, "shed");
        if (_age < Rising) { if (_age % 45 == 20) world.Say("creak", Head, default, 1, Id); Speed = 0; return; }
        // Whatever hisses and comes near it goes in, and it stops to look at the light in its own body.
        foreach (var it in world.Fray.Missiles) if (it.Kind == "dynamite" && !_in.Contains(it)) { var off = it.At - Feet; float high = off.Y; off.Y = 0; if (high is > -.3f and < 1.9f && Length(off) < 1.35f) { _in.Add(it); world.Say("swallow", it.At, Vector3.UnitY, 1, Id, "slime"); world.Say("impact", it.At, Vector3.UnitY, .5f, Id, "slime"); _blow = -Rest / 2; } }
        _in.RemoveAll(it => !world.Fray.Missiles.Contains(it)); foreach (var it in _in) (it.At, it.Speed, it.Lies) = (Feet + new Vector3(0, .12f + .5f * _up, 0), default, true);
        var way = hero.Feet - Feet; way.Y = 0; float far = Length(way); Speed = 0; if (_halt > 0) _halt--;
        if (_blow >= 0)
        {
            if (_blow < Windup - 14) { _reach = hero.Feet; Look(way, .08); }
            if (++_blow == Windup) world.Say("claw", Head, way, 1, Id, "slam");
            if (_blow == Windup + Strike)
            {
                world.Say("slam", _reach, Vector3.UnitY, 1.4f, Id, "snow"); world.Say("impact", _reach, Vector3.UnitY, 1, Id, "snow");
                if (!world.Arms.Slips && hero.Flat(_reach) < 1.1f && MathF.Abs(hero.Feet.Y - _reach.Y) < 1.6f) world.Wound(Fierce.Blow, Feet + new Vector3(0, 1.2f, 0), 8); _blow = -Rest; _arm = 1 - _arm;
            }
            return;
        }
        if (_blow < -1) _blow++; Look(way, .05); if (_in.Count > 0 || _halt > 0 || far < .1f) return;
        if (far < 3.5f && _blow >= -1) { _blow = 0; Blows++; world.Say("windup", Head, default, 1, Id, "slam"); return; } if (far < 2.4f) return;
        // It drags itself on, around what stands in the way.
        float pace = Fierce.Pace * (Burning > 0 ? .45f : Life < Whole * .5f ? 1.35f : 1); var ahead = Scale(way, 1 / far); var from = Feet + new Vector3(0, .8f, 0); if (Fires(world, ahead)) pace = 0;
        for (int i = 0; i < 7; i++) { var (s, c) = SinCos((i + 1) / 2 * .4f * (i % 2 == 0 ? _side : -_side)); var to = new Vector3(ahead.X * c - ahead.Z * s, 0, ahead.X * s + ahead.Z * c); if (i < 6 && world.Level.Rigid.CastRay(from, from + Scale(to, 2.1f), out _, Still)) continue; if (i > 0) _side = i % 2 == 0 ? _side : -_side; ahead = to; break; }
        float before = _went; Feet = Settle(world, Feet + Scale(ahead, pace * World.Dt)); Speed = pace; _went += pace * World.Dt; if ((int)(before / Stride) != (int)(_went / Stride)) world.Say("scrape", Feet, Vector3.UnitY, .5f, Id);
    }
    private const float Stride = 1.35f; private static readonly RigidFilter Still = new() { Dynamic = false };
    private bool Fires(World world, Vector3 ahead) => Burning <= 0 && world.Tick >= _bears && world.Fray.Fire(Feet + Scale(ahead, 1.4f), .5f) != null && world.Tick / 150 % 3 != 0;

    public override bool Meets(Vector3 from, Vector3 way, float far, float wide, out float along, out string part)
    {
        float best = float.PositiveInfinity; string name = "body"; void Try(string what, float a, float b, float r) { float at = Bodies.Capsule(from, way, far, Feet + new Vector3(0, a, 0), Feet + new Vector3(0, b, 0), r + wide); if (at < best) (best, name) = (at, what); }
        Try("body", .20f + .08f * _up, .22f + .12f * _up, .40f + .28f * _up); if (Tries == "head" && Share > .4f) Try("head", .95f * _up, .7f + .7f * Share * _up, .24f); along = MathF.Max(0, best); part = name; return best < float.PositiveInfinity;
    }

    public override float Hurt(World world, in Hit hit)
    {
        if (Dead) return 0; _burst = hit.Kind == "blast" && _in.Count > 0;
        float harm = _burst ? 3.2f : hit.Harm * hit.Kind switch { "bullet" => hit.Part == "head" ? .85f : .19f, "axe" => .30f, "fire" => .12f, "burn" => .05f, "blast" => .55f, "disturb" => 1, _ => .2f } * (Up || _burst ? 1 : .4f); Life -= harm; Harms[hit.Part] = Harms.GetValueOrDefault(hit.Part) + harm; _pain = 1;
        world.Say(Dead ? "dies" : "hurt", hit.At, hit.Way, harm, Id, hit.Kind + " " + hit.Part); if (Dead) { Foe = false; Stop(); Act("dead"); world.Say("piping", Head, default, 2, Id, "shed"); return harm; }
        // A bullet through what is meant to be the head makes it swallow that again, and stop for a moment. So does fire, but then it bears the fire for a while and comes through it.
        if (_burst) _kneels = 170; if (hit.Kind == "blast" || hit.Kind == "fire" && world.Tick >= _bears) { _halt = _burst ? 170 : 75; _bears = world.Tick + 330; if (_blow >= 0) _blow = -Rest / 2; } else if (hit is { Kind: "bullet", Part: "head" }) (_halt, _try) = (Math.Max(_halt, 50), Math.Max(_try, 80)); return harm;
    }

    // ---- What one sees

    private readonly record struct Pose(Vector3 Feet, float Yaw, float Up, float Went, float Speed, float Try, float Raised, float Bows, float Pain, float Flat, float Fuse);
    private Pose _was, _is; private bool _drawn; private readonly ShoggothFlesh _flesh = new() { Shape = new(1, 1, 2, 0) }; private readonly float _own = id.Length * .37f % 1;

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (!_drawn) return; float k = sight.Blend, t = sight.Seconds; float F(float a, float b) => a + (b - a) * k; float turn = _is.Yaw - _was.Yaw; turn = _was.Yaw + (turn - MathF.Round(turn / MathF.Tau) * MathF.Tau) * k; var (sin, cos) = MathF.SinCos(turn); Vector3 ahead = new(sin, 0, -cos), right = new(cos, 0, sin), up = Vector3.UnitY, feet = Vector3.Lerp(_was.Feet, _is.Feet, k);
        float u = F(_was.Up, _is.Up), walks = Math.Clamp(F(_was.Speed, _is.Speed), 0, 1), went = F(_was.Went, _is.Went), tries = F(_was.Try, _is.Try), raised = F(_was.Raised, _is.Raised), bows = F(_was.Bows, _is.Bows), pain = F(_was.Pain, _is.Pain), flat = F(_was.Flat, _is.Flat), fuse = F(_was.Fuse, _is.Fuse);
        // Few eyes and hardly any light of its own: what one sees is the outline, and the evening on its wet back.
        _flesh.Flow = t * .4f + _own * 7; _flesh.Look = new(.09f * (1 - flat), .16f * (1 - flat)); _flesh.Pain = new(Math.Clamp(pain, 0, 1) * .7f, 0); _flesh.Gaze = new(sight.Eye, .9f); _flesh.Slip = feet; _flesh.Begin(); Span<Vector3> shade = stackalloc Vector3[16]; int n = 0; var level = world.Level;
        void Round(Vector3 at, Vector3 way, float wide, float half, float bubbles) { way = Vector3.Normalize(way); _flesh.Limb(new(at - way * half * .18f, way, default, half * 1.18f, wide, wide), true, bubbles); _flesh.Limb(new(at + way * half * .18f, -way, default, half * 1.18f, wide, wide), true, bubbles); }
        void Bone(Vector3 a, Vector3 b, float from, float to) { if (Vector3.Distance(a, b) < .02f) return; _flesh.Limb(new(a, Vector3.Normalize(b - a), default, Vector3.Distance(a, b), from, to), false, from * 1.1f); Round(b, b - a, to * 1.08f, to * 1.25f, to); }
        void Fingers(Vector3 palm, Vector3 way, Vector3 over, int count, float length, float spread, float share, float curl)
        {
            way = Vector3.Normalize(way); over = Vector3.Normalize(over - way * Vector3.Dot(over, way)); var face = Vector3.Cross(way, over); Round(palm, way, .062f * share, .085f * share, .07f);
            for (int f = 0; f < count; f++) { float fan = (f - (count - 1) * .5f) * spread, own = MathF.Sin(f * 2.3f + 1); var to = Vector3.Normalize(way * MathF.Cos(fan) + over * MathF.Sin(fan)); var root = palm + way * .055f * share + over * MathF.Sin(fan) * .055f * share; float bend = curl + .25f * MathF.Sin(t * 2.6f + f * 1.1f); _flesh.Limb(ShoggothFlesh.Arc(root, to, root + (to * MathF.Cos(bend) + face * MathF.Sin(bend)) * length * (1 + .22f * own) * share, .021f * share + .002f, .010f * share + .001f, out _), true, .03f); }
        }

        // The heap. It draws itself together before each pull and spreads after it, and its hem runs out over the snow.
        float pull = MathF.Sin(went / Stride * MathF.Tau) * walks, h = .18f + .50f * u, w = 1.08f + .47f * (1 - u) + .25f * flat - .06f * pull, beat = MathF.Sin(t * 1.6f) * .03f, wide_ = w * (.75f + .25f * Soft(0, .5f, u)), heave = MathF.Max(tries, MathF.Max(raised, bows)); var c = feet + ahead * .10f * pull;
        Vector3 On(Vector3 at, float high) { at.Y = level.Floor(at with { Y = feet.Y + .3f }, 1, 3).Y + high; return at; }
        Round(c + up * (.40f * h + beat), right + ahead * .3f, .50f * h + .06f, .86f * wide_, .30f); Round(c + ahead * .42f * wide_ + up * .32f * h, ahead - up * .2f, .40f * h + .06f, .62f * wide_, .26f); Round(c - ahead * .62f * wide_ + up * .26f * h, ahead, .34f * h + .06f, .80f * wide_, .26f); Round(c + up * (.58f + .16f * heave) * h, up + right * .2f, .44f * h + .03f, .36f * h + .05f, .24f);
        shade[n++] = c + up * .3f * h; shade[n++] = c + ahead * .4f * wide_ + up * .22f * h; shade[n++] = c - ahead * .6f * wide_ + up * .2f * h;
        for (int i = 0; i < 9; i++) { float a = i * MathF.Tau / 9 + .3f * MathF.Sin(i * 3.7f), out_ = (.62f + .16f * MathF.Sin(i * 2.9f) + .05f * MathF.Sin(t * 1.2f + i)) * wide_; var o = ahead * MathF.Cos(a) * 1.15f + right * MathF.Sin(a); Round(On(c + o * out_, (.18f + .07f * MathF.Sin(i * 5.1f)) * h), o + up * .5f, .20f * h + .07f, .26f, .19f); }
        for (int i = 0; i < 13; i++)
        {
            // Tongues take hold in front of it and are left behind like threads.
            float a = i * MathF.Tau / 13 + .2f * MathF.Sin(i * 1.9f), front = MathF.Cos(a), creep = went / Stride + i * .37f; creep -= MathF.Floor(creep); float reach = .95f + .22f * MathF.Sin(i * 4.3f) + walks * (front > 0 ? .55f * MathF.Sin(creep * MathF.PI) * front : .35f * -front) + .06f * MathF.Sin(t * 1.4f + i * 2); var o = ahead * front + right * MathF.Sin(a);
            var root = On(c + o * .55f * wide_, .13f * h + .03f); var tip = On(c + o * reach * wide_ + right * .12f * MathF.Sin(t * .8f + i * 3), .015f); _flesh.Limb(ShoggothFlesh.Arc(root, o + up * .25f, tip, .10f, .022f, out _), true, .10f);
        }

        // One try at a time. None of them is ever right, and none stays.
        int which = _tries % Forms.Length; string form = Forms[which]; float side = _tries % 2 == 0 ? 1 : -1, s = tries * u; var top = c + up * .62f * h + ahead * .12f; if (bows > .05f && s < .05f) (form, s, side) = ("head", bows * u, 1); bool sinks = _try >= 76;
        if (s > .03f) switch (form)
        {
            case "arm":
                var a0 = top + right * side * .34f - up * .1f; var a1 = a0 + (right * side * .30f + up * .64f) * s; var a2 = a1 + (right * side * -.40f + up * .40f + ahead * .12f) * s; var a3 = a2 + (right * side * .40f - up * (.02f + .10f * MathF.Sin(t * 3.1f)) + ahead * .16f) * s; Bone(a0, a1, .12f, .080f); Bone(a1, a2, .078f, .062f); Bone(a2, a3, .060f, .042f); Fingers(a3 + (a3 - a2) * .15f, a3 - a2 - up * .45f, ahead, 5, .24f, .30f, s, .5f); shade[n++] = a1; shade[n++] = a2; break;
            case "hand":
                float wave = .42f * MathF.Sin(t * 4.6f); var b0 = top + right * side * .20f - up * .1f; var b1 = b0 + up * .70f * s + right * side * .10f * s; var b2 = b1 + (up * MathF.Cos(wave) + right * MathF.Sin(wave)) * .34f * s; Bone(b0, b1, .115f, .075f); Bone(b1, b2, .070f, .046f); Fingers(b2 + (b2 - b1) * .22f, b2 - b1, right, 7, .27f, .29f, s, .12f); shade[n++] = b1; shade[n++] = b2; break;
            case "head":
                // It comes up with shoulders, and then the face slides down the front of them.
                float slides = bows > .3f ? .55f : sinks ? 1 - tries : 0; var chest = top + up * .36f * s; Bone(top - up * .1f, chest, .26f * s + .05f, .19f * s + .02f); Round(chest, up, .20f * s + .05f, .32f * s, .2f); for (int i = -1; i <= 1; i += 2) { Round(chest + right * i * .27f * s + up * (.05f + .05f * i) * s, right * i - up * .3f, .13f * s + .02f, .17f * s + .02f, .14f); }
                var neck = chest + up * .28f * s; var skull = neck + up * (.27f * s - .52f * slides) + ahead * (.06f + .24f * slides) + right * .07f * s; var nod = Vector3.Normalize(up + ahead * (.2f + 1.5f * slides) + right * .30f); Bone(neck - up * .1f, Vector3.Lerp(neck, skull, .6f), .10f * s + .01f, .066f * s + .01f); Round(skull, nod, .112f * s + .01f, .150f * s + .01f, .11f); Round(skull - nod * .08f * s + ahead * .055f * s, ahead + nod * .4f, .072f * s + .005f, .085f * s + .005f, .08f);
                // Eyes, where it thinks they are.
                if (s > .5f) { var brow = skull + nod * .035f + ahead * .095f; _flesh.Eye(brow - right * .050f, Vector3.Normalize(ahead - right * .3f), .026f * s, s); _flesh.Eye(brow + right * .062f - nod * .055f, Vector3.Normalize(ahead + right * .4f), .034f * s, s); } shade[n++] = chest; shade[n++] = skull; break;
            case "chest":
                // A back that straightens itself, and has nothing on top.
                float folds = sinks ? 1 - tries : 0; var belly = top + up * .30f * s; var breast = belly + (up * (.46f - .30f * folds) + ahead * (.05f + .45f * folds)) * s; Bone(top - up * .1f, belly, .30f * s + .04f, .22f * s + .02f); Round(belly, up, .21f * s + .04f, .32f * s, .2f); Round(breast, breast - belly, .22f * s + .02f, .28f * s, .2f); for (int i = -1; i <= 1; i += 2) { var joint = breast + right * i * .29f * s + up * .08f * s; Round(joint, right * i - up * .4f, .12f * s, .15f * s, .13f); Bone(joint, joint + (right * i * .16f - up * (i == 1 ? .38f : .18f) + ahead * .06f * MathF.Sin(t * 2 + i)) * s, .085f * s + .01f, (i == 1 ? .055f : .035f) * s + .01f); } shade[n++] = breast; break;
        }

        // The arm that strikes has two elbows as well. Up as high as a man, with its fingers spread, and then it falls over its whole length.
        float lift = MathF.Max(0, raised), falls = MathF.Max(0, -raised); if (lift + falls > .04f)
        {
            float strong = MathF.Min(1, lift + falls * 1.4f); side = _arm == 0 ? 1 : -1; var s0 = top + right * side * .30f - up * .05f; var e1 = s0 + (up * .62f + right * side * .28f) * strong; var e2 = e1 + (up * .38f - ahead * .22f - right * side * .16f) * strong; var hand = e2 + (up * .16f + ahead * .20f) * strong; var goal = Vector3.Distance(_reach, feet) < 5 ? _reach : feet + ahead * 2;
            e1 = Vector3.Lerp(e1, Vector3.Lerp(s0, goal, .32f) + up * .42f, falls); e2 = Vector3.Lerp(e2, Vector3.Lerp(s0, goal, .68f) + up * .30f, falls); hand = Vector3.Lerp(hand, goal + up * .10f, falls); Bone(s0, e1, .15f, .105f); Bone(e1, e2, .100f, .080f); Bone(e2, hand, .078f, .058f); Fingers(hand + Vector3.Normalize(hand - e2 + up * .01f) * .06f, hand - e2 + ahead * .02f, right, 7, .27f, .26f, strong, .25f); shade[n++] = e1; shade[n++] = e2;
        }
        _flesh.Draw(scene, Id); static Matrix4x4 Ball(Vector3 at, float wide, float high) => Matrix4x4.CreateScale(wide, high, wide) * Matrix4x4.CreateTranslation(at); var lumps = new List<Instance>(); for (int i = 0; i < n; i++) lumps.Add(new(i < 3 ? Ball(shade[i], .72f * wide_, .42f * h) : Ball(shade[i], .11f, .20f), Vector4.One));
        scene.Batches.Add(new(ShedMotion.Shade, [.. lumps]) { Passes = RenderPass.Shadow, Id = Id + "-shade" });
        // The same weak light behind it as behind the lumps: it lies on the wet rim of whatever it shows, and on nothing else.
        var away = feet - sight.Eye; away.Y = 0; if (!Dead && away.LengthSquared() is > .01f and < 900) sight.Lights.Add(LocalLight.Point(feet + Vector3.Normalize(away) * 1.35f + up * 1.45f, new Vector3(.46f, .60f, .56f) * .9f, 2.9f) with { Specular = 2.2f, Scatter = 0 });
        // The burning fuse shines through its flesh.
        if (bows > .1f) sight.Lights.Add(LocalLight.Point(top + ahead * .62f + up * .05f, new Vector3(1, .42f, .12f) * bows * (3 + 7 * fuse) * (1 + .3f * MathF.Sin(t * 41) * MathF.Sin(t * 23)), 7));
    }
}
