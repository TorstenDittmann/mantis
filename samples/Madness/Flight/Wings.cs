using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// The air that carries wings: how thick it is, and how it moves between mountains. Planes and Old Ones fly in the same air. Everything here is plain
/// arithmetic, so a flight is the same on every machine.
/// </summary>
/// <param name="sea">How far the height zero of this land lies above the sea, in metres.</param>
internal sealed class Aloft(float sea)
{
    /// <summary>What the wind of <see cref="World.Air"/> has carried its gusts along so far.</summary>
    private Vector2 _travel; private WindField _field = new() { GustSize = 260 };
    /// <summary>A column of rising (or, below zero, sinking) air. It leans with nothing and reaches from its foot upward.</summary>
    internal readonly record struct Column(Vector3 Foot, float Radius, float Speed, float Tall = 4000);
    /// <summary>Rising and sinking air that a chapter puts somewhere.</summary>
    public List<Column> Columns { get; } = [];
    /// <summary>Wind that a chapter adds: the tick, the place and the wind so far give the wind there. It must be plain arithmetic.</summary>
    public Func<int, Vector3, Vector3, Vector3>? More { get; set; }
    private int _tick;
    /// <summary>How hard the mountains bend the wind up and down. Zero is flat air.</summary>
    public float Slopes { get; set; } = 1;

    /// <summary>How thick the air is: 1 at the sea, two thirds at Lake's camp, .47 in the pass.</summary>
    public float Thick(float height) { float h = MathF.Max(0, height + sea) / 8900; return 1 / (1 + h * (1 + h * (.5f + h * .1667f))); }
    /// <summary>Metres above the sea.</summary>
    public float Above(float height) => height + sea;

    public void Tick(World world) { _tick = world.Tick; var wind = world.Air.Wind; _travel += wind * World.Dt; _field = new() { Velocity = wind, Gusts = Math.Clamp(world.Air.Gusts, 0, 1), GustSize = 260, Travel = WindField.Wrap(_travel.X, _travel.Y, 260) }; }

    /// <summary>The wind at a point: slower close to the ground, up where it meets a slope, down behind it, and rough everywhere.</summary>
    public Vector3 Wind(Terrain? ground, Vector3 at)
    {
        var wind = _field.At(at); float strong = MathF.Sqrt(wind.X * wind.X + wind.Z * wind.Z), up = 0;
        if (ground != null)
        {
            const float Step = 120; float h = ground.Height(at.X, at.Z), over = MathF.Max(0, at.Y - h);
            // Whoever dares to fly low hides from the wind.
            float low = over / (over + 45); wind = new(wind.X * (.25f + .75f * low), 0, wind.Z * (.25f + .75f * low));
            float dx = (ground.Height(at.X + Step, at.Z) - ground.Height(at.X - Step, at.Z)) / (2 * Step), dz = (ground.Height(at.X, at.Z + Step) - ground.Height(at.X, at.Z - Step)) / (2 * Step);
            // The air follows the slope, close to it most of all. Behind a ridge it falls.
            float fade = 1 / (1 + over / 420 * (1 + over / 420)); up = Math.Clamp((wind.X * dx + wind.Z * dz) * fade * Slopes, -16, 16); up *= MathF.Min(1, over / 25);
        }
        foreach (var c in Columns)
        {
            float x = at.X - c.Foot.X, z = at.Z - c.Foot.Z, r = (x * x + z * z) / (c.Radius * c.Radius), y = (at.Y - c.Foot.Y) / c.Tall; if (r > 4 || y is < -.05f or > 1) continue;
            // A core that carries, and a rim that sinks a little, so that the edge can be felt.
            up += c.Speed * (1 - r) / (1 + r * r) * MathF.Min(1, 4 * (1 - y));
        }
        wind.Y = 0; if (More != null) { var more = More(_tick, at, new(wind.X, up, wind.Z)); (wind, up) = (more, more.Y); strong = MathF.Sqrt(wind.X * wind.X + wind.Z * wind.Z); }
        // Nothing blows into the ground.
        if (up < 0 && ground != null) up *= Math.Clamp((at.Y - ground.Height(at.X, at.Z)) / 90, 0, 1);
        // Rough air: large slow swells and short knocks, from what the wind has to spare.
        float rough = strong * (.10f + .30f * _field.Gusts); float t = _travel.X + _travel.Y;
        float swell = Noise((at.X - _travel.X) / 170, at.Y / 130, (at.Z - _travel.Y) / 170), knock = Noise((at.X - _travel.X) / 38 + 71, at.Y / 38, (at.Z - _travel.Y) / 38), side = Noise((at.Z - t) / 90, 13 + at.Y / 90, (at.X + t) / 90);
        return new(wind.X + side * rough * .7f, up + (swell * .8f + knock * .5f) * rough, wind.Z + knock * rough * .5f);
    }

    /// <summary>The angle of a direction, from plain arithmetic like <see cref="Exact.SinCos"/>.</summary>
    public static double Arc(double y, double x)
    {
        double a = Math.Abs(x), b = Math.Abs(y), top = Math.Min(a, b), all = Math.Max(a, b); if (all < 1e-12) return 0; double t = top / all; bool half = t > .41421356; if (half) t = (t - .41421356237309503) / (1 + .41421356237309503 * t);
        double q = t * t, r = t * (1 - q * (1 / 3.0 - q * (1 / 5.0 - q * (1 / 7.0 - q * (1 / 9.0 - q * (1 / 11.0 - q * (1 / 13.0 - q / 15.0))))))); if (half) r += Math.PI / 8; if (b > a) r = Math.PI / 2 - r; if (x < 0) r = Math.PI - r; return y < 0 ? -r : r;
    }

    private static float Hash(int x, int y, int z) { uint h = (uint)(x * 374761393 + y * 1103515245 + z * 668265263); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 2147483648f - 1; }
    /// <summary>Smooth noise from -1 to 1.</summary>
    public static float Noise(float x, float y, float z)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y), iz = (int)MathF.Floor(z); float u = x - ix, v = y - iy, w = z - iz; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        float a = L(Hash(ix, iy, iz), Hash(ix + 1, iy, iz), u), b = L(Hash(ix, iy + 1, iz), Hash(ix + 1, iy + 1, iz), u), c = L(Hash(ix, iy, iz + 1), Hash(ix + 1, iy, iz + 1), u), d = L(Hash(ix, iy + 1, iz + 1), Hash(ix + 1, iy + 1, iz + 1), u);
        return L(L(a, b, v), L(c, d, v), w); static float L(float a, float b, float t) => a + (b - a) * t;
    }
}

/// <summary>What air does to a wing, for everything that flies. Lift is counted in weights, so that size and mass never appear.</summary>
/// <param name="Cruise">Metres per second at which the wing carries its weight comfortably, in air as thick as <see cref="Home"/>.</param>
/// <param name="Glide">How many metres it glides for one that it sinks, at best.</param>
internal readonly record struct Airfoil(float Cruise, float Glide = 10)
{
    public const float Gravity = 9.81f, Home = .62f, Flat = .05f, Level = .044f;
    /// <summary>The angle in radians between wing and air at which the flow tears off.</summary>
    public const float Stall = .26f;

    /// <summary>Lift for an angle, 1 at cruise. It grows to more than three and then falls away.</summary>
    public static float Lift(float angle, float ice = 0)
    {
        float edge = Stall * (1 - .3f * ice), most = (edge + Flat) / (Level + Flat), least = -.2f;
        if (angle > edge) return MathF.Max(1.1f, most * (1 - 3.2f * (angle - edge)) - .5f * MathF.Min(1, (angle - edge) * 20));
        return angle < least ? MathF.Min(-.8f, (least + Flat) / (Level + Flat) * (1 + 2 * (angle - least))) : (angle + Flat) / (Level + Flat);
    }
    /// <summary>The angle that gives this much lift, as long as the flow holds.</summary>
    public static float Angle(float lift) => lift * (Level + Flat) - Flat;
    public float Drag(float lift, float angle, float ice = 0) { float half = 1 / (2 * Glide), torn = MathF.Max(0, angle - Stall * (1 - .3f * ice)); return half * 1.15f + half * .85f * lift * lift + torn * 2.4f + ice * .05f; }
    /// <summary>How hard the air presses, 1 at cruise.</summary>
    public float Press(float speed, float thick) => thick / Home * speed * speed / (Cruise * Cruise);
    /// <summary>The slowest that still carries the weight, in metres per second.</summary>
    public float Slowest(float thick, float ice = 0) => Cruise * MathF.Sqrt(Home / thick / Lift(Stall * (1 - .3f * ice), ice));

    /// <summary>
    /// The acceleration that the air gives to a wing, without weight and thrust. This is all that a creature needs to glide: tilt the body, call this,
    /// add gravity.
    /// </summary>
    /// <param name="wind">The velocity of the air there, from <see cref="Aloft.Wind"/>.</param>
    /// <param name="spread">How much of the wing is open, from 0 for a dive to 1.</param>
    public Vector3 Pull(Vector3 velocity, Vector3 wind, Quaternion turn, float thick, out float angle, float spread = 1, float ice = 0)
    {
        var air = velocity - wind; float speed = Exact.Length(air); angle = 0; if (speed < .5f) return default;
        var up = Exact.Rotate(Vector3.UnitY, turn); var right = Exact.Rotate(Vector3.UnitX, turn); var ahead = Exact.Rotate(-Vector3.UnitZ, turn);
        float climb = -Exact.Dot(air, up) / speed; angle = Exact.Dot(air, ahead) < 0 ? MathF.CopySign(1, climb) : Math.Clamp(climb, -1, 1); float side = Exact.Dot(air, right) / speed;
        float press = Press(speed, thick) * Gravity, lift = Lift(angle, ice) * spread, drag = Drag(lift, MathF.Abs(angle), ice) * (.45f + .55f * spread);
        // Lift stands on the air's way and in the plane of symmetry.
        var way = Exact.Scale(air, 1 / speed); var lever = new Vector3(right.Y * way.Z - right.Z * way.Y, right.Z * way.X - right.X * way.Z, right.X * way.Y - right.Y * way.X); float length = MathF.Max(.01f, Exact.Length(lever));
        return Exact.Scale(lever, lift * press / length) + Exact.Scale(way, -(drag + .5f * side * side) * press) + Exact.Scale(right, -side * 1.6f * press);
    }
}
