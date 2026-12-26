using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 12, by Deep, with Creatures and Shoggoth. Warm air, birds without eyes, a floor that something has polished.</summary>
internal sealed class BlindBirds() : Chapter(12, "birds", "Blind Birds", "Below the city. 26 January 1931")
{
    public override Air Air => new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Cold = 2, Mist = .4f };
    public override string[] Packs => [.. DeepFinish.Packs, .. Finds.Packs, "copies", "carvings", "newest", "c12"];

    // A round vault a hundred feet wide and fifty high, a tunnel fifteen feet each way, and the polished cave of 75 by 50 feet.
    public static readonly Vector3 Vault = new(0, -8, -58), Mouth = new(0, -8, -73), Polished = new(0, -20, -165);
    public override Beat[] Beats { get; } = [new("bird", new(0, 0, 0), 0, Bird, "birds.met"), new("vault", new(0, -8, -46), 0, Rotunda, "birds.vault"), new("tunnel", Mouth + new Vector3(0, -.5f, -6), 0, Tunnel, "birds.polished"), new("near", Polished + new Vector3(0, 0, 9), 0, Near, "birds.near")];
    public override Place[] Places() => [new DeepWay(), new Crack(broken: true), new Fresh(), new Speck(), new Menagerie("bird"), new Finds(new Finds.Left(Laid.Stone, new(-2.7f, -3.5f, -24.4f), .5f)), new Papers(new Papers.Left(Paper.Names, new(-2.7f, -3.5f + Finds.High, -24.4f), 1.3f))];
    private Harken _harken = new(); private Watched _watched = new(); private float _glow;
    /// <summary>What goes on at the newest carvings.</summary>
    public Watched Watched => _watched;
    /// <summary>Something that shines goes by at the end of the tunnel: from 1, when it comes, to 0, when it is gone.</summary>
    public float Glow => _glow;
    /// <summary>The sheet of paper on the landing.</summary>
    public override void Rehearse(World world) { if (world.Beat.Name == "bird") world.Hero.Place(world, new(-2.4f, -3.4f, -22.6f), 0); }
    public override void Set(World world)
    {
        (_harken, _watched, _glow) = (new(), new(), 0);
        world.Arms.Give(Weapon.Revolver, 30); world.Arms.Give(Weapon.Axe, 0); world.Arms.Give(Weapon.Flare, 6); world.Arms.Give(Weapon.Dynamite, 3); world.Hero.Lit = true; world.Hero.Held = "torch"; ((Person)world.Bring(new Person("danforth", world.Level.Floor(world.Beat.Feet + new Vector3(1.2f, .5f, 1.4f)))).Follow(() => world.Hero.Feet, 2.4f)).Lit = true;
        world.Bring(new Penguin("bird-0", world.Level.Floor(new(1, -3, -24)), 3, true)); ((Flock)world.Bring(new Flock("flock", world.Level.Floor(Vault + new Vector3(0, .5f, 1)), 16))).Gather(world); ((Flock)world.Bring(new Flock("cave", world.Level.Floor(Polished + new Vector3(0, .5f, 1.4f)), 13))).Gather(world);
    }
    public override void Tick(World world) => _watched.Tick(world, _harken);
    private static IEnumerable<Func<bool>> Bird(World w)
    {
        w.Play("dread", .3f); yield return w.After(2); w.Say("squawk", new(1, -3, -24), default, 1, "bird-0"); w.Speak(Lines12.Sound); var bird = w.Find<Penguin>("bird-0")!; w.Aim("Go toward the sound", bird.Feet); yield return w.Beside(bird, 4); w.Speak(Lines12.Penguin); bird.Go(.8f, w.Level.Floor(new(0, -8, -50))); w.Aim("Follow the bird", Vault + new Vector3(0, 0, 11)); yield return w.Near(Vault + new Vector3(0, 0, 11), 3);
    }
    // They stand in the warm air before the mouth, so close that nobody gets by. They give way to him who comes slowly, and they hear it before he does.
    private static IEnumerable<Func<bool>> Rotunda(World w)
    {
        var me = (BlindBirds)w.Chapter; var flock = w.Find<Flock>("flock")!; flock.Home = Mouth + new Vector3(0, 0, 3.4f); w.Speak(Lines12.Vault, Lines12.Warm); w.Aim("Go down through the great mouth", Mouth + new Vector3(0, 0, 8)); yield return w.Near(Mouth + new Vector3(0, 0, 8), 2);
        for (int i = 0; i < 2; i++)
        {
            flock.Dread = Mouth + new Vector3(0, -2, -24); if (i == 0) w.Speak(Lines12.Birds); me._harken.Begin(w, Mouth + new Vector3(0, -2, -40), i == 0 ? 6 : 5); yield return () => me._harken.Over(w); flock.Dread = null; yield return () => !flock.Hushed;
            var next = Mouth + new Vector3(0, 0, i == 0 ? 3.2f : -3); w.Aim("Go slowly through the birds", next); yield return () => w.Hero.Feet.Z < next.Z + 1.5f;
        }
    }
    // One of them goes down before them. It walks as long as there is nothing to hear.
    private static IEnumerable<Func<bool>> Tunnel(World w)
    {
        var me = (BlindBirds)w.Chapter; var bird = w.Find<Penguin>("bird-0")!; bird.Put(w.Level.Floor(Cavern.Way(Mouth.Z - 13) + new Vector3(0, .5f, 0)), 0); w.Speak(Lines12.Floor); float[] stops = [Mouth.Z - 27, Mouth.Z - 48, Cavern.End + 13]; float from = Mouth.Z - 13;
        for (int i = 0; i < 3; i++)
        {
            foreach (var step in Cavern.Walk(from, stops[i]))
            {
                // It waits for them, as far ahead as their light reaches.
                w.Aim("Stay behind the bird", bird.Feet + new Vector3(0, 1.5f, 0)); yield return () => w.Hero.Feet.Z - bird.Feet.Z < 9; bird.Act(null).Face(null).Go(w.Hero.Flat(bird.Feet) < 5 ? 2.3f : 1.7f, w.Level.Floor(step + new Vector3(0, .5f, 0)));
                yield return () => { w.Aim("Stay behind the bird", bird.Feet + new Vector3(0, 1.5f, 0)); return bird.Arrived; };
            }
            from = stops[i]; bird.Stop(); bird.Hark = Cavern.Way(Cavern.End); bird.Act(i == 2 ? "fear" : "hark"); if (i == 2) w.Speak(Lines12.Bird); me._harken.Begin(w, Cavern.Way(Cavern.End - 1), 5 + i, i == 2);
            var friend = w.Find<Person>("danforth"); if (i == 2) { me._glow = 1; if (friend != null) friend.Lit = false; } yield return () => { if (me._glow > 0) me._glow = MathF.Max(0, me._glow - 1 / 420f); return me._harken.Over(w); }; bird.Hark = null; bird.Act("call"); w.Say("squawk", bird.Head, default, .7f, bird.Id); yield return w.After(1);
        }
        me._glow = 0; if (w.Find<Person>("danforth") is { } man) man.Lit = true; /* Along the bends, or it walks through the rock. */ bird.Act(null).Go(3, [.. Cavern.Walk(from, Cavern.End).Append(Polished + new Vector3(-1, 0, 7)).Append(Polished + new Vector3(-6, 0, 5)).Select(p => w.Level.Floor(p + new Vector3(0, .5f, 0)))]); w.Aim("Follow it into the cave", Polished + new Vector3(0, 1.4f, 8)); yield return w.Near(Polished + new Vector3(0, 0, 9), 3); w.Speak(Lines12.Carvings); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Near(World w)
    {
        // The birds in the cave talk, and stop. Whoever stands among them without a light and without a step is one of them. It passes at arm's length and listens.
        // Whoever was heard on the way down has less time, and it is surer of him.
        var me = (BlindBirds)w.Chapter; var flock = w.Find<Flock>("cave")!; var from = Polished + new Vector3(24, 0, -4); flock.Dread = from; w.Speak(Lines12.Quiet, Lines12.Smell); var friend = w.Find<Person>("danforth")!;
        w.Level.Add(new("among", flock.Home + new Vector3(0, 1.3f, 0), "Stand among them, and put out the light", x => x.Hero.Lit = false) { Hold = .4f, Reach = 2.4f }); w.Aim("Hide among the birds, and put out the light", handle: "among"); int since = w.Tick; yield return () => w.Done("among")() || w.Tick - since > 60 * (me._harken.Heard > 1 ? 9 : 16);
        friend.Lit = false; w.Rest(); w.Blow(w.Coming with { Dark = 1 }, 5); w.Play("shoggoth", .8f); var it = (Shoggoth)w.Bring(new Shoggoth("it", from)); it.Eyes = 1; it.Lantern = .014f; it.Act("search").Go(2.6f, Polished + new Vector3(1.5f, 0, -4)); w.Say("piping", it.Feet, default, 1, "it"); int again = Math.Min(w.Again, 4), sure = Math.Max(0, Math.Min(2, me._harken.Heard) - again) * 25; // Each time it takes a little longer to be sure.
        bool Hears() { bool finds = Exact.Length(it.Feet - w.Hero.Feet) < (w.Hero.Lit ? 20 : 11) && (w.Hero.Lit || w.Hero.Speed > .9f || w.Hero.Noise > 4 || flock.Cover < .1f || flock.Angry); sure = Math.Clamp(sure + (finds ? 2 : -1), 0, 200); it.Act(sure > 60 ? "hunt" : "search"); if (sure > 130 + 15 * again && w.Role is not Taken) w.Be(new Taken(it)); return sure < 60; }
        // It stops before them and feels for what does not belong there. Whoever holds still while an eye opens before his face is a bird.
        yield return () => Hears() && it.Arrived; w.Say("piping", it.Feet, default, .6f, "it"); int stood = w.Tick; yield return () => Hears() && w.Tick - stood > 50; it.Feel(w); yield return () => Hears() && !it.Feels; stood = w.Tick; yield return () => Hears() && w.Tick - stood > 40; it.Go(2.6f, Polished + new Vector3(-24, 0, -4)); yield return () => Hears() && it.Arrived;
        // They begin to talk again, and that is how one knows.
        w.Beings.Remove(it); flock.Dread = null; yield return () => !flock.Hushed; yield return w.After(1.5f); w.Blow(w.Coming with { Dark = 0 }, 1); w.Hero.Lit = friend.Lit = true; w.Speak(Lines12.After); yield return w.After(3); flock.Home = Polished + new Vector3(-9, 0, 3);
        // What it left on the floor crawls after them.
        // First one of them calls, and holds up what is meant to be a head. Then all of them come.
        var sheds = new Shed[5]; for (int i = 0; i < 5; i++) { sheds[i] = (Shed)w.Bring(new Shed($"shed-{i}", Polished + new Vector3(-5 + i * 2.4f, 0, -9 - i % 2), 3.14f)); (sheds[i].Life, sheds[i].Fierce) = (1, (2.6f + i * .2f, .12f)); sheds[i].Act("still"); }
        sheds[2].Act("call"); w.Speak(Lines12.False); w.Aim("Who is calling?", sheds[2].Feet); int called = w.Tick; yield return () => w.Tick - called > 60 * 9 || w.Hero.Flat(sheds[2].Feet) < 4 || sheds.Any(s => s.Life < 1);
        // The mist flows off while he fights: in the beam it would be a white wall, and what comes at him has to be seen.
        w.Blow(w.Coming with { Mist = .12f }, 2.5f); w.Play("fight", 1); foreach (var shed in sheds) if (!shed.Dead) shed.Foe = true; w.Aim("Burn them"); w.MarkFoes(); yield return w.Won(); w.Rest(); yield return w.Hush(); yield return w.After(2.2f);
        // They were five, and he has counted five. The sixth has waited behind his back, and it has learned what a man says to his dog.
        var (left, right) = (Polished + new Vector3(-5, 0, -9), Polished + new Vector3(4.6f, 0, -9)); float Behind(Vector3 at) { var to = at - w.Hero.Feet; return Vector3.Dot(to, w.Hero.Forward) / MathF.Max(1, Exact.Length(to)) + (Exact.Length(to) < 5 ? 2 : 0); }
        var last = (Shed)w.Bring(new Shed("shed-5", Behind(left) < Behind(right) ? left : right, 3.14f)); (last.Life, last.Fierce) = (1, (3.2f, .12f)); last.Act("call"); last.Perch(w); w.Speak(Lines12.False2); yield return w.Hush(); yield return w.After(.7f);
        last.Foe = true; w.Play("fight", .7f); w.Aim("Burn it"); w.MarkFoes(); yield return w.Won(); w.Rest(); w.Blow(w.Coming with { Mist = .4f }, 8); yield return w.Hush();
    }
}
