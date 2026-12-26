using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Folk;

/// <summary>
/// Somebody in the street of Momiji, sixty centimetres before the eye of the picture, in the light that the island has at that hour. Everybody's eyes are at the same height, so that ten faces can lie beside each other.
/// NIGHT_STAGE=faces:NAME@HOUR, or faces:NAME+NAME+NAME@HOUR for one after the other, twelve ticks each from the sixtieth on. After the name follow "lamp" for a paper lantern on the right, "rain" for rain, "talk" for a line that is being said, "lies" for one that is not true, and "habit" for what the hands do by themselves.
/// </summary>
internal static class Portrait
{
    private static string[]? _words;
    private static readonly Vector3 At = Tale.Wake.On(4.5f, -.2f);
    /// <summary>Where they look: along the street, with the sun of the morning on one side.</summary>
    private static readonly Vector3 Ahead = Vector3.Normalize(Tale.Wake.On(5.5f, .25f) - At);

    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        _words = words; if (words.Contains("rain")) Blade.Drill.Rains = true; var from = At + Ahead * 3.4f; return (from, Math.Atan2(Ahead.X, Ahead.Z));
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (_words is not { Length: > 1 } words || Show.Stage?.StartsWith("faces:", StringComparison.Ordinal) != true) return;
        var all = words[1].Split('+'); string id = all[(int)Math.Clamp((w.Tick - 60) / 12, 0, all.Length - 1)]; var ground = Ground.On(At); float tall = Likeness.High(id); var feet = ground + new Vector3(0, 1.45f - 1.40f * tall, 0); var side = new Vector3(Ahead.Z, 0, -Ahead.X);
        if (_told != ground) { _told = ground; var eye = ground + Ahead * .74f + side * .10f + new Vector3(0, 1.47f, 0); var to = ground + new Vector3(0, 1.44f, 0) + Ahead * .1f; File.WriteAllText(Path.Combine(Path.GetTempPath(), "night-eye"), FormattableString.Invariant($"{eye.X:0.000},{eye.Y:0.000},{eye.Z:0.000}:{to.X:0.000},{to.Y:0.000},{to.Z:0.000}:32")); }
        if (words.Contains("lamp")) canvas.Lights.Add(LocalLight.Point(ground + Ahead * .62f - side * .42f + new Vector3(0, 1.10f, 0), new Vector3(1, .56f, .24f) * .13f, 7, shadows: true));
        string? says = words.Contains("lies") ? "“I was at home,” says somebody. “I heard nothing at all.”" : words.Contains("talk") ? "“We were four,” says somebody. “If I had not let go, we would be four.”" : null;
        People.Draw(canvas, new(id + "/face", feet, Ahead, words.Contains("side") ? ground + Ahead * 2 + new Vector3(0, 1.45f, 0) : canvas.Eye, Says: says, Since: canvas.Time - .4f, Stance: words.Contains("habit") ? Habits.At(id, (w.Tick - 60) % 12 / 12f + .04f) : null));
    }
    private static Vector3 _told;
}
