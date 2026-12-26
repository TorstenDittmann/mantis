using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 4, by Camp. Gedney's last night: haul the fourteen in, hold the lamp for Lake's knife, build walls against the wind, and hear the dogs.</summary>
internal sealed class LastNight() : Chapter(4, "night", "The Last Night", "Lake's camp. 24 January 1931")
{
    public override string Eyes => "gedney";
    public override Air Air => new() { SunHeight = 6, SunWay = 262, Wind = new(9, 5), Gusts = .5f, Drift = .4f, Cloud = .35f, Cold = -28 };
    /// <summary>Where Juno stands and does not pull.</summary>
    private static readonly Vector3 Beside = Plan.Trail[0] + new Vector3(-1.5f, 0, -1.5f);
    public override string[] Packs => CampLook.Wide;

    public override Beat[] Beats { get; } =
    [
        new("haul", Plan.Trail[0] + new Vector3(-.1f, 0, 2.8f), .12f, Drag, "night.hauled"),
        new("table", new(-13, 0, -13), 0, Knife, "night.cut"),
        new("walls", new(20, 0, -2), 2, Build, "night.walls"),
        new("rope", new(1, 0, -14), 1.6f, Line, "night.silent"),
        new("storm", new(-8, 0, -9), 2.4f, Storm, "night.over"),
    ];
    private LastLoad.Waiting _waiting = new();
    public override Place[] Places() => [new CampGround(), _waiting = new(), CampGround.Range, new Kennel(), new Menagerie("oldone", "dog"), new Biscuit(new Biscuit.Left(Beside + new Vector3(.30f, .012f, .78f), .8f, false, Biscuit.Broken)), new Papers(new(Paper.List, Plan.Lab + new Vector3(1.75f, .73f, 2.2f), .3f, "night.hauled", Plan.Lab + new Vector3(-1.62f, .73f, 2.38f)), new(Paper.Dogs, Plan.Stores + new Vector3(2.28f, .71f, .02f), -.35f, "night.cut"), new(Paper.Wind, Plan.Mess + new Vector3(-2.12f, .80f, .12f), .2f, "night.walls"))];
    private static Vector3 Cutter(World w) => w.Level.On(Plan.Lab.X - .98f, Plan.Lab.Z - .1f) + new Vector3(0, .3f, 0);
    private static Vector3 Writer(World w) => w.Level.On(Plan.Lab.X - .95f, Plan.Lab.Z + 1.25f);
    public override void Set(World world)
    {
        // Both stand at once where they work, so that nobody has to jump there. Lake stands on his case.
        world.Bring(new Person("lake", Cutter(world), 1.57f)); world.Bring(new Person("atwood", Writer(world), 1.35f)); world.Bring(new Person("moulton", world.Level.On(28, 8), 2)); world.Bring(new Person("carroll", world.Level.On(30, 20)));
        bool walled = world.Facts.Contains("night.walls"); for (int i = 0; i < 9; i++) if (!world.Facts.Contains("night.silent")) world.Bring(new Dog(i == 0 && world.Facts.Contains("night.hauled") ? "juno" : $"dog-{i}", world.Level.On(31 + i % 3 * 2.4f, 11 + i / 3 * 2.4f), i).Act("growl")); if (!world.Facts.Contains("night.hauled")) world.Bring(new Dog("juno", world.Level.On(Beside.X, Beside.Z), 1.7f)); else Row(world);
    }
    /// <summary>The eight that lie behind the tent. They are there as soon as the last load is home.</summary>
    private static void Row(World w) { for (int i = 0; i < 8; i++) if (w.Find<OldOne>($"old-{i}") == null && (i != 4 || !w.Facts.Contains("night.seven"))) w.Bring(new OldOne($"old-{i}", w.Level.On(-26 - i % 4 * 2.2f, -26 - i / 4 * 3)).Act("frozen")); }
    private static IEnumerable<Func<bool>> Drag(World w)
    {
        w.Bring(new OldOne("load", w.Hero.Feet).Act("lying")); var way = Plan.Trail[1..].Select(p => w.Level.On(p.X, p.Z)).ToArray(); var haul = new LastLoad(way); haul.Ready(w, w.Level.On(Plan.Trail[0].X, Plan.Trail[0].Z)); var waiting = ((LastNight)w.Chapter)._waiting; waiting.Haul = haul; w.Speak(Lines04.Dogs); yield return w.Hush();
        // He breaks his biscuit with her, as on every day. Today she looks past it at the sledge.
        var juno = w.Find<Dog>("juno"); if (juno != null) { w.Level.Add(new("juno", juno.Feet + new Vector3(0, .55f, 0), "Break your biscuit with Juno", x => x.Know(Biscuit.Broken)) { Hold = .8f, Reach = 2.6f, Grip = "take" }); w.Aim("Get Juno to pull", handle: "juno"); yield return w.Done("juno"); juno.Act("sniff"); yield return w.After(1.6f); juno.Watch = w.Hero.Feet; juno.Act("fear"); } w.Speak(Lines04.Smell);
        w.Aim("Bring the last of them to the camp, and let no dog near it", way[^1]); w.Be(haul); yield return w.After(24); w.Speak(Lines04.Heavy); yield return w.Walking(); waiting.Haul = null;
    }
    private static IEnumerable<Func<bool>> Knife(World w)
    {
        Row(w); var table = w.Level.On(Plan.Lab.X, Plan.Lab.Z); var body = (OldOne)w.Bring(new OldOne("cut", table, 0) { Bench = LabTent.Top }.Act("cut")); var stand = w.Level.On(Plan.Lab.X + 1.1f, Plan.Lab.Z + .35f); w.Aim("Hold the lamp for Lake", stand);
        // The two go to their places while nobody looks: after the last load they are still beside the sledge.
        var (lake, atwood) = (w.Find<Person>("lake"), w.Find<Person>("atwood")); bool gone = false; bool Unseen(Vector3 at) { var to = at - w.Hero.Feet; to.Y = 0; return Vector3.Dot(w.Hero.Forward, to) < .35f * Exact.Length(to); }
        void Work() { gone = true; if (lake != null) { lake.Act(null); lake.Stop(); lake.Put(Cutter(w), 1.57f); } if (atwood != null) { atwood.Act(null); atwood.Stop(); atwood.Put(Writer(w), 1.35f); } }
        var near = w.Near(stand, .8f); yield return () => { if (!gone && w.Hero.Flat(stand) > 3.4f && (lake == null || Unseen(lake.Feet)) && (atwood == null || Unseen(atwood.Feet))) Work(); return near(); }; if (!gone) Work();
        var before = w.Coming; w.Blow(w.Coming with { Cloud = 1, SunHeight = 4, Wind = new(11, 6), Deep = .9f, Dark = 0, Snow = 0, Drift = 0 }, 2); CampGround.Of(w).Shut = true; lake?.Act("dissect"); atwood?.Act("write"); w.Play("wrong", .7f); w.Speak(Lines04.Knife); var lamp = new Lamp(body); w.Be(lamp);
        yield return () => lamp.Share > .35f; w.Speak(Lines04.Brain); yield return () => lamp.Share > .54f; w.Play("wrong", 1); w.Speak(Lines04.Alive); w.Find<Person>("lake")?.Act("lake-still"); w.Find<Person>("atwood")?.Act("frozen"); yield return w.Hush(); if (w.Role == lamp) w.Find<Person>("lake")?.Act("dissect"); yield return w.Walking(); w.Find<Person>("atwood")?.Act(null); CampGround.Of(w).Shut = false; w.Find<Person>("lake")?.Act(null); w.Blow(before with { Cloud = .8f }, 3); if (lamp.Seen >= 2) w.Know("night.seen"); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Build(World w)
    {
        w.Blow(w.Coming with { Wind = new(16, 9), Gusts = .8f, Drift = .8f, Snow = .2f, Cloud = .9f, Dark = .15f }, 12); w.Speak(Lines04.Wind); var works = new Works(w); yield return works.Tick; works.End();
    }
    private static IEnumerable<Func<bool>> Line(World w)
    {
        w.Blow(Gale.Nightfall(w.Coming, .8f), 1.5f); w.Play("dread", .9f); foreach (var dog in w.Beings.OfType<Dog>().ToArray()) w.Beings.Remove(dog); CampGround.Of(w).Break(); w.Speak(Lines04.Quiet, Lines04.Barking); yield return w.Hush(); w.Speak(Lines04.Rope);
        var way = new Vector3[] { new(1, 0, -13), new(13, 0, -11), new(29.2f, 0, -1.6f), new(28.2f, 0, 6.2f) }.Select(p => w.Level.On(p.X, p.Z)).ToArray(); w.Aim("Follow the rope to the dogs", way[^1]); var walker = (OldOne)w.Bring(new OldOne("walker", w.Level.On(-60, -60))); var light = Kennel.Of(w).Lies; var rope = new StormRope(way) { Light = light }; yield return w.Veil(); w.Be(rope);
        // The walls were built all over the camp. Now everybody but Moulton is in the tents, and he is back with the dogs.
        w.Beings.RemoveAll(b => b.Id is "carroll" or "atwood"); if (w.Find<Person>("moulton") is { } back) back.Put(w.Level.On(28, 8), 2);
        // Moulton stands at the end of it with his lamp. One more gust, the thickest of all. Something goes past between him and the light, and then only the light is there.
        Kennel.Of(w).Lamp = true; var moulton = w.Find<Person>("moulton"); Vector3 from = default; yield return () =>
        {
            // It does not hurry, and it does not look at him. It comes nearer on its way, and where it has passed nobody stands any more.
            int last = rope.Last; if (last == 200) from = w.Hero.Feet; if (last is >= 200 and < 345)
            {
                float t = (last - 200) / 145f; var way = Vector3.Normalize((light - from) with { Y = 0 }); var across = new Vector3(-way.Z, 0, way.X); var at = from + way * (3.7f - 2.2f * t) + across * (3.2f - 5.6f * t); walker.Put(w.Level.On(at.X, at.Z), MathF.Atan2(-across.X, across.Z)); if (last == 200) walker.Act("pass"); walker.Target = w.Hero.Eye;
                if (moulton != null && t > .5f) { var seen = moulton.Feet - from; if (Vector3.Dot(seen, across) / Vector3.Dot(seen, way) >= (3.2f - 5.6f * t) / (3.7f - 2.2f * t)) { w.Beings.Remove(moulton); moulton = null; } }
            }
            if (last == 345) walker.Put(w.Level.On(-60, -60), 0); if (last == 450) { w.Say("piping", w.Level.On(20, 14), default, .5f, "far"); rope.Free = true; } return w.Role is Walk;
        }; if (moulton != null) w.Beings.Remove(moulton); w.Beings.Remove(walker);
        // The ring is broken from the inside. Only Juno is left, and she knows where they went.
        w.Rest(); w.Say("silence", w.Hero.Feet); yield return w.After(7); w.Bring(new Dog("juno", w.Level.On(36, 15)).Act("growl")); yield return w.After(3); var juno = w.Find<Dog>("juno")!; juno.Follow(() => w.Hero.Feet, 1.4f, 5); yield return w.After(2); yield return () => w.Hero.Flat(juno.Feet) < 3;
    }
    private static IEnumerable<Func<bool>> Storm(World w)
    {
        w.Blow(Gale.Nightfall(w.Coming, .8f), 4); w.Play("dread", .9f); w.Arms.Give(Weapon.Rifle, 15); w.Arms.Give(Weapon.Flare, 3);
        w.Speak(Lines04.Empty); var lab = w.Level.On(Plan.Lab.X, Plan.Lab.Z); var door = lab + new Vector3(0, 0, 3.7f); w.Aim("Get back to the light in Lake's tent", door);
        // Lake sleeps where he works. What lies on the table has stopped dripping.
        var camp = CampGround.Of(w); camp.Break(); camp.Shut = false; camp.Glow = 1; w.Beings.RemoveAll(b => b.Id is "cut" or "lake" or "atwood"); var body = (OldOne)w.Bring(new OldOne("cut", lab, 0) { Bench = LabTent.Top, Stray = 5 }.Act("cut")); var lake = w.Bring(new Person("lake", lab + new Vector3(-1.5f, 0, .2f), 2.4f));
        // There is no rope on this way, only the lamps, and between him and them the wind.
        var home = new Astray(door, w.Find<OldOne>("old-7")); if (w.Hero.Flat(door) > 20) w.Be(home); yield return w.Near(door, 14); w.Say("piping", w.Level.On(-26, -26), default, 1); w.Blow(Gale.Nightfall(w.Coming, 1), 4); yield return w.Near(door, 1.1f); w.Rest(); var stand = new Doorway(lab + new Vector3(0, 0, 2.86f)); w.Be(stand); var night = w.Coming; w.Blow(night with { Deep = .75f, Dark = 0, Snow = 0, Drift = 0, Mist = 0 }, .8f); body.Act("rise"); w.Say("rise", body.Head, default, 1, body.Id);
        yield return () => body.Doing != "rise" || body.Dead;
        w.Speak(Lines04.Lake); lake.Go(.7f, lab + new Vector3(-.95f, 0, 1.15f)); yield return w.After(4.6f); w.Say("dark", w.Hero.Eye, who: "tent"); camp.Glow = 0; yield return w.After(1.1f); w.Say("claw", lake.Head, default, 1, body.Id); w.Say("tear", lab + new Vector3(2.3f, 1, -1.5f), default, 1, body.Id, "cloth"); stand.Calls = lab + new Vector3(2.3f, .95f, -1.5f); yield return w.After(1.2f);
        // When it is light again neither of them is there, and the wall is open.
        w.Beings.Remove(lake); camp.Set("lab-a0", CampGround.Cloth.Torn); camp.Taken = true; body.Put(w.Level.On(-7.4f, -21.8f), -1.5f); camp.Glow = 1; w.Blow(night, 2); w.Say("light", w.Hero.Eye, who: "lamp"); yield return w.After(3.2f); w.Be(new Walk());
        // They are eight, and frightened. Hold out for as long as you can: the night ends the same way.
        w.Play("fight", 1); w.Speak(Lines04.They); w.Aim("Live"); foreach (var lit in new[] { Plan.Lab, Plan.Mess }) w.Fray.Glows.Add(w.Level.On(lit.X, lit.Z));
        // The first comes alone, crosses the light of the tents and counts the shots. Then two more, whether it lives or not.
        w.Fray.Doomed = true; LastTraces.Forget(w); body.Attack(5.5f); int alone = 0; bool Outside() => w.Hero.Flat(lab) > 4.2f;
        // It comes in past the lamp. Once it was hit, or he has left the tent, it plays with him in the storm.
        yield return () => { LastTraces.Watch(w); if (!body.Fight.Duel && (Outside() || body.Life < 5)) body.Fight.Duel = true; return !body.Foe || body.Fight.Beaten || w.Needs.Life <= 0 || ++alone > 60 * 45; }; if (w.Needs.Life > 0) yield return w.After(3);
        // Then all of them want the lamps out. When the last one is dark it is over, and so it is when he lies in the snow.
        var kin = w.Beings.OfType<OldOne>().Where(o => o.Doing == "frozen").ToList<Being>(); foreach (OldOne one in kin) one.Attack(4); if (body.Foe && !body.Dead && !body.Fight.Beaten) { body.Fight.Duel = false; kin.Add(body); } w.Aim("Keep the lamps burning"); w.Mark(Siege.Marks);
        Beacon Lit(TentPlan tent, float round, Action<World> dark, Action<World> light) => new(tent.Name, w.Level.On(tent.At.X, tent.At.Z), round, dark, light); void Dark(string tent, string sheet) { camp.Out.Add(tent); camp.Set(sheet, CampGround.Cloth.Torn); }
        var siege = new Siege(kin, [Lit(TentPlan.Lab, 3.4f, _ => camp.Glow = 0, _ => camp.Glow = 1), Lit(TentPlan.Mess, 4.2f, _ => Dark("mess", "mess-a1"), _ => camp.Out.Remove("mess")), Lit(TentPlan.Wireless, 2.3f, _ => Dark("wireless", "wireless-a0"), _ => camp.Out.Remove("wireless"))]); w.Fray.Glows.Add(w.Level.On(Plan.Wireless.X, Plan.Wireless.Z)); yield return () => { LastTraces.Watch(w); return siege.Tick(w); }; LastTraces.Fell(w);
        foreach (var one in w.Beings.OfType<OldOne>().ToArray()) one.Foe = false; w.Say("piping", w.Hero.Feet, default, 2); w.Rest(); w.Be(new Look()); yield return w.After(2); w.Speak(Lines04.Last); yield return w.Hush(); yield return w.After(1);
        // At first it was on the table and they held the lamp.
        yield return w.Veil(); w.Blow(w.Coming with { Deep = .95f, Dark = 0, Snow = 0, Drift = 0 }, 0); w.Be(new OnTable()); yield return () => w.Role is Look;
    }
}
