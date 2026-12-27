using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A body that nobody holds up anymore. It takes over the pose and the speed that the fighter had, crumples or is thrown,
/// loses its sword and lies on whatever is there. It falls in a small world of its own, so it never moves anybody else.
/// </summary>
internal sealed class Fall
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Kind, Build> Builds = [];
    private sealed record Build(SkinnedModel Model, RagdollPart[] Parts);
    private static readonly RagdollSettings Muscles = new() { BraceTime = .55f, Brace = 1.5f, BraceHertz = 3.2f, Limp = .16f, PushSpeed = 7, RiseTime = .42f };

    private readonly Kind _kind; private readonly RigidWorld _world = new() { AngularDamping = .35f, LinearDamping = .02f }; private readonly Ragdoll _doll; private readonly Bone[] _scaled = new Bone[Rig.Count], _curl = new Bone[Rig.Count];
    private readonly JointPose[] _joints = new JointPose[Rig.Count]; private int _sword = -1, _grip = -1, _ticks; private readonly bool _drops; private int _up; private float _drop, _swordDrop; private bool _rested;

    /// <param name="before">The local transforms that were shown a tick ago, and the placement they went with.</param>
    /// <param name="push">The speed that the blow adds, in metres a second, and where it lands.</param>
    /// <param name="drops">Whether the hand lets go of the sword.</param>
    public Fall(Kind kind, World world, ReadOnlySpan<Bone> before, (Vector3 At, float Yaw) from, ReadOnlySpan<Bone> now, (Vector3 At, float Yaw) here, Vector3 carried, Vector3 push, Vector3 at, bool drops)
    {
        _kind = kind; float s = kind.Scale;
        foreach (var solid in world.Level.Solids)
        {
            var gap = Vector3.Max(Vector3.Zero, Vector3.Abs(solid.Center - here.At) - solid.HalfSize); if (gap.LengthSquared() > 49 || solid.HalfSize.X < .02f) continue;
            _world.Add(RigidMotion.Static, [RigidShape.Box(solid.HalfSize)], solid.Center, friction: .75f);
        }
        foreach (var ramp in world.Level.Ramps)
        {
            var near = Vector2.Clamp(new(here.At.X, here.At.Z), ramp.Min, ramp.Max); if (Vector2.Distance(near, new(here.At.X, here.At.Z)) > 7) continue;
            var points = new Vector3[8]; var middle = (ramp.Min + ramp.Max) / 2; float Height(float x, float z) => ramp.BaseHeight + (x - ramp.Min.X) * ramp.Gradient.X + (z - ramp.Min.Y) * ramp.Gradient.Y; var center = new Vector3(middle.X, Height(middle.X, middle.Y), middle.Y);
            for (int i = 0; i < 8; i++) { float x = (i & 1) == 0 ? ramp.Min.X : ramp.Max.X, z = (i & 2) == 0 ? ramp.Min.Y : ramp.Max.Y; points[i] = new Vector3(x, Height(x, z) - ((i & 4) == 0 ? 0 : .6f), z) - center; }
            _world.Add(RigidMotion.Static, [RigidShape.Convex(ConvexHull.FromPoints(points))], center, friction: .8f);
        }
        var build = Builds.GetValue(kind, Make); _doll = new(_world, build.Model, build.Parts, Muscles, friction: .75f);
        Scale(before, _scaled, s); _doll.Track(_scaled, Rig.Placement(from.At, from.Yaw, 1)); Scale(now, _scaled, s); _doll.Track(_scaled, Rig.Placement(here.At, here.Yaw, 1)); _doll.Fall();
        foreach (int body in _doll.Bodies)
        {
            // The blow throws what it hits, and the feet stay behind. That is what topples a body.
            var state = _world[body]; float high = (state.CenterOfMass.Y - here.At.Y) / (1.5f * s), near = Exp(-Vector3.DistanceSquared(state.CenterOfMass, at) / (.12f * s * s));
            _world.SetVelocity(body, state.Velocity + carried * float.Lerp(.75f, 1, high) + push * (Math.Clamp(high, .08f, 1.15f) + .35f * near), state.AngularVelocity);
        }
        // What the muscles still try: the knees give way and the trunk curls around the wound.
        kind.Solve(new Pose { Hips = new(0, .60f, -.06f), Pelvis = new(.1f, .10f, .1f), Chest = new(.25f, .38f, .15f), Head = new(.2f, .75f, .1f), Grip = new(-.30f, .62f, .34f), Blade = Pose.Edge(new(-.5f, -.6f, .5f), -Vector3.UnitY), Fist = new(.10f, .86f, .32f), Board = Pose.Face(new(.8f, -.2f, .5f), Vector3.UnitY) },
            new(new(.13f, 0, .10f), .2f, 0), new(new(-.15f, 0, -.20f), -.5f, .5f), _curl);
        Scale(_curl, _curl, s);
        Rig.Resolve(now, here.At, here.Yaw, s, _joints); _drops = drops; if (kind.Weapon.Bone != Rig.Sword) return;
        // Cover the visible shaft on both sides of the grip, including the long butt of the halberd.
        var grip = _joints[Rig.Sword]; var (butt, tip) = kind.WeaponEnds;
        float end = Max(tip, kind.Weapon.To.Z), start = Min(-.12f, butt);
        _sword = _world.Add(RigidMotion.Dynamic, [
            RigidShape.Box(new Vector3(.012f, .026f, (end - .10f) / 2) * s, new Vector3(0, 0, (end + .10f) / 2) * s, density: 3),
            RigidShape.Box(new Vector3(.016f, .10f, .016f) * s, new Vector3(0, 0, .095f) * s, density: 3),
            RigidShape.Box(new Vector3(.018f, .018f, (.09f - start) / 2) * s, new Vector3(0, 0, (.09f + start) / 2) * s, density: 3)],
            grip.Position, grip.Rotation, friction: .45f, restitution: .22f);
        foreach (string part in (string[])["forearm.R", "arm.R", "chest"]) _world.Ignore(_sword, _doll.Body(part));
        _world.SetVelocity(_sword, _world[_doll.Body("forearm.R")].Velocity, _world[_doll.Body("forearm.R")].AngularVelocity * .5f); _grip = _world.AddBall(_doll.Body("forearm.R"), _sword, grip.Position, Vector3.Transform(Vector3.UnitZ, grip.Rotation), 1.2f);
    }

    /// <summary>Everything lies still.</summary>
    public bool Rested => _rested;
    public RagdollRest Rest => _doll.Rest;
    public bool Rising => _doll.Mode == RagdollMode.Rising;
    public bool Risen => _doll.Mode == RagdollMode.Animated;

    /// <summary>Advance one tick and write how the body lies into its bones.</summary>
    /// <param name="bones">The pose the fighter would have. It is what the body blends back into when it gets up.</param>
    public void Step(World world, string id, Span<Bone> bones, Vector3 root, float yaw)
    {
        float s = _kind.Scale; _ticks++;
        if (!_rested && !Rising && !Risen)
        {
            if (_drops && _ticks == 16 && _grip >= 0) { _world.RemoveJoint(_grip); _grip = -1; }
            _doll.Aim(_curl); float falling = _world[_doll.Bodies[0]].Velocity.Y, dropping = _sword >= 0 ? _world[_sword].Velocity.Y : 0; _world.Step();
            // The ground stops it.
            float hit = _world[_doll.Bodies[0]].Velocity.Y - falling; if (hit > 1.1f && _drop <= 0) { world.Say("fall", _world[_doll.Bodies[0]].Position, -Vector3.UnitY, Math.Clamp(hit / 3, .4f, 2), id); _drop = 24; } _drop--;
            if (_sword >= 0 && _grip < 0) { float ring = (_world[_sword].Velocity.Y - dropping) * 1; if (_kind.Weapon.Stuff == Stuff.Steel && ring > .8f && _swordDrop <= 0) { world.Say("drop", _world[_sword].Position, -Vector3.UnitY, Math.Clamp(ring / 3, .2f, 1), id); _swordDrop = 9; } _swordDrop--; }
            if (_doll.Rest.Still > .8f && (_sword < 0 || _world[_sword].Velocity.LengthSquared() < .01f) || _ticks > 720) _rested = true;
        }
        var placement = Rig.Placement(root, yaw, 1); Scale(bones, _scaled, s);
        Span<JointPose> target = stackalloc JointPose[Rig.Count]; if (Rising) Rig.Resolve(_scaled, root, yaw, 1, target);
        _doll.Apply(_scaled, placement);
        Settle(world.Level, _scaled, target, root, yaw);
        if (!_rested) _doll.Track(_scaled, placement); Scale(_scaled, bones, 1 / s);
        Skeleton.Plates(bones); Rig.Resolve(bones, root, yaw, s, target);
        if (_kind.Plated) SeatPlates(world.Level, bones, target);
        // The tumbling forearms have moved since the strigoi planted its hands.
        if (_kind.Bind == Frame.Strigoi.Bind)
        {
            foreach (int tail in (ReadOnlySpan<int>)[Frame.TailL, Frame.TailR])
            {
                var cloth = bones[tail]; var arm = target[cloth.Parent];
                var knot = arm.Position + Vector3.Transform(cloth.Translation * s, arm.Rotation);
                float height = world.Level.Ground(knot, .20f, .30f * s, out var floor) ? (knot.Y - floor.Height) / s : .30f;
                var drape = Turn.Yaw(yaw) * Beast.Linen(tail == Frame.TailL ? 1 : -1, height);
                bones[tail] = cloth with { Rotation = Turn.Between(arm.Rotation, drape) };
            }
        }
        if (_sword < 0) return;
        // The weapon lies in world space. Rotating a hand-relative offset through the recovery
        // would sweep a long blade or shaft deep underground.
        var hand = target[Rig.HandR]; var sword = _world[_sword]; var back = Quaternion.Conjugate(hand.Rotation);
        float take = Rising || Risen ? Turn.Smooth(++_up / 24f) : 0;
        var grip = Vector3.Lerp(sword.Position, target[Rig.Sword].Position, take);
        var turn = Quaternion.Slerp(sword.Orientation, target[Rig.Sword].Rotation, take);
        var along = Vector3.Transform(Vector3.UnitZ, turn);
        var (butt, tip) = _kind.WeaponEnds;
        if (tip > 0 && butt < 0 && world.Level.Ground(grip, .1f, Max(tip, -butt) * s, out var ground))
        {
            // Let the edge, fork or crossguard touch first. A gripped weapon can pivot,
            // while one that has come loose can also rest on its side.
            float edge = Abs(Vector3.Transform(Vector3.UnitY, turn).Y), side = Abs(Vector3.Transform(Vector3.UnitX, turn).Y);
            float guard = (_kind.Span > 0 ? .022f : .14f) * edge;
            float head = _kind.Weapon.Radius;
            if (head < .04f) head = .012f;
            else if (_kind.Span > 0) head *= _kind.Span > .5f ? 1.8f * edge : side;
            else if (_kind.Weapon.Stuff == Stuff.Steel) head *= 3 * edge;
            float room = (grip.Y - ground.Height) / s;
            float lift = Max(0, Max(guard - room - .09f * along.Y, head - room - tip * along.Y));
            if (lift > 0 && _grip < 0) { grip.Y += lift * s; room += lift; }
            room = Max(.012f, room);
            float slope = Math.Clamp(along.Y, Min(0, (Max(.012f, head) - room) / tip), (room - .012f) / -butt);
            var flat = along with { Y = 0 };
            if (slope != along.Y && flat.LengthSquared() > 1e-6f)
                turn = Turn.Arc(along, Vector3.Normalize(flat) * Sqrt(Max(0, 1 - slope * slope)) + Vector3.UnitY * slope) * turn;
        }
        bones[Rig.Sword] = bones[Rig.Sword] with { Translation = Vector3.Transform(grip - hand.Position, back) / s, Rotation = Quaternion.Normalize(back * turn) };
    }

    public void Rise() => _doll.Rise();

    // Contact at the articulated plates, after tracking, leaves the simulated body and its weight alone.
    private void SeatPlates(Level level, Span<Bone> bones, ReadOnlySpan<JointPose> joints)
    {
        float s = _kind.Scale;
        // The pauldrons slide on their straps when the shoulder takes the weight.
        foreach (int cap in (ReadOnlySpan<int>)[Rig.CopL, Rig.CopR])
        {
            var at = joints[cap].Position;
            if (!level.Ground(at, .08f, .20f * s, out var floor)) continue;
            var localUp = Vector3.Transform(Vector3.UnitY, Quaternion.Conjugate(joints[cap].Rotation));
            float reach = (localUp * new Vector3(.14f, .105f, .17f)).Length();
            float lift = Math.Clamp((floor.Height - at.Y) / s + reach, 0, .065f);
            var plate = bones[cap];
            bones[cap] = plate with { Translation = plate.Translation + Vector3.Transform(Vector3.UnitY * lift, Quaternion.Conjugate(joints[plate.Parent].Rotation)) };
        }
        // Pivot the neck just enough to keep the skull of the helm clear. Crests and horns carry no weight.
        var neck = joints[Rig.Neck]; var head = joints[Rig.Head];
        var centre = head.Position + Vector3.Transform(new Vector3(0, .095f, .005f) * s, head.Rotation);
        if (!level.Ground(centre, .08f, .18f * s, out var ground)) return;
        var up = Vector3.Transform(Vector3.UnitY, Quaternion.Conjugate(head.Rotation));
        float depth = ground.Height - centre.Y + (up * new Vector3(.11f, .165f, .165f)).Length() * s;
        var axis = Vector3.Cross(centre - neck.Position, Vector3.UnitY);
        float lever = axis.Length(); if (depth <= 0 || lever < 1e-5f) return;
        var nod = Quaternion.CreateFromAxisAngle(axis / lever, Min(.30f, depth / lever) * Turn.Smooth(lever / (.06f * s)));
        bones[Rig.Neck] = bones[Rig.Neck] with { Rotation = Turn.Between(joints[Rig.Chest].Rotation, nod * neck.Rotation) };
    }

    // A blend of local joint turns sweeps the boots through the floor as the hips turn upright.
    // Carry each ankle from where it lay to its animated position in world space and bend the knee to match.
    private void Settle(Level level, Span<Bone> bones, Span<JointPose> target, Vector3 root, float yaw)
    {
        float s = _kind.Scale, t = Rising ? Turn.Smooth(_doll.Time / Muscles.RiseTime) : 0;
        Span<JointPose> now = stackalloc JointPose[Rig.Count]; Rig.Resolve(bones, root, yaw, 1, now);
        if (!Rising) now.CopyTo(target);
        if (t == 0) now.CopyTo(_joints);
        // A shield is strapped to the forearm. If the rim bears weight, lift that arm at
        // the shoulder while keeping the forearm and shield together at their current angle.
        if (_kind.HasShield)
        {
            var shield = now[Rig.Shield]; var arm = now[Rig.ArmL]; var elbow = now[Rig.ForeL];
            Vector3 Low(float x, float y) => shield.Position + Vector3.Transform(new Vector3(x, y, Heater.Back(x, y)) * s, shield.Rotation);
            var edge = Low(0, -.405f);
            foreach (var p in (ReadOnlySpan<Vector3>)[Low(-.26f, .30f), Low(.26f, .30f), Low(-.23f, -.15f), Low(.23f, -.15f)])
                if (p.Y < edge.Y) edge = p;
            if (level.Ground(edge, .35f, .04f, out var hit) && hit.Height > edge.Y)
            {
                var delta = elbow.Position - arm.Position; var flat = delta with { Y = 0 };
                float y = Min(delta.Length() * .98f, delta.Y + hit.Height - edge.Y);
                if (flat.LengthSquared() > 1e-6f && y > delta.Y)
                {
                    var raised = Turn.Arc(delta, Vector3.Normalize(flat) * Sqrt(Max(0, delta.LengthSquared() - y * y)) + Vector3.UnitY * y) * arm.Rotation;
                    bones[Rig.ArmL] = bones[Rig.ArmL] with { Rotation = Turn.Between(now[Rig.ClavL].Rotation, raised) };
                    bones[Rig.ForeL] = bones[Rig.ForeL] with { Rotation = Turn.Between(raised, elbow.Rotation) };
                }
            }
        }

        // Turn the knees out and draw the shins back before setting the feet under the body.
        // Blend headings and heights separately so a folded limb can turn without snapping across its joint.
        float from = 1 - Turn.Smooth(t / .65f);
        foreach (int leg in (ReadOnlySpan<int>)[Rig.ThighL, Rig.ThighR])
        {
            int foot = leg + 2;
            // Both rises plant the left foot first. Keep the other shin tucked until its step.
            float to = Turn.Smooth(leg == Rig.ThighL ? .45f : .78f, 1, t);
            var hip = now[leg].Position; var outside = Vector3.Transform(leg == Rig.ThighL ? Vector3.UnitX : -Vector3.UnitX, Turn.Yaw(yaw));
            var shoe = Quaternion.Slerp(_joints[foot].Rotation, target[foot].Rotation, t);
            // The toe plate projects beyond the ball of the foot, and the spur behind the heel.
            var toes = shoe * bones[foot + 1].Rotation;
            float ball = Vector3.Transform(bones[foot + 1].Translation, shoe).Y;
            float toe = ball + Min(Vector3.Transform(new Vector3(0, -.03f, .09f), toes).Y, Vector3.Transform(new Vector3(0, -.03f, .14f), toes).Y) * s;
            float heel = Vector3.Transform(new Vector3(0, -Rig.Ankle, -.09f), shoe).Y * s;
            float sole = Vector3.Transform(new Vector3(0, -Rig.Ankle, .12f), shoe).Y * s;
            float bottom = Min(sole, Min(heel, toe)) - Abs(Vector3.Transform(Vector3.UnitX, shoe).Y) * .035f * s;
            float floor = level.Ground(Vector3.Lerp(_joints[foot].Position, target[foot].Position, t), .15f, .45f, out var ground) ? ground.Height : Rising ? root.Y : float.NegativeInfinity;
            float plate = level.Ground(Vector3.Lerp(_joints[leg + 1].Position, target[leg + 1].Position, t), .15f, .45f, out ground) ? ground.Height : Rising ? root.Y : float.NegativeInfinity;
            if (!Rising && now[foot].Position.Y + bottom >= floor && now[leg + 1].Position.Y >= plate + .095f * s) continue;

            Vector3 Reach(Vector3 start, Vector3 before, Vector3 after, Vector3 guide, float length, float height)
            {
                float TurnFrom(Vector3 v) => Atan2(guide.Z * v.X - guide.X * v.Z, Vector3.Dot(guide, v));
                var flat = Vector3.Transform(guide, Turn.Yaw(TurnFrom(before) * from + TurnFrom(after) * to));
                float y = Math.Clamp(height - start.Y, -length, length);
                return start + Vector3.UnitY * y + flat * Sqrt(Max(0, length * length - y * y));
            }
            float high = float.Lerp(_joints[leg + 1].Position.Y, target[leg + 1].Position.Y, t) + .32f * s * t * (1 - t);
            float low = float.Lerp(_joints[foot].Position.Y, target[foot].Position.Y, t);
            // If a knee lands while the thigh is almost vertical, forward flexion absorbs
            // the remaining drop. Keep the boot aimed at its physical contact point.
            var bend = _joints[leg + 1].Position - _joints[leg].Position;
            if (!Rising) bend += Vector3.Transform(Vector3.UnitZ, _joints[leg].Rotation) * Max(0, plate + .095f * s - high) * 2;
            var knee = Reach(hip, bend, target[leg + 1].Position - target[leg].Position, outside, Rig.Thigh * _kind.Legs * s, Max(high, plate + .095f * s));
            var ankle = Reach(knee, _joints[foot].Position - (Rising ? _joints[leg + 1].Position : knee), target[foot].Position - target[leg + 1].Position, -Turn.Heading(yaw), Rig.Shin * _kind.Legs * s, Max(low, floor - bottom));
            var thigh = Quaternion.Slerp(_joints[leg].Rotation, target[leg].Rotation, t); var shin = Quaternion.Slerp(_joints[leg + 1].Rotation, target[leg + 1].Rotation, t);
            var upper = Turn.Arc(Vector3.Transform(-Vector3.UnitY, thigh), knee - hip) * thigh;
            var lower = Turn.Arc(Vector3.Transform(-Vector3.UnitY, shin), ankle - knee) * shin;
            bones[leg] = bones[leg] with { Rotation = Turn.Between(now[Rig.Hips].Rotation, upper) };
            bones[leg + 1] = bones[leg + 1] with { Rotation = Turn.Between(upper, lower) };
            bones[foot] = bones[foot] with { Rotation = Turn.Between(lower, shoe) };
        }
    }

    // Only the bones that every body has fall. A jaw or fingers follow them.
    private static void Scale(ReadOnlySpan<Bone> from, Span<Bone> to, float s) { for (int i = 0; i < Rig.Count; i++) to[i] = from[i] with { Translation = from[i].Translation * s }; }

    private static Build Make(Kind kind)
    {
        float s = kind.Scale; var bones = new Bone[Rig.Count]; kind.Solve(kind.Stand, new(new(.1f, 0, 0), 0, 0), new(new(-.1f, 0, 0), 0, 0), bones);
        // The bind pose at the size and with the limbs of this kind.
        var at = new Vector3[Rig.Count]; for (int i = 0; i < bones.Length; i++) { var offset = (i == Rig.Hips ? Rig.At(Rig.Hips) + Vector3.UnitY * ((kind.Legs - 1) * (Rig.Thigh + Rig.Shin)) : bones[i].Translation) * s; bones[i] = bones[i] with { Translation = offset, Rotation = Quaternion.Identity }; at[i] = offset + (bones[i].Parent < 0 ? default : at[bones[i].Parent]); }
        Vector3 V(float x, float y, float z) => new Vector3(x, y, z) * s;
        // A breastplate keeps the arms farther from the body than cloth does.
        float shell = kind.Plated ? .025f : 0, inward = kind.Plated ? 1.3f : 1.5f;
        var parts = new List<RagdollPart>
        {
            new("hips", RigidShape.Box(V(.150f + shell, .095f, .110f + shell), at[Rig.Hips] + V(0, .01f, 0), density: kind.Plated ? .7f : 1)),
            new("belly", RigidShape.Box(V(.135f + shell, .085f, .105f + shell), at[Rig.Belly] + V(0, .02f, 0))) { Swing = .30f, Twist = .30f },
            new("chest", RigidShape.Box(V(.170f, .125f, .130f + shell), at[Rig.Chest] + V(0, .08f, .005f))) { Swing = .30f, Twist = .30f },
            new("head", RigidShape.Sphere((.125f + shell * .6f) * s, at[Rig.Head] + V(0, .09f, .01f))) { Swing = .60f, Twist = .8f },
        };
        foreach (var (side, x, arm, thigh) in new[] { ("L", 1f, Rig.ArmL, Rig.ThighL), ("R", -1f, Rig.ArmR, Rig.ThighR) })
        {
            parts.Add(RagdollPart.Limb($"thigh.{side}", at[thigh], at[thigh + 1] + V(0, .02f, 0), .085f * s, .085f * s, .82f) with { Swing = .78f, Twist = .4f, Cone = new(.28f * x, -.84f, .50f) });
            parts.Add(RagdollPart.Limb($"shin.{side}", at[thigh + 1], at[thigh + 2] + V(0, .02f, 0), .066f * s, .070f * s, .75f) with { Axis = Vector3.UnitX, Lower = 0, Upper = 2.3f });
            parts.Add(new($"foot.{side}", RigidShape.Box(V(.058f, .045f, .160f), at[thigh + 2] + V(0, -.045f, .080f), density: .72f)) { Swing = .5f, Twist = .25f, Along = -Vector3.UnitY });
            parts.Add(RagdollPart.Limb($"arm.{side}", at[arm], at[arm + 1] + V(0, .02f, 0), (.056f + shell) * s, (.058f + shell) * s, kind.Plated ? .56f : 1) with { Swing = inward, Twist = .9f, Along = -Vector3.UnitY, Cone = new(kind.Plated ? 1.05f * x : .75f * x, -.40f, .55f) });
            // The hand and the shield belong to the forearm.
            var fore = RagdollPart.Limb($"forearm.{side}", at[arm + 1], at[arm + 2] + V(0, -.10f, 0), (.042f + shell * .6f) * s, (.044f + shell * .6f) * s, kind.Plated ? .60f : 1) with { Axis = Vector3.UnitX, Lower = -2.3f, Upper = 0 };
            if (x > 0 && kind.HasShield) fore = fore with { Shapes = [.. fore.Shapes, RigidShape.Box(V(.018f, .32f, .24f), at[Rig.Shield] + V(.100f, -.02f, 0), density: .6f)] };
            parts.Add(fore);
        }
        // A model needs a mesh. This one is never drawn.
        var mesh = new Mesh([new(default, Vector3.UnitY, Vector4.One, default), new(Vector3.UnitX, Vector3.UnitY, Vector4.One, default), new(Vector3.UnitZ, Vector3.UnitY, Vector4.One, default)], [0, 1, 2]); var weight = new SkinWeights(0, 0, 0, 0, Vector4.UnitX);
        return new(new(mesh, bones, [0], [Matrix4x4.Identity], [weight, weight, weight], []), [.. parts]);
    }
}
