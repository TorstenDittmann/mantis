using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Cutscene;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>Every cutscene of the game. Long lenses, a reason for every cut, and back to the sword soon.</summary>
internal static class Cutscenes
{
    private static readonly Vector3 Start = Stages[0].Feet, IlieMark = new(0, 0, 8), WardMark = new(0, 0, 21);
    private static TimelineClip<Card> Show(int start, int length, string large, string? small = null, bool low = false) => new(new(large, small, low), start, length) { FadeIn = 40, FadeOut = 40 };
    private static TimelineCurve<float> Dark(params (int Tick, float Value)[] keys) => TimelineCurve.Of([.. keys.Select(k => new TimelineKey<float>(k.Tick, k.Value))]);
    // Close to the knight. Eye and target are measured from his feet on a man of plain size, so the picture holds however tall he is.
    private static readonly float Tall = Swordsman.Kind.Scale;
    private static CameraPose By(Vector3 feet, Vector3 eye, Vector3 target, float degrees) => Lens(feet + eye * Tall, feet + target * Tall, degrees);

    // The cuts of the opening. The knight tells it, so they follow his recordings, and the music in Art/sound/Score.cs follows them.
    private const int Brow = 1160, Road = 1330, Look = 2070, Behind = 2420, Free = 2720;

    /// <summary>The oath, the word that was struck from it, and the road.</summary>
    public static readonly Cutscene Opening = new("opening", Free + 80, new TimelineCue(24, "chisel") { Cosmetic = true }, new(66, "chisel") { Cosmetic = true }, new(108, "chisel") { Cosmetic = true }, new(Behind + 140, "howl") { Cosmetic = true })
    {
        Shots = new(
            // Black, with the oath on it, then the brow of the helmet: the word that somebody struck out, and the last one.
            Rail(0, Brow, By(Start, new(.58f, 1.74f, -1.28f), new(.08f, 1.665f, 0), 25), By(Start, new(.32f, 1.74f, -1.28f), new(.05f, 1.69f, 0), 20.5f), CameraEase.Linear),
            Rail(Brow, Road, By(Start, new(-.24f, 1.73f, -1.28f), new(-.04f, 1.69f, 0), 21), By(Start, new(-.38f, 1.73f, -1.24f), new(-.05f, 1.69f, 0), 20.5f), CameraEase.Linear),
            // A man on a road, and what sits above it.
            Rail(Road, Look, Lens(new(2.6f, RoadLow + .9f, 171.2f), new(3.4f, 7, -30), 41), Lens(new(2.3f, RoadLow + .9f, 169.6f), new(-4, 9, -30), 40)),
            // He looks up.
            Rail(Look, Behind, By(Start, new(-.86f, 1.48f, -1.08f), new(.03f, 1.66f, 0), 25), By(Start, new(-.80f, 1.45f, -1.14f), new(.03f, 1.68f, 0), 24), CameraEase.Linear),
            // Low behind him, and the road is the player's.
            Rail(Behind, Free, By(Start, new(-.9f, .42f, 3.4f), new(.9f, 2.6f, -6), 46), By(Start, new(-.4f, 1.0f, 3.5f), new(.5f, 2.2f, -6), 48)),
            TimelineShot.Live(Free, 80)),
        Speech = Say((130, "opening-oath"), (448, "opening-means"), (712, "opening-sworn"), (1186, "opening-siege"), (1690, "opening-house"), (2100, "opening-word")),
        Cards = new(Show(20, 665, Script.Oath, Script.OathMeans), Show(700, 474, Script.Opening[0], low: true), Show(1176, 500, Script.Opening[1], low: true),
            Show(1680, 390, Script.Opening[2], low: true), Show(2090, 360, Script.Opening[3], low: true)),
        // The oath is said in the dark. What it means brings the light.
        Black = Dark((0, 1), (440, 1), (600, 0), (Road - 25, 0), (Road - 2, 1), (Road + 2, 1), (Road + 60, 0)),
        // The last word of the oath lies on the side that the moon does not reach.
        Lamps = t => t is >= Brow and < Road ? [LocalLight.Point(Start + new Vector3(-1.5f, 2.5f, -1.9f), new Vector3(3.0f, 3.9f, 5.6f), 6, true) with { Scatter = 0 }] : [],
        Focus = t => t < Brow ? (1.22f * Tall, .012f) : t < Road ? (1.19f * Tall, .012f) : t is >= Look and < Behind ? (1.30f * Tall, .012f) : (40, 0),
        Play = (hand, t) =>
        {
            // He comes up the road into the picture, slowly, and stops where he can see it all.
            if (t is 0 or Look) hand.Put(hand.Hero, Start, MathF.PI); if (t == Road) hand.Put(hand.Hero, Start + new Vector3(0, 0, 2.6f), MathF.PI);
            if (t is > Road + 15 and < Look) hand.Walk(hand.Hero, Start, face: Start - Vector3.UnitZ * 9, share: .62f); else hand.Stand(hand.Hero);
            if (t < Road) hand.Do(hand.Hero, Gestures.Upright, t);
            if (t >= Look) hand.Do(hand.Hero, Gestures.LookUp, t - Look - 30, 1 - Stagehand.Ease(Behind + 40, Behind + 280, t));
        },
        End = hand => hand.Put(hand.Hero, Start, MathF.PI),
    };

    /// <summary>Rest at a brazier: down on one knee, the sword as a cross, and the fire climbs. It fits any brazier.</summary>
    public static Cutscene Resting(World world, string name, Vector3 fire, float yaw)
    {
        var ahead = Turn.Heading(yaw); var mark = fire - ahead * 1.5f; var side = new Vector3(ahead.Z, 0, -ahead.X);
        // Across the fire, or beside it when it stands in a corner, on the side that has room for a camera.
        var chest = mark + Vector3.UnitY * .98f; var eyes = new Vector2[] { new(.75f, 1.15f), new(.75f, -1.15f), new(-.1f, 1.35f), new(-.1f, -1.35f), new(-.6f, 1.6f), new(-.6f, -1.6f) }.Select(e => fire + ahead * e.X + side * e.Y + Vector3.UnitY * .92f).ToArray();
        var eye = eyes.FirstOrDefault(e => !Clash.Wall(world.Level, chest, chest, e + (e - chest) * .1f, out _, out _, out _), eyes[0]);
        return new("rest", 330, new TimelineCue(118, "rest") { Cosmetic = true })
        {
            // His head stays in the picture while he goes down, and when he rises.
            Shots = new(TimelineShot.Move(0, new(0, Lens(eye, chest + Vector3.UnitY * .58f, 40)), new(44, Lens(eye, chest + Vector3.UnitY * .46f, 36)), new(112, Lens(eye - ahead * .04f, chest, 32)), new(206, Lens(eye - ahead * .10f + Vector3.UnitY * .04f, chest, 30)), new(250, Lens(eye - ahead * .12f + Vector3.UnitY * .05f, chest + Vector3.UnitY * .52f, 35))), TimelineShot.Live(250, 80)),
            Focus = _ => (Vector3.Distance(eye, chest), .012f), Bars = false,
            Play = (hand, t) =>
            {
                // From the far side of the fire he would never get there. The cut hides that he begins the last step before it.
                if (t == 0 && Vector3.Distance(hand.Hero.Feet, mark) > .9f) hand.Put(hand.Hero, mark - ahead * .75f, yaw);
                if (t < 60) hand.Walk(hand.Hero, mark, face: fire); else hand.Stand(hand.Hero, fire);
                if (t < 210) hand.Do(hand.Hero, Gestures.Kneel, t - 34, Stagehand.Ease(20, 40, t)); else hand.Do(hand.Hero, Gestures.Rise, t - 210, 1 - Stagehand.Ease(290, 326, t));
            },
            End = hand => hand.Put(hand.Hero, mark, yaw),
        };
    }

    /// <summary>The figure on the throne of rock, and a voice.</summary>
    public static readonly Cutscene Castle = new("castle", 560, new TimelineCue(40, "wind") { Cosmetic = true })
    {
        Shots = new(
            // The whole seat of the lord, then what looks down from it.
            Rail(0, 200, Lens(new(.9f, -8.6f, 139), new(36, 8, -50), 46), Lens(new(.9f, -8.4f, 137.6f), new(40, 12, -50), 44)),
            Rail(200, 560, Lens(new(1, -8, 138), new(85, 46, -120), 26), Lens(new(1, -8, 138), new(92, 66, -130), 17), CameraEase.Linear),
            TimelineShot.Live(559)),
        Speech = Say((60, "castle-1"), (205, "castle-2")),
        Play = (hand, t) => hand.Stand(hand.Hero),
    };

    /// <summary>The gate comes down behind the knight.</summary>
    public static readonly Cutscene Gate = new("gate", 400, new TimelineCue(26, "portcullis-fell"))
    {
        Shots = new(
            Still(0, new(1.55f, .5f, 34.6f), new(-.3f, 2.3f, 41), 44),
            Rail(92, 400, Lens(new(-1.3f, 1.62f, 33.4f), new(.3f, 1.62f, 37.5f), 30), Lens(new(-1.2f, 1.62f, 33.7f), new(.3f, 1.62f, 37.5f), 29)),
            TimelineShot.Live(399)),
        Speech = Say((110, "gate-1")),
        Play = (hand, t) => hand.Walk(hand.Hero, new(.2f, 0, 36.4f), Pace.Walk, t > 40 ? new Vector3(0, 0, 60) : null),
        End = hand => hand.Put(hand.Hero, new(.2f, 0, 36.4f), MathF.PI),
    };

    /// <summary>A brother at his post asks for the word that is no longer there.</summary>
    public static readonly Cutscene Ilie = new("ilie", 900, new TimelineCue(755, "ilie-met"))
    {
        Shots = new(
            // Over the knight's shoulder: a shape in the snow that could be a grave.
            Rail(0, 200, Lens(WardMark + new Vector3(.86f, 1.90f, 2.8f), IlieMark + new Vector3(0, 1.0f, 0), 30), Lens(WardMark + new Vector3(.74f, 1.88f, 2.35f), IlieMark + new Vector3(0, 1.0f, 0), 28)),
            Still(200, IlieMark + new Vector3(-1.5f, 1.15f, 2.6f), IlieMark + new Vector3(.1f, 1.53f, 0), 27),
            // The brow, where the word was.
            Rail(370, 615, By(WardMark, new(.62f, 1.75f, -1.16f), new(.06f, 1.67f, 0), 24), By(WardMark, new(.54f, 1.75f, -1.14f), new(.05f, 1.69f, 0), 21), CameraEase.Linear),
            // From the snow up along the sword, while he takes it out.
            Rail(615, 767, Lens(IlieMark + new Vector3(.95f, .32f, 1.9f), IlieMark + new Vector3(-.10f, 1.33f, 0), 42), Lens(IlieMark + new Vector3(.80f, .42f, 1.75f), IlieMark + new Vector3(-.08f, 1.47f, 0), 41), CameraEase.Linear),
            // Over his shoulder: one man in the gate, and the way back is shut.
            Rail(767, 900, Lens(IlieMark + new Vector3(.95f, 1.62f, -2.5f), WardMark + new Vector3(-.35f, 1.35f, 0), 27), Lens(IlieMark + new Vector3(1.05f, 1.66f, -2.9f), WardMark + new Vector3(-.35f, 1.40f, 0), 27), CameraEase.Linear),
            TimelineShot.Live(899)),
        Speech = Say((90, "ilie-1"), (380, "ilie-2"), (655, "ilie-3")),
        Focus = t => t is >= 200 and < 370 ? (3.0f, .010f) : t is >= 370 and < 615 ? (1.16f * Tall, .012f) : t is >= 615 and < 767 ? (2.1f, .008f) : (40, 0),
        // The moon stands behind him, so a cold rim and the warmth of the torches draw him out of the dark.
        Lamps = t => t is >= 200 and < 370 || t >= 615 ? [
            LocalLight.Point(IlieMark + new Vector3(1.7f, 2.9f, -1.9f), new Vector3(5.2f, 7.4f, 12) * (t < 370 ? 1.6f : .85f), 7, true) with { Scatter = 0 },
            LocalLight.Point(IlieMark + new Vector3(-2.4f, 1.5f, 1.2f), new Vector3(7.5f, 3.3f, 1.1f) * .8f, 6, true) with { Scatter = 0 }] : [],
        Play = (hand, t) =>
        {
            var ilie = hand.Find("ilie"); if (t == 0) hand.Put(hand.Hero, WardMark + new Vector3(0, 0, 2.6f), MathF.PI); if (t < 360) hand.Walk(hand.Hero, WardMark, face: IlieMark); else hand.Stand(hand.Hero, IlieMark); if (t is >= 370 and < 615) hand.Do(hand.Hero, Gestures.Upright, t); if (t == 0) hand.Put(ilie, IlieMark, 0); hand.Stand(ilie);
            // The voice comes out of a shape that does not move. Then the head rises, and much later the sword.
            if (t < 215) hand.Do(ilie, Gestures.Watch, t); else hand.Do(ilie, Gestures.Wake, t < 645 ? Math.Min(t - 215, 118) : 120 + t - 645, 1 - Stagehand.Ease(870, 898, t)); if (ilie != null) ilie.Ready = t > 755;
        },
        End = hand => { hand.Put(hand.Hero, WardMark, MathF.PI); hand.Put(hand.Find("ilie"), IlieMark, 0); },
    };

    /// <summary>The doors of the hall open by themselves.</summary>
    public static readonly Cutscene Doors = new("doors", 330, new TimelineCue(90, "hall-open"))
    {
        Shots = new(
            Rail(0, 330, Lens(new(0, 1.0f, -27), new(0, 2.6f, -40), 34), Lens(new(0, 1.0f, -29.5f), new(0, 3.4f, -44), 34)),
            TimelineShot.Live(329)),
        Speech = Say((30, "doors-1")),
        Play = (hand, t) => { if (t == 0) hand.Put(hand.Hero, new(.80f, 0, -33.6f), MathF.PI); hand.Stand(hand.Hero, new(0, 0, -44)); },
        End = hand => hand.Put(hand.Hero, new(.80f, 0, -33.6f), MathF.PI),
    };

    /// <summary>Where he stands before he comes down, on the edge of his dais, and where the knight waits for him.</summary>
    private static readonly Vector3 LordRises = Layout.Throne + new Vector3(0, 0, 2.7f), Kept = new(0, HallFloor, -66);

    /// <summary>He sits. His shadow already stands.</summary>
    public static readonly Cutscene Throne = new("throne", 1520, new(430, "shadow-stands"), new(860, "radu-stands"), new(1516, "radu-risen"))
    {
        Shots = new(
            Rail(0, 330, Lens(new(2.9f, HallFloor + .55f, -56.5f), new(-1.2f, HallFloor + 6.4f, -97), 36), Lens(new(2.3f, HallFloor + .55f, -60.5f), new(-.8f, HallFloor + 5.2f, -97), 34)),
            Still(330, Layout.Throne + new Vector3(-2.2f, 1.75f, 5.2f), Layout.Throne + new Vector3(.08f, 1.33f, 0), 25),
            // The wall behind the throne. Nobody stands there.
            Rail(560, 760, Lens(new(5.5f, HallFloor + 2, -86), new(-5.4f, HallFloor + 5, -99.5f), 34), Lens(new(5.5f, HallFloor + 2, -86), new(-5.4f, HallFloor + 7.5f, -99.5f), 34)),
            Rail(760, 1085, Lens(Layout.Throne + new Vector3(.9f, .5f, 4.4f), Layout.Throne + new Vector3(0, 1.3f, 0), 34), Lens(Layout.Throne + new Vector3(.9f, .5f, 4.4f), Layout.Throne + new Vector3(0, 2.1f, 0), 34)),
            // The one he speaks to answers.
            Rail(1085, 1235, By(Kept, new(-.80f, 1.50f, -1.20f), new(.02f, 1.655f, 0), 26.5f), By(Kept, new(-.74f, 1.50f, -1.14f), new(.02f, 1.665f, 0), 25.5f), CameraEase.Linear),
            // From below, where the window stands behind his crown.
            Rail(1235, 1520, Lens(new(0, HallFloor + .45f, -86.4f), new(0, HallFloor + 4.6f, -96), 53), Lens(new(0, HallFloor + .50f, -89.6f), new(0, HallFloor + 4.5f, -96), 60)),
            TimelineShot.Live(1519)),
        Speech = Say((80, "hall-1"), (365, "hall-2"), (735, "hall-3"), (1098, "hall-answer"), (1255, "hall-4")),
        Focus = t => t is >= 330 and < 560 ? (5.6f, .010f) : t is >= 760 and < 1085 ? (4.4f, .006f) : t is >= 1085 and < 1235 ? (1.36f * Tall, .010f) : (40, 0),
        Play = (hand, t) =>
        {
            var radu = hand.Find("radu"); hand.Walk(hand.Hero, Kept, face: Layout.Throne); if (t == 0) hand.Put(radu, Layout.Throne, 0);
            if (t == 1084) hand.Put(radu, LordRises, 0); hand.Stand(radu); if (radu != null) radu.Ready = t > 1490;
            if (t < 780) hand.Do(radu, Gestures.Throned, t); else if (t < 1084) hand.Do(radu, Gestures.Ascend, t - 780); else hand.Do(radu, Gestures.Unfold, Math.Max(0, t - 1235), 1 - Stagehand.Ease(1485, 1518, t));
        },
        End = hand => { hand.Put(hand.Hero, Kept, MathF.PI); hand.Put(hand.Find("radu"), LordRises, 0); },
    };

    // The hall lies in ruins by now, in a heap that nobody can foresee. The end of the story is played in the choir, where it is lowest, and the
    // stones between a mark and its camera are carried away on the cut. Cameras in the nave look over the rest.
    private static readonly Vector3 LordMark = new(0, HallFloor, -88.4f), KnightMark = new(-1.03f, HallFloor, -87.04f), Duel = new(-1.6f, HallFloor, -84.6f);
    private static readonly float KnightYaw = MathF.Atan2(LordMark.X - KnightMark.X, LordMark.Z - KnightMark.Z), DuelYaw = MathF.Atan2(LordMark.X - Duel.X, LordMark.Z - Duel.Z);
    private static readonly CameraPose Beside = Lens(new(0, HallFloor + 2.7f, -78.5f), new(-.4f, HallFloor + 2.1f, -90), 36), Above = Lens(new(0, HallFloor + 6.8f, -58), new(0, HallFloor + 6.6f, -98), 40);

    /// <summary>The last pillar takes the roof with it, and there is a morning behind it.</summary>
    public static readonly Cutscene Dawn = new("dawn", 560, new(0, "dawn"), new(556, "radu-burns"))
    {
        Shots = new(
            Rail(0, 230, Lens(new(3, HallFloor + 2.7f, -61), new(0, 11, -92), 48), Lens(new(3, HallFloor + 2.7f, -61), new(0, 15, -98), 44)),
            // He looks into it. It is on his face before it is in his words.
            Rail(230, 560, Lens(LordMark + new Vector3(1.5f, 1.25f, -3.1f), LordMark + new Vector3(0, 1.78f, 0), 30), Lens(LordMark + new Vector3(1.1f, 1.35f, -2.5f), LordMark + new Vector3(0, 1.82f, 0), 28)),
            TimelineShot.Live(559)),
        Speech = Say((180, "dawn-1"), (340, "dawn-2")),
        Focus = t => t is >= 230 and < 559 ? (3.2f, .008f) : (40, 0),
        Lamps = t => t is < 230 or >= 559 ? [] : [Sunrise(new(-1.5f, 3.4f, -5.2f), 190, (float)t), Sunrise(new(.35f, 2.5f, -4.2f), 90, (float)t)],
        Play = (hand, t) =>
        {
            var radu = hand.Find("radu"); if (t == 229) { hand.Room(LordMark, LordMark + new Vector3(1.5f, 0, -3.1f)); hand.Room(LordMark, Duel, 1); hand.Put(radu, LordMark, MathF.PI); hand.Put(hand.Hero, Duel, DuelYaw); }
            hand.Stand(hand.Hero, t < 229 ? new Vector3(0, 0, -99) : LordMark); hand.Stand(radu, new(0, 0, -99)); if (radu != null) radu.Ready = t is < 229 or > 520; if (t >= 229) hand.Do(radu, Gestures.LookUp, t - 236, 1 - Stagehand.Ease(520, 556, t));
        },
        End = hand => { hand.Room(LordMark, Duel, 1); hand.Put(hand.Hero, Duel, DuelYaw); hand.Put(hand.Find("radu"), LordMark, MathF.Atan2(Duel.X - LordMark.X, Duel.Z - LordMark.Z)); },
    };

    // Morning light on the lord. It comes over the sill and climbs from his breast to his brow.
    private static LocalLight Sunrise(Vector3 from, float strength, float t)
    {
        float up = Turn.Smooth(236, 390, t); var way = new Vector3(0, 1.05f + .72f * up, 0) - from;
        return LocalLight.Spot(LordMark + from, new Vector3(1, .56f, .19f) * (strength * (.06f + .94f * up)), 11, Vector3.Normalize(way), .10f, .24f, true) with { Scatter = .01f };
    }

    /// <summary>The knight does it.</summary>
    public static readonly Cutscene Mercy = new("mercy", 1300, new(366, "swing") { Cosmetic = true }, new(370, "radu-freed"), new(372, "ash") { Cosmetic = true }, new(1296, "freed"))
    {
        Shots = new(
            // Both faces, lit by the window they look at.
            Rail(0, 262, Lens(LordMark + new Vector3(.35f, 1.40f, -3.7f), LordMark + new Vector3(-.50f, 1.28f, .4f), 29.5f), Lens(LordMark + new Vector3(.25f, 1.42f, -3.4f), LordMark + new Vector3(-.50f, 1.33f, .4f), 28), CameraEase.Linear),
            // Black against the morning.
            Still(262, LordMark + new Vector3(2.6f, .85f, 5.4f), LordMark + new Vector3(-.45f, 1.75f, .3f), 42),
            Rail(500, 1300, Beside, Above)),
        Speech = Say((50, "mercy-1"), (790, "end-mercy")),
        Cards = new(Show(720, 430, Script.EndMercy, Script.EndMercyMeans)),
        Black = Dark((0, 0), (1180, 0), (1290, 1)),
        Play = (hand, t) => { if (t == 0) { hand.Room(LordMark, LordMark + new Vector3(.35f, 0, -3.7f)); hand.Room(KnightMark, LordMark, 1); hand.Room(LordMark, LordMark + new Vector3(2.6f, 0, 5.4f)); hand.Put(hand.Find("radu"), LordMark, MathF.PI); hand.Put(hand.Hero, KnightMark, KnightYaw); } hand.Stand(hand.Hero); hand.Do(hand.Hero, Gestures.Relieve, t - 184, Stagehand.Ease(150, 184, t)); hand.Do(hand.Find("radu"), Gestures.Kneel, 120); hand.Burn(hand.Find("radu"), 370, 500, t); },
    };

    /// <summary>The knight kneels down beside him and watches the sun come up.</summary>
    public static readonly Cutscene Sun = new("sun", 1420, new(620, "ash") { Cosmetic = true }, new(700, "radu-freed"), new(1416, "freed"))
    {
        Shots = new(
            // Side by side at last, from the window that they look at.
            Rail(0, 380, Lens(LordMark + new Vector3(-.34f, 1.40f, -3.8f), LordMark + new Vector3(-.56f, 1.27f, .1f), 32), Lens(LordMark + new Vector3(-.46f, 1.24f, -3.5f), LordMark + new Vector3(-.58f, 1.13f, .1f), 31)),
            // The two shadows on the floor, side by side, and one of them has only now learnt to follow.
            Rail(380, 720, Lens(LordMark + new Vector3(.2f, 2.4f, 6.4f), LordMark + new Vector3(-.45f, .5f, 0), 34), Lens(LordMark + new Vector3(.2f, 2.0f, 6.8f), LordMark + new Vector3(-.45f, 1.0f, 0), 34)),
            Rail(720, 1420, Beside, Above)),
        Speech = Say((60, "sun-1"), (400, "sun-2"), (960, "end-sun")),
        Cards = new(Show(900, 380, Script.EndSun, Script.EndSunMeans)),
        Black = Dark((0, 0), (1300, 0), (1410, 1)),
        Play = (hand, t) => { if (t == 0) { hand.Room(LordMark, LordMark + new Vector3(-.30f, 0, -3.8f)); hand.Room(LordMark, LordMark + new Vector3(-1.22f, 0, .1f), 1); hand.Room(LordMark + new Vector3(-.4f, 0, 0), LordMark + new Vector3(0, 0, 4)); hand.Put(hand.Find("radu"), LordMark, MathF.PI); hand.Put(hand.Hero, LordMark + new Vector3(-1.22f, 0, .1f), MathF.PI); } hand.Stand(hand.Hero); hand.Do(hand.Hero, Gestures.Kneel, t - 170, Stagehand.Ease(150, 174, t)); hand.Do(hand.Find("radu"), Gestures.Kneel, 120); hand.Burn(hand.Find("radu"), 600, 860, t); },
    };

    public static readonly Cutscene[] All = [Opening, Castle, Gate, Ilie, Doors, Throne, Dawn, Mercy, Sun];

    /// <summary>What stands behind the title: the pass, the snow and the castle.</summary>
    public static CameraPose Title(double tick)
    {
        float t = (float)(tick / 60), breath = MathF.Sin(t * .11f);
        return Lens(new(2.2f + .3f * breath, RoadLow + 1.4f, 167.4f), new(11 + .5f * breath, 17, -28), 40);
    }
}
