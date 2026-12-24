using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A level of random tiles where every texel has its own color, seen through windows of many sizes. The native run also
// writes what each window must show, worked out for each of its pixels from the level alone.
internal static partial class Program
{
    private const int Tile = 16, Columns = 48, Rows = 30, ViewWidth = 320, ViewHeight = 180;
    private static readonly Vector4 Magenta = new(1, 0, 1, 1);
    private static readonly SeededRandom Random = new(7);
    private static readonly Tile[] Cells = [.. Enumerable.Range(0, Columns * Rows).Select(i =>
        i % Columns < 2 || Random.Value() < .3f ? new Tile(Random.Next(4), (TileFlip)Random.Next(8)) : default)];
    private static readonly Atlas Image = Picture();
    private static readonly TileLayer Layer = Fill();
    private static readonly TileArt Art = new(new TileMap("level", Columns, Rows, Tile, Tile, [new TileSet("tiles", 4, Tile, Tile)], [Layer]), Image);
    private static readonly TileCollider Solid = new([Layer], (layer, x, y) => layer[x, y].IsEmpty ? null : TileShape.Solid);
    private static readonly Light2D Lamp = new(new(330, 210), 120, new(1, .8f, .5f)) { Size = 0, Reach = 6 };

    public readonly record struct Case(int Width, int Height, float X, float Y, bool Bars, bool Fine, bool Smooth, bool Lit);

    private static Atlas Picture()
    {
        var pixels = new byte[4 * Tile * Tile * 4];
        for (int t = 0; t < 4; t++)
            for (int y = 0; y < Tile; y++)
                for (int x = 0; x < Tile; x++)
                {
                    int at = (y * 4 * Tile + t * Tile + x) * 4;
                    (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = ((byte)(x * 16), (byte)(y * 16), (byte)(40 + t * 40), 255);
                }
        return new(4 * Tile, Tile, pixels);
    }

    private static TileLayer Fill()
    {
        var layer = new TileLayer("ground", Columns, Rows, Tile, Tile);
        for (int i = 0; i < Cells.Length; i++) layer[i % Columns, i / Columns] = Cells[i];
        return layer;
    }

    private static Scene Build(Case c)
    {
        var canvas = new Canvas2D(new(ViewWidth, ViewHeight) { Fit = c.Bars ? PixelFit.Bars : PixelFit.Expand, FineCamera = c.Fine, Smooth = c.Smooth }) { Background = Magenta };
        canvas.Begin(c.Width, c.Height, new(c.X, c.Y));
        if (c.Lit)
        {
            canvas.Ambient = new(.1f, .1f, .15f);
            canvas.CastShadows(Solid);
            canvas.Add(Lamp);
            // The ground takes the light too, so shadows fall on something.
            canvas.Fill(new(-1000, -1000), new(4000, 4000), new(.8f, .8f, .8f, 1));
        }
        canvas.Draw(Art, 0);
        if (!c.Smooth) canvas.Fill(new(300, 200), new(9, 5), new(1, 1, 1, .5f), 0);
        if (!c.Smooth)
        {
            canvas.Screen();
            canvas.Fill(new(3, 3), new(5, 4), new(0, 1, 0, 1));
        }
        return new() { Canvas = canvas };
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int width, int height, float x, float y, bool bars, bool fine, bool smooth, bool lit) =>
        Renderer.Render(Build(new(width, height, x, y, bars, fine, smooth, lit)));
#else
    public static void Main(string[] args)
    {
        var cases = System.Text.Json.JsonSerializer.Deserialize<Case[]>(File.ReadAllText(args[0]))!;
        for (int i = 0; i < cases.Length; i++)
        {
            var c = cases[i];
            using var host = new NativeHost(c.Width, c.Height, true, "Canvas", "review");
            host.Draw(Build(c), $"{i}.png");
            File.WriteAllBytes($"{i}.rgb", Reference(c));
        }
        // A map that Tiled saved, to compare with the picture that Tiled drew of it.
        var map = Mantis.Game.MapFile.Load("cave.tmx", path => File.OpenRead(Path.Combine(args[1], path)))[0];
        var canvas = new Canvas2D(new(133, 83)) { Background = new(128 / 255f, 128 / 255f, 128 / 255f, 1) };
        canvas.Begin(399, 249, new(66, 41));
        foreach (var layer in map.Map.Layers)
            if (layer.Name != "things") canvas.Draw(map, layer, 0);
        using var window = new NativeHost(399, 249, true, "Canvas", "review");
        window.Draw(new Scene { Canvas = canvas }, "map.png");
    }

    private static float Round(float v) => MathF.Floor(v + .5f);

    private static byte[] Reference(Case c)
    {
        var bytes = new byte[c.Width * c.Height * 3];
        float fit = MathF.Min((float)c.Width / ViewWidth, (float)c.Height / ViewHeight), scale = c.Smooth ? fit : MathF.Floor(fit);
        int left = 0, top = 0, width = c.Width, height = c.Height;
        if (c.Bars) (width, height) = (c.Smooth ? (int)Round(ViewWidth * fit) : ViewWidth * (int)scale, c.Smooth ? (int)Round(ViewHeight * fit) : ViewHeight * (int)scale);
        (left, top) = ((c.Width - width) / 2, (c.Height - height) / 2);
        // The corner of the visible part in window pixels.
        float cornerX, cornerY;
        if (c.Smooth || c.Fine) (cornerX, cornerY) = (Round((c.X - width / scale / 2) * scale), Round((c.Y - height / scale / 2) * scale));
        else (cornerX, cornerY) = ((Round(c.X) - MathF.Floor(MathF.Ceiling(width / scale) / 2)) * scale, (Round(c.Y) - MathF.Floor(MathF.Ceiling(height / scale) / 2)) * scale);
        Parallel.For(0, c.Height, y =>
        {
            for (int x = 0; x < c.Width; x++)
            {
                var color = Vector3.Zero;
                if (x >= left && y >= top && x < left + width && y < top + height)
                {
                    float wx = cornerX + x - left, wy = cornerY + y - top;
                    // In a smooth view the edges between tiles round to window pixels, and the inside is only checked for its tile.
                    int cellX = Cell(wx, scale, c.Smooth), cellY = Cell(wy, scale, c.Smooth);
                    int px = (int)MathF.Floor(wx / scale), py = (int)MathF.Floor(wy / scale);
                    color = Color(cellX, cellY, px - cellX * Tile, py - cellY * Tile, c);
                    if (c.Lit) color *= Light(px + .5f, py + .5f);
                    if (!c.Smooth && px is >= 300 and < 309 && py is >= 200 and < 205) color = (color + Vector3.One) / 2;
                    int sx = (int)((x - left) / scale), sy = (int)((y - top) / scale);
                    if (!c.Smooth && sx is >= 3 and < 8 && sy is >= 3 and < 7) color = new(0, 1, 0);
                }
                for (int k = 0; k < 3; k++) bytes[(y * c.Width + x) * 3 + k] = (byte)MathF.Round(Math.Clamp(color[k], 0, 1) * 255);
            }
        });
        return bytes;
    }

    private static int Cell(float at, float scale, bool smooth)
    {
        int cell = (int)MathF.Floor(at / (Tile * scale));
        if (!smooth) return cell;
        while (at < Round(cell * Tile * scale)) cell--;
        while (at >= Round((cell + 1) * Tile * scale)) cell++;
        return cell;
    }

    private static Vector3 Color(int x, int y, int u, int v, Case c)
    {
        var tile = x >= 0 && y >= 0 && x < Columns && y < Rows ? Cells[y * Columns + x] : default;
        if (tile.IsEmpty) return c.Lit ? new(.8f) : new(1, 0, 1);
        // Back from the screen to the image: undo the mirrors, then the diagonal.
        if ((tile.Flip & TileFlip.X) != 0) u = 15 - u;
        if ((tile.Flip & TileFlip.Y) != 0) v = 15 - v;
        if ((tile.Flip & TileFlip.Diagonal) != 0) (u, v) = (v, u);
        return new Vector3(u * 16, v * 16, 40 + tile.Id * 40) / 255;
    }

    // Walk from the lamp to the pixel. The first solid tile may be lit for a few pixels.
    private static Vector3 Light(float x, float y)
    {
        var ambient = new Vector3(.1f, .1f, .15f);
        var way = new Vector2(x, y) - Lamp.Position;
        float distance = way.Length();
        if (distance >= Lamp.Radius) return ambient;
        const float step = .1f;
        for (float t = 0; t < distance; t += step)
        {
            var at = Lamp.Position + way * (t / distance);
            int cx = (int)MathF.Floor(at.X / Tile), cy = (int)MathF.Floor(at.Y / Tile);
            if (Cells[cy * Columns + cx].IsEmpty) continue;
            if (distance > t + Lamp.Reach) return ambient;
            break;
        }
        return ambient + Lamp.Color * (1 - distance / Lamp.Radius);
    }
#endif
}
