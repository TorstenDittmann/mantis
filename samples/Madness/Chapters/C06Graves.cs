using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 6, by Camp. What happened here? Dyer walks through what is left, counts the dead, and decides what the world may know.</summary>
internal sealed class Graves() : Chapter(6, "graves", "The Camp", "Lake's camp. 25 January 1931")
{
    public override Air Air => new() { SunHeight = 10, SunWay = 70, Wind = new(8, 2), Gusts = .4f, Drift = .5f, Cloud = .5f, Cold = -27 };
    public override string[] Packs => [.. CampLook.Wide, "casts-graves", .. Finds.Packs];

    public override Beat[] Beats { get; } =
    [
        new("arrival", new(6, 0, 30), 0, Arrival, "graves.seen"),
        new("traces", new(4, 0, 30), 0, Look, "graves.traces"),
        new("tent", new(-8, 0, -12), 0, Tent, "graves.tent", "graves.stone"),
        new("mounds", new(-24, 0, -13), 0, Dots, "graves.mounds"),
        new("left", new(-30, 0, -24), 2.6f, Left),
        new("held", new(17, 0, 58.5f), 0, Held, "graves.left"),
        new("report", new(-10, 0, -8), 0, Report, "graves.told"),
    ];
    public override Place[] Places() => [new CampGround(), CampGround.Range, new Traces(), new LastTraces(), new Kennel(), new Biscuit(new Biscuit.Left(Plan.Corral + new Vector3(-8.56f, .035f, -4.42f), 2.2f)), new SixGraves()];
    public override void Set(World world)
    {
        world.Bring(new Person("danforth", world.Level.On(4, 26))).Follow(() => world.Hero.Feet, 3); world.Bring(new Person("ropes", world.Level.On(-4.4f, 39.2f), 1)).Act("frozen"); world.Bring(new Person("mctighe", world.Level.On(12, 34), 3)); Dead(world);
        // What Lake left behind lies where the last night has let it fall.
        var camp = CampGround.Of(world); camp.Set("lab-a0", CampGround.Cloth.Torn); camp.Taken = true; if (world.Facts.Contains("graves.stone")) Traces.Of(world).Take("stone");
    }
    private static readonly string[] Sheeted = ["atwood", "mills", "boudreau", "orrendorf", "carroll"];
    // Ten of them, in the lee of the wall for the planes. Five have been covered already. The others are as Ropes found them.
    private static void Dead(World world)
    {
        var covered = Sheeted; Vector3[] sheets = [new(.12f, .115f, .075f), new(.20f, .165f, .11f), new(.10f, .10f, .075f), new(.16f, .13f, .085f), new(.12f, .115f, .075f)];
        for (int i = 0; i < covered.Length; i++) Lay(covered[i], -11.5f + i * 1.9f, 36.4f + .3f * (i * 7 % 3), 0, MathF.PI + .12f * (i * 5 % 3 - 1), "still").Covered = sheets[i];
        Lay("fowler", .3f, 34.5f, .30f, 3.3f, "stiff-sit"); Lay("watkins", 2.2f, 34.7f, .16f, 2.8f, "stiff-cover"); Lay("moulton", 4.6f, 37.4f, .05f, 2.5f, "stiff-crawl"); Lay("mechanic-2", -1.3f, 36.8f, .04f, 1.9f, "stiff-lie"); Lay("mechanic-3", 6.8f, 40.5f, .06f, 2.2f, "stiff-crawl");
        Person Lay(string who, float x, float z, float deep, float yaw, string act) => ((Person)world.Bring(new Person(who, world.Level.On(x, z) - new Vector3(0, deep, 0), yaw))).Lay(act);
    }

    // ---- The camera. A plate can be spoilt, and there is no other for the same thing.

    private static void Plate(World w, string id, string name, Vector3 from, Vector3 on, float size) => w.Level.Add(new("plate-" + id, from, "Photograph it", x => x.Be(new Kodak(name, on, size))) { Hold = .3f, Reach = 3.4f, Grip = "take" });

    private static IEnumerable<Func<bool>> Arrival(World w)
    {
        w.Play("grief", .4f); w.Speak(Lines06.Arrival); var tents = w.Level.On(3, 13); w.Aim("Look for the others", tents); yield return w.Near(tents, 5); w.Speak(Lines06.Dead); w.Rest(); yield return w.Hush();
        // Ropes stands with his back to them.
        var traces = Traces.Of(w); traces.Offer(w, "salt"); var salt = traces.Spot("salt"); w.Aim("Go to Ropes, behind the wall", handle: "salt", way: [w.Level.On(10, 24), w.Level.On(23.5f, 31.5f), w.Level.On(22.5f, 39), w.Level.On(12, 40.8f), w.Level.On(1, 40.2f)]); yield return w.Done("salt"); yield return w.Hush();
        var dead = w.Level.On(-6.6f, 36.8f) + new Vector3(0, .3f, 0); Plate(w, "shelter", "the shelter", salt + new Vector3(0, .7f, 0), dead, 5); w.Aim("Photograph them. Somebody has to", handle: "plate-shelter"); yield return w.Done("plate-shelter"); yield return w.Walking(); w.Rest(); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Look(World w)
    {
        w.Play("grief", .3f); var traces = Traces.Of(w); var left = Traces.Things.ToList(); foreach (string thing in left) traces.Offer(w, thing); traces.Offer(w, "matches"); var danforth = w.Find<Person>("danforth");
        // Nobody says where to look. Danforth stands before the next thing and does not touch it.
        while (left.Count > 0)
        {
            string next = left.MinBy(t => w.Hero.Flat(traces.Spot(t)))!; var spot = traces.Spot(next); var way = w.Hero.Feet - spot; way.Y = 0; float far = MathF.Max(.1f, Exact.Length(way)); var stands = w.Level.On(spot.X + way.X / far * 1.6f - way.Z / far * 1.1f, spot.Z + way.Z / far * 1.6f + way.X / far * 1.1f);
            danforth?.Stop(); danforth?.Go(2.4f, stands); danforth?.Face(() => spot); w.Aim("Find out what happened here", handle: next, way: Around(w, spot)); w.Mark(x => left.Select(t => x.Level.Handle(t)).OfType<Handle>().Where(h => !h.Used).Select(h => h.At));
            yield return () => left.Any(t => w.Level.Handle(t) is { Used: true }); foreach (string found in left.Where(t => w.Level.Handle(t) is { Used: true }).ToArray())
            {
                left.Remove(found); yield return w.Walking(); yield return w.Hush(); if (found == "corral") { Plate(w, "corral", "the wall of the dogs", traces.Spot(found) + new Vector3(-.3f, .3f, 0), w.Level.On(Plan.Corral.X - 6.6f, Plan.Corral.Z + 1.2f) + new Vector3(0, .6f, 0), 4.2f); w.Aim("Photograph the wall", handle: "plate-corral"); yield return w.Done("plate-corral"); yield return w.Walking(); }
                if (found == "tins") { w.Speak(Lines06.Heaps); yield return w.Hush(); Plate(w, "tins", "the tins", traces.Spot(found) + new Vector3(-.3f, .25f, .1f), traces.Spot("tins") + new Vector3(-.30f, 0, -.18f), 1.5f); w.Aim("Photograph the tins", handle: "plate-tins"); yield return w.Done("plate-tins"); yield return w.Walking(); }
            }
        }
        danforth?.Face(null); danforth?.Follow(() => w.Hero.Feet, 3); w.Rest(); yield return w.Hush();
    }
    // Between the planes and the tents one walks around the walls.
    private static Vector3[] Around(World w, Vector3 to) => (w.Hero.Feet.Z > 32, to.Z > 36) switch { (true, false) => [w.Level.On(23, 38), w.Level.On(23, 30)], (false, true) => [w.Level.On(23, 31), w.Level.On(22, 40)], _ => [] };

    private static IEnumerable<Func<bool>> Tent(World w)
    {
        w.Play("dread", .35f); var traces = Traces.Of(w); var door = w.Level.On(Plan.Lab.X, Plan.Lab.Z + 3.4f); var danforth = w.Find<Person>("danforth"); w.Aim("Look into Lake's tent", door); yield return w.Near(door, 1.4f); var day = w.Coming; w.Blow(day with { Deep = .5f }, 2.5f);
        // Nobody else comes in here.
        danforth?.Stop(); danforth?.Go(1.6f, w.Level.On(Plan.Lab.X + 2.2f, Plan.Lab.Z + 5)); traces.Offer(w, "stone"); traces.Offer(w, "book"); var sheet = traces.Spot("sheet"); w.Level.Add(new("sheet", sheet, "Lift the sheet") { Hold = 1.2f, Reach = 2.4f, Grip = "pull" });
        w.Aim("Look under the sheet", handle: "sheet"); yield return w.Done("sheet"); w.Rest(); w.Play("wrong", .6f); w.Say("cloth", sheet, default, 1, "hero", "cloth"); int since = 0; yield return () => { traces.Lifted = MathF.Min(1, ++since / 50f); return since > 190; }; w.Say("cloth", sheet, default, .7f, "hero", "cloth"); since = 0; yield return () => { traces.Lifted = MathF.Max(0, 1 - ++since / 34f); return since > 34; };
        w.Speak(Lines06.Tent); yield return w.Hush(); Plate(w, "table", "Lake's table", traces.Spot("stone") + new Vector3(-.1f, .15f, .25f), traces.Spot("stone") + new Vector3(-.05f, 0, .1f), 1.1f); w.Aim("Look at what they left beside him", handle: "stone"); yield return w.Done("stone"); yield return w.Walking(); traces.Take("stone"); yield return w.Hush();
        w.Aim("Photograph the table", handle: "plate-table"); yield return w.Done("plate-table"); yield return w.Walking(); w.Blow(day, 4); danforth?.Follow(() => w.Hero.Feet, 3); w.Rest(); yield return w.Hush();
    }

    // The stone has a name on it, and so has one of the graves.
    private static IEnumerable<Func<bool>> Dots(World w)
    {
        w.Play("dread", .4f); var mounds = SixGraves.Of(w); w.Speak(Lines06.Mounds); var before = w.Level.On(-36.4f, -30); w.Aim("Look behind the camp", before, way: [.. (w.Hero.Flat(w.Level.On(Plan.Lab.X, Plan.Lab.Z)) < 3.4f ? new[] { w.Level.On(Plan.Lab.X, Plan.Lab.Z + 1.7f), w.Level.On(Plan.Lab.X, Plan.Lab.Z + 4.4f) } : []), w.Level.On(-22, -13), w.Level.On(-27.5f, -21)]); yield return w.Near(before, 4); w.Speak(Lines06.Dots); var tried = new HashSet<int>(); int digs = -1; bool found = false;
        for (int i = 0; i < 6; i++) Offer(i);
        while (!found)
        {
            // The nearest that he has not compared yet. It does not say which one is right.
            int next = Enumerable.Range(0, 6).Where(i => !tried.Contains(i)).DefaultIfEmpty(SixGraves.His).MinBy(i => w.Hero.Flat(mounds.At(i))); w.Aim("Whose grave is on the stone?", handle: $"mound-{next}"); w.Mark("mound-"); int known = tried.Count; bool bare = mounds.Bare(next); yield return () => digs >= 0 || tried.Count != known || mounds.Bare(next) != bare;
            if (digs < 0) continue; int grave = digs; digs = -1; w.Rest(); w.Level.Handles.RemoveAll(h => h.Id == $"mound-{grave}"); w.Be(new Dig(mounds.At(grave), share => mounds.Dig(w, grave, share), grave == SixGraves.His ? 7 : 5)); OldOne? body = null; yield return () => { if (body == null && w.Role is Dig { Share: > .5f }) body = Rise(grave); return w.Role is Walk; }; body ??= Rise(grave); w.Hero.Feel.Push(new(0, 0, .04f), new(.03f, 0, 0));
            found = grave == SixGraves.His; if (!found) { w.Speak(Lines06.Other); yield return w.Hush(); }
        }
        w.Rest(); w.Play("wrong", .7f); w.Speak(Lines06.Buried, Lines06.Named); yield return w.Hush(); var his = mounds.At(SixGraves.His); Plate(w, "grave", "the grave", w.Hero.Feet + new Vector3(0, 1.1f, 0) + Exact.Scale(his - w.Hero.Feet, .3f), his + new Vector3(0, .25f, 0), 1.6f); w.Aim("Photograph the grave", handle: "plate-grave"); yield return w.Done("plate-grave"); yield return w.Walking();
        w.Rest(); w.Speak(Lines06.Missing); yield return w.Hush(); w.Say("names", w.Hero.Eye); yield return () => w.Facts.Contains(Crew.Counted);

        // Upright, with the star of the head just above what was the ground.
        OldOne Rise(int i) => (OldOne)w.Bring(new OldOne($"grave-{i}", mounds.At(i) - new Vector3(0, 1.62f, 0), i * 1.3f).Act("frozen"));
        void Offer(int i)
        {
            var at = mounds.At(i) + new Vector3(0, .55f, 0); w.Level.Add(new($"mound-{i}", at, mounds.Bare(i) ? "Compare it with the stone" : "Wipe the snow off", x =>
            {
                if (!mounds.Bare(i)) { mounds.Wipe(x, i); Offer(i); return; } x.Be(new Compare(i, mounds.At(i), (y, same) => { tried.Add(i); if (same) digs = i; else Offer(i); }));
            }) { Hold = mounds.Bare(i) ? .3f : 1.1f, Reach = 2.9f, Grip = "wipe" });
        }
    }

    // One of the eight never left. It has waited in the wrecks, and it is not sure of what it sees.
    private static IEnumerable<Func<bool>> Left(World w)
    {
        Armed(w, 20); w.Speak(Lines06.Noise); Vector3 On(float x, float z) => w.Level.On(x, z);
        w.Say("knock", On(12, 44), default, 1, "left", "far"); var gate = On(23, 34); w.Aim("Something moves at the planes", gate, way: On(12, 8)); yield return w.Near(gate, 14);
        // First against the light, for as long as the gust takes to breathe in. It stands where he looks, and it is gone before he is there.
        var it = (OldOne)w.Bring(new OldOne("left", Ahead(w, 15), (float)w.Hero.Yaw + MathF.PI).Act("listen")); w.Say("piping", it.Head, default, .8f, it.Id); int since = 0; yield return () => ++since > 200 || w.Hero.Flat(it.Feet) < 13; Gale.Strike(w, it.Feet, .2f, 3.2f); yield return w.After(1.2f); it.Put(On(-1, 77), 0);
        // A tin rolls out from under the tail of the other one.
        var second = On(17, 58.5f); w.Aim("Follow it between the planes", second, way: [On(29.6f, 40), On(30, 53)]); yield return w.Near(second, 5); w.Say("knock", On(5, 61), default, .8f, "left", "rings"); it.Put(Ahead(w, 10), (float)w.Hero.Yaw + 1.2f); it.Act("listen"); w.Say("piping", it.Head, default, .7f, it.Id); since = 0; yield return () => ++since > 130 || w.Hero.Flat(it.Feet) < 9; Gale.Strike(w, it.Feet, .1f, 2.6f); yield return w.After(1); it.Put(On(8, 82), 0);
    }
    private static void Armed(World w, float seconds)
    {
        Give(w); w.Arms.Give(Weapon.Revolver, 24); w.Arms.Give(Weapon.Rifle, 10); w.Blow(w.Coming with { Drift = .9f, Snow = .5f, Wind = new(14, 5), Gusts = .9f }, seconds); w.Play("dread", .7f); var ropes = w.Find<Person>("ropes"); ropes?.Act(null); ropes?.Follow(() => w.Hero.Feet, 4);
    }
    private static IEnumerable<Func<bool>> Held(World w)
    {
        // Whoever falls here begins here again, with what he had in his hands.
        Vector3 On(float x, float z) => w.Level.On(x, z); if (w.Find<OldOne>("left") is not { } it) { Armed(w, 0); it = (OldOne)w.Bring(new OldOne("left", On(8, 82), 0)); if (w.Find<Person>("ropes") is { } friend) friend.Put(On(19.5f, 61), 0); } int since;
        // Then it stands there, closer than it could have come. It holds something out.
        yield return w.After(1.6f); var ahead = Exact.Direction(w.Hero.Yaw, 0); var here = On(w.Hero.Feet.X + ahead.X * 6.2f, w.Hero.Feet.Z + ahead.Z * 6.2f); if (!w.Level.Sees(w.Hero.Eye, here + new Vector3(0, 1.6f, 0))) here = On(w.Hero.Feet.X - ahead.X * 6.2f, w.Hero.Feet.Z - ahead.Z * 6.2f); it.Put(here, (float)w.Hero.Yaw + MathF.PI); it.Act("lamp"); it.Face(() => w.Hero.Feet); w.Say("piping", it.Head, default, .4f, it.Id);
        // Shoot, stand still, or go there and take it.
        var traces = Traces.Of(w); var toward = w.Hero.Feet - here; toward.Y = 0; var tin = here + Exact.Scale(toward, .86f / MathF.Max(.1f, Exact.Length(toward))) + new Vector3(0, 1.22f, 0); it.Target = tin; traces.Offered = tin; bool took = false; w.Level.Add(new("offer", tin, "Take what it holds out", x => { took = true; traces.Offered = null; x.Know("graves.took"); x.Say("take", tin, default, .6f, "hero", "tin"); }) { Hold = .9f, Reach = 2.1f, Grip = "take" });
        w.Aim("It holds something out", handle: "offer"); w.Speak(Lines06.Offers); float life = it.Life; int shots = w.Arms.Tally.Fired; since = 0; yield return () => it.Life < life || w.Arms.Tally.Fired != shots || took || ++since > 60 * 14; bool waited = took || since > 60 * 14; if (took) yield return w.After(1.1f); traces.Offered = null; it.Target = null; w.Level.Handles.RemoveAll(h => h.Id == "offer"); w.Rest(); if (waited) { w.Know("graves.waited"); w.Say("shot", w.Hero.Eye - ahead * 4, it.Head - w.Hero.Eye, 1, "ropes", "rifle"); it.Act("recoil"); yield return w.After(.8f); }
        // Whoever fired, it does not hold anything out any more.
        it.Face(null); it.Act(null); it.Attack(6.5f); (it.Fight.Duel, it.Fight.White) = (true, true); w.Play("fight", 1); w.Aim("Live"); w.Fray.Glows.Add(On(14, 58));
        // The tin lies where it has fallen, or he still has it. What is left of it wants to go there.
        var lost = On(tin.X, tin.Z) + new Vector3(0, .05f, 0); if (!took) (traces.Fell, traces.Offered) = (true, lost); it.Fight.Wish = () => took ? w.Hero.Feet : lost; yield return () => it.Dead || it.Fight.Beaten;
        if (!it.Dead) { w.Rest(); w.Play("", 0); int lain = 0; yield return () => it.Dead || it.Fight.There && ++lain > 150; if (!it.Dead) { w.Know("graves.spared"); it.Hurt(w, new(it.Head, -Vector3.UnitY, 5, "cold", "nobody") { At = it.Head }); } }
        w.Rest(); w.Play("dread", .4f); w.Speak(waited ? Lines06.Waited : Lines06.Killed); yield return w.Hush(); var lies = it.Feet + new Vector3(0, .5f, 0); Plate(w, "left", "what had waited", lies + new Vector3(0, .5f, 0), lies, 2.4f); w.Aim("The last plate", handle: "plate-left"); yield return w.Done("plate-left"); yield return w.Walking(); w.Rest(); w.Blow(Still(w), 12);
    }
    // The wind lies down. Nobody has to freeze on the way back, however long he stands before the dead.
    private static Air Still(World w) => w.Coming with { Drift = .15f, Snow = .05f, Wind = new(4, 1), Gusts = .2f };
    // A tin stands at the head of each of the five under the sheets. Nobody has seen who brought them.
    private static void Give(World w) { var given = Traces.Of(w).Given; given.Clear(); foreach (string who in Sheeted) if (w.Find<Person>(who) is { } man) { var at = man.Feet + Exact.Scale(Exact.Direction(man.Yaw, 0), 1.3f); given.Add(w.Level.On(at.X, at.Z) + new Vector3(0, .10f, 0)); } }
    // Before his eyes, so far away, wherever nothing stands between.
    private static Vector3 Ahead(World w, float far)
    {
        foreach (float more in (float[])[0, 2, -2, -4]) foreach (float aside in (float[])[.12f, -.12f, .3f, -.3f, .55f, -.55f]) { var way = Exact.Direction(w.Hero.Yaw + aside, 0); var at = w.Level.On(w.Hero.Feet.X + way.X * (far + more), w.Hero.Feet.Z + way.Z * (far + more)); if (w.Level.Sees(w.Hero.Eye, at + new Vector3(0, .8f, 0)) && w.Level.Sees(w.Hero.Eye, at + new Vector3(0, 2.2f, 0))) return at; }
        var last = Exact.Direction(w.Hero.Yaw, 0); return w.Level.On(w.Hero.Feet.X + last.X * far, w.Hero.Feet.Z + last.Z * far);
    }
    private static IEnumerable<Func<bool>> Report(World w)
    {
        // The way back leads past the dead, and something has been there before him.
        if (Traces.Of(w).Given.Count == 0) Give(w); w.Play("grief", .5f); var tin = Traces.Of(w).Given[^1]; w.Level.Add(new("given", tin + new Vector3(0, .08f, 0), "Look at the tin", _ => { }) { Hold = .4f, Reach = 2.6f, Grip = "touch" }); w.Aim("Go back to the others", handle: "given", way: w.Hero.Feet is { Z: > 44, X: > 12 } ? [w.Level.On(29.6f, 53), w.Level.On(29.6f, 40), w.Level.On(20, 39.4f)] : w.Hero.Feet is { Z: > 44, X: > 0 } ? [w.Level.On(4, 46)] : []); yield return w.Done("given"); w.Rest(); w.Speak(Lines06.Row); yield return w.Hush(); yield return w.After(1.2f);
        // Nobody says a word on the way to the wireless, so nobody has to walk it.
        yield return w.Veil(); w.Hero.Place(w, w.Level.On(-13.4f, -5.2f), -MathF.PI / 2); w.Cut = true; w.Find<Person>("mctighe")?.Put(w.Level.On(-16.4f, -7.6f), 1.6f); w.Find<Person>("danforth")?.Put(w.Level.On(-11.2f, -3.6f), -1.4f); w.Find<Person>("ropes")?.Put(w.Level.On(-9.6f, -7.4f), -1.6f);
        var set = w.Level.On(-20, -6) + new Vector3(-1.05f, .80f, 0); w.Level.Add(new("lie", set + new Vector3(.12f, .02f, .30f), "Send: it was the wind", x => { x.Know("graves.lied"); x.Level.Handle("truth")!.Used = true; }) { Grip = "touch", Hold = 1 }); w.Level.Add(new("truth", set + new Vector3(.12f, .02f, -.42f), "Send what the plates show", x => { x.Know("graves.honest"); x.Level.Handle("lie")!.Used = true; }) { Grip = "touch", Hold = 1 });
        w.Speak(Lines06.World); w.Aim("Tell the world", handle: "lie"); yield return w.Done("lie"); w.Speak(Lines06.Told); w.Rest(); yield return w.Hush();
    }
}
