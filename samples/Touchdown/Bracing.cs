using static MantisProject.Pieces;
using F = MantisProject.Pieces.Frame;

namespace MantisProject;

/// <summary>Divides finished buildings into the sections that hold or fall as one.</summary>
public sealed partial class Works
{
    /// <summary>
    /// A timber house: two or three stretches of roof on each side, wall panels by storey, a porch and a chimney.
    /// One that is badly anchored slides off its foundation before it opens.
    /// </summary>
    void BraceHouse(int first, int id, Vector3 at, Quaternion q, float length, float depth, int floors, float hold, bool slides)
    {
        Vector3 X = Vector3.Transform(Vector3.UnitX, q), Z = Vector3.Transform(Vector3.UnitZ, q), Y = Vector3.UnitY; var back = Quaternion.Conjugate(q);
        float l = length * .5f, d = depth * .5f, f = .45f, storey = 2.75f, eave = f + floors * storey, rise = d * .66f; Vector3 P(float x, float y, float z) => at + X * x + Y * y + Z * z;
        int columns = length > 11 ? 3 : 2; var roof = new Section[columns, 2]; var wall = new Section?[floors, 6]; bool halves = Dice.Next() < .55f;
        for (int c = 0; c < columns; c++) for (int s = 0; s < 2; s++)
        {
            float z = s == 0 ? 1 : -1; roof[c, s] = Pieces.NewSection(F.Roof, id, P(-l + length * (c + .5f) / columns, eave + rise, 0), X, Vector3.Normalize(Y * d + Z * (z * rise)), 2700 * hold);
        }
        // 0 and 1 front, 2 and 3 back, 4 right, 5 left. A long wall may fall in two halves.
        for (int k = 0; k < floors; k++) for (int w = 0; w < 6; w++)
        {
            if (!halves && w is 1 or 3) { wall[k, w] = wall[k, w - 1]; continue; }
            float y = f + k * storey; var (foot, axis, outward) = w switch { < 2 => (P(0, y, d), X, Z), < 4 => (P(0, y, -d), -X, -Z), 4 => (P(l, y, 0), -Z, X), _ => (P(-l, y, 0), Z, -X) };
            var s = wall[k, w] = Pieces.NewSection(F.Timber, id, foot, axis, outward, (k == 0 ? 3500 : 3000) * hold * (w < 4 ? 1 : 1.12f)); if (k > 0) s.Under.Add(wall[k - 1, w]!);
            foreach (var r in roof) s.Brace.Add(r);
        }
        for (int c = 0; c < columns; c++) for (int s = 0; s < 2; s++) { roof[c, s].Under.Add(wall[floors - 1, s * 2 + (c * 2 >= columns ? 1 : 0)]!); if (floors > 1) roof[c, s].Under.Add(wall[0, s * 2]!); }
        var porch = Pieces.NewSection(F.Roof, id, P(0, f + 2.35f, d + .1f), X, Vector3.Normalize(Y + Z * .25f), 1500 * hold);
        var stack = Pieces.NewSection(F.Masonry, id, P(0, eave + rise * .3f, 0), X, Z, 3300 * hold); foreach (var r in roof) stack.Under.Add(r);
        var whole = slides ? Pieces.NewSection(F.Whole, id, P(0, f, 0), X, Z, 2150 * hold) : null;
        for (int i = first; i < Pieces.Count; i++)
        {
            ref var p = ref Pieces.All[i]; if (p.Strength > 1e8f) continue; if (p.Inside) { if (whole != null) { p.Panel = 0; Pieces.Join(whole, i); } continue; } var o = Vector3.Transform(p.At - at, back); var look = (Stuff)p.Look; Section? s;
            if (look == Stuff.Brick) { s = stack; if (stack.Parts.Count == 0) stack.Foot = p.At - Y * .27f; }
            else if (o.Z > d + .3f && o.Y < eave - .3f) s = porch;
            else if (Abs(o.X) > l - .16f && o.Y > eave && Abs(o.X) < l + .1f && look is Stuff.Siding or Stuff.Clapboard) s = wall[floors - 1, o.X > 0 ? 4 : 5];
            else if (o.Y > eave - .2f) s = roof[Math.Clamp((int)((o.X + l) / length * columns), 0, columns - 1), Abs(o.Z) < .2f ? i & 1 : o.Z > 0 ? 0 : 1];
            else
            {
                int k = Math.Clamp((int)((o.Y - f) / storey), 0, floors - 1); float zs = d - Abs(o.Z), xs = l - Abs(o.X); if (Min(zs, xs) > .34f) { p.Panel = 0; if (whole != null) Pieces.Join(whole, i); continue; }
                int w = zs < xs ? (o.Z > 0 ? 0 : 2) + (o.X * (o.Z > 0 ? 1 : -1) > 0 ? 1 : 0) : o.X > 0 ? 4 : 5; s = wall[k, w];
            }
            // Shingles strip one by one in a few places. The rest of the skin stays on its panel.
            float h = Dice.Next(); p.Strength *= look == Stuff.Roof ? (h < .22f ? .95f : 2.6f) : look is Stuff.Siding or Stuff.Clapboard ? (h < .08f ? 1 : 2.4f) : look is Stuff.Glass or Stuff.Clear ? 1 : 2.6f;
            if (whole != null) { p.Panel = (int)s!.Kind << 8 | s.Id - whole.Id + 60; Pieces.Join(whole, i); } else Pieces.Join(s!, i);
        }
        if (whole != null) foreach (var s in Pieces.Sections) if (s.Building == id && s != whole) s.Under.Clear();
    }

    /// <summary>A brick shop: a parapet in lengths, one block of wall per storey, floors and a flat roof that drop between them.</summary>
    void BraceShop(int first, int id, Vector3 at, Vector3 x, Vector3 n, float width, float depth, int floors, float top, float hold)
    {
        const float ground = 3.9f, storey = 3.3f; var Y = Vector3.UnitY; Vector3 P(float u, float v, float back) => at + x * u + Y * v - n * back;
        var all = new Dictionary<(int Side, int Level, int Part), Section>(); int deep = Math.Max(2, (int)(depth / 5)), wide = width > 9 ? 3 : 2; float cap = top - 1.35f;
        // Sides: 0 front, 1 right, 2 back, 3 left. Level 9 is the parapet.
        Section Wall(int side, int level, int part)
        {
            if (all.TryGetValue((side, level, part), out var s)) return s;
            float y = level == 9 ? cap : level == 0 ? 0 : ground + (level - 1) * storey; var (foot, axis, outward) = side switch { 0 => (P(0, y, .12f), x, n), 1 => (P(width - .12f, y, 0), -n, x), 2 => (P(0, y, depth - .12f), -x, -n), _ => (P(.12f, y, 0), n, -x) };
            all[(side, level, part)] = s = Pieces.NewSection(F.Masonry, id, foot, axis, outward, (level == 9 ? 2700 : side == 0 ? 4300 - level * 350 : level == 0 ? 2500 + 1500 * Dice.Next() : 3900 - level * 350) * hold); return s;
        }
        var roof = new Section[wide]; for (int i = 0; i < wide; i++) roof[i] = Pieces.NewSection(F.Roof, id, P(0, top - 1, depth - .2f), x, Y, 3000 * hold);
        var decks = Enumerable.Range(0, floors).Select(k => Pieces.NewSection(F.Timber, id, P(0, ground + k * storey, .2f), x, Y, 60000)).ToArray();
        // The shop front carries nothing: it comes down when what stands on it goes, or when the wind is in the shop.
        var fronts = new[] { 0, 1 }.Select(k => Pieces.NewSection(F.Timber, id, P(width * k * .5f, 0, .15f), x, n, 3300 * hold)).ToArray();
        for (int i = first; i < Pieces.Count; i++)
        {
            ref var p = ref Pieces.All[i]; if (p.Strength > 1e8f || p.Inside) continue; var r = p.At - at; float u = Vector3.Dot(r, x), v = r.Y, back = -Vector3.Dot(r, n); var look = (Stuff)p.Look;
            bool brick = look is Stuff.Brick or Stuff.Buff or Stuff.PaintedBrick, inside = u > .3f && u < width - .3f && back > .3f && back < depth - .3f; Section? s = null;
            if (v < ground - .15f && back < .85f && back > -.2f && look is Stuff.Trim or Stuff.Sign or Stuff.Shop or Stuff.Clear && v < ground - .15f && back < .85f) s = fronts[u < width * .5f ? 0 : 1];
            else if (inside && !brick) { if (look is Stuff.Lumber or Stuff.Dark or Stuff.Floor) s = v > top - 1.5f ? roof[Math.Clamp((int)(u / width * wide), 0, wide - 1)] : decks[Math.Clamp((int)Round((v - ground) / storey), 0, floors - 1)]; }
            else if (back < .5f)
            {
                // The shop window, its posts and the awning are light: they go on their own, before the wall above them.
                if (v > cap) s = Wall(0, 9, Math.Clamp((int)(u / width * wide), 0, wide - 1)); else if (v > ground - .2f) s = Wall(0, 1 + (int)((v - ground + .2f) / storey), Math.Clamp((int)(u / width * 2), 0, 1)); else if (brick || look == Stuff.Concrete) s = Wall(0, 0, u < width * .5f ? 0 : 1);
            }
            else { int side = back > depth - .5f ? 2 : u > width * .5f ? 1 : 3; float along = side == 2 ? u / width : back / depth; int parts = side == 2 ? 2 : deep; s = Wall(side, v > cap ? 9 : v < ground ? 0 : 1 + (int)((v - ground) / storey), Math.Clamp((int)(along * parts), 0, parts - 1)); }
            if (s == null) continue;
            if (look is not (Stuff.Glass or Stuff.Shop or Stuff.Clear)) p.Strength *= brick ? 4 : 2.4f; Pieces.Join(s, i);
        }
        foreach (var (key, s) in all)
        {
            foreach (var r in roof) s.Brace.Add(r); int below = key.Level == 9 ? floors - 1 : key.Level - 1; if (below < 0) continue;
            foreach (var (k, o) in all) if (k.Side == key.Side && k.Level == below && (key.Side != 1 && key.Side != 3 || k.Part == key.Part)) s.Under.Add(o);
        }
        foreach (var f in fronts) { foreach (var r in roof) f.Brace.Add(r); foreach (var (key, s) in all) if (key.Side == 0 && key.Level == (floors > 1 ? 1 : 9)) f.Under.Add(s); }
        foreach (var (key, s) in all) if (key.Side is 1 or 3 && key.Level == floors - 1) foreach (var r in roof) r.Under.Add(s);
        for (int k = 0; k < floors; k++) foreach (var (key, s) in all) if (key.Side is 1 or 3 && key.Level == k) decks[k].Under.Add(s);
    }

    /// <summary>A tall frame that leans over its foot as one.</summary>
    public Section Topple(int first, int last, int id, Vector3 foot, float strength, Func<Vector3, bool> within)
    {
        var s = Pieces.NewSection(F.Tower, id, foot, Vector3.UnitX, Vector3.UnitZ, strength);
        for (int i = first; i < last; i++) if (Pieces.All[i].Section == 0 && within(Pieces.All[i].At)) { if ((Stuff)Pieces.All[i].Look != Stuff.Corrugated) Pieces.All[i].Strength *= 4; Pieces.Join(s, i); }
        return s;
    }
}
