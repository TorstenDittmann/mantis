using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Where a hand belongs, in the space of the eyes: X right, Y up, -Z ahead. It is the middle of the palm: +Y is the back of the hand, -Z points along the fingers.</summary>
/// <param name="Pose">"pistol", "stock", "fore", "shaft", "stick", "bottle", "pinch", "cup", "palm", "wrap" or "open".</param>
/// <param name="Weight">Zero leaves the hand to whatever else it does, such as holding the torch.</param>
internal readonly record struct Grasp(Vector3 At, Quaternion Turn, string Pose, float Weight);

/// <summary>How the moving parts of a weapon stand, each from 0 to 1 unless it says otherwise.</summary>
/// <param name="Open">The barrel is tipped down, or the bolt is back.</param>
/// <param name="Star">The extractor lifts the shells.</param>
/// <param name="Turn">The cylinder, in sixths of a turn. For a rifle, how far the bolt handle is lifted.</param>
/// <param name="Round">A new round on its way from the pocket, 1 when it is in the chamber. Below zero there is none.</param>
internal readonly record struct Parts(float Open, float Star, float Turn, float Hammer, float Trigger, float Round);

/// <summary>
/// The weapon and both hands between two ticks, from the act, its age and nothing else. The rules never read it.
/// </summary>
internal sealed class Hold
{
    private readonly Arms _arms;
    public Hold(Arms arms) => _arms = arms;

    public readonly record struct Pose(Vector3 At, Vector3 Turn)
    {
        public static Pose Mix(Pose a, Pose b, float t) => new(Vector3.Lerp(a.At, b.At, t), Vector3.Lerp(a.Turn, b.Turn, t));
        public static Pose operator +(Pose a, Pose b) => new(a.At + b.At, a.Turn + b.Turn);
    }
    /// <summary>A point in time from 0 to 1, and where the weapon is then.</summary>
    private readonly record struct Key(float Time, Pose Pose);
    private static Pose P(float x, float y, float z, float pitch = 0, float yaw = 0, float roll = 0) => new(new(x, y, z), new Vector3(pitch, yaw, roll) * (MathF.PI / 180));

    public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>Up to 1 and back, with its top at a given time.</summary>
    private static float Bump(float a, float top, float b, float x) => Smooth(a, top, x) * (1 - Smooth(top, b, x));
    private static Pose Along(ReadOnlySpan<Key> keys, float t)
    {
        for (int i = 1; i < keys.Length; i++) if (t <= keys[i].Time) return Pose.Mix(keys[i - 1].Pose, keys[i].Pose, Smooth(keys[i - 1].Time, keys[i].Time, t)); return keys[^1].Pose;
    }

    // Where each weapon is held at the hip and along its sights, and while it is loaded.
    // The axe before a blow: high on the right, low on the left, and with both hands over the head.
    private static readonly Pose High = P(.34f, .02f, -.32f, 58, 22, -26), Low = P(-.16f, -.22f, -.34f, 44, -40, 52), Over = P(.06f, .21f, -.40f, 74, 0, -5);
    // A stick of dynamite while its fuse is lit, and held up beside the eyes while it burns.
    private static readonly Pose Lights = P(.13f, -.29f, -.47f, -6, -10, 24), Burns = P(.215f, -.165f, -.45f, 6, -8, 13);
    // A bottle leans to the other hand for the match, and is held up and away from the face as soon as the cloth burns.
    private static readonly Pose Kindles = P(.12f, -.27f, -.48f, -6, -10, 16), Carries = P(.26f, -.17f, -.46f, 6, -8, 4);
    private static readonly Pose Below = P(.05f, -.42f, .10f, -45, 10, 10);
    private static (Pose Hip, Pose Sights, Pose Load) Places(Weapon weapon) => weapon.Id switch
    {
        "revolver" => (P(.185f, -.175f, -.46f, 2, 3, -3), P(0, -.0925f, -.44f), P(.06f, -.13f, -.36f, 24, 22, -14)),
        "flare" => (P(.185f, -.18f, -.44f, 3, 3, -3), P(0, -.098f, -.42f), P(.06f, -.14f, -.36f, 22, 24, -14)),
        "rifle" => (P(.15f, -.20f, -.26f, 1, 2, -4), P(0, -.0962f, -.33f), P(.09f, -.16f, -.28f, 14, 14, -22)),
        "lamp" => (P(.24f, -.10f, -.56f, 4, -6, 0), P(.24f, -.10f, -.56f, 4, -6, 0), default),
        "axe" => (P(.24f, -.30f, -.42f, 28, -8, 12), P(.10f, -.12f, -.40f, 12, 62, 58), default),
        "disturber" => (P(0, -.22f, -.48f), P(0, -.16f, -.42f), P(0, -.25f, -.44f, 20)),
        // Dynamite leans to the middle, so that one sees how much of the fuse is left.
        "dynamite" => (P(.215f, -.235f, -.47f, -4, -8, 16), P(.215f, -.235f, -.47f, -4, -8, 16), default),
        "bottle" => (P(.225f, -.225f, -.47f, -2, -8, 10), P(.225f, -.225f, -.47f, -2, -8, 10), default),
        _ => (P(.20f, -.19f, -.42f, 8, -6, 0), P(.20f, -.19f, -.42f, 8, -6, 0), P(.12f, -.30f, -.30f)),
    };

    // ---- Nobody walks for minutes with a gun held out. When nothing threatens it sinks to the hip, and the first sound brings it up again.

    private static readonly HashSet<string> Alarms = ["shot", "piping", "pipe", "call", "shriek", "scream", "growl", "knock", "tap", "claw", "scratch", "crack", "crash", "slam", "impact", "behind", "wings", "swoop", "rush", "windup", "dread", "blast", "collapse", "stir", "flees", "headless", "yelp"];
    private int _calm = Patience; private float _low, _wasLow; private const int Patience = 300;
    /// <summary>How far the gun hangs down, from 0 to 1.</summary>
    public float Rests => _low;
    /// <summary>Called once a tick by the hands. It is only for the picture.</summary>
    /// <param name="taken">The right hand does something else now, so the weapon hangs beside the leg until it comes back.</param>
    public void Tick(World world, bool taken = false)
    {
        _wasLow = _low; _wasAside = _aside; _wasAim = _aim; _aim = _arms.Aimed; if (world.Cut) _calm = Patience; bool busy = _arms.Act != Act.Ready || _arms.Aiming || _arms.Aimed > 0;
        bool alarm = busy && _arms.Act != Act.Draw || world.Fray.Held != null || world.Score.Theme is "fight" or "danger" or "shoggoth" || world.Fray.Close(45);
        if (!alarm) foreach (var cue in world.Cues) if (cue.Who != "hero" && cue.Strength > .15f && Alarms.Contains(cue.Name) && Vector3.DistanceSquared(cue.At, world.Hero.Eye) < 70 * 70) { alarm = true; break; }
        _aside = Math.Clamp(_aside + (taken ? .16f : Spares(world) && !alarm ? .05f : -.12f), 0, 1); if (world.Cut) _wasAside = _aside = taken || Spares(world) && !alarm ? 1 : 0;
        _calm = alarm ? 0 : _calm + 1; if (_arms.Act == Act.Fire) _low = MathF.Min(_low, .2f); _low = world.Cut ? alarm ? 0 : 1 : Math.Clamp(_low + (_calm > Patience ? .022f : -.10f), 0, 1); if (world.Cut) _wasLow = _low;
        // An act can end in the middle: a blow throws the axe aside, or a hand that loads has to let go. The weapon glides from where it was to where the next act wants it.
        _still = _arms.Act == _act && _arms.Since == _since ? _still + 1 : 0;
        bool known = _arms.Now == _had && world.Tick == _tick + 1 && !world.Cut; _faded++;
        if (!known) _gap = default; else if (_arms.Act != _act || _arms.Since < _since || _arms.Bit != _bit) { var from = Posed(0); _gap = new(_end.At - from.At, _end.Turn - from.Turn); _faded = 0; }
        (_had, _tick, _act, _since, _bit) = (_arms.Now, world.Tick, _arms.Act, _arms.Since, _arms.Bit); _end = Where(1);
    }
    // The last one counts the ticks that the axe has been stuck in something.
    private const float Fade = 7; private Weapon? _had; private int _tick, _since, _faded, _still; private Act _act; private bool _bit; private Pose _gap, _end;
    private Pose Where(float blend) { var pose = Posed(blend); float left = 1 - Smooth(0, Fade, _faded + blend); return left <= 0 ? pose : new(pose.At + _gap.At * left, pose.Turn + _gap.Turn * left); }
    // No gun points at a friend or at a dead man: while the player bends down to one or stands over him, it hangs beside the leg, out of the picture.
    private float _aside, _wasAside, _aim, _wasAim;
    private static readonly Pose Aside = P(.34f, -.60f, -.16f, -66, -10, 8);
    private static bool Spares(World world)
    {
        var hero = world.Hero; bool Before(Vector3 at) { var way = at - hero.Eye; float far = way.Length(); return far < 2.6f && Vector3.Dot(way, hero.Forward) > far * .80f; }
        if (hero.Stoop > .05f || world.Arms.Spared is { } lies && Before(lies)) return true;
        foreach (var being in world.Beings) if (!being.Foe && being is Person && Before(being.Head)) return true; return false;
    }
    private static Pose? Lowered(Weapon weapon) => weapon.Id switch { "revolver" or "flare" => P(.232f, -.267f, -.42f, -36, -6, 6), "rifle" => P(.13f, -.265f, -.29f, -20, -32, -16), _ => null };

    /// <summary>How far the act is, from 0 to 1, and its age in ticks.</summary>
    private (float Share, float Age) Time(float blend) { float age = Math.Max(0, _arms.Since - 1 + (_still > 0 ? 1 : blend)); return (_arms.Long > 0 ? Math.Clamp(age / _arms.Long, 0, 1) : 0, age); }

    /// <summary>The weapon in the space of the eyes.</summary>
    public Matrix4x4 Weapon(float blend)
    {
        var pose = Where(blend); var turn = Quaternion.CreateFromYawPitchRoll(pose.Turn.Y * -1, pose.Turn.X, pose.Turn.Z); return Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(pose.At);
    }

    private Pose Posed(float blend)
    {
        var weapon = _arms.Now!; var (hip, sights, load) = Places(weapon); var (t, age) = Time(blend); float aim = _wasAim + (_aim - _wasAim) * blend; aim = aim * aim * (3 - 2 * aim); var rest = weapon.Holds == 0 ? hip : Pose.Mix(hip, sights, aim); if (Lowered(weapon) is { } hangs) rest = Pose.Mix(rest, hangs, Smooth(0, 1, _wasLow + (_low - _wasLow) * blend)); if (_wasAside + _aside > 0) rest = Pose.Mix(rest, Aside, Smooth(0, 1, _wasAside + (_aside - _wasAside) * blend)); bool shells = weapon.Id is "revolver" or "flare";
        switch (_arms.Act)
        {
            case Act.Draw: return Pose.Mix(Below, rest, Smooth(0, 1, t));
            case Act.Bind: return Pose.Mix(rest, Below, Smooth(0, 14, age));
            case Act.Fire:
                // Up and back at once, and slowly down again. The rifle leaves the shoulder for the bolt, low and rolled aside, so that whatever comes stays in sight.
                float back = Kick(age), up = weapon.Kick * (1 - .35f * aim); var fired = rest + new Pose(new(0, .012f * back, .055f * back * (weapon.Id == "rifle" ? 1.2f : 1)), new Vector3(up * 2.1f * back, 0, -1.5f * back) * (MathF.PI / 180));
                if (weapon.Id == "rifle") { float work = Smooth(.2f, .34f, t) * (1 - Smooth(.84f, 1, t)); fired += new Pose(new Vector3(.045f, -.070f, .02f) * work, new Vector3(3, 7, -30) * (work * MathF.PI / 180)); }
                return fired;
            case Act.Open: return Pose.Mix(rest, load, Smooth(0, .55f, t)) + (shells ? P(0, .03f * Bump(.5f, .72f, 1, t), 0, 26 * Bump(.45f, .74f, 1, t)) : default);
            case Act.Insert: return load + P(0, -.004f * Bump(.6f, .78f, 1, t), 0, -1.5f * Bump(.6f, .78f, 1, t), 0, 1.2f * Bump(.6f, .8f, 1, t));
            case Act.Close: return Pose.Mix(load, rest, Smooth(.35f, 1, t)) + P(0, .02f * Bump(.05f, .3f, .7f, t), 0, 9 * Bump(.05f, .32f, .7f, t), 0, 0);
            case Act.Butt: return Along([new(0, rest), new(.20f, P(.24f, -.02f, -.16f, 52, 34, 30)), new(.36f, P(-.02f, -.10f, -.46f, 8, 98, 74)), new(.52f, P(-.12f, -.16f, -.42f, 2, 112, 80)), new(1, rest)], t);
            case Act.Raise: return Pose.Mix(hip, Pose.Mix(_arms.Left ? Low : High, Over, Smooth(16, 30, age)), Smooth(0, 13, age)) + Pose.Mix(default, P(0, -.15f, -.16f, -34), Bump(0, 6, 13, age)); // Around the face, not through it.
            case Act.Swing: case Act.Heavy:
                bool heavy = _arms.Act == Act.Heavy, left = !_arms.Left; float hit = heavy ? .41f : .37f; var from = heavy ? Over : left ? Low : High;
                // The head of the axe arrives in the middle of the picture. What it hits holds it for a moment; if it hits nothing, it goes on down.
                var meets = heavy ? P(.05f, -.27f, -.47f, -64, -6, 3) : left ? P(-.14f, -.25f, -.48f, -58, 36, -14) : P(.24f, -.25f, -.48f, -58, -34, 18); var ends = heavy ? P(.02f, -.42f, -.46f, -88, 0, 0) : left ? P(.32f, -.34f, -.40f, -70, 62, -40) : P(-.16f, -.36f, -.42f, -78, -58, 40);
                float pull = _still > 0 ? MathF.Sin((_arms.Sticks + 1 - blend) * 1.9f) * (_still == 1 ? blend : 1) : 0; if (_arms.Bit) ends = meets + P(.02f, .03f, .10f, 14, 0, 0); if (pull != 0) meets += P(0, 0, .004f * pull, 1.4f * pull, 0, 1.8f * pull);
                return Along([new(0, from), new(hit * .45f, from + P(0, .02f, .03f, 8)), new(hit, meets), new(hit + .20f, ends), new(1, hip)], t);
            case Act.Guard: return Pose.Mix(hip, sights, Smooth(0, 8, age));
            case Act.Light when weapon.Id is "dynamite" or "bottle": return Pose.Mix(rest, weapon.Id == "bottle" ? Kindles : Lights, Smooth(0, .4f, t));
            case Act.Lit when weapon.Id == "dynamite": return Pose.Mix(Lights, Burns, Smooth(0, 14, age)) + P(.003f * MathF.Sin(age * .9f), .002f * MathF.Sin(age * 1.3f), 0);
            case Act.Lit when weapon.Id == "bottle": return Pose.Mix(Kindles, Carries, Smooth(0, 16, age)) + P(.002f * MathF.Sin(age * .21f), .002f * MathF.Sin(age * .33f), 0);
            case Act.Throw when weapon.Id == "bottle": return Along([new(0, Carries), new(.16f, P(.10f, .02f, -.62f, -50, 0, 0)), new(1, Below)], t);
            case Act.Throw when weapon.Id == "dynamite": return Along([new(0, Burns), new(.16f, P(.10f, .02f, -.62f, -50, 0, 0)), new(1, Below)], t);
            case Act.Light: return rest + P(-.10f * Bump(0, .5f, 1.4f, t), .03f * Bump(0, .5f, 1.4f, t), .06f * Bump(0, .5f, 1.4f, t), 0, 18 * Bump(0, .5f, 1.4f, t), 0);
            case Act.Lit when weapon.Id == "lamp": return Pose.Mix(rest, P(.30f, .05f, -.58f, 12, -8, -8), Smooth(0, 16, age));
            case Act.Lit: return Pose.Mix(rest, P(.28f, .02f, -.26f, 46, -10, -14), Smooth(0, 16, age));
            case Act.Throw: return Along([new(0, P(.28f, .02f, -.26f, 46, -10, -14)), new(.2f, P(.10f, .02f, -.62f, -50, 0, 0)), new(1, Below)], t);
            default: return rest;
        }
    }
    /// <summary>1 at the shot, 0 when the arms have taken it.</summary>
    private static float Kick(float age) => age <= 0 ? 0 : MathF.Min(1, age / 1.6f) * MathF.Exp(-MathF.Max(0, age - 1.6f) / 6.5f) * (1 - .25f * MathF.Sin(MathF.Min(age, 24) * .26f));

    public Parts Parts(float blend)
    {
        var weapon = _arms.Now!; var (t, age) = Time(blend); int spent = _arms.Spent;
        switch (_arms.Act)
        {
            case Act.Fire when weapon.Id == "rifle": return new(Bump(.42f, .56f, .74f, t) is var o && t is > .5f and < .6f ? 1 : o, 0, Smooth(.32f, .42f, t) * (1 - Smooth(.74f, .84f, t)), 0, Bump(-.01f, .02f, .12f, t), -1);
            // The hammer falls, and the thumb cocks it again while the cylinder turns.
            case Act.Fire: float cock = Smooth(.45f, .9f, t); return new(0, 0, spent - 1 + cock, _arms.Rounds.In == 0 ? 0 : cock, 1 - Smooth(.15f, .4f, t), -1);
            case Act.Open: return new(Smooth(.38f, .68f, t), Bump(.55f, .72f, 1.1f, t), weapon.Id == "rifle" ? Smooth(.3f, .5f, t) : spent, _arms.Rounds.In == 0 ? 0 : 1 - Smooth(0, .2f, t), 0, -1);
            case Act.Insert: return new(1, 0, weapon.Id == "rifle" ? 1 : _arms.Rounds.In + Smooth(.8f, 1, t), 0, 0, Smooth(.12f, .74f, t));
            case Act.Close: return new(1 - Smooth(.05f, .32f, t), 0, weapon.Id == "rifle" ? 1 - Smooth(.32f, .5f, t) : 0, Smooth(.7f, 1, t), 0, -1);
            default: return new(0, 0, weapon.Id == "rifle" ? 0 : spent, weapon.Holds > 0 && _arms.Rounds.In == 0 ? 0 : 1, 0, -1);
        }
    }

    // ---- The hands

    private static Grasp On(in Matrix4x4 weapon, Vector3 at, Vector3 back, Vector3 fingers, string pose, float weight)
    {
        // The palm looks away from the back of the hand.
        var z = -Vector3.Normalize(Vector3.TransformNormal(fingers, weapon)); var y = Vector3.TransformNormal(back, weapon); y = Vector3.Normalize(y - z * Vector3.Dot(y, z)); var x = Vector3.Cross(y, z);
        return new(Vector3.Transform(at, weapon), Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)), pose, weight);
    }
    private static Grasp Mix(Grasp a, Grasp b, float t) => new(Vector3.Lerp(a.At, b.At, t), Quaternion.Slerp(a.Turn, b.Turn, t), t < .5f ? a.Pose : b.Pose, a.Weight + (b.Weight - a.Weight) * t);
    private static readonly Grasp Pocket = new(new(-.22f, -.46f, -.18f), Quaternion.CreateFromYawPitchRoll(0, -.9f, 0), "pinch", 1);

    /// <summary>Both hands. The left one is free, so that it can hold the torch, unless it is needed.</summary>
    public (Grasp Left, Grasp Right) At(float blend)
    {
        var weapon = _arms.Now!; var w = Weapon(blend); var (t, age) = Time(blend); var free = Pocket with { Weight = 0 };
        if (_arms.Act == Act.Bind) { float round = age * .16f; return (new(new(-.10f, -.20f, -.38f), Quaternion.CreateFromYawPitchRoll(-1.1f, .25f, .5f), "open", Smooth(0, 14, age)), new(new Vector3(-.04f + .06f * MathF.Sin(round), -.19f + .06f * MathF.Cos(round), -.36f), Quaternion.CreateFromYawPitchRoll(.9f, -.2f, round % MathF.Tau * .2f), "wrap", Smooth(0, 14, age))); }
        switch (weapon.Id)
        {
            case "rifle":
            {
                var stock = On(w, new(.010f, -.022f, .012f), new(1, -.35f, .25f), new(-.25f, -.30f, -1), "stock", 1); var fore = On(w, new(0, .012f, -.36f), new(-.35f, -1, 0), new(1, .1f, -.55f), "fore", 1);
                var parts = Parts(blend); var knob = On(w, Armory.Knob(parts), new(.8f, .6f, 0), new(-.5f, .1f, -1), "pinch", 1);
                float bolt = _arms.Act == Act.Fire ? Smooth(.18f, .3f, t) * (1 - Smooth(.84f, .97f, t)) : _arms.Act == Act.Open ? Smooth(.1f, .3f, t) * (1 - Smooth(.85f, 1, t)) : _arms.Act == Act.Close ? 1 - Smooth(.5f, .75f, t) : 0; var right = Mix(stock, knob, bolt);
                if (_arms.Act == Act.Insert) { var top = On(w, new(.012f, .085f, -.085f), new(.4f, 1, 0), new(-.3f, -.6f, -1), "pinch", 1); right = Mix(Mix(new(new(.24f, -.44f, -.16f), Quaternion.CreateFromYawPitchRoll(0, -.9f, 0), "pinch", 1), top, Smooth(.12f, .66f, t)), new(new(.24f, -.44f, -.16f), Quaternion.CreateFromYawPitchRoll(0, -.9f, 0), "pinch", 1), Smooth(.86f, 1, t)); }
                return (fore, right);
            }
            case "axe": { var right = On(w, default, new(.9f, 0, .3f), new(-.35f, 0, -1), "shaft", 1); bool two = _arms.Act is Act.Heavy or Act.Guard; return (two ? On(w, new(0, _arms.Act == Act.Heavy ? -.095f : .30f, 0), new(-.8f, 0, .5f), new(.5f, 0, -1), "shaft", _arms.Act == Act.Guard ? Smooth(0, 8, age) : Smooth(0, .14f, t) * (1 - Smooth(.7f, 1, t))) : free, right); }
            case "disturber": return (On(w, new(-.12f, 0, 0), new(-1, .2f, 0), new(.2f, .1f, -1), "cup", 1), On(w, new(.12f, 0, 0), new(1, .2f, 0), new(-.2f, .1f, -1), "cup", 1));
            case "dynamite": case "bottle": case "lamp":
            {
                var right = On(w, default, new(.9f, 0, .3f), new(-.35f, 0, -1), weapon.Id == "bottle" ? "bottle" : weapon.Id == "lamp" ? "shaft" : "stick", _arms.Act == Act.Throw ? 1 - Smooth(.5f, 1, t) : 1); if (_arms.Act != Act.Light || weapon.Id == "lamp") return (free, right);
                if (weapon.Id is "dynamite" or "bottle")
                {
                    // Two fingers bring the match from below, and are gone as soon as it hisses.
                    bool stick = weapon.Id == "dynamite"; var end = Vector3.Transform(stick ? Charge.Tip(1) : Flask.Tip, Matrix4x4.CreateTranslation(stick ? Charge.InHand : Flask.InHand) * w); var fingers = Vector3.Normalize(new Vector3(.55f, .62f, -.56f)); var match = On(Matrix4x4.Identity, end - fingers * .150f, new(-.75f, .60f, .28f), fingers, "pinch", 1); return (Mix(Pocket, match, Smooth(.05f, .55f, t) * (1 - Smooth(.86f, 1, t) * .5f)), right);
                }
                var tip = On(w, new(-.02f, .16f, 0), new(-.8f, .3f, .3f), new(.6f, .1f, -1), "pinch", 1); return (Mix(Pocket, tip, Smooth(.05f, .55f, t)), right);
            }
        }
        // Revolver and flare pistol: the right hand never leaves the grip, the left one opens, feeds and closes.
        var grip = On(w, default, new(.75f, .2f, .5f), new(-.45f, -.12f, -1), "pistol", 1); var barrel = On(w, new(-.012f, .055f, -.15f), new(-.9f, -.4f, 0), new(.5f, .1f, -1), "cup", 1);
        switch (_arms.Act)
        {
            case Act.Open: return (Mix(Pocket, barrel, Smooth(0, .35f, t)) with { Weight = Smooth(0, .2f, t) }, grip);
            case Act.Insert: { var mouth = On(w, new(-.004f, .098f, -.035f), new(-.4f, .9f, .4f), new(.35f, -.7f, -.8f), "pinch", 1); return (Mix(Mix(Pocket, mouth, Smooth(.1f, .7f, t)), Pocket, Smooth(.84f, 1, t)), grip); }
            case Act.Close: return (Mix(barrel, Pocket, Smooth(.4f, .8f, t)) with { Weight = 1 - Smooth(.55f, .9f, t) }, grip);
        }
        return (free, grip);
    }
}
