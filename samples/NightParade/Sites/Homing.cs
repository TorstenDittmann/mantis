using System.Globalization;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>All animals go one way, once the last night can begin. Hounds. It is asked everywhere. Stage homing:X,Z,YAW:TURN with one of the seven kinds that go by, and homing:hut before the hut.</summary>
    private static readonly Site Homing = new("homing")
    {
        At = () => Hounds.Homing.Hut, Tick = Hounds.Homing.Tick, Forget = Hounds.Homing.Forget, Draw = Hounds.Homing.Draw,
        Stage = (w, words) =>
        {
            foreach (string f in (string[])["hunt.ape", "hunt.satori", "hunt.sarugami", "hunt.tengu", "hunt.roots"]) w.Facts[f] = "settled"; w.Facts["hunt.wake"] = "none"; if (words.Contains("hut")) { var at = Core_(new(-803.5f, 0, 312.5f)); var to = Hounds.Homing.Hut - at; return (at, Math.Atan2(-to.X, -to.Z)); }
            var n = words.FirstOrDefault(x => x.Contains(','))?.Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray() ?? [-732, 356, 23]; Hounds.Homing.Of(w).Begins(int.TryParse(words[^1], out int turn) ? turn : 0); return (Core_(new((float)n[0], 0, (float)n[1])), n.Length > 2 ? -n[2] * Math.PI / 180 : 0);
        },
    };
    private static System.Numerics.Vector3 Core_(System.Numerics.Vector3 at) => Ground.On(at);
}
