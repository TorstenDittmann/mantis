using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 9, by Deep, with Carvings. The walls are covered with the history of the Old Ones, and where the torch falls on it, it begins to move.</summary>
internal sealed class Walls() : Chapter(9, "walls", "The Walls Remember", "Inside the city. 26 January 1931")
{
    public override Air Air => new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Cold = -18, Mist = .05f };
    public override string[] Packs => ["deep", "carvings", "c09"];

    // Rooms ten metres square and six high in a row to the north, a ramp down, and the school: 200 feet square and 60 high.
    private const float Wide = 9.2f, High = 6.1f; private static readonly string[] Histories = ["coming", "rebellion", "wars", "cold"];
    private static Vector3 Middle(int room) => room < 3 ? new(0, 0, -8 - room * 14) : new(0, -9, -106);
    private static Vector3 Wall(int room) => room < 3 ? Middle(room) + new Vector3(room % 2 == 0 ? Wide / 2 : -Wide / 2, 1.7f, 0) : new(0, -7.3f, -136.4f);

    public override Beat[] Beats { get; } =
    [
        new("coming", new(0, 0, -1.6f), 0, w => Room(w, 0), "walls.coming"), new("rebellion", Middle(1) + new Vector3(0, 0, 5.4f), 0, w => Room(w, 1), "walls.rebellion"), new("wars", Middle(2) + new Vector3(0, 0, 5.4f), 0, w => Room(w, 2), "walls.wars"),
        new("school", Middle(3) + new Vector3(0, 0, 26), 0, w => Room(w, 3), "walls.cold"), new("map", new(0, -9, -124), 0, Map, "walls.map"),
    ];
    public override Place[] Places() => [new Rough((world, level) =>
    {
        for (int i = 0; i < 3; i++) { var m = Middle(i); level.Room(m + new Vector3(-Wide / 2, 0, -4.4f), m + new Vector3(Wide / 2, High, 4.4f), Stuff.Stone, 2.6f, 2.6f, 3.7f); level.Tunnel(m + new Vector3(0, 0, 9.2f), m + new Vector3(0, 0, 4.9f), 2.6f, 3.7f, Stuff.Stone, Stuff.Stone); level.Zones.Add(new($"room-{i}", m - new Vector3(6, 1, 7), m + new Vector3(6, 7, 7), "hall") { Shelter = 1 }); }
        level.Tunnel(new(0, 0, -41), new(0, -9, -75), 3, 3.7f, Stuff.Stone, Stuff.Stone); level.Room(new(-30.5f, -9, -136.5f), new(30.5f, 9.3f, -75.5f), Stuff.Stone, 0, 3, 3.8f); level.Zones.Add(new("school", new(-31, -10, -137), new(31, 10, -75), "vault") { Shelter = 1 });
        for (int i = 0; i < 12; i++) { float x = i % 2 == 0 ? -16 : 16, z = -82 - i / 2 * 10; level.Stub(new(x - 1.2f, -9, z - 1.2f), new(x + 1.2f, 9.3f, z + 1.2f), Stuff.Stone); }
    }), new Memory([.. Enumerable.Range(0, 4).Select(i => { float yaw = i == 3 ? 0 : i % 2 == 0 ? MathF.PI / 2 : -MathF.PI / 2; var wall = Wall(i) with { Y = Middle(i).Y + .6f }; return (Histories[i], i == 3 ? wall + new Vector3(-2.74f, 0, .02f) : wall + new Vector3(i % 2 == 0 ? -.02f : .02f, 0, i % 2 == 0 ? -2.74f : 2.74f), yaw); })])];
    public override void Set(World world) { world.Hero.Lit = true; world.Hero.Held = "torch"; ((Person)world.Bring(new Person("danforth", world.Level.Floor(world.Beat.Feet + new Vector3(1.4f, .5f, 1)))).Follow(() => world.Hero.Feet, 2.4f)).Lit = true; }
    private static IEnumerable<Func<bool>> Room(World w, int i)
    {
        w.Play("wonder", .3f + i * .15f); w.Speak(Lines09.Before[i]); var wall = Wall(i); var stand = wall + (i < 3 ? new Vector3(i % 2 == 0 ? -2.4f : 2.4f, 0, 0) : new(0, 0, 3)); w.Aim(i < 3 ? "Go on, and leave paper behind you" : "Go down into the great hall", stand with { Y = Middle(i).Y }, way: i < 3 ? [Middle(i) + new Vector3(0, 0, 3)] : [Middle(3) + new Vector3(0, 0, 20)]);
        yield return w.Near(stand with { Y = Middle(i).Y }, 2); w.Level.Add(new("carving", wall, "Hold the light to the carving") { Hold = .8f, Grip = "touch", Reach = 4.2f }); w.Aim("Hold the light to the carving", handle: "carving"); yield return w.Done("carving"); w.Be(new Remember(Histories[i], wall)); yield return w.Walking(); w.Speak(Lines09.After[i]); yield return w.Hush();
        if (i < 2) { var next = Middle(i + 1) + new Vector3(0, 0, 5.4f); w.Aim("Go on, and leave paper behind you", next, way: [Middle(i) + new Vector3(0, 0, -3)]); yield return w.Near(next, 1.4f); }
        if (i == 2) { var down = new Vector3(0, -9, -80); w.Aim("Follow the ramp down", down, way: [Middle(2) + new Vector3(0, 0, -3), new(0, 0, -42)]); yield return w.Near(down, 2); }
    }
    private static IEnumerable<Func<bool>> Map(World w)
    {
        var wall = new Vector3(12, -7.3f, -136.4f); w.Level.Add(new("map", wall, "Copy the map into the notebook") { Hold = 4, Grip = "write", Reach = 4 }); w.Speak(Lines09.Map); w.Aim("Find the way to the abyss on the walls", handle: "map"); yield return w.Done("map"); w.Speak(Lines09.Abyss); w.Rest(); yield return w.Hush();
    }
}
