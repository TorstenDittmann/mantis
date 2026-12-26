using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// A node of a retained interface tree. Layout measures each element's desired size, then arranges
/// it in the space its parent assigns. Children of a plain element stack on top of each other, each
/// placed by its anchor or alignment and margin. Bounds include the element's visual offset.
/// </summary>
public abstract class UiElement
{
    private readonly List<UiElement> _children = [];
    internal UiScreen? Owner;

    public string? Id { get; set; }
    public UiElement? Parent { get; private set; }
    public IReadOnlyList<UiElement> Children => _children;
    /// <summary>Space outside the element, inside the slot its parent gives it.</summary>
    public Thickness Margin { get; set => SetLayout(ref field, value); }
    private Thickness? _padding;
    /// <summary>Space between the element's edge and its content. Controls default to the theme's control padding.</summary>
    public Thickness Padding
    {
        get => _padding ?? (Screen is { } screen ? DefaultPadding(screen.Theme) : default);
        set => SetLayout(ref _padding, value);
    }
    protected virtual Thickness DefaultPadding(UiTheme theme) => default;
    public Vector2 MinSize { get; set => SetLayout(ref field, value); }
    /// <summary>A fixed width or height, overriding the measured one.</summary>
    public float? Width { get; set => SetLayout(ref field, value); }
    public float? Height { get; set => SetLayout(ref field, value); }
    /// <summary>The share of leftover space a row or column gives this element.</summary>
    public float Grow { get; set => SetLayout(ref field, value); }
    public UiAlign HorizontalAlign { get; set; }
    public UiAlign VerticalAlign { get; set; }
    /// <summary>Anchors within the parent's content box. When set they replace the alignments.</summary>
    public UiAnchor? Anchor { get; set; }
    public bool Visible { get; set => SetLayout(ref field, value); } = true;
    public bool Enabled { get; set; } = true;
    /// <summary>Multiplies the alpha of the element and its children. Tween it to fade.</summary>
    public float Opacity { get; set; } = 1;
    /// <summary>Moves the element and its children after layout. Tween it to slide.</summary>
    public Vector2 Offset { get; set; }
    /// <summary>Text shown near the element after the pointer rests on it or keys focus it.</summary>
    public string? Tooltip { get; set; }
    /// <summary>The arranged box in logical units, including Offset.</summary>
    public HudRect Bounds { get; private set; }
    public Vector2 DesiredSize { get; private set; }

    /// <summary>The screen this element is shown on, through its root or the layer that holds it.</summary>
    public UiScreen? Screen => Owner ?? Parent?.Screen;
    protected UiTheme Theme => Screen?.Theme ?? throw new InvalidOperationException("The element is not on a screen.");

    /// <summary>Whether keys and the pointer can focus this element.</summary>
    public virtual bool Focusable => false;
    public bool IsEnabled => Enabled && (Parent?.IsEnabled ?? true);
    public bool IsVisible => Visible && (Parent?.IsVisible ?? true);
    public bool Hovered => Screen?.Hovered == this;
    public bool Pressed => Screen?.Pressed == this;
    public bool Focused => Screen?.Focused == this;

    public T Add<T>(T child) where T : UiElement
    {
        ArgumentNullException.ThrowIfNull(child);
        if (child.Parent != null || child.Owner != null) throw new InvalidOperationException("The element already has a parent.");
        for (var ancestor = this; ancestor != null; ancestor = ancestor.Parent)
            if (ancestor == child) throw new InvalidOperationException("An element cannot contain itself.");
        _children.Add(child);
        child.Parent = this;
        InvalidateMeasure();
        return child;
    }

    public void Remove(UiElement child)
    {
        if (child.Parent != this) return;
        Screen?.Forget(child);
        _children.Remove(child);
        child.Parent = null;
        InvalidateMeasure();
    }

    public void Clear()
    {
        foreach (var child in _children.ToArray()) Remove(child);
    }

    /// <summary>This element and its descendants in tree order.</summary>
    public IEnumerable<UiElement> Descendants()
    {
        yield return this;
        foreach (var child in _children)
            foreach (var d in child.Descendants()) yield return d;
    }

    public UiElement? Find(string id) => Descendants().FirstOrDefault(e => e.Id == id);

    private UiTheme? _measuredTheme;
    private Vector2 _constraint;

    /// <summary>Invalidate this node and its ancestors after a change to content or layout.</summary>
    public void InvalidateMeasure()
    {
        for (UiElement? node = this; node != null; node = node.Parent) node._measuredTheme = null;
    }

    protected void SetLayout<T>(ref T storage, T value)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value)) return;
        storage = value;
        InvalidateMeasure();
    }

    public Vector2 Measure(Vector2 available)
    {
        if (!Visible) return DesiredSize = Vector2.Zero;
        var theme = Screen is { CacheMeasurements: true } screen ? screen.Theme : null;
        if (theme != null && ReferenceEquals(theme, _measuredTheme) && available == _constraint) return DesiredSize;
        // A caller can measure a subtree directly with constraints other than its parent's.
        if (_measuredTheme != null && Parent?._measuredTheme != null) Parent.InvalidateMeasure();
        _measuredTheme = null;
        var inner = new Vector2(Width ?? available.X, Height ?? available.Y) - Padding.Size;
        var content = MeasureContent(Vector2.Max(inner, Vector2.Zero));
        var size = content + Padding.Size;
        if (Width is { } w) size.X = w;
        if (Height is { } h) size.Y = h;
        _measuredTheme = theme;
        _constraint = available;
        return DesiredSize = Vector2.Max(size, MinSize);
    }

    /// <summary>The content's size for the available content box. By default the largest child with its margin.</summary>
    protected virtual Vector2 MeasureContent(Vector2 available)
    {
        var size = Vector2.Zero;
        foreach (var child in _children)
            size = Vector2.Max(size, child.Measure(Vector2.Max(available - child.Margin.Size, Vector2.Zero)) + child.Margin.Size);
        return size;
    }

    public void Arrange(HudRect slot)
    {
        Bounds = slot with { X = slot.X + Offset.X, Y = slot.Y + Offset.Y };
        if (!Visible) return;
        ArrangeContent(Padding.Shrink(Bounds));
    }

    /// <summary>Place children in the content box. By default each child by its anchor or alignment.</summary>
    protected virtual void ArrangeContent(HudRect content)
    {
        foreach (var child in _children) child.Arrange(Place(child, content));
    }

    /// <summary>The box a child takes in a slot: anchors, or alignment at its desired size, inside its margin.</summary>
    protected internal static HudRect Place(UiElement child, HudRect slot)
    {
        if (child.Anchor is { } a)
        {
            float left = slot.X + slot.Width * a.MinX, top = slot.Y + slot.Height * a.MinY;
            float right = slot.X + slot.Width * a.MaxX, bottom = slot.Y + slot.Height * a.MaxY;
            var size = child.DesiredSize;
            // A collapsed anchor axis takes the desired size, centered on, left of or right of the anchor.
            if (a.MaxX <= a.MinX) (left, right) = Collapsed(left, size.X, child.Margin.Left, child.Margin.Right, a.MinX);
            else (left, right) = (left + child.Margin.Left, right - child.Margin.Right);
            if (a.MaxY <= a.MinY) (top, bottom) = Collapsed(top, size.Y, child.Margin.Top, child.Margin.Bottom, a.MinY);
            else (top, bottom) = (top + child.Margin.Top, bottom - child.Margin.Bottom);
            return new(left, top, MathF.Max(0, right - left), MathF.Max(0, bottom - top));
        }
        var inner = child.Margin.Shrink(slot);
        // A fixed width or height keeps its size where the alignment would stretch it.
        var (x, w) = Align(child.Width != null && child.HorizontalAlign == UiAlign.Stretch ? UiAlign.Start : child.HorizontalAlign, inner.X, inner.Width, child.DesiredSize.X);
        var (y, h) = Align(child.Height != null && child.VerticalAlign == UiAlign.Stretch ? UiAlign.Start : child.VerticalAlign, inner.Y, inner.Height, child.DesiredSize.Y);
        return new(x, y, w, h);

        static (float, float) Collapsed(float at, float size, float before, float after, float fraction) =>
            fraction <= 0 ? (at + before, at + before + size)
            : fraction >= 1 ? (at - after - size, at - after)
            : (at - size / 2 + before - after, at + size / 2 + before - after);
    }

    private static (float Start, float Size) Align(UiAlign align, float start, float space, float desired)
    {
        float size = MathF.Min(desired, space);
        return align switch
        {
            UiAlign.Start => (start, size),
            UiAlign.Center => (start + (space - size) / 2, size),
            UiAlign.End => (start + space - size, size),
            _ => (start, space)
        };
    }

    /// <summary>Draw the element, then its children.</summary>
    public void Draw(Hud hud, float opacity = 1)
    {
        if (!Visible) return;
        opacity *= Math.Clamp(Opacity, 0, 1);
        if (opacity <= 0) return;
        DrawSelf(hud, opacity);
        bool clip = ClipsChildren;
        if (clip) hud.PushClip(Padding.Shrink(Bounds));
        foreach (var child in _children) child.Draw(hud, opacity);
        if (clip) hud.PopClip();
        DrawOver(hud, opacity);
    }

    protected virtual void DrawSelf(Hud hud, float opacity) { }
    /// <summary>Draw over the children, such as a scrollbar.</summary>
    protected virtual void DrawOver(Hud hud, float opacity) { }
    /// <summary>Children outside the content box are hidden and cannot be hit.</summary>
    protected internal virtual bool ClipsChildren => false;

    /// <summary>Handle a key while focused. Return false to let the screen move focus or go back.</summary>
    protected internal virtual bool OnKey(UiKey key) => false;
    protected internal virtual void OnText(string text) { }
    protected internal virtual void OnPointerDown(Vector2 point) { }
    protected internal virtual void OnPointerDrag(Vector2 point) { }
    /// <summary>The pointer was released. Inside is true when it was released over the element.</summary>
    protected internal virtual void OnPointerUp(Vector2 point, bool inside)
    {
        if (inside) Activate();
    }
    /// <summary>Scroll by wheel lines. Return true when the element used it.</summary>
    protected internal virtual bool OnWheel(float lines) => false;
    /// <summary>Accept on a focused element, or a click.</summary>
    protected internal virtual void Activate() { }
    protected internal virtual void OnFocusChanged(bool focused) { }

    protected static PanelStyle Fade(PanelStyle style, float opacity) => style.Faded(opacity);

    protected static Vector4 Fade(Vector4 color, float opacity) => color with { W = color.W * opacity };

    /// <summary>The look for the element's current state.</summary>
    protected PanelStyle StateLook(WidgetLook look) =>
        !IsEnabled ? look.Disabled : Pressed ? look.Pressed : Hovered && Screen!.Device == UiDevice.Pointer ? look.Hover : look.Normal;

    /// <summary>The text color for the element's current state.</summary>
    protected Vector4 StateText(WidgetLook look) => !IsEnabled ? look.DisabledText
        : (Pressed ? look.PressedText : null)
        ?? (Hovered && Screen!.Device == UiDevice.Pointer ? look.HoverText : Focused && Screen!.Device == UiDevice.Keys ? look.FocusText : null)
        ?? look.Text;
}

/// <summary>A plain container with an optional panel behind its children.</summary>
public class Box : UiElement
{
    public PanelStyle? Background { get; set; }

    public Box(params UiElement[] children)
    {
        foreach (var child in children) Add(child);
    }

    protected override void DrawSelf(Hud hud, float opacity)
    {
        if (Background is { } style) hud.Panel(Bounds, Fade(style, opacity));
    }
}

/// <summary>Children side by side along one axis with spacing. Leftover space goes to children with Grow.</summary>
public abstract class Stack : Box
{
    private readonly bool _horizontal;
    public float Spacing { get; set => SetLayout(ref field, value); } = float.NaN;
    /// <summary>Where children sit along the axis when none of them grow.</summary>
    public UiAlign Justify { get; set; } = UiAlign.Start;

    protected Stack(bool horizontal, UiElement[] children) : base(children) => _horizontal = horizontal;

    private float Gap => float.IsNaN(Spacing) ? Screen?.Theme.Spacing ?? 0 : Spacing;

    private static float Along(Vector2 v, bool horizontal) => horizontal ? v.X : v.Y;
    private static float Across(Vector2 v, bool horizontal) => horizontal ? v.Y : v.X;

    protected override Vector2 MeasureContent(Vector2 available)
    {
        float along = 0, across = 0;
        int shown = 0;
        foreach (var child in Children)
        {
            if (!child.Visible) continue;
            var room = _horizontal
                ? new Vector2(float.PositiveInfinity, available.Y - child.Margin.Vertical)
                : new Vector2(available.X - child.Margin.Horizontal, float.PositiveInfinity);
            var size = child.Measure(Vector2.Max(room, Vector2.Zero)) + child.Margin.Size;
            along += Along(size, _horizontal);
            across = MathF.Max(across, Across(size, _horizontal));
            shown++;
        }
        along += Gap * Math.Max(0, shown - 1);
        return _horizontal ? new(along, across) : new(across, along);
    }

    protected override void ArrangeContent(HudRect content)
    {
        var visible = Children.Where(c => c.Visible).ToArray();
        float total = 0, grow = 0;
        foreach (var child in visible)
        {
            total += Along(child.DesiredSize + child.Margin.Size, _horizontal);
            grow += MathF.Max(0, child.Grow);
        }
        float space = _horizontal ? content.Width : content.Height;
        float gaps = Gap * Math.Max(0, visible.Length - 1);
        float extra = MathF.Max(0, space - total - gaps);
        float position = (_horizontal ? content.X : content.Y) + (grow > 0 ? 0 : Justify switch
        {
            UiAlign.Center => extra / 2, UiAlign.End => extra, _ => 0
        });
        foreach (var child in visible)
        {
            float size = Along(child.DesiredSize + child.Margin.Size, _horizontal)
                + (grow > 0 ? extra * MathF.Max(0, child.Grow) / grow : 0);
            var slot = _horizontal ? new HudRect(position, content.Y, size, content.Height)
                : new HudRect(content.X, position, content.Width, size);
            var placed = Place(child, slot);
            // Along the axis the child fills its slot.
            placed = _horizontal ? placed with { X = slot.X + child.Margin.Left, Width = MathF.Max(0, size - child.Margin.Horizontal) }
                : placed with { Y = slot.Y + child.Margin.Top, Height = MathF.Max(0, size - child.Margin.Vertical) };
            if (child.Anchor == null) child.Arrange(placed);
            else child.Arrange(Place(child, slot));
            position += size + Gap;
        }
    }
}

/// <summary>Children left to right.</summary>
public sealed class Row(params UiElement[] children) : Stack(true, children);

/// <summary>Children top to bottom.</summary>
public sealed class Column(params UiElement[] children) : Stack(false, children);

/// <summary>Children left to right, wrapping to a new line when the width runs out, like words.</summary>
public sealed class Flow : Box
{
    public Flow(params UiElement[] children) : base(children) { }
    public float Spacing { get; set => SetLayout(ref field, value); } = float.NaN;
    private float Gap => float.IsNaN(Spacing) ? Screen?.Theme.Spacing ?? 0 : Spacing;

    private IEnumerable<(UiElement Child, float X, float Y, float LineHeight)> Lines(float width)
    {
        float x = 0, y = 0, line = 0;
        var row = new List<(UiElement, float)>();
        foreach (var child in Children.Where(c => c.Visible))
        {
            var size = child.DesiredSize + child.Margin.Size;
            if (x > 0 && x + size.X > width)
            {
                foreach (var (c, cx) in row) yield return (c, cx, y, line);
                row.Clear();
                y += line + Gap;
                x = line = 0;
            }
            row.Add((child, x));
            x += size.X + Gap;
            line = MathF.Max(line, size.Y);
        }
        foreach (var (c, cx) in row) yield return (c, cx, y, line);
    }

    protected override Vector2 MeasureContent(Vector2 available)
    {
        foreach (var child in Children) child.Measure(new(float.PositiveInfinity, float.PositiveInfinity));
        float width = 0, height = 0;
        foreach (var (child, x, y, line) in Lines(available.X))
        {
            width = MathF.Max(width, x + child.DesiredSize.X + child.Margin.Horizontal);
            height = MathF.Max(height, y + line);
        }
        return new(width, height);
    }

    protected override void ArrangeContent(HudRect content)
    {
        foreach (var (child, x, y, line) in Lines(content.Width))
        {
            var slot = new HudRect(content.X + x, content.Y + y, child.DesiredSize.X + child.Margin.Horizontal, line);
            child.Arrange(Place(child, slot));
        }
    }
}

/// <summary>Children in rows of equal-width columns, for inventories and settings pages. Rows are as tall as their tallest cell.</summary>
public sealed class Grid : Box
{
    private float[] _rows = [];

    public Grid(int columns, params UiElement[] children) : base(children)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        Columns = columns;
    }

    public int Columns { get; }
    public float Spacing { get; set => SetLayout(ref field, value); } = float.NaN;
    private float Gap => float.IsNaN(Spacing) ? Screen?.Theme.Spacing ?? 0 : Spacing;

    protected override Vector2 MeasureContent(Vector2 available)
    {
        float gap = Gap;
        float cell = float.IsFinite(available.X) ? MathF.Max(0, (available.X - gap * (Columns - 1)) / Columns) : float.PositiveInfinity;
        float widest = 0, height = 0;
        int capacity = Children.Count == 0 ? 0 : 1 + (Children.Count - 1) / Columns;
        if (_rows.Length < capacity) _rows = new float[capacity];
        int visible = 0;
        for (int i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            if (!child.Visible) continue;
            var size = child.Measure(new(MathF.Max(0, cell - child.Margin.Horizontal), float.PositiveInfinity)) + child.Margin.Size;
            widest = MathF.Max(widest, size.X);
            int row = visible / Columns;
            if (visible++ % Columns == 0) _rows[row] = 0;
            _rows[row] = MathF.Max(_rows[row], size.Y);
        }
        int rows = visible == 0 ? 0 : 1 + (visible - 1) / Columns;
        for (int i = 0; i < rows; i++) height += _rows[i];
        return new(widest * Columns + gap * (Columns - 1), height + gap * Math.Max(0, rows - 1));
    }

    protected override void ArrangeContent(HudRect content)
    {
        float gap = Gap;
        float cell = MathF.Max(0, (content.Width - gap * (Columns - 1)) / Columns);
        float y = content.Y;
        int row = 0, column = 0;
        for (int i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            if (!child.Visible) continue;
            child.Arrange(Place(child, new(content.X + column * (cell + gap), y, cell, _rows[row])));
            if (++column == Columns)
            {
                y += _rows[row++] + gap;
                column = 0;
            }
        }
    }
}
