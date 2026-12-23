using System.Numerics;

namespace MantisProject;

/// <summary>The flames on the things that the quarry carves to burn.</summary>
internal static class Candlelight
{
    /// <summary>Every flame of a brazier, a candle tree, a crown or a hill of wax that stands at this place.</summary>
    public static IEnumerable<Fire> Of(string name, Matrix4x4 place)
    {
        Fire Light(Vector3 wick, float size, float bright = 1) => new(Flame.Candle, Vector3.Transform(wick, place), size, 1, bright);
        if (name == "brazier") yield return new(Flame.Brazier, Vector3.Transform(new(0, .98f, 0), place), .8f);
        else if (name == "tree") foreach (var (foot, tall) in Wicks.Tree) yield return Light(foot + new Vector3(0, tall + .004f, 0), 1);
        else if (name == "crown") foreach (var (foot, tall) in Wicks.Crown) yield return Light(foot + new Vector3(0, tall + .004f, 0), 1.1f);
        else if (name == "holder") foreach (var (foot, tall) in Wicks.Table) yield return Light(foot + new Vector3(0, tall + .004f, 0), .9f, .7f);
        else if (name.StartsWith("hill"))
        {
            var hill = Wicks.Hills[name[^1] - '0']; float reach = hill.Max(c => new Vector2(c.Foot.X, c.Foot.Z).Length());
            foreach (var (foot, tall, _) in hill) yield return Light(foot + new Vector3(0, Wicks.Mound(new Vector2(foot.X, foot.Z).Length(), reach) + tall + .004f, 0), .9f, .45f);
        }
    }
}
