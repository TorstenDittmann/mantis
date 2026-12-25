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
    public const float Top = 112, Thins = .085f; private const float Thick = .046f;
    private static float Smooth(float a, float b, float x) => Easing.Smooth((x - a) / (b - a));

    /// <summary>How much of it there is where somebody stands: 0 on the plain, and 1 on the mountain.</summary>
    public static float Near(Vector3 eye) => Smooth(440, 350, new Vector2(eye.X - Isle.Middle.X, eye.Z - Isle.Middle.Z).Length()) * Smooth(27, 74, eye.Y);
    /// <summary>How deep inside of it one is. Above it the sky is open.</summary>
    public static float Inside(Vector3 eye) => Near(eye) * Smooth(Top + 16, Top - 10, eye.Y);
    /// <summary>How far one has come out of it.</summary>
    public static float Above(Vector3 eye) => Near(eye) * Smooth(Top - 4, Top + 20, eye.Y);
    public static float Density(Vector3 eye) => Thick * Near(eye);
}
