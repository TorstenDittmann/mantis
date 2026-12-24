using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 9, by Deep, with Carvings. The walls are covered with the history of the Old Ones, and where the torch falls on it, it begins to move.</summary>
internal sealed class Walls() : Chapter(9, "walls", "The Walls Remember", "Inside the city. 26 January 1931")
{
    public override string Page => "We tore paper and left it behind us, so that we should find the way out. The rooms were thirty feet square, and there was no hand's breadth of wall that did not tell of those who had made it.";
    public override Air Air => new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Cold = -18, Mist = .05f };
    public override string[] Packs => ["deep", "c09"];

    // Rooms ten metres square and six high in a row to the north, a ramp down, and the school: 200 feet square and 60 high.
    private const float Wide = 9.2f, High = 6.1f; private static readonly string[] Histories = ["coming", "rebellion", "wars", "cold"];
    private static Vector3 Middle(int room) => room < 3 ? new(0, 0, -8 - room * 14) : new(0, -9, -106);
    private static Vector3 Wall(int room) => room < 3 ? Middle(room) + new Vector3(room % 2 == 0 ? Wide / 2 : -Wide / 2, 1.7f, 0) : new(0, -7.3f, -136.4f);

    public override Beat[] Beats { get; } =
    [
        new("coming", new(0, 0, -1.6f), 0, w => Room(w, 0), "walls.coming"), new("rebellion", Middle(1) + new Vector3(0, 0, 5.4f), 0, w => Room(w, 1), "walls.rebellion"), new("wars", Middle(2) + new Vector3(0, 0, 5.4f), 0, w => Room(w, 2), "walls.wars"),
        new("school", Middle(3) + new Vector3(0, 0, 26), 0, w => Room(w, 3), "walls.cold"), new("map", new(0, -9, -124), 0, Map, "walls.map"),
    ];
    public override Place[] Places()
    {
        var halls = new Halls(); var mood = new Mood(); var last = halls.Passage("entry", new(0, 0, 1.4f), new(0, 0, -2.7f), 2.6f, 4.1f, mood with { Frost = .5f, Grit = .6f }, 1);
        for (int i = 0; i < 3; i++)
        {
            var m = Middle(i); if (i > 0) { var way = halls.Passage($"way-{i}", m + new Vector3(0, 0, 8.7f), m + new Vector3(0, 0, 5.3f), 2.6f, 4.1f, mood, 10 + i); halls.Door(last, way, m + new Vector3(0, 0, 9.2f)); last = way; }
            var room = halls.Box($"room-{i}", m - new Vector3(Wide / 2, 0, 4.4f), m + new Vector3(Wide / 2, High, 4.4f), mood with { History = Histories[i], Ice = i == 1 ? .5f : 0 }, 20 + i); halls.Door(last, room, m + new Vector3(0, 0, 4.9f)); halls.History(room, Wall(i), Histories[i]); last = room;
        }
        var ramp = halls.Passage("ramp", new(0, 0, -41.3f), new(0, -9, -74.6f), 3, 4.1f, mood with { Dust = .4f }, 30); halls.Door(last, ramp, new(0, 0, -40.8f));
        var school = halls.Box("school", new(-30.5f, -9, -136.5f), new(30.5f, 9.3f, -75.5f), mood with { History = "cold", Frost = .1f }, 40, 2.4f); halls.Door(ramp, school, new(0, -9, -75)); halls.History(school, new(0, -9, -136.5f), "cold", 10.97f, 5.49f);
        // The roof has come down in a corner of every room, and small stuff lies along the walls.
        for (int i = 0; i < 3; i++) { var m = Middle(i); float x = i % 2 == 0 ? -1 : 1; halls.Rubble.Heap(m + new Vector3(x * 3.4f, 0, -3.2f), 1.9f, 1.1f, 42, .9f, 5 + i).Scatter(m + new Vector3(-4.5f, 0, 4.2f), m + new Vector3(-4.5f, 0, -4.2f), -2.4f, 60, .22f, 9 + i).Scatter(m + new Vector3(4.5f, 0, -4.2f), m + new Vector3(4.5f, 0, 4.2f), -2.4f, 60, .22f, 19 + i); }
        return [halls, new Rough((world, level) =>
        {
            foreach (var room in halls.Rooms) level.Zones.Add(new(room.Name, room.Low - Vector3.One, room.Top + Vector3.One, room.Name == "school" ? "vault" : room.Name.StartsWith("room") ? "hall" : "tunnel") { Shelter = 1 });
            for (int i = 0; i < 12; i++) { float x = i % 2 == 0 ? -16 : 16, z = -82 - i / 2 * 10; level.Stub(new(x - 1.2f, -9, z - 1.2f), new(x + 1.2f, 9.3f, z + 1.2f), Stuff.Stone); }
        })];
    }
    public override void Set(World world) { world.Hero.Lit = true; world.Hero.Held = "torch"; ((Person)world.Bring(new Person("danforth", world.Level.Floor(world.Beat.Feet + new Vector3(1.4f, .5f, 1)))).Follow(() => world.Hero.Feet, 2.4f)).Lit = true; }
    private static IEnumerable<Func<bool>> Room(World w, int i)
    {
        w.Play("wonder", .3f + i * .15f); w.Speak(Lines09.Before[i]); var wall = Wall(i); var stand = wall + (i < 3 ? new Vector3(i % 2 == 0 ? -2.4f : 2.4f, 0, 0) : new(0, 0, 3)); w.Aim(i < 3 ? "Go on, and leave paper behind you" : "Go down into the great hall", stand with { Y = Middle(i).Y }, way: i < 3 ? [Middle(i) + new Vector3(0, 0, 3)] : [Middle(3) + new Vector3(0, 0, 20)]);
        yield return w.Near(stand with { Y = Middle(i).Y }, 2); w.Level.Add(new("carving", wall, "Hold the light to the carving") { Hold = .8f, Grip = "touch", Reach = 4.2f }); w.Aim("Hold the light to the carving", handle: "carving"); yield return w.Done("carving"); w.Be(new Remember(Histories[i])); yield return w.Walking(); w.Speak(Lines09.After[i]); yield return w.Hush();
        if (i < 2) { var next = Middle(i + 1) + new Vector3(0, 0, 5.4f); w.Aim("Go on, and leave paper behind you", next, way: [Middle(i) + new Vector3(0, 0, -3)]); yield return w.Near(next, 1.4f); }
        if (i == 2) { var down = new Vector3(0, -9, -80); w.Aim("Follow the ramp down", down, way: [Middle(2) + new Vector3(0, 0, -3), new(0, 0, -42)]); yield return w.Near(down, 2); }
    }
    private static IEnumerable<Func<bool>> Map(World w)
    {
        var wall = new Vector3(12, -7.3f, -136.4f); w.Level.Add(new("map", wall, "Copy the map into the notebook") { Hold = 4, Grip = "write", Reach = 4 }); w.Speak(Lines09.Map); w.Aim("Find the way to the abyss on the walls", handle: "map"); yield return w.Done("map"); w.Speak(Lines09.Abyss); w.Rest(); yield return w.Hush();
    }
}
