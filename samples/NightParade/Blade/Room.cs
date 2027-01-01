using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The distance to what is larger than you. Whoever fights has to see its head and the hand that strikes, so it takes the step back itself while it draws,
/// and nobody's eyes ever end up inside a body.
/// </summary>
internal static class Room
{
    /// <summary>What stays free between the eyes and a skin.</summary>
    public const float Skin = .34f;

    /// <summary>After everybody has moved: out of whatever the eyes are in, to the side that is nearest.</summary>
    public static void Keep(ProjectGame w)
    {
        var h = w.Hunter; if (h.Act is Act.Held or Act.Down || h.Seated) return;
        for (int f = 0; f < w.Foes.Count; f++)
        {
            var foe = w.Foes[f]; if (!foe.Here || !foe.Fills) continue; var out_ = Vector3.Zero; float most = 0;
            for (int i = 0; i < foe.Body.Length; i++)
            {
                var b = foe.Body[i]; var (_, t, d) = Closest(h.Eyes, h.Eyes + new Vector3(0, .01f, 0), b.A, b.B); float room = b.Radius + foe.Apart - d; if (room <= most) continue;
                var c = Mix(b.A, b.B, t); var way = Flat(h.Eyes - c); float side = Length(way); if (MathF.Abs(h.Eyes.Y - c.Y) > b.Radius + foe.Apart) continue;
                (most, out_) = (room, side > .05f ? Scale(way, 1 / side) : Scale(h.Ahead, -1));
            }
            if (most > 0) h.Shove(Scale(out_, MathF.Min(h.Dodging ? .06f : .11f, most)));
        }
    }

    /// <summary>How fast somebody goes back to get this much room before a blow, in metres a second: not at all when there is enough, and never in the last moment, when they already strike.</summary>
    public static float Back(float far, float room, int soon, float most) => soon < 7 || far >= room ? 0 : MathF.Min(most, (room - far) * 5);
}
