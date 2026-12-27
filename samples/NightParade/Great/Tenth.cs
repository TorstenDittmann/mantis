using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using MantisProject.Tale;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The tenth fan. The monks have nine, and a tenth peg with a red cord. Somebody who sits on their roof has let go of his, and it comes down out of a clear sky before you on a road.
/// Whoever hangs it back has one friend more in the yard. Whoever keeps it hears of it when they contradict him.
/// Facts: "fan.sky" is "has" or "back", "fan.lies" is where it lies, "fan.fell" counts how often it has come down, "fan.dusk" and "fan.evenings" that one has thought of it.
/// </summary>
internal static class Tenth
{
    /// <summary>How long it falls, and how long every leaf flies its way once it has been picked up.</summary>
    internal const int Falls = 290, Blows = 620; private const float High = 9, Off = 7, Size = 1.5f;
    private sealed class Now { public int Walked, T = -1, Taken = -1, Waits = -1; public Vector3 At; public float Turn; public Vector3 Last, Way; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);

    private static Vector3 Peg => LongYard.PegAt(9) + new Vector3(0, .012f, 0);
    private static Vector3 Home => Isle.Of("monastery").At;
    /// <summary>After the first nights, by day, to somebody who has not yet been there.</summary>
    private static bool May(ProjectGame w) => w.Chapter == Chapter.Free && w.Running == null && w.Rival == null && w.VoiceTicks <= 0 && w.LineTicks <= 0 && w.Hour is > 6.5f and < 19 && w.Fact("fan.sky") == "" && w.Fact("hunt.tengu") == "" && w.Fact("wind.mat") == "" && w.Fact("hunt.home") != "" && !Tale.Quiet.Here(w);

    public static void Step(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; if (n.Waits >= 0) { Waits(w, n); return; }
        if (n.Taken >= 0 && ++n.Taken > Blows) n.Taken = -1; if (n.Taken == 150) w.Once("All the leaves go the same way.", 260);
        if (n.T >= 0)
        {
            n.T++; if (n.T == 1) w.Cue("whoosh-big", n.At + new Vector3(0, High, 0), .6f); if (n.T is 40 or 115 or 190) w.Cue("whoosh", n.At + new Vector3(0, High * (1 - n.T / (float)Falls), 0), .5f); if (n.T == Falls) w.Cue("paper", n.At, .8f);
            // Whoever walks past does not find it again. But he throws well, and he has time.
            if (n.T > Falls && Far(n.At, h.Feet) > 130) { n.T = -1; n.Walked = -60 * 60 * 4; w.Facts.Remove("fan.lies"); } return;
        }
        if (w.Fact("fan.lies") is { Length: > 0 } lies) { var p = lies.Split(','); n.At = Ground.On(new(Number(p[0]), 0, Number(p[1]))); n.Turn = 1; n.T = Falls + 1; return; }
        if (w.Tick % 20 != 0) return; Calls(w); bool walks = Far(h.Feet, n.Last) is > .35f and < 6; var way = Flat(h.Feet - n.Last); n.Last = h.Feet; if (!walks || !May(w) || Number(w.Fact("fan.fell")) >= 3) return;
        if (Isle.RoadOff(h.Feet.X, h.Feet.Z) > 2.2f || (n.Walked += 20) < 60 * 25 || Far(h.Feet, Home) < 130) return;
        // Before one, where one looks, and as far on as one walks while it falls. So it comes down at one's feet, and nobody has to turn round for it.
        var go = Unit(way); if (Dot(Unit(Flat(h.Ahead)), go) < .8f) return; float left = Math.Clamp(Length(way) * 3 * Falls / 60f * .95f + 2, 7, 30); var at = h.Feet;
        for (; left > 0; left -= 2) { var best = at; float least = 99; foreach (float turn in (float[])[0, -.22f, .22f, -.45f, .45f]) { var to = at + Scale(Unit(go + Scale(Right(go), turn)), MathF.Min(2, left)); float off = Isle.RoadOff(to.X, to.Z) + .3f * MathF.Abs(turn); if (off < least) (least, best) = (off, to); } if (least > 1.3f) return; go = Unit(Flat(best - at)); at = best; }
        if (Dot(Unit(Flat(at - h.Feet)), Unit(way)) < .9f || Isle.Places.Any(p => Far(p.At, at) < p.Radius + 25)) return;
        Drops(w, h.Feet, at);
    }
    /// <summary>In the evening, before the lesson on the mats, one thinks of it again. On three evenings at most, and only while one has not sat there.</summary>
    private static void Calls(ProjectGame w)
    {
        if (w.Hour is < 16.6f or > 18.8f) { w.Facts.Remove("fan.dusk"); return; }
        if (w.Fact("fan.sky") == "" || w.Fact("fan.dusk") != "" || w.Fact("hunt.tengu") != "" || w.Fact("wind.lesson") != "" || w.Chapter != Chapter.Free || w.Running != null || w.Rival != null || w.LineTicks > 0 || w.VoiceTicks > 0 || Number(w.Fact("fan.evenings")) >= 3 || Far(w.Hunter.Feet, Home) < 60 || Tale.Quiet.Here(w)) return;
        w.Facts["fan.dusk"] = "1"; w.Facts["fan.evenings"] = (Number(w.Fact("fan.evenings")) + 1).ToString("0"); w.Tell(Kept(w) ? "The fan in your belt opens a little by itself. In the monastery they sweep the yard for the evening." : "It is getting dark. In the monastery they light the lamp beside the tenth mat.", 380); w.Cue("paper", w.Hunter.Eyes, .5f);
        Heard.Mind(w, "monastery", Kept(w) ? "“Ten.”\nWritten on a fan that fell out of the sky" : "“When it gets dark, there is a mat.”\nThe youngest of the nine");
    }
    private static void Drops(ProjectGame w, Vector3 from, Vector3 at)
    {
        var n = Of(w); n.Way = Unit(Flat(at - from)); n.At = Ground.On(at); n.Turn = (at.X * 7.3f + at.Z * 3.1f) % 3; n.T = 0; w.Facts["fan.lies"] = FormattableString.Invariant($"{n.At.X:0.0},{n.At.Z:0.0}"); w.Facts["fan.fell"] = (Number(w.Fact("fan.fell")) + 1).ToString("0");
    }
    private static float Number(string text) => float.TryParse(text, System.Globalization.CultureInfo.InvariantCulture, out float n) ? n : 0;

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.T > Falls && w.Fact("fan.sky") == "") yield return new("fan.take", n.At + new Vector3(0, .08f, 0), "Pick up the fan", Take) { Reach = 2.6f };
        if (w.Fact("fan.sky") == "has" && Far(w.Hunter.Feet, Home) < 60) yield return new("fan.back", LongWind.Home.On(Peg.X, Peg.Y + .05f, Peg.Z), "Hang the fan on the tenth peg", Back) { Reach = 2.3f };
        if (n.Waits < 0 && w.Fact("wind.mat") != "" && w.Fact("wind.lesson") == "" && (w.Hour is > LongWind.Dawn and < LongWind.Night && w.Fact("wind.tonight") == "" || w.Fact("wind.late") != "" && (w.Hour is <= LongWind.Dawn or > LongWind.Late)) && w.Rival == null && w.Running == null && Far(w.Hunter.Feet, Home) < 60) yield return new("wind.wait", LongWind.Mat(9) + new Vector3(0, .1f, 0), "Sit down until the lamp is lit", g => { Of(g).Waits = 0; g.Cue("cloth", g.Hunter.Feet, .5f); }) { Reach = 2.5f };
    }
    /// <summary>What the marker says of the fan: where it lies, and later where it hangs.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w) => w.Fact("fan.sky") == "has" ? ("[look] Hang the fan on the tenth peg in the monastery", LongWind.Home.On(Peg.X, Peg.Y + .05f, Peg.Z)) : w.Fact("fan.sky") == "" && Of(w).T > Falls ? ("[look] Pick up the fan that fell from the sky", Of(w).At + new Vector3(0, .08f, 0)) : null;
    /// <summary>Whoever has felt the tenth mat by day can stay on it until the lamp burns. The day is gone then, and the roof is not empty any more.</summary>
    private static void Waits(ProjectGame w, Now n)
    {
        var h = w.Hunter; n.Waits++; if (w.Rival != null || w.Running != null) { n.Waits = -1; return; }
        if (n.Waits <= Shut + 10) h.Feet = h.FeetBefore = LongWind.Mat(9);
        if (n.Waits == Shut + 10) { foreach (string f in (string[])["wind.evening", "wind.loud", "wind.tonight", "wind.bowl"]) w.Facts.Remove(f); /* it is another evening for whoever came at night */ w.Hour = LongWind.Night + .05f; w.Facts["fan.dusk"] = "1"; w.Cue("leaves", h.Eyes, .7f); LongWind.Sits(w); }
        if (n.Waits == Shut + 40) w.Tell("The brooms stop one after the other. Somebody lights the lamp, and nobody looks at the roof.", 380);
        if (n.Waits > Shut + 40 + Shut) n.Waits = -1;
    }
    private const int Shut = 80;
    /// <summary>How far the eyes are closed while one waits.</summary>
    public static float Lid(ProjectGame w, float blend)
    {
        if (!Games.TryGetValue(w, out var n) || n.Waits < 0) return 0; float t = n.Waits - 1 + blend; return Easing.Smooth(t / Shut) * Easing.Smooth((Shut + 40 + Shut - t) / Shut);
    }
    private static void Take(ProjectGame w)
    {
        var n = Of(w); n.T = -1; n.Taken = 0; w.Facts["fan.sky"] = "has"; w.Facts.Remove("fan.lies"); w.Cue("paper", n.At, 1); w.Cue("whoosh-big", w.Hunter.Eyes, .7f);
        w.Tell("A paper fan, larger than anybody needs. One stroke of the brush goes across it, and on the last rib stands a number: ten.", 420); Heard.Mind(w, "monastery", "“Ten.”\nWritten on a fan that fell out of the sky");
    }
    private static void Back(ProjectGame w)
    {
        w.Facts["fan.sky"] = "back"; w.Facts["wind.peg"] = "1"; w.Cue("rope", w.Hunter.Eyes, .6f); w.Cue("paper", w.Hunter.Eyes, .8f); w.Tell("The red cord goes around it twice, as if it had been waiting. Nine brooms stop. “When it gets dark,” whispers the youngest, “there is a mat.”", 480);
    }
    internal static bool Hangs(ProjectGame w) => w.Fact("fan.sky") == "back";
    internal static bool Kept(ProjectGame w) => w.Fact("fan.sky") == "has";

    // ---------------------------------------------------------------- the picture

    /// <summary>It swings down like a leaf: it leans, slips to that side, catches itself, and slips back, and each time a little less.</summary>
    private static Matrix4x4 Place(Now n, float t)
    {
        float k = Math.Clamp(t / Falls, 0, 1), left = 1 - k, swing = MathF.Sin(k * k * 5 + k * 17), wide = 2.6f * MathF.Sqrt(left) * Easing.Smooth(left * 5), lean = .75f * MathF.Cos(k * k * 5 + k * 17) * Easing.Smooth(left * 6);
        float up = High * left * (.55f + .45f * left) + .30f * MathF.Abs(swing) * wide * .5f; var (s, c) = MathF.SinCos(n.Turn); var side = new Vector3(c, 0, -s);
        return Matrix4x4.CreateScale(Size) * Matrix4x4.CreateRotationY(k * 7) * Matrix4x4.CreateFromAxisAngle(new Vector3(s, 0, c), -lean) * Matrix4x4.CreateFromAxisAngle(Vector3.Cross(Vector3.UnitY, n.Way.LengthSquared() > .5f ? -n.Way : Vector3.UnitZ), .75f * Easing.Smooth(left * 5)) * Matrix4x4.CreateTranslation(n.At + n.Way * (Off * left * (.4f + .6f * left)) + side * (swing * wide) + new Vector3(0, up + .035f, 0));
    }
    /// <summary>A red cord hangs on its rib. In the air it streams behind, where the fan has just been, and on the road it lies beside it.</summary>
    private static void Cord(Canvas canvas, Now n, float t)
    {
        const int pieces = 14; const float each = .11f; var knot = new Vector3(0, 0, -.02f); var all = new Instance[pieces]; var from = Vector3.Transform(knot, Place(n, t)); float lies = Easing.Smooth((t - Falls + 6) / 34); var (s, c) = MathF.SinCos(n.Turn);
        for (int i = 0; i < pieces; i++)
        {
            var was = Vector3.Transform(knot, Place(n, MathF.Max(0, MathF.Min(t, Falls) - (i + 1) * 4.5f))) + new Vector3(0, .06f * MathF.Sin(t * .16f - i * .8f) * i * .12f, .05f * MathF.Sin(t * .13f - i * .7f)); var way = was - from; way = way.LengthSquared() > 1e-6f ? Vector3.Normalize(way) : Vector3.UnitY;
            float bend = i * .42f; var flat = Vector3.Normalize(new Vector3(-s * MathF.Cos(bend) + c * MathF.Sin(bend), -.02f, -c * MathF.Cos(bend) - s * MathF.Sin(bend))); way = Vector3.Normalize(Vector3.Lerp(way, flat, lies)); var to = from + way * each; if (lies > 0) to.Y = MathF.Max(to.Y, Ground.Height(to.X, to.Z) + .012f);
            way = Vector3.Normalize(to - from); var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var up = Vector3.Cross(side, way); all[i] = new(new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, -way.X, -way.Y, -way.Z, 0, from.X, from.Y, from.Z, 1), Vector4.One); from = to;
        }
        Red.Many(canvas, all, "cord");
    }
    private static readonly House Red = new("fan-cord", (m, _, _) => m.Tube(Looks.Thread, [new(0, 0, .004f), new(0, 0, -.114f)], _ => .0075f, new(1.5f, .55f, .45f), 7, null, 0, true), 1);
    private static readonly House Leaf = new("fan-leaf", (m, _, _) => Ruin.Leaf(m, default, 0, .085f, 5), 1);
    private static float D(int i, int k) => Maker.Dice(i + k * 977, 3313);

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Hangs(w) && Vector3.Distance(canvas.Eye, Home) < 70) LongYard.Fan.Draw(canvas, Matrix4x4.CreateScale(Size) * Matrix4x4.CreateRotationY(.35f * MathF.Sin(canvas.Time * .7f)) * Matrix4x4.CreateTranslation(Peg) * LongWind.Home.Place, moves: true);
        var n = Of(w); if (n.T >= 0 && w.Fact("fan.sky") == "" && Vector3.Distance(canvas.Eye, n.At) < 140) LongYard.Fan.Draw(canvas, Place(n, n.T - 1 + canvas.Blend), moves: n.T <= Falls);
        if (n.T >= 0 && w.Fact("fan.sky") == "" && Vector3.Distance(canvas.Eye, n.At) < 90) Cord(canvas, n, n.T - 1 + canvas.Blend); if (n.Taken < 0) return;
        // The wind that comes with it knows where it belongs.
        float t = n.Taken + canvas.Blend, much = Easing.Smooth(t / 60) * Easing.Smooth((Blows - t) / 160); var way = Vector3.Normalize((Home - canvas.Eye) with { Y = 0 }); var right = Vector3.Cross(way, Vector3.UnitY); const int many = 150; var all = new Instance[many];
        var middle = n.At; for (int i = 0; i < many; i++)
        {
            float pace = (.0045f + .003f * D(i, 1)), k = (D(i, 2) + t * pace) % 1, x = -14 + 44 * k, off = (D(i, 3) - .5f) * 13 + 1.2f * MathF.Sin(k * 9 + i), spin = k * 46 + i; bool goes = D(i, 4) < much; var at = middle + way * x + right * off; at.Y = Ground.Height(at.X, at.Z) + .12f + 2.0f * D(i, 5) * D(i, 5) + .25f * MathF.Abs(MathF.Sin(k * 13 + i * 2));
            float size = goes ? (.8f + .7f * D(i, 6)) * MathF.Min(1, 8 * MathF.Min(k, 1 - k)) : .001f; float shade = .75f + .5f * D(i, 7); all[i] = new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(spin) * Matrix4x4.CreateRotationZ(spin * .7f) * Matrix4x4.CreateTranslation(at), new(shade, shade, shade, 1));
        }
        Leaf.Many(canvas, all, "way");
    }
    /// <summary>"fan:falls" on a road where it falls, "fan:road" where it will, "fan:back" at the pegs with it in the hand, "fan:hangs" when it hangs there.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Length > 1 && words[1] is "back" or "hangs") { w.Facts["fan.sky"] = words[1] == "back" ? "has" : "back"; return (LongWind.Home.On(Peg.X + 1.6f, 0, Peg.Z), 0); }
        w.Facts["hunt.home"] = "none"; w.Facts["hunt.wake"] = "none"; var (road, i) = Isle.Beds.SelectMany(b => Enumerable.Range(1, Math.Max(0, b.Count - 26)).Select(k => (Road: b, At: k))).Where(o => Isle.Places.All(p => Enumerable.Range(0, 5).All(m => Far(p.At, o.Road[o.At + m * 6]) > p.Radius + 30))).MinBy(o => MathF.Abs(Far(o.Road[o.At], Home) - 260)); var go = Flat(road[i + 1] - road[i]); if (words.Length > 1 && words[1] == "road") Of(w).Walked = 60 * 25; else Drops(w, road[i], road[i] + Scale(Unit(go), 7.0f)); return (road[i], Math.Atan2(-go.X, -go.Z));
    }
}
