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
    /// <summary>Somebody begins a new game. The title before it shows a place of its own.</summary>
    protected virtual void Anew() { }
    /// <summary>One tick of play. It does not run in menus, so the world stands still there.</summary>
    protected abstract void Play(PlayerCommand input);
    /// <summary>What to save. It runs at every pause and every ten seconds of play.</summary>
    protected abstract JsonObject Keep();
    /// <summary>The objects of the world for recordings, tests and agents.</summary>
    protected abstract JsonObject World { get; }

    public Stage Stage { get; private set; }
    /// <summary>Ticks of play. Menus do not count.</summary>
    public int PlayTicks { get; private set; }
    /// <summary>How the finished picture answers the bar for brightness. 1 changes nothing.</summary>
    internal float Shine => Tale.Glim.Power(_light);
    /// <summary>How far the picture is between two ticks of play. Use it in Draw for everything that moves in Play.</summary>
    protected float PlayBlend(float blend) => _moving ? blend : 1;
    /// <summary>Radians for this tick of look input, after the player's own speed and direction.</summary>
    protected (double X, double Y) Look(PlayerCommand input) => (input.LookX * _look / 5.0, input.LookY * _look / (_invert ? -5.0 : 5));

    // Quit ends the game. Add your own ending here.
    public override bool IsComplete => _quit;
    public override bool SupportsViewSwitch => false;
    public override bool EscapePauses => true;
    public override bool Fullscreen => _fullscreen;
    public override CommandBindings Bindings { get; } = CommandBindings.Create(new Dictionary<string, string>(CommandBindings.Default.Map)
    {
        ["KeyE"] = "Interact", ["KeyQ"] = "Vault", ["KeyF"] = "Use", ["KeyG"] = "Prone",
        // A trackpad has no right button that one can hold while one looks.
        ["KeyX"] = "Aim",
        // The dog and the lantern lie under the fingers that need not leave the sticks. To the left and right of the cross see Tale.Grip.
        ["PadRightShoulder"] = "Vault", ["PadLeftShoulder"] = "Prone", ["PadRightStick"] = "Crouch", ["PadDPadLeft"] = "LeanLeft", ["PadDPadRight"] = "LeanRight"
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

    /// <summary>Keep this moment as well, beside the progress and not in its place. The title offers it until another story comes as far.</summary>
    protected void Remember() { _evening = Keep(); Write(true); }
    /// <summary>What the title calls that moment, and what is lost by going back to it.</summary>
    protected virtual string Moment => "Go back";
    protected virtual string Losing => "What came after would be gone";

    /// <summary>Keep the progress now.</summary>
    protected void Save() => Write(true);

    private enum Page { Main, Settings, Controls, Anew, Evening }
    private Page _page;
    private int _focus, _sound, _look, _light = 5;
    private bool _invert, _marks = true, _fullscreen, _quit, _moving, _centered;
    // Where the brush of the mouse is, in units of the picture, and whether the mouse was the last to move.
    private float _brushX, _brushY; private bool _brush;
    private JsonObject? _saved, _evening;

    protected sealed override void OnReset()
    {
        var kept = Profile.Current?.Data;
        _sound = Math.Clamp((int?)kept?["sound"] ?? 8, 0, 10);
        _look = Math.Clamp((int?)kept?["look"] ?? 5, 1, 10);
        _light = Math.Clamp((int?)kept?["light"] ?? 5, 0, 10);
        _invert = (bool?)kept?["invert"] ?? false;
        Tale.Goals.Shown = _marks = (bool?)kept?["marks"] ?? true;
        _fullscreen = (bool?)kept?["fullscreen"] ?? false;
        _saved = kept?["saved"]?.DeepClone() as JsonObject;
        _evening = kept?["evening"]?.DeepClone() as JsonObject;
        (_quit, _moving) = (false, false);
        Mix();
        PlayTicks = 0;
        Begin(null);
        Go(Stage.Title); if (Show.Menu is { } page) _page = Enum.Parse<Page>(page, true); if (Show.Light is { } light) _light = light;
    }

    protected sealed override void OnCommand(PlayerCommand input)
    {
        _moving = Stage == Stage.Play;
        if (Stage != Stage.Play) Navigate(input);
        else if ((input.Pressed & Pause) != 0)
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

    // The lines of a page, for the picture and for the mouse.
    private const float Left = 112, Apart = 23;
    private float Top => _page == Page.Controls ? 112 + Controls.Length * 17 : Stage == Stage.Title && _page == Page.Main ? 150 : 104;

    private void Start(JsonObject? saved)
    {
        PlayTicks = 0;
        Begin(saved); if (saved == null) Anew();
        Go(Stage.Play);
    }

    // A line does something, or turns a value up and down.
    private (string Text, Action<int> Do)[] Rows()
    {
        void Open(Page page) => (_page, _focus) = (page, 0);
        // A click only goes up, so it begins again after the last.
        void Change(ref int value, int by, int least) => value = _brush && by > 0 && value == 10 ? least : Math.Clamp(value + by, least, 10);
        (string, Action<int>) settings = ("Settings", _ => Open(Page.Settings)), controls = ("Controls", _ => Open(Page.Controls)), back = ("Back", _ => Open(Page.Main)), quit = ("Quit", _ => _quit = true);
        return (_page, Stage) switch
        {
            (Page.Settings, _) =>
            [
                ($"Sound  {_sound}", by => { Change(ref _sound, by, 0); Mix(); }), ($"Brightness  {_light}", by => Change(ref _light, by, 0)), ($"Look speed  {_look}", by => Change(ref _look, by, 1)),
                ($"Invert look  {(_invert ? "on" : "off")}", _ => _invert = !_invert), ($"Goal and marker  {(_marks ? "on" : "off")}", _ => Tale.Goals.Shown = _marks = !_marks), .. OperatingSystem.IsBrowser() ? default(ReadOnlySpan<(string, Action<int>)>) : [($"Full screen  {(_fullscreen ? "on" : "off")}", _ => _fullscreen = !_fullscreen)], back
            ],
            (Page.Controls, _) => [back],
            // There is one scroll, and a new hunt is painted over the old one.
            (Page.Anew, _) => [("Keep the old hunt", _ => Open(Page.Main)), ("Begin a new one", _ => Start(null))],
            (Page.Evening, _) => [("Stay in this morning", _ => Open(Page.Main)), (Moment, _ => Start((JsonObject)_evening!.DeepClone()))],
            (_, Stage.Pause) => [("Resume", _ => Go(Stage.Play)), settings, controls, ("Title", _ => { Begin(null); Go(Stage.Title); }), quit],
            _ when _saved != null => [("Continue", _ => Start(_saved)), .. _evening == null ? default(ReadOnlySpan<(string, Action<int>)>) : [(Moment, _ => Open(Page.Evening))], ("New game", _ => Open(Page.Anew)), settings, controls, quit],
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
        // The cross of a controller.
        if ((input.Held & Vault) != 0) down = -1; if ((input.Held & Use) != 0) down = 1; if (input.Lean != 0) turn = Math.Sign(input.Lean);
        bool fresh = _centered;
        _centered = down == 0 && turn == 0;
        if (!fresh) (down, turn) = (0, 0);
        var rows = Rows();
        // A controller's stick moves the brush too. A key or a push of the other stick puts it away.
        bool on = true;
        if (down != 0 || turn != 0) _brush = false;
        else if (Math.Abs(input.LookX) + Math.Abs(input.LookY) > .001)
        {
            if (!_brush) (_brush, _brushX, _brushY) = (true, Left + 20, Top + _focus * Apart + 9);
            _brushX = Math.Clamp(_brushX + (float)input.LookX * 190, 6, 634); _brushY = Math.Clamp(_brushY - (float)input.LookY * 190, 6, 354);
        }
        if (_brush)
        {
            int row = (int)MathF.Floor((_brushY - Top + 3) / Apart); on = row >= 0 && row < rows.Length && _brushX < Left + 210;
            if (on && row != _focus) { _focus = row; Emit(new("menu", "game")); }
        }
        _focus = (_focus + down + rows.Length) % rows.Length;
        bool chosen = (input.Pressed & (Jump | Interact)) != 0 || on && (input.Pressed & Fire) != 0;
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
        var data = new JsonObject { ["sound"] = _sound, ["look"] = _look, ["light"] = _light, ["invert"] = _invert, ["marks"] = _marks, ["fullscreen"] = _fullscreen, ["saved"] = _saved?.DeepClone(), ["evening"] = _evening?.DeepClone() };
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

    private readonly Ink _ink = new();

    /// <summary>Draw the menu over a finished scene: names in the brush, a stroke of vermilion under the line that is chosen, and the world beside it.</summary>
    protected Scene DrawMenu(Scene scene, float aspect)
    {
        if (Stage == Stage.Play) return scene;
        Ink.Pad = OnController || Show.Pad; var hud = _ink.Hud; hud.Begin(aspect); float l = hud.Height;
        if (Stage == Stage.Pause) hud.Fill(new(0, 0, hud.Width, l), new(.01f, .012f, .02f, .45f));
        _ink.FromLeft(hud.Width * .72f, new(.012f, .012f, .02f, .86f));
        bool title = Stage == Stage.Title && _page == Page.Main; float x = Left, y;
        _ink.Column("百鬼夜行", 62, 62, 52, Ink.Paper with { W = title ? 1 : .55f });
        if (title) { _ink.Say(Title, x, 66, 34, Ink.Paper); y = Top; }
        else { _ink.Say(_page == Page.Anew ? "The old hunt would be gone" : _page == Page.Evening ? Losing : _page != Page.Main ? _page.ToString() : "The night waits", x, 64, 21, Ink.Paper); y = 104; }
        if (_page == Page.Controls)
        {
            foreach (string line in Controls)
            {
                // Before the bar the keys, behind it what they do.
                var parts = line.Split('|'); _ink.Line(parts[0].Trim(), x, y, 8.5f, Ink.Paper); if (parts.Length > 1) _ink.Say(parts[1].Trim(), x + 74, y, 8.5f, Ink.Faint); y += 17;
            }
            y = Top;
        }
        if (_page == Page.Settings) Tale.Glim.Draw(_ink, x + 150, 100, _light);
        foreach (var (i, row) in Rows().Index())
        {
            var text = Ink.Lay(row.Text, 13); bool on = i == _focus;
            if (on) _ink.Stroke(x - 7, y + 8.5f, text.Width + 22, 11, 1, Ink.Vermilion with { W = .92f });
            _ink.Say(text, x, y, on ? new(1, .97f, .9f, 1) : Ink.Faint with { W = .82f }); y += 23;
        }
        if (_brush) { hud.Image(new(_brushX - 5.2f, _brushY - 4.8f, 12, 12), Tale.Strokes.Dot, tint: Ink.Black with { W = .7f }); hud.Image(new(_brushX - 4.5f, _brushY - 4.5f, 9, 9), Tale.Strokes.Dot, tint: Ink.Paper); }
        hud.AppendTo(scene);
        return scene;
    }
}
