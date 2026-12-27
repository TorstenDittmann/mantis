using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Layout;

namespace MantisProject;

internal enum Phase : byte { Title, Play, Dead, Credits, Over }

/// <summary>
/// Makes one game of the pieces: title, stages, cutscenes, words, braziers, death, two endings and the menus. It runs
/// on ticks and commands alone, so a replay tells the same tale. <see cref="Overlay"/> draws what it says.
/// </summary>
internal sealed class Tale(World world, AudioMixer mixer)
{
    private const PlayerButtons Yes = PlayerButtons.Jump | PlayerButtons.Fire | PlayerButtons.Interact | PlayerButtons.Use, No = PlayerButtons.Crouch | PlayerButtons.Aim, Hold = PlayerButtons.Pause | PlayerButtons.Inventory;
    public const int SkipTicks = 32, DeathTicks = 200, RestReach = 2;

    private readonly TimelinePlayer _player = new();
    private readonly Stagehand _hand = new(world);
    private readonly Queue<Line> _waiting = [];
    private Rest _rest = null!;
    private PlayerCommand _last;
    private int _steer, _repeat, _skip, _afterFight;
    private bool _slides;

    public World World => world;
    public Phase Phase { get; private set; }
    /// <summary>Ticks since the phase began.</summary>
    public int Age { get; private set; }
    /// <summary>Ticks since the game was started, which never stand still. The interface moves by it.</summary>
    public int Clock { get; private set; }
    public bool Paused { get; private set; }
    /// <summary>The world stands still in this tick.</summary>
    public bool Still => Paused || Phase is Phase.Credits or Phase.Over;
    /// <summary>The knight stands somewhere else than a tick ago, so the camera must cut.</summary>
    public bool Moved { get; private set; }
    public Cutscene? Cutscene { get; private set; }
    public TimelinePlayer Player => _player;
    /// <summary>A shot of a cutscene hides the player's own view.</summary>
    public bool Covered => Phase == Phase.Title || Cutscene is { } scene && _player.Playing && scene.Shots.IndexAt(_player.Tick) is >= 0 and int i && scene.Shots.Shots[i].Camera != null;
    /// <summary>How far the skip button has been held, from 0 to 1.</summary>
    public float Skipping => _skip / (float)SkipTicks;
    public int SkipShown { get; private set; } = -999;

    /// <summary>The open menu page and the line in focus.</summary>
    public Page? Page { get; private set; }
    public int Focus { get; private set; }
    /// <summary>
    /// The pointer of the menus. The game holds the mouse, so it draws its own, and this is its place on a screen of 1280 by 720 units. It rests
    /// while keys or a pad move the focus.
    /// </summary>
    public Vector2 Pointer { get; private set; } = new(560, 470);
    public bool Points { get; private set; } = true;

    public string Stage { get; private set; } = "";
    public int StageSince { get; private set; }
    /// <summary>What the knight means to do now.</summary>
    public string Task { get; private set; } = "";
    public Line? Line { get; private set; }
    public int LineSince { get; private set; }
    public Inscribed? Reading { get; private set; }
    public int ReadingSince { get; private set; }
    /// <summary>What the interact button does here, or null.</summary>
    public string? Offer { get; private set; }
    /// <summary>What to teach now, or null. See <see cref="Lesson"/>.</summary>
    public Lesson? Lesson { get; private set; }
    public int LessonSince { get; private set; }
    public int RestedAt { get; private set; } = -999;
    /// <summary>When the tale last remembered the way by itself.</summary>
    public int KeptAt { get; private set; } = -999;
    /// <summary>Where he comes back to.</summary>
    public Rest Kept => _rest;
    /// <summary>Whether the last movement came from a stick, so that prompts show the right buttons.</summary>
    public bool Pad { get; private set; }
    /// <summary>Whether Radu kneels and the player has to choose.</summary>
    public bool Choosing { get; private set; }
    /// <summary>He stands near enough to relieve him. Rubble may lie between them, so an arm's length would be too little.</summary>
    public bool Beside { get; private set; }
    public bool Mercy { get; private set; }
    public int Deaths { get; private set; }
    /// <summary>Ticks of this one night, without the menus. It goes on where a kept game goes on.</summary>
    public int Spent { get; private set; }
    /// <summary>What the last page tells about the night that is over.</summary>
    public string[] Told { get; private set; } = [];
    /// <summary>The foe the player is locked on, for the mark on him.</summary>
    public Fighter? Marked
    {
        get;
        set
        {
            if (field != value) MarkedSince = Clock;
            field = value;
        }
    }
    public int MarkedSince { get; private set; }
    public Gauges Gauges { get; } = new();
    public GameProfile Profile { get; } = new("oathbreaker", 1);

    public void Reset()
    {
        (Clock, Deaths, Spent, _falls, _last, Page, Paused, Mercy, Pad) = (0, 0, 0, 0, default, null, false, false, false);
        world.Settings.Read(Profile.Current?.Data["settings"] as JsonObject); Mix();
        if (Studio.Stage is { } chosen && Go(chosen)) return;
        Begin(Beginning()); Enter(Phase.Title); Open(Page.Title);
    }

    /// <summary>Begin in a place of <see cref="Stages"/> or with a cutscene. False when there is none of that name.</summary>
    public bool Go(string name)
    {
        var stage = Stages.FirstOrDefault(s => s.Name == name); var scene = Cutscenes.All.FirstOrDefault(c => c.Name == name);
        if (name == "yard") Begin(new("yard", new(0, 0, 3), MathF.PI, [.. Known("hall"), "throne"]));
        else if (stage.Name != null) Begin(new(stage.Name, stage.Feet, stage.Yaw, Known(stage.Name)));
        else if (scene != null) { Begin(Before(scene)); Start(scene); }
        else if (name.StartsWith("rest:", StringComparison.Ordinal) && Braziers.FirstOrDefault(b => b.Name == name[5..]) is { Name: not null } fire)
        {
            string near = fire.Name == "gate" ? "ward" : fire.Name; string[] done = near switch { "ward" => ["ilie", "ilie-met", "ilie-fell"], "tower" => ["matei-met", "matei-fell"], "chapel" => ["toma-met", "toma-fell"], _ => [] };
            Begin(new(near, fire.At - Turn.Heading(fire.Yaw) * 1.5f, fire.Yaw, [.. Known(near), .. done])); Start(Cutscenes.Resting(world, fire.Name, fire.At, fire.Yaw));
        }
        else return false;
        return true;
    }

    /// <summary>Nothing that happens now is worth remembering, because nobody plays.</summary>
    public bool Rehearses { get; set; }

    private static Rest Beginning() => new(Stages[0].Name, Stages[0].Feet, Stages[0].Yaw);
    // Whoever starts in the middle has done what leads there.
    private static string[] Known(string stage) => stage switch
    {
        "pass" => [], "bridge" => ["castle", "said-road"], "ward" => ["castle", "said-road", "said-bridge", "gate", "portcullis-fell"], "chapel" => ["castle", "said-road", "said-bridge", "gate", "portcullis-fell", "ilie", "ilie-met", "ilie-fell"],
        "hall" => ["castle", "said-road", "said-bridge", "gate", "portcullis-fell", "ilie", "ilie-met", "ilie-fell", "toma-fell", "chapel-open", "doors", "hall-open"],
        _ => ["castle", "said-road", "said-bridge", "gate", "portcullis-fell", "ilie", "ilie-met", "ilie-fell"],
    };
    private static Rest Before(Cutscene scene)
    {
        string stage = scene.Name switch { "opening" or "castle" => "pass", "gate" => "bridge", "ilie" => "ward", "doors" => "chapel", _ => "hall" };
        var (_, feet, yaw) = Stages.First(s => s.Name == stage); string[] facts = [.. Known(stage), .. scene.Name == "castle" ? (string[])["thrall-1-fell"] : []];
        // Where he walks into it.
        feet = scene.Name switch { "castle" => new(0, -10.9f, 127.8f), "gate" => new(0, 0, 38.6f), "ilie" => new(0, 0, 23.4f), "doors" => new(.6f, 0, -34), "throne" => new(0, HallFloor, -62), _ => feet };
        if (scene.Name == "doors") facts = [.. facts, "toma-met", "toma-fell"];
        if (scene.Name is "dawn" or "mercy" or "sun") facts = [.. facts, "throne", "radu-stands", "radu-risen", "shadow-stands"];
        if (scene.Name is "mercy" or "sun") facts = [.. facts, "dawn", "radu-burns", "radu-kneels"];
        return new(stage, feet, yaw, facts);
    }

    private void Enter(Phase phase) => (Phase, Age, SkipShown) = (phase, 0, -999);

    private void Begin(Rest rest)
    {
        world.Reset(_rest = rest); world.Hero.Mail = MathF.Pow(.88f, Math.Min(_falls, 5)); if (_hand.Find("radu") is { } radu) { radu.Kneels = true; if (world.Facts.Contains("radu-risen")) _hand.Put(radu, new(0, HallFloor, -88.4f), 0); }
        _player.Stop(); Cutscene = null; _waiting.Clear(); (_keep, _firm, _firmYaw) = (null, rest.Feet, rest.Yaw);
        (Line, Reading, Offer, Lesson, Choosing, _skip, _afterFight, Page, Moved) = (null, null, null, null, false, 0, 0, null, true);
        (Stage, StageSince) = (Where(world.Hero.Feet), Clock); Task = Doing(); Enter(Phase.Play); Gauges.Reset(world.Hero);
    }

    // What has been said to him, taught to him and read by him stays so after a fall. The foes stand again.
    private void Again()
    {
        string[] known = [.. world.Facts.Where(f => f.StartsWith("said-") || f.StartsWith("learnt-") || f.StartsWith("read-"))];
        Begin(_rest); world.Facts.UnionWith(known);
    }

    // ---------------------------------------------------------------- one tick

    /// <summary>
    /// Take what belongs to menus and cutscenes out of the player's command. Call it first in every tick. The world
    /// advances afterwards unless <see cref="Still"/>.
    /// </summary>
    public PlayerCommand Read(PlayerCommand input)
    {
        world.Time = ++Clock; Age++; Moved = false; world.Cues.Clear();
        double x = Math.Abs(input.MoveX), y = Math.Abs(input.MoveY);
        if (x + y > 0) Pad = x is not (0 or 1) && Math.Abs(x - Math.Sqrt(.5)) > .01 || y is not (0 or 1) && Math.Abs(y - Math.Sqrt(.5)) > .01;
        var pressed = input.Pressed; var last = _last; _last = input;
        if (Page != null) { Menu(input, last); return default; }
        if (Phase == Phase.Play) Spent++;
        switch (Phase)
        {
            case Phase.Title: return default;
            case Phase.Dead:
                // The lord of the house has something to say about it.
                if (Age == 50) Voice(Script.Lines[$"death-{1 + (_falls - 1) % 3}"]);
                if (Age > DeathTicks || Age > 70 && (pressed & Yes) != 0) Again();
                return default;
            case Phase.Credits:
                if (Age > 90 && (pressed & (Yes | No | Hold)) != 0 || Age > CreditsTicks) { Begin(Beginning()); Enter(Phase.Title); Open(Page.End); }
                return default;
            case Phase.Over: return default;
        }
        if ((pressed & Hold) != 0) { Paused = true; Open(Page.Pause); world.Say("menu-open", world.Hero.Feet); return default; }
        if (Cutscene != null)
        {
            // Any button shows the hint. Holding it skips, so nobody loses a scene by accident.
            if ((pressed & (Yes | No)) != 0) SkipShown = Clock;
            _skip = (input.Held & (PlayerButtons.Jump | PlayerButtons.Interact)) != 0 ? _skip + 1 : 0;
            if (_skip >= SkipTicks) { _player.Skip(); _skip = 0; }
            return default;
        }
        double speed = world.Settings.LookSpeed;
        return input with { LookX = input.LookX * speed, LookY = input.LookY * speed * (world.Settings.Invert ? -1 : 1) };
    }

    /// <summary>Play the cutscene on, before the world advances, so that bodies take their marks in this tick.</summary>
    public void Perform()
    {
        if (Cutscene is not { } scene) return;
        _player.Advance(); world.Directions.Clear();
        foreach (var body in world.Fighters) body.Untouchable = true;
        if (_player.Playing) scene.Play?.Invoke(_hand, _player.Tick);
        world.Staged = new(scene.Name, _player.Tick, scene.Timeline.Length);
    }

    /// <summary>The knight's will in a cutscene.</summary>
    public Intent? Will => Cutscene == null && Phase == Phase.Play ? null : world.Directions.GetValueOrDefault(world.Hero);

    /// <summary>Look at what has just happened and tell on. Call it after the world has advanced.</summary>
    public void Follow(PlayerCommand input)
    {
        if (Cutscene is { } scene)
        {
            foreach (var cue in _player.Cues) { if (!cue.Cosmetic) world.Facts.Add(cue.Name); world.Say(cue.Name, cue.Name == "ash" && _hand.Find("radu") is { } lord ? lord.Feet : cue.Name == "lightning" ? Storm.Over(scene.Name) : world.Hero.Feet); }
            Speak(scene);
            if (_player.Playing) return;
            // Bodies jump to where the scene leaves them. The tick itself already happened.
            Cutscene = null; world.Staged = null; world.Directions.Clear();
            foreach (var body in world.Fighters) (body.Acting, body.Untouchable) = (null, false);
            if (_player.Jumped) { scene.End?.Invoke(_hand); Moved = true; }
            if (scene.Name == "rest") RestedAt = Clock; else { world.Facts.Add(scene.Name); _keep = scene.Name; }
            // Radu is so near after this one that the place has to be given.
            if (scene.Name == "dawn") Keep("dawn", world.Hero.Feet, world.Hero.Yaw);
            if (scene.Name is "mercy" or "sun") { Told = Script.Told(world.Facts, Spent, Deaths); Enter(Phase.Credits); return; }
            if (scene.Name == "opening") (Stage, StageSince, _keep) = ("", Clock, null);
        }
        if (Phase != Phase.Play) return;
        // Two of them have waited for a long time, and do so until their scene begins.
        if (!world.Facts.Contains("ilie")) _hand.Do(_hand.Find("ilie"), Gestures.Watch, Clock); if (!world.Facts.Contains("throne")) _hand.Do(_hand.Find("radu"), Gestures.Throned, Clock);
        Talk(); Travel(); Fights(input); Things(input); Teach(input); Gauges.Tick(world); if (Cutscene == null && world.Hero.Alive) KeepTheWay();
        if (!world.Hero.Alive) { Enter(Phase.Dead); Deaths++; _falls++; Line = null; _waiting.Clear(); Reading = null; Offer = null; Lesson = null; world.Say("died", world.Hero.Feet); }
    }

    /// <summary>Put the shots of a cutscene or the title on top of the game's camera, which has ticked already.</summary>
    public void Direct(CameraDirector camera)
    {
        if (Phase == Phase.Title) { camera.Show(Cutscenes.Title(Clock), Age <= 1); return; }
        _player.Direct(camera, (_shown ??= Cutscenes.Opening).Shots);
    }
    private Cutscene? _shown;

    /// <summary>The lens of a cutscene, or null for a deep picture.</summary>
    public DepthOfField? Lens(float blend) => Cutscene?.Focus is { } focus && focus(_player.At(blend)) is { Aperture: > 0 } f ? new(f.Distance, f.Distance * .04f, f.Aperture) : null;

    /// <summary>The lamps of a cutscene.</summary>
    public LocalLight[] Lamps(float blend) => Cutscene?.Lamps?.Invoke(_player.At(blend)) ?? [];

    private void Start(Cutscene scene)
    {
        Cutscene = _shown = scene; _player.Play(scene.Timeline); _skip = 0; SkipShown = -999; (Line, Reading, Offer, Lesson) = (null, null, null, null); _waiting.Clear();
        world.Staged = new(scene.Name, 0, scene.Timeline.Length);
    }

    // ---------------------------------------------------------------- the way through

    public static string Where(Vector3 feet)
    {
        if (feet.Y < -1 && feet.Z < StairSouth && feet.Z > CryptNorth - 1) return "crypt";
        if (feet.Z > BridgeSouth) return "pass"; if (feet.Z > WardSouth) return "bridge";
        if (feet.Y > Gallery - 1.6f && feet.X < -ChapelHalf - .9f) return feet.Z > TowerSouth ? "walls" : "tower";
        if (feet.Z > ChapelSouth) return "ward"; return feet.Z > AnteNorth + 6 ? "chapel" : "hall";
    }

    private void Travel()
    {
        var feet = world.Hero.Feet; string here = Where(feet);
        // Nobody has reached a place by falling past it.
        if (here != Stage && world.Hero.Doing != MantisProject.Doing.Falling)
        {
            (Stage, StageSince) = (here, Clock); Task = Doing();
            if (here is not ("pass" or "ward") && Once("way-" + here)) _keep = here;
            if (here == "walls" && Once("said-walls")) { Speak("walls-1"); world.Say("lightning", Storm.Over(here)); }
            if (here == "crypt" && Once("said-crypt")) Speak("crypt-1");
        }
        bool Reached(string fact, bool when) => when && !world.Facts.Contains(fact);
        if (Reached("castle", feet.Z < 128)) Start(Cutscenes.Castle);
        else if (feet.Z < 104 && Once("said-road")) Speak("road-1");
        else if (feet.Z < BridgeSouth - 3 && Once("said-bridge")) Speak("bridge-1");
        else if (Reached("gate", feet.Z < Portcullis - 1.4f && feet.Z > WardSouth && feet.Y > -1)) Start(Cutscenes.Gate);
        else if (Reached("ilie", feet.Z < 23.5f && feet.Z > ChapelSouth && Math.Abs(feet.X) < 9 && feet.Y is > -.5f and < 2)) Start(Cutscenes.Ilie);
        else if (Reached("throne", feet.Z < -62 && Stage == "hall")) Start(Cutscenes.Throne);
    }

    private string Doing() => Stage == "ward" && world.Facts.Contains("ilie-fell") ? Script.WayOn : Script.Stages.GetValueOrDefault(Stage).Task ?? "";
    private bool Once(string fact) => world.Facts.Add(fact);

    // ---------------------------------------------------------------- fights

    // The player looks over a rail or a pew that is in the way of the knight himself.
    private bool Over(Fighter foe) { var eye = world.Hero.Feet + System.Numerics.Vector3.UnitY * 2.5f; return !Clash.Wall(world.Level, eye, eye, foe.Joint(Rig.Head).Position, out _, out _, out _); }

    private void Fights(PlayerCommand input)
    {
        foreach (var foe in world.Foes)
        {
            if (foe.Alive || foe.Id == "radu" || !Once(foe.Id + "-fell")) continue;
            if (foe.Id == "ilie") { Speak("ilie-4", "ilie-5", "ilie-6", "ward-1"); Task = Doing(); StageSince = Clock; }
            if (foe.Id is "ilie" or "matei" or "toma") _keep = foe.Id + "-fell"; if (foe.Id == "matei") Speak("matei-2"); if (foe.Id == "toma") Speak("toma-2");
        }
        foreach (string id in (string[])["matei", "toma"])
            if (world.Foes.Find(f => f.Id == id) is { Alive: true } foe && Vector3.Distance(foe.Feet, world.Hero.Feet) < 9 && (MantisProject.Player.Sees(world, world.Hero, foe) || Over(foe)) && Once(id + "-met")) Speak(id + "-1");
        foreach (var cue in world.Cues)
        {
            if (cue.Name == "bell" && Once("said-bell")) Speak("bell-1");
            if (cue.Name == "wake" && Once("said-woke")) Speak("crypt-2");
            if (cue.Name == "parry" && cue.Who == "hero" && world.Facts.Contains("ilie") && !world.Facts.Contains("ilie-fell") && Once("said-parry")) Speak("ilie-parry");
        }
        // The chapel is won when nobody in it stands. Then the doors open.
        if (Stage == "chapel" && world.Hero.Feet.Y < 2 && !world.Facts.Contains("doors"))
        {
            bool quiet = !world.Foes.Any(f => f.Alive && Where(f.Feet) == "chapel"); _afterFight = quiet ? _afterFight + 1 : 0;
            if (_afterFight > 170 && Line == null) Start(Cutscenes.Doors);
        }
        if (world.Foes.Find(f => f.Id == "radu") is not { } radu) return;
        if (world.Facts.Contains("radu-risen") && radu.Health < Vitals.Of(radu).HealthMost * .84f && Once("said-duel")) Speak("duel-1");
        if (world.Facts.Contains("radu-smashes") && Once("said-pillars")) Speak("pillars-1", "pillars-2");
        if (world.Facts.Contains("roof-open") && !world.Facts.Contains("dawn")) { Start(Cutscenes.Dawn); return; }
        // The morning eats at him from the first minute.
        if (world.Facts.Contains("radu-burns")) radu.Ash = Math.Max(radu.Ash, .10f + .20f * (1 - radu.Health / Vitals.Of(radu).HealthMost));
        if (!radu.Alive && Once("radu-kneels")) Speak("kneel-1", "kneel-2", "kneel-3");
        Choosing = world.Facts.Contains("radu-kneels") && Line == null && _waiting.Count == 0;
        if (!Choosing) return;
        Beside = Vector3.Distance(world.Hero.Feet, radu.Feet) < 4.6f;
        if (Beside && (input.Pressed & PlayerButtons.Fire) != 0) { Mercy = true; Start(Cutscenes.Mercy); }
        else if ((input.Pressed & PlayerButtons.Interact) != 0) { Mercy = false; Start(Cutscenes.Sun); }
    }

    // ---------------------------------------------------------------- braziers, writings and doors

    private void Things(PlayerCommand input)
    {
        bool use = (input.Pressed & PlayerButtons.Interact) != 0; var hero = world.Hero; var feet = hero.Feet; Offer = null;
        if (Choosing) return;
        if (Reading is { } open) { if (use || Vector3.Distance(open.At, feet) > 3.2f) { Reading = null; use = false; } else return; }
        bool danger = world.Foes.Any(f => f.Alive && f.Mind != null && Vector3.Distance(f.Feet, feet) < 7);
        foreach (var (name, at, yaw) in Braziers)
        {
            // Not again while the word that he has rested is still there.
            if (Vector3.Distance(at, feet) > RestReach || danger || hero.Doing != MantisProject.Doing.Free || Clock - RestedAt < 180) continue;
            Offer = "Rest"; if (!use) return;
            RestHere(name); return;
        }
        foreach (var writing in Script.Writings)
        {
            // What nobody has read yet gleams now and then, so that it is seen from the way past it.
            if ((Clock + (writing.Id.Length * 41)) % 170 == 0 && !danger && !world.Facts.Contains("read-" + writing.Id) && Vector3.Distance(writing.At, feet) < 15) world.Say("gleam", writing.At + writing.Gleam);
            if (Vector3.Distance(writing.At, feet) > 1.7f || danger) continue;
            Offer = "Read"; if (use) { (Reading, ReadingSince) = (writing, Clock); world.Facts.Add("read-" + writing.Id); world.Say("page", writing.At); }
            return;
        }
        // Nobody rings a bell with an axe over his head.
        if (world.Foes.Any(f => f.Alive && f.Mind is Mind { Knows: true } && Vector3.Distance(f.Feet, feet) < 9)) return;
        foreach (var place in world.Level.Places)
        {
            if (place.Offer(world, feet, hero.Yaw) is not { } offer) continue;
            Offer = offer; if (use) place.Use(world, feet, hero.Yaw);
            return;
        }
    }

    // Nobody has to win twice or walk far to try again. The tale keeps the way by itself where a new place begins and
    // where something hard is over. That is no rest: it heals nobody now, and a fire gives more.
    private const int Spare = 3;
    private string? _keep; private Vector3 _firm; private float _firmYaw;
    // Whoever falls again and again on the same stretch is hurt a little less each time, down to half. Half of that help is gone with the next stretch.
    private int _falls;

    private void KeepTheWay()
    {
        var hero = world.Hero; bool danger = world.Foes.Any(f => f.Alive && f.Mind != null && Vector3.Distance(f.Feet, hero.Feet) < 8 && MantisProject.Player.Sees(world, hero, f));
        // Firm is where he stands with ground all around him and nobody near.
        bool firm = !danger && hero.Doing == MantisProject.Doing.Free && Around(hero.Feet); if (firm) (_firm, _firmYaw) = (hero.Feet, hero.Yaw);
        // Whoever walks straight into a fight comes back a few steps before it.
        if (_keep != null && (firm || danger)) Keep(_keep, _firm, _firmYaw);
        bool Around(Vector3 at) { for (int i = 0; i < 4; i++) if (!world.Level.Ground(at + Turn.Heading(i * MathF.PI / 2) * .7f, .5f, .5f, out _)) return false; return true; }
    }

    private void Keep(string what, Vector3 feet, float yaw)
    {
        _keep = null; _falls /= 2; _rest = new(what, feet, yaw, [.. world.Facts.Order(StringComparer.Ordinal)]) { Flasks = Math.Max(Spare, world.Hero.Flasks) }; KeptAt = Clock; Save();
    }

    private void RestHere(string name)
    {
        var (_, at, toward) = Braziers.First(b => b.Name == name); Vitals.Fill(world.Hero); world.Facts.Add("rested-" + name);
        _rest = new(name, at - Turn.Heading(toward) * 1.5f, toward, [.. world.Facts.Order(StringComparer.Ordinal)]); Save();
        Start(Cutscenes.Resting(world, name, at, toward));
    }

    // ---------------------------------------------------------------- words

    /// <summary>Say lines one after another, once the present one has ended.</summary>
    public void Speak(params string[] ids) { foreach (string id in ids) _waiting.Enqueue(Script.Lines[id]); }

    private void Talk()
    {
        if (Line != null && Clock - LineSince < Line.Length + 18) return;
        Line = null; if (_waiting.Count > 0) Voice(_waiting.Dequeue());
    }
    private void Speak(Cutscene scene)
    {
        Line? now = null; foreach (var line in _player.Sample(scene.Speech)) now = line.Item;
        if (now == Line) return; if (now == null) Line = null; else Voice(now);
    }
    private void Voice(Line line)
    {
        (Line, LineSince) = (line, Clock);
        var who = world.Foes.Find(f => string.Equals(f.Id, line.Who, StringComparison.OrdinalIgnoreCase));
        world.Say("voice", who?.Feet ?? world.Hero.Feet, strength: line.Length / 60f, who: line.Id);
    }

    // ---------------------------------------------------------------- lessons

    // Each lesson shows when it is needed for the first time and goes when it has been learnt.
    private void Teach(PlayerCommand input)
    {
        var was = Lesson;
        if (Lesson is { } now)
        {
            bool learnt = (input.Pressed & now.Buttons) != 0 && Clock - LessonSince > 20 || now == Lesson.Lock && input.Lean < -.5 || now == Lesson.Answer && world.Hero.Motion?.Name == "answer" || now == Lesson.Stake && world.Hero.Motion?.Name == "stake" || now == Lesson.Soft && Sleeper(2.4f) || now == Lesson.Plunge && (world.Hero.Plunges || world.Hero.Feet.Y < 2.5f) || now == Lesson.Look && Math.Abs(input.LookX) + Math.Abs(input.LookY) > .02 && Clock - LessonSince > 90 || now == Lesson.Walk && Math.Abs(input.MoveX) + Math.Abs(input.MoveY) > .3 && Clock - LessonSince > 60;
            // Walking and looking can wait when somebody comes with a scythe, and what stood there for a while need not come back.
            bool waits = now == Lesson.Walk || now == Lesson.Look || now == Lesson.Run; if (waits && world.Foes.Any(f => f.Alive && Vector3.Distance(f.Feet, world.Hero.Feet) < 9)) Lesson = null;
            if (learnt || Clock - LessonSince > (waits && Lesson == null ? 240 : 720)) { world.Facts.Add("learnt-" + now.Id); Lesson = null; }
            // Whoever bleeds to death needs to hear of the flask before anything else.
            if (Lesson != Lesson.Drink && Bleeds()) Lesson = null;
        }
        if ((Lesson == Lesson.Soft || Lesson == Lesson.Stake) && !Sleeper(Lesson == Lesson.Stake ? 4 : 12)) Lesson = null;
        if (Lesson == null)
        {
            var hero = world.Hero; float near = world.Foes.Where(f => f.Alive).Select(f => Vector3.Distance(f.Feet, hero.Feet)).DefaultIfEmpty(99).Min();
            bool Wants(Lesson lesson) => !world.Facts.Contains("learnt-" + lesson.Id);
            bool duel = world.Facts.Contains("ilie") && !world.Facts.Contains("ilie-fell") && Stage == "ward";
            if (Bleeds()) Lesson = Lesson.Drink;
            else if (Stage == "pass" && near > 9 && Wants(Lesson.Walk)) Lesson = Lesson.Walk;
            else if (Stage == "pass" && near > 9 && Wants(Lesson.Look)) Lesson = Lesson.Look;
            else if (Stage == "pass" && near > 12 && Wants(Lesson.Run)) Lesson = Lesson.Run;
            else if (hero.Feet.Y > 2.5f && Wants(Lesson.Plunge) && world.Foes.Any(f => f.Alive && hero.Feet.Y - f.Feet.Y is > 2.5f and < 9 && Vector2.Distance(new(f.Feet.X, f.Feet.Z), new(hero.Feet.X, hero.Feet.Z)) < 9)) Lesson = Lesson.Plunge;
            else if (Sleeper(9) && Wants(Lesson.Soft)) Lesson = Lesson.Soft;
            else if (Sleeper(2.4f) && Wants(Lesson.Stake)) Lesson = Lesson.Stake;
            else if (near < 6 && Wants(Lesson.Strike)) Lesson = Lesson.Strike;
            else if (near < 6 && Wants(Lesson.Dodge)) Lesson = Lesson.Dodge;
            else if (duel && Wants(Lesson.Lock)) Lesson = Lesson.Lock;
            else if (duel && Wants(Lesson.Guard)) Lesson = Lesson.Guard;
            else if (duel && Wants(Lesson.Parry)) Lesson = Lesson.Parry;
            else if (duel && Wants(Lesson.Answer)) Lesson = Lesson.Answer;
            else if (duel && Wants(Lesson.Heavy)) Lesson = Lesson.Heavy;
        }
        if (Lesson != was) LessonSince = Clock;
    }

    private bool Bleeds() => !world.Facts.Contains("learnt-drink") && Vitals.Of(world.Hero) is { Flasks: > 0 } vitals && vitals.Health < vitals.HealthMost * .45f;

    // Nobody thinks of a sleeper while somebody else is at him, or of one that hangs below the floor he stands on.
    private bool Sleeper(float near) => !world.Foes.Any(f => f.Alive && f.Mind != null && !f.Unaware && Vector3.Distance(f.Feet, world.Hero.Feet) < 7) && world.Foes.Any(f => f.Asleep && Vector3.Distance(f.Feet, world.Hero.Feet) < near && Math.Abs(f.Feet.Y - world.Hero.Feet.Y) < 1);

    // ---------------------------------------------------------------- menus

    private void Open(Page page) { Page = page; Focus = 0; _steer = 0; _repeat = 0; _slides = false; Rows = page.Rows(this); }
    public Row[] Rows { get; private set; } = [];
    private Page? _under;

    private void Menu(PlayerCommand input, PlayerCommand last)
    {
        // There is no line to choose while the player flies the camera. See Photo.
        if (Page == Page.Photo) { if ((input.Pressed & Hold) != 0) { world.Say("menu-choose", world.Hero.Feet); Back(); } return; }
        // The title waits until its first picture stands.
        if (Phase == Phase.Title && Page == Page.Title && Clock < 50) return;
        int steer = input.MoveY > .55 ? -1 : input.MoveY < -.55 ? 1 : 0, turn = input.MoveX > .55 ? 1 : input.MoveX < -.55 ? -1 : 0, held = steer != 0 ? steer : 2 * turn, go = 0;
        if (held != _steer) (go, _repeat) = (held, 0); else if (held != 0 && ++_repeat > 22 && _repeat % 7 == 0) go = held;
        _steer = held;
        if (Pad || go != 0) Points = false;
        // The line under the pointer takes the focus, but only while the mouse moves, so that keys can leave it.
        int under = -1; var (left, top, step, _) = Page!.Place(Phase == Phase.Title, 720); bool moves = !Pad && (input.LookX != 0 || input.LookY != 0);
        if (moves) { Points = true; Pointer = Vector2.Clamp(Pointer + new Vector2((float)input.LookX, -(float)input.LookY) * 425, new(4, 4), new(1270, 706)); }
        if (Points)
        {
            float across = Pointer.X - left; int line = (int)MathF.Floor((Pointer.Y - top + 5) / step); if (across is > -44 and < 470 && line >= 0 && line < Rows.Length && Rows[line].Enabled) under = line;
            if (moves && !_slides && under >= 0 && under != Focus) { Focus = under; world.Say("menu-move", world.Hero.Feet); }
            bool down = (input.Pressed & PlayerButtons.Fire) != 0; if ((input.Held & PlayerButtons.Fire) == 0) _slides = false;
            if (down && under < 0) input = input with { Pressed = input.Pressed & ~PlayerButtons.Fire };
            else if ((down || _slides) && Rows[Focus] is { Turn: { } turns } at)
            {
                // A press on an amount sets it, and it follows the pointer until the button is let go. Other values turn toward the side that was pressed.
                input = input with { Pressed = input.Pressed & ~PlayerButtons.Fire }; float off = across - Page.Value; bool was = _slides;
                if (int.TryParse(at.Value, out int now)) { _slides = true; int want = Math.Clamp((int)MathF.Floor((off + 72) / Page.Notch + 1.5f), 0, Settings.Steps); if ((was || Math.Abs(off) < 96) && want != now) { turns(want - now); Changed(); world.Say("menu-turn", world.Hero.Feet); } }
                else if (down) { turns(off < -12 && off > -96 ? -1 : 1); Changed(); world.Say("menu-turn", world.Hero.Feet); }
            }
        }
        if (go is 1 or -1) { do Focus = (Focus + go + Rows.Length) % Rows.Length; while (!Rows[Focus].Enabled); world.Say("menu-move", world.Hero.Feet); }
        var row = Rows[Focus];
        if (go is 2 or -2 && row.Turn != null) { row.Turn(go / 2); Changed(); world.Say("menu-turn", world.Hero.Feet); }
        if ((input.Pressed & Yes) != 0) { world.Say("menu-choose", world.Hero.Feet); if (row.Choose != null) row.Choose(); else if (row.Turn != null) { row.Turn(1); Changed(); } }
        else if ((input.Pressed & (No | Hold)) != 0) Back();
    }

    private void Changed() { Mix(); Rows = Page!.Rows(this); }
    private void Mix()
    {
        static float Gain(int step) => MathF.Pow(step / (float)Settings.Steps, 1.6f);
        var s = world.Settings; mixer[AudioGroup.Effects] = mixer[AudioGroup.Ambience] = mixer[AudioGroup.UI] = Gain(s.Sound); mixer[AudioGroup.Music] = Gain(s.Music); mixer[AudioGroup.Dialogue] = Gain(s.Voices);
    }

    public void Back()
    {
        if (Page == Page.Options || Page == Page.Controls || Page == Page.Anew || Page == Page.Photo) { string came = Page == Page.Anew ? "Begin" : Page.Name; Open(_under ?? Page.Pause); Focus = Math.Max(0, Array.FindIndex(Rows, r => r.Text == came)); Save(); }
        else if (Page == Page.Title || Page == Page.End) { int leave = Rows.Length - 1; if (Focus == leave) Leave(); else Focus = leave; }
        else if (Page == Page.Pause) { Page = null; Paused = false; world.Say("menu-close", world.Hero.Feet); }
    }
    public void Show(Page page) { _under = Page; Open(page); }
    public void NewGame() { _falls = 0; Begin(Beginning()); (Deaths, Spent) = (0, 0); Start(Cutscenes.Opening); }
    public bool CanContinue => Profile.Current?.Data["rest"] is JsonObject;
    public void Continue()
    {
        if (Profile.Current?.Data["rest"] is not JsonObject r) { NewGame(); return; }
        float N(string key) => (float)(double)r[key]!;
        (Deaths, Spent) = r.ContainsKey("spent") ? ((int)N("deaths"), (int)N("spent")) : (0, 0);
        Begin(new((string)r["name"]!, new(N("x"), N("y"), N("z")), N("yaw"), [.. r["facts"]!.AsArray().Select(f => (string)f!)]) { Flasks = r.ContainsKey("flasks") ? (int)N("flasks") : Rest.All });
    }
    public void Return() { Paused = false; Again(); }
    public void ToTitle() { Paused = false; Begin(Beginning()); Enter(Phase.Title); Open(Page.Title); }
    public void Leave() { Page = null; Enter(Phase.Over); }

    private void Save()
    {
        if (!Profile.Enabled || Rehearses) return;
        var data = new JsonObject { ["settings"] = world.Settings.Write() };
        if (_rest.Name != "pass" || _rest.Facts.Length > 0)
            data["rest"] = new JsonObject { ["name"] = _rest.Name, ["x"] = (double)_rest.Feet.X, ["y"] = (double)_rest.Feet.Y, ["z"] = (double)_rest.Feet.Z, ["yaw"] = (double)_rest.Yaw, ["flasks"] = (double)_rest.Flasks, ["deaths"] = (double)Deaths, ["spent"] = (double)Spent, ["facts"] = new JsonArray([.. _rest.Facts.Select(f => JsonValue.Create(f))]) };
        else if (Profile.Current?.Data["rest"] is { } old) data["rest"] = old.DeepClone();
        try { Profile.Save(data); } catch (IOException) { }
    }

    public const int CreditsTicks = 60 * 36;
}

/// <summary>One thing to learn: what the prompt says and the buttons that show it has been understood.</summary>
internal sealed record Lesson(string Id, string Text, string Keys, string PadKeys, PlayerButtons Buttons)
{
    public static readonly Lesson
        Walk = new("walk", "Walk", "W A S D", "LS", 0), Look = new("look", "Look", "mouse", "RS", 0), Run = new("run", "Run", "Shift", "L3", PlayerButtons.Sprint),
        Strike = new("strike", "Strike", "mouse-left", "RB", PlayerButtons.Fire), Dodge = new("dodge", "Step aside", "Space", "A", PlayerButtons.Jump),
        Lock = new("lock", "Face him", "Q", "R3", 0), Guard = new("guard", "Hold to guard", "mouse-right", "LB", PlayerButtons.Aim),
        Parry = new("parry", "Guard as the blow lands to turn it", "mouse-right", "LB", PlayerButtons.Aim), Heavy = new("heavy", "Hold for a heavy blow. It breaks a guard", "mouse-left", "RT", PlayerButtons.Fire),
        Drink = new("drink", "Drink", "R", "X", PlayerButtons.Reload),
        Soft = new("soft", "Walk softly, it sleeps", "C", "B", 0), Stake = new("stake", "Strike it in its sleep", "mouse-left", "RB", 0),
        Answer = new("answer", "Strike right after a caught blow", "mouse-left", "RB", 0), Plunge = new("plunge", "Leap down on him and strike in the fall", "mouse-left", "RB", 0);
}
