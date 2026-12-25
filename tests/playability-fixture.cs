using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// One source for the CPU recording, SDL window and trimmed browser export.
public sealed partial class ProjectGame : CommandGame
{
    public override string Title => "Harbor watch";
    public override bool IsComplete => false;
    public override bool WantsTextInput => _editing;
    // As a settings page would, the restart asks for another picture.
    public override bool HdrOutput => _restarts > 0;
    public override bool SmoothEdges => _restarts > 0;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([]);

    private readonly Menu _menu = new(new("Resume"), new("Load", false), new("Name"), new("Restart"));
    private readonly Hud _hud = new(320, 180);
    private bool _paused, _editing, _moved, _firing;
    private int _elapsed, _restarts, _releases;
    private string _name = "", _draft = "";
    protected override void OnReset()
    {
        _menu.TryFocus(0);
        _paused = _editing = _moved = _firing = false;
        _elapsed = _restarts = _releases = 0;
        _name = _draft = "";
    }

    protected override void OnCommand(PlayerCommand input)
    {
        if (_editing)
        {
            if ((input with { Text = default }) != default)
                throw new InvalidOperationException("Gameplay input leaked into the editor.");
            switch (input.Text.Value)
            {
                case 0: break;
                case '\b':
                    if (_draft.Length > 0) _draft = _draft[..^(char.IsLowSurrogate(_draft[^1]) ? 2 : 1)];
                    break;
                case '\n':
                    _name = _draft;
                    Emit(new("named", "watch"));
                    goto case 27;
                case 27: _draft = ""; _editing = false; break;
                default: if (_draft.Length < 32) _draft += input.Text.ToString(); break;
            }
            return;
        }
        if (input.Pressed.HasFlag(PlayerButtons.Pause))
        {
            _paused = !_paused;
            _moved = false;
            _menu.TryFocus(0);
            return;
        }
        if (!_paused)
        {
            _elapsed++;
            _firing = input.Held.HasFlag(PlayerButtons.Fire);
            if (input.Released.HasFlag(PlayerButtons.Fire)) _releases++;
            return;
        }
        bool moved = Math.Abs(input.MoveY) > .5;
        if (moved && !_moved) _menu.Handle(input.MoveY > 0 ? MenuAction.Previous : MenuAction.Next);
        _moved = moved;
        if (!input.Pressed.HasFlag(PlayerButtons.Jump)) return;
        switch (_menu.Handle(MenuAction.Confirm))
        {
            case 0: _paused = false; break;
            case 2: _editing = true; break;
            case 3: _paused = false; _elapsed = 0; _restarts++; break;
        }
    }

    public override JsonObject State => new()
    {
        ["watch"] = new JsonObject
        {
            ["paused"] = _paused, ["focus"] = _menu.Focus, ["editing"] = _editing, ["draft"] = _draft,
            ["name"] = _name, ["elapsed"] = _elapsed, ["restarts"] = _restarts,
            ["firing"] = _firing, ["releases"] = _releases
        }
    };

    partial void DriveWindow(float aspect, Scene scene);
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var scene = new Scene();
        _hud.Begin(aspect);
        float x = _hud.Width / 2, y = _hud.Height / 2;
        var accent = new Vector4(.2f, .95f, .8f, 1);
        _hud.Text(x, 12, "Harbor watch", Vector4.One, 2, TextAlign.Center);
        if (_paused)
            _menu.Draw(_hud, new(x - 66, y - 48, 132, 96), new(.1f, .14f, .24f, 1), accent, Vector4.One, 2);
        else
            _hud.Fill(new(x - 16, y - 16, 32, 32), accent);
        _hud.Text(x, _hud.Height - 20, _editing ? _draft + "_" : _name, Vector4.One, 1, TextAlign.Center);
        _hud.AppendTo(scene);
        DriveWindow(aspect, scene);
        return scene;
    }
}
