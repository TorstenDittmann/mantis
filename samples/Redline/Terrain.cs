using System.Numerics;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    const float HoodStep = 53.8f;
    const int SampleStep = 4, Runout = 320;
    static readonly Vector2 HoodOrigin = new(240, 255);
    static int StageLength(int stage) => stage switch { 3 => 21142, 4 => 26072, 5 => 13635, _ => 1800 };
    static int GateAt(int stage, int index) => (StageLength(stage) * index + 1) / 3;
    int Length => StageLength(car.Stage);

    // World X and Z, road altitude relative to 1100 m, continuous clockwise
    // heading. Physics integrates position relative to this moving frame.
    static readonly Lazy<Vector4[]>[] Courses = [new(() => BuildCourse(3)), new(() => BuildCourse(4)), new(() => BuildCourse(5))];

    static Vector4[] BuildCourse(int stage)
    {
        ReadOnlySpan<int> points = Survey(stage);
        int length = StageLength(stage);
        const int radius = 25;
        var route = new Vector4[(length + 2 * Runout) / SampleStep + 3];
        var path = new Vector3[route.Length + 2 * radius];
        static Vector3 Sample(ReadOnlySpan<int> a, int k)
            => new((a[k + 1] * .01f - HoodOrigin.X) * HoodStep,
                (a[k + 2] * .01f - HoodOrigin.Y) * HoodStep, a[k + 3] * .1f - 1100);
        int from = 0, to = 4;
        for (int i = 0; i < path.Length; i++)
        {
            int cm = ((i - radius) * SampleStep - Runout) * 100;
            while (to + 4 < points.Length && points[to] < cm)
            {
                from = to;
                to += 4;
                // The study doubles back within one grid cell here. Cut the
                // inside of that 23 m spur to avoid a self-intersecting verge.
                if (stage == 4 && points[to] is > 1156200 and < 1169500) to += 8;
            }
            float t = (cm - points[from]) / (float)(points[to] - points[from]);
            path[i] = Vector3.Lerp(Sample(points, from), Sample(points, to), t);
        }

        // Round the eight-way raster turns with a 36 m Gaussian. Average small
        // differences to keep sub-metre precision on the far side of the map.
        Span<float> weights = stackalloc float[radius + 1];
        float sum = 0;
        for (int j = 1; j <= radius; j++)
        {
            weights[j] = Exp(-.5f * j * j / 81);
            sum += weights[j] * 2;
        }
        for (int i = 0; i < route.Length; i++)
        {
            int k = i + radius;
            Vector3 center = path[k], total = default;
            for (int j = 1; j <= radius; j++)
                total += (path[k + j] - center + (path[k - j] - center)) * weights[j];
            var p = center + total / (sum + 1);
            float s = i * SampleStep - Runout;
            // Local changes in line avoid kilometre-long raster straights.
            Vector3 dir = path[k + 13] - path[k - 13];
            float amplitude = Math.Clamp((new Vector2(dir.X, dir.Y).Length() - 85) / 19, 0, 1)
                * Math.Clamp(Min(s, length - s) / 130, 0, 1);
            float wander = (3.8f * Sin(s * .026f) + 2.45f * Sin(s * .048f) + 1.13f * Sin(s * .072f)) * amplitude;
            p += new Vector3(-dir.Y, dir.X, 0) * (wander / 104);
            route[i] = new(p, 0);
        }
        float previous = 0;
        for (int i = 0; i < route.Length; i++)
        {
            Vector4 d = route[Math.Min(route.Length - 1, i + 2)] - route[Math.Max(0, i - 2)];
            float yaw = Atan2(d.X, -d.Y);
            route[i].W = previous += IEEERemainder(yaw - previous, Tau);
        }
        return route;
    }

    static Vector4 Traverse(int stage, float s)
    {
        var route = Courses[stage - 3].Value;
        float t = Math.Clamp((s + Runout) / SampleStep, 0, route.Length - 1);
        int i = Math.Min((int)t, route.Length - 2);
        return Vector4.Lerp(route[i], route[i + 1], t - i);
    }

    static float HoodYaw(int stage, float s) => Traverse(stage, s).W;
    static Vector2 HoodGrid(int stage, float s)
    {
        var p = Traverse(stage, s);
        return HoodOrigin + new Vector2(p.X, p.Y) / HoodStep;
    }

    static float HoodRise(int stage, float s, float x)
    {
        float d = Abs(x);
        float cut = Min(1, Max(0, (d - 7) / 19));
        float shoulder = .13f + .23f * Sin(.009f * s + stage) * Sign(x);
        return (d - 6) * shoulder * (.85f - .35f * cut)
            + (.013f * d + .43f) * Sin(.041f * x + .029f * s) + .037f * d * Sin(.079f * x - .009f * s);
    }

    static float Elevation(int stage, float s) => stage switch
    {
        1 => .038f * s + 3.8f * Sin(s / 88) - .94f * Sin(s / 31) + 1.75f * Sin(s / 157),
        >= 3 => Traverse(stage, s).Z,
        _ => 4 * Sin(s / 76) + 1.3f * Sin(s / 29)
    };

    float Height(float s) => Elevation(car.Stage, s);

    partial struct Car
    {
        public readonly int Length => StageLength(Stage);
        readonly float Height(float s) => Elevation(Stage, s);
        readonly float Rise(float s, float x) => ProjectGame.Rise(s, x, Stage);
    }
}
