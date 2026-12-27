using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What all fighters of one sort share: the size of the body, its strength, how it stands and walks, and its moves.
/// Speeds are metres per second at the kind's own scale. Copy a kind with <c>with</c> to vary it.
/// </summary>
internal sealed record Kind(string Name)
{
    /// <summary>The height against a knight of 1.86 metres.</summary>
    public float Scale { get; init; } = 1;
    /// <summary>The lengths of the arms and legs against the shared skeleton. The model has to match.</summary>
    public float Arms { get; init; } = 1;
    public float Legs { get; init; } = 1;
    /// <summary>How much farther each shoulder stands from the neck than on the shared skeleton, in metres at scale 1.</summary>
    public float Broad { get; init; }
    /// <summary>Arms and weapons must clear the breastplate over the shared anatomy.</summary>
    public bool Plated { get; init; }
    /// <summary>A board is strapped to the left forearm.</summary>
    public bool HasShield { get; init; }
    /// <summary>Half the size of the box that walls and ceilings stop, in metres.</summary>
    public Vector3 Bulk { get => field == default ? new Vector3(.30f, .92f, .30f) * Scale : field; init; }
    public float Health { get; init; } = 100;
    /// <summary>How much of the damage that its moves name it really does. A long duel needs a foe who does not end it in four blows. Half of it counts for the stance.</summary>
    public float Might { get; init; } = 1;
    public float Stamina { get; init; } = 100;
    /// <summary>How much balance it has. Blows and parries take it, rest gives it back, and at nothing the body breaks open.</summary>
    public float Stance { get; init; } = 60;
    /// <summary>Points of stamina and stance that come back in a second.</summary>
    public float StaminaBack { get; init; } = 38;
    /// <summary>The share of a blow that its armour lets through.</summary>
    public float Mail { get; init; } = 1;
    public float StanceBack { get; init; } = 9;
    /// <summary>For how many ticks a broken body stays open to a riposte.</summary>
    public int BrokenFor { get; init; } = 150;
    /// <summary>Above 1 it takes a harder blow to stagger it: 2 shrugs off light ones, 3 heavy ones too.</summary>
    public float Weight { get; init; } = 1;
    /// <summary>What the body is made of, for sound, sparks or blood, and for how a blade passes through it.</summary>
    public Stuff Skin { get; init; } = Stuff.Flesh;
    /// <summary>Its body does not stay. It burns to ash when it has died.</summary>
    public bool Undead { get; init; }
    public float Walk { get; init; } = 1.7f;
    public float Run { get; init; } = 4.1f;
    /// <summary>What it slows down to when nobody is near. Zero for one that does not.</summary>
    public float Stroll { get; init; }
    public float Sprint { get; init; } = 6.3f;
    /// <summary>From this speed on the body sprints: it leans forward, and a blow comes out of the run.</summary>
    public float Dashes => MathF.Max(Run + .4f, Sprint * .70f);
    /// <summary>How fast it gains and loses speed, in metres a second for every second.</summary>
    public (float Up, float Down) Thrust { get; init; } = (22, 26);
    /// <summary>Degrees a tick.</summary>
    public float Turning { get; init; } = 9;
    public int Flasks { get; init; }
    /// <summary>For how many ticks a new guard parries. Zero for a body that cannot.</summary>
    public int ParryFor { get; init; } = 9;
    /// <summary>The half angle in front of the body that a guard covers, in degrees.</summary>
    public float GuardArc { get; init; } = 80;
    public bool CanGuard { get; init; } = true;
    /// <summary>The left hand holds the end of the grip.</summary>
    public bool Paired { get; init; }
    /// <summary>Where along the weapon a paired left hand holds it, in metres from the right hand. A pole is held farther up.</summary>
    public float Span { get; init; } = -.155f;
    /// <summary>A blade that cuts with either side never has to turn over.</summary>
    public bool TwoEdged { get; init; } = true;
    public Edge Weapon { get; init; } = new(Rig.Sword, new(0, 0, .12f), new(0, 0, .92f), .03f);
    /// <summary>Visible ends of the weapon along Z from the grip, including the parts outside the cutting edge.</summary>
    public (float Butt, float Tip) WeaponEnds { get; init; }

    /// <summary>Ready to fight, at ease, at a sprint, and behind a guard.</summary>
    public Pose Stand { get; init; } = Stances.Stand;
    public Pose Calm { get; init; } = Stances.Calm;
    public Pose Dash { get; init; } = Stances.Dash;
    public Pose Guard { get; init; } = Stances.Guard;
    /// <summary>Where the feet stand in the fighting stance and at ease: left, forward and yaw in degrees.</summary>
    public (Vector3 Left, Vector3 Right) Feet { get; init; } = (new(.13f, .20f, 6), new(-.15f, -.22f, -42));
    public (Vector3 Left, Vector3 Right) CalmFeet { get; init; } = (new(.11f, .02f, 9), new(-.11f, -.03f, -12));
    /// <summary>How much of a load the body carries, from 0 to 1: standing it breathes deep and shifts from one leg to the other, and walking it takes long, slow steps that it sinks into.</summary>
    public float Heavy { get; init; }
    /// <summary>No guard and no stone throws his blade back. They only slow it down, and he finishes every blow.</summary>
    public bool Unstopped { get; init; }
    /// <summary>Half the width of the track the feet run on.</summary>
    public float Track { get; init; } = .085f;

    /// <summary>All moves by name. <see cref="Openers"/> says which one a button starts in which situation.</summary>
    public IReadOnlyDictionary<string, Move> Moves { get; init; } = new Dictionary<string, Move>();
    public IReadOnlyDictionary<(Act, When), string> Openers { get; init; } = new Dictionary<(Act, When), string>();

    /// <summary>Move the body yourself, for a crawl on a wall, sleep or a perch. Return true to skip walking, gravity and moves in this tick. Place the body with <see cref="Fighter.Carry"/>.</summary>
    public Func<Fighter, World, Intent, bool>? Drive { get; init; }
    /// <summary>Write or change the local transforms of the skeleton after the fighter posed it. It runs once a tick.</summary>
    public Shaper? Shape { get; init; }
    /// <summary>The bones of the model in their bind pose. Those after <see cref="Rig.Count"/>, such as a jaw or fingers, only <see cref="Shape"/> moves.</summary>
    public Bone[] Bind { get; init; } = Rig.Bind;
    public delegate void Shaper(Fighter self, World world, Span<Bone> local);

    /// <summary>Use the same proportions and grip for animation, traces, shadows and getting up.</summary>
    public void Solve(in Pose pose, Sole left, Sole right, Span<Bone> bones, Span<Vector3> last = default, Packed packed = default) =>
        Skeleton.Solve(pose, left, right, Paired, bones, Arms, Legs, last, packed, Span, Broad, Plated, WeaponEnds.Butt);

    // Kept outside the record, so that a copy with another stance draws its own films.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Kind, System.Collections.Concurrent.ConcurrentDictionary<Move, Film>> Films = [];
    /// <summary>A move as this body performs it.</summary>
    public Film Film(Move move)
    {
        var films = Films.GetValue(this, _ => new(ReferenceEqualityComparer.Instance));
        return films.GetOrAdd(move, static (m, kind) => new(m, kind, kind.Stand), this);
    }

    public Move? Open(Act act, When when)
    {
        if (!Openers.TryGetValue((act, when), out string? name) && !Openers.TryGetValue((act, When.Stand), out name)) return null;
        return Moves[name];
    }

    /// <summary>Index moves by their names.</summary>
    public static Dictionary<string, Move> Book(params Move[] moves) => moves.ToDictionary(m => m.Name);
}

/// <summary>Stances of a fighter with a sword in the right hand and a shield on the left arm.</summary>
internal static class Stances
{
    public static readonly Pose Base = new() { Blade = Pose.Edge(Vector3.UnitZ, -Vector3.UnitY), Board = Pose.Face(Vector3.UnitZ, Vector3.UnitY) };

    /// <summary>Shield toward the foe, sword held back at the hip with its point up.</summary>
    public static readonly Pose Stand = new Key(0)
    {
        Hips = new(-.015f, .915f, -.02f), Pelvis = new(-24, 4, 0), Chest = new(-30, 9, 1), Head = new(-3, 4, 0),
        Grip = new(-.36f, 1.06f, .20f), Tip = new(.18f, .62f, .76f), Edge = new(.1f, -.75f, .6f), Fist = new(.13f, 1.20f, .40f), Board = new(.22f, .06f, 1),
    }.On(Base);

    /// <summary>The shield covers the chest and the chin tucks behind it.</summary>
    public static readonly Pose Guard = new Key(0)
    {
        Hips = new(-.01f, .875f, -.03f), Pelvis = new(-28, 6, 0), Chest = new(-36, 15, 2), Head = new(-6, 8, 0),
        Grip = new(-.38f, 1.10f, .12f), Tip = new(.10f, .55f, .82f), Edge = new(.1f, -.8f, .55f), Fist = new(.045f, 1.33f, .43f), Board = new(.06f, .10f, 1),
    }.On(Base);

    /// <summary>Weapons down, walking somewhere.</summary>
    public static readonly Pose Calm = new Key(0)
    {
        Hips = new(0, .955f, 0), Pelvis = new(-4, 1, 0), Chest = new(-6, 4, 0), Head = new(0, 3, 0),
        Grip = new(-.31f, .80f, .10f), Tip = new(-.10f, -.52f, .85f), Edge = new(0, -.85f, -.5f), Fist = new(.27f, .98f, .24f), Board = new(.80f, .05f, .6f),
    }.On(Base);

    /// <summary>Leaning into a sprint, the blade trailing low.</summary>
    public static readonly Pose Dash = new Key(0)
    {
        Hips = new(0, .885f, .02f), Pelvis = new(-8, 14, 0), Chest = new(-12, 24, 0), Head = new(0, 4, 0),
        Grip = new(-.37f, .92f, -.10f), Tip = new(-.32f, -.22f, -.92f), Edge = new(0, -1, 0), Fist = new(.17f, 1.12f, .38f), Board = new(.50f, .15f, .9f),
    }.On(Base);
}
