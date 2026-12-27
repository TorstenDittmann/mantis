using System.Numerics;
using Mantis.Core;

namespace MantisProject.Mountain;

/// <summary>
/// The dark mountain wears a cloud like a collar. Behind the first gate one walks into it and sees thirty steps far, and shortly before the hut one climbs out of it:
/// the sky is open, and the island below is gone. Only the tops of other mountains stand in the white.
/// </summary>
internal static class Cloud
{
    /// <summary>How high the cloud reaches, and how much thinner it gets with each metre above that.</summary>
    internal const float Low = 112; private const float High = 213.5f, Thick = .046f;
    private static float Smooth(float a, float b, float x) => Easing.Smooth((x - a) / (b - a));

    /// <summary>By day a second cloud lies round the summit, just under the rim of the hall. In the evening it sinks, and then one sees down to the fires in the crater.</summary>
    public static float Summit(Vector3 eye, float hour) => Smooth(128, 98, new Vector2(eye.X + 774, eye.Z - 150).Length()) * Smooth(4.8f, 6.2f, hour) * Smooth(19.2f, 17.8f, hour);
    public static float Top(Vector3 eye, float hour) => float.Lerp(Low, High, Summit(eye, hour));
    public static float Thins(Vector3 eye, float hour) => float.Lerp(.085f, .20f, Summit(eye, hour));
    /// <summary>How much of it there is where somebody stands: 0 on the plain, and 1 on the mountain. The monastery of the long wind keeps its yard free of it.</summary>
    public static float Near(Vector3 eye) => Smooth(440, 350, new Vector2(eye.X - Isle.Middle.X, eye.Z - Isle.Middle.Z).Length()) * Smooth(27, 74, eye.Y) * Smooth(75, 135, new Vector2(eye.X + 507, eye.Z + 127).Length());
    /// <summary>How deep inside of it one is. Above it the sky is open.</summary>
    public static float Inside(Vector3 eye, float hour) => Near(eye) * Smooth(Top(eye, hour) + 10, Top(eye, hour) - 10, eye.Y);
    /// <summary>How far one has come out of it.</summary>
    public static float Above(Vector3 eye, float hour) => Near(eye) * Smooth(Top(eye, hour) - 4, Top(eye, hour) + 13, eye.Y);
    public static float Density(Vector3 eye) => Thick * Near(eye);
}
