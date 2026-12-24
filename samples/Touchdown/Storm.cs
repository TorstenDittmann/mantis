namespace MantisProject;

/// <summary>
/// The wind of one tornado. A Burgers-Rott style vortex: solid turning in the core, slower outside, air drawn in
/// along the ground, thrown up in a ring at the core wall and sinking on the axis, with smaller suction vortices
/// circling inside. The funnel, the dust and every loose object read this one field.
/// </summary>
public sealed class Storm
{
    /// <summary>Radius of the strongest wind at the ground, its speed, and the height of the cloud base.</summary>
    public float Core = 90, Speed = 88, Base = 520;
    public Vector3 Start, Travel;
    public Vector2 Lean = new(60, -40);
    /// <summary>Height and strength of the dust that the wind lifts, for the picture only.</summary>
    public float DustHeight = 62, DustAmount = 1;
    /// <summary>Radius of the wall cloud that the funnel hangs from.</summary>
    public float Wall = 260;
    /// <summary>Added to the seconds that the sway and the gusts read, so that shots do not repeat each other.</summary>
    public float Clock;

    public Vector3 At(float t) => Start + Travel * t;

    /// <summary>The middle of the vortex at a height. air.glsl has the same formula.</summary>
    public Vector2 Axis(float y, float t)
    {
        float k = y / Base, c = t + Clock; var p = At(t);
        return new Vector2(p.X, p.Z) + Lean * k * k + Base * .027f * k * new Vector2(Sin(c * .31f + y * .009f), Cos(c * .27f + y * .011f));
    }

    /// <summary>Tangential speed at a distance from the axis, without friction at the ground.</summary>
    public float Swirl(float r) => Speed * 2 * r * Core / (r * r + Core * Core);

    public Vector3 Wind(Vector3 p, float t)
    {
        float y = Max(p.Y, .1f);
        var axis = Axis(y, t);
        float x = p.X - axis.X, z = p.Z - axis.Y, r = Sqrt(x * x + z * z) + .01f, s = r / Core;
        x /= r; z /= r;
        // Friction slows the lowest metres and bends the wind inward.
        float height = .62f + .38f * Min(1, Log(1 + y) / 2.6f), swirl = Swirl(r) * height;
        float inward = s > .8f ? .55f * Exp(-y / 45) * swirl * Min(1, (s - .8f) * 3) : -.12f * swirl;
        float wall = (s - 1.02f) / .42f;
        float up = .62f * Speed * Exp(-wall * wall) * Min(1, .16f + y / 26) * Exp(-y / 900);
        if (s < .55f) up -= 14 * (1 - s / .55f) * Min(1, y / 20);
        // Counterclockwise from above, as almost every tornado of the northern hemisphere turns.
        var w = new Vector3(z * swirl - x * inward, up, -x * swirl - z * inward);
        // Three suction vortices run around inside the wall and slam what they cross.
        if (s < 1.8f && y < 140)
        {
            float turn = -(t + Clock) * Speed * .52f / Core, size = Core * .2f;
            for (int i = 0; i < 3; i++)
            {
                float a = turn + i * 2.0944f + .5f * Sin(t * .7f + i * 2);
                float dx = p.X - axis.X - Cos(a) * Core * .8f, dz = p.Z - axis.Y - Sin(a) * Core * .8f;
                float d2 = dx * dx + dz * dz, f = Speed * .5f * 2 * size / (d2 + size * size) * Exp(-d2 / (size * size * 9));
                w += new Vector3(dz * f, Speed * .22f * Exp(-d2 / (size * size)) * Min(1, y / 8 + .2f), -dx * f);
            }
        }
        // Gusts: eddies of a few sizes that drift with the mean wind.
        float g = .17f * swirl + 1.5f, c = t + Clock;
        w.X += g * Eddy(p, c, 0); w.Y += g * .6f * Eddy(p, c, 2.1f); w.Z += g * Eddy(p, c, 4.4f);
        return w + Travel * .7f;
    }

    static float Eddy(Vector3 p, float t, float k) =>
        .55f * Sin(p.X * .043f + p.Y * .061f - t * 1.9f + k) * Cos(p.Z * .052f + t * 1.3f + k * 2)
        + .33f * Sin(p.X * .141f - p.Z * .117f + t * 4.1f + k * 3) + .25f * Cos(p.Z * .31f + p.Y * .27f + p.X * .22f - t * 7.7f + k * 5);
}

/// <summary>Repeatable random numbers.</summary>
public struct Dice(uint seed)
{
    uint _s = seed == 1 ? 77 : seed * 2654435769u ^ 0x9e3779b9u;
    public float Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return (_s >> 8) / 16777216f; }
    public float In(float a, float b) => a + (b - a) * Next();
    public int Pick(int n) => Min((int)(Next() * n), n - 1);
    static int Min(int a, int b) => a < b ? a : b;
    public Vector3 Ball() => new(In(-1, 1), In(-1, 1), In(-1, 1));
}
