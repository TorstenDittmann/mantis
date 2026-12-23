using System.Numerics;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>The light and air of one part of the castle. Every number blends as the eye moves from one part to the next.</summary>
internal readonly record struct Mood
{
    /// <summary>Stops.</summary>
    public float Exposure { get; init; }
    /// <summary>Direct moonlight, and how strong the light from all around is under the open sky.</summary>
    public Vector3 Moon { get; init; }
    public float Fill { get; init; }
    /// <summary>The soft light that goes with the eye, so that the knight's back is never only a shape.</summary>
    public Vector3 Company { get; init; }
    /// <summary>The cold edge that a living foe gets from behind, so that his wind-up shows before a dark wall.</summary>
    public Vector3 Edge { get; init; }
    /// <summary>Fog: its density at <see cref="Floor"/>, how fast it thins above it, how far to look and the light in it.</summary>
    public float Fog { get; init; }
    public float Floor { get; init; }
    public float Thin { get; init; }
    public float Reach { get; init; }
    public Vector3 Air { get; init; }
    public float Shafts { get; init; }
    public float Halos { get; init; }
    /// <summary>The sky: blood on the horizon and how much of it the clouds cover.</summary>
    public float Red { get; init; }
    public float Cover { get; init; }
    /// <summary>Falling snow, the wind on X and Z and how it gusts.</summary>
    public float Snow { get; init; }
    /// <summary>How much dust hangs in the air, from 0 to 1.</summary>
    public float Dust { get; init; }
    public Vector2 Wind { get; init; }
    public float Gusts { get; init; }
    /// <summary>The grade.</summary>
    public float Warmth { get; init; }
    public float Contrast { get; init; }
    public float Saturation { get; init; }
    public float Vignette { get; init; }

    private static Mood Sum(in Mood a, in Mood b, float k) => new()
    {
        Exposure = a.Exposure + k * b.Exposure, Moon = a.Moon + k * b.Moon, Fill = a.Fill + k * b.Fill, Company = a.Company + k * b.Company, Edge = a.Edge + k * b.Edge, Fog = a.Fog + k * b.Fog, Floor = a.Floor + k * b.Floor, Thin = a.Thin + k * b.Thin,
        Reach = a.Reach + k * b.Reach, Air = a.Air + k * b.Air, Shafts = a.Shafts + k * b.Shafts, Halos = a.Halos + k * b.Halos, Red = a.Red + k * b.Red, Cover = a.Cover + k * b.Cover, Snow = a.Snow + k * b.Snow, Dust = a.Dust + k * b.Dust,
        Wind = a.Wind + k * b.Wind, Gusts = a.Gusts + k * b.Gusts, Warmth = a.Warmth + k * b.Warmth, Contrast = a.Contrast + k * b.Contrast, Saturation = a.Saturation + k * b.Saturation, Vignette = a.Vignette + k * b.Vignette,
    };

    // Blue snow light. The mist lies deep in the gorge like a sea and thins out before it reaches the road.
    private static readonly Mood Pass = new()
    {
        Exposure = .45f, Moon = new(.33f, .40f, .55f), Fill = .72f, Company = new(.42f, .40f, .46f), Edge = new(5.4f, 6.6f, 9.0f), Fog = .030f, Floor = -44, Thin = .105f, Reach = 280, Air = new(.0125f, .0160f, .0240f), Shafts = .075f, Halos = 1, Red = 1, Cover = .50f,
        Snow = .34f, Wind = new(1.3f, .7f), Gusts = .5f, Warmth = -.03f, Contrast = 1.10f, Saturation = 1, Vignette = .42f,
    };
    private static readonly Mood Bridge = Pass with { Fog = .034f, Floor = -40, Snow = .5f, Wind = new(5.2f, 1.4f), Gusts = .9f, Red = 1.25f, Cover = .54f };
    // Hard moon and black shade.
    private static readonly Mood Ward = Pass with
    {
        Moon = new(.30f, .36f, .50f), Fill = .84f, Fog = .012f, Floor = -.4f, Thin = .55f, Reach = 140, Air = new(.0105f, .0135f, .0210f), Shafts = .12f, Snow = .16f, Wind = new(.8f, .5f), Gusts = .6f,
        Contrast = 1.14f, Red = .9f, Cover = .46f,
    };
    // Up in the wind.
    private static readonly Mood Walls = Ward with { Fog = .026f, Floor = -44, Thin = .09f, Reach = 280, Snow = .55f, Wind = new(8.5f, 2.6f), Gusts = 1, Cover = .60f, Red = 1.25f, Fill = .7f };
    // Inside the bell tower, where only a little of the night comes through the windows.
    private static readonly Mood Tower = Walls with { Exposure = 1.2f, Fill = 2.1f, Company = new(.34f, .32f, .33f), Edge = new(3.4f, 4.1f, 5.6f), Fog = .012f, Thin = .02f, Floor = Walk, Shafts = .5f, Wind = new(1.6f, .8f), Dust = .5f };
    // Candle and black water.
    private static readonly Mood Crypt = new()
    {
        Exposure = 1.5f, Moon = new(.5f, .62f, .9f), Fill = .85f, Company = new(.30f, .265f, .245f), Edge = new(5.0f, 5.9f, 7.9f), Fog = .024f, Floor = CryptFloor + .2f, Thin = 1.1f, Reach = 40, Air = new(.0055f, .0085f, .0135f), Shafts = .3f, Halos = .8f, Red = .6f, Cover = .5f, Dust = .5f,
        Warmth = -.02f, Contrast = 1.12f, Saturation = .96f, Vignette = .5f,
    };
    private static readonly Mood Chapel = Crypt with { Edge = new(2.7f, 3.2f, 4.3f), Warmth = .05f, Snow = .85f, Wind = new(.5f, .3f), Saturation = 1.04f, Exposure = 1.2f, Fill = .7f, Dust = .9f, Company = new(.36f, .32f, .32f), Moon = new(.34f, .42f, .63f), Fog = .027f, Floor = 0, Thin = .05f, Reach = 60, Air = new(.0060f, .0072f, .0115f), Shafts = .85f, Vignette = .45f };
    private static readonly Mood Hall = Chapel with { Snow = 0, Wind = Crypt.Wind, Exposure = 1.18f, Fill = .5f, Moon = new(.39f, .47f, .66f), Shafts = .56f, Company = new(.42f, .37f, .37f), Fog = .017f, Floor = HallFloor, Thin = .04f, Reach = 80, Air = new(.0070f, .0066f, .0092f), Red = 1.4f, Contrast = 1.1f };

    // Boxes that each mood fills, and how far outside them it still counts.
    private static readonly (Mood Look, Vector3 Min, Vector3 Max, float Soft)[] Rooms =
    [
        (Pass, new(-200, -200, 92), new(200, 300, 400), 18), (Bridge, new(-200, -200, 46), new(200, 300, 80), 14), (Bridge, new(-GateHalf - 1, -5, GateNorth + 2), new(GateHalf + 1, GateTall + 1, 46), 5),
        (Ward, new(-WardHalf, -.5f, WardNorth), new(WardHalf, 6.2f, GateNorth), 3), (Walls, new(-60, 9, WardNorth - 30), new(60, 200, 48), 3), (Walls, new(TowerWest - 6, 6.6f, TowerNorth - 6), new(-WardHalf + .4f, 200, GateNorth + 6), 3),
        (Crypt, new(VaultWest - 1, -30, CryptNorth - 6), new(CryptEast + 1, -2.2f, 3), 2.2f), (Chapel, new(-ChapelHalf - .8f, -.6f, ChapelNorth), new(ChapelHalf + .8f, ChapelTall + 1, ChapelSouth), 2.5f),
        (Chapel, new(-AnteHalf - 1, -1, AnteNorth), new(AnteHalf + 1, 12, ChapelNorth), 2.5f), (Hall, new(-HallHalf - 1, 0, HallNorth - 1), new(HallHalf + 1, HallTall + 4, HallSouth), 4),
    ];

    /// <summary>The mood at a point. Near a border the neighbours share it, weighted by how close they are.</summary>
    public static Mood At(Vector3 eye)
    {
        var sum = new Mood(); float total = 0, closest = float.MaxValue; int nearest = 0;
        for (int i = 0; i < Rooms.Length; i++)
        {
            ref readonly var room = ref Rooms[i]; float away = Vector3.Distance(eye, Vector3.Clamp(eye, room.Min, room.Max));
            if (away < closest) (closest, nearest) = (away, i);
            float k = Math.Max(0, 1 - away / room.Soft); if (k <= 0) continue;
            k *= k * k; sum = Sum(sum, room.Look, k); total += k;
        }
        var mood = total > 0 ? Sum(default, sum, 1 / total) : Rooms[nearest].Look;
        float tower = 1 - Skies.Smooth(0, 1.6f, Vector3.Distance(eye, Vector3.Clamp(eye, new(TowerWest + 1, Walk - 1, TowerNorth + 1), new(TowerEast - 1, TowerTop - 2, TowerSouth - 1))));
        return tower > 0 ? Sum(Sum(default, mood, 1 - tower), Tower, tower) : mood;
    }
}
