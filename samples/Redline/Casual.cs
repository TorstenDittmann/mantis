using System.Numerics;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    partial struct Car
    {
        public readonly float CasualGrip => Stage == 1 ? 1.1f : Stage == 2 ? .94f : 1;

        // Round the ends of the roadside obstacles. Hitting one still costs
        // speed and bends the cage, but projecting the impulse through the
        // body keeps a small corner knock from turning into a spin or roll.
        void Bump(int node, Vector3 point, Vector2 normal, float depth)
        {
            var inward = Vector2.Normalize(new Vector2(-1, Slope(S))) * CopySign(1, Offset);
            normal = Vector2.Normalize(normal + 1.35f * inward);
            X += normal.X * depth;
            S += normal.Y * depth;
            Vector2 forward = new(Sin(Heading), Cos(Heading)), right = new(forward.Y, -forward.X);
            float nx = Vector2.Dot(right, normal), nf = Vector2.Dot(forward, normal);
            float closing = -(Speed * nf + Lateral * nx);
            if (closing <= 0) return;
            float impulse = closing * 1.28f;
            // A sliding contact also opposes motion along the barrier. Bound
            // friction by the normal impulse and never reverse the tangent.
            float friction = Math.Clamp(Speed * nx - Lateral * nf, -.25f * impulse, .25f * impulse);
            Speed += nf * impulse - nx * friction;
            Lateral += nx * impulse + nf * friction;
            YawRate = Math.Clamp(YawRate - (point.Z * nx + point.X * nf) * impulse * .072f, -1.6f, 1.6f);
            RollRate = Math.Clamp(RollRate - (point.Y - .077f) * nx * impulse * .31f, -2.5f, 2.5f);
            ImpactAt(node, Vector3.TransformNormal(new(nx, 0, -nf), Matrix4x4.Transpose(Attitude)), closing, impulse);
        }

        // A steering request sets the arc of the tyres' path. The body can turn
        // ahead of that arc under the handbrake and settle back onto it on exit.
        // Neither direction depends on the centreline or the next bend.
        void DriveCasual(PlayerCommand input, float v)
        {
            // At speed, soften small stick corrections and brief key taps.
            // Build lock faster once committed, with a quicker return to centre.
            float request = (float)input.MoveX, pace = Min(1, v / 34);
            float turnIn = .13f / (1 + .019f * v) * (1 + pace * (Abs(Steer) - .28f) * .48f);
            float rate = request * Steer < 0 || Abs(request) < Abs(Steer) ? .165f : turnIn;
            Steer += Math.Clamp(request - Steer, -rate, rate);
            float steer = Steer * (1 - (.29f + .12f * pace) * (1 - Abs(Steer)));
            float gas = (float)input.MoveY, service = Max(0, -(float)input.Lean);
            BrakePressure += Math.Clamp(service - BrakePressure, -.25f, .22f);
            // Require a deliberate brake hold to engage reverse. Once engaged,
            // a lighter squeeze controls the backing speed.
            float back = gas > 0 ? 0 : Max(-gas, service);
            bool reverseHeld = back > (ReverseDelay > 12 ? .05f : .5f);
            ReverseDelay = reverseHeld && Speed < .25f && !Slide ? ReverseDelay + 1 : 0;
            bool reversing = ReverseDelay > 12;
            float brake = reversing ? 0 : Max(-gas, BrakePressure);
            if (reversing) gas = -back;
            else if (gas < 0) gas = 0;
            Pedal += Math.Clamp(gas - Pedal, -.34f, .23f);
            // Take up rear brake pressure over ten ticks. Releasing the
            // lever frees the wheels faster than pulling it locks them.
            EBrake += Math.Clamp((Slide ? 1 : 0) - EBrake, -.15f, .10f);
            Brake = Slide || brake > 0 || Speed < 0 && gas > 0;

            float grip = CasualGrip;
            var tune = Spec.Casual;
            float power = Min(tune.Launch, tune.Power / Max(v, 1));
            power *= (Shift > 0 ? .71f : 1) * (1 - Damage * .0015f);
            float throttle = Max(0, Pedal) * (1 - brake);
            float drive = reversing ? Max(8 * Pedal, -9 * back - Speed) : throttle * power;
            // The rear can step out once its wheels start to lock. At low
            // speed just slow down. At high speed limit lateral velocity.
            float slideGain = Math.Clamp((Speed - 4) / 9, 0, 1) * Min(1, tune.SlideSpeed / Max(1, v));
            // At speed the tyres share grip between drive and cornering.
            // The hatch runs a little wider under power than the GT.
            float push = Max(0, 2 * throttle - 1) * Abs(steer) * (1 - EBrake)
                * Math.Clamp((Speed - 13) / 11, 0, 1) * tune.Push;
            // Trail braking brings the nose into the bend. A moderate squeeze
            // leaves more cornering grip than standing on the pedal.
            float braking = Min(1, brake * 2.5f) * (1 - EBrake) * Math.Clamp((Speed - 5) / 10, 0, 1);
            float trail = braking * (1 - .35f * brake);
            float assist = Assist switch { 1 => .5f, 2 => 0, _ => 1 };
            float grade = (Height(S + .5f) - Height(S - .5f)) * Cos(Heading);
            float lockAngle = .60f / (1 + .0028f * v * v);
            WheelAngle = steer * lockAngle + assist * Math.Clamp(Lateral / Max(5, v), -.35f, .35f) * .58f;

            const float dt = 1f / 180;
            for (int sub = 0; sub < 3; sub++)
            {
                Cage?.Advance(dt);
                if (Tumbling)
                {
                    treadSpeed *= 1 - dt * (.65f + BrakePressure * 10);
                    WheelSpin += treadSpeed * (dt / .36f);
                    Tumble(dt);
                    continue;
                }
                // Limit suspension rebound when braking hard at full lock.
                // Only the springs see this limit. Recompute acceleration
                // from the full forces below before integrating velocity.
                float transfer = braking > 0 ? 11 / Max(11, braking * Sqrt(Accel * Accel + SideForce * SideForce)) : 1;
                Accel *= transfer;
                Springs(dt, SideForce * transfer, Sin(Heading), Cos(Heading));
                float contact = Min(1, Grounded * .36f);
                float shoulder = Math.Clamp((Abs(Offset) - 3.9f) * .6f, 0, 1);
                float traction = contact * grip * (1 - .18f * shoulder);
                float speed = Abs(Speed), direction = Math.Clamp(Speed, -1, 1);
                float resistance = .23f + .0036f * speed * speed + (Abs(gas) < .05f ? .95f : 0);
                if (Speed < 0 && !reversing) resistance += 5 * contact;
                // Rolling tyres scrub much less speed than sliding ones.
                // Turning alone should not slow the car like a hard stop.
                float drift = 0;
                if (EBrake > 0)
                {
                    float rearSpeed = .5f * (Abs(treadSpeed.Z) + Abs(treadSpeed.W));
                    float locked = Math.Clamp(1 - rearSpeed / Max(speed, 1), 0, 1);
                    drift = slideGain * EBrake * (.4f + .6f * locked);
                }
                float scrub = speed * ((.08f + .14f * drift) * steer * steer * (1 - .65f * brake) + .21f * shoulder);
                float pull = drive * (1 - EBrake * .67f);
                float stopping = (15.5f * brake + 8.7f * EBrake * (1 - brake) + scrub) * traction;
                Accel = pull * traction - 6 * grade - direction * (resistance + stopping);
                float next = Speed + dt * Accel;
                if (!reversing && gas <= 0 && next < 0 && Speed >= 0) next = 0;
                if (speed < .12f && Abs(drive) < .1f) next = 0;
                Speed = next;
                Lateral *= 1 - dt * contact * Max(0, 10 - speed);

                float slip = Atan2(-Lateral * direction, Max(speed, 2));
                // Unloaded steering response. The tyres limit the actual arc below.
                float lockRate = Min(tune.Lock * speed, Min(tune.YawLimit, 28 / Max(speed, 1)));
                float turnRate = direction * lockRate;
                // Let the driver pivot out of a jam even if the front bumper
                // is pressed against a post and the driven wheels are spinning.
                if (Cage != null && Abs(Offset) > 2 && speed < 4 && Abs(drive) > 1)
                    turnRate = float.Lerp(turnRate, CopySign(1.28f, drive), 1 - speed * .25f);
                // The short hatch changes direction more readily. The GT
                // rotates farther on power and holds a slide until the driver
                // lifts or countersteers. Never add yaw from throttle alone.
                float bite = trail * Min(1, (Loads.X + Loads.Y) * 1.7f);
                // A larger steering angle still turns the tyres, but a loaded
                // contact patch saturates. At full lock the 28 m/s² demand
                // yields about 14.5 m/s² before surface and pedal effects.
                float demand = steer * turnRate * speed / 17;
                float gripRate = steer * turnRate / Sqrt(1 + demand * demand);
                float arc = gripRate * traction * (1 - push - .09f * drift + .26f * bite);
                float lead = steer * direction * (.057f * Min(1, speed / 16)
                    + .33f * push + .05f * bite + (.24f + throttle * tune.SlideLead) * drift);
                float error = lead - slip;
                float hold = steer * slip < 0 ? 0 : throttle * Math.Clamp((Abs(slip) - .1f) * 6, 0, 1) * (1 - drift);
                float catchRate = (4.5f + 2.6f * assist) * (1 - hold * tune.SlideHold) * (1 - .4f * drift);
                float turn = arc + Math.Clamp(error * catchRate, -2, 2);
                YawRate += (turn - YawRate) * (dt * 15 * contact);
                Heading += YawRate * dt;

                // Rotate the retained velocity into the new body frame. A
                // countersteer can catch the yaw without killing forward speed.
                float path = arc - error * traction;
                float angle = (YawRate - path) * dt;
                float sn = Sin(angle), cs = Cos(angle);
                (Lateral, Speed) = (Lateral * cs - Speed * sn, Speed * cs + Lateral * sn);
                SideForce = Math.Clamp(path * Speed, -15, 15);
                Skid = Max(Abs(slip), Max(.36f * drift, .075f * Abs(steer)));
                for (int i = 0; i < 4; i++)
                {
                    float available = 13 * Loads[i] * grip;
                    // The original two arcade cars use their reference fixed
                    // wheel split. The new entries spin their driven tyres.
                    float share = i < 2 ? .27f : .23f;
                    float force = (pull - 15.5f * brake * direction) * share;
                    if (Model >= 2)
                        force += pull * ((i < 2 ? Spec.Front : 100 - Spec.Front) / 200f - share);
                    if (i >= 2) force -= EBrake * 10 * direction;
                    RotateTyre(i, dt, force, Math.Clamp(force, -available, available), available, .19f);
                }
                X += (Sin(Heading) * Speed + Cos(Heading) * Lateral) * dt;
                S = Math.Clamp(S + (Cos(Heading) * Speed - Sin(Heading) * Lateral) * dt, -4, Length);
                Collide();
            }
        }
    }
}
