using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 3, by Camp. Gedney flies west with Lake, is forced down below mountains that no map has, and falls into a cave of bones.</summary>
internal sealed class Cave() : Chapter(3, "cave", "The Cave", "76° 15′ South, 113° 10′ East. 23 January 1931")
{
    public override string Page => "The start was made January 22nd at four in the morning. Two hours later came the first wireless message, and by evening Lake was past all advice. It was young Gedney who found the cave. I have often tried to think what he saw.";
    public override string Eyes => "gedney";
    public override Air Air => new() { SunHeight = 12, SunWay = 100, Wind = new(9, 3), Gusts = .5f, Drift = .4f, Cloud = .35f, Cold = -26 };

    public static readonly Vector3 Hole = new(-160, 0, -240); private const float Under = -9;
    public override Beat[] Beats { get; } =
    [
        new("west", new(0, 900, 6000), 0, West, "cave.landed"),
        new("boring", new(-20, 0, -8), 0, Boring, "cave.open"),
        new("bones", Hole + new Vector3(0, 0, 4), 0, Bones, "cave.bones"),
        new("stones", new(-164, Under, -262), 0, Stones, "cave.found"),
    ];
    public override Place[] Places() => [new CampGround(), new Rough((world, level) =>
    {
        // The hollow is seven or eight feet high and goes on in all directions. A shaft leads down into it.
        float top = level.Ground!.Height(Hole.X, Hole.Z); level.Zones.Add(new("cave", new(-200, Under - 1, -330), new(-120, Under + 3, -238), "cave") { Shelter = 1, Warmer = 8 });
        level.Room(new(-190, Under, -300), new(-130, Under + 2.4f, -244), Stuff.Rock, roof: false); for (int i = 0; i < 14; i++) { float x = -186 + i * 17 % 52, z = -294 + i * 23 % 44; level.Stub(new(x, Under, z), new(x + 1.4f, Under + 2.4f, z + 1.2f), Stuff.Rock, i); }
    })];
    public override void Set(World world)
    {
        world.Bring(new Person("lake", world.Level.On(-157, -236), 2)); world.Bring(new Person("moulton", world.Level.On(-156, -243))); world.Bring(new Person("atwood", world.Level.On(-150, -238))); foreach (var (name, i) in ((string[])["carroll", "orrendorf", "fowler", "mills"]).Select((n, i) => (n, i))) world.Bring(new Person(name, world.Level.On(-6 + i * 4, -14 - i * 2), i));
        for (int i = 0; i < 6; i++) world.Bring(new Dog($"dog-{i}", world.Level.On(20 + i * 2, 12)));
    }
    private static IEnumerable<Func<bool>> West(World w) { w.Play("awe", .6f); w.Speak(Lines03.Range, Lines03.Peaks, Lines03.Down); w.Be(new Fly([new(0, 900, 6000), new(300, 1100, 3400), new(-200, 700, 1200), new(-40, 12, 200), w.Level.On(-20, -8) + new Vector3(0, 1.7f, 0)], 85, pilot: false), cut: true); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Boring(World w)
    {
        var at = w.Level.On(Hole.X + 2, Hole.Z + 2); w.Aim("Bring the drill to the sandstone", at); yield return w.Near(at, 3); w.Be(new Job("Drill", at, 9, "drill")); yield return w.Walking(); w.Say("blast", at, Vector3.UnitY, 3); w.Speak(Lines03.Hole); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Bones(World w)
    {
        w.Level.Add(new("down", w.Level.On(Hole.X, Hole.Z) + new Vector3(0, .3f, 0), "Climb down into the hole", x => { x.Hero.Place(x, new(-160, Under, -248), 0); x.Hero.Lit = true; x.Blow(x.Air with { Deep = 1, Wind = default }, 0); }) { Hold = 1, Grip = "take" }); w.Aim("Climb down", handle: "down"); yield return w.Done("down");
        w.Play("wonder", .4f); var finds = (ReadOnlySpan<(string, Vector3, string)>)[("shells", new(-172, Under + .6f, -262), "Pick up the shells"), ("skull", new(-150, Under + .8f, -276), "Turn the skull"), ("print", new(-168, Under + .9f, -288), "Wipe the slab")];
        foreach (var (name, at, text) in finds) w.Level.Add(new(name, at, text) { Hold = 1.2f, Grip = "wipe" }); foreach (string name in (string[])["shells", "skull", "print"]) { w.Aim("Look at what lies here", handle: name); yield return w.Done(name); }
        w.Speak(Lines03.Bones); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Stones(World w)
    {
        w.Hero.Lit = true; w.Blow(w.Air with { Deep = 1, Wind = default }, 0); w.Level.Add(new("star", new(-176, Under + .3f, -280), "Lift the green stone") { Hold = 1.5f, Grip = "take" }); w.Aim("Go deeper into the hollow", handle: "star"); yield return w.Done("star"); w.Speak(Lines03.Star);
        for (int i = 0; i < 5; i++) w.Bring(new OldOne($"old-{i}", new(-146 - i * 2.4f, Under, -292 - i % 2 * 3), i).Act("frozen")); var barrel = new Vector3(-150, Under + 1, -288); w.Play("wrong", .8f); w.Aim("Something lies behind the pillars", barrel); yield return w.Near(barrel, 3); w.Be(new Job("Free it from the ice", barrel, 9, "chip")); yield return w.Walking(); w.Speak(Lines03.Fourteen); w.Rest(); yield return w.Hush();
    }
}

/// <summary>Lake's camp below the mountains: ground, tents, planes, dogs' corral. Chapters 3, 4, 6, 11 and 14 share it, and it changes by the facts. By Camp.</summary>
internal sealed class CampGround : Place
{
    public static readonly Vector3 Table = new(-14, 0, -20), Corral = new(34, 0, 14), Tents = new(-8, 0, -14), Planes = new(10, 0, 44), Wireless = new(-20, 0, -6);
    public override void Lay(World world, Level level)
    {
        level.Land(Range.Height, new(-80, -120), 520, 2, (_, _) => Stuff.Packed); bool wrecked = world.Facts.Contains("night.over");
        for (int i = 0; i < 4; i++) { var at = level.On(-14 + i * 7, -14 - i % 2 * 6); level.Stub(at - new Vector3(2, .3f, 1.6f), at + new Vector3(2, wrecked ? .3f : 2.2f, 1.6f), Stuff.Cloth, i * .2f); }
        for (int i = 0; i < 4; i++) { var at = level.On(-10 + i * 18, 48); level.Stub(at + new Vector3(-1, 0, -6), at + new Vector3(1, 2.8f, 7), Stuff.Metal); level.Stub(at + new Vector3(-9, 2.6f, -2.5f), at + new Vector3(9, 2.8f, .5f), Stuff.Metal); }
        if (world.Facts.Contains("night.walls")) for (int i = 0; i < 9; i++) if (i != 4) { var at = level.On(34 + 7 * MathF.Cos(i * .7f), 14 + 7 * MathF.Sin(i * .7f)); level.Stub(at - new Vector3(2, .4f, .4f), at + new Vector3(2, wrecked ? .8f : 1.7f, .4f), Stuff.Snow, -i * .7f + 1.57f); }
    }
}
