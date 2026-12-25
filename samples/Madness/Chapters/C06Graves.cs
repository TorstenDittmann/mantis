using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 6, by Camp. What happened here? Dyer walks through what is left, counts the dead, and decides what the world may know.</summary>
internal sealed class Graves() : Chapter(6, "graves", "The Camp", "Lake's camp. 25 January 1931")
{
    public override Air Air => new() { SunHeight = 10, SunWay = 70, Wind = new(8, 2), Gusts = .4f, Drift = .5f, Cloud = .5f, Cold = -27 };
    public override string[] Packs => CampLook.Wide;

    private static readonly (string Name, Vector3 At, string Text)[] Traces =
    [
        ("plane", new(10, 1.5f, 40), "Look at the polished metal"), ("corral", new(34, .8f, 7), "Look at the broken wall"), ("tins", new(-6, .3f, -12), "Pick up a tin"), ("matches", new(-13, .3f, -13), "Pick up the matches"), ("furs", new(2, .4f, -20), "Lift the fur"), ("book", new(-19, .6f, -6), "Read Lake's notes"),
    ];
    public override Beat[] Beats { get; } =
    [
        new("arrival", new(6, 0, 30), 0, Arrival, "graves.seen"),
        new("traces", new(4, 0, 20), 0, Look, "graves.traces"),
        new("mounds", new(-24, 0, -10), 0, Mounds, "graves.mounds"),
        new("left", new(-30, 0, -28), 2.6f, Left, "graves.left"),
        new("report", new(-10, 0, -8), 0, Report, "graves.told"),
    ];
    public override Place[] Places() => [new CampGround(), CampGround.Range, new Rough((world, level) => { for (int i = 0; i < 6; i++) { var at = level.On(-40 - i % 3 * 5, -34 - i / 3 * 6); level.Stub(at - new Vector3(1.2f, .5f, 1.2f), at + new Vector3(1.2f, .7f, 1.2f), Stuff.Snow, i); } })];
    public override void Set(World world) { world.Bring(new Person("danforth", world.Level.On(4, 26))).Follow(() => world.Hero.Feet, 3); world.Bring(new Person("ropes", world.Level.On(0, 10), 1)); world.Bring(new Person("mctighe", world.Level.On(12, 34), 3)); Dead(world); }
    // Ten of them, in the lee of the wall for the planes. Five have been covered already. The others are as Ropes found them.
    private static void Dead(World world)
    {
        string[] covered = ["atwood", "mills", "boudreau", "orrendorf", "carroll"]; Vector3[] sheets = [new(.12f, .115f, .075f), new(.20f, .165f, .11f), new(.10f, .10f, .075f), new(.16f, .13f, .085f), new(.12f, .115f, .075f)];
        for (int i = 0; i < covered.Length; i++) Lay(covered[i], -11.5f + i * 1.9f, 36.4f + .3f * (i * 7 % 3), 0, MathF.PI + .12f * (i * 5 % 3 - 1), "still").Covered = sheets[i];
        Lay("fowler", .3f, 34.5f, .30f, 3.3f, "stiff-sit"); Lay("watkins", 2.2f, 34.7f, .16f, 2.8f, "stiff-cover"); Lay("moulton", 4.6f, 37.4f, .05f, 2.5f, "stiff-crawl"); Lay("mechanic-2", -1.3f, 36.8f, .04f, 1.9f, "stiff-lie"); Lay("mechanic-3", 6.8f, 40.5f, .06f, 2.2f, "stiff-crawl");
        Person Lay(string who, float x, float z, float deep, float yaw, string act) => ((Person)world.Bring(new Person(who, world.Level.On(x, z) - new Vector3(0, deep, 0), yaw))).Lay(act);
    }
    private static IEnumerable<Func<bool>> Arrival(World w) { w.Play("grief", .4f); w.Speak(Lines06.Arrival); var tents = w.Level.On(-6, -4); w.Aim("Look for the others", tents); yield return w.Near(tents, 5); w.Speak(Lines06.Dead); yield return w.Hush(); }
    private static IEnumerable<Func<bool>> Look(World w)
    {
        foreach (var (name, at, text) in Traces) w.Level.Add(new(name, w.Level.On(at.X, at.Z) + new Vector3(0, at.Y, 0), text, x => { x.Know($"graves.{name}"); x.Speak(Lines06.At(name)); }) { Hold = .8f, Grip = "touch" });
        foreach (var (name, _, _) in Traces) { w.Aim("Find out what happened here", handle: name); yield return w.Done(name); } yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Mounds(World w)
    {
        var first = w.Level.On(-40, -32) + new Vector3(0, .7f, 0); w.Speak(Lines06.Mounds); w.Level.Add(new("mound", first, "Open the snow grave") { Hold = 3, Grip = "wipe" }); w.Aim("Look at the mounds behind the camp", handle: "mound"); yield return w.Done("mound"); w.Play("wrong", .7f); w.Speak(Lines06.Buried, Lines06.Missing); yield return w.Hush(); w.Say("names", w.Hero.Eye); yield return () => w.Facts.Contains(Crew.Counted);
    }
    // One of the eight never left. It has waited in the wreck of the plane shelter.
    private static IEnumerable<Func<bool>> Left(World w)
    {
        w.Arms.Give(Weapon.Revolver, 24); w.Arms.Give(Weapon.Rifle, 10); w.Blow(w.Air with { Drift = .9f, Snow = .5f, Wind = new(17, 6) }, 20); var plane = w.Level.On(6, 30); w.Speak(Lines06.Noise); w.Aim("Something moves at the planes", plane, way: w.Level.On(4, 4)); yield return w.Near(plane, 9);
        w.Play("fight", 1); w.Bring(new OldOne("left", w.Level.On(10, 38), 3).Attack(5)); w.Say("piping", w.Level.On(10, 38), default, 2, "left"); yield return w.Won(); w.Play("dread", .4f); w.Speak(Lines06.Killed); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Report(World w)
    {
        var set = w.Level.On(-20, -6) + new Vector3(0, 1, 0); w.Level.Stub(set - new Vector3(.5f, 1, .4f), set, Stuff.Wood); w.Level.Add(new("lie", set + new Vector3(-.3f, .1f, 0), "Report a storm", x => { x.Know("graves.lied"); x.Level.Handle("truth")!.Used = true; }) { Grip = "touch" }); w.Level.Add(new("truth", set + new Vector3(.6f, .1f, 0), "Report what you saw", x => { x.Know("graves.honest"); x.Level.Handle("lie")!.Used = true; }) { Grip = "touch" });
        w.Speak(Lines06.World); w.Aim("Tell the world", handle: "lie"); yield return w.Done("lie"); w.Speak(Lines06.Told); w.Rest(); yield return w.Hush();
    }
}
