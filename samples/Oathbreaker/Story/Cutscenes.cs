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
    private static CameraPose Head(Vector3 feet, Vector3 eye, float degrees, float lift = 1.68f) => Lens(feet + eye, feet + new Vector3(0, lift, 0), degrees);

    /// <summary>The oath, the word that was struck from it, and the road.</summary>
    public static readonly Cutscene Opening = new("opening", 1980, new TimelineCue(60, "chisel") { Cosmetic = true }, new(130, "chisel") { Cosmetic = true }, new(196, "chisel") { Cosmetic = true }, new(1700, "howl") { Cosmetic = true })
    {
        Shots = new(
            // Black, with the oath on it, then the brow of the helmet from the struck word to the last one.
            Rail(0, 760, Head(Start, new(-.26f, 1.80f, -.62f), 15, 1.752f), Head(Start, new(.30f, 1.79f, -.60f), 15, 1.752f)),
            // Far off on a long lens: a man on a road, and what sits above it.
            Rail(760, 1300, Lens(new(3.4f, RoadLow + 1.1f, 187), new(-6, 13, 40), 26), Lens(new(3.4f, RoadLow + 1.1f, 183), new(-6, 16, 40), 25)),
            // He looks up.
            Still(1300, Start + new Vector3(-1.5f, 1.42f, -2.3f), Start + new Vector3(.12f, 1.62f, 0), 24),
            // Low behind him, and the road is the player's.
            Rail(1560, 1900, Lens(Start + new Vector3(.7f, .42f, 3.4f), Start + new Vector3(0, 2.4f, -6), 46), Lens(Start + new Vector3(.4f, 1.0f, 3.5f), Start + new Vector3(0, 2.0f, -6), 48)),
            TimelineShot.Live(1900, 80)),
        Cards = new(Show(40, 230, Script.Oath, Script.OathMeans), Show(300, 270, Script.Opening[0], low: true), Show(590, 300, Script.Opening[1], low: true),
            Show(940, 250, Script.Opening[2], low: true), Show(1320, 230, Script.Opening[3], low: true)),
        Black = Dark((0, 1), (270, 1), (390, 0), (735, 0), (758, 1), (762, 1), (820, 0)),
        Focus = t => t < 760 ? (.62f, .022f) : t is >= 1300 and < 1560 ? (2.7f, .014f) : (40, 0),
        Play = (hand, t) => { if (t == 0) hand.Put(hand.Hero, Start, MathF.PI); hand.Stand(hand.Hero); },
        End = hand => hand.Put(hand.Hero, Start, MathF.PI),
    };

    /// <summary>The figure on the throne of rock, and a voice.</summary>
    public static readonly Cutscene Castle = new("castle", 420, new TimelineCue(40, "wind") { Cosmetic = true })
    {
        Shots = new(Rail(0, 420, Lens(new(-1.2f, RoadLow + 7.6f, 126), new(-9, 44, -60), 24), Lens(new(-1.2f, RoadLow + 7.6f, 126), new(-9, 50, -60), 20)), TimelineShot.Live(419)),
        Speech = Say((60, "castle-1"), (210, "castle-2")),
        Play = (hand, t) => hand.Stand(hand.Hero),
    };

    /// <summary>The gate comes down behind the knight.</summary>
    public static readonly Cutscene Gate = new("gate", 250, new TimelineCue(26, "portcullis-fell"))
    {
        Shots = new(
            Still(0, new(1.55f, .5f, 34.6f), new(-.3f, 2.3f, 41), 44),
            Rail(92, 250, Lens(new(-1.3f, 1.62f, 33.4f), new(.3f, 1.62f, 37.5f), 30), Lens(new(-1.2f, 1.62f, 33.7f), new(.3f, 1.62f, 37.5f), 29)),
            TimelineShot.Live(249)),
        Speech = Say((110, "gate-1")),
        Play = (hand, t) => hand.Walk(hand.Hero, new(.2f, 0, 36.4f), Pace.Walk, t > 40 ? new Vector3(0, 0, 60) : null),
        End = hand => hand.Put(hand.Hero, new(.2f, 0, 36.4f), MathF.PI),
    };

    /// <summary>A brother at his post asks for the word that is no longer there.</summary>
    public static readonly Cutscene Ilie = new("ilie", 830, new(700, "ilie-met"), new(560, "draw") { Cosmetic = true })
    {
        Shots = new(
            // Over the knight's shoulder: a shape in the snow that could be a grave.
            Rail(0, 200, Lens(WardMark + new Vector3(.75f, 1.75f, 2.4f), IlieMark + new Vector3(0, 1.0f, 0), 30), Lens(WardMark + new Vector3(.62f, 1.72f, 1.9f), IlieMark + new Vector3(0, 1.0f, 0), 28)),
            Still(200, IlieMark + new Vector3(-1.5f, 1.15f, 2.6f), IlieMark + new Vector3(.1f, 1.45f, 0), 27),
            Still(370, WardMark + new Vector3(.9f, 1.66f, -2.0f), WardMark + new Vector3(-.05f, 1.70f, 0), 20),
            // Both of them, far apart, under the chapel.
            Rail(560, 830, Lens(new(13, 1.0f, 17.5f), new(0, 1.9f, 13.5f), 40), Lens(new(12, 1.0f, 17), new(0, 1.8f, 13.5f), 40)),
            TimelineShot.Live(829)),
        Speech = Say((90, "ilie-1"), (380, "ilie-2"), (600, "ilie-3")),
        Play = (hand, t) => { hand.Walk(hand.Hero, WardMark, face: IlieMark); if (t == 0) hand.Put(hand.Find("ilie"), IlieMark, 0); hand.Stand(hand.Find("ilie"), hand.Hero.Feet); },
        End = hand => { hand.Put(hand.Hero, WardMark, MathF.PI); hand.Put(hand.Find("ilie"), IlieMark, 0); },
    };

    /// <summary>The doors of the hall open by themselves.</summary>
    public static readonly Cutscene Doors = new("doors", 330, new TimelineCue(90, "hall-open"))
    {
        Shots = new(
            Rail(0, 330, Lens(new(0, 1.0f, -27), new(0, 2.6f, -40), 34), Lens(new(0, 1.0f, -29.5f), new(0, 3.4f, -44), 34)),
            TimelineShot.Live(329)),
        Speech = Say((30, "doors-1")),
        Play = (hand, t) => hand.Stand(hand.Hero, new(0, 0, -44)),
    };

    /// <summary>He sits. His shadow already stands.</summary>
    public static readonly Cutscene Throne = new("throne", 1240, new(430, "shadow-stands"), new(860, "radu-stands"), new(1236, "radu-risen"))
    {
        Shots = new(
            Rail(0, 330, Lens(new(0, HallFloor + .9f, -52.5f), new(0, HallFloor + 5.4f, -97), 34), Lens(new(0, HallFloor + .9f, -57), new(0, HallFloor + 4.6f, -97), 32)),
            Still(330, Layout.Throne + new Vector3(-2.2f, 1.7f, 5.2f), Layout.Throne + new Vector3(0, 1.55f, 0), 24),
            // The wall behind the throne. Nobody stands there.
            Rail(560, 760, Lens(new(5.5f, HallFloor + 2, -86), new(-7, HallFloor + 5, -99.5f), 34), Lens(new(5.5f, HallFloor + 2, -86), new(-7, HallFloor + 7.5f, -99.5f), 34)),
            Rail(760, 1000, Lens(Layout.Throne + new Vector3(.9f, .5f, 4.4f), Layout.Throne + new Vector3(0, 1.3f, 0), 34), Lens(Layout.Throne + new Vector3(.9f, .5f, 4.4f), Layout.Throne + new Vector3(0, 2.1f, 0), 34)),
            Rail(1000, 1240, Lens(new(-10.5f, HallFloor + 1.2f, -75), new(0, HallFloor + 2.4f, -80), 46), Lens(new(-9.8f, HallFloor + 1.2f, -75.4f), new(0, HallFloor + 2.4f, -80), 46)),
            TimelineShot.Live(1239)),
        Speech = Say((120, "hall-1"), (340, "hall-2"), (680, "hall-3"), (1010, "hall-4")),
        Play = (hand, t) => { hand.Walk(hand.Hero, new(0, HallFloor, -66), face: Layout.Throne); if (t == 0) hand.Put(hand.Find("radu"), Layout.Throne, 0); if (t < 900) hand.Stand(hand.Find("radu")); else hand.Walk(hand.Find("radu"), new(0, HallFloor, -88)); },
        End = hand => { hand.Put(hand.Hero, new(0, HallFloor, -66), MathF.PI); hand.Put(hand.Find("radu"), new(0, HallFloor, -88), 0); },
    };

    /// <summary>The last pillar takes the roof with it, and there is a morning behind it.</summary>
    public static readonly Cutscene Dawn = new("dawn", 560, new(0, "dawn"), new(556, "radu-burns"))
    {
        Shots = new(
            Rail(0, 230, Lens(new(3, HallFloor + .7f, -60), new(0, 11, -92), 48), Lens(new(3, HallFloor + .7f, -60), new(0, 15, -98), 44)),
            Still(230, new(-3.2f, HallFloor + 1.7f, -79), new(.4f, HallFloor + 1.9f, -86), 26),
            TimelineShot.Live(559)),
        Speech = Say((180, "dawn-1"), (340, "dawn-2")),
        Play = (hand, t) => { hand.Stand(hand.Hero, new(0, 0, -99)); hand.Stand(hand.Find("radu"), new(0, 0, -99)); },
    };

    /// <summary>The knight does it.</summary>
    public static readonly Cutscene Mercy = new("mercy", 1300, new(300, "swing") { Cosmetic = true }, new(318, "radu-freed"), new(1296, "freed"))
    {
        Shots = new(
            Still(0, new(-3.4f, HallFloor + 1.1f, -82), new(0, HallFloor + 1.4f, -86), 34),
            Still(300, new(9, HallFloor + .8f, -78), new(0, HallFloor + 2.2f, -87), 30),
            Rail(520, 1300, Lens(new(0, HallFloor + 1.3f, -60), new(0, HallFloor + 5, -98), 38), Lens(new(0, HallFloor + 1.3f, -52), new(0, HallFloor + 7, -98), 38))),
        Speech = Say((90, "mercy-1")),
        Cards = new(Show(760, 380, Script.EndMercy, Script.EndMercyMeans)),
        Black = Dark((0, 0), (1180, 0), (1290, 1)),
        Play = (hand, t) => { var radu = hand.Find("radu"); if (radu != null) hand.Stand(hand.Hero, radu.Feet); hand.Stand(radu); },
    };

    /// <summary>The knight sits down beside him.</summary>
    public static readonly Cutscene Sun = new("sun", 1420, new(700, "radu-freed"), new(1416, "freed"))
    {
        Shots = new(
            Still(0, new(-3.4f, HallFloor + 1.1f, -82), new(0, HallFloor + 1.4f, -86), 34),
            Rail(300, 720, Lens(new(1.2f, HallFloor + 1.0f, -76), new(0, HallFloor + 3.6f, -98), 32), Lens(new(1.2f, HallFloor + 1.0f, -74.5f), new(0, HallFloor + 4, -98), 32)),
            Rail(720, 1420, Lens(new(0, HallFloor + 1.3f, -62), new(0, HallFloor + 5, -98), 36), Lens(new(0, HallFloor + 1.3f, -54), new(0, HallFloor + 7, -98), 36))),
        Speech = Say((60, "sun-1"), (400, "sun-2")),
        Cards = new(Show(900, 380, Script.EndSun, Script.EndSunMeans)),
        Black = Dark((0, 0), (1300, 0), (1410, 1)),
        Play = (hand, t) => { hand.Stand(hand.Hero, new(0, 0, -99)); hand.Stand(hand.Find("radu"), new(0, 0, -99)); },
    };

    public static readonly Cutscene[] All = [Opening, Castle, Gate, Ilie, Doors, Throne, Dawn, Mercy, Sun];

    /// <summary>What stands behind the title: the pass, the snow and the castle.</summary>
    public static CameraPose Title(double tick)
    {
        float t = (float)(tick / 60), breath = MathF.Sin(t * .11f);
        return Lens(new(2.2f + .3f * breath, RoadLow + 1.25f, 167.4f), new(-9 + .5f * breath, 17.5f, 0), 40);
    }
}
