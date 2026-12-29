using System.Numerics;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    public override CommandBindings Bindings { get; } = RacingControls();

    static CommandBindings RacingControls()
    {
        // Record two independent pedals through existing continuous command axes.
        // Keep the original stick, WASD and arrow inputs for one-pedal driving.
        Dictionary<string, string> map = new(CommandBindings.Default.Map)
        {
            ["PadRightTrigger"] = "Forward",
            ["PadLeftTrigger"] = "LeanLeft",
            ["PadDPadRight"] = "Fire"
        };
        return CommandBindings.Create(map).Remap("Tab", "KeyG").Remap("Mouse2", "KeyB").Remap("Mouse0", "KeyH");
    }

    // Deterministic stage furniture shared by the renderer and the contact solver.
    static int FromGate(int s, int stage)
    {
        if (stage < 3) return s % 600;
        int gate = s >= StageLength(stage) ? 3 : s >= GateAt(stage, 2) ? 2 : s >= GateAt(stage, 1) ? 1 : 0;
        return s - GateAt(stage, gate);
    }
    static bool Guard(int s, int side, int stage = 0)
        => s >= 0 && (FromGate(s, stage) < 28 || (s / 36 + side + 3) % 5 == 0);
    static float Barrier(int s, int side, int stage = 0)
    {
        // Ramp out at the end of a protected section instead of leaving a square end.
        for (int d = 0; d < 8; d++)
            if (Guard(s - d, side, stage) || Guard(s + d, side, stage)) return side * (5.65f + .5f * d);
        return side * 9.65f;
    }
    static float Tree(int s, int side, int stage = 0)
        => 7.8f + 14 * Abs(Sin(17.22f * s + side * 2.47f)) + (s >= 0 && FromGate(s, stage) < 26 ? 8 : 0);

    partial struct Car
    {
        // Tread speed in m/s. A rolling tyre relaxes towards the slip needed
        // to carry its share of the drive force. Excess torque spins it up, or
        // locks it under the handbrake. A lifted wheel keeps its momentum.
        float RotateTyre(int i, float dt, float demand, float traction, float grip, float response)
        {
            float rolling = Speed - (i % 2 == 0 ? -TrackHalf : TrackHalf) * YawRate;
            float tread = treadSpeed[i];
            bool locking = i >= 2 && EBrake > 0;
            if (grip > .001f)
            {
                float slip = .105f * traction / grip;
                float relaxation = locking ? response * (1 - EBrake) : response;
                tread = float.Lerp(tread, rolling + Abs(rolling) * slip, relaxation);
            }
            // Wheel inertia 1.36 kg m², 0.36 m radius, forces per vehicle mass.
            tread += (demand - traction) * (Spec.Mass * .36f * .36f / 1.36f) * dt;
            if ((locking || BrakePressure > 0) && tread * rolling < 0) tread = 0;
            treadSpeed[i] = Math.Clamp(tread, -65, 65);
            WheelSpin[i] += treadSpeed[i] * (dt / .36f);
            return locking ? Math.Clamp(1 - Abs(tread) / Max(.5f, Abs(rolling)), 0, 1) : 0;
        }

        const float TrackHalf = .861f, WheelbaseHalf = 1.26f;
        public static int Corner(int side, int end) => (side > 0 ? 1 : 0) + (end > 0 ? 2 : 0);

        readonly float Foot(int i, float sn, float cs)
        {
            float x = (i % 2 == 0 ? -1 : 1) * TrackHalf, z = (i < 2 ? 1 : -1) * WheelbaseHalf;
            float station = S + cs * z - sn * x;
            float lateral = X + sn * z + cs * x - Road(station);
            return Height(station) + Rise(station, lateral);
        }

        public void Settle()
        {
            Hubs = default;
            float sn = Sin(Heading), cs = Cos(Heading);
            for (int i = 0; i < 4; i++) Hubs[i] = Foot(i, sn, cs);
            BodyY = (Hubs.X + Hubs.Y + Hubs.Z + Hubs.W) * .25f;
            Pitch = (Hubs.X + Hubs.Y - Hubs.Z - Hubs.W) / (4 * WheelbaseHalf);
            Roll = (Hubs.Y + Hubs.W - Hubs.X - Hubs.Z) / (4 * TrackHalf);
            Compression = new(.085f);
            Loads = new(.27f, .27f, .23f, .23f);
            HeaveRate = PitchRate = RollRate = 0;
            Settled = true;
        }

        // 200 mm travel. A corner at full droop
        // carries no load until its tyre reaches the surface again.
        void Springs(float dt, float lateral, float sn, float cs)
        {
            const float gravity = 9.81f;
            var tune = Spec;
            float mass = tune.Mass;
            // The smooth, high-grip pass gets firmer damping and roll bars.
            // Keep spring preload and ride height unchanged for the kerbs.
            float bumpRate = Stage == 1 ? 2600 : 2150;
            float reboundRate = Stage == 1 ? 3900 : 3200;
            float bar = Stage == 1 ? 10900 : 7300;
            float lift = 0, rollMoment = 0, pitchMoment = 0;
            Grounded = 0;
            Vector4 travel = default;
            for (int i = 0; i < 4; i++)
            {
                float arm = (i % 2 == 0 ? -1 : 1) * TrackHalf;
                float rest = BodyY + arm * Roll + (i < 2 ? 1 : -1) * WheelbaseHalf * Pitch;
                float ground = Foot(i, sn, cs);
                Hubs[i] = Max(ground, rest - .085f);
                travel[i] = .085f + ground - rest;
                if (travel[i] > 0) Grounded++;
            }
            for (int i = 0; i < 4; i++)
            {
                float rate = (travel[i] - Compression[i]) / dt;
                float spring = (i < 2 ? tune.FrontSpring : tune.RearSpring) * travel[i];
                float damper = (rate > 0 ? bumpRate : reboundRate) * Math.Clamp(rate, -2.5f, 2.5f);
                float bump = Max(0, travel[i] - .185f) * 110000;
                float antiRoll = bar * (travel[i] - travel[i ^ 1]);
                float force = travel[i] <= 0 ? 0 : Math.Clamp(spring + damper + bump + antiRoll, 0, 15000);
                lift += force;
                rollMoment += force * (i % 2 == 0 ? -TrackHalf : TrackHalf);
                pitchMoment += force * (i < 2 ? 1.16f : -1.36f);
                Loads[i] = force / (mass * gravity);
            }
            Compression = travel;
            HeaveRate += (lift / mass - gravity) * dt;
            RollRate += (rollMoment + mass * .39f * lateral) * dt / 575;
            PitchRate += (pitchMoment + mass * .49f * Accel) * dt / 1760;
            BodyY += HeaveRate * dt;
            Roll = Math.Clamp(Roll + RollRate * dt, -.48f, .48f);
            Pitch = Math.Clamp(Pitch + PitchRate * dt, -.5f, .5f);
        }

        const float Center = .61f;
        public readonly Matrix4x4 Attitude => Matrix4x4.CreateRotationZ(Roll) * Matrix4x4.CreateRotationX(Pitch);

        void ImpactAt(int node, Vector3 local, float closing, float impulse)
        {
            if (closing < 1.2f) return;
            var cage = Cage!;
            cage.Strike(node, local * Min(29, closing * 1.02f + impulse * .48f));
            if (ContactDelay > 0 || closing < 1.65f) return;
            ContactPoint = cage.At(node);
            Impact = Min(1, closing / 14);
            ContactDelay = 11;
            Damage = Math.Min(100, Damage + (int)Ceiling(.82f + .101f * impulse * closing));
            Crashes++;
        }

        void Displace(Vector2 normal, float depth)
        {
            if (Stage >= 3) Advance(normal.X * depth, normal.Y * depth);
            else
            {
                X += normal.X * depth;
                S += normal.Y * depth;
            }
        }

        // Apply the normal impulse at the actual deformed contact point. In
        // the horizontal plane, X is across the stage and Y is station.
        void Contact(int node, Vector3 point, Vector2 normal, float depth)
        {
            if (Casual && !Tumbling)
            {
                Bump(node, point, normal, depth);
                return;
            }
            Vector2 forward = new(Sin(Heading), Cos(Heading)), right = new(forward.Y, -forward.X);
            float nx = Vector2.Dot(right, normal), nf = Vector2.Dot(forward, normal);
            float lever = -point.Z * nx - point.X * nf;
            float height = point.Y - .077f;
            float torque = -height * nx;
            float closing = -(Speed * nf + Lateral * nx + YawRate * lever + RollRate * torque);
            Displace(normal, depth);
            if (closing <= 0) return;
            float impulse = (1.09f + .16f * Exp(-closing * .23f)) * closing / (1 + lever * lever / 1.42f + torque * torque / .47f);
            float tangentArm = point.Z * nf - point.X * nx;
            float scrape = Math.Clamp((Lateral * nf - Speed * nx - YawRate * tangentArm) / (1 + tangentArm * tangentArm / 1.42f), -.36f * impulse, .36f * impulse);
            Speed += nf * impulse + nx * scrape;
            Lateral += nx * impulse - nf * scrape;
            YawRate = Math.Clamp(YawRate + (lever * impulse + tangentArm * scrape) / 1.42f, -5, 5);
            RollRate = Math.Clamp(RollRate + torque * impulse / .47f, -10, 10);
            PitchRate = Math.Clamp(PitchRate - height * nf * impulse / 1.44f, -2.6f, 2.6f);
            ImpactAt(node, Vector3.TransformNormal(new(nx, 0, -nf), Matrix4x4.Transpose(Attitude)), closing, impulse);
            // Switch to full ground contacts without injecting an upward launch.
            // Any lift must come from the suspension or the next wheel impulse.
            if (Abs(RollRate) > 3.45f) Tumbling = true;
        }

        readonly record struct ContactPatch(int Node, Vector3 Arm, Vector2 Normal, float Depth);

        void Collide()
        {
            float offset = Offset;
            // The closest obstacle centre is 5.2 m off the centreline. The
            // maximum road slope is 1.05, and the outermost node is within
            // 2.28 m of the mass centre plus up to .49 m of deformation.
            if (Abs(offset) < (Cage == null ? 1.1f : .35f)) return;
            float sn = Sin(Heading), cs = Cos(Heading);
            var rotation = Attitude;
            // Project the rotated body box onto the local road normal. The
            // allowance covers curvature over the car and both contact radii.
            float slope = Slope(S);
            var axis = Vector3.TransformNormal(new(cs + slope * sn, 0, slope * cs - sn), Matrix4x4.Transpose(rotation));
            float reach = Abs(axis.X) * .786f + Abs(axis.Y) * .806f + Abs(axis.Z) * Structure.Half(Coupe)
                + axis.Length() * (.205f + .33f + (Cage?.Peak ?? 0)) + .34f;
            if (Abs(offset) + reach < 5.2f) return;

            // All 45 nodes can only reach ten neighbouring station samples.
            int origin = (int)Floor(S) - 4, side = offset > 0 ? 1 : -1;
            Span<Vector2> rail = stackalloc Vector2[10];
            Span<float> road = stackalloc float[10];
            for (int j = 0; j < rail.Length; j++)
            {
                int s = origin + j;
                road[j] = Road(s);
                rail[j] = new(road[j] + Barrier(s, side, Stage), s);
            }
            Span<ContactPatch> rows = stackalloc ContactPatch[5];
            rows.Clear();
            ContactPatch first = default;
            var rest = Structure.Shape(Coupe);
            for (int i = 0; i < Structure.Count; i++)
            {
                var r = Vector3.TransformNormal((Cage?.At(i) ?? rest[i]) - Vector3.UnitY * Center, rotation);
                Vector2 p = new(X + cs * r.X - sn * r.Z, S - sn * r.X - cs * r.Z);
                float off = p.X - Road(p.Y);
                if (side * off < 4) continue;
                float h = BodyY + Center + r.Y - Height(p.Y) - Rise(p.Y, off);
                int near = (int)Floor(p.Y);
                int row = i / 3 % 5;
                var best = rows[row];
                for (int s = near - 1; s <= near + 1; s++)
                {
                    int k = s - origin;
                    Vector2 a = rail[k], ab = rail[k + 1] - a;
                    if (h < 1.13f || Abs(off) > 8.8f) Test(a + ab * Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1), .115f);
                    if (s % 11 == 0 && h < 1) Test(new(road[k] + side * 6.7f, s), .52f);
                    if (s % 19 == 0 && h < 1) Test(new(road[k] + side * 7, s), .36f);
                    if (s % 2 == 0 && RoadTree(Stage, s, side)) Test(new(road[k] + side * Tree(s, side, Stage), s), .27f);
                    if (FromGate(s, Stage) == 0) Test(new(road[k] + side * 5.2f, s), .33f);
                }
                rows[row] = best;
                if (best.Depth > first.Depth) first = best;
                void Test(Vector2 center, float radius)
                {
                    Vector2 delta = p - center;
                    float length = delta.Length();
                    float depth = radius + Structure.Radius(i) - length;
                    if (depth > best.Depth && length >= .00001f)
                        best = new(i, r, delta / length, depth);
                }
            }
            if (first.Depth <= 0) return;
            Cage ??= new(Coupe);
            Contact(first.Node, first.Arm, first.Normal, first.Depth);
            // Resolve a second separated contact against the updated velocity.
            // Subtract the first positional correction to avoid double ejection.
            ContactPatch second = default;
            foreach (var other in rows)
            {
                if (other.Depth <= second.Depth || Vector3.DistanceSquared(first.Arm, other.Arm) < 1.44f) continue;
                float remaining = other.Depth - first.Depth * Vector2.Dot(other.Normal, first.Normal);
                if (remaining >= -.004f) second = other;
            }
            if (second.Depth > 0)
            {
                float depth = second.Depth - first.Depth * Vector2.Dot(second.Normal, first.Normal);
                Contact(second.Node, second.Arm, second.Normal, Max(0, depth));
            }
            S = Math.Clamp(S, -4, Length);
        }

        // Unconstrained roll about the longitudinal axis. Wheel, sill,
        // pillar and roof contacts support the car once it trips.
        void Tumble(float dt)
        {
            var cage = Cage!;
            Grounded = 0;
            Loads = default;
            Compression = default;
            HeaveRate -= 9.81f * dt;
            RollRate *= 1 - .22f * dt;
            PitchRate *= 1 - 1.6f * dt;
            YawRate *= 1 - .88f * dt;
            Roll += RollRate * dt;
            Pitch = Math.Clamp(Pitch + PitchRate * dt, -.72f, .72f);
            BodyY += HeaveRate * dt;
            float sn = Sin(Heading), cs = Cos(Heading);
            Advance((sn * Speed + cs * Lateral) * dt, (cs * Speed - sn * Lateral) * dt);
            float turn = YawRate * dt;
            Heading += turn;
            (Lateral, Speed) = (Lateral * Cos(turn) - Speed * Sin(turn), Speed * Cos(turn) + Lateral * Sin(turn));
            var rotation = Attitude;
            float correction = 0;
            for (int i = -4; i < Structure.Count; i++)
            {
                int wheel = i + 4;
                var p = i < 0 ? new Vector3(wheel % 2 == 0 ? -TrackHalf : TrackHalf, .36f, wheel < 2 ? -1.26f : 1.26f) : cage.At(i);
                var r = Vector3.TransformNormal(p - Vector3.UnitY * Center, rotation);
                float station = S - sn * r.X - cs * r.Z;
                float offset = X + cs * r.X - sn * r.Z - Road(station);
                float radius = i < 0 ? .36f - .21f * Abs(Sin(Roll)) : Structure.Radius(i);
                float penetration = Height(station) + Rise(station, offset) + radius - BodyY - Center - r.Y;
                if (penetration < 0) continue;
                if (i < 0) Grounded++;
                correction = Max(correction, penetration);
                float closing = -HeaveRate - r.X * RollRate + r.Z * PitchRate;
                if (closing <= 0) continue;
                float impulse = (1 + (closing > 1 ? .13f : 0)) * closing / (1 + r.X * r.X / .47f + r.Z * r.Z / 1.44f);
                HeaveRate += impulse;
                RollRate += r.X * impulse / .47f;
                PitchRate -= r.Z * impulse / 1.44f;
                float slide = Math.Clamp((Lateral - r.Y * RollRate) / (1 + r.Y * r.Y / .47f), -.64f * impulse, .64f * impulse);
                Lateral -= slide;
                RollRate += slide * r.Y / .47f;
                Speed -= Math.Clamp(Speed, -.44f * impulse, .44f * impulse);
                if (i >= 0) ImpactAt(i, Vector3.TransformNormal(Vector3.UnitY, Matrix4x4.Transpose(rotation)), closing, impulse);
            }
            BodyY += correction * .8f;
            if (Cos(Roll) < -.25f && !Inverted) { Inverted = true; Rolls++; }
            if (Cos(Roll) > .5f) Inverted = false;
            if (Grounded > 0 && Cos(Roll) > .977f && Abs(RollRate) < 2.8f && HeaveRate < 1.6f)
            {
                Tumbling = false;
                Landings++;
                Settle();
                SideForce = Accel = 0;
            }
            Collide();
        }
    }
}
