using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class ImageUpdateTests
{
    private static List<ImageRegion> Since(ImageChanges changes, ulong revision)
    {
        var regions = new List<ImageRegion>();
        changes.Since(revision, regions);
        return regions;
    }

    [Fact]
    public void UpdateCopiesRowsAndReportsOnlyTheirRectangle()
    {
        var image = new Atlas(4, 3, new byte[48]);
        // Two rows of two texels, each followed by four bytes to skip.
        image.Update(new(1, 1, 2, 2), [1, 2, 3, 4, 5, 6, 7, 8, 0, 0, 0, 0, 9, 10, 11, 12, 13, 14, 15, 16], stride: 12);
        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 8], image.Pixels[20..28]);
        Assert.Equal([9, 10, 11, 12, 13, 14, 15, 16], image.Pixels[36..44]);
        Assert.Equal(1ul, image.Revision);
        Assert.Equal([new(1, 1, 2, 2)], Since(image.Changes, 0));
        Assert.Empty(Since(image.Changes, 1));

        var field = new UiTexture(4, 4, UiTextureFormat.Distance);
        field.Update(new(3, 0, 1, 2), [7, 8]);
        Assert.Equal([7, 8], [field.Pixels[3], field.Pixels[7]]);
        field.Update(new(2, 2, 0, 0), []);
        Assert.Equal(1ul, field.Revision);
    }

    [Fact]
    public void HostsCatchUpFromTheRevisionTheyHold()
    {
        var changes = new ImageChanges(100, 100);
        changes.Mark(new(0, 0, 2, 2));
        changes.Mark(new(50, 50, 3, 3));
        // Neighbors join when their common box is no larger than the two of them.
        changes.Mark(new(53, 50, 3, 3));
        Assert.Equal([new(0, 0, 2, 2), new(50, 50, 6, 3)], Since(changes, 0));
        Assert.Equal([new(53, 50, 3, 3)], Since(changes, 2));
        changes.Mark();
        Assert.Equal([new(0, 0, 100, 100)], Since(changes, 3));
        changes.Mark(new(9, 9, 1, 1));
        Assert.Equal([new(0, 0, 100, 100)], Since(changes, 2));
        Assert.Equal([new(9, 9, 1, 1)], Since(changes, 4));
        changes.Mark(new(0, 0, 100, 60));
        changes.Mark(new(0, 40, 100, 60));
        Assert.Equal([new(0, 0, 100, 100)], Since(changes, 4));
    }

    [Fact]
    public void ALongHistoryNeverLosesAChange()
    {
        var random = new Random(3);
        var changes = new ImageChanges(200, 100);
        var log = new List<ImageRegion>();
        for (int i = 0; i < 60; i++)
        {
            var region = new ImageRegion(random.Next(190), random.Next(90), random.Next(1, 10), random.Next(1, 10));
            log.Add(region);
            changes.Mark(region);
        }
        for (int from = 0; from < 60; from++)
        {
            var regions = Since(changes, (ulong)from);
            Assert.True(regions.Count <= 16);
            Assert.All(log.Skip(from), r => Assert.Contains(regions, s =>
                s.X <= r.X && s.Y <= r.Y && s.X + s.Width >= r.X + r.Width && s.Y + s.Height >= r.Y + r.Height));
        }
    }

    [Theory]
    [InlineData(301, 173)]
    [InlineData(256, 64)]
    [InlineData(7, 1)]
    [InlineData(3, 5)]
    public void SmallerLevelsCoverEveryTexelThatReadsAChange(int width, int height)
    {
        var random = new Random(width);
        for (int trial = 0; trial < 200; trial++)
        {
            int x = random.Next(width), y = random.Next(height);
            var region = new ImageRegion(x, y, random.Next(1, width - x + 1), random.Next(1, height - y + 1));
            var next = region.NextLevel(width, height);
            int w = Math.Max(1, width / 2), h = Math.Max(1, height / 2);
            Assert.True(next.X >= 0 && next.Y >= 0 && next.X + next.Width <= w && next.Y + next.Height <= h);
            Along(region.X, region.Width, width, w, next.X, next.Width);
            Along(region.Y, region.Height, height, h, next.Y, next.Height);
        }

        // A linear downsample reads the two texels around each target's center.
        static void Along(int start, int length, int from, int to, int found, int count)
        {
            for (int i = 0; i < to; i++)
            {
                double center = (i + .5) * from / to - .5;
                int first = (int)Math.Floor(center);
                bool reads = new[] { first, first + 1 }.Select(t => Math.Clamp(t, 0, from - 1)).Any(t => t >= start && t < start + length);
                if (reads) Assert.InRange(i, found, found + count - 1);
            }
        }
    }

    [Fact]
    public void BadRectanglesAndFixedImagesFailBeforeAnythingChanges()
    {
        var image = new Atlas(4, 4, new byte[64]);
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Update(new(3, 0, 2, 1), new byte[8]));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.MarkPixelsChanged(new ImageRegion(-1, 0, 1, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.MarkPixelsChanged(new ImageRegion(2, 0, int.MaxValue, 1)));
        Assert.Throws<ArgumentException>(() => image.Update(new(0, 0, 2, 2), new byte[15]));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Update(new(0, 0, 2, 2), new byte[64], stride: 4));
        Assert.Equal(0ul, image.Revision);
        Assert.Throws<InvalidOperationException>(() => Atlas.White.MarkPixelsChanged());
        Assert.Throws<InvalidOperationException>(() => new RenderTexture(8, 8).Image.MarkPixelsChanged());
    }

    [Fact]
    public void NewGlyphsUploadOnlyTheirPartOfThePage()
    {
        var face = new Typeface(FontTests.Load("NotoSans-Regular.ttf"));
        var hud = new Hud(200, 100);
        hud.Text(0, 0, "Hello", new TextStyle(face, 10));
        hud.AppendTo(new Scene());
        var page = Assert.Single(hud.Glyphs.Pages);
        ulong before = page.Revision;
        hud.Begin(2);
        hud.Text(0, 0, "Hello!", new TextStyle(face, 10));
        hud.AppendTo(new Scene());
        var added = Assert.Single(Since(page.Changes, before));
        Assert.True(added.Area < page.Width * page.Height / 100, added.ToString());
    }
}
