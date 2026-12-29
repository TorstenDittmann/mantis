using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // Northbound traverse in the Mount Hood terrain grid. Sample 182,364
    // is the reference point. Keep the short survey in code as the CLI,
    // physics and replay readers must work without loading any graphics.
    const float HoodStep = 53.8f;
    static readonly short[] Spine = [1163, 1159, 1154, 1154, 1157, 1158, 1161, 1161, 1165, 1177, 1185, 1191, 1194, 1203, 1203, 1202, 1214, 1222, 1225, 1229, 1233, 1241, 1251, 1257, 1263, 1271, 1281, 1295, 1308, 1318, 1324, 1328, 1333, 1340, 1350, 1359, 1361];
    // East minus west across four cells controls the slope of the verge.
    static readonly short[] Crossfall = [35, 42, 36, 22, 15, 12, 15, 18, 11, 7, 9, 10, 10, 10, 10, 4, -12, -16, -17, -19, -17, -17, -16, -11, -6, -3, 1, 5, 14, 19, 22, 27, 35, 39, 41, 41, 43];
    // Compress the South Traverse's east-west excursions to the stage corridor.
    // Short chicanes and the start/finish approaches are hand-shaped.
    static readonly short[] HoodLine =
    [
        0, -17, -24, -8, -17, -6, -13, 7, 3, 17, 24, 9, 16, 2, -7, 10, 17, 0, 9,
        -9, -15, 3, -6, -18, -9, -24, -18, 0, -13, -21, -4, -11, -22, -6, 0, 9, 7
    ];

    static float SampleSurvey(short[] data, float station, bool smooth)
    {
        float t = station / HoodStep;
        int k = (int)Floor(t);
        t -= k;
        float AtIndex(int i) => data[Math.Clamp(i, 0, data.Length - 1)];
        float Point(int i) => smooth ? (AtIndex(i - 1) + 2 * AtIndex(i) + AtIndex(i + 1)) * .25f : AtIndex(i);
        float a = Point(k - 1), b = Point(k), c = Point(k + 1), d = Point(k + 2);
        return b + .5f * t * (c - a + t * (2*a - 5*b + 4*c - d + t * (3*(b - c) + d - a)));
    }

    static float HoodRoad(float s) => SampleSurvey(HoodLine, s, false) + 3.5f * Sin(s / 14.8f) - 2.55f * Sin(s / 10.1f);
    static float HoodRise(float s, float x)
    {
        float slope = SampleSurvey(Crossfall, s, true) / (4 * HoodStep);
        float d = Abs(x);
        return x * slope * .74f + (.013f * d + .5f) * Sin(.041f * x + .029f * s) + .045f * d * Sin(.079f * x - .009f * s);
    }

    static float Elevation(int stage, float s) => stage switch
    {
        1 => .038f * s + 3.8f * Sin(s / 88) - .94f * Sin(s / 31) + 1.75f * Sin(s / 157),
        3 => .76f * (SampleSurvey(Spine, s, true) - 1162) + .39f * Sin(s / 27),
        _ => 4 * Sin(s / 76) + 1.3f * Sin(s / 29)
    };

    float Height(float s) => Elevation(car.Stage, s);

    partial struct Car
    {
        readonly float Height(float s) => Elevation(Stage, s);
        readonly float Rise(float s, float x) => ProjectGame.Rise(s, x, Stage);
    }
}
