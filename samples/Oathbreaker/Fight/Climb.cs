using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using static System.MathF;

namespace MantisProject;

/// <summary>An edge that hands can hold.</summary>
/// <param name="Normal">From the wall toward the body.</param>
/// <param name="Edge">The point of the edge right in front of the body.</param>
/// <param name="Gap">Metres between the body and the wall.</param>
/// <param name="Rise">Metres from the feet up to the edge.</param>
internal readonly record struct Ledge(Vector3 Normal, Vector3 Edge, float Gap, float Rise);

/// <summary>
/// One climb: run up, leap, hang by the hands and pull up over the edge. <see cref="CharacterMotor.Move"/> holds the body to
/// the wall and keeps it out of the stone. The hands and feet lie on the stone itself: each stays where it is until it moves on.
/// </summary>
internal sealed class Climb
{
    public enum Part : byte { Near, Gather, Air, Hang, Over, Done, Lost }

    /// <summary>The highest edge that a leap from the ground reaches, and the lowest one worth a climb.</summary>
    public const float Tallest = 3.35f, Least = .37f;
    private static readonly ClimbSettings Body = new() { StepHeight = .35f, MantleHeight = 1.15f, ShoulderHeight = 1.45f, ArmLength = .567f, HandSpacing = .42f, ShimmySpeed = .9f, Acceleration = 4000, Gravity = 18, JumpSpeed = 0 };
    private const float Reach = 1.931f, Apart = .21f, Gravity = 18;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>Down into the knees and up, both hands after the edge.</summary>
    public static readonly Move Leap = new("leap", 26)
    {
        Keys =
        [
            new(5) { Hips = V(0, .70f, -.05f), Pelvis = V(-8, 24, 0), Chest = V(-4, 42, 0), Head = V(0, 2, 0), Grip = V(-.34f, .84f, -.14f), Fist = V(.36f, .84f, -.20f), Board = V(1, 0, -.2f) },
            new(9) { Hips = V(0, .955f, .05f), Pelvis = V(-2, 6, 0), Chest = V(0, 12, 0), Head = V(0, -16, 0), Grip = V(-.27f, 1.36f, .34f), Fist = V(.27f, 1.46f, .34f), Tip = V(1, 0, 0), Edge = V(0, .9f, .45f) },
            new(14) { Hips = V(0, .975f, .03f), Pelvis = V(0, -2, 0), Chest = V(0, -4, 0), Head = V(0, -26, 0), Grip = V(-.215f, 1.97f, .27f), Fist = V(.215f, 1.97f, .27f), Tip = V(1, 0, 0), Edge = V(0, .9f, .45f) },
            new(26) { Hips = V(0, .95f, -.04f), Pelvis = V(0, -4, 0), Chest = V(0, -4, 0), Head = V(0, -24, 0), Grip = V(-.215f, 1.95f, .29f), Fist = V(.215f, 1.95f, .29f), Tip = V(1, 0, 0), Edge = V(0, .9f, .45f) },
        ],
    };

    /// <summary>
    /// From the hang to standing on top. Its ticks are not time but the way that is left: 0 hangs at arm's length with the edge
    /// 2 metres above the feet, 40 has the feet level with the edge, and at 60 the body stands .30 behind it.
    /// </summary>
    public static readonly Move Over = new("over", 60)
    {
        Keys =
        [
            new(0) { Hips = V(0, .925f, -.13f), Pelvis = V(0, -7, 0), Chest = V(0, -2, 0), Head = V(0, -20, 0), Grip = V(-.21f, 1.95f, .30f), Fist = V(.21f, 1.95f, .30f), Tip = V(1, 0, 0), Edge = V(0, .9f, .45f), ElbowR = .1f, ElbowL = .1f },
            new(10) { Hips = V(0, .915f, -.13f), Pelvis = V(-2, 8, 0), Chest = V(-3, 14, 0), Head = V(0, -12, 0), ElbowR = .55f, ElbowL = .55f },
            new(20) { Hips = V(.02f, .930f, -.09f), Pelvis = V(-4, 20, 0), Chest = V(-5, 38, 2), Head = V(0, 4, 0), ElbowR = .75f, ElbowL = .75f },
            new(28) { Hips = V(.03f, .860f, -.05f), Pelvis = V(4, 34, -3), Chest = V(3, 57, 2), Head = V(0, 16, 0), Grip = V(-.40f, .84f, .30f), Fist = V(.24f, .64f, .34f), ElbowR = .45f, ElbowL = .45f },
            new(35) { Hips = V(.01f, .690f, -.02f), Pelvis = V(6, 38, -4), Chest = V(4, 60, 2), Head = V(0, 20, 0), Grip = V(-.42f, .74f, .32f), Tip = V(.35f, .30f, .88f), Edge = V(0, -1, 0), Fist = V(.26f, .52f, .40f) },
            new(41) { Hips = V(-.02f, .590f, .02f), Pelvis = V(4, 34, 0), Chest = V(2, 55, 0), Head = V(0, 16, 0), Grip = V(-.40f, .72f, .34f), Fist = V(.28f, .60f, .42f), Board = V(.7f, .1f, .7f) },
            new(51) { Hips = V(-.02f, .745f, .03f), Pelvis = V(-6, 22, 0), Chest = V(-6, 36, 0), Head = V(0, 8, 0), Grip = V(-.38f, .86f, .26f), Tip = V(.10f, .30f, .95f), Fist = V(.26f, .86f, .38f) },
        ],
    };

    /// <summary>Landed from far up: deep in the knees with the shield hand near the ground, and slowly up again.</summary>
    public static readonly Move Landing = new("landing", 46)
    {
        Next = 30, Free = 32, Aim = 46, Turn = 3, Steps = [new(MantisProject.Foot.Right, 24, 35, -.15f, -.22f, -42, .05f)],
        Keys =
        [
            new(7) { Hips = V(-.01f, .730f, -.10f), Pelvis = V(-14, 30, 0), Chest = V(-16, 56, 0), Head = V(0, 16, 0), Grip = V(-.56f, .82f, -.06f), Tip = V(-.62f, .10f, -.78f), Fist = V(.24f, .52f, .42f), Board = V(.55f, .1f, .8f) },
            new(16) { Hips = V(-.01f, .660f, -.10f), Pelvis = V(-16, 28, 0), Chest = V(-18, 54, 0), Head = V(0, 22, 0), Grip = V(-.52f, .76f, .02f), Tip = V(-.56f, -.10f, -.82f), Fist = V(.24f, .54f, .42f) },
            new(32) { Hips = V(-.02f, .850f, -.04f), Pelvis = V(-22, 12, 0), Chest = V(-28, 24, 0), Head = V(0, 8, 0), Grip = V(-.40f, .96f, .12f), Tip = V(-.20f, .10f, .97f) },
        ],
    };
    /// <summary>The same from one floor up.</summary>
    public static readonly Move Alights = Landing.Stretch(.62f) with { Name = "alights" };

    // A hand or a foot: where it is in the world and where it is on its way to.
    private struct Limb
    {
        public Vector3 At, From, To, Out; public float Yaw, Heel, FromYaw, FromHeel, ToYaw, ToHeel, Done, Ticks, High; public bool Moves, Holds;
        public void Go(Vector3 to, float yaw, float heel, float ticks, Vector3 outward, float high = 0) => (From, FromYaw, FromHeel, To, ToYaw, ToHeel, Done, Ticks, Out, High, Moves, Holds) = (At, Yaw, Heel, to, yaw, heel, 0, Max(1, ticks), outward, high, true, true);
        public bool Tick()
        {
            if (!Moves) return false;
            Done = Min(1, Done + 1 / Ticks); float e = Turn.Smooth(Done), arc = Sin(PI * Done);
            // Onto an edge it rises first and then goes in over it.
            float up = High > 0 ? Turn.Smooth(0, .68f, Done) : e, along = High > 0 ? Turn.Smooth(.30f, 1, Done) : e;
            At = Vector3.Lerp(From, To, along) with { Y = float.Lerp(From.Y, To.Y, up) + High * arc } + Out * arc; Yaw = FromYaw + Turn.Wrap(ToYaw - FromYaw) * e; Heel = float.Lerp(FromHeel, ToHeel, e);
            if (Done < 1) return false; Moves = false; At = To; return true;
        }
    }

    private Ledge _ledge; private readonly Limb[] _hands = new Limb[2], _soles = new Limb[2]; private Vector3 _tangent, _back; private float _yaw, _speed, _hold, _handL, _handR, _start, _push; private int _ticks, _away, _wait; private bool _jumped;
    public Part Now { get; private set; }
    /// <summary>The body lets go of the sword and the shield, because the edge is too high to step or to vault onto.</summary>
    public bool Bare { get; }
    public int Ticks => _ticks;
    public float Yaw => _yaw;
    /// <summary>While the feet still walk on the ground, the gait moves them.</summary>
    public bool Walks => Now is Part.Near or Part.Gather;

    public Climb(Ledge ledge, float speed)
    {
        _ledge = ledge; _speed = Max(speed, 2.4f); Bare = ledge.Rise > Body.MantleHeight; Face(ledge.Normal);
        Now = ledge.Rise > Reach ? ledge.Gap > .95f ? Part.Near : Part.Gather : Part.Near;
    }

    private void Face(Vector3 normal) { _back = normal; _tangent = Vector3.Cross(normal, Vector3.UnitY); _yaw = Atan2(-normal.X, -normal.Z); }

    /// <summary>Look for the nearest edge ahead that can be held, with room to stand on it.</summary>
    /// <param name="way">The direction of the walk, of length one.</param>
    public static bool Find(Level level, CharacterMotor motor, Vector2 way, float most, float tallest, out Ledge found) => Find(level, motor, motor.Feet, way, most, tallest, out found);

    /// <summary>Whether a body stands below a floor that it could climb from outside.</summary>
    public static bool Under(Level level, CharacterMotor motor, Vector2 way)
    {
        var feet = motor.Feet; if (!level.Solids.Any(b => b.Min.Y > feet.Y + 1.9f && b.Max.Y < feet.Y + Tallest && Abs(feet.X - b.Center.X) < b.HalfSize.X + .3f && Abs(feet.Z - b.Center.Z) < b.HalfSize.Z + .3f)) return false;
        for (float back = .3f; back < 1.4f; back += .2f) if (Find(level, motor, feet - new Vector3(way.X, 0, way.Y) * back, way, .30f, Tallest, out var ledge) && ledge.Edge.Y > feet.Y + 1.9f) return true;
        return false;
    }

    private static bool Find(Level level, CharacterMotor motor, Vector3 feet, Vector2 way, float most, float tallest, out Ledge found)
    {
        found = default; float best = float.PositiveInfinity; var half = motor.HalfSize; var solids = CollectionsMarshal.AsSpan(level.Solids);
        foreach (ref readonly var box in solids)
        {
            Vector3 min = box.Min, max = box.Max; float rise = max.Y - feet.Y; if (rise < Least || rise > tallest) continue;
            for (int side = 0; side < 4; side++)
            {
                int axis = side < 2 ? 0 : 2, across = 2 - axis; float sign = (side & 1) == 0 ? 1 : -1, push = -(axis == 0 ? way.X : way.Y) * sign; if (push < .62f) continue;
                float face = sign > 0 ? max[axis] : min[axis], gap = (feet[axis] - face) * sign - half[axis]; if (gap < -.05f || gap > most) continue;
                if (max[across] - min[across] < .55f) continue;
                float own = feet[across] + (axis == 0 ? way.Y : way.X) / push * gap, at = Math.Clamp(own, min[across] + .27f, max[across] - .27f); if (Abs(at - own) > .40f || Abs(at - feet[across]) > gap + .45f) continue;
                float score = gap + Abs(at - own) + .02f * rise; if (score >= best) continue;
                // Room to stand on top, room to rise in front of the edge, and nothing on the way there.
                Vector3 edge = default, normal = default; edge[axis] = face; edge[across] = at; edge.Y = max.Y; normal[axis] = sign;
                Vector3 inside = edge - normal * (half[axis] + .01f) + Vector3.UnitY * (half.Y + .02f), before = edge + normal * (half[axis] + .01f); float low = feet.Y + .45f, high = max.Y + 1.3f;
                if (!Clear(solids, inside, half with { X = half.X - .01f, Z = half.Z - .01f })) continue;
                if (!Clear(solids, before with { Y = (low + high) / 2 }, new(half.X - .01f, (high - low) / 2, half.Z - .01f))) continue;
                Vector3 a = Vector3.Min(before, feet), b = Vector3.Max(before, feet); if (!Clear(solids, ((a + b) / 2) with { Y = feet.Y + 1.15f }, new((b.X - a.X) / 2 + half.X - .03f, .7f, (b.Z - a.Z) / 2 + half.Z - .03f))) continue;
                best = score; found = new(normal, edge, Max(0, gap), rise);
            }
        }
        return best < float.PositiveInfinity;
    }

    private static bool Clear(ReadOnlySpan<PhysicsBox> solids, Vector3 center, Vector3 half)
    {
        foreach (ref readonly var box in solids)
        {
            var off = Vector3.Abs(box.Center - center); var sum = box.HalfSize + half; if (off.X >= sum.X || off.Y >= sum.Y || off.Z >= sum.Z) continue;
            return false;
        }
        return true;
    }

    /// <summary>Catch an edge in the middle of a fall. The motor has to be against the wall already.</summary>
    public static Climb Catch(Ledge ledge) => new(ledge, 2) { Now = Part.Air, _jumped = true, _ticks = 9 };

    /// <summary>Advance one tick. The feet of the body are those of its motor afterwards.</summary>
    /// <param name="root">Where the body is drawn, which the limbs hang from.</param>
    public void Step(World world, Fighter self, in Intent will, Vector3 root)
    {
        _ticks++; var motor = self.Motor; var solids = CollectionsMarshal.AsSpan(world.Level.Solids); var ramps = CollectionsMarshal.AsSpan(world.Level.Ramps); Vector2 Flat(Vector3 v) => new(v.X, v.Z);
        float push = -Vector2.Dot(will.Move, Flat(_back)), side = Vector2.Dot(will.Move, Flat(_tangent)); bool pressed = will.Act == Act.Dodge; var off = _ledge.Edge - motor.Feet; float gap = -Vector3.Dot(off, _back) - motor.HalfSize.Z, slip = Vector3.Dot(off, _tangent), top = _ledge.Edge.Y;
        TraversalStep step;
        switch (Now)
        {
            case Part.Near:
                // Up to the wall, in front of the edge.
                _speed = Max(_speed, 3.2f); step = motor.Move(new(Flat(-_back * Min(_speed, (gap + .02f) * 60) + _tangent * Math.Clamp(slip * 8, -3, 3)), Grab: _ledge.Rise <= Reach - .001f && _ticks > 2), solids, default, ramps, Body);
                if (step.Mode != TraversalMode.Walking) { Hold(world, self, step.Mode, root); break; }
                if (_ledge.Rise > Reach && gap < .9f) { Now = Part.Gather; _ticks = 0; }
                else if (_ticks > 45 || !motor.Grounded && _ticks > 8) Now = Part.Lost;
                break;
            case Part.Gather:
                int gather = _speed > 3 ? 5 : 7; float ease = Max(.6f, _speed * .55f); step = motor.Move(new(Flat(-_back * Min(ease, Max(0, gap - .22f) * 12) + _tangent * Math.Clamp(slip * 8, -2, 2))), solids, default, ramps, Body);
                if (_ticks < gather) break;
                // Just high enough for the hands to come over the edge, and at the wall a little before that.
                float height = Max(.10f, top - Reach - motor.Feet.Y) + .13f, leap = Sqrt(2 * Gravity * height), rises = (leap - Sqrt(Max(0, leap * leap - 2 * Gravity * (height - .10f)))) / Gravity;
                _speed = Math.Clamp(gap / Max(.08f, rises * .80f), .4f, 5.5f); Now = Part.Air; _ticks = 0; world.Say("jump", motor.Feet, Vector3.UnitY, Min(1.5f, height + .4f), self.Id);
                step = motor.Move(new(Flat(-_back * _speed), Jump: true), solids, default, ramps, Body with { JumpSpeed = leap }); _jumped = true; Leave(self, root); if (step.Mode != TraversalMode.Walking) Hold(world, self, step.Mode, root);
                break;
            case Part.Air:
                step = motor.Move(new(Flat(-_back * _speed + _tangent * Math.Clamp(slip * 8, -3, 3)), Grab: Grasps(motor)), solids, default, ramps, Body);
                if (step.Mode != TraversalMode.Walking) Hold(world, self, step.Mode, root);
                else if (motor.Grounded || motor.Velocity.Y < -4) Now = Part.Lost;
                break;
            case Part.Hang:
                // A press that comes before the arms are ready is remembered.
                if (pressed) _asked = 16; else if (_asked > 0) _asked--;
                bool up = push > .5f && Abs(side) < push || _asked > 0 && push > -.3f, down = will.Guard || push < -.5f && ++_away > 9 || pressed && push <= -.3f; if (push >= -.5f) _away = 0;
                float along = Abs(side) > .3f && !up ? Sign(side) * Min(1, Abs(side)) : 0; _push = Turn.Damp(_push, along, .07f, 1 / 60f);
                if (_wait > 0) _wait--; bool ready = _ticks >= (_start > 1.6f ? 9 : 2) && _wait == 0;
                step = motor.Move(new(up && ready ? Flat(-_back) : Flat(_tangent * _push * .9f), Drop: down && _ticks > 6), solids, default, ramps, Body with { MantleSpeed = Pace(top - motor.Feet.Y, 0) });
                if (step.Mode == TraversalMode.Mantling) { Now = Part.Over; _ticks = 0; _start = top - motor.Feet.Y; world.Say("heave", _ledge.Edge, Vector3.UnitY, 1, self.Id); }
                else if (step.Mode == TraversalMode.Walking) { Now = Part.Lost; world.Say("letgo", _ledge.Edge, -Vector3.UnitY, .6f, self.Id); }
                else if (step.Event == TraversalEvent.Blocked) _wait = 30;
                else Follow(motor.Feet);
                break;
            case Part.Over:
                _on = push > .5f;
                step = motor.Move(new(Flat(-_back)), solids, default, ramps, Body with { MantleSpeed = Pace(top - motor.Feet.Y, -gap - motor.HalfSize.Z) });
                if (step.Event == TraversalEvent.Mantled) { Now = Part.Done; world.Say("step", motor.Feet, _back, .8f, self.Id); }
                else if (step.Mode == TraversalMode.Walking) Now = Part.Lost;
                break;
        }
        Limbs(world, self, root);
    }

    // Only an edge within reach, never the bare wall under it.
    private bool Grasps(CharacterMotor motor) => _ledge.Edge.Y - (motor.Feet.Y + (motor.Velocity.Y - Gravity / 60) / 60) < Reach - .001f;

    // Slow at first, slower where pulling turns into pushing, and gentle at the end.
    private float Pace(float left, float inside)
    {
        float full = float.Lerp(3.5f, 2.75f, Tall), start = Min(1, (_ticks + 3) / float.Lerp(5, 9, Tall)); if (left < .01f) return Leaves = _on ? float.Lerp(3.6f, 2.6f, Tall) : float.Lerp(2.5f, 1.6f, Math.Clamp(inside / .3f, 0, 1));
        return full * start * (1 - .30f * Exp(-(left - 1.02f) * (left - 1.02f) * 16));
    }

    // 0 for a step up to the knee, 1 for a wall that takes both arms.
    private float Tall => Turn.Smooth(.45f, 1.05f, _start);
    private bool _on; private int _asked;
    /// <summary>The speed forward at which the body comes over the edge.</summary>
    public float Leaves { get; private set; }

    private void Follow(Vector3 feet) { var off = feet - _ledge.Edge; _ledge = _ledge with { Edge = _ledge.Edge + _tangent * Vector3.Dot(off, _tangent) }; }

    // The hands are on the stone.
    private void Hold(World world, Fighter self, TraversalMode mode, Vector3 root)
    {
        var motor = self.Motor; if (motor.WallNormal != default) Face(motor.WallNormal); if (!_jumped) Leave(self, root); Follow(motor.Feet); _start = _ledge.Edge.Y - motor.Feet.Y; _ticks = 0; _wait = 0;
        for (int i = 0; i < 2; i++) { _hands[i] = new() { At = Rest(i), Holds = true }; }
        if (mode == TraversalMode.Mantling) { Now = Part.Over; world.Say("heave", _ledge.Edge, Vector3.UnitY, .6f, self.Id); } else { Now = Part.Hang; world.Say("grab", _ledge.Edge, -_back, _jumped ? 1 : .5f, self.Id); }
    }

    /// <summary>The feet leave the ground from where the walk has them.</summary>
    public void Leave(Fighter self, Vector3 root) { for (int i = 0; i < 2; i++) { ref readonly var f = ref i == 0 ? ref self.Soles.Left : ref self.Soles.Right; _soles[i] = new() { At = f.At, Yaw = f.Yaw, Heel = f.Heel }; } _last = root; }
    private Vector3 _last;

    /// <summary>Where a hand holds the edge when the body hangs still.</summary>
    private Vector3 Rest(int i) => _ledge.Edge + _tangent * (i == 0 ? Apart : -Apart) + _back * -.015f + Vector3.UnitY * .015f;

    private void Limbs(World world, Fighter self, Vector3 root)
    {
        if (Walks) return;
        var moved = root - _last; _last = root; if (Now is Part.Hang or Part.Over or Part.Done) { float along = Along(self.Motor.Feet); _along = _hold == 0 ? along : Turn.Damp(_along, along, .040f, 1 / 60f); }
        float left = _ledge.Edge.Y - self.Motor.Feet.Y; var solids = CollectionsMarshal.AsSpan(world.Level.Solids);
        for (int i = 0; i < 2; i++)
        {
            ref var f = ref _soles[i]; ref var other = ref _soles[1 - i]; float side = i == 0 ? 1 : -1; if (f.Tick() && Now is Part.Hang or Part.Over) world.Say("step", f.At, -_back, .3f, self.Id);
            if (Now is Part.Air || Now is Part.Lost)
            {
                // Behind the leap: one knee drives up, the other leg pushes off and trails.
                var trail = root + _tangent * (side * .11f) + Vector3.UnitY * (i == 0 ? .40f : .03f) - _back * (i == 0 ? .06f : -.24f); f.At = Turn.Damp(f.At + moved, trail, i == 0 ? .055f : .075f, 1 / 60f); f.Yaw += Turn.Wrap(_yaw - f.Yaw) * .3f; f.Heel = Turn.Damp(f.Heel, i == 0 ? .5f : 1.15f, .05f, 1 / 60f); f.Holds = false; continue;
            }
            // Onto the edge: first the right foot, then the left one past it.
            bool first = i == 1; float lift = first ? Min(.86f, _start * float.Lerp(1, .8f, Tall)) : float.Lerp(.16f, .06f, Tall);
            if (Now == Part.Over && !f.Moves && f.At.Y < _ledge.Edge.Y - .01f && left < lift)
            {
                var place = _ledge.Edge + _tangent * (side * (first ? .15f : .12f)) - _back * (first ? .17f : .42f); f.Go(place, _yaw + (first ? -.5f : .1f), 0, first ? Math.Clamp(left * 22, 9, 15) : _on ? 11 : 15, _back * (first ? .10f : .02f), first ? .06f : .09f); continue;
            }
            if (Now == Part.Over && f.At.Y > _ledge.Edge.Y - .02f || f.Moves && f.High > 0 || Now == Part.Done) continue;
            // On the wall the balls of the feet press against the stone. Below a jutting edge there is none, and the legs hang.
            float ball = i == 0 ? .40f : .17f, at = Max(root.Y + ball, 0); var wall = _ledge.Edge + _tangent * (side * .125f); wall.Y = at; bool stone = Stone(solids, wall - _back * .06f);
            if (!stone)
            {
                var hang = root + _tangent * (side * .09f) + Vector3.UnitY * (i == 0 ? .10f : .05f) + _back * (.10f + .03f * Sin(_ticks * .05f + i)); f.At = Turn.Damp(f.At + moved, hang, .09f, 1 / 60f); f.Yaw += Turn.Wrap(_yaw - f.Yaw) * .2f; f.Heel = Turn.Damp(f.Heel, .95f, .08f, 1 / 60f); f.Holds = f.Moves = false; continue;
            }
            // The place under the ankle from which the ball of the foot touches the wall.
            float yaw = _yaw + side * .42f; var home = wall + _back * .035f - Turn.Heading(yaw) * Rig.Ball - Vector3.UnitY * .02f;
            float far = Vector3.Distance(f.At, home); if (f.Moves) { if (!f.Holds) continue; if (Now == Part.Over) f.To = home; continue; }
            if (!f.Holds || far > (Now == Part.Over ? .26f : .15f) && !other.Moves) f.Go(home + _tangent * (_push * .10f) + Vector3.UnitY * (Now == Part.Over ? .16f : 0), yaw, -.85f, f.Holds ? 7 : i == 0 ? 5 : 8, _back * (f.Holds ? .07f : .02f));
        }
        for (int i = 0; i < 2; i++)
        {
            ref var hand = ref _hands[i]; if (hand.Tick()) world.Say("grab", hand.At, -_back, .3f, self.Id); if (Now != Part.Hang || hand.Moves || _hands[1 - i].Moves) continue;
            var home = Rest(i); float far = Vector3.Dot(home - hand.At, _tangent); if (Abs(far) > .10f) hand.Go(home + _tangent * (Sign(far) * .10f * Abs(_push)), 0, 0, 9, Vector3.UnitY * .05f + _back * .02f);
        }
        _hold = Now is Part.Hang or Part.Over ? Min(1, _hold + .34f) : Max(0, _hold - .2f);
        _handL = _hold * Turn.Smooth(.55f, .85f, _start) * (Now == Part.Over ? Turn.Smooth(.02f, .20f, left) : Now == Part.Done ? 0 : 1); _handR = Bare ? _hold * (Now == Part.Over ? Turn.Smooth(.16f, .36f, left) : Now == Part.Done ? 0 : 1) : 0;
    }

    private static bool Stone(ReadOnlySpan<PhysicsBox> solids, Vector3 at) { foreach (ref readonly var box in solids) { var off = Vector3.Abs(at - box.Center); if (off.X < box.HalfSize.X && off.Y < box.HalfSize.Y && off.Z < box.HalfSize.Z) return true; } return false; }

    /// <summary>The drawn pose of this moment, before the hands lie on the stone.</summary>
    public Pose Drawn(Kind kind, float ahead, in Pose walking) => Now switch
    {
        Part.Near => walking,
        Part.Gather => kind.Film(Leap).At(_ticks * 5f / (_speed > 3 ? 5 : 7) + ahead),
        Part.Air => kind.Film(Leap).At(5 + _ticks + ahead), Part.Lost => kind.Film(Leap).At(20),
        // A low step needs no more than a high knee.
        _ => Swayed(kind.Film(Over).At(_along + ahead * (Now == Part.Over ? .9f : 0)), kind)
    };
    private float _along;
    private float Along(Vector3 feet) { float left = _ledge.Edge.Y - feet.Y, inside = Vector3.Dot(_ledge.Edge - feet, _back) + .30f; return left > .012f ? Math.Clamp((2 - left) * 20, 0, 40) : 40 + Math.Clamp(inside / .6f, 0, 1) * 20; }

    private Pose Swayed(Pose pose, Kind kind)
    {
        if (Now != Part.Hang && Tall < 1) { var step = kind.Stand; float low = _ledge.Edge.Y - _last.Y; step.Hips.Y = Min(step.Hips.Y, .90f - .22f * Turn.Smooth(.5f, .1f, low) * Turn.Smooth(-.05f, .1f, low)); step.Chest.Y += .28f; step.Pelvis.Y += .14f; pose = Pose.Lerp(step, pose, Tall); }
        // The hips hang after the hands when the body moves along the edge, and never quite still.
        if (Now != Part.Hang) return pose; float at = Vector3.Dot((_hands[0].At + _hands[1].At) / 2 - _ledge.Edge, _tangent), breath = Sin(_ticks * .06f); pose.Hips.X += at * .5f; pose.Pelvis.Z += at * .8f + .02f * breath; pose.Hips.Y -= .010f * breath + .03f * Exp(-_ticks * .12f) * Cos(_ticks * .35f); return pose;
    }

    /// <summary>Lay the hands on the stone.</summary>
    public void Lay(ref Pose pose, ref Quaternion palm, Vector3 root, float yaw, float scale)
    {
        if (Walks) return; var back = Turn.Yaw(-yaw);
        for (int i = 0; i < 2; i++)
        {
            float weight = i == 0 ? _handL : _handR; if (weight <= 0) continue;
            var at = Vector3.Transform(_hands[i].At - root, back) / scale; var shoulder = pose.Hips + Vector3.Transform(new Vector3(i == 0 ? .195f : -.195f, .50f, 0), Turn.About(pose.Chest)); var arm = shoulder - at; arm.X = 0;
            // The palm turns over the edge as the shoulder rises past it.
            float angle = Math.Clamp(Atan2(arm.Y, Max(.02f, -arm.Z)), -1.25f, .95f); var wrist = new Vector3(0, Sin(angle), -Cos(angle)); var turn = Turn.FrameZY(i == 0 ? -Vector3.UnitX : Vector3.UnitX, wrist);
            if (i == 1) { pose.Grip = Vector3.Lerp(pose.Grip, at, weight); pose.Blade = Quaternion.Normalize(Quaternion.Slerp(pose.Blade, turn, weight)); }
            else
            {
                pose.Fist = Vector3.Lerp(pose.Fist, at, weight); palm = turn;
                // With the shield still on the arm, the board stands outside of it.
                if (!Bare) { var x = Vector3.Normalize(shoulder + new Vector3(.12f, 0, 0) - at); pose.Board = Quaternion.Normalize(Quaternion.Slerp(pose.Board, Turn.FrameZY(new Vector3(.8f, .1f, -.6f), Vector3.Cross(new Vector3(.8f, .1f, -.6f), x)), weight)); }
            }
        }
    }

    public (Vector3 At, float Yaw, float Heel) Foot(int i) => (_soles[i].At, _soles[i].Yaw, _soles[i].Heel);
}
