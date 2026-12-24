using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A line of the notebook that can be chosen. Turning it left or right changes a value.</summary>
/// <param name="Amount">A value from 0 to 10, which stands there as strokes in groups of five.</param>
internal sealed record Pick(string Text, Action? Choose = null, string? Value = null, int Amount = -1, Action<int>? Turn = null);

/// <summary>
/// The notebook in the hands of whoever plays: which leaves lie open, what can be chosen on them and where the pencil points. It follows ticks and
/// buttons only. <see cref="Desk"/> draws it, <see cref="Pages"/> writes it.
/// </summary>
internal sealed class Notebook
{
    public const int Turning = 54;
    public string Left { get; private set; } = "title"; public string Right { get; private set; } = "plain"; private string? _wasLeft, _wasRight; private bool _back;
    private int _turned, _written, _now, _held, _wait; private bool _whole;
    public Pick[] Rows { get; private set; } = []; public int Chosen { get; private set; } private bool _mouse; private Vector2 _tip = new(700, 700); private Vector2 _from; private int _moved;
    /// <summary>The last buttons came from a gamepad, so prompts name its buttons.</summary>
    public bool Pad { get; private set; }
    /// <summary>Where the first line of a menu stands on its page, and how far the next one is below it, in pixels of a <see cref="Sheet"/>.</summary>
    public const float First = 380, Step = 106, Size = 62;
    public Action? Leave { get; set; }

    public void Reset() { (Left, Right, _wasLeft, _wasRight, _back, _turned, _written, _now, _held, _wait, _whole, Rows, Chosen, _mouse, _moved, Leave) = ("title", "plain", null, null, false, -999, 0, 0, 0, 0, true, [], 0, false, -999, null); }

    /// <summary>Open two pages. Without <paramref name="turn"/> they lie there at once.</summary>
    /// <param name="turn">1 turns a leaf forward, -1 back, and 0 changes what stands there without turning.</param>
    /// <param name="write">Let a hand write them.</param>
    public void Open(string left, string right, int turn = 1, bool write = false, Pick[]? rows = null, int chosen = 0)
    {
        if (turn != 0) (_wasLeft, _wasRight, _back, _turned) = (Left, Right, turn < 0, _now);
        (Left, Right, Rows, Chosen, _whole, _written) = (left, right, rows ?? [], chosen, !write, _now + (turn != 0 ? Turning : 0)); Aim();
    }
    /// <summary>The same lines with another value among them.</summary>
    public void Renew(string left, string right, Pick[] rows) { (Left, Right, Rows, Chosen) = (left, right, rows, Math.Clamp(Chosen, 0, Math.Max(0, rows.Length - 1))); }
    public bool Rests => _now - _turned > Turning;
    /// <summary>Ticks since the hand began to write.</summary>
    public int Written => _now - _written;
    public void Finish() => _whole = true;
    /// <summary>Let a hand write what is new on the pages that lie open.</summary>
    public void Write() => (_whole, _written) = (false, _now + 30);
    public bool Whole => _whole;

    private void Aim() { _from = _tip; _moved = _now; }
    /// <summary>Watch which device is in use. Called in play as well.</summary>
    public void Watch(in PlayerCommand c) { double x = Math.Abs(c.MoveX), y = Math.Abs(c.MoveY); if (x + y > 0) Pad = x is not (0 or 1) && Math.Abs(x - Math.Sqrt(.5)) > .01 || y is not (0 or 1) && Math.Abs(y - Math.Sqrt(.5)) > .01; }

    /// <summary>What the player does with the page. Returns whether something was chosen, so that nothing else takes the same press.</summary>
    public bool Tick(in PlayerCommand c, World world)
    {
        _now++; Watch(c); if (Rows.Length == 0 || !Rests) return false;
        // The mouse moves the point of the pencil over the page, and whatever it touches is chosen.
        if (!Pad && (c.LookX != 0 || c.LookY != 0))
        {
            if (!_mouse) { _tip = Point(1); _mouse = true; } _tip = Vector2.Clamp(_tip + new Vector2((float)c.LookX, -(float)c.LookY) * 1500, new(-1150, 60), new(1170, 1760));
            int under = (int)MathF.Floor((_tip.Y - First + Step * .18f) / Step); if (_tip.X > 40 && under >= 0 && under < Rows.Length && under != Chosen) { Chosen = under; world.Say("pencil", world.Hero.Eye, who: "book"); }
        }
        int go = c.MoveY > .5 ? -1 : c.MoveY < -.5 ? 1 : 0, side = c.MoveX > .5 ? 1 : c.MoveX < -.5 ? -1 : 0, way = go != 0 ? go : side * 10;
        if (way == 0) (_held, _wait) = (0, 0);
        else if (way != _held || --_wait <= 0)
        {
            _wait = way == _held ? 7 : 22; _held = way; if (_mouse) { _mouse = false; Aim(); }
            if (go != 0) { Aim(); Chosen = (Chosen + go + Rows.Length) % Rows.Length; world.Say("pencil", world.Hero.Eye, who: "book"); }
            else if (Rows[Chosen].Turn is { } turn) { turn(side); world.Say("scratch", world.Hero.Eye, who: "book"); return true; }
        }
        bool onRow = !_mouse || _tip.X > 40 && _tip.Y > First - Step * .2f && _tip.Y < First + Step * (Rows.Length - .1f);
        if ((c.Pressed & (PlayerButtons.Interact | PlayerButtons.Jump | PlayerButtons.Fire)) != 0 && onRow)
        {
            var row = Rows[Chosen]; if (row.Choose == null && row.Turn == null) return false; world.Say("tap", world.Hero.Eye, who: "book"); if (row.Choose != null) row.Choose(); else row.Turn!(_mouse && _tip.X < Pages.Value + 40 ? -1 : 1); return true;
        }
        if ((c.Pressed & (PlayerButtons.Pause | PlayerButtons.Inventory | PlayerButtons.Crouch)) != 0 && Leave is { } leave) { leave(); return true; }
        return false;
    }

    private float End => Rows[Chosen] is { Amount: >= 0 } or { Value: not null } ? 1040 : 124 + Pages.Width(Rows[Chosen].Text);
    private Vector2 Point(float t) { var to = new Vector2(End + 26, First + Chosen * Step + 62); t = t * t * (3 - 2 * t); return Vector2.Lerp(_from, to, t) + new Vector2(0, -26 * MathF.Sin(t * MathF.PI)); }

    /// <summary>What to draw at a moment.</summary>
    public (OpenPages Open, Desk.Tip? Tip) At(float blend)
    {
        float now = _now - 1 + blend, turn = Math.Clamp((now - _turned) / Turning, 0, 1); var spread = new OpenPages(Left, Right, _whole ? 1e6f : Math.Max(0, now - _written) / 60, _wasLeft, _wasRight, turn, _back);
        if (Rows.Length == 0 || turn < 1 || Rows[Chosen].Text == "") return (spread, null);
        var at = _mouse ? _tip : Point(Math.Clamp((now - _moved) / 11, 0, 1)); var row = Rows[Chosen]; return (spread, new(at, _mouse, First + Chosen * Step + 82, 96, 116 + Pages.Width(row.Text)));
    }
}
