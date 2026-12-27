using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>Where both feet stand from a tick on. They walk there in the ticks before it, one after the other or together.</summary>
/// <param name="Left">Left, forward and yaw in degrees, and how far the heel is raised in radians.</param>
/// <param name="Lift">How high a foot is carried on its way.</param>
internal readonly record struct Stance(float At, Vector4 Left, Vector4 Right, float Lift = .05f);

/// <summary>
/// Acting: what a body does in a cutscene beyond walking and fighting. It is drawn with the same keys as a move, but it holds
/// its last pose and places its own feet, so that someone can kneel, sit or wait for a hundred years.
/// </summary>
internal sealed class Gesture(string name, int length, params Key[] keys)
{
    private readonly Dictionary<Kind, Film> _films = new(ReferenceEqualityComparer.Instance);
    public string Name { get; } = name;
    public Move Move { get; } = new(name, length) { Keys = [.. keys, .. keys[^1].At < length ? (Key[])[keys[^1] with { At = length, Still = true }] : []] };
    public Stance[] Feet { get; init; } = [];
    /// <summary>Whether a blade that points down stands on the ground, however long it is.</summary>
    public bool Plants { get; init; }
    /// <summary>When a cloak like wings begins to open, and when it is wide.</summary>
    public (float From, float Wide)? Wings { get; init; }

    /// <summary>The pose at a tick of the gesture, laid over the body by a weight.</summary>
    public Acting At(Kind kind, float tick, float weight = 1)
    {
        if (!_films.TryGetValue(kind, out var film)) _films[kind] = film = new(Move, kind, kind.Calm);
        var pose = film.At(tick);
        if (Plants && Vector3.Transform(Vector3.UnitZ, pose.Blade) is { Y: < -.70f } tip)
        {
            // A long blade leans away from the hand, and over a short one the hand comes down.
            float sure = Turn.Smooth(-.70f, -.84f, tip.Y), length = kind.WeaponEnds.Tip > 0 ? kind.WeaponEnds.Tip : kind.Weapon.To.Z;
            // Pitch changes only the vertical and forward components. Preserve the blade's sideways lean as it lifts.
            float reach = length * Sqrt(tip.Y * tip.Y + tip.Z * tip.Z), high = pose.Grip.Y;
            if (high > reach) pose.Grip.Y -= (high - reach) * sure;
            else pose.Blade = Quaternion.CreateFromAxisAngle(Vector3.UnitX, (Atan2(tip.Z, -tip.Y) - Acos(high / reach)) * sure) * pose.Blade;
        }
        // Nobody stands like a statue: breath, and the slow unrest of the trunk.
        float s = tick / 60, breath = Sin(s * 1.7f); pose.Chest += new Vector3(.006f * Sin(s * .73f), -.013f * breath, .005f * Sin(s * .61f)); pose.Head += new Vector3(.012f * Sin(s * .47f), .008f * Sin(s * .9f + 1), 0); pose.Fist.Y += .005f * breath;
        float open = Wings is { } w ? Turn.Smooth(w.From, w.Wide, tick) * (1 + .03f * Sin(s * 2.3f)) : 0; if (Feet.Length == 0) return new(pose, weight) { Wings = open };
        int i = 0; while (i + 1 < Feet.Length && Feet[i + 1].At <= tick) i++;
        var (a, b) = (Feet[i], Feet[Math.Min(i + 1, Feet.Length - 1)]);
        Sole One(Vector4 from, Vector4 to, float lead)
        {
            float span = b.At - a.At, u = span <= 0 ? 1 : Math.Clamp((tick - a.At) / span * 1.6f - lead, 0, 1), t = Turn.Smooth(u), far = new Vector2(to.X - from.X, to.Y - from.Y).Length(); var v = Vector4.Lerp(from, to, t);
            return new(new(v.X, b.Lift * Sin(PI * u) * Min(1, far * 8), v.Y), v.Z * PI / 180, v.W);
        }
        return new(pose, weight, One(a.Left, b.Left, .6f), One(a.Right, b.Right, 0)) { Wings = open };
    }
}

/// <summary>Every gesture of the story. Write one like a move: see <see cref="Key"/>.</summary>
internal static class Gestures
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    // Where the knight's feet stand when nothing hurries him, so that a gesture takes them up without a slide.
    private static readonly Stance Easy = new(0, new(Weight.CalmFeet.Left, 0), new(Weight.CalmFeet.Right, 0));

    /// <summary>Straight as at the oath, with the brow level. For pictures so near that the ease of his stance would carry the letters away.</summary>
    public static readonly Gesture Upright = new("upright", 600, new Key(0) { Hips = V(0, .955f, 0), Pelvis = V(-4, 1, 0), Chest = V(-6, 4, 0), Head = V(0, 3, 0) });

    /// <summary>The head is bowed, and then it rises to what stands above the road.</summary>
    public static readonly Gesture LookUp = new("look-up", 150,
        new(0) { Hips = V(0, .955f, 0), Pelvis = V(-4, 1, 0), Head = V(4, 24, 2), Chest = V(-6, 9, 0) }, new(34) { Head = V(4, 25, 2), Chest = V(-6, 9, 0), Still = true }, new(78) { Head = V(-3, -13, -1), Chest = V(-5, -2, 0) }, new(96) { Head = V(-4, -15, -1), Chest = V(-5, -3, 0), Still = true });

    /// <summary>On watch: both feet planted, the sword upright in the snow before him, and the head sunk on the chest.</summary>
    public static readonly Gesture Watch = new("watch", 600,
        new Key(0) { Hips = V(0, .978f, .00f), Pelvis = V(0, 2, 0), Chest = V(-3, 12, 0), Head = V(2, 33, 3), Grip = V(-.05f, 1.02f, .42f), Tip = V(.02f, -1, .03f), Edge = V(.40f, 0, .92f), ElbowR = .75f, Fist = V(.30f, .93f, .16f), Board = V(.92f, .02f, .35f) })
    { Plants = true, Feet = [new(0, new(.17f, .03f, 16, 0), new(-.17f, .01f, -18, 0))] };

    /// <summary>He hears somebody. The head comes up first, long before the sword does.</summary>
    public static readonly Gesture Wake = new("wake", 210,
        new(0) { Hips = V(0, .978f, .00f), Pelvis = V(0, 2, 0), Chest = V(-3, 12, 0), Head = V(2, 33, 3), Grip = V(-.05f, 1.02f, .42f), Tip = V(.02f, -1, .03f), Edge = V(.40f, 0, .92f), ElbowR = .75f, Fist = V(.30f, .93f, .16f), Board = V(.92f, .02f, .35f) },
        new(62) { Chest = V(-3, 7, 0), Head = V(0, -2, -2), Still = true }, new(120) { Grip = V(-.05f, 1.02f, .42f), Tip = V(.02f, -1, .03f), Edge = V(.40f, 0, .92f), ElbowR = .75f, Chest = V(-4, 8, 0), Still = true },
        new(150) { Hips = V(0, .940f, 0), Pelvis = V(-8, 4, 0), Chest = V(-16, 5, 2), Grip = V(-.20f, 1.04f, .46f), Tip = V(.22f, -.46f, .86f), Edge = V(.2f, -.82f, -.55f), ElbowR = .6f },
        new(178) { Hips = V(-.01f, .925f, -.01f), Pelvis = V(-18, 4, 0), Chest = V(-27, 8, 1), Grip = V(-.38f, 1.12f, .26f), Tip = V(-.30f, .10f, .95f), Edge = V(.95f, .10f, .30f), Fist = V(.18f, 1.12f, .36f), Board = V(.35f, .05f, .95f) },
        new(206) { Hips = V(-.015f, .915f, -.02f), Pelvis = V(-24, 4, 0), Chest = V(-30, 9, 1), Head = V(-3, 4, 0), Grip = V(-.24f, 1.04f, .22f), Tip = V(.18f, .62f, .76f), Edge = V(.1f, -.75f, .6f), Fist = V(.13f, 1.20f, .40f), Board = V(.22f, .06f, 1), Still = true })
    { Plants = true, Feet = [new(0, new(.17f, .03f, 16, 0), new(-.17f, .01f, -18, 0)), new(140, new(.17f, .03f, 16, 0), new(-.17f, .01f, -18, 0)), new(190, new(.13f, .20f, 6, 0), new(-.15f, -.22f, -42, 0))] };

    /// <summary>Down on the right knee, the sword upright as a cross before him. This is how they swore, and how they rest.</summary>
    public static readonly Gesture Kneel = new("kneel", 120,
        new(0) { }, new(20) { Hips = V(.01f, .88f, .02f), Pelvis = V(-4, 9, 0), Chest = V(-8, 16, 0), Head = V(-2, 20, 0), Grip = V(-.31f, .78f, .24f), Fist = V(.36f, .91f, .08f), Board = V(1, 0, .1f), Tip = V(-.05f, -.38f, .92f), Edge = V(0, -.9f, -.4f) },
        new(38) { Hips = V(-.01f, .70f, -.03f), Grip = V(-.22f, .92f, .40f), Tip = V(.34f, -.54f, .78f), Edge = V(.45f, -.45f, .77f), ElbowR = .30f },
        new(56) { Hips = V(-.02f, .545f, -.07f), Pelvis = V(-6, 10, 0), Chest = V(-7, 17, 0), Head = V(-1, 18, 0), Grip = V(-.11f, .98f, .42f), Tip = V(.06f, -1, .08f), Edge = V(.72f, 0, .70f), ElbowR = -.20f, Fist = V(.21f, .84f, .30f), Board = V(.85f, .10f, .5f) },
        new(84) { Hips = V(-.02f, .505f, -.09f), Pelvis = V(-6, 8, 0), Chest = V(-6, 15, 0), Head = V(0, 31, 2), Grip = V(-.08f, .95f, .43f), Tip = V(0, -1, .04f), Edge = V(.72f, 0, .70f), ElbowR = -.20f, Fist = V(.19f, .69f, .40f), Board = V(.85f, .10f, .5f), Still = true })
    { Plants = true, Feet = [Easy, new(8, Easy.Left, Easy.Right), new(46, new(.12f, .33f, 6, 0), new(-.12f, -.42f, -8, 1.12f))] };

    /// <summary>And up again.</summary>
    public static readonly Gesture Rise = new("rise", 90,
        new(0) { Hips = V(-.02f, .505f, -.09f), Pelvis = V(-6, 8, 0), Chest = V(-6, 15, 0), Head = V(0, 31, 2), Grip = V(-.08f, .95f, .43f), Tip = V(0, -1, .04f), Edge = V(.72f, 0, .70f), ElbowR = -.20f, Fist = V(.19f, .69f, .40f), Board = V(.85f, .10f, .5f) },
        new(14) { Hips = V(.00f, .53f, .00f), Chest = V(-6, 24, 0), Head = V(0, 6, 0), Grip = V(-.08f, .95f, .43f), Tip = V(0, -1, .03f), Edge = V(.72f, 0, .70f), ElbowR = -.20f },
        new(44) { Hips = V(.01f, .86f, .06f), Pelvis = V(-5, 9, 0), Chest = V(-8, 13, 0), Head = V(0, 3, 0), Grip = V(-.29f, .82f, .32f), Tip = V(.38f, -.55f, .74f), Edge = V(.2f, -.7f, .5f), ElbowR = .3f },
        new(76) { Hips = V(-.008f, .974f, 0), Pelvis = V(-4, 0, 1), Chest = V(-5, 2, -.5f), Head = V(1, 4, 0), Grip = V(-.350f, .785f, .070f), Tip = V(-.05f, -.66f, .75f), Edge = V(0, -.75f, -.66f), ElbowR = -.24f, Fist = V(.315f, .905f, .17f), Board = V(.90f, .02f, .42f), BoardUp = V(0, .93f, -.36f), Still = true })
    { Plants = true, Feet = [new(0, new(.12f, .33f, 6, 0), new(-.12f, -.42f, -8, 1.12f)), new(24, new(.12f, .33f, 6, 0), new(-.12f, -.36f, -8, .7f)), Easy with { At = 72 }] };

    /// <summary>Enthroned: the sword lies across his knees, as with a lord who still sits in judgement.</summary>
    public static readonly Gesture Throned = new("throned", 600, new Key(0) { Hips = V(0, .565f, -.10f), Pelvis = V(0, -4, 0), Chest = V(0, 9, 0), Head = V(0, 21, 0), Grip = V(-.27f, .70f, .30f), Tip = V(.97f, .03f, .20f), Edge = V(-.20f, 0, .98f), Fist = V(.23f, .73f, .36f), Board = V(1, 0, .2f), ElbowR = .10f, ElbowL = .10f })
    { Feet = [new(0, new(.21f, .40f, 14, 0), new(-.21f, .37f, -14, 0))] };

    /// <summary>He looks up. He leans over the sword and takes it from his knees. He stands, and is very tall.</summary>
    public static readonly Gesture Ascend = new("ascend", 230,
        new(0) { Hips = V(0, .565f, -.10f), Pelvis = V(0, -4, 0), Chest = V(0, 9, 0), Head = V(0, 21, 0), Grip = V(-.27f, .70f, .30f), Tip = V(.97f, .03f, .20f), Edge = V(-.20f, 0, .98f), Fist = V(.23f, .73f, .36f), Board = V(1, 0, .2f), ElbowR = .10f, ElbowL = .10f },
        new(50) { Head = V(0, -5, 0), Chest = V(0, 8, 0), Hips = V(0, .565f, -.10f), Pelvis = V(0, -4, 0), Grip = V(-.27f, .70f, .30f), Tip = V(.97f, .03f, .20f), Edge = V(-.20f, 0, .98f), Still = true },
        new(96) { Hips = V(0, .600f, .06f), Pelvis = V(0, 16, 0), Chest = V(0, 32, 0), Head = V(0, -2, 0), Grip = V(-.34f, .74f, .46f), Tip = V(.72f, .05f, .69f), Edge = V(-.55f, -.60f, .58f), Fist = V(.23f, .72f, .40f) },
        new(150) { Hips = V(0, .86f, .13f), Pelvis = V(0, 10, 0), Chest = V(0, 18, 0), Head = V(0, 2, 0), Grip = V(-.40f, .82f, .42f), Tip = V(.12f, -.45f, .88f), Edge = V(0, -.88f, -.45f), Fist = V(.30f, .80f, .30f) },
        new(196) { Hips = V(0, .982f, .13f), Pelvis = V(0, -1, 0), Chest = V(0, -3, 0), Head = V(0, 7, 0), Grip = V(-.33f, .84f, .26f), Tip = V(-.10f, -.62f, .78f), Edge = V(0, -.78f, -.62f), Fist = V(.28f, .90f, .24f), ElbowL = .25f, Still = true })
    { Feet = [new(0, new(.21f, .40f, 14, 0), new(-.21f, .37f, -14, 0)), new(70, new(.21f, .40f, 14, 0), new(-.21f, .37f, -14, 0)), new(100, new(.17f, .18f, 14, 0), new(-.17f, .10f, -14, 0), .03f)] };

    /// <summary>He folds himself up, and then the whole bird of his shield stands there.</summary>
    public static readonly Gesture Unfold = new("unfold", 300,
        new Key(0) { Hips = V(0, .96f, 0), Grip = V(-.24f, .90f, .22f), Tip = V(-.10f, -.70f, .71f), Edge = V(.2f, .2f, .95f), ElbowR = .4f, Fist = V(.24f, .92f, .20f), Board = V(1, 0, .2f), Head = V(0, 10, 0) },
        new(36) { Hips = V(0, .90f, -.05f), Pelvis = V(-4, 13, 0), Chest = V(-5, 34, 0), Head = V(0, 30, 0), Grip = V(-.14f, .86f, .34f), Tip = V(.05f, -.66f, .75f), Edge = V(.3f, .1f, .95f), ElbowR = .5f, Fist = V(.24f, .88f, .39f) },
        new(50) { Hips = V(0, .895f, -.05f), Pelvis = V(-4, 14, 0), Chest = V(-5, 36, 0), Head = V(0, 32, 0), Grip = V(-.14f, .86f, .34f), Tip = V(.05f, -.66f, .75f), Edge = V(.3f, .1f, .95f), ElbowR = .5f, Fist = V(.24f, .88f, .39f), Still = true },
        new(76) { Hips = V(0, .985f, .04f), Pelvis = V(0, -5, 0), Chest = V(0, -17, 0), Head = V(0, -7, 0), Grip = V(-.64f, 1.30f, .06f), Tip = V(-.62f, -.74f, .22f), Edge = V(-.7f, .6f, 0), Fist = V(.64f, 1.32f, .06f), ElbowR = .5f, ElbowL = .5f },
        new(110) { Hips = V(0, .985f, .04f), Pelvis = V(0, -4, 0), Chest = V(0, -13, 0), Head = V(0, 9, 0), Grip = V(-.66f, 1.27f, .08f), Tip = V(-.60f, -.76f, .24f), Edge = V(-.7f, .6f, 0), Fist = V(.66f, 1.29f, .08f), ElbowR = .5f, ElbowL = .5f, Still = true })
    { Wings = (52, 78), Feet = [new(0, new(.15f, .04f, 14, 0), new(-.15f, .0f, -14, 0)), new(48, new(.15f, .04f, 14, 0), new(-.15f, .0f, -14, 0)), new(72, new(.23f, .10f, 18, 0), new(-.23f, -.04f, -18, 0))] };

    /// <summary>The blade before the face, as one greets a lord. Then over the head, and down.</summary>
    public static readonly Gesture Relieve = new("relieve", 330,
        new(0) { }, new(46) { Hips = V(0, .962f, 0), Pelvis = V(-6, 0, 0), Chest = V(-12, 0, 0), Head = V(-2, 9, 0), Grip = V(-.07f, 1.29f, .31f), Tip = V(.02f, 1, .04f), Edge = V(0, .04f, 1), Fist = V(.27f, .97f, .20f), ElbowR = .25f },
        new(104) { Hips = V(0, .962f, 0), Pelvis = V(-6, 0, 0), Chest = V(-12, 1, 0), Head = V(-2, 17, 0), Grip = V(-.07f, 1.27f, .31f), Tip = V(.02f, 1, .05f), Edge = V(0, .05f, 1), Fist = V(.27f, .97f, .20f), ElbowR = .25f, Still = true },
        new(140) { Hips = V(-.02f, .930f, -.05f), Pelvis = V(-26, -2, 0), Chest = V(-38, -9, 2), Head = V(-6, 12, 0), Grip = V(-.22f, 1.80f, -.02f), Tip = V(-.12f, .42f, -.90f), Fist = V(.20f, 1.22f, .34f), ElbowR = .7f },
        new(176) { Hips = V(-.02f, .935f, -.05f), Pelvis = V(-26, -2, 0), Chest = V(-39, -10, 2), Head = V(-6, 14, 0), Grip = V(-.21f, 1.83f, -.02f), Tip = V(-.10f, .50f, -.86f), Fist = V(.20f, 1.22f, .34f), ElbowR = .7f, Still = true },
        new(181) { Pelvis = V(-10, 6, 0), Chest = V(-14, 10, 0), Grip = V(-.18f, 1.60f, .42f), Tip = V(-.02f, .55f, .84f) },
        new(186) { Hips = V(.02f, .845f, .09f), Pelvis = V(6, 14, 0), Chest = V(10, 32, 0), Head = V(0, 22, 0), Grip = V(-.02f, .98f, .56f), Tip = V(.10f, -.50f, .86f), Fist = V(.30f, 1.00f, .10f) },
        new(210) { Hips = V(.02f, .855f, .07f), Chest = V(12, 34, 0), Head = V(2, 26, 0), Grip = V(-.02f, .92f, .50f), Tip = V(.12f, -.62f, .76f), Still = true },
        new(290) { Hips = V(0, .950f, .02f), Pelvis = V(-4, 4, 0), Chest = V(-5, 12, 0), Head = V(0, 26, 0), Grip = V(-.29f, .83f, .16f), Tip = V(-.06f, -.76f, .64f), Edge = V(0, -.6f, -.8f), Fist = V(.27f, .96f, .22f), Still = true })
    { Feet = [Easy, new(104, Easy.Left, Easy.Right), new(136, new(.13f, .12f, 6, 0), new(-.16f, -.20f, -38, 0)), new(176, new(.13f, .12f, 6, 0), new(-.16f, -.20f, -38, 0)), new(188, new(.13f, .34f, 6, 0), new(-.16f, -.20f, -38, .25f)), new(236, new(.13f, .34f, 6, 0), new(-.16f, -.20f, -38, .25f)), new(286, new(.12f, .14f, 11, 0), new(-.12f, .07f, -15, 0))] };

    public static readonly Gesture[] All = [Upright, LookUp, Watch, Wake, Kneel, Rise, Throned, Ascend, Unfold, Relieve];

    /// <summary>The gestures side by side: OATH_STAGE=sheet with OATH_MOVE=story/kneel.</summary>
    public static SheetRow? Row(string name) => All.FirstOrDefault(g => g.Name == name) is { } gesture ? new(gesture.Move.Length, (self, t) => self.Acting = gesture.At(self.Kind, t)) : null;
}

/// <summary>What <see cref="Sheet"/> needs to show something that is not a move: its length, and what to do with the body before each tick.</summary>
internal sealed record SheetRow(int Length, Action<Fighter, int> Play);
