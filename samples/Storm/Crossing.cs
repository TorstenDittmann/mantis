using System.Numerics;
using System.Runtime.CompilerServices;

namespace MantisProject;

public enum Stage : byte { Open, Wrecks, Spouts, Dark, Mouth, Home, Lost }

/// <summary>Why the ship was lost.</summary>
public enum Ending : byte { None, Sunk, Capsized, Aground, Overboard, Empty, Astray }

/// <summary>What somebody says over the radio, and the marks that make sure it is said once.</summary>
public enum Line : byte
{
    None, Island, Deck, Rail, FirstWall, AfterWall, Contacts, Mayday, Blast, Fire, Spouts, Strike, WaveNow, Blocked, Power, Short, SecondWall, Heads, Welcome, Lashings, Out
}

/// <summary>Something that burns beside the walk: the bay, the side of the ship and how hot it is. A heat of 1 costs containers.</summary>
public struct Fire
{
    public int Bay, Side, At;
    public float Heat;
    /// <summary>The place of the flames, in the ship's meters.</summary>
    public readonly Vector3 Place => new(Plan.Bay(Bay) + 2.4f, Plan.Deck + .15f, 13.5f * Side);
}

[InlineArray(Fires.Count)]
public struct Fires
{
    public const int Count = 3;
    private Fire _first;
}

/// <summary>Everything that changes during the crossing except the containers. A copy is a checkpoint.</summary>
public struct Crossing
{
    public const int Intro = 300;
    public int Clock, StageAt, IntroLeft;
    public Stage Stage;
    public Ending Ending;
    public Ship Ship;
    public Walker Walker;
    public Rogue First, Second;
    /// <summary>Clock when each wall was sighted, 0 for none.</summary>
    public int FirstAt, SecondAt;
    public float Hull;
    /// <summary>What the autopilot asks for: the engine lever, the wheel and the heading.</summary>
    public float Lever, Wheel, Course;
    /// <summary>0 in the dark, 1 with light.</summary>
    public bool Power;
    /// <summary>Seconds that the breaker has been held.</summary>
    public float Breaker;
    /// <summary>Seconds that the captain has pulled at the lashings here, and how many were made fast so far.</summary>
    public float Winch;
    public int Fastened;
    public Fires Fires;
    /// <summary>The captain empties the extinguisher right now.</summary>
    public bool Spraying;
    /// <summary>Clock of the lightning in the mast, the return of the power, the blast, its arrival at the ship and the end of the way. 0 for not yet.</summary>
    public int StruckAt, PowerAt, BlastAt, ShockAt, HomeAt;
    /// <summary>Water on the windows or in the captain's eyes, 0 to 1.</summary>
    public float Sheet;
    /// <summary>Clock when water last hit the glass or the captain's eyes, and how much.</summary>
    public int SheetAt;
    public float SheetPower;
    /// <summary>Clock when the bow last went in, how hard, and whether the wave came over it.</summary>
    public int BowAt;
    public float Bow;
    public bool Green;
    /// <summary>Clock when a wave last broke over the rail beside the captain.</summary>
    public int RailAt;
    /// <summary>Falls since the last checkpoint and in all, waves over the rail, and the clock of the next one.</summary>
    public int Falls, Swept, Waves, NextWave;
    /// <summary>Ticks until a black cut is over. The captain moves at its middle.</summary>
    public int Cut;
    public CutTo To;
    public Line Said;
    public int SaidAt;
    /// <summary>One bit for each line that has been said.</summary>
    public uint Heard;
    public float Shake;
    /// <summary>The last strokes of lightning, and how many there were in all.</summary>
    public Strokes Sky;
    public int Struck;
    public Unrest Unrest;
    /// <summary>The angle at which the rudder is stuck in the dark.</summary>
    public float Drift;
}

public enum MarkKind : byte { Slam, Side, Splash, Snap, Bang, Hull, Rail, Blast }
/// <summary>Something that the view shows with particles, and the clock when it happened.</summary>
public readonly record struct Mark(int Id, int Clock, MarkKind Kind, Vector3 At, Vector3 Way, float Size);

public enum CutTo : byte { None, Deck, Bridge }

/// <summary>The burning tanker and its oil.</summary>
public static class Tanker
{
    public static readonly Vector2 Place = new(1560, -55);
    public const float Heading = .59f, HalfLength = 88, Half = 17;
    public static Vector2 Way => new(Sea.Cos(Heading), Sea.Sin(Heading));

    /// <summary>Meters from the hull of the tanker.</summary>
    public static float Distance(Vector2 at)
    {
        float along = Math.Clamp(Vector2.Dot(at - Place, Way), -HalfLength, HalfLength);
        return Vector2.Distance(at, Place + Way * along) - Half;
    }

    /// <summary>The oil spreads downwind of the tanker after the blast.</summary>
    public static float Oil(float seconds) => seconds <= 0 ? 0 : 115 * Sea.Smooth(0, 14, seconds);
    public static readonly Vector2 Slick = new(1505, -45);
}

/// <summary>Three waterspouts that wander across the route.</summary>
public static class Spouts
{
    public const int Count = 3;
    /// <summary>Radius of the walls of the column at the water.</summary>
    public const float Core = 26;

    public static Vector2 Place(int i, int clock)
    {
        float t = clock / 60f, x = 2060 + 225 * i;
        return new(x + 45 * Sea.Sin(t * .043f + 2.1f * i), Harbour.Route(x) + 165 * Sea.Sin(t * .062f + 2.4f * i + .7f));
    }

    /// <summary>How strong the wind of a spout is at a place. It is 1 at the wall.</summary>
    public static float Wind(float distance) => distance < Core ? 1 : Sea.Smooth(150, Core, distance);
}
