using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 10, by Deep. A smell of petrol where nobody can have been, a hidden camp in a small room, and three sledges in a round tower.</summary>
internal sealed class Petrol() : Chapter(10, "petrol", "Petrol", "Inside the city. 26 January 1931")
{
    public override Air Air => new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Cold = -16, Mist = .1f };
    public override string[] Packs => [.. DeepFinish.Packs, .. Finds.Packs, "carvings", "c10"];

    // The round tower is 200 feet wide and open to the sky. Its ramp winds up 60 feet to the ice.
    public static readonly Vector3 Tower = new(-26, 0, -110); public const float Round = 30.5f;
    public override Beat[] Beats { get; } = [new("smell", new(0, 0, 0), 0, Smell, "petrol.smell"), new("room", new(0, 0, -36), 0, Room, "petrol.room"), new("tower", new(-26, 0, -72), 0, Hall, "petrol.found")];
    public override Place[] Places() => [new Rough((world, level) =>
    {
        level.Tunnel(new(0, 0, 4), new(0, 0, -40), 3.2f, 3.6f, Stuff.Stone, Stuff.Stone); level.Room(new(-3, 0, -46.6f), new(3, 6, -40.6f), Stuff.Stone, 0, 2.6f, 3); level.Zones.Add(new("cube", new(-3.5f, -1, -47), new(3.5f, 7, -40), "hall") { Shelter = 1 });
        // A side door of the tunnel, and the way round to the tower.
        level.Zones.Add(new("tunnel", new(-30, -1, -40), new(3, 5, 5), "tunnel") { Shelter = 1 });
    }), new RoundTower(), new Finds(new Finds.Left(Laid.Pockets, new(2.0f, 0, -42.3f), -.6f))];
    public override void Set(World world) { world.Arms.Give(Weapon.Revolver, 24); world.Arms.Give(Weapon.Axe, 0); world.Arms.Give(Weapon.Flare, 3); world.Hero.Lit = true; world.Hero.Held = "torch"; ((Person)world.Bring(new Person("danforth", world.Level.Floor(world.Beat.Feet + new Vector3(1, .5f, 1.4f)))).Follow(() => world.Hero.Feet, 2.4f)).Lit = true; }
    private static IEnumerable<Func<bool>> Smell(World w) { w.Play("dread", .4f); yield return w.After(2); w.Speak(Lines10.Smell); w.Aim("Follow the smell", new(0, 0, -36)); yield return w.Near(new(0, 0, -36), 2); }
    private static IEnumerable<Func<bool>> Room(World w)
    {
        w.Speak(Lines10.Camp); foreach (var (name, at, text) in (ReadOnlySpan<(string, Vector3, string)>)[("cans", new(-1.6f, .4f, -44), "Pick up the tin"), ("fire", new(1.4f, .4f, -44.6f), "Look at the burnt patch"), ("sketch", new(0, .5f, -45.4f), "Unfold the paper")]) w.Level.Add(new(name, at, text) { Hold = .8f });
        foreach (string name in (string[])["cans", "fire", "sketch"]) { w.Aim("Look at what lies in the room", handle: name); yield return w.Done(name); } w.Play("wrong", .7f); w.Speak(Lines10.Sketch, Lines10.Tower); yield return w.Hush();
        w.Level.Add(new("door", new(0, 1.3f, -46.4f), "Squeeze through the gap", x => { x.Hero.Place(x, new(-26, 0, -66), 0); x.Find<Person>("danforth")?.Put(new(-25, 0, -64), 0); x.Blow(x.Air with { Deep = .62f, SunHeight = 5 }, .5f); }) { Hold = 1 }); w.Aim("Go on to the round tower", handle: "door"); yield return w.Done("door"); w.Aim("Go on to the round tower", new(-26, 0, -78)); yield return w.Near(new(-26, 0, -78), 2);
    }
    // Where one stands beside the third sledge.
    private static Vector3 Yard => RoundTower.Stand(2) + new Vector3(1.0f, 0, .95f);
    private static IEnumerable<Func<bool>> Hall(World w)
    {
        w.Blow(w.Air with { Deep = .15f, SunHeight = 5 }, 2.5f); w.Play("city", .4f); w.Aim("Follow the tracks", RoundTower.Bend); yield return w.Near(RoundTower.Bend, 3);
        // The heap of stones has hidden them until now.
        w.Speak(Lines10.Sledges); w.Aim("Look at the sledges", Yard); yield return w.Near(Yard, 1.6f); w.Level.Add(new("tarpaulin", RoundTower.Stand(2) + new Vector3(.42f, .72f, -.38f), "Lift the tarpaulin", x => x.Know(RoundTower.Bare)) { Hold = 2.5f, Grip = "pull" }); w.Aim("Look at the sledges", handle: "tarpaulin"); yield return w.Done("tarpaulin"); w.Play("grief", .9f); w.Speak(Lines10.Gedney, Lines10.Diary); yield return w.Hush(); w.Say("names", w.Hero.Eye, what: "gedney"); yield return () => w.Facts.Contains(Crew.Found);
        // The last two who are not below. They come down the ramp to what they have packed.
        w.Play("fight", 1); w.Bring(new OldOne("keeper-0", new(-26, 0, -136), 3).Attack(3)); w.Bring(new OldOne("keeper-1", new(-16, 0, -128), 3).Attack(3)); w.Arms.Give(Weapon.Dynamite, 4); w.Aim("Fight them off"); yield return w.Won(); w.Rest(); w.Play("grief", .6f); w.Speak(Lines10.Down); yield return w.Hush();
    }
}
