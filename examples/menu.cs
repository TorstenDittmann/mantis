// A title screen, a pause menu, a volume setting, a countdown that can be lost and progress that is still there tomorrow.
// The menu works with keys, a gamepad and the replay. GameProfile stores the best score and the settings on desktop and web.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : CommandGame, IProfileGame
{
    private enum Screen { Title, Play, Pause, Over }

    private const int Round = 20 * 60;
    private Screen _screen;
    private Menu _menu = null!;
    private int _volume = 8, _best, _score, _left, _pushed;
    private Vector2 _me, _before, _coin;
    private SeededRandom _dice = null!;
    private bool _quit;

    // Choose an id once and keep it: it names the file. Raise the version when the fields change, and add a migration.
    public GameProfile Profile { get; } = new("my-game-example", version: 1);

    public override string Title => "Menu";
    public override string ActionLabel => "Choose";
    public override bool SupportsViewSwitch => false;
    public override bool EscapePauses => true;
    public override bool IsComplete => _quit;

    // Start, collect, pause, turn the volume down, go back to the title and leave.
    public override Replay<PlayerCommand> CommandReplay { get; } = new([.. Enumerable.Range(1, 400).Select(tick =>
        new ScheduledInput<PlayerCommand>(tick, tick switch
        {
            30 or 330 or 400 => new(Pressed: PlayerButtons.Jump),
            > 40 and < 100 => new(MoveX: 1),
            > 100 and < 130 => new(MoveY: 1),
            240 => new(Pressed: PlayerButtons.Pause),
            260 => new(MoveY: -1), // To the volume.
            280 => new(MoveX: -1),
            300 or 360 or 380 => new(MoveY: -1), // To "leave", and later to "quit".
            _ => default
        }))]);

    protected override void OnReset()
    {
        // A replay and a headless run have no profile, so every value needs a default.
        var saved = Profile.Current?.Data;
        _best = saved?["best"]?.GetValue<int>() ?? 0;
        _volume = saved?["volume"]?.GetValue<int>() ?? 8;
        (_quit, _pushed) = (false, 0);
        _dice = new(Seed);
        Show(Screen.Title);
        Start();
    }

    private void Start()
    {
        (_me, _before, _score, _left) = (new(0, 0), new(0, 0), 0, Round);
        _coin = new(4, 0);
    }

    private void Show(Screen screen)
    {
        _screen = screen;
        _menu = screen switch
        {
            Screen.Title => new(new("Play"), new("Volume"), new("Quit")),
            Screen.Pause => new(new("Go on"), new("Volume"), new("Leave")),
            _ => new(new("Again"), new("Title")),
        };
        Emit(new("screen", screen.ToString().ToLowerInvariant()));
    }

    private void Save() => Profile.SaveInBackground(new JsonObject { ["best"] = _best, ["volume"] = _volume });

    protected override void OnCommand(PlayerCommand input)
    {
        _before = _me;
        Audio.MasterVolume = _volume / 10f;
        if (_screen == Screen.Play) Play(input);
        else Choose(input);
    }

    private void Play(PlayerCommand input)
    {
        if ((input.Pressed & PlayerButtons.Pause) != 0) { Show(Screen.Pause); return; }
        _me = Vector2.Clamp(_me + new Vector2((float)input.MoveX, (float)input.MoveY) * .08f, new(-7, -3.5f), new(7, 3.5f));
        var gap = _coin - _me;
        if (gap.X * gap.X + gap.Y * gap.Y < .5f)
        {
            _score++;
            _coin = new(_dice.Range(-6.5f, 6.5f), _dice.Range(-3, 3));
            Emit(new("collected", "coin"));
        }
        if (--_left > 0) return;
        if (_score > _best) { _best = _score; Save(); }
        Show(Screen.Over);
    }

    private void Choose(PlayerCommand input)
    {
        // A stick or key counts once until it is let go.
        int row = Math.Sign(Math.Round(-input.MoveY)), side = Math.Sign(Math.Round(input.MoveX)), push = row != 0 ? row : 2 * side;
        bool fresh = push != 0 && push != _pushed;
        _pushed = push;
        if (fresh && row != 0) { _menu.Handle(row > 0 ? MenuAction.Next : MenuAction.Previous); Emit(new("moved", "menu")); }
        if (fresh && row == 0 && _menu[_menu.Focus].Label == "Volume")
        {
            _volume = Math.Clamp(_volume + side, 0, 10);
            Save();
            Emit(new("moved", "menu"));
        }
        if ((input.Pressed & (PlayerButtons.Jump | PlayerButtons.Use | PlayerButtons.Fire)) == 0 || _menu.Handle(MenuAction.Confirm) is not { } index) return;
        Emit(new("chosen", "menu"));
        switch (_menu[index].Label)
        {
            case "Play" or "Again": Start(); Show(Screen.Play); break;
            case "Go on": Show(Screen.Play); break;
            case "Leave" or "Title": Show(Screen.Title); break;
            case "Quit": _quit = true; break;
        }
    }

    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch { "moved" => Tock, "chosen" => Yes, "collected" => Coin, _ => null };
    private static readonly SoundClip Tock = SoundClip.Sweep(35, 520, 460, .1f, .12f), Yes = SoundClip.Sweep(90, 420, 640, 0, .16f), Coin = SoundClip.Notes(70, 880, 1319);

    public override JsonObject State => new()
    {
        ["screen"] = new JsonObject { ["name"] = _screen.ToString(), ["focus"] = _screen == Screen.Play ? null : _menu[_menu.Focus].Label },
        ["game"] = new JsonObject { ["score"] = _score, ["best"] = _best, ["left"] = _left, ["volume"] = _volume }
    };

    private static readonly Vector4 White = new(.95f, .95f, .92f, 1), Dim = new(.6f, .63f, .66f, 1), Accent = new(.93f, .58f, .2f, 1), Night = new(.05f, .06f, .08f, .86f);
    private readonly Mesh _floor = Solid.Box(new(16, 1, 9)).With(new(new(.05f, .1f, .12f, 1), 0, .8f));
    private readonly Mesh _hero = Solid.RoundedBox(new(.8f), .15f).With(new(new(.6f, .62f, .6f, 1), 0, .4f));
    private readonly Mesh _gold = Solid.Torus(.3f, .1f).With(new(new(1, .62f, .2f, 1), 1, .25f));
    private readonly DaySky _sky = new();
    private readonly Hud _hud = new(480, 270);

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        float seconds = (float)TickAt(blend) / 60;
        var camera = new CameraPose(new(0, 11, 8), new(0, 0, .4f), .8f);
        var scene = new Scene { ViewProjection = camera.ViewProjection(aspect), SunShadows = new() { Distance = 30 }, AmbientOcclusion = new() };
        var sky = _sky.At(17);
        scene.Lighting = new(Lighting.DirectionalShadow(default, sky.LightDirection, 20), new(camera.Eye, seconds), new(0, 1, 0, 1), default, default);
        sky.Apply(scene);
        var me = Vector2.Lerp(_before, _me, blend);
        scene.Batches.Add(new(_floor, [new(Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One)]));
        scene.Batches.Add(new(_hero, [new(Matrix4x4.CreateTranslation(me.X, .4f, -me.Y), Vector4.One)]));
        scene.Batches.Add(new(_gold, [new(Matrix4x4.CreateRotationX(1.3f) * Matrix4x4.CreateRotationY(seconds * 2) * Matrix4x4.CreateTranslation(_coin.X, .5f, -_coin.Y), Vector4.One)]));

        _hud.Begin(aspect);
        if (_screen == Screen.Play)
        {
            _hud.Text(12, 12, $"{_score}", White, 3);
            _hud.Text(_hud.Width - 12, 12, $"{_left / 60}", _left < 300 ? Accent : White, 3, TextAlign.Right);
        }
        else
        {
            // The world stays visible behind the menu.
            _hud.Fill(new(0, 0, 176, _hud.Height), Night);
            _hud.Text(20, 40, _screen switch { Screen.Title => "Coins", Screen.Pause => "Paused", _ => $"{_score} coins" }, White, 3);
            _hud.Text(20, 70, $"Best {_best}", Dim);
            for (int i = 0; i < _menu.Count; i++)
            {
                float y = 104 + 26 * i;
                bool chosen = i == _menu.Focus;
                if (chosen) _hud.Fill(new(12, y - 3, 3, 20), Accent);
                _hud.Text(20, y, _menu[i].Label, chosen ? White : Dim, 2);
                if (_menu[i].Label == "Volume") _hud.Meter(new(108, y + 4, 50, 6), _volume / 10f, new(1, 1, 1, .15f), chosen ? Accent : Dim);
            }
        }
        _hud.AppendTo(scene);
        return scene;
    }
}
