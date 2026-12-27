using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Hounds;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Exact;

namespace MantisProject.Skies;

/// <summary>
/// When rain falls while the sun shines, people here say that a fox marries. It is true. Under the rainbow a row of foxes goes over the field, each with a lantern on a bent cane, and in the middle a white one with a white hood
/// under a parasol. They walk where one sees them and never close. Whoever goes to them sees all of them stop and look, and then nobody is there.
/// Facts: "wedding" is "seen" once somebody has let them pass, and "startled" while nobody has. "wedding.day" is the last day on which they went. For a picture "sky.bow" puts the rainbow up, and "sky.wedding" sends them, already so many metres along.
/// </summary>
internal sealed class Wedding
{
    private const int Many = 11, Bride = 5, Stares = 70, Melts = 34; private const float Apart = 2.1f, Long = 58, Pace = 1.15f / 60, Size = 2.0f, Shy = 9;
    private static readonly ConditionalWeakTable<ProjectGame, Wedding> Games = [];
    /// <summary>Another game begins or is opened: what this one remembers is not true there.</summary>
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    internal static Wedding Of(ProjectGame w) => Games.GetValue(w, _ => new());

    private sealed class Guest(int n) { public readonly FoxMotion Body = new(n); public FoxSight? Sight; public Vector3 At, Before, Ahead = Vector3.UnitZ, AheadBefore = Vector3.UnitZ; public int Out = -1; }
    private readonly Guest[] _all = [.. Enumerable.Range(0, Many).Select(i => new Guest(i))];
    private Vector3[]? _way; private float _along; private int _stares = -1, _watched, _next;
    /// <summary>Whether they are on their way, and where the bride is.</summary>
    internal bool Goes => _way != null; internal Vector3 Middle => _all[Bride].At;

    internal static void Tick(ProjectGame w)
    {
        var n = Of(w); if (n._way == null) { if (w.Tick < n._next) return; if (Bow.Share(w, w.Hunter.Feet) > 0 && !Show.Still) Ready(); n._next = (int)w.Tick + 90; n.Begin(w); if (n._way == null) return; }
        n.Walk(w);
    }

    private void Begin(ProjectGame w)
    {
        bool called = w.Fact("sky.wedding") != "" && !w.Facts.ContainsKey("wedding.day"); var h = w.Hunter;
        if (!called && (Isle.At(h.Feet) != Region.Rain || w.Fact("wedding.day") is { Length: > 0 } last && Moon.Night(w) - int.Parse(last, System.Globalization.CultureInfo.InvariantCulture) is >= 0 and < 3 || Bow.Share(w, h.Feet) < .5f)) return;
        // First where one looks anyway, then to both sides.
        foreach (float far in (float[])[20, 24, 17, 29]) foreach (float turn in (float[])[0, .3f, -.3f, .6f, -.6f])
        {
            float yaw = (float)h.Yaw + turn; var ahead = new Vector3(-Sin(yaw), 0, -Cos(yaw)); if (Way(h.Eyes, h.Feet + ahead * far, new(ahead.Z, 0, -ahead.X), ahead) is not { } way) continue;
            _way = way; _along = called && float.TryParse(w.Fact("sky.wedding"), System.Globalization.CultureInfo.InvariantCulture, out float on) ? on : 0; _stares = -1; _watched = 0; foreach (var g in _all) g.Out = -1; w.Facts["wedding.day"] = Moon.Night(w).ToString(System.Globalization.CultureInfo.InvariantCulture); return;
        }
    }

    /// <summary>A way over open ground, a point for each metre, if there is one here that can be seen.</summary>
    private static Vector3[]? Way(Vector3 eye, Vector3 middle, Vector3 along, Vector3 away)
    {
        var way = new Vector3[(int)Long + 1]; int hidden = 0; Vector3 at = default;
        for (int i = 0; i <= Long; i++)
        {
            var p = Ground.On(middle + along * (i - Long / 2) + away * (1.6f * Sin(i * .13f))); if (p.Y < Isle.Sea + .5f || Ground.Slope(p.X, p.Z) > .5f) return null;
            // Nothing stands in the way of who walks there.
            if (i > 0) { at = Ground.Walk(at, p - at, .45f); if (Vector2.Distance(new(at.X, at.Z), new(p.X, p.Z)) > .12f) return null; } at = way[i] = p;
            var top = p + new Vector3(0, .9f, 0); for (float s = .15f; s < .95f; s += .1f) { var q = Vector3.Lerp(eye, top, s); if (Ground.Height(q.X, q.Z) > q.Y) { hidden++; break; } }
        }
        return hidden > Long * .3f ? null : way;
    }
    private Vector3 On(float s) { s = Math.Clamp(s, 0, Long - .001f); int i = (int)s; return Ground.On(Vector3.Lerp(_way![i], _way[i + 1], s - i)); }

    private void Walk(ProjectGame w)
    {
        // Who has not come out of the mist when the others stop does not come any more.
        var h = w.Hunter; bool close = false; int left = 0;
        for (int i = 0; i < Many; i++)
        {
            var g = _all[i]; float s = _along - i * Apart; if (g.Out > Melts) continue; if (s < 0) { if (_stares < 0) left++; continue; } left++;
            g.Before = g.At; g.AheadBefore = g.Ahead; g.At = On(s); var on = Flat(On(s + 1) - On(s - 1)); if (on.LengthSquared() > .01f) g.Ahead = Unit(on); if (g.Before == default || Far(g.Before, g.At) > 1) { g.Before = g.At; g.AheadBefore = g.Ahead; }
            if (_stares < 0 && Far(h.Feet, g.At) < Shy) close = true;
            if (g.Out >= 0) g.Out++; else if (s >= Long - 1 || _stares > Stares + i * 3 % 11) g.Out = 0;
            g.Body.Tick(g.At / Size, Atan2(g.Ahead.X, -g.Ahead.Z), _stares >= 0 || s >= Long - 1 ? FoxAct.Stands : FoxAct.Goes, (int)(w.Tick % 1_000_000), _stares >= 0 ? h.Eyes / Size : null, 0);
        }
        if (_stares >= 0) _stares++; else { _along += Pace; if (Vector3.Dot(h.Ahead, Vector3.Normalize(Middle - h.Eyes)) > .75f && _all[Bride].At != default) _watched++; }
        if (close) { _stares = 0; w.Cue("yip", Middle, .5f); }
        if (left > 0) return; if (_stares < 0) { if (_watched > 600) w.Facts["wedding"] = "seen"; } else if (w.Fact("wedding") == "") w.Facts["wedding"] = "startled"; _way = null; foreach (var g in _all) g.At = g.Before = default;
    }

    // ---------------------------------------------------------------- drawing

    private static readonly Vector3 Back = new(0, .40f * Size, -.02f), Tip = new(0, 1.95f, -.62f), Hangs = Tip + new Vector3(0, -.36f, 0);
    /// <summary>A cane tied to the back, bent forward by what hangs from it.</summary>
    private static readonly House Cane = new("wedding-cane", (m, _, _) =>
    {
        m.Tube(Looks.Bamboo, [.. Enumerable.Range(0, 9).Select(k => { float t = k / 8f, r = 1 - t; return r * r * r * Back + 3 * r * r * t * new Vector3(0, 1.75f, .22f) + 3 * r * t * t * new Vector3(0, 2.28f, -.05f) + t * t * t * Tip; })], v => .019f - .008f * v, sides: 5); m.Tube(Looks.Hemp, [Tip, Hangs + new Vector3(0, .16f, 0)], _ => .004f, sides: 3);
        m.Sheet(Looks.Paper, (u, v) => { float a = u * Tau, r = .098f * Size; return new(Cos(a) * r, Back.Y - .10f + .06f * v + .015f * Sin(a * 2), Back.Z + Sin(a) * r * .9f); }, 12, 1, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(.95f, .42f, .50f, 1));
    }, 1.6f);
    /// <summary>The hood of a bride hides her face, and over her goes a parasol the colour of a plum blossom.</summary>
    private static readonly House Dress = new("wedding-bride", (m, _, _) =>
    {
        var head = new Vector3(0, .475f, -.325f) * Size; m.Sheet(Looks.Paper, (u, v) => { float a = (u - .5f) * PI * 1.25f, up = v * PI * .62f; return head + new Vector3(Sin(a) * .115f * (.55f + .45f * Sin(up + .5f)), -.05f + .17f * Sin(up), .05f - Cos(a) * .10f + .13f * v) * Size; }, 12, 8, Vector3.UnitY, (u, v) => new(u * .3f, v * .3f), (_, _) => new(1.5f, 1.48f, 1.55f, 1));
        var top = new Vector3(0, 2.15f, -.25f); m.Tube(Looks.Bamboo, [Back, Vector3.Lerp(Back, top, .5f), top + new Vector3(0, .05f, 0)], _ => .016f, sides: 5);
        const int Ribs = 14; m.Sheet(Looks.Paper, (u, v) => { float a = u * Tau, r = v * .82f * (1 - .035f * Pow(Abs(Sin(u * PI * Ribs)), .6f) * v); return top + new Vector3(Cos(a) * r, -.34f * v * (.55f + .45f * v), Sin(a) * r); }, Ribs * 2, 4, Vector3.UnitY, (u, v) => new(u, v), (u, v) => v is > .55f and < .80f ? new(1.5f, 1.45f, 1.45f, 1) : new(1.0f, .36f, .52f, 1));
    }, 1.8f);
    private static readonly PuffField Mist = new(Many * 7, new PuffStyle { Erosion = .5f, Translucency = .8f, Billows = 1.5f, Strokes = 1 });

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || n._way == null) return; float light = Homestead.Glow(canvas); Mist.Clear();
        for (int i = 0; i < Many; i++)
        {
            var g = n._all[i]; if (g.At == default || g.Out > Melts || _off(canvas, g.At)) continue; var at = canvas.Between(g.Before, g.At); float out_ = g.Out < 0 ? 0 : (g.Out + canvas.Blend) / Melts, came = Math.Clamp((n._along - i * Apart) / .7f, 0, 1);
            if (out_ < .35f)
            {
                (g.Sight ??= new(g.Body, i == Bride ? FoxCoat.White : FoxCoat.Red, Size)).Draw(canvas.Scene, canvas.Eye, canvas.Blend); var ahead = Vector3.Normalize(canvas.Between(g.AheadBefore, g.Ahead)); float step = n._stares < 0 ? Sin((n._along - i * .7f) * Tau / 1.1f) : 0;
                var here = Matrix4x4.CreateRotationZ(.045f * step) * Matrix4x4.CreateRotationY(Atan2(-ahead.X, -ahead.Z)) * Matrix4x4.CreateTranslation(at + new Vector3(0, .012f * Abs(step), 0));
                if (i == Bride) Dress.Draw(canvas, here, moves: true); else { Cane.Draw(canvas, here, moves: true, copy: i); float swing = .10f * Sin(canvas.Time * 2.6f + i * 1.7f); Coast.Shed.Paper.Draw(canvas, Matrix4x4.CreateScale(1.35f) * Matrix4x4.CreateTranslation(0, -.36f, 0) * Matrix4x4.CreateRotationX(swing) * Matrix4x4.CreateTranslation(Tip) * here, RenderPass.Color, light: light * .7f, copy: 900 + i); }
            }
            // Out of a breath of mist, and back into one.
            float soft = g.Out >= 0 ? out_ : 1 - came; if (g.Out >= 0 ? out_ < 1 : came < 1) for (int k = 0; k < 7; k++) { float d = Maker.Dice(i * 7 + k, 31), a = k * 2.4f; Mist.Add(new Puff(at + new Vector3(Cos(a), 0, Sin(a)) * (.12f + .5f * soft * d) + new Vector3(0, .15f + .17f * k * (.5f + .5f * soft), 0), .16f + .30f * soft, new(.92f, .90f, .98f), .55f * Min(1, 5 * soft) * (g.Out >= 0 ? 1 - soft : soft), d, 0, .3f + .6f * soft, canvas.Time, .3f)); }
        }
        if (Mist.Count > 0) Mist.Draw(canvas.Scene);
    }
    private static bool _off(Canvas canvas, Vector3 at) => !canvas.Sees(at, 2.2f, 110);
    /// <summary>Whether everything is made. It is made beside the game.</summary>
    internal static bool Ready() { bool red = FoxSight.Ready(FoxCoat.Red), white = FoxSight.Ready(FoxCoat.White); return red && white && !Cane.Ahead() && !Dress.Ahead(); }
}
