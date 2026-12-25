using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Smoke of the sea in chapter 1: the water is warmer than the air, and steams. <see cref="Air.Mist"/> says how thick it is and <see cref="Air.Low"/> how low it
/// lies. Banks of it drift over the water, so that it tears and closes, and each boat carries a lamp in it.
/// </summary>
internal static class Smoke
{
    private const float Cell = 26; private static Mesh? s_pole;
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>The banks around the eye, for the air of this picture.</summary>
    /// <param name="gone">How far the wind has carried the air so far.</param>
    public static void Banks(Scene scene, World world, in Sight sight, Vector3 gone)
    {
        var air = world.Air; if (air.Mist < .12f || air.Deep > .5f || scene.Atmosphere is not { } haze || !world.Level.Places.OfType<Sea>().Any()) return;
        // The nearest ones in front of the eye. A bank grows out of the water and sinks back into it, so none appears at once.
        List<(float Far, FogVolume Bank)> all = []; float strong = Smooth(.12f, .4f, air.Mist); int ci = (int)MathF.Floor((sight.Eye.X - gone.X) / Cell), cj = (int)MathF.Floor((sight.Eye.Z - gone.Z) / Cell);
        for (int j = cj - 3; j <= cj + 3; j++) for (int i = ci - 3; i <= ci + 3; i++)
        {
            float R(int n) => SeededNoise.At(i, j, n, 71); float lives = MathF.Sin(sight.Seconds * (.10f + .10f * R(1)) + 40 * R(2)); if (lives < .05f) continue;
            float wide = 9 + 9 * R(3); var at = new Vector3((i + .15f + .7f * R(4)) * Cell + gone.X, wide * (-.35f + .25f * lives), (j + .15f + .7f * R(5)) * Cell + gone.Z); var to = at - sight.Eye; float far = to.Length();
            // One does not row through the middle of a bank, or the boat itself would be gone.
            float clear = Smooth(wide * .9f, wide * 1.6f, far); if (far > 72 || clear <= 0 || Vector3.Dot(to, sight.Forward) < -4) continue;
            all.Add((far, new(at, wide, .22f * strong * clear * Smooth(0, .5f, lives) * Smooth(72, 52, far), new(.97f, .98f, 1)) { Drift = new(0, .22f, 0), Billows = 1 }));
        }
        scene.Atmosphere = haze with { Volumes = [.. all.OrderBy(b => b.Far).Take(Atmosphere.MaxVolumes).Select(b => b.Bank)] };
    }

    /// <summary>A lamp on a pole in the bow of the own boat, and one at the stern of the other, where those who follow can see it.</summary>
    public static void Lamps(Scene scene, World world, in Sight sight)
    {
        if (world.Air.Deep > .5f || world.Level.Places.OfType<Sea>().FirstOrDefault() is not { } sea) return; float dusk = Smooth(.1f, .45f, world.Air.Dark);
        for (int i = 0; i < sea.Boats.Count; i++)
        {
            var (at, turn) = sea.Boats[i].Place(sight.Blend); if (Vector3.Distance(at, sight.Eye) > 160) continue; float seconds = sight.Seconds + i * 3.7f, beat = 1 + .05f * MathF.Sin(seconds * 9) + .04f * MathF.Sin(seconds * 23.3f);
            var foot = i == 0 ? new Vector3(-.36f, .60f, -3.55f) : new Vector3(-.62f, .45f, 3.2f); Vector3 Out(Vector3 p) => at + Vector3.Transform(p, turn); const float High = 1.45f;
            if (s_pole == null) { var pole = new Shape(); pole.Tube([new(0, 0, 0), new(.01f, High * .5f, 0), new(0, High, 0), new(0, High + .10f, -.06f), new(0, High + .10f, -.20f), new(0, High + .05f, -.24f)], t => .022f - .010f * t, 8); s_pole = pole.Build(Looks.Tar); }
            scene.Batches.Add(new(s_pole, [new(Matrix4x4.CreateTranslation(foot) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at), new(.05f, .045f, .04f, 1))]) { Id = "boat-lamp" });
            var ring = Out(foot + new Vector3(0, High + .05f, -.24f)); Lantern.Draw(scene, ring, .9f * beat, 0, new(.10f * MathF.Sin(seconds * 1.7f), .08f * MathF.Sin(seconds * 1.3f)), near: false);
            var glow = Lantern.Mantle(ring); sight.Lights.Add(LocalLight.Point(glow, new Vector3(1, .60f, .27f) * ((i == 0 ? 7 : 11) * beat * (.25f + .75f * dusk)), 17) with { Scatter = i == 0 ? .22f : .7f }); if (i > 0) Halo.Draw(scene, world, sight, glow, new(1, .60f, .27f), 3 * beat, 2.4f, 30);
        }
    }
}
