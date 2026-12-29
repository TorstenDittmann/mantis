using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

public enum Stage { Title, Play, Pause }

/// <summary>
/// The part that most games share: a title, a pause menu, settings and saving, for keyboard, mouse and controller.
/// Derive from it and write only the play. Change or delete what your game does not need.
/// </summary>
public abstract class MenuGame : CommandGame, IProfileGame
{
    /// <summary>The file that keeps settings and progress. Choose a name that no other game has.</summary>
    public abstract GameProfile Profile { get; }
    /// <summary>The lines of the controls page.</summary>
    protected abstract string[] Controls { get; }
    /// <summary>Set up the world. Saved is what <see cref="Keep"/> returned if the player continues, else null.</summary>
    protected abstract void Begin(JsonObject? saved);
    /// <summary>One tick of play. It does not run in menus, so the world stands still there.</summary>
    protected abstract void Play(PlayerCommand input);
    /// <summary>What to save. It runs at every pause and every ten seconds of play.</summary>
    protected abstract JsonObject Keep();
    /// <summary>What the player has to do now, as your picture shows it. The test players of mantis playtest know only this.</summary>
    protected virtual PlayerGoal? Goal => null;
    /// <summary>The objects of the world for recordings, tests and agents.</summary>
    protected abstract JsonObject World { get; }

    public Stage Stage { get; private set; }
    /// <summary>Ticks of play. Menus do not count.</summary>
    public int PlayTicks { get; private set; }
    /// <summary>How far the picture is between two ticks of play. Use it in Draw for everything that moves in Play.</summary>
    protected float PlayBlend(float blend) => _moving ? blend : 1;
    /// <summary>Radians for this tick of look input, after the player's own speed and direction.</summary>
    protected (double X, double Y) Look(PlayerCommand input) => (input.LookX * _look / 5.0, input.LookY * _look / (_invert ? -5.0 : 5));

    // A page in the menu explains itself. Without a goal in play, nothing is claimed about the menu either.
    public sealed override PlayerGoal? CurrentGoal => Goal is not { } goal ? null : Stage == Stage.Play ? goal : new("Choose the first line", Press: Jump);

    // Quit ends the game. Add your own ending here.
    public override bool IsComplete => _quit;
    public override bool SupportsViewSwitch => false;
    public override bool EscapePauses => true;
    public override bool CanPause => Stage == Stage.Play;
    public override bool Fullscreen => _fullscreen;
    public override CommandBindings Bindings { get; } = CommandBindings.Create(new Dictionary<string, string>(CommandBindings.Default.Map)
    {
        ["KeyE"] = "Interact", ["Enter"] = "Use", ["PadDPadUp"] = "Forward", ["PadDPadDown"] = "Backward", ["PadDPadLeft"] = "Left", ["PadDPadRight"] = "Right"
    });

    /// <summary>A recorded run for tests and agents: choose Play, hold each input for some ticks, then pause and quit.</summary>
    protected static Replay<PlayerCommand> Script(params (int Ticks, PlayerCommand Input)[] play)
    {
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        int tick = 30;
        void Hold(int ticks, PlayerCommand input)
        {
            for (int i = 0; i < ticks; i++) inputs.Add(new(tick++, i == 0 ? input : input with { Pressed = None }));
        }
        Hold(1, new(Pressed: Jump));
        foreach (var (ticks, input) in play) Hold(ticks, input);
        Hold(1, new(Pressed: Pause));
        Hold(1, default);
        // Up from the first line is the last one.
        Hold(1, new(MoveY: 1));
        Hold(1, new(Pressed: Jump));
        return new([.. inputs]);
    }

    private enum Page { Main, Settings, Controls }
    private Page _page;
    private int _focus, _sound, _look;
    private bool _invert, _fullscreen, _quit, _moving, _centered;
    private JsonObject? _saved;

    protected sealed override void OnReset()
    {
        var kept = Profile.Current?.Data;
        _sound = Math.Clamp((int?)kept?["sound"] ?? 8, 0, 10);
        _look = Math.Clamp((int?)kept?["look"] ?? 5, 1, 10);
        _invert = (bool?)kept?["invert"] ?? false;
        _fullscreen = (bool?)kept?["fullscreen"] ?? false;
        _saved = kept?["saved"]?.DeepClone() as JsonObject;
        (_quit, _moving) = (false, false);
        Mix();
        PlayTicks = 0;
        Begin(null);
        Go(Stage.Title);
    }

    protected sealed override void OnCommand(PlayerCommand input)
    {
        _moving = Stage == Stage.Play;
        if (Stage != Stage.Play) Navigate(input);
        else if ((input.Pressed & (Pause | Inventory)) != 0)
        {
            _moving = false;
            Write(true);
            Go(Stage.Pause);
        }
        else
        {
            PlayTicks++;
            Play(input);
            if (PlayTicks % 600 == 0) Write(true);
        }
    }

    private void Go(Stage stage) => (Stage, _page, _focus, _centered) = (stage, Page.Main, 0, false);

    private void Start(JsonObject? saved)
    {
        PlayTicks = 0;
        Begin(saved);
        Go(Stage.Play);
    }

    // A line does something, or turns a value up and down.
    private (string Text, Action<int> Do)[] Rows()
    {
        void Open(Page page) => (_page, _focus) = (page, 0);
        void Change(ref int value, int by, int least) => value = Math.Clamp(value + by, least, 10);
        (string, Action<int>) settings = ("Settings", _ => Open(Page.Settings)), controls = ("Controls", _ => Open(Page.Controls)), back = ("Back", _ => Open(Page.Main)), quit = ("Quit", _ => _quit = true);
        return (_page, Stage) switch
        {
            (Page.Settings, _) =>
            [
                ($"Sound  {_sound}", by => { Change(ref _sound, by, 0); Mix(); }), ($"Look speed  {_look}", by => Change(ref _look, by, 1)),
                ($"Invert look  {(_invert ? "on" : "off")}", _ => _invert = !_invert), ($"Full screen  {(_fullscreen ? "on" : "off")}", _ => _fullscreen = !_fullscreen), back
            ],
            (Page.Controls, _) => [back],
            (_, Stage.Pause) => [("Resume", _ => Go(Stage.Play)), settings, controls, ("Title", _ => { Begin(null); Go(Stage.Title); }), quit],
            _ when _saved != null => [("Continue", _ => Start(_saved)), ("New game", _ => Start(null)), settings, controls, quit],
            _ => [("Play", _ => Start(null)), settings, controls, quit]
        };
    }

    private void Navigate(PlayerCommand input)
    {
        if ((input.Pressed & (Crouch | Aim | Pause | Inventory)) != 0)
        {
            if (_page != Page.Main) (_page, _focus) = (Page.Main, 0);
            else if (Stage == Stage.Pause) Go(Stage.Play);
            return;
        }
        // Each push of a key or a stick counts once.
        int down = input.MoveY > .5 ? -1 : input.MoveY < -.5 ? 1 : 0, turn = input.MoveX > .5 ? 1 : input.MoveX < -.5 ? -1 : 0;
        bool fresh = _centered;
        _centered = down == 0 && turn == 0;
        if (!fresh) (down, turn) = (0, 0);
        var rows = Rows();
        _focus = (_focus + down + rows.Length) % rows.Length;
        bool chosen = (input.Pressed & (Jump | Fire | Interact | Use)) != 0;
        if (!chosen && (turn == 0 || _page != Page.Settings || _focus == rows.Length - 1))
        {
            if (down != 0) Emit(new("menu", "game"));
            return;
        }
        rows[_focus].Do(chosen ? 1 : turn);
        Emit(new("menu", "game"));
        if (_page == Page.Settings) Write(false);
    }

    private void Mix()
    {
        foreach (var group in Enum.GetValues<AudioGroup>()) Audio[group] = _sound * _sound / 100f;
    }

    private void Write(bool progress)
    {
        if (progress) _saved = Keep();
        if (!Profile.Enabled) return;
        var data = new JsonObject { ["sound"] = _sound, ["look"] = _look, ["invert"] = _invert, ["fullscreen"] = _fullscreen, ["saved"] = _saved?.DeepClone() };
        // A full disk must not stop the game.
        try { Profile.SaveInBackground(data); }
        catch (Exception) { Emit(new("not-saved", "game")); }
    }

    public sealed override JsonObject State
    {
        get
        {
            var state = World;
            state["game"] = new JsonObject { ["stage"] = Stage.ToString().ToLowerInvariant(), ["ticks"] = PlayTicks, ["focus"] = _focus };
            return state;
        }
    }

    // ---------------------------------------------------------------- the picture

    private readonly Hud _hud = new(640, 360);

    /// <summary>Draw the menu over a finished scene.</summary>
    protected Scene DrawMenu(Scene scene, float aspect)
    {
        if (Stage == Stage.Play) return scene;
        Vector4 white = new(1, 1, 1, 1), gray = new(.75f, .78f, .82f, 1), blue = new(.45f, .75f, 1, 1);
        _hud.Begin(aspect);
        _hud.Fill(new(0, 0, _hud.Width, _hud.Height), new(.03f, .04f, .06f, .6f));
        _hud.Text(48, 48, _page != Page.Main ? _page.ToString() : Stage == Stage.Pause ? "Paused" : Title, white, 4);
        float y = 112;
        if (_page == Page.Controls)
            foreach (string line in Controls)
            {
                _hud.Text(48, y, line, gray, 2);
                y += 24;
            }
        foreach (var (i, row) in Rows().Index())
        {
            _hud.Text(48, y + 8, (i == _focus ? "> " : "  ") + row.Text, i == _focus ? blue : white, 2);
            y += 28;
        }
        _hud.AppendTo(scene);
        return scene;
    }
}
