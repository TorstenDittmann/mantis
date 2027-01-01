using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Light scattering in an Earth-like atmosphere, after Hillaire, "A Scalable and Production Ready Sky and
/// Atmosphere Rendering Technique" (2020), with the coefficients of Bruneton's 2017 model. Lengths are in
/// kilometers. Values are relative to a light that gives a white surface facing it a radiance of one.
/// </summary>
internal sealed class AirModel
{
    public const float Ground = 6360, Top = 6460, Eye = Ground + .2f;
    /// <summary>Angular radius of the sun and moon in radians.</summary>
    public const float DiscRadius = .00465f;
    private const int TransmittanceWidth = 128, TransmittanceHeight = 32, ScatterWidth = 32, ScatterHeight = 8;
    private static readonly Vector3 Rayleigh = new(5.802e-3f, 13.558e-3f, 33.1e-3f), Ozone = new(.65e-3f, 1.881e-3f, .085e-3f);
    private const float MieScatter = 3.996e-3f, MieExtinct = 4.44e-3f;
    private static readonly float Tangent = MathF.Sqrt(Top * Top - Ground * Ground);

    private readonly float _mie;
    private readonly Vector3 _albedo;
    private Vector3[] _transmittance = [];
    private Vector3[] _multiple = [];

    /// <param name="haze">Extra haze in [0, 1]. Zero is clear air and one a dense haze with twenty times its particles.</param>
    /// <param name="albedo">Color of the ground, which lights the air from below.</param>
    public AirModel(float haze, Vector3 albedo) => (_mie, _albedo) = (1 + 19 * haze, albedo);

    /// <summary>Fill the tables that <see cref="Look"/> reads, one piece per step. <see cref="Through"/> works without them.</summary>
    public IEnumerable<int> Build()
    {
        _transmittance = new Vector3[TransmittanceWidth * TransmittanceHeight];
        _multiple = new Vector3[ScatterWidth * ScatterHeight];
        for (int y = 0; y < TransmittanceHeight; y++)
            for (int x = 0; x < TransmittanceWidth; x++)
            {
                float rho = Tangent * y / (TransmittanceHeight - 1), r = MathF.Sqrt(rho * rho + Ground * Ground);
                float near = Top - r, d = near + (rho + Tangent - near) * x / (TransmittanceWidth - 1);
                float mu = d <= 0 ? 1 : Math.Clamp((Tangent * Tangent - rho * rho - d * d) / (2 * r * d), -1, 1);
                _transmittance[y * TransmittanceWidth + x] = Through(r, mu);
                if (x % 64 == 63) yield return 0;
            }
        var suns = new Vector3[ScatterWidth];
        for (int x = 0; x < ScatterWidth; x++)
        {
            float s = 2f * x / (ScatterWidth - 1) - 1;
            float mu = s * MathF.Abs(s);
            suns[x] = new(MathF.Sqrt(MathF.Max(0, 1 - mu * mu)), mu, 0);
        }
        for (int y = 0; y < ScatterHeight; y++)
        {
            float r = Ground + .01f + (Top - Ground - .02f) * y / (ScatterHeight - 1);
            var again = Vector3.Zero;
            int first = y * ScatterWidth;
            // Keep the same number of work pieces per row, advancing every sun
            // direction by one or two rays in the original summation order.
            for (int piece = 0; piece < ScatterWidth; piece++)
            {
                Multiple(r, suns, _multiple.AsSpan(first, ScatterWidth), ref again,
                    piece * Rays / ScatterWidth, (piece + 1) * Rays / ScatterWidth);
                if (piece == ScatterWidth - 1)
                    for (int x = first; x < first + ScatterWidth; x++)
                        _multiple[x] = _multiple[x] / Rays / (Vector3.One - again / Rays);
                yield return 0;
            }
        }
    }

    private (Vector3 Rayleigh, float Mie, Vector3 Extinction) Medium(float r)
    {
        float h = MathF.Max(r - Ground, 0);
        var rayleigh = Rayleigh * MathF.Exp(-h / 8);
        float mie = _mie * MathF.Exp(-h / 1.2f);
        return (rayleigh, MieScatter * mie, rayleigh + new Vector3(MieExtinct * mie) + Ozone * MathF.Max(0, 1 - MathF.Abs(h - 25) / 15));
    }

    private static float ToTop(float r, float mu) => -r * mu + MathF.Sqrt(MathF.Max(0, r * r * (mu * mu - 1) + Top * Top));

    private static float ToGround(float r, float mu)
    {
        float d = r * r * (mu * mu - 1) + Ground * Ground;
        return mu < 0 && d > 0 ? -r * mu - MathF.Sqrt(d) : float.PositiveInfinity;
    }

    /// <summary>Share of light that crosses the air from a radius to space at a zenith cosine, ignoring the ground.</summary>
    public Vector3 Through(float r, float mu)
    {
        const int steps = 40;
        float length = ToTop(r, mu);
        Vector3 depth = default;
        float before = 0;
        for (int i = 0; i < steps; i++)
        {
            float f = (i + 1f) / steps, end = length * f * f, t = .5f * (before + end);
            depth += Medium(MathF.Sqrt(r * r + t * t + 2 * r * mu * t)).Extinction * (end - before);
            before = end;
        }
        return Exp(-depth);
    }

    /// <summary>The visible share of a disc whose center has this zenith cosine.</summary>
    public static float Visible(float r, float mu)
    {
        float sine = Ground / r, horizon = -MathF.Sqrt(MathF.Max(0, 1 - sine * sine));
        return WeatherShelter.SmoothStep(-DiscRadius * sine, DiscRadius * sine, mu - horizon);
    }

    // Direct light at a point, through the table. Zero in the planet's shadow.
    private Vector3 Direct(float r, float mu)
    {
        float visible = Visible(r, mu);
        if (visible <= 0) return default;
        float rho = MathF.Sqrt(MathF.Max(0, r * r - Ground * Ground)), near = Top - r;
        float x = (ToTop(r, mu) - near) / (rho + Tangent - near), y = rho / Tangent;
        return visible * Bilinear(_transmittance, TransmittanceWidth, TransmittanceHeight, x, y);
    }

    private Vector3 Again(float r, float mu) => Bilinear(_multiple, ScatterWidth, ScatterHeight,
        .5f + .5f * MathF.Sign(mu) * MathF.Sqrt(MathF.Abs(mu)), (r - Ground - .01f) / (Top - Ground - .02f));

    // Light that arrives after two or more scattering events, per unit of scattering, taken as even in all directions.
    private const int Rays = 48;
    private void Multiple(float r, ReadOnlySpan<Vector3> suns, Span<Vector3> second, ref Vector3 again, int first, int end)
    {
        const int steps = 12;
        for (int i = first; i < end; i++)
        {
            float mu = 1 - (2 * i + 1f) / Rays;
            var (sin, cos) = MathF.SinCos(i * 2.3999632f);
            var ray = new Vector3(MathF.Sqrt(1 - mu * mu) * cos, mu, MathF.Sqrt(1 - mu * mu) * sin);
            float ground = ToGround(r, mu), length = MathF.Min(ground, ToTop(r, mu)), dt = length / steps;
            var through = Vector3.One;
            for (int k = 0; k < steps; k++)
            {
                var p = new Vector3(0, r, 0) + ray * ((k + .5f) * dt);
                float rp = p.Length();
                var (rayleigh, mie, extinction) = Medium(rp);
                var scatter = rayleigh + new Vector3(mie);
                var step = Exp(-extinction * dt);
                var share = through * scatter * (Vector3.One - step) / Vector3.Max(extinction, new(1e-9f));
                for (int x = 0; x < suns.Length; x++)
                    second[x] += share * Direct(rp, Vector3.Dot(p, suns[x]) / rp) * .25f;   // π × the even phase 1 / 4π
                again += share;
                through *= step;
            }
            if (ground < float.PositiveInfinity)
            {
                var p = Vector3.Normalize(new Vector3(0, r, 0) + ray * length);
                for (int x = 0; x < suns.Length; x++)
                {
                    float nl = Vector3.Dot(p, suns[x]);
                    if (nl > 0) second[x] += through * _albedo * nl * Direct(Ground + .01f, nl);
                }
            }
        }
    }

    /// <summary>
    /// Radiance toward the eye from an elevation and an azimuth away from the light: Rayleigh with multiple
    /// scattering, then haze without its phase function, relative to an even spread.
    /// </summary>
    public (Vector3 Air, Vector3 Haze) Look(float sine, float turn, float lightSine, int steps = 24)
    {
        float cosine = MathF.Sqrt(MathF.Max(0, 1 - sine * sine));
        var (sin, cos) = MathF.SinCos(turn);
        var ray = new Vector3(cosine * cos, sine, cosine * sin);
        var light = new Vector3(MathF.Sqrt(MathF.Max(0, 1 - lightSine * lightSine)), lightSine, 0);
        float along = Vector3.Dot(ray, light), phase = .1875f * (1 + along * along);   // π × 3 / 16π
        float length = ToTop(Eye, sine), before = 0;
        Vector3 air = default, haze = default, through = Vector3.One;
        for (int k = 0; k < steps; k++)
        {
            float f = (k + 1f) / steps, end = length * f * f, t = .5f * (before + end), dt = end - before;
            before = end;
            var p = new Vector3(0, Eye, 0) + ray * t;
            float r = p.Length(), mu = Vector3.Dot(p, light) / r;
            var (rayleigh, mie, extinction) = Medium(r);
            var step = Exp(-extinction * dt);
            var share = through * (Vector3.One - step) / Vector3.Max(extinction, new(1e-9f));
            var direct = Direct(r, mu);
            air += share * (rayleigh * phase * direct + (rayleigh + new Vector3(mie)) * Again(r, mu));
            haze += share * mie * .25f * direct;
            through *= step;
        }
        return (air, haze);
    }

    private static Vector3 Exp(Vector3 v) => new(MathF.Exp(v.X), MathF.Exp(v.Y), MathF.Exp(v.Z));

    // X and Y in [0, 1] span the centers of the first and last texels.
    internal static Vector3 Bilinear(ReadOnlySpan<Vector3> table, int width, int height, float x, float y)
    {
        x = Math.Clamp(x, 0, 1) * (width - 1);
        y = Math.Clamp(y, 0, 1) * (height - 1);
        int a = Math.Min((int)x, width - 2), b = Math.Min((int)y, height - 2);
        int at = b * width + a;
        return Vector3.Lerp(Vector3.Lerp(table[at], table[at + 1], x - a),
            Vector3.Lerp(table[at + width], table[at + width + 1], x - a), y - b);
    }
}
