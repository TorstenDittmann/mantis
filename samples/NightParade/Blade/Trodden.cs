using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// Snow under the feet. Fresh snow is deep and takes your legs a little; where somebody has gone it is packed and carries. So a long fight makes its own floor. New snow fills
/// it again in five minutes. The picture of the prints is <see cref="Hounds.Snowed"/>, this is the rule.
/// </summary>
internal sealed class Trodden
{
    private const float Cell = .5f, Around = .62f; private const int Fills = 60 * 300;
    private readonly Dictionary<(int, int), (float Packed, long At)> _all = []; private readonly Dictionary<object, Vector3> _last = [];

    /// <summary>How deep one sinks at a place, from 0 to 1.</summary>
    public float Deep(ProjectGame w, Vector3 at)
    {
        float white = Math.Clamp((Skies.Air.Over(w, at).White - .4f) / .4f, 0, 1); if (white <= 0 || Hounds.Tarn.Shore(at) <= 0) return 0;
        // Streets are cleared, and roads are gone every day. On boards none lies deep.
        if (w.Here?.Kind is "town" or "village" || Ground.Floor(at with { Y = at.Y + .3f }) > Ground.Height(at.X, at.Z) + .12f) return 0;
        // Around the fire of the charcoal burner it has melted, and the yard is trodden every day.
        float fire = Far(at, Great.Charcoal.Fire); if (fire < 12) white *= Easing.Smooth(Math.Clamp((fire - 1.6f) / .8f, 0, 1)) * Mix(.3f, 1, Easing.Smooth(Math.Clamp((fire - 6) / 6, 0, 1)));
        if (Isle.RoadOff(at.X, at.Z) < 2) white *= .3f; return white * (1 - Packed(w, at));
    }
    /// <summary>What is left of a walk there, from 1 in fresh deep snow to nothing lost where it is trodden.</summary>
    public float Slows(ProjectGame w, Vector3 at) => 1 - .28f * Deep(w, at);

    // Between four cells it is softly mixed, so nobody feels their edges.
    private float Packed(ProjectGame w, Vector3 at)
    {
        float x = at.X / Cell - .5f, z = at.Z / Cell - .5f; int i = (int)MathF.Floor(x), k = (int)MathF.Floor(z); float u = x - i, v = z - k;
        float One(int a, int b) => _all.TryGetValue((a, b), out var c) ? c.Packed * Math.Clamp(1 - (w.Tick - c.At) / (float)Fills, 0, 1) : 0;
        return Mix(Mix(One(i, k), One(i + 1, k), u), Mix(One(i, k + 1), One(i + 1, k + 1), u), v);
    }

    /// <summary>Somebody goes here. What lies behind them is packed, not what they are just stepping into, and standing still packs nothing.</summary>
    public void Treads(ProjectGame w, object who, Vector3 at)
    {
        if (!_last.TryGetValue(who, out var was)) { _last[who] = at; return; }
        if (Far(at, was) < .7f) return; _last[who] = at; if (_all.Count > 6000) _all.Clear(); at = was; int i = (int)MathF.Floor(at.X / Cell), k = (int)MathF.Floor(at.Z / Cell);
        for (int a = i - 1; a <= i + 1; a++) for (int b = k - 1; b <= k + 1; b++)
            {
                float dx = (a + .5f) * Cell - at.X, dz = (b + .5f) * Cell - at.Z; if (dx * dx + dz * dz > Around * Around) continue;
                float left = _all.TryGetValue((a, b), out var c) ? c.Packed * Math.Clamp(1 - (w.Tick - c.At) / (float)Fills, 0, 1) : 0; _all[(a, b)] = (MathF.Min(1, left + .6f), w.Tick);
            }
    }
}
