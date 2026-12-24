using System.Numerics;
using System.Text;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>Turns the glyphs of a font into outlines with holes.</summary>
internal static class SolidText
{
    public static Outline[] Outlines(string text, Font font, float size, bool centered, int steps)
    {
        double scale = size / (double)font.UnitsPerEm, line = 0;
        var outlines = new List<Outline>();
        foreach (var row in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var glyphs = new List<(int Glyph, double X)>();
            double pen = 0;
            int before = -1;
            foreach (var rune in row.EnumerateRunes())
            {
                int glyph = font.GlyphIndex(rune.Value);
                if (before >= 0) pen += font.Kerning(before, glyph);
                glyphs.Add((glyph, pen));
                pen += font.Advance(glyph);
                before = glyph;
            }
            foreach (var (glyph, x) in glyphs)
                outlines.AddRange(Glyph(font.Outline(glyph), new Vector2D(x - (centered ? pen / 2 : 0), line), scale, steps));
            line -= font.Ascender - font.Descender + font.LineGap;
        }
        return [.. outlines];
    }

    private static IEnumerable<Outline> Glyph(GlyphOutline glyph, Vector2D origin, double scale, int steps)
    {
        var loops = new List<OutlineLoop>();
        var edges = new List<OutlineEdge>();
        Vector2D pen = default;
        int at = 0;
        Vector2D Next() => (new Vector2D(glyph.Points[at++], glyph.Points[at++]) + origin) * scale;
        void Close()
        {
            if (edges.Count > 1) loops.Add(new([.. edges], true, 30));
            edges.Clear();
        }
        foreach (byte verb in glyph.Verbs)
        {
            if (verb == GlyphOutline.Move)
            {
                Close();
                pen = Next();
                continue;
            }
            Vector2D a = pen, b = a, c = a;
            if (verb == GlyphOutline.Quad)
            {
                // The same curve as a cubic one.
                var middle = Next();
                pen = Next();
                (b, c) = (a + (middle - a) * (2 / 3.0), pen + (middle - pen) * (2 / 3.0));
            }
            else
            {
                if (verb == GlyphOutline.Cubic) (b, c) = (Next(), Next());
                pen = Next();
            }
            if (pen == a) continue;
            edges.Add(verb == GlyphOutline.Line ? OutlineEdge.Line(a, pen) : OutlineEdge.Cubic(a, b, c, pen, steps));
        }
        Close();

        // Fonts disagree about which way outer loops run, so go by what lies inside what. A loop that runs the same way as
        // the one around it adds nothing to a filled letter.
        var shapes = loops.Where(l => l.Area != 0).OrderByDescending(l => Math.Abs(l.Area))
            .Select(l => (Loop: l, Points: l.Flatten(1), Holes: new List<OutlineLoop>())).ToList();
        var solid = new List<(OutlineLoop Loop, OutlinePoint[] Points, List<OutlineLoop> Holes)>();
        var holes = new List<(OutlineLoop Loop, OutlinePoint[] Points, int Owner)>();
        foreach (var shape in shapes)
        {
            int owner = solid.FindLastIndex(s => Inside(shape.Points, s.Points));
            int hole = holes.FindLastIndex(h => Inside(shape.Points, h.Points));
            if (owner < 0 || hole >= 0 && holes[hole].Owner == owner) solid.Add(shape);
            else if (shape.Loop.Area > 0 != solid[owner].Loop.Area > 0)
            {
                solid[owner].Holes.Add(shape.Loop);
                holes.Add((shape.Loop, shape.Points, owner));
            }
        }
        return solid.Select(s => Outline.From(s.Loop, [.. s.Holes]));
    }

    // Loops of one letter do not cross in practice, so most corners decide.
    private static bool Inside(OutlinePoint[] inner, OutlinePoint[] outer)
    {
        int inside = 0;
        foreach (var p in inner)
        {
            bool odd = false;
            for (int i = 0; i < outer.Length; i++)
            {
                var (a, b) = (outer[i], outer[(i + 1) % outer.Length]);
                if (a.Y > p.Y != b.Y > p.Y && p.X < a.X + (p.Y - a.Y) / (b.Y - a.Y) * (b.X - a.X)) odd = !odd;
            }
            if (odd) inside++;
        }
        return 2 * inside > inner.Length;
    }
}
