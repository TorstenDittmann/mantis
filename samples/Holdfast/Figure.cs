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
    private const int FingersL = 17, FingersR = 18;

    private static readonly Bone[] Skeleton =
    [
        B("root", -1, 0, 0), B("hips", 0, 0, .92f), B("spine", Hips, 0, .12f), B("chest", Spine, 0, .22f), B("head", Chest, 0, .3f),
        B("thigh.L", Hips, .1f, -.04f), B("shin.L", 5, 0, -Thigh), B("foot.L", 6, 0, -Shin),
        B("thigh.R", Hips, -.1f, -.04f), B("shin.R", 8, 0, -Thigh), B("foot.R", 9, 0, -Shin),
        B("arm.L", Chest, .19f, .18f), B("forearm.L", 11, 0, -UpperArm), B("hand.L", 12, 0, -Forearm),
        B("arm.R", Chest, -.19f, .18f), B("forearm.R", 14, 0, -UpperArm), B("hand.R", 15, 0, -Forearm),
        B("fingers.L", ArmL + 2, 0, -.082f), B("fingers.R", ArmR + 2, 0, -.082f)
    ];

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
        Stride(_phase - Floor(_phase), run, cycle, climber.Velocity.Y);
        var root = Matrix4x4.CreateRotationY(facing);
        var at = climber.Feet - Vector3.TransformNormal(Vector3.UnitZ, root) * _back;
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
                var hand = i == 0 ? step.Hands.Left : step.Hands.Right;
                var palm = Quaternion.CreateFromAxisAngle(Vector3.UnitY, i == 0 ? -PI / 2 : PI / 2);
                var grip = Quaternion.CreateFromYawPitchRoll(facing, -PI / 2, 0) * palm;
                hold = new(hand, grip);
            }
            _goals[2 + i] = _reach[i].Update(hold, Dt);
        }
        _ik.Solve(_now.AsSpan(), Placement, _goals);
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
        float sway = .018f * Sin(Tau * u) * go, lean = Mix(.03f, .2f, run) * go - _dip * 1.1f, swing = Mix(.4f, .85f, run) * Cos(Tau * u) * go;
        float elbow = Mix(.18f, 1.25f, run * go), twist = .16f * Cos(Tau * u) * go * (.6f + run);

        // In the air one knee comes up and the arms open. Going down, the legs reach for the ground.
        float down = Smooth(-rise / 5);
        left = Vector3.Lerp(left, new(.11f, Mix(.4f, .16f, down), Mix(.16f, .1f, down)), _flying);
        right = Vector3.Lerp(right, new(-.11f, Mix(.18f, .22f, down), Mix(-.26f, -.1f, down)), _flying);
        hip = Mix(hip, .9f, _flying);
        // Hanging, the legs dangle, with a little life in them.
        float dangle = .03f * Sin(_breath * 2 + _phase * 5);
        left = Vector3.Lerp(left, new(.09f, .13f + dangle, .06f), _holding);
        right = Vector3.Lerp(right, new(-.09f, .2f - dangle, .12f), _holding);
        hip = Mix(hip, .93f, _holding);
        swing *= 1 - Max(_flying, _holding);
        lean = Mix(Mix(lean, .1f, _flying), .02f, _holding);

        Skeleton.CopyTo(_now, 0);
        _now[Hips] = _now[Hips] with { Translation = new(sway, hip, 0), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -_lean) };
        _now[Spine] = _now[Spine] with { Rotation = Quaternion.CreateFromYawPitchRoll(twist * .5f, lean * .6f, 0) };
        float breath = Sin(_breath) * (1 - go) * (1 - Max(_holding, _flying));
        _now[Chest] = _now[Chest] with
        {
            Translation = Skeleton[Chest].Translation + Vector3.UnitY * (.006f * breath),
            Rotation = Quaternion.CreateFromYawPitchRoll(twist * .5f, lean * .4f - .012f * breath, 0)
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
            float open = Mix(.12f, .75f, _flying) * (1 - .5f * _holding);
            _now[arm] = _now[arm] with { Rotation = Quaternion.CreateFromYawPitchRoll(0, -forward - Mix(.02f, .5f, _flying) + .25f * run * go, side * open) };
            _now[arm + 1] = _now[arm + 1] with { Rotation = Pitch(-bend - .5f * _flying) };
            // Curl on the run, extend for a catch. IK takes over the wrist when attached.
            int fingers = arm == ArmL ? FingersL : FingersR;
            float curl = (.24f + .48f * run * go) * (1 - _flying) * (1 - _holding);
            _now[fingers] = _now[fingers] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -side * curl) };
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
            On(arm, o => shape.Limb(o, o - Vector3.UnitY * UpperArm, .068f, .052f, coat));
            On(arm + 1, o =>
            {
                shape.Limb(o, o - Vector3.UnitY * (Forearm - .05f), .052f, .042f, coat);
                shape.Lathe(o - Vector3.UnitY * (Forearm - .01f), Vector3.UnitY, 12, _ => leather, 1, (.036f, 0), (.045f, .01f), (.049f, .07f), (.04f, .08f));
            });
            int side = arm == ArmL ? 1 : -1;
            On(arm + 2, o =>
            {
                // A glove narrowing into the cuff, with the ball of the thumb on the palm side.
                shape.Lathe(o, Vector3.UnitY, 16, _ => leather, 1.68f, (0, -.095f), (.023f, -.084f), (.027f, -.061f), (.025f, -.033f), (.021f, .02f));
                var thumb = o + new Vector3(-.017f * side, -.057f, .043f);
                shape.Limb(o + new Vector3(0, -.024f, .018f), thumb, .022f, .014f, leather);
                shape.Limb(thumb, o + new Vector3(-.023f * side, -.089f, .048f), .014f, .012f, leather);
            });
            On(arm == ArmL ? FingersL : FingersR, o =>
            {
                ReadOnlySpan<float> lengths = [.068f, .076f, .069f, .052f];
                for (int i = 0; i < lengths.Length; i++)
                {
                    var baseAt = o + new Vector3(0, i == 3 ? .006f : 0, (.0315f - i * .021f));
                    var joint = baseAt - Vector3.UnitY * (lengths[i] * .54f);
                    var tip = baseAt + new Vector3(-.012f * side, -lengths[i], (.0015f - i * .001f));
                    shape.Limb(baseAt, joint, .012f, .0105f, leather);
                    shape.Limb(joint, tip, .0105f, .009f, leather);
                }
            });
        }
        return new(shape.Mesh(new(Vector4.One, 0, .78f)), Skeleton, [.. Enumerable.Range(0, Skeleton.Length)], [.. bind.Select(p => Matrix4x4.CreateTranslation(-p))], [.. weights], []);
    }
}
