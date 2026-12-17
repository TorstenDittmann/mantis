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
    /// <summary>Override when completion can also mean defeat.</summary>
    public virtual bool Succeeded => IsComplete;
    public virtual string ActionLabel => "Use";
    /// <summary>Optional host-only sound feedback. Return cached clips to keep gameplay allocation-free.</summary>
    public virtual SoundClip? SoundFor(GameEvent item) => null;
    public abstract Replay<GameInput> Replay { get; }
    public abstract Scene Draw(bool is3D, float aspect, float yaw);

    public string Build => $"{typeof(FixedClock).Module.ModuleVersionId:N}/{typeof(Game).Module.ModuleVersionId:N}/{GetType().Module.ModuleVersionId:N}";
}
