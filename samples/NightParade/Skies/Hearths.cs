using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Skies;

/// <summary>
/// The smoke over the roofs of a town. In the cold of the morning it climbs as a thread, meets the warmer air above and lies down there as a flat
/// roof over the houses, so one sees from the ridge how many hearths burn. Where each puff is follows from the time alone.
/// </summary>
internal sealed class Hearths
{
    private const int Puffs = 16; private const float Life = 64;
    private readonly PuffField _smoke = new(480, new PuffStyle { Erosion = .35f, Translucency = .45f, Billows = 1.1f });
    private readonly Dictionary<string, Vector3[]> _roofs = [];

    // Smoke leaves at the top of tall things, some way apart.
    private Vector3[] Roofs(Place town)
    {
        if (_roofs.TryGetValue(town.Id, out var known)) return known;
        var chosen = new List<Vector3>();
        foreach (var top in town.Plan.Blocks.Select(b => (At: b.Middle with { Y = b.Top }, Land: Ground.Height(b.Middle.X, b.Middle.Z))).Where(b => b.At.Y - b.Land is > 3.2f and < 14).OrderByDescending(b => b.At.Y - b.Land).Select(b => b.At))
            if (chosen.Count < 14 && chosen.All(c => Vector2.Distance(new(c.X, c.Z), new(top.X, top.Z)) > 11)) chosen.Add(top);
        return _roofs[town.Id] = [.. chosen];
    }

    /// <summary>How many hearths burn: for the first rice of the day, for the last, and a few in between.</summary>
    private static float Burning(float hour) => MathF.Max(.2f, MathF.Max(Bump(hour, 6.8f, 2.4f), .8f * Bump(hour, 18, 2)));
    private static float Bump(float x, float at, float wide) => Easing.Smooth(1.5f - MathF.Abs(x - at) / wide);

    public void Draw(Canvas canvas, ProjectGame w, in Spell air)
    {
        _smoke.Clear(); float time = canvas.Time, burning = Burning(w.Hour); var blow = new Vector3(air.Wind.X, 0, air.Wind.Y);
        foreach (var town in Isle.Places)
        {
            if (town.Kind is not ("town" or "village") || !canvas.Sees(town.At with { Y = canvas.Eye.Y }, town.Radius + 60, 900)) continue;
            var roofs = Roofs(town); float ceiling = Ground.Height(town.At.X, town.At.Z) + 34;
            for (int i = 0; i < roofs.Length; i++)
            {
                float own = SeededNoise.At(i, 1, 311), strong = Math.Clamp((burning - .7f * own) * 4, 0, 1); if (strong <= 0) continue;
                var from = roofs[i]; float high = MathF.Max(9, ceiling - from.Y + 3 * SeededNoise.At(i, 2, 311));
                for (int k = 0; k < Puffs; k++)
                {
                    float clock = time / Life + (k + own) / Puffs; int turn = (int)MathF.Floor(clock); float age = clock - turn, a = SeededNoise.At(k + 97 * i, turn, 312), b = SeededNoise.At(k + 97 * i, turn, 313);
                    // It rises quickly while it is warm. Up there it is as cold as the air, and only the wind still moves it.
                    float up = 1 - MathF.Exp(-4.2f * age), out_ = MathF.Max(0, age - .16f) * Life * Easing.Smooth((age - .16f) / .3f);
                    var p = from + new Vector3(0, high * up, 0) + blow * (out_ * 2.6f + 5 * age) + new Vector3(a - .5f, 0, b - .5f) * (1 + 15 * age * age);
                    p.X += .7f * MathF.Sin(time * .21f + i + 5 * age) * up; float size = .6f + 1.6f * Easing.Smooth(age * 6) + 17 * age * age;
                    // Low over the roof the puffs are long, so that they make one thread. Later they lie flat.
                    float tall = MathF.Max(size * float.Lerp(1, .34f, Easing.Smooth(age * 2)), MathF.Min(size * 14, 2.4f * high * 4.2f * MathF.Exp(-4.2f * age) / Puffs));
                    float cover = strong * Easing.Smooth(age * 14) * Easing.Smooth((1 - age) * 1.8f) * float.Lerp(.46f, .17f, Easing.Smooth(age * 2)); if (cover < .01f) continue;
                    // One never stands with the eye inside of a puff.
                    cover *= Easing.Smooth((Vector3.Distance(p, canvas.Eye) - size * .5f) / 4); if (cover < .01f) continue;
                    _smoke.Add(new Puff(p, size, Vector3.Lerp(new(.17f, .18f, .21f), new(.30f, .315f, .35f), age), cover, a, 0, age, time - age * Life, tall));
                }
            }
        }
        if (_smoke.Count > 0) _smoke.Draw(canvas.Scene);
    }
}
