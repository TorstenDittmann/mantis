using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 13, by Shoggoth, with Deep. Four bodies without heads, a mist, a voice. Run.</summary>
internal sealed class Tekelili() : Chapter(13, "chase", "Tekeli-li", "Below the city. 26 January 1931")
{
    public override Air Air => new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Cold = 4, Mist = .45f };
    public override string[] Packs => ["deep", "c12"];

    private static readonly Vector3 Bodies = BlindBirds.Polished + new Vector3(0, -5, -80);
    public override Beat[] Beats { get; } = [new("four", BlindBirds.Polished + new Vector3(0, -.3f, -24), 0, Four, "chase.four"), new("run", Bodies + new Vector3(0, 0, 4), 3.14f, Run, "chase.birds"), new("light", BlindBirds.Polished + new Vector3(0, 0, 6), 3.14f, Light, "chase.away")];
    public override Place[] Places() => [new DeepWay(cut: true), new Rough((_, level) => { var p = BlindBirds.Polished; level.Tunnel(p + new Vector3(0, 0, -19.2f), p + new Vector3(0, -8, -120), 4.6f, 4.6f, Stuff.Polished); level.Zones.Add(new("abyss", p + new Vector3(-4, -10, -121), p + new Vector3(4, 6, -19.4f), "tunnel") { Shelter = 1, Warmer = 14 }); })];
    public override void Set(World world)
    {
        world.Hero.Lit = true; world.Hero.Held = "torch"; ((Person)world.Bring(new Person("danforth", world.Level.Floor(world.Beat.Feet + new Vector3(1, .5f, world.Facts.Contains("chase.four") ? 2 : 1))))).Lit = true;
        for (int i = 0; i < 4; i++) world.Bring(new OldOne($"dead-{i}", world.Level.Floor(Bodies + new Vector3(i % 2 * 1.8f - .9f, 1, -4 - i * 1.4f)), i).Act("headless")); for (int i = 0; i < 9; i++) world.Bring(new Penguin($"bird-{i}", BlindBirds.Polished + new Vector3(i * 5 % 11 - 5, 0, i * 7 % 17 - 8), i, true));
    }
    private static IEnumerable<Func<bool>> Four(World w) { w.Find<Person>("danforth")!.Follow(() => w.Hero.Feet, 2); w.Play("dread", .6f); w.Aim("Go on, slowly", Bodies); yield return w.Near(Bodies, 3); w.Play("wrong", 1); w.Speak(Lines13.Four, Lines13.Slime); yield return w.Hush(); }
    private static IEnumerable<Func<bool>> Run(World w)
    {
        var it = (Shoggoth)w.Bring(new Shoggoth("it", BlindBirds.Polished + new Vector3(0, -8, -118), 3.14f)); w.Say("piping", it.Feet, default, 2, "it"); w.Speak(Lines13.Voice); w.Play("shoggoth", 1); yield return w.After(2); var cave = BlindBirds.Polished + new Vector3(0, 0, -7); w.Find<Person>("danforth")!.Go(4.1f, cave, cave + new Vector3(0, 0, 16)); it.Act("hunt").Follow(() => w.Hero.Feet, .5f, 3.7f); w.Aim("Run", cave);
        yield return () => { if (it.Caught(w)) w.Lose("caught"); return w.Near(cave, 3)(); };
    }
    private static IEnumerable<Func<bool>> Light(World w)
    {
        // Both torches full on it, for a breath, and you see it. Then up, through the birds.
        var it = (Shoggoth)w.Bring(new Shoggoth("it", BlindBirds.Polished + new Vector3(0, -2.5f, -34), 3.14f)); it.Act("hunt").Go(2.4f, BlindBirds.Polished + new Vector3(0, 0, -13)); var mouth = BlindBirds.Mouth; w.Find<Person>("danforth")!.Go(4.1f, [.. Cavern.Walk(Cavern.End, mouth.Z), mouth + new Vector3(0, 0, 10)]); w.Speak(Lines13.Subway); w.Aim("Up, to the vault", mouth); it.Follow(() => w.Hero.Feet, .5f, 3.3f);
        yield return () => { if (it.Caught(w)) w.Lose("caught"); return w.Near(mouth, 4)(); }; w.Beings.Remove(it); w.Rest(); w.Play("grief", .3f); yield return w.Hush();
    }
}
