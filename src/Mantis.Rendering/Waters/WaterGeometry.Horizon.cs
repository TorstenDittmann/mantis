using System.Numerics;
using static System.MathF;

namespace Mantis.Rendering;

public sealed partial class WaterGeometry
{
    // Rays of 0.7 degrees. Along each one the steps grow with the distance, so a hill is missed rather than invented.
    private const int Rays = 512, Steps = 72;
    private const float FirstStep = 12, Growth = 1.08f;
    // The drawn ground may lie a little lower than the bed, by metres from near and by pixels from afar.
    private const float Sunk = 1, Slack = .004f;
    private static readonly float[] Reached = [.. Enumerable.Range(0, Steps).Select(i => FirstStep * Pow(Growth, i))];
    private static readonly float LogGrowth = Log(Growth);

    // For each ray how steep the ground rises up to each step, and how many steps are known.
    private float[]? _rise;
    private readonly int[] _walked = new int[Rays];
    private bool _looksOver;

    /// <summary>
    /// Leaves out the sea that lies behind hills of <see cref="Water.Bed"/>. Set it when the bed is the ground that the
    /// scene draws. Ground with holes to look through, such as a gate of rock, hides too much. An eye below the ground,
    /// as in a tunnel, sees all of the sea.
    /// </summary>
    public bool HiddenByGround { get; init; }

    private void LookOver(Vector3 eye)
    {
        _looksOver = HiddenByGround && _water.Bed is { } bed && eye.Y > bed.Height(eye.X, eye.Z);
        if (_looksOver) Array.Clear(_walked);
    }

    /// <summary>Whether the ground hides everything below <paramref name="top"/> over a square.</summary>
    private bool Behind(Vector3 eye, float top, float x, float z, float size)
    {
        if (!_looksOver) return false;
        var middle = new Vector2(x + size / 2 - eye.X, z + size / 2 - eye.Z);
        var nearest = new Vector2(Math.Clamp(eye.X, x, x + size) - eye.X, Math.Clamp(eye.Z, z, z + size) - eye.Z);
        float near = nearest.Length(), far = Vector2.Distance(Vector2.Abs(middle), new(-size / 2));
        // Hills beyond the nearest corner may stand behind some of the water.
        int step = near <= FirstStep ? -1 : Math.Min((int)(Log(near / FirstStep) / LogGrowth), Steps - 1);
        if (step < 0) return false;
        // Seen from above, the far edge stands highest.
        float highest = (top - eye.Y) / (top > eye.Y ? near : far) + Slack, way = Atan2(middle.Y, middle.X), least = 0, most = 0;
        for (int i = 0; i < 4; i++)
        {
            var corner = middle + new Vector2((i & 1) == 0 ? -size / 2 : size / 2, (i & 2) == 0 ? -size / 2 : size / 2);
            float turn = IEEERemainder(Atan2(corner.Y, corner.X) - way, Tau);
            (least, most) = (Min(least, turn), Max(most, turn));
        }
        int from = (int)Floor((way + least) / Tau * Rays), to = (int)Ceiling((way + most) / Tau * Rays);
        for (int ray = from; ray <= to; ray++)
            if (!Rises(eye, ray & (Rays - 1), step, highest)) return false;
        return true;
    }

    /// <summary>Whether the ground along a ray rises so steeply before a step. It walks no further than it has to.</summary>
    private bool Rises(Vector3 eye, int ray, int step, float steep)
    {
        _rise ??= new float[Rays * Steps];
        int row = ray * Steps, known = _walked[ray];
        if (known > step) return _rise[row + step] >= steep;
        float rise = known == 0 ? float.NegativeInfinity : _rise[row + known - 1];
        if (rise >= steep) return true;
        var bed = _water.Bed!;
        var samples = bed.Samples;
        float cells = (bed.Resolution - 1) / bed.Size, unit = (bed.High - bed.Low) / 65535, low = bed.Low - Sunk - eye.Y;
        var (sin, cos) = SinCos(ray * Tau / Rays);
        float x0 = (eye.X - bed.Corner.X) * cells, z0 = (eye.Z - bed.Corner.Y) * cells;
        for (; known <= step; known++)
        {
            float far = Reached[known], x = x0 + cos * far * cells, z = z0 + sin * far * cells;
            // The bed repeats its edge out there, which is no ground.
            if (x >= 0 && z >= 0 && x < bed.Resolution - 1 && z < bed.Resolution - 1)
            {
                // No place between four samples lies lower than the lowest of them.
                int at = (int)z * bed.Resolution + (int)x;
                int least = Math.Min(Math.Min(samples[at], samples[at + 1]), Math.Min(samples[at + bed.Resolution], samples[at + bed.Resolution + 1]));
                rise = Max(rise, (low + least * unit) / far);
            }
            _rise[row + known] = rise;
            if (rise < steep) continue;
            _walked[ray] = known + 1;
            return true;
        }
        _walked[ray] = known;
        return false;
    }
}
