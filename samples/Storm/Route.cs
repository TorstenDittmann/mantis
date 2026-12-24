using System.Numerics;

namespace MantisProject;

/// <summary>A piece of floor in the ship's meters. The height goes from Low at X0 to High at X1.</summary>
public readonly record struct Floor(float X0, float Z0, float X1, float Z1, float Low, float High)
{
    public bool Under(Vector2 p) => p.X >= X0 && p.X <= X1 && p.Y >= Z0 && p.Y <= Z1;
    public float Height(float x) => X1 > X0 ? Low + (High - Low) * (x - X0) / (X1 - X0) : Low;
}

/// <summary>Something that a person cannot walk through, from Low to High.</summary>
public readonly record struct Block(float X0, float Z0, float X1, float Z1, float Low, float High);

/// <summary>
/// The way from the bridge to the bow: what the captain can walk on, what is in the way, what there is to hold on to and
/// where to go next. Art/ship.py and Art/way.py build the same places.
/// </summary>
public static class Route
{
    private const float Deck = Plan.Deck, Hatch = Plan.Hatch, Fore = Plan.Fore;

    /// <summary>The case waits on the shelf below the windows.</summary>
    public static readonly Vector3 Case = new(-62.02f, 29.34f, 5.6f);
    /// <summary>Where the captain starts, leaves the bridge and comes out on deck.</summary>
    public static readonly Vector3 Start = new(-64.6f, Plan.Bridge, 5.2f), WingDoor = new(-68.3f, Plan.Bridge, 14.4f), DeckDoor = new(-61.0f, Deck, 11.9f);
    /// <summary>The red box with the extinguisher, and the hut that leads below.</summary>
    public static readonly Vector3 Bottle = new(3.2f, Deck, -13.3f), Hut = new(26.0f, Deck, -13.7f);
    /// <summary>The hold: where the captain comes in, the watertight door and the way out. Then the hut above it.</summary>
    public static readonly Vector3 Landing = new(29.2f, 4.2f, -7.6f), Bulkhead = new(41.4f, 0, 3), Ladder = new(52.2f, 4.2f, 7.6f), Out = new(46.2f, Hatch, 3);
    /// <summary>The mast, and the painted circle where the basket comes down.</summary>
    public static readonly Vector3 Mast = new(84.2f, Fore, 0), Circle = new(95, Fore, 0);
    /// <summary>Posts on the open hatches.</summary>
    public static readonly Vector3[] Posts = [new(48.5f, Hatch, 3), new(54.2f, Hatch, -4.2f), new(60.8f, Hatch, 3.4f), new(67, Hatch, -2.8f)];
    public static readonly Vector3[] Columns = [new(33.8f, 0, -3.2f), new(33.8f, 0, 3.2f), new(38.4f, 0, -3.2f), new(38.4f, 0, 3.2f), new(45.8f, 0, 0), new(45.8f, 0, -5.2f), new(49.6f, 0, 2.2f), new(49.6f, 0, -3.2f)];
    /// <summary>Tanks burn on the walk to port.</summary>
    public static readonly Vector3[] Fires = [new(9.6f, Deck + .1f, -13.9f), new(15.6f, Deck + .1f, -14.1f), new(21.8f, Deck + .1f, -13.9f)];
    /// <summary>The safe lane between the two containers that slide, and the ways of both along X.</summary>
    public const float Lane = -6.42f, FirstSlide = -9.95f, SecondSlide = -2.9f, SlideHalf = 2.8f;

    /// <summary>The bridge is one room.</summary>
    private static readonly Floor[] Room = [new(-75, -15.4f, -61, 15.4f, Plan.Bridge, Plan.Bridge)];
    private static readonly Block[] Things = [
        new(-80, 12.9f, -68.88f, 20, 0, 99), new(-80, -20, -68.88f, -12.9f, 0, 99),                    // behind the wings
        new(-63.75f, -.32f, -63.2f, .32f, 0, 99), new(-63.45f, -3.45f, -61, 3.45f, 0, 99),     // the wheel and the console
        new(-62.5f, 3.4f, -61, 15.8f, 0, 99), new(-62.5f, -15.8f, -61, -3.4f, 0, 99),          // shelves
        new(-65.2f, 2.05f, -64.4f, 2.65f, 0, 99), new(-65.2f, -2.65f, -64.4f, -2.05f, 0, 99),  // chairs
        new(-71.1f, 3.0f, -69.7f, 6.2f, 0, 99), new(-70.8f, -6.3f, -70, -2.9f, 0, 99),         // chart table and radios
        new(-75.4f, -12.2f, -74.75f, -7.8f, 0, 99), new(-75.4f, 8.1f, -74.75f, 12.4f, 0, 99)];

    private static Floor Flat(float x0, float z0, float x1, float z1, float y) => new(x0, z0, x1, z1, y, y);
    private static readonly Floor[] Outside = [
        // From the door along the starboard rail to the first stairs.
        Flat(-61.3f, 10.3f, -55.9f, 15.3f, Deck), Flat(-56.2f, 13.05f, -26.2f, 15.3f, Deck), Flat(-27.6f, 12.9f, -26.2f, 15.3f, Deck),
        new(-26.4f, 12.85f, -22.6f, 13.4f, Deck, Hatch), Flat(-22.8f, 12.2f, -21.05f, 13.35f, Hatch), Flat(-22.0f, 11.2f, -19.9f, 12.6f, Hatch),
        // Through the container, over the third hatch and across the gangway.
        Flat(-21.65f, -1.9f, -20.15f, 11.6f, Hatch + .15f), Flat(-23.6f, -7.0f, -14.1f, -1.8f, Hatch), Flat(-14.4f, -4.5f, -12.6f, -3.5f, Hatch + .05f),
        // Where the two containers slide, and down to port.
        Flat(-12.9f, -11.9f, -.2f, 11.9f, Hatch), Flat(-5.35f, -13.4f, -4.1f, -11.7f, Hatch), new(-3.9f, -13.4f, 0, -12.85f, Hatch, Deck), Flat(-4.3f, -13.4f, -3.8f, -12.85f, Hatch),
        Flat(-.1f, -13.6f, 1.1f, -12.85f, Deck), Flat(-.1f, -15.3f, 26.05f, -13.05f, Deck),
        // The empty hatches and the ramp.
        Flat(44.3f, -11.9f, 56.8f, 11.9f, Hatch), Flat(56.5f, -9.1f, 58.6f, 9.1f, Hatch + .05f), Flat(58.4f, -9.4f, 71.1f, 9.4f, Hatch), new(70.9f, -.72f, 77.3f, .72f, Hatch, Fore),
        // The bow: behind the breakwater, around its end to starboard and to the circle.
        Flat(77.2f, -10.2f, 80, 10.8f, Fore), Flat(79.8f, -5, 82.6f, 5, Fore), Flat(82.4f, -2, 84.9f, 2, Fore), Flat(79.8f, 9.4f, 85, 10.8f, Fore), Flat(84.2f, 6.3f, 88, 10.2f, Fore),
        Flat(87.8f, 6.3f, 93, 8.2f, Fore), Flat(92.2f, -6.4f, 96, 7, Fore), Flat(95.8f, -4.7f, 98.4f, 4.7f, Fore), Flat(87.9f, -1.8f, 92.4f, 1.8f, Fore)];
    private static readonly Block[] Steel = OnDeck();

    private static Block[] OnDeck()
    {
        var all = new List<Block>();
        for (int b = 0; b < 8; b++)
            foreach (int s in new[] { -1, 1 })
            {
                // Posts under the outer stacks and bollards at the rail.
                foreach (float v in new[] { -5.9f, 5.9f }) all.Add(new(Plan.Bay(b) + v - .2f, s * 14.6f - .2f, Plan.Bay(b) + v + .2f, s * 14.6f + .2f, Deck, Hatch));
                foreach (float v in new[] { -3f, 3f }) all.Add(new(Plan.Bay(b) + v - .2f, s * 15.2f - .2f, Plan.Bay(b) + v + .2f, s * 15.2f + .2f, Deck, Hatch));
            }
        // Under the platforms at the ends of the third bay the way over the hatch is free. Posts of the safe lane stand in the ways of nobody.
        all.Add(new(43.5f, 1.9f, 45.6f, 4.1f, Hatch, Fore + 2));
        foreach (var p in Posts) all.Add(new(p.X - .12f, p.Z - .12f, p.X + .12f, p.Z + .12f, Hatch, Hatch + 2));
        all.Add(new(Mast.X - .55f, -.4f, Mast.X + .4f, .4f, Fore, Fore + 9));
        foreach (int s in new[] { -1, 1 }) all.Add(new(Mast.X - 2.3f, s * 1.35f - .3f, Mast.X - 1.45f, s * 1.35f + .3f, Fore, Fore + 9));
        foreach (float z in new[] { -4.1f, 4.1f }) all.Add(new(88.2f, z - 1.9f, 91.8f, z + 1.9f, Fore, Fore + 2));
        foreach (var (x, z) in new[] { (79.4f, 7.4f), (99.6f, 0), (93.5f, -7.2f), (79.4f, -6f) }) all.Add(new(x - .3f, z - .3f, x + .3f, z + .3f, Fore, Fore + 1.4f));
        return [.. all];
    }

    private static readonly Floor[] Flood = [
        Flat(28.45f, -8.3f, 30.6f, -6.65f, 4.2f), new(30.5f, -8.3f, 35.4f, -7.5f, 4.2f, 0), Flat(35.2f, -8.4f, 41.5f, -6.9f, 0), Flat(28.4f, -7.0f, 41.5f, 8.4f, 0),
        Flat(41.4f, 2.5f, 42.6f, 3.5f, 0),
        Flat(42.5f, -8.4f, 52.6f, 7.0f, 0), Flat(42.5f, 6.8f, 45.6f, 8.4f, 0), new(45.4f, 7.5f, 50.4f, 8.3f, 0, 4.2f), Flat(50.3f, 6.65f, 52.5f, 8.3f, 4.2f)];
    private static readonly Block[] Frames = [.. Columns.Select(c => new Block(c.X - .2f, c.Z - .2f, c.X + .2f, c.Z + .2f, 0, 9)), new(30.2f, 5, 32.8f, 6.3f, 0, 2),
        // The pipe of the pump, and the legs of both landings.
        new(32.6f, 5.8f, 33, 8.4f, 0, 3), new(28, -6.5f, 28.3f, -6.3f, 0, 4), new(30.4f, -6.5f, 30.6f, -6.3f, 0, 4), new(50.3f, 6.3f, 50.5f, 6.5f, 0, 4), new(52.7f, 6.3f, 53, 6.5f, 0, 4)];

    /// <summary>Moves somebody from one place to another as far as the ship lets them, and sets their height.</summary>
    /// <param name="moving">What stands in the way just now.</param>
    public static Vector3 Move(Area area, Vector3 feet, Vector2 to, ReadOnlySpan<Block> moving)
    {
        var floors = area switch { Area.Bridge => Room, Area.Deck => Outside, _ => Flood };
        var from = new Vector2(feet.X, feet.Z);
        foreach (var block in area switch { Area.Bridge => Things, Area.Deck => Steel, _ => Frames }) to = Clear(to, block, feet.Y);
        foreach (var block in moving) to = Clear(to, block, feet.Y);
        if (On(floors, to, feet.Y) is { } both) return new(to.X, both, to.Y);
        // Along a wall.
        if (On(floors, new(to.X, from.Y), feet.Y) is { } along) return new(to.X, along, from.Y);
        if (On(floors, new(from.X, to.Y), feet.Y) is { } across) return new(from.X, across, to.Y);
        return On(floors, from, feet.Y) is { } here ? new(from.X, here, from.Y) : feet;
    }

    /// <summary>The highest floor that a step reaches from this height, or nothing.</summary>
    private static float? On(Floor[] floors, Vector2 at, float height)
    {
        float? best = null;
        foreach (var floor in floors)
            if (floor.Under(at) && floor.Height(at.X) is var y && MathF.Abs(y - height) < .5f && !(y <= best)) best = y;
        return best;
    }

    private static Vector2 Clear(Vector2 p, in Block wall, float height)
    {
        if (height > wall.High - .1f || height < wall.Low - 1.6f) return p;
        Vector2 near = Vector2.Clamp(p, new(wall.X0, wall.Z0), new(wall.X1, wall.Z1)), off = p - near;
        float d = off.LengthSquared();
        if (d >= Walker.Radius * Walker.Radius) return p;
        if (d > 1e-8f) return near + off * (Walker.Radius / MathF.Sqrt(d));
        // Inside: leave over the nearest side.
        float left = p.X - wall.X0, right = wall.X1 - p.X, up = p.Y - wall.Z0, down = wall.Z1 - p.Y, least = MathF.Min(MathF.Min(left, right), MathF.Min(up, down));
        return least == left ? new(wall.X0 - Walker.Radius, p.Y) : least == right ? new(wall.X1 + Walker.Radius, p.Y) : least == up ? new(p.X, wall.Z0 - Walker.Radius) : new(p.X, wall.Z1 + Walker.Radius);
    }

    /// <summary>What the captain can hold on to from here.</summary>
    public static Vector3? Grip(in Walker walker)
    {
        var feet = walker.Feet;
        if (walker.Area == Area.Bridge) return null;
        if (walker.Area == Area.Hold) return feet.Y > .5f ? feet : Close(Columns, feet, 1.35f);
        if (feet.Y < Deck + .2f) return MathF.Abs(feet.Z) > 13.55f ? new(feet.X, Deck + 1.12f, 15.8f * MathF.Sign(feet.Z)) : null;
        if (Close(Posts, feet, 1.4f) is { } post) return post;
        return Vector2.Distance(new(feet.X, feet.Z), new(Mast.X, Mast.Z)) < 1.7f ? Mast : null;
    }

    private static Vector3? Close(Vector3[] all, Vector3 feet, float reach)
    {
        foreach (var at in all) if (Far(at, feet) < reach) return at;
        return null;
    }

    public static float Far(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    /// <summary>The next thing to hold on to on the way, for somebody who has nothing at hand.</summary>
    public static Vector3 NextGrip(in Walker walker)
    {
        var feet = walker.Feet;
        if (walker.Area == Area.Deck && feet.Y < Deck + .2f) return new(feet.X, Deck + 1.12f, 15.2f * MathF.Sign(feet.Z));
        if (walker.Area == Area.Deck && feet.X > 69) return Mast;
        Vector3 best = default;
        float least = float.MaxValue;
        foreach (var at in walker.Area == Area.Hold ? Columns : Posts)
        {
            // One behind the captain counts for farther away. Bulkheads are no way.
            float cost = Far(at, feet) + (at.X < feet.X - 1 ? 4 : 0) + (walker.Area == Area.Hold && at.X > 42 != feet.X > 42 ? 50 : 0);
            if (cost < least) (least, best) = (cost, at);
        }
        return best;
    }

    /// <summary>Where the way goes on from here, and what there is to do. The mark on the screen and the demo follow it.</summary>
    public static (Vector3 At, string Name) Next(ProjectGame game)
    {
        ref readonly var now = ref game.Now;
        var feet = now.Walker.Feet;
        switch (now.Stage)
        {
            case Stage.Bridge: return now.Carrying ? (WingDoor with { Y = 29.4f }, "OUT ON DECK") : (Case, "TAKE THE MEDICINE");
            case Stage.Cold: return feet.X < -57 && feet.Z < 12.9f ? (new(-56.6f, 11.4f, 13.9f), "TO THE BOW") : feet.X < -27 ? (new(-26.2f, 11.4f, 13.2f), "STAIRS") : (new(-22.2f, 13.7f, 13.0f), "UP");
            case Stage.Fallen:
                if (feet.X < -19.9f && feet.Z > -1.6f) return feet.Z > 11.4f ? (new(-20.9f, 14, 10.6f), "THROUGH THE CONTAINER") : (new(-20.9f, 14, -3.2f), "THROUGH THE CONTAINER");
                if (feet.X < -13.4f) return (new(-13.2f, 13.9f, -4), "GANGWAY");
                if (feet.X < Lane - .45f) return (new(Lane, 13.9f, Math.Clamp(feet.Z, -10, -4)), "SAFE LANE");
                return feet.Z > -12 ? (new(-4.9f, 13.9f, -12.4f), "STAIRS") : (new(.2f, 11.4f, -13.2f), "DOWN");
            case Stage.Fire:
                if (!now.Armed) return (new(3.2f, 11.5f, -12.9f), "EXTINGUISHER");
                for (int i = 0; i < Fires.Length; i++) if (now.Fires[i].Heat > 0) return (Fires[i] + new Vector3(0, 1.3f, 0), "PUT OUT THE FIRE");
                return (Hut with { X = 26.5f, Y = 11.4f }, "GO BELOW");
            case Stage.Hold:
                if (feet.X < 42 && now.Door < 1) return feet.Y > .4f && feet.X < 35 ? (new(35.8f, 1.3f, -7.8f), "DOWN THE STAIRS") : (new(41.9f, 1.4f, 3), "WATERTIGHT DOOR");
                if (feet.X < 42.6f) return (new(42.6f, 1.4f, 3), "THROUGH THE DOOR");
                return feet.Y > .4f && feet.Z > 7 ? (Ladder with { X = 52.8f, Y = 5.6f }, "OUT ON DECK") : (new(45.3f, 1.3f, 8), "UP THE STAIRS");
            case Stage.Open:
                foreach (var post in Posts) if (post.X > feet.X + (game.WaveIn > 90 && Far(post, feet) < 1.4f ? 1.2f : -.9f)) return (post + new Vector3(0, 1.5f, 0), "NEXT POST");
                return feet.X < 70.6f || MathF.Abs(feet.Z) > .8f && feet.X < 71.2f ? (new(71, 13.9f, 0), "UP TO THE BOW") : (new(77.4f, 14.6f, 0), "UP TO THE BOW");
            case Stage.Bow:
                if (now.CalmAt == 0) return (Mast + new Vector3(0, 1.4f, 0), "HOLD THE MAST");
                if (feet.X < 84.2f && feet.Z < 9.4f) return (new(80.6f, 14.6f, 10.2f), "AROUND THE STEEL WALL");
                if (feet.X < 92 && feet.Z > 5.5f) return feet.X < 87 ? (new(87.6f, 14.6f, 7.6f), "TO THE CIRCLE") : (new(93.4f, 14.6f, 6.4f), "TO THE CIRCLE");
                return (Circle + new Vector3(0, 1.4f, 0), now.BasketDown ? "CLIP THE CASE ON" : "WAIT FOR THE BASKET");
            default: return (default, "");
        }
    }
}
