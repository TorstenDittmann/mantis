using System.Numerics;

namespace MantisProject;

/// <summary>
/// The hour of every chapter and what the weather does while it is played. A chapter gives the air at its start with <see cref="Chapter.Air"/>, this table
/// lets it go on by itself, and a chapter that needs another sky at a certain moment still calls <see cref="World.Blow"/>. The numbers are for the whole
/// story: a beat that one enters from a save finds the sky that the beats before it have left.
/// </summary>
internal static class Hours
{
    /// <param name="Beat">The beat in which it happens.</param>
    /// <param name="After">Seconds since that beat began.</param>
    /// <param name="Over">Seconds that it takes.</param>
    /// <param name="To">What the air becomes.</param>
    private sealed record Moment(string Beat, float After, float Over, Func<Air, Air> To);

    private static readonly Dictionary<int, Moment[]> Chapters = new()
    {
        // The day everybody remembers later. The sun hardly moves, only the land gets nearer and the wind from it colder.
        [1] =
        [
            new("hunt", 0, 60, a => a with { SunHeight = 9, SunWay = 118 }), new("barrier", 0, 40, a => a with { Wind = new(4, 5), Gusts = .4f, Drift = .15f, Cold = -13 }),
            new("camp", 0, 60, a => a with { SunHeight = 6, SunWay = 140, Cloud = .22f, Drift = .2f, Cold = -16 }),
        ],
        // White noon without a cloud. Then a haze of ice comes from the west, where the dogs do not want to go.
        [2] = [new("ridges", 10, 90, a => a with { Drift = .35f, Cloud = .12f, Wind = new(7, 2) }), new("slab", 0, 60, a => a with { SunHeight = 17, SunWay = 48, Cloud = .35f, Gusts = .5f })],
        // The storm has gone on to Lake. What is left is a lid of slate over the whole sky and one gap below it, where copper light comes in flat.
        [5] =
        [
            new("wireless", 0, 0, a => a with { SunHeight = 3.6f, SunWay = 62, Wind = new(8, 3), Gusts = .8f, Drift = .32f, Cloud = 0, Lid = 1, Cold = -24 }),
            new("wireless", 30, 90, a => a with { Drift = .22f, Gusts = .5f }), new("northwest", 0, 60, a => a with { SunHeight = 4.4f, SunWay = 66, Drift = .15f }),
        ],
        // After the roar of the night: no wind at all, a high blue sky, frost that falls out of clear air. Nothing moves, and the longer it stays beautiful
        // the worse it gets. The sun gets a ring and two false suns, and sinks towards the mounds until their shadows reach the camp.
        [6] =
        [
            new("arrival", 0, 0, _ => Hush), new("traces", 20, 150, a => a with { SunHeight = 10.5f, SunWay = 78, Cold = -31, Snow = .07f }),
            new("mounds", 0, 70, a => a with { SunHeight = 6.5f, SunWay = 92, Cold = -34, Snow = .09f }), new("report", 0, 25, _ => Hush with { SunHeight = 4.5f, SunWay = 110, Wind = new(4, 1), Gusts = .6f, Drift = .35f, Snow = 0, Cloud = .3f, Cold = -35 }),
        ],
        // Up through ever thinner air. At the gap the sky overhead is nearly black, and the sun reaches only the upper walls.
        [7] =
        [
            new("climb", 0, 0, a => a with { SunHeight = 9, SunWay = 74, Thin = .15f }), new("climb", 20, 150, a => a with { Thin = .8f }),
            new("gap", 0, 25, a => a with { SunHeight = 15, SunWay = 58, Thin = 1, Cold = -41 }), new("city", 0, 60, a => a with { SunHeight = 11, SunWay = 48, Thin = .9f }),
        ],
        // The city by day: a wind that comes and goes between the towers, and a red sun that sinks into the streets.
        [8] = [new("roofs", 0, 120, a => a with { SunHeight = 12, SunWay = 34 }), new("alleys", 0, 150, a => a with { SunHeight = 8, SunWay = 48, Drift = .28f, Cold = -34 }), new("square", 0, 90, a => a with { SunHeight = 6, SunWay = 56, Cloud = .12f })],
        // Mist creeps out of the tower after them, and the last sun goes.
        [14] =
        [
            new("rim", 0, 0, a => a with { SunHeight = 1.3f, Dark = .12f, Thin = .15f }), new("rim", 10, 120, a => a with { SunHeight = .8f, Dark = .28f }),
            new("engine", 0, 60, a => a with { SunHeight = .7f, SunWay = 212, Dark = .40f, Cloud = .2f, Drift = .4f, Gusts = .7f, Cold = -38 }), new("flight", 0, 60, a => a with { SunHeight = .7f, SunWay = 216, Dark = .42f, Thin = .5f, Cloud = .12f }),
        ],
    };

    /// <summary>The morning after the storm in Lake's camp: bright, blue and without a breath of wind.</summary>
    public static Air Hush => new() { SunHeight = 14, SunWay = 66, Wind = new(.25f, .1f), Gusts = 0, Drift = 0, Snow = .05f, Cloud = .02f, Cold = -29 };

    /// <summary>The air at the start of a beat, after everything that the beats before it did.</summary>
    public static Air At(Chapter chapter, string beat)
    {
        var air = chapter.Air; if (!Chapters.TryGetValue(chapter.Number, out var moments)) return air;
        foreach (var b in chapter.Beats) { foreach (var m in moments) if (m.Beat == b.Name && (b.Name != beat || m is { After: 0, Over: 0 })) air = m.To(air); if (b.Name == beat) break; }
        return air;
    }
    /// <summary>Once every tick: let begin what is due.</summary>
    /// <param name="since">Ticks since the beat began.</param>
    public static void Tick(World world, int since)
    {
        if (!Chapters.TryGetValue(world.Chapter.Number, out var moments)) return;
        foreach (var m in moments) if (m.Beat == world.Beat.Name && since == (int)(m.After * 60) + 1) world.Blow(m.To(world.Coming), m.Over);
    }
}
