using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Something the hands can do. The one closest to the middle of the view is offered.</summary>
internal sealed record Handle(string Id, Vector3 At, string Text, Action<ProjectGame> Use)
{
    /// <summary>How far away the eyes may be.</summary>
    public float Reach { get; init; } = 2.3f;
    public Func<ProjectGame, bool>? When { get; init; }
    /// <summary>The hands also reach it in the middle of a fight.</summary>
    public bool Fights { get; init; }
}

/// <summary>What a place puts on the land: solid blocks, posts, and things to use. Points are metres east, up and south of its middle.</summary>
internal sealed class Plan(Place place)
{
    public readonly List<Block> Blocks = [];
    public readonly List<Pillar> Pillars = [];
    public readonly List<Handle> Handles = [];

    /// <summary>Moves the whole plan off the road, for grey ones.</summary>
    public Vector3 Shift;

    /// <summary>A point of the place. Up counts from the land below it.</summary>
    public Vector3 On(float x, float up, float z) => Ground.On(place.At + Shift + new Vector3(x, 0, z), up);

    /// <summary>A solid box that stands on a point, turned by this many radians.</summary>
    public void Box(Vector3 foot, Vector3 size, float turn, Vector4 color)
    {
        var (s, c) = SinCos(turn);
        Blocks.Add(new(foot + new Vector3(0, size.Y / 2, 0), Scale(size, .5f), new(s, 0, c), color));
    }
    public void Post(Vector3 foot, float radius, float height) => Pillars.Add(new(foot, radius, height, Pillar.Post));
    public void Offer(string id, Vector3 at, string text, Action<ProjectGame> use) => Handles.Add(new(id, at, text, use));
}

/// <summary>A place on the island with a name of its own. Homes and the regions replace the grey plan of each by a real one.</summary>
internal sealed class Place(string id, string name, Region region, float x, float z, float radius, string kind)
{
    public string Id => id;
    public string Name => name;
    public Region Region => region;
    /// <summary>Its middle, at height 0. Use <see cref="Ground.On"/> for the land there.</summary>
    public Vector3 At { get; } = new(x, 0, z);
    public float Radius => radius;
    /// <summary>What its grey plan is made of. See <see cref="Homes.Grey"/>.</summary>
    public string Kind => kind;
    /// <summary>What stands here. It is made once, when somebody comes near, and always in the same way.</summary>
    public Plan Plan { get { lock (this) return field ??= Homes.Plans.Build(this); } }
}
