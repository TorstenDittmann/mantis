using System.Numerics;

namespace MantisProject;

/// <summary>
/// A part of a chapter that is played in one go, between two and six minutes long. It is also where the player comes back to: a beat must be
/// playable from its own <see cref="Feet"/>, without anything that is not among the facts that earlier beats left.
/// </summary>
/// <param name="Play">What happens, as a story that waits: it does something, yields what it waits for, and goes on. The beat is over when the story ends.</param>
/// <param name="Leaves">Facts that are true once it is over.</param>
internal sealed record Beat(string Name, Vector3 Feet, float Yaw, Func<World, IEnumerable<Func<bool>>> Play, params string[] Leaves);

/// <summary>One of the fourteen chapters. It says where it plays, who is there and what happens, and leaves the rest to the pieces.</summary>
/// <param name="number">From 1 to 14.</param>
/// <param name="name">A short word for folders, facts and MAD_STAGE, such as "camp".</param>
/// <param name="caption">Place and date for the page before it.</param>
internal abstract class Chapter(int number, string name, string title, string caption)
{
    public int Number { get; } = number;
    public string Name { get; } = name;
    public string Title { get; } = title;
    public string Caption { get; } = caption;
    /// <summary>Who the player is: "dyer", "gedney", "danforth" or "elder".</summary>
    public virtual string Eyes => "dyer";
    /// <summary>The asset groups the chapter needs, see Art/recipes.cs. Everything else is unloaded.</summary>
    public virtual string[] Packs => [$"c{Number:00}"];
    /// <summary>Groups that nobody sees in the first minutes. They load behind the first page, so nobody waits for them.</summary>
    public virtual string[] Later => [];
    /// <summary>The weather at the start.</summary>
    public virtual Air Air => new();
    public abstract Beat[] Beats { get; }
    /// <summary>New places for a new visit. They lay their ground, walls and rooms, and draw them.</summary>
    public abstract Place[] Places();
    /// <summary>The ground a beat is played on. When it changes from one beat to the next, the level is left for good and <see cref="Places"/> is asked again, with the new name in <see cref="Here"/>. The picture is dark meanwhile.</summary>
    public virtual string Ground(string beat) => "";
    /// <summary>What stands on the black picture while another ground is laid within a chapter. A page takes some seconds for that.</summary>
    public virtual string Meanwhile(string beat) => "";
    public string Here { get; set; } = "";
    /// <summary>Who and what is there whichever beat begins. Look at <see cref="World.Facts"/> for what has already happened.</summary>
    public virtual void Set(World world) { }
    public virtual void Tick(World world) { }
    /// <summary>Behind the title every beat is looked at for a moment, so that nothing is built during play. What a beat only brings later can be put before the player here.</summary>
    public virtual void Rehearse(World world) { }
    public Beat Find(string beat) => Beats.FirstOrDefault(b => b.Name == beat) ?? throw new ArgumentException($"Chapter {Number} has no beat '{beat}'. It has: {string.Join(", ", Beats.Select(b => b.Name))}.");
}

/// <summary>The fourteen chapters in order. A new chapter object for each visit keeps nothing from the last one.</summary>
internal static class Book
{
    private static readonly Func<Chapter>[] Parts =
    [
        () => new WhiteSouth(), () => new Print(), () => new Cave(), () => new LastNight(), () => new Silence(), () => new Graves(), () => new Pass(),
        () => new DeadCity(), () => new Walls(), () => new Petrol(), () => new Homecoming(), () => new BlindBirds(), () => new Tekelili(), () => new LastLook(),
    ];
    public static int Count => Parts.Length;
    /// <summary>The practice yard of Arms. No player gets there, see MAD_STAGE=yard.</summary>
    public const int Yard = 99;
    /// <summary>The practice ground of Hands, with one spot for every toy, see MAD_STAGE=gym.</summary>
    public const int Gym = 98;
    public static Chapter Open(int number) => number == Yard ? new Yard() : number == Gym ? new Gym() : Parts[number - 1]();
    public static IEnumerable<Chapter> All => Parts.Select(p => p());
}
