using System.Numerics;
using System.Text;

namespace Mantis.Rendering;

/// <summary>Text that wraps to its width. Set Spans for colored runs.</summary>
public sealed class Label : UiElement
{
    private string _text;
    private IReadOnlyList<TextSpan>? _spans;
    private TextLayout? _layout;
    private readonly TextLayoutCache _layouts = new();

    public Label(string text = "", TextStyle? style = null)
    {
        _text = text ?? throw new ArgumentNullException(nameof(text));
        Style = style;
    }

    public string Text
    {
        get => _text;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (_spans == null && _text == value) return;
            _text = value;
            _spans = null;
            InvalidateMeasure();
        }
    }

    /// <summary>Colored runs. Setting them replaces Text with their concatenation.</summary>
    public IReadOnlyList<TextSpan>? Spans
    {
        get => _spans;
        set { _spans = value; _text = value == null ? "" : string.Concat(value.Select(s => s.Text)); InvalidateMeasure(); }
    }

    /// <summary>Overrides the theme's text style.</summary>
    public TextStyle? Style { get; set => SetLayout(ref field, value); }
    public bool Heading { get; set => SetLayout(ref field, value); }
    public Vector4? Color { get; set; }
    public TextAlign Align { get; set => SetLayout(ref field, value); }
    /// <summary>Wrap at the available width. Off keeps one line per paragraph.</summary>
    public bool Wrap { get; set => SetLayout(ref field, value); } = true;
    /// <summary>The layout from the last measure or arrange.</summary>
    public TextLayout? Layout => _layout;

    internal TextStyle Resolved()
    {
        var style = Style ?? (Heading ? Theme.Heading ?? Theme.Text : Theme.Text);
        if (Color is { } color) style = style with { Color = color };
        if (Align != TextAlign.Left) style = style with { Align = Align };
        return style;
    }

    private TextLayout Build(float width)
    {
        var style = Resolved();
        if (!Wrap && Align == TextAlign.Left || !float.IsFinite(width) || width <= 0) width = float.PositiveInfinity;
        return _layout = _layouts.Get(_text, style, width, _spans);
    }

    protected override Vector2 MeasureContent(Vector2 available)
    {
        var layout = Build(Wrap ? available.X : float.PositiveInfinity);
        return new(layout.Width, layout.Height);
    }

    protected override void ArrangeContent(HudRect content) => Build(content.Width);

    protected override void DrawSelf(Hud hud, float opacity)
    {
        var content = Padding.Shrink(Bounds);
        hud.Text(Build(content.Width), content.X, content.Y, new Vector4(1, 1, 1, opacity));
    }
}

/// <summary>A button with text and an optional icon. Click it, or press Accept while it has focus.</summary>
public class Button : UiElement
{
    private readonly Label _label;

    public Button(string text, Action? clicked = null)
    {
        _label = new Label(text) { Wrap = false, HorizontalAlign = UiAlign.Center, VerticalAlign = UiAlign.Center };
        Add(_label);
        if (clicked != null) Clicked += _ => clicked();
    }

    public string Text { get => _label.Text; set => _label.Text = value; }
    public UiTexture? Icon { get; set => SetLayout(ref field, value); }
    /// <summary>The icon's rectangle in texels, or the whole texture.</summary>
    public HudRect? IconSource { get; set; }
    public float IconSize { get; set => SetLayout(ref field, value); } = 16;
    public WidgetLook? Look { get; set; }
    /// <summary>Overrides the theme's text style, for example for a larger or bolder button. The color comes from the look.</summary>
    public TextStyle? Style { get => _label.Style; set => _label.Style = value; }
    public int Clicks { get; private set; }
    public event Action<Button>? Clicked;
    public override bool Focusable => IsEnabled && IsVisible;
    protected WidgetLook CurrentLook => Look ?? Theme.Button;
    protected override Thickness DefaultPadding(UiTheme theme) => theme.ControlPadding;

    protected override Vector2 MeasureContent(Vector2 available)
    {
        var text = base.MeasureContent(available);
        if (Icon != null) text = new(text.X + IconSize + (Text.Length > 0 ? Theme.Spacing : 0), MathF.Max(text.Y, IconSize));
        return text;
    }

    protected override void ArrangeContent(HudRect content)
    {
        if (Icon != null)
        {
            float shift = IconSize + (Text.Length > 0 ? Theme.Spacing : 0);
            content = content with { X = content.X + shift, Width = MathF.Max(0, content.Width - shift) };
        }
        base.ArrangeContent(content);
    }

    protected override void DrawSelf(Hud hud, float opacity)
    {
        var look = CurrentLook;
        hud.Panel(Bounds, Fade(StateLook(look), opacity));
        _label.Color = StateText(look);
        if (Icon != null)
        {
            var content = Padding.Shrink(Bounds);
            float left = Text.Length > 0 ? _label.Bounds.X - IconSize - Theme.Spacing : content.X + (content.Width - IconSize) / 2;
            hud.Image(new(left, content.Y + (content.Height - IconSize) / 2, IconSize, IconSize), Icon, IconSource,
                new Vector4(1, 1, 1, opacity * (IsEnabled ? 1 : .5f)));
        }
    }

    protected internal override void Activate()
    {
        if (!IsEnabled) return;
        Clicks++;
        Clicked?.Invoke(this);
    }
}

/// <summary>A check box with a label.</summary>
public sealed class Toggle : UiElement
{
    private readonly Label _label;
    private bool _value;

    public Toggle(string text, bool value = false)
    {
        _value = value;
        _label = new Label(text) { Wrap = false, VerticalAlign = UiAlign.Center };
        Add(_label);
    }

    public string Text { get => _label.Text; set => _label.Text = value; }
    public bool Value
    {
        get => _value;
        set { if (_value == value) return; _value = value; Changed?.Invoke(this); }
    }
    public event Action<Toggle>? Changed;
    public override bool Focusable => IsEnabled && IsVisible;
    private float BoxSize => Theme.Text.Size * 1.1f;

    protected override Vector2 MeasureContent(Vector2 available)
    {
        var text = base.MeasureContent(available);
        return new(BoxSize + Theme.Spacing + text.X, MathF.Max(BoxSize, text.Y));
    }

    protected override void ArrangeContent(HudRect content)
    {
        float shift = BoxSize + Theme.Spacing;
        base.ArrangeContent(content with { X = content.X + shift, Width = MathF.Max(0, content.Width - shift) });
    }

    protected override void DrawSelf(Hud hud, float opacity)
    {
        var content = Padding.Shrink(Bounds);
        var box = new HudRect(content.X, content.Y + (content.Height - BoxSize) / 2, BoxSize, BoxSize);
        hud.Panel(box, Fade(StateLook(Theme.Field), opacity));
        if (_value)
        {
            float inset = BoxSize * .22f;
            hud.Panel(new(box.X + inset, box.Y + inset, box.Width - 2 * inset, box.Height - 2 * inset),
                new PanelStyle(Fade(IsEnabled ? Theme.Accent : Theme.Field.DisabledText, opacity), Radius: 2));
        }
        _label.Color = StateText(Theme.Field);
    }

    protected internal override void Activate()
    {
        if (IsEnabled) Value = !Value;
    }
}

/// <summary>A horizontal value slider. Left and Right step it; the pointer drags it.</summary>
public sealed class Slider : UiElement
{
    private float _value;

    public Slider(float minimum = 0, float maximum = 1, float value = 0, float step = .1f)
    {
        if (!(float.IsFinite(minimum) && float.IsFinite(maximum) && maximum > minimum)) throw new ArgumentOutOfRangeException(nameof(maximum));
        if (!(float.IsFinite(step) && step > 0)) throw new ArgumentOutOfRangeException(nameof(step));
        (Minimum, Maximum, Step) = (minimum, maximum, step);
        _value = Math.Clamp(value, minimum, maximum);
        MinSize = new(120, 0);
    }

    public float Minimum { get; }
    public float Maximum { get; }
    public float Step { get; }
    public float Value
    {
        get => _value;
        set
        {
            float clamped = Math.Clamp(value, Minimum, Maximum);
            if (clamped == _value) return;
            _value = clamped;
            Changed?.Invoke(this);
        }
    }
    public float Fraction => (_value - Minimum) / (Maximum - Minimum);
    public event Action<Slider>? Changed;
    public override bool Focusable => IsEnabled && IsVisible;

    protected override Vector2 MeasureContent(Vector2 available) => new(0, Theme.Text.Size * 1.2f);

    private HudRect Track
    {
        get
        {
            var content = Padding.Shrink(Bounds);
            float knob = content.Height / 2;
            return new(content.X + knob, content.Y + content.Height / 2 - 2, MathF.Max(0, content.Width - 2 * knob), 4);
        }
    }

    protected override void DrawSelf(Hud hud, float opacity)
    {
        var track = Track;
        var content = Padding.Shrink(Bounds);
        hud.Panel(track, Fade(Theme.Track, opacity));
        hud.Panel(track with { Width = track.Width * Fraction }, new PanelStyle(Fade(IsEnabled ? Theme.Accent : Theme.Field.DisabledText, opacity), Radius: 2));
        float knob = content.Height * .8f;
        float x = track.X + track.Width * Fraction;
        var thumb = Theme.Thumb with { Radius = knob / 2 };
        if (Pressed) thumb = thumb with { Fill = Theme.Accent };
        hud.Panel(new(x - knob / 2, content.Y + (content.Height - knob) / 2, knob, knob), Fade(thumb, opacity));
    }

    protected internal override bool OnKey(UiKey key)
    {
        if (!IsEnabled) return false;
        switch (key)
        {
            case UiKey.Left: Value -= Step; return true;
            case UiKey.Right: Value += Step; return true;
            case UiKey.Home: Value = Minimum; return true;
            case UiKey.End: Value = Maximum; return true;
            default: return false;
        }
    }

    protected internal override void OnPointerDown(Vector2 point) => OnPointerDrag(point);

    protected internal override void OnPointerDrag(Vector2 point)
    {
        var track = Track;
        if (!IsEnabled || track.Width <= 0) return;
        float raw = Minimum + Math.Clamp((point.X - track.X) / track.Width, 0, 1) * (Maximum - Minimum);
        Value = Minimum + MathF.Round((raw - Minimum) / Step) * Step;
    }

    protected internal override void OnPointerUp(Vector2 point, bool inside) { }
}

/// <summary>An image scaled into its box, either stretched or keeping its aspect ratio.</summary>
public sealed class ImageView(UiTexture texture) : UiElement
{
    public UiTexture Texture { get; set => SetLayout(ref field, value); } = texture ?? throw new ArgumentNullException(nameof(texture));
    public HudRect? Source { get; set => SetLayout(ref field, value); }
    public Vector4 Tint { get; set; } = Vector4.One;
    /// <summary>Keep the source's aspect ratio inside the box instead of filling it.</summary>
    public bool Uniform { get; set; } = true;

    private Vector2 SourceSize => Source is { } s ? new(s.Width, s.Height) : new(Texture.Width, Texture.Height);

    protected override Vector2 MeasureContent(Vector2 available) => SourceSize;

    protected override void DrawSelf(Hud hud, float opacity)
    {
        var box = Padding.Shrink(Bounds);
        if (Uniform && box.Width > 0 && box.Height > 0)
        {
            var size = SourceSize;
            float scale = MathF.Min(box.Width / size.X, box.Height / size.Y);
            box = new(box.X + (box.Width - size.X * scale) / 2, box.Y + (box.Height - size.Y * scale) / 2, size.X * scale, size.Y * scale);
        }
        hud.Image(box, Texture, Source, Fade(Tint, opacity));
    }
}

/// <summary>
/// A vertical scrolling viewport for one content element, such as a journal or a long settings page.
/// The wheel scrolls it, the scrollbar drags it, and focus moving to a child scrolls the child into view.
/// </summary>
public sealed class ScrollArea : UiElement
{
    private float _scroll, _contentHeight;
    private bool _dragging;
    private float _dragOffset;

    public ScrollArea(UiElement content)
    {
        Content = Add(content);
    }

    public UiElement Content { get; }
    /// <summary>How far the content has moved up, from 0 to MaxScroll.</summary>
    public float ScrollY
    {
        get => _scroll;
        set => _scroll = Math.Clamp(value, 0, MaxScroll);
    }
    public float MaxScroll => MathF.Max(0, _contentHeight - Padding.Shrink(Bounds).Height);
    /// <summary>Logical units per wheel line. Zero uses three lines of the theme's text.</summary>
    public float LineStep { get; set; }
    protected internal override bool ClipsChildren => true;

    protected override Vector2 MeasureContent(Vector2 available)
    {
        var size = Content.Measure(new(MathF.Max(0, available.X - Content.Margin.Horizontal - Theme.ScrollbarWidth), float.PositiveInfinity))
            + Content.Margin.Size;
        _contentHeight = size.Y;
        return new(size.X + Theme.ScrollbarWidth, float.IsFinite(available.Y) ? MathF.Min(size.Y, available.Y) : size.Y);
    }

    protected override void ArrangeContent(HudRect content)
    {
        _scroll = Math.Clamp(_scroll, 0, MathF.Max(0, _contentHeight - content.Height));
        var slot = new HudRect(content.X, content.Y - _scroll, MathF.Max(0, content.Width - Theme.ScrollbarWidth), _contentHeight);
        Content.Arrange(Place(Content, slot) with { Height = MathF.Max(0, _contentHeight - Content.Margin.Vertical) });
    }

    private (HudRect Track, HudRect Thumb)? Bar
    {
        get
        {
            var content = Padding.Shrink(Bounds);
            if (_contentHeight <= content.Height + .5f || content.Height <= 0) return null;
            float width = Theme.ScrollbarWidth;
            var track = new HudRect(content.X + content.Width - width, content.Y, width, content.Height);
            float length = MathF.Max(width * 2, content.Height * content.Height / _contentHeight);
            float top = track.Y + (track.Height - length) * (MaxScroll > 0 ? _scroll / MaxScroll : 0);
            return (track, new HudRect(track.X, top, width, length));
        }
    }

    protected override void DrawOver(Hud hud, float opacity)
    {
        if (Bar is not var (track, thumb)) return;
        hud.Panel(track, Fade(Theme.Track with { Radius = track.Width / 2 }, opacity));
        hud.Panel(thumb, new PanelStyle(Fade(_dragging ? Theme.Accent : Theme.Button.Hover.Border, opacity), Radius: thumb.Width / 2));
    }

    protected internal override bool OnWheel(float lines)
    {
        if (MaxScroll <= 0) return false;
        float step = LineStep > 0 ? LineStep : Theme.Text.Size * 3;
        float before = _scroll;
        ScrollY -= lines * step;
        return _scroll != before;
    }

    protected internal override void OnPointerDown(Vector2 point)
    {
        if (Bar is not var (track, thumb) || point.X < track.X) return;
        _dragging = true;
        _dragOffset = thumb.Contains(point) ? point.Y - thumb.Y : thumb.Height / 2;
        OnPointerDrag(point);
    }

    protected internal override void OnPointerDrag(Vector2 point)
    {
        if (!_dragging || Bar is not var (track, thumb)) return;
        float room = track.Height - thumb.Height;
        if (room > 0) ScrollY = Math.Clamp((point.Y - _dragOffset - track.Y) / room, 0, 1) * MaxScroll;
    }

    protected internal override void OnPointerUp(Vector2 point, bool inside) => _dragging = false;

    /// <summary>Scroll the least distance that shows the element, which must be inside the content.</summary>
    public void Reveal(UiElement element)
    {
        var view = Padding.Shrink(Bounds);
        var box = element.Bounds;
        if (box.Y < view.Y) ScrollY -= view.Y - box.Y;
        else if (box.Y + box.Height > view.Y + view.Height) ScrollY += MathF.Min(box.Y + box.Height - view.Y - view.Height, box.Y - view.Y);
    }
}

/// <summary>A closed field showing the selected option. Accept or a click opens a list to choose from.</summary>
public sealed class Dropdown : UiElement
{
    private readonly Label _label;
    private readonly string[] _options;
    private (TextStyle Style, float Width)? _widest;
    private int _selected;

    public Dropdown(IEnumerable<string> options, int selected = 0)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.ToArray();
        if (_options.Length == 0) throw new ArgumentException("A dropdown needs options.", nameof(options));
        ArgumentOutOfRangeException.ThrowIfNegative(selected);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(selected, _options.Length);
        _selected = selected;
        _label = new Label(_options[selected]) { Wrap = false, VerticalAlign = UiAlign.Center };
        Add(_label);
    }

    public IReadOnlyList<string> Options => _options;
    public int Selected
    {
        get => _selected;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(value, _options.Length);
            if (value == _selected) return;
            _selected = value;
            _label.Text = _options[value];
            Changed?.Invoke(this);
        }
    }
    public event Action<Dropdown>? Changed;
    public bool IsOpen => Screen?.Layers.Any(l => l is DropdownList list && list.Field == this) == true;
    public override bool Focusable => IsEnabled && IsVisible;
    protected override Thickness DefaultPadding(UiTheme theme) => theme.ControlPadding;
    /// <summary>The most rows the open list shows before it scrolls.</summary>
    public int VisibleRows { get; set; } = 6;

    protected override Vector2 MeasureContent(Vector2 available)
    {
        // The options never change, and color does not change their width.
        var style = _label.Resolved() with { Color = Vector4.One };
        if (_widest is not { } known || !known.Style.Equals(style))
            _widest = known = (style, _options.Max(o => TextLayout.Create(o, style).Width));
        float widest = known.Width;
        float arrow = Theme.Text.Size;
        var text = base.MeasureContent(available);
        return new(widest + Theme.Spacing + arrow, text.Y);
    }

    protected override void DrawSelf(Hud hud, float opacity)
    {
        hud.Panel(Bounds, Fade(IsOpen ? Theme.Field.Pressed : StateLook(Theme.Field), opacity));
        _label.Color = StateText(Theme.Field);
        // A small downward triangle made of stacked bars, which panels can draw without rotation.
        var content = Padding.Shrink(Bounds);
        float size = Theme.Text.Size * .55f, cx = content.X + content.Width - size / 2, cy = content.Y + content.Height / 2;
        var color = Fade(StateText(Theme.Field), opacity);
        const int bars = 4;
        float bar = size * .5f / bars;
        for (int i = 0; i < bars; i++)
        {
            float w = size * (bars - i) / bars;
            hud.Panel(new(cx - w / 2, cy - size * .25f + i * bar, w, bar), new PanelStyle(color));
        }
    }

    protected internal override void Activate()
    {
        if (!IsEnabled || Screen is not { } screen || IsOpen) return;
        screen.OpenPopup(new DropdownList(this));
    }

    internal void Choose(int index)
    {
        Selected = index;
        Screen?.Close(Screen.Layers.OfType<DropdownList>().First(l => l.Field == this));
    }

    /// <summary>The open list: one flat button per option in a scroll area under the field.</summary>
    internal sealed class DropdownList : Box
    {
        public readonly Dropdown Field;
        public readonly Column Rows;
        public readonly ScrollArea Scroll;

        public DropdownList(Dropdown owner)
        {
            Field = owner;
            Rows = new Column { Spacing = 0 };
            for (int i = 0; i < owner._options.Length; i++)
            {
                int index = i;
                var option = new Button(owner._options[i], () => owner.Choose(index)) { Id = $"{owner.Id ?? "dropdown"}.option{i}" };
                option.Look = owner.Theme.Button with
                {
                    Normal = owner.Theme.Popup with { Fill = default, Border = default, BorderWidth = 0 },
                    Hover = owner.Theme.Button.Hover with { Border = default, BorderWidth = 0 },
                    Pressed = owner.Theme.Button.Pressed with { Border = default, BorderWidth = 0 }
                };
                option.Padding = owner.Theme.ControlPadding;
                Rows.Add(option);
                // Children of an open list keep the field's label alignment.
                option.Children[0].HorizontalAlign = UiAlign.Start;
            }
            Scroll = Add(new ScrollArea(Rows));
            Background = owner.Theme.Popup;
            Padding = new Thickness(2);
            DefaultFocus = Rows.Children[owner._selected];
        }

        public UiElement DefaultFocus { get; }

        /// <summary>Under the field, as wide as it, flipped above when the screen has no room below.</summary>
        public HudRect Place(float screenWidth, float screenHeight)
        {
            var field = Field.Bounds;
            float row = Rows.Children[0].DesiredSize.Y;
            float height = MathF.Min(Rows.DesiredSize.Y, row * Field.VisibleRows) + Padding.Vertical;
            float top = field.Y + field.Height + 2;
            if (top + height > screenHeight && field.Y - height - 2 >= 0) top = field.Y - height - 2;
            float width = MathF.Max(field.Width, Rows.DesiredSize.X + Padding.Horizontal + Field.Theme.ScrollbarWidth);
            float left = Math.Clamp(field.X, 0, MathF.Max(0, screenWidth - width));
            return new(left, top, width, MathF.Min(height, MathF.Max(0, screenHeight - top)));
        }
    }
}

/// <summary>
/// An editable text field, single- or multi-line. Typed text inserts at the caret; Left, Right,
/// Home, End, Backspace and Delete edit; Accept submits a single line or breaks a multi-line one.
/// </summary>
public sealed class TextField : UiElement
{
    private readonly StringBuilder _text = new();
    private int _caret;
    private float _blink, _scrollX, _scrollY, _width = float.PositiveInfinity;
    private TextLayout? _layout;
    private readonly TextLayoutCache _layouts = new(), _placeholders = new();

    public TextField(string text = "", bool multiline = false)
    {
        _text.Append(text ?? throw new ArgumentNullException(nameof(text)));
        _caret = _text.Length;
        Multiline = multiline;
        MinSize = new(140, 0);
    }

    public string Text
    {
        get => _text.ToString();
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _text.Clear().Append(value);
            _caret = Math.Min(_caret, _text.Length);
            Changed?.Invoke(this);
        }
    }

    public bool Multiline { get; }
    public string Placeholder { get; set; } = "";
    /// <summary>Most characters (UTF-16 code units) the field holds.</summary>
    public int MaxLength { get; set; } = 256;
    /// <summary>Lines a multi-line field shows before it scrolls.</summary>
    public int Lines { get; set => SetLayout(ref field, value); } = 4;
    /// <summary>The caret as an index into Text.</summary>
    public int Caret
    {
        get => _caret;
        set => _caret = Math.Clamp(value, 0, _text.Length);
    }
    public event Action<TextField>? Changed;
    /// <summary>Accept in a single-line field.</summary>
    public event Action<TextField>? Submitted;
    public override bool Focusable => IsEnabled && IsVisible;
    protected internal override bool ClipsChildren => true;
    protected override Thickness DefaultPadding(UiTheme theme) => theme.ControlPadding;

    private TextLayout Build(float width)
    {
        var style = Theme.Text with { Color = Theme.Field.Text };
        if (!Multiline || !float.IsFinite(width)) width = float.PositiveInfinity;
        var text = _layout != null && _text.Equals(_layout.Text) ? _layout.Text : _text.ToString();
        return _layout = _layouts.Get(text, style, MathF.Max(1, width));
    }

    protected override Vector2 MeasureContent(Vector2 available)
    {
        float line = Build(_width).Lines[0].Height;
        return new(0, Multiline ? line * Lines : line);
    }

    protected override void ArrangeContent(HudRect content)
    {
        _width = content.Width;
        var layout = Build(_width);
        var (x, top, height) = layout.Caret(_caret);
        // Keep the caret in view.
        if (x - _scrollX > content.Width - 2) _scrollX = x - content.Width + 2;
        if (x - _scrollX < 0) _scrollX = x;
        if (top - _scrollY < 0) _scrollY = top;
        if (top + height - _scrollY > content.Height) _scrollY = top + height - content.Height;
        _scrollX = Math.Clamp(_scrollX, 0, MathF.Max(0, layout.Width - content.Width + 2));
        _scrollY = Math.Clamp(_scrollY, 0, MathF.Max(0, layout.Height - content.Height));
    }

    protected override void DrawSelf(Hud hud, float opacity)
    {
        hud.Panel(Bounds, Fade(Focused ? Theme.Field.Pressed : StateLook(Theme.Field), opacity));
        var content = Padding.Shrink(Bounds);
        var layout = Build(content.Width);
        hud.PushClip(content);
        if (_text.Length == 0 && Placeholder.Length > 0)
            hud.Text(_placeholders.Get(Placeholder, Theme.Text with { Color = Theme.Placeholder }, Multiline ? content.Width : float.PositiveInfinity),
                content.X, content.Y, new Vector4(1, 1, 1, opacity));
        else
            hud.Text(layout, content.X - _scrollX, content.Y - _scrollY, new Vector4(1, 1, 1, opacity * (IsEnabled ? 1 : .5f)));
        if (Focused && _blink % 1 < .6f)
        {
            var (x, top, height) = layout.Caret(_caret);
            hud.Panel(new(content.X - _scrollX + x, content.Y - _scrollY + top + height * .1f, 1.5f, height * .8f),
                new PanelStyle(Fade(Theme.Accent, opacity)));
        }
        hud.PopClip();
    }

    internal void Tick(float seconds) => _blink += seconds;

    protected internal override void OnFocusChanged(bool focused) => _blink = 0;

    protected internal override void OnText(string text)
    {
        if (!IsEnabled || text.Length == 0) return;
        if (!Multiline) text = text.Replace("\n", " ").Replace("\r", "");
        int room = MaxLength - _text.Length;
        if (room <= 0) return;
        if (text.Length > room)
        {
            text = text[..room];
            if (char.IsHighSurrogate(text[^1])) text = text[..^1];
        }
        _text.Insert(_caret, text);
        _caret += text.Length;
        _blink = 0;
        Changed?.Invoke(this);
    }

    private int Previous(int index) => index >= 2 && char.IsLowSurrogate(_text[index - 1]) && char.IsHighSurrogate(_text[index - 2]) ? index - 2 : Math.Max(0, index - 1);
    private int Next(int index) => index + 1 < _text.Length && char.IsHighSurrogate(_text[index]) && char.IsLowSurrogate(_text[index + 1]) ? index + 2 : Math.Min(_text.Length, index + 1);

    protected internal override bool OnKey(UiKey key)
    {
        if (!IsEnabled) return false;
        _blink = 0;
        // Edits earlier in this update change the text, so lay it out again before moving by lines.
        var layout = Screen != null ? Build(_width) : null;
        switch (key)
        {
            case UiKey.Left: _caret = Previous(_caret); return true;
            case UiKey.Right: _caret = Next(_caret); return true;
            case UiKey.Home:
                _caret = layout != null ? layout.Lines[layout.LineOf(_caret)].Start : 0;
                return true;
            case UiKey.End:
                _caret = layout != null ? layout.Lines[layout.LineOf(_caret)].End : _text.Length;
                return true;
            case UiKey.Up or UiKey.Down when Multiline && layout != null:
            {
                int line = layout.LineOf(_caret) + (key == UiKey.Up ? -1 : 1);
                if (line < 0 || line >= layout.Lines.Count) return false;
                var (x, _, _) = layout.Caret(_caret);
                var target = layout.Lines[line];
                _caret = layout.IndexAt(new(x, target.Top + target.Height / 2));
                return true;
            }
            case UiKey.Backspace:
                if (_caret == 0) return true;
                int start = Previous(_caret);
                _text.Remove(start, _caret - start);
                _caret = start;
                Changed?.Invoke(this);
                return true;
            case UiKey.Delete:
                if (_caret >= _text.Length) return true;
                _text.Remove(_caret, Next(_caret) - _caret);
                Changed?.Invoke(this);
                return true;
            case UiKey.Accept:
                if (Multiline)
                {
                    OnText("\n");
                    return true;
                }
                Submitted?.Invoke(this);
                return true;
            default: return false;
        }
    }

    protected internal override void OnPointerDown(Vector2 point)
    {
        if (_layout == null) return;
        var content = Padding.Shrink(Bounds);
        _caret = _layout.IndexAt(new(point.X - content.X + _scrollX, point.Y - content.Y + _scrollY));
        _blink = 0;
    }

    protected internal override void OnPointerUp(Vector2 point, bool inside) { }
}

/// <summary>
/// A modal window. Open it with <see cref="UiScreen.Open"/>: everything behind it dims and ignores
/// input, focus stays inside it, and Back closes it when it is dismissable.
/// </summary>
public class Dialog : Box
{
    public Dialog(params UiElement[] children) : base(children)
    {
        Anchor = UiAnchor.Center;
        Padding = new Thickness(16);
    }

    /// <summary>Back, or a click outside it, closes the dialog.</summary>
    public bool Dismissable { get; set; } = true;
    /// <summary>The element focused when the dialog opens, or its first focusable one.</summary>
    public UiElement? DefaultFocus { get; set; }
    public event Action<Dialog>? Closed;
    internal void RaiseClosed() => Closed?.Invoke(this);

    protected override void DrawSelf(Hud hud, float opacity)
    {
        hud.Panel(Bounds, Fade(Background ?? Theme.Dialog, opacity));
    }
}
