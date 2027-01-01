using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// What one sees of the goal while one plays: the line at the top of the picture, a mark on the way ahead with the metres that are left, and small drops of vermilion that lead along the road to it.
/// What the goal is stands in <see cref="Goals"/>. Nothing here changes the game.
/// </summary>
internal sealed class GoalMark(ProjectGame game, Scene scene, Ink ink)
{
    private Goal? _goal; private float _shown, _line, _x = float.NaN, _y; private readonly HashSet<string> _told = []; private float _hint; private string _hints = ""; private string _next = ""; private long _nextAt;
    /// <summary>In a fight the line above already says which key helps. Then nobody says it again below, and while a blow comes nobody says another one there.</summary>
    internal static bool Has(ProjectGame w, string text)
    {
        if (!Goals.Shown || w.Rival is not { Hostile: true } foe || Goals.Current(w) is not { } goal) return false; if (foe.Soon >= 0 && goal.Do.StartsWith('[') && text.Contains('[')) return true;
        for (int i = text.IndexOf('['); i >= 0; i = text.IndexOf('[', i + 1)) { int end = text.IndexOf(']', i); if (end < 0) return false; if (goal.Do.Contains(text[i..(end + 1)])) return true; }
        return false;
    }
    /// <summary>The mark goes ahead of one on the road by so many metres, and stops at the goal.</summary>
    internal const float Leads = 38;

    /// <summary>Who has to watch something already sees it. A mark would stand in front of it, and would call them there.</summary>
    private bool Watches(Vector3 at) => _goal!.Do.StartsWith("Stay until") && Dot(game.Hunter.Sight, Unit(at - game.Hunter.Eyes)) > .8f;
    private static bool Rests(Goal g) => g.Do.StartsWith("Stay") || g.Do.StartsWith("Listen");

    /// <summary>What is true for less than half a second is never written: nobody can read it, and it takes away the line that was there. What is asked at once comes at once.</summary>
    private bool Stays(Goal goal)
    {
        if (_goal == null || goal.Do == _goal.Do) { _next = ""; return true; }
        if (goal.Do != _next || game.Tick < _nextAt) (_next, _nextAt) = (goal.Do, game.Tick); return game.Tick - _nextAt >= 24 || game.MayStab || game.Hunter.Act == Act.Held;
    }

    public void Draw(float w, float l, float pass, float time)
    {
        var goal = Goals.Shown ? Goals.Current(game) : null; bool quiet = goal == null || Great.Promise.Quiet(game) || game.Choosing || game.Reading || Words.Covered(game) > .4f; if (goal != null) { if (!Stays(goal)) goal = _goal!; if (goal.Id != _goal?.Id || goal.Do != _goal.Do) { if (goal.Id != _goal?.Id) _x = float.NaN; _line = MathF.Min(_line, .0f); } _goal = goal; }
        _shown = Math.Clamp(_shown + (quiet ? -5 : 2.5f) * pass, 0, 1); _line = Math.Clamp(_line + pass * 3, 0, 1); if (_shown <= 0 || _goal == null) return;
        Says(w, pass); if (_goal.At is { } at && !Watches(at)) { Way(w, l, pass, time); Mark(w, l, at, pass, time); }
    }

    /// <summary>The line. Under it stands how one does it: the first time, and again after a minute in which nothing has gone on.</summary>
    private void Says(float w, float pass)
    {
        float axis = ink.Axis; ink.Axis = w / 2; var g = _goal!; string line = Line(g); float strong = _shown * (.80f + .20f * Math.Clamp(1 - (Goals.Age(game) - 600) / 120f, 0, 1));
        float foot = 27, wide = MathF.Min(420, Ink.Lay(line, 10.5f).Width); ink.Pool(w / 2, foot, wide * .72f, 40, .80f * strong); float top = ink.Middle(line, foot, 10.5f, Ink.Paper with { W = strong * _line }, 420); if (top < 11) foot += 11 - top;
        ink.Stroke(w / 2 - 17, foot + 2.2f, 34, 3.2f, _line, Ink.Vermilion with { W = strong });
        var (before, since) = Goals.Earlier(game); string hint = before != "" && since < 60 * 11 ? before : Hint(g);
        if (hint != "") _hints = hint; _hint = Math.Clamp(_hint + (hint != "" && hint == _hints ? 2 : -2) * pass, 0, 1); if (_hint > 0 && _hints != "") { var rows = hint.Length > 0 ? hint : _hints; ink.Pool(w / 2, foot + 20, MathF.Min(420, Ink.Lay(rows, 8.6f).Width) * .72f, 26, .62f * _hint * _shown); ink.Middle(rows, foot + 20 + (Ink.Lay(rows, 8.6f).Width > 420 ? 12 : 0), 8.6f, Ink.Paper with { W = .95f * _hint * _shown }, 420); }
        // The mark keeps below what stands here, as far as it reaches to both sides.
        float laid = Ink.Lay(_hints, 8.6f).Width; bool reads = _hint > 0 && _hints != ""; _under = reads ? foot + (laid > 420 ? 46 : 34) : foot + 17; _wide = MathF.Max(wide, reads ? MathF.Min(420, laid) : 0) / 2 + 16;
        ink.Axis = axis;
    }
    private float _under, _wide;
    /// <summary>The key stands there only where it does something. Until then there are only the words.</summary>
    private string Line(Goal g) => g.At != null && Goals.Left(game) > 4.5f && (g.Do.StartsWith("[look]") || g.Do.StartsWith("[fire]") || g.Do.StartsWith("[rope]")) ? g.Do[(g.Do.IndexOf(']') + 2)..] : g.Do;
    private string Hint(Goal g)
    {
        // From here on nobody says in what order.
        if (g.Id.StartsWith("open.") && (game.Running == null || Goals.Beside(game.Running)) && game.Fact("work.seen") == "" && !_told.Contains("free")) { if (Goals.Age(game) > 60 * 30) _told.Add("free"); return "You are free now. [scroll] shows every contract, and you choose"; }
        // Each way of doing something is told when it is needed for the first time, and then only to somebody who does not get on.
        float left = Goals.Left(game); string kind = game.Rival is { Hostile: true } ? "" : g.At != null && left > 60 ? "road" : g.Do.StartsWith("[scroll]") ? "scroll" : g.Do.StartsWith("[look]") && (left < 8 || g.Id == "sixty.paper") ? "hand" : "";
        bool first = kind != "" && !_told.Contains(kind); if (first && Goals.Age(game) > 60 * 14) _told.Add(kind); bool stands = Goals.Stands(game) > 60 * 60; if (!first && !stands) return ""; if (stands && g.Plain != "") return g.Plain;
        // The very first step of all, for somebody who does not know yet how one walks.
        if (first && g.Id == "sixty.paper") return "[move] Walk to the dog. Look at the paper and press [look]";
        return kind switch
        {
            "road" when !first && Hounds.Onward.Goal(game) != null => "Whistle [dog], and your dog runs ahead on the way",
            "road" => "Follow the red drops along the road. [move] Walk ~ [run] Run ~ [scroll] Map", "scroll" => "[scroll] opens and shuts the scroll. [look] writes a name",
            "hand" => "Stand close to the mark, look at it and press [look]", _ when stands && Rests(g) => "You are in the right place. It goes on by itself", _ => stands && g.At != null ? "Go to the red mark. It stands exactly where this can be done" : ""
        };
    }

    // ---------------------------------------------------------------- in the world

    private (float X, float Y, float Far, bool Front) On(Vector3 p, float w, float l)
    {
        var c = Vector4.Transform(new Vector4(p, 1), scene.ViewProjection); float d = MathF.Max(.001f, MathF.Abs(c.W)); return ((c.X / d + 1) / 2 * w, (1 - c.Y / d) / 2 * l, c.W, c.W > .05f);
    }

    /// <summary>How clearly each drop is seen, from the nearest on: those behind a wall fade away. The wall of a house hides them, a fence and a stone do not.</summary>
    private readonly float[] _clear = new float[10]; private float _run;
    private void Way(float w, float l, float pass, float time)
    {
        float left = Goals.Left(game); if (game.Rival is { Hostile: true } || left < 14) return; const float Apart = 4.5f; float run = time * .55f % 1 * Apart; if (run < _run) { Array.Copy(_clear, 0, _clear, 1, _clear.Length - 1); _clear[0] = 0; } _run = run; int i = -1;
        for (float s = 5 + run; s < Math.Min(left - 3, Leads - 2); s += Apart)
        {
            i++;
            if (Goals.Ahead(game, s) is not { } p) return; var (x, y, far, front) = On(p + new Vector3(0, .12f, 0), w, l); _clear[i] = Math.Clamp(_clear[i] + (Ground.Walled(game.Hunter.Eyes, p + new Vector3(0, .12f, 0)) ? -5 : 5) * pass, 0, 1); if (_clear[i] <= 0 || !front || x < -10 || x > w + 10 || y > l + 10) continue;
            float size = Math.Clamp(56 / far, 1.8f, 7.5f), strong = _shown * .85f * _clear[i] * Math.Clamp((s - 5) / 3, 0, 1) * Math.Clamp((Leads - 1 - s) / 8, .25f, 1);
            ink.Hud.Image(new(x - size * 1.5f, y - size * .75f, size * 3, size * 1.5f), Strokes.Soft, tint: new(.02f, 0, 0, .35f * strong)); ink.Hud.Image(new(x - size * 1.3f, y - size * .65f, size * 2.6f, size * 1.3f), Strokes.Dot, tint: Ink.Paper with { W = .8f * strong }); ink.Hud.Image(new(x - size, y - size * .5f, size * 2, size), Strokes.Dot, tint: Ink.Vermilion with { W = strong });
        }
    }

    private void Mark(float w, float l, Vector3 at, float pass, float time)
    {
        float left = Goals.Left(game); bool here = left <= Leads + 4; bool foe = game.Rival is { Hostile: true }; if (Folk.Needed.Hangs && left < 12 && game.Rival == null) return; // There the sign over the head takes over.
        var p = here && Goals.Turn(game) is { } corner ? corner + new Vector3(0, .5f, 0) : here ? at + new Vector3(0, .30f, 0) : (Goals.Ahead(game, Leads) ?? at) + new Vector3(0, 2.1f, 0); var (x, y, far, front) = On(p, w, l); const float Edge = 26; float top = MathF.Abs(x - w / 2) < _wide ? MathF.Max(44, _under) : 44;
        bool out_ = !front || x < Edge || x > w - Edge || y < top || y > l - 50; float side = 0; if (foe && !out_ && far < 16 && Goals.Current(game)?.Id != "ape.above") return; // Whoever sees what they fight needs no mark on its face. It only shows where it has gone.
        if (out_)
        {
            // Behind one, or beside the picture: it waits at the edge on the side to which one turns.
            var way = Flat(p - game.Hunter.Eyes); float turn = Dot(Unit(way), Right(game.Hunter.Ahead)); if (!front || x < Edge || x > w - Edge) { side = turn < 0 ? -1 : 1; x = side < 0 ? Edge : w - Edge; y = l * .46f; } else y = Math.Clamp(y, top, l - 50);
        }
        // It glides, so that nothing jumps when the road bends or the goal walks. At the turn of a head it stays with the world.
        if (float.IsNaN(_x) || side == 0) (_x, _y) = (x, y); else { _x += (x - _x) * MathF.Min(1, pass * 12); _y += (y - _y) * MathF.Min(1, pass * 12); }
        float beat = 1 + .06f * MathF.Sin(time * 3.2f), size = (here ? 8 : 7) * beat, strong = _shown * (here && left < 2.2f ? .55f : 1); var hud = ink.Hud;
        float rim = size * 1.22f, core = size * .36f;
        // A red seal with a rim of paper: it stands out before red leaves, before snow and before the night.
        ink.Pool(_x, _y + 6, 32, 26, .55f * strong); hud.Image(new(_x - rim, _y - rim, rim * 2, rim * 2), Strokes.Dot, tint: Ink.Paper with { W = strong }); hud.Image(new(_x - size, _y - size, size * 2, size * 2), Strokes.Dot, tint: Ink.Vermilion with { W = strong }); hud.Image(new(_x - core, _y - core, core * 2, core * 2), Strokes.Dot, tint: Ink.Paper with { W = strong });
        if (side != 0) for (int i = 0; i < 3; i++) { float r = 2.6f - .6f * i; hud.Image(new(_x + side * (rim + 3.5f + i * 4.2f) - r, _y - r, r * 2, r * 2), Strokes.Dot, tint: Ink.Paper with { W = strong * (.95f - .2f * i) }); }
        if (left < 3) return; string said = left < 1000 ? $"{MathF.Max(1, MathF.Round(left > 60 ? left / 5 : left) * (left > 60 ? 5 : 1)):0} m" : $"{left / 1000:0.0} km"; var text = Ink.Lay(said, 8.2f); ink.Say(text, _x - text.Width / 2, _y + rim + 1.5f, Ink.Paper with { W = strong });
    }
}
