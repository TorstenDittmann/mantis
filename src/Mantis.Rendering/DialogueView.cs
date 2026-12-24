using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// Draws the line and the choices of a <see cref="DialogueRunner"/> in a box at the bottom of a <see cref="Hud"/>:
/// <c>view.Draw(hud, talk, texts, blend)</c>. It only reads the talk. The box grows with its text up to
/// <see cref="MaxHeight"/>. Beyond that the text gets smaller, so a long translation stays inside.
/// </summary>
/// <param name="style">The font, and the size at <see cref="SubtitleSettings.Size"/> 1.</param>
public sealed class DialogueView(TextStyle style)
{
    private readonly record struct Shape(float Width, float Height, float MaxWidth, float MaxHeight, float Margin, TextStyle Style,
        SubtitleSettings Settings, DialogueLine? Line, IReadOnlyList<DialogueOption> Options, TextTable Texts);

    private readonly List<(HudRect Row, TextLayout Text, Vector2 At)> _options = [];
    private Shape _shape;
    private TextLayout? _speaker, _line;
    private Vector2 _speakerAt, _lineAt;

    public TextStyle Style { get; set; } = style ?? throw new ArgumentNullException(nameof(style));
    /// <summary>What the player chose. Size, background, speaker names and the speed of the text apply here.</summary>
    public SubtitleSettings Settings { get; set; } = new();
    /// <summary>The width of the box, as a share of the screen.</summary>
    public float MaxWidth { get; set; } = .8f;
    /// <summary>The tallest the box gets, as a share of the screen.</summary>
    public float MaxHeight { get; set; } = .6f;
    /// <summary>Space below the box, in logical units.</summary>
    public float Margin { get; set; } = 10;
    public Vector4 SpeakerColor { get; set; } = new(1, .82f, .45f, 1);
    public Vector4 LockedColor { get; set; } = new(1, 1, 1, .4f);
    /// <summary>The box at full <see cref="SubtitleSettings.Background"/>.</summary>
    public PanelStyle Background { get; set; } = new(new(.03f, .03f, .05f, 1), Radius: 4);
    /// <summary>Behind the highlighted choice.</summary>
    public PanelStyle Highlight { get; set; } = new(new(1, .82f, .45f, .22f), new(1, .82f, .45f, .9f), .6f, 2);

    /// <summary>The box of the last layout. Empty while nobody talks.</summary>
    public HudRect Box { get; private set; }
    /// <summary>The speaker's name, if it shows.</summary>
    public (TextLayout Text, Vector2 At)? Speaker => _speaker == null ? null : (_speaker, _speakerAt);
    /// <summary>The line, if there is one.</summary>
    public (TextLayout Text, Vector2 At)? Line => _line == null ? null : (_line, _lineAt);
    /// <summary>The choices in the order of <see cref="DialogueRunner.Options"/>, each with its row.</summary>
    public IReadOnlyList<(HudRect Row, TextLayout Text, Vector2 At)> Options => _options;

    /// <summary>The choice under a point in logical units, or -1. Send it to the game as a command and pass it to <see cref="DialogueRunner.Choose"/>.</summary>
    public int OptionAt(Vector2 point) => _options.FindIndex(o => o.Row.Contains(point));

    /// <summary>Place everything on a screen of a size. <see cref="Draw"/> does this itself.</summary>
    public void Layout(float width, float height, DialogueRunner talk, TextTable texts)
    {
        ArgumentNullException.ThrowIfNull(talk);
        ArgumentNullException.ThrowIfNull(texts);
        var shape = new Shape(width, height, MaxWidth, MaxHeight, Margin, Style, Settings, talk.Line, talk.Options, texts);
        if (shape == _shape) return;
        _shape = shape;
        (Box, _speaker, _line) = (default, null, null);
        _options.Clear();
        if (talk.Line == null && talk.Options.Count == 0) return;

        string? name = Settings.Speakers ? talk.Line?.SpeakerIn(texts) : null, said = talk.Line?.In(texts);
        string[] choices = [.. talk.Options.Select(o => o.In(texts))];
        float boxWidth = width * Math.Clamp(MaxWidth, .1f, 1), limit = MathF.Max(1, height * Math.Clamp(MaxHeight, .05f, 1));
        float size = Style.Size * Settings.Size, total, pad;
        while (true)
        {
            var body = Style with { Size = size };
            pad = size * .7f;
            float gap = size * .35f, inner = pad * .5f, y = pad;
            float room = MathF.Max(1, boxWidth - 2 * pad);
            _options.Clear();
            if (name != null)
            {
                _speaker = TextLayout.Create(name, body with { Weight = Math.Max(600, Style.Weight), Color = SpeakerColor }, room);
                _speakerAt = new(pad, y);
                y += _speaker.Height + gap * .5f;
            }
            if (said != null)
            {
                _line = TextLayout.Create(said, body, room);
                _lineAt = new(pad, y);
                y += _line.Height + gap;
            }
            for (int i = 0; i < choices.Length; i++)
            {
                var text = TextLayout.Create(choices[i], talk.Options[i].Enabled ? body : body with { Color = LockedColor }, MathF.Max(1, room - 2 * inner));
                _options.Add((new(pad, y, room, text.Height + gap), text, new(pad + inner, y + gap / 2)));
                y += text.Height + gap * 1.25f;
            }
            total = y - gap * (choices.Length > 0 ? .25f : 1) + pad;
            bool wide = _speaker?.Width > room || _line?.Width > room || _options.Exists(o => o.Text.Width > room - 2 * inner);
            if (total <= limit && !wide) break;
            size /= wide ? 1.2f : Math.Clamp(total / limit / 4, 1.04f, 2);
        }
        var origin = new Vector2((width - boxWidth) / 2, height - Margin - total);
        Box = new(origin.X, origin.Y, boxWidth, total);
        _speakerAt += origin;
        _lineAt += origin;
        for (int i = 0; i < _options.Count; i++)
        {
            var (row, text, at) = _options[i];
            _options[i] = (row with { X = row.X + origin.X, Y = row.Y + origin.Y }, text, at + origin);
        }
    }

    /// <summary>Draw the talk, if there is one. Call it between <see cref="Hud.Begin"/> and <see cref="Hud.AppendTo"/>.</summary>
    /// <param name="blend">The blend of the game's Draw, so that text appears evenly on a fast display.</param>
    public void Draw(Hud hud, DialogueRunner talk, TextTable texts, float blend = 1)
    {
        ArgumentNullException.ThrowIfNull(hud);
        Layout(hud.Width, hud.Height, talk, texts);
        if (Box.Width <= 0) return;
        if (Settings.Background > 0) hud.Panel(Box, Background.Faded(Settings.Background));
        if (_speaker != null) hud.Text(_speaker, _speakerAt.X, _speakerAt.Y);
        if (_line != null) hud.Text(_line, _lineAt.X, _lineAt.Y, null, Shown(talk, blend));
        for (int i = 0; i < _options.Count; i++)
        {
            var (row, text, at) = _options[i];
            if (i == talk.Selected) hud.Panel(row, Highlight);
            hud.Text(text, at.X, at.Y);
        }
    }

    // Reading speed is drawing only: the talk goes on when the player says so, not when the words are out.
    private int Shown(DialogueRunner talk, float blend) =>
        Settings.Reveal <= 0 ? int.MaxValue : (int)Math.Min(int.MaxValue / 2, Math.Max(0, talk.Age - 1 + Math.Clamp(blend, 0, 1)) / Timeline.TicksPerSecond * Settings.Reveal);
}
