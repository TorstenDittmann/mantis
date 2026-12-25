using System.Numerics;
using System.Runtime.CompilerServices;

namespace MantisProject;

/// <summary>Something that hangs from the ceiling: how far it swings to starboard and to the bow, as slopes.</summary>
public struct Swing
{
    public Vector2 Lean, Speed;

    /// <param name="pull">Where down is for somebody on the ship, to starboard and to the bow.</param>
    public void Advance(Vector2 pull, float length, float drag, float step)
    {
        Speed += ((pull - Lean) * (Sea.Gravity / length) - Speed * drag) * step;
        Lean += Speed * step;
        // The ceiling stops it.
        if (Lean.LengthSquared() > 1.1f) (Lean, Speed) = (Vector2.Normalize(Lean) * 1.0488f, Speed * -.3f);
    }
}

/// <summary>Something that slides or rolls from side to side: its place along Z in the ship's meters.</summary>
public struct Rover
{
    public float At, Speed;
}

[InlineArray(Unrest.Rovers)]
public struct RoverList { private Rover _first; }

/// <summary>
/// What does not stay in its place on the bridge. Lamps swing, a flask rolls along the shelf, and the captain sways. All of
/// it follows the same pull that wears the lashings on deck, so the room leans the way the sea does.
/// </summary>
public struct Unrest
{
    public const int Rovers = 5;
    private const float Step = 1 / 60f;
    public Swing Lamp, Cord, Table;
    /// <summary>How far the captain's head is from where it should be, in the ship's meters.</summary>
    public Vector3 Sway, SwaySpeed;
    public RoverList Loose;
    /// <summary>Bearing of the searchlight from the bow to starboard.</summary>
    public float Beam, BeamSpeed;

    /// <summary>Where each thing can go, and how much it takes to start it and to keep it moving, in g.</summary>
    private static readonly (float From, float To, float Stick, float Drag)[] Ways =
    [
        (-14.9f, -4.4f, .022f, .012f), (4.4f, 14.9f, .022f, .012f),   // flasks on the shelves
        (-1.82f, -.74f, .075f, .045f), (.76f, 1.78f, .060f, .035f),   // binoculars and clipboard on the console
        (-11.6f, 11.6f, .026f, .014f)                                 // the extinguisher on the floor
    ];

    public static Unrest Start()
    {
        var all = new Unrest();
        for (int i = 0; i < Rovers; i++) all.Loose[i].At = i switch { 0 => -5.2f, 1 => 4.7f, 2 => -1.3f, 3 => 1.2f, _ => 4.6f };
        return all;
    }

    /// <summary>The searchlight wanders ahead of the ship, or turns to a wave and stays on it.</summary>
    public void Search(int clock, float danger)
    {
        float t = clock * Step, want = float.IsFinite(danger) ? Math.Clamp(danger, -1.1f, 1.1f) : .30f * Sea.Sin(t * .37f) + .11f * Sea.Sin(t * .91f + 1);
        BeamSpeed += ((want - Beam) * 5 - BeamSpeed * 3.6f) * Step;
        Beam += BeamSpeed * Step;
    }

    /// <param name="jolt">How hard the ship was hit on this tick.</param>
    /// <param name="knocks">Gets a bit for everything that hits the end of its way.</param>
    public void Advance(in Ship ship, in Ship before, float jolt, out int knocks)
    {
        knocks = 0;
        var pull = new Vector2(ship.Push, -Sea.Sin(ship.BowUp));
        if (jolt > 0)
        {
            // A blow of the sea runs through everything that hangs.
            Lamp.Speed += new Vector2(.9f, -1.5f) * jolt;
            Cord.Speed += new Vector2(-1.3f, -1.1f) * jolt;
            Table.Speed += new Vector2(1.2f, -1.0f) * jolt;
            SwaySpeed += new Vector3(.5f, -.35f, 0) * jolt;
        }
        Lamp.Advance(pull, .75f, .22f, Step);
        Cord.Advance(pull, 1.05f, .16f, Step);
        Table.Advance(pull, 1.3f, .14f, Step);

        // Legs and back give way slowly.
        float rise = (ship.Lifting - before.Lifting) / Step;
        var want = Vector3.Clamp(new(pull.Y * .42f, -rise * .022f, pull.X * .55f), new(-.24f, -.09f, -.24f), new(.24f, .09f, .24f));
        SwaySpeed += ((want - Sway) * 11 - SwaySpeed * 4.2f) * Step;
        Sway += SwaySpeed * Step;

        for (int i = 0; i < Rovers; i++)
        {
            ref var thing = ref Loose[i];
            var (from, to, stick, drag) = Ways[i];
            if (jolt > .3f) thing.Speed += (Plan.Chance((int)(thing.At * 100) + i, 91) - .5f) * .8f * jolt;
            if (thing.Speed == 0 && MathF.Abs(pull.X) < stick) continue;
            float slow = drag * Sea.Gravity * Step, fast = thing.Speed + pull.X * Sea.Gravity * Step;
            thing.Speed = fast > slow ? fast - slow : fast < -slow ? fast + slow : 0;
            thing.At += thing.Speed * Step;
            if (thing.At >= from && thing.At <= to) continue;
            if (MathF.Abs(thing.Speed) > .9f) knocks |= 1 << i;
            thing.At = Math.Clamp(thing.At, from, to);
            thing.Speed = MathF.Abs(thing.Speed) < .12f ? 0 : thing.Speed * -.32f;
        }
    }
}
