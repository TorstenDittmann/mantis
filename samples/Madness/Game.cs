using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// At the Mountains of Madness. The Miskatonic expedition of 1930 goes to the Antarctic, and two of them see what lies behind the mountains.
/// </summary>
public sealed class ProjectGame : CommandGame, IProfileGame
{
    public ProjectGame() : base(256) { _journey = new(_world); _sound = new(Audio); (_scene, _heaven, _weaponry, _aftermath, _burning) = (new(), new(), new(), new(), new()); }
    // The one that goes ahead, see Ahead. Its rules are its own, but it draws with the things of the first one, which is what it is there for.
    private ProjectGame(ProjectGame first) : base(256) { _journey = new(_world); _sound = first._sound; _first = first; (_scene, _heaven, _weaponry, _aftermath, _burning) = (first._scene, first._heaven, first._weaponry, first._aftermath, first._burning); _overlay = first._overlay ??= new(); }
    private readonly ProjectGame? _first;
    public override string Title => "At the Mountains of Madness";
    public override bool SupportsViewSwitch => false;
    public override bool EscapePauses => true;
    public override string BindingId => "mantis.madness";
    public override bool Fullscreen => _world.Settings.Full;
    public override bool IsComplete => _journey.Closed || _journey.Phase == Phase.Over && _journey.Gone(1) > Journey.Ends;
    public override Replay<PlayerCommand> CommandReplay => Tape.Value;
    public GameProfile Profile => _journey.Profile;

    private readonly World _world = new();
    private readonly Journey _journey;
    private readonly Soundscape _sound;
    private readonly Motors _motors = new();
    private readonly CameraDirector _camera = new(CameraRig.FirstPerson(), new(Vector3.Zero));
    internal World World => _world;
    internal Journey Journey => _journey;
    /// <summary>It follows the goals and presses the buttons by itself.</summary>
    internal bool Alone { get; init; } = Studio.Run;

    protected override void OnReset() { if (_first != null) return; _journey.Reset(); _sound.Reset(); _camera.Show(_world.Role.Eyes(_world), cut: true); }

    // From where the eyes come when somebody takes them elsewhere: how far off they still are, and for how long.
    private Vector3 _off; private float _offYaw, _offPitch, _offRoll, _offField, _gone = 1, _lasts = 1; private Role? _whose; private CameraPose _seen;
    /// <summary>Metres between the eyes and where they are on their way to. The hands are there already, so nobody may see them.</summary>
    private float _strays;
    private static float Eased(float x) => x * x * (3 - 2 * x);

    /// <summary>
    /// Let the camera be the eye of whoever one is. The step before it is where the pictures between two ticks begin, so the camera has to hear of every tick.
    /// Nobody is thrown about: over a few steps the eyes glide, and when they go farther or through a wall, it is dark for a moment.
    /// </summary>
    private void Look(bool cut)
    {
        var eyes = _world.Role.Eyes(_world); bool other = cut || _whose != _world.Role; _whose = _world.Role; float far = Vector3.Distance(eyes.Eye, _seen.Eye), jump = Vector3.Distance(eyes.Eye, _wants.Eye + (_wants.Eye - _wanted)); other |= MathF.Abs(eyes.FieldOfView - _wants.FieldOfView) > .06f || MathF.Abs(eyes.Roll - _wants.Roll) > .08f; (_wanted, _wants) = (_wants.Eye, eyes);
        if (_world.Seamless) (_gone, cut) = (1, true); else if (_journey.Arrived || _journey.Phase != Phase.Play || _world.Shade(1) >= 1 || _seen.Eye == _seen.Target) _gone = 1;
        else if (other || jump > .30f)
        {
            var (yaw, pitch) = Turned(eyes); var (fromYaw, fromPitch) = Turned(_seen); float turn = MathF.IEEERemainder(fromYaw - yaw, MathF.Tau), nod = fromPitch - pitch, all = MathF.Abs(turn) + MathF.Abs(nod);
            if (far > .02f || all > .02f || MathF.Abs(_seen.FieldOfView - eyes.FieldOfView) > .01f || MathF.Abs(_seen.Roll - eyes.Roll) > .02f)
            {
                if (far < 8 && (far < .8f || _world.Level.Sees(_seen.Eye, eyes.Eye))) { (_off, _offYaw, _offPitch, _offRoll, _offField, _gone) = (_seen.Eye - eyes.Eye, turn, nod, _seen.Roll - eyes.Roll, _seen.FieldOfView - eyes.FieldOfView, 0); _lasts = Math.Clamp(.35f + .13f * far + .32f * all, .35f, 1.7f); cut = false; }
                else { _gone = 1; cut = true; _world.Blink(); }
            }
            else cut = false;
        }
        _strays = 0;
        if (_gone < 1)
        {
            _gone = MathF.Min(1, _gone + 1 / (60 * _lasts)); float t = _gone, k = 1 - t * t * t * (t * (6 * t - 15) + 10); var (yaw, pitch) = Turned(eyes); var eye = eyes.Eye + _off * k; pitch = Math.Clamp(pitch + _offPitch * k, -1.5f, 1.5f); var (s, c) = MathF.SinCos(yaw + _offYaw * k); var (up, flat) = MathF.SinCos(pitch);
            eyes = new(eye, eye + new Vector3(s * flat, up, -c * flat), eyes.FieldOfView + _offField * k, eyes.Roll + _offRoll * k); _strays = _off.Length() * k;
        }
        _seen = eyes; _camera.Tick(new(eyes.Eye)); _camera.Show(eyes, cut);
        static (float Yaw, float Pitch) Turned(CameraPose pose) { var way = Vector3.Normalize(pose.Target - pose.Eye); return (MathF.Atan2(way.X, -way.Z), MathF.Asin(Math.Clamp(way.Y, -1, 1))); }
    }
    private CameraPose _wants; private Vector3 _wanted;

    /// <summary>Where the camera is between the last tick and this one, and which shot it is. For the tools.</summary>
    internal CameraPose Between(float blend) => Sight.Interpolate(_camera.PreviousPose, _camera.Pose, blend);
    internal int Shot => _camera.Shot;
    /// <summary>How dark the picture is because the player is taken somewhere else, from 0 to 1.</summary>
    internal float Shade => _world.Shade(1);

    protected override void OnCommand(PlayerCommand command)
    {
        _world.Time = (int)Tick; _world.Cues.Clear(); if (Alone) command = _journey.Guide(); command = Studio.ByHand ? Studio.Hand((int)Tick) : Studio.Press(command, (int)Tick);
        _journey.Tick(command); _album.Tick(_world); Studio.Prompt(_world); Look(_journey.Arrived || _world.Cut); _world.Cut = false; _heaven.Tick(_world, _journey.Phase == Phase.Book);
        if (_first != null) return;
        _sound.Tick(_world, _journey, _camera.Pose.Eye);
        for (int i = 0; i < _world.Cues.Count; i++) Emit(new(_world.Cues[i].Name, i.ToString(), _world.Cues[i].Who));
        for (int i = 0; i < _sound.Now.Count; i++) Emit(new("sound", i.ToString()));
        _motors.Tick(_world); if (_motors.Now != null) Emit(new("shake", "pad"));
    }

    public override AudioListener Listener => new(_camera.Pose.Eye, Vector3.Normalize(Vector3.Cross(_camera.Pose.Target - _camera.Pose.Eye, Vector3.UnitY)));
    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind == "sound" && int.TryParse(item.ObjectId, out int i) && i < _sound.Now.Count ? _sound.Now[i] : null;
    public override Rumble? RumbleFor(GameEvent item) => item.Kind == "shake" ? _motors.Now : null;
    public override void Loops(AudioLoops loops) => _sound.Loops(_world, loops);

    private static double Q(float v) => Math.Round(v, 3);
    public override JsonObject State => new()
    {
        ["phase"] = _journey.Phase.ToString().ToLowerInvariant(), ["chapter"] = _world.Chapter.Number, ["beat"] = _world.Beat.Name, ["role"] = _world.Role.GetType().Name, ["goal"] = _world.Goal?.Text, ["falls"] = _journey.Falls,
        ["hero"] = new JsonObject { ["at"] = new JsonArray(Q(_world.Hero.Feet.X), Q(_world.Hero.Feet.Y), Q(_world.Hero.Feet.Z)), ["yaw"] = Math.Round(_world.Hero.Yaw, 3), ["warmth"] = Q(_world.Needs.Warmth), ["breath"] = Q(_world.Needs.Breath), ["lit"] = _world.Hero.Lit },
        ["says"] = _world.Talk.Now?.Id, ["facts"] = new JsonArray([.. _world.Facts.Order(StringComparer.Ordinal).Select(f => JsonValue.Create(f))]),
    };

    // The recording starts the game and plays the first minute. Art/play.cs plays all of it.
    private static readonly Lazy<Replay<PlayerCommand>> Tape = new(() =>
    {
        var game = new ProjectGame { Alone = false }; game.Reset(); var inputs = new List<ScheduledInput<PlayerCommand>>();
        if (Studio.ByHand) inputs.AddRange(Enumerable.Range(1, 3600).Select(i => new ScheduledInput<PlayerCommand>(i, default)));
        while (inputs.Count < 3600) { var command = Studio.Hands ? default : game._journey.Guide(); game.StepCommand(command); inputs.Add(new(inputs.Count + 1, command)); }
        return new([.. inputs]);
    });

    // ---- The picture

    // One scene for the whole game, so that the hosts keep shadow maps between frames.
    private readonly Scene _scene;
    private readonly List<LocalLight> _lights = [];
    private readonly Heaven _heaven;
    private readonly Weaponry _weaponry;
    private readonly Aftermath _aftermath;
    private readonly Burning _burning;
    private Overlay? _overlay; private Desk? _desk; private readonly Album _album = new(); private readonly Scene _table = new(), _night = new();
    // The chapter whose places are built, the rest of the work, and whether it goes on or waits for assets.
    private Place[]? _built; private int _chapter; private IEnumerator<float>? _work; private bool _builds;

    /// <summary>Build what the places of this chapter show. Returns whether there is nothing left to do.</summary>
    private bool Furnish(bool all, float milliseconds = 12)
    {
        if (_built != _world.Level.Places) { _work = null; Stock.Again(); _scene.Batches.Clear(); if (_built != null) Array.Clear(_built); if (_chapter != _world.Chapter.Number) { _chapter = _world.Chapter.Number; Stock.Leave(); } _built = _world.Level.Places; Menagerie.Keep(_world); var level = _world.Level; _work = _built.SelectMany(p => p.Load(_world)).Concat(new[] { level }.SelectMany(l => l.Snowfall().Concat(_heaven.Load(_world)))).Concat(Wardrobe.Load(_world)).Concat(_world.Chapter.Packs.Intersect(Cockpit.Packs).Count() == Cockpit.Packs.Length ? Cockpit.Load().Concat(Planes.Ready(PlaneLook.Flown)) : []).Concat(Menagerie.Here(_world).Load(_world)).GetEnumerator(); }
        if (_work == null) return true; _builds = _world.Level.Ready && Stock.Fetch(_world.Chapter, all && !OperatingSystem.IsBrowser(), _world.Beat != _world.Chapter.Beats[0]); if (!_builds) return false; long until = Environment.TickCount64 + (long)milliseconds;
        while (all || Environment.TickCount64 < until) if (!_work.MoveNext()) { _work = null; Stock.Next(_world.Chapter); return true; }
        return false;
    }

    // A page makes men and walls faster than the graphics card takes them over, and what waits for that lies in its memory. So the work rests until most of it has gone.
    private bool Full => _work != null && Stock.Full;

    // Whether somebody looks at the game who does not wait for a picture, and so may see a chapter before it is there.
    private bool _live, _waiting;
    // When the last picture was begun. A share of the time between two pictures goes into the chapter, so that a slow graphics card does not make the wait at the notebook long as well.
    private long _drawn, _black;
    /// <summary>Nobody of a chapter may move before his head is loaded, also when a slow machine makes several ticks for one picture. But the ground itself is laid by ticks, see <see cref="World.Advance"/>.</summary>
    public override bool Waiting => _live && _world.Level.Ready && _journey.Phase is Phase.Play or Phase.Fallen && (_work != null || _built != _world.Level.Places || Rehearsing);
    public override IEnumerable<float> Loading() { for (float done = .1f; !Furnish(false, 30);) { if (_builds) done += (1 - done) * .05f; yield return done; } }

    /// <summary>What the chapter behind the title will show, beat by beat, so that the hosts build its shaders behind their curtain.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        if (Tick != 0 || Studio.Stage != null || Studio.Eye != null || Studio.Showing != null || Studio.Page != null) yield break;
        Thrift.Curtain = true; var (number, ground) = (_world.Chapter.Number, _world.Chapter.Here); var all = new Swatches(); Scene? last = null;
        try { foreach (var beat in _journey.Rehearse(all: Work.Light)) foreach (var scene in Look(this, is3D, aspect, 1)) if (scene != null) { yield return last = scene; all.Take(scene); } if (last != null) yield return all.Put(Open(last)); foreach (var end in Ending(aspect)) yield return end; }
        finally { _journey.Looked = _world.Chapter; Reset(); Thrift.Curtain = false; _rehearsed = (number, ground); }
    }

    // The notebook can be opened anywhere, and in two chapters he takes photographs, which show the world through a plainer lens.
    private RenderTexture? _plate;
    private Scene Open(Scene scene)
    {
        var pose = _camera.PoseAt(1); if (_world.Chapter.Number is 6 or 7) scene.Views.Add(CameraView.Look(_plate ??= new(96, 64), pose));
        (_desk ??= new(_journey.Pages, _album)).Hold(scene, pose, .5f, 1, 0, new(0, 1, .3f, 0), Vector3.UnitY, _journey.Notes.At(1).Open, null, hands: true); return scene;
    }

    // The last chapter ends at a desk where a hand closes the book. No beat shows that hand in that light.
    private IEnumerable<Scene> Ending(float aspect)
    {
        if (_world.Chapter.Number != Book.Count) yield break; var (spread, _) = _journey.Notes.At(1); _desk ??= new(_journey.Pages, _album);
        foreach (float shut in (float[])[.5f, 3]) { _desk.End(_table, aspect, 1, spread, Journey.Shuts + shut, shut, _album); yield return _table; }
    }

    // A beat as its first seconds look, and with what comes later in it. Null between some ticks, so that a page that is shown meanwhile goes on.
    private static IEnumerable<Scene?> Look(ProjectGame game, bool is3D, float aspect, float blend)
    {
        var world = game._world; var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int look = 0; look < 3; look++)
        {
            if (look == 1) world.Chapter.Rehearse(world);
            for (int tick = 0; tick < 45; tick++) { game.StepCommand(game._journey.Guide()); if (blend < 1 && clock.ElapsedMilliseconds > 5) { yield return null; clock.Restart(); } }
            Scene scene; Swatches.Whole = look == 2; Wardrobe.Early = true; try { scene = game.Draw(is3D, aspect, 0, blend); } finally { Swatches.Whole = Wardrobe.Early = false; }
            // Clouds, a near focus and shots come and go in every chapter. A scene that has them all covers those that do not.
            if (scene.Atmosphere is { Clouds: null } air && world.Air.Deep < .5f) scene.Atmosphere = air with { Clouds = new CloudLayer { Coverage = .5f, Base = 3500, Thickness = 1900, Density = .001f, Shadow = .3f } };
            if (look == 2) foreach (var more in game.Every(scene)) { more(); if (blend < 1 && clock.ElapsedMilliseconds > 5) { yield return null; clock.Restart(); } }
            yield return scene; clock.Restart();
        }
    }

    // What a beat shows only now and then, one thing after the other.
    private IEnumerable<Action> Every(Scene scene)
    {
        var at = _world.Hero.Feet; scene.DepthOfField ??= new DepthOfField(1, .5f, .002f); yield return () => Aftermath.Every(scene, at, (float)TickAt(1) / 60);
        foreach (var weapon in Armory.Every(scene, Matrix4x4.CreateTranslation(at))) yield return weapon;
        yield return () => Limbs.Every(scene, at); yield return () => { Wardrobe.Early = true; Wardrobe.Every(scene, _world); Wardrobe.Early = false; }; yield return () => _heaven.Every(scene, _world);
        foreach (var place in _world.Level.Places) yield return () => place.Every(scene);
    }

    // ---- Looking ahead

    // The chapter and the ground whose beats have been looked at, the looks that go on, and whether there is a host that asks for them.
    private (int, string)? _rehearsed; private IEnumerator<Scene?>? _looks; private Level? _looked; private bool _asked;
    // A chapter that nobody has set foot in yet, behind its page or in the dark before another ground.
    private bool Unseen => _asked && _world is { Tick: 0, Level.Ready: true } && _journey.Phase is Phase.Page or Phase.Play && _work == null && _built == _world.Level.Places && _rehearsed != (_world.Chapter.Number, _world.Chapter.Here);
    // Whether whoever plays has to wait for that. The ground is laid by ticks, and those have to go on.
    private bool Rehearsing => _asked && _world is { Tick: 0, Level.Ready: true } && (_looks != null || Building > 0 || Unseen);

    /// <summary>
    /// While the page before a chapter is read, another game goes ahead through its beats. So the hosts know all shaders, and what is only built when it is seen is there before anybody plays.
    /// It walks through the same places, and at the end they are laid again as if nobody had been there.
    /// </summary>
    public override bool Ahead(bool is3D, float aspect, out Scene? look)
    {
        look = null; _asked = _live && !Work.Light && Studio.Stage == null && Studio.Eye == null; if (_looks != null && _looked != _world.Level) _looks = null;
        if (_looks == null) { if (!Unseen) return false; (_looked, _looks) = (_world.Level, Rehearse(is3D, aspect).GetEnumerator()); }
        // Whoever has read the page waits, so it need not move any more.
        long until = Environment.TickCount64 + (_journey.Phase == Phase.Play ? 60 : 0);
        do { if (!_looks.MoveNext()) { _looks = null; return false; } look = _looks.Current; } while (look == null && Environment.TickCount64 < until);
        return true;
    }

    /// <summary>A chapter shows up to 700 MB of meshes and pictures. All of it stays on the graphics card, or the first picture after the page sends half of it once more.</summary>
    public override long KeptUploads => Work.Light ? base.KeptUploads : 1L << 30;

    private IEnumerable<Scene?> Rehearse(bool is3D, float aspect)
    {
        var ahead = new ProjectGame(this); ahead.Reset(); ahead._world.Settings.Read(_world.Settings.Write()); (ahead._built, ahead._chapter) = (_built, _chapter); var all = new Swatches(); Scene? last = null;
        foreach (bool _ in ahead._journey.Rehearse(_world)) { if (!ahead._world.Level.Ready) yield return null; else foreach (var scene in Look(ahead, is3D, aspect, .999f)) { yield return scene; if (scene != null) all.Take(last = scene); } }
        if (last != null) yield return all.Put(Open(last)); foreach (var end in ahead.Ending(aspect)) yield return end;
        _rehearsed = (_world.Chapter.Number, _world.Chapter.Here); _world.Afresh(); _looked = _world.Level;
        // What the chapter has made stays until its end. Whoever sorts that out now, beside the page, need not do it while somebody runs.
        if (!Work.Alone) GC.Collect(2, GCCollectionMode.Forced, blocking: false);
    }

    // The recording starts the game and plays the first minute. Art/play.cs plays all of it.
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _journey.Pages.Bitten = _world.Chapter.Number is 3 or 4 or > 10 || _world.Chapter.Number == 10 && _world.Facts.Contains(Crew.Found);
        if (Studio.Showing is { } thing) return Show.Draw(thing, (float)TickAt(blend), aspect);
        if (Studio.Page is { } pages) { (_desk ??= new(_journey.Pages, _album)).Draw(_table, aspect, (float)TickAt(blend) / 60, new(pages[0], pages[^1], (float)TickAt(blend) / 60)); return _table; }
        if (_journey.Phase == Phase.Over)
        {
            // The last page, and what becomes of the book.
            float gone = _journey.Gone(blend), shut = gone - Journey.Shuts; var (last, _) = _journey.Notes.At(blend); (_desk ??= new(_journey.Pages, _album)).End(_table, aspect, (float)TickAt(blend) / 60, last, gone, shut, _album);
            (_overlay ??= new()).Dim(_table, aspect, Math.Max(Math.Clamp(2.5f - (_journey.Age - 1 + blend) / 60, 0, 1), Math.Clamp((shut - Desk.LampOut - 1.2f) / 1.6f, 0, 1))); return _table;
        }
        // Whoever has read the page before the chapter is there stays on it. Tools draw whole ticks and wait for everything.
        Work.Fresh(); _live = blend < 1 || OperatingSystem.IsBrowser(); long now = Environment.TickCount64; float took = Math.Clamp(now - _drawn, 0, 1000); _drawn = now;
        _waiting = _live && _journey.Phase is Phase.Play or Phase.Fallen && (Full || !Furnish(false, Math.Max(60, .6f * took)) || Rehearsing);
        if (!_waiting) _black = now;
        if (_journey.Phase is Phase.Title or Phase.Page || _waiting && _journey.Phase == Phase.Play && _journey.Age < 30)
        {
            // The chapter loads while its page is being read.
            bool full = Full; if (!full) Furnish(false, Math.Max(8, .3f * took)); var (spread, tip) = _journey.Notes.At(blend); (_desk ??= new(_journey.Pages, _album)).Draw(_table, aspect, (float)TickAt(blend) / 60, spread, tip);
            // Chapter 4 ends in the dark, and the torn page comes out of it.
            float dim = _journey.Phase == Phase.Title ? Math.Clamp(1 - (_journey.Age - 1 + blend) / 60, 0, 1) : _journey.Phase == Phase.Page && (_journey.Ended || _journey.Chapter.Number == 5) ? Math.Clamp((_journey.Chapter.Number == 5 ? 2.2f : 1) - (_journey.Age - 1 + blend) / 60, 0, 1) : 0; (_overlay ??= new()).Dim(_table, aspect, dim); Stock.Ahead(_table, Math.Max(full ? 24 : 12, (_waiting ? .6f : .3f) * took), _waiting ? 48 : 12); return _table;
        }
        // Another ground within a chapter, or the same one after a fall. Black costs nothing, so all the time goes into the ground.
        if (_waiting) { _night.Batches.Clear(); (_overlay ??= new()).Wait(_night, aspect, _world.Chapter.Meanwhile(_world.Beat.Name), (now - _black) / 1000f); Stock.Ahead(_night, Math.Max(24, .6f * took), 48); return _night; }
        var scene = _scene; scene.Batches.Clear(); scene.Views.Clear(); scene.HierarchicalDepth = false; scene.LocalLights = []; scene.Reflections = null; scene.SmokeShadows = null; _lights.Clear();
        // Tools and pictures wait for everything. A player sees the page until the chapter is there.
        bool ready = Furnish(blend == 1 && _journey.Phase != Phase.Page); if (_journey.Phase == Phase.Play && !ready) blend = 1;
        Studio.Passed?.Invoke("loading");
        // With the notebook before the eyes the world holds its breath, and only the weather goes on.
        Studio.Turn = (int)TickAt(blend);
        Studio.Chase(_world);
        float held = _journey.Held(blend), moment = _journey.Phase == Phase.Book ? 1 : blend;
        var pose = Studio.Eye ?? Desk.Bend(Between(moment), held);
        var sight = new Sight(pose.Eye, Vector3.Normalize(pose.Target - pose.Eye), (float)TickAt(blend), moment, _lights, pose.Roll);
        _heaven.Reading = held > .15f || _world.Role is Examine { Close: true };
        bool busy = _world.Hero.Limbs.Away = held > .15f && _journey.Reading == null || _strays > .12f;
        scene.DepthOfField = null;
        scene.CameraShot = _camera.Shot;
        scene.ViewProjection = pose.ViewProjection(aspect, .05f, 60000);
        if (scene.Lighting is { } lighting)
            scene.Lighting = lighting with { EyeTime = new Vector4(pose.Eye, lighting.EyeTime.W) };
        _heaven.Light(scene, _world, sight); Studio.Passed?.Invoke("the sky");
        if (ready && _world.Level.Ready)
        {
            _world.Level.Draw(scene, _world, sight); _world.Level.Toys.Draw(scene, _world, sight.Blend); Studio.Passed?.Invoke("the ground"); if (!Studio.Grey) foreach (var place in _world.Level.Places) place.Draw(scene, _world, sight); Studio.Passed?.Invoke("the places");
            foreach (var being in _world.Beings) being.Draw(scene, _world, sight); Studio.Passed?.Invoke("the beings"); if (!Studio.Grey) { _aftermath.Draw(scene, _world, sight); _burning.Draw(scene, _world, sight); } if (Studio.Eye == null) { _world.Role.Draw(scene, _world, sight); if (!Studio.Grey && !busy) _weaponry.Draw(scene, _world, sight); if (_strays > .12f) scene.Batches.RemoveAll(b => b.FirstPerson || b.Id == "self"); }
            Studio.Passed?.Invoke("the player");
        }
        if (held > 0 && Studio.Eye == null) { var (spread, tip) = _journey.Notes.At(blend); var air = _world.Air; (_desk ??= new(_journey.Pages, _album)).Hold(scene, pose, held, (float)TickAt(blend) / 60, Exact.Length(Gale.Wind(_world, pose.Eye)), new(0, 1, .3f + .5f * air.Snow, Math.Clamp((-air.Cold - 14) / 26, 0, 1) * (1 - (_world.Level.Room(pose.Eye)?.Shelter ?? 0)) * .55f, air.Snow * (1 - air.Deep) * (1 - (_world.Level.Room(pose.Eye)?.Shelter ?? 0))), Firmament.ToSun(air) * (1 - air.Deep), spread, tip, _journey.Reading is { } paper ? Leaflet.Of(paper) : null, _world.Role is not (Elder or History or Remember)); }
        _album.Expose(scene); _heaven.Finish(scene, _world, sight); Studio.Passed?.Invoke("the weather"); Relief.Light(scene, sight.Eye); Studio.Passed?.Invoke("the reliefs");
        float age = (_journey.Age - 1 + blend) / 60, dark = _world.Role is Shut ? 1 : _journey.Phase switch { Phase.Fallen => Math.Clamp(1.15f - MathF.Abs(age - .92f) * 1.25f, 0, 1), _ => ready ? Studio.Stage != null && _world.Tick < 60 ? 0 : MathF.Max(Studio.Stage != null ? 0 : Math.Clamp(1 - age, 0, 1), Eased(_world.Shade(blend))) : 1 };
        scene.HdrExposure *= MathF.Pow(2, (_world.Settings.Bright - .5f) * 2.4f);
        if (Studio.Eye == null) (_overlay ??= new()).Draw(scene, aspect, _world, _journey, pose, dark, blend);
        Studio.Passed?.Invoke("the writing"); Thrift.Spare(scene, sight.Eye, 2 * MathF.Tan(pose.FieldOfView / 2) / 1080, blend == 1 && !Work.Alone);
        Studio.Passed?.Invoke("the thrift"); Studio.Count(scene); Stock.Ahead(scene, blend == 1 && !Work.Alone ? 100000 : 3); Studio.Passed?.Invoke("sending ahead"); return scene;
    }
}
