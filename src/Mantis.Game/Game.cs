using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Rendering;

namespace Mantis.Game;

// Numeric order is shared by the browser and desktop input adapters.
public enum GameInput { None, North, East, South, West, Use }

public readonly record struct GameEvent(string Kind, string ObjectId, string? Reason = null);

/// <summary>Size in pixels of the image a host draws into, such as a window or browser canvas.</summary>
public readonly record struct OutputSize(int Width, int Height);

/// <summary>
/// Controller rumble: <see cref="Strong"/> drives the low-frequency motor and <see cref="Weak"/> the high-frequency
/// one, each from 0 to 1, for <see cref="Milliseconds"/>. A later rumble replaces an earlier one.
/// </summary>
public readonly record struct Rumble(float Strong, float Weak, int Milliseconds);

/// <summary>
/// The project entry point. A session assigns Seed before OnReset. Keep game rules in
/// OnTick and OnReset, drawing in Draw, and expose a fresh map of stable object IDs
/// to fields in State. A live simulation does not need to construct debug snapshots.
/// </summary>
public abstract class Game(int eventCapacity = 32) : Simulation<GameInput, JsonObject, GameEvent>(eventCapacity)
{
    public int Seed { get; internal set; }
    public abstract string Title { get; }
    /// <summary>Hosts play the simulation on a loop with no game controls or interface.</summary>
    public virtual bool Cinematic => false;
    /// <summary>
    /// Whether a cinematic game lets viewers drag to orbit its camera and scroll to zoom. Hosts then
    /// set <see cref="ViewerOrbit"/> before each Draw and reset it when the viewer presses C or double-clicks.
    /// </summary>
    public virtual bool Orbits => false;
    /// <summary>The viewer's orbit around the camera target, for Draw only. Ticks must not read it.</summary>
    public ViewOrbit ViewerOrbit { get; set; }
    /// <summary>Whether review controls should offer a 2D and 3D view switch.</summary>
    public virtual bool SupportsViewSwitch => true;
    /// <summary>
    /// Whether the picture still misses something that takes long, such as a level that downloads. While this is true, hosts keep drawing
    /// but run no ticks, so nothing happens that the player cannot see. Hosts also ask between two ticks of one frame, so a tick
    /// that begins such a level can say it at once. Say it only after a Draw. Tools that only simulate never ask.
    /// </summary>
    public virtual bool Waiting => false;
    /// <summary>Override when completion can also mean defeat.</summary>
    public virtual bool Succeeded => IsComplete;
    public virtual string ActionLabel => "Use";
    /// <summary>
    /// What the picture tells the player to do now, or null while it says nothing. Draw your goal line and marker from this.
    /// mantis playtest sends players through the game who know only this, and reports where they get lost. See docs/playtest.md.
    /// </summary>
    public virtual PlayerGoal? CurrentGoal => null;
    /// <summary>Optional host-only sound feedback. Return cached clips to keep gameplay allocation-free.</summary>
    public virtual SoundClip? SoundFor(GameEvent item) => null;
    /// <summary>
    /// Optional host-only controller rumble for an event, on the pad that drives player input. Like sound, it never
    /// changes a replay. Native hosts drive XInput, HID, evdev and GameController motors, and browsers the Gamepad API.
    /// </summary>
    public virtual Rumble? RumbleFor(GameEvent item) => null;
    /// <summary>Listener position and rightward direction, sampled during playback.</summary>
    public virtual AudioListener Listener => new(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitX);
    private AudioMixer? _audio;
    /// <summary>Per-game volume controls. Hosts mix these outside simulation and verification.</summary>
    public AudioMixer Audio => _audio ??= new();
    /// <summary>Override to place an event at a world position. Legacy clips play centered.</summary>
    public virtual SpatialSound? SpatialSoundFor(GameEvent item) =>
        SoundFor(item) is { } clip ? new(clip) : null;
    /// <summary>
    /// Add the looping sounds that should be audible after the current tick, such as ambient beds
    /// or machine hums. Hosts call this after each playback tick. Derive every value from game
    /// state, never change it here, and vary Volume and Pitch across ticks to fade or bend a loop.
    /// </summary>
    public virtual void Loops(AudioLoops loops) { }
    private TimeControl? _time;
    /// <summary>
    /// What time does in live play: whether it runs, goes back, replays or stands still. It only changes in a game that
    /// implements <see cref="IRewindableGame"/>. Read it in Draw, never in ticks.
    /// </summary>
    public TimeControl TimeControl => _time ??= new();
    public abstract Replay<GameInput> Replay { get; }
    /// <summary>
    /// Pixel size of the window, canvas or capture the next Draw fills. Hosts set it before each
    /// Draw. It is zero in tools that draw without an image. Use it for presentation only, such
    /// as HUD layout. Ticks must not read it, since a replay must not depend on the window.
    /// </summary>
    public OutputSize Output { get; set; }
    /// <summary>
    /// Draw part of the way from the previous tick to the current one. A blend of 0 shows the previous
    /// tick and 1 shows the current tick. Hosts draw every display refresh while the game runs, so motion
    /// stays smooth at any frame rate and the tick rate never limits it. Paused, finished and captured
    /// views use a blend of 1.
    /// <para>
    /// Evaluate motion that is a function of time at <see cref="TickAt"/>. For simulated motion, keep the
    /// previous tick's positions, angles or camera in OnTick, and blend them with the current ones. Set both
    /// to the same value in OnReset and after a teleport or a camera cut, so those never blend. Never change
    /// gameplay state here.
    /// </para>
    /// </summary>
    public abstract Scene Draw(bool is3D, float aspect, float yaw, float blend);

    /// <summary>Draw the current tick, for captures and headless tools.</summary>
    public Scene Draw(bool is3D, float aspect, float yaw) => Draw(is3D, aspect, yaw, 1);

    /// <summary>
    /// Lines, shapes and labels over the picture, or null, as in every ordinary run. Call it from ticks or Draw as
    /// <c>DebugDraw?.Line(from, to)</c>. Hosts set it before the first reset when asked to, for example by
    /// mantis capture --draw. Ticks must not read it back. See docs/debug-drawing.md.
    /// </summary>
    public DebugDraw? DebugDraw { get; set; }

    /// <summary>
    /// Show this game's colliders, joints, routes and lights in the views that <see cref="DebugDraw.Layers"/> asks for.
    /// By default this finds the physics and navigation objects in the game's fields and lists. Override it to add what
    /// is computed elsewhere, such as solids that a method returns, and call the base to keep the rest.
    /// Never change gameplay state here.
    /// </summary>
    protected virtual void DrawDebug(DebugDraw draw) => DebugFinder.Draw(this, draw);

    /// <summary>What hosts call to draw a frame: Draw, with the debug shapes when <see cref="DebugDraw"/> is set.</summary>
    public Scene DrawFrame(bool is3D, float aspect, float yaw, float blend = 1)
    {
        if (DebugDraw is not { } draw)
        {
            var plain = Draw(is3D, aspect, yaw, blend);
            foreach (var pane in plain.Panes) pane.Scene.DebugDraw = null;
            plain.DebugDraw = null;
            return plain;
        }
        draw.BeginFrame();
        var scene = Draw(is3D, aspect, yaw, blend);
        // The panes of a split screen show the same world, so the shapes of one belong in all.
        // The 2D views have one canvas, which is the first player's when the panes have their own.
        draw.Canvas = scene.Canvas ?? scene.Shown.First().Canvas;
        draw.Lights(scene.Shown.First());
        DebugFinder.Sounds(this, draw);
        DrawDebug(draw);
        draw.EndFrame();
        scene.DebugDraw = null;
        foreach (var shown in scene.Shown) shown.DebugDraw = draw;
        return scene;
    }

    /// <summary>
    /// Builds what the first picture needs, one step at a time, and yields how much is done from 0 to 1. Hosts run it
    /// while the game loads and keep their window and loading bar alive between the steps, so aim for less than 50 ms
    /// each. While you wait for something, such as a group of assets that downloads, yield the same number again.
    /// Tools and captures skip it, so <see cref="Draw(bool, float, float)"/> still has to build whatever is missing.
    /// Leave the simulation alone here. See docs/pipeline-cache.md.
    /// </summary>
    public virtual IEnumerable<float> Loading() => [];

    /// <summary>
    /// The looks play can change to: a scene for each new place, effect or character. Hosts build their shaders and
    /// upload their meshes and images while the game loads, so the first appearance of something does not stall play.
    /// They take one scene at a time, so each may reuse the last one's objects. Tools and captures skip this. Leave the
    /// simulation alone here. See docs/pipeline-cache.md.
    /// </summary>
    public virtual IEnumerable<Scene> Looks(bool is3D, float aspect) => [];

    /// <summary>How much of <see cref="Looks"/> has been shown, from 0 to 1, for the loading bar. It stands still meanwhile if a game does not say.</summary>
    public virtual float LooksDone => 0;

    /// <summary>
    /// True once the looks so far hold what the first minutes of play show, and the rest only brings shaders for later. A
    /// host stops there if the graphics card already has the shaders from an earlier start of the same game, so put what
    /// comes first first.
    /// </summary>
    public virtual bool LooksEnough => false;

    /// <summary>
    /// Prepare what play changes to soon, while something else covers the picture: the page before a chapter, a map, the
    /// dark between two places. Hosts ask after each picture they show and prepare a look they get as they do with
    /// <see cref="Looks"/>, but the game goes on meanwhile. So do a few milliseconds of work in a call, and set no look
    /// when it only built something. Return true while more is to come: hosts build the shaders of all looks after the
    /// last one, because a rich look often covers the plain ones. Tools and captures never ask, so leave the simulation
    /// alone here. See docs/pipeline-cache.md.
    /// </summary>
    public virtual bool Ahead(bool is3D, float aspect, out Scene? look)
    {
        look = null;
        return false;
    }

    /// <summary>
    /// How many bytes of meshes and images hosts keep on the graphics card although the last picture did not show them.
    /// It has to hold what all looks of <see cref="Looks"/> and <see cref="Ahead"/> upload, or the first ones are thrown
    /// away again and the first picture of play waits for them. Phones keep half. A game without looks keeps nothing.
    /// </summary>
    public virtual long KeptUploads => 256L << 20;

    /// <summary>
    /// How many shaders the looks of <see cref="Ahead"/> still need. The host sets it after each picture.
    /// A game can keep its page up and stay <see cref="Waiting"/> until it is 0.
    /// </summary>
    public int Building { get; set; }

    /// <summary>
    /// The fractional tick that a blended Draw shows, from the previous tick at 0 to <see cref="Simulation{TInput,TState,TEvent}.Tick"/>
    /// at 1. It is 0 throughout tick 0, which has no previous tick. Divide by 60 for seconds.
    /// </summary>
    protected double TickAt(float blend) => Math.Max(0, Tick - 1 + (double)blend);

    /// <summary>
    /// Static geometry and lights to bake into lightmaps and probes. mantis bake calls it at tick 0 and writes
    /// Assets/Baked/ID.mlight for each result. Read it back with <see cref="Assets.BakedLight"/>. See docs/baked-light.md.
    /// </summary>
    public virtual IEnumerable<LightBake> LightBakes() => [];

    /// <summary>
    /// Impostors to draw ahead of time. mantis bake calls it at tick 0 and writes Assets/Baked/ID.impostor for each
    /// result. Read it back with <see cref="Assets.Impostor"/>. See docs/impostors.md.
    /// </summary>
    public virtual IEnumerable<ImpostorBake> ImpostorBakes() => [];

    public string Build => $"{typeof(FixedClock).Module.ModuleVersionId:N}/{typeof(Game).Module.ModuleVersionId:N}/{GetType().Module.ModuleVersionId:N}";
}
