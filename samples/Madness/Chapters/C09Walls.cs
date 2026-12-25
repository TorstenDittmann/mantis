using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 9, by Deep, with Carvings. The walls are covered with the history of the Old Ones, and where the torch falls on it, it begins to move.</summary>
internal sealed class Walls() : Chapter(9, "walls", "The Walls Remember", "Inside the city. 26 January 1931")
{
    public override Air Air => new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Cold = -18, Mist = .05f };
    public override string[] Packs => [.. DeepFinish.Packs, .. Finds.Packs, "carvings", "c09", Matter.Pack("glacier")];

    // Rooms ten metres square and six high in a row to the north, a ramp down, and the school: 200 feet square and 60 high.
    private const float Wide = 9.2f, High = 6.1f; private static readonly string[] Histories = ["coming", "rebellion", "wars", "cold"];
    private static Vector3 Middle(int room) => room < 3 ? new(0, 0, -8 - room * 14) : new(0, -9, -106);
    private static Vector3 Wall(int room) => room < 3 ? Middle(room) + new Vector3(room % 2 == 0 ? Wide / 2 : -Wide / 2, 1.7f, 0) : new(0, -7.3f, -136.4f);

    // It comes down the west wall of the school, goes past behind whoever stands at the map, and up the east wall.
    private static readonly Vector3 East = Vector3.UnitX, Up = Vector3.UnitY; private const float Floor = -8.99f;
    private readonly Passed _passed = new([new(-30.4f, 6, -116), new(-30.4f, Floor + .5f, -117), new(-29.7f, Floor, -117.2f), new(-22, Floor, -119), new(-8, Floor, -126.5f), new(4, Floor, -128.2f), new(13, Floor, -127.4f), new(22, Floor, -121), new(29.7f, Floor, -118), new(30.4f, Floor + .5f, -117.8f), new(30.4f, 6, -116.5f)],
        [East, East, Up, Up, Up, Up, Up, Up, Up, -East, -East], 3.1f);

    public override Beat[] Beats { get; } =
    [
        new("coming", new(0, 0, -1.6f), 0, w => Room(w, 0), "walls.coming"), new("rebellion", Middle(1) + new Vector3(0, 0, 5.4f), 0, w => Room(w, 1), "walls.rebellion"), new("maze", Maze.First + new Vector3(-1.4f, 0, 0), MathF.PI / 2, Lost, "walls.maze"), new("wars", Middle(2) + new Vector3(0, 0, 5.4f), 0, w => Room(w, 2), "walls.wars"),
        new("school", Middle(3) + new Vector3(0, 0, 26), 0, w => Room(w, 3), "walls.cold"), new("map", new(0, -9, -124), 0, Map, "walls.map"),
    ];
    public override Place[] Places()
    {
        var halls = new Halls(); var mood = new RoomMood(); var last = halls.Passage("entry", new(0, 0, 1.4f), new(0, 0, -2.7f), 2.6f, 4.1f, mood with { Frost = .5f, Grit = .6f }, 1);
        for (int i = 0; i < 3; i++)
        {
            var m = Middle(i); if (i == 1) { var way = halls.Passage($"way-{i}", m + new Vector3(0, 0, 8.7f), m + new Vector3(0, 0, 5.3f), 2.6f, 4.1f, mood, 10 + i); halls.Door(last, way, m + new Vector3(0, 0, 9.2f)); last = way; }
            var room = halls.Box($"room-{i}", m - new Vector3(Wide / 2, 0, 4.4f), m + new Vector3(Wide / 2, High, 4.4f), mood with { History = Histories[i], Ice = i == 1 ? .5f : 0 }, 20 + i); if (i < 2) halls.Door(last, room, m + new Vector3(0, 0, 4.9f)); else _maze = new Maze(halls, last, room).Number(Plate(0), Out(0), 1).Number(Plate(1), Out(1), 2).Number(Plate(2), Out(2), 3); halls.History(room, Wall(i), Histories[i]); last = room;
        }
        var ramp = halls.Passage("ramp", new(0, 0, -41.3f), new(0, -9, -74.6f), 3, 4.1f, mood with { Dust = .4f }, 30); halls.Door(last, ramp, new(0, 0, -40.8f));
        var school = halls.Box("school", new(-30.5f, -9, -136.5f), new(30.5f, 9.3f, -75.5f), mood with { History = "cold", Frost = .1f }, 40, 2.4f); halls.Door(ramp, school, new(0, -9, -75)); halls.History(school, new(0, -9, -136.5f), "cold", 10.97f, 5.49f);
        // The roof has come down in a corner of every room, and small stuff lies along the walls.
        for (int i = 0; i < 3; i++) { var m = Middle(i); float x = i % 2 == 0 ? -1 : 1; halls.Rubble.Heap(m + new Vector3(x * 3.4f, 0, -3.2f), 1.9f, 1.1f, 42, .9f, 5 + i).Scatter(m + new Vector3(-4.5f, 0, 4.2f), m + new Vector3(-4.5f, 0, -4.2f), -2.4f, 60, .22f, 9 + i).Scatter(m + new Vector3(4.5f, 0, -4.2f), m + new Vector3(4.5f, 0, 4.2f), -2.4f, 60, .22f, 19 + i); }
        return [halls, _maze, _ice, _rows, new Menagerie("living"), new Rough((world, level) =>
        {
            foreach (var room in halls.Rooms) level.Zones.Add(new(room.Name, room.Low - Vector3.One, room.Top + Vector3.One, room.Name == "school" ? "vault" : room.Name.StartsWith("room") ? "hall" : "tunnel") { Shelter = 1 });
            for (int i = 0; i < 12; i++) { float x = i % 2 == 0 ? -16 : 16, z = -82 - i / 2 * 10; level.Stub(new(x - 1.2f, -9, z - 1.2f), new(x + 1.2f, 9.3f, z + 1.2f), Stuff.Stone); }
        }), new Memory(), _passed, new Finds(new Finds.Left(Laid.Tin, Middle(2) + new Vector3(-3.1f, 0, 2.3f), .4f))];
    }
    private readonly IceCurtain _ice = new((new(5.35f, 0, Maze.First.Z), Vector3.UnitZ, 2.5f, 3.68f), (new(0, 0, -41), Vector3.UnitX, 2.4f, 3.7f)); private Maze _maze = null!; private readonly Rows _rows = new(); private OldOne? _guest; private readonly List<OldOne> _dead = []; private bool _fell, _seen, _back; private int _dark; private int _round;
    // Above each picture stands its number.
    private static Vector3 Out(int room) => room % 2 == 0 ? -Vector3.UnitX : Vector3.UnitX;
    private static Vector3 Plate(int room) => Wall(room) with { Y = 3.95f } + Exact.Scale(Out(room), .02f);
    public override void Tick(World world)
    {
        if (world.Beat.Name != "maze") return; var hero = world.Hero; var friend = world.Find<Person>("danforth");
        // It goes by at the far end of the crossing, on the long way, and is gone when one looks.
        if (_guest is { } guest && (guest.Arrived || guest.Feet.Z < Maze.Turn.Z + 2.2f)) { world.Beings.Remove(guest); _guest = null; }
        if (hero.Feet.Y < -3 && !_fell && _dead.Count == 0)
        {
            _fell = true; world.Speak(Lines09.Fell); _maze.Count(Maze.Den + new Vector3(0, .02f, 1.2f)); friend?.Stop(); friend?.Go(2.2f, [.. Maze.Long[1..], Maze.Out + new Vector3(1.2f, 0, .8f)]);
            // Five stand in a half circle around what they laid down. Four have stood there for longer than there have been men.
            for (int i = 0; i < 5; i++) { var (s, c) = Exact.SinCos(-1.15f + i * .575f); var it = (OldOne)world.Bring(new OldOne($"stands-{i}", Maze.Den + new Vector3(s * 3.4f, 0, 1.2f - c * 3.4f), i * .7f)); it.Frost = i == 3 ? .12f : .75f; it.Act(i == 3 ? "stand" : "frozen"); _dead.Add(it); }
            (_dark, _seen, _back) = (100, false, false); hero.Lit = false; world.Aim("Find another way up. Danforth goes round", Maze.Den + new Vector3(0, 0, 3), way: [new(18.5f, Maze.Low, -45)]);
            // Whoever picks it up stands in the dark once more, and one of them has come to the paper too.
            world.Level.Add(new("back", Maze.Den + new Vector3(0, .05f, 1.2f), "Pick up the paper", w =>
            {
                _back = true; _maze.Gather(); (_dark, w.Hero.Lit) = (84, false); w.Say("page", w.Hero.Eye, default, .6f, "hero"); w.Say("click", w.Hero.Eye, default, .5f, "hero"); if (_dead.Count < 5) return;
                var (s, c) = Exact.SinCos(.575f); _dead[3].Put(w.Level.Floor(Maze.Den + new Vector3(s * 1.35f, .5f, 1.2f - c * 1.35f)), _dead[3].Yaw); w.Say("scrape", _dead[3].Feet, Vector3.UnitY, .9f, "stands-3", "stone");
            }) { Hold = .5f, Reach = 2.7f, Grip = "take" });
        }
        if (_maze.Crossed && _round == 0) { _round = 1; friend?.Stop(); friend?.Go(2.6f, [.. Maze.Long[1..], Maze.Out + new Vector3(1.2f, 0, .8f)]); }
        if (_round == 1 && !_fell && friend is { Arrived: true }) { _round = 2; friend.Follow(() => world.Hero.Feet, 2.4f); }
        // The torch has had a knock too: it is dark for a second and a half, then it flickers.
        if (_dark > 0 && --_dark is 0 or 14 or 24) { hero.Lit = _dark != 14; world.Say("click", hero.Eye, default, .5f, "hero"); }
        if (_fell && !_seen && _dead.Count == 5 && Exact.Length(hero.Feet - Maze.Den - new Vector3(0, 0, 1.2f)) < 2.6f) { _seen = true; world.Speak(Lines09.Alone); world.Play("dread", .6f); world.Aim("Pick up the paper", handle: "back"); }
        if (_fell && _back && _dark == 0) { _back = false; world.Play("dread", .9f); Leave(world); }
        // Halfway up the ramp there are only four.
        if (_fell && _dead.Count == 5 && hero.Feet is { X: < 11.6f, Z: > -41 }) { var it = _dead[3]; _dead.RemoveAt(3); world.Beings.Remove(it); world.Say("scrape", new(10, Maze.Low, -45), Vector3.UnitZ, 1, "stands-3", "stone"); world.Play("dread", .8f); _back = false; if (world.Goal?.Handle == "back") world.Aim("Find another way up", Maze.Out + new Vector3(0, 0, -1), way: [new(10, -2.8f, -37.5f)]); }
        if (_fell && friend != null && hero.Feet.Y > -.6f && hero.Feet.Z > -34) { _fell = false; friend.Follow(() => world.Hero.Feet, 2.4f); }
    }
    private static void Leave(World world) => world.Aim("Find another way up", Maze.Out + new Vector3(0, 0, -1), way: [new(10, Maze.Low, -45), new(10, -2.8f, -37.5f)]);
    private static IEnumerable<Func<bool>> Lost(World w)
    {
        var me = (Walls)w.Chapter; w.Play("dread", .25f); me._maze.Offer(w); w.Speak(Lines09.Dots); w.Aim("Leave a scrap of paper in every room, and follow the threes", handle: "scrap-0"); yield return () => w.Level.Handle("scrap-0") is not { Used: false } || !In(Maze.First);
        w.Aim("Follow the threes", Maze.Out, way: w.Facts.Contains("walls.short") ? Maze.Short : Maze.Long); yield return () => In(Maze.Crossing) || In(Maze.Out);
        // Somebody is here, and goes where they want to go.
        if (In(Maze.Crossing)) { me._guest = (OldOne)w.Bring(new OldOne("guest", Maze.Far + new Vector3(0, 0, 2.2f), 2)); me._guest.Go(2.5f, Maze.Far + new Vector3(0, 0, -2), Maze.Turn + new Vector3(0, 0, 1.5f)); w.Say("scrape", Maze.Far, Vector3.UnitZ, .8f, "guest", "stone"); yield return w.After(1.6f); w.Play("dread", .7f); w.Speak(Lines09.Went); }
        // What lies in the rooms behind them is gone, and lies before them.
        yield return () => In(Maze.Behind) || In(Maze.Out) || w.Hero.Feet.Y < -3; if (w.Hero.Feet.Y > -3) me._maze.Count(Maze.Out + new Vector3(.2f, .02f, .2f)); yield return () => In(Maze.Out); bool below = me._dead.Count > 0; w.Rest(); if (!below) { w.Speak(Lines09.Counted); w.Aim("Look at the paper", Maze.Out); yield return w.After(2); } yield return w.Hush();
        // The last room before the picture. Nobody says a word in it, and Danforth does not come further than its door.
        var rows = me._rows; for (int k = 0; k < 3; k++) w.Level.Add(rows.Take(k)); var friend = w.Find<Person>("danforth"); w.Aim("Go on to the third picture", Rows.Aisle + new Vector3(5.2f, 0, 0), way: [Maze.Out]); yield return () => w.Hero.Feet.X < 6.2f && MathF.Abs(w.Hero.Feet.Z - Rows.Aisle.Z) < 2.3f && MathF.Abs(w.Hero.Feet.Y) < 1;
        friend?.Stop(); friend?.Go(1.6f, Rows.Aisle + new Vector3(6.2f, 0, .2f)); w.Play("dread", .35f); w.Rest(); yield return w.After(2.5f); w.Aim("Look at the paper", handle: "leaf-0"); yield return w.Done("leaf-0"); rows.Turn(1); yield return w.Walking();
        // One of them lies the other way round now. For a moment he has to find that out by himself.
        w.Rest(); int since = w.Tick; yield return () => w.Done("leaf-1")() || w.Tick - since > 60 * 7; w.Aim("One of them was turned round", handle: "leaf-1"); yield return w.Done("leaf-1"); rows.Turn(2); yield return w.Walking(); w.Play("dread", .7f); w.Rest(); w.Say("scrape", Rows.Aisle + new Vector3(-16, 0, 0), Vector3.UnitX, .6f, "rows", "stone");
        since = w.Tick; yield return () => w.Done("leaf-2")() || w.Tick - since > 60 * 7; w.Aim("Another one, further in", handle: "leaf-2"); yield return w.Done("leaf-2"); rows.Turn(3); yield return w.Walking(); w.Play("dread", 1); w.Rest(); yield return () => rows.Turned(3) || w.Hero.Feet.X > -2.5f; yield return w.After(1.5f); friend?.Follow(() => w.Hero.Feet, 2.4f);
        var next = Middle(2) + new Vector3(0, 0, 5.4f); w.Aim("Go on to the third picture", next, way: [Rows.Aisle]); yield return w.Near(next, 1.4f);
        bool In(Vector3 room) => MathF.Abs(w.Hero.Feet.X - room.X) < 2.5f && MathF.Abs(w.Hero.Feet.Z - room.Z) < 2.5f && MathF.Abs(w.Hero.Feet.Y) < 1;
    }
    /// <summary>The history of each wall as it opens, one of those who only come later, by the light of the torch, and the room below the maze with everything that waits in it.</summary>
    public override void Rehearse(World world)
    {
        int i = Array.IndexOf(["coming", "rebellion", "wars", "school"], world.Beat.Name); if (i >= 0) { world.Hero.Place(world, Before(i), 0); world.Be(new Remember(Histories[i], Wall(i), rehearsed: true), cut: true); }
        if (world.Beat.Name == "map") ((OldOne)world.Bring(new OldOne("rehearsed", world.Level.Floor(world.Hero.Eye + Exact.Scale(world.Hero.Forward, 3))))).Act("frozen");
        if (world.Beat.Name == "maze") world.Hero.Place(world, Maze.Den + new Vector3(0, .1f, 3.2f), 0);
    }
    // Where one stands to hold the light to a carving.
    private static Vector3 Before(int i) => (Wall(i) + (i < 3 ? new Vector3(i % 2 == 0 ? -2.4f : 2.4f, 0, 0) : new(0, 0, 3))) with { Y = Middle(i).Y };
    public override void Set(World world) { int past = Array.FindIndex(Beats, b => b == world.Beat); if (past > 1) _ice.Clear(world, 0); if (past > 3) _ice.Clear(world, 1); _passed.Since = null; _guest = null; _dead.Clear(); (_fell, _seen, _back, _dark, _round) = (false, false, false, 0, 0); world.Hero.Lit = true; world.Hero.Held = "torch"; ((Person)world.Bring(new Person("danforth", world.Level.Floor(world.Beat.Feet + new Vector3(1.4f, .5f, 1)))).Follow(() => world.Hero.Feet, 2.4f)).Lit = true; }
    private static IEnumerable<Func<bool>> Room(World w, int i)
    {
        w.Play("wonder", .3f + i * .15f); w.Speak(Lines09.Before[i]); var wall = Wall(i); var stand = Before(i); w.Aim(i < 3 ? "Look at the picture on the wall" : "Go down into the great hall", stand, way: i < 3 ? [Middle(i) + new Vector3(0, 0, 3)] : [Middle(3) + new Vector3(0, 0, 20)]);
        // Danforth does not leave a picture that nobody has looked at. He stays before it and calls. The doors behind the second and the third are frozen shut, and he has the axe.
        var me = (Walls)w.Chapter; var friend = w.Find<Person>("danforth"); bool here = false, stays = false;
        Func<bool> Or(Func<bool> done) => () =>
        {
            float far = w.Hero.Flat(Middle(i)); here |= far < 4.5f; if (i < 3 && here && !stays && far > 7.5f && friend != null) { stays = true; friend.Stop(); friend.Go(2.2f, Middle(i), stand + new Vector3(0, 0, 1.3f)); friend.Call(w, "way", true); }
            if (stays && far < 4) { stays = false; friend!.Stop(); friend.Follow(() => w.Hero.Feet, 2.4f); } return done();
        };
        yield return Or(w.Near(stand, 2));
        w.Level.Add(new("carving", wall, "Hold the light to the carving") { Hold = .8f, Grip = "touch", Reach = 4.2f }); w.Aim("Hold the light to the carving", handle: "carving"); yield return Or(w.Done("carving"));
        w.Be(new Remember(Histories[i], wall)); yield return w.Walking(); w.Speak(Lines09.After[i]); yield return w.Hush();
        if (i is 1 or 2) { w.Level.Add(me._ice.Hack(i - 1)); w.Aim(i == 1 ? "The door with three dots is frozen shut" : "The door to the ramp is frozen shut", handle: $"ice-{i - 1}"); yield return () => me._ice.Open(i - 1); yield return w.After(.8f); }
        if (i == 1) { w.Aim("Follow the door with three dots", Maze.First, way: [new(3.6f, 0, Maze.First.Z)]); yield return w.Near(Maze.First + new Vector3(-1.4f, 0, 0), 1.6f); }
        if (i == 0) { var next = Middle(i + 1) + new Vector3(0, 0, 5.4f); w.Aim("Go on to the second picture", next, way: [Middle(i) + new Vector3(0, 0, -3)]); yield return w.Near(next, 1.4f); }
        if (i == 2) { var down = new Vector3(0, -9, -80); w.Aim("Follow the ramp down", down, way: [Middle(2) + new Vector3(0, 0, -3), new(0, 0, -42)]); yield return w.Near(down, 2); }
    }
    private static IEnumerable<Func<bool>> Map(World w)
    {
        var wall = new Vector3(12, -7.3f, -136.4f); w.Level.Add(new("map", wall, "Copy the map into the notebook") { Hold = 4, Grip = "write", Reach = 4 }); w.Speak(Lines09.Map); w.Aim("Find the way to the abyss on the walls", handle: "map"); int since = w.Tick; bool went = false;
        // While he writes with his back to the hall, something goes through it. He hears it, if he listens.
        yield return () => { if (!went && w.Hero.Flat(wall) < 4.5f && w.Tick - since > 60) { went = true; w.Say("passes", new(4, -8, -124), East, 1, "it"); } return w.Done("map")(); };
        ((Walls)w.Chapter)._passed.Since = w.Tick; var friend = w.Find<Person>("danforth"); friend?.Stop().Go(1.3f, new Vector3(6.6f, -9, -131.8f)); w.Speak(Lines09.Abyss); w.Rest(); yield return w.Hush();
        var track = new Vector3(10, -8.8f, -128); w.Speak(Lines09.Floor); friend?.Face(() => track); w.Level.Add(new("track", track, "Touch the floor") { Hold = 1.2f, Grip = "touch", Reach = 2.6f }); w.Aim("Look at the floor behind you", handle: "track"); yield return w.Done("track"); w.Say("slime", track, Up, .5f, "track"); w.Speak(Lines09.Warm); yield return w.Hush();
    }
}
