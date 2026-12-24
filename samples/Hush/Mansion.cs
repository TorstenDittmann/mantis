using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The joinery and the plaster of the house, built from the same plan that stops the feet, the light and the sound.</summary>
internal static class Mansion
{
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static readonly Vector3 White = Joiner.Tone(0xb8ae98), Gilt = Joiner.Tone(0xc9a45a), Black = Joiner.Tone(0x3a3835), Stone = Joiner.Tone(0xc8c0b2);
    private const float Reveal = Wall.Thick / 2;

    public static void Build(Joiner m)
    {
        foreach (var wall in House.Walls)
        {
            if (wall.Low != Zone.Outside) Face(m, wall, wall.Low, -1);
            else Outer(m, wall, -1);
            if (wall.High != Zone.Outside) Face(m, wall, wall.High, 1);
            else Outer(m, wall, 1);
            foreach (var hole in wall.Holes) Opening(m, wall, hole);
        }
        Levels(m);
        Stairs(m);
        Tables(m);
        foreach (var hearth in Furnishing.Hearths) Hearth(m, hearth.At, hearth.Out, hearth.Zone, hearth.Lit);
        Books(m);
        Garden(m);
    }

    // ---- Walls

    /// <summary>A frame on one side of a wall: X along it, Y up from a height, Z out of it.</summary>
    private static Matrix4x4 Side(Wall wall, int side, float height, float off = Reveal)
    {
        var (along, way) = wall.AlongZ ? (Z, X * side) : (X, Z * side);
        var at = wall.Point(0, height, off * side);
        return new(along.X, along.Y, along.Z, 0, 0, 1, 0, 0, way.X, way.Y, way.Z, 0, at.X, at.Y, at.Z, 1);
    }

    private static void Put(Joiner m, Stuff stuff, in Matrix4x4 frame, Vector3 min, Vector3 max, Vector3 color, float bevel = 0) =>
        m.Block(stuff, CreateTranslation((min + max) / 2) * frame, max - min, color, bevel);

    /// <summary>A profile of points (out, up) that runs along a line of a frame.</summary>
    private static void Run(Joiner m, Stuff stuff, in Matrix4x4 frame, float from, float to, float up, Vector3 color, params ReadOnlySpan<(float Out, float Up)> profile)
    {
        float slope = frame.M12, length = 0;
        for (int i = 1; i < profile.Length; i++)
        {
            var (a, b) = (profile[i - 1], profile[i]);
            float wide = new Vector2(b.Out - a.Out, b.Up - a.Up).Length();
            var n = Vector3.Normalize(Vector3.TransformNormal(new(0, a.Out - b.Out, b.Up - a.Up), frame));
            Vertex At(in Matrix4x4 f, float x, (float Out, float Up) p, float v, float edge) => new(Vector3.Transform(new(x, up + p.Up, p.Out), f), n, new(color, edge), new(v + up, x * 1.001f + .01f));
            // A narrow face is an edge that hands and brooms wear.
            float worn = wide < .02f ? 1 : .3f;
            m.Quad(stuff, At(frame, from, a, length, worn), At(frame, to, a, length, worn), At(frame, to, b, length + wide, worn), At(frame, from, b, length + wide, worn));
            length += wide;
        }
    }

    private static (float From, float To) Clip(float from, float to, float low, float high) => (MathF.Max(from, low), MathF.Min(to, high));

    private static void Face(Joiner m, Wall wall, Zone zone, int side)
    {
        m.Zone = zone;
        var style = Style.Of(zone);
        var frame = Side(wall, side, 0);
        float floor = wall.Bottom, top = zone == Zone.Hall ? wall.Top : floor + House.Ceiling - (floor > 0 ? .5f : 0);
        var ground = Joiner.Tone(style.Ground);
        var way = Vector3.TransformNormal(Z, frame);
        float storey = zone == Zone.Hall ? 0 : floor;
        // The rooms end where the walls across them begin.
        float end0 = wall.From + (wall.AlongZ && wall.From > House.North + .1f ? 0 : 0), end1 = wall.To;
        foreach (var part in wall.Parts())
        {
            float bottom = MathF.Max(part.Bottom, floor), high = MathF.Min(part.Top, top);
            if (high <= bottom) continue;
            Vertex At(float x, float y) => new(Vector3.Transform(new(x, y, 0), frame), way, new(ground, .3f), new(x, storey - y - .0001f));
            m.Quad(Stuff.Paper, At(part.From, bottom), At(part.To, bottom), At(part.To, high), At(part.From, high));
        }
        if (zone == Zone.Kitchen && floor > 1 || zone == Zone.Kitchen && wall.Line == House.East && floor > 1) return;

        var wood = Joiner.Tone(style.Wood);
        // The spans between the holes that reach the floor.
        var gaps = wall.Holes.Where(h => h.Bottom <= floor + .01f).OrderBy(h => h.At).ToArray();
        float from = end0;
        for (int i = 0; i <= gaps.Length; i++)
        {
            float to = i < gaps.Length ? gaps[i].From - .13f : end1;
            if (zone == Zone.Hall && floor > 1 && wall.AlongZ)
            {
                // Beside the flights the panels climb with the steps, and on the landing they stand on it.
                if (from < House.StairTop)
                {
                    Panels(m, Side(wall, side, House.Landing), from, House.StairTop, style, wood, []);
                    var climb = Side(wall, side, House.Upper);
                    climb.M12 = (House.Upper - House.Landing) / -House.StairTop;
                    Panels(m, climb, House.StairTop, 0, style, wood, []);
                    from = 0;
                }
                Panels(m, Side(wall, side, floor), from, to, style, wood, wall.Holes);
            }
            else if (zone == Zone.Hall && wall.Line == House.North) Panels(m, Side(wall, side, House.Landing), from, to, style, wood, []);
            else if (zone == Zone.Hall && !wall.AlongZ && floor < 1)
            {
                Panels(m, Side(wall, side, floor), from, to, style, wood, wall.Holes);
                if (i == 0) Panels(m, Side(wall, side, House.Upper), end0, end1, style, wood, []);
            }
            else Panels(m, Side(wall, side, floor), from, to, style, wood, wall.Holes);
            if (i < gaps.Length) from = gaps[i].To + .13f;
        }
        // Plaster cornice and the wooden picture rail.
        foreach (float ceiling in zone == Zone.Hall ? wall.AlongZ ? floor > 1 ? [House.Roof] : [House.Ceiling] : [House.Roof] : (float[])[top])
        {
            float a = end0, b = end1;
            if (zone == Zone.Hall && wall.AlongZ && ceiling < 5) a = 0;
            Run(m, Stuff.Plaster, frame, a, b, ceiling, White, (.0f, -.24f), (.022f, -.235f), (.022f, -.2f), (.04f, -.19f), (.055f, -.15f), (.09f, -.115f), (.135f, -.095f), (.15f, -.06f), (.15f, -.035f), (.175f, -.03f), (.175f, 0));
            if (style.Paper != null && zone != Zone.Hall) Run(m, Stuff.Walnut, frame, a, b, ceiling - .52f, wood, (0, -.03f), (.02f, -.026f), (.03f, -.006f), (.022f, .012f), (0, .016f));
        }
    }

    /// <summary>Raised panels between a plinth and a rail with a cap.</summary>
    private static void Panels(Joiner m, in Matrix4x4 frame, float from, float to, Style style, Vector3 wood, ReadOnlySpan<Hole> holes)
    {
        if (to - from < .05f || style.Paper == null) return;
        Run(m, Stuff.Walnut, frame, from, to, 0, wood * .8f, (.05f, 0), (.05f, .13f), (.042f, .15f), (.028f, .162f), (.02f, .185f), (0, .19f));
        float high = style.Panels;
        if (high < .5f) return;
        // Panels below a window end at its sill.
        foreach (var hole in holes)
        {
            if (!hole.Window) continue;
            float left = MathF.Max(from, hole.From - .16f), right = MathF.Min(to, hole.To + .16f);
            if (right - left < .3f || right <= from) continue;
            Fields(m, frame, from, left, high, wood);
            Fields(m, frame, left, right, MathF.Min(high, .62f), wood);
            from = right;
        }
        Fields(m, frame, from, to, high, wood);
    }

    private static void Fields(Joiner m, in Matrix4x4 frame, float from, float to, float high, Vector3 wood)
    {
        if (to - from < .08f) return;
        Put(m, Stuff.Walnut, frame, new(from, .15f, 0), new(to, high - .02f, .014f), wood * .82f);
        Put(m, Stuff.Walnut, frame, new(from, high - .13f, 0), new(to, high - .02f, .034f), wood, .004f);
        Put(m, Stuff.Walnut, frame, new(from, .16f, 0), new(to, .27f, .034f), wood * .95f, .004f);
        Run(m, Stuff.Walnut, frame, from, to, high, wood * 1.06f, (.034f, -.045f), (.05f, -.035f), (.062f, -.015f), (.07f, -.012f), (.07f, .008f), (.06f, .014f), (0, .016f));
        int n = Math.Max(1, (int)Round((to - from) / .62f));
        float wide = (to - from) / n;
        for (int i = 0; i <= n; i++)
        {
            float x = from + wide * i, a = i == 0 ? x : x - .05f, b = i == n ? x : x + .05f;
            Put(m, Stuff.Walnut, frame, new(a, .27f, 0), new(b, high - .13f, .034f), wood * m.Range(.9f, 1.02f), .004f);
            if (i == n || wide < .2f) continue;
            float l = x + .05f + .022f, r = x + wide - .05f - .022f, low = .27f + .022f, up = high - .13f - .022f;
            if (r - l > .05f && up - low > .05f) Put(m, Stuff.Walnut, frame, new(l, low, -.02f), new(r, up, .036f), wood * m.Range(.8f, 1.05f), .02f);
        }
    }

    /// <summary>Rendered brick, seen from the windows and at the very end.</summary>
    private static void Outer(Joiner m, Wall wall, int side)
    {
        m.Zone = Zone.Outside;
        var frame = Side(wall, side, 0);
        var way = Vector3.TransformNormal(Z, frame);
        foreach (var part in wall.Parts())
        {
            Vertex At(float x, float y) => new(Vector3.Transform(new(x, y, 0), frame), way, new(Joiner.Tone(0x8a8478), .3f), new(x, -y - .3f));
            float low = part.Bottom <= 0 ? -.3f : part.Bottom;
            m.Quad(Stuff.Paper, At(part.From - .15f, low), At(part.To + .15f, low), At(part.To + .15f, part.Top), At(part.From - .15f, part.Top));
        }
    }

    // ---- Doors and windows

    private static void Opening(Joiner m, Wall wall, Hole hole)
    {
        foreach (int side in (int[])[-1, 1])
        {
            var zone = side < 0 ? wall.Low : wall.High;
            m.Zone = zone;
            var style = Style.Of(zone);
            var wood = Joiner.Tone(zone == Zone.Outside ? 0xb0aca0 : style.Wood) * .95f;
            var stuff = zone == Zone.Outside ? Stuff.Marble : Stuff.Walnut;
            var frame = Side(wall, side, 0);
            const float wide = .13f;
            float low = hole.Bottom, top = hole.Top;
            // The lining of the wall's thickness.
            foreach (var (x, way) in ((float, float)[])[(hole.From, 1), (hole.To, -1)])
                Put(m, stuff, frame, new(MathF.Min(x, x + .03f * way), low, -Reveal), new(MathF.Max(x, x + .03f * way), top, .002f), wood * .85f);
            Put(m, stuff, frame, new(hole.From, top - .03f, -Reveal), new(hole.To, top, .002f), wood * .85f);
            foreach (var (a, b) in ((float, float)[])[(hole.From - wide, hole.From + .012f), (hole.To - .012f, hole.To + wide)])
            {
                Put(m, stuff, frame, new(a, low, 0), new(b, top + .012f, .035f), wood, .006f);
                Put(m, stuff, frame, new(a + .03f, low, 0), new(b - .045f, top, .05f), wood * 1.04f, .008f);
                if (!hole.Window) Put(m, stuff, frame, new(a - .012f, low, 0), new(b + .004f, low + .22f, .06f), wood * .9f, .008f);
            }
            Put(m, stuff, frame, new(hole.From - wide, top - .012f, 0), new(hole.To + wide, top + wide, .035f), wood, .006f);
            Put(m, stuff, frame, new(hole.From - wide, top + .03f, 0), new(hole.To + wide, top + wide - .03f, .05f), wood * 1.04f, .008f);
            Run(m, stuff, frame, hole.From - wide - .05f, hole.To + wide + .05f, top + wide, wood * 1.08f, (0, 0), (.055f, .005f), (.075f, .035f), (.1f, .045f), (.1f, .068f), (0, .075f));
            if (!hole.Window) continue;
            // A deep sill.
            Put(m, zone == Zone.Outside ? Stuff.Marble : Stuff.Walnut, frame, new(hole.From - wide - .03f, low - .045f, -Reveal), new(hole.To + wide + .03f, low, .11f), wood * 1.05f, .01f);
        }
        // Boards across a threshold.
        if (!hole.Window)
        {
            m.Zone = wall.Low == Zone.Outside ? wall.High : wall.Low;
            Put(m, Stuff.Oak, Side(wall, 1, hole.Bottom, 0), new(hole.From, -.03f, -Reveal), new(hole.To, .008f, Reveal), Joiner.Tone(0x8a6a4c), .004f);
            return;
        }
        Window(m, wall, hole);
    }

    private static void Window(Joiner m, Wall wall, Hole hole)
    {
        bool lowIn = wall.High == Zone.Outside;
        var zone = m.Zone = lowIn ? wall.Low : wall.High;
        int into = lowIn ? -1 : 1;
        var style = Style.Of(zone);
        var paint = zone == Zone.Hall ? Joiner.Tone(0x5a4030) : Joiner.Tone(0xa89c86);
        var stuff = Stuff.Walnut;
        var frame = Side(wall, into, 0, 0);
        float x0 = hole.From + .03f, x1 = hole.To - .03f, y0 = hole.Bottom, y1 = hole.Top - .03f;
        void Bar(float ax, float ay, float bx, float by, float deep) => Put(m, stuff, frame, new(ax, ay, -deep), new(bx, by, deep), paint * m.Range(.9f, 1), .006f);
        Bar(x0, y0, x0 + .055f, y1, .035f);
        Bar(x1 - .055f, y0, x1, y1, .035f);
        Bar(x0, y0, x1, y0 + .08f, .035f);
        Bar(x0, y1 - .055f, x1, y1, .035f);
        int columns = zone == Zone.Hall ? 4 : 2, rows = zone == Zone.Hall ? 6 : 4;
        for (int i = 1; i < columns; i++)
        {
            float x = float.Lerp(x0, x1, i / (float)columns), half = i * 2 == columns ? .04f : .02f;
            Bar(x - half, y0, x + half, y1, i * 2 == columns ? .04f : .025f);
        }
        for (int j = 1; j < rows; j++)
        {
            float y = float.Lerp(y0, y1, j / (float)rows), half = j == rows * 2 / 3 ? .035f : .013f;
            Bar(x0, y - half, x1, y + half, j == rows * 2 / 3 ? .035f : .02f);
        }
        if (zone == Zone.Hall)
        {
            // Pointed arches between the mullions at the top.
            for (int i = 0; i < 4; i++)
            {
                float a = float.Lerp(x0, x1, i / 4f), b = float.Lerp(x0, x1, (i + 1) / 4f), mid = (a + b) / 2, foot = float.Lerp(y0, y1, 5 / 6f);
                foreach (float s in (float[])[-1, 1])
                {
                    Vector3 last = default;
                    for (int k = 0; k <= 7; k++)
                    {
                        float t = k / 7f, x = mid + s * (b - a) / 2 * Cos(t * 1.047f) * 1 + s * (b - a) / 2 * (Cos(t * 1.047f) - 1);
                        var p = Vector3.Transform(new(MathF.Max(0, s * (x - mid)) * s + mid, foot + (b - a) * Sin(t * 1.047f) * .72f, 0), frame);
                        if (k > 0) m.Beam(stuff, last, p, .03f, .05f, paint, .004f);
                        last = p;
                    }
                }
            }
        }
        // The glass hangs in the middle of the wall.
        var way = Vector3.TransformNormal(Z, frame);
        Vertex At(float x, float y) => new(Vector3.Transform(new(x, y, 0), frame), way, Vector4.One, new(x, -y - .001f));
        m.Quad(Stuff.Pane, At(x0, y0), At(x1, y0), At(x1, y1), At(x0, y1));

        // Curtains on a brass pole, drawn half open or half torn down.
        if (zone is Zone.Kitchen) return;
        var room = Side(wall, into, 0);
        var velvet = Joiner.Tone(style.Drape);
        float pole = hole.Top + .32f, reach = zone == Zone.Hall ? .8f : .42f;
        var (p0, p1) = (Vector3.Transform(new(hole.From - reach, pole, .15f), room), Vector3.Transform(new(hole.To + reach, pole, .15f), room));
        m.Tube(Stuff.Brass, [p0, p1], [.018f, .018f], 10, Gilt);
        foreach (var (end, s) in ((float, float)[])[(hole.From - reach, -1), (hole.To + reach, 1)])
        {
            var c = Vector3.Transform(new(end, pole, .15f), room);
            m.Turn(Stuff.Brass, c - new Vector3(0, .04f, 0), 12, Gilt, false, (.004f, 0), (.03f, .012f), (.042f, .04f), (.03f, .068f), (.004f, .08f));
            Put(m, Stuff.Brass, room, new(end - s * .12f - .012f, pole - .012f, 0), new(end - s * .12f + .012f, pole + .012f, .15f), Gilt);
        }
        float hem = zone == Zone.Hall ? hole.Bottom - .55f : (wall.Bottom > 1 ? House.Upper : 0) + .03f;
        foreach (float s in (float[])[-1, 1])
        {
            float outer = s < 0 ? hole.From - reach + .05f : hole.To + reach - .05f, open = m.Range(.08f, zone == Zone.Hall ? .3f : .26f), seed = m.Range(0, 6);
            float inner = s < 0 ? hole.From + open : hole.To - open;
            Drape(m, room, inner, outer, hem, pole - .02f, velvet * m.Range(.8f, 1.1f), seed, s);
        }
    }

    /// <summary>Cloth in deep folds, tied back at a third of its height.</summary>
    private static void Drape(Joiner m, in Matrix4x4 room, float inner, float outer, float low, float high, Vector3 velvet, float seed, float side)
    {
        const int across = 44, down = 18;
        var place = room;
        float wide = MathF.Abs(outer - inner), folds = Round(wide / .105f) + .5f, tie = float.Lerp(low, high, .36f);
        var points = new Vector3[across + 1, down + 1];
        var ridge = new float[across + 1, down + 1];
        for (int j = 0; j <= down; j++)
        for (int i = 0; i <= across; i++)
        {
            float u = i / (float)across, y = float.Lerp(low, high, j / (float)down), t = (y - low) / (high - low);
            float held = Exp(-Pow((y - tie) / (y > tie ? .75f : .4f), 2)), narrow = 1 - .55f * held;
            float fold = Sin(u * folds * Tau + seed + .5f * Sin(t * 5 + u * 9 + seed)), deep = (.034f + .028f * (1 - t)) * (1 - .35f * held);
            float x = outer + (inner - outer) * u * narrow + .012f * Sin(t * 7 + u * 11 + seed);
            points[i, j] = new(x, y + (j == 0 ? .025f * Sin(u * 13 + seed) : 0), .15f + deep * fold + .015f * Sin(u * 17 + seed * 3 + t * 3) + (j == 0 ? .02f : 0));
            ridge[i, j] = .5f + .5f * fold;
        }
        Vertex At(int i, int j)
        {
            var a = points[Math.Min(i + 1, across), j] - points[Math.Max(i - 1, 0), j];
            var b = points[i, Math.Min(j + 1, down)] - points[i, Math.Max(j - 1, 0)];
            var n = Vector3.Normalize(Vector3.Cross(a, b));
            if (n.Z < 0) n = -n;
            return new(Vector3.Transform(points[i, j], place), Vector3.TransformNormal(n, place), new(velvet, ridge[i, j]), new(i / (float)across * wide * 1.7f, -points[i, j].Y - .01f));
        }
        for (int j = 0; j < down; j++)
        for (int i = 0; i < across; i++) m.Quad(Stuff.Velvet, At(i, j), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1));
    }

    // ---- Floors and ceilings

    private static void Flat(Joiner m, Stuff stuff, float x0, float z0, float x1, float z1, float y, Vector3 color, bool down = false)
    {
        var n = down ? -Y : Y;
        Vertex At(float x, float z) => new(new(x, y, z), n, new(color, .2f), new(x + .001f, z));
        m.Quad(stuff, At(x0, z0), At(x1, z0), At(x1, z1), At(x0, z1));
    }

    private static void Levels(Joiner m)
    {
        const float up = House.Upper, side = House.Side, inner = House.Inner, bw = House.BackWest;
        var oak = Joiner.Tone(0xc0a080);
        foreach (var (zone, _, min, max) in House.Rooms)
        {
            m.Zone = zone;
            var style = Style.Of(zone);
            var tone = style.Floor switch { Stuff.Tiles => new Vector3(.8f, .78f, .74f), Stuff.Slab => new(.42f, .4f, .36f), Stuff.Parquet => new(.5f, .4f, .33f), _ => new Vector3(.4f, .31f, .25f) };
            if (zone == Zone.Cabinet)
            {
                Flat(m, style.Floor, min.X, min.Z, bw, max.Z, up, tone);
                Flat(m, style.Floor, bw, House.BackFoot + .2f, max.X, max.Z, up, tone);
                m.Zone = Zone.Kitchen;
                Flat(m, style.Floor, bw, min.Z, max.X, House.BackTop, up, tone);
                Flat(m, Stuff.Plaster, bw, min.Z, max.X, House.BackFoot + .2f, House.Attic, White * .8f, true);
                m.Zone = zone;
                Flat(m, Stuff.Plaster, min.X, min.Z, bw, max.Z, max.Y, White, true);
                Flat(m, Stuff.Plaster, bw, House.BackFoot + .2f, max.X, max.Z, max.Y, White, true);
            }
            else
            {
                Flat(m, style.Floor, min.X, min.Z, max.X, max.Z, min.Y, tone);
                if (zone == Zone.Kitchen)
                {
                    Flat(m, Stuff.Plaster, min.X, min.Z, bw, max.Z, max.Y, White * .85f, true);
                    Flat(m, Stuff.Plaster, bw, House.BackFoot + .2f, max.X, max.Z, max.Y, White * .85f, true);
                    Flat(m, Stuff.Plaster, bw, min.Z, max.X, House.BackTop, max.Y, White * .85f, true);
                }
                else Flat(m, Stuff.Plaster, min.X, min.Z, max.X, max.Z, max.Y, White, true);
            }
            // Beams across the ceiling, or a rose in its middle.
            var center = (min + max) / 2;
            if (zone is Zone.Library or Zone.Kitchen or Zone.Study or Zone.Cabinet)
                for (float x = min.X + 1.5f; x < max.X - .8f; x += 1.8f)
                {
                    if (zone == Zone.Kitchen && x > bw - .3f || zone == Zone.Cabinet && x > bw - .3f) break;
                    m.Box(Stuff.Oak, new(x - .11f, max.Y - .2f, min.Z), new(x + .11f, max.Y + .02f, max.Z), Joiner.Tone(style.Wood) * .8f, .015f);
                }
            else Rose(m, center with { Y = max.Y }, zone == Zone.Hall ? 1.7f : .8f, zone == Zone.Hall ? House.Chandelier : center);
        }

        // The gallery around the hall, its underside and its edge.
        m.Zone = Zone.Hall;
        var board = new Vector3(.4f, .3f, .23f);
        foreach (var (x0, z0, x1, z1) in ((float, float, float, float)[])[(-side, 0, -inner, 7), (inner, 0, side, 7), (-inner, House.Gallery, inner, 7)])
        {
            Flat(m, Stuff.Boards, x0, z0, x1, z1, up, board);
            Flat(m, Stuff.Plaster, x0, z0, x1, z1, House.Ceiling, White, true);
        }
        Flat(m, Stuff.Boards, -side, House.North, side, House.StairTop, House.Landing, board);
        Flat(m, Stuff.Plaster, -side, House.North, side, House.StairTop, House.Landing - .3f, White, true);
        var walnut = Joiner.Tone(0x7c5a40);
        void Fascia(Vector3 a, Vector3 b, Vector3 way, float y, float high)
        {
            var along = Vector3.Normalize(b - a);
            var frame = new Matrix4x4(along.X, along.Y, along.Z, 0, 0, 1, 0, 0, way.X, way.Y, way.Z, 0, a.X, y - high, a.Z, 1);
            Run(m, Stuff.Walnut, frame, 0, Vector3.Distance(a, b), 0, walnut, (0, 0), (.02f, 0), (.03f, .03f), (.012f, .05f), (.012f, high - .11f), (.03f, high - .09f), (.045f, high - .05f), (.05f, high - .03f), (.05f, high), (0, high + .004f));
        }
        Fascia(new(-inner, 0, 0), new(-inner, 0, House.Gallery), X, up, .42f);
        Fascia(new(inner, 0, 0), new(inner, 0, House.Gallery), -X, up, .42f);
        Fascia(new(-inner, 0, House.Gallery), new(inner, 0, House.Gallery), -Z, up, .42f);
        Fascia(new(-side, 0, 0), new(-inner, 0, 0), -Z, up - .06f, .36f);
        Fascia(new(inner, 0, 0), new(side, 0, 0), -Z, up - .06f, .36f);
        Fascia(new(-side, 0, House.StairTop), new(-1.7f, 0, House.StairTop), Z, House.Landing, .32f);
        Fascia(new(1.7f, 0, House.StairTop), new(side, 0, House.StairTop), Z, House.Landing, .32f);
    }

    /// <summary>A plaster rose with leaves.</summary>
    private static void Rose(Joiner m, Vector3 at, float radius, Vector3 under)
    {
        at = under with { Y = at.Y };
        var down = CreateRotationX(PI) * CreateTranslation(at);
        Ring(1, .045f); Ring(.93f, .03f); Ring(.55f, .05f); Ring(.2f, .07f);
        void Ring(float r, float thick)
        {
            var points = new Vector3[41];
            var radii = new float[41];
            for (int i = 0; i <= 40; i++) (points[i], radii[i]) = (at + new Vector3(Cos(i * Tau / 40), 0, Sin(i * Tau / 40)) * radius * r, thick * MathF.Min(1, radius));
            m.Tube(Stuff.Plaster, points, radii, 8, White);
        }
        for (int i = 0; i < 16; i++)
        {
            float a = i * Tau / 16;
            var dir = new Vector3(Cos(a), 0, Sin(a));
            m.Tube(Stuff.Plaster, [at + dir * radius * .58f, at + dir * radius * .66f - Y * .02f, at + dir * radius * .78f - Y * .03f, at + dir * radius * .9f], [.01f, .05f * radius, .065f * radius, .008f], 7, White);
        }
    }

    // ---- Stairs

    private static void Stairs(Joiner m)
    {
        m.Zone = Zone.Hall;
        var walnut = Joiner.Tone(0x7c5a40);
        const float top = House.StairTop, foot = House.StairFoot, landing = House.Landing;
        Flight(m, new(0, 0, foot), -Z, 3.4f, landing, foot - top, 15, walnut, true, true);
        foreach (float s in (float[])[-1, 1])
        {
            Flight(m, new(s * 4.2f, landing, top), Z, 1.6f, House.Upper - landing, -top, 10, walnut, false, false);
            // Its underside and the string at the open side.
            float rise = House.Upper - landing;
            Vertex Under(float x, float z, float y) => new(new(x, y, z), Vector3.Normalize(new(0, top, -rise)), new(White, .2f), new(x, z));
            m.Quad(Stuff.Plaster, Under(s * 3.4f, top, landing - .3f), Under(s * 5, top, landing - .3f), Under(s * 5, 0, House.Ceiling), Under(s * 3.4f, 0, House.Ceiling));
            var slope = CreateTranslation(0, 0, 0);
            slope.M32 = rise / -top;
            m.Block(Stuff.Walnut, slope with { M41 = s * 3.38f, M42 = (landing + House.Upper) / 2 - .13f, M43 = top / 2 }, new(.05f, .42f, -top), walnut, .008f);
            Banister(m, new(s * 3.36f, landing, top), new(s * 3.36f, House.Upper, 0), walnut, 26, false, true);
            Banister(m, new(s * 3.36f, House.Upper, 0), new(s * 3.36f, House.Upper, House.Gallery), walnut, 34, false, false);
            Banister(m, new(s * 1.76f, landing, top), new(s * 3.36f, landing, top), walnut, 10, false, false);
            Banister(m, new(s * 1.76f, 0, foot), new(s * 1.76f, landing, top), walnut, 36, true, true);
        }
        Banister(m, new(-3.36f, House.Upper, House.Gallery), new(3.36f, House.Upper, House.Gallery), walnut, 44, false, false);

        // Bare boards for the servants, open to the kitchen through a boarded side.
        m.Zone = Zone.Kitchen;
        var pine = Joiner.Tone(0x9a7a58);
        float x = (House.BackWest + House.East) / 2;
        Flight(m, new(x, 0, House.BackFoot), -Z, House.East - House.BackWest, House.Upper, House.BackFoot - House.BackTop, 20, pine, false, true, Stuff.Oak);
        for (float z = House.BackTop + .15f; z < House.BackFoot; z += .18f)
        {
            float h = MathF.Min(House.Ceiling, (House.BackFoot - z) / (House.BackFoot - House.BackTop) * House.Upper + .9f);
            m.Box(Stuff.Oak, new(House.BackWest - .1f, 0, z - .088f), new(House.BackWest - .06f, h, z + .088f), pine * m.Range(.7f, 1.05f), .006f);
        }
    }

    /// <summary>Treads with a nosing over risers. The runner follows them.</summary>
    private static void Flight(Joiner m, Vector3 foot, Vector3 way, float wide, float rise, float run, int steps, Vector3 wood, bool grand, bool closed, Stuff stuff = Stuff.Walnut)
    {
        float high = rise / steps, deep = run / steps;
        for (int i = 0; i < steps; i++)
        {
            // The walked slope runs through the middle of the treads.
            float y = foot.Y + high * (i + .5f), at = deep * i;
            float z0 = foot.Z + way.Z * at, z1 = foot.Z + way.Z * (at + deep), zn = z0 - way.Z * .03f;
            float lo = MathF.Min(zn, z1), hi = MathF.Max(zn, z1), rz = z0 + way.Z * .012f, below = closed ? foot.Y : y - high - .05f;
            m.Box(stuff, new(foot.X - wide / 2, y - .035f, lo), new(foot.X + wide / 2, y, hi), wood * m.Range(.85f, 1.05f), .008f);
            m.Box(stuff, new(foot.X - wide / 2, MathF.Max(foot.Y, y - high - .035f), MathF.Min(z0, rz)), new(foot.X + wide / 2, y - .03f, MathF.Max(z0, rz)), wood * m.Range(.75f, .9f));
            if (closed)
                foreach (float s in (float[])[-1, 1])
                {
                    var frame = new Matrix4x4(0, 0, 1, 0, 0, 1, 0, 0, s, 0, 0, 0, foot.X + s * wide / 2, 0, 0, 1);
                    float a0 = MathF.Min(z0, z1), a1 = MathF.Max(z0, z1);
                    Put(m, stuff, frame, new(a0, foot.Y, -.03f), new(a1, y - .03f, .0f), wood * .8f);
                    if (grand && y > .7f)
                    {
                        Put(m, stuff, frame, new(a0, foot.Y + .02f, 0), new(a0 + .035f, y - .06f, .02f), wood, .004f);
                        Put(m, stuff, frame, new(a0 + .06f, foot.Y + .24f, -.02f), new(a1 - .025f, y - .16f, .018f), wood * m.Range(.85f, 1), .014f);
                    }
                    if (grand) Put(m, stuff, frame, new(a0 - .01f, y - .06f, 0), new(a1 + .01f, y - .0f, .035f), wood, .006f);
                }
        }
        if (grand) for (int s = -1; s <= 1; s += 2) m.Box(stuff, new(foot.X + s * wide / 2 - .03f, 0, foot.Z - run), new(foot.X + s * wide / 2 + .04f, .2f, foot.Z), wood * .8f, .008f);
    }

    /// <summary>The steps of a runner as one strip of carpet, with its length in V.</summary>
    public static Mesh Runner(Vector3 foot, float way, float half, float rise, float run, int steps, int tone, int figures)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        float high = rise / steps, deep = run / steps, length = 0;
        var points = new List<(float Y, float Z)> { (foot.Y, foot.Z - way * .034f) };
        for (int i = 0; i < steps; i++)
        {
            float y = foot.Y + high * (i + .5f);
            points.Add((y - .045f, foot.Z + way * (deep * i - .034f)));
            points.Add((y + .006f, foot.Z + way * (deep * i - .038f)));
            points.Add((y + .012f, foot.Z + way * (deep * i - .02f)));
            points.Add((y + .012f, foot.Z + way * (deep * (i + 1) - .034f)));
        }
        points.Add((foot.Y + rise + .012f, foot.Z + way * run));
        float whole = 0;
        for (int i = 1; i < points.Count; i++) whole += Vector2.Distance(new(points[i].Y, points[i].Z), new(points[i - 1].Y, points[i - 1].Z));
        for (int i = 1; i < points.Count; i++)
        {
            var (a, b) = (points[i - 1], points[i]);
            float step = Vector2.Distance(new(a.Y, a.Z), new(b.Y, b.Z));
            var n = Vector3.Normalize(new Vector3(0, MathF.Abs(b.Z - a.Z), -way * (b.Y - a.Y) * 1));
            if (step < 1e-4f) continue;
            uint k = (uint)vertices.Count;
            foreach (var (p, v) in (((float Y, float Z), float)[])[(a, length), (b, length + step)])
            {
                vertices.Add(new(new(foot.X - half, p.Y, p.Z), n, new(Joiner.Tone(tone), 1), new(-half, v - whole / 2)));
                vertices.Add(new(new(foot.X + half, p.Y, p.Z), n, new(Joiner.Tone(tone), 1), new(half, v - whole / 2)));
            }
            indices.AddRange(way < 0 ? [k, k + 1, k + 3, k, k + 3, k + 2] : [k, k + 3, k + 1, k, k + 2, k + 3]);
            length += step;
        }
        return new([.. vertices], [.. indices]) { Shading = Finishes.Carpet(new(half, whole / 2), true, figures) };
    }

    /// <summary>Turned balusters under a hand rail, between two newels.</summary>
    private static void Banister(Joiner m, Vector3 from, Vector3 to, Vector3 wood, int count, bool first, bool climbs)
    {
        const float rail = .93f;
        float seat = climbs ? .06f : 0;
        m.Beam(Stuff.Walnut, from + Y * rail, to + Y * rail, .07f, .055f, wood * 1.1f, .018f);
        m.Beam(Stuff.Walnut, from + Y * (rail - .045f), to + Y * (rail - .045f), .04f, .04f, wood, .006f);
        if (!climbs) m.Beam(Stuff.Walnut, from + Y * .03f, to + Y * .03f, .08f, .06f, wood * .9f, .01f);
        for (int i = 1; i < count; i++)
        {
            var p = Vector3.Lerp(from, to, i / (float)count) + Y * seat;
            float h = rail - .06f - seat;
            var tone = wood * m.Range(.85f, 1.05f);
            // Here and there one is missing.
            if (m.Range(0, 1) < .03f) continue;
            m.Box(Stuff.Walnut, p + new Vector3(-.018f, -.03f, -.018f), p + new Vector3(.018f, .12f, .018f), tone, .003f);
            m.Turn(Stuff.Walnut, p, 8, tone, false, (.012f, .115f), (.021f, .13f), (.021f, .14f), (.011f, .155f), (.024f, .23f), (.027f, .29f), (.019f, .39f), (.011f, .47f), (.009f, .5f), (.018f, .515f), (.018f, .53f), (.009f, .545f), (.013f, h - .16f), (.019f, h - .13f), (.012f, h - .1f), (.014f, h));
        }
        foreach (var p in (Vector3[])[from, to])
        {
            bool grand = first && p == from;
            float w = grand ? .1f : .065f, h = grand ? 1.22f : 1.08f;
            m.Box(Stuff.Walnut, p + new Vector3(-w, climbs && p == from ? -.05f : -.25f, -w), p + new Vector3(w, h, w), wood, .01f);
            m.Box(Stuff.Walnut, p + new Vector3(-w - .02f, h, -w - .02f), p + new Vector3(w + .02f, h + .04f, w + .02f), wood * 1.1f, .012f);
            m.Turn(Stuff.Walnut, p + Y * (h + .04f), 16, wood * 1.05f, false, (w * .7f, 0), (w * .5f, .02f), (w * .55f, .035f), (w * .95f, .06f + w * .4f), (w * 1.05f, .06f + w), (w * .9f, .06f + w * 1.6f), (w * .45f, .06f + w * 1.95f), (.004f, .06f + w * 2.05f));
        }
    }

    // ---- Built furniture

    private static void Tables(Joiner m)
    {
        // The long table under a stained cloth, laid for guests who never came.
        m.Zone = Zone.Dining;
        var top = Furnishing.DiningTable;
        var wood = Joiner.Tone(0x6a4a34);
        m.Box(Stuff.Walnut, top.Min with { Y = .735f }, top.Max with { Y = .782f }, wood, .012f);
        m.Box(Stuff.Walnut, top.Min with { Y = .63f } + new Vector3(.1f, 0, .1f), top.Max with { Y = .74f } - new Vector3(.1f, 0, .1f), wood * .9f, .006f);
        foreach (float x in (float[])[top.Min.X + .16f, (top.Min.X + top.Max.X) / 2, top.Max.X - .16f])
        foreach (float z in (float[])[top.Min.Z + .16f, top.Max.Z - .16f])
            m.Turn(Stuff.Walnut, new(x, 0, z), 16, wood, false, (.03f, 0), (.045f, .02f), (.045f, .05f), (.03f, .07f), (.038f, .1f), (.06f, .3f), (.075f, .45f), (.055f, .52f), (.04f, .54f), (.055f, .56f), (.055f, .64f));
        var linen = Joiner.Tone(0xa89c84);
        const int nx = 90, nz = 44;
        const float over = .27f;
        Vector3 Cloth(int i, int j)
        {
            float u = float.Lerp(top.Min.X - over, top.Max.X + over, i / (float)nx), v = float.Lerp(top.Min.Z - over, top.Max.Z + over, j / (float)nz);
            float cx = Math.Clamp(u, top.Min.X, top.Max.X), cz = Math.Clamp(v, top.Min.Z, top.Max.Z), ox = u - cx, oz = v - cz, hang = MathF.Max(MathF.Abs(ox), MathF.Abs(oz));
            if (hang < 1e-4f) return new(u, .7855f + .002f * Sin(u * 9 + v * 5) * Sin(v * 11), v);
            float along = MathF.Abs(ox) > MathF.Abs(oz) ? v : u, wave = .012f + (.018f + .02f * Sin(along * 23 + 1.3f * Sin(along * 5))) * hang / over;
            // The corners fall in a deeper fold.
            float corner = MathF.Min(MathF.Abs(ox), MathF.Abs(oz));
            return new(cx + MathF.Sign(ox) * (wave + corner * .35f), .786f - hang * (1 - .06f * Sin(along * 7)), cz + MathF.Sign(oz) * (wave + corner * .35f));
        }
        Vertex Thread(int i, int j)
        {
            Vector3 a = Cloth(Math.Min(i + 1, nx), j) - Cloth(Math.Max(i - 1, 0), j), b = Cloth(i, Math.Min(j + 1, nz)) - Cloth(i, Math.Max(j - 1, 0)), p = Cloth(i, j);
            var n = Vector3.Normalize(Vector3.Cross(b, a));
            float stain = .5f + .5f * Sin(p.X * 3.1f + 2 * Sin(p.Z * 4));
            return new(p, n, new(linen * float.Lerp(.7f, 1, stain), .55f), new(i * .06f, j * .05f));
        }
        for (int j = 0; j < nz; j++)
        for (int i = 0; i < nx; i++) m.Quad(Stuff.Velvet, Thread(i, j), Thread(i + 1, j), Thread(i + 1, j + 1), Thread(i, j + 1));

        // The desk of the study, with a leather top.
        m.Zone = Zone.Study;
        top = Furnishing.Desk;
        float floor = House.Upper;
        m.Box(Stuff.Walnut, top.Min with { Y = floor + .735f } - new Vector3(.03f, 0, .03f), top.Max with { Y = floor + .775f } + new Vector3(.03f, 0, .03f), wood, .01f);
        m.Box(Stuff.Leather, top.Min with { Y = floor + .77f } + new Vector3(.1f, 0, .1f), top.Max with { Y = floor + .779f } - new Vector3(.1f, 0, .1f), Joiner.Tone(0x24382c), .003f);
        foreach (float x in (float[])[top.Min.X + .02f, top.Max.X - .52f])
        {
            m.Box(Stuff.Walnut, new(x, floor + .07f, top.Min.Z + .04f), new(x + .5f, floor + .74f, top.Max.Z - .04f), wood * .9f, .006f);
            m.Box(Stuff.Walnut, new(x - .015f, floor, top.Min.Z + .025f), new(x + .515f, floor + .08f, top.Max.Z - .025f), wood * .8f, .01f);
            foreach (int face in (int[])[0, 1])
                for (int k = 0; k < 3; k++)
                {
                    float z = face == 0 ? top.Min.Z + .04f : top.Max.Z - .04f, y = floor + .11f + k * .21f;
                    m.Box(Stuff.Walnut, new(x + .03f, y, z - .014f), new(x + .47f, y + .185f, z + .014f), wood * m.Range(.9f, 1.05f), .01f);
                    m.Turn(Stuff.Brass, new(x + .25f, y + .08f, z + (face == 0 ? -.03f : .03f)), 10, Gilt, false, (.004f, 0), (.016f, .006f), (.018f, .015f), (.012f, .026f), (.003f, .03f));
                }
        }
        m.Box(Stuff.Walnut, new(top.Min.X + .5f, floor + .6f, top.Min.Z + .05f), new(top.Max.X - .5f, floor + .74f, top.Max.Z - .05f), wood * .9f, .006f);
        // Loose papers.
        for (int i = 0; i < 9; i++)
        {
            var place = CreateRotationY(m.Range(-.8f, .8f)) * CreateTranslation(m.Range(top.Min.X + .5f, top.Max.X - .3f), floor + .7805f + i * .0006f, m.Range(top.Min.Z + .2f, top.Max.Z - .2f));
            m.Block(Stuff.Soot, place, new(.21f, .0006f, .297f), Joiner.Tone(0xb8ac90) * m.Range(.7f, 1));
        }
    }

    private static readonly float[] Boards = [.11f, .39f, .67f, .96f, 1.28f, 1.66f];
    private static readonly int[] Leathers = [0x4a2a1c, 0x5c1e1a, 0x24382c, 0x2a2c3c, 0x6a5234, 0x38281e, 0x7a6a50, 0x401820, 0x1e2824, 0x54402c];

    /// <summary>Two thousand old books, in runs of one edition, with gaps, leaning rows and a few that lie flat.</summary>
    private static void Books(Joiner m)
    {
        foreach (var shelf in Furnishing.All)
        {
            if (shelf.Model != "shelves") continue;
            m.Zone = shelf.Zone;
            for (int level = 0; level < Boards.Length; level++)
            {
                float room = (level + 1 < Boards.Length ? Boards[level + 1] : 2.03f) - Boards[level] - .05f, x = -.6f + m.Range(0, .1f);
                while (x < .56f)
                {
                    if (m.Range(0, 1) < .13f) { x += m.Range(.05f, .28f); continue; }
                    // One edition: equal height, depth and leather.
                    int run = (int)m.Range(2, 11);
                    float high = room * m.Range(.66f, .96f), deep = m.Range(.15f, .22f), thick = m.Range(.02f, .045f);
                    var tone = Joiner.Tone(Leathers[(int)m.Range(0, Leathers.Length - .01f)]) * m.Range(.7f, 1.3f);
                    bool gilt = m.Range(0, 1) < .6f, flat = m.Range(0, 1) < .09f;
                    if (flat)
                    {
                        float y = Boards[level], w = high * .9f;
                        if (x + w > .6f) { x += .1f; continue; }
                        for (int k = 0; k < Math.Min(run, 4) && y + thick < Boards[level] + room; k++, y += thick)
                            Book(m, CreateRotationZ(-PI / 2) * CreateRotationY(m.Range(-.12f, .12f)) * CreateTranslation(x + w / 2, y + thick / 2, .17f) * shelf.Place, thick, w, deep, tone * m.Range(.8f, 1.2f), gilt, true);
                        x += w + .03f;
                        continue;
                    }
                    for (int k = 0; k < run && x + thick < .61f; k++)
                    {
                        float t = thick * m.Range(.9f, 1.1f), h = high * m.Range(.985f, 1);
                        // The last one of a run may lean on its neighbor.
                        float lean = k == run - 1 && m.Range(0, 1) < .35f && x + t + h * .2f < .6f ? .17f : 0;
                        Book(m, CreateTranslation(0, h / 2, 0) * CreateRotationZ(lean) * CreateTranslation(x + t / 2 + (lean > 0 ? h * .17f : 0), Boards[level], .24f - m.Range(0, .02f)) * shelf.Place, t, h, deep, tone * m.Range(.85f, 1.15f), gilt, false);
                        x += t + (lean > 0 ? h * .18f + .01f : .0012f);
                    }
                    x += m.Range(0, .02f);
                }
            }
        }
    }

    /// <summary>A round spine at +Z with raised bands, two covers and dusty pages on top.</summary>
    private static void Book(Joiner m, in Matrix4x4 place, float thick, float high, float deep, Vector3 leather, bool gilt, bool lies)
    {
        var at = place;
        float w = thick / 2, h = high / 2, bulge = thick * .22f;
        void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector3 color) =>
            m.Quad(Stuff.Book, Vector3.Transform(a, at), Vector3.Transform(b, at), Vector3.Transform(c, at), Vector3.Transform(d, at), Vector3.Normalize(Vector3.TransformNormal(n, at)), color);
        void Spine(float y0, float y1, float off, Vector3 color)
        {
            Span<float> x = [-w, -w * .4f, w * .4f, w];
            for (int i = 0; i < 3; i++)
            {
                float z0 = i == 0 ? 0 : bulge, z1 = i == 2 ? 0 : bulge;
                Side(new(x[i], y0, z0 + off), new(x[i + 1], y0, z1 + off), new(x[i + 1], y1, z1 + off), new(x[i], y1, z0 + off), new(z0 - z1, 0, x[i + 1] - x[i]), color * (i == 1 ? 1 : .75f));
            }
        }
        Spine(-h, h, 0, leather);
        foreach (float y in (float[])[-.62f, -.2f, .3f, .7f]) Spine(h * y - .003f, h * y + .003f, .0018f, gilt ? Joiner.Tone(0xa8843c) : leather * .6f);
        if (gilt) Spine(h * .4f, h * .6f, .0008f, leather * .35f);
        Side(new(-w, -h, 0), new(-w, h, 0), new(-w, h, -deep), new(-w, -h, -deep), -X, leather * .8f);
        Side(new(w, -h, 0), new(w, h, 0), new(w, h, -deep), new(w, -h, -deep), X, leather * .8f);
        Side(new(-w, h - .003f, 0), new(w, h - .003f, 0), new(w, h - .003f, -deep), new(-w, h - .003f, -deep), Y, Joiner.Tone(0x8c7c5c) * .7f);
        if (lies) Side(new(-w, -h, 0), new(w, -h, 0), new(w, -h, -deep), new(-w, -h, -deep), -Y, Joiner.Tone(0x8c7c5c) * .7f);
    }

    /// <summary>A stone mantelpiece around a blackened hearth. Its frame looks along +Z into the room.</summary>
    private static void Hearth(Joiner m, Vector3 at, Vector3 way, Zone zone, bool lit)
    {
        m.Zone = zone;
        var along = Vector3.Cross(Y, way);
        var frame = new Matrix4x4(along.X, along.Y, along.Z, 0, 0, 1, 0, 0, way.X, way.Y, way.Z, 0, at.X, at.Y, at.Z, 1);
        var stone = Stone * (zone == Zone.Bedroom ? 1 : .8f);
        void Slab(float x0, float y0, float z0, float x1, float y1, float z1, float shade = 1, float bevel = .008f) => Put(m, Stuff.Marble, frame, new(x0, y0, z0), new(x1, y1, z1), stone * shade, bevel);
        foreach (float s in (float[])[-1, 1])
        {
            Slab(MathF.Min(s * .52f, s * .86f), 0, 0, MathF.Max(s * .52f, s * .86f), 1.02f, .3f);
            Slab(MathF.Min(s * .5f, s * .9f), 0, 0, MathF.Max(s * .5f, s * .9f), .14f, .34f, .95f, .012f);
            Slab(MathF.Min(s * .57f, s * .81f), .2f, .28f, MathF.Max(s * .57f, s * .81f), .92f, .325f, 1.04f, .02f);
            for (int k = 0; k < 3; k++) Slab(s * .69f - .09f + k * .07f, .26f, .3f, s * .69f - .055f + k * .07f, .86f, .338f, 1.05f, .012f);
        }
        Slab(-.86f, .92f, 0, .86f, 1.12f, .32f);
        Slab(-.42f, .955f, .3f, .42f, 1.085f, .345f, 1.05f, .018f);
        Run(m, Stuff.Marble, frame, -.95f, .95f, 1.12f, stone * 1.05f, (.3f, 0), (.35f, .012f), (.37f, .035f), (.4f, .045f), (.42f, .075f), (.42f, .1f), (0, .104f));
        Slab(-.95f, 1.13f, 0, .95f, 1.2f, .3f);
        // The chimney breast above, papered and panelled.
        var style = Style.Of(zone);
        float top = zone == Zone.Bedroom ? 3.4f : House.Ceiling;
        var tone = Joiner.Tone(style.Ground);
        Vertex Skin(Vector3 p, Vector3 n, float u) => new(Vector3.Transform(p, frame), Vector3.TransformNormal(n, frame), new(tone, .3f), new(u, -p.Y));
        m.Quad(Stuff.Paper, Skin(new(-.8f, 1.2f, .24f), Z, 0), Skin(new(.8f, 1.2f, .24f), Z, 1.6f), Skin(new(.8f, top, .24f), Z, 1.6f), Skin(new(-.8f, top, .24f), Z, 0));
        foreach (float s in (float[])[-1, 1])
            m.Quad(Stuff.Paper, Skin(new(s * .8f, 1.2f, 0), X * s, 2), Skin(new(s * .8f, 1.2f, .24f), X * s, 2.24f), Skin(new(s * .8f, top, .24f), X * s, 2.24f), Skin(new(s * .8f, top, 0), X * s, 2));
        // The opening.
        var soot = new Vector3(.014f, .012f, .011f);
        void Inside(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) => m.Quad(Stuff.Soot, Vector3.Transform(a, frame), Vector3.Transform(b, frame), Vector3.Transform(c, frame), Vector3.Transform(d, frame), Vector3.TransformNormal(n, frame), soot);
        Inside(new(-.52f, .03f, .02f), new(.52f, .03f, .02f), new(.52f, .95f, .02f), new(-.52f, .95f, .02f), Z);
        Put(m, Stuff.Marble, frame, new(-.95f, 0, 0), new(.95f, .035f, .62f), stone * .7f, .01f);
        // An iron basket with logs.
        for (int k = 0; k < 9; k++) Put(m, Stuff.Iron, frame, new(-.33f + k * .08f, .1f, .24f), new(-.316f + k * .08f, .3f + .02f * Sin(k * PI / 8), .254f), Black);
        foreach (float y in (float[])[.12f, .27f]) Put(m, Stuff.Iron, frame, new(-.36f, y, .235f), new(.36f, y + .016f, .26f), Black);
        foreach (float s in (float[])[-.36f, .345f]) Put(m, Stuff.Iron, frame, new(s, .03f, .235f), new(s + .018f, .42f, .262f), Black);
        Vector3 At(float x, float y, float z) => Vector3.Transform(new(x, y, z), frame);
        var bark = lit ? new Vector3(.05f, .035f, .028f) : Joiner.Tone(0x6a5240);
        m.Tube(Stuff.Bark, [At(-.3f, .17f, .1f), At(0, .18f, .12f), At(.31f, .165f, .09f)], [.05f, .055f, .05f], 9, bark);
        m.Tube(Stuff.Bark, [At(-.28f, .18f, .2f), At(.02f, .17f, .18f), At(.29f, .19f, .2f)], [.045f, .05f, .047f], 9, bark);
        m.Tube(Stuff.Bark, [At(-.2f, .27f, .17f), At(.05f, .27f, .14f), At(.25f, .25f, .1f)], [.042f, .047f, .045f], 9, bark);
        if (lit)
            // Glowing cracks between the logs.
            for (int k = 0; k < 14; k++)
                Put(m, Stuff.Wax, frame, new(-.27f + k * .04f, .135f, .11f), new(-.245f + k * .04f, .15f + m.Range(0, .02f), .18f), new(.6f, .1f, .02f));
    }

    // ---- Outside

    private static void Garden(Joiner m)
    {
        m.Zone = Zone.Outside;
        Flat(m, Stuff.Soil, -40, -45, 40, 45, -.3f, new(.24f, .24f, .17f));
        m.Box(Stuff.Marble, new(-1.5f, -.3f, House.South), new(1.5f, -.005f, House.South + 1.2f), Stone * .6f, .015f);
        m.Box(Stuff.Marble, new(-1.8f, -.3f, House.South), new(1.8f, -.15f, House.South + 1.6f), Stone * .55f, .015f);
        // A gravel path to the gate between low hedges.
        Flat(m, Stuff.Slab, -1.1f, House.South + 1.6f, 1.1f, 45, -.288f, new(.2f, .19f, .17f));
        foreach (float s in (float[])[-1, 1])
        {
            m.Box(Stuff.Marble, new(s * 2.2f - .35f, -.3f, 21), new(s * 2.2f + .35f, 2.6f, 21.7f), Stone * .5f, .03f);
            m.Turn(Stuff.Marble, new(s * 2.2f, 2.6f, 21.35f), 18, Stone * .5f, false, (.2f, 0), (.12f, .1f), (.28f, .3f), (.3f, .45f), (.2f, .62f), (.004f, .7f));
            for (float x = 2.6f; x < 26; x += .16f) m.Box(Stuff.Iron, new(s * x - .011f, -.3f, 21.34f), new(s * x + .011f, 1.9f, 21.36f), Black);
            foreach (float y in (float[])[.1f, 1.7f]) m.Box(Stuff.Iron, new(MathF.Min(s * 2.5f, s * 26), y, 21.33f), new(MathF.Max(s * 2.5f, s * 26), y + .04f, 21.37f), Black);
        }
    }

    /// <summary>A bare tree. The moon throws it through the windows.</summary>
    public static Mesh Tree(Joiner m, int seed)
    {
        m.Zone = Zone.Outside;
        var dice = new Random(seed);
        float R(float a, float b) => float.Lerp(a, b, dice.NextSingle());
        void Grow(Vector3 at, Vector3 way, float length, float thick, int level)
        {
            const int parts = 5;
            var points = new Vector3[parts + 1];
            var radii = new float[parts + 1];
            for (int i = 0; i <= parts; i++)
            {
                (points[i], radii[i]) = (at, thick * float.Lerp(1, level == 4 ? .15f : .55f, i / (float)parts));
                way = Vector3.Normalize(way + new Vector3(R(-.26f, .26f), R(-.12f, .2f), R(-.26f, .26f)));
                if (i == parts) break;
                at += way * length / parts;
                if (level >= 4 || i < (level == 0 ? 2 : 1)) continue;
                var side = Vector3.Normalize(new Vector3(R(-1, 1), R(-.1f, .55f), R(-1, 1)));
                Grow(at, Vector3.Normalize(way * .45f + side), length * R(.5f, .72f), radii[i] * R(.5f, .68f), level + 1);
            }
            m.Tube(Stuff.Bark, points, radii, level switch { 0 => 10, 1 => 7, 2 => 5, _ => 3 }, new(.16f, .13f, .1f));
            if (level < 4) Grow(at, way, length * .62f, thick * .55f, level + 1);
        }
        Grow(new(0, -.4f, 0), Vector3.UnitY, 3.6f, .2f, 0);
        return m.Single(Stuff.Bark);
    }

    // ---- Parts that move

    /// <summary>A leaf with six panels. The hinge is at the origin, and the leaf runs along X.</summary>
    public static (Mesh Wood, Mesh Brass) Leaf(Joiner m, float wide, float high, int tone, bool front)
    {
        m.Zone = Zone.Hall;
        var wood = Joiner.Tone(tone);
        const float half = .024f;
        void Board(float x0, float y0, float x1, float y1, float deep, float shade, float bevel) => m.Box(Stuff.Walnut, new(x0, y0, -deep), new(x1, y1, deep), wood * shade, bevel);
        float w = wide - (front ? .001f : .012f), h = high - .036f, stile = .115f, mid = w / 2;
        Board(.004f, .006f, stile, h, half, 1, .003f);
        Board(w - stile, .006f, w, h, half, .97f, .003f);
        float[] rows = front ? [.006f, .24f, .95f, 1.12f, 1.95f, 2.08f, h - .13f, h] : [.006f, .22f, .86f, 1.02f, 1.62f, 1.72f, h - .12f, h];
        for (int i = 0; i < rows.Length; i += 2) Board(stile, rows[i], w - stile, rows[i + 1], half, .94f, .003f);
        Board(mid - .05f, .1f, mid + .05f, h - .05f, half - .001f, .96f, .003f);
        Board(stile - .02f, .1f, w - stile + .02f, h - .05f, .008f, .7f, 0);
        for (int i = 1; i < rows.Length - 1; i += 2)
            foreach (var (a, b) in ((float, float)[])[(stile, mid - .05f), (mid + .05f, w - stile)])
                Board(a + .016f, rows[i] + .016f, b - .016f, rows[i + 1] - .016f, .021f, 1.02f, .016f);
        // Lock plates and knobs on both sides, three hinges.
        foreach (float s in (float[])[-1, 1])
        {
            m.Box(Stuff.Brass, new(w - .085f, .9f, MathF.Min(s * half, s * (half + .005f))), new(w - .035f, 1.13f, MathF.Max(s * half, s * (half + .005f))), Gilt, .002f);
            var turn = CreateRotationX(s * PI / 2);
            var knob = new List<Vector3>();
            var size = new List<float>();
            foreach (var (r, z) in ((float, float)[])[(.012f, 0), (.011f, .03f), (.024f, .038f), (.031f, .052f), (.029f, .066f), (.016f, .076f), (.001f, .078f)]) { knob.Add(new(w - .06f, 1.05f, s * (half + z))); size.Add(r); }
            m.Tube(Stuff.Brass, knob.ToArray(), size.ToArray(), 16, Gilt);
            m.Box(Stuff.Soot, new(w - .064f, .935f, MathF.Min(s * half, s * (half + .0065f))), new(w - .056f, .965f, MathF.Max(s * half, s * (half + .0065f))), new(.005f));
        }
        foreach (float y in (float[])[.25f, high / 2, high - .3f]) m.Tube(Stuff.Brass, [new(0, y - .05f, .026f), new(0, y + .05f, .026f)], [.009f, .009f], 8, Gilt);
        return (m.Single(Stuff.Walnut), m.Single(Stuff.Brass));
    }

    /// <summary>A key as long as a hand. It lies along X.</summary>
    public static Mesh Key(Joiner m, int number)
    {
        m.Zone = Zone.Hall;
        var tone = number switch { 0 => Joiner.Tone(0x8a8580), 1 => Joiner.Tone(0xd8a850), _ => Joiner.Tone(0xd8dce0) };
        var ring = new Vector3[17];
        var thick = new float[17];
        for (int i = 0; i <= 16; i++) (ring[i], thick[i]) = (new(-.062f + .022f * Cos(i * Tau / 16), 0, .017f * Sin(i * Tau / 16) * (number == 1 ? 1.3f : 1)), .0042f);
        m.Tube(Stuff.Brass, ring, thick, 8, tone);
        m.Tube(Stuff.Brass, [new(-.042f, 0, 0), new(-.036f, 0, 0), new(-.034f, 0, 0), new(-.03f, 0, 0), new(-.028f, 0, 0), new(.06f, 0, 0)], [.005f, .005f, .0085f, .0085f, .0045f, .0045f], 10, tone);
        m.Box(Stuff.Brass, new(.032f, -.002f, 0), new(.054f, .002f, .024f), tone, .0006f);
        if (number > 0) m.Box(Stuff.Brass, new(.041f, -.0025f, .008f), new(.045f, .0025f, .026f), tone * .2f);
        return m.Single(Stuff.Brass);
    }
}
