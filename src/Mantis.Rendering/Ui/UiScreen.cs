using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// The root of an interface: lays out a tree in the HUD's logical units, routes pointer, key and text
/// input, moves focus between widgets with arrows, Tab or a d-pad, stacks modal dialogs and popups,
/// shows tooltips and runs tweens. Update needs no GPU, so a headless test can navigate and activate
/// widgets and assert their state. Draw it into a Hud after Begin.
/// </summary>
public sealed class UiScreen
{
    private readonly List<UiElement> _layers = [];
    private Vector2? _pointer;
    private bool _wasDown;
    private UiElement? _tooltipSource;
    private float _tooltipTime;
    private Vector2 _tooltipAt;
    private readonly TextLayoutCache _tooltips = new();
    private readonly Dictionary<UiElement, UiElement?> _returnFocus = [];

    public UiScreen(UiTheme theme, UiElement root)
    {
        Theme = theme ?? throw new ArgumentNullException(nameof(theme));
        ArgumentNullException.ThrowIfNull(root);
        if (root.Parent != null || root.Owner != null) throw new InvalidOperationException("The root already has a parent.");
        Root = root;
        root.Owner = this;
    }

    public UiTheme Theme { get; set; }
    /// <summary>Reuse measurements until content, constraints or theme change. Custom elements
    /// must call InvalidateMeasure when their desired size can change. Arrangement stays live.</summary>
    public bool CacheMeasurements { get; set; }
    public UiElement Root { get; }
    /// <summary>Open dialogs and popups, bottom to top. Only the top one takes input.</summary>
    public IReadOnlyList<UiElement> Layers => _layers;
    public float Width { get; private set; }
    public float Height { get; private set; }
    public UiElement? Focused { get; private set; }
    public UiElement? Hovered { get; private set; }
    public UiElement? Pressed { get; private set; }
    /// <summary>The device that last moved: Keys show the focus ring, Pointer shows hover.</summary>
    public UiDevice Device { get; private set; } = UiDevice.Pointer;
    public UiTweens Tweens { get; } = new();
    /// <summary>Arrow navigation past the last widget in a direction wraps to the other end.</summary>
    public bool WrapFocus { get; set; } = true;
    /// <summary>The tooltip shown now, if any.</summary>
    public string? ActiveTooltip => _tooltipSource is { } source && _tooltipTime >= Theme.TooltipDelay ? source.Tooltip : null;
    /// <summary>Back with no dialog or popup open, for the game to leave the screen.</summary>
    public event Action<UiScreen>? BackPressed;

    private UiElement Active => _layers.Count > 0 ? _layers[^1] : Root;

    public UiElement? Find(string id) => Root.Find(id) ?? _layers.Select(l => l.Find(id)).FirstOrDefault(e => e != null);

    /// <summary>Open a modal dialog over the screen and focus inside it.</summary>
    public void Open(Dialog dialog) => Push(dialog, dialog.DefaultFocus);

    internal void OpenPopup(Dropdown.DropdownList popup) => Push(popup, popup.DefaultFocus);

    private void Push(UiElement layer, UiElement? focus)
    {
        ArgumentNullException.ThrowIfNull(layer);
        if (layer.Parent != null || layer.Owner != null) throw new InvalidOperationException("The element is already shown.");
        layer.Owner = this;
        _returnFocus[layer] = Focused;
        _layers.Add(layer);
        Layout();
        SetFocus(focus != null && focus.Focusable ? focus : Focusables(layer).FirstOrDefault());
    }

    /// <summary>Close a dialog or popup and give focus back to what had it before.</summary>
    public void Close(UiElement layer)
    {
        int index = _layers.IndexOf(layer);
        if (index < 0) return;
        // Layers above it close with it.
        for (int i = _layers.Count - 1; i >= index; i--)
        {
            var closing = _layers[i];
            _layers.RemoveAt(i);
            closing.Owner = null;
            foreach (var e in closing.Descendants()) Forget(e);
            var previous = _returnFocus.GetValueOrDefault(closing);
            _returnFocus.Remove(closing);
            if (i == index) SetFocus(previous != null && previous.Focusable && Contains(Active, previous) ? previous : null);
            if (closing is Dialog dialog) dialog.RaiseClosed();
        }
    }

    internal void Forget(UiElement element)
    {
        foreach (var e in element.Descendants())
        {
            if (Focused == e) SetFocus(null);
            if (Hovered == e) Hovered = null;
            if (Pressed == e) Pressed = null;
            if (_tooltipSource == e) _tooltipSource = null;
        }
    }

    private static bool Contains(UiElement root, UiElement element)
    {
        for (var e = element; e != null; e = e.Parent)
            if (e == root) return true;
        return false;
    }

    /// <summary>Focus an element on the active layer, or clear focus with null.</summary>
    public bool Focus(UiElement? element)
    {
        if (element != null && (!element.Focusable || !Contains(Active, element))) return false;
        SetFocus(element);
        return true;
    }

    private void SetFocus(UiElement? element)
    {
        if (Focused == element) return;
        var previous = Focused;
        Focused = element;
        previous?.OnFocusChanged(false);
        element?.OnFocusChanged(true);
        if (element != null)
        {
            Layout();
            for (var e = element.Parent; e != null; e = e.Parent)
                if (e is ScrollArea scroll) scroll.Reveal(element);
            Layout();
        }
    }

    /// <summary>Focusable elements of a layer in tree order, skipping hidden branches.</summary>
    public static IEnumerable<UiElement> Focusables(UiElement root)
    {
        if (!root.Visible || !root.IsEnabled) yield break;
        if (root.Focusable) yield return root;
        foreach (var child in root.Children)
            foreach (var e in Focusables(child)) yield return e;
    }

    private void Layout()
    {
        var full = new HudRect(0, 0, Width, Height);
        Root.Measure(new(Width, Height));
        Root.Arrange(Root.Anchor != null ? Anchored(Root, full) : Root.Margin.Shrink(full));
        foreach (var layer in _layers)
        {
            if (layer is Dropdown.DropdownList list)
            {
                list.Measure(new(Width, Height));
                list.Arrange(list.Place(Width, Height));
                continue;
            }
            layer.Measure(new(Width, Height));
            layer.Arrange(Anchored(layer, full));
        }
    }

    private static HudRect Anchored(UiElement element, HudRect full) => UiElement.Place(element, full);

    /// <summary>Lay out at the HUD's logical size, apply one update's input and advance time.</summary>
    public void Update(UiInput input, float width, float height)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!(float.IsFinite(width) && width > 0 && float.IsFinite(height) && height > 0)) throw new ArgumentOutOfRangeException(nameof(width));
        if (!(float.IsFinite(input.DeltaTime) && input.DeltaTime >= 0)) throw new ArgumentOutOfRangeException(nameof(input));
        (Width, Height) = (width, height);
        Layout();
        if (Focused != null && (!Focused.Focusable || !Contains(Active, Focused))) SetFocus(null);

        // The keys go to what the pointer focused, so without button events of its own the pointer comes first.
        bool buttons = false;
        foreach (var e in input.Events) buttons |= e.Button != null;
        if (!buttons) Pointer(input.Pointer, input.PointerDown, input.Wheel);
        foreach (var (key, text, button, down) in input.Events)
            if (button != null)
            {
                Pointer(button, down, 0);
                // The next event sees what this one opened, closed or moved.
                Layout();
            }
            else if (text == null) Key(key);
            else Focused?.OnText(text);
        if (buttons) Pointer(input.Pointer, input.PointerDown, input.Wheel);

        Tweens.Advance(input.DeltaTime);
        TickFields(Active, input.DeltaTime);
        Tooltip(input.DeltaTime);
        Layout();
    }

    private static void TickFields(UiElement element, float seconds)
    {
        if (element is TextField field) field.Tick(seconds);
        for (int i = 0; i < element.Children.Count; i++) TickFields(element.Children[i], seconds);
    }

    private void Pointer(Vector2? point, bool down, float wheel)
    {
        bool moved = point != _pointer;
        down &= point != null;
        if (point != null && (moved && _pointer != null || down != _wasDown || wheel != 0)) Device = UiDevice.Pointer;
        _pointer = point;
        var hit = point is { } p ? HitTest(Active, p) : null;
        Hovered = Interactive(hit);

        if (down && !_wasDown && point is { } press)
        {
            if (_layers.Count > 0 && !Active.Bounds.Contains(press) && Light(Active))
            {
                // A click outside a popup or a dismissable dialog closes it and goes no further.
                Close(Active);
                Hovered = null;
            }
            else if (Hovered != null && Hovered.IsEnabled)
            {
                Pressed = Hovered;
                if (Pressed.Focusable) SetFocus(Pressed);
                Pressed.OnPointerDown(press);
            }
            else if (hit != null && Scrollable(hit) is { } scroll)
            {
                Pressed = scroll;
                scroll.OnPointerDown(press);
            }
        }
        else if (down && Pressed != null && point is { } drag) Pressed.OnPointerDrag(drag);
        if (!down && _wasDown && Pressed != null)
        {
            var released = Pressed;
            Pressed = null;
            var at = point ?? new Vector2(float.NaN);
            released.OnPointerUp(at, point != null && released.Bounds.Contains(at) && Clipped(released, at) && released.IsEnabled);
        }
        _wasDown = down;

        if (wheel != 0 && hit != null)
            for (var e = hit; e != null; e = e.Parent)
                if (e.OnWheel(wheel)) break;
    }

    private static bool Light(UiElement layer) => layer is Dropdown.DropdownList || layer is Dialog { Dismissable: true };

    private static UiElement? Interactive(UiElement? hit)
    {
        for (var e = hit; e != null; e = e.Parent)
            if (e.Focusable || e.Tooltip != null) return e;
        return null;
    }

    private static ScrollArea? Scrollable(UiElement hit)
    {
        for (var e = hit; e != null; e = e.Parent)
            if (e is ScrollArea scroll) return scroll;
        return null;
    }

    // Clipping ancestors hide the parts of their children outside their content box.
    private static bool Clipped(UiElement element, Vector2 point)
    {
        for (var e = element.Parent; e != null; e = e.Parent)
            if (e.ClipsChildren && !e.Padding.Shrink(e.Bounds).Contains(point)) return false;
        return true;
    }

    /// <summary>The deepest visible element under a point on a layer, honoring clipping, topmost child first.</summary>
    public static UiElement? HitTest(UiElement root, Vector2 point)
    {
        if (!root.Visible || root.Opacity <= 0) return null;
        bool inside = root.Bounds.Contains(point);
        if (root.ClipsChildren && !root.Padding.Shrink(root.Bounds).Contains(point)) return inside ? root : null;
        for (int i = root.Children.Count - 1; i >= 0; i--)
            if (HitTest(root.Children[i], point) is { } hit) return hit;
        return inside ? root : null;
    }

    private void Key(UiKey key)
    {
        if (key is UiKey.Up or UiKey.Down or UiKey.Left or UiKey.Right or UiKey.Next or UiKey.Previous) Device = UiDevice.Keys;
        _tooltipTime = 0;
        if (Focused != null && Focused.OnKey(key)) return;
        switch (key)
        {
            case UiKey.Up: Move(new(0, -1)); break;
            case UiKey.Down: Move(new(0, 1)); break;
            case UiKey.Left: Move(new(-1, 0)); break;
            case UiKey.Right: Move(new(1, 0)); break;
            case UiKey.Next: Cycle(1); break;
            case UiKey.Previous: Cycle(-1); break;
            case UiKey.Accept:
                Device = UiDevice.Keys;
                if (Focused == null) SetFocus(Focusables(Active).FirstOrDefault());
                else Focused.Activate();
                break;
            case UiKey.Back:
                if (_layers.Count > 0 && Light(Active)) Close(Active);
                else if (_layers.Count == 0) BackPressed?.Invoke(this);
                break;
        }
    }

    private void Cycle(int step)
    {
        var all = Focusables(Active).ToList();
        if (all.Count == 0) return;
        int index = Focused == null ? (step > 0 ? -1 : 0) : all.IndexOf(Focused);
        SetFocus(all[((index + step) % all.Count + all.Count) % all.Count]);
    }

    /// <summary>
    /// Focus the nearest widget in a direction: the smallest distance along it plus twice the gap
    /// across it, so a widget in line wins over a closer one off to the side.
    /// </summary>
    private void Move(Vector2 direction)
    {
        var all = Focusables(Active).ToList();
        if (Focused == null)
        {
            SetFocus(all.FirstOrDefault());
            return;
        }
        var from = Focused.Bounds;
        UiElement? best = null;
        float bestScore = float.MaxValue;
        foreach (var candidate in all)
        {
            if (candidate == Focused) continue;
            var to = candidate.Bounds;
            float along = Along(from, to, direction);
            if (along < 0) continue;
            float score = along + 2 * Across(from, to, direction);
            if (score < bestScore) (best, bestScore) = (candidate, score);
        }
        if (best == null && WrapFocus)
        {
            // Wrap to the farthest widget the other way that lines up with this one.
            float farthest = float.MinValue;
            foreach (var candidate in all)
            {
                if (candidate == Focused) continue;
                var to = candidate.Bounds;
                if (Across(from, to, direction) > 0) continue;
                float distance = Along(to, from, direction);
                if (distance > farthest) (best, farthest) = (candidate, distance);
            }
        }
        if (best != null) SetFocus(best);
    }

    // How far a box lies beyond another in a direction, comparing the leading edges; negative when it does not.
    private static float Along(HudRect from, HudRect to, Vector2 direction)
    {
        Vector2 a = new(from.X + from.Width / 2, from.Y + from.Height / 2), b = new(to.X + to.Width / 2, to.Y + to.Height / 2);
        float centers = Vector2.Dot(b - a, direction);
        if (centers <= .5f) return -1;
        float gap = direction.X > 0 ? to.X - (from.X + from.Width) : direction.X < 0 ? from.X - (to.X + to.Width)
            : direction.Y > 0 ? to.Y - (from.Y + from.Height) : from.Y - (to.Y + to.Height);
        return MathF.Max(0, gap) + centers * .001f;
    }

    // The gap between two boxes across a direction, zero when they overlap on that axis.
    private static float Across(HudRect from, HudRect to, Vector2 direction)
    {
        if (direction.X != 0)
            return MathF.Max(0, MathF.Max(to.Y - (from.Y + from.Height), from.Y - (to.Y + to.Height)));
        return MathF.Max(0, MathF.Max(to.X - (from.X + from.Width), from.X - (to.X + to.Width)));
    }

    private void Tooltip(float seconds)
    {
        var source = Device == UiDevice.Pointer ? Hovered : Focused;
        if (source?.Tooltip == null || Pressed != null) source = null;
        if (source != _tooltipSource)
        {
            _tooltipSource = source;
            _tooltipTime = 0;
        }
        if (source == null) return;
        _tooltipTime += seconds;
        _tooltipAt = Device == UiDevice.Pointer && _pointer is { } p ? p + new Vector2(10, 14)
            : new(source.Bounds.X, source.Bounds.Y + source.Bounds.Height + 4);
    }

    /// <summary>Draw the screen, its dialogs and popups, the focus ring and any tooltip. Call between Hud.Begin and AppendTo.</summary>
    public void Draw(Hud hud)
    {
        ArgumentNullException.ThrowIfNull(hud);
        Root.Draw(hud);
        foreach (var layer in _layers)
        {
            if (layer is Dialog) hud.Panel(new(0, 0, hud.Width, hud.Height), new PanelStyle(Theme.Scrim));
            layer.Draw(hud);
        }
        if (Focused != null && Device == UiDevice.Keys && Focused.IsVisible)
        {
            var b = Focused.Bounds;
            float w = Theme.FocusRingWidth, gap = w + 1;
            int pushed = 0;
            for (var e = Focused.Parent; e != null; e = e.Parent)
                if (e.ClipsChildren)
                {
                    hud.PushClip(new(e.Bounds.X - gap, e.Bounds.Y - gap, e.Bounds.Width + 2 * gap, e.Bounds.Height + 2 * gap));
                    pushed++;
                }
            hud.Panel(new(b.X - gap, b.Y - gap, b.Width + 2 * gap, b.Height + 2 * gap),
                new PanelStyle(default, Theme.FocusRing, w, Theme.Button.Normal.Radius + gap));
            for (int i = 0; i < pushed; i++) hud.PopClip();
        }
        if (ActiveTooltip is { } text)
        {
            var layout = _tooltips.Get(text, Theme.Text with { Size = Theme.Text.Size * .85f }, MathF.Min(240, hud.Width * .5f));
            var pad = Theme.ControlPadding;
            float w = layout.Width + pad.Horizontal, h = layout.Height + pad.Vertical;
            float x = Math.Clamp(_tooltipAt.X, 0, MathF.Max(0, hud.Width - w)), y = _tooltipAt.Y;
            if (y + h > hud.Height) y = MathF.Max(0, _tooltipAt.Y - h - 24);
            hud.Panel(new(x, y, w, h), Theme.Tooltip);
            hud.Text(layout, x + pad.Left, y + pad.Top);
        }
    }
}
