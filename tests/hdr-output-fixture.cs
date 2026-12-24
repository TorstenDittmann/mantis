using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Runtime.InteropServices;
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Eight glowing chips, tilted bars and an interface, drawn for a standard screen, for an HDR screen and with smoothed
// edges. hdr-output-smoke.cs works out the chips from the same numbers. Keep them in sync.
internal static partial class Program
{
    public const int Width = 320, Height = 192;
    // Linear light of the chips from left to right, each 40 pixels wide in the lowest 32 rows.
    public static readonly float[] Chips = [.05f, .18f, .4f, .8f, 1.6f, 4, 12, 64];
    private static readonly Mesh Back = Quad([new(0, 0), new(0, Height), new(Width, Height), new(Width, 0)], .8f, .03f);
    private static readonly Mesh[] Lights = [.. Chips.Select((c, i) => Quad(Box(40 * i, 160, 40, 32), .4f, c))];
    private static readonly Mesh Bars = Tilted();

    private static Vector2[] Box(float x, float y, float w, float h) => [new(x, y), new(x, y + h), new(x + w, y + h), new(x + w, y)];

    private static Mesh Quad(Vector2[] corners, float depth, float light) =>
        new([.. corners.Select(c => new Vertex(new(c.X * 2 / Width - 1, 1 - c.Y * 2 / Height, depth), Vector3.UnitZ, Vector4.One, default))],
            [0, 1, 2, 0, 2, 3]) { Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(light)) };

    // From almost level over 45 degrees to almost upright.
    private static Mesh Tilted()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < 8; i++)
        {
            var (s, c) = MathF.SinCos((i * 12 + 3) * MathF.PI / 180);
            Vector2 middle = new(24 + 39 * i, 84), along = new Vector2(c, s) * 16, side = new Vector2(-s, c) * 5;
            foreach (var p in (Vector2[])[middle - along - side, middle - along + side, middle + along + side, middle + along - side])
                vertices.Add(new(new(p.X * 2 / Width - 1, 1 - p.Y * 2 / Height, .4f), Vector3.UnitZ, Vector4.One, default));
            uint first = (uint)(4 * i);
            indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, new Vector3(.45f)) };
    }

    // Exposure null draws the world as eight bits, as games without HDR scenes do.
    private static Scene Build(float? exposure, bool interfaces = true, Vector2 shift = default)
    {
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateTranslation(shift.X * 2 / Width, -shift.Y * 2 / Height, 0),
            Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 2, 0), new(0, 0, -1, 1), default, default), HdrExposure = exposure
        };
        foreach (var mesh in (Mesh[])[Back, .. Lights, Bars])
            scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        if (!interfaces) return scene;
        var hud = new Hud(Width, Height);
        hud.Begin((float)Width / Height);
        hud.Fill(new(8, 8, 60, 20), Vector4.One);
        hud.Fill(new(80, 8, 60, 20), new(.2f, .7f, .4f, .5f));
        hud.Line(new(150, 10), new(300, 26), 3, new(1, .8f, .2f, .8f));
        hud.AppendTo(scene);
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Draw(string mode)
    {
        Renderer.Host.HdrOutput = mode == "hdr" ? new(Peak: 4) : null;
        Renderer.Host.SmoothEdges = mode == "smooth";
        Renderer.Render(Build(0));
        return Renderer.Host.HdrOutputStatus;
    }
#else
    private static NativeHost Open(int width = Width, int height = Height) => new(width, height, true, "HDR output", "review") { KeepPixels = true };

    private static byte[] Take(NativeHost host, Scene scene)
    {
        host.Draw(scene);
        return host.Pixels!;
    }

    private static int Worst(byte[] a, byte[] b) => a.Zip(b, (x, y) => Math.Abs(x - y)).Max();

    // Everything that can draw into the output at once: a split screen, the canvas, both interface programs and debug shapes.
    private static Scene Crowd()
    {
        var frame = new Scene { ClearColor = new(.1f, .2f, .3f, 1) };
        foreach (var x in (float[])[0, .5f])
        {
            var pane = Build(null);
            pane.DebugDraw = new DebugDraw();
            pane.DebugDraw.Line(new(-.8f, -.5f, .1f), new(.8f, .5f, .1f), new(1, 0, 0, 1));
            pane.Canvas = new Canvas2D(new PixelView(80, 96) { FineCamera = true }) { Ambient = new(.6f, .6f, .7f) };
            pane.Canvas.Begin(Width / 2, Height, new(10.3f, 5.7f));
            pane.Canvas.Draw(new Atlas(8, 8, [.. Enumerable.Repeat((byte[])[90, 160, 220, 255], 64).SelectMany(p => p)]), new(0, 0, 8, 8), new(12, 9));
            frame.Panes.Add(new(pane, new(x, 0, .5f, 1)));
        }
        return frame;
    }

    public static void Main()
    {
        using var host = Open();
        var plain = Take(host, Build(0));
        File.WriteAllBytes("plain.rgba", plain);
        var (count, bytes) = (host.TargetCount, host.TargetBytes);

        host.HdrOutput = new(Peak: 4);
        var clipped = Take(host, Build(0));
        File.WriteAllBytes("hdr.rgba16f", MemoryMarshal.AsBytes<Half>(host.HdrPixels!).ToArray());
        File.WriteAllBytes("clipped.rgba", clipped);
        string status = host.HdrOutputStatus;
        float headroom = host.HdrHeadroom;
        int eight = Worst(Take(host, Build(null)), Take(Fresh(), Build(null)));
        host.HdrOutput = new(Peak: 1);
        int flat = Worst(Take(host, Build(0)), plain);
        host.HdrOutput = null;
        bool restored = Take(host, Build(0)).AsSpan().SequenceEqual(plain) && host.HdrPixels == null
            && (host.TargetCount, host.TargetBytes) == (count, bytes);

        // Scenes without highlights look the same on both kinds of screen, whatever is on them.
        int crowd = Worst(Take(host, Crowd()), Take(Set(Fresh(), true, false), Crowd()));

        // The world at half size takes one more step to the output.
        int small = 0, smallSmooth = 0;
        foreach (bool smooth in (bool[])[false, true])
        {
            using var standard = Open();
            using var extended = Open();
            standard.Resolution = extended.Resolution = new(null, .5f, .5f);
            (standard.SmoothEdges, extended.SmoothEdges, extended.HdrOutput) = (smooth, smooth, new(Peak: 1));
            var (a8, a16) = (Take(standard, Build(0)), Take(extended, Build(0)));
            // Where an edge has two equal ends, the last bit decides which one a pixel follows.
            if (smooth) smallSmooth = a8.Zip(a16, (x, y) => Math.Abs(x - y)).Count(d => d > 2);
            else small = Worst(a8, a16);
        }

        var smoothed = Take(Set(host, false, true), Build(0));
        File.WriteAllBytes("smooth.rgba", smoothed);
        var effects = host.ActiveEffects.ToArray();
        int smoothEight = Worst(Take(host, Build(null)), Take(Set(Fresh(), true, true), Build(null)));
        var temporal = Build(0);
        temporal.Temporal = new TemporalAntialiasing();
        bool skipped = Take(host, temporal) is var a && !host.ActiveEffects.Contains("smooth-edges");
        host.SmoothEdges = false;
        host.ResetHistory();
        skipped &= Take(host, temporal).AsSpan().SequenceEqual(a);
        bool smoothRestored = Take(host, Build(0)).AsSpan().SequenceEqual(plain) && (host.TargetCount, host.TargetBytes) == (count, bytes);

        // The exact coverage of every edge: the average of 64 frames that differ by an eighth of a pixel.
        var sum = new int[plain.Length];
        for (int i = 0; i < 64; i++)
        {
            var frame = Take(host, Build(0, true, new((i % 8 - 3.5f) / 8, (i / 8 - 3.5f) / 8)));
            for (int k = 0; k < sum.Length; k++) sum[k] += frame[k];
        }
        File.WriteAllBytes("reference.rgba", [.. sum.Select(s => (byte)((s + 32) / 64))]);

        Console.WriteLine(JsonSerializer.Serialize(new { status, headroom, eight, flat, restored, crowd, small, smallSmooth, effects, smoothEight, skipped, smoothRestored }));

        NativeHost Set(NativeHost target, bool hdr, bool smooth)
        {
            (target.HdrOutput, target.SmoothEdges) = (hdr ? new() : null, smooth);
            return target;
        }

        static NativeHost Fresh() => Open();
    }
#endif
}
