using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 3, by Camp. Gedney flies west with Lake, is forced down below mountains that no map has, and is let down into a hollow full of bones, because he is the smallest.</summary>
internal sealed class Cave() : Chapter(3, "cave", "The Cave", "76° 15' South, 113° 10' East. 23 January 1931")
{
    public override string[] Packs => [.. CampLook.Wide, .. Hollow.Packs];
    public override string Eyes => "gedney";
    public override Air Air => new() { SunHeight = 12, SunWay = 100, Wind = new(9, 3), Gusts = .5f, Drift = .4f, Cloud = .35f, Cold = -26 };

    public static readonly Vector3 Hole = new(-160, 0, -240);
    public override Beat[] Beats { get; } =
    [
        new("west", new(0, 900, 6000), 0, West, "cave.landed"),
        new("boring", new(-20, 0, -8), 0, Boring, "cave.open"),
        new("down", Hollow.Foot, 0, Down, "cave.down"),
        new("star", Hollow.At(-11, 0, -23.2f), 0, Star, "cave.star"),
        new("ice", Hollow.At(-9.6f, 0, -42), 1.6f, InIce, "cave.found"),
        new("roof", Hollow.At(10.6f, 0, -43.6f), -.6f, Roof, "cave.out"),
    ];
    public override Place[] Places() => [new CampGround(), CampGround.Range, new DrillSite(), new Hollow(), new Menagerie("oldone", "dog")];
    public override void Set(World world)
    {
        world.Bring(new Person("lake", world.Level.On(-157, -236), 2)); world.Bring(new Person("moulton", world.Level.On(-156, -243))); world.Bring(new Person("atwood", world.Level.On(-150, -238))); world.Bring(new Person("fowler", world.Level.On(-163, -242.6f), 1)); foreach (var (name, i) in ((string[])["carroll", "orrendorf", "mills"]).Select((n, i) => (n, i))) world.Bring(new Person(name, world.Level.On(-6 + i * 4, -14 - i * 2), i));
        for (int i = 0; i < 6; i++) world.Bring(new Dog(i == 0 ? "juno" : $"dog-{i}", world.Level.On(20 + i * 2, 12))); string beat = world.Facts.Contains("cave.found") ? "roof" : world.Facts.Contains("cave.star") ? "ice" : world.Facts.Contains("cave.down") ? "star" : ""; Hollow.Of(world).Ready(world, beat);
    }
    private static void Below(World w) { w.Hero.Lit = true; w.Blow(w.Air with { Deep = 1, Wind = default, Snow = 0, Drift = 0, Cold = -9 }, 0); }

    private static IEnumerable<Func<bool>> West(World w)
    {
        // Frost has grown over the glass, and what he sees first he has to rub free.
        var fly = new Fly([new(500, 1000, 10500), new(300, 1100, 6400), new(-200, 800, 2600), new(-40, 60, 520), w.Level.On(-20, -8) + new Vector3(0, 1.7f, 0)], 85, pilot: false) { Helps = true, Rime = .98f, Mate = "moulton" }; w.Be(fly, cut: true); w.Rest(); float since = 0;
        yield return () => fly.Hole > .75f || (since += World.Dt) > 16; w.Play("awe", .8f); w.Speak(Lines03.Range); yield return fly.Past(.30f); w.Speak(Lines03.Peaks); yield return fly.Past(.46f);
        // The weather of the mountains comes to meet them. The engines breathe ice, one after the other, and he has the pump.
        w.Blow(w.Air with { Wind = new(21, 8), Gusts = 1, Drift = .9f, Snow = .8f, Cloud = 1, Dark = .25f }, 9); fly.Icing = .022f; w.Play("storm", .8f); yield return fly.Past(.54f); w.Speak(Lines03.Down); fly.Fail(w, 2); w.Hero.Shake = .3f; int saved = 0;
        yield return () => fly.Dead < 0 || fly.Share > .70f; if (fly.Dead < 0) saved++; yield return fly.Past(.70f); fly.Fail(w, 1); w.Hero.Shake = .3f; yield return () => fly.Dead < 0 || fly.Share > .84f; if (fly.Dead < 0) saved++; yield return fly.Past(.85f); fly.Fail(w, 0, 0); w.Say("engine-cough", fly.At, who: "plane", what: "0");
        yield return () => w.Role is not Fly; w.Say("crash", w.Hero.Feet, Vector3.UnitY, 1.2f - .4f * saved, "plane"); w.Hero.Shake = 1 - .3f * saved; if (saved < 2) w.Wound(.34f - .17f * saved, w.Hero.Eye - w.Hero.Forward); if (saved == 2) w.Know("cave.engines"); w.Blow(w.Chapter.Air, 14); w.Speak(Lines03.Landed); w.Aim("Look up"); yield return w.Hush(); yield return w.After(3);
    }
    private static IEnumerable<Func<bool>> Boring(World w)
    {
        // The next day, a quarter of a mile from the tents.
        var site = DrillSite.Of(w); w.Hero.Place(w, w.Level.On(Hole.X + 8.5f, Hole.Z + 7.5f), -.85f); w.Cut = true; var bit = site.Top; w.Speak(Lines03.Whistle); var stand = w.Level.On(Hole.X + 1.05f, Hole.Z + .95f); w.Aim("Take the drill", stand); yield return w.Near(stand, .7f); yield return w.Hush();
        w.Aim("Drill until it goes through"); var drill = new Drill(bit, 15, "Drill") { Shape = DrillSite.Tool }; w.Be(drill); yield return () => drill.Share > .55f || w.Role != drill; w.Say("quake", bit, Vector3.UnitY, .5f, "roof", "stone"); w.Hero.Shake = .15f; yield return w.Walking(); w.Hero.Shake = .35f; w.Say("strain", bit, Vector3.UnitY, 1, "roof"); w.Speak(Lines03.Through); yield return w.Hush();
        // A charge goes down the hole, and nobody stays beside it. How far he gets is up to him.
        bool lit = false; w.Level.Add(new("charge", bit, "Let the charge down and light it", x => { lit = true; x.Say("fuse", bit, who: "hero", what: "dynamite"); }) { Hold = 1.8f, Reach = 2.7f, Grip = "take" }); w.Aim("Set the charge", handle: "charge"); yield return () => lit; w.Aim("Get away from it", w.Level.On(Hole.X + 11, Hole.Z + 10)); w.Play("danger", .7f);
        foreach (var (id, x, z) in new[] { ("lake", 11f, 6f), ("moulton", 12.5f, 8f), ("atwood", 9.5f, 12.5f), ("fowler", 13f, 11f) }) w.Find<Person>(id)?.Go(4.2f, w.Level.On(Hole.X + x, Hole.Z + z)); int from = w.Tick; yield return () => { int n = w.Tick - from; if (n % 24 == 0) w.Say("fizz", bit, Vector3.UnitY, n / 390f, "hero", "dynamite"); return n > 390; };
        site.Burst(w); float far = w.Hero.Flat(bit); if (far < 8) { w.Wound(.6f * (1 - far / 8), bit, 7 * (1 - far / 8)); w.Hero.Stumble(1, 1); } w.Hero.Shake = 1.2f / (1 + far * .1f); w.Play("wonder", .5f); yield return w.After(3.5f); w.Speak(Lines03.Hole);
        foreach (var (id, x, z) in new[] { ("lake", 3.4f, -1.2f), ("moulton", -2.6f, 2.8f), ("fowler", .6f, -3.7f) }) w.Find<Person>(id)?.Go(1.6f, w.Level.On(Hole.X + x, Hole.Z + z)); w.Aim("Look into the hole", bit); yield return w.Near(w.Level.On(Hole.X + 1.5f, Hole.Z + 1.4f), 1.6f); yield return w.Hush();
        // The edge that he stands on was only the roof of something.
        w.Be(new Brink(site)); yield return w.Walking();
        site.Roped = true; w.Level.Add(new("down", bit + new Vector3(0, .8f, 0), "Take the rope", _ => { }) { Hold = 1, Reach = 2.8f, Grip = "take" }); w.Aim("Let them lower you into the hole", handle: "down"); yield return w.Done("down");
    }

    private static IEnumerable<Func<bool>> Down(World w)
    {
        Below(w); w.Hero.Feet = Hollow.At(0, 4.4f, 0); w.Be(new Rope(Hollow.At(0, 8.4f, 0), 8.2f, Hollow.Foot, new(.1f, 0, .05f)), cut: true); w.Hero.Pitch = .95f; w.Rest(); w.Play("wonder", .3f); yield return w.Walking(); w.Speak(Lines03.Dark); yield return w.Hush();
        // From here on nobody tells him where to look.
        var hollow = Hollow.Of(w); w.Aim("See how far it goes", handle: "gate-first"); yield return () => hollow.Gates[0].Open; w.Speak(Lines03.Bones);
        w.Level.Add(new("cut", Hollow.Cut, "Pick it up", x => { hollow.CutLies = false; x.Know("cave.cut"); x.Be(new Examine(Hollow.Cut, (scene, at) => OldBones.One(scene, OldBones.Kind.Cut, Matrix4x4.CreateScale(.34f) * at), Vector3.UnitX, y => y.Speak(Lines03.Cut), .17f, "Look at it")); }) { Hold = .4f, Grip = "take" });
        w.Level.Add(new("prints", Hollow.Slab + new Vector3(0, .1f, 0), "Wipe the slab", x => x.Know("cave.prints")) { Hold = 1.4f, Grip = "wipe" });
        w.Aim("See how far it goes", handle: "cut"); var low = Hollow.At(-11.3f, 0, -23.4f); yield return () => w.Facts.Contains("cave.cut") && w.Role is Walk || w.Near(low, 2.2f)(); w.Aim("See how far it goes", low); yield return () => w.Near(low, 2.2f)() && w.Role is Walk;
    }
    private static IEnumerable<Func<bool>> Star(World w)
    {
        Below(w); var hollow = Hollow.Of(w); w.Play("wonder", .5f); w.Aim("See how far it goes", Hollow.At(-12.8f, 0, -37.6f), null, Hollow.In[4], Hollow.In[5], Hollow.In[6]); yield return w.Near(Hollow.At(-12.8f, 0, -37.6f), 1.8f);
        // The floor is clean here. Everything that ever died lies around it, and nothing on it.
        w.Play("wrong", .5f); w.Rest(); yield return w.After(3); w.Speak(Lines03.Echo); yield return w.Hush();
        w.Level.Add(new("star", Hollow.Star, "Lift the green stone", x => { hollow.StarLies = false; x.Be(new Examine(Hollow.Star, (scene, at) => Treasure.Draw(scene, Treasure.Star, Matrix4x4.CreateRotationX(-.5f) * at, true), new(0, -.88f, .48f), y => y.Speak(Lines03.Star), .13f, "Look at it")); }) { Hold = .6f, Grip = "take", Fine = true }); w.Aim("Look at what lies in the middle", handle: "star"); yield return w.Done("star"); yield return () => w.Role is Walk; yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> InIce(World w)
    {
        Below(w); var hollow = Hollow.Of(w); w.Play("wrong", .7f); var barrel = (OldOne)w.Bring(new OldOne("barrel", Hollow.Barrel, -1.57f).Act("frozen")); w.Aim("See how far it goes", handle: "gate-narrow"); yield return () => hollow.Gates[1].Open; var before = Hollow.At(12.6f, 0, -43.8f);
        w.Aim("See how far it goes", before, null, Hollow.Across); yield return () => w.Hero.Flat(Hollow.Ice) < 6.5f && w.Hero.Forward.X > .7f && w.Role is Walk; w.Say("found", Hollow.Barrel, default, 1, "barrel"); w.Rest(); yield return w.After(5);
        // The others have heard him shout.
        var (big, small) = (w.Bring(new Person("orrendorf", Hollow.At(-6.5f, 0, -42.4f), 1.5f) { Lit = true }), w.Bring(new Person("mills", Hollow.At(-8, 0, -42.6f), 1.5f) { Lit = true })); foreach (var (man, side) in new[] { ((Person)big, 1.5f), ((Person)small, -1.6f) }) man.Go(2.4f, Hollow.At(-2.4f, 0, -43.2f), Hollow.At(4, 0, -44), Hollow.At(12.2f, 0, -43.8f + side));
        w.Aim("Free it from the ice", before); yield return w.Near(before, 1.5f); w.Speak(Lines03.Barrel); var chip = new Chip(Hollow.Ice, new(-1, 0, 0), 1.5f, 1.5f) { Shape = Frozen.Lump }; w.Be(chip); yield return () => chip.Share >= .5f; w.Say("crack", Hollow.Ice, new(-1, 0, 0), .6f, "ice", "ice"); yield return w.Walking(); if (chip.Flaws > 2) w.Know("cave.gouged");
        hollow.Thaw(w); w.Say("collapse", Hollow.Ice, new(-1, 0, 0), .4f, "ice", "ice"); barrel.Put(Hollow.At(13.2f, 0, -46.2f), .4f); barrel.Act("lying"); hollow.Lamp = Hollow.At(17.5f, .05f, -43.0f);
        w.Level.Box(Hollow.At(17.3f, 0, -49), Hollow.At(17.5f, 2, -42), Stuff.Ice); for (int i = 0; i < 9; i++) w.Bring(new OldOne($"old-{i}", Hollow.At(18.4f + i % 3 * 1.5f, 0, -47.6f + i / 3 * 1.7f), .3f * i) { Fine = 1 }.Act(i % 4 == 1 ? "frozen" : "lying")); ((Person)small).Go(2, Hollow.At(16.2f, 0, -43.6f)); yield return w.After(3); w.Speak(Lines03.Fourteen); w.Play("awe", .5f); w.Aim("Look through the hole", Hollow.At(20.4f, 1.5f, -46)); yield return w.Near(Hollow.At(16.4f, 0, -44.8f), 1.5f); w.Rest(); yield return w.Hush(); yield return w.After(3);
    }
    private static IEnumerable<Func<bool>> Roof(World w)
    {
        Below(w); var hollow = Hollow.Of(w); w.Beings.RemoveAll(b => b.Id is "mills" or "orrendorf" or "barrel" || b.Id.StartsWith("old-")); w.Say("strain", w.Hero.Feet, Vector3.UnitY, 1, "roof"); yield return w.After(1.2f); w.Speak(Lines03.Roof); w.Play("chase", 1);
        // The way they came is shut before anybody can run. There is another one, behind the last row.
        for (int i = 0; i < 12; i++) hollow.Fall.Drop(w, Hollow.At(3.4f + Maker.Hash(i, 1) * 2.2f, .1f + .5f * Maker.Hash(i, 2), -45 + Maker.Hash(i, 3) * 2.4f), .5f + .6f * Maker.Hash(i, 4), i * 3); w.Level.Box(Hollow.At(3.2f, 0, -46), Hollow.At(5.6f, 2.4f, -41.6f), Stuff.Rock);
        var fall = new Cavein(hollow, w); w.Aim("Get out", handle: "gate-back"); yield return () => fall.Tick() && hollow.Gates[2].Open; w.Aim("Run", Hollow.Foot); yield return () => fall.Tick() && w.Near(Hollow.Foot, 1.3f)() && w.Role is Walk; fall.Over = true;
        w.Rest(); hollow.Fall.Puff(Hollow.At(-1, 1, -4), 2); w.Be(new Hauled()); yield return () => { fall.Tick(); return w.Role is Look; }; w.Blow(w.Chapter.Air, .5f); w.Hero.Place(w, w.Level.On(Hole.X + 2.6f, Hole.Z + 2.2f), 2.4f); w.Say("collapse", w.Level.On(Hole.X, Hole.Z), Vector3.UnitY, 1, "roof"); yield return w.After(4);
    }
}
