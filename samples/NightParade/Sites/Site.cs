using System.Numerics;
using MantisProject.Homes;
using MantisProject.Island;

namespace MantisProject.Sites;

/// <summary>
/// A place, or anything else that is met at one spot of the open island, and all that the game asks of it. Each one has a file of its own in this folder, and nobody has to touch another one to
/// add to it. Fill in only what yours has. What is left out is never asked.
/// </summary>
internal sealed class Site(string id)
{
    public string Id { get; } = id;
    /// <summary>Where it is, and how far away its ticks, its handles and its picture still matter, in metres. Zero asks always.</summary>
    public Func<Vector3> At { get; init; } = () => Isle.Of(id).At;
    public float Reach { get; init; }

    /// <summary>What stands there and stops whoever walks, for a place that is on the map.</summary>
    public Action<Plan>? Solids { get; init; }
    /// <summary>Where no tree and no bush may stand, and where not even grass grows. Asked very often and by several threads, while the island is planted.</summary>
    public Func<Vector3, bool>? Open { get; init; }
    public Func<Vector3, bool>? Bare { get; init; }

    /// <summary>The height of the land where yours digs into it, heaps it up or makes it level. It gets x, z and the height until now, and gives back the new one. Far away it must give back what it got.</summary>
    public Func<float, float, float, float>? Dig { get; init; }

    /// <summary>Sixty times in each second, before the hands are asked.</summary>
    public Action<ProjectGame>? Tick { get; init; }
    /// <summary>A new game or a saved one begins: let go of all that is kept outside the facts.</summary>
    public Action<ProjectGame>? Forget { get; init; }
    /// <summary>What the hands can do there.</summary>
    public Func<ProjectGame, IEnumerable<Handle>>? Handles { get; init; }
    /// <summary>Whether somebody asks, what stands below then, and what the hands press. True means that the press was taken.</summary>
    public Func<ProjectGame, bool>? Asks { get; init; }
    public Func<ProjectGame, (string Do, string Then)[]?>? Choices { get; init; }
    public Func<ProjectGame, Mantis.Game.PlayerCommand, bool>? Hands { get; init; }

    /// <summary>How high water of yours stands at a point, or nothing where there is none. Whoever has learnt the long breath can go under in it.</summary>
    public Func<ProjectGame, Vector3, float?>? Water { get; init; }
    /// <summary>What a rope can go over there. Whoever has learnt the rope throws it.</summary>
    public Func<ProjectGame, IEnumerable<Blade.Beam>>? Beams { get; init; }
    /// <summary>For a way below the land: where the eyes of somebody who swims come to, who wants to go from the first point to the second. Nothing where the land and what stands on it decide, as they do everywhere else.</summary>
    public Func<ProjectGame, Vector3, Vector3, Vector3?>? Dives { get; init; }

    /// <summary>Whether it is warm at a point, in the winter.</summary>
    public Func<ProjectGame, Vector3, bool>? Warm { get; init; }
    /// <summary>Where a line comes from that is said there, or nothing if it is not one of its own.</summary>
    public Func<ProjectGame, string, Vector3?>? Mouth { get; init; }
    /// <summary>What one thinks of it on the map.</summary>
    public Func<ProjectGame, string?>? Thought { get; init; }

    /// <summary>How far the eyes are closed, from 0 to 1.</summary>
    public Func<ProjectGame, float, float>? Lid { get; init; }
    /// <summary>Another sky, for whoever moves the moon. Nobody else notices it.</summary>
    public Func<ProjectGame, OwnSky?>? Sky { get; init; }
    public Action<Canvas, ProjectGame>? Draw { get; init; }
    /// <summary>What takes long to make, in pieces. It is made beside the game while one is still <see cref="Ahead"/> metres away, in a browser one piece in every few pictures.</summary>
    public Func<IEnumerable<Action>>? Parts { get; init; }
    public float Ahead { get; init; } = 420;
    /// <summary>Where a stage begins that starts with its id, as in "bell:rung", and where one looks: 0 is north. It may set facts.</summary>
    public Func<ProjectGame, string[], (Vector3 At, double Yaw)>? Stage { get; init; }

    internal bool Near(Vector3 from) => Reach <= 0 || Exact.Far(At(), from) < Reach;
}

/// <summary>A sky that somebody has made for themselves.</summary>
/// <param name="Hour">The hour for the sky alone.</param>
/// <param name="Compass">Where its north is, in radians.</param>
/// <param name="Bright">How many stops brighter the picture is.</param>
/// <param name="Moon">The size of the moon. In all other nights it is 3.2.</param>
/// <param name="Swept">How much of the haze and of the clouds is gone, from 0 to 1.</param>
internal readonly record struct OwnSky(float Hour, float Compass, float Bright, float Moon = 3.2f, float Swept = 0);
