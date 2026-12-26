using System.Numerics;

namespace MantisProject;

/// <summary>
/// Chapter 11, by Creatures. "Poor devils! They were men." The night of chapter 4 from the other side. One of them wakes among small warm animals that
/// scream and burn, does what they did, and wraps up what is left. Then it flies home to a city without a light, and hears a voice of its own kind.
/// </summary>
internal sealed class Homecoming() : Chapter(11, "home", "Homecoming", "Before. Lake's camp, 24 January 1931")
{
    public override string Eyes => "elder";
    public override Air Air => Gale.Nightfall(new() { SunHeight = 3, SunWay = 262, Wind = new(24, 12), Gusts = .9f, Snow = .62f, Drift = .8f, Cloud = 1, Cold = -31 }, .62f);
    public override string[] Packs => [.. CampLook.Wide, "c08", .. DeepFinish.Packs, .. Finds.Packs, "carvings", "newest", "copies", Matter.Pack("clearice"), "c11", "c12"];
    public override string Ground(string beat) => beat switch { "home" => "city", "wall" or "voice" => "deep", _ => "camp" };
    public override string Meanwhile(string beat) => beat switch { "home" => "Over the mountains, the city still stands.", "wall" => "The walls will know what happened here.", _ => "" };

    // In the city they come down where Dyer will fight two days later, with the measures of chapter 8. Below it is the way of chapter 12.
    private static Vector3 City(float x, float v, float y = -14) => new(x, -60 + y, -576 - v);
    private static readonly Vector3 Row = Plan.Specimen(5), Square = City(40, 122), Arch = City(50, 163), Stone = new(-2.7f, -3.5f, -24.4f), Vault = BlindBirds.Vault, Mouth = BlindBirds.Mouth, Cave = BlindBirds.Polished;
    // Clear ice that the men have stood on end against the wind, behind the graves.
    private static readonly Vector3 Slab = new(-47.8f, 0, -50.6f), SlabWay = Vector3.Normalize(new(.18f, 0, 1));
    public override Beat[] Beats { get; } =
    [
        new("wake", Row, 2.2f, Wake, "home.awake"), new("dogs", new(-25, 0, -23), 2.2f, Dogs, "home.dogs"), new("between", new(-20, 0, -27), 1.8f, Passed, "home.passed"), new("lamps", new(-2.6f, 0, -12.2f), -1.9f, Lamps, "home.lamps"), new("learn", new(-20, 0, -22), 1.6f, Learned, "home.learned"), new("flight", new(-37, 0, -30), -.6f, Flight, "home.flown"),
        new("home", City(40, 131), 0, Home, "home.seen"), new("wall", new(0, 0, 3), 0, Wall, "home.names"), new("voice", Vault + new Vector3(0, 0, 11), 0, Voice, "home.dead"),
    ];
    public override Place[] Places() => Here switch
    {
        "city" => [.. new DeadCity().Places(), new OldLamps(City(43, 138), City(31, 143), City(51, 141)) { Nobody = City(49.2f, 143.6f, -9) }, new Toy(City(49.2f, 143.6f)), new LastLight(new(-289, 128, -1199), Vector3.Normalize(new(.4f, 0, .9f))), new Menagerie("oldone")],
        "deep" => [new DeepWay(), new Crack(), new Fresh(1), new TalkingWalls(new(0, 1.9f, 1), new(1, .03f, -.08f), new(-1, 0, .25f), new(-.35f, .03f, 1)), new Menagerie("oldone", "bird"), new Finds(new Finds.Left(Laid.Stone, Stone, .5f)), new Papers(new Papers.Left(Paper.Names, Stone + new Vector3(0, Finds.High, 0), 1.3f, "home.laid"))],
        _ => [new CampGround { Tonight = true }, CampGround.Range, new Barrows(), new IceMirror(Slab, SlabWay), new Menagerie("oldone", "dog")],
    };

    public override void Set(World world)
    {
        world.Facts.Remove("home.laid"); world.Hero.Lit = false; string beat = world.Beat.Name; if (Here == "city") { for (int i = 0; i < 3; i++) world.Bring(new OldOne($"kin-{i}", City(36 + i * 4, 110, 60)).Act("fly")); return; }
        if (Here == "deep") { for (int i = 0; i < 3; i++) ((OldOne)world.Bring(new OldOne($"kin-{i}", world.Level.Floor(world.Beat.Feet + new Vector3(-1.8f + i * 1.8f, .5f, 1.9f + i % 2))))).Follow(() => world.Hero.Feet, 2.8f, 4); return; }
        // Eight whole ones lay behind the tent. The player is one of them, and one lies inside on the table.
        bool awake = world.Facts.Contains("home.awake"); int kin = 0; for (int i = 0; i < 8; i++) if (i != 5) { var one = new OldOne($"kin-{kin++}", world.Level.On(Plan.Specimen(i).X, Plan.Specimen(i).Z)); world.Bring(awake ? one.Act("stand") : one.Act("frozen")); }
        if (beat is "wake" or "dogs" or "between" or "lamps") foreach (var (id, x, z) in ((string, float, float)[])[("lake", -14.9f, -20.4f), ("gedney", -14, -13)]) ((Person)world.Bring(new Person(id, world.Level.On(x, z), id == "lake" ? 1.57f : 0))).Led = true;
        if (beat is "wake" or "dogs" or "between" or "lamps") world.Bring(new OldOne("cut", world.Level.On(Plan.Lab.X, Plan.Lab.Z)) { Bench = LabTent.Top, Stray = 3 }.Act("cut"));
    }

    /// <summary>Cold does nothing to them, and what their hands make between them never runs out. They are too tall for the tents of men.</summary>
    public override void Tick(World world)
    {
        (world.Needs.Warmth, world.Needs.Fingers) = (1, 1); if (world.Role is not Elder me) return; if (world.Arms.Now == Weapon.Disturber && world.Arms.Rounds.Spare < 8) world.Arms.Give(Weapon.Disturber, 24);
        bool low = false; if (Here == "camp") foreach (var zone in world.Level.Zones) if (zone.Echo == "tent") { var at = world.Hero.Feet; low |= at.X > zone.Low.X - .7f && at.X < zone.High.X + .7f && at.Z > zone.Low.Z - .7f && at.Z < zone.High.Z + .7f; } me.Bows = low ? .70f : 1;
    }

    /// <summary>The first lamp and one who stood at it, and what waits at the end of the way.</summary>
    public override void Rehearse(World world)
    {
        var at = world.Hero.Eye + Exact.Scale(world.Hero.Forward, 8); if (world.Beat.Name == "voice") ((Shoggoth)world.Bring(new Shoggoth("rehearsed", world.Level.Floor(at)))).Act("hunt");
        if (world.Beat.Name != "home") return; var lamps = OldLamps.Of(world); world.Hero.Place(world, lamps.Dish(0) + new Vector3(0, .2f - OldLamps.High, 5), 0); world.Be(new Elder(), cut: true); lamps.Wake(world, 0, 60); world.Bring(new Shade("rehearsed", world.Level.Floor(lamps.Dish(0) + new Vector3(1.5f, 0, -1)), 0) { There = 1 });
    }

    /// <summary>Do something every tick until something else is true.</summary>
    private static Func<bool> Until(Func<bool> over, Action each) => () => { each(); return over(); };
    private static OldOne Kin(World w, int i) => w.Find<OldOne>($"kin-{i}")!;

    // ---- The night in the camp

    private static IEnumerable<Func<bool>> Wake(World w)
    {
        // First there is only cold, and a noise. One eye opens, then the next.
        var me = new Elder { Weak = 1 }; w.Be(me, cut: true); me.Eyelids = 5; w.Play("elder", .3f); int t = 0; w.Say("bark", w.Level.On(20, 8), default, 2, "dog-0"); w.Speak(Lines11.Wake); yield return Until(() => t > 60 * 11, () => { t++; me.Eyelids = Math.Clamp(5 - (t - 100) / 75f, 0, 5); me.Weak = 1 - .35f * Math.Clamp((t - 300) / 300f, 0, 1); });
        int[] near = [1, 4, 6]; for (int i = 0; i < 3; i++)
        {
            var kin = Kin(w, near[i] > 5 ? near[i] - 1 : near[i]); w.Level.Add(new($"warm-{i}", kin.Feet + new Vector3(0, 1.45f, 0), "Warm it") { Hold = 1.8f, Reach = 2.8f, Grip = "touch" }); w.Aim("Wake the others", handle: $"warm-{i}"); yield return w.Done($"warm-{i}"); me.Weak = .5f - .2f * i; kin.Act("thaw"); w.Say("piping", kin.Head, default, .5f, kin.Id); if (i == 0) w.Speak(Lines11.Kin); int since = 0; yield return () => ++since > 60 * 3;
        }
        me.Weak = 0; foreach (var one in w.Beings.OfType<OldOne>()) if (one.Doing == "frozen") one.Act("thaw"); w.Rest(); yield return w.Hush();
    }

    private static IEnumerable<Func<bool>> Dogs(World w)
    {
        if (w.Role is not Elder) w.Be(new Elder(), cut: true); w.Play("fight", .8f); w.Arms.Give(Weapon.Disturber, 24); foreach (var one in w.Beings.OfType<OldOne>()) if (one.Id != "cut" && one.Doing == "stand") one.Act("listen");
        // From this side they are fast, loud and many. They come out of the white where the noise was.
        void Pack(int from, int to, Vector3 at) { for (int i = from; i < to; i++) { var dog = (Dog)w.Bring(new Dog($"dog-{i}", w.Level.On(at.X + i % 3 * 2.2f, at.Z + i / 3 * 2.4f), -.8f)); (dog.Life, dog.Fierce) = (.5f, (4.4f + .3f * (i % 3), .07f)); dog.Go(5.4f, w.Level.On(-22 + i % 4 * 1.5f, -24 + i % 3 * 1.6f)); w.Say("bark", dog.Head, default, 1, dog.Id); } }
        Pack(0, 3, new(-6, 0, -6));
        w.Aim("Small warm animals. They burn"); w.MarkFoes(); yield return w.After(1.2f); foreach (var dog in w.Beings.OfType<Dog>()) dog.Foe = true; yield return w.Won(); yield return w.After(2.5f);
        // The rest of them were cleverer, and come from two sides.
        Pack(3, 6, new(-34, 0, -10)); Pack(6, 9, new(-10, 0, -34)); yield return w.After(1); foreach (var dog in w.Beings.OfType<Dog>()) if (!dog.Dead) dog.Foe = true; yield return w.Won(); w.Rest(); w.Play("elder", .5f); yield return w.After(2);
    }

    private static IEnumerable<Func<bool>> Passed(World w)
    {
        if (w.Role is not Elder) w.Be(new Elder(), cut: true); CampGround.Of(w).Shut = true; if (w.Arms.Now == null) w.Arms.Give(Weapon.Disturber, 24); w.Play("elder", .5f); var gedney = w.Find<Person>("gedney")!;
        // It is the place and the moment of chapter 4. There something stood between him and the lamps when the white lifted, and here is who it was.
        var place = w.Level.On(-2.6f, -12.2f); gedney.Bait = false; gedney.Put(w.Level.On(13, -11), -1.57f); w.Aim("Something warm walks out there", place, way: [w.Level.On(-18.2f, -21.5f), w.Level.On(-18.2f, -14.4f), w.Level.On(-9, -13.4f)]); yield return w.Near(place, 4); w.Rest(); var between = new Between(gedney, w.Level.On(Plan.Lab.X, Plan.Lab.Z) + new Vector3(0, 0, 3.7f)); w.Be(between); yield return Until(() => between.Over, () => { }); w.Be(new Elder()); gedney.Bait = true; w.Say("piping", w.Level.On(-20, -27) + new Vector3(0, 2, 0), default, .8f, "kin-0");
    }

    private static IEnumerable<Func<bool>> Lamps(World w)
    {
        if (w.Role is not Elder) w.Be(new Elder(), cut: true); var camp = CampGround.Of(w); camp.Shut = true; if (w.Arms.Now == null) w.Arms.Give(Weapon.Disturber, 24); w.Play("elder", .6f); var lab = w.Level.On(Plan.Lab.X, Plan.Lab.Z); var lake = w.Find<Person>("lake")!; var cut = w.Find<OldOne>("cut")!; var gedney = w.Find<Person>("gedney")!;
        Vector3 Wall(string sheet) { var (a, b) = camp.Foot(sheet); return (a + b) / 2 + new Vector3(0, 1.45f, 0); } void Tear(string sheet) { camp.Set(sheet, CampGround.Cloth.Torn); w.Say("tear", Wall(sheet), default, 1, "hero", "cloth"); }
        // Inside is light, and one of them lies in it, open.
        w.Level.Add(new("lab", Wall("lab-b0"), "Open the skin of the tent") { Hold = 1.2f, Reach = 3, Grip = "pull" }); w.Aim("One of us is in there, in the light", handle: "lab", way: w.Hero.Feet.Z > -18 ? [w.Level.On(-9, -13.6f), w.Level.On(-18.6f, -14.2f), w.Level.On(-18.8f, -21)] : []); yield return w.Done("lab"); camp.Shut = false; Tear("lab-b0"); lake.Act("lake-still").Face(() => w.Hero.Feet); w.Say("scream", lake.Head, default, .7f, "lake"); w.Speak(Lines11.Table); yield return w.Hush();
        w.Level.Add(new("lake", lake.Head - new Vector3(0, .3f, 0), "Take it away from the table") { Hold = .7f, Reach = 4.2f, Grip = "pull" }); w.Aim("It has the knife", handle: "lake"); yield return w.Done("lake"); w.Say("dark", w.Hero.Eye, who: "tent"); camp.Glow = 0; w.Say("claw", lake.Head, default, 1, "hero"); w.Beings.Remove(lake); camp.Taken = true; cut.Act("rise"); w.Say("rise", cut.Head, default, 1, "cut"); yield return w.After(3); camp.Glow = 1; w.Say("light", lab + new Vector3(0, 2, 0), who: "lamp");
        // One of them has a stick that burns, and he stands where the lamps are. Without them he sees nothing.
        w.Play("fight", 1); var man = new Marksman(gedney); var left = new List<(string Name, string Sheet, Vector3 Post)> { ("lab", "lab-b0", new(-14, 0, -14.6f)), ("mess", "mess-w", new(-6.4f, 0, -12.6f)), ("wireless", "wireless-e", new(-12.6f, 0, -4.2f)) }; gedney.Put(w.Level.On(left[0].Post.X, left[0].Post.Z), 0);
        foreach (var one in w.Beings.OfType<OldOne>().ToArray()) if (one.Id is "kin-1" or "kin-3") one.Act(null).Go(2.4f, w.Level.On(one.Id == "kin-1" ? -5 : -26, -26), w.Level.On(one.Id == "kin-1" ? 7 : -26, one.Id == "kin-1" ? -20 : -6));
        while (left.Count > 0)
        {
            foreach (var (name, sheet, _) in left) if (w.Level.Handle("out-" + name) == null) w.Level.Add(new("out-" + name, name == "lab" ? lab + new Vector3(-.6f, 1.6f, -1) : Wall(sheet), "Put out the light") { Hold = .9f, Reach = 3, Grip = "pull" }); var next = left.MinBy(l => w.Hero.Flat(Wall(l.Sheet))); w.Aim("Put out their lights", handle: "out-" + next.Name, way: next.Name == "mess" && w.Hero.Feet.Z < -16 && w.Hero.Feet.X < -10 ? [w.Level.On(-18.2f, -21.5f), w.Level.On(-18.2f, -15.2f), w.Level.On(-9, -15.2f)] : []); int before = left.Count;
            yield return Until(() => left.Any(l => w.Done("out-" + l.Name)()), () => man.Tick(w)); var gone = left.First(l => w.Done("out-" + l.Name)()); left.Remove(gone); if (gone.Name == "lab") camp.Glow = 0; else { camp.Out.Add(gone.Name); Tear(gone.Sheet); } w.Say("dark", Wall(gone.Sheet), default, 1, "lamp"); w.Say("piping", Wall(gone.Sheet), default, .8f, "kin-0"); man.Rests = 1.1f + .6f * left.Count;
            if (left.Count > 0) { var post = left[0].Post; gedney.Act(null); gedney.Go(3.6f, w.Level.On(post.X, post.Z)); yield return w.After(1.2f); }
        }
        // It is dark, and only one light is left, in his hand. It shakes.
        w.Play("elder", .3f); w.Rest(); gedney.Act(null); gedney.Lit = true; var place = gedney.Stop().Feet; gedney.Face(() => w.Hero.Feet); w.Speak(Lines11.Lamp); w.Aim("Go to the last light", place); yield return () => w.Hero.Flat(gedney.Feet) < 6;
        gedney.Stop().Act("aim"); w.Say("empty", gedney.Head, who: "gedney", what: "rifle"); yield return w.After(1); gedney.Lit = false; gedney.Act("hurt"); w.Rest(); yield return w.After(2); w.Speak(Lines11.Word); yield return w.Hush(); w.Speak(Lines11.Answer); yield return w.Hush();
        w.Level.Add(new("hold", gedney.Feet + new Vector3(0, .7f, 0), "Hold it") { Hold = 3, Reach = 3.4f, Grip = "touch" }); w.Aim("It is so cold", handle: "hold"); yield return w.Done("hold"); gedney.Act("still"); w.Say("hush", w.Hero.Feet, Vector3.UnitY, 4); w.Rest(); yield return w.After(3);
    }

    private static IEnumerable<Func<bool>> Learned(World w)
    {
        // The same table, the same lamp, the same four places. Nobody is angry.
        yield return w.Veil(); var before = w.Chapter.Air; var camp = CampGround.Of(w); camp.Shut = false; camp.Glow = .1f; camp.Set("lab-b0", CampGround.Cloth.Torn); w.Blow(before with { Deep = .92f, Dark = 0, Snow = 0, Drift = 0, Wind = new(9, 5) }, 0); w.Beings.RemoveAll(b => b is Person or Dog || b.Id is "cut"); w.Arms.Reset(); var table = w.Level.On(Plan.Lab.X, Plan.Lab.Z);
        var man = (Person)w.Bring(new Person("gedney", table + new Vector3(0, .66f, .05f), 0)); man.Led = true; man.Act("still"); var cuts = (OldOne)w.Bring(new OldOne("cutter", table + new Vector3(-1.28f, 0, .35f), MathF.PI / 2).Act("examine")); w.Bring(new OldOne("watcher", table + new Vector3(.2f, 0, 2.35f), 0).Act("listen"));
        w.Play("wrong", .5f); var learn = new Learn(cuts); w.Be(learn, cut: true); w.Aim("Hold the light"); yield return w.After(2); w.Speak(Lines11.Learn); yield return () => learn.Learnt >= 1; w.Play("grief", .5f); w.Aim("Wrap it up"); yield return Until(() => learn.Done, () => { if (learn.Wrapped) w.Beings.Remove(man); }); w.Rest(); yield return w.After(2.5f); yield return w.Veil();
        w.Beings.RemoveAll(b => b.Id is "cutter" or "watcher" or "gedney"); camp.Glow = 0; w.Blow(before with { Snow = .35f, Drift = .5f, Wind = new(13, 6), Gusts = .5f }, 0);
    }

    private static IEnumerable<Func<bool>> Flight(World w)
    {
        yield return w.Veil(); w.Hero.Place(w, w.Level.On(-37, -30), -.6f); w.Be(new Elder(), cut: true); w.Blow(w.Chapter.Air with { Snow = .04f, Drift = .35f, Wind = new(9, 4), Gusts = .4f, Cloud = .35f, Dark = .15f, SunHeight = 3, SunWay = 215 }, 0); w.Play("grief", .5f); var graves = Barrows.Of(w); int[] mine = [0, 1]; for (int i = 0; i < 3; i++) { Kin(w, i).Put(graves.At(3 + i) + new Vector3(1.3f, 0, 1.5f), 0); Kin(w, i).Act("warm"); Kin(w, i).Target = graves.At(3 + i) + new Vector3(0, .6f, 0); }
        // The six that Lake's men broke out of the ice in pieces are set upright, as one does it.
        w.Speak(Lines11.Six); foreach (int i in mine)
        {
            var at = graves.At(i); w.Level.Add(new($"grave-{i}", at + new Vector3(0, .9f, 0), "Heap the snow around it") { Hold = 2.6f, Reach = 3.4f, Grip = "wipe" }); w.Aim("Give the six their graves", handle: $"grave-{i}"); yield return Until(w.Done($"grave-{i}"), () => { float share = w.Role is Elder { Aimed.Id: var id } role && id == $"grave-{i}" ? role.Share : 0; graves.High[i] = MathF.Max(graves.High[i], share); if (share > 0) for (int k = 2; k < 6; k++) graves.High[k] = MathF.Max(graves.High[k], MathF.Min(1, share * .5f + .5f * i)); }); graves.High[i] = 1;
            w.Level.Add(new($"star-{i}", at + new Vector3(0, 1.1f, 0), "Draw the star") { Hold = 1.8f, Reach = 3.4f, Grip = "write" }); w.Aim("Give the six their graves", handle: $"star-{i}"); yield return w.Done($"star-{i}"); graves.Star[i] = 1; if (i == 0) graves.Star[2] = graves.Star[3] = 1; w.Say("piping", at, default, .5f, "kin-0");
        }
        for (int i = 0; i < 6; i++) graves.High[i] = graves.Star[i] = 1; yield return w.After(1.5f);
        // Home.
        for (int i = 0; i < 3; i++) Kin(w, i).Act("listen");
        // Once in the night it sees what the men saw. It takes a moment to know who that is.
        var slab = w.Level.On(Slab.X, Slab.Z); var image = (Reflected)w.Bring(new Reflected("image", slab, SlabWay)); var before = slab + Exact.Scale(SlabWay, 3); w.Rest(); yield return w.Hush(); w.Aim("Go home, over the mountains", before); yield return w.Near(before, 1.2f);
        if (w.Role is Elder sees) (sees.Regards, sees.Sinks) = (slab + new Vector3(0, 2.0f, 0), 1); w.Speak(Lines11.Image); w.Rest(); yield return w.Hush(); if (w.Role is Elder rises) (rises.Regards, rises.Sinks) = (null, .6f); w.Level.Add(new("rise", slab + Exact.Scale(SlabWay, 1.5f) + new Vector3(0, 2.15f, 0), "Open your wings") { Hold = .5f, Reach = 6, Grip = "touch" }); w.Aim("Go home, over the mountains", handle: "rise"); yield return w.Done("rise"); w.Say("wings", w.Hero.Eye, Vector3.UnitY, 1, "hero"); image.Opens = true; w.Rest(); yield return w.After(2.6f); w.Beings.Remove(image); w.Speak(Lines11.Flight); w.Play("wonder", .7f);
        var from = w.Hero.Feet; Vector3 P(float x, float z, float up) => w.Level.On(x, z) + new Vector3(0, up, 0); var wings = new Homeward([from + new Vector3(0, Elder.Tall + .4f, 0), P(-20, -74, 13), P(26, -44, 24), P(30, 14, 34), P(-18, 34, 42), P(-66, 0, 46), P(-88, -80, 50), P(-108, -170, 60), P(-130, -260, 78), P(-152, -330, 96), P(-160, -372, 110)], (x, z) => w.Level.On(x, z).Y); w.Be(wings, cut: false); w.Aim("Fly home, over the mountains", P(-160, -372, 100)); int t = 0; bool white = false;
        yield return Until(() => wings.Passed >= 9 || t > 60 * 90, () => { t++; Along(w, wings, 3); if (!white && wings.Passed >= 7) { white = true; w.Blow(w.Coming with { Snow = .34f, Drift = 1, Mist = 1, Cloud = .5f, Wind = new(26, 10) }, 6); } }); w.Rest();
    }
    /// <summary>The three fly beside the player, each a little by itself.</summary>
    private static void Along(World w, Homeward wings, int many)
    {
        var (s, c) = Exact.SinCos(w.Hero.Yaw); var ahead = new Vector3(s, 0, -c); var side = new Vector3(c, 0, s);
        for (int i = 0; i < many; i++) { var kin = Kin(w, i); if (kin.Doing != "fly") kin.Act("fly"); float t = w.Tick / 60f + i * 2.3f; var to = wings.At - new Vector3(0, 1.6f, 0) + Exact.Scale(ahead, 11 + i * 4 + 1.5f * Exact.SinCos(t * .5).Sin) + Exact.Scale(side, (i - 1) * 9 + 2 * Exact.SinCos(t * .37).Sin + (i == 1 ? 4 : 0)) + new Vector3(0, 1.4f * Exact.SinCos(t * .6).Sin + i - 1, 0); var at = kin.Feet + Exact.Scale(wings.Go, World.Dt); at += Exact.Scale(to - at, Exact.Length(to - at) > 60 ? 1 : .022f); float low = w.Level.On(at.X, at.Z).Y + .5f; if (at.Y < low) at.Y = low; kin.Step(at, Exact.Length(wings.Go)); }
    }

    // ---- The city

    private static IEnumerable<Func<bool>> Home(World w)
    {
        w.Blow(w.Chapter.Air with { Wind = new(2, 1), Snow = 0, Drift = .05f, Cloud = .1f, SunHeight = 1.4f, SunWay = 66, Dark = .22f, Gusts = .2f, Cold = -36 }, 0); w.Play("city", .6f);
        var wings = new Homeward([new(150, 210, 330), new(96, 120, 60), new(44, 42, -170), new(34, -6, -350), new(37, -28, -520), new(39, -44, -640), City(40, 132.5f)], (x, z) => z < -640 ? -74 : z < -576 ? -60 : w.Level.On(x, z).Y); w.Be(wings, cut: true); for (int i = 0; i < 3; i++) Kin(w, i).Put(wings.At + new Vector3(-9 + i * 9, -2, -12 - i * 4), 0); w.Aim("Come down where the lamps were", City(40, 132.5f)); int t = 0, heard = 0; bool said = false; wings.Calls = true;
        // Somebody has left a lamp burning, high up in a tower beside the way. One calls to it, and it goes out.
        var last = LastLight.Of(w);
        yield return Until(() => wings.Landed, () =>
        {
            // It is the last evening of the city. The sun goes under while they glide in, and its light climbs up the towers before them until it has nothing left to stand on.
            if (w.Tick % 30 == 0) { float come = Math.Clamp((300 - wings.At.Z) / 900, 0, 1); w.Blow(w.Coming with { Dusk = MathF.Max(w.Coming.Dusk, come), Dark = .22f + .40f * MathF.Max(w.Coming.Dusk, come) }, .6f); }
            t++; Along(w, wings, 3); if (wings.Called > heard && wings.Quiet > 210) { heard = wings.Called; if (heard == 1) w.Speak(Lines11.Echo); } if (last.Burns && (wings.At.Z < -430 || wings.Called >= 2 && wings.Quiet > 150 && wings.At.Z < -150)) { last.Quench(w); w.Play("grief", .4f); t = 0; } if (!said && !last.Burns && t > 200) { said = true; wings.Calls = false; w.Speak(Lines11.Home); }
        }); for (int i = 0; i < 3; i++) { var kin = Kin(w, i); kin.Put(w.Level.Floor(City(33 + i * 6, 129.5f + i % 2, -13)), 0); kin.Act(null).Follow(() => w.Hero.Feet, 4.5f, 3.6f); } yield return w.Hush();
        // The first lamp still remembers. The second one a little. The third nothing.
        var lamps = OldLamps.Of(w); w.Play("wonder", .5f); (float X, float V, float Turn, string? Does)[][] lived = [[(46, 141.5f, 5.6f, "listen"), (38, 139.5f, 1.2f, "examine"), (35, 137, 1.4f, null), (45.5f, 135.5f, 4, "pipe"), (40, 141, 2.6f, null)], [(28.5f, 141.5f, 2, "warm"), (33, 146.5f, 5.9f, "listen"), (29, 148, .4f, null)]];
        for (int i = 0; i < 3; i++)
        {
            w.Level.Add(new($"lamp-{i}", lamps.Dish(i), "Wake the lamp") { Hold = 1.2f, Reach = 3, Grip = "touch" }); w.Aim("Wake the lamps", handle: $"lamp-{i}"); yield return w.Done($"lamp-{i}"); if (i == 2) { lamps.Wake(w, 2, .5f, .22f); w.Play("grief", .5f); w.Blow(w.Coming with { Dark = .72f, Wind = new(3.5f, 1.5f), Drift = .16f, Gusts = .4f }, 7); yield return w.After(4); break; }
            lamps.Wake(w, i, i == 0 ? 19 : 6, i == 0 ? 1 : .55f); var shades = lived[i].Select((l, k) => (Shade)w.Bring(new Shade($"shade-{i}-{k}", w.Level.Floor(City(l.X, l.V, -13)), l.Turn) { There = 1 }).Act(l.Does)).ToArray(); foreach (var shade in shades) if (shade.Doing == null) shade.Go(.8f, w.Level.Floor(shade.Feet + new Vector3(shade.Yaw > 2 ? -7 : 5, .5f, -5))); w.Say("piping", shades[^1].Head, default, .5f, "shade"); yield return w.After(1.5f);
            // First one sees who stands around the lamp, and then how window after window wakes above them, up the houses and out over the city.
            int since = w.Tick; var from = lamps.Dish(i); if (w.Role is Elder looks) looks.Gazes = () => { float s = (w.Tick - since) / 60f; return from + (s < 2 ? shades[0].Head - from : Vector3.Lerp(new(6, 1, -16), new(-14, 15, -22), Range.Smooth(2, 6, s))); };
            yield return w.After(.5f); w.Say("piping", shades[0].Head, default, .4f, "shade");
            // The first one burns long enough to rise above the roofs and see the whole city as it was. The lights go out from its far end, and with the last of them one stands in the dark again.
            if (i == 0) { yield return w.After(1.5f); var risen = new AboveRoofs(w.Hero.Feet, 46); w.Be(risen, cut: false); w.Aim("Rise and look"); w.Mark(WhiteSouth.Overhead); yield return w.After(14.5f); risen.Falls = true; yield return Until(() => risen.Landed, () => { }); } else yield return w.After(4);
            foreach (var shade in shades) shade.There = 0; yield return w.After(2.5f); if (w.Role is Elder looked) looked.Gazes = null; w.Beings.RemoveAll(b => b is Shade);
        }
        // One small thing is as it was. The others come to hear it.
        foreach (var part in Toy.Of(w).Play(w)) yield return part; w.Say("piping", Kin(w, 1).Head, default, .35f, "kin-1"); yield return w.After(2.5f);
        w.Speak(Lines11.House); w.Aim("Someone must be here", Arch); yield return w.Near(Arch, 9); w.Say("piping", w.Hero.Eye, default, 1, "hero"); yield return w.Hush(); yield return w.Near(Arch, 3.5f); w.Rest();
    }

    // ---- Below

    private static IEnumerable<Func<bool>> Wall(World w)
    {
        w.Blow(new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Cold = -2, Mist = .25f, Dark = .9f }, 0); w.Play("grief", .4f);
        // One calls, and three walls answer. Whoever calls again while one still speaks may have woken all of them. What the last of them says is the way down, whichever it is.
        var walls = TalkingWalls.Of(w); walls.Begin(w, "Feel along it"); w.Be(new Asking(walls), cut: true); Line[] says = [Lines11.Young, Lines11.Lights, Lines11.Deep]; for (int told = 0; told < walls.Count; told++) { int next = Enumerable.Range(0, walls.Count).Where(i => !walls.Wakes(i)).FirstOrDefault(-1); if (next >= 0) w.Aim("Ask the walls where they went", handle: TalkingWalls.Name(next)); int before = told; yield return () => walls.Awake > before; w.Speak(says[told]); yield return w.Hush(); }
        w.Be(new Elder());
        var top = Stone + new Vector3(0, Finds.High, 0); w.Level.Handles.RemoveAll(h => h.Id == "paper-names"); w.Level.Add(new("lay", top, "Lay it down", x => { x.Know("home.laid"); x.Speak(Lines11.Names); }) { Hold = 1.2f, Reach = 3.2f, Grip = "take" }); w.Aim("Follow them down", handle: "lay", way: [new(0, 0, -4), new(0, -3.5f, -21)]); yield return w.Done("lay"); yield return w.Hush(); w.Rest(); yield return w.After(.5f); // The roof has come down in the passage. The others go through what is left of it, one after the other, and then it is the player's turn.
        w.Aim("Follow them down", Crack.Way(-3.2f), way: [new(0, -3.5f, -28)]); for (int i = 0; i < 3; i++) Kin(w, i).Go(1.7f, w.Level.Floor(new(-.3f * i, -3, -27.6f)), Crack.Way(i == 0 ? -1.6f : -2.9f - i * .8f, i == 0 ? 0 : -1.05f)); yield return Until(() => w.Hero.Feet.Z < -28.4f, () => Fold(w)); w.Speak(Lines11.Fallen); if (w.Role is Elder waits) waits.Regards = Crack.Middle + new Vector3(0, 1.4f, 0); w.Aim("Let them go first", Crack.Way(-3.0f, .9f) + new Vector3(0, 2.1f, 0));
        for (int i = 0; i < 3; i++) { var kin = Kin(w, i); kin.Go(.95f, Crack.Way(-1.5f), Crack.Way(1.9f), Crack.Way(5.2f - i * 1.5f, i - 1)); int began = w.Tick; yield return Until(() => kin.Feet.Z < Crack.Middle.Z - 1 || w.Tick - began > 60 * 9, () => Fold(w)); }
        if (w.Role is Elder goes) goes.Regards = null; w.Level.Add(new("crack", Crack.Way(-.62f) + new Vector3(0, 1.75f, 0), "Fold yourself through") { Hold = .8f, Reach = 3.4f, Grip = "touch" }); w.Aim("Follow them down", handle: "crack"); yield return Until(w.Done("crack"), () => Fold(w)); var folds = new Folded(w.Hero.Feet, Crack.Way(2.3f)); w.Be(folds, cut: false); yield return Until(() => folds.Through, () => Fold(w)); w.Rest();
        for (int i = 0; i < 3; i++) { var kin = Kin(w, i); kin.Thin = 0; kin.Act(null).Follow(() => w.Hero.Feet, 2.8f, 4); } w.Aim("Follow them down", Vault + new Vector3(0, 0, 11)); yield return w.Near(Vault + new Vector3(0, 0, 11), 2.5f);
    }

    // Who comes near the crack folds itself together, and unfolds behind it.
    private static void Fold(World w) { for (int i = 0; i < 3; i++) { var kin = Kin(w, i); kin.Thin = Crack.Within(kin.Feet); if (kin.Thin > .25f) { kin.Target = kin.Feet + new Vector3(0, 1.5f, -2); if (kin.Doing != "squeeze") { kin.Act("squeeze"); w.Say("scrape", kin.Head, default, .7f, kin.Id); } } else if (kin.Doing == "squeeze") { kin.Target = null; kin.Act(null); } } }

    private static IEnumerable<Func<bool>> Voice(World w)
    {
        if (w.Role is not Elder) w.Be(new Elder(), cut: true); if (w.Air.Deep < 1 || w.Air.Dark < .5f) w.Blow(new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Cold = 2, Mist = .3f, Dark = .9f }, 0); w.Know("home.laid"); w.Level.Handles.RemoveAll(h => h.Id == "paper-names"); w.Play("elder", .3f); var flock = (Flock)w.Bring(new Flock("flock", w.Level.Floor(Vault + new Vector3(0, .5f, 1)), 14)); flock.Gather(w);
        w.Aim("Go down to the sea", Mouth + new Vector3(0, 0, 4)); yield return w.Near(Vault + new Vector3(0, 0, -4), 5); w.Rest(); w.Play("", 0); w.Say("piping", Cave, default, 1.5f, "it"); yield return w.After(1.5f); w.Speak(Lines11.Voice); foreach (int i in (int[])[0, 1, 2]) Kin(w, i).Stop().Act("listen"); yield return w.After(3);
        // All of them run.
        w.Play("wonder", 1); var way = Cavern.Walk(Mouth.Z, Cavern.End); w.Aim("Someone is alive!", Cave + new Vector3(0, 0, 6), way: way); for (int i = 0; i < 3; i++) { float side = (i - 1) * .9f; Kin(w, i).Act(null).Go(4.5f - .35f * i, [Mouth + new Vector3(side, 0, 2), .. way.Select(p => p + new Vector3(side, 0, 0)), Cave + new Vector3(side * 3, 0, 5 - i * 1.5f)]); }
        var it = (Shoggoth)w.Bring(new Shoggoth("it", Cave + new Vector3(0, 0, -12), MathF.PI)); it.Eyes = .02f; it.Act("still"); int next = 0; float[] calls = [-96, -122, -146]; yield return Until(w.Near(Cave + new Vector3(0, 0, 10), 5), () => { if (next < calls.Length && w.Hero.Feet.Z < calls[next]) { next++; w.Say("piping", it.Feet, default, 1 + next * .3f, "it"); } });
        // There are lights, and they are the right colour.
        it.Eyes = .25f; yield return w.After(1.5f); w.Play("", 0); w.Say("piping", it.Head, default, 2, "it"); foreach (int i in (int[])[1, 2]) Kin(w, i).Stop().Act("listen"); Kin(w, 0).Go(2.4f, Cave + new Vector3(0, 0, -6)); yield return w.After(2.6f); w.Play("shoggoth", .8f); w.Speak(Lines11.False); it.Eyes = 1; it.Act("hunt"); yield return w.After(1.6f); Take(w, it, 0); yield return w.After(1.2f);
        // They made it, and nothing that they made stops it any more.
        w.Play("shoggoth", 1); w.Arms.Give(Weapon.Disturber, 16); w.Aim("Hold it back"); w.Mark(_ => [it.Head]); it.Paces = (1.5f, 1.8f, 2.4f); it.Chase(it.Feet); int t = 0, hits = 0; foreach (int i in (int[])[1, 2]) Kin(w, i).Act("retreat");
        yield return Until(() => Exact.Length((it.Feet - w.Hero.Feet) with { Y = 0 }) < 3.6f && t > 90, () =>
        {
            t++; it.Scent(w.Hero.Feet); foreach (var cue in w.Heard) if (cue.Name == "splash" && cue.Who == "it") { hits++; it.Hold(w, MathF.Max(.25f, 1.9f - hits * .22f), "disturb"); } if (t > 60 * 28 || hits > 10) it.Paces = (3.2f, 5.6f, 7.5f);
            foreach (int i in (int[])[1, 2]) if (!Kin(w, i).Dead && (Exact.Length(Kin(w, i).Feet - it.Feet) < 3.4f || t > 60 * (9 + i * 5))) Take(w, it, i);
        });
        w.Rest(); w.Arms.Reset(); var end = new Swallowed(it); w.Be(end); yield return w.After(2.2f); w.Speak(Lines11.Lost); yield return () => end.Over; w.Play("", 0); w.Say("piping", it.Feet, default, 1, "it"); yield return w.After(3.5f);
    }
    private static void Take(World w, Shoggoth it, int i) { var kin = Kin(w, i); w.Say("engulf", kin.Head, default, 2, "it"); w.Say("piping", kin.Head, default, 1, kin.Id); kin.Stop(); kin.Life = 0; kin.Act("headless"); }
}
