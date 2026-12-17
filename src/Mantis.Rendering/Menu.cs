using System.Numerics;

namespace Mantis.Rendering;

public readonly record struct MenuItem(string Label, bool Enabled = true);
public enum MenuAction { Previous, Next, Confirm }

/// <summary>
/// A vertical menu. Apply actions on input edges during simulation. Drawing never changes focus.
/// Each row keeps its original index even when disabled.
/// </summary>
public sealed class Menu
{
    private readonly MenuItem[] _items;
    private readonly float _labelWidth;

    /// <summary>Index of the focused row, or -1 if nothing is enabled.</summary>
    public int Focus { get; private set; } = -1;
    public int Count => _items.Length;
    public MenuItem this[int index] => _items[index];

    public Menu(params MenuItem[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _items = (MenuItem[])items.Clone();
        foreach (var item in _items)
        {
            if (string.IsNullOrWhiteSpace(item.Label) || PixelFont.Measure(item.Label).Y > 7)
                throw new ArgumentException("Menu rows require a nonempty single-line label.", nameof(items));
            _labelWidth = MathF.Max(_labelWidth, PixelFont.LineWidth(item.Label.Length));
        }
        Move(1);
    }

    private void Move(int step)
    {
        int index = Focus;
        for (int i = 0; i < Count; i++)
        {
            index = (index + step + Count) % Count;
            if (TryFocus(index)) return;
        }
        Focus = -1;
    }

    /// <summary>Wrap around enabled rows. Only confirmation returns a selection.</summary>
    public int? Handle(MenuAction action)
    {
        switch (action)
        {
            case MenuAction.Next: Move(1); break;
            case MenuAction.Previous: Move(-1); break;
            case MenuAction.Confirm: return Focus < 0 ? null : Focus;
            default: throw new ArgumentOutOfRangeException(nameof(action));
        }
        return null;
    }

    public void SetEnabled(int index, bool enabled)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
        _items[index] = _items[index] with { Enabled = enabled };
        if (Focus == -1 || (Focus == index && !enabled)) Move(1);
    }

    public bool TryFocus(int index)
    {
        if ((uint)index >= Count || !_items[index].Enabled) return false;
        Focus = index;
        return true;
    }

    /// <summary>Use the same logical bounds as Draw. Misses and disabled rows preserve focus.</summary>
    public bool TryFocusAt(HudRect bounds, Vector2 point)
    {
        bounds.Check();
        if (Count == 0 || !bounds.Contains(point)) return false;
        return TryFocus(Math.Min(Count - 1, (int)((point.Y - bounds.Y) / bounds.Height * Count)));
    }

    /// <summary>Center each label, shrinking the type uniformly when the longest label needs more room.</summary>
    public void Draw(Hud hud, HudRect bounds, Vector4 background, Vector4 accent, Vector4 text, float scale = 1)
    {
        ArgumentNullException.ThrowIfNull(hud);
        PixelFont.CheckScale(scale);
        bounds.Check();
        if (Count == 0 || bounds.Width == 0 || bounds.Height == 0) return;
        float row = bounds.Height / Count;
        scale = MathF.Min(scale, MathF.Min(row / 11, bounds.Width / (_labelWidth + 8)));
        hud.Fill(bounds, background);
        for (int i = 0; i < Count; i++)
        {
            float top = bounds.Y + i * row;
            if (i == Focus) hud.Fill(new(bounds.X, top, bounds.Width, row), accent);
            var color = i == Focus ? background with { W = 1 } : text;
            if (!_items[i].Enabled) color.W *= .4f;
            hud.Text(bounds.X + bounds.Width / 2, top + (row - 7 * scale) / 2, _items[i].Label,
                color, scale, TextAlign.Center);
        }
    }
}
