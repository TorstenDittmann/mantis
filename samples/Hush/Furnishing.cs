using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>How a piece of furniture stops a body: not at all, as a block, or as a top on legs that one can crawl under.</summary>
internal enum Bulk { None, Block, Table }

/// <summary>One scanned model in the house. Angles are in degrees to the left, and at zero it faces south.</summary>
internal readonly record struct Piece(string Model, Vector3 At, float Yaw, float Scale, Bulk Bulk, Zone Zone)
{
    public Model Size => MantisProject.Model.All[Model];
    public Matrix4x4 Place => Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateRotationY(Yaw * MathF.PI / 180) * Matrix4x4.CreateTranslation(At);

    /// <summary>A box in the frame of the model as a box in the house. Turns other than quarters give the box around it, a little smaller.</summary>
    public PhysicsBox Box(Vector3 min, Vector3 max)
    {
        var (s, c) = Exact.SinCos(Yaw * Math.PI / 180);
        Vector3 middle = (min + max) * (Scale / 2), half = (max - min) * (Scale / 2);
        float slack = MathF.Min(MathF.Abs(s), MathF.Abs(c)) > .05f ? .86f : 1;
        return new(At + new Vector3(middle.X * c + middle.Z * s, middle.Y, -middle.X * s + middle.Z * c),
            new((half.X * MathF.Abs(c) + half.Z * MathF.Abs(s)) * slack, half.Y, (half.X * MathF.Abs(s) + half.Z * MathF.Abs(c)) * slack));
    }
    public Vector3 Point(Vector3 local)
    {
        var (s, c) = Exact.SinCos(Yaw * Math.PI / 180);
        local *= Scale;
        return At + new Vector3(local.X * c + local.Z * s, local.Y, -local.X * s + local.Z * c);
    }
}

/// <summary>A light that burns until somebody puts it out.</summary>
/// <param name="Model">The model that carries it, or null for one that is built in.</param>
internal readonly record struct LampPlan(string Name, string? Model, Vector3 At, Zone Zone, float Power, float Reach, float Scale = 1)
{
    /// <summary>The middle of its flames.</summary>
    public Vector3 Flame => Model != null && MantisProject.Model.All[Model].Flames is { Length: > 0 } flames ? At + (flames.Aggregate(Vector3.Zero, (a, b) => a + b) / flames.Length + new Vector3(0, .03f, 0)) * Scale
        : At + new Vector3(0, .24f * Scale, 0);
}

/// <summary>Something to take and to throw.</summary>
internal readonly record struct ItemPlan(string Model, Vector3 At, float Yaw);

/// <summary>What stands in the house.</summary>
internal static class Furnishing
{
    private const float U = House.Upper;
    // Where things stand on a model, if that is not its highest point.
    private static readonly Dictionary<string, float> Tops = new()
    {
        ["commode"] = .93f, ["console"] = .945f, ["nightstand"] = .7f, ["gothictable"] = .556f, ["table"] = .549f, ["worktable"] = .797f, ["roundtable"] = 1.0f, ["sidetable"] = .76f,
        ["drawers"] = 1.085f, ["dresser"] = 1.178f, ["nurserytable"] = .614f, ["chest"] = .486f, ["stool"] = .436f, ["barrel"] = .866f,
    };
    private static readonly List<Piece> Made = [];
    private static readonly List<LampPlan> Lights = [];
    private static readonly List<ItemPlan> Loose = [];

    /// <summary>The long table of the dining room and the desk of the study are built, not scanned.</summary>
    public static readonly PhysicsBox DiningTable = PhysicsBox.FromBounds(new(-11.75f, .72f, 3.5f), new(-7.55f, .79f, 4.7f)), Desk = PhysicsBox.FromBounds(new(8.5f, U + .7f, 4.0f), new(10.4f, U + .78f, 4.9f));
    /// <summary>The fireplaces: the middle of the hearth at the wall, and the way into the room.</summary>
    public static readonly (Vector3 At, Vector3 Out, Zone Zone, bool Lit)[] Hearths =
    [
        (new(-13.85f, 0, -2.9f), Vector3.UnitX, Zone.Library, false), (new(13.85f, 0, 2.75f), -Vector3.UnitX, Zone.Drawing, true), (new(-13.85f, U, -2.6f), Vector3.UnitX, Zone.Bedroom, false),
    ];
    /// <summary>Where a key can lie: the iron one downstairs, the brass one in the west rooms above, the silver one in the east rooms.</summary>
    public static readonly Vector3[][] KeyPlaces;
    public static readonly Piece[] All;
    public static readonly LampPlan[] Lamps;
    public static readonly ItemPlan[] Items;
    /// <summary>Wardrobes to hide in: where one stands inside, and the way out.</summary>
    public static readonly (string Name, Vector3 Inside, Vector3 Out, PhysicsBox Box)[] Closets;
    /// <summary>What stops feet, and what stops light.</summary>
    public static readonly PhysicsBox[] Solids, Shades;

    private static Piece Put(string model, float x, float y, float z, float yaw = 0, Bulk bulk = Bulk.Block, float scale = 1)
    {
        var piece = new Piece(model, new(x, y, z), yaw, scale, bulk, House.At(new(x, y + .5f, z)));
        Made.Add(piece);
        return piece;
    }
    /// <summary>The place on top of a piece, in its own frame.</summary>
    private static Vector3 On(in Piece piece, float x = 0, float z = 0) => piece.Point(new(x, Tops.GetValueOrDefault(piece.Model, piece.Size.Max.Y), z));
    private static void Lay(string model, Vector3 at, float yaw = 0, float scale = 1) => Made.Add(new(model, at, yaw, scale, Bulk.None, House.At(at + new Vector3(0, .1f, 0))));
    private static void Lamp(string name, string model, Vector3 at, float power, float reach, float scale = 1) => Lights.Add(new(name, model, at, House.At(at + new Vector3(0, .1f, 0)), power, reach, scale));
    private static void Item(string model, Vector3 at, float yaw = 0) => Loose.Add(new(model, at, yaw));

    static Furnishing()
    {
        // ---- Hall
        var console = Put("console", -4.75f, 0, 5.75f, 90);
        Lamp("hall-west", "lamp", On(console, -.45f), 1, 6.5f);
        Item("vase", On(console, .42f), 40);
        Put("clock", -4.55f, 0, 1.4f, 90);
        console = Put("console", 4.75f, 0, 5.75f, -90);
        Lamp("hall-east", "lamp", On(console, .45f), 1, 6.5f);
        Item("whitevase", On(console, -.4f), 10);
        Put("plant", 4.45f, 0, 1.55f, 30);
        Put("plant", -2.6f, 0, 6.4f, 140);
        Put("settee", 2.75f, 0, 6.45f, 180);
        Put("chest", -4.4f, 0, -5.6f, 90);
        Put("barrel", 4.4f, 0, -6.2f, 20);
        Put("crate", 4.35f, 0, -5.3f, 80);
        Put("saint", -4.2f, House.Landing, -6.2f, 25, Bulk.Block, .8f);
        Put("saint", 4.2f, House.Landing, -6.2f, -45, Bulk.Block, .8f);
        var side = Put("sidetable", -2.3f, House.Landing, -6.55f);
        Lamp("landing", "candelabra", On(side), 1.1f, 7);
        side = Put("sidetable", 2.3f, House.Landing, -6.55f);
        Lay("bust", On(side), -20);
        console = Put("console", 0, U, 6.5f, 180);
        Lamp("gallery", "candles", On(console, .5f), .8f, 6);
        Item("urn", On(console, -.5f), 0);
        Lay("bust", On(console), 180);
        Put("nurserychair", -2.6f, U, 6.5f, 175);
        Put("nurserychair", 2.7f, U, 6.5f, 190);
        Lay("mirror", new(-4.84f, 1.75f, 5.75f), 90, 1.4f);
        Lay("mirror", new(4.84f, 1.75f, 5.75f), -90, 1.4f);
        Lay("lion", new(-1.76f, 1.0f, 2.05f), 0, .8f);
        Lay("lion", new(1.76f, 1.0f, 2.05f), 0, .8f);

        // ---- Library
        foreach (float x in (float[])[-13.1f, -8.9f, -7.5f, -6.1f]) Put("shelves", x, 0, .55f, 180);
        foreach (float z in (float[])[-6.1f, -4.7f, -3.3f]) Put("shelves", -5.45f, 0, z, -90);
        Put("shelves", -9.5f, 0, -6.55f);
        var low = Put("gothictable", -9.4f, 0, -2.4f, 0, Bulk.Table);
        Lamp("library", "lamp", On(low, .3f, -.25f), 1.1f, 7);
        Lay("encyclopedia", On(low, -.45f, .3f), 20);
        Item("goblet", On(low, -.35f, -.35f));
        Put("armchair", -11.2f, 0, -2.2f, 70);
        Put("chesterfield", -9.3f, 0, -4.35f, 0);
        var work = Put("worktable", -7.0f, 0, -1.0f, 90, Bulk.Table);
        Lamp("library-desk", "candlestick", On(work, .38f), .55f, 4.5f);
        Item("book", On(work, -.2f, .1f), 60);
        Item("bottle", On(work, -.4f, -.2f));
        Put("stool", -7.75f, 0, -1.0f);
        Put("bust", -13.4f, 0, -6.4f, 45, Bulk.Block, 2.2f);

        // ---- Dining room
        Lamp("dining", "candelabra", new(-9.65f, .79f, 4.1f), 1.2f, 7);
        foreach (float x in (float[])[-11.1f, -9.65f, -8.2f])
        {
            Put("greenchair", x + .06f, 0, 3.2f, 2, Bulk.None);
            Put("greenchair", x - .05f, 0, 5.0f, 183, Bulk.None);
        }
        Put("greenchair", -12.35f, 0, 4.1f, 90, Bulk.None);
        Put("greenchair", -6.75f, 0, 4.4f, 245, Bulk.None);
        Lay("teaset", new(-10.8f, .79f, 4.05f), 20);
        Item("goblet", new(-8.5f, .79f, 3.8f));
        Item("cup", new(-11.2f, .79f, 4.4f));
        Item("bottle", new(-8.2f, .79f, 4.35f));
        Put("chinacabinet", -5.4f, 0, 5.75f, 270);
        var commode = Put("commode", -7.2f, 0, 6.5f, 180);
        Lamp("dining-side", "candlestick", On(commode, .3f), .55f, 4.5f);
        Item("jug", On(commode, -.25f), 200);
        console = Put("console", -12.2f, 0, 6.45f, 180);
        Item("vase", On(console, .4f), 77);
        Item("whitevase", On(console, -.3f), 30);
        Lay("landscape", new(-7.6f, 2.0f, 1.16f), 0, 1.9f);
        Lay("village", new(-12.6f, 2.0f, 1.16f), 0, 1.3f);

        // ---- Kitchen
        work = Put("worktable", 8.2f, 0, -3.7f, 0, Bulk.Table);
        var other = Put("worktable", 9.33f, 0, -3.7f, 0, Bulk.Table);
        Lamp("kitchen", "lantern", On(work, -.1f, -.05f), 1.2f, 7);
        Item("bottle", On(other, .3f, .1f));
        Item("pot", On(other, -.1f, .12f));
        Item("pan", On(work, .35f, .1f), 120);
        Put("heater", 5.95f, 0, -5.95f, 0);
        Put("stove", 5.65f, 0, -4.35f, 90);
        var dresser = Put("dresser", 9.05f, 0, -6.5f, 0);
        Item("jug", On(dresser, -.3f), 30);
        Item("whitevase", On(dresser, .35f));
        Put("rack", 12.0f, 0, -1.2f, 180);
        Put("barrel", 11.95f, 0, -6.35f, 100);
        Put("barrel", 11.15f, 0, -6.4f, 200);
        Put("crate", 7.0f, 0, -1.5f, 180);
        Lay("crate", new(7.1f, .34f, -1.5f), 170);
        Lay("basket", new(5.7f, 0, -1.55f), 30);
        Lay("broom", new(12.38f, .05f, -3.2f), 90);
        Put("stool", 8.3f, 0, -2.85f);

        // ---- Drawing room
        var sofa = Put("sofa", 9.6f, 0, 2.75f, 90);
        low = Put("table", 11.05f, 0, 2.75f, 90, Bulk.Table);
        Item("cup", On(low, .4f, .1f));
        Item("bottle", On(low, -.5f, -.1f));
        Put("armchair", 12.0f, 0, .75f, -20);
        Put("armchair", 11.9f, 0, 4.85f, 205);
        console = Put("console", 5.5f, 0, 1.2f, 90);
        Lamp("drawing", "lamp", On(console, -.4f), 1, 6.5f);
        Item("urn", On(console, .45f), 0);
        commode = Put("chinacommode", 12.0f, 0, -.35f, 0, Bulk.Block, .62f);
        side = Put("sidetable", 6.0f, 0, 6.3f);
        Lay("bust", On(side), 140);
        Put("settee", 9.5f, 0, 6.4f, 180);
        side = Put("sidetable", 8.35f, 0, 5.2f);
        Lamp("drawing-side", "candles", On(side), .8f, 5.5f);
        Put("plant", 13.3f, 0, 6.3f, 200);
        Lay("landscape", new(5.16f, 2.1f, 1.2f), 90, 1.8f);
        Lay("oval", new(7.1f, 1.9f, -.84f), 0, 1.7f);

        // ---- Bedroom
        Put("bed", -10.7f, U, -5.7f, 0);
        side = Put("nightstand", -9.4f, U, -6.5f);
        Lamp("bedroom", "lamp", On(side, .1f), 1, 6.5f);
        side = Put("nightstand", -12.0f, U, -6.5f);
        Item("goblet", On(side, -.1f));
        Put("wardrobe", -5.6f, U, -3.7f, -90);
        Put("drawers", -8.2f, U, 1.45f, 180);
        var chest = Made[^1];
        Lamp("bedroom-side", "candlestick", On(chest, .5f, -.05f), .55f, 4.5f);
        Item("vase", On(chest, -.45f), 90);
        Lay("mirror", new(-8.2f, U + 1.75f, 1.84f), 180, 1.3f);
        Put("rocker", -12.4f, U, -1.0f, 60);
        Put("screen", -12.7f, U, .95f, 150);
        Put("chest", -10.7f, U, -4.2f, 0);
        Item("book", On(Made[^1], .1f), 30);

        // ---- Nursery
        Put("ironbed", -13.2f, U, 5.75f, 0);
        side = Put("nurserytable", -12.25f, U, 6.5f, 180);
        Lamp("nursery", "candles", On(side), .8f, 5.5f);
        Put("dresser", -7.5f, U, 6.45f, 180);
        Item("jug", On(Made[^1], .3f), 60);
        Item("cup", On(Made[^1], -.2f));
        Put("spinning", -6.0f, U, 2.9f, -40);
        Put("nurserychair", -10.2f, U, 4.6f, 40, Bulk.None);
        Lay("horse", new(-9.3f, U, 4.9f), 70, 2.4f);
        Lay("elephant", new(-10.6f, U, 5.3f), 200, 1.6f);
        Lay("basket", new(-11.2f, U, 3.0f), 20);
        Put("suitcases", -12.9f, U, 2.45f, 0);
        Put("rocker", -8.6f, U, 3.0f, 10);

        // ---- Trophy room
        Put("cabinet", 5.65f, U, -3.6f, 90);
        Put("throne", 9.0f, U, -6.2f, 0, Bulk.Block, 1.25f);
        var treasure = Put("treasure", 9.0f, U, -1.6f, 180);
        side = Put("sidetable", 7.9f, U, -6.3f);
        Lamp("trophies", "candelabra", On(side), 1.1f, 7);
        side = Put("sidetable", 6.2f, U, 1.45f);
        Item("urn", On(side));
        side = Put("sidetable", 11.8f, U, 1.4f);
        Item("goblet", On(side));
        Put("saint", 5.9f, U, -6.1f, 40, Bulk.Block, .85f);
        Lay("shield", new(9.0f, U + 2.2f, -6.8f), 0);
        Lay("sword", new(8.35f, U + 1.5f, -6.78f), 0);
        Lay("sword", new(9.65f, U + 1.5f, -6.78f), 0);
        Lay("bull", new(5.3f, U + 2.0f, -.7f), 90, 1.4f);
        Lay("lion", new(5.33f, U + 2.1f, -5.2f), 90);
        Put("suitcases", 8.3f, U, 1.6f, 180);

        // ---- Study
        Lamp("study", "lamp", new(8.85f, U + .78f, 4.35f), 1.1f, 6.5f);
        Lay("mantelclock", new(10.05f, U + .78f, 4.3f), 200);
        Item("book", new(9.4f, U + .78f, 4.55f), 75);
        Item("bottle", new(10.15f, U + .78f, 4.7f));
        Put("throne", 9.45f, U, 5.35f, 180, Bulk.None);
        foreach (float x in (float[])[6.2f, 7.6f, 9.0f, 12.1f]) Put("shelves", x, U, 2.46f, 0);
        Put("chesterfield", 6.0f, U, 6.35f, 180);
        low = Put("roundtable", 12.3f, U, 5.5f, 0, Bulk.Table);
        Lay("chess", On(low), 15);
        Item("whitevase", On(low, .45f, .3f));
        Put("clock", 13.5f, U, 3.0f, -90);
        Lay("village", new(9.5f, U + 2.0f, 6.84f), 180, 1.4f);

        Lights.Add(new("chandelier", null, House.Chandelier with { Y = House.Chandelier.Y - Chandelier.Candles - .24f }, Zone.Hall, 2.2f, 9));
        Lights.Add(new("fire", null, new(13.45f, .3f, 2.75f), Zone.Drawing, .7f, 5));

        KeyPlaces =
        [
            [new(-6.95f, .82f, -1.2f), new(8.55f, 1.205f, -6.4f), new(-7.9f, .82f, 3.75f), new(11.0f, .575f, 3.1f), new(-9.05f, .585f, -2.65f)],
            [new(-9.55f, U + .73f, -6.35f), new(-7.2f, U + 1.2f, 6.35f), new(-10.45f, U + .515f, -4.2f)],
            [new(9.0f, U + .64f, -1.55f), new(9.75f, U + .805f, 4.2f), new(12.0f, U + 1.03f, 5.2f)],
        ];
        Closets =
        [
            ("bedroom wardrobe", new(-5.55f, U, -3.7f), -Vector3.UnitX, Made.First(p => p.Model == "wardrobe").Box(MantisProject.Model.All["wardrobe"].Min, MantisProject.Model.All["wardrobe"].Max)),
            ("gothic cabinet", new(5.55f, U, -3.6f), Vector3.UnitX, Made.First(p => p.Model == "cabinet").Box(MantisProject.Model.All["cabinet"].Min, MantisProject.Model.All["cabinet"].Max)),
        ];
        (All, Lamps, Items) = ([.. Made], [.. Lights], [.. Loose]);

        var solids = new List<PhysicsBox>();
        foreach (var piece in All)
        {
            var (min, max) = (piece.Size.Min, piece.Size.Max);
            float top = Tops.GetValueOrDefault(piece.Model, max.Y);
            if (piece.Bulk == Bulk.Block) solids.Add(piece.Box(min, max with { Y = piece.Model is "commode" ? max.Y : MathF.Max(top, max.Y * .6f) }));
            else if (piece.Bulk == Bulk.Table)
            {
                solids.Add(piece.Box(min with { Y = top - .06f }, max with { Y = top }));
                const float leg = .07f;
                foreach (float x in (float[])[min.X, max.X - leg])
                foreach (float z in (float[])[min.Z, max.Z - leg]) solids.Add(piece.Box(new(x, 0, z), new(x + leg, top, z + leg)));
            }
        }
        foreach (var top in (PhysicsBox[])[DiningTable, Desk])
        {
            solids.Add(top);
            float floor = top.Max.Y - (top == Desk ? .78f : .79f);
            foreach (float x in (float[])[top.Min.X + .06f, top.Max.X - .16f])
            foreach (float z in (float[])[top.Min.Z + .06f, top.Max.Z - .16f]) solids.Add(PhysicsBox.FromBounds(new(x, floor, z), new(x + .1f, top.Max.Y, z + .1f)));
        }
        foreach (var (at, way, _, _) in Hearths)
        {
            var half = new Vector3(.22f, 1.75f, .95f);
            solids.Add(new(at + way * .2f + new Vector3(0, half.Y, 0), half));
        }
        Solids = [.. solids];
        Shades = [.. solids.Where(b => b.HalfSize.Y > .3f && MathF.Max(b.HalfSize.X, b.HalfSize.Z) > .2f || b.HalfSize.X * b.HalfSize.Z > .3f)];
    }
}
