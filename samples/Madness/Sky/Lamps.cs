using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Every lamp costs time at every place it reaches, and most of them drown in the light of a stronger one. This keeps the lamps that one can tell apart
/// from what the eye sees now, and lets the others fade out before they are dropped.
/// </summary>
internal static class Lamps
{
    /// <summary>How many lamps the last picture had, and how many of them were kept.</summary>
    public static (int All, int Kept) Count { get; private set; }
    private static readonly RigidFilter Walls = new() { Dynamic = false };

    /// <param name="most">No more than so many that cast no shadow, the most important ones first.</param>
    public static void Few(World world, in Sight sight, int most)
    {
        var lights = sight.Lights; if (lights.Count < 5) { Count = (lights.Count, lights.Count); return; }
        // Places that the eye sees: what it looks at, and around it.
        Span<Vector3> seen = stackalloc Vector3[10]; Span<float> sums = stackalloc float[10]; var side = Vector3.Normalize(Vector3.Cross(sight.Forward, Vector3.UnitY)); if (!float.IsFinite(side.X)) side = Vector3.UnitX; var up = Vector3.Cross(side, sight.Forward);
        for (int i = 0; i < 9; i++) { var way = Vector3.Normalize(sight.Forward + side * ((i % 3 - 1) * .75f) + up * ((i / 3 - 1) * .42f)); seen[i] = sight.Eye + way * ((world.Level.Rigid.CastRay(sight.Eye, sight.Eye + way * 32, out var hit, Walls) ? hit.Fraction * 32 : 32) - .1f); }
        // The hands.
        seen[9] = sight.Eye + sight.Forward * .5f - up * .25f; for (int p = 0; p < 10; p++) foreach (var light in lights) sums[p] += Falls(light, seen[p]);
        var share = new float[lights.Count]; for (int i = 0; i < share.Length; i++) for (int p = 0; p < 10; p++) if (sums[p] > 0) share[i] = MathF.Max(share[i], Falls(lights[i], seen[p]) / sums[p]);
        var weak = Enumerable.Range(0, share.Length).Where(i => !lights[i].Shadows).Select(i => share[i]).OrderDescending().Skip(most).FirstOrDefault(); int kept = 0;
        // Whatever gives less than a twentieth anywhere is not missed. The next one after the last that counts is where the others have faded to nothing.
        for (int i = 0; i < share.Length; i++)
        {
            var light = lights[i]; float stays = light.Shadows ? 1 : MathF.Min(Smooth((share[i] - .02f) / .05f), weak > 0 ? Smooth((share[i] - weak) / (.35f * weak + .01f)) : 1); if (stays <= .01f) continue; lights[kept++] = stays < 1 ? light with { Intensity = light.Intensity * stays } : light;
        }
        Count = (lights.Count, kept); lights.RemoveRange(kept, lights.Count - kept);
        static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    }

    // How bright a lamp makes a place, without what stands between them.
    internal static float Falls(in LocalLight light, Vector3 at)
    {
        var to = at - light.Position; float far = to.Length(); if (light.Range > 0 && far >= light.Range) return 0; float edge = light.Range > 0 ? 1 - MathF.Pow(far / light.Range, 4) : 1;
        float bright = Vector3.Dot(light.Intensity, new(.3f, .6f, .1f)) * edge * edge / MathF.Pow(MathF.Max(far, .3f), light.Falloff); if (!light.IsSpot) return bright;
        float angle = MathF.Acos(Math.Clamp(Vector3.Dot(to / MathF.Max(far, .001f), light.Direction), -1, 1)); return bright * Math.Clamp((light.OuterAngle - angle) / MathF.Max(.01f, light.OuterAngle - light.InnerAngle), 0, 1);
    }
}
