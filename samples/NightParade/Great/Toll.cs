namespace MantisProject.Great;

/// <summary>
/// What a fight has cost a great beast, and what stays gone. There is no bar over anybody in this game, so one has to see it on the body from ten steps: below two thirds of its strength it has lost the first thing, below one third the second.
/// A part of a model with the name "robe@0-1" is there from the beginning until the second loss, and one with "coat@1-2" only from the first loss on.
/// </summary>
internal static partial class Toll
{
    public static string Part(string name, int from, int to) => $"{name}@{from}-{to}";
    public static string Name(string part) => part.IndexOf('@') is >= 0 and var i ? part[..i] : part;
    /// <summary>What has been lost by now. It never comes back.</summary>
    public static int Of(int lost, float health) => Math.Max(lost, health <= 33 ? 2 : health <= 66 ? 1 : 0);
}
