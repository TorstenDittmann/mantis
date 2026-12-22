using Mantis.Rendering;
using System.Numerics;
using Xunit;

namespace Mantis.Tests;

public class HudTests
{
    [Fact]
    public void FontCoversPrintableAsciiAndAgreesWithMultilineMeasurement()
    {
        static List<(int X, int Y, int H)> Runs(string text)
        {
            var strokes = new List<(int, int, int)>();
            PixelFont.Runs(text, (x, y, height) => strokes.Add((x, y, height)));
            return strokes;
        }

        for (char c = '!'; c <= '~'; c++)
        {
            var strokes = Runs(c.ToString());
            Assert.NotEmpty(strokes);
            foreach (var (x, y, height) in strokes)
            {
                Assert.InRange(x, 0, 4);
                Assert.InRange(y, 0, 6);
                Assert.InRange(height, 1, 7 - y);
            }
        }
        Assert.Equal(Runs("T-1"), Runs("t-1"));
        Assert.Equal(Runs("?"), Runs("☃"));
        Assert.Empty(Runs(" "));
        Assert.Equal(Vector2.Zero, PixelFont.Measure(""));
        Assert.Equal(new Vector2(22, 32), PixelFont.Measure("A\r\nXX", 2));
        var lines = Runs("A\r\nXX");
        Assert.Equal(10, lines.Max(p => p.X));
        Assert.Equal(16, lines.Max(p => p.Y + p.H));
    }

    [Theory]
    [InlineData(2, 360, 180)]
    [InlineData(1, 320, 320)]
    [InlineData(.5f, 320, 640)]
    public void CanvasFillsTheViewportWithTopLeftCoordinatesAndSquarePixels(float aspect, float w, float h)
    {
        var hud = new Hud();
        hud.Begin(aspect);
        Assert.Equal(w, hud.Width);
        Assert.Equal(h, hud.Height);
        Assert.Equal(new Vector2(w / 2, h / 4), hud.Point(new(.5f, .25f)));
        hud.Fill(new(-2, -2, w + 3, h + 9), Vector4.One);
        hud.Fill(new(w, 0, 4, 4), Vector4.One);
        hud.Fill(new(0, 0, 2, 2), Vector4.Zero);
        var model = Assert.Single(Batch(hud).Instances).Model;
        Assert.Equal(new Vector3(-1, 1, 0), Vector3.Transform(Vector3.Zero, model));
        Assert.Equal(new Vector3(1, -1, 0), Vector3.Transform(new Vector3(1, 1, 0), model));
    }

    [Fact]
    public void TextAnchorsEachLineIndependentlyAndUsesUniformScale()
    {
        var hud = new Hud(128, 128);
        hud.Text(64, 3, "XX\nX", Vector4.One, 2, TextAlign.Center);
        var lines = Batch(hud).Instances.Select(i => i.Model).ToArray();
        Assert.Equal(53, (lines[0].M41 + 1) * 64);
        Assert.Equal(59, (lines[^1].M41 + 1) * 64 - 8);
        Assert.Equal(35, (1 - lines[^1].M42 - lines[^1].M22) * 64);
        Assert.All(lines, m => Assert.Equal(2, m.M11 * 64));
        hud.Begin(1);
        hud.Text(80, 0, "H", Vector4.One, 2, TextAlign.Right);
        var last = Batch(hud).Instances[^1].Model;
        Assert.Equal(80, (last.M41 + last.M11 + 1) * 64);
    }

    [Fact]
    public void OverlayIgnoresCameraAndReusesUnchangedDataWithoutMutatingPublishedFrames()
    {
        var uv = new Vector2(.5f, .125f);
        var hud = new Hud(100, 100, uv);
        var scene = new Scene { ViewProjection = default, Lighting = new Lighting() };
        scene.Add(Geometry.Cube, Matrix4x4.Identity, Vector4.One);
        hud.AppendTo(scene);
        Assert.Single(scene.Batches);
        hud.Meter(new(10, 20, 80, 4), .25f, Vector4.UnitW, Vector4.One);
        hud.AppendTo(scene);
        var first = scene.Batches[1];
        Assert.Equal(RenderPass.Both, scene.Batches[0].Passes);
        Assert.Equal(RenderPass.Overlay, first.Passes);
        Assert.Equal(default, scene.ViewProjection);
        Assert.All(first.Mesh.Vertices, v => { Assert.Equal(uv, v.UV); Assert.Equal(Vector3.Zero, v.Normal); });
        Assert.Equal(2, first.Instances.Length);
        Assert.Equal(.4f, first.Instances[1].Model.M11, 6);
        hud.Begin(1);
        hud.Meter(new(10, 20, 80, 4), .25f, Vector4.UnitW, Vector4.One);
        var second = Batch(hud);
        Assert.Same(first.Mesh, second.Mesh);
        Assert.Same(first.Instances, second.Instances);
        hud.Begin(1);
        hud.Meter(new(10, 20, 80, 4), 3, Vector4.UnitW, Vector4.One);
        var changed = Batch(hud);
        Assert.NotSame(first.Instances, changed.Instances);
        Assert.Equal(1.6f, changed.Instances[1].Model.M11, 6);
        Assert.Equal(.4f, first.Instances[1].Model.M11, 6);
        hud.Begin(1);
        hud.Meter(new(10, 20, 80, 4), -1, Vector4.UnitW, Vector4.One);
        Assert.Single(Batch(hud).Instances);
    }

    [Fact]
    public void FocusWrapsSkipsDisabledRowsAndHandlesAnEmptyMenu()
    {
        var rows = new MenuItem[] { new("Start"), new("Load", false), new("Back") };
        var menu = new Menu(rows);
        rows[0] = new("Changed");
        Assert.Equal("Start", menu[0].Label);
        Assert.Equal(0, menu.Focus);
        Assert.Null(menu.Handle(MenuAction.Previous));
        Assert.Equal(2, menu.Handle(MenuAction.Confirm));
        menu.Handle(MenuAction.Next);
        Assert.Equal(0, menu.Focus);
        Assert.False(menu.TryFocus(1));
        Assert.False(menu.TryFocus(9));
        menu.SetEnabled(0, false);
        Assert.Equal(2, menu.Focus);
        menu.SetEnabled(2, false);
        Assert.Equal(-1, menu.Focus);
        Assert.Null(menu.Handle(MenuAction.Confirm));
        menu.SetEnabled(1, true);
        Assert.Equal(1, menu.Focus);
        Assert.Null(new Menu().Handle(MenuAction.Confirm));
    }

    [Fact]
    public void PointerAndDrawAgreeOnFocusBoundsAndAutoFitLabels()
    {
        var menu = new Menu(new("A"), new("Disabled", false), new("A very long label"));
        var bounds = new HudRect(5, 20, 70, 60);
        Assert.False(menu.TryFocusAt(bounds, new(75, 45)));
        Assert.False(menu.TryFocusAt(bounds, new(5, 80)));
        Assert.False(menu.TryFocusAt(bounds, new(5, 40)));
        Assert.True(menu.TryFocusAt(bounds, new(5, 60)));
        Assert.Equal(2, menu.Focus);
        var hud = new Hud(100, 100);
        menu.Draw(hud, bounds, Vector4.UnitW, Vector4.One, new(.5f, .5f, .5f, 1), 3);
        var instances = Batch(hud).Instances;
        Assert.Equal(2, menu.Focus);
        var focused = Assert.Single(instances, i => i.Color == Vector4.One);
        Assert.Equal(60, (1 - focused.Model.M42) * 50, 4);
        Assert.Equal(20, -focused.Model.M22 * 50, 4);
        Assert.Contains(instances, i => i.Color.W == .4f);
        Assert.All(instances, i =>
        {
            Assert.InRange((i.Model.M41 + 1) * 50, 4.999f, 75);
            Assert.InRange((i.Model.M41 + i.Model.M11 + 1) * 50, 5, 75.001f);
        });
    }

    [Fact]
    public void InvalidDimensionsAndMalformedLabelsFailBeforeRendering()
    {
        var hud = new Hud();
        Assert.Throws<ArgumentOutOfRangeException>(() => new Hud(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Hud(whiteUv: new(float.NaN, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => hud.Begin(float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => hud.Begin(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => hud.Text(0, 0, "text", Vector4.One, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => hud.Fill(new(0, 0, -1, 2), Vector4.One));
        Assert.Throws<ArgumentOutOfRangeException>(() => hud.Meter(default, float.NaN, default, default));
        Assert.Throws<ArgumentException>(() => new Menu(new MenuItem("A\nB")));
        Assert.Throws<ArgumentException>(() => new Menu(new MenuItem(" ")));
    }

    private static Batch Batch(Hud hud)
    {
        var scene = new Scene();
        hud.AppendTo(scene);
        return Assert.Single(scene.Batches);
    }

    [Fact]
    public void InterfaceDrawsKeepTheirOrderInBatchesPerTextureAndClip()
    {
        var face = new Typeface(FontTests.Load("NotoSans-Regular.ttf"), FontTests.Load("NotoSansSC-Regular.otf"));
        var hud = new Hud(200, 100);
        hud.Begin(2);
        hud.Fill(new(0, 0, 10, 10), Vector4.One);
        hud.Panel(new(10, 10, 50, 20), new PanelStyle(new(0, 0, 1, 1), Vector4.One, 2, 6));
        var layout = hud.Text(12, 12, "Hi 村", new TextStyle(face, 10));
        hud.Panel(new(100, 10, 50, 20), new PanelStyle(new(1, 0, 0, 1)));
        hud.Fill(new(0, 90, 10, 10), Vector4.One);
        hud.PushClip(new(0, 0, 20, 20));
        hud.Text(0, 40, "Hidden", new TextStyle(face, 10));
        hud.PopClip();
        Assert.Throws<InvalidOperationException>(hud.PopClip);
        var scene = new Scene();
        hud.AppendTo(scene);
        // Basic fill, then panels and glyphs on one page, then the last fill.
        Assert.Equal(3, scene.Batches.Count);
        Assert.Null(scene.Batches[0].Mesh.Ui);
        var page = Assert.Single(hud.Glyphs.Pages);
        Assert.Same(page, scene.Batches[1].Mesh.Ui);
        Assert.Null(scene.Batches[2].Mesh.Ui);
        var ui = scene.Batches[1].Instances;
        Assert.Equal(2 + layout.Glyphs.Count(g => layout.Text[g.Index] != ' '), ui.Length);
        // A panel's first row holds its clip-space corners, one unit past the box for its antialiased
        // edge, and the second its half size, radius and border.
        Assert.True(Vector4.Distance(new Vector4(-.91f, .82f, -.39f, .38f), Row(ui[0].Model, 0)) < 1e-6f);
        Assert.Equal(new Vector4(25, 10, 6, 2), Row(ui[0].Model, 1));
        Assert.Equal(new Vector4(-1, 1, 1, -1), Row(ui[0].Model, 3));
        Assert.All(ui[1..^1], g => Assert.Equal(-1, g.Model.M31));
        Assert.True(page.Revision > 0);
        // An unchanged frame reuses every instance array and uploads no page.
        ulong revision = page.Revision;
        var previous = scene.Batches.Select(b => b.Instances).ToArray();
        hud.Begin(2);
        hud.Fill(new(0, 0, 10, 10), Vector4.One);
        hud.Panel(new(10, 10, 50, 20), new PanelStyle(new(0, 0, 1, 1), Vector4.One, 2, 6));
        hud.Text(layout, 12, 12);
        hud.Panel(new(100, 10, 50, 20), new PanelStyle(new(1, 0, 0, 1)));
        hud.Fill(new(0, 90, 10, 10), Vector4.One);
        var again = new Scene();
        hud.AppendTo(again);
        Assert.Equal(previous, again.Batches.Select(b => b.Instances));
        Assert.Equal(revision, page.Revision);
    }

    [Fact]
    public void ShapesShareOneDrawWithPanelsAndKeepTheirOrderAndClip()
    {
        var hud = new Hud(200, 100);
        hud.Begin(2);
        hud.Panel(new(0, 0, 200, 100), new PanelStyle(new(0, 0, 0, .5f)));
        hud.PushClip(new(0, 0, 100, 100));
        hud.Line(new(10, 10), new(60, 40), 2, Vector4.One);
        hud.Line(new(120, 10), new(160, 40), 2, Vector4.One);
        hud.Ring(new(50, 50), 20, 3, Vector4.One);
        hud.PopClip();
        hud.Arc(new(50, 50), 20, 0, 1, 3, Vector4.One, LineCap.Round);
        var ui = Batch(hud).Instances;
        // The second line lies outside the clip rectangle.
        Assert.Equal([0, -12, -16, -18], ui.Select(i => i.Model.M31));
        Assert.Equal(new Vector4(10, 10, 60, 40), Row(ui[1].Model, 0));
        Assert.Equal(new Vector4(-12, 1, 200, 100), Row(ui[1].Model, 2));
        Assert.Equal(new Vector4(-1, 1, 0, -1), Row(ui[1].Model, 3));
        Assert.Equal(new Vector4(-1, 1, 1, -1), Row(ui[3].Model, 3));
    }

    [Fact]
    public void PolylineSegmentsKnowTheirNeighborsAndSkipRepeatedPoints()
    {
        var hud = new Hud(100, 100);
        hud.Begin(1);
        hud.Polyline([new(10, 10), new(10, 10), new(50, 10), new(50, 50), new(10, 50)], 4, Vector4.One);
        hud.Polyline([new(10, 10), new(50, 10), new(50, 50), new(10, 10)], 4, Vector4.One, closed: true, LineCap.Round);
        var ui = Batch(hud).Instances;
        // Flags: 1 = a segment before, 2 = one after, 4 = flat ends.
        Assert.Equal([-14, -15, -13, -11, -11, -11], ui.Select(i => i.Model.M31));
        Assert.Equal(new Vector4(10, 10, 10, 50), Row(ui[1].Model, 1));
        // A closed line's first segment follows its last.
        Assert.Equal(new Vector4(50, 50, 50, 50), Row(ui[3].Model, 1));
        hud.Begin(1);
        hud.Polyline([], 4, Vector4.One);
        hud.Polyline([new(10, 10)], 4, Vector4.One);
        hud.Polyline([new(10, 10), new(20, 20)], 0, Vector4.One);
        hud.Polyline([new(10, 10), new(20, 20)], 4, Vector4.Zero);
        var scene = new Scene();
        hud.AppendTo(scene);
        Assert.Empty(scene.Batches);
        // A round dot is a line without length.
        hud.Line(new(10, 10), new(10, 10), 4, Vector4.One, LineCap.Round);
        Assert.Single(Batch(hud).Instances);
    }

    public static TheoryData<float[]> Outlines => new()
    {
        new float[] { 10, 10, 60, 10, 60, 50, 10, 50 },
        // A comb with collinear corners.
        new float[] { 10, 10, 90, 10, 90, 60, 70, 60, 70, 30, 60, 30, 60, 60, 40, 60, 40, 30, 30, 30, 30, 60, 10, 60 },
        new float[] { 50, 5, 58, 38, 90, 40, 62, 55, 75, 90, 50, 66, 20, 88, 36, 54, 8, 38, 42, 36 },
        // A spiral.
        new float[] { 10, 10, 90, 10, 90, 90, 20, 90, 20, 30, 70, 30, 70, 70, 40, 70, 40, 50, 50, 50, 50, 60, 60, 60, 60, 40, 30, 40, 30, 80, 80, 80, 80, 20, 10, 20 }
    };

    [Theory]
    [MemberData(nameof(Outlines))]
    public void PolygonTrianglesCoverTheOutlineExactlyOnceInEitherDirection(float[] values)
    {
        var points = Enumerable.Range(0, values.Length / 2).Select(i => new Vector2(values[i * 2], values[i * 2 + 1])).ToArray();
        var hud = new Hud(100, 100);
        foreach (var outline in new[] { points, points.Reverse().ToArray() })
        {
            hud.Begin(1);
            hud.Polygon(outline, Vector4.One);
            var ui = Batch(hud).Instances;
            var triangles = ui.Where(i => i.Model.M31 < -50).Select(i => new[] { Unplace(i.Model.M11, i.Model.M12),
                Unplace(i.Model.M13, i.Model.M14), Unplace(i.Model.M21, i.Model.M22) }).ToArray();
            Assert.Equal(points.Length - 2, triangles.Length);
            Assert.Equal(points.Length, ui.Count(i => i.Model.M31 == -20));
            for (int y = 0; y < 50; y++)
                for (int x = 0; x < 50; x++)
                {
                    var p = new Vector2(x * 2 + .77f, y * 2 + .59f);
                    Assert.Equal(Inside(points, p) ? 1 : 0, triangles.Count(t => Inside(t, p)));
                }
        }

        static Vector2 Unplace(float x, float y) => new((x + 1) * 50, (1 - y) * 50);

        static bool Inside(Vector2[] outline, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
                if (outline[i].Y > p.Y != outline[j].Y > p.Y && p.X < (outline[j].X - outline[i].X) * (p.Y - outline[i].Y) /
                    (outline[j].Y - outline[i].Y) + outline[i].X) inside = !inside;
            return inside;
        }
    }

    [Fact]
    public void PolygonEdgesMoveOutwardByOnePixelAndCrossedOutlinesStillEnd()
    {
        var hud = new Hud(100, 100);
        hud.Begin(1);
        hud.Polygon([new(20, 20), new(20, 60), new(60, 60), new(60, 20)], Vector4.One);
        var corner = Batch(hud).Instances.First(i => i.Model.M31 == -20 && i.Model.M11 == -.6f && i.Model.M12 == .6f);
        Assert.Equal(new Vector2(-1, -1), new Vector2(corner.Model.M21, corner.Model.M22));
        hud.Begin(1);
        hud.Polygon([new(50, 10), new(70, 80), new(10, 35), new(90, 35), new(30, 80)], Vector4.One);
        Assert.Equal(8, Batch(hud).Instances.Length);
        hud.Begin(1);
        hud.Polygon([new(10, 10), new(20, 20), new(30, 30)], Vector4.One);
        var scene = new Scene();
        hud.AppendTo(scene);
        Assert.Empty(scene.Batches);
    }

    [Fact]
    public void ShapesRejectBadNumbers()
    {
        var hud = new Hud();
        Assert.Throws<ArgumentOutOfRangeException>(() => hud.Line(default, Vector2.One, -1, Vector4.One));
        Assert.Throws<ArgumentException>(() => hud.Line(default, new(float.NaN, 1), 1, Vector4.One));
        Assert.Throws<ArgumentOutOfRangeException>(() => hud.Line(default, Vector2.One, 1, new(float.NaN)));
        Assert.Throws<ArgumentOutOfRangeException>(() => hud.Line(default, Vector2.One, 1, Vector4.One, (LineCap)7));
        Assert.Throws<ArgumentOutOfRangeException>(() => hud.Ring(default, -1, 1, Vector4.One));
        Assert.Throws<ArgumentOutOfRangeException>(() => hud.Arc(default, 1, 0, float.PositiveInfinity, 1, Vector4.One));
        Assert.Throws<ArgumentException>(() => hud.Polygon([default, Vector2.One], Vector4.One));
    }

    private static Vector4 Row(Matrix4x4 m, int row) => row switch
    {
        0 => new(m.M11, m.M12, m.M13, m.M14),
        1 => new(m.M21, m.M22, m.M23, m.M24),
        2 => new(m.M31, m.M32, m.M33, m.M34),
        _ => new(m.M41, m.M42, m.M43, m.M44)
    };
}
