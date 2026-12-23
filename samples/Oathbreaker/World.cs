using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Something that happened this tick and that can be seen, heard or felt, such as "clash" or "step".</summary>
/// <param name="Who">The id of the fighter it happened to.</param>
/// <param name="By">The id of the one who caused it, if that was somebody else.</param>
internal readonly record struct Cue(string Name, Vector3 At, Vector3 Direction = default, float Strength = 1, string? Who = null, string? By = null);

/// <summary>Where the knight comes back to after death, and what the castle remembers of the way there.</summary>
internal sealed record Rest(string Name, Vector3 Feet, float Yaw, params string[] Facts)
{
    public const int All = 99;
    /// <summary>How many flasks he has left when he comes back here. A brazier fills them all.</summary>
    public int Flasks { get; init; } = All;
}

/// <summary>The cutscene that is on screen, for light, sound and places that take part in it.</summary>
internal readonly record struct Staging(string Name, int Tick, int Length);

/// <summary>Everything the rules of the game read and change. It advances 60 times a second and never looks at the picture.</summary>
internal sealed class World
{
    public World(Level? level = null) { Level = level ?? new(Yard.Chosen ? [new Yard()] : [new Outside(), new Inside()]); }
    public Level Level { get; }
    public int Tick { get; private set; }
    /// <summary>Ticks since the game started, as <see cref="Sight.Tick"/> counts them. Unlike <see cref="Tick"/> it goes on in a menu and when the world begins again, so whatever a picture shows for a while must start from it.</summary>
    public int Time { get; set; }
    /// <summary>The player, and everyone who fights the player.</summary>
    public Fighter Hero { get; set; } = null!;
    public List<Fighter> Foes { get; } = [];
    /// <summary>The player first, then the foes.</summary>
    public IEnumerable<Fighter> Fighters { get { yield return Hero; for (int i = 0; i < Foes.Count; i++) yield return Foes[i]; } }
    /// <summary>The vampires never hurt each other.</summary>
    public bool Hostile(Fighter a, Fighter b) => (a == Hero) != (b == Hero);
    /// <summary>The sun over the last fight.</summary>
    public Daybreak Dawn { get; } = new();
    /// <summary>What happened during this tick. Sound, effects, rumble and the camera follow these.</summary>
    public List<Cue> Cues { get; } = [];
    /// <summary>What happened in the tick before while or after the others thought, such as blows that landed, clashes and parries. They hear it one tick late.</summary>
    public List<Cue> Echoes { get; } = [];
    /// <summary>Story facts, such as "portcullis-fell" or "chapel-open". See Story/README.md. A place that a fact changes lays itself out by it.</summary>
    public HashSet<string> Facts => Level.Facts;
    /// <summary>What plays instead of the game, or null. Minds rest meanwhile, and everyone follows <see cref="Directions"/>.</summary>
    public Staging? Staged { get; set; }
    public Dictionary<Fighter, Intent> Directions { get; } = [];
    /// <summary>What the player chose in the menu. Rules never read it.</summary>
    public Settings Settings { get; } = new();

    // Ticks for which a dead vampire lies there before it begins to burn.
    private const int Embers = 80;

    /// <summary>Begin again at a place, with the facts that were true there.</summary>
    public void Reset(Rest from)
    {
        Tick = 0; Staged = null; Cues.Clear(); Echoes.Clear(); Facts.Clear(); Foes.Clear(); Directions.Clear();
        Facts.UnionWith(from.Facts); Facts.UnionWith(Studio.Facts); Level.Reset(); Dawn.Reset();
        Hero = new Fighter("hero", from.Feet, from.Yaw); Hero.Flasks = Math.Min(Hero.Flasks, from.Flasks);
        if (!Yard.Chosen) Cast.Place(this); Spar.Place(this);
        // Whoever fell before the last brazier stays down.
        Foes.RemoveAll(f => Facts.Contains(f.Id + "-fell"));
    }

    public void Advance(in Intent hero)
    {
        Tick++; Cues.Clear();
        foreach (var place in Level.Places) place.Tick(this);
        Hero.Step(this, hero);
        foreach (var foe in Foes)
        {
            if (foe is not { Doing: Doing.Dead, Kind.Undead: true, Ash: < 1 } || foe.Since < Embers) continue;
            if (foe.Since == Embers) Say("ash", foe.Middle with { Y = foe.Feet.Y }, Vector3.UnitY, 1, foe.Id); foe.Ash = MathF.Min(1, (foe.Since - Embers) / 150f);
        }
        int said = Cues.Count;
        foreach (var foe in Foes) foe.Step(this, !foe.Alive ? default : Staged == null ? foe.Mind?.Think(foe, this) ?? default : Directions.GetValueOrDefault(foe));
        Clash.Resolve(this); Dawn.Tick(this); Echoes.Clear(); Echoes.AddRange(Cues.Skip(said));
    }

    public void Say(string name, Vector3 at, Vector3 direction = default, float strength = 1, string? who = null, string? by = null) => Cues.Add(new(name, at, direction, strength, who, by));

    /// <summary>A blow that can break the castle. Returns whether something gave way.</summary>
    public bool Strike(Vector3 at, Vector3 direction, float force)
    {
        bool broke = false; foreach (var place in Level.Places) broke |= place.Strike(this, at, direction, force); return broke;
    }
    /// <summary>Any heavy blow. It breaks furniture and leaves the castle alone.</summary>
    public bool Smash(Vector3 at, Vector3 direction)
    {
        bool broke = false; foreach (var place in Level.Places) broke |= place.Smash(this, at, direction); return broke;
    }
}

/// <summary>What bodies stand on and bump into.</summary>
internal sealed class Level(Place[] places)
{
    public Place[] Places { get; } = places;
    /// <summary>Axis-aligned and always in the same order. A door or a broken pillar replaces its entry instead of removing it.</summary>
    public List<PhysicsBox> Solids { get; } = [];
    public List<WalkRamp> Ramps { get; } = [];
    /// <summary>Stone overhead that only the camera feels, such as the underside of a vault. Bodies and blades never get there.</summary>
    public List<PhysicsBox> Veils { get; } = [];
    /// <summary>The same facts as <see cref="World.Facts"/>, for <see cref="Place.Lay"/> after the knight returns.</summary>
    public HashSet<string> Facts { get; } = [];
    /// <summary>Holes in roofs, as boxes in the plane of the roof. Whoever breaks a roof adds one, and snow, moon and sun come in.</summary>
    public List<(Vector3 Min, Vector3 Max)> Holes { get; } = [];
    public static readonly PhysicsBox Nowhere = new(new(0, -900, 0), new(.01f));

    public void Reset()
    {
        Solids.Clear(); Ramps.Clear(); Veils.Clear(); Holes.Clear();
        foreach (var place in Places) { place.Reset(); place.Lay(this); }
    }

    /// <summary>Add a solid between two corners and return its index.</summary>
    public int Box(float west, float east, float bottom, float top, float north, float south)
    {
        Solids.Add(PhysicsBox.FromBounds(new(west, bottom, north), new(east, top, south))); return Solids.Count - 1;
    }

    /// <summary>Keep the camera out of the space between two corners.</summary>
    public void Veil(float west, float east, float bottom, float top, float north, float south) => Veils.Add(PhysicsBox.FromBounds(new(west, bottom, north), new(east, top, south)));

    /// <summary>A slope along Z that leads from one height to another.</summary>
    public void Slope(float west, float east, float north, float south, float heightNorth, float heightSouth) =>
        Ramps.Add(new(new(west, north), new(east, south), heightNorth, new(0, (heightSouth - heightNorth) / (south - north))));

    public bool Ground(Vector3 feet, float up, float down, out GroundHit hit) =>
        Physics3D.FindGround(feet, up, down, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Solids), [], System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Ramps), out hit);
}

/// <summary>Where the picture is taken from, and what lights it. Add a flame to <paramref name="Fires"/> rather than a lamp: Night draws it and its light.</summary>
internal readonly record struct Sight(Vector3 Eye, Vector3 Forward, float Tick, float Blend, List<LocalLight> Lights, List<Fire> Fires)
{
    public float Seconds => Tick / 60;
}

/// <summary>A part of the castle: its solids, what moves in it and how it looks.</summary>
internal abstract class Place
{
    public virtual void Reset() { }
    /// <summary>Add solids and slopes. Called after every reset, always in the same way.</summary>
    public abstract void Lay(Level level);
    public virtual void Tick(World world) { }
    /// <summary>A blow landed. Break what it hits, change the solids and return true if something gave way.</summary>
    public virtual bool Strike(World world, Vector3 at, Vector3 direction, float force) => false;
    /// <summary>The same for a heavy blow that is not terrible enough for stone, only for tables and chairs.</summary>
    public virtual bool Smash(World world, Vector3 at, Vector3 direction) => false;
    /// <summary>What the interact button would do here, such as "Lift the bar", or null.</summary>
    public virtual string? Offer(World world, Vector3 feet, float yaw) => null;
    public virtual void Use(World world, Vector3 feet, float yaw) { }
    /// <summary>Add this place to the picture, and its lamps to <see cref="Sight.Lights"/>. Skip what the eye cannot see.</summary>
    public abstract void Draw(Scene scene, World world, in Sight sight);
}
