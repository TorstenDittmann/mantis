using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>Size, strength and abilities of a <see cref="CharacterCapsule"/>.</summary>
public sealed record CapsuleSettings
{
    public static CapsuleSettings Default { get; } = new();

    public float Radius { get; init; } = .3f;
    /// <summary>From the feet to the top of the head.</summary>
    public float Height { get; init; } = 1.8f;
    /// <summary>The steepest ground that carries the character, as rise per unit of distance. One is 45 degrees.</summary>
    public float MaxSlope { get; init; } = 1;
    /// <summary>Mass per cubic unit. Like that of a <see cref="RigidShape"/> it is 1 unless you set it, so it fits a world with default densities.</summary>
    public float Density { get; init; } = 1;
    /// <summary>The largest force that walking puts on a body, as a multiple of the character's own weight.</summary>
    public float Push { get; init; } = .8f;
    /// <summary>Bodies lighter than this share of the character neither stop nor carry it. It kicks them aside.</summary>
    public float KickShare { get; init; } = .05f;
    /// <summary>Steps, jumps, ledges and walking.</summary>
    public ClimbSettings Climb { get; init; } = ClimbSettings.Default;

    /// <summary>The mass that follows from the size and the density.</summary>
    public float Mass => Density * MathF.PI * Radius * Radius * (Height - 2 * Radius / 3);

    internal void Validate()
    {
        static bool Positive(float v) => float.IsFinite(v) && v > 0;
        if (!Positive(Radius) || !Positive(Height) || !(Height >= 2 * Radius) || !Positive(MaxSlope) || !Positive(Density) ||
            !(Push >= 0) || !float.IsFinite(Push) || !(KickShare >= 0) || !float.IsFinite(KickShare))
            throw new ArgumentException("Expected positive sizes and a height of at least twice the radius.");
        if (!(Radius > 4 * CharacterCapsule.Skin)) throw new ArgumentException("The capsule is too thin.");
        Climb.Validate(new(Radius, .5f * Height, Radius));
    }
}

/// <summary>
/// An upright capsule that walks through a <see cref="RigidWorld"/>. It slides along anything the world holds: tilted boxes,
/// hulls, triangle meshes and terrain. It takes steps, rides on bodies however they move and turn, pushes light ones and is
/// pushed by heavy ones. Call <see cref="Move"/> once per tick and then <see cref="RigidWorld.Step"/>. The world does not
/// contain the character. Give it a <see cref="Body"/> if rays, triggers and other characters should find it.
/// </summary>
public sealed partial class CharacterCapsule
{
    /// <summary>The gap that the capsule keeps to every surface. The feet lie this much below it, so they touch the ground.</summary>
    public const float Skin = .01f;
    // Overlap with things that do not move is undone at this speed.
    private const float RecoverSpeed = 3;

    private readonly RigidWorld _world;
    private readonly CapsuleSettings _settings;
    private readonly float _walkable, _mass;
    private readonly List<MoverContact> _touches = [];
    private readonly Hit[] _hits = new Hit[MaxHits];
    private int _hitCount;
    private const int MaxHits = 12;

    // The surface that carries the character, as a place in the frame of a body.
    private int _ground = -1;
    private Vector3 _anchor, _anchorAt, _carrier;
    private Quaternion _turned = Quaternion.Identity;
    // Where the character last put its weight, in the same frame.
    private Vector3 _loaded = new(float.PositiveInfinity);

    private readonly record struct Hit(int Body, Vector3 Point, Vector3 Normal, Vector3 Plane, Vector3 Moving);

    public CharacterCapsule(RigidWorld world, Vector3 feet, CapsuleSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (!Physics3D.Finite(feet)) throw new ArgumentOutOfRangeException(nameof(feet));
        (_world, _settings, Feet) = (world, settings ?? CapsuleSettings.Default, feet);
        _settings.Validate();
        _walkable = 1 / MathF.Sqrt(1 + _settings.MaxSlope * _settings.MaxSlope) - 1e-4f;
        _mass = _settings.Mass;
    }

    public CapsuleSettings Settings => _settings;
    public Vector3 Feet { get; private set; }
    public Vector3 Center => Feet + new Vector3(0, .5f * _settings.Height, 0);
    /// <summary>In world space. On a moving body it contains the motion of that body.</summary>
    public Vector3 Velocity { get; private set; }
    public bool Grounded { get; private set; }
    /// <summary>The body that carries the character or holds its hands, or -1.</summary>
    public int Ground => _ground;
    /// <summary>Straight up in the air.</summary>
    public Vector3 GroundNormal { get; private set; } = Vector3.UnitY;
    /// <summary>How far the ground turned the character about the vertical in the last tick, in radians. Add it to the direction that the character faces.</summary>
    public float Turned { get; private set; }
    /// <summary>How deep the character is caught between surfaces that leave it no room, or zero. The game decides what that does.</summary>
    public float Squeezed { get; private set; }

    /// <summary>What the character collides with. Triggers never stop it.</summary>
    public RigidFilter Filter { get; init; } = new();

    /// <summary>
    /// A kinematic body that follows the character, or -1. Rays, triggers and other characters find it. Put it on a layer that
    /// does not meet dynamic bodies, because the character pushes those itself.
    /// </summary>
    public int Body { get; init; } = -1;

    private MoverView View => new(Filter with { Triggers = false }, Body, _settings.KickShare * _mass);

    /// <summary>Put the character somewhere else, standing still and in the air until the next tick finds the ground.</summary>
    public void Place(Vector3 feet)
    {
        if (!Physics3D.Finite(feet)) throw new ArgumentOutOfRangeException(nameof(feet));
        LetGo();
        (Feet, Velocity, Turned, Squeezed) = (feet, default, 0, 0);
        Follow();
    }

    /// <summary>
    /// Leave the ground or a ledge with a velocity in world space, for a throw, a blast or letting go of a rope. The next <see cref="Move"/>
    /// steers it like any motion in the air.
    /// </summary>
    public void Launch(Vector3 velocity)
    {
        if (!Physics3D.Finite(velocity)) throw new ArgumentOutOfRangeException(nameof(velocity));
        LetGo();
        Velocity = velocity;
    }

    /// <summary>Whether the character has room at a place, and nothing but the ground touches it there.</summary>
    public bool Fits(Vector3 feet)
    {
        if (!Physics3D.Finite(feet)) throw new ArgumentOutOfRangeException(nameof(feet));
        Span<Vector3> core = stackalloc Vector3[2];
        _world.TouchMover(Core(core, feet, 0), _settings.Radius, 0, View, _touches);
        foreach (var touch in _touches)
            if (touch.Gap < -RigidWorld.LinearSlop) return false;
        return true;
    }

    /// <summary>
    /// Advance one tick. The wish is a velocity over the ground. <c>Grab</c> takes hold of a ledge ahead, and <c>Drop</c> lets go.
    /// </summary>
    public TraversalStep Move(TraversalInput input, float seconds = Physics3D.TickSeconds)
    {
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!float.IsFinite(input.Move.X) || !float.IsFinite(input.Move.Y)) throw new ArgumentException("Expected a finite movement.", nameof(input));
        var before = _carrier;
        _hitCount = 0;
        Ride(seconds);
        // The motion over the ground stays the same when the ground changes its own.
        var own = Velocity - before;
        Velocity = own + _carrier;
        Recover(seconds);
        var step = Mode == TraversalMode.Walking ? Walk(input, seconds) : Hold(input, seconds);
        Press();
        Follow();
        return step;
    }

    private void Follow()
    {
        if (Body >= 0) _world.SetPose(Body, Center, Quaternion.Identity);
    }

    // ---- What carries the character.

    private void Ride(float seconds)
    {
        Turned = 0;
        var before = _carrier;
        _carrier = default;
        if (_ground < 0) return;
        if (!_world.IsHere(_ground))
        {
            if (Mode == TraversalMode.Walking) LetGo();
            return;
        }
        var body = _world[_ground];
        var at = body.Position + Rotate(body.Orientation, _anchor);
        var along = at - _anchorAt;
        if (along == Vector3.Zero && body.Orientation == _turned) return;
        var carrier = Scale(along, 1 / seconds);
        if (Mode == TraversalMode.Walking && body.Motion == RigidMotion.Dynamic && carrier.Y < before.Y - 4 * _settings.Climb.Gravity * seconds)
        {
            // It was knocked away under the feet.
            LetGo();
            return;
        }
        _carrier = carrier;
        var turn = Multiply(body.Orientation, Conjugate(_turned));
        if (turn.W < 0) turn = new(-turn.X, -turn.Y, -turn.Z, -turn.W);
        Turned = 2 * RigidMath.Atan2(turn.Y, turn.W);
        (_anchorAt, _turned) = (at, body.Orientation);
        var feet = Feet;
        Sweep(ref feet, 0, along, View with { Skip = _ground }, false);
        Feet = feet;
    }

    private void Stand(int body, Vector3 point, Vector3 normal)
    {
        if (body != _ground) Leave();
        var pose = _world[body];
        _anchor = Rotate(Conjugate(pose.Orientation), point - pose.Position);
        (_ground, _anchorAt, _turned, GroundNormal) = (body, point, pose.Orientation, normal);
    }

    // What the character stood on rises again without its weight.
    private void Leave()
    {
        if (_ground >= 0 && !float.IsInfinity(_loaded.X) && _world.IsHere(_ground)) _world.ApplyImpulse(_ground, Vector3.Zero);
        _ground = -1;
        _loaded = new(float.PositiveInfinity);
        GroundNormal = Vector3.UnitY;
    }

    private void LetGo()
    {
        Leave();
        Detach();
        Grounded = false;
        _carrier = default;
    }

    // The weight rests on whatever carries the character. A body that sleeps under it already bears it.
    private void Press()
    {
        if (_ground < 0 || !_world.IsHere(_ground) || _world[_ground] is not { Motion: RigidMotion.Dynamic } body) return;
        bool same = !float.IsInfinity(_loaded.X) && Length(_anchor - _loaded) < .05f;
        if (body.Sleeping && same) return;
        // More than its own weight again would throw a light body down faster than anything falls.
        float weight = MathF.Min(_mass, 1.5f * body.Mass) * _settings.Climb.Gravity;
        _world.ApplyForce(_ground, new(0, -weight, 0), _anchorAt);
        if (!same) _loaded = _anchor;
    }

    // ---- Walking.

    private TraversalStep Walk(TraversalInput input, float seconds)
    {
        var climb = _settings.Climb;
        var own = Velocity - _carrier;
        var flat = new Vector2(own.X, own.Z);
        var change = input.Move - flat;
        float limit = climb.Acceleration * seconds, wanted = MathF.Sqrt(change.X * change.X + change.Y * change.Y);
        if (wanted > limit) change = new(change.X * (limit / wanted), change.Y * (limit / wanted));
        flat += change;
        bool jumps = Grounded && input.Jump && climb.JumpSpeed > 0;
        _hitCount = 0;
        float impact;
        if (Grounded && !jumps)
        {
            impact = 0;
            Velocity = new Vector3(flat.X, 0, flat.Y) + _carrier;
            if (!Tread(new(flat.X * seconds, 0, flat.Y * seconds), seconds)) Drop(new(0, -climb.Gravity * seconds, 0), default, seconds, out impact);
        }
        else
        {
            if (jumps)
            {
                // The ground takes the push.
                if (_ground >= 0) _world.ApplyImpulse(_ground, new(0, -climb.JumpSpeed * MathF.Min(_mass, _world[_ground].Mass), 0), _anchorAt);
                own.Y = climb.JumpSpeed;
            }
            var velocity = new Vector3(flat.X, own.Y - climb.Gravity * seconds, flat.Y) + _carrier;
            LetGo();
            Drop(velocity, velocity, seconds, out impact);
        }
        bool blocked = false;
        var normal = Vector3.Zero;
        for (int i = 0; i < _hitCount; i++)
        {
            normal = _hits[i].Normal;
            blocked |= normal.Y < _walkable;
        }
        if (Grounded) normal = GroundNormal;
        var contact = new PhysicsContact(Grounded || _hitCount > 0, Grounded, blocked, normal, impact);
        return input.Grab ? Reach(input.Move, contact) : new(contact, Mode, TraversalEvent.None, default);
    }

    // Walk with the lower end of the capsule raised by a step, then let it down onto whatever lies there.
    private bool Tread(Vector3 along, float seconds)
    {
        var view = View;
        float step = _settings.Climb.StepHeight, rise = Length(along) * _settings.MaxSlope + 2 * Skin, lift = MathF.Max(step, rise);
        var start = Feet;
        var feet = start;
        Sweep(ref feet, lift, along, view, true);
        if (Lower(feet, lift, 2 * lift, start.Y, view, out var hit, out float height) && (!Carries(hit, feet with { Y = height }, start.Y, view) || height > feet.Y && !Rises(feet, lift, height - feet.Y, view)))
        {
            // Something steep, too high or too low. Slide along it at the height of the feet.
            _hitCount = 0;
            feet = start;
            Sweep(ref feet, 0, along, view, true);
            Feet = feet;
            if (!Lower(feet, 0, lift, start.Y, view, out hit, out height) || !Carries(hit, feet with { Y = height }, start.Y, view))
            {
                Meet(seconds, true);
                return false;
            }
        }
        Meet(seconds, true);
        if (hit.Body < 0)
        {
            // Over an edge.
            Feet = feet;
            return false;
        }
        Feet = feet with { Y = height };
        Stand(hit.Body, hit.Point, hit.Normal);
        return true;
    }

    // Fall, fly or slide down something steep. The motion of the feet and the velocity differ when a walker loses the ground.
    private void Drop(Vector3 motion, Vector3 velocity, float seconds, out float impact)
    {
        var carried = _carrier;
        bool walked = velocity == Vector3.Zero;
        if (walked) velocity = Velocity + motion;
        int before = _hitCount;
        var view = View;
        var feet = Feet;
        float start = feet.Y;
        Sweep(ref feet, 0, Scale(motion, seconds), view, false);
        Feet = feet;
        impact = 0;
        int landed = -1;
        for (int i = before; i < _hitCount; i++)
        {
            ref readonly var hit = ref _hits[i];
            float closing = -Dot(hit.Normal, velocity - hit.Moving);
            impact = MathF.Max(impact, closing);
            if (landed < 0 && closing > 0 && hit.Normal.Y > 0 && Carries(new(hit.Body, 0, 0, hit.Point, hit.Normal), feet, feet.Y, view)) landed = i;
        }
        // Wedged between steep surfaces that let nothing slide down counts as standing, or there would be no way out.
        if (landed < 0 && _hitCount > before && motion.Y < 0 && start - feet.Y < -.1f * motion.Y * seconds)
            for (int i = before; i < _hitCount; i++)
                if (_hits[i].Normal.Y > .05f) landed = i;
        Velocity = velocity;
        Meet(seconds, walked);
        if (landed < 0)
        {
            LetGo();
            return;
        }
        var under = _hits[landed];
        Stand(under.Body, under.Point, under.Normal);
        Grounded = true;
        _carrier = _world.IsStill(under.Body) ? default : _world.VelocityAt(under.Body, under.Point);
        if (walked && carried != Vector3.Zero) _carrier = carried;
        Velocity = Velocity with { Y = _carrier.Y };
    }

    // Move along a vector and slide on what is in the way. A walker does not let steep surfaces lift it.
    private void Sweep(ref Vector3 feet, float lift, Vector3 along, in MoverView view, bool walks)
    {
        Span<Vector3> core = stackalloc Vector3[2], planes = stackalloc Vector3[8];
        int count = 0;
        for (int i = 0; i < 8; i++)
        {
            float length = Length(along);
            if (!(length > 1e-6f)) return;
            var way = Scale(along, 1 / length);
            // Look a little farther than the way goes, and stop where the gap to the surface is a skin wide.
            float far = length + 10 * Skin, travel = length;
            if (_world.CastMover(Core(core, feet, lift), _settings.Radius, Scale(way, far), view, out var hit))
                travel = MathF.Max(0, hit.Time * far - Skin / MathF.Max(-Dot(hit.Normal, way), .1f));
            if (travel >= length)
            {
                feet += along;
                return;
            }
            feet += Scale(way, travel);
            along = Scale(way, length - travel);
            var plane = hit.Normal;
            if (hit.Normal.Y < _walkable && new Vector3(hit.Normal.X, 0, hit.Normal.Z) is var side && Length(side) > .05f)
            {
                side = RigidMath.Normalize(side);
                float into = Dot(side, along);
                // Pushing into a slope that is too steep must not lead up it.
                if (walks && into < -1e-6f * length) plane = side;
                else if (into < 0 && hit.Normal.Y > 0)
                {
                    along -= Scale(side, into);
                    Note(hit, side);
                }
            }
            Note(hit, plane);
            if (count == planes.Length) return;
            planes[count++] = plane;
            along = Clip(along, planes[..count]);
        }
    }

    // The nearest motion that enters none of the planes.
    private static Vector3 Clip(Vector3 along, ReadOnlySpan<Vector3> planes)
    {
        float room = -1e-5f * Length(along);
        if (Fits(along, planes, room)) return along;
        var best = Vector3.Zero;
        float least = float.PositiveInfinity;
        for (int i = 0; i < planes.Length; i++)
        {
            var on = along - Scale(planes[i], Dot(along, planes[i]));
            Try(on, planes);
            for (int j = 0; j < i; j++)
            {
                var crease = Cross(planes[i], planes[j]);
                float square = Dot(crease, crease);
                if (square > 1e-8f) Try(Scale(crease, Dot(along, crease) / square), planes);
            }
        }
        return best;

        void Try(Vector3 to, ReadOnlySpan<Vector3> planes)
        {
            var off = to - along;
            float distance = Dot(off, off);
            if (distance < least && Fits(to, planes, room)) (least, best) = (distance, to);
        }

        static bool Fits(Vector3 along, ReadOnlySpan<Vector3> planes, float room)
        {
            foreach (var plane in planes)
                if (Dot(along, plane) < room) return false;
            return true;
        }
    }

    private void Note(in MoverContact hit, Vector3 plane)
    {
        for (int i = 0; i < _hitCount; i++)
            if (_hits[i].Body == hit.Body && Dot(_hits[i].Plane, plane) > .999f) return;
        if (_hitCount < MaxHits) _hits[_hitCount++] = new(hit.Body, hit.Point, hit.Normal, plane, _world.VelocityAt(hit.Body, hit.Point));
    }

    // Push the bodies in the way and take the velocity that they leave.
    private void Meet(float seconds, bool walks)
    {
        if (_hitCount == 0) return;
        for (int i = 0; i < _hitCount; i++)
        {
            var hit = _hits[i];
            bool known = false;
            for (int k = 0; k < i; k++) known |= _hits[k].Body == hit.Body;
            float closing = -Dot(hit.Plane, Velocity - hit.Moving);
            if (known || !(closing > 0)) continue;
            Shove(hit.Body, hit.Point, hit.Plane, closing, walks ? _settings.Push * _mass * _settings.Climb.Gravity * seconds : float.PositiveInfinity);
        }
        // A shove can change every contact on that body. Sample after all shoves,
        // keeping the original hits intact in case Drop has to process them again.
        Span<Vector3> moving = stackalloc Vector3[MaxHits];
        for (int i = 0; i < _hitCount; i++)
            moving[i] = _world.VelocityAt(_hits[i].Body, _hits[i].Point);
        var velocity = Velocity;
        for (int round = 0; round < 4; round++)
        {
            bool changed = false;
            for (int i = 0; i < _hitCount; i++)
            {
                float closing = -Dot(_hits[i].Plane, velocity - moving[i]);
                if (!(closing > 0)) continue;
                velocity += Scale(_hits[i].Plane, closing);
                changed = true;
            }
            if (!changed) break;
        }
        Velocity = velocity;
    }

    private void Shove(int body, Vector3 point, Vector3 normal, float closing, float most)
    {
        if (_world[body] is not { Motion: RigidMotion.Dynamic } b) return;
        // Hands push in front of the middle, so a tall body tips only when that lies above the shoulders.
        if (MathF.Abs(normal.Y) < .5f) point.Y = Math.Clamp(b.CenterOfMass.Y, Feet.Y + Skin, Feet.Y + .75f * _settings.Height);
        float ease = _world.Ease(body, point, normal);
        float impulse = MathF.Min(closing / (ease + (float.IsInfinity(most) ? 1 / _mass : 0)), most);
        _world.ApplyImpulse(body, Scale(normal, -impulse), point);
    }

    // ---- Ground.

    // Let the capsule down from a raised position. Height is where the feet then are.
    private bool Lower(Vector3 feet, float lift, float distance, float from, in MoverView view, out MoverContact hit, out float height)
    {
        Span<Vector3> core = stackalloc Vector3[2];
        height = feet.Y;
        if (!_world.CastMover(Core(core, feet, lift)[..1], _settings.Radius, new(0, -distance, 0), view, out hit)) return false;
        height = feet.Y + MathF.Min(lift, _settings.Height - 2 * _settings.Radius) - (hit.Time * distance - Skin);
        // Resting on the same place does not creep.
        if (MathF.Abs(height - from) < 2e-4f) height = from;
        return true;
    }

    private bool Rises(Vector3 feet, float lift, float rise, in MoverView view)
    {
        Span<Vector3> core = stackalloc Vector3[2];
        return !_world.CastMover(Core(core, feet, lift)[1..], _settings.Radius, new(0, rise, 0), view, out _);
    }

    /// <summary>Whether a character that comes to a place on a floor stays there on its feet.</summary>
    internal bool Stands(Vector3 floor)
    {
        var view = View;
        float step = _settings.Climb.StepHeight;
        return Lower(floor, step, 2 * step, float.NaN, view, out var hit, out float height) && Carries(hit, floor with { Y = height }, floor.Y, view)
            && (height <= floor.Y || Rises(floor, step, height - floor.Y, view));
    }

    // Whether a touched surface carries the feet: it is flat enough, or it is the side of a step to something that is.
    private bool Carries(in MoverContact hit, Vector3 feet, float from, in MoverView view)
    {
        if (hit.Normal.Y >= _walkable) return true;
        if (!(hit.Normal.Y > .1f)) return false;
        // The surface under the middle decides how high the step is. Beyond a ledge there is none, and only the lip carries.
        float step = _settings.Climb.StepHeight;
        var middle = new Vector3(feet.X, MathF.Max(feet.Y, from) + step + Skin, feet.Z);
        bool floor = _world.RayMover(middle, new(0, -(2 * step + 2 * Skin + MathF.Abs(feet.Y - from)), 0), view, out var under);
        float stands = floor ? under.Point.Y : from;
        if (Grounded && GroundNormal.Y >= _walkable)
        {
            // Or what the feet rest on already, when the middle is just past its edge.
            stands = floor ? MathF.Max(stands, _anchorAt.Y) : _anchorAt.Y;
            floor = true;
        }
        if (!floor && hit.Normal.Y < .5f) return false;
        float top = stands + step + 2 * Skin;
        if (hit.Point.Y > top) return false;
        // Edges carry to the surface right behind them. A slanted side may take a little longer to get there.
        var away = RigidMath.Normalize(new Vector3(-hit.Normal.X, 0, -hit.Normal.Z));
        foreach (float share in (ReadOnlySpan<float>)[.1f, .4f, .8f])
        {
            var over = hit.Point + Scale(away, share * _settings.Radius);
            over.Y = top + Skin;
            if (_world.RayMover(over, new(0, hit.Point.Y - over.Y - .15f * _settings.Radius, 0), view, out var tread) && tread.Normal.Y >= _walkable && tread.Point.Y <= top) return true;
        }
        return false;
    }

    // Step out of whatever moved into the character, and trade momentum with it.
    private void Recover(float seconds)
    {
        Squeezed = 0;
        Span<Vector3> core = stackalloc Vector3[2];
        _world.TouchMover(Core(core, Feet, 0), _settings.Radius, Skin, View with { Light = 0 }, _touches);
        if (_touches.Count == 0) return;
        float light = _settings.KickShare * _mass;
        int kept = 0;
        for (int i = 0; i < _touches.Count; i++)
        {
            var touch = _touches[i];
            // Keep the same order, even for a sleeping light body that needs no impulse.
            bool dynamicBody = _world.MoverMass(touch.Body, out float mass);
            bool kicked = dynamicBody && mass < light;
            if (!kicked)
            {
                if (kept != i) _touches[kept] = touch;
                kept++;
            }
            if (!dynamicBody) continue;
            if (touch.Gap >= .5f * Skin && touch.Body == _ground || _world.IsStill(touch.Body) && touch.Gap > -Skin) continue;
            var normal = touch.Normal;
            var moving = _world.VelocityAt(touch.Body, touch.Point);
            float toward = Dot(moving, normal), closing = toward - Dot(Velocity, normal);
            // Something light flies off as fast as the character comes, and out of its way.
            if (kicked) closing += MathF.Min(RecoverSpeed, MathF.Max(0, -touch.Gap) / seconds * .2f);
            else closing = MathF.Min(closing, toward);
            if (!(closing > 0)) continue;
            float ease = _world.Ease(touch.Body, touch.Point, normal);
            float impulse = closing / (ease + 1 / _mass);
            _world.ApplyImpulse(touch.Body, Scale(normal, -impulse), touch.Point);
            if (!kicked && touch.Body != _ground) Velocity += Scale(normal, impulse / _mass);
        }
        if (kept != _touches.Count) _touches.RemoveRange(kept, _touches.Count - kept);
        if (kept == 0) return;
        var along = Vector3.Zero;
        for (int round = 0; round < 12; round++)
        {
            bool any = false;
            foreach (var touch in _touches)
            {
                // Feet rest a skin above a slope, which is less along its normal. More would push them down it every tick.
                float room = touch.Normal.Y > .5f ? Skin * touch.Normal.Y : Skin;
                float missing = room - touch.Gap - Dot(touch.Normal, along);
                if (!(missing > 1e-5f)) continue;
                along += Scale(touch.Normal, missing);
                any = true;
            }
            if (!any) break;
        }
        float length = Length(along);
        if (!(length > 1e-5f)) return;
        bool still = true;
        foreach (var touch in _touches) still &= touch.Gap >= 0 || _world.IsStill(touch.Body);
        if (still && length > RecoverSpeed * seconds) along = Scale(along, RecoverSpeed * seconds / length);
        var feet = Feet;
        if (_world.CastMover(Core(core, feet, 0), _settings.Radius, along, View, out var stop)) along = Scale(along, stop.Time);
        Feet = feet + along;
        float deepest = 0;
        foreach (var touch in _touches) deepest = MathF.Max(deepest, -touch.Gap - Dot(touch.Normal, along));
        if (deepest > Skin) Squeezed = deepest;
    }

    // The axis of the capsule. A lift raises only its lower end.
    private Span<Vector3> Core(Span<Vector3> core, Vector3 feet, float lift)
    {
        float low = _settings.Radius + Skin, high = MathF.Max(_settings.Height - _settings.Radius + Skin, low);
        core[0] = feet + new Vector3(0, MathF.Min(low + lift, high), 0);
        core[1] = feet + new Vector3(0, high, 0);
        return core;
    }
}
