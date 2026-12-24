using System.Buffers.Binary;
using System.Numerics;
using System.Text.Json;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class FontTests
{
    internal static string Fixtures => Path.Combine(AppContext.BaseDirectory, "fonts");
    internal static Font Load(string name) => Font.Load(File.ReadAllBytes(Path.Combine(Fixtures, name)));

    internal const string German = "Größenänderung: Äpfel, Öfen & Übungen — Straße";
    internal const string Russian = "Съешь же ещё этих мягких французских булок, да выпей чаю";
    internal const string Chinese = "村庄的夜晚很安静。我们明天早上出发，去山里寻找失落的钟声！";

    public static TheoryData<string> Files => new()
    {
        "NotoSans-Regular.ttf", "NotoSans-Bold.otf", "NotoSans-CondensedBold.woff2", "NotoSans-Regular.woff", "NotoSansSC-Regular.otf"
    };

    // Reference values come from fontTools reading the same files. See tests/fixtures/fonts/README.md.
    [Theory]
    [MemberData(nameof(Files))]
    public void MetricsGlyphsAndOutlinesMatchTheReference(string name)
    {
        using var reference = JsonDocument.Parse(File.ReadAllText(Path.Combine(Fixtures, "reference.json")));
        var expected = reference.RootElement.GetProperty(name);
        var font = Load(name);
        Assert.Equal(expected.GetProperty("unitsPerEm").GetInt32(), font.UnitsPerEm);
        Assert.Equal(expected.GetProperty("weight").GetInt32(), font.Weight);
        Assert.Equal(expected.GetProperty("stretch").GetInt32(), font.Stretch);
        Assert.Equal(expected.GetProperty("glyphs").GetInt32(), font.GlyphCount);
        Assert.Equal(expected.GetProperty("family").GetString(), font.Family);
        bool typo = expected.GetProperty("typo").GetBoolean();
        Assert.Equal(expected.GetProperty(typo ? "typoAscender" : "ascender").GetInt32(), font.Ascender);
        Assert.Equal(expected.GetProperty(typo ? "typoDescender" : "descender").GetInt32(), font.Descender);
        int checkedGlyphs = 0;
        foreach (var entry in expected.GetProperty("chars").EnumerateObject())
        {
            int codepoint = char.ConvertToUtf32(entry.Name, 0);
            var glyph = entry.Value;
            int index = font.GlyphIndex(codepoint);
            Assert.Equal(glyph.GetProperty("glyph").GetInt32(), index);
            Assert.Equal(glyph.GetProperty("advance").GetInt32(), font.Advance(index));
            var outline = font.Outline(index);
            if (glyph.GetProperty("bounds").ValueKind == JsonValueKind.Null)
            {
                Assert.True(outline.IsEmpty, entry.Name);
                continue;
            }
            var bounds = glyph.GetProperty("bounds").EnumerateArray().Select(b => b.GetSingle()).ToArray();
            Assert.Equal(bounds[0], outline.MinX, .01f);
            Assert.Equal(bounds[1], outline.MinY, .01f);
            Assert.Equal(bounds[2], outline.MaxX, .01f);
            Assert.Equal(bounds[3], outline.MaxY, .01f);
            // The exact area rasterizer at one texel per unit reproduces the outline's area.
            float area = MathF.Abs(glyph.GetProperty("area").GetSingle());
            float scale = 64f / font.UnitsPerEm;
            var field = GlyphRaster.Flatten(outline, scale, -outline.MinX * scale + 2, outline.MaxY * scale + 2);
            int width = (int)MathF.Ceiling((outline.MaxX - outline.MinX) * scale) + 4;
            int height = (int)MathF.Ceiling((outline.MaxY - outline.MinY) * scale) + 4;
            float covered = GlyphRaster.Coverage(field, width, height).Sum() / (scale * scale);
            Assert.InRange(covered, area * .97f - 40, area * 1.03f + 40);
            checkedGlyphs++;
        }
        Assert.True(checkedGlyphs > 40, $"{checkedGlyphs} glyphs");
    }

    // Fonts cut from a variable font keep strokes that overlap. The edges inside other strokes used to show as seams.
    [Theory]
    [InlineData(1f)]
    [InlineData(.73f)]
    public void StrokesThatOverlapLeaveNoSeams(float scale)
    {
        static void Bar(GlyphOutline o, float x0, float y0, float x1, float y1, float lean = 0)
        {
            o.MoveTo(x0, y0);
            o.LineTo(x0 + lean, y1);
            o.LineTo(x1 + lean, y1);
            o.LineTo(x1, y0);
            o.Close();
        }
        var overlapping = new GlyphOutline();
        Bar(overlapping, 20, 0, 40, 60);
        Bar(overlapping, 0, 20, 60, 40);
        // On top of the crossbar's end, with common edges.
        Bar(overlapping, 40, 30, 60, 40);
        var merged = new GlyphOutline();
        merged.MoveTo(20, 0);
        foreach (var (x, y) in ((float, float)[])[(20, 20), (0, 20), (0, 40), (20, 40), (20, 60), (40, 60), (40, 40), (60, 40), (60, 20), (40, 20), (40, 0)])
            merged.LineTo(x, y);
        merged.Close();
        var (a, b) = (GlyphRaster.Render(overlapping, scale)!.Value, GlyphRaster.Render(merged, scale)!.Value);
        Assert.Equal((b.Width, b.Height, b.Left, b.Top), (a.Width, a.Height, a.Left, a.Top));
        // Pixels that a corner of two strokes covers in part differ a little.
        for (int i = 0; i < a.Values.Length; i++) Assert.InRange(a.Values[i] - b.Values[i], -6, 6);

        Bar(overlapping, 5, 5, 25, 55, 20);
        var slanted = GlyphRaster.Render(overlapping, scale)!.Value;
        // The slanted bar only adds to the letter.
        for (int i = 0; i < a.Values.Length; i++) Assert.InRange(slanted.Values[i], a.Values[i] - 6, 255);

        // A hole that runs the other way stays a hole.
        var ring = new GlyphOutline();
        Bar(ring, 0, 0, 60, 60);
        Bar(ring, 40, 20, 20, 40);
        Bar(ring, 0, 0, 30, 10);
        var holed = GlyphRaster.Render(ring, 1)!.Value;
        Assert.InRange(holed.Values[(int)(30 - holed.Top - 60) * holed.Width + (int)(30 - holed.Left)], 0, 20);
    }

    [Fact]
    public void LoadsEveryContainerToTheSameOutlines()
    {
        var ttf = Load("NotoSans-Regular.ttf");
        var woff = Load("NotoSans-Regular.woff");
        foreach (var c in German + Russian)
        {
            int glyph = ttf.GlyphIndex(c);
            Assert.Equal(glyph, woff.GlyphIndex(c));
            Assert.Equal(ttf.Outline(glyph).Points, woff.Outline(glyph).Points);
        }
        Assert.Throws<InvalidDataException>(() => Font.Load([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12]));
        var bytes = File.ReadAllBytes(Path.Combine(Fixtures, "NotoSans-CondensedBold.woff2"));
        Assert.Throws<InvalidDataException>(() => Font.Load(bytes[..(bytes.Length / 2)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => Font.Load(File.ReadAllBytes(Path.Combine(Fixtures, "NotoSans-Regular.ttf")), 1));
        Assert.Equal(1, Font.CountFaces(bytes));

        // Damage anywhere in the packed tables is an error about the file, not about the end of a stream.
        var packed = File.ReadAllBytes(Path.Combine(Fixtures, "NotoSans-Regular.woff"));
        for (int i = 0; i < packed[13]; i++)
        {
            var damaged = (byte[])packed.Clone();
            int entry = 44 + i * 20, at = (int)BinaryPrimitives.ReadUInt32BigEndian(damaged.AsSpan(entry + 4));
            uint size = BinaryPrimitives.ReadUInt32BigEndian(damaged.AsSpan(entry + 8));
            if (size == BinaryPrimitives.ReadUInt32BigEndian(damaged.AsSpan(entry + 12))) continue;
            damaged.AsSpan(at + 2, (int)size - 2).Fill(0xff);
            Assert.Throws<InvalidDataException>(() => Font.Load(damaged));
            damaged = (byte[])packed.Clone();
            BinaryPrimitives.WriteUInt32BigEndian(damaged.AsSpan(entry + 12), int.MaxValue);
            Assert.Throws<InvalidDataException>(() => Font.Load(damaged));
        }
    }

    [Fact]
    public void KernsPairsFromTheGlyphPositioningTable()
    {
        var font = Load("NotoSans-Regular.ttf");
        Assert.True(font.Kerning(font.GlyphIndex('A'), font.GlyphIndex('V')) < 0);
        Assert.True(font.Kerning(font.GlyphIndex('T'), font.GlyphIndex('o')) < 0);
        Assert.Equal(0, font.Kerning(font.GlyphIndex('l'), font.GlyphIndex('l')));
    }

    [Fact]
    public void FamiliesMatchWeightWidthAndFallBackPerGlyph()
    {
        Font regular = Load("NotoSans-Regular.ttf"), bold = Load("NotoSans-Bold.otf");
        Font condensed = Load("NotoSans-CondensedBold.woff2"), chinese = Load("NotoSansSC-Regular.otf");
        var family = new FontFamily(regular, bold, condensed);
        Assert.Same(regular, family.Match());
        Assert.Same(bold, family.Match(700));
        Assert.Same(bold, family.Match(900));
        Assert.Same(regular, family.Match(300));
        Assert.Same(bold, family.Match(600));
        Assert.Same(condensed, family.Match(700, 3));
        Assert.Same(condensed, family.Match(400, 2));
        Assert.Same(regular, family.Match(400, 7));
        var face = new Typeface(family, new FontFamily(chinese));
        Assert.Same(regular, face.Resolve('Ä').Font);
        Assert.Same(bold, face.Resolve('ж', 700).Font);
        var (font, glyph) = face.Resolve('村');
        Assert.Same(chinese, font);
        Assert.NotEqual(0, glyph);
        Assert.Equal((regular, 0), face.Resolve(0x10D0));
    }

    private static Typeface Chain() => new(
        new FontFamily(Load("NotoSans-Regular.ttf"), Load("NotoSans-Bold.otf")), new FontFamily(Load("NotoSansSC-Regular.otf")));

    [Fact]
    public void WrapsLatinAtSpacesAndAlignsEachLine()
    {
        var style = new TextStyle(Chain(), 20);
        var single = TextLayout.Create(German, style);
        Assert.Single(single.Lines);
        var wrapped = TextLayout.Create(German, style with { Align = TextAlign.Right }, single.Width * .6f);
        Assert.Equal(2, wrapped.Lines.Count);
        Assert.All(wrapped.Lines, l => Assert.InRange(l.Width, 1, single.Width * .6f + .001f));
        // Each line ends on a word: no line starts with a space, and lines are right aligned.
        foreach (var line in wrapped.Lines)
        {
            Assert.NotEqual(' ', wrapped.Text[line.Start]);
            Assert.Equal(wrapped.BoxWidth, line.Left + line.Width, .001f);
        }
        Assert.Equal(single.Glyphs.Count, wrapped.Glyphs.Count);
        Assert.Equal(2 * wrapped.Lines[0].Height, wrapped.Height, .001f);
        Assert.True(wrapped.Lines[1].Baseline > wrapped.Lines[0].Baseline);
    }

    [Fact]
    public void BreaksChineseBetweenCharactersButKeepsPunctuationAttached()
    {
        var style = new TextStyle(Chain(), 16);
        var full = TextLayout.Create(Chinese, style);
        float em = 16;
        // About seven characters per line.
        var wrapped = TextLayout.Create(Chinese, style, em * 7.2f);
        Assert.True(wrapped.Lines.Count >= 4, $"{wrapped.Lines.Count} lines");
        foreach (var line in wrapped.Lines)
        {
            Assert.DoesNotContain(wrapped.Text[line.Start], "。，！、");
            if (line.End > line.Start) Assert.DoesNotContain(wrapped.Text[line.End - 1], "「（");
        }
        Assert.True(full.Width > wrapped.Width);
        Assert.True(TextLayout.CanBreak('村', '庄'));
        Assert.False(TextLayout.CanBreak('静', '。'));
        Assert.False(TextLayout.CanBreak('「', '村'));
        Assert.True(TextLayout.CanBreak('。', '我'));
        Assert.False(TextLayout.CanBreak('a', 'b'));
        Assert.True(TextLayout.CanBreak(' ', 'b'));
        Assert.True(TextLayout.CanBreak('-', 'b'));
    }

    [Fact]
    public void ColoredRunsCaretsAndMandatoryBreaks()
    {
        var red = new Vector4(1, 0, 0, 1);
        var style = new TextStyle(Chain(), 18) { Color = Vector4.One };
        var layout = TextLayout.Create([new("Gold: "), new("250", red), new("\nДом 村")], style);
        Assert.Equal(2, layout.Lines.Count);
        Assert.All(layout.Glyphs.Where(g => g.Index is >= 6 and < 9), g => Assert.Equal(red, g.Color));
        Assert.All(layout.Glyphs.Where(g => g.Index < 6 || g.Index >= 9), g => Assert.Equal(Vector4.One, g.Color));
        Assert.Equal(0, layout.Caret(0).X);
        Assert.Equal(1, layout.LineOf(10));
        Assert.True(layout.Caret(9).X > layout.Caret(6).X);
        Assert.Equal(layout.Lines[1].Top, layout.Caret(10).Top);
        Assert.Equal(7, layout.IndexAt(new Vector2(layout.Caret(7).X + .1f, 2)));
        Assert.Equal(layout.Text.Length, layout.IndexAt(new Vector2(1000, 1000)));
        // A word wider than the limit breaks inside the word.
        var narrow = TextLayout.Create("Unbreakable", style, 30);
        Assert.True(narrow.Lines.Count > 2);
        Assert.Equal("Unbreakable".Length, narrow.Glyphs.Count);
        // A bold request without a bold face in the chain thickens the regular one.
        var light = TextLayout.Create("ab 村", new TextStyle(new Typeface(Load("NotoSansSC-Regular.otf"), Load("NotoSans-Regular.ttf")), 10) { Weight = 700 });
        Assert.All(light.Glyphs, g => Assert.True(g.Embolden));
        var slanted = TextLayout.Create("ab", style with { Italic = true });
        Assert.All(slanted.Glyphs, g => Assert.True(g.Slant));
    }

    [Fact]
    public void AtlasRasterizesOnDemandAndEvictsTheLeastRecentPageUnderBudget()
    {
        var chinese = Load("NotoSansSC-Regular.otf");
        // Two 128x128 pages fit the budget. Glyphs at 32 texels per em take about 44x44.
        var atlas = new GlyphAtlas(128, 32, 2 * 128 * 128);
        var glyphs = Chinese.Where(c => c is not ('。' or '，' or '！')).Select(c => chinese.GlyphIndex(c)).Distinct().ToArray();
        Assert.True(glyphs.Length > 20);
        atlas.NextFrame();
        var first = atlas.Get(chinese, glyphs[0]);
        Assert.Equal(1, atlas.Rasterized);
        Assert.Same(first.Page, atlas.Get(chinese, glyphs[0]).Page);
        Assert.Equal(1, atlas.Rasterized);
        // The field is 0.5 on the edge: some texels are inside and the border is outside.
        var page = first.Page;
        var texels = Enumerable.Range(0, first.Height).SelectMany(y => Enumerable.Range(0, first.Width)
            .Select(x => page.Pixels[(first.Y + y) * 128 + first.X + x])).ToArray();
        Assert.Contains(texels, t => t > 150);
        Assert.Equal(0, texels[0]);
        Assert.True(first.Right > first.Left && first.Bottom > first.Top);

        for (int frame = 0; frame < glyphs.Length; frame++)
        {
            atlas.NextFrame();
            atlas.Get(chinese, glyphs[frame]);
            atlas.Publish();
            Assert.True(atlas.Pages.Count <= 2 || atlas.Evictions == 0);
        }
        Assert.True(atlas.Evictions > 0);
        Assert.Equal(2 * 128 * 128, atlas.ResidentBytes);
        // Every glyph of one frame stays resident, even past the budget.
        atlas.NextFrame();
        var slots = glyphs.Take(12).Select(g => atlas.Get(chinese, g)).ToArray();
        foreach (var (g, slot) in glyphs.Take(12).Zip(slots)) Assert.Equal(slot, atlas.Get(chinese, g));
        Assert.True(atlas.Pages.Count >= 2);
        var space = atlas.Get(chinese, chinese.GlyphIndex(' '));
        Assert.True(space.Empty);
    }
}
