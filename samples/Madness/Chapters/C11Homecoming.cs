using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 11, by Creatures. "Poor devils! They were men." One of them wakes on a table, among animals that bark, and goes home.</summary>
internal sealed class Homecoming() : Chapter(11, "home", "Homecoming", "Before. The night of 24 January")
{
    public override string Page => "They had not been even savages, for what indeed had they done? That awful awakening in the cold of an unknown epoch. Poor Lake. Poor Gedney. And poor Old Ones.";
    public override string Eyes => "elder";
    public override Air Air => new() { SunHeight = 5, SunWay = 160, Wind = new(24, 12), Gusts = .9f, Snow = .8f, Drift = 1, Cloud = 1, Cold = -31 };
    public override string[] Packs => ["c03", "c08", "deep", "c11"];

    // First the camp, then the city from another side, far to the east of it, where the air still carries. Each part has ground of its own.
    private static readonly Vector3 City = new(2000, 300, 0);
    public override Beat[] Beats { get; } = [new("wake", new(-14, 0, -23), 2.6f, Wake, "home.awake"), new("flight", new(-30, 0, -40), 0, Flight, "home.flown"), new("home", City + new Vector3(0, 0, 40), 0, Home, "home.dead")];
    public override Place[] Places() => [new CampGround(), new Rough((world, level) =>
    {
        level.Stub(City + new Vector3(-60, -1, -117.8f), City + new Vector3(60, 0, 60), Stuff.Ice); for (int i = 0; i < 14; i++) { float x = i % 2 == 0 ? -18 : 18, z = 30 - i / 2 * 22; level.Stub(City + new Vector3(x - 11, 0, z - 9), City + new Vector3(x + 11, 14 + i * 7 % 23, z + 9), Stuff.Stone); }
        level.Tunnel(City + new Vector3(0, 0, -118), City + new Vector3(0, -14, -176), 4.6f, 4.6f, Stuff.Stone, Stuff.Stone);
    })];
    public override void Set(World world)
    {
        for (int i = 0; i < 7; i++) world.Bring(new OldOne($"kin-{i}", world.Level.On(-26 - i % 4 * 2.2f, -26 - i / 4 * 3)).Act("frozen")); world.Bring(new Person("lake", world.Level.On(-13, -19), 0)); for (int i = 0; i < 5; i++) world.Bring(new Dog($"dog-{i}", world.Level.On(30 + i * 2, 12)).Act("bark"));
    }
    private static IEnumerable<Func<bool>> Wake(World w)
    {
        w.Play("elder", .4f); w.Be(new Elder(), cut: true); w.Speak(Lines11.Wake); yield return w.After(4);
        for (int i = 0; i < 3; i++) { var kin = w.Find<OldOne>($"kin-{i}")!; w.Level.Add(new($"kin-{i}", kin.Feet + new Vector3(0, 1.4f, 0), "Warm it") { Hold = 1.5f, Reach = 3, Grip = "touch" }); w.Aim("Wake the others", handle: $"kin-{i}"); yield return w.Done($"kin-{i}"); kin.Act("stand").Follow(() => w.Hero.Feet, 3); w.Say("piping", kin.Head, default, 1, kin.Id); }
        // The animals attack. From this side they are fast, loud and many.
        w.Play("fight", .8f); w.Arms.Give(Weapon.Disturber, 24); foreach (var dog in w.Beings.OfType<Dog>()) (dog.Foe, dog.Life, dog.Fierce) = (true, .5f, (4.4f, .03f)); w.Aim("Get away from the animals"); yield return w.Won(); w.Rest(); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Flight(World w) { w.Speak(Lines11.Flight); w.Aim("Fly home, over the mountains", City); w.Be(new Fly([w.Level.On(-30, -40) + new Vector3(0, 2, 0), new(-100, 60, -300), new(-200, 160, -480), new(-60, 220, -560)], 24), cut: true); yield return w.Walking(); w.Hero.Place(w, City + new Vector3(0, 0, 40), 0); }
    private static IEnumerable<Func<bool>> Home(World w)
    {
        w.Blow(w.Air with { Wind = new(3, 0), Snow = 0, Drift = .1f, Cloud = .1f, SunHeight = 9, Gusts = .2f }, 0); w.Be(new Elder(), cut: true); w.Play("elder", .8f); w.Speak(Lines11.Home); var mouth = City + new Vector3(0, 0, -112); w.Aim("Look for the living", mouth); yield return w.Near(mouth, 4);
        w.Blow(w.Air with { Deep = 1, Wind = default }, 6); w.Speak(Lines11.Deep); var end = City + new Vector3(0, -13, -172); w.Aim("Go down to the sea", end); yield return w.Near(end, 4); w.Say("piping", end + new Vector3(0, 0, -30), default, 2); w.Speak(Lines11.Voice); w.Rest(); yield return w.Hush();
    }
}
