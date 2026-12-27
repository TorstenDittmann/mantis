using System.Numerics;
using static Forms;
using static System.MathF;

enum Cut { Nape, Bun, Fold, High, Short, Crown, Bare }

/// <summary>What makes one face another: bone first, then flesh, then years, then skin. All the makers of this folder ask Who.Is.</summary>
sealed record Who
{
    /// <summary>The person that is being made now.</summary>
    public static Who Is = Oyuki;

    public string Name { get; init; } = "";
    /// <summary>Whether somebody is made in the painted way, see Bold.cs.</summary>
    public bool Painted { get; init; }
    public int Seed { get; init; } = 7;
    /// <summary>Bone: places in millimetres, how far around them it is felt, and where they move to. Both halves move alike.</summary>
    public (Vector3 At, float Round, Vector3 Move)[] Bone { get; init; } = [];
    /// <summary>How wide the nose is, how much its bridge stands out in millimetres, how thick its tip is, and how far the tip is lifted.</summary>
    public float NoseWide { get; init; } = 1; public float Bridge { get; init; } public float Tip { get; init; } = 1; public float Lift { get; init; }
    /// <summary>How far the eyes are open above and below, how much the roll of the lid hangs, and how much the outer corner is raised in millimetres.</summary>
    public float Open { get; init; } = 1; public float Under { get; init; } = 1; public float Hood { get; init; } = 1; public float Slant { get; init; }
    /// <summary>How full the two lips are.</summary>
    public float UpperLip { get; init; } = 1; public float LowerLip { get; init; } = 1;
    /// <summary>How wide the mouth is, and how far its corners are raised in millimetres.</summary>
    public float MouthWide { get; init; } = 1; public float Corner { get; init; }
    /// <summary>How far the lips stand open in millimetres, how much a sleepless night shows round the eyes and on the lips, and how far the two halves of the face differ in millimetres.</summary>
    public float Parted { get; init; } public float Tired { get; init; } public float Uneven { get; init; } = 1;
    /// <summary>No face is the same left and right: one corner of the mouth, one brow, the tip of the nose and the chin go their own way. The eyes stay where the balls are.</summary>
    public Vector3 Askew(Vector3 p)
    {
        var m = p * 1000; Vector3 to = default; int k = 0; float s = Seed % 2 == 0 ? 1 : -1; void Go(float x, float y, float z, float round, Vector3 v) => to += v * (.6f + .8f * (Seed * 31 % (7 + k++) / 6f)) * Exp(-Vector3.DistanceSquared(m, new(x, y, z)) / (round * round));
        float rest = Bony > 0 ? .45f : 1; /* a mouth at rest hangs on neither side */ Go(s * 22, -67, 2, 11, new(0, 1.1f * rest, 0)); Go(-s * 24, -66, 1, 10, new(0, -.5f * rest, .4f * rest)); Go(s * 30, 24, 4, 17, new(0, 1.5f, 0)); Go(0, -36, 14, 12, new(s * 1.1f, 0, 0)); Go(0, -100, 2, 30, new(-s * 1.6f, 0, 0)); Go(-s * 48, -50, -20, 20, new(-s * 1.4f, 0, .8f));
        float near = Min(Vector2.Distance(new(m.X, m.Y), new(30.5f, 0)), Vector2.Distance(new(m.X, m.Y), new(-30.5f, 0))); return to * Uneven * Smooth(15, 26, near) * Smooth(-135, -110, m.Y) / 1000;
    }
    /// <summary>How deep the folds of the flesh are, how deep the lines of the skin, and how strongly the cords of the neck show.</summary>
    public float Folds { get; init; } = 1; public float Lines { get; init; } = 1; public float Cords { get; init; } = 1;
    /// <summary>How thick the neck is, and how far the knot of the throat stands out in millimetres.</summary>
    public float Neck { get; init; } = 1; public float Throat { get; init; }
    public float Ears { get; init; } = 1;
    /// <summary>How clearly the bones draw their edges, or 0 for a face that nobody has gone over a second time, and how far temples and cheeks have fallen in.</summary>
    public float Bony { get; init; } public float Hollow { get; init; }
    /// <summary>Whether two teeth are gone, and how far one front tooth is turned, in radians.</summary>
    public bool Gaps { get; init; } public float Crooked { get; init; }
    /// <summary>The colour of the skin, how much blood is in cheeks and nose, how many spots the sun has made, how rough it is, and a shadow of beard.</summary>
    public Vector3 Tone { get; init; } = new(.540f, .345f, .235f); public Vector3 Blood { get; init; } = new(.500f, .205f, .135f); public float Flush { get; init; } = 1; public float Spots { get; init; } = 1; public float Rough { get; init; } = 1; public float Beard { get; init; }
    public Vector3 Lips { get; init; } = new(.385f, .168f, .135f);

    /// <summary>How the hair is worn: tied at the nape, wound into a knot at the back, folded forward over a shaved crown as men wear it, tied up high, or cut short.</summary>
    public Cut Hair { get; init; } = Cut.Nape;
    /// <summary>How far the hairline is moved up in millimetres, how many hairs there are, how much stands off, and how thick one is.</summary>
    public float Brow { get; init; } public int Hairs { get; init; } = 11000; public float Loose { get; init; } = 1; public float Thick { get; init; } = 1;
    /// <summary>Whether the front is cut and falls over the brow, as children wear it.</summary>
    public bool Fringe { get; init; }
    /// <summary>Whether the knot has slipped.</summary>
    public bool Undone { get; init; }
    /// <summary>How many hairs the brows have, and how strong they are.</summary>
    public int Brows { get; init; } = 420; public float BrowThick { get; init; } = 1;

    /// <summary>A measured place, moved to where this person has it.</summary>
    public Vector3 Moved(Vector3 p)
    {
        var to = p; foreach (var (at, round, move) in Bone) { var q = p with { X = Abs(p.X) }; float k = Exp(-Vector3.DistanceSquared(q, at) / (round * round)); to += move with { X = move.X * Smooth(0, 14, Abs(p.X)) * (p.X < 0 ? -1 : 1) } * k; } return to;
    }

    /// <summary>The first bride. She is the measure, so nothing is moved.</summary>
    public static Who Oyuki => new() { Gaps = true, Name = "oyuki", Corner = -1.2f, Folds = .72f, Lines = .62f, Spots = .14f, BrowThick = .6f, Bony = .62f, Hollow = .5f, NoseWide = .94f, Tip = .94f, MouthWide = .96f, UpperLip = 1.06f, Neck = .95f,
        Bone = [(new(0, 100, -85), 72, new(0, 11, 0)), (new(62, 82, -90), 26, new(-5, -5, 0)), (new(30, 23, 4), 17, new(0, 0, 3)), (new(0, 24, 6), 14, new(0, 0, 1.5f)), (new(32, -22, 0), 15, new(0, 0, 1.6f)), (new(48, -82, -50), 24, new(-3.5f, 1, 0)), (new(32, -98, -20), 20, new(-2, 1.5f, 0)), (new(0, -104, 4), 18, new(0, 1.5f, 0))] };

    /// <summary>The headman's daughter, 17. A round, open face that has not decided yet what it is, with her father's straight brow.</summary>
    public static Who Chiyo => new()
    {
        Name = "chiyo", Seed = 17, Hair = Cut.Crown, Undone = true, Brow = -3, Loose = 2.2f, Brows = 560, BrowThick = .34f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 8, 0)), (new(62, 82, -90), 26, new(-3, 0, 0)), // the skull
            (new(0, -104, 4), 26, new(0, 8.5f, -1.5f)), (new(30, -98, -22), 24, new(-3, 7, 0)), (new(48, -82, -50), 26, new(-2.5f, 5, 0)), // a short chin and a small jaw
            (new(42, -40, -8), 20, new(1, 1, 3)), (new(28, -50, 3), 14, new(0, 0, 2.6f)), (new(48, -60, -24), 20, new(1.5f, 1, 2)), (new(55, -20, -26), 18, new(-1, 0, 0)), // full cheeks over softer bones
            (new(0, 42, 6), 34, new(0, 0, 1.2f)), (new(44, 47, -14), 26, new(2.4f, 0, 3)), (new(58, 25, -36), 18, new(2, 0, 2)), (new(30, 24, 4), 14, new(0, 0, -1.8f)) // a round brow without ridges
        ],
        Bony = .3f, Hollow = -.35f, NoseWide = .82f, Bridge = 0, Tip = .80f, Lift = .4f, Open = 1.62f, Under = 1.06f, Hood = .55f, Slant = 1.1f, MouthWide = .85f, Corner = -.2f, UpperLip = 1.2f, LowerLip = 1.25f, Tired = .12f, Uneven = .7f, Folds = .08f, Lines = 0, Cords = .1f, Neck = .92f, Ears = .88f,
        Tone = new(.590f, .390f, .275f), Blood = new(.600f, .270f, .200f), Flush = .75f, Spots = .06f, Rough = .55f, Lips = new(.500f, .205f, .170f)
    };

    /// <summary>The headman, 51. A long, soft face that has eaten well, heavy lids from the account book, and the same straight brow as his daughter.</summary>
    public static Who Tadasuke => new()
    {
        Name = "tadasuke", Seed = 51, Hair = Cut.Fold, Hairs = 9000, Brow = 6, Loose = .3f, Brows = 760, BrowThick = 1.5f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 7, 0)), (new(62, 82, -90), 26, new(-1, -3, 0)), // the skull
            (new(0, -38, 14), 13, new(0, 1.0f, -.6f)), // the nose is his own
            (new(0, -104, 4), 30, new(0, -4, 1)), (new(32, -98, -20), 26, new(5.5f, -2, 2)), (new(48, -82, -50), 28, new(6.5f, -2, 1)), (new(45, -62, -26), 22, new(4.5f, 0, 2.5f)), // a long heavy jaw
            (new(0, 30, 7), 18, new(0, 0, 2.6f)), (new(26, 24, 4), 13, new(0, 0, 3.2f)), (new(50, 24, -14), 14, new(1.5f, 0, 2.4f)), (new(0, 62, -2), 28, new(0, 0, -1.4f)), // ridges over the eyes, a brow that runs back
            (new(19, -108, -45), 28, new(3, -4, 2)), (new(0, -109, -30), 28, new(0, -3, 1)) // flesh below the chin
        ],
        Bony = .9f, Hollow = .25f, NoseWide = .90f, Bridge = 2.6f, Tip = .90f, Lift = -.4f, Open = .74f, Under = 1.0f, Hood = 1.25f, Slant = -.6f, MouthWide = 1.05f, Corner = -.2f, UpperLip = .82f, LowerLip = .95f, Folds = .72f, Lines = .62f, Cords = .30f, Neck = 1.20f, Throat = 1.6f, Ears = 1.10f,
        Tone = new(.555f, .350f, .235f), Blood = new(.520f, .200f, .135f), Flush = 1.15f, Spots = .45f, Beard = .55f, Lips = new(.400f, .180f, .145f)
    };

    /// <summary>The smith, 60, with one good eye. Hard bones, a broken nose, skin that has looked into the fire for forty years.</summary>
    public static Who Genzo => new()
    {
        Gaps = true, Name = "genzo", Seed = 60, Hair = Cut.Fold, Hairs = 7000, Brow = 10, Loose = 2.2f, Brows = 820, BrowThick = 1.7f,
        Bone =
        [
            (new(0, -38, 16), 13, new(0, -3.0f, 1.2f)), // the nose is his own
            (new(0, -104, 4), 26, new(0, -2, 4.5f)), (new(32, -98, -20), 22, new(4.5f, -1, 4)), (new(48, -82, -50), 24, new(6, -2, 0)), (new(45, -52, -18), 16, new(-2.5f, 0, -3.5f)), // a square jaw below hollow cheeks
            (new(0, 30, 7), 16, new(0, 0, 4.2f)), (new(26, 24, 4), 13, new(0, -1.5f, 5.4f)), (new(50, 24, -14), 14, new(3, 0, 4)), (new(54, -20, -24), 16, new(4, 0, 2.5f)), (new(0, 66, -5), 26, new(0, 0, -4)), (new(60, 40, -50), 20, new(-3, 0, 0)),
            (new(0, 100, -85), 72, new(0, 11, 0)), (new(62, 82, -90), 26, new(-5, -5, 0)), (new(32, -22, 0), 15, new(0, 0, 1.6f))
        ],
        NoseWide = 1.22f, Bridge = 3.6f, Tip = 1.18f, Lift = -2.0f, Bony = 1.15f, Hollow = 1.1f, Open = .70f, Under = .82f, Hood = 1.5f, Slant = -.9f, MouthWide = 1.10f, Corner = -2.6f, Uneven = 1.8f, UpperLip = .66f, LowerLip = .85f, Folds = 1.25f, Lines = 1.15f, Cords = 1.2f, Neck = 1.30f, Throat = 2.6f, Ears = 1.16f,
        Tone = new(.430f, .245f, .150f), Blood = new(.420f, .150f, .095f), Flush = 1.5f, Spots = 1.25f, Rough = 1.35f, Beard = .95f, Lips = new(.330f, .150f, .115f)
    };

    /// <summary>She keeps the teahouse and hears everything, 44. Broad, quick, a mouth made for laughing.</summary>
    public static Who Otama => new()
    {
        Crooked = .34f, Name = "otama", Seed = 44, Hair = Cut.Crown, Loose = 1.2f, Brow = 2, Brows = 460, BrowThick = 1.1f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 7, 0)), (new(62, 82, -90), 26, new(1, -2, 0)), // the skull
            (new(0, -104, 4), 24, new(0, 2, 0)), (new(32, -98, -20), 24, new(4, 0, 2.5f)), (new(48, -82, -50), 26, new(5.5f, -2, 2)), (new(45, -48, -16), 20, new(5, -1, 4.5f)), (new(55, -20, -26), 18, new(3.5f, 1, 2)), // a wide face, round everywhere
            (new(0, 42, 6), 30, new(0, 0, 1.4f)), (new(19, -108, -45), 24, new(3, -4, 3)), (new(0, -109, -30), 20, new(0, -4, 2))
        ],
        Bony = .5f, Hollow = -.3f, NoseWide = 1.12f, Bridge = -.8f, Tip = 1.12f, Lift = .8f, Open = .95f, Under = .85f, Hood = .8f, Slant = .5f, MouthWide = 1.10f, Corner = 1.5f, Parted = .5f, Tired = .3f, UpperLip = 1.05f, LowerLip = 1.12f, Folds = .42f, Lines = .40f, Cords = .25f, Neck = 1.10f, Ears = 1,
        Tone = new(.580f, .372f, .255f), Blood = new(.560f, .205f, .145f), Flush = 1.5f, Spots = .35f, Rough = .8f, Lips = new(.460f, .175f, .140f)
    };

    /// <summary>The comb maker, 67, who was Oyuki's friend. She has shrunk, her mouth has fallen in, and her eyes have nearly closed from laughing and from small work.</summary>
    public static Who Suma => new()
    {
        Gaps = true, Name = "suma", Seed = 67, Hair = Cut.Bun, Hairs = 7000, Brow = 9, Loose = 1.8f, Thick = .85f, Brows = 200, BrowThick = .8f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 6, 0)), (new(62, 82, -90), 26, new(-4, -8, 0)), // the skull
            (new(0, -104, 6), 20, new(0, 5, 6)), (new(0, -84, 6), 12, new(0, 2, -1)), (new(0, -66, 9), 13, new(0, 1.5f, -4.5f)), (new(22, -66, 5), 12, new(0, 1, -3.5f)), // the chin comes up to a mouth without teeth
            (new(48, -82, -50), 24, new(-2, 4, 0)), (new(45, -52, -18), 16, new(-3.5f, 0, -4.5f)), (new(54, -18, -22), 15, new(3, 0, 3)), (new(57, 27, -36), 20, new(-3, 0, -1)), (new(0, 50, 2), 30, new(0, 0, 1.5f))
        ],
        Bony = .8f, Hollow = 1.25f, NoseWide = 1.06f, Bridge = -.4f, Tip = 1.10f, Lift = -2.4f, Open = .52f, Under = .70f, Hood = 1.6f, Slant = -1.4f, MouthWide = .92f, Corner = 1.6f, UpperLip = .55f, LowerLip = .62f, Folds = 1.45f, Lines = 1.6f, Cords = 1.35f, Neck = .92f, Ears = 1.14f,
        Tone = new(.500f, .312f, .205f), Blood = new(.470f, .190f, .125f), Flush = .9f, Spots = 1.6f, Rough = 1.1f, Lips = new(.340f, .165f, .130f)
    };

    /// <summary>One of the four bearers, 33. A strong young man who has not slept.</summary>
    public static Who Jinbei => new()
    {
        Name = "jinbei", Seed = 33, Hair = Cut.High, Brow = 4, Loose = 2.4f, Brows = 760, BrowThick = 1.5f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 6, 0)), (new(62, 82, -90), 26, new(-2, -5, 0)), // the skull
            (new(0, -38, 14), 15, new(0, 2.6f, -1.0f)), // the nose is his own
            (new(0, -104, 4), 24, new(0, -1, 2.5f)), (new(32, -98, -20), 22, new(5, 0, 2)), (new(48, -82, -50), 24, new(6, 0, 0)), (new(45, -52, -18), 16, new(-.8f, 0, -1.5f)), (new(26, 24, 4), 13, new(0, 0, 2.6f)), (new(50, 24, -14), 14, new(1.5f, 0, 2)), (new(55, -20, -26), 16, new(2.5f, 0, 1)), (new(0, 60, -2), 26, new(0, -3, 0))
        ],
        Bony = .95f, Hollow = .1f, NoseWide = 1.30f, Bridge = -1.8f, Tip = 1.24f, Lift = .6f, Open = .92f, Under = .95f, Hood = .8f, MouthWide = 1.04f, Corner = -.9f, Parted = .8f, Tired = .7f, UpperLip = 1.10f, LowerLip = 1.12f, Folds = .22f, Lines = .18f, Cords = .55f, Neck = 1.30f, Throat = 2.2f, Ears = 1.08f,
        Tone = new(.470f, .278f, .175f), Blood = new(.460f, .170f, .110f), Flush = 1.2f, Spots = .35f, Rough = 1.1f, Beard = .75f, Lips = new(.400f, .180f, .145f)
    };

    /// <summary>He follows the dog, 9. Large eyes, a small chin, ears that he has not grown into.</summary>
    public static Who Kichi => new()
    {
        Name = "kichi", Seed = 9, Hair = Cut.Short, Hairs = 10000, Brow = -4, Brows = 480, BrowThick = 1.0f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 9, 0)), (new(62, 82, -90), 26, new(2, 2, 0)), // the skull
            (new(0, -104, 4), 30, new(0, 14, -3)), (new(30, -98, -22), 26, new(-4, 13, 0)), (new(48, -82, -50), 28, new(-6, 9, 2)), (new(45, -52, -18), 20, new(2, 3, 4)), (new(55, -20, -26), 18, new(-3.5f, 0, -1)), // a child's face is all brow
            (new(0, 45, 6), 36, new(0, 0, 2.5f)), (new(44, 50, -14), 28, new(2, 0, 2)), (new(30, 24, 4), 14, new(0, 0, -2.4f)), (new(0, -30, 6), 12, new(0, 2, -1))
        ],
        NoseWide = .92f, Bridge = -1.0f, Tip = .88f, Lift = 2.0f, Open = 1.18f, Under = 1.06f, Hood = .75f, Slant = .4f, MouthWide = .84f, Corner = .8f, Parted = .6f, UpperLip = 1.12f, LowerLip = 1.08f, Bony = .25f, Hollow = -.4f, Folds = .03f, Lines = 0, Cords = 0, Neck = .82f, Ears = 1.10f,
        Tone = new(.540f, .335f, .222f), Blood = new(.580f, .220f, .155f), Flush = 1.5f, Spots = .12f, Rough = .35f, Lips = new(.500f, .210f, .170f)
    };

    /// <summary>He drives the ox, 48. Weather, salt fish and a neck like a post.</summary>
    public static Who Gonta => new()
    {
        Gaps = true, Name = "gonta", Seed = 48, Hair = Cut.Fold, Hairs = 8000, Brow = 4, Loose = 1.8f, Brows = 700, BrowThick = 1.4f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 5, 0)), (new(62, 82, -90), 26, new(2, -3, 0)), // the skull
            (new(0, -38, 14), 15, new(0, 3.5f, 1.2f)), // the nose is his own
            (new(0, -104, 4), 26, new(0, 1, 3)), (new(32, -98, -20), 26, new(9, 1, 4)), (new(48, -82, -50), 28, new(10, 0, 2)), (new(45, -52, -18), 22, new(6, -2, 5)), (new(55, -20, -26), 18, new(4.5f, 0, 3)), // as broad as it is long
            (new(0, 45, 6), 34, new(0, -4, 0)), (new(26, 24, 4), 13, new(0, -1, 3.4f)), (new(0, -109, -30), 24, new(0, -7, 4)), (new(19, -108, -45), 28, new(6, -7, 4)), (new(0, -12, 3), 12, new(0, 0, -1.5f))
        ],
        NoseWide = 1.46f, Bridge = -2.6f, Tip = 1.45f, Lift = 1.4f, Open = .72f, Under = .80f, Hood = 1.35f, Slant = .3f, MouthWide = 1.16f, Corner = .6f, UpperLip = .92f, LowerLip = 1.18f, Bony = .95f, Hollow = .1f, Folds = .68f, Lines = .75f, Cords = .5f, Neck = 1.38f, Throat = 1.4f, Ears = 1.05f, Uneven = 1.4f,
        Tone = new(.440f, .250f, .155f), Blood = new(.500f, .160f, .105f), Flush = 1.9f, Spots = .9f, Rough = 1.2f, Beard = .8f, Lips = new(.360f, .160f, .125f)
    };

    /// <summary>She dyes the cloth of the town, 56. Narrow, upright, and nobody owes her anything.</summary>
    public static Who Sada => new()
    {
        Name = "sada", Seed = 56, Hair = Cut.Bun, Hairs = 9000, Brow = 6, Loose = .7f, Brows = 300, BrowThick = .9f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 9, 0)), (new(62, 82, -90), 26, new(-6, -5, 0)), // the skull
            (new(0, -104, 4), 24, new(0, -6, 3)), (new(32, -98, -20), 22, new(-4, -3, 0)), (new(48, -82, -50), 26, new(-5, -1, 0)), (new(45, -52, -18), 18, new(-4.5f, 0, -4)), (new(55, -20, -26), 14, new(.5f, 2, 1.5f)), // long, thin, high in the cheekbones
            (new(57, 27, -36), 20, new(-3.5f, 0, -1)), (new(0, 30, 7), 14, new(0, 0, 1.6f))
        ],
        NoseWide = .88f, Bridge = 3.0f, Tip = .92f, Lift = -2.2f, Open = .82f, Under = .85f, Hood = 1.1f, Slant = 1.4f, MouthWide = .94f, Corner = -1.6f, UpperLip = .62f, LowerLip = .78f, Bony = .9f, Hollow = .8f, Folds = .85f, Lines = .95f, Cords = .95f, Neck = .94f, Ears = 1.05f,
        Tone = new(.520f, .335f, .235f), Blood = new(.440f, .185f, .130f), Flush = .5f, Spots = .8f, Rough = .8f, Lips = new(.360f, .165f, .135f)
    };

    /// <summary>A farmer's wife, 31. Sun on the nose, a gap in her sleep, and a soft chin.</summary>
    public static Who Wife => new()
    {
        Name = "wife", Seed = 31, Hair = Cut.Nape, Hairs = 11000, Brow = 1, Loose = 2.0f, Brows = 560, BrowThick = 1.2f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 8, 0)), (new(62, 82, -90), 26, new(-2, -3, 0)), // the skull
            (new(0, -104, 4), 26, new(0, 5, -4)), (new(32, -98, -20), 24, new(2, 4, -1)), (new(45, -48, -16), 20, new(3, -1, 3)), (new(55, -20, -26), 18, new(3, 0, 2.5f)), (new(0, 45, 6), 34, new(0, -2, 1)), (new(0, -57, 12), 16, new(0, 0, 2.2f)), (new(0, -109, -30), 22, new(0, -3, 0))
        ],
        NoseWide = 1.08f, Bridge = -1.4f, Tip = 1.04f, Lift = 1.4f, Open = .92f, Under = .95f, Hood = .95f, Slant = -.3f, MouthWide = 1.0f, Corner = .5f, Parted = .5f, Tired = .35f, UpperLip = 1.18f, LowerLip = 1.10f, Bony = .5f, Hollow = -.1f, Folds = .16f, Lines = .15f, Cords = .3f, Neck = 1.05f, Ears = .98f,
        Tone = new(.490f, .295f, .190f), Blood = new(.540f, .195f, .135f), Flush = 1.8f, Spots = .55f, Rough = .8f, Lips = new(.440f, .185f, .150f)
    };

    /// <summary>The miller Yohei, 38. A widower who talks too fast, long and hollow, with eyes that look past you to the pond.</summary>
    public static Who Miller => new()
    {
        Name = "miller", Seed = 38, Hair = Cut.High, Hairs = 8000, Brow = 9, Loose = 2.6f, Brows = 560, BrowThick = 1.25f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 13, 0)), (new(62, 82, -90), 26, new(-8, -4, 0)), // the skull
            (new(0, -38, 14), 15, new(0, 2.0f, -1.2f)), // the nose is his own
            (new(0, -104, 4), 24, new(0, -7, -1.5f)), (new(32, -98, -20), 24, new(-3.5f, -4, 0)), (new(48, -82, -50), 26, new(-4, 0, 0)), (new(45, -52, -18), 18, new(-5.5f, 0, -5.5f)), (new(54, -18, -23), 14, new(2.5f, 1, 2.5f)), // long and hollow below the cheekbones
            (new(26, 24, 4), 13, new(0, 1.5f, 1.6f)), (new(57, 27, -36), 20, new(-3.5f, 0, -1.5f)), (new(0, 58, 0), 30, new(0, 3, 1.6f))
        ],
        Bony = .95f, Hollow = 1.2f, NoseWide = 1.06f, Bridge = .6f, Tip = 1.0f, Lift = .2f, Open = 1.16f, Under = 1.0f, Hood = .75f, Slant = -1.2f, MouthWide = 1.02f, Corner = -1.4f, Parted = .9f, Tired = 1, Uneven = 1.5f, UpperLip = .80f, LowerLip = .95f, Folds = .55f, Lines = .50f, Cords = .95f, Neck = 1.02f, Throat = 3.2f, Ears = 1.14f,
        Tone = new(.560f, .372f, .262f), Blood = new(.500f, .205f, .150f), Flush = .7f, Spots = .25f, Rough = .95f, Beard = .85f, Lips = new(.400f, .185f, .150f)
    };

    /// <summary>His daughter Suzu, 8. Polite and stubborn: a broad brow, full cheeks, a mouth that is kept shut.</summary>
    public static Who Suzu => new()
    {
        Name = "suzu", Seed = 8, Hair = Cut.Short, Hairs = 11000, Brow = -4, Loose = 2.0f, Brows = 380, BrowThick = .9f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 9, 0)), (new(62, 82, -90), 26, new(1, 2, 0)), // the skull
            (new(0, -104, 4), 30, new(0, 15, -1)), (new(30, -98, -22), 26, new(-2, 13, 1)), (new(48, -82, -50), 28, new(-4, 9, 3)), (new(42, -48, -12), 22, new(4.5f, 1, 5)), (new(48, -64, -26), 18, new(3.5f, 2, 3)), (new(55, -20, -26), 18, new(-1, 0, 1)), // cheeks from ear to ear
            (new(0, 45, 6), 36, new(0, 0, 3.2f)), (new(44, 50, -14), 28, new(3.4f, 0, 3)), (new(30, 24, 4), 14, new(0, 0, -2.6f)), (new(0, -30, 6), 12, new(0, 3, -2))
        ],
        Bony = .2f, Hollow = -.6f, NoseWide = .90f, Bridge = -2.2f, Tip = .82f, Lift = 2.4f, Open = 1.5f, Under = 1.08f, Hood = .6f, Slant = 1.0f, MouthWide = .80f, Corner = -.6f, UpperLip = 1.10f, LowerLip = 1.0f, Folds = .02f, Lines = 0, Cords = 0, Neck = .80f, Ears = 1.0f, Uneven = 1.2f,
        Tone = new(.575f, .375f, .262f), Blood = new(.610f, .245f, .180f), Flush = 1.7f, Spots = .08f, Rough = .3f, Lips = new(.520f, .215f, .180f)
    };

    /// <summary>Isaku fishes through the ice of the winter country, 72. Long and dry, a hooked nose, and eyes that have been screwed up against the snow all his life.</summary>
    public static Who Isaku => new()
    {
        Gaps = true, Name = "isaku", Seed = 72, Hair = Cut.Fold, Hairs = 5200, Brow = 14, Loose = 2.0f, Thick = .85f, Brows = 1000, BrowThick = 2.1f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 12, 0)), (new(62, 82, -90), 26, new(-8, -6, 0)), // the skull
            (new(0, -38, 16), 13, new(0, -4.5f, 2.6f)), (new(0, -14, 8), 12, new(0, 0, 3.4f)), // a hooked nose
            (new(0, -104, 4), 24, new(0, -7, 5)), (new(32, -98, -20), 22, new(-1, -3, 1)), (new(48, -82, -50), 26, new(-3, 0, 0)), (new(45, -52, -18), 17, new(-5, 0, -7)), (new(54, -18, -22), 14, new(4, 1, 4.5f)), // cheeks that have sunk in below the bone
            (new(0, 30, 7), 16, new(0, 0, 3)), (new(26, 24, 4), 13, new(0, -2.5f, 5)), (new(57, 27, -36), 18, new(-4.5f, 0, -2)), (new(0, 62, -3), 28, new(0, 2, -3))
        ],
        NoseWide = 1.02f, Bridge = 4.6f, Tip = 1.08f, Lift = -4.2f, Open = .54f, Under = .72f, Hood = 1.6f, Slant = -1.2f, MouthWide = 1.02f, Corner = -1.0f, Uneven = 1.5f, UpperLip = .50f, LowerLip = .70f, Bony = 1.1f, Hollow = 1.35f, Folds = 1.45f, Lines = 1.65f, Cords = 1.6f, Neck = 1.0f, Throat = 3.4f, Ears = 1.22f,
        Tone = new(.400f, .225f, .135f), Blood = new(.470f, .150f, .100f), Flush = 1.9f, Spots = 1.7f, Rough = 1.4f, Beard = 1.0f, Lips = new(.330f, .150f, .120f)
    };

    /// <summary>Tokuji sits at the next hole in the ice, 66, and tells him what he caught when he was young. Round, red from the wind, with a mouth that laughs without teeth.</summary>
    public static Who Tokuji => new()
    {
        Gaps = true, Name = "tokuji", Seed = 65, Hair = Cut.Fold, Hairs = 5600, Brow = 12, Loose = 2.6f, Thick = .9f, Brows = 620, BrowThick = 1.6f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 6, 0)), (new(62, 82, -90), 26, new(1, -4, 0)), // the skull
            (new(0, -38, 14), 15, new(0, 2.6f, 2.0f)), // a small round nose
            (new(0, -104, 4), 24, new(0, 6, 5)), (new(0, -66, 9), 13, new(0, 1.2f, -3.6f)), (new(22, -66, 5), 12, new(0, 1, -2.4f)), (new(32, -98, -20), 26, new(6, 4, 3)), (new(48, -82, -50), 28, new(7.5f, 2, 2)), // the chin comes up to the mouth
            (new(44, -40, -12), 19, new(5.5f, 3, 7)), (new(55, -20, -26), 18, new(5, 1, 3.5f)), (new(19, -108, -45), 26, new(5, -5, 4)), (new(0, -109, -30), 22, new(0, -6, 3)), (new(26, 24, 4), 13, new(0, 1.5f, 1.5f)), (new(0, 50, 4), 32, new(0, 0, 2))
        ],
        NoseWide = 1.38f, Bridge = -2.2f, Tip = 1.42f, Lift = 1.6f, Open = .56f, Under = .60f, Hood = 1.2f, Slant = -1.5f, MouthWide = 1.12f, Corner = 2.6f, Parted = .7f, Uneven = 1.3f, UpperLip = .55f, LowerLip = .85f, Bony = .7f, Hollow = -.1f, Folds = 1.15f, Lines = 1.35f, Cords = .6f, Neck = 1.22f, Throat = .8f, Ears = 1.18f,
        Tone = new(.450f, .258f, .165f), Blood = new(.560f, .165f, .115f), Flush = 2.3f, Spots = 1.2f, Rough = 1.2f, Beard = .8f, Lips = new(.390f, .165f, .135f)
    };

    /// <summary>Koyuki, 7, comes with the soup for her grandfather. Cheeks like apples from the frost, small eyes set wide apart, and she breathes through her mouth.</summary>
    public static Who Koyuki => new()
    {
        Gaps = true, Name = "koyuki", Seed = 6, Hair = Cut.Short, Hairs = 11000, Brow = 1, Loose = 1.7f, Brows = 340, BrowThick = .8f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 8, 0)), (new(62, 82, -90), 26, new(3, 2, 0)), // the skull
            (new(0, -104, 4), 30, new(0, 16, -2)), (new(30, -98, -22), 26, new(-1, 14, 1)), (new(48, -82, -50), 28, new(-3, 10, 3)), (new(43, -44, -12), 21, new(5.5f, 2, 6.5f)), (new(55, -20, -26), 18, new(1.5f, 0, 2.5f)), // apples
            (new(0, 45, 6), 36, new(0, 0, 3)), (new(44, 50, -14), 28, new(3, 0, 3)), (new(30, 24, 4), 14, new(0, 0, -2.6f)), (new(0, -34, 8), 12, new(0, 1.6f, -1.6f)), (new(0, -8, 4), 12, new(0, 0, -1.6f))
        ],
        NoseWide = 1.0f, Bridge = -3.0f, Tip = .96f, Lift = -.4f, Open = 1.10f, Under = 1.0f, Hood = 1.0f, Slant = 1.4f, MouthWide = .84f, Corner = .7f, Parted = .4f, UpperLip = 1.15f, LowerLip = 1.08f, Bony = .2f, Hollow = -.7f, Folds = .02f, Lines = 0, Cords = 0, Neck = .80f, Ears = 1.04f, Uneven = .7f,
        Tone = new(.590f, .385f, .275f), Blood = new(.640f, .200f, .150f), Flush = 2.2f, Spots = .1f, Rough = .4f, Lips = new(.540f, .200f, .165f)
    };

    /// <summary>Kuzuha walks ahead of you through the snow, about forty. Kind, narrow, and everything in her face runs a little to a point.</summary>
    public static Who Kuzuha => new()
    {
        Name = "kuzuha", Seed = 40, Hair = Cut.Nape, Hairs = 11000, Brow = -1, Loose = .8f, Brows = 300, BrowThick = .7f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 11, 0)), (new(62, 82, -90), 26, new(-7, -4, 0)), // the skull
            (new(0, -104, 4), 24, new(0, 6, 2)), (new(32, -98, -20), 24, new(-5.5f, 6, -1)), (new(48, -82, -50), 26, new(-6, 2, 0)), (new(45, -52, -18), 18, new(-3.5f, 0, -1.5f)), // a chin that comes to a point
            (new(55, -20, -26), 15, new(1.5f, 2.5f, 2.5f)), (new(57, 27, -36), 20, new(-2, 0, 0)), (new(0, 45, 6), 32, new(0, 1.5f, 1.2f)), (new(0, -8, 5), 12, new(0, 0, 1.6f))
        ],
        NoseWide = .78f, Bridge = 1.8f, Tip = .74f, Lift = -.2f, Open = .92f, Under = .92f, Hood = .85f, Slant = 2.8f, MouthWide = 1.0f, Corner = 1.5f, Uneven = .35f, UpperLip = .80f, LowerLip = .92f, Bony = .7f, Hollow = .45f, Folds = .26f, Lines = .24f, Cords = .5f, Neck = .88f, Ears = .92f,
        Tone = new(.620f, .445f, .340f), Blood = new(.580f, .260f, .205f), Flush = .8f, Spots = .03f, Rough = .45f, Lips = new(.470f, .200f, .175f)
    };

    /// <summary>Yasu heats the bath of Yunomori, 34. A good face with nothing left behind it: a soft mouth, eyes that are always a little red from the smoke, and he is always about to say sorry.</summary>
    public static Who Yasu => new()
    {
        Name = "yasu", Seed = 34, Hair = Cut.High, Hairs = 9500, Brow = 3, Loose = 1.1f, Brows = 600, BrowThick = 1.2f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 9, 0)), (new(62, 82, -90), 26, new(-4, -4, 0)), // the skull
            (new(0, -38, 14), 14, new(0, -1.2f, .6f)), (new(0, -10, 6), 12, new(0, 0, 1.4f)), // a straight nose
            (new(0, -104, 4), 24, new(0, -2.5f, .5f)), (new(32, -98, -20), 24, new(1.5f, -1, 0)), (new(48, -82, -50), 26, new(2.5f, -1, 0)), (new(45, -52, -18), 18, new(-3.5f, 0, -3)), (new(54, -18, -22), 14, new(1.5f, -1, 1.5f)), // thin below the cheekbones
            (new(26, 24, 4), 13, new(0, 1.0f, 1.8f)), (new(0, 56, 0), 30, new(0, 2, .5f)), (new(57, 27, -36), 18, new(-1.5f, 0, 0))
        ],
        NoseWide = 1.02f, Bridge = 1.4f, Tip = 1.0f, Lift = -.8f, Open = .84f, Under = 1.0f, Hood = 1.05f, Slant = -1.9f, MouthWide = .98f, Corner = -.6f, Parted = .5f, Tired = 1, Uneven = 1.1f, UpperLip = .98f, LowerLip = 1.12f, Bony = .75f, Hollow = .45f, Folds = .34f, Lines = .28f, Cords = .6f, Neck = 1.10f, Throat = 2.6f, Ears = 1.05f,
        Tone = new(.505f, .305f, .200f), Blood = new(.560f, .170f, .115f), Flush = 1.9f, Spots = .3f, Rough = 1.0f, Beard = .8f, Lips = new(.420f, .180f, .145f)
    };

    /// <summary>Shino keeps the bath and with it the village, 58. She was beautiful and still counts on it: a high brow, a long upper lip, lids that come down over what she thinks.</summary>
    public static Who Shino => new()
    {
        Name = "shino", Seed = 58, Hair = Cut.Crown, Hairs = 10500, Brow = 3, Loose = .5f, Brows = 260, BrowThick = .75f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 13, 0)), (new(62, 82, -90), 26, new(-5, -3, 0)), // the skull
            (new(0, -38, 14), 13, new(0, -1.5f, .5f)), (new(0, -52, 11), 12, new(0, -2.0f, .6f)), // a long upper lip
            (new(0, -104, 4), 24, new(0, -1, 1.5f)), (new(32, -98, -20), 24, new(1, -2.5f, 0)), (new(48, -82, -50), 26, new(2, -3.5f, 0)), (new(40, -84, -14), 16, new(1.8f, -3.5f, 1.2f)), // the jaw has become heavy
            (new(55, -20, -26), 15, new(3, 2, 3)), (new(45, -48, -16), 18, new(-1, -1, -1.5f)), (new(0, 50, 4), 32, new(0, 2, 1.5f)), (new(0, -109, -30), 22, new(0, -5, 1))
        ],
        NoseWide = .90f, Bridge = 2.4f, Tip = .90f, Lift = -1.6f, Open = .70f, Under = .88f, Hood = 1.5f, Slant = 1.8f, MouthWide = 1.02f, Corner = -.9f, UpperLip = .60f, LowerLip = .86f, Uneven = .8f, Bony = .75f, Hollow = .45f, Folds = .74f, Lines = .72f, Cords = .75f, Neck = .98f, Ears = 1.04f,
        Tone = new(.575f, .392f, .288f), Blood = new(.520f, .215f, .160f), Flush = .55f, Spots = .5f, Rough = .6f, Lips = new(.470f, .150f, .125f)
    };

    /// <summary>Kanbei fells the cedars above the pass, 47, and sits in the water like one of them. A great flat face, a jaw like an anvil and small eyes.</summary>
    public static Who Kanbei => new()
    {
        Gaps = true, Name = "kanbei", Seed = 47, Hair = Cut.High, Hairs = 8500, Brow = 6, Loose = 2.2f, Brows = 980, BrowThick = 1.9f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 3, 0)), (new(62, 82, -90), 26, new(3, -6, 0)), // the skull
            (new(0, -38, 14), 15, new(0, 1.5f, 2.2f)), (new(0, -12, 6), 12, new(0, 0, -1.0f)),
            (new(0, -104, 4), 28, new(0, -5, 4)), (new(32, -98, -20), 26, new(10, -3, 4)), (new(48, -82, -50), 28, new(11, -3, 1)), (new(45, -52, -18), 20, new(3, 0, 1.5f)), (new(55, -20, -26), 17, new(5.5f, 0, 2.5f)),
            (new(26, 24, 4), 13, new(0, -2, 5.0f)), (new(0, 30, 7), 16, new(0, 0, 3.4f)), (new(0, 60, -2), 28, new(0, -3, -2)), (new(19, -108, -45), 26, new(5, -4, 3))
        ],
        NoseWide = 1.36f, Bridge = -.6f, Tip = 1.34f, Lift = -.8f, Open = .62f, Under = .78f, Hood = 1.3f, Slant = -.3f, MouthWide = 1.14f, Corner = -1.4f, Uneven = 1.6f, UpperLip = .80f, LowerLip = 1.05f, Bony = 1.1f, Hollow = .15f, Folds = .62f, Lines = .55f, Cords = .6f, Neck = 1.45f, Throat = 1.8f, Ears = 1.08f,
        Tone = new(.450f, .262f, .165f), Blood = new(.520f, .160f, .105f), Flush = 1.9f, Spots = .7f, Rough = 1.3f, Beard = 1.1f, Lips = new(.370f, .165f, .130f)
    };

    /// <summary>Dokai walks from shrine to shrine, 61, and has been waiting for the pass to open since the first snow. A shorn head, long ears, and eyes that he keeps shut.</summary>
    public static Who Dokai => new()
    {
        Name = "dokai", Seed = 61, Hair = Cut.Bare, Hairs = 5200, Brow = 8, Loose = 0, Thick = .7f, Brows = 520, BrowThick = 1.4f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 8, 0)), (new(62, 82, -90), 26, new(-4, -2, 0)), // the skull
            (new(0, -38, 14), 14, new(0, -2.4f, 1.0f)),
            (new(0, -104, 4), 24, new(0, -3, 2)), (new(32, -98, -20), 22, new(-2, -2, 0)), (new(48, -82, -50), 26, new(-1.5f, 0, 0)), (new(45, -52, -18), 18, new(-4.5f, 0, -5)), (new(54, -18, -22), 14, new(3, 1, 3.5f)),
            (new(0, 52, 3), 34, new(0, 3, 3.0f)), (new(26, 24, 4), 13, new(0, 0, 3.2f)), (new(57, 27, -36), 20, new(-3, 0, -1)), (new(0, 95, -70), 40, new(0, 4, 0))
        ],
        NoseWide = 1.04f, Bridge = 2.2f, Tip = 1.05f, Lift = -2.4f, Open = .60f, Under = .80f, Hood = 1.35f, Slant = -.8f, MouthWide = 1.0f, Corner = .4f, Uneven = 1.0f, UpperLip = .66f, LowerLip = .82f, Bony = 1f, Hollow = .9f, Folds = .95f, Lines = 1.05f, Cords = 1.2f, Neck = .98f, Throat = 3.0f, Ears = 1.30f,
        Tone = new(.475f, .290f, .188f), Blood = new(.500f, .175f, .120f), Flush = 1.4f, Spots = .9f, Rough = .9f, Beard = .7f, Lips = new(.380f, .170f, .135f)
    };

    /// <summary>Toyo, 76, has bathed here every evening since she could walk. Small, round, all folds, and she smiles into the steam.</summary>
    public static Who Toyo => new()
    {
        Gaps = true, Name = "toyo", Seed = 76, Hair = Cut.Bun, Hairs = 6000, Brow = 10, Loose = 1.4f, Thick = .8f, Brows = 160, BrowThick = .7f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 4, 0)), (new(62, 82, -90), 26, new(-2, -7, 0)), // the skull
            (new(0, -104, 6), 20, new(0, 7, 5)), (new(0, -66, 9), 13, new(0, 1.8f, -5.0f)), (new(22, -66, 5), 12, new(0, 1.4f, -4)), (new(48, -82, -50), 26, new(3.5f, 3, 1)), (new(45, -52, -18), 18, new(3.5f, 0, 1.5f)), // round, and no teeth
            (new(54, -18, -22), 16, new(4, 1.5f, 4)), (new(0, -38, 14), 15, new(0, 2.2f, 1.0f)), (new(0, 50, 2), 32, new(0, -2, 1.5f)), (new(0, -109, -30), 22, new(0, -4, 2))
        ],
        NoseWide = 1.20f, Bridge = -1.8f, Tip = 1.22f, Lift = .8f, Open = .44f, Under = .62f, Hood = 1.6f, Slant = -1.8f, MouthWide = .96f, Corner = 2.4f, UpperLip = .50f, LowerLip = .58f, Bony = .55f, Hollow = .7f, Folds = 1.55f, Lines = 1.8f, Cords = 1.1f, Neck = .98f, Ears = 1.18f,
        Tone = new(.520f, .328f, .222f), Blood = new(.560f, .185f, .130f), Flush = 1.9f, Spots = 1.7f, Rough = 1.0f, Lips = new(.370f, .165f, .130f)
    };

    /// <summary>The guest who asks for cold water. Nothing in her face is wrong, and nothing in it moves: long, even, with a mouth as small as a painted one, and she has been thirty for a very long time.</summary>
    public static Who Yuki => new()
    {
        Name = "yuki", Seed = 30, Hair = Cut.Nape, Hairs = 12000, Brow = -2, Loose = 1.6f, Brows = 320, BrowThick = .8f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 13, 0)), (new(62, 82, -90), 26, new(-6, -2, 0)), // the skull
            (new(0, -104, 4), 24, new(0, 5, 0)), (new(32, -98, -20), 24, new(-6.5f, 5, -1)), (new(48, -82, -50), 26, new(-7, 4, 0)), (new(45, -48, -16), 19, new(-.5f, 0, 2.0f)), (new(0, -38, 14), 15, new(0, 2.6f, -.8f)), (new(0, -70, 8), 15, new(0, 2.5f, 1)), // an even oval
            (new(55, -20, -26), 15, new(1, 2.5f, 1.8f)), (new(0, 45, 6), 34, new(0, 1.5f, 1.0f)), (new(57, 27, -36), 20, new(-2, 0, 0)), (new(30, 24, 4), 14, new(0, .5f, -1.2f)), (new(0, -8, 5), 12, new(0, 0, 1.2f))
        ],
        NoseWide = .74f, Bridge = 2.0f, Tip = .72f, Lift = -.6f, Open = .90f, Under = .96f, Hood = .8f, Slant = 1.9f, MouthWide = .72f, Corner = .9f, Uneven = .1f, UpperLip = .95f, LowerLip = 1.0f, Bony = .4f, Hollow = .1f, Folds = .04f, Lines = 0, Cords = .3f, Neck = .84f, Ears = .88f, Tired = .25f,
        Tone = new(.700f, .640f, .640f), Blood = new(.600f, .500f, .540f), Flush = .25f, Spots = 0, Rough = .35f, Lips = new(.430f, .235f, .285f)
    };

    /// <summary>Genpachi mends nets on the rain coast, 70. He has decided to be deaf. Lean and brown from salt, white stubble, a nose that was once broken by a boom, and eyes that are quicker than the rest of his face.</summary>
    public static Who Genpachi => new()
    {
        Gaps = true, Crooked = .2f, Name = "genpachi", Seed = 70, Hair = Cut.High, Hairs = 6000, Brow = 12, Loose = 2.8f, Thick = .85f, Brows = 900, BrowThick = 2.0f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 7, 0)), (new(62, 82, -90), 26, new(-6, -6, 0)), // the skull
            (new(0, -38, 14), 14, new(1.6f, .8f, 1.6f)), (new(0, -14, 8), 11, new(1.8f, 0, 2.6f)), // a nose with a bend in it
            (new(0, -104, 4), 24, new(0, 1, 5.5f)), (new(32, -98, -20), 22, new(3.5f, 1, 2)), (new(48, -82, -50), 26, new(2.5f, 0, 0)), (new(45, -52, -18), 17, new(-5.5f, 0, -6.5f)), (new(54, -18, -22), 14, new(5, 0, 4)), // cheekbones over nothing
            (new(0, -66, 9), 12, new(0, .8f, -2.2f)), (new(26, 24, 4), 13, new(0, -1.5f, 4.6f)), (new(0, 30, 7), 16, new(0, 0, 3.2f)), (new(57, 27, -36), 18, new(-3, 0, -1.5f)), (new(0, 58, -1), 28, new(0, -1, -1))
        ],
        NoseWide = 1.14f, Bridge = 2.0f, Tip = 1.12f, Lift = -1.8f, Open = .78f, Under = .84f, Hood = 1.2f, Slant = -.6f, MouthWide = 1.06f, Corner = .9f, Uneven = 1.9f, UpperLip = .55f, LowerLip = .78f, Bony = 1.15f, Hollow = 1.3f, Folds = 1.35f, Lines = 1.7f, Cords = 1.6f, Neck = 1.02f, Throat = 3.0f, Ears = 1.26f,
        Tone = new(.365f, .200f, .118f), Blood = new(.420f, .140f, .090f), Flush = 1.2f, Spots = 1.9f, Rough = 1.4f, Beard = .8f, Lips = new(.310f, .145f, .115f)
    };

    /// <summary>Isa decides on the rain coast when the boats go out, 57. Broad, square and brown, a mouth that has given orders into the wind, and she does not blink when she lies.</summary>
    public static Who Isa => new()
    {
        Name = "isa", Seed = 57, Hair = Cut.Nape, Hairs = 9500, Brow = 5, Loose = 2.6f, Brows = 560, BrowThick = 1.35f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 4, 0)), (new(62, 82, -90), 26, new(1, -5, 0)), // the skull
            (new(0, -38, 14), 14, new(0, -.8f, 1.6f)), (new(0, -14, 8), 12, new(0, 0, 1.8f)), // a strong straight nose
            (new(0, -104, 4), 26, new(0, -1.5f, 2.5f)), (new(32, -98, -20), 24, new(5.5f, 0, 2)), (new(48, -82, -50), 26, new(6, -1, 0)), (new(45, -50, -16), 18, new(1, -1, -.5f)), (new(55, -20, -26), 17, new(5, 1, 4.5f)), // square, with high broad cheekbones
            (new(26, 24, 4), 13, new(0, -.5f, 2.4f)), (new(0, 50, 4), 32, new(0, 0, .5f)), (new(0, -109, -30), 22, new(0, -2, 1)), (new(22, -66, 5), 12, new(0, -.6f, 0))
        ],
        NoseWide = 1.10f, Bridge = 1.2f, Tip = 1.06f, Lift = -1.0f, Open = .74f, Under = .84f, Hood = 1.25f, Slant = .4f, MouthWide = 1.08f, Corner = -1.5f, Uneven = 1.2f, UpperLip = .66f, LowerLip = .84f, Bony = 1f, Hollow = .35f, Folds = .82f, Lines = 1.0f, Cords = 1.0f, Neck = 1.10f, Ears = 1.08f,
        Tone = new(.420f, .238f, .145f), Blood = new(.480f, .155f, .100f), Flush = 1.5f, Spots = 1.4f, Rough = 1.15f, Lips = new(.360f, .160f, .125f)
    };

    /// <summary>Nami carves ladles, 11. Thin and brown, wide awake, with a fringe that she cuts herself. She waits for somebody, and it has made her older than she is.</summary>
    public static Who Nami => new()
    {
        Name = "nami", Seed = 11, Hair = Cut.Nape, Hairs = 11500, Fringe = true, Brow = -3, Loose = 1.4f, Brows = 330, BrowThick = .8f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 8, 0)), (new(62, 82, -90), 26, new(-3, 0, 0)), // the skull
            (new(0, -104, 4), 29, new(0, 17, -2.5f)), (new(30, -98, -22), 26, new(-3, 15, 0)), (new(48, -82, -50), 28, new(-5, 11, 2)), (new(43, -48, -14), 21, new(4, 2.5f, 5)), (new(55, -20, -26), 17, new(1, 0, 1.5f)), // a small pointed chin below broad cheekbones
            (new(0, 45, 6), 36, new(0, 1, 3.6f)), (new(44, 50, -14), 28, new(2, 0, 2.5f)), (new(30, 24, 4), 14, new(0, .8f, -2.2f)), (new(0, -36, 10), 13, new(0, 1.6f, .4f)), (new(0, -8, 4), 12, new(0, 0, -.6f))
        ],
        NoseWide = .88f, Bridge = -2.2f, Tip = .90f, Lift = .2f, Open = 1.28f, Under = 1.16f, Hood = .7f, Slant = .8f, MouthWide = .80f, Corner = .7f, Parted = .3f, UpperLip = 1.16f, LowerLip = 1.08f, Bony = .35f, Hollow = .1f, Folds = .01f, Lines = 0, Cords = 0, Neck = .75f, Ears = 1.12f, Uneven = .7f,
        Tone = new(.470f, .280f, .178f), Blood = new(.540f, .190f, .130f), Flush = 1.0f, Spots = .45f, Rough = .4f, Lips = new(.470f, .195f, .160f)
    };

    /// <summary>Haru beats the drum when the rain stops, 29. Round and strong, a mouth made for shouting, and she looks past everybody at the water.</summary>
    public static Who Haru => new()
    {
        Name = "haru", Seed = 29, Hair = Cut.Bun, Hairs = 11500, Brow = 0, Loose = 2.4f, Brows = 620, BrowThick = 1.3f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 6, 0)), (new(62, 82, -90), 26, new(1, -3, 0)), // the skull
            (new(0, -104, 4), 26, new(0, 4, 1.5f)), (new(32, -98, -20), 24, new(4, 3, 1)), (new(48, -82, -50), 26, new(4.5f, 1, 1)), (new(44, -44, -13), 20, new(4, 0, 3.5f)), (new(55, -20, -26), 17, new(3, 0, 2)),
            (new(0, -38, 14), 14, new(0, 1.4f, .4f)), (new(26, 24, 4), 13, new(0, -.6f, .8f)), (new(0, 45, 6), 34, new(0, -1.5f, 0))
        ],
        NoseWide = 1.14f, Bridge = -.6f, Tip = 1.10f, Lift = .6f, Open = .98f, Under = 1.0f, Hood = 1.05f, Slant = .9f, MouthWide = 1.12f, Corner = -.4f, Tired = .5f, UpperLip = 1.15f, LowerLip = 1.20f, Bony = .5f, Hollow = -.3f, Folds = .12f, Lines = .10f, Cords = .35f, Neck = 1.06f, Ears = 1.0f,
        Tone = new(.440f, .255f, .160f), Blood = new(.520f, .175f, .115f), Flush = 1.8f, Spots = .8f, Rough = .8f, Lips = new(.420f, .175f, .140f)
    };

    /// <summary>Heita tells bad jokes while it rains, 41. Ears like handles, a broken tooth, and a grin that stays on a little too long when it stops.</summary>
    public static Who Heita => new()
    {
        Gaps = true, Crooked = .28f, Name = "heita", Seed = 41, Hair = Cut.High, Hairs = 9000, Brow = 7, Loose = 2.8f, Brows = 700, BrowThick = 1.4f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 8, 0)), (new(62, 82, -90), 26, new(-3, -5, 0)), // the skull
            (new(0, -38, 14), 15, new(-1.2f, 1.0f, 2.0f)), (new(0, -12, 7), 12, new(0, 0, .6f)),
            (new(0, -104, 4), 24, new(0, -4, -2.5f)), (new(32, -98, -20), 24, new(1, -2, -1)), (new(48, -82, -50), 26, new(4, 0, 0)), (new(44, -46, -14), 18, new(2.5f, 1, 2.5f)), (new(55, -20, -26), 16, new(4, 1.5f, 4)), // no chin to speak of
            (new(26, 24, 4), 13, new(0, 1.2f, 2.6f)), (new(0, 56, 0), 30, new(0, 2, 0)), (new(0, -66, 9), 13, new(0, 0, 1.8f))
        ],
        NoseWide = 1.22f, Bridge = .2f, Tip = 1.20f, Lift = .8f, Open = .82f, Under = .80f, Hood = .95f, Slant = -1.2f, MouthWide = 1.18f, Corner = 1.6f, Parted = .8f, Uneven = 1.6f, UpperLip = .75f, LowerLip = 1.0f, Bony = .9f, Hollow = .4f, Folds = .62f, Lines = .72f, Cords = .9f, Neck = 1.05f, Throat = 2.8f, Ears = 1.34f,
        Tone = new(.400f, .225f, .138f), Blood = new(.500f, .150f, .100f), Flush = 1.8f, Spots = 1.0f, Rough = 1.3f, Beard = 1.1f, Lips = new(.350f, .155f, .120f)
    };

    /// <summary>Who belongs to the winter country or to the coast. Their faces come later than those of the village.</summary>
    /// <summary>Shichi sells tea on the road since his house burned, 63. Narrow and soft-spoken, a long face that has sunk in, wet eyes under brows that beg, and a smile that comes too early.</summary>
    public static Who Shichi => new()
    {
        Gaps = true, Crooked = -.2f, Name = "shichi", Seed = 63, Hair = Cut.Fold, Hairs = 5200, Brow = 14, Loose = 2.0f, Thick = .8f, Brows = 345, BrowThick = 1.2f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 15, 0)), (new(62, 82, -90), 26, new(-9, -5, 0)), // the skull
            (new(0, -38, 16), 12, new(0, -2.4f, 3.2f)), (new(0, -14, 8), 12, new(0, 0, 2.4f)), // a long thin nose that hangs a little
            (new(0, -104, 4), 24, new(0, -3, -3.5f)), (new(32, -98, -20), 24, new(-6, 2, -3)), (new(48, -82, -50), 26, new(-5.5f, 3, 0)), (new(45, -52, -18), 18, new(-5.5f, 0, -6)), // a small chin below cheeks without teeth behind them
            (new(55, -20, -26), 17, new(2.5f, 1, 3.5f)), (new(26, 24, 4), 13, new(0, 2.6f, .6f)), (new(50, 24, -14), 14, new(-1.5f, -2, 0)), (new(48, 50, -20), 26, new(-4, 0, -2.5f)), (new(0, 62, -2), 30, new(0, 3, 1.5f)) // a high narrow brow
        ],
        Bony = 1f, Hollow = 1.35f, NoseWide = .90f, Bridge = 2.8f, Tip = .92f, Lift = -2.4f, Open = .92f, Under = .92f, Hood = 1.25f, Slant = -1.5f, MouthWide = 1.0f, Corner = 1.2f, Uneven = 1.5f, UpperLip = .60f, LowerLip = .90f, Tired = .75f, Folds = 1.20f, Lines = 1.25f, Cords = 1.35f, Neck = .94f, Throat = 3.2f, Ears = 1.14f,
        Tone = new(.470f, .285f, .185f), Blood = new(.470f, .175f, .125f), Flush = 1.1f, Spots = 1.2f, Rough = 1.1f, Beard = .6f, Lips = new(.350f, .165f, .135f)
    };
    /// <summary>The ferryman of the reed lake, 71. Fifty years of light from the water have pressed his eyes to slits. Few teeth, so that the mouth has gone in and the chin has come up.</summary>
    public static Who Ferryman => new()
    {
        Gaps = true, Crooked = .1f, Name = "ferryman", Seed = 71, Hair = Cut.Fold, Hairs = 4200, Brow = 14, Loose = 3.0f, Thick = .8f, Brows = 760, BrowThick = 1.9f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 6, 0)), (new(62, 82, -90), 26, new(-4, -6, 0)), // the skull
            (new(0, -38, 14), 14, new(-.8f, 1.4f, -1.0f)), (new(0, -12, 7), 12, new(-1.0f, 0, -1.2f)), // a flat nose that has been broken
            (new(0, -104, 4), 24, new(0, 10, 6)), (new(0, -66, 9), 14, new(0, 1.4f, -5.2f)), (new(24, -66, 4), 12, new(0, .6f, -3.6f)), (new(32, -98, -20), 24, new(-4, 7, 0)), (new(48, -82, -50), 26, new(-5, 5, 0)), // the mouth has gone in over the gums
            (new(45, -52, -18), 17, new(-5.5f, 1, -6)), (new(54, -18, -22), 15, new(7, 1.5f, 5.5f)), (new(57, 27, -36), 18, new(-4, 0, -2)), (new(26, 24, 4), 13, new(0, -2.4f, 3.6f)), (new(0, 50, 4), 32, new(0, 0, -1.5f))
        ],
        NoseWide = 1.26f, Bridge = -1.4f, Tip = 1.08f, Lift = .2f, Open = .46f, Under = .55f, Hood = 1.45f, Slant = -1.0f, MouthWide = 1.10f, Corner = -.5f, Uneven = 1.5f, UpperLip = .42f, LowerLip = .55f, Bony = 1f, Hollow = 1.2f, Folds = 1.5f, Lines = 1.9f, Cords = 1.8f, Neck = .94f, Throat = 2.4f, Ears = 1.24f,
        Tone = new(.330f, .176f, .102f), Blood = new(.420f, .135f, .085f), Flush = 1.1f, Spots = 2.1f, Rough = 1.5f, Beard = 1.3f, Lips = new(.290f, .135f, .105f)
    };

    /// <summary>The woman whose mirror one can turn, 52 for forty years now. She was the most beautiful of the valley, and it has not gone away. That is what is wrong with it.</summary>
    public static Who Sen => new()
    {
        Name = "sen", Seed = 53, Hair = Cut.Bun, Hairs = 11000, Brow = 1, Loose = .45f, Brows = 300, BrowThick = .70f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 12, 0)), (new(62, 82, -90), 26, new(-5, -3, 0)), // the skull
            (new(0, -104, 4), 26, new(0, 6.5f, .5f)), (new(32, -98, -20), 24, new(-2, 5, 0)), (new(48, -82, -50), 26, new(-1.5f, 4, 0)), (new(43, -48, -13), 18, new(0, .5f, 1.2f)), (new(0, -36, 14), 13, new(0, 2.6f, -.8f)), // a small chin and a short nose below high cheekbones
            (new(55, -20, -26), 15, new(2.2f, 2, 3.2f)), (new(0, 48, 6), 32, new(0, 1.5f, 1.5f)), (new(0, -14, 8), 12, new(0, 0, 1.0f)), (new(0, -109, -30), 22, new(0, -1.5f, 0))
        ],
        NoseWide = .80f, Bridge = 1.0f, Tip = .78f, Lift = .3f, Open = 1.02f, Under = .96f, Hood = .95f, Slant = 2.1f, MouthWide = .88f, Corner = -.2f, UpperLip = 1.02f, LowerLip = 1.12f, Uneven = .4f, Bony = .55f, Hollow = .2f, Folds = .34f, Lines = .36f, Cords = .55f, Neck = .92f, Ears = .98f,
        Tone = new(.585f, .398f, .290f), Blood = new(.520f, .210f, .155f), Flush = .7f, Spots = .25f, Rough = .55f, Lips = new(.450f, .165f, .135f)
    };

    /// <summary>What stands in her mirror. The bones are hers, and the forty years are there as well.</summary>
    public static Who Aged => Sen with
    {
        Name = "aged", Hair = Cut.Nape, Hairs = 3400, Brow = 13, Loose = 3.2f, Thick = .8f, Brows = 110, BrowThick = .6f, Gaps = true, Crooked = .15f,
        Bone =
        [
            (new(0, -104, 4), 24, new(0, 5.0f, 4.0f)), (new(32, -98, -20), 24, new(-5, 1, -2)), (new(48, -82, -50), 26, new(-4.5f, 0, 0)), (new(45, -52, -18), 18, new(-7.0f, 0, -7)), (new(0, -66, 9), 13, new(0, 1.0f, -4.5f)), (new(22, -66, 5), 12, new(0, .8f, -3.6f)), // cheeks and lips have gone in, since no teeth hold them
            (new(55, -20, -26), 15, new(2.6f, 2, 4.4f)), (new(56, 24, -36), 18, new(-5.0f, 0, -2)), (new(0, 48, 6), 32, new(0, 1.5f, 1.8f)), (new(0, -14, 8), 12, new(0, 0, 2.2f)), (new(0, -38, 14), 12, new(0, -2.8f, 1.0f)), (new(0, -109, -30), 22, new(0, -4, 1)), (new(26, 24, 4), 13, new(0, -.4f, 2.0f))
        ],
        NoseWide = .92f, Bridge = 3.4f, Tip = .96f, Lift = -3.0f, Open = .66f, Under = 1.10f, Hood = 1.6f, Slant = -.6f, MouthWide = .96f, Corner = -2.2f, UpperLip = .46f, LowerLip = .55f, Uneven = 1.4f, Folds = 1.55f, Lines = 1.85f, Cords = 1.7f, Neck = .84f, Ears = 1.16f, Tired = 1.0f,
        Tone = new(.530f, .365f, .270f), Blood = new(.440f, .190f, .150f), Flush = .5f, Spots = 2.4f, Rough = 1.1f, Lips = new(.350f, .180f, .150f)
    };

    /// <summary>Umeno, who sews small clothes. 49 and round, with a face that was made for laughing with somebody on her lap.</summary>
    public static Who Umeno => new()
    {
        Name = "umeno", Seed = 48, Hair = Cut.Crown, Hairs = 10000, Brow = 2, Loose = 1.2f, Brows = 380, BrowThick = .85f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 6, 0)), (new(62, 82, -90), 26, new(1, -4, 0)), // the skull
            (new(0, -104, 4), 26, new(0, 5, 0)), (new(32, -98, -20), 24, new(5, 1, 2)), (new(48, -82, -50), 26, new(6, 0, 1)), (new(44, -44, -13), 20, new(4.5f, -1, 4.0f)), (new(42, -60, -10), 16, new(3, -2, 2.5f)), // full cheeks that begin to hang
            (new(55, -20, -26), 17, new(3, 0, 1.0f)), (new(0, -38, 14), 14, new(0, 1.8f, 0)), (new(0, 45, 6), 34, new(0, -1.0f, 1.0f)), (new(0, -109, -30), 24, new(0, -6, 3))
        ],
        NoseWide = 1.12f, Bridge = -1.4f, Tip = 1.12f, Lift = .8f, Open = .84f, Under = .82f, Hood = 1.25f, Slant = -1.0f, MouthWide = 1.0f, Corner = .6f, UpperLip = .80f, LowerLip = 1.04f, Uneven = .8f, Bony = .45f, Hollow = -.3f, Folds = .62f, Lines = .50f, Cords = .1f, Neck = 1.12f, Ears = 1.0f,
        Tone = new(.560f, .365f, .255f), Blood = new(.580f, .200f, .145f), Flush = 1.7f, Spots = .4f, Rough = .7f, Lips = new(.430f, .180f, .145f)
    };

    /// <summary>Kume, who sweeps. 55, thin and brown, with a mouth that has counted petals for forty years.</summary>
    public static Who Kume => new()
    {
        Name = "kume", Seed = 54, Hair = Cut.Nape, Hairs = 8500, Brow = 6, Loose = 1.0f, Brows = 260, BrowThick = .9f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 8, 0)), (new(62, 82, -90), 26, new(-5, -5, 0)), // the skull
            (new(0, -104, 4), 22, new(0, -4, 4)), (new(32, -98, -20), 22, new(-5, -1, 1)), (new(48, -82, -50), 26, new(-2, -3, 0)), (new(45, -52, -18), 18, new(-5.5f, 0, -4.5f)), (new(55, -20, -26), 15, new(2.5f, 0, 3.5f)), // a pointed chin and hollow cheeks
            (new(0, -38, 14), 13, new(0, -1.6f, 2.2f)), (new(0, -52, 11), 12, new(0, -1.4f, 1.2f)), (new(26, 24, 4), 13, new(0, .8f, 1.4f)), (new(0, 52, 4), 32, new(0, 2, -.5f))
        ],
        NoseWide = .96f, Bridge = 1.6f, Tip = 1.0f, Lift = -1.8f, Open = .72f, Under = .78f, Hood = 1.3f, Slant = .8f, MouthWide = .88f, Corner = -2.0f, UpperLip = .55f, LowerLip = .70f, Uneven = 1.2f, Bony = .85f, Hollow = .85f, Folds = .88f, Lines = .85f, Cords = 1.1f, Neck = .92f, Ears = 1.1f,
        Tone = new(.450f, .268f, .170f), Blood = new(.470f, .170f, .115f), Flush = 1.0f, Spots = 1.0f, Rough = .95f, Lips = new(.370f, .165f, .130f)
    };

    /// <summary>Denzo, the headman of Tokowa, 58. A long mild face with heavy lids, that has given the same answer very often.</summary>
    public static Who Denzo => new()
    {
        Name = "denzo", Seed = 57, Hair = Cut.Fold, Hairs = 7000, Brow = 10, Loose = .5f, Brows = 640, BrowThick = 1.5f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 12, 0)), (new(62, 82, -90), 26, new(-5, -4, 0)), // the skull
            (new(0, -104, 4), 28, new(0, -6, 0)), (new(32, -98, -20), 24, new(1.5f, -4, 0)), (new(48, -82, -50), 26, new(1, -4, 0)), (new(45, -52, -18), 18, new(-2, -2, -1.5f)), // long, with cheeks that have come down
            (new(0, -38, 14), 14, new(0, -2.2f, 1.4f)), (new(0, -52, 11), 12, new(0, -2.0f, 1.0f)), (new(0, 58, 0), 32, new(0, 4, 1)), (new(26, 24, 4), 13, new(0, 1.6f, 1.2f)), (new(0, -109, -30), 24, new(0, -5, 1))
        ],
        NoseWide = 1.02f, Bridge = 1.8f, Tip = 1.05f, Lift = -1.4f, Open = .64f, Under = 1.0f, Hood = 1.55f, Slant = -2.2f, MouthWide = 1.04f, Corner = .3f, UpperLip = .70f, LowerLip = .96f, Uneven = .9f, Bony = .85f, Hollow = .5f, Folds = .95f, Lines = .72f, Cords = .8f, Neck = 1.02f, Throat = 2.4f, Ears = 1.22f,
        Tone = new(.530f, .335f, .230f), Blood = new(.480f, .190f, .135f), Flush = .8f, Spots = .7f, Rough = .8f, Beard = .35f, Lips = new(.390f, .180f, .145f)
    };

    /// <summary>Kyubei, who splits and stacks wood. 50, broad and square, with a nose that was broken by a branch before all this.</summary>
    public static Who Kyubei => new()
    {
        Name = "kyubei", Seed = 45, Hair = Cut.High, Hairs = 8000, Brow = 7, Loose = 1.6f, Brows = 820, BrowThick = 1.6f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 4, 0)), (new(62, 82, -90), 26, new(2, -5, 0)), // the skull
            (new(0, -104, 4), 28, new(0, -1, 3)), (new(32, -98, -20), 26, new(6, 0, 2)), (new(48, -82, -50), 28, new(7.5f, 0, 0)), (new(45, -52, -18), 18, new(1.5f, 0, .5f)), (new(55, -20, -26), 17, new(4, 0, 3)),
            (new(0, -14, 8), 11, new(1.6f, 0, 2.4f)), (new(0, -38, 14), 14, new(0, .4f, -.8f)), (new(26, 24, 4), 13, new(0, -1.4f, 3.4f)), (new(0, 50, 4), 32, new(0, -2, -1)), (new(19, -108, -45), 26, new(4, -2, 1))
        ],
        NoseWide = 1.24f, Bridge = .8f, Tip = 1.18f, Lift = -.2f, Open = .76f, Under = .88f, Hood = 1.2f, Slant = -.4f, MouthWide = 1.12f, Corner = -1.0f, UpperLip = .78f, LowerLip = .95f, Uneven = 1.5f, Bony = 1f, Hollow = .15f, Folds = .68f, Lines = .70f, Cords = .8f, Neck = 1.26f, Throat = 1.8f, Ears = 1.1f,
        Tone = new(.445f, .258f, .162f), Blood = new(.520f, .165f, .110f), Flush = 1.5f, Spots = .8f, Rough = 1.1f, Beard = .9f, Lips = new(.380f, .165f, .130f)
    };

    /// <summary>Muneji, 57, who has not lit his fire for ten years. He has the brow and the nose of his brother Genzo, and none of the weight.</summary>
    public static Who Muneji => Genzo with
    {
        Name = "muneji", Seed = 59, Gaps = false, Hair = Cut.Nape, Hairs = 7600, Brow = 8, Loose = 3.4f, Thick = .95f, Brows = 760, BrowThick = 1.6f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 11, 0)), (new(62, 82, -90), 26, new(-4, -4, 0)), // the skull
            (new(0, -38, 16), 13, new(0, -3.4f, 1.6f)), (new(0, -14, 8), 12, new(0, 0, 1.4f)),
            (new(0, -104, 4), 24, new(0, -3, 3.0f)), (new(32, -98, -20), 22, new(1.5f, -1, 1)), (new(48, -82, -50), 24, new(1.5f, -1, 0)), (new(45, -52, -18), 18, new(-6.0f, 0, -6)), // the same jaw with nothing on it
            (new(0, 30, 7), 16, new(0, 0, 4.0f)), (new(26, 24, 4), 13, new(0, -1.2f, 5.2f)), (new(50, 24, -14), 14, new(1.5f, 0, 3)), (new(54, -20, -24), 16, new(3.0f, 0, 4.0f)), (new(56, 24, -36), 18, new(-3.5f, 0, -1)), (new(0, 66, -5), 26, new(0, 0, -3))
        ],
        NoseWide = 1.12f, Tip = 1.14f, Open = .80f, Hood = 1.35f, Corner = -1.8f, Uneven = 1.4f, Bony = 1.05f, Hollow = 1f, Folds = 1.05f, Lines = 1.0f, Cords = 1.45f, Neck = 1.08f, Throat = 3.0f, Tired = .8f, Tone = new(.470f, .282f, .185f), Blood = new(.430f, .165f, .110f), Flush = .9f, Spots = .9f, Beard = 1.1f
    };

    /// <summary>Masa of the salt pans, 61: a round face, wide apart eyes and a broad short nose. Her sister Suga has the same bones.</summary>
    public static Who Masa => new()
    {
        Name = "masa", Seed = 61, Hair = Cut.Nape, Hairs = 8000, Brow = 7, Loose = 1.4f, Brows = 420, BrowThick = 1.15f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 5, 0)), (new(62, 82, -90), 26, new(1, -4, 0)), // the skull
            (new(0, -104, 4), 26, new(0, 2, 2.5f)), (new(32, -98, -20), 24, new(6, 0, 2)), (new(48, -82, -50), 26, new(7.5f, -2, 1)), (new(44, -46, -13), 20, new(5.5f, -2, 4.5f)), (new(42, -62, -10), 16, new(4, -3, 3)), // cheeks like two rolls
            (new(55, -20, -26), 17, new(4.5f, 0, 2.5f)), (new(0, -38, 14), 14, new(0, 2.4f, -.6f)), (new(0, -13, 7), 12, new(0, 0, -1.4f)), (new(26, 24, 4), 13, new(1.2f, -1.4f, 2.2f)), (new(0, 48, 6), 32, new(0, -2, 1)), (new(0, -109, -30), 24, new(0, -8, 4)), (new(14, -100, 8), 9, new(2, 0, 1.4f)) // a broad chin with a dent
        ],
        NoseWide = 1.26f, Bridge = -1.6f, Tip = 1.20f, Lift = .9f, Open = .66f, Under = .92f, Hood = 1.4f, Slant = -1.6f, MouthWide = 1.12f, Corner = -1.6f, UpperLip = .62f, LowerLip = .92f, Uneven = 1.0f, Bony = .65f, Hollow = .1f, Folds = .95f, Lines = .85f, Cords = .5f, Neck = 1.18f, Ears = 1.12f,
        Tone = new(.500f, .312f, .208f), Blood = new(.560f, .185f, .130f), Flush = 1.6f, Spots = .9f, Rough = 1.0f, Lips = new(.400f, .175f, .140f)
    };
    /// <summary>Suga, 60, her sister. The nose, the eyes and the dent in the chin are the same, but the sun of the drying field has burnt everything off them that was soft.</summary>
    public static Who Suga => Masa with
    {
        Name = "suga", Seed = 60, Loose = 2.2f, Gaps = true, Crooked = .06f,
        Bone =
        [
            (new(0, -104, 4), 26, new(0, 0, 3.5f)), (new(32, -98, -20), 22, new(-.5f, 0, 0)), (new(48, -82, -50), 26, new(1.0f, -1, 0)), (new(45, -52, -18), 18, new(-6.5f, 0, -6)), (new(42, -62, -10), 14, new(-2.5f, 0, -2.5f)), // what was round has gone in
            (new(55, -20, -26), 15, new(4.0f, 1, 4.6f)), (new(0, -38, 14), 14, new(0, 1.4f, .4f)), (new(0, -13, 7), 12, new(0, 0, -.8f)), (new(26, 24, 4), 13, new(1.2f, -1.4f, 4.0f)), (new(56, 24, -36), 18, new(-3, 0, -1)), (new(0, 48, 6), 32, new(0, -2, 1)), (new(0, -109, -30), 24, new(0, -3, 1)), (new(14, -100, 8), 9, new(2, 0, 1.8f))
        ],
        Open = .54f, Under = 1.0f, Hood = 1.55f, Folds = 1.30f, Lines = 1.55f, Cords = 1.5f, Neck = .94f, Uneven = 1.3f, UpperLip = .48f, LowerLip = .72f, Tone = new(.330f, .172f, .098f), Blood = new(.440f, .130f, .080f), Flush = 1.2f, Spots = 1.8f, Rough = 1.4f, Lips = new(.300f, .135f, .105f)
    };
    /// <summary>The priest of the orchard, 70. A narrow and exact face, soft below the eyes, with brows that stand like two small brushes. He has greeted a god without a name every morning for forty years.</summary>
    public static Who Priest => new()
    {
        Name = "priest", Seed = 70, Hair = Cut.Fold, Hairs = 5200, Brow = 9, Loose = .5f, Thick = .85f, Brows = 820, BrowThick = 1.7f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 12, 0)), (new(62, 82, -90), 26, new(-7, -4, 0)), // the skull
            (new(0, -104, 4), 24, new(0, -3, 2.0f)), (new(32, -98, -20), 22, new(-4.5f, -1, 0)), (new(48, -82, -50), 26, new(-4, -1, 0)), (new(45, -52, -18), 18, new(-3.5f, -1, -3.5f)), (new(55, -20, -26), 15, new(.5f, 1, 2.6f)),
            (new(0, -38, 15), 13, new(0, -2.8f, 2.4f)), (new(0, -14, 8), 12, new(0, 0, 2.4f)), (new(26, 24, 4), 13, new(0, 1.2f, 2.0f)), (new(0, 56, 0), 32, new(0, 3, 1)), (new(56, 24, -36), 18, new(-3, 0, -1)), (new(26, -26, 6), 11, new(0, -1.2f, 2.0f)) // soft bags below the eyes
        ],
        NoseWide = .92f, Bridge = 3.0f, Tip = .96f, Lift = -2.2f, Open = .74f, Under = 1.35f, Hood = 1.45f, Slant = -2.8f, MouthWide = 1.0f, Corner = 1.6f, UpperLip = .55f, LowerLip = .80f, Uneven = 1.0f, Bony = .95f, Hollow = .95f, Folds = 1.15f, Lines = 1.45f, Cords = 1.45f, Neck = .90f, Throat = 3.0f, Ears = 1.22f, Tired = .9f,
        Tone = new(.530f, .345f, .240f), Blood = new(.480f, .190f, .140f), Flush = .9f, Spots = 1.5f, Rough = 1.0f, Beard = .3f, Lips = new(.380f, .180f, .145f)
    };
    /// <summary>Kurobei, 70, who has kept the shut gate alone for forty winters. Bone and frost: hollow temples, a nose that froze once and never became straight, and lips that have forgotten talking.</summary>
    public static Who Kurobei => new()
    {
        Gaps = true, Crooked = .12f, Name = "kurobei", Seed = 74, Hair = Cut.High, Hairs = 5600, Brow = 13, Loose = 3.4f, Thick = .85f, Brows = 1100, BrowThick = 2.2f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 8, 0)), (new(62, 82, -90), 26, new(-7, -6, 0)), // the skull
            (new(0, -38, 15), 14, new(1.4f, -2.2f, 3.0f)), (new(0, -14, 8), 12, new(-1.2f, 0, 3.6f)), (new(0, -104, 4), 26, new(0, -6, 5)), (new(32, -98, -20), 22, new(4, -3, 2)), (new(48, -82, -50), 26, new(4.5f, -2, 0)), // a long square jaw
            (new(45, -52, -18), 17, new(-6.5f, 0, -8)), (new(55, -20, -26), 14, new(4.5f, 1, 5.0f)), (new(57, 27, -36), 18, new(-6.5f, 0, -3)), (new(26, 24, 4), 13, new(0, -2.6f, 6.0f)), (new(0, 30, 7), 16, new(0, 0, 3.6f)), (new(0, 62, -3), 28, new(0, 3, -3))
        ],
        NoseWide = 1.10f, Bridge = 3.4f, Tip = 1.16f, Lift = -2.8f, Open = .52f, Under = .80f, Hood = 1.6f, Slant = .2f, MouthWide = 1.06f, Corner = -2.4f, UpperLip = .44f, LowerLip = .62f, Uneven = 1.6f, Bony = 1.15f, Hollow = 1.5f, Folds = 1.55f, Lines = 1.75f, Cords = 1.8f, Neck = 1.06f, Throat = 3.4f, Ears = 1.26f, Tired = .7f,
        Tone = new(.410f, .230f, .142f), Blood = new(.520f, .150f, .110f), Flush = 2.2f, Spots = 1.6f, Rough = 1.5f, Beard = 1.6f, Lips = new(.330f, .155f, .130f)
    };
    /// <summary>Setsu, 35, who sings from village to village and has never seen one. A quiet long face with smooth closed lids, browned by roads, and small scars of the sickness that took her eyes.</summary>
    public static Who Setsu => new()
    {
        Name = "setsu", Seed = 35, Hair = Cut.Bun, Hairs = 11000, Brow = 1, Loose = 1.0f, Brows = 300, BrowThick = .85f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 11, 0)), (new(62, 82, -90), 26, new(-5, -3, 0)), // the skull
            (new(0, -104, 4), 24, new(0, -2.5f, 1.5f)), (new(32, -98, -20), 24, new(-1.5f, 0, .5f)), (new(48, -82, -50), 26, new(-1, 0, 0)), (new(45, -52, -18), 18, new(-3.0f, 0, -2.0f)), (new(55, -20, -26), 15, new(3.0f, 1, 3.4f)),
            (new(0, -38, 14), 13, new(0, -.4f, 1.2f)), (new(0, -14, 8), 12, new(0, 0, .8f)), (new(26, 6, 4), 12, new(0, 0, -2.0f)), (new(0, 50, 4), 32, new(0, 2, .5f)) // the eyes lie deep
        ],
        NoseWide = .98f, Bridge = .8f, Tip = .96f, Lift = -.6f, Open = .80f, Under = .80f, Hood = 1.1f, Slant = .6f, MouthWide = 1.04f, Corner = .4f, UpperLip = .90f, LowerLip = 1.06f, Uneven = 1.1f, Bony = .6f, Hollow = .3f, Folds = .34f, Lines = .30f, Cords = .5f, Neck = .94f, Ears = 1.02f,
        Tone = new(.500f, .318f, .216f), Blood = new(.560f, .190f, .135f), Flush = 1.3f, Spots = 1.0f, Rough = 1.35f, Lips = new(.430f, .175f, .140f)
    };
    /// <summary>Yohei, 70, the last watchman. A small man with large ears and eyes that have stood open for twelve winters of nights.</summary>
    public static Who Yohei => new()
    {
        Gaps = true, Name = "yohei", Seed = 69, Hair = Cut.Short, Hairs = 6000, Brow = 12, Loose = 2.6f, Thick = .85f, Brows = 640, BrowThick = 1.6f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 5, 0)), (new(62, 82, -90), 26, new(-4, -5, 0)), // the skull
            (new(0, -104, 4), 22, new(0, 5, -2.5f)), (new(32, -98, -20), 22, new(-4, 3, -1)), (new(48, -82, -50), 26, new(-1.5f, 1, 0)), (new(45, -52, -18), 18, new(-4, 0, -4)), (new(55, -20, -26), 15, new(4.5f, 0, 3.6f)), // a small chin that goes back
            (new(0, -38, 14), 14, new(0, .8f, 3.2f)), (new(0, -14, 8), 11, new(0, 0, -.6f)), (new(26, 24, 4), 13, new(0, 2.4f, 2.6f)), (new(0, 58, -2), 32, new(0, 4, 2)), (new(56, 24, -36), 18, new(-1, 0, 0)), (new(26, -28, 6), 12, new(0, -2.0f, 1.6f))
        ],
        NoseWide = 1.12f, Bridge = .4f, Tip = 1.30f, Lift = .2f, Open = 1.12f, Under = 1.6f, Hood = 1.0f, Slant = -2.2f, MouthWide = .96f, Corner = -.8f, UpperLip = .56f, LowerLip = .86f, Uneven = 1.4f, Bony = .95f, Hollow = 1.1f, Folds = 1.25f, Lines = 1.60f, Cords = 1.5f, Neck = .86f, Throat = 3.2f, Ears = 1.40f, Tired = 1.5f,
        Tone = new(.470f, .290f, .195f), Blood = new(.500f, .175f, .130f), Flush = 1.4f, Spots = 1.4f, Rough = 1.2f, Beard = 1.2f, Lips = new(.370f, .170f, .140f)
    };

    /// <summary>Fuki of the marsh, 80. Small and dried like a persimmon, with a wide forehead, a chin that comes up, and eyes that have looked at lights over water for most of a life.</summary>
    public static Who Fuki => new()
    {
        Gaps = true, Crooked = .10f, Name = "fuki", Seed = 81, Hair = Cut.Nape, Hairs = 4600, Brow = 12, Loose = 2.8f, Thick = .8f, Brows = 130, BrowThick = .7f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 5, 0)), (new(62, 82, -90), 26, new(-3, -8, 0)), // the skull
            (new(0, -104, 6), 20, new(0, 6, 5)), (new(0, -84, 6), 12, new(0, 2, -1.5f)), (new(0, -66, 9), 13, new(0, 1.8f, -5)), (new(22, -66, 5), 12, new(0, 1.2f, -4)), // no teeth hold the mouth
            (new(48, -82, -50), 26, new(-1, 3, 0)), (new(45, -52, -18), 18, new(-6.0f, 0, -7)), (new(55, -20, -26), 16, new(5.0f, 0, 5.2f)), (new(56, 24, -36), 18, new(-3.5f, 0, -2)), (new(0, 50, 4), 34, new(0, 3, 3)), (new(0, -38, 14), 13, new(0, .6f, .4f)), (new(26, 24, 4), 13, new(0, -1.4f, 2.6f))
        ],
        NoseWide = 1.14f, Bridge = -1.0f, Tip = 1.10f, Lift = -1.4f, Open = .60f, Under = 1.05f, Hood = 1.6f, Slant = -2.4f, MouthWide = .90f, Corner = -.6f, UpperLip = .44f, LowerLip = .54f, Uneven = 1.3f, Bony = .85f, Hollow = 1.3f, Folds = 1.6f, Lines = 1.95f, Cords = 1.6f, Neck = .84f, Ears = 1.20f, Tired = .8f,
        Tone = new(.430f, .258f, .170f), Blood = new(.450f, .170f, .115f), Flush = .8f, Spots = 2.0f, Rough = 1.3f, Lips = new(.310f, .150f, .120f)
    };

    /// <summary>Kasaji, 62, who makes umbrellas and is afraid of dry weather. Long and thin, all forehead and nose, with pale eyes that have looked up so often that three folds stay in the brow.</summary>
    public static Who Kasaji => new()
    {
        Name = "kasaji", Seed = 62, Hair = Cut.Fold, Hairs = 5400, Brow = 13, Loose = 3.0f, Thick = .8f, Brows = 520, BrowThick = 1.2f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 16, 0)), (new(62, 82, -90), 26, new(-8, -4, 0)), // the skull
            (new(0, -104, 4), 22, new(0, -5, 1)), (new(32, -98, -20), 22, new(-5, 0, -1)), (new(48, -82, -50), 26, new(-3.5f, 1, 0)), (new(45, -52, -18), 18, new(-6.5f, 0, -7.5f)), (new(55, -20, -26), 14, new(3.5f, 1, 4.2f)), // cheeks that have not met another table for years
            (new(0, -38, 15), 13, new(0, -3.4f, 4.4f)), (new(0, -14, 8), 12, new(0, 0, 3.0f)), (new(26, 24, 4), 13, new(0, 2.2f, 2.4f)), (new(0, 58, 0), 34, new(0, 5, 2.4f)), (new(56, 24, -36), 18, new(-5, 0, -2)), (new(0, -66, 9), 13, new(0, 0, -1.6f))
        ],
        NoseWide = .96f, Bridge = 2.4f, Tip = 1.12f, Lift = -2.4f, Open = .92f, Under = 1.35f, Hood = 1.2f, Slant = -2.2f, MouthWide = .92f, Corner = -1.0f, UpperLip = .50f, LowerLip = .76f, Uneven = 1.3f, Bony = 1f, Hollow = 1.1f, Folds = 1.30f, Lines = 1.45f, Cords = 1.8f, Neck = .84f, Throat = 4.0f, Ears = 1.28f, Tired = 1.1f,
        Tone = new(.500f, .322f, .222f), Blood = new(.500f, .180f, .135f), Flush = 1.0f, Spots = 1.1f, Rough = 1.1f, Beard = 1.4f, Lips = new(.380f, .180f, .145f)
    };
    /// <summary>The monk with the broom, 45. A round head on a thin neck, brows that go up in the middle, and a mouth that holds an answer back.</summary>
    public static Who Donen => new()
    {
        Name = "donen", Seed = 45, Hair = Cut.Bare, Hairs = 6400, Brow = 3, Loose = 0, Thick = .7f, Brows = 760, BrowThick = 1.3f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 8, 0)), (new(62, 82, -90), 26, new(0, 0, 0)), // the skull
            (new(0, -104, 4), 24, new(0, 3, 0)), (new(32, -98, -20), 24, new(-1, 1, 0)), (new(48, -82, -50), 26, new(-2, 0, 0)), (new(45, -52, -18), 18, new(-1.5f, 0, -1.5f)), (new(55, -20, -26), 16, new(3.6f, 1, 2.6f)),
            (new(0, -38, 14), 14, new(0, 1.0f, .8f)), (new(26, 24, 4), 13, new(0, 1.8f, 1.2f)), (new(0, 52, 3), 34, new(0, 2, 2)), (new(0, 95, -70), 40, new(0, 3, 0)), (new(0, -66, 9), 14, new(0, 0, 1.6f))
        ],
        NoseWide = 1.10f, Bridge = .2f, Tip = 1.10f, Lift = .2f, Open = 1.02f, Under = 1.1f, Hood = 1.0f, Slant = -1.6f, MouthWide = .94f, Corner = 1.0f, UpperLip = .74f, LowerLip = .98f, Uneven = 1.0f, Bony = .8f, Hollow = .3f, Folds = .62f, Lines = .62f, Cords = .9f, Neck = .90f, Throat = 2.6f, Ears = 1.30f, Tired = .6f,
        Tone = new(.500f, .312f, .206f), Blood = new(.560f, .190f, .135f), Flush = 1.4f, Spots = .5f, Rough = .8f, Beard = .8f, Lips = new(.420f, .185f, .145f)
    };
    /// <summary>The cook of the monastery, 55. He has tasted everything twice: two chins, cheeks like buns, small merry eyes, and a nose that is red from steam.</summary>
    public static Who Tenzo => new()
    {
        Name = "tenzo", Seed = 55, Hair = Cut.Bare, Hairs = 5600, Brow = 6, Loose = 0, Thick = .7f, Brows = 620, BrowThick = 1.6f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 4, 0)), (new(62, 82, -90), 26, new(2, -2, 0)), // the skull
            (new(0, -104, 4), 26, new(0, 1, 1)), (new(32, -98, -20), 26, new(8, -3, 3)), (new(48, -82, -50), 28, new(10, -3, 2)), (new(44, -46, -13), 21, new(7.5f, -1, 6.0f)), (new(42, -62, -10), 17, new(6.0f, -2, 4.5f)), (new(55, -20, -26), 17, new(4.5f, 0, 2.5f)),
            (new(0, -109, -30), 26, new(0, -12, 6)), (new(0, -38, 14), 15, new(0, 1.4f, 2.4f)), (new(26, 24, 4), 13, new(0, 0, 1.4f)), (new(0, 52, 3), 34, new(0, -1, 1)), (new(56, 24, -36), 18, new(3, 0, 0))
        ],
        NoseWide = 1.30f, Bridge = -.8f, Tip = 1.32f, Lift = .8f, Open = .62f, Under = 1.2f, Hood = 1.25f, Slant = .4f, MouthWide = 1.10f, Corner = 1.8f, UpperLip = .84f, LowerLip = 1.12f, Uneven = 1.0f, Bony = .55f, Hollow = -.4f, Folds = .80f, Lines = .62f, Cords = .1f, Neck = 1.32f, Throat = .6f, Ears = 1.24f, Tired = .5f,
        Tone = new(.530f, .328f, .222f), Blood = new(.620f, .170f, .120f), Flush = 2.4f, Spots = .7f, Rough = 1.0f, Beard = .9f, Lips = new(.450f, .180f, .140f)
    };
    /// <summary>The oldest monk, 80. A skull with a thin skin over it, brows like moss on a stone, and lids that are heavy from listening.</summary>
    public static Who Rosen => new()
    {
        Gaps = true, Crooked = .08f, Name = "rosen", Seed = 80, Hair = Cut.Bare, Hairs = 2600, Brow = 14, Loose = 0, Thick = .6f, Brows = 900, BrowThick = 2.4f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 9, 0)), (new(62, 82, -90), 26, new(-5, -5, 0)), // the skull
            (new(0, -104, 5), 22, new(0, 4, 4)), (new(0, -84, 6), 12, new(0, 1, -1)), (new(0, -66, 9), 13, new(0, 1.2f, -4)), (new(22, -66, 5), 12, new(0, .8f, -3)), (new(32, -98, -20), 22, new(-2, 1, 0)), (new(48, -82, -50), 26, new(-1, 1, 0)),
            (new(45, -52, -18), 18, new(-7.5f, 0, -8.5f)), (new(55, -20, -26), 15, new(4.5f, 1, 5.0f)), (new(56, 24, -36), 19, new(-6.5f, 0, -3)), (new(26, 24, 4), 13, new(0, .6f, 4.8f)), (new(0, 56, 0), 34, new(0, 4, 2.6f)), (new(0, 95, -70), 40, new(0, 6, 0)), (new(0, -38, 14), 14, new(0, -2, 2.6f))
        ],
        NoseWide = 1.08f, Bridge = 1.6f, Tip = 1.14f, Lift = -2.6f, Open = .50f, Under = 1.30f, Hood = 1.8f, Slant = -2.0f, MouthWide = .98f, Corner = .6f, UpperLip = .42f, LowerLip = .56f, Uneven = 1.4f, Bony = 1f, Hollow = 1.6f, Folds = 1.50f, Lines = 1.90f, Cords = 1.7f, Neck = .82f, Throat = 3.4f, Ears = 1.48f, Tired = 1.0f,
        Tone = new(.500f, .330f, .230f), Blood = new(.440f, .170f, .130f), Flush = .7f, Spots = 2.2f, Rough = 1.2f, Beard = .4f, Lips = new(.340f, .165f, .135f)
    };
    /// <summary>The youngest monk, 14. Large ears under a head that was shaved this morning, clear wide eyes, and a mouth that counts without a sound.</summary>
    public static Who Shoan => new()
    {
        Name = "shoan", Seed = 14, Hair = Cut.Bare, Hairs = 9000, Brow = -3, Loose = 0, Thick = .7f, Brows = 330, BrowThick = .85f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 9, 0)), (new(62, 82, -90), 26, new(-1, 1, 0)), // the skull
            (new(0, -104, 4), 30, new(0, 13, -3)), (new(30, -98, -22), 26, new(-4, 12, 0)), (new(48, -82, -50), 28, new(-6, 9, 2)), (new(45, -52, -18), 20, new(1.6f, 3, 3.6f)), (new(55, -20, -26), 18, new(-2.6f, 0, -.6f)),
            (new(0, 50, 5), 36, new(0, 1, 1.8f)), (new(30, 24, 4), 14, new(0, 0, -2.0f)), (new(0, -30, 6), 12, new(0, 1, -.4f)), (new(0, 95, -70), 40, new(0, 4, -2))
        ],
        NoseWide = .90f, Bridge = -1.0f, Tip = .88f, Lift = 1.0f, Open = 1.22f, Under = 1.08f, Hood = .75f, Slant = -.4f, MouthWide = .84f, Corner = .6f, Parted = .5f, UpperLip = 1.05f, LowerLip = 1.02f, Bony = .35f, Hollow = 0f, Folds = .05f, Lines = .02f, Cords = .1f, Neck = .76f, Ears = 1.30f, Tired = 0,
        Tone = new(.575f, .372f, .258f), Blood = new(.560f, .245f, .170f), Flush = .62f, Spots = .10f, Rough = .35f, Lips = new(.500f, .220f, .180f)
    };
    /// <summary>One of the five who sweep, 34: long, broad in the jaw, with a nose that was broken before he came here.</summary>
    public static Who Eko => new()
    {
        Crooked = .16f, Name = "eko", Seed = 34, Hair = Cut.Bare, Hairs = 7600, Brow = 1, Loose = 0, Thick = .75f, Brows = 980, BrowThick = 1.7f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 9, 0)), (new(62, 82, -90), 26, new(-4, -3, 0)), // the skull
            (new(0, -104, 4), 26, new(0, -4, 3)), (new(32, -98, -20), 24, new(5, -2, 2)), (new(48, -82, -50), 26, new(5.5f, -1, 0)), (new(45, -52, -18), 18, new(-3.5f, 0, -4)), (new(55, -20, -26), 16, new(4.2f, 1, 3.8f)),
            (new(0, -38, 14), 14, new(1.0f, .2f, 1.6f)), (new(0, -14, 8), 12, new(-1.4f, 0, 2.6f)), (new(26, 24, 4), 13, new(0, -1.6f, 3.4f)), (new(0, 52, 3), 34, new(0, 0, 0)), (new(0, 95, -70), 40, new(0, 1, 0))
        ],
        NoseWide = 1.18f, Bridge = 1.6f, Tip = 1.04f, Lift = -.6f, Open = .78f, Under = .82f, Hood = 1.1f, Slant = .8f, MouthWide = 1.08f, Corner = -.8f, UpperLip = .74f, LowerLip = .96f, Uneven = 1.4f, Bony = 1f, Hollow = .35f, Folds = .38f, Lines = .30f, Cords = .9f, Neck = 1.10f, Throat = 3.2f, Ears = 1.12f,
        Tone = new(.430f, .252f, .158f), Blood = new(.540f, .170f, .120f), Flush = 1.2f, Spots = .5f, Rough = .9f, Beard = 1.2f, Lips = new(.390f, .165f, .125f)
    };
    /// <summary>Another of the five, 66: narrow, with hollow temples, a pointed chin and the thin smile of somebody who has won every silence.</summary>
    public static Who Gyoku => new()
    {
        Name = "gyoku", Seed = 66, Hair = Cut.Bare, Hairs = 4200, Brow = 10, Loose = 0, Thick = .65f, Brows = 420, BrowThick = 1.1f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 11, 0)), (new(62, 82, -90), 26, new(-8, -5, 0)), // the skull
            (new(0, -104, 4), 21, new(0, -3, 3.4f)), (new(32, -98, -20), 22, new(-6, 1, -1)), (new(48, -82, -50), 26, new(-5, 0, 0)), (new(45, -52, -18), 18, new(-5.5f, 0, -5.5f)), (new(55, -20, -26), 15, new(2.6f, 2, 3.8f)),
            (new(0, -38, 15), 13, new(0, -1.8f, 2.2f)), (new(26, 24, 4), 13, new(0, 1.6f, 2.8f)), (new(56, 24, -36), 18, new(-5, 0, -2)), (new(0, 56, 0), 34, new(0, 4, 1.4f)), (new(0, 95, -70), 40, new(0, 5, 0))
        ],
        NoseWide = .90f, Bridge = 1.8f, Tip = .92f, Lift = -1.4f, Open = .66f, Under = 1.1f, Hood = 1.4f, Slant = .6f, MouthWide = 1.12f, Corner = 1.6f, UpperLip = .46f, LowerLip = .64f, Uneven = 1.0f, Bony = 1f, Hollow = 1.3f, Folds = 1.10f, Lines = 1.35f, Cords = 1.4f, Neck = .86f, Throat = 3.0f, Ears = 1.24f, Tired = .7f,
        Tone = new(.520f, .340f, .236f), Blood = new(.470f, .180f, .135f), Flush = .8f, Spots = 1.5f, Rough = 1.0f, Beard = .5f, Lips = new(.370f, .175f, .140f)
    };

    /// <summary>Hayato, 48, a captain. A long hard face with a straight nose, one old cut through the brow of the lips, and eyes that have not slept before a morning of fighting.</summary>
    public static Who Hayato => new()
    {
        Name = "hayato", Seed = 49, Hair = Cut.Fold, Hairs = 9000, Brow = 5, Loose = 0, Thick = 1.0f, Brows = 1050, BrowThick = 1.8f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 8, 0)), (new(62, 82, -90), 26, new(-4, -4, 0)), // the skull
            (new(0, -104, 4), 25, new(0, -5, 4)), (new(32, -98, -20), 23, new(3, -3, 1)), (new(48, -82, -50), 26, new(4.0f, -2, 0)), (new(45, -52, -18), 18, new(-4.5f, 0, -5.5f)), (new(55, -20, -26), 15, new(4.4f, 2, 4.6f)),
            (new(0, -38, 15), 13, new(0, -1.6f, 2.6f)), (new(0, -14, 8), 12, new(0, 0, 3.4f)), (new(26, 24, 4), 13, new(0, -2.4f, 4.2f)), (new(0, 30, 7), 16, new(0, 0, 1.6f)), (new(0, 58, 0), 32, new(0, 2, 0))
        ],
        NoseWide = 1.0f, Bridge = 2.6f, Tip = 1.0f, Lift = -1.6f, Open = .76f, Under = 1.15f, Hood = 1.15f, Slant = 2.6f, MouthWide = 1.06f, Corner = -.5f, UpperLip = .60f, LowerLip = .80f, Uneven = 1.1f, Bony = 1.1f, Hollow = .7f, Folds = .95f, Lines = .80f, Cords = 1.3f, Neck = 1.10f, Throat = 3.4f, Ears = 1.10f, Tired = 1.0f,
        Tone = new(.440f, .262f, .168f), Blood = new(.540f, .165f, .118f), Flush = 1.5f, Spots = .8f, Rough = 1.2f, Beard = 1.0f, Lips = new(.390f, .165f, .130f)
    };
    /// <summary>Kyuzo, 30, a spearman. Broad and open, with a flat nose, high cheeks and thick brows that almost meet.</summary>
    public static Who Kyuzo => new()
    {
        Name = "kyuzo", Seed = 30, Hair = Cut.High, Hairs = 11000, Brow = 2, Loose = 2.4f, Brows = 1300, BrowThick = 2.0f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 4, 0)), (new(62, 82, -90), 26, new(2, -4, 0)), // the skull
            (new(0, -104, 4), 27, new(0, 0, 3)), (new(32, -98, -20), 25, new(6, -1, 2)), (new(48, -82, -50), 27, new(7.5f, -1, 1)), (new(45, -52, -18), 18, new(1.0f, 0, 0)), (new(55, -20, -26), 17, new(5.6f, 2, 4.2f)),
            (new(0, -38, 14), 15, new(0, 1.6f, 1.0f)), (new(0, -14, 8), 12, new(0, 0, -1.6f)), (new(26, 24, 4), 13, new(0, -1.0f, 2.4f)), (new(0, 50, 4), 32, new(0, -2, 0))
        ],
        NoseWide = 1.28f, Bridge = -1.2f, Tip = 1.16f, Lift = .6f, Open = .90f, Under = .9f, Hood = 1.0f, Slant = 1.6f, MouthWide = 1.14f, Corner = .4f, UpperLip = .92f, LowerLip = 1.12f, Uneven = 1.0f, Bony = .95f, Hollow = .05f, Folds = .22f, Lines = .16f, Cords = .8f, Neck = 1.18f, Throat = 3.0f, Ears = 1.06f, Tired = .5f,
        Tone = new(.425f, .248f, .154f), Blood = new(.560f, .175f, .125f), Flush = 1.7f, Spots = .4f, Rough = .8f, Beard = 1.1f, Lips = new(.420f, .175f, .135f)
    };
    /// <summary>Jiro, 16. A narrow face that has begun to be a man's: a chin that is ready, cheeks that are not, and a first shadow on the lip.</summary>
    public static Who Jiro => new()
    {
        Name = "jiro", Seed = 16, Hair = Cut.High, Hairs = 11500, Brow = -2, Loose = 2.6f, Brows = 520, BrowThick = 1.05f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 10, 0)), (new(62, 82, -90), 26, new(-5, -3, 0)), // the skull
            (new(0, -104, 4), 27, new(0, 7, -1)), (new(32, -98, -20), 24, new(-4.5f, 6, 0)), (new(48, -82, -50), 27, new(-4.5f, 4, 0)), (new(45, -52, -18), 19, new(.8f, 2, 2.0f)), (new(55, -20, -26), 17, new(-.6f, 0, 1.0f)),
            (new(0, -34, 10), 13, new(0, .4f, .6f)), (new(30, 24, 4), 14, new(0, .4f, -1.2f)), (new(0, 48, 6), 34, new(0, 0, 1.6f))
        ],
        NoseWide = .94f, Bridge = .4f, Tip = .92f, Lift = .4f, Open = 1.12f, Under = 1.10f, Hood = .85f, Slant = .6f, MouthWide = .92f, Corner = -.4f, Parted = .5f, UpperLip = .96f, LowerLip = 1.04f, Uneven = .7f, Bony = .55f, Hollow = .25f, Folds = .06f, Lines = .02f, Cords = .25f, Neck = .86f, Throat = 1.4f, Ears = 1.16f, Tired = .7f,
        Tone = new(.500f, .308f, .204f), Blood = new(.590f, .200f, .145f), Flush = 1.8f, Spots = .2f, Rough = .5f, Beard = .25f, Lips = new(.470f, .200f, .160f)
    };
    /// <summary>Mosuke, 56, who carries the wounded. A heavy kind face like a loaf, with small deep eyes and a nose that has been frozen and has healed.</summary>
    public static Who Mosuke => new()
    {
        Gaps = true, Crooked = .06f, Name = "mosuke", Seed = 56, Hair = Cut.Short, Hairs = 7000, Brow = 9, Loose = 2.6f, Thick = .9f, Brows = 760, BrowThick = 1.7f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 5, 0)), (new(62, 82, -90), 26, new(2, -4, 0)), // the skull
            (new(0, -104, 4), 26, new(0, 0, 2)), (new(32, -98, -20), 26, new(7, -3, 2)), (new(48, -82, -50), 28, new(8, -3, 1)), (new(44, -46, -13), 20, new(3.0f, -2, 3.0f)), (new(42, -62, -10), 16, new(3.5f, -3, 2)), (new(55, -20, -26), 16, new(4.6f, 0, 3.0f)),
            (new(0, -38, 15), 15, new(.6f, .6f, 4.0f)), (new(0, -14, 8), 12, new(0, 0, .8f)), (new(26, 24, 4), 13, new(0, -1.8f, 4.0f)), (new(0, 50, 4), 32, new(0, -1, 1)), (new(0, -109, -30), 24, new(0, -6, 3))
        ],
        NoseWide = 1.26f, Bridge = .4f, Tip = 1.36f, Lift = -.6f, Open = .66f, Under = 1.25f, Hood = 1.4f, Slant = -2.0f, MouthWide = 1.08f, Corner = -.4f, UpperLip = .60f, LowerLip = .94f, Uneven = 1.3f, Bony = .85f, Hollow = .1f, Folds = 1.15f, Lines = 1.05f, Cords = .9f, Neck = 1.20f, Throat = 2.0f, Ears = 1.20f, Tired = 1.2f,
        Tone = new(.415f, .240f, .150f), Blood = new(.560f, .160f, .115f), Flush = 2.1f, Spots = 1.2f, Rough = 1.35f, Beard = 1.1f, Lips = new(.360f, .160f, .130f)
    };

    /// <summary>Tazu, 50, who carries salt. Square and burnt by the sun, with a neck like a post and the mark of the band across her brow. Two lines beside the mouth come from pressing it shut on a hill.</summary>
    public static Who Tazu => new()
    {
        Name = "tazu", Seed = 51, Hair = Cut.Nape, Hairs = 10000, Brow = 3, Loose = 2.2f, Brows = 620, BrowThick = 1.4f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 5, 0)), (new(62, 82, -90), 26, new(0, -5, 0)), // the skull
            (new(0, -104, 4), 27, new(0, 1.5f, 3.0f)), (new(32, -98, -20), 25, new(6, 0, 2)), (new(48, -82, -50), 27, new(6.5f, 0, 1)), (new(45, -52, -18), 18, new(-1.5f, 0, -2.0f)), (new(55, -20, -26), 17, new(5.0f, 0, 4.4f)),
            (new(0, -38, 14), 15, new(0, 1.0f, .6f)), (new(0, -14, 8), 12, new(0, 0, -1.2f)), (new(26, 24, 4), 13, new(0, -.6f, 2.0f)), (new(0, 46, 6), 30, new(0, -1, -.8f))
        ],
        NoseWide = 1.18f, Bridge = -.6f, Tip = 1.14f, Lift = .4f, Open = .70f, Under = .95f, Hood = 1.2f, Slant = 1.0f, MouthWide = 1.12f, Corner = .2f, UpperLip = .70f, LowerLip = .96f, Uneven = 1.1f, Bony = .95f, Hollow = .4f, Folds = .90f, Lines = .85f, Cords = 1.2f, Neck = 1.20f, Ears = 1.06f,
        Tone = new(.395f, .220f, .132f), Blood = new(.520f, .150f, .098f), Flush = 1.8f, Spots = 1.5f, Rough = 1.25f, Lips = new(.360f, .155f, .118f)
    };
    /// <summary>Kinu, 34, who sells needles. A small pointed face, quick eyes that stand a little close, and a lip that is bitten where the thread runs.</summary>
    public static Who Kinu => new()
    {
        Name = "kinu", Seed = 34, Hair = Cut.Bun, Hairs = 11500, Brow = 0, Loose = 1.6f, Brows = 380, BrowThick = .95f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 8, 0)), (new(62, 82, -90), 26, new(-6, -4, 0)), // the skull
            (new(0, -104, 4), 24, new(0, 2.5f, 3.4f)), (new(32, -98, -20), 24, new(-5.5f, 5, 0)), (new(48, -82, -50), 27, new(-4, 4, 0)), (new(45, -52, -18), 18, new(-1.0f, 0, .6f)), (new(55, -20, -26), 16, new(3.6f, 2, 3.8f)),
            (new(0, -38, 14), 13, new(0, 1.8f, 1.4f)), (new(26, 6, 4), 12, new(-1.0f, 0, .6f)), (new(0, 50, 4), 32, new(0, 2, 1.0f))
        ],
        NoseWide = .92f, Bridge = .2f, Tip = .90f, Lift = 1.8f, Open = 1.0f, Under = .85f, Hood = .9f, Slant = 2.8f, MouthWide = .98f, Corner = 1.6f, UpperLip = .82f, LowerLip = 1.14f, Uneven = 1.3f, Bony = .55f, Hollow = .25f, Folds = .28f, Lines = .24f, Cords = .5f, Neck = .92f, Ears = 1.06f,
        Tone = new(.485f, .300f, .200f), Blood = new(.570f, .185f, .130f), Flush = 1.4f, Spots = 1.6f, Rough = .8f, Lips = new(.450f, .170f, .135f)
    };
    /// <summary>Doan, 58, a poor priest without a temple. A long bony head that was shaved some days ago with a bad knife, hollow cheeks, and lips that count.</summary>
    public static Who Doan => new()
    {
        Gaps = true, Name = "doan", Seed = 58, Hair = Cut.Bare, Hairs = 8000, Brow = 10, Loose = 0, Thick = .7f, Brows = 760, BrowThick = 1.5f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 14, 0)), (new(62, 82, -90), 26, new(-6, -3, 0)), // the skull
            (new(0, -104, 4), 24, new(0, -5, 1.5f)), (new(32, -98, -20), 23, new(-3, -2, 0)), (new(48, -82, -50), 26, new(-3, 0, 0)), (new(45, -52, -18), 18, new(-7.0f, 0, -7.5f)), (new(55, -20, -26), 15, new(4.6f, 1, 5.0f)),
            (new(0, -38, 15), 14, new(-.6f, -.6f, 3.4f)), (new(0, -14, 8), 12, new(0, 0, 2.6f)), (new(26, 24, 4), 13, new(0, -.6f, 4.4f)), (new(56, 24, -36), 18, new(-4, 0, -1.5f)), (new(0, 95, -70), 40, new(0, 7, 0))
        ],
        NoseWide = 1.12f, Bridge = 2.0f, Tip = 1.16f, Lift = -1.4f, Open = .82f, Under = 1.2f, Hood = 1.2f, Slant = -1.4f, MouthWide = 1.10f, Corner = .6f, Parted = .5f, UpperLip = .62f, LowerLip = .86f, Uneven = 1.5f, Bony = 1.1f, Hollow = 1.2f, Folds = 1.15f, Lines = 1.05f, Cords = 1.5f, Neck = .90f, Throat = 4.0f, Ears = 1.30f, Tired = .8f,
        Tone = new(.440f, .262f, .168f), Blood = new(.520f, .165f, .115f), Flush = 1.6f, Spots = 1.1f, Rough = 1.2f, Beard = 1.5f, Lips = new(.370f, .160f, .125f)
    };
    /// <summary>Ine, 66, a widow. A small firm face, round like an apple that has lain through the winter, with brows that ask nothing and eyes that do.</summary>
    public static Who Ine => new()
    {
        Name = "ine", Seed = 66, Hair = Cut.Nape, Hairs = 7000, Brow = 8, Loose = .8f, Thick = .85f, Brows = 200, BrowThick = .8f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 5, 0)), (new(62, 82, -90), 26, new(-2, -6, 0)), // the skull
            (new(0, -104, 5), 23, new(0, 4, 3.5f)), (new(32, -98, -20), 23, new(0, 3, .5f)), (new(48, -82, -50), 26, new(.5f, 3, 0)), (new(45, -52, -18), 18, new(1.0f, -1, -.6f)), (new(54, -18, -22), 16, new(4.2f, 1, 4.4f)),
            (new(0, -38, 14), 13, new(0, .6f, .2f)), (new(0, -14, 8), 12, new(0, 0, -.6f)), (new(0, 48, 6), 32, new(0, 0, 1.6f)), (new(0, -109, -30), 22, new(0, -3, 1))
        ],
        NoseWide = 1.02f, Bridge = -.4f, Tip = 1.0f, Lift = .2f, Open = .74f, Under = .9f, Hood = 1.4f, Slant = -.6f, MouthWide = .92f, Corner = 1.0f, UpperLip = .56f, LowerLip = .74f, Uneven = .9f, Bony = .65f, Hollow = .4f, Folds = 1.10f, Lines = 1.35f, Cords = 1.1f, Neck = .90f, Ears = 1.10f,
        Tone = new(.500f, .322f, .220f), Blood = new(.560f, .185f, .135f), Flush = 1.7f, Spots = 1.3f, Rough = .9f, Lips = new(.390f, .170f, .135f)
    };
    /// <summary>Matahachi, 24, the post runner. Nothing on this face that is not needed: hard cheeks, a wide nose for air, and a mouth that stands open.</summary>
    public static Who Matahachi => new()
    {
        Crooked = .2f, Name = "matahachi", Seed = 24, Hair = Cut.High, Hairs = 11000, Brow = -1, Loose = 3.0f, Brows = 900, BrowThick = 1.5f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 7, 0)), (new(62, 82, -90), 26, new(-5, -5, 0)), // the skull
            (new(0, -104, 4), 25, new(0, -2, 2.6f)), (new(32, -98, -20), 24, new(1.5f, 0, .6f)), (new(48, -82, -50), 26, new(3.5f, 1, 0)), (new(45, -52, -18), 18, new(-5.0f, 0, -4.5f)), (new(55, -20, -26), 16, new(5.0f, 2, 4.8f)),
            (new(0, -38, 14), 15, new(.8f, .8f, 1.6f)), (new(0, -14, 8), 12, new(1.0f, 0, 0)), (new(26, 24, 4), 13, new(0, .6f, 1.8f)), (new(0, 50, 4), 32, new(0, 1, 0))
        ],
        NoseWide = 1.24f, Bridge = .2f, Tip = 1.08f, Lift = 1.2f, Open = 1.0f, Under = .7f, Hood = .85f, Slant = 1.4f, MouthWide = 1.20f, Corner = 1.8f, Parted = 1.0f, UpperLip = .86f, LowerLip = 1.08f, Uneven = 1.2f, Bony = 1.05f, Hollow = .5f, Folds = .22f, Lines = .12f, Cords = 1.2f, Neck = 1.02f, Throat = 2.8f, Ears = 1.20f,
        Tone = new(.385f, .215f, .128f), Blood = new(.560f, .155f, .105f), Flush = 2.2f, Spots = .5f, Rough = .8f, Beard = .7f, Lips = new(.400f, .160f, .122f)
    };
    /// <summary>Sakubei, 75, a farmer from the terraces. A long brown face like a root, no hair on top and white tufts at the sides, and pale rings round eyes that look behind him.</summary>
    public static Who Sakubei => new()
    {
        Gaps = true, Crooked = -.12f, Name = "sakubei", Seed = 75, Hair = Cut.Fold, Hairs = 3800, Brow = 16, Loose = 0, Thick = .7f, Brows = 760, BrowThick = 2.0f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 13, 0)), (new(62, 82, -90), 26, new(-6, -5, 0)), // the skull
            (new(0, -104, 6), 22, new(0, 3, 5.0f)), (new(0, -66, 9), 13, new(0, 1.4f, -4.4f)), (new(22, -66, 5), 12, new(0, 1, -3.4f)), (new(32, -98, -20), 23, new(2, 0, .5f)), (new(48, -82, -50), 26, new(2, 0, 0)), (new(45, -52, -18), 18, new(-6.5f, 0, -7.0f)),
            (new(55, -20, -26), 15, new(5.4f, 0, 5.2f)), (new(0, -38, 15), 15, new(0, -1.4f, 3.6f)), (new(0, -14, 8), 12, new(0, 0, 1.4f)), (new(26, 24, 4), 13, new(0, 0, 5.0f)), (new(56, 24, -36), 18, new(-5, 0, -2)), (new(0, -109, -30), 22, new(0, -4, 2))
        ],
        NoseWide = 1.26f, Bridge = 1.0f, Tip = 1.30f, Lift = -1.4f, Open = .70f, Under = 1.35f, Hood = 1.6f, Slant = -2.4f, MouthWide = 1.10f, Corner = 1.4f, UpperLip = .44f, LowerLip = .66f, Uneven = 1.6f, Bony = 1.05f, Hollow = 1.2f, Folds = 1.50f, Lines = 1.75f, Cords = 1.6f, Neck = .94f, Throat = 3.0f, Ears = 1.42f,
        Tone = new(.370f, .205f, .122f), Blood = new(.500f, .150f, .100f), Flush = 1.6f, Spots = 2.0f, Rough = 1.5f, Beard = .9f, Lips = new(.320f, .145f, .110f)
    };

    /// <summary>Sakon, 47, a man without a master who still speaks as he was taught to at court. A long fine face that has become thin, with a beard of many days that he is ashamed of.</summary>
    public static Who Sakon => new()
    {
        Name = "sakon", Seed = 147, Hair = Cut.High, Hairs = 10500, Brow = 6, Loose = 3.4f, Brows = 560, BrowThick = 1.0f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 13, 0)), (new(62, 82, -90), 26, new(-7, -4, 0)), // the skull
            (new(0, -104, 4), 23, new(0, -4, 2.4f)), (new(32, -98, -20), 23, new(-3.5f, -1, 0)), (new(48, -82, -50), 26, new(-1.5f, 0, 0)), (new(45, -52, -18), 18, new(-6.0f, 0, -6.0f)), (new(55, -20, -26), 15, new(2.6f, 3, 4.6f)),
            (new(0, -38, 15), 13, new(0, .6f, 2.6f)), (new(0, -14, 8), 12, new(0, 0, 3.2f)), (new(26, 24, 4), 13, new(0, .4f, 2.4f)), (new(0, 50, 4), 32, new(0, 3, 0))
        ],
        NoseWide = .92f, Bridge = 2.6f, Tip = .98f, Lift = -1.0f, Open = .84f, Under = 1.15f, Hood = 1.0f, Slant = 1.8f, MouthWide = 1.0f, Corner = .4f, UpperLip = .66f, LowerLip = .84f, Uneven = .8f, Bony = 1f, Hollow = .85f, Folds = .85f, Lines = .70f, Cords = 1.3f, Neck = .94f, Throat = 3.6f, Ears = 1.08f, Tired = 1.0f,
        Tone = new(.450f, .280f, .188f), Blood = new(.500f, .185f, .130f), Flush = .8f, Spots = .5f, Rough = 1.0f, Beard = 1.3f, Lips = new(.360f, .165f, .130f)
    };
    /// <summary>Yahei, 58, who carries the lantern for the two others. Broad and grey, a flat nose, a scar through one brow that he does not speak of, and the patient eyes of somebody who has waited at many doors.</summary>
    public static Who Yahei => new()
    {
        Crooked = .3f, Name = "yahei", Seed = 158, Hair = Cut.High, Hairs = 7600, Brow = 13, Loose = 2.4f, Brows = 700, BrowThick = 1.7f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 4, 0)), (new(62, 82, -90), 26, new(1, -6, 0)), // the skull
            (new(0, -104, 4), 28, new(0, -1, 2.6f)), (new(32, -98, -20), 25, new(6.5f, -2, 2)), (new(48, -82, -50), 28, new(7.0f, -1, 0)), (new(45, -52, -18), 19, new(1.5f, -2, -1.0f)), (new(55, -20, -26), 17, new(4.4f, -1, 3.0f)),
            (new(0, -38, 14), 15, new(1.4f, 0, -1.4f)), (new(0, -14, 8), 12, new(1.2f, 0, -2.2f)), (new(26, 24, 4), 14, new(0, -1.4f, 4.2f)), (new(0, -109, -30), 24, new(0, -5, 3))
        ],
        NoseWide = 1.34f, Bridge = -1.2f, Tip = 1.22f, Lift = -.4f, Open = .72f, Under = 1.3f, Hood = 1.5f, Slant = -1.8f, MouthWide = 1.10f, Corner = .2f, UpperLip = .60f, LowerLip = .92f, Uneven = 1.5f, Bony = 1.05f, Hollow = .5f, Folds = 1.20f, Lines = 1.0f, Cords = 1.0f, Neck = 1.14f, Throat = 1.6f, Ears = 1.24f, Tired = .7f,
        Tone = new(.405f, .232f, .143f), Blood = new(.500f, .155f, .105f), Flush = 1.5f, Spots = 1.3f, Rough = 1.35f, Beard = 1.5f, Lips = new(.340f, .150f, .115f)
    };
    /// <summary>Rintaro, 22, who has never drawn. A clean oval face with clear brows, a few soft hairs on the lip, and a mouth that wants to say sorry.</summary>
    public static Who Rintaro => new()
    {
        Name = "rintaro", Seed = 122, Hair = Cut.High, Hairs = 12500, Brow = -2, Loose = 2.2f, Brows = 620, BrowThick = 1.15f,
        Bone =
        [
            (new(0, 100, -85), 72, new(0, 9, 0)), (new(62, 82, -90), 26, new(-3, -2, 0)), // the skull
            (new(0, -104, 4), 25, new(0, 3, 1.0f)), (new(32, -98, -20), 24, new(-2.5f, 3, 0)), (new(48, -82, -50), 27, new(-2.0f, 3, 0)), (new(45, -52, -18), 18, new(-2.6f, 0, -2.0f)), (new(55, -20, -26), 16, new(1.0f, 1, 1.4f)),
            (new(0, -38, 14), 13, new(0, .6f, 1.2f)), (new(0, -14, 8), 12, new(0, 0, 1.0f)), (new(0, 50, 4), 32, new(0, 2, .8f))
        ],
        NoseWide = .96f, Bridge = 1.0f, Tip = .94f, Lift = .8f, Open = 1.10f, Under = 1.05f, Hood = .8f, Slant = .6f, MouthWide = .94f, Corner = -.4f, Parted = .6f, UpperLip = .96f, LowerLip = 1.06f, Uneven = .6f, Bony = .6f, Hollow = .1f, Folds = .16f, Lines = .06f, Cords = .8f, Neck = .90f, Throat = 2.6f, Ears = 1.12f, Tired = .5f,
        Tone = new(.515f, .330f, .226f), Blood = new(.560f, .205f, .150f), Flush = .9f, Spots = .25f, Rough = .55f, Beard = .22f, Lips = new(.450f, .195f, .155f)
    };

    public static readonly string[] Winter = ["isaku", "tokuji", "koyuki", "kuzuha", "yasu", "shino", "kanbei", "dokai", "toyo", "yuki", "genpachi", "isa", "nami", "haru", "heita", "shichi", "ferryman", "sen", "umeno", "kume", "denzo", "kyubei", "aged", "muneji", "masa", "suga", "priest", "kurobei", "setsu", "yohei", "fuki", "kasaji", "donen", "tenzo", "rosen", "shoan", "eko", "gyoku", "hayato", "kyuzo", "jiro", "mosuke", "tazu", "kinu", "doan", "ine", "matahachi", "sakubei", "sakon", "yahei", "rintaro"];
    public static readonly string[] All = ["oyuki", "chiyo", "tadasuke", "genzo", "otama", "suma", "jinbei", "kichi", "gonta", "sada", "wife", "miller", "suzu", "isaku", "tokuji", "koyuki", "kuzuha", "yasu", "shino", "kanbei", "dokai", "toyo", "yuki", "genpachi", "isa", "nami", "haru", "heita", "shichi", "ferryman", "sen", "umeno", "kume", "denzo", "kyubei", "aged", "muneji", "masa", "suga", "priest", "kurobei", "setsu", "yohei", "fuki", "kasaji", "donen", "tenzo", "rosen", "shoan", "eko", "gyoku", "hayato", "kyuzo", "jiro", "mosuke", "tazu", "kinu", "doan", "ine", "matahachi", "sakubei", "sakon", "yahei", "rintaro"];
    public static Who Of(string name) => Bold.Made(Plain(name));
    static Who Plain(string name) => name switch { "chiyo" => Chiyo, "tadasuke" => Tadasuke, "genzo" => Genzo, "otama" => Otama, "suma" => Suma, "jinbei" => Jinbei, "kichi" => Kichi, "gonta" => Gonta, "sada" => Sada, "wife" => Wife, "miller" => Miller, "suzu" => Suzu, "isaku" => Isaku, "tokuji" => Tokuji, "koyuki" => Koyuki, "kuzuha" => Kuzuha, "yasu" => Yasu, "shino" => Shino, "kanbei" => Kanbei, "dokai" => Dokai, "toyo" => Toyo, "yuki" => Yuki, "genpachi" => Genpachi, "isa" => Isa, "nami" => Nami, "haru" => Haru, "heita" => Heita, "shichi" => Shichi, "ferryman" => Ferryman, "sen" => Sen, "umeno" => Umeno, "kume" => Kume, "denzo" => Denzo, "kyubei" => Kyubei, "aged" => Aged, "muneji" => Muneji, "masa" => Masa, "suga" => Suga, "priest" => Priest, "kurobei" => Kurobei, "setsu" => Setsu, "yohei" => Yohei, "fuki" => Fuki, "sakon" => Sakon, "yahei" => Yahei, "rintaro" => Rintaro, "tazu" => Tazu, "kinu" => Kinu, "doan" => Doan, "ine" => Ine, "matahachi" => Matahachi, "sakubei" => Sakubei, "hayato" => Hayato, "kyuzo" => Kyuzo, "jiro" => Jiro, "mosuke" => Mosuke, "kasaji" => Kasaji, "donen" => Donen, "tenzo" => Tenzo, "rosen" => Rosen, "shoan" => Shoan, "eko" => Eko, "gyoku" => Gyoku, _ => Oyuki };
}
