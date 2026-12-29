using System.Numerics;
using System.Runtime.CompilerServices;

namespace MantisProject;

/// <summary>The places on the way, in their order. Each one begins with a checkpoint.</summary>
public enum Stage : byte { Bridge, Cold, Fallen, Fire, Hold, Open, Bow, Home, Lost }

/// <summary>What somebody says over the radio, and the marks that make sure it is said once.</summary>
public enum Line : byte
{
    None, Island, Take, Deck, FirstWave, Wave, Stairs, Mayday, Slide, Blast, Below, Strike, Surge, Door, Open, Spout, Last, Rescue, Basket, Clipped, Thanks
}

/// <summary>Oil that leaks from a tank over the walk and burns. Its place is in the route. Nobody gets past it before the heat is 0.</summary>
public struct Fire
{
    public int At;
    public float Heat;
    /// <summary>Clock when a wave last beats the flames down. Oil floats on water, so they come back.</summary>
    public int Wet;
}

[InlineArray(Count)]
public struct Fires
{
    public const int Count = 3;
    private Fire _first;
    /// <summary>How hot each one is when it starts.</summary>
    public static float First(int slot) => .42f + .20f * slot;
}

/// <summary>A container that slides from side to side with the roll of the ship.</summary>
public struct Slider
{
    /// <summary>The kerbs at both sides of the hatch stop it here.</summary>
    public const float End = 10.7f;
    public float Z, Speed;
}

/// <summary>Everything that changes during the crossing except the containers. A copy is a checkpoint.</summary>
public struct Crossing
{
    public const int Intro = 300, Full = 200;
    public int Clock, StageAt, IntroLeft;
    /// <summary>Clock when the first pictures were over and the captain could walk. A key ends them early.</summary>
    public int FreeAt;
    public Stage Stage;
    public Ship Ship;
    public Walker Walker;
    /// <summary>Two walls of water at a time.</summary>
    public Rogue First, Second;
    /// <summary>What the autopilot asks for: the engine lever and the wheel.</summary>
    public float Lever, Wheel;
    /// <summary>How high the sea runs, and how much of it gets behind the breakwaters.</summary>
    public float Strength, Lee;

    /// <summary>The captain has the case, and this many doses in it are whole. The last fall broke Dropped of them.</summary>
    public bool Carrying;
    public int Doses, Dropped, DroppedAt, Falls;
    /// <summary>Pickup time so the extinguisher lifts from the same place after a seek or restart.</summary>
    public int BottleAt;
    /// <summary>Follow-through of the tool arm as the captain turns and squeezes the lever.</summary>
    public Vector2 LookLag;
    public float Press;
    /// <summary>The captain has the extinguisher, and empties it right now.</summary>
    public bool Armed, Spraying;
    public Fires Fires;
    public Slider SlideA, SlideB;
    /// <summary>How far the wheel of the watertight door is turned, up to 1, and the clock when it opened.</summary>
    public float Door;
    public int DoorAt;
    /// <summary>Clock when the next water runs through the hold.</summary>
    public int SurgeAt;

    /// <summary>The burning tanker keeps her course beside the ship until she blows up.</summary>
    public Vector2 Tanker;
    /// <summary>Clock when the waterspouts came down, and the place of the ship that they keep to.</summary>
    public int SpoutsAt;
    public Vector2 Spouts;
    /// <summary>0 in the dark, 1 with light.</summary>
    public bool Power;
    /// <summary>Clock of the blast, its arrival at the ship, the tank behind the captain, the lightning in the mast, the end of the storm and the end of the way. 0 for not yet.</summary>
    public int BlastAt, ShockAt, BurstAt, StruckAt, CalmAt, HomeAt;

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
    /// <summary>Waves that were called, the last one that reached the captain, and the clock of the next one.</summary>
    public int Waves, Served, NextWave;
    /// <summary>Ticks until a black cut is over. The captain moves at its middle.</summary>
    public int Cut;
    public Stage To;
    public Line Said;
    public int SaidAt;
    /// <summary>One bit for each line that has been said.</summary>
    public uint Heard;
    public float Shake;
    /// <summary>The last strokes of lightning, and how many there were in all.</summary>
    public Strokes Sky;
    public int Struck;
    public Unrest Unrest;
    /// <summary>The place whose light there is now. It follows the captain slowly.</summary>
    public float Light;

    /// <summary>The basket has come down to the circle.</summary>
    public readonly bool BasketDown => CalmAt > 0 && Clock > CalmAt + Rescue.Down;
}

public enum MarkKind : byte { Slam, Side, Splash, Snap, Bang, Rail, Over, Blast, Burst }
/// <summary>Something that the view shows with particles, and the clock when it happened.</summary>
public readonly record struct Mark(int Id, int Clock, MarkKind Kind, Vector3 At, Vector3 Way, float Size);

/// <summary>The burning tanker and its oil.</summary>
public static class Tanker
{
    public const float Heading = .16f;
    public static Vector2 Way => new(Sea.Cos(Heading), Sea.Sin(Heading));

    /// <summary>She can be seen from the third hatch on, until the ship has left her behind.</summary>
    public static bool Near(in Crossing now) => now.Stage is >= Stage.Fallen and < Stage.Home && Vector2.Distance(now.Tanker, now.Ship.Place) < 1500;

    /// <summary>Her place in a picture between two ticks.</summary>
    public static Vector2 Place(ProjectGame game, float blend) => game.Before.Stage < Stage.Fallen || game.Before.Tanker == default ? game.Now.Tanker : Vector2.Lerp(game.Before.Tanker, game.Now.Tanker, blend);

    /// <summary>Her place beside the ship: she comes closer while the captain is on the hatches.</summary>
    public static Vector2 Beside(in Ship ship, float seconds) => ship.Place + ship.Way * float.Lerp(150, 45, Sea.Smooth(0, 45, seconds)) - ship.Beam * float.Lerp(330, 235, Sea.Smooth(0, 45, seconds));
}

/// <summary>Waterspouts that wander along the port side of the ship.</summary>
public static class Spouts
{
    public const int Count = 3;
    /// <summary>Radius of the walls of the column at the water.</summary>
    public const float Core = 26;

    public static Vector2 Place(int i, in Crossing now)
    {
        float t = (now.Clock - now.SpoutsAt) / 60f;
        // The first one goes along with the ship, very close. The others stand farther ahead.
        float ahead = i == 0 ? 175 - 95 * Sea.Smooth(0, 30, t) : 380 + 260 * i, side = i == 0 ? -165 + 48 * Sea.Smooth(0, 24, t) : i == 1 ? 190 : -260;
        return now.Spouts + new Vector2(ahead + 10 * Sea.Sin(t * .43f + 2.1f * i), side + 14 * Sea.Sin(t * .62f + 2.4f * i));
    }

    /// <summary>How strong the wind of a spout is at a place. It is 1 at the wall.</summary>
    public static float Wind(float distance) => distance < Core ? 1 : Sea.Smooth(150, Core, distance);
}

/// <summary>Water in the hold. It stands knee-deep, leans with the ship, and runs aft in surges.</summary>
public static class Bilge
{
    public const float Front = 53.5f, Speed = 7.5f;
    /// <summary>Ticks between two surges.</summary>
    public const int Every = 600;
    /// <summary>It rises while the captain is there, up to the waist.</summary>
    public static float Level(in Crossing now) => MathF.Min(.42f + .006f * MathF.Max(0, now.Clock - now.StageAt) / 60, .85f);
    /// <summary>The place of a surge along X, or of the last one.</summary>
    public static float Surge(in Crossing now, float clock) => Front - Speed * (clock - (now.SurgeAt - (clock < now.SurgeAt ? Every : 0))) / 60;
}

/// <summary>The helicopter of the coast guard, relative to the bow of the ship.</summary>
public static class Rescue
{
    /// <summary>Ticks after the last wave until it arrives and until its basket is on the deck.</summary>
    public const int Arrives = 560, Down = 800;
    /// <summary>Ticks after the case is clipped on until the picture leaves the ship, and until it shows the island.</summary>
    public const int Leaves = 330, Island = 840;
}
