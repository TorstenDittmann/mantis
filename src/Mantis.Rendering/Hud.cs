using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

public enum TextAlign { Left, Center, Right }

/// <summary>Logical top-left origin. The right and bottom edges are exclusive for picking.</summary>
public readonly record struct HudRect(float X, float Y, float Width, float Height)
{
    public bool Contains(Vector2 point) => point.X >= X && point.Y >= Y && point.X < X + Width && point.Y < Y + Height;

    internal void Check()
    {
        if (!(Width >= 0 && Height >= 0 && float.IsFinite(X + Width) && float.IsFinite(Y + Height)))
            throw new ArgumentOutOfRangeException(nameof(HudRect));
    }
}

/// <summary>
/// Reusable immediate-mode screen overlay. Begin a frame, draw in logical units, then append to a scene.
/// A custom scene atlas needs a solid white texel at whiteUv (top left by default).
/// </summary>
public sealed class Hud
{
    private readonly Mesh _quad;
    private readonly float _minWidth, _minHeight;
    private readonly List<Instance> _items = [];
    private Instance[] _previous = [];

    public float Width { get; private set; }
    public float Height { get; private set; }

    public Hud(float minimumWidth = 320, float minimumHeight = 180, Vector2 whiteUv = default)
    {
        if (!float.IsFinite(minimumWidth) || minimumWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(minimumWidth));
        if (!float.IsFinite(minimumHeight) || minimumHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(minimumHeight));
        if (whiteUv.X is not (>= 0 and <= 1) || whiteUv.Y is not (>= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(whiteUv));
        Width = _minWidth = minimumWidth;
        Height = _minHeight = minimumHeight;
        _quad = new([Point(0, 0), Point(1, 0), Point(1, 1), Point(0, 1)], [0, 1, 2, 0, 2, 3]);

        Vertex Point(float x, float y) => new(new(x, y, 0), Vector3.Zero, Vector4.One, whiteUv);
    }

    /// <summary>Clear the draw list and expand one axis to match the viewport without stretching text.</summary>
    public void Begin(float aspect)
    {
        if (!(aspect > 0 && float.IsFinite(_minWidth / aspect) && float.IsFinite(_minHeight * aspect)))
            throw new ArgumentOutOfRangeException(nameof(aspect));
        Width = MathF.Max(_minWidth, _minHeight * aspect);
        Height = MathF.Max(_minHeight, _minWidth / aspect);
        _items.Clear();
    }

    /// <summary>Convert top-left normalized pointer coordinates to logical positions.</summary>
    public Vector2 Point(Vector2 normalized) => normalized * new Vector2(Width, Height);

    public void Fill(HudRect area, Vector4 color)
    {
        area.Check();
        CheckColor(color);
        if (color.W > 0) Quad(area, color);
    }

    private static void CheckColor(Vector4 color)
    {
        if (!float.IsFinite(color.X) || !float.IsFinite(color.Y) || !float.IsFinite(color.Z) || !float.IsFinite(color.W))
            throw new ArgumentOutOfRangeException(nameof(color));
    }

    /// <summary>Draw a horizontal gauge. Values outside the unit interval saturate.</summary>
    public void Meter(HudRect area, float fraction, Vector4 background, Vector4 fill)
    {
        if (!float.IsFinite(fraction)) throw new ArgumentOutOfRangeException(nameof(fraction));
        Fill(area, background);
        Fill(area with { Width = area.Width * Math.Clamp(fraction, 0, 1) }, fill);
    }

    /// <summary>Draw text from its top edge. Each line is aligned independently to x.</summary>
    public void Text(float x, float y, ReadOnlySpan<char> text, Vector4 color,
        float scale = 1, TextAlign align = TextAlign.Left)
    {
        PixelFont.CheckScale(scale);
        CheckColor(color);
        if (!float.IsFinite(x) || !float.IsFinite(y)) throw new ArgumentException("Expected a finite text position.");
        float anchor = align switch
        {
            TextAlign.Left => 0, TextAlign.Center => .5f, TextAlign.Right => 1,
            _ => throw new ArgumentOutOfRangeException(nameof(align))
        };
        if (color.W <= 0 || text.IsEmpty) return;
        float left = 0;
        Action<int, int, int> paint = (col, row, run) =>
            Quad(new(left + col * scale, y + row * scale, scale, run * scale), color);
        foreach (var line in text.EnumerateLines())
        {
            left = x - PixelFont.LineWidth(line.Length) * scale * anchor;
            PixelFont.Runs(line, paint);
            y += PixelFont.LineHeight * scale;
        }
    }

    private void Quad(HudRect box, Vector4 color)
    {
        float l = MathF.Max(0, box.X), r = MathF.Min(Width, box.X + box.Width);
        float t = MathF.Max(0, box.Y), b = MathF.Min(Height, box.Y + box.Height);
        if (!(r > l && b > t)) return;
        var model = Matrix4x4.CreateScale((r - l) / Width * 2, (b - t) / Height * -2, 1);
        model.M41 = l / Width * 2 - 1;
        model.M42 = 1 - t / Height * 2;
        _items.Add(new(model, color));
    }

    /// <summary>Publish one immutable batch. Identical frames reuse the previous instance buffer.</summary>
    public void AppendTo(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (_items.Count == 0) return;
        if (!CollectionsMarshal.AsSpan(_items).SequenceEqual(_previous)) _previous = _items.ToArray();
        scene.Batches.Add(new(_quad, _previous) { Passes = RenderPass.Overlay });
    }
}
