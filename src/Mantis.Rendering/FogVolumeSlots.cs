using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Chooses the fog volumes a frame draws from a longer list. Like <see cref="LocalShadowSlots"/>, the choice and the
/// fade depend only on the current scene, so nothing pops and a seek shows the same fog.
/// </summary>
internal sealed class FogVolumeSlots
{
    private const float Faintest = 1e-3f;
    private float[] _score = [];
    private int[] _order = [];
    private bool[] _seen = [];

    /// <summary>Volumes to draw, in list order, and the share of its density each one has.</summary>
    public int[] Drawn { get; } = new int[Atmosphere.MaxVolumes];
    public float[] Strength { get; } = new float[Atmosphere.MaxVolumes];
    public int Count { get; private set; }

    public void Update(Scene scene, Atmosphere fog)
    {
        var volumes = fog.Volumes;
        if (_order.Length < volumes.Length)
            (_score, _order, _seen) = (new float[volumes.Length], new int[volumes.Length], new bool[volumes.Length]);
        var at = scene.Lighting.GetValueOrDefault().EyeTime;
        var eye = new Vector3(at.X, at.Y, at.Z);
        int count = 0;
        for (int i = 0; i < volumes.Length; i++)
        {
            ref readonly var v = ref volumes[i];
            if (v.Density <= 0) continue;
            // The march ends at Distance, so a volume beyond it does not compete. It gains weight as it comes within reach.
            float within = Math.Clamp((fog.Distance + v.Radius - Vector3.Distance(eye, v.Center)) / v.Radius, 0, 1);
            if (within == 0) continue;
            float weight = ScreenWeight.Of(v.Center, v.Radius, scene.ViewProjection, eye, out _seen[i]);
            // Thin fog covers less of what lies behind it.
            _score[count] = -weight * within * (1 - MathF.Exp(-2 * v.Density * v.Radius));
            _order[count++] = i;
        }
        Array.Sort(_score, _order, 0, count);
        Count = 0;
        for (int rank = 0; rank < Math.Min(count, Atmosphere.MaxVolumes); rank++)
        {
            if (!_seen[_order[rank]]) continue;
            float strength = count > Atmosphere.MaxVolumes
                ? ScreenWeight.Fade(_score[rank], _score[Atmosphere.MaxVolumes]) : 1;
            if (strength <= Faintest) continue;
            Drawn[Count] = _order[rank];
            Strength[Count++] = strength;
        }
        Array.Sort(Drawn, Strength, 0, Count);
    }
}
