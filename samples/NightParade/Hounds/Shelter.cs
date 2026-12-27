using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Blade;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>Somebody lies down and the hours go by. The eyes close, the clock is set on, and they open again. It is over in four seconds.</summary>
internal sealed class Doze
{
    private static readonly ConditionalWeakTable<ProjectGame, Doze> Games = [];
    private const int Shut = 80, Dark = 60; private int _t; private float _hour;
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    internal static bool Now(ProjectGame w) => Games.TryGetValue(w, out _);
    internal static void Begin(ProjectGame w, float hour) { Games.Remove(w); Games.Add(w, new() { _hour = hour }); w.Cue("cloth", w.Hunter.Eyes, .6f); }

    internal static void Tick(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n)) return; if (w.Rival != null) { Games.Remove(w); return; } var h = w.Hunter;
        if (++n._t <= Shut + Dark) h.Feet = h.FeetBefore; if (n._t == Shut + Dark / 2) { w.Hour = n._hour; h.Health = 100; if (n._hour is > 5 and < 18) h.Lamp.Lit = false; }
        if (n._t > Shut * 2 + Dark) Games.Remove(w);
    }
    internal static float Lid(ProjectGame w, float blend) { if (!Games.TryGetValue(w, out var n)) return 0; float t = n._t - 1 + blend; return Easing.Smooth(Math.Clamp(t / Shut, 0, 1)) * Easing.Smooth(Math.Clamp((Shut * 2 + Dark - t) / Shut, 0, 1)); }
    /// <summary>What a hand reads at a place to lie down, for the hour until which one lies there.</summary>
    internal static string Says(ProjectGame w, float until) => until is > 5 and < 12 ? "Sleep until it gets light" : w.Hour is > 5 and < 18.6f ? "Sleep until it gets dark" : "Sleep for an hour";
}

/// <summary>
/// A straw roof with a mat beside the snow road, not far from where the forty men stand. The story of the white fox needs three nights and a day between them, and nobody should have to walk up and down for that.
/// One can lie down here as long as she is not where the hour is wrong for her. It is the same roof as under the castle: who has slept below one knows the other.
/// </summary>
internal static class Shelter
{
    private static Vector3? _roof; public static Vector3 Roof => _roof ??= Vixen.On(37, 4.4f);
    private static Vector3? _out; private static Vector3 Out => _out ??= Unit(Flat(Vixen.On(37) - Roof));
    /// <summary>The middle of the mat, where a hand has to point.</summary>
    public static Vector3 Mat => Roof + new Vector3(0, .35f, 0);
    internal static bool Tended(Vector3 p) => MathF.Abs(p.X - Roof.X) + MathF.Abs(p.Z - Roof.Z) < 14 && (Far(p, Roof) < 4.4f || Far(p, Roof + Scale(Out, 3)) < 4.4f);
    internal static bool Trodden(Vector3 p) => Far(p, Roof) < 1.7f;

    private static bool Free(ProjectGame w) => w.Chapter == Chapter.Free && w.Running == null && w.Rival == null && !Tale.Quiet.Here(w) && !(Tale.Eve.Cut(w) && w.Fact("parade.end") == "");
    private static bool Night(float hour) => hour is > 18.7f or < 4.4f;
    /// <summary>Until which hour one has to wait before she can be met again, or nothing while the hour is right.</summary>
    public static float? Until(ProjectGame w)
    {
        if (!Free(w) || w.Fact("fox") == "" || w.Fact("fox.end") != "") return null; float now = w.Hour; bool first = w.Fact("fox.first") == "", told = w.Fact("fox.told") != "";
        if (!first && w.Fact(told ? "fox.storm" : "fox.day") == "") return now is > 8 and < 17 ? 19.6f : 8.3f; // The day itself is noticed within half a second, and then it is the next night that one waits for.
        if (!first) return Night(now) ? null : 19.6f;
        // The first time she comes she does not come in the same hour in which one has seen the vixen.
        float seen = float.TryParse(w.Fact("fox.hour"), NumberStyles.Float, CultureInfo.InvariantCulture, out float t) ? t : -9; bool Gap(float hour) => MathF.Abs(hour - seen) > 1.25f; if (Night(now) && Gap(now)) return null;
        float next = Night(now) ? (seen + 1.4f) % 24 : Gap(19.6f) ? 19.6f : seen + 1.4f; return Night(next) ? next : 19.6f;
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Far(w.Hunter.Feet, Roof) < 6 && !Doze.Now(w) && Kuzuha.Of(w).Now is Kuzuha.Does.Away or Kuzuha.Does.Gone && Coldfire.Of(w).Now is Coldfire.Does.Away or Coldfire.Does.Gone && Until(w) is { } hour) yield return new("fox.rest", Mat, Doze.Says(w, hour), g => Doze.Begin(g, hour)) { Reach = 2.8f };
    }

    /// <summary>It stands in the snow, so the snow lies on it: thick over the straw, thinner where the fire warms it, with a round lip over the edge to the road and a few icicles there.</summary>
    private static readonly Lazy<Mesh[]> White = new(() =>
    {
        var s = new Pass.Snow(); s.Load(-1.42f, 1.42f, -1.66f, 1.36f, (x, z) => 1.97f - .516f * (1.28f - z) + .03f * MathF.Sin(x * 3), .24f, 7741, (x, z) => 1 - .35f * MathF.Exp(-((x - 1.1f) * (x - 1.1f) + (z - 1.3f) * (z - 1.3f)) * 2), .22f);
        var m = new Homes.Maker(); for (int i = 0; i < 9; i++) { float x = -1.25f + .27f * i + .12f * Homes.Maker.Dice(i, 7742), l = .10f + .22f * Homes.Maker.Dice(i, 7743), y = 1.96f; m.Tube(Pass.Snow.Ice, [new(x, y, 1.30f), new(x, y - l * .5f, 1.31f), new(x, y - l, 1.31f)], t => .018f * (1 - .9f * t), new(.9f, .9f, .9f), 5); }
        return [s.Done(), .. m.Done()];
    });
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Roof, 3, 130)) return; float turn = MathF.Atan2(Out.X, Out.Z); var at = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(Roof); Tale.Morning.Hut.Draw(canvas, at); foreach (var m in White.Value) canvas.Scene.Batches.Add(new(m, [new(at, Vector4.One)]) { StaticTransforms = true, Id = "fox-shelter-snow", Passes = RenderPass.Color });
        if (w.Hour is > 17.6f or < 6.2f) canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new(1.25f, .30f, 1.55f), at), new Vector3(1, .40f, .12f) * (1.5f * Skies.Candle.Flicker(canvas.Time + 3)), 9) with { Scatter = .15f });
    }
    /// <summary>"shelter" stands before it, with the vixen seen and the hour wrong, "shelter:road" comes up the road to it.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        w.Facts["fox"] = "met"; w.Facts["fox.hour"] = "12.00"; var at = words.Contains("road") ? Vixen.On(18) : Roof + Scale(Out, 3.0f); return (Ground.On(at), Math.Atan2(at.X - Roof.X, at.Z - Roof.Z));
    }
}
