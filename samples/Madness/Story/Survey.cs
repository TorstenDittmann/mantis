using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The map that Dyer draws of the way through the dead city. Nobody prepared it: it holds the walls that this player could see from where he walked, and
/// the way he took. Only the way is kept, as one fact such as "way.9:0/0/0;-12/0/30" in half metres, and the walls are looked for again when somebody opens the page.
/// So it is as good as the player was thorough, and it knows nothing about a door that he never went through.
/// </summary>
internal sealed class Survey
{
    /// <summary>The chapters in which Dyer has a pencil in his hand and time to use it.</summary>
    public static bool Drawn(int chapter) => chapter is 8 or 9 or 10 or 12;
    /// <summary>Metres between two points of the way, how far a wall may be, and how many ways to look from each point.</summary>
    private const float Step = 3, Reach = 26; private const int Rays = 60, Most = 420;
    private readonly List<Vector3> _way = []; private string? _fact; private int _chapter;

    /// <summary>What Dyer writes beside the places where a beat begins.</summary>
    private static readonly Dictionary<string, string> Names = new()
    {
        ["city:landing"] = "The plane.", ["city:down"] = "Rope here.", ["city:roofs"] = "Over the roofs.", ["city:alleys"] = "No daylight here.", ["city:square"] = "The square.", ["city:arch"] = "The way in.",
        ["walls:coming"] = "How they came.", ["walls:rebellion"] = "The slaves rose.", ["walls:wars"] = "What they lost.", ["walls:school"] = "The school.", ["petrol:smell"] = "Petrol, from here on.", ["petrol:room"] = "Our tins.", ["petrol:tower"] = "The tower.", ["petrol:keepers"] = "Three sledges.",
        ["birds:bird"] = "The bird.", ["birds:vault"] = "Somebody sweeps here.", ["birds:tunnel"] = "Down.", ["birds:near"] = "I will not draw this.",
    };
    private readonly Dictionary<(int, int, int), (Vector3 At, Vector3 Normal, int Count)> _walls = []; private int _looked;
    private const float Cell = .5f;

    // One look from the way at the walls around it. A cave has very many triangles, so this goes on a little in every tick.
    private void Look(Level level)
    {
        var at = _way[_looked / Rays]; var eye = at + new Vector3(0, 1.5f, 0); var (sin, cos) = SinCos(_looked++ % Rays * Tau / Rays); if (!level.Rigid.CastRay(eye, eye + new Vector3(sin, 0, cos) * Reach, out var hit) || Abs(hit.Normal.Y) > .5f) return;
        var key = ((int)Floor(hit.Point.X / Cell), (int)Floor(at.Y / 4), (int)Floor(hit.Point.Z / Cell)); if (!_walls.TryGetValue(key, out var old)) old = default; _walls[key] = (old.At + hit.Point, old.Normal + hit.Normal, old.Count + 1);
    }

    /// <summary>Remember where the hero walks.</summary>
    public void Tick(World world)
    {
        if (!Drawn(world.Chapter.Number) || world.Role is not Walk) return; string start = $"way.{world.Chapter.Number}:";
        // After a fall, and on another day, the way ends where the save says.
        if (_fact == null || _chapter != world.Chapter.Number || !world.Facts.Contains(_fact)) { _chapter = world.Chapter.Number; _fact = world.Facts.FirstOrDefault(f => f.StartsWith(start, StringComparison.Ordinal)); world.Facts.RemoveWhere(f => f.StartsWith("way.", StringComparison.Ordinal) && f != _fact); _way.Clear(); _walls.Clear(); _looked = 0; if (_fact != null) _way.AddRange(Read(_fact)); }
        for (int k = 0; k < 3 && _looked < _way.Count * Rays; k++) Look(world.Level);
        var feet = world.Hero.Feet; if (!world.Hero.Grounded || _way.Count >= Most || _way.Count > 0 && Vector3.Distance(_way[^1], feet) < Step) return;
        // Whoever goes back and forth in a room does not draw it again each time.
        foreach (var at in _way) if (Vector3.Distance(at, feet) < Step * .7f) return;
        var point = new Vector3(Round(feet.X * 2), Round(feet.Y * 2), Round(feet.Z * 2)); _way.Add(point / 2); if (_fact != null) world.Facts.Remove(_fact); _fact = (_fact == null ? start : _fact + ";") + FormattableString.Invariant($"{point.X:0}/{point.Y:0}/{point.Z:0}"); world.Facts.Add(_fact);
    }
    private static IEnumerable<Vector3> Read(string fact) => fact[(fact.IndexOf(':') + 1)..].Split(';').Select(p => p.Split('/')).Where(p => p.Length == 3).Select(p => new Vector3(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2])) / 2);

    /// <summary>There is something to show.</summary>
    public bool Any(World world) => Drawn(world.Chapter.Number) && world.Role is Walk && world.Chapter.Number == _chapter && _way.Count > 3;

    /// <summary>Look at the walls again and draw them. What belongs to another floor is fainter.</summary>
    public Action<Sheet> Draw(World world)
    {
        while (_looked < _way.Count * Rays) Look(world.Level); var here = world.Hero.Feet; float yaw = (float)world.Hero.Yaw; string caption = world.Chapter.Caption; bool upright = true;
        // Only what hangs together with this place: a rope or a leap in the story may lie between two parts of the way.
        var known = new List<Vector3>(_way); var way = new List<Vector3>(); var open = new Queue<Vector3>(); open.Enqueue(here); while (open.TryDequeue(out var from)) for (int i = known.Count - 1; i >= 0; i--) if (Vector3.Distance(from, known[i]) < 16) { way.Add(known[i]); open.Enqueue(known[i]); known.RemoveAt(i); }
        way.Sort((a, b) => _way.IndexOf(a) - _way.IndexOf(b)); bool Near(Vector3 p) { foreach (var at in way) if (Vector3.DistanceSquared(at, p) < Reach * Reach) return true; return false; }
        var strokes = _walls.Values.Where(w => w.Normal.LengthSquared() > .01f && Near(w.At / w.Count)).Select(w => (At: w.At / w.Count, Along: Vector3.Normalize(Vector3.Cross(w.Normal, Vector3.UnitY)), w.Count)).ToArray();
        var notes = new List<(Vector3 At, string Text)>(); foreach (var beat in world.Chapter.Beats) { if (Names.TryGetValue($"{world.Chapter.Name}:{beat.Name}", out var text) && way.Any(p => Vector3.Distance(p, beat.Feet) < 7)) notes.Add((beat.Feet, text)); if (beat == world.Beat) break; }
        // The paper is taller than wide, so a long way lies along it.
        Vector2 Turned(Vector3 p) => upright ? new(p.X, p.Z) : new(-p.Z, p.X);
        float Fit(out Vector2 low, out Vector2 high) { low = new(float.MaxValue); high = new(float.MinValue); foreach (var p in way.Append(here)) { low = Vector2.Min(low, Turned(p) - new Vector2(7)); high = Vector2.Max(high, Turned(p) + new Vector2(7)); } var size = high - low; return Min(14, Min(960 / size.X, 1280 / size.Y)); }
        float tall = Fit(out var lo, out var hi); upright = false; float across = Fit(out var lo2, out var hi2); upright = tall >= across * .9f; float scale = upright ? tall : across; var middle = upright ? (lo + hi) / 2 : (lo2 + hi2) / 2; bool stands = upright;
        Vector2 On(Vector3 p) => new Vector2(600, 890) + ((stands ? new Vector2(p.X, p.Z) : new Vector2(-p.Z, p.X)) - middle) * scale;
        bool In(Vector2 p) => p.X is > 90 and < 1110 && p.Y is > 235 and < 1545;
        return sheet =>
        {
            Pages.Head(sheet, true); sheet.Write(caption, Pages.Hand, 100, 150, 34, 1010, strong: .8f, pace: 0, align: TextAlign.Right);
            foreach (var (at, along, count) in strokes)
            {
                Vector2 a = On(at - along * Cell * .75f), b = On(at + along * Cell * .75f); if (!In(a) || !In(b)) continue; bool same = Abs(at.Y - 1.5f - here.Y) < 3.5f; sheet.Line([a, b], same ? 5 : 3, strong: (same ? .8f : .45f) * Min(1, .5f + count * .2f), pace: 0, shake: 3);
            }
            for (int i = 1; i < way.Count; i++)
            {
                if (Vector3.Distance(way[i - 1], way[i]) > Step * 2.5f) continue; Vector2 a = On(way[i - 1]), b = On(way[i]); if (In(a) && In(b)) sheet.Line([Vector2.Lerp(a, b, .2f), Vector2.Lerp(a, b, .75f)], 3.5f, strong: Abs(way[i].Y - here.Y) < 3.5f ? .6f : .4f, pace: 0, shake: 2);
            }
            // A note stands to the right of the walls where there is room, otherwise to the left.
            float under = 0; foreach (var (at, text) in notes.OrderBy(n => On(n.At).Y))
            {
                var spot = On(at); if (!In(spot)) continue; float y = Max(spot.Y - 34, under), right = spot.X, left = spot.X; foreach (var (wall, _, _) in strokes) { var p = On(wall); if (Abs(p.Y - y - 30) < 38 && In(p)) { right = Max(right, p.X); left = Min(left, p.X); } }
                float length = Sheet.Width(text, Pages.Hand, 46) + 4, free = 1125 - right - 30; bool beside = free > length || free > left - 110; float room = Min(length, beside ? free : left - 110);
                under = sheet.Write(text, Pages.Hand, beside ? right + 30 : left - 30 - room, y, 46, Max(room, 150), strong: .95f, pace: 0, line: 1.05f, slope: -.02f) + 6;
            }
            // Here, and which way we look.
            var me = On(here); var ahead = Vector2.Normalize(On(here + new Vector3(Sin(yaw), 0, -Cos(yaw))) - me); var side = new Vector2(-ahead.Y, ahead.X); if (In(me)) sheet.Line([me - ahead * 16 + side * 15, me + ahead * 24, me - ahead * 16 - side * 15], 8, strong: 1.2f, pace: 0, shake: 1);
            var north = stands ? -Vector2.UnitY : Vector2.UnitX; var foot = new Vector2(1020, 1610) - north * 50; var tip = foot + north * 100; var wing = new Vector2(-north.Y, north.X) * 14; sheet.Line([foot, tip], 4, pace: 0); sheet.Line([tip - north * 26 + wing, tip, tip - north * 26 - wing], 4, pace: 0); var letter = tip + north * 32; sheet.Write("N", Pages.Hand, letter.X - 14, letter.Y - 30, 44, 100, pace: 0);
            float paces = scale > 8 ? 10 : scale > 4 ? 20 : scale > 1.6f ? 50 : 100; float wide = paces * .75f * scale; sheet.Line([new(480, 1600), new(480, 1620), new(480 + wide, 1618), new(480 + wide, 1598)], 4, pace: 0); sheet.Write($"{paces:0} paces", Pages.Hand, 480, 1628, 42, 400, pace: 0);
        };
    }
}
