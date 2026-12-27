using System.Globalization;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Animals that step out before whoever walks on a road. Hounds. It is asked everywhere. Stage crossers:X,Z,YAW:KIND with hinds, fox, boars, serow, hares, wolf or crows: they come as soon as one walks.</summary>
    private static readonly Site Crossers = new("crossers")
    {
        Tick = Hounds.Crossers.Tick, Forget = Hounds.Crossers.Forget, Draw = Hounds.Crossers.Draw, At = () => default,
        Stage = (w, words) =>
        {
            w.Facts["seen.ridge"] = "1"; var n = words.FirstOrDefault(x => x.Contains(','))?.Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray() ?? [-179, 138, 157];
            Hounds.Crossers.Of(w).Sends(Enum.Parse<Hounds.Crossers.Who>(words[^1].Contains(',') ? "hinds" : words[^1], true)); return (Ground.On(new((float)n[0], 0, (float)n[1])), -n[2] * Math.PI / 180);
        },
    };
}
