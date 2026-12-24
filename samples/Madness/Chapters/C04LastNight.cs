using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 4, by Camp. Gedney's last night: haul the fourteen in, hold the lamp for Lake's knife, build walls against the wind, and hear the dogs.</summary>
internal sealed class LastNight() : Chapter(4, "night", "The Last Night", "Lake's camp. 24 January 1931")
{
    public override string Page => "Fourteen of them, eight apparently perfect, and the dogs could not endure them. At eleven that night Lake wrote that the wind was coming up. It was the last we heard.";
    public override string Eyes => "gedney";
    public override Air Air => new() { SunHeight = 9, SunWay = 140, Wind = new(9, 5), Gusts = .5f, Drift = .5f, Cloud = .5f, Cold = -28 };
    public override string[] Packs => ["c03"];

    public override Beat[] Beats { get; } =
    [
        new("haul", new(-150, 0, -228), 2.6f, Haul, "night.hauled"),
        new("table", new(-12, 0, -8), 0, Knife, "night.cut"),
        new("walls", new(26, 0, 0), 2, Build, "night.walls"),
        new("storm", new(-8, 0, -9), 2.4f, Storm, "night.over"),
    ];
    public override Place[] Places() => [new CampGround()];
    public override void Set(World world)
    {
        world.Bring(new Person("lake", world.Level.On(-13, -21.6f), 3)); world.Bring(new Person("atwood", world.Level.On(-16, -20), 1)); world.Bring(new Person("moulton", world.Level.On(28, 8), 2)); world.Bring(new Person("carroll", world.Level.On(30, 20)));
        bool walled = world.Facts.Contains("night.walls"); for (int i = 0; i < 9; i++) world.Bring(new Dog($"dog-{i}", world.Level.On(31 + i % 3 * 2.4f, 11 + i / 3 * 2.4f), i).Act("growl")); if (world.Facts.Contains("night.hauled")) for (int i = 0; i < 8; i++) world.Bring(new OldOne($"old-{i}", world.Level.On(-26 - i % 4 * 2.2f, -26 - i / 4 * 3)).Act("frozen"));
    }
    private static IEnumerable<Func<bool>> Haul(World w) { var end = w.Level.On(-22, -20); w.Speak(Lines04.Dogs); w.Be(new Sledge(end, 6)); w.Aim("Bring the last three specimens to the camp", end); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Knife(World w)
    {
        var table = w.Level.On(CampGround.Table.X, CampGround.Table.Z) + new Vector3(0, 1, 0); w.Bring(new OldOne("cut", table with { Y = table.Y - 1 }, 1.5f).Act("cut")); w.Aim("Hold the lamp for Lake", table); yield return w.Near(table, 2.8f); w.Play("wrong", .7f); w.Speak(Lines04.Knife, Lines04.Brain, Lines04.Alive); w.Be(new Job("Hold the lamp still", table, 14, "cut")); yield return w.Walking(); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Build(World w)
    {
        w.Blow(w.Air with { Wind = new(16, 9), Gusts = .8f, Drift = .8f, Snow = .3f, Cloud = .8f }, 60); w.Speak(Lines04.Wind);
        for (int i = 0; i < 3; i++) { var at = w.Level.On(34 + 7 * MathF.Cos(3 + i * 1.1f), 14 + 7 * MathF.Sin(3 + i * 1.1f)); w.Aim("Build a wall of snow around the dogs", at); yield return w.Near(at, 2.4f); w.Be(new Job("Stack blocks of snow", at, 6, "snow")); yield return w.Walking(); }
    }
    private static IEnumerable<Func<bool>> Storm(World w)
    {
        w.Blow(w.Air with { Wind = new(26, 14), Gusts = 1, Drift = 1, Snow = .9f, Cloud = 1, SunHeight = 4 }, 20); w.Play("dread", .9f); w.Speak(Lines04.Quiet); yield return w.After(6); w.Say("howl", w.Level.On(34, 14), default, 2); w.Speak(Lines04.Barking); w.Arms.Give(Weapon.Rifle, 15); w.Arms.Give(Weapon.Flare, 3); var corral = w.Level.On(30, 9); w.Aim("See to the dogs", corral); yield return w.Near(corral, 4);
        foreach (var dog in w.Beings.OfType<Dog>()) dog.Go(6, w.Level.On(90, 60)); w.Say("tear", corral, default, 2); w.Speak(Lines04.Empty); var tent = w.Level.On(-10, -18); w.Aim("Get back to the tent", tent); yield return w.Near(tent, 5);
        // They are eight, and frightened. Hold out for as long as you can: the night ends the same way.
        w.Say("piping", w.Level.On(-26, -26), default, 1); w.Play("fight", 1); w.Speak(Lines04.They); var kin = w.Beings.OfType<OldOne>().Where(o => o.Doing == "frozen").ToArray(); for (int i = 0; i < 3 && i < kin.Length; i++) { kin[i].Attack(3 + i); yield return w.After(7); }
        yield return w.Won(); w.Say("piping", w.Hero.Feet, default, 2); w.Rest(); w.Be(new Look()); yield return w.After(4);
    }
}
