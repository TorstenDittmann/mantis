using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Rendering;

namespace Mantis.Game;

// Numeric order is shared by the browser and desktop input adapters.
public enum GameInput { None, North, East, South, West, Use }

public readonly record struct GameEvent(string Kind, string ObjectId, string? Reason = null);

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
    /// <summary>Whether review controls should offer a 2D and 3D view switch.</summary>
    public virtual bool SupportsViewSwitch => true;
    /// <summary>Override when completion can also mean defeat.</summary>
    public virtual bool Succeeded => IsComplete;
    public virtual string ActionLabel => "Use";
    /// <summary>Optional host-only sound feedback. Return cached clips to keep gameplay allocation-free.</summary>
    public virtual SoundClip? SoundFor(GameEvent item) => null;
    /// <summary>Listener position and rightward direction, sampled during playback.</summary>
    public virtual AudioListener Listener => new(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitX);
    private AudioMixer? _audio;
    /// <summary>Per-game volume controls. Hosts mix these outside simulation and verification.</summary>
    public AudioMixer Audio => _audio ??= new();
    /// <summary>Override to place an event at a world position. Legacy clips play centered.</summary>
    public virtual SpatialSound? SpatialSoundFor(GameEvent item) =>
        SoundFor(item) is { } clip ? new(clip) : null;
    public abstract Replay<GameInput> Replay { get; }
    public abstract Scene Draw(bool is3D, float aspect, float yaw);

    public string Build => $"{typeof(FixedClock).Module.ModuleVersionId:N}/{typeof(Game).Module.ModuleVersionId:N}/{GetType().Module.ModuleVersionId:N}";
}
