using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 1, by Ice. The landing on Ross Island: boats between floes, penguins, dogs, and the sledges up the ice barrier.</summary>
internal sealed class WhiteSouth() : Chapter(1, "south", "The White South", "Ross Island, Antarctica. 9 November 1930")
{
    public override string Page => "I am forced into speech because men of science have refused to follow my advice without knowing why. Doubt of the real facts, as I must reveal them, is inevitable; yet, if I suppressed what will seem extravagant and incredible, there would be nothing left.";
    public override Air Air => new() { SunHeight = 14, SunWay = 60, Wind = new(3, 2), Cold = -9, Cloud = .15f };

    // The sea is at height zero. The shore is at z -40, the barrier 55 metres high from z -130 on, and one ramp of snow leads up.
    private static readonly Vector3 Boat = new(4.9f, 5.4f, 74), Shore = new(0, .6f, -46), Sled = new(8, 2, -70), Top = new(0, 55, -430), Mast = new(6, 55, -452);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Height(float x, float z)
    {
        float beach = -7 + 7.4f * Smooth(-10, -44, z) + 3 * Smooth(-46, -110, z), ramp = 55 * Smooth(-125, -425, z), cliff = 55 * Smooth(-132, -140, z), beside = Smooth(26, 34, MathF.Abs(x)); return beach + float.Lerp(ramp, cliff, beside) * .94f;
    }

    public override Beat[] Beats { get; } =
    [
        new("deck", new(-1, 4.6f, 84), 0, Deck, "south.boat"),
        new("floes", new(8, 0, 60), 0, Floes, "south.landed"),
        new("beach", Shore, 0, Beach, "south.loaded"),
        new("barrier", new(6, 3, -74), 0, Barrier, "south.barrier"),
        new("camp", Top, 0, Camp, "south.done"),
    ];

    public override Place[] Places() => [new Rough((world, level) =>
    {
        level.Land(Height, new(0, -180), 420, stuff: (x, z) => z > -100 ? Stuff.Gravel : Stuff.Snow);
        // The brig Arkham at anchor, and the water with its floes.
        level.Stub(new(-5, 1, 62), new(5, 4.6f, 104), Stuff.Wood); level.Stub(new(-5, 4.6f, 62), new(-4.6f, 5.7f, 104), Stuff.Wood); level.Stub(new(4.6f, 4.6f, 76), new(5, 5.7f, 104), Stuff.Wood); level.Stub(new(4.6f, 4.6f, 62), new(5, 5.7f, 72), Stuff.Wood); level.Stub(new(4.6f, 4.6f, 72), new(5, 5.2f, 76), Stuff.Wood);
        level.Stub(new(-.25f, 4.6f, 80), new(.25f, 26, 80.5f), Stuff.Wood); level.Stub(new(-.25f, 4.6f, 95), new(.25f, 24, 95.5f), Stuff.Wood);
        level.Stub(new(-300, -.4f, -36), new(300, -.1f, 300), Stuff.Water); for (int i = 0; i < 24; i++) { var at = new Vector3((i * 53 % 90 - 45) * 1.6f, 0, 40 - i * 41 % 70); if (MathF.Abs(at.X) > 7) level.Stub(at - new Vector3(2.5f + i % 3, .3f, 2 + i % 4), at + new Vector3(2.5f + i % 3, .5f, 2 + i % 4), Stuff.Ice, i); }
        level.Stub(new(7, 2, -73), new(9, 2.6f, -69), Stuff.Wood);
    })];

    public override void Set(World world)
    {
        world.Bring(new Person("pabodie", world.Level.Floor(new(2, 4.6f, 80)))); world.Bring(new Person("lake", world.Level.On(-6, -62))); world.Bring(new Person("gedney", world.Level.On(5, -66), 2)); world.Bring(new Person("danforth", world.Level.On(-3, -440)));
        for (int i = 0; i < 12; i++) world.Bring(new Penguin($"penguin-{i}", world.Level.On(-14 + i * 5 % 31, -50 - i * 7 % 19), i)); for (int i = 0; i < 3; i++) world.Bring(new Seal($"seal-{i}", world.Level.On(-22 - i * 4, -47), i)); for (int i = 0; i < 7; i++) world.Bring(new Dog($"dog-{i}", world.Level.On(6 + i % 2, -78 - i * 1.1f)));
    }

    private static IEnumerable<Func<bool>> Deck(World w)
    {
        w.Play("departure", .3f); w.Level.Add(new("boat", Boat, "Climb down into the boat") { Hold = .6f, Grip = "take" }); yield return w.After(1); w.Speak(Lines01.Deck, Lines01.Erebus); w.Aim("Go to the boats", handle: "boat", way: [new(2.6f, 4.6f, 76)]); yield return w.Done("boat");
    }
    private static IEnumerable<Func<bool>> Floes(World w) { w.Be(new Row(Shore), cut: true); w.Aim("Row to the shore", Shore); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Beach(World w)
    {
        w.Speak(Lines01.Landing);
        foreach (var (name, at) in (ReadOnlySpan<(string, Vector3)>)[("crate", new(-7, 0, -52)), ("fuel", new(3, 0, -51)), ("wireless", new(-2, 0, -58))]) { var on = w.Level.Floor(at with { Y = 3 }); w.Level.Stub(on - new Vector3(.4f, 0, .3f), on + new Vector3(.4f, .6f, .3f), Stuff.Wood); w.Level.Add(new(name, on + new Vector3(0, .6f, 0), $"Lift the {name}") { Hold = .5f, Grip = "take" }); }
        foreach (string load in (string[])["crate", "fuel", "wireless"])
        {
            w.Aim("Carry the loads to the sledge", handle: load); yield return w.Done(load); w.Level.Add(new("sledge", Sled + new Vector3(0, .6f, 0), $"Lash the {load} down") { Hold = .8f, Grip = "pull" }); w.Aim("Carry the loads to the sledge", handle: "sledge"); yield return w.Done("sledge");
        }
    }
    private static IEnumerable<Func<bool>> Barrier(World w) { w.Speak(Lines01.Barrier); w.Be(new Sledge(Top)); w.Aim("Drive the dogs up the barrier", Top); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Camp(World w) { w.Play("awe", .4f); w.Aim("Raise the wireless mast", Mast); yield return w.Near(Mast, 3); w.Be(new Job("Haul on the rope", Mast + new Vector3(0, 3, 0), 6, "haul")); yield return w.Walking(); w.Speak(Lines01.Mast); w.Rest(); yield return w.Hush(); }
}
