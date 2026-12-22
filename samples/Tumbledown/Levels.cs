using System.Numerics;
using Mantis.Core;

namespace MantisProject;

internal sealed partial class Level
{
    public const int Levels = 8;

    // The gun stands at z = 30 and 8 units up, and slides 9 units to either side. It looks down -Z.
    private void Build(int index)
    {
        switch (index)
        {
            case 0: Stack(); break;
            case 1: Dominoes(); break;
            case 2: Neighbour(); break;
            case 3: HangTime(); break;
            case 4: Trail(); break;
            case 5: Drawbridge(); break;
            case 6: Scales(); break;
            default: Finale(); break;
        }
    }

    private void Stack()
    {
        (Name, Aim, Iron, Gold) = ("The Stacks", "Bring down both red banners.", 4, 2);
        Hint = "Hit a tower high to topple it. A low hit only shoves it.";
        foreach (float x in (ReadOnlySpan<float>)[-4.5f, 4.5f])
        {
            for (int i = 0; i < 6; i++) Box(Look.Ashlar, new(x, (i + .5f) * 1.3f, -1), new(2, 1.3f, 2));
            Box(Look.Ashlar, new(x, 7.8f + .4f, -1), new(1.5f, .8f, 1.5f), banner: Banner.Red);
        }
    }

    private void Dominoes()
    {
        (Name, Aim, Iron, Gold) = ("Dominoes", "The banner is behind the wall.", 2, 1);
        Hint = "Something else can reach it for you.";
        Eye = new(-17, 12, -17);
        Focus = new(2, 5, -8);
        Fixed(Look.Plinth, new(4.5f, 4.25f, 0), new(19, 8.5f, 1.6f));
        // The slabs turn a quarter circle, from facing the gun to running behind the wall.
        const float radius = 8, height = 4.6f;
        var middle = new Vector3(-4, 0, 1.5f);
        for (int i = 0; i < 6; i++)
        {
            double angle = i * Math.PI / 2 / 6;
            var (s, c) = Exact.SinCos(angle);
            Slab(middle + new Vector3(-radius * (float)c, 0, -radius * (float)s), angle, height);
        }
        for (int i = 0; i < 5; i++) Slab(middle + new Vector3(i * 2.1f, 0, -radius), Math.PI / 2, height);
        for (int i = 0; i < 4; i++) Box(Look.Ashlar, new(7.6f, (i + .5f) * 1.2f, -6.5f), new(1.3f, 1.2f, 1.8f));
        Box(Look.Ashlar, new(7.6f, 5.15f, -6.5f), new(1.1f, .7f, 1.5f), banner: Banner.Red);

        void Slab(Vector3 at, double angle, float tall)
        {
            var (s, c) = Exact.SinCos(-angle / 2);
            Box(Look.Ashlar, at + new Vector3(0, tall / 2, 0), new(2.2f, tall, .6f), turn: new(0, (float)s, 0, (float)c));
        }
    }

    private void Neighbour()
    {
        (Name, Aim, Iron, Gold) = ("Good Neighbour", "Drop the tower. Spare both cottages.", 3, 1);
        Hint = "Only one side is safe to fall on.";
        Eye = new(16, 6, 12);
        Tower(0, -1, 2.4f, 7, 1, Banner.None);
        // The cap is too heavy to knock off, so the tower has to go from under it.
        Box(Look.Ashlar, new(0, 7.7f + .6f, -1), new(3, 1.2f, 3), 3, Banner.Red);
        Cottage(0, -5.2f);
        Cottage(4.8f, -.6f);
    }

    private void HangTime()
    {
        (Name, Aim, Iron, Gold) = ("Hang Time", "A weight is tied back on the left.", 2, 1);
        Hint = "Cut the rope and let it swing.";
        Eye = new(-14, 11, -25);
        Focus = new(-2, 6, -5);
        const float z = -5, top = 12.5f;
        int beam = Fixed(Look.Oak, new(0, top + .4f, z), new(8, .8f, .8f));
        foreach (int side in (ReadOnlySpan<int>)[-1, 1]) Fixed(Look.Oak, new(side * 3.6f, top / 2, z - 2.6f), new(.8f, top, .8f));
        foreach (int side in (ReadOnlySpan<int>)[-1, 1]) Fixed(Look.Oak, new(side * 3.6f, top + .4f, z - 1.4f), new(.8f, .8f, 3.2f));
        Fixed(Look.Plinth, new(5, 4, -1.5f), new(15, 8, 1.4f));
        // The weight is held 55 degrees out from below its hook.
        var (s, c) = Exact.SinCos(55 * Math.PI / 180);
        var hook = new Vector3(0, top, z);
        var weight = hook + new Vector3(-8.2f * (float)s, -8.2f * (float)c, 0);
        int ball = Add(Look.Iron, [RigidShape.Sphere(1.2f, density: 6)], weight, new(2.4f), Quaternion.Identity);
        Rope(beam, ball, hook, weight + Vector3.Normalize(hook - weight) * 1.2f, 4);
        int stake = Fixed(Look.Oak, new(-15.4f, 4.6f, z), new(.9f, 9.2f, .9f));
        Pulley(ball, stake, weight - new Vector3(1.2f, 0, 0), new(-11.4f, weight.Y + .3f, z), new(-15, weight.Y + .6f, z), 1);
        Tower(4.4f, z, 2, 4, 1.1f, Banner.Red);
    }

    private void Trail()
    {
        (Name, Aim, Iron, Gold) = ("Powder Trail", "One shot. Spare the cottage.", 1, 1);
        Hint = "A keg lights any keg within five paces.";
        Eye = new(-16, 15, 21);
        Focus = new(-1, 2, -5);
        // The tower stands behind a wall. Only the middle row of kegs leads there without passing the cottage.
        Fixed(Look.Plinth, new(9, 3.75f, -5), new(10, 7.5f, 1.4f));
        Tower(9, -10, 2.4f, 5, 1.1f, Banner.Red);
        foreach (var (x, z) in (ReadOnlySpan<(float, float)>)[(10.2f, -11.9f), (8.4f, -12), (6, -13.2f), (2.6f, -14.2f), (-1.4f, -14), (-5.2f, -12.6f), (-8.4f, -10)])
            Keg(x, z);
        Fixed(Look.Plinth, new(-1.8f, 2, -9), new(9, 4, 1.2f));
        Cottage(-13, 1);
        Keg(-10.3f, 1.4f);
        Keg(-6.4f, 3.6f);
        Keg(3, 3);
        Keg(6.6f, 1);
        Keg(7, -2);
    }

    private void Drawbridge()
    {
        (Name, Aim, Iron, Powder, Gold) = ("Drawbridge", "The banner is behind the gate.", 2, 1, 2);
        Hint = "The bridge hangs from two ropes.";
        Eye = new(-4, 6.5f, -25);
        Stand = new(-13, 5, 16);
        Focus = new(0, 4, -3);
        const float front = -2;
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            Fixed(Look.Plinth, new(side * 5.5f, 5, front), new(7, 10, 2));
            Fixed(Look.Plinth, new(side * 5.5f, 5, front - 6), new(1.4f, 10, 10));
        }
        int lintel = Fixed(Look.Plinth, new(0, 8.5f, front), new(4, 3, 2));
        Fixed(Look.Plinth, new(0, 10.4f, front - 4.5f), new(12.4f, .8f, 11));
        // It leans out a little, so it falls open as soon as the ropes let go.
        const float tall = 7.2f;
        var foot = new Vector3(0, .35f, front + 1.35f);
        var (s, c) = Exact.SinCos(9 * Math.PI / 180 / 2);
        var lean = new Quaternion((float)s, 0, 0, (float)c);
        int sill = Fixed(Look.Oak, new(0, .15f, front + 1.35f), new(4.6f, .3f, .5f));
        int bridge = Box(Look.Bridge, foot + Vector3.Transform(new(0, tall / 2, 0), lean), new(3.8f, tall, .35f), 1, turn: lean);
        World.AddHinge(sill, bridge, foot, Vector3.UnitX);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            var from = foot + Vector3.Transform(new(side * 1.6f, tall - .5f, .2f), lean);
            Rope(bridge, lintel, from, new(side * 1.6f, 9.6f, front + 1.05f), 3);
        }
        Tower(0, front - 7, 2, 4, 1.1f, Banner.Red);
    }

    private void Scales()
    {
        (Name, Aim, Iron, Gold) = ("The Scales", "Reach over the wall on the right.", 2, 1);
        Hint = "What goes down on one side comes up on the other.";
        Eye = new(-12, 8, 15);
        Focus = new(2, 4, -4);
        const float z = -4, pivot = 1.5f;
        var axle = new Vector3(-3, pivot, z);
        int post = Fixed(Look.Plinth, new(axle.X, pivot / 2 - .15f, z), new(.8f, pivot - .3f, 1.6f));
        // The long arm holds the boulder on the ground. The weight hangs over the short one.
        const float longArm = 6.2f, shortArm = 3;
        double tilt = Math.Asin((pivot - .35f) / longArm);
        var turn = Exact.Roll(tilt);
        Vector3 Along(float x, float y) => axle + Vector3.Transform(new(x, y, 0), turn);
        int beam = Add(Look.Scale, [RigidShape.Box(new((longArm + shortArm) / 2, .2f, .9f), density: .6f),
            RigidShape.Box(new(.12f, .3f, .9f), new(-(longArm + shortArm) / 2 + .15f, .5f, 0), density: .6f),
            RigidShape.Box(new(.12f, .3f, .9f), new(-(longArm + shortArm) / 2 + 2.1f, .5f, 0), density: .6f)],
            Along((shortArm - longArm) / 2, 0), new(longArm + shortArm, .4f, 1.8f), turn);
        World.AddHinge(post, beam, axle, Vector3.UnitZ, friction: 1);
        Add(Look.Boulder, [RigidShape.Sphere(.8f, density: 1.6f)], Along(-longArm + 1.1f, 1.02f), new(1.6f), Quaternion.Identity);
        // The weight hangs between two posts. They leave the boulder a way through and the gun a clear view of the block.
        float hang = axle.X + shortArm - .9f;
        int weight = Box(Look.Weight, new(hang, 5.4f, z), new(1.8f, 1.8f, 1.8f), 9);
        int block = Box(Look.Block, new(hang, 8, z), new(1, 1, 1), .5f);
        Links.Add(block);
        Rope(block, weight, new(hang, 7.5f, z), new(hang, 6.3f, z), 1);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            int upright = Fixed(Look.Oak, new(hang - side * 2.6f, 5.2f, z + side * 3.4f), new(.7f, 10.4f, .7f));
            Rope(upright, block, new(hang - side * 2.4f, 10, z + side * 3.1f), new(hang - side * .3f, 8.3f, z + side * .5f), 2, block);
        }
        Fixed(Look.Plinth, new(10, 3.75f, z + 2.4f), new(11, 7.5f, 1.4f));
        Fixed(Look.Plinth, new(5.2f, 2.5f, z - .8f), new(1.4f, 5, 5));
        Tower(9.6f, z, 1.2f, 5, 1.1f, Banner.Red);
    }

    private void Finale()
    {
        (Name, Aim, Iron, Powder, Gold, Goal, Bridge) = ("The Viaduct", "Drop most of it. Spare the chapel.", 2, 1, 2, 70, true);
        Hint = "Each arch holds up the next.";
        Eye = new(-17.5f, 3.6f, 19);
        Focus = new(1.5f, 7.4f, -5);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            Solid(new(side * (Viaduct.End + 5 - Viaduct.PierWidth / 2), Viaduct.Springing / 2, 0), new(10, Viaduct.Springing, 6));
            Solid(new(side * (Viaduct.End + 4.55f), (Viaduct.Springing + Viaduct.Deck) / 2, 0), new(10, Viaduct.Deck - Viaduct.Springing, 6));
            Solid(new(side * (Viaduct.End + 2.63f), Viaduct.Deck + Viaduct.SlabHeight / 2, 0), new(5.2f, Viaduct.SlabHeight, Viaduct.Depth + .4f));
        }
        for (int pier = 0; pier < Viaduct.Spans - 1; pier++)
        {
            float x = Viaduct.PierX(pier);
            for (int course = 0; course < Viaduct.Courses; course++)
                for (int half = -1; half <= 1; half += 2)
                {
                    bool along = course % 2 == 0;
                    var size = along ? new Vector3(Viaduct.PierWidth / 2, 1, Viaduct.Depth) : new(Viaduct.PierWidth, 1, Viaduct.Depth / 2);
                    var offset = along ? new Vector3(half * Viaduct.PierWidth / 4, 0, 0) : new(0, 0, half * Viaduct.Depth / 4);
                    Box(Look.Ashlar, new Vector3(x, course + .5f, 0) + offset, size);
                }
            for (int i = 0; i < 3; i++)
                Box(Look.Ashlar, new(x, Viaduct.Springing + (i + .5f) * Viaduct.Outer / 3, 0), new(Viaduct.PierWidth - 1.9f, Viaduct.Outer / 3, Viaduct.Depth), counts: true);
        }
        for (int span = 0; span < Viaduct.Spans; span++)
        {
            float middle = Viaduct.ArchX(span);
            for (int i = 0; i < Viaduct.Wedges; i++)
            {
                double angle = (i - (Viaduct.Wedges - 1) / 2) * Math.PI / Viaduct.Wedges;
                var (s, c) = Exact.SinCos(angle);
                float r = Viaduct.WedgeCenter.Y;
                Add(i == Viaduct.Wedges / 2 ? Look.Keystone : Look.Wedge, [RigidShape.Convex(Viaduct.Wedge)],
                    new(middle - r * (float)s, Viaduct.Springing + r * (float)c, 0), Vector3.One, Exact.Roll(angle), counts: true);
            }
            for (int half = -1; half <= 1; half += 2)
            {
                float x = middle + half * Viaduct.Pitch / 4;
                Box(Look.Ashlar, new(x, Viaduct.Deck + Viaduct.SlabHeight / 2, 0), new(Viaduct.Pitch / 2 - .01f, Viaduct.SlabHeight, Viaduct.Depth + .4f), counts: true);
                for (int i = -1; i <= 1; i++)
                    for (int side = -1; side <= 1; side += 2)
                        Box(Look.Ashlar, new(x + i * Viaduct.Pitch / 6, Viaduct.Deck + Viaduct.SlabHeight + .35f, side * (Viaduct.Depth / 2 + .02f)),
                            new(Viaduct.Pitch / 6 - .04f, .7f, .34f), counts: true);
            }
        }
        // The chapel stands behind the third arch, so a shot that misses the ring flies on towards it.
        var at = new Vector3(4.4f, 1.2f, -10);
        Fixed(Look.Plinth, at + new Vector3(1.6f, -.6f, -1), new(10, 1.2f, 7.2f));
        int nave = Solid(at + new Vector3(3.6f, 1.5f, -.6f), new(5, 3, 3.2f));
        Pieces.Add(new(nave, Look.Nave, new(5, 3, 3.2f), at + new Vector3(3.6f, 1.5f, -.6f), Quaternion.Identity, Banner.None, false, false));
        for (int i = 0; i < 4; i++) Box(Look.Ashlar, at + new Vector3(0, (i + .5f) * 1.25f, 0), new(1.8f, 1.25f, 1.8f));
        List<RigidShape> frame = [RigidShape.Box(new(.95f, .12f, .95f), new(0, 1.32f, 0))];
        for (int i = 0; i < 4; i++)
            frame.Add(RigidShape.Box(new(.16f, .6f, .16f), new((i & 1) == 0 ? -.7f : .7f, .6f, (i & 2) == 0 ? -.7f : .7f)));
        Add(Look.Belfry, [.. frame], at + new Vector3(0, 5, 0), Vector3.One, Quaternion.Identity, Banner.Blue);
        Add(Look.Spire, [RigidShape.Convex(Viaduct.SpireHull)], at + new Vector3(0, 6.44f, 0), Vector3.One, Quaternion.Identity);
        // An earlier crew left powder behind the second pier.
        for (int i = -1; i <= 1; i++) Keg(Viaduct.PierX(1) + i * 1.1f, -3.2f);
    }
}
