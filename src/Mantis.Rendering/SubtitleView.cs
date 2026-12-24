using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// How a player wants to read what is said. It is a preference like the volume: save it in the profile, and never let
/// the simulation read it. Values from a damaged save are brought into range.
/// </summary>
public sealed record SubtitleSettings
{
    private readonly float _size = 1, _background = .75f, _reveal = 45;

    /// <summary>Draw subtitles. A <see cref="DialogueView"/> ignores this, because the player has to read the choices.</summary>
    public bool Show { get; init; } = true;
    /// <summary>The size of the text, from half to three times the game's own.</summary>
    public float Size { get => _size; init => _size = Between(value, .5f, 3, 1); }
    /// <summary>How solid the box behind the text is, from 0 for none to 1.</summary>
    public float Background { get => _background; init => _background = Between(value, 0, 1, .75f); }
    /// <summary>Show who speaks.</summary>
    public bool Speakers { get; init; } = true;
    /// <summary>Characters per second that a dialogue line appears with, or 0 to show all of it at once.</summary>
    public float Reveal { get => _reveal; init => _reveal = Between(value, 0, 1000, 45); }

    private static float Between(float value, float low, float high, float otherwise) => float.IsNaN(value) ? otherwise : Math.Clamp(value, low, high);
}

/// <summary>One subtitle on screen: its box, and its text at a position.</summary>
public readonly record struct SubtitleBox(HudRect Box, TextLayout Text, Vector2 At);

/// <summary>
/// Draws subtitles at the bottom of a <see cref="Hud"/>. Add what is said in this frame, then draw:
/// <code>
/// subtitles.Clear();
/// subtitles.Add(cutscene, Lines, texts, blend);                    // In step with a timeline.
/// subtitles.Add(Radio, (float)(TickAt(blend) - radioTick) / 60, texts);   // In step with a sound.
/// subtitles.Draw(hud);
/// </code>
/// It remembers nothing between frames that a replay would have to repeat. Text wraps, and gets smaller when it would
/// not fit in <see cref="MaxHeight"/>, so no translation leaves its box or the screen.
/// </summary>
/// <param name="style">The font, and the size at <see cref="SubtitleSettings.Size"/> 1.</param>
public sealed class SubtitleView(TextStyle style)
{
    private readonly record struct Said(string Text, string? Speaker);
    private readonly record struct Shape(float Width, float Height, float MaxWidth, float MaxHeight, float Margin, TextStyle Style, SubtitleSettings Settings, Vector4 SpeakerColor);

    private readonly List<Said> _said = [], _laid = [];
    private SubtitleBox[] _boxes = [];
    private Shape _shape;

    public TextStyle Style { get; set; } = style ?? throw new ArgumentNullException(nameof(style));
    /// <summary>What the player chose.</summary>
    public SubtitleSettings Settings { get; set; } = new();
    /// <summary>The widest a box gets, as a share of the screen.</summary>
    public float MaxWidth { get; set; } = .8f;
    /// <summary>The height all boxes share, as a share of the screen.</summary>
    public float MaxHeight { get; set; } = .4f;
    /// <summary>Space below the lowest box, in logical units.</summary>
    public float Margin { get; set; } = 10;
    public Vector4 SpeakerColor { get; set; } = new(1, .82f, .45f, 1);
    /// <summary>The box at full <see cref="SubtitleSettings.Background"/>.</summary>
    public PanelStyle Background { get; set; } = new(new(0, 0, 0, 1), Radius: 3);

    public void Clear() => _said.Clear();

    /// <summary>Show words in this frame, the latest at the bottom.</summary>
    public void Add(string text, string? speaker = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length > 0) _said.Add(new(text, string.IsNullOrEmpty(speaker) ? null : speaker));
    }

    /// <summary>Show what a recording says at a time since its start.</summary>
    public void Add(Captions captions, float seconds, TextTable texts)
    {
        ArgumentNullException.ThrowIfNull(captions);
        ArgumentNullException.ThrowIfNull(texts);
        foreach (var caption in captions.At(seconds)) Add(texts.Get(caption.Text), caption.Speaker == null ? null : texts.Get(caption.Speaker));
    }

    /// <summary>
    /// Show what a cutscene says at its current moment. Give each clip the start, length, offset and speed of its
    /// recording in <c>TimelineSounds</c>.
    /// </summary>
    public void Add(TimelinePlayer player, TimelineTrack<Captions> track, TextTable texts, float blend = 1)
    {
        ArgumentNullException.ThrowIfNull(player);
        foreach (var clip in player.Sample(track, blend)) Add(clip.Item, clip.Seconds, texts);
    }

    /// <summary>Show the line of a talk, for a game that lets people talk without a <see cref="DialogueView"/>.</summary>
    public void Add(DialogueRunner talk, TextTable texts)
    {
        ArgumentNullException.ThrowIfNull(talk);
        if (talk.Line is { } line) Add(line.In(texts), line.SpeakerIn(texts));
    }

    /// <summary>The boxes on a screen of a size, top to bottom. Empty when the player turned subtitles off.</summary>
    public IReadOnlyList<SubtitleBox> Layout(float width, float height)
    {
        if (!Settings.Show || _said.Count == 0) return [];
        var shape = new Shape(width, height, MaxWidth, MaxHeight, Margin, Style, Settings, SpeakerColor);
        if (shape == _shape && _said.SequenceEqual(_laid)) return _boxes;
        _shape = shape;
        _laid.Clear();
        _laid.AddRange(_said);

        var style = Style with { Size = Style.Size * Settings.Size, Align = TextAlign.Center };
        float pad = style.Size * .4f, gap = style.Size * .3f;
        float room = MathF.Max(1, width * Math.Clamp(MaxWidth, .1f, 1) - 2 * pad);
        // Everyone who talks at once shares the height.
        float each = MathF.Max(1, (height * Math.Clamp(MaxHeight, .05f, 1) - gap * (_said.Count - 1)) / _said.Count - 2 * pad);
        _boxes = new SubtitleBox[_said.Count];
        float bottom = height - Margin;
        for (int i = _said.Count - 1; i >= 0; i--)
        {
            var (words, speaker) = _said[i];
            TextSpan[] spans = speaker != null && Settings.Speakers ? [new($"{speaker}: ", SpeakerColor), new(words)] : [new(words)];
            var text = TextLayout.Fit(spans, style, room, each);
            // Lines center in the room, so a box around the widest one is centered too.
            var box = new HudRect((width - text.Width) / 2 - pad, bottom - text.Height - 2 * pad, text.Width + 2 * pad, text.Height + 2 * pad);
            _boxes[i] = new(box, text, new((width - room) / 2, box.Y + pad));
            bottom = box.Y - gap;
        }
        return _boxes;
    }

    /// <summary>Draw what was added. Call it between <see cref="Hud.Begin"/> and <see cref="Hud.AppendTo"/>.</summary>
    public void Draw(Hud hud)
    {
        ArgumentNullException.ThrowIfNull(hud);
        foreach (var (box, text, at) in Layout(hud.Width, hud.Height))
        {
            if (Settings.Background > 0) hud.Panel(box, Background.Faded(Settings.Background));
            hud.Text(text, at.X, at.Y);
        }
    }
}
