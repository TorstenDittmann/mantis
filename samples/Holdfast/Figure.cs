using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The climber as it is seen. The strides, the hanging and the pull-ups are made from the capsule's speed and mode, and IK puts
/// the feet on the stones and the hands on the ledge. It reads the simulation and never changes it.
/// </summary>
internal sealed class Figure
{
    private const int Hips = 1, Spine = 2, Chest = 3, Head = 4, ThighL = 5, ThighR = 8, ArmL = 11, ArmR = 14;
    private const float Dt = Physics3D.TickSeconds, Thigh = .42f, Shin = .4f, Ankle = .06f, UpperArm = .3f, Forearm = .28f;
    private const int FingersL = 17, FingersR = FingersL + 10;
    // The knuckles sit on a shallow arc. Finger lengths exclude the rounded leather at the tips.
    private static readonly (string Name, float Root, float Across, float Length, float Radius)[] Digits =
    [
        ("index",  .083f,  .031f, .066f, .0117f),
        ("middle", .086f,  .010f, .074f, .0122f),
        ("ring",   .082f, -.011f, .069f, .0114f),
        ("little", .074f, -.030f, .054f, .0100f),
        ("thumb",  .031f,  .025f, .065f, .0145f)
    ];

    private static readonly Bone[] Skeleton =
    [
        B("root", -1, 0, 0), B("hips", 0, 0, .92f), B("spine", Hips, 0, .12f), B("chest", Spine, 0, .22f), B("head", Chest, 0, .3f),
        B("thigh.L", Hips, .1f, -.04f), B("shin.L", 5, 0, -Thigh), B("foot.L", 6, 0, -Shin),
        B("thigh.R", Hips, -.1f, -.04f), B("shin.R", 8, 0, -Thigh), B("foot.R", 9, 0, -Shin),
        B("arm.L", Chest, .19f, .18f), B("forearm.L", 11, 0, -UpperArm), B("hand.L", 12, 0, -Forearm),
        B("arm.R", Chest, -.19f, .18f), B("forearm.R", 14, 0, -UpperArm), B("hand.R", 15, 0, -Forearm),
        .. Hand(ArmL + 2, FingersL, "L"), .. Hand(ArmR + 2, FingersR, "R")
    ];

    private static IEnumerable<Bone> Hand(int wrist, int first, string suffix)
    {
        for (int i = 0; i < Digits.Length; i++)
        {
            var d = Digits[i];
            yield return new($"{d.Name}.{suffix}", wrist, new(0, -d.Root, d.Across), Quaternion.Identity, Vector3.One);
            yield return B($"{d.Name}.tip.{suffix}", first + i * 2, 0, -.55f * d.Length);
        }
    }

    public static SkinnedModel Rig { get; } = Dress();

    private readonly RigidWorld _world;
    private readonly BodyIk _ik = new(Rig, "hips", ["spine", "chest"],
    [
        new("left foot", "thigh.L", "shin.L", "foot.L", Vector3.UnitZ) { Contact = new(0, -Ankle, .05f) },
        new("right foot", "thigh.R", "shin.R", "foot.R", Vector3.UnitZ) { Contact = new(0, -Ankle, .05f) },
        new("left hand", "arm.L", "forearm.L", "hand.L", new(.5f, -.6f, -.6f)) { Contact = new(-.024f, -.07f, 0) },
        new("right hand", "arm.R", "forearm.R", "hand.R", new(-.5f, -.6f, -.6f)) { Contact = new(.024f, -.07f, 0) }
    ]);
    private readonly FootPlanter _feet;
    private readonly LimbReach[] _reach = [new(2, .16f), new(3, .16f)];
    private readonly IkGoal[] _goals = new IkGoal[4];
    private Bone[] _before = new Bone[Skeleton.Length], _now = new Bone[Skeleton.Length];
    private Matrix4x4 _placedBefore = Matrix4x4.Identity;
    private float _phase, _pace, _air, _flying, _holding, _back, _dip, _dipSpeed, _lean, _facing, _breath;
    private readonly float[] _plant = new float[2];
    private Vector3 _rim;
    private bool _onRim;
    private int _reaching;
    private float _from, _to, _transfer, _support, _sink, _pull;

    /// <summary>Where the rig stands, and its solved pose, for this tick and the one before.</summary>
    public Matrix4x4 Placement { get; private set; } = Matrix4x4.Identity;
    public ReadOnlySpan<Bone> Before => _before;
    public ReadOnlySpan<Bone> Now => _now;
    public Matrix4x4 PlacementAt(float blend) => Matrix4x4.Lerp(_placedBefore, Placement, blend);
    /// <summary>How often a foot has come down, for the sound of steps.</summary>
    public int Steps { get; private set; }

    public Figure(RigidWorld world, CharacterCapsule climber, float facing)
    {
        _world = world;
        _feet = new(_ik, ["left foot", "right foot"]);
        Reset(climber, facing);
    }

    public void Reset(CharacterCapsule climber, float facing)
    {
        _phase = _pace = _air = _flying = _holding = _back = _dip = _dipSpeed = _lean = _breath = 0;
        _onRim = false;
        _sink = _pull = _support = 0;
        _reaching = -1;
        Array.Clear(_plant);
        _facing = facing;
        _feet.Reset();
        foreach (var r in _reach) r.Reset();
        Update(climber, default, facing);
        _now.CopyTo(_before, 0);
        _placedBefore = Placement;
    }

    public void Update(CharacterCapsule climber, TraversalStep step, float facing)
    {
        (_before, _now) = (_now, _before);
        _placedBefore = Placement;
        bool attached = climber.Mode != TraversalMode.Walking;
        bool grounded = climber.Grounded && !attached;
        // The speed over the ground it stands on is what the legs have to make.
        var carried = climber.Ground >= 0 && grounded ? Speed(climber.Ground, climber.Feet) : default;
        var own = climber.Velocity - carried;
        float speed = grounded ? Sqrt(own.X * own.X + own.Z * own.Z) : _pace;
        _pace += Math.Clamp(speed - _pace, -14 * Dt, 14 * Dt);
        if (grounded && _air > .2f) _dipSpeed -= Min(3.2f, _air * 3.4f);
        _air = grounded || attached ? 0 : _air + Dt;
        // Stepping off a stair is still walking. Only a longer fall lets go of the ground.
        _flying += Math.Clamp((_air > .1f ? 1 : 0) - _flying, -8 * Dt, 7 * Dt);
        _holding += Math.Clamp((attached ? 1 : 0) - _holding, -6 * Dt, 9 * Dt);
        _back += Math.Clamp((attached ? .1f : 0) - _back, -.8f * Dt, .8f * Dt);
        // Knees give way after a drop and push back up.
        _dipSpeed += (-_dip * 170 - _dipSpeed * 17) * Dt;
        _dip = Math.Clamp(_dip + _dipSpeed * Dt, -.32f, .05f);
        float turn = IEEERemainder(facing - _facing, Tau);
        _facing = facing;
        _lean += (Math.Clamp(turn * _pace * 1.1f, -.22f, .22f) - _lean) * .12f;

        float run = Smooth((_pace - 1.2f) / 1.6f), cycle = 1.02f + (.68f - 1.02f) * run, was = _phase;
        if (grounded) _phase += Dt / cycle * Smooth(_pace / .5f);
        if (Floor(_phase * 2) > Floor(was * 2) && _pace > .5f) Steps++;
        _phase -= Floor(_phase / 1024) * 1024;

        _breath = (_breath + Dt * (1.7f + .4f * _pace)) % Tau;
        Traverse(climber, step.Hands);
        Stride(_phase - Floor(_phase), run, cycle, climber.Velocity.Y);
        var root = Matrix4x4.CreateRotationY(facing);
        var at = climber.Feet - Vector3.TransformNormal(Vector3.UnitZ, root) * _back - Vector3.UnitY * _sink;
        root.Translation = at;
        _feet.Update(_now, root, Ground, !attached && _air < .12f, Dt);
        Placement = _feet.Placement;
        for (int i = 0; i < 2; i++) _goals[i] = _feet.Goals[i];
        for (int i = 0; i < 2; i++)
        {
            JointPose? hold = null;
            if (attached && step.Hands.Holding)
            {
                // Turn each palm down on the stone, with both thumbs facing in.
                var wall = step.Hands.Normal;
                var across = new Vector3(wall.Z, 0, -wall.X);
                float clear = i == _reaching ? Sin(PI * _transfer) : 0;
                var hand = (i == 0 ? step.Hands.Left : step.Hands.Right) + across * _plant[i];
                hand += (Vector3.UnitY * .048f + wall * .026f) * clear;
                var palm = Quaternion.CreateFromAxisAngle(Vector3.UnitY, i == 0 ? -PI / 2 : PI / 2);
                float yaw = Atan2(-wall.X, -wall.Z) - Atan2(_plant[i], .41f);
                var grip = Quaternion.CreateFromYawPitchRoll(yaw, -PI / 2 - .19f * clear, 0) * palm;
                hold = new(hand, grip);
            }
            _goals[2 + i] = _reach[i].Update(hold, Dt);
        }
        _ik.Solve(_now.AsSpan(), Placement, _goals);
    }

    // A shimmy moves the capsule continuously. Keep one glove on the same spot on the
    // stone while the other passes it, carrying both along as the wall tilts.
    private void Traverse(CharacterCapsule climber, HandContacts hands)
    {
        bool hanging = climber.Mode == TraversalMode.Hanging && hands.Holding;
        if (climber.Mode == TraversalMode.Mantling) _pull = Min(1, _pull + Dt / .62f);
        else if (_holding == 0 || hanging) _pull = 0;
        // Keep the shoulders close to the height of this low rim so the wrists can
        // bear weight without folding the hands back against the forearms.
        float depth = hanging ? Math.Clamp(1.435f - (hands.Left.Y - climber.Feet.Y), 0, .32f) : 0;
        _sink += Math.Clamp((depth - _sink) * .19f, -.019f, .045f);
        if (!hands.Holding || !_onRim)
        {
            _rim = hands.Left;
            Array.Clear(_plant);
            _reaching = -1;
        }
        _onRim = hands.Holding;
        if (hanging)
        {
            var tangent = new Vector3(hands.Normal.Z, 0, -hands.Normal.X);
            float advance = Vector3.Dot(hands.Left - _rim, tangent);
            _rim = hands.Left;
            for (int i = 0; i < 2; i++) _plant[i] = Math.Clamp(_plant[i] - advance, -.20f, .20f);
            if (_reaching < 0 && Abs(advance) > .001f)
            {
                int lead = advance < 0 ? 0 : 1;
                int next = (_plant[lead] - _plant[1 - lead]) * advance > 0 ? 1 - lead : lead;
                if (Abs(_plant[next]) > .08f || Abs(_plant[0] - _plant[1]) < .01f)
                {
                    _reaching = next;
                    _transfer = 0;
                    _from = _plant[next];
                    _to = Math.Clamp(advance * 9, -.14f, .14f);
                }
            }
            if (_reaching >= 0)
            {
                _transfer = Min(1, _transfer + Dt / .17f);
                _plant[_reaching] = Mix(_from, _to, Smooth(_transfer));
                if (_transfer == 1) _reaching = -1;
            }
        }
        else _reaching = -1;
        float loaded = _reaching < 0 ? 0 : (_reaching == 0 ? -1 : 1) * Sin(PI * _transfer);
        _support += (loaded - _support) * .31f;
    }

    private Vector3 Speed(int body, Vector3 at)
    {
        var b = _world[body];
        return b.Velocity + Vector3.Cross(b.AngularVelocity, at - b.CenterOfMass);
    }

    private bool Ground(Vector3 point, float up, float down, out GroundHit hit)
    {
        if (_world.CastRay(point + Vector3.UnitY * up, point - Vector3.UnitY * down, out var ray) && ray.Normal.Y > .5f)
        {
            hit = new(ray.Point.Y, ray.Normal, Speed(ray.Body, ray.Point));
            return true;
        }
        hit = default;
        return false;
    }

    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static float Mix(float a, float b, float t) => a + (b - a) * t;

    // The pose in rig space, facing +Z, before IK. Everything is a blend of standing, walking, running, flying and hanging.
    private void Stride(float u, float run, float cycle, float rise)
    {
        float go = Smooth(_pace / .7f), stance = Mix(.6f, .36f, run), stride = _pace * stance * cycle, lift = Mix(.09f, .24f, run);
        Vector3 Foot(float side, float p)
        {
            p -= Floor(p);
            float along, height = 0;
            if (p < stance) along = stride * (.5f - p / stance);
            else
            {
                float q = (p - stance) / (1 - stance), tangent = -stride * (1 - stance) / stance;
                along = stride * (q * q * (3 - 2 * q) - .5f) + tangent * q * (1 - q) * (1 - 2 * q);
                height = lift * Sin(PI * q) * Sin(PI * Pow(q, .75f));
            }
            var moving = new Vector3(side * Mix(.09f, .07f, run), Ankle + height, along);
            return Vector3.Lerp(new(side * .115f, Ankle, -side * .04f), moving, go);
        }
        Vector3 left = Foot(1, u), right = Foot(-1, u + .5f);
        float hip = Mix(.9f, Mix(.875f, .84f, run) - Mix(.016f, .035f, run) * Cos(4 * PI * u + .5f), go) + _dip;
        var (lag, drive) = SinCos(Tau * u);
        float sway = .023f * lag * go, lean = Mix(.03f, .19f, run) * go - _dip * 1.1f;
        float swing = Mix(.37f, .71f, run) * drive * go;
        float elbow = Mix(.24f, 1.41f, run * go), twist = .13f * drive * go * (.6f + run);

        // In the air one knee comes up and the arms open. Going down, the legs reach for the ground.
        float down = Smooth(-rise / 5);
        left = Vector3.Lerp(left, new(.11f, Mix(.4f, .16f, down), Mix(.16f, .1f, down)), _flying);
        right = Vector3.Lerp(right, new(-.11f, Mix(.18f, .22f, down), Mix(-.26f, -.1f, down)), _flying);
        hip = Mix(hip, .9f, _flying);
        // Brace with the opposite leg. Lead with one knee over the lip, then bring
        // the other leg through as the torso comes upright.
        float dangle = .03f * Sin(_breath * 2 + _phase * 5) + .061f * _support;
        float push = Sin(PI * _pull), step = Sin(PI * Smooth((_pull - .35f) / .65f));
        left = Vector3.Lerp(left, new(.09f, .16f + dangle + .30f * push, .018f + .17f * push), _holding);
        right = Vector3.Lerp(right, new(-.09f, .21f - dangle + .17f * step, .066f - .15f * push), _holding);
        hip = Mix(hip, .92f - .10f * push + .02f * Abs(_support), _holding);
        sway = Mix(sway, .036f * _support, _holding);
        twist = Mix(twist, .14f * _support + .15f * push, _holding);
        swing *= 1 - Max(_flying, _holding);
        lean = Mix(Mix(lean, .12f, _flying), .082f + .43f * push, _holding);

        Skeleton.CopyTo(_now, 0);
        _now[Hips] = _now[Hips] with { Translation = new(sway, hip, 0), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -_lean + .067f * _support) };
        _now[Spine] = _now[Spine] with { Rotation = Quaternion.CreateFromYawPitchRoll(twist * .5f, lean * .6f, 0) };
        float breath = Sin(_breath) * (1 - go * (1 - _holding)) * (1 - _flying);
        _now[Chest] = _now[Chest] with
        {
            Translation = Skeleton[Chest].Translation + Vector3.UnitY * (.006f * breath),
            Rotation = Quaternion.CreateFromYawPitchRoll(twist * .5f, lean * .4f - .012f * breath, -.11f * _support)
        };
        _now[Head] = _now[Head] with { Rotation = Quaternion.CreateFromYawPitchRoll(-twist * .8f, -lean * .8f - .25f * _holding, 0) };
        Leg(ThighL, left, 1);
        Leg(ThighR, right, -1);
        Arm(ArmL, -swing, elbow, 1);
        Arm(ArmR, swing, elbow, -1);

        void Leg(int thigh, Vector3 ankle, float side)
        {
            var hips = new Vector3(sway, hip, 0) + Skeleton[thigh].Translation;
            var leg = TwoBonePose.Solve(hips, ankle with { X = hips.X }, Vector3.UnitZ, Thigh, Shin);
            static float Down(Vector3 d) => Atan2(-d.Z, -d.Y);
            float upper = Down(leg.Joint - hips), lower = Down(leg.End - leg.Joint);
            float toes = Mix(0, .5f, Max(_flying, _holding));
            _now[thigh] = _now[thigh] with { Rotation = Pitch(upper) };
            _now[thigh + 1] = _now[thigh + 1] with { Rotation = Pitch(lower - upper) };
            _now[thigh + 2] = _now[thigh + 2] with { Rotation = Pitch(-lower + toes) };
        }
        void Arm(int arm, float forward, float bend, float side)
        {
            // The upper arm leads. The elbow closes on the forward swing and the
            // wrist follows a little later, instead of drawing a fixed arc.
            float pump = -side * (.74f * drive + .67f * lag) * go;
            float loose = 1 - Max(_flying, _holding);
            float lift = .018f * pump * loose + .013f * _support * side + .004f * breath;
            float open = Mix(.14f, .62f + .16f * side, _flying) * (1 - .5f * _holding);
            float pitch = -forward - .04f + .15f * run * go;
            pitch = Mix(pitch, -.45f + .37f * side, _flying);
            pitch = Mix(pitch, -.14f - .33f * push * side, _holding);
            bend += loose * (pump * Mix(.15f, .24f, run) + .048f * breath);
            bend = Mix(bend, .72f - side * .24f, _flying);
            bend = Mix(bend, .48f + .38f * push, _holding);
            _now[arm] = _now[arm] with
            {
                Translation = Skeleton[arm].Translation + Vector3.UnitY * lift,
                Rotation = Quaternion.CreateFromYawPitchRoll(-side * .10f * pump * loose, pitch, side * open)
            };
            _now[arm + 1] = _now[arm + 1] with { Rotation = Quaternion.CreateFromYawPitchRoll(-side * .12f * run * go, -bend, 0) };
            float wrist = .13f * lag * side * go * loose + .16f * _flying - .046f * breath;
            _now[arm + 2] = _now[arm + 2] with { Rotation = Quaternion.CreateFromYawPitchRoll(-.12f * side, wrist, -.055f * side) };
            // Curl on the run, extend for a catch. IK takes over the wrist when attached.
            int fingers = arm == ArmL ? FingersL : FingersR;
            float fist = loose * (1 + .08f * pump);
            for (int i = 0; i < 4; i++)
            {
                float curl = fist * (.21f + .092f * i + .48f * run * go);
                float spread = (i - 1.5f) * (.025f + .07f * (1 - fist));
                Bend(i, spread, .14f + curl, 0, .088f + curl * 1.34f);
            }
            // Oppose the thumb over a loose fist. Open the web on a catch and
            // plant its pad alongside the index finger on the stone.
            Bend(4, -.81f + .33f * fist, .17f + .48f * fist, .32f + .36f * fist, -.05f + .23f * fist);

            void Bend(int digit, float spread, float baseCurl, float inward, float tipCurl)
            {
                int joint = fingers + digit * 2;
                _now[joint] = _now[joint] with { Rotation = Quaternion.CreateFromYawPitchRoll(0, spread, -side * baseCurl) };
                _now[joint + 1] = _now[joint + 1] with { Rotation = Quaternion.CreateFromYawPitchRoll(0, inward, -side * tipCurl) };
            }
        }
    }

    private static Quaternion Pitch(float angle) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle);

    private static Bone B(string name, int parent, float x, float y) => new(name, parent, new(x, y, 0), Quaternion.Identity, Vector3.One);

    // Boots, trousers, a coat, a red scarf and a pack, wrapped around the bones.
    private static SkinnedModel Dress()
    {
        var bind = new Vector3[Skeleton.Length];
        for (int i = 1; i < bind.Length; i++) bind[i] = Skeleton[i].Translation + bind[Skeleton[i].Parent];
        var shape = new Shape();
        var weights = new List<SkinWeights>();
        Vector4 coat = Shape.Rgb(.5f, .2f, .055f), dark = Shape.Rgb(.07f, .06f, .055f), cloth = Shape.Rgb(.13f, .12f, .11f), skin = Shape.Rgb(.58f, .34f, .22f), red = Shape.Rgb(.66f, .045f, .03f),
            leather = Shape.Rgb(.2f, .09f, .04f), hair = Shape.Rgb(.055f, .035f, .025f), brass = Shape.Rgb(.75f, .5f, .16f);
        void On(int bone, Action<Vector3> build)
        {
            build(bind[bone]);
            while (weights.Count < shape.Count) weights.Add(new(bone, 0, 0, 0, Vector4.UnitX));
        }
        On(Hips, o =>
        {
            shape.Lathe(o, Vector3.UnitY, 20, p => p < 5 ? coat : leather, .72f, (.0f, -.13f), (.13f, -.13f), (.168f, -.1f), (.168f, -.04f), (.152f, .08f), (.158f, .085f), (.158f, .135f), (.13f, .14f));
            shape.Box(o + new Vector3(0, .11f, .115f), new(.05f, .045f, .02f), brass);
        });
        On(Spine, o => shape.Lathe(o, Vector3.UnitY, 20, _ => coat, .7f, (.0f, -.04f), (.142f, -.02f), (.15f, .1f), (.172f, .24f), (.12f, .3f)));
        On(Chest, o =>
        {
            shape.Lathe(o, Vector3.UnitY, 20, _ => coat, .68f, (.12f, -.06f), (.172f, 0), (.19f, .1f), (.18f, .2f), (.1f, .27f), (0, .28f));
            // The scarf, the pack and its rolled blanket.
            shape.Lathe(o + new Vector3(0, .235f, .005f), new(0, 1, .12f), 18, _ => red, .92f, (.06f, 0), (.098f, .0f), (.112f, .04f), (.1f, .085f), (.065f, .1f));
            shape.Block(o + new Vector3(.05f, .12f, .13f), new(.055f, .24f, .03f), .01f, 0, red, 1, Quaternion.CreateFromYawPitchRoll(0, -.15f, .16f));
            shape.Block(o + new Vector3(0, .06f, -.2f), new(.27f, .34f, .16f), .035f, .01f, leather, 2);
            shape.Block(o + new Vector3(0, .02f, -.295f), new(.18f, .17f, .05f), .018f, 0, Shape.Rgb(.27f, .13f, .06f), 3);
            shape.Limb(o + new Vector3(-.17f, .27f, -.2f), o + new Vector3(.17f, .27f, -.2f), .062f, .062f, Shape.Rgb(.15f, .16f, .1f));
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            {
                shape.Block(o + new Vector3(side * .105f, .12f, .118f), new(.035f, .27f, .018f), .006f, 0, leather, 4, Pitch(-.18f));
                // Two straps bind the bedroll and buckle over the pack flap.
                shape.Lathe(o + new Vector3(side * .094f, .27f, -.2f), Vector3.UnitX, 16, _ => dark, 1, (.061f, -.015f), (.066f, -.013f), (.066f, .013f), (.061f, .015f));
                shape.Block(o + new Vector3(side * .094f, .117f, -.282f), new(.027f, .17f, .016f), .004f, 0, dark, 6);
                shape.Box(o + new Vector3(side * .094f, .143f, -.293f), new(.037f, .03f, .01f), brass);
            }
            shape.Block(o + new Vector3(0, .079f, -.322f), new(.19f, .06f, .022f), .008f, 0, leather, 7);
            shape.Box(o + new Vector3(0, .055f, -.335f), new(.024f, .026f, .008f), brass);
        });
        On(Head, o =>
        {
            shape.Limb(o + new Vector3(0, -.05f, 0), o + new Vector3(0, .05f, .01f), .05f, .05f, skin);
            shape.Lathe(o + new Vector3(0, .13f, .012f), new(0, 1, .08f), 20, _ => skin, .88f, (.0f, -.12f), (.05f, -.105f), (.078f, -.06f), (.092f, 0), (.09f, .06f), (.06f, .11f), (0, .125f));
            shape.Lathe(o + new Vector3(0, .15f, -.012f), new(0, 1, -.2f), 20, _ => hair, 1.06f, (.075f, -.07f), (.103f, -.03f), (.106f, .03f), (.085f, .09f), (.045f, .12f), (0, .128f));
            // Folded wool cap, tipped back above the eyes.
            shape.Lathe(o + new Vector3(0, .158f, -.012f), new(0, 1, -.27f), 24, p => p < 4 ? Shape.Rgb(.032f, .105f, .108f) : Shape.Rgb(.018f, .066f, .077f), 1.08f,
                (.095f, -.021f), (.113f, -.019f), (.115f, .016f), (.11f, .023f), (.108f, .024f), (.106f, .061f), (.085f, .104f), (.048f, .134f), (0, .14f));
            shape.Limb(o + new Vector3(0, .11f, .098f), o + new Vector3(0, .135f, .094f), .014f, .009f, skin);
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            {
                shape.Limb(o + new Vector3(side * .034f, .142f, .087f), o + new Vector3(side * .034f, .148f, .087f), .009f, .009f, dark);
                shape.Limb(o + new Vector3(side * .087f, .093f, .014f), o + new Vector3(side * .091f, .123f, .009f), .014f, .018f, skin);
            }
            shape.Limb(o + new Vector3(-.016f, .079f, .079f), o + new Vector3(.016f, .079f, .079f), .0035f, .0035f, leather);
        });
        foreach (int thigh in (ReadOnlySpan<int>)[ThighL, ThighR])
        {
            On(thigh, o => shape.Limb(o, o - Vector3.UnitY * Thigh, .088f, .062f, cloth));
            On(thigh + 1, o =>
            {
                shape.Limb(o, o - Vector3.UnitY * (Shin - .02f), .062f, .05f, cloth);
                shape.Lathe(o - Vector3.UnitY * Shin, Vector3.UnitY, 14, _ => leather, 1, (.05f, 0), (.06f, .02f), (.07f, .2f), (.075f, .21f), (.06f, .22f));
            });
            On(thigh + 2, o =>
            {
                shape.Limb(o + new Vector3(0, -.012f, -.035f), o + new Vector3(0, -.022f, .12f), .05f, .04f, leather);
                shape.Block(o + new Vector3(0, -.05f, .04f), new(.095f, .024f, .27f), .008f, 0, dark, 5);
            });
        }
        foreach (int arm in (ReadOnlySpan<int>)[ArmL, ArmR])
        {
            int side = arm == ArmL ? 1 : -1;
            var piping = Shape.Rgb(.42f, .205f, .078f);
            var shade = Shape.Rgb(.31f, .099f, .029f);
            var hide = Shape.Rgb(.115f, .051f, .025f);
            // Cut a single sleeve from wrist to shoulder. The gathered cloth over the
            // elbow shares both bones so the outer seam stays smooth when the arm bends.
            var sleeve = new (float Radius, float Along)[]
            {
                (.036f, -.246f), (.044f, -.206f), (.047f, -.197f), (.051f, -.191f),
                (.05f, -.178f), (.046f, -.17f), (.05f, -.158f), (.058f, -.095f),
                (.059f, -.065f), (.057f, -.049f), (.054f, -.031f), (.057f, -.014f),
                (.058f, 0), (.056f, .018f), (.053f, .035f), (.058f, .047f), (.06f, .061f),
                (.055f, .072f), (.062f, .093f), (.068f, .17f), (.068f, .222f), (.066f, .234f),
                (.074f, .239f), (.076f, .278f), (.07f, .317f), (.046f, .352f), (0, .362f)
            };
            const int sides = 16;
            shape.Lathe(bind[arm + 1], Vector3.UnitY, sides, p => p is 2 or 5 or 10 or 14 or 17 or 21 ? shade : coat, 1.075f, sleeve);
            foreach (var ring in sleeve)
            {
                float lower = Smooth(.5f - ring.Along / .13f);
                for (int i = 0; i <= sides; i++) weights.Add(new(arm, arm + 1, 0, 0, new(1 - lower, lower, 0, 0)));
            }
            On(arm + 1, o =>
            {
                var cuff = o - Vector3.UnitY * Forearm;
                shape.Lathe(cuff, Vector3.UnitY, 16, p => p is 4 or 9 ? piping : leather, 1.05f,
                    (.018f, -.013f), (.035f, -.011f), (.043f, -.005f), (.044f, .001f),
                    (.043f, .005f), (.043f, .01f), (.042f, .03f), (.047f, .056f),
                    (.052f, .07f), (.052f, .075f), (.048f, .079f), (.039f, .078f));
                shape.Lathe(cuff, Vector3.UnitY, 16, _ => hide, 1.05f,
                    (.041f, .017f), (.046f, .019f), (.048f, .04f), (.042f, .043f));
                shape.Block(cuff + new Vector3(.045f * side, .03f, 0), new(.009f, .025f, .023f), .003f, 0, brass, 5);
                shape.Box(cuff + new Vector3(.05f * side, .03f, 0), new(.002f, .015f, .012f), hide);
            });
            On(arm + 2, o =>
            {
                // A padded heel under the cuff, the thenar pad and a reinforcement across
                // the back of the knuckles. Both ends of the wrist overlap under the strap.
                shape.Lathe(o, Vector3.UnitY, 16, p => p < 2 ? hide : leather, 1.72f,
                    (0, -.093f), (.017f, -.089f), (.024f, -.078f), (.0265f, -.061f),
                    (.024f, -.039f), (.020f, -.011f), (.021f, .015f), (.015f, .027f), (0, .029f));
                shape.Lathe(o, Vector3.UnitY, 16, _ => leather, 1.19f,
                    (0, -.047f), (.022f, -.03f), (.026f, -.011f), (.028f, .011f), (0, .031f));
                shape.Limb(o + new Vector3(-.008f * side, -.024f, .012f),
                    o + new Vector3(-.012f * side, -.052f, .026f), .016f, .015f, leather);
                shape.Lathe(o + new Vector3(.011f * side, 0, 0), Vector3.UnitY, 16,
                    p => p is 1 or 4 ? piping : hide, 2.08f,
                    (0, -.083f), (.014f, -.078f), (.017f, -.073f), (.018f, -.059f), (.017f, -.052f), (0, -.042f));
            });
            for (int i = 0; i < Digits.Length; i++)
            {
                int bone = (arm == ArmL ? FingersL : FingersR) + i * 2;
                float r = Digits[i].Radius, upper = Digits[i].Length * .55f, lower = Digits[i].Length - upper;
                On(bone, o => shape.Lathe(o, Vector3.UnitY, 10, p => p is 3 or 7 ? hide : leather, .94f,
                    (0, -upper - .9f * r), (.78f * r, -upper - .55f * r), (.97f * r, -upper),
                    (.9f * r, -upper + .62f * r), (.95f * r, -.5f * upper), (1.1f * r, 0),
                    (1.22f * r, r), (.92f * r, 1.57f * r), (0, 2 * r)));
                On(bone + 1, o => shape.Lathe(o, Vector3.UnitY, 10, p => p < 3 ? piping : leather, .94f,
                    (0, -lower - .78f * r), (.6f * r, -lower - .6f * r), (.84f * r, -lower),
                    (.88f * r, -.64f * lower), (.84f * r, -.52f * lower), (.96f * r, 0),
                    (.74f * r, .62f * r), (0, .93f * r)));
            }
        }
        return new(shape.Mesh(new(Vector4.One, 0, .78f)), Skeleton, [.. Enumerable.Range(0, Skeleton.Length)], [.. bind.Select(p => Matrix4x4.CreateTranslation(-p))], [.. weights], []);
    }
}
