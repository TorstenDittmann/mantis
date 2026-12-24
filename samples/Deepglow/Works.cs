using System.Collections.Frozen;
using System.Numerics;

namespace MantisProject;

/// <summary>What people have left in the cave: timber, the lift, crates and lanterns.</summary>
internal static class Works
{
    public readonly record struct Beam(Vector3 At, Vector3 Half, Quaternion Turn);
    public readonly record struct Rail(Vector3 At, Vector3 Half);

    /// <summary>The size of the scanned models: half extents, and where their middle lies above their origin.</summary>
    public static readonly FrozenDictionary<string, Prop> Models = new Dictionary<string, Prop>
    {
        ["crate"] = new("crate", new(.41f, .175f, .2f), new(0, .165f, 0)),
        ["barrel"] = new("barrel", new(.36f, .435f, .36f), new(0, .435f, 0)),
        ["bucket"] = new("bucket", new(.26f, .17f, .26f), new(0, .15f, 0))
    }.ToFrozenDictionary();

    // Relative to the deck: posts, rails and the lamp at the back.
    public static readonly Rail[] Rails =
    [
        new(new(-1.68f, 1.0f, 0), new(.05f, .05f, 1.7f)), new(new(1.68f, 1.0f, 0), new(.05f, .05f, 1.7f)), new(new(0, 1.0f, 1.68f), new(1.7f, .05f, .05f)),
        new(new(-1.68f, 1.3f, -1.68f), new(.07f, 1.3f, .07f)), new(new(1.68f, 1.3f, -1.68f), new(.07f, 1.3f, .07f)), new(new(-1.68f, 1.3f, 1.68f), new(.07f, 1.3f, .07f)), new(new(1.68f, 1.3f, 1.68f), new(.07f, 1.3f, .07f)),
        new(new(0, .5f, 1.55f), new(.2f, .5f, .2f))
    ];

    /// <summary>Frames that hold up the roof of the first tunnel: the middle of the floor, the way through and the size.</summary>
    public static readonly (Vector3 At, float Turn, float Wide, float High)[] Frames =
    [
        (new(0, 0, -11.4f), 0, 1.75f, 2.75f), (new(2.1f, -.1f, -15.4f), -.32f, 1.45f, 2.55f), (new(1.7f, -.6f, -20.2f), .35f, 1.5f, 2.6f), (new(.3f, -1.3f, -25.4f), .1f, 1.75f, 2.85f)
    ];

    public static readonly Beam[] Solids = Build();

    private static Beam[] Build()
    {
        var beams = new List<Beam>();
        foreach (var (at, turn, wide, high) in Frames)
        {
            var q = Exact.Turn(Vector3.UnitY, turn);
            foreach (float side in (float[])[-1, 1]) beams.Add(new(at + Exact.Rotate(new(side * wide, high / 2 - .4f, 0), q), new(.13f, high / 2 + .4f, .13f), q));
            beams.Add(new(at + Exact.Rotate(new(0, high + .1f, 0), q), new(wide + .45f, .14f, .15f), q));
        }
        beams.Add(new(ProjectGame.Box + new Vector3(0, .2f, 0), new(.46f, .3f, .3f), Exact.Turn(Vector3.UnitY, .5)));
        return [.. beams];
    }

    public static readonly (string Model, Vector3 At, float Turn)[] Loose =
    [
        ("crate", new(-4.2f, .25f, -4.6f), .3f), ("crate", new(-4.15f, .62f, -4.55f), .55f), ("crate", new(-3.3f, .25f, -5.6f), 1.4f), ("barrel", new(3.6f, .25f, -6.6f), 0), ("barrel", new(4.4f, .25f, -5.9f), 1), ("bucket", new(3.0f, .25f, -7.4f), 2), ("bucket", new(3.0f, -1.9f, -34.2f), .4f)
    ];

    /// <summary>Lanterns that burn. Those on beams hang.</summary>
    public static readonly Lantern[] Lanterns =
    [
        new(new(0, 2.35f, -11.15f), true), new(new(1.75f, 2.0f, -20.0f), true), new(new(.35f, 1.15f, -25.2f), true), new(new(3.4f, 1.24f, -6.5f), false), new(new(-4.2f, 1.1f, -4.6f), false)
    ];
}
