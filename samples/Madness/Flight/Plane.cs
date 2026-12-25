using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>One of the three engines: 0 in the nose, 1 under the left wing, 2 under the right wing.</summary>
internal sealed class Engine
{
    /// <summary>What is left of it, from 0 for scrap to 1.</summary>
    public float Health { get; set; } = 1;
    public bool Runs { get; set; } = true;
    /// <summary>How hot it is: 0 as cold as the ice outside, .6 as it should be, 1 at the end of the red.</summary>
    public float Heat { get; set; } = .55f;
    /// <summary>What it gives now, from 0 to 1.</summary>
    public float Power { get; set; }
    /// <summary>Turns of the propeller since the start, and turns a second.</summary>
    public double Turns { get; set; }
    public float Rate { get; set; }
    /// <summary>It coughs for this many more ticks.</summary>
    public int Cough { get; set; }
}

/// <summary>
/// A plane with three engines on skis, as a body in the air. The stick asks for a bank and a pull, and the wings give what speed and air allow: too slow
/// and they stall, too high and nothing is left to climb with. It has weight, so it answers late.
/// </summary>
internal sealed class Plane(Airfoil wing, Aloft air)
{
    /// <summary>Where the skis and the tail touch, seen from the middle of its weight.</summary>
    public static readonly Vector3[] Feet = [new(-2.1f, -2.35f, -1.1f), new(2.1f, -2.35f, -1.1f), new(0, -1.25f, 7.6f)];
    /// <summary>How far its nose points up while it stands.</summary>
    public const float Standing = .1255f;

    public Airfoil Wing { get; } = wing; public Aloft Air { get; } = air;
    public Vector3 At { get; set; } public Vector3 Velocity { get; set; } public Quaternion Turn { get; set; } = Quaternion.Identity;
    /// <summary>Turning about right, up and back, in radians per second, as the plane sees it.</summary>
    public Vector3 Spin { get; set; }
    public Engine[] Engines { get; } = [new(), new(), new()];
    /// <summary>From 0 to 1. Above .85 the engines get hot.</summary>
    public float Throttle { get; set; } = .6f;
    /// <summary>Ice on the wings, from 0 to 1. It takes lift and adds drag.</summary>
    public float Ice { get; set; }
    /// <summary>What is left in the tanks, from 0 to 1, and the seconds that a full tank lasts at cruise.</summary>
    public float Fuel { get; set; } = 1; public float Endurance { get; set; } = 1800;
    /// <summary>Metres above the sea at which full power just keeps it level.</summary>
    public float Ceiling { get; set; } = 8000;
    /// <summary>How well the stick is answered, from 0 to 1.</summary>
    public float Obeys { get; set; } = 1;
    /// <summary>How soft the rudder and the ailerons have gone, from 0 to 1. Then the outer engine has to push the nose around, and the stick works both.</summary>
    public float Soft { get; set; }
    /// <summary>One engine against the other: 1 pushes with the left one and turns right, -1 the other way.</summary>
    public float Against { get; set; }
    /// <summary>What rock has done to the left and the right end of the wing, from 0 to 1. It stays.</summary>
    public float[] Scars { get; } = [0, 0];
    /// <summary>What hard snow has done to the left and the right ski, from 0 to 1. A bent ski brakes and pulls to its side. It stays.</summary>
    public float[] Skis { get; } = [0, 0];
    /// <summary>The ski that has broken off, 0 left or 1 right, or -1. The stump of its leg ploughs through the snow.</summary>
    public int Gone { get; set; } = -1;
    /// <summary>What the engines give more than they should for a minute or so, with everything that is left in the tanks: 1 is what they were built for.</summary>
    public float Strong { get; set; } = 1;
    /// <summary>How firmly something holds its skis to the snow, from 0 to 1. The engines alone do not get it off.</summary>
    public float Held { get; set; }
    /// <summary>The height of the snow where it is known better than the ground of the level knows it.</summary>
    public Func<float, float, float>? Snow { get; set; }
    public float High(Terrain ground, float x, float z) => Snow?.Invoke(x, z) ?? ground.Height(x, z);
    /// <summary>What the pilot asks for: bank to the right and pull, each from -1 to 1.</summary>
    public float Bank { get; set; } public float Pull { get; set; }

    // What the tick found, for instruments, sound, guide and picture.
    public Vector3 Wind { get; private set; } public float Speed { get; private set; } public float Thick { get; private set; } = .62f; public float Angle { get; private set; }
    /// <summary>Height over the ground.</summary>
    public float Over { get; private set; } = 1000;
    /// <summary>What presses the pilot into the seat, in weights.</summary>
    public Vector3 Load { get; private set; } = Vector3.UnitY;
    public bool Stalled { get; private set; } public bool Grounded { get; private set; }
    /// <summary>From 0 to 1: how close the wings are to giving up. The whole plane shakes.</summary>
    public float Shudder { get; private set; }
    /// <summary>The hardest knock of this tick on the skis, in metres per second.</summary>
    public float Knock { get; private set; }
    /// <summary>How much faster the air rises under the right wing than under the left one. The hands feel it in the wheel.</summary>
    public float Twist { get; private set; }
    /// <summary>Radians right of north, up, and right wing down.</summary>
    public double Heading { get; private set; } public float Nose { get; private set; } public float Roll { get; private set; }
    public Vector3 Ahead => Exact.Rotate(-Vector3.UnitZ, Turn);
    public float Slowest => Wing.Slowest(Thick, Ice);
    public float Give => (Engines[0].Power + Engines[1].Power + Engines[2].Power) / 3;

    /// <summary>Put it somewhere, in flight or on its skis.</summary>
    public void Place(Vector3 at, double heading, float speed, float climb, Terrain? ground)
    {
        At = at; bool stands = speed < 1; Turn = Exact.Mul(Exact.Turn(Vector3.UnitY, -heading), Exact.Turn(Vector3.UnitX, stands ? Standing : climb + Airfoil.Level)); var way = Exact.Direction(heading, climb); Velocity = Exact.Scale(way, speed); Spin = default; Speed = speed; Thick = Air.Thick(at.Y);
        if (ground != null && stands) At = At with { Y = ground.Height(at.X, at.Z) + 2.2f }; Look(); foreach (var e in Engines) e.Rate = e.Runs ? 12 : 0;
    }

    private void Look()
    {
        var a = Ahead; var r = Exact.Rotate(Vector3.UnitX, Turn); var u = Exact.Rotate(Vector3.UnitY, Turn); Heading = Aloft.Arc(a.X, -a.Z); Nose = (float)Aloft.Arc(a.Y, MathF.Sqrt(a.X * a.X + a.Z * a.Z)); Roll = (float)Aloft.Arc(-r.Y, u.Y);
    }

    public void Tick(Terrain? ground, bool safe = false)
    {
        const float dt = World.Dt, G = Airfoil.Gravity; Thick = Air.Thick(At.Y); Wind = Air.Wind(ground, At); if (Grounded && Exact.Length(Velocity) < 3) Wind = Exact.Scale(Wind, .3f);
        var up = Exact.Rotate(Vector3.UnitY, Turn); var right = Exact.Rotate(Vector3.UnitX, Turn); var ahead = Ahead; var wind = Velocity - Wind; Speed = MathF.Max(0, Exact.Dot(wind, ahead)); float press = MathF.Min(2.2f, Wing.Press(Speed, Thick)), grip = MathF.Sqrt(press);
        Run(dt);

        // ---- Forces, in metres per second squared
        var force = Wing.Pull(Velocity, Wind, Turn, Thick, out float angle, ice: Ice); Angle = angle; float edge = Airfoil.Stall * (1 - .3f * Ice); Stalled = Speed > 6 && angle > edge && !Grounded; float shudder = Grounded ? 0 : Math.Clamp((angle - edge * .72f) / (edge * .3f), 0, 1); Shudder += (shudder - Shudder) * .15f;
        // Full power climbs well at the height of the camp and only just holds the plane at its ceiling.
        float rest = Math.Clamp((Ceiling - Air.Above(At.Y)) / 4200, -.5f, 1.1f), full = G * (1 / Wing.Glide + .17f * rest); force += Exact.Scale(ahead, full * Strong * Give * MathF.Min(1.9f, 1.95f - .95f * Speed / Wing.Cruise));
        // Idle propellers are three brakes.
        if (Throttle < .1f) force -= Exact.Scale(ahead, G * .085f * MathF.Min(1.5f, press));

        // ---- Turning
        var spin = Spin; float bankNow = MathF.Sqrt(MathF.Max(0, 1 - right.Y * right.Y)), climb = Speed > 5 ? Math.Clamp(wind.Y / MathF.Max(5, Exact.Length(wind)), -.9f, .9f) : 0;
        // Hands off, it keeps its way. A pull asks for up to nearly two weights.
        float hold = MathF.Sqrt(1 - climb * climb) / MathF.Max(.42f, MathF.Abs(up.Y)), want = (up.Y < 0 ? .3f : hold) + (Pull > 0 ? Pull * 1.0f : Pull * .9f), most = float.Lerp(.140f, edge * 1.12f, Math.Clamp(Pull, 0, 1));
        float aim = Math.Clamp(Airfoil.Angle(want / MathF.Max(.12f, press)), -.16f, most), path = Speed > 8 ? (Exact.Dot(force, up) - G * up.Y) / Speed : 0; if (Grounded) path = MathF.Max(0, path); // The snow carries it.
        float torn = Stalled ? .35f : 1;
        spin.X += ((press * 14 * (aim - angle)) * Obeys + 4.2f * grip * (path - spin.X) - (Stalled ? 1.1f : 0)) * dt;
        float bank = (float)Aloft.Arc(-right.Y, bankNow), over = Bank * .98f - (up.Y < 0 ? MathF.CopySign(1.4f, bank) : bank), roll = Math.Clamp(over * 1.5f, -.75f, .75f) * MathF.Min(1.1f, grip) * torn * Obeys * (1 - .72f * Soft);
        spin.Z += (2.6f * MathF.Min(1.2f, grip) + .2f) * (-roll - spin.Z) * dt;
        float slip = Speed > 6 ? Exact.Dot(wind, right) / MathF.Max(6, Exact.Length(wind)) : 0, around = Speed > 10 ? -G * (-right.Y) / Speed : 0; spin.Y += (press * 5.5f * -slip + 2.6f * grip * (around - spin.Y)) * dt;
        // An engine that is out pulls the nose to its side, ice makes one wing heavier, and a stall drops one.
        spin.Y += ((Engines[2].Power - Engines[1].Power) * .16f * (1 + Soft) - Bank * Soft * .10f) * dt; spin.Z += ((Engines[2].Power - Engines[1].Power) * Soft * 1.15f + (Scars[0] - Scars[1]) * .10f) * MathF.Min(1, press) * dt; spin.Z += (Ice * .25f * MathF.Min(1, press) + (Stalled ? (slip > 0 ? .9f : -.9f) : 0)) * dt;
        // Gusts take hold of the ends of the wings.
        Twist = 0; if (!Grounded && press > .1f) { float l = Air.Wind(null, At - Exact.Scale(right, 11)).Y, r = Air.Wind(null, At + Exact.Scale(right, 11)).Y; Twist = r - l; spin.Z += Math.Clamp((r - l) * .10f, -1.2f, 1.2f) * MathF.Min(1, grip) * dt; }

        // ---- Skis on snow
        Knock = 0; bool touched = Grounded; Grounded = false; var before = force;
        if (ground != null)
        {
            Over = At.Y - High(ground, At.X, At.Z);
            if (Over < 14) for (int i = 0; i < 3; i++)
            {
                var arm = Exact.Rotate(i == Gone ? Feet[i] + new Vector3(0, .85f, 0) : Feet[i], Turn); var foot = At + arm; float deep = High(ground, foot.X, foot.Z) - foot.Y; if (deep <= 0) continue;
                var turn = Exact.Rotate(Spin, Turn); var moves = Velocity + Cross(turn, arm); float dx = (High(ground, foot.X + 1, foot.Z) - High(ground, foot.X - 1, foot.Z)) / 2, dz = (High(ground, foot.X, foot.Z + 1) - High(ground, foot.X, foot.Z - 1)) / 2, n = 1 / MathF.Sqrt(1 + dx * dx + dz * dz); var normal = new Vector3(-dx * n, n, -dz * n);
                float into = -Exact.Dot(moves, normal); if (!touched) Knock = MathF.Max(Knock, into); float share = i == 2 ? .16f : .42f, press1 = Math.Clamp(share * G * deep / .22f + share * 11 * into, 0, share * G * 14); Grounded = true; if (i < 2) Skis[i] = MathF.Min(1, Skis[i] + MathF.Max(0, press1 / (share * G) - 2.4f) * .9f * dt);
                // Skis glide forward and hold sideways. Without power the snow brakes.
                float along = Exact.Dot(moves, ahead), side = Exact.Dot(moves, right), rub = (i == Gone ? .75f : (Throttle < .08f ? .24f : .07f) * (i < 2 ? 1 + 1.2f * Skis[i] : 1)) * press1; var push = Exact.Scale(normal, press1) + Exact.Scale(ahead, -Math.Clamp(along * 3, -rub, rub)) + Exact.Scale(right, -Math.Clamp(side * 3, -.7f * press1, .7f * press1));
                force += push; var lever = Exact.Rotate(Cross(arm, push), Exact.Back(Turn)); spin += new Vector3(lever.X / 19, lever.Y / 30, lever.Z / 22) * dt;
            }
            // What clings to the legs lets it creep, not roll.
            if (Held > 0 && Grounded) { var flat = Velocity with { Y = 0 }; float pace = Exact.Length(flat); force -= Exact.Scale(flat, (1.2f + 5 * Held) * MathF.Min(1, pace / .4f)); }
            // On one ski the belly ploughs through the snow, and a wing that hangs does not carry.
            if (Gone >= 0 && Over < 5) force -= new Vector3(Velocity.X * .36f, MathF.Max(0, Velocity.Y) * 2 + 4, Velocity.Z * .36f);
            if (Grounded) { spin = new(spin.X * .97f, spin.Y * .97f, spin.Z * .95f); spin.Y -= Bank * Math.Clamp(Exact.Length(Velocity) / 12, 0, 1) * 1.1f * dt + Bank * Give * .35f * dt; }
        }

        Load += (Exact.Rotate(Exact.Scale(force, 1 / G), Exact.Back(Turn)) - Load) * .35f;
        Velocity += new Vector3(force.X, force.Y - G, force.Z) * dt; At += Velocity * dt; Spin = new(Math.Clamp(spin.X, -2.5f, 2.5f), Math.Clamp(spin.Y, -2, 2), Math.Clamp(spin.Z, -2.5f, 2.5f));
        var half = Exact.Scale(Spin, dt / 2); var q = Exact.Mul(Turn, new(half.X, half.Y, half.Z, 1)); float norm = 1 / MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z + q.W * q.W); Turn = new(q.X * norm, q.Y * norm, q.Z * norm, q.W * norm); Look();
        if (ground != null && safe) { float least = High(ground, At.X, At.Z) + 1.2f; if (At.Y < least) (At, Velocity) = (At with { Y = least }, Velocity with { Y = MathF.Max(0, Velocity.Y) }); }
    }

    private void Run(float dt)
    {
        float cold = Math.Clamp(Speed / Wing.Cruise, .2f, 1.4f); Fuel = MathF.Max(0, Fuel - (.25f + 1.25f * Throttle * Throttle) / .7f / Endurance * dt * (Engines[0].Runs || Engines[1].Runs || Engines[2].Runs ? 1 : 0));
        for (int i = 0; i < 3; i++)
        {
            // What one engine gives more the other gives less, and it gets hot for it.
            var e = Engines[i]; float asks = Math.Clamp(Throttle + (i == 1 ? .5f : i == 2 ? -.5f : 0) * Against, 0, 1.15f);
            if (Fuel <= 0 || e.Health <= 0) e.Runs = false; if (e.Cough > 0) e.Cough--;
            // Hot when it works hard and slowly, cold when it idles in the wind.
            float warm = e.Runs ? .30f + .30f * asks + .55f * MathF.Max(0, asks - .8f) / .2f + .35f * (1 - e.Health) * Throttle - .10f * (cold - 1) : 0; e.Heat += (warm - e.Heat) * dt / (e.Runs ? 16 : 40);
            if (e.Runs && e.Heat > .96f) e.Health = MathF.Max(0, e.Health - (e.Heat - .96f) * .08f * dt);
            float want = !e.Runs || e.Cough / 7 % 2 == 1 ? 0 : (.10f + .90f * asks) * (.35f + .65f * e.Health) * Math.Clamp(e.Heat * 4, .25f, 1); e.Power += (want - e.Power) * (e.Cough > 0 ? .3f : .035f + .03f * MathF.Abs(Against));
            float rate = e.Runs ? 9 + 22 * e.Power : Speed > 25 ? 3.5f : 0; e.Rate += (rate - e.Rate) * .03f; e.Turns += e.Rate * dt;
        }
    }
    private static Vector3 Cross(Vector3 a, Vector3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
}
