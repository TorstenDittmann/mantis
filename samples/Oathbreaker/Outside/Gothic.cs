using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A kit for the parts of the castle that nobody reaches: towers, spires, buttresses, windows. Walls carry metres in their UV, on which
/// the surface paints courses. Everything is built in the frame <see cref="Place"/>, with angles counted from +Z toward +X.
/// </summary>
internal sealed class Gothic
{
    public readonly Shape Walls = new(), Roofs = new(), Dark = new(), Glow = new();
    public Matrix4x4 Place = Matrix4x4.Identity;
    private Dice _dice = new(77);
    private int _part;

    public static Vector2 Turned(float angle, float r) => new(Sin(angle) * r, Cos(angle) * r);
    private Vector3 At(Vector3 p) => Vector3.Transform(p, Place);
    private Vector4 Skin(float open, float edge = .5f) => new Skin(open, edge, (_part * .618034f) % 1).Color;

    private void Face(Shape shape, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float low, float high, float along)
    {
        float wide = Vector3.Distance(a, b); var n = Vector3.Cross(b - a, d - a) + Vector3.Cross(d - c, b - c); if (n.LengthSquared() < 1e-12f) return;
        n = Vector3.Normalize(Vector3.TransformNormal(n, Place)); var l = Skin(low); var h = Skin(high);
        shape.Quad(shape.Add(At(a), n, l, new(along, a.Y)), shape.Add(At(b), n, l, new(along + wide, b.Y)), shape.Add(At(c), n, h, new(along + wide, c.Y)), shape.Add(At(d), n, h, new(along, d.Y)));
    }

    /// <summary>A box between two corners.</summary>
    public void Box(Vector3 low, Vector3 high, float open = 1, Shape? into = null)
    {
        _part++; var s = into ?? Walls; Vector3 P(int x, int y, int z) => new(x == 0 ? low.X : high.X, y == 0 ? low.Y : high.Y, z == 0 ? low.Z : high.Z); float a = open * .8f, w = high.X - low.X, d = high.Z - low.Z;
        Face(s, P(0, 0, 1), P(1, 0, 1), P(1, 1, 1), P(0, 1, 1), a, open, 0); Face(s, P(1, 0, 1), P(1, 0, 0), P(1, 1, 0), P(1, 1, 1), a, open, w); Face(s, P(1, 0, 0), P(0, 0, 0), P(0, 1, 0), P(1, 1, 0), a, open, w + d); Face(s, P(0, 0, 0), P(0, 0, 1), P(0, 1, 1), P(0, 1, 0), a, open, 2 * w + d);
        Face(s, P(0, 1, 1), P(1, 1, 1), P(1, 1, 0), P(0, 1, 0), open, open, 0); Face(s, P(0, 0, 0), P(1, 0, 0), P(1, 0, 1), P(0, 0, 1), a * .5f, a * .5f, 0);
    }

    /// <summary>One plane of a roof, from the ridge down one side, along the eaves and up again.</summary>
    public void Plane(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { _part++; Face(Roofs, b, c, d, a, .9f, 1, b.X); }

    /// <summary>A beam between two points with its own section, for ribs, rafters and struts.</summary>
    public void Beam(Vector3 a, Vector3 b, float wide, float tall, Shape? into = null, float open = .9f)
    {
        _part++; var s = into ?? Walls; var d = Vector3.Normalize(b - a); var side = Vector3.Cross(d, Abs(d.Y) > .95f ? Vector3.UnitZ : Vector3.UnitY); side = Vector3.Normalize(side) * wide / 2; var up = Vector3.Normalize(Vector3.Cross(side, d)) * tall / 2; float l = Vector3.Distance(a, b);
        void Side(Vector3 p, Vector3 q) { Face(s, a + p, b + p, b + q, a + q, open * .8f, open, 0); }
        Side(side - up, side + up); Side(side + up, -side + up); Side(-side + up, -side - up); Side(-side - up, side - up);
        Face(s, a - side - up, a + side - up, a + side + up, a - side + up, open, open, l); Face(s, b + side - up, b - side - up, b - side + up, b + side + up, open, open, l);
    }

    /// <summary>A prism over a regular plan that may taper and stand turned.</summary>
    public void Drum(Vector2 at, int sides, float low, float high, float r0, float r1, float turn = 0, bool cap = false, Shape? into = null, float open0 = .85f, float open1 = 1)
    {
        _part++; var s = into ?? Walls; float along = 0;
        for (int j = 0; j < sides; j++)
        {
            float a = turn + j * Tau / sides, b = turn + (j + 1) * Tau / sides; Vector3 P(float t, float r, float y) { var q = at + Turned(t, r); return new(q.X, y, q.Y); }
            Face(s, P(a, r0, low), P(b, r0, low), P(b, r1, high), P(a, r1, high), open0, open1, along); along += 2 * r0 * Sin(PI / sides);
            if (cap && r1 > .01f) { var n = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, Place)); s.Triangle(s.Add(At(new(at.X, high, at.Y)), n, Skin(open1), default), s.Add(At(P(a, r1, high)), n, Skin(open1), new(1, 0)), s.Add(At(P(b, r1, high)), n, Skin(open1), new(0, 1))); }
        }
    }

    /// <summary>A thorn: a small spike that leaves a ridge outwards and curls up.</summary>
    private void Thorn(Vector3 at, Vector3 outward, float size, Shape s)
    {
        var tip = at + outward * size + new Vector3(0, size * .9f, 0); var side = Vector3.Normalize(Vector3.Cross(outward, Vector3.UnitY)) * size * .26f; var up = new Vector3(0, size * .55f, 0);
        void T(Vector3 a, Vector3 b, Vector3 c) { var n = Vector3.Normalize(Vector3.TransformNormal(Vector3.Cross(b - a, c - a), Place)); var k = Skin(.9f, .8f); s.Triangle(s.Add(At(a), n, k), s.Add(At(b), n, k), s.Add(At(c), n, k)); }
        T(at - side, at + side, tip); T(at + side, at + up, tip); T(at + up, at - side, tip);
    }

    /// <summary>A steep roof over a regular plan: it flares at the eaves, thorns climb its ridges and a finial ends it.</summary>
    public void Spire(Vector2 at, int sides, float low, float tall, float r, float turn = 0, float thorns = 0, float lean = 0, bool stone = false, float cut = 1)
    {
        var s = stone ? Walls : Roofs; ReadOnlySpan<(float H, float R)> line = [(0, 1), (.06f, .86f), (.30f, .58f), (.64f, .27f), (1, .012f)]; Vector2 Lean(float h) => at + new Vector2(lean * h * h * tall, 0);
        for (int k = 0; k + 1 < line.Length; k++)
        {
            float h0 = line[k].H, h1 = Min(cut, line[k + 1].H), r1 = float.Lerp(line[k].R, line[k + 1].R, (h1 - h0) / (line[k + 1].H - h0)); if (h1 <= h0) break; _part++;
            for (int j = 0; j < sides; j++)
            {
                float a = turn + j * Tau / sides, b = turn + (j + 1) * Tau / sides; Vector3 P(float t, float q, float h) { var m = Lean(h) + Turned(t, q * r); return new(m.X, low + h * tall, m.Y); }
                Face(s, P(a, line[k].R, h0), P(b, line[k].R, h0), P(b, r1, h1), P(a, r1, h1), .95f, 1, j * r);
            }
        }
        if (thorns > 0)
            for (float h = .1f; h < Min(cut, .97f); h += thorns * 2.4f / tall)
            {
                int k = 0; while (line[k + 1].H < h) k++; float q = float.Lerp(line[k].R, line[k + 1].R, (h - line[k].H) / (line[k + 1].H - line[k].H)) * r;
                for (int j = 0; j < sides; j++) { var o = Turned(turn + j * Tau / sides, 1); var m = Lean(h) + o * q; Thorn(new(m.X, low + h * tall, m.Y), new(o.X, 0, o.Y), thorns * (1 - .4f * h), Walls); }
            }
        if (cut >= 1) { var m = Lean(1); float f = Math.Clamp(r * .16f, .10f, .42f); Drum(m, 4, low + tall - f, low + tall + f * .6f, f * .3f, f, PI / 4); Drum(m, 4, low + tall + f * .6f, low + tall + f * 1.6f, f, f * .25f, PI / 4); Drum(m, 4, low + tall + f * 1.6f, low + tall + f * 6, f * .25f, .01f, PI / 4); }
    }

    /// <summary>A square pier that ends in four little gables and a thorny spike.</summary>
    public void Pinnacle(Vector3 foot, float wide, float shaft, float spike, float turn = PI / 4, float thorns = .22f)
    {
        var at = new Vector2(foot.X, foot.Z); float r = wide * .7071f; Drum(at, 4, foot.Y, foot.Y + shaft, r, r, turn); Drum(at, 4, foot.Y + shaft - wide * .12f, foot.Y + shaft + wide * .1f, r * 1.22f, r * 1.22f, turn, true);
        for (int k = 0; k < 4; k++)
        {
            var o = Turned(turn + PI / 4 + k * PI / 2, wide * .56f); var side = new Vector3(o.Y, 0, -o.X); var m = new Vector3(foot.X + o.X, foot.Y + shaft + wide * .1f, foot.Z + o.Y); _part++;
            var a = m - side; var b = m + side; var c = m + new Vector3(0, wide * 1.15f, 0); var n = Vector3.Normalize(Vector3.TransformNormal(new(o.X, 0, o.Y), Place)); var l = Skin(.9f); Walls.Triangle(Walls.Add(At(a), n, l, new(0, a.Y)), Walls.Add(At(b), n, l, new(wide, b.Y)), Walls.Add(At(c), n, l, new(wide / 2, c.Y)));
            var back = new Vector3(foot.X, m.Y + wide * 1.15f, foot.Z); Face(Walls, b, new(foot.X, m.Y, foot.Z), back, c, 1, 1, 0); Face(Walls, new(foot.X, m.Y, foot.Z), a, c, back, 1, 1, 0);
        }
        Spire(at, 4, foot.Y + shaft + wide * .1f, spike, wide * .55f, turn, thorns, stone: true);
    }

    /// <summary>A pointed window with bars and a frame that stands out of the wall. The middle of its sill is <paramref name="sill"/>.</summary>
    public void Window(Vector3 sill, Vector3 outward, float wide, float tall, int lights = 2, float frame = .28f, Shape? pane = null, float deep = .30f)
    {
        _part++; var along = Vector3.Cross(Vector3.UnitY, outward); float half = wide / 2, spring = Max(.1f, tall - wide * .95f); const int bends = 6;
        // The outline from the foot on the left over the point to the foot on the right.
        var line = new List<Vector2> { new(-half, 0) }; for (int k = 0; k <= bends; k++) { float t = k / (float)bends; line.Add(new(-half * (1 - Pow(t, 1.7f)), spring + (tall - spring) * t)); } for (int k = bends - 1; k >= 0; k--) { float t = k / (float)bends; line.Add(new(half * (1 - Pow(t, 1.7f)), spring + (tall - spring) * t)); } line.Add(new(half, 0));
        Vector3 P(Vector2 p, float d) => sill + along * p.X + new Vector3(0, p.Y, 0) + outward * d; var into = pane ?? Dark; var no = Vector3.Normalize(Vector3.TransformNormal(outward, Place)); var c = Skin(.25f);
        for (int k = 1; k + 2 < line.Count; k++) into.Triangle(into.Add(At(P(line[0], .03f)), no, c, line[0]), into.Add(At(P(line[k + 1], .03f)), no, c, line[k + 1]), into.Add(At(P(line[k], .03f)), no, c, line[k]));
        into.Triangle(into.Add(At(P(line[0], .03f)), no, c, line[0]), into.Add(At(P(line[^1], .03f)), no, c, line[^1]), into.Add(At(P(line[^2], .03f)), no, c, line[^2]));
        for (int k = 0; k + 1 < line.Count; k++)
        {
            Vector2 a = line[k], b = line[k + 1]; Vector2 Out(Vector2 p) { var d = new Vector2(p.X, Max(0, p.Y - spring) * .8f); return d.LengthSquared() > 1e-6f ? p + Vector2.Normalize(d) * frame : p + new Vector2(0, frame); } var (oa, ob) = (Out(a), Out(b));
            Face(Walls, P(a, deep), P(b, deep), P(ob, deep * .5f), P(oa, deep * .5f), .8f, 1, 0); Face(Walls, P(b, deep), P(a, deep), P(a, 0), P(b, 0), .5f, .2f, 0); Face(Walls, P(oa, deep * .5f), P(ob, deep * .5f), P(ob, 0), P(oa, 0), 1, .7f, 0);
        }
        float bar = Min(.16f, wide * .09f);
        for (int k = 1; k < lights; k++) { float x = -half + wide * k / lights, top = spring + (tall - spring) * Pow(1 - Abs(x) / half, .6f) * .92f; var m = P(new(x, 0), deep * .45f); Slab(m, along, outward, bar, top, deep * .8f); }
        if (lights > 1) { float y = spring * .52f; Slab(P(new(0, y), deep * .4f), along, outward, wide, bar, deep * .6f); if (spring > 3) Slab(P(new(0, spring), deep * .4f), along, outward, wide, bar, deep * .6f); }
        Slab(P(new(0, -frame * .7f), deep * .5f), along, outward, wide + frame * 2.4f, frame * .7f, deep * 1.7f);
    }
    // A small upright board: its foot's middle, its width along the wall, its height and its depth.
    private void Slab(Vector3 foot, Vector3 along, Vector3 outward, float wide, float tall, float deep)
    {
        var a = along * wide / 2; var o = outward * deep / 2; var u = new Vector3(0, tall, 0);
        Face(Walls, foot - a + o, foot + a + o, foot + a + o + u, foot - a + o + u, .8f, 1, 0); Face(Walls, foot + a + o, foot + a - o, foot + a - o + u, foot + a + o + u, .6f, .8f, 0); Face(Walls, foot - a - o, foot - a + o, foot - a + o + u, foot - a - o + u, .6f, .8f, 0);
        Face(Walls, foot - a + o + u, foot + a + o + u, foot + a - o + u, foot - a - o + u, 1, 1, 0); Face(Walls, foot - a - o, foot + a - o, foot + a + o, foot - a + o, .4f, .4f, 0);
    }

    /// <summary>Corbels, a parapet and its teeth around a regular plan.</summary>
    public void Crown(Vector2 at, int sides, float low, float r, float over, float tall, float turn = 0, float tooth = 1.1f, float loss = .1f)
    {
        float side = 2 * (r + over) * Sin(PI / sides);
        Drum(at, sides, low, low + tall * .35f, r, r + over, turn, open0: .55f, open1: .8f); Drum(at, sides, low + tall * .35f, low + tall, r + over, r + over, turn, true);
        for (int j = 0; j < sides; j++)
        {
            float a = turn + (j + .5f) * Tau / sides, apothem = (r + over) * Cos(PI / sides); var o = Turned(a, 1); var along = new Vector3(o.Y, 0, -o.X); var outward = new Vector3(o.X, 0, o.Y); int n = Math.Max(1, (int)(side / (tooth * 1.75f)));
            for (int k = 0; k < n; k++)
            {
                float x = side * ((k + .5f) / n - .5f); var m = new Vector3(at.X, 0, at.Y) + outward * (apothem - .25f) + along * x; float t = tooth * (_dice.Chance(loss) ? .35f : 1) * _dice.Range(.92f, 1.06f);
                _part++; Slab(m with { Y = low + tall }, along, outward, Min(tooth, side / n * .62f), t, .5f); Slab(m with { Y = low + tall + t }, along, outward, Min(tooth, side / n * .62f) + .16f, .12f, .7f);
            }
            int corbels = Math.Max(2, (int)(side / .95f)); for (int k = 0; k < corbels; k++) { float x = side * ((k + .5f) / corbels - .5f); _part++; Slab(new Vector3(at.X, low - tall * .28f, at.Y) + outward * (r * Cos(PI / sides) + over * .35f) + along * x, along, outward, .34f, tall * .55f, over * 1.1f); }
        }
    }

    /// <summary>A tower with a battered foot, string courses, slits, a crown and perhaps a spire.</summary>
    public void Tower(Vector2 at, float r, float low, float high, float spire, int sides = 12, float turn = 0, float over = .55f, float storey = 9, float thorns = .4f, float foot = 1.16f, float loss = .1f, int openings = 3, float cut = 1)
    {
        float crown = Math.Clamp(r * .42f, .9f, 2.6f), body = high - crown; Drum(at, sides, low, low + (body - low) * .22f, r * foot, r * 1.02f, turn, open0: .5f, open1: .9f); Drum(at, sides, low + (body - low) * .22f, body, r * 1.02f, r, turn);
        float side = 2 * r * Sin(PI / sides); int level = 0;
        for (float y = body - storey; y > low + 3; y -= storey, level++)
        {
            Drum(at, sides, y, y + .35f, r * 1.02f, r * 1.02f + .28f, turn, open0: .6f); Drum(at, sides, y + .35f, y + .62f, r * 1.02f + .28f, r * 1.02f, turn);
            for (int j = level % 2; j < sides; j += Math.Max(1, sides / Math.Max(1, openings * 2)))
            {
                float a = turn + (j + .5f) * Tau / sides; var o = Turned(a, 1); float w = Math.Clamp(side * .34f, .45f, 1.5f), h = Min(storey * .55f, w * 3.6f); Window(new(at.X + o.X * r * 1.015f * Cos(PI / sides), y + 1.6f, at.Y + o.Y * r * 1.015f * Cos(PI / sides)), new(o.X, 0, o.Y), w, h, w > .9f ? 2 : 1, .2f);
            }
        }
        Crown(at, sides, body, r, over, crown, turn, Math.Clamp(r * .24f, .5f, 1.3f), loss);
        if (spire > 0) { Drum(at, sides, high, high + .6f, r * .9f, r * .9f, turn); Spire(at, sides, high + .4f, spire, r * .98f, turn, thorns, cut: cut); }
    }

    /// <summary>A pier that steps back in stages against a wall and carries a pinnacle.</summary>
    public void Buttress(Vector3 foot, Vector3 outward, float wide, float deep, float tall, float pinnacle, int stages = 3)
    {
        var along = Vector3.Cross(Vector3.UnitY, outward); float y = foot.Y;
        for (int k = 0; k < stages; k++)
        {
            float t = tall / stages, d = deep * (1 - .27f * k), next = k + 1 < stages ? deep * (1 - .27f * (k + 1)) : d; _part++; var m = foot with { Y = y } + outward * d / 2; Slab(m, along, outward, wide, t, d);
            // The step sheds rain.
            var a = foot with { Y = y + t } - along * wide / 2; var b = foot with { Y = y + t } + along * wide / 2; float lift = (d - next) * 1.5f; if (k + 1 < stages) Face(Walls, a + outward * (d + .08f), b + outward * (d + .08f), b + outward * next + new Vector3(0, lift, 0), a + outward * next + new Vector3(0, lift, 0), 1, 1, 0);
            y += t;
        }
        if (pinnacle > 0) Pinnacle(foot with { Y = y } + outward * deep * .30f, wide * .8f, pinnacle * .35f, pinnacle, Atan2(outward.X, outward.Z) + PI / 4, .2f + .02f * pinnacle);
    }

    /// <summary>Half an arch that leans on a wall: from a pier's head to a higher point.</summary>
    public void Flyer(Vector3 pier, Vector3 wall, float wide, float tall, float sag = .35f, int bends = 8)
    {
        var flat = new Vector3(wall.X - pier.X, 0, wall.Z - pier.Z); float run = flat.Length(); flat /= run; var side = Vector3.Cross(flat, Vector3.UnitY) * wide / 2; _part++;
        Vector3 Low(float t) => pier + flat * run * t + new Vector3(0, (wall.Y - pier.Y) * t + run * sag * (Sin(t * PI * .5f) - t) - tall * (1 - .35f * Sin(t * PI)), 0); Vector3 High(float t) => pier + flat * run * t + new Vector3(0, (wall.Y - pier.Y) * t, 0);
        for (int k = 0; k < bends; k++)
        {
            float s = k / (float)bends, t = (k + 1) / (float)bends; Vector3 a = Low(s), b = Low(t), c = High(t), d = High(s);
            Face(Walls, a + side, b + side, c + side, d + side, .8f, 1, run * s); Face(Walls, b - side, a - side, d - side, c - side, .8f, 1, run * s); Face(Walls, d + side * 1.3f, c + side * 1.3f, c - side * 1.3f, d - side * 1.3f, 1, 1, 0); Face(Walls, a - side, b - side, b + side, a + side, .5f, .5f, 0);
        }
    }

    /// <summary>
    /// A long hall with buttresses, windows and a steep roof, from one gable to the other along the ground. The holes are parts of its length
    /// where the roof has fallen in and only rafters stand.
    /// </summary>
    public void Hall(Vector3 a, Vector3 b, float wide, float eaves, float ridge, int bays, bool left = true, bool right = true, float buttress = 1.6f, params ReadOnlySpan<Vector2> holes)
    {
        var d = b - a; float run = d.Length(); d /= run; var side = Vector3.Cross(d, Vector3.UnitY) * wide / 2; float bottom = a.Y; Vector3 P(float t, float s, float y) => new Vector3(a.X, y, a.Z) + d * t + side * s; _part++;
        Face(Walls, P(0, 1, bottom), P(run, 1, bottom), P(run, 1, eaves), P(0, 1, eaves), .6f, 1, 0); Face(Walls, P(run, -1, bottom), P(0, -1, bottom), P(0, -1, eaves), P(run, -1, eaves), .6f, 1, 0);
        foreach (float t in (float[])[0, run]) { int f = t == 0 ? 1 : -1; Face(Walls, P(t, -f, bottom), P(t, f, bottom), P(t, f, eaves), P(t, -f, eaves), .6f, 1, 0); Face(Walls, P(t, -f, eaves), P(t, f, eaves), P(t, 0, ridge), P(t, 0, ridge), 1, 1, 0); }
        int strips = Math.Max(8, (int)(run / 1.1f));
        for (int k = 0; k < strips; k++)
        {
            float s = run * k / strips, t = run * (k + 1) / strips, m = (k + .5f) / strips; bool gone = false; foreach (var h in holes) gone |= m > h.X && m < h.Y; float o = 1.09f, low = eaves - (ridge - eaves) * .06f;
            if (gone) { Beam(P(s, 1, eaves), P(s, 0, ridge), .22f, .3f, Roofs); Beam(P(s, -1, eaves), P(s, 0, ridge), .22f, .3f, Roofs); if (_dice.Chance(.6f)) continue; o = 1.09f; if (_dice.Chance(.5f)) { Face(Roofs, P(s, o, low), P(t, o, low), P(t, .5f, (eaves + ridge) / 2), P(s, .55f, (eaves + ridge) / 2 - .4f), 1, 1, s); continue; } continue; }
            Face(Roofs, P(s, o, low), P(t, o, low), P(t, 0, ridge), P(s, 0, ridge), .95f, 1, s); Face(Roofs, P(t, -o, low), P(s, -o, low), P(s, 0, ridge), P(t, 0, ridge), .95f, 1, s);
            Thorn(P((s + t) / 2, 0, ridge - .1f), d * .01f + Vector3.Normalize(side) * .02f, .75f, Walls);
        }
        for (int k = 0; k <= bays; k++)
        {
            float t = run * k / bays;
            foreach (int f in (int[])[-1, 1])
            {
                if (f < 0 ? !left : !right) continue; var o = Vector3.Normalize(side) * f; float inset = k == 0 ? .8f : k == bays ? -.8f : 0; if (buttress > 0) Buttress(P(t + inset, f, bottom), o, 1.3f, buttress, eaves - bottom - .8f, 3.6f);
                if (k < bays) { float bay = run / bays, w = Min(bay * .42f, 2.6f); Window(P(t + bay / 2, f, eaves - Min(eaves - bottom, 13) * .82f), o, w, Min(eaves - bottom, 13) * .70f, 3, .3f); }
            }
        }
    }
}
