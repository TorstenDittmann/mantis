using System.Numerics;

namespace Mantis.Rendering;

/// <summary>What a <see cref="PixelView"/> does with a window that is not a whole multiple of its size.</summary>
public enum PixelFit
{
    /// <summary>Show more of the world, so the picture fills the window.</summary>
    Expand,
    /// <summary>Show exactly the asked size with bars around it.</summary>
    Bars
}

/// <summary>
/// How a <see cref="Canvas2D"/> fills the window. Width and Height are the pixels of art that are always visible, such as 320×180.
/// Every one of them covers the same whole number of window pixels, as many as fit. Only a window smaller than that shows a
/// picture that is scaled down.
/// </summary>
public readonly record struct PixelView(int Width, int Height)
{
    public PixelFit Fit { get; init; }
    /// <summary>
    /// Draw at the size of the window with soft scaling, for painted art instead of pixel art. The visible part then fits the
    /// window exactly along one side.
    /// </summary>
    public bool Smooth { get; init; }
    /// <summary>
    /// Move the camera in steps of window pixels instead of art pixels. Scrolling is finer, but a sprite that the camera follows
    /// exactly then trembles by a part of an art pixel.
    /// </summary>
    public bool FineCamera { get; init; }
}

// Where the art goes in one frame. The canvas draws into a target of its own, at one texel per art pixel or, in a
// smooth view, at the size of the window. A rectangle of the window then shows it.
internal readonly record struct CanvasFrame
{
    /// <summary>Texels of the target per pixel of the world.</summary>
    public float Unit { get; init; }
    public int TargetWidth { get; init; }
    public int TargetHeight { get; init; }
    /// <summary>The top left corner of the target in the world, times <see cref="Unit"/>. Always whole.</summary>
    public Vector2 Origin { get; init; }
    /// <summary>The top left corner of the visible part in the world.</summary>
    public Vector2 Corner { get; init; }
    /// <summary>The size of the visible part in pixels of the world.</summary>
    public Vector2 Visible { get; init; }
    /// <summary>The part of the window that shows the target.</summary>
    public int Left { get; init; }
    public int Top { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    /// <summary>Window pixels per texel, whole unless the window is too small.</summary>
    public float Scale { get; init; }
    /// <summary>Window pixels of the target that lie left of and above the visible part.</summary>
    public Vector2 Shift { get; init; }

    private static float Round(float value) => MathF.Floor(value + .5f);

    public static CanvasFrame Make(PixelView view, int width, int height, Vector2 camera)
    {
        if (view.Width <= 0 || view.Height <= 0) throw new ArgumentOutOfRangeException(nameof(view), "A view needs a size.");
        // Tools without an image see the smallest picture.
        if (width <= 0 || height <= 0) (width, height) = (view.Width, view.Height);
        bool bars = view.Fit == PixelFit.Bars;
        float fit = MathF.Min((float)width / view.Width, (float)height / view.Height);
        if (view.Smooth)
        {
            int w = bars ? Math.Clamp((int)Round(view.Width * fit), 1, width) : width, h = bars ? Math.Clamp((int)Round(view.Height * fit), 1, height) : height;
            var visible = new Vector2(w / fit, h / fit);
            Vector2 origin = new(Round((camera.X - visible.X / 2) * fit), Round((camera.Y - visible.Y / 2) * fit));
            return new()
            {
                Unit = fit, TargetWidth = w, TargetHeight = h, Origin = origin, Corner = origin / fit, Visible = visible,
                Left = (width - w) / 2, Top = (height - h) / 2, Width = w, Height = h, Scale = 1
            };
        }
        float scale = fit >= 1 ? MathF.Floor(fit) : fit;
        int areaWidth = width, areaHeight = height, columns, rows;
        if (bars)
        {
            (columns, rows) = (view.Width, view.Height);
            (areaWidth, areaHeight) = (Math.Clamp((int)Round(columns * scale), 1, width), Math.Clamp((int)Round(rows * scale), 1, height));
        }
        else (columns, rows) = ((int)MathF.Ceiling(width / scale - 1e-3f), (int)MathF.Ceiling(height / scale - 1e-3f));
        // The corner lies on a window pixel, or on an art pixel. Half the size rounds down, so the middle stays put.
        Vector2 half = new(MathF.Floor(columns / 2f), MathF.Floor(rows / 2f)), corner;
        if (view.FineCamera && scale >= 1)
            corner = new(Round((camera.X - areaWidth / scale / 2) * scale) / scale, Round((camera.Y - areaHeight / scale / 2) * scale) / scale);
        else corner = new Vector2(Round(camera.X), Round(camera.Y)) - half;
        Vector2 whole = new(MathF.Floor(corner.X), MathF.Floor(corner.Y)), part = corner - whole;
        return new()
        {
            // One more texel on the far sides covers what the shift uncovers.
            Unit = 1, TargetWidth = columns + 1, TargetHeight = rows + 1, Origin = whole, Corner = corner, Visible = new(areaWidth / scale, areaHeight / scale),
            Left = (width - areaWidth) / 2, Top = (height - areaHeight) / 2, Width = areaWidth, Height = areaHeight, Scale = scale,
            Shift = new(Round(part.X * scale), Round(part.Y * scale))
        };
    }
}
