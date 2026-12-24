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

/// <summary>A rounded interface panel: fill, an inner border and a corner radius, all in logical units.</summary>
public readonly record struct PanelStyle(Vector4 Fill, Vector4 Border = default, float BorderWidth = 0, float Radius = 0)
{
    internal PanelStyle Faded(float opacity) =>
        opacity >= 1 ? this : this with { Fill = Fill with { W = Fill.W * opacity }, Border = Border with { W = Border.W * opacity } };

    internal void Check()
    {
        Hud.CheckColor(Fill);
        Hud.CheckColor(Border);
        if (!(float.IsFinite(BorderWidth) && BorderWidth >= 0)) throw new ArgumentOutOfRangeException(nameof(BorderWidth));
        if (!(float.IsFinite(Radius) && Radius >= 0)) throw new ArgumentOutOfRangeException(nameof(Radius));
    }
}

/// <summary>
/// Reusable immediate-mode screen overlay. Begin a frame, draw in logical units, then append to a scene.
/// Fill, Meter and pixel Text draw with the scene atlas, which needs a solid white texel at whiteUv
/// (top left by default). Panels, images and font text draw with the screen interface program.
/// </summary>
public sealed partial class Hud
{
    private readonly Mesh _quad;
    private readonly float _minWidth, _minHeight;
    private readonly List<Instance> _items = [];
    // Consecutive draws that share a program and texture. Null is the basic program and the scene atlas.
    private readonly List<(UiTexture? Texture, int Start, bool Samples)> _segments = [];
    private readonly List<Instance[]> _previous = [];
    private readonly Stack<HudRect> _clips = [];
    private HudRect _clip;

    public float Width { get; private set; }
    public float Height { get; private set; }
    /// <summary>Glyph pages for font text. Pass one atlas to several HUDs to share glyphs.</summary>
    public GlyphAtlas Glyphs { get; }
    /// <summary>The clip rectangle for panels, images and font text. Pixel text and fills clip to the screen.</summary>
    public HudRect Clip => _clip;

    public Hud(float minimumWidth = 320, float minimumHeight = 180, Vector2 whiteUv = default, GlyphAtlas? glyphs = null)
    {
        Glyphs = glyphs ?? new GlyphAtlas();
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
        _segments.Clear();
        _clips.Clear();
        _clip = new(0, 0, Width, Height);
        Glyphs.NextFrame();
    }

    /// <summary>Limit later panels, images and font text to the intersection of the current clip and area.</summary>
    public void PushClip(HudRect area)
    {
        area.Check();
        _clips.Push(_clip);
        float l = MathF.Max(_clip.X, area.X), t = MathF.Max(_clip.Y, area.Y);
        float r = MathF.Min(_clip.X + _clip.Width, area.X + area.Width), b = MathF.Min(_clip.Y + _clip.Height, area.Y + area.Height);
        _clip = new(l, t, MathF.Max(0, r - l), MathF.Max(0, b - t));
    }

    public void PopClip()
    {
        if (_clips.Count == 0) throw new InvalidOperationException("PopClip without a matching PushClip.");
        _clip = _clips.Pop();
    }

    /// <summary>Convert top-left normalized pointer coordinates to logical positions.</summary>
    public Vector2 Point(Vector2 normalized) => normalized * new Vector2(Width, Height);

    public void Fill(HudRect area, Vector4 color)
    {
        area.Check();
        CheckColor(color);
        if (color.W > 0) Quad(area, color);
    }

    internal static void CheckColor(Vector4 color)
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
        Segment(null, false);
        _items.Add(new(model, color));
    }

    // Start a new segment unless the last one can take this draw. Panels sample nothing, so they
    // join any interface segment, and a segment of panels alone takes the first texture drawn after.
    private void Segment(UiTexture? texture, bool samples)
    {
        if (_segments.Count > 0)
        {
            var (last, start, sampled) = _segments[^1];
            if (texture == null ? last == null : last != null && (!samples || !sampled || ReferenceEquals(last, texture)))
            {
                if (samples && !sampled) _segments[^1] = (texture, start, true);
                return;
            }
        }
        _segments.Add((texture, _items.Count, samples));
    }

    // Each matrix row is one vec4 instance attribute of the interface program. See ui.vert.wgsl.
    internal static Matrix4x4 Rows(Vector4 a, Vector4 b, Vector4 c, Vector4 d) =>
        new(a.X, a.Y, a.Z, a.W, b.X, b.Y, b.Z, b.W, c.X, c.Y, c.Z, c.W, d.X, d.Y, d.Z, d.W);

    private Vector4 ClipRect => new(_clip.X / Width * 2 - 1, 1 - _clip.Y / Height * 2,
        (_clip.X + _clip.Width) / Width * 2 - 1, 1 - (_clip.Y + _clip.Height) / Height * 2);

    private bool Visible(float l, float t, float r, float b) =>
        r > _clip.X && b > _clip.Y && l < _clip.X + _clip.Width && t < _clip.Y + _clip.Height && r > l && b > t;

    internal const float PanelBleed = 1;

    private Vector4 Corners(float l, float t, float r, float b) =>
        new(l / Width * 2 - 1, 1 - t / Height * 2, r / Width * 2 - 1, 1 - b / Height * 2);

    /// <summary>A rounded panel with an optional inner border. The radius shrinks to fit small panels.</summary>
    public void Panel(HudRect area, PanelStyle style)
    {
        area.Check();
        style.Check();
        if (style.Fill.W <= 0 && (style.Border.W <= 0 || style.BorderWidth <= 0)) return;
        if (!Visible(area.X, area.Y, area.X + area.Width, area.Y + area.Height)) return;
        Segment(UiTexture.Blank, false);
        var border = Vector4.Max(style.Border, Vector4.Zero);
        // The quad reaches one unit past the box, so the antialiased edge never lies on a triangle's
        // edge, where GPUs may disagree about which pixels to rasterize. See ui.vert.wgsl.
        _items.Add(new(Rows(
            Corners(area.X - PanelBleed, area.Y - PanelBleed, area.X + area.Width + PanelBleed, area.Y + area.Height + PanelBleed),
            new(area.Width / 2, area.Height / 2, style.Radius, style.BorderWidth),
            border, ClipRect), style.Fill));
    }

    /// <summary>Draw an image, or the source rectangle of it in texels, stretched over area.</summary>
    public void Image(HudRect area, UiTexture image, HudRect? source = null, Vector4? tint = null)
    {
        ArgumentNullException.ThrowIfNull(image);
        area.Check();
        var color = tint ?? Vector4.One;
        CheckColor(color);
        var from = source ?? new HudRect(0, 0, image.Width, image.Height);
        from.Check();
        if (color.W <= 0 || !Visible(area.X, area.Y, area.X + area.Width, area.Y + area.Height)) return;
        Segment(image, true);
        _items.Add(new(Rows(
            Corners(area.X, area.Y, area.X + area.Width, area.Y + area.Height),
            new(from.X / image.Width, from.Y / image.Height, (from.X + from.Width) / image.Width, (from.Y + from.Height) / image.Height),
            // A view's texture decodes its display colors when sampled. The program encodes them again.
            new(-2, image.Feed != null ? 1 : 0, 0, 0), ClipRect), color));
    }

    /// <summary>
    /// Draw what a <see cref="CameraView"/> sees, such as a minimap, a mirror or a security camera. The picture is opaque
    /// apart from the tint. The view belongs in <see cref="Scene.Views"/> on every frame that should update it.
    /// </summary>
    public void Image(HudRect area, RenderTexture view, HudRect? source = null, Vector4? tint = null) =>
        Image(area, UiTexture.FromView(view), source, tint);

    /// <summary>
    /// Draw laid-out font text with its top-left corner at (x, y). Tint multiplies every glyph's color,
    /// for example to fade text out. Glyphs rasterize into <see cref="Glyphs"/> on first use.
    /// </summary>
    public void Text(TextLayout layout, float x, float y, Vector4? tint = null) => Text(layout, x, y, tint, int.MaxValue);

    /// <summary>The same with only the characters before an index, for text that appears bit by bit in its final place.</summary>
    public void Text(TextLayout layout, float x, float y, Vector4? tint, int characters)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (!float.IsFinite(x) || !float.IsFinite(y)) throw new ArgumentException("Expected a finite text position.");
        var multiply = tint ?? Vector4.One;
        CheckColor(multiply);
        if (multiply.W <= 0) return;
        var clip = ClipRect;
        float bias = Glyphs.EmSize / 40f, slant = .2f * Height / Width;
        foreach (var glyph in layout.Glyphs)
        {
            if (glyph.Index >= characters) break;
            var color = glyph.Color * multiply;
            if (color.W <= 0) continue;
            var slot = Glyphs.Get(glyph.Font, glyph.Glyph);
            if (slot.Empty) continue;
            float size = glyph.Size;
            float l = x + glyph.X + slot.Left * size, t = y + glyph.Baseline + slot.Top * size;
            float r = x + glyph.X + slot.Right * size, b = y + glyph.Baseline + slot.Bottom * size;
            float lean = glyph.Slant ? .2f * (b - t) : 0;
            if (!Visible(l, t, r + lean, b)) continue;
            var page = slot.Page;
            Segment(page, true);
            _items.Add(new(Rows(
                Corners(l, t, r, b),
                new((float)slot.X / page.Width, (float)slot.Y / page.Height,
                    (float)(slot.X + slot.Width) / page.Width, (float)(slot.Y + slot.Height) / page.Height),
                new(-1, 2 * GlyphAtlas.Spread, glyph.Embolden ? bias : 0, glyph.Slant ? slant : 0),
                clip), color));
        }
    }

    /// <summary>Lay out and draw font text in one call. Keep the returned layout to measure it, or cache it across frames.</summary>
    public TextLayout Text(float x, float y, string text, TextStyle style, float maxWidth = float.PositiveInfinity)
    {
        var layout = TextLayout.Create(text, style, maxWidth);
        Text(layout, x, y);
        return layout;
    }

    /// <summary>Publish the draws in order as immutable batches. Identical frames reuse the previous instance buffers.</summary>
    public void AppendTo(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        Glyphs.Publish();
        if (_items.Count == 0) return;
        var items = CollectionsMarshal.AsSpan(_items);
        for (int i = 0; i < _segments.Count; i++)
        {
            var (texture, start, _) = _segments[i];
            int end = i + 1 < _segments.Count ? _segments[i + 1].Start : items.Length;
            var slice = items[start..end];
            if (i >= _previous.Count) _previous.Add([]);
            if (!slice.SequenceEqual(_previous[i])) _previous[i] = slice.ToArray();
            scene.Batches.Add(new(texture?.Quad ?? _quad, _previous[i]) { Passes = RenderPass.Overlay });
        }
    }
}
