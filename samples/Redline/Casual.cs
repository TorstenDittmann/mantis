using System.Numerics;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    partial struct Car
    {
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
            Speed += nf * impulse;
            Lateral += nx * impulse;
            YawRate = Math.Clamp(YawRate - (point.Z * nx + point.X * nf) * impulse * .072f, -1.6f, 1.6f);
            RollRate = Math.Clamp(RollRate - (point.Y - .077f) * nx * impulse * .31f, -2.5f, 2.5f);
            ImpactAt(node, Vector3.TransformNormal(new(nx, 0, -nf), Matrix4x4.Transpose(Attitude)), closing, impulse);
        }

        // A steering request sets the arc of the tyres' path. The body can turn
        // ahead of that arc under the handbrake and settle back onto it on exit.
        // Neither direction depends on the centreline or the next bend.
        void DriveCasual(PlayerCommand input, float v)
        {
            float request = (float)input.MoveX;
            float rate = request * Steer < 0 || Abs(request) < Abs(Steer) ? .165f : .135f / (1 + .022f * v);
            Steer += Math.Clamp(request - Steer, -rate, rate);
            float steer = Steer * (.74f + .26f * Steer * Steer);
            float gas = (float)input.MoveY, service = Max(0, -(float)input.Lean);
            BrakePressure += Math.Clamp(service - BrakePressure, -.25f, .22f);
            bool back = gas < 0 || gas == 0 && service > .2f;
            ReverseDelay = back && Speed < .25f ? ReverseDelay + 1 : 0;
            bool reversing = ReverseDelay > 12;
            float brake = reversing ? 0 : Max(-gas, BrakePressure);
            if (reversing && gas == 0) gas = -service;
            Pedal += Math.Clamp(gas - Pedal, -.34f, .23f);
            EBrake += Math.Clamp((Slide ? 1 : 0) - EBrake, -.085f, .21f);
            Brake = Slide || brake > 0 || Speed < 0 && gas > 0;

            float grip = Stage == 1 ? .85f : Stage == 2 ? .94f : 1;
            float power = Coupe ? Min(10.9f, 259 / Max(v, 1)) : Min(11.8f, 228 / Max(v, 1));
            power *= (Shift > 0 ? .71f : 1) * (1 - Damage * .0015f);
            float drive = reversing ? Max(7 * Pedal, -9 - Speed) : Max(0, Pedal) * power * (1 - brake);
            float drift = EBrake * Math.Clamp((v - 3) / 8, 0, 1);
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
                Springs(dt, SideForce, Sin(Heading), Cos(Heading));
                float contact = Min(1, Grounded * .36f);
                float shoulder = Math.Clamp((Abs(Offset) - 3.9f) * .6f, 0, 1);
                float traction = contact * grip * (1 - .18f * shoulder);
                float speed = Abs(Speed), direction = Math.Clamp(Speed, -1, 1);
                float resistance = .23f + .0036f * speed * speed + (Abs(gas) < .05f ? .95f : 0);
                // Scrub speed on tight turns. A quick handbrake tap costs less
                // momentum than dragging the rear axle through the whole bend.
                float scrub = speed * (.40f * steer * steer + .21f * shoulder);
                float pull = drive * (1 - EBrake * .58f);
                float stopping = (15.5f * brake + 8.2f * EBrake + scrub) * traction;
                Accel = pull * traction - 6 * grade - direction * (resistance + stopping);
                float next = Speed + dt * Accel;
                if (!reversing && gas <= 0 && next < 0 && Speed >= 0) next = 0;
                if (speed < .12f && Abs(drive) < .1f) next = 0;
                Speed = next;
                Lateral *= 1 - dt * contact * Max(0, 10 - speed);

                float slip = Atan2(-Lateral * direction, Max(speed, 2));
                float lockRate = Min(.24f * speed, Min(1.42f, 28 / Max(speed, 1)));
                float turnRate = direction * lockRate;
                // Let the driver pivot out of a jam even if the front bumper
                // is pressed against a post and the driven wheels are spinning.
                if (Cage != null && Abs(Offset) > 2 && speed < 4 && Abs(drive) > 1)
                    turnRate = float.Lerp(turnRate, CopySign(1.28f, drive), 1 - speed * .25f);
                float arc = steer * turnRate * traction * (1 + .19f * drift);
                float lead = steer * direction * (.057f * Min(1, speed / 16) + .53f * drift);
                float error = lead - slip;
                float turn = arc + Math.Clamp(error * (4.5f + 2.6f * assist), -2, 2);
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
                    float force = (pull - 15.5f * brake * direction) * (i < 2 ? .27f : .23f);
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
