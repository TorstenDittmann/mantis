using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 12, by Deep, with Creatures and Shoggoth. Warm air, birds without eyes, a floor that something has polished.</summary>
internal sealed class BlindBirds() : Chapter(12, "birds", "Blind Birds", "Below the city. 26 January 1931")
{
    public override string Page => "We should have gone back. But we had seen the map, and we had to look into that abyss once, if only once. Then a penguin called in the dark.";
    public override Air Air => new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Cold = 2, Mist = .15f };
    public override string[] Packs => ["deep", "c12"];

    // A round vault a hundred feet wide and fifty high, a tunnel fifteen feet each way, and the polished cave of 75 by 50 feet.
    public static readonly Vector3 Vault = new(0, -8, -58), Mouth = new(0, -8, -73), Polished = new(0, -20, -165);
    public override Beat[] Beats { get; } = [new("bird", new(0, 0, 0), 0, Bird, "birds.met"), new("vault", new(0, -8, -46), 0, Rotunda, "birds.vault"), new("tunnel", Mouth + new Vector3(0, -.5f, -6), 0, Tunnel, "birds.polished"), new("near", Polished + new Vector3(0, 0, 9), 0, Near, "birds.near")];
    public override Place[] Places() => [new DeepWay()];
    public override void Set(World world)
    {
        world.Arms.Give(Weapon.Revolver, 30); world.Arms.Give(Weapon.Axe, 0); world.Arms.Give(Weapon.Flare, 6); world.Arms.Give(Weapon.Dynamite, 3); world.Hero.Lit = true; world.Hero.Held = "torch"; ((Person)world.Bring(new Person("danforth", world.Level.Floor(world.Beat.Feet + new Vector3(1.2f, .5f, 1.4f)))).Follow(() => world.Hero.Feet, 2.4f)).Lit = true;
        world.Bring(new Penguin("bird-0", world.Level.Floor(new(1, -3, -24)), 3, true)); for (int i = 1; i < 6; i++) world.Bring(new Penguin($"bird-{i}", Vault + new Vector3(-8 + i * 3, 0, 6 - i * 13 % 11), i, true));
    }
    private static IEnumerable<Func<bool>> Bird(World w)
    {
        w.Play("dread", .3f); yield return w.After(2); w.Say("squawk", new(1, -3, -24), default, 1, "bird-0"); w.Speak(Lines12.Sound); var bird = w.Find<Penguin>("bird-0")!; w.Aim("Go toward the sound", bird.Feet); yield return w.Beside(bird, 4); w.Speak(Lines12.Penguin); bird.Go(.8f, w.Level.Floor(new(0, -8, -50))); w.Aim("Follow the bird", Vault + new Vector3(0, 0, 11)); yield return w.Near(Vault + new Vector3(0, 0, 11), 3);
    }
    private static IEnumerable<Func<bool>> Rotunda(World w) { w.Speak(Lines12.Vault, Lines12.Warm); w.Aim("Find the mouth of the great tunnel", Mouth); yield return w.Near(Mouth, 3); w.Play("dread", .6f); }
    private static IEnumerable<Func<bool>> Tunnel(World w) { w.Speak(Lines12.Floor); w.Aim("Follow the tunnel down", Polished + new Vector3(0, 0, 9)); yield return w.Near(Polished + new Vector3(0, 0, 9), 3); w.Speak(Lines12.Carvings); yield return w.Hush(); }
    private static IEnumerable<Func<bool>> Near(World w)
    {
        // It passes from one side passage into another while the two stand in a niche with their torches out.
        var niche = Polished + new Vector3(-9, 0, 2); w.Speak(Lines12.Smell); w.Level.Add(new("niche", niche + new Vector3(0, 1.4f, 0), "Press yourself into the niche", x => { x.Hero.Lit = false; x.Be(new Look()); }) { Hold = .4f, Reach = 3 }); w.Aim("Hide, and put out the light", handle: "niche"); yield return w.Done("niche"); w.Play("shoggoth", .8f);
        var it = (Shoggoth)w.Bring(new Shoggoth("it", Polished + new Vector3(24, 0, -4))); it.Act("search").Go(2.6f, Polished + new Vector3(-24, 0, -4)); w.Say("piping", it.Feet, default, 1, "it"); yield return () => it.Arrived; w.Beings.Remove(it); w.Be(new Walk()); w.Hero.Lit = true; w.Speak(Lines12.After);
        // What it left on the floor crawls after them.
        w.Play("fight", 1); for (int i = 0; i < 5; i++) { var shed = w.Bring(new Shed($"shed-{i}", Polished + new Vector3(-5 + i * 2.4f, 0, -9 - i % 2))); (shed.Foe, shed.Life, shed.Fierce) = (true, 1, (2.6f + i * .2f, .12f)); } w.Aim("Burn them"); yield return w.Won(); w.Rest(); yield return w.Hush();
    }
}

/// <summary>The way from the city down to the abyss: chapters 12 and 13 share it. By Deep.</summary>
internal sealed class DeepWay : Place
{
    public override void Lay(World world, Level level)
    {
        level.Tunnel(new(0, 0, 5), new(0, 0, -8), 3.4f, 4, Stuff.Stone, Stuff.Stone); level.Tunnel(new(0, 0, -8), new(0, -8, -42), 3.4f, 4, Stuff.Stone, Stuff.Stone);
        var (v, p) = (BlindBirds.Vault, BlindBirds.Polished); level.Stub(v + new Vector3(-16, -.6f, -16), v + new Vector3(16, 0, 17), Stuff.Rock); for (int i = 0; i < 20; i++) { float a = i * MathF.Tau / 20; if (i is 0 or 10) continue; var at = v + new Vector3(15.6f * MathF.Sin(a), 0, 15.6f * MathF.Cos(a)); level.Stub(at + new Vector3(-2.6f, 0, -.4f), at + new Vector3(2.6f, 12, .4f), Stuff.Rock, -a); }
        level.Stub(v + new Vector3(-16, 15.2f, -16), v + new Vector3(16, 15.8f, 17), Stuff.Rock); level.Zones.Add(new("way", new(-3, -10, -42), new(3, 6, 6), "tunnel") { Shelter = 1 }); level.Zones.Add(new("vault", v - new Vector3(16, 1, 16), v + new Vector3(16, 16, 16), "vault") { Shelter = 1, Warmer = 6 });
        level.Tunnel(v + new Vector3(0, 0, -15), p + new Vector3(0, 0, 11.4f), 4.6f, 4.6f, Stuff.Rock); level.Zones.Add(new("tunnel", new(-4, -22, p.Z + 11), new(4, -2, v.Z - 15), "tunnel") { Shelter = 1, Warmer = 10 });
        level.Room(p + new Vector3(-7.6f, 0, -11.4f), p + new Vector3(7.6f, 7, 11.4f), Stuff.Polished, 4.6f, 4.6f, 4.6f, thick: .5f); level.Zones.Add(new("polished", p - new Vector3(9, 1, 12), p + new Vector3(9, 8, 12), "cave") { Shelter = 1, Warmer = 12 });
        level.Tunnel(p + new Vector3(0, 0, -11.4f), p + new Vector3(0, -8, -120), 4.6f, 4.6f, Stuff.Polished); level.Zones.Add(new("abyss", p + new Vector3(-4, -10, -121), p + new Vector3(4, 6, -11.4f), "tunnel") { Shelter = 1, Warmer = 14 });
    }
}
