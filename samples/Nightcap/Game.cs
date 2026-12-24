using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A soaked traveller with two coins asks an innkeeper for a bed. The talk runs on the fixed tick and holds no words.
/// The language and the look of the text are the player's, so changing them in the middle of a line changes no state.
/// </summary>
public sealed class ProjectGame : CommandGame, ICheckpointableGame, IProfileGame
{
    private const float Dt = 1 / 60f;
    private const PlayerButtons Confirm = PlayerButtons.Interact | PlayerButtons.Jump | PlayerButtons.Fire;
    private const int Knock = 50, Leaving = 330;
    /// <summary>How long the broadcast lasts, in ticks. The captions say when each of its lines is read.</summary>
    internal const int Broadcast = 660;

    internal static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly Dialogue Innkeeper = Files.Dialogue("innkeeper");
    internal static readonly Captions Harbour = Files.Captions("harbour");
    internal static readonly SkinnedModel Rig = Inn.Innkeeper();
    private static readonly FaceRig Shapes = new(Rig);
    private static readonly float[] Sizes = [1, 1.35f, 1.8f, .75f], Boxes = [.75f, 1, 0, .4f];
    private static readonly SoundClip Rain = SoundClip.Hum(3100, 90, noise: .97f, volume: .1f), Embers = SoundClip.Hum(1700, 60, noise: .95f, volume: .06f),
        Clack = SoundClip.Sweep(60, 900, 420, .5f, .12f), Click = SoundClip.Sweep(40, 1800, 900, .3f, .12f), Bowl = SoundClip.Sweep(140, 700, 520, .3f, .16f),
        Keys = SoundClip.Notes(70, 2350, 2790, 2100, 2640), Strike = SoundClip.Sweep(260, 1400, 500, .9f, .12f), Bell = Toll();

    private readonly Face _face = Shapes.CreateFace(new("blink", 3.7f, Seed: 5));
    private float[] _shapesBefore = new float[Rig.Morphs.Count], _shapes = new float[Rig.Morphs.Count];

    // The state of the game.
    private DialogueRunner _talk = null!;
    private int _air, _soup, _lamp, _key, _over;
    private double _stick;
    private Vector4 _look, _lookBefore; // Turn and nod of the head in degrees, how close the camera is, and how far the lantern is lit.
    private Vector2 _glance, _glanceBefore;

    // The player's settings. They are recorded with the other buttons, but no rule reads them and State leaves them out.
    private int _language, _size, _box;
    private bool _names;

    public GameProfile Profile { get; } = new("nightcap", 1);

    public override string Title => "Nightcap";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Next";
    public override bool IsComplete => _over >= Leaving;
    public override bool Succeeded => IsComplete && Bed > 0;

    internal DialogueRunner Talk => _talk;
    internal long Coins => _talk.Story["coins"];
    internal long Rooms => _talk.Story["rooms"];
    /// <summary>Where the traveller sleeps: 1 in a room, 2 by the fire, 0 nowhere.</summary>
    internal long Bed => _talk.Story["bed"];
    internal float Over(float blend) => _over == 0 ? 0 : _over - 1 + blend;
    internal int SoupAt => _soup;
    internal int KeyAt => _key;
    internal bool OnAir => _air > 0;
    internal float AirSeconds(float blend) => (_air - 1 + blend) * Dt;
    internal double Seconds(float blend) => TickAt(blend) * Dt;
    internal Vector4 Look(float blend) => Vector4.Lerp(_lookBefore, _look, blend);
    internal Vector2 Glance(float blend) => Vector2.Lerp(_glanceBefore, _glance, blend);
    internal TextTable Texts => Files.Texts.Tables[_language];
    internal SubtitleSettings Reading => new() { Size = Sizes[_size], Background = Boxes[_box], Speakers = _names };

    private static PlayerCommand Press(PlayerButtons button) => new(Pressed: button);

    // Every line in turn: soup, the wireless, the lantern in the window. The language changes on the way.
    public override Replay<PlayerCommand> CommandReplay { get; } = new([
        new(250, Press(PlayerButtons.Interact)), new(450, Press(PlayerButtons.Interact)),
        new(590, Press(PlayerButtons.Interact)), new(680, Press(PlayerButtons.Inventory)), new(880, Press(PlayerButtons.Interact)),
        new(1010, Press(PlayerButtons.Interact)), new(1170, Press(PlayerButtons.Interact)), new(1440, Press(PlayerButtons.Inventory)),
        new(1930, Press(PlayerButtons.Interact)), new(2060, Press(PlayerButtons.Interact)), new(2250, Press(PlayerButtons.Interact)),
        new(2420, Press(PlayerButtons.Interact)), new(2510, Press(PlayerButtons.Reload)), new(2620, Press(PlayerButtons.Interact)),
        new(2700, Press(PlayerButtons.Inventory)), new(2800, Press(PlayerButtons.Interact)), new(2880, Press(PlayerButtons.Vault)),
        new(3020, Press(PlayerButtons.Interact)), new(3170, Press(PlayerButtons.Interact)), new(3510, default)]);

    protected override void OnReset()
    {
        _talk = new(new StoryState { ["coins"] = 2, ["rooms"] = 2 });
        _air = _soup = _lamp = _key = _over = 0;
        _stick = 0;
        _look = _lookBefore = new(-38, 0, 0, 0);
        _glance = _glanceBefore = default;
        _face.Restore(Shapes.CreateFace(new("blink", 3.7f, Seed: 5)).Capture());
        Pose();
        _shapes.CopyTo(_shapesBefore, 0);

        var saved = Profile.Current?.Data;
        int Saved(string name, int count) => saved?[name] is JsonValue v && v.TryGetValue(out int n) && n >= 0 && n < count ? n : 0;
        var tables = Files.Texts.Tables;
        _language = 0;
        if (saved?["language"] is JsonValue language && language.TryGetValue(out string? id))
            for (int i = 0; i < tables.Count; i++) if (tables[i].Language == id) _language = i;
        (_size, _box, _names) = (Saved("size", Sizes.Length), Saved("box", Boxes.Length), Saved("nameless", 2) == 0);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        Settings(input.Pressed);
        (_lookBefore, _glanceBefore) = (_look, _glance);
        (_shapesBefore, _shapes) = (_shapes, _shapesBefore);

        if (Tick == Knock) _talk.Start(Innkeeper);
        if ((input.Pressed & Confirm) != 0) _talk.Confirm();
        int step = Math.Abs(input.MoveY) > .5 && Math.Abs(_stick) <= .5 ? -Math.Sign(input.MoveY) : 0;
        _stick = input.MoveY;
        if (step != 0 && _talk.Options.Count > 0)
        {
            _talk.Move(step);
            Emit(new("move", "choice"));
        }
        // The broadcast has a time of its own. The talk goes on when it is over.
        if (_air > 0 && ++_air > Broadcast)
        {
            _air = 0;
            _talk.Start(Innkeeper, "after");
        }

        _talk.Advance();
        foreach (var e in _talk.Events) Happen(e);
        if (_talk.LineBegan) Emit(new("say", _talk.Line!.Speaker ?? "", _talk.Line.Text));
        if (_over > 0) _over++;
        else if (_talk.Ended && _air == 0)
        {
            _over = 1;
            Emit(new(Bed > 0 ? "sleep" : "left", "traveller"));
        }

        // The head turns to whatever matters, the camera comes closer for a line and stands back for a choice.
        Vector2 at = _air > 0 ? new(34, 9) : _lamp > 0 && Tick - _lamp < 260 ? new(-46, -4) : _key > 0 && Tick - _key < 50 ? new(-30, -6)
            : _soup > 0 && Tick - _soup < 70 ? new(12, 16) : _talk.Talking ? default : _over > 0 ? new(0, 4) : new(-38, 0);
        bool close = _talk.Talking && _talk.Options.Count == 0 && _talk.Line is not null;
        _look += (new Vector4(at, close ? 1 : 0, _lamp > 0 ? 1 : 0) - _look) * new Vector4(.075f, .075f, .045f, .03f);
        _glance = Vector2.Clamp(_glance + new Vector2((float)input.LookX, (float)input.LookY), new(-.35f, -.2f), new(.35f, .2f));

        _face.Update(Dt);
        Pose();
    }

    private void Happen(DialogueEvent e)
    {
        switch (e.Name)
        {
            case "mood": _face.Express(e.Target, e.Target == "smile" ? .75f : .85f, .45f); return;
            case "soup": _soup = Tick; break;
            case "lamp": _lamp = Tick; break;
            case "key": _key = Tick; break;
            case "wireless": _air = 1; break;
        }
        Emit(new(e.Name, "inn"));
    }

    private void Settings(PlayerButtons pressed)
    {
        const PlayerButtons All = PlayerButtons.Inventory | PlayerButtons.Reload | PlayerButtons.Vault | PlayerButtons.Crouch;
        if ((pressed & All) == 0) return;
        if ((pressed & PlayerButtons.Inventory) != 0) _language = (_language + 1) % Files.Texts.Tables.Count;
        if ((pressed & PlayerButtons.Reload) != 0) _size = (_size + 1) % Sizes.Length;
        if ((pressed & PlayerButtons.Vault) != 0) _box = (_box + 1) % Boxes.Length;
        if ((pressed & PlayerButtons.Crouch) != 0) _names = !_names;
        if (!Profile.Enabled) return;
        try { Profile.Save(new() { ["language"] = Texts.Language, ["size"] = _size, ["box"] = _box, ["nameless"] = _names ? 0 : 1 }); }
        catch (Exception e) { Console.Error.WriteLine($"Could not save the settings: {e.Message}"); }
    }

    private void Pose()
    {
        for (int i = 0; i < _shapes.Length; i++) _shapes[i] = Rig.MorphDefaults[i];
        _face.Evaluate(_shapes);
    }

    /// <summary>The face between two ticks, with the mouth of the line in the player's language on top.</summary>
    internal void Expression(float[] result, float blend)
    {
        for (int i = 0; i < result.Length; i++) result[i] = float.Lerp(_shapesBefore[i], _shapes[i], blend);
        if (_talk.Line is not { Speaker: "oda" } line) return;
        for (int i = 0; i < _mouth.Length; i++) _mouth[i] = Rig.MorphDefaults[i];
        _speech.Mouth(line.In(Texts)).Sample(default, _mouth, Math.Max(0, _talk.Age - 1 + blend) * Dt, loop: false);
        for (int i = 0; i < result.Length; i++) result[i] = Math.Clamp(result[i] + _mouth[i] - Rig.MorphDefaults[i], 0, 1);
    }

    private readonly float[] _mouth = new float[Rig.Morphs.Count];
    private readonly Speech _speech = new(Shapes);

    // A brass bell far out: its partials fade at their own pace.
    private static SoundClip Toll()
    {
        const int Rate = SoundClip.SampleRate;
        var samples = new float[Rate * 3];
        (float Hz, float Loud, float Fade)[] partials = [(312, .5f, 1.1f), (624, .4f, 1.6f), (748, .5f, 1.9f), (936, .3f, 2.6f), (1290, .25f, 3.6f), (1720, .15f, 5)];
        foreach (float start in new[] { 0, .9f, 1.7f })
            for (int i = (int)(start * Rate); i < samples.Length; i++)
            {
                float t = i / (float)Rate - start;
                foreach (var (hz, loud, fade) in partials) samples[i] += MathF.Sin(MathF.Tau * hz * t) * loud * MathF.Exp(-fade * 1.6f * t) * MathF.Min(1, t * 400) * .13f;
            }
        for (int i = 0; i < Rate / 10; i++) samples[^(i + 1)] *= i / (Rate / 10f);
        return new(samples);
    }

    public override AudioListener Listener => new(Inn.Eye, Vector3.UnitX);

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "say" => new(_speech.Say(Said(item.Reason!), 176), Inn.Head, Group: AudioGroup.Dialogue) { Priority = 2 },
        "wireless" => new(_speech.Broadcast(Harbour, Texts, Broadcast * Dt), Inn.Wireless, Group: AudioGroup.Dialogue) { Priority = 2 },
        "move" => new(Click, Volume: .5f, Group: AudioGroup.UI),
        "soup" => new(Bowl, Inn.Soup),
        "lamp" => new(Strike, Inn.Lantern, ReferenceDistance: 2),
        "bell" => new(Bell, Inn.Lantern, Volume: .8f, ReferenceDistance: 2),
        "key" => new(Keys, Inn.Counter, Volume: .5f),
        "sleep" or "left" => new(Clack),
        _ => null
    };

    private string Said(string key) => _talk.Line is { } line && line.Text == key ? line.In(Texts) : Texts.Get(key);

    public override void Loops(AudioLoops loops)
    {
        loops.Add("rain", new(Rain, Inn.Lantern, Volume: .55f, ReferenceDistance: 2, Group: AudioGroup.Ambience) { LowPass = 2600 });
        loops.Add("fire", new(Embers, Inn.Hearth, Volume: .7f, ReferenceDistance: 2, Group: AudioGroup.Ambience));
    }

    public override JsonObject State
    {
        get
        {
            var story = new JsonObject();
            foreach (var (name, value) in _talk.Story.Values) story[name] = value;
            return new()
            {
                ["story"] = story,
                ["talk"] = new JsonObject
                {
                    ["place"] = _talk.Place, ["line"] = _talk.Line?.Text, ["age"] = _talk.Age, ["options"] = _talk.Options.Count, ["selected"] = _talk.Selected
                },
                ["oda"] = new JsonObject { ["feels"] = _face.Expression, ["turn"] = MathF.Round(_look.X, 2), ["nod"] = MathF.Round(_look.Y, 2) },
                ["inn"] = new JsonObject
                {
                    ["onAir"] = _air, ["lantern"] = MathF.Round(_look.W, 3), ["ending"] = _over == 0 ? null : Bed switch { 1 => "room", 2 => "hearth", _ => "out" }
                }
            };
        }
    }

    public byte[] CaptureCheckpoint()
    {
        using var stream = new MemoryStream();
        using var save = new BinaryWriter(stream);
        foreach (int n in new[] { _air, _soup, _lamp, _key, _over, _language, _size, _box, _names ? 1 : 0 }) save.Write(n);
        save.Write(_stick);
        foreach (float n in new[] { _look.X, _look.Y, _look.Z, _look.W, _glance.X, _glance.Y }) save.Write(n);
        save.Write(_talk.Story.Values.Count);
        foreach (var (name, value) in _talk.Story.Values) { save.Write(name); save.Write(value); }
        foreach (var part in new[] { _talk.Capture(), _face.Capture() }) { save.Write(part.Length); save.Write(part); }
        return stream.ToArray();
    }

    public void RestoreCheckpoint(ReadOnlySpan<byte> data)
    {
        using var read = new BinaryReader(new MemoryStream(data.ToArray()));
        (_air, _soup, _lamp, _key, _over) = (read.ReadInt32(), read.ReadInt32(), read.ReadInt32(), read.ReadInt32(), read.ReadInt32());
        (_language, _size, _box, _names) = (read.ReadInt32(), read.ReadInt32(), read.ReadInt32(), read.ReadInt32() == 1);
        _stick = read.ReadDouble();
        _look = _lookBefore = new(read.ReadSingle(), read.ReadSingle(), read.ReadSingle(), read.ReadSingle());
        _glance = _glanceBefore = new(read.ReadSingle(), read.ReadSingle());
        var story = new KeyValuePair<string, long>[read.ReadInt32()];
        for (int i = 0; i < story.Length; i++) story[i] = new(read.ReadString(), read.ReadInt64());
        _talk.Story.Restore(story);
        _talk.Restore(Innkeeper, read.ReadBytes(read.ReadInt32()));
        _face.Restore(read.ReadBytes(read.ReadInt32()));
        Pose();
        _shapes.CopyTo(_shapesBefore, 0);
    }

    private Inn? _inn;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_inn ??= new()).Draw(this, aspect, blend);
}
