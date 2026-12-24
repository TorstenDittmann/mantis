using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// A visitor who presses buttons at random talks to an innkeeper. The state lists the talk and the story, the words in
// every language and the places of the text on screen, so a browser has to agree on all of them. The language on screen
// changes every 20 ticks, and the state must not notice.
public sealed class ProjectGame : Game
{
    public override string Title => "Dialogue";
    public override Replay<GameInput> Replay { get; } = new([new(600, GameInput.None)]);
    public override bool IsComplete => Tick == 600;

    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly Dialogue Inn = Files.Dialogue("inn");
    private static readonly Captions Radio = Files.Captions("radio");
    private static readonly TextStyle Style = new(new Typeface(new FontFamily(Files.Font("body"))), 9);

    private readonly Hud _hud = new();
    private readonly DialogueView _view = new(Style);
    private readonly SubtitleView _subtitles = new(Style);
    private DialogueRunner _talk = null!;
    private SeededRandom _dice = null!;
    private string _events = "";

    protected override void OnReset()
    {
        _talk = new(new StoryState { ["coins"] = 40 });
        _dice = new(Seed, 1);
        _events = "";
    }

    protected override void OnTick(GameInput input)
    {
        if (!_talk.Talking) { if (_dice.Chance(.2f)) _talk.Start(Inn); }
        else if (_dice.Chance(.12f)) _talk.Confirm();
        else if (_dice.Chance(.1f)) _talk.Move(1);
        _talk.Advance();
        foreach (var e in _talk.Events)
        {
            _events += $"{Tick}:{e.Name}:{e.Target} ";
            Emit(new(e.Name, e.Target ?? ""));
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var scene = new Scene();
        var texts = Files.Texts.Tables[Tick / 20 % Files.Texts.Tables.Count];
        _hud.Begin(aspect);
        if (_talk.Talking) _view.Draw(_hud, _talk, texts, blend);
        else
        {
            _subtitles.Clear();
            _subtitles.Add(Radio, (float)TickAt(blend) / 60 % 4, texts);
            _subtitles.Draw(_hud);
        }
        _hud.AppendTo(scene);
        return scene;
    }

    public override JsonObject State
    {
        get
        {
            var words = new JsonObject();
            var places = new JsonObject();
            var view = new DialogueView(Style) { Settings = new() { Size = 1.7f } };
            foreach (var texts in Files.Texts.Tables)
            {
                view.Layout(320, 180, _talk, texts);
                places[texts.Language] = string.Join(" ", new[] { view.Box.Y, view.Box.Height, view.Line?.At.Y ?? 0, view.Line?.Text.Width ?? 0 }
                    .Concat(view.Options.SelectMany(static o => new[] { o.Row.Y, o.Text.Width })).Select(static v => $"{BitConverter.SingleToInt32Bits(v):x8}"));
                words[texts.Language] = $"{_talk.Line?.SpeakerIn(texts)}: {_talk.Line?.In(texts)} {string.Join(" / ", _talk.Options.Select(o => o.In(texts)))} "
                    + texts.Get("inn.rooms", ("count", Tick * 1234567L));
            }
            return new()
            {
                ["talk"] = new JsonObject { ["place"] = _talk.Place, ["age"] = _talk.Age, ["selected"] = _talk.Selected, ["save"] = Convert.ToBase64String(_talk.Capture()) },
                ["story"] = new JsonObject(_talk.Story.Values.Select(static v => KeyValuePair.Create(v.Key, (JsonNode?)v.Value))),
                ["events"] = new JsonObject { ["log"] = _events }, ["words"] = words, ["places"] = places
            };
        }
    }
}
