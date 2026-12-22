using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Interface lines, arcs, rings and polygons on a 320 x 180 HUD, captured at one and two pixels per unit.
// The native run also writes a reference that samples each shape's exact outline 12 x 12 times per pixel.
internal static partial class Program
{
    private const int Width = 320, Height = 180;
    private static readonly Hud Overlay = new(Width, Height);
    private static readonly Vector4 White = Vector4.One, Gold = new(1, .8f, .25f, 1), Glass = new(.3f, .8f, 1, .5f);

    // A shape draws itself and says whether a point lies inside it. Nothing of it lies outside its box.
    private sealed record Shape(Vector4 Color, Action<Hud> Draw, HudRect Box, Func<Vector2, bool> Inside, HudRect? Clip = null);

    private static HudRect Around(Vector2[] points, float reach)
    {
        var low = points.Aggregate(Vector2.Min) - new Vector2(reach);
        var size = points.Aggregate(Vector2.Max) + new Vector2(reach) - low;
        return new(low.X, low.Y, size.X, size.Y);
    }

    private static List<Shape> Shapes()
    {
        var shapes = new List<Shape>();
        // A compass: a ring, ticks, a heading arc and a needle.
        var compass = new Vector2(48.3f, 46.7f);
        Ring(compass, 36, 1.5f, White);
        for (int i = 0; i < 24; i++)
        {
            var (y, x) = MathF.SinCos(i * MathF.Tau / 24);
            Line(compass + new Vector2(x, y) * (i % 6 == 0 ? 26 : 30), compass + new Vector2(x, y) * 34, i % 6 == 0 ? 1.5f : .75f, White, LineCap.Flat);
        }
        Arc(compass, 40, -MathF.PI / 2 - .6f, 1.2f, 3, Gold, LineCap.Round);
        Polygon([compass + new Vector2(2, -22), compass + new Vector2(7, 4), compass + new Vector2(0, 0), compass + new Vector2(-6, 5)], Gold);
        // A hit marker, on whole units where the diagonals cross pixel corners.
        for (int i = 0; i < 4; i++)
        {
            var way = new Vector2(i % 2 * 2 - 1, i / 2 * 2 - 1);
            Line(new Vector2(120, 30) + way * 5, new Vector2(120, 30) + way * 13, 2, White, LineCap.Flat);
        }
        // Translucent routes: right angles on whole units, a hairpin, a dense curve and a closed loop.
        Polyline([new(150, 16), new(180, 16), new(180, 40), new(200, 60), new(204, 20), new(208, 60)], 6, Glass, false, LineCap.Round);
        Polyline([.. Enumerable.Range(0, 60).Select(i => new Vector2(12 + i * 2.4f, 118 + 12 * MathF.Sin(i * .21f)))], 5, Glass, false, LineCap.Flat);
        Polyline([new(230, 20), new(300, 26), new(262, 62)], 7, Glass, true, LineCap.Flat);
        Line(new(170, 100), new(170, 100), 8, Gold, LineCap.Round);
        // Arcs: past half a turn, almost a full turn, a backward one and a filled sector.
        Arc(new(200, 112), 14, .4f, 4.4f, 5, Glass, LineCap.Flat);
        Arc(new(240, 112), 14, 1, MathF.Tau - .08f, 4, White, LineCap.Flat);
        Arc(new(280, 112), 14, -.3f, -2.2f, 6, Glass, LineCap.Round);
        Arc(new(306, 100), 8, 2.2f, 1.7f, 16, Gold, LineCap.Flat);
        // Polygons: a concave star, a comb with collinear corners, a many-sided disc and one in the other direction.
        Polygon([.. Enumerable.Range(0, 10).Select(i => new Vector2(40, 156) + (i % 2 == 0 ? 20 : 8) * Turn(i * MathF.Tau / 10 - MathF.PI / 2))], Glass);
        Polygon([new(70, 140), new(130, 140), new(130, 174), new(118, 174), new(118, 150), new(106, 150), new(106, 170), new(94, 170),
            new(94, 150), new(82, 150), new(82, 174), new(70, 174)], Glass);
        Polygon([.. Enumerable.Range(0, 72).Select(i => new Vector2(160.4f, 155.8f) + 17 * Turn(i * MathF.Tau / 72))], White);
        Polygon([new(190, 172), new(214, 160), new(222, 138), new(186, 146)], Glass);
        // The clip rectangle cuts shapes like everything else.
        var clip = new HudRect(236, 140, 60, 20);
        Ring(new(250, 156), 14, 4, Gold, clip);
        Line(new(262, 130), new(310, 176), 5, Glass, LineCap.Flat, clip);
        Polygon([new(280, 130), new(300, 150), new(270, 170)], White, clip);
        return shapes;

        static Vector2 Turn(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));

        void Line(Vector2 a, Vector2 b, float width, Vector4 color, LineCap cap, HudRect? clip = null) =>
            shapes.Add(new(color, h => h.Line(a, b, width, color, cap), Around([a, b], width), Near([a, b], width, false, cap), clip));

        void Polyline(Vector2[] points, float width, Vector4 color, bool closed, LineCap cap) =>
            shapes.Add(new(color, h => h.Polyline(points, width, color, closed, cap), Around(points, width), Near(points, width, closed, cap)));

        void Ring(Vector2 center, float radius, float width, Vector4 color, HudRect? clip = null) =>
            shapes.Add(new(color, h => h.Ring(center, radius, width, color), Around([center], radius + width),
                p => MathF.Abs(Vector2.Distance(p, center) - radius) <= width / 2, clip));

        void Arc(Vector2 center, float radius, float start, float sweep, float width, Vector4 color, LineCap cap) =>
            shapes.Add(new(color, h => h.Arc(center, radius, start, sweep, width, color, cap), Around([center], radius + width), p =>
            {
                var q = p - center;
                float low = MathF.Min(start, start + sweep), turned = MathF.Atan2(q.Y, q.X) - low;
                turned -= MathF.Floor(turned / MathF.Tau) * MathF.Tau;
                if (turned <= MathF.Abs(sweep) && MathF.Abs(q.Length() - radius) <= width / 2) return true;
                return cap == LineCap.Round && (Vector2.Distance(q, radius * Turn(start)) <= width / 2 ||
                    Vector2.Distance(q, radius * Turn(start + sweep)) <= width / 2);
            }));

        void Polygon(Vector2[] points, Vector4 color, HudRect? clip = null) =>
            shapes.Add(new(color, h => h.Polygon(points, color), Around(points, 0), p =>
            {
                bool inside = false;
                for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                    if (points[i].Y > p.Y != points[j].Y > p.Y &&
                        p.X < (points[j].X - points[i].X) * (p.Y - points[i].Y) / (points[j].Y - points[i].Y) + points[i].X) inside = !inside;
                return inside;
            }, clip));

        static Func<Vector2, bool> Near(Vector2[] points, float width, bool closed, LineCap cap) => p =>
        {
            int segments = closed ? points.Length : points.Length - 1;
            for (int i = 0; i < segments; i++)
            {
                Vector2 a = points[i], line = points[(i + 1) % points.Length] - a;
                float t = Vector2.Dot(p - a, line), square = line.LengthSquared();
                bool start = t < 0, end = t > square;
                if (cap == LineCap.Flat && !closed && (start && i == 0 || end && i == segments - 1)) continue;
                var nearest = start || square == 0 ? a : end ? a + line : a + line * (t / square);
                if (Vector2.Distance(p, nearest) <= width / 2) return true;
            }
            return false;
        };
    }

    private static Scene Build()
    {
        var scene = new Scene { ClearColor = new(0, 0, 0, 1) };
        Overlay.Begin((float)Width / Height);
        foreach (var shape in Shapes())
        {
            if (shape.Clip is { } clip) Overlay.PushClip(clip);
            shape.Draw(Overlay);
            if (shape.Clip != null) Overlay.PopClip();
        }
        // The basic program draws after the interface program and must not see its settings.
        Overlay.Fill(new(312, 172, 6, 6), White);
        Overlay.AppendTo(scene);
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render() => Renderer.Render(Build());
#else
    public static void Main()
    {
        foreach (int scale in new[] { 1, 2 })
        {
            using var host = new NativeHost(Width * scale, Height * scale, true, "Shapes", "review");
            host.Draw(Build(), $"{scale}.png");
            File.WriteAllBytes($"{scale}.rgb", Reference(scale));
        }
        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { batches = Build().Batches.Count }));
    }

    private static byte[] Reference(int scale)
    {
        const int Side = 12;
        int width = Width * scale, height = Height * scale;
        var bytes = new byte[width * height * 3];
        var shapes = Shapes();
        shapes.Add(new(White, _ => { }, new(312, 172, 6, 6), p => p.X is >= 312 and < 318 && p.Y is >= 172 and < 178));
        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                var color = Vector3.Zero;
                var middle = new Vector2(x + .5f, y + .5f) / scale;
                foreach (var shape in shapes)
                {
                    if (shape.Clip is { } clip && !clip.Contains(middle)) continue;
                    if (!(new HudRect(shape.Box.X - 1, shape.Box.Y - 1, shape.Box.Width + 2, shape.Box.Height + 2)).Contains(middle)) continue;
                    int hits = 0;
                    for (int s = 0; s < Side * Side; s++)
                        if (shape.Inside(new Vector2(x + (s % Side + .5f) / Side, y + (s / Side + .5f) / Side) / scale)) hits++;
                    color = Vector3.Lerp(color, new(shape.Color.X, shape.Color.Y, shape.Color.Z), shape.Color.W * hits / (Side * Side));
                }
                for (int c = 0; c < 3; c++) bytes[(y * width + x) * 3 + c] = (byte)MathF.Round(color[c] * 255);
            }
        });
        return bytes;
    }
#endif
}
