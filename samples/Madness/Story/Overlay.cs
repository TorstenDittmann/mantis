using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Words over the picture: title, pages, subtitles, the goal and what the hands can do. A plain first version. Story makes it the notebook of an expedition.</summary>
internal sealed class Overlay
{
    private static readonly Vector4 Bone = new(.93f, .90f, .83f, 1), Dim = new(.70f, .68f, .62f, 1), Ink = new(.03f, .035f, .04f, 1);
    private readonly Hud _hud = new();
    private readonly Typeface _text = new(Stock.Core.Font("story_text")), _italic = new(Stock.Core.Font("story_italic"));
    private readonly Dictionary<(string, float, bool, float), TextLayout> _words = [];

    private TextLayout Set(string text, float size, bool italic, float wide)
    {
        if (_words.TryGetValue((text, size, italic, wide), out var ready)) return ready; if (_words.Count > 200) _words.Clear();
        return _words[(text, size, italic, wide)] = TextLayout.Create(text, new(italic ? _italic : _text, size) { Color = Vector4.One, Align = wide < _hud.Width * .5f && wide > 0 ? TextAlign.Left : TextAlign.Center }, wide);
    }
    private float Write(string text, float x, float y, float size, Vector4 colour, bool italic = false, float wide = 0, bool middle = true)
    {
        if (colour.W < .004f || text.Length == 0) return y; var words = Set(text, size, italic, wide > 0 ? wide : _hud.Width - 16); if (middle) x -= words.Width / 2;
        _hud.Text(words, x + size * .05f, y + size * .06f, new(0, 0, 0, colour.W * .75f)); _hud.Text(words, x, y, colour); return y + words.Height;
    }

    public void Draw(Scene scene, float aspect, World world, Journey journey, float dark)
    {
        _hud.Begin(aspect); float w = _hud.Width, h = _hud.Height;
        if (dark > .004f) _hud.Fill(new(0, 0, w, h), Ink with { W = dark });
        switch (journey.Phase)
        {
            case Phase.Title: Write("At the Mountains of Madness", w / 2, h * .34f, 13, Bone); Write("press any key", w / 2, h * .62f, 5, Dim, true); break;
            case Phase.Page:
                float y = Write($"{journey.Chapter.Number}", w / 2, h * .22f, 7, Dim); y = Write(journey.Chapter.Title, w / 2, y + 2, 12, Bone); y = Write(journey.Chapter.Caption, w / 2, y + 2, 5, Dim, true); Write(Script.Page(journey.Chapter.Number).Text, w / 2, y + 8, 5, Bone, false, w * .55f); if (journey.Age > 90) Write("go on", w / 2, h * .88f, 5, Dim, true); break;
            case Phase.Over: Write("The end", w / 2, h * .42f, 13, Bone); break;
            case Phase.Play:
                if (world.Goal is { } goal) Write(goal.Text, 5, 5, 4.4f, Bone with { W = .85f }, true, w * .4f, false);
                if (world.Talk.Now is { } line && world.Settings.Subtitles) Write(line.Text, w / 2, h - 18, 5, Bone, line.Who == "book", w * .6f);
                float low = h * .60f; foreach (var (key, text) in world.Role.Prompts(world)) low = Write($"{(key == "interact" ? "F" : key)}   {text}", w / 2, low, 4.6f, Bone) + 1;
                if (world.Role is Walk && world.Arms.Now is { } arm) Write(arm.Holds > 0 ? $"{arm.Name}  {world.Arms.Rounds.In} / {world.Arms.Rounds.Spare}" : arm.Name, w - 5 - 40, h - 12, 4.4f, Bone, false, 40, false); if (world.Needs.Life < .99f) _hud.Fill(new(0, 0, w, h), new(.35f, .01f, .01f, .5f * (1 - Math.Clamp(world.Needs.Life, 0, 1))));
                if (world.Role is Walk) _hud.Fill(new(w / 2 - .25f, h / 2 - .25f, .5f, .5f), Bone with { W = .5f });
                break;
        }
        _hud.AppendTo(scene);
    }
}
