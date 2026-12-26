using System.Numerics;

namespace MantisProject;

/// <summary>
/// One step of a hunt: a story that waits. It does something, then yields what it waits for. A step must be able to
/// start from nothing but <see cref="ProjectGame.Facts"/> and the place where the hunter stands, because a fall and a
/// saved game both come back to the beginning of a step.
/// </summary>
internal sealed record Step(string Name, Func<ProjectGame, IEnumerable<Func<bool>>> Tell);

/// <summary>A contract. The fact "hunt.ID" holds the name of its step, or its ending: killed, bound, settled.</summary>
internal abstract class Hunt
{
    public abstract string Id { get; }
    public abstract string Title { get; }
    /// <summary>Where it begins.</summary>
    public abstract Place Where { get; }
    public abstract Step[] Steps { get; }
    /// <summary>Whether it may begin now. By default as soon as somebody comes to its place.</summary>
    public virtual bool Ready(ProjectGame w) => Exact.Far(w.Hunter.Feet, Where.At) < Where.Radius;
    /// <summary>Whether one can walk away from its fight. Then it rests, and goes on with the same step when it is ready again. Not where resting means something else.</summary>
    public virtual bool LetsGo => Id is not ("otama" or "parade" or "wake" or "home" or "night" or "roads" or "lantern" or "again");
    /// <summary>What it leaves in the world when a step ends in the middle: foes, traces.</summary>
    public virtual void Clear(ProjectGame w) => w.Foes.Clear();
    /// <summary>Every tick while it runs.</summary>
    public virtual void Tick(ProjectGame w) { }
    /// <summary>The blade has met a foe of this hunt. True if the hunt has dealt with it.</summary>
    public virtual bool Met(ProjectGame w, Foe foe, int part, float force, Vector3 at) => false;
    /// <summary>The hands are pressed. True if the contract has used it.</summary>
    public virtual bool Hands(ProjectGame w, Mantis.Game.PlayerCommand input) => false;
    /// <summary>Whether its foe kneels now and one may choose between the three endings. The words show them.</summary>
    public virtual bool Asks(ProjectGame w) => false;
    /// <summary>What the scroll asks while this runs: what one has found, and the names it could have.</summary>
    public virtual Tale.Riddle? Riddle(ProjectGame w) => null;
    /// <summary>Which of its names a tested player writes.</summary>
    public virtual int Wants(ProjectGame w) => 0;
    /// <summary>What stands below while <see cref="Asks"/> is true: a key with words, and in small letters what comes of it. Null means the three endings.</summary>
    public virtual (string Do, string Then)[]? Choices(ProjectGame w) => null;
    /// <summary>What the hands can do because of this contract, besides what lies in the place.</summary>
    public virtual IEnumerable<Handle> Handles(ProjectGame w) => [];
    public virtual void Draw(ProjectGame w, Canvas canvas) { }
    /// <summary>Its page in the scroll after this ending: what it was, its drawing, and one sentence about what one leaves behind.</summary>
    public virtual (string Name, string Picture, string Said)? Page(string ending) => null;
    /// <summary>What a person with this much skill presses now. The hunts are tested with it.</summary>
    public abstract Mantis.Game.PlayerCommand Guide(ProjectGame w, Mantis.Core.SeededRandom random, float skill);

    /// <summary>All contracts. Add yours in one line. The first hunt, with the ape, still has its own rules in Game.cs.</summary>
    public static readonly Hunt[] All =
    [
        new Yokai.MillersDaughter(),
        new Tale.Wake(),
        new Tale.Homecoming(),
        new Tale.Basket(),
        new Tale.Upstairs(),
        new Tale.Parting(),
        new Tale.Evening(),
        new Tale.Seat(),
        new Tale.Parade(),
        new Tale.Again(),
        new Yokai.PaidInLeaves(), // Before the light on the road, which would come instead of him.
        new Yokai.Teahouse(),
        new Yokai.Otama(),
        new Yokai.PaperEyes(),
        new Yokai.CountToTen(),
        new Great.Fireside(),
        new Great.Offering(),
        new Great.Lesson(),
        new Great.Enough(),
        new Great.Promise(),
        new Great.TheLid(),
        new Pass.ColdWater(),
        new Coast.Lend(),
        new Tale.Morning(0), new Tale.Morning(1), new Tale.Morning(2),
    ];
    public static Hunt? Of(string id) => All.FirstOrDefault(h => h.Id == id);
}
