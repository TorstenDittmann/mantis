using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 10, by Deep. A smell of petrol where nobody can have been, a hidden camp in a small room, and three sledges in a round tower.</summary>
internal sealed class Petrol() : Chapter(10, "petrol", "Petrol", "Inside the city. 26 January 1931")
{
    public override Air Air => new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Cold = -16, Mist = .1f };
    public override string[] Packs => [.. DeepFinish.Packs, .. Finds.Packs, "carvings", "c01", Matter.Pack("canvas"), Matter.Pack("rope"), Matter.Pack("rust"), Knitted.Pack, "c10"];

    // The round tower is 200 feet wide and open to the sky. Its ramp winds up 60 feet to the ice.
    public static readonly Vector3 Tower = new(-26, 0, -110); public const float Round = 30.5f;
    public override Beat[] Beats { get; } = [new("smell", new(0, 0, -18), 0, Smell, "petrol.smell"), new("room", new(-20, 0, -40), -MathF.PI / 2, Room, "petrol.room"), new("tower", new(-26, 0, -72), 0, Hall, RoundTower.Bare, Crew.Found), new("keepers", Yard + new Vector3(0, .05f, 0), MathF.PI / 2, Keepers, "petrol.found")];
    public override Place[] Places() { var tower = new RoundTower(); return [_camp = new(tower), tower, new Finds(new Finds.Left(Laid.Pockets, new(-23.7f, 0, -37.7f), -.6f)), new Papers(new Papers.Left(Paper.Way, CubeCamp.Sketch, .5f)), new Bottles([.. Enumerable.Range(0, 4).Select(i => ($"bottle-{i}", CubeCamp.Can + new Vector3(.52f + .10f * i, 0, .20f - .07f * i + .06f * (i % 2)))), .. Enumerable.Range(0, 2).Select(i => ($"more-{i}", RoundTower.Shelf(-.06f + .13f * i)))])]; }
    private CubeCamp _camp = null!; private Dweller? _home; private static Petrol Me(World w) => (Petrol)w.Chapter;
    /// <summary>The dog under the cloth and one of its keepers, by the light that falls into the tower.</summary>
    public override void Rehearse(World world)
    {
        if (world.Beat.Name is not ("tower" or "keepers")) return; world.Hero.Place(world, Tower + new Vector3(0, .1f, 12), 0); var at = Tower + new Vector3(0, .5f, 8);
        world.Bring(new Dog("rehearsed", world.Level.Floor(at))); ((OldOne)world.Bring(new OldOne("rehearsed-too", world.Level.Floor(at + new Vector3(2, 0, 0))))).Act("frozen");
    }
    public override void Set(World world)
    {
        _home = null; _keepers.Clear(); _mourns = null; world.Arms.Give(Weapon.Revolver, 16); world.Arms.Give(Weapon.Axe, 0); world.Arms.Give(Weapon.Flare, 3); world.Hero.Lit = true; world.Hero.Held = "torch";
        ((Person)world.Bring(new Person("danforth", world.Level.Floor(world.Beat.Feet + new Vector3(1, .5f, 1.4f)))).Follow(() => world.Hero.Feet, 2.4f)).Lit = true;
        // The lamp still burns only if nobody was frightened away from it.
        if (world.Facts.Contains("petrol.fled")) _camp.Bright = 0;
    }
    public override void Tick(World world) { _home?.Tick(world); Keep(world); if (world.Beat.Name is not ("tower" or "keepers") && world.Find<Person>("danforth") is { } he) he.Lit = world.Hero.Lit; }

    // Danforth smells it first. The straight way is choked, and light falls out of the side passage, where nobody can have lit a lamp.
    private static IEnumerable<Func<bool>> Smell(World w)
    {
        var me = Me(w); me._home = new((OldOne)w.Bring(new OldOne("keeper-0", new(-26.6f, 0, -39.7f), 2)), me._camp); var home = me._home; w.Play("dread", .4f); w.Aim("Follow the tracks", CubeCamp.Cross); yield return w.After(1); w.Speak(Lines10.Tracks); yield return () => w.Hero.Feet.Z < -27; w.Speak(Lines10.Smell); yield return w.Hush(); w.Aim("Follow the smell", CubeCamp.Cross); yield return w.Near(CubeCamp.Cross, 3.4f);
        w.Aim(w.Hero.Lit ? "Somebody has a light. Put out yours, or go in with it" : "Somebody has a light. Go on without yours", CubeCamp.Door + new Vector3(4, 0, 0)); yield return () => home.Gone || w.Hero.Feet.X < -20.8f; w.Rest(); yield return () => home.Gone;
        w.Aim("Look into the room", CubeCamp.Middle + new Vector3(2, 0, 0)); yield return w.Near(CubeCamp.Middle + new Vector3(2, 0, 0), 2.2f);
    }
    // Who came quietly has its light, its can and more bottles.
    private static IEnumerable<Func<bool>> Room(World w)
    {
        w.Speak(Lines10.Camp); foreach (var (name, at, text) in (ReadOnlySpan<(string, Vector3, string)>)[("cans", CubeCamp.Tins + new Vector3(0, .25f, 0), "Pick up the tin"), ("fire", CubeCamp.Burnt + new Vector3(0, .2f, 0), "Look at the burnt patch")]) w.Level.Add(new(name, at, text) { Hold = .8f });
        foreach (string name in (string[])["cans", "fire", "paper-way"]) { w.Aim("Look at what lies in the room", handle: name); w.Mark(x => ((string[])["cans", "fire", "paper-way"]).Select(x.Level.Handle).OfType<Handle>().Where(h => !h.Used).Select(h => h.At)); yield return w.Done(name); } w.Rest(); yield return w.After(1); yield return w.Hush();
        int full = w.Facts.Contains("petrol.fled") ? 2 : 4; for (int i = 0; i < full; i++) { string name = $"bottle-{i}"; w.Level.Add(new(name, CubeCamp.Can + new Vector3(.5f, .35f, -.35f), "Fill a bottle with petrol", x => x.Arms.Give(Weapon.Bottle, 1)) { Hold = 1.3f, Grip = "take" }); w.Aim(i == 0 ? "Fill the bottles from the can" : $"Fill the bottles from the can. {(full - i == 1 ? "One" : full - i == 2 ? "Two" : "Three")} more", handle: name); yield return w.Done(name); }
        w.Play("wrong", .7f); w.Speak(Lines10.Tower); w.Blow(w.Coming with { Deep = .62f, SunHeight = 5 }, 6); w.Aim("Go on to the round tower", new(-26, 0, -78), way: [new(-26, 0, -42), new(-26, 0, -46)]); yield return w.Near(new(-26, 0, -78), 2);
    }
    // Where one stands beside the third sledge.
    private static Vector3 Yard => RoundTower.Stand(2) + new Vector3(1.0f, 0, .95f);
    private static IEnumerable<Func<bool>> Hall(World w)
    {
        w.Blow(w.Coming with { Deep = .15f, SunHeight = 5 }, 2.5f); w.Play("city", .4f); w.Aim("Follow the tracks", RoundTower.Bend); yield return w.Near(RoundTower.Bend, 3); w.Hero.Lit = false; if (w.Find<Person>("danforth") is { } friend) friend.Lit = false; // There is daylight here, and the battery is precious.
        // The heap of stones has hidden them until now.
        w.Speak(Lines10.Sledges); w.Aim("Look at the sledges", Yard); yield return w.Near(Yard, 1.6f); w.Level.Add(new("tarpaulin", RoundTower.Stand(2) + new Vector3(.42f, .72f, -.38f), "Lift the tarpaulin", x => x.Know(RoundTower.Bare)) { Hold = 2.5f, Grip = "pull" }); w.Aim("Look at the sledges", handle: "tarpaulin"); yield return w.Done("tarpaulin"); w.Arms.Spared = RoundTower.Stand(2) + new Vector3(0, .8f, 0); w.Play("grief", .9f); w.Speak(Lines10.Gedney, Lines10.Diary); yield return w.Hush(); w.Say("names", w.Hero.Eye, what: "gedney"); yield return () => w.Facts.Contains(Crew.Found);
    }
    // Whoever falls in this fight begins here again, beside the sledges and not at the gate.
    private static IEnumerable<Func<bool>> Keepers(World w)
    {
        w.Blow(w.Coming with { Deep = .15f, SunHeight = 5 }, 1); w.Hero.Lit = false; var friend = w.Find<Person>("danforth"); if (friend != null) friend.Lit = false; w.Arms.Spared = RoundTower.Stand(2) + new Vector3(0, .8f, 0);
        // He needs room for his own gun, and must not stand before the player's.
        friend?.Follow(() => w.Hero.Feet, 4.5f);
        // What the hands do until they are here is up to the player: fill bottles, take the dynamite, or cover him again.
        w.Level.Add(new("cover", RoundTower.Stand(2) + new Vector3(-.5f, .8f, .5f), "Cover him again", x => { x.Facts.Remove(RoundTower.Bare); x.Know("petrol.covered"); }) { Hold = 1.4f, Grip = "pull", Reach = 2.8f });
        for (int i = 0; i < 2; i++) w.Level.Add(new($"more-{i}", RoundTower.Stand(1) + new Vector3(-.15f + i * .3f, 1.05f, .5f), "Fill a bottle from the can on the sledge", x => x.Arms.Give(Weapon.Bottle, 1)) { Hold = 1.3f, Grip = "take", Reach = 2.8f });
        w.Level.Add(new("sticks", RoundTower.Stand(1) + new Vector3(.45f, .75f, -.45f), "Take four sticks of dynamite", x => x.Arms.Give(Weapon.Dynamite, 4)) { Hold = 1.3f, Grip = "take", Reach = 2.8f });
        w.Fray.Tinders.Add(new("fuel", RoundTower.Stand(0) + new Vector3(0, .4f, 0), 1.3f, 40));
        // They come over the rim with the last light behind them and glide down to the ramp, one after the other.
        var me = Me(w); w.Play("dread", .8f); w.Say("pipe", Glide(0, 0), Vector3.UnitY, 1, "keeper-0"); yield return w.After(.9f); w.Aim("Something is coming over the wall. Get ready", handle: "more-0"); for (int i = 0; i < 2; i++) { var it = (OldOne)w.Bring(new OldOne($"keeper-{i}", Glide(i, 0), 3)); it.Act("fly"); me._keepers.Add(new(it) { Air = 1 - i * 50 }); }
        yield return () => me._keepers[0].Air == Flight; w.Speak(Lines10.Ramp); w.Play("fight", .7f); yield return () => me._keepers.All(k => k.Air >= Flight);
        w.Aim("Get ready, or stop them on the ramp with fire", handle: "more-1"); yield return () => me._keepers.Any(k => !k.It.Fight.Sent || k.Hop > 0); w.Play("fight", 1); w.Aim("Fight them off"); w.MarkFoes();
        // The first one that falls changes the other. It stands over the sledge and does nothing.
        yield return () => me._keepers.Any(k => !k.Up); if (me._keepers.FirstOrDefault(k => k.Up) is { } last)
        {
            // Nobody shoots at it now but the player.
            me._mourns = last; w.Play("grief", .5f); w.Rest(); last.Life = last.It.Life; last.It.Foe = false; var way = Way(last.It.Feet.Y - Tower.Y > 1.2f ? RoundTower.From + (last.It.Feet.Y - Tower.Y) / RoundTower.High * RoundTower.Turns : 0); way[^1] = RoundTower.Stand(2) + new Vector3(.9f, 0, .85f); last.It.Go(2.4f, [.. way]); w.Aim("Let it go, or end it"); w.Mark(_ => [last.It.Head + new Vector3(0, .4f, 0)]);
            yield return () => last.It.Dead || last.It.Life < last.Life - .01f || w.Facts.Contains("petrol.spared"); me._mourns = null;
            if (!last.It.Dead && !w.Facts.Contains("petrol.spared")) { last.It.Stop(); last.It.Attack(last.It.Life); w.Play("fight", 1); w.Aim("Fight it off"); w.MarkFoes(); yield return w.Won(); }
        }
        friend?.Follow(() => w.Hero.Feet, 2.4f); w.Rest(); w.Play("grief", .6f); if (me._keepers.All(k => k.It.Dead)) w.Speak(Lines10.Down); yield return w.After(3); yield return w.Hush();
    }
    private const float Top = 6.3f; private const int Flight = 300, Leap = 105; private const float Edge = 4.9f; private static readonly Vector3 Yards = Tower + new Vector3(-10, 0, -1);
    // The way through the air: from the rim across the yard to the ramp, low over the heads of the men, and up a little before it lands.
    private static Vector3 Glide(int who, float share)
    {
        float turn = 7.9f + who * .25f, t = share * share * (3 - 2 * share); var from = Exact.SinCos(turn); var a = Tower + new Vector3(31.5f * from.Sin, 21.5f, 31.5f * from.Cos); var b = RoundTower.Ramp(Top - who * .16f); var low = Tower + new Vector3(-24 + who * 6, 11.5f, 3 - who * 7);
        return Exact.Scale(a, (1 - t) * (1 - t)) + Exact.Scale(low, 2 * t * (1 - t)) + Exact.Scale(b, t * t);
    }
    private sealed class Keeper(OldOne it) { public OldOne It { get; } = it; public float Life; public int Stood, Air, Hop, Lost; public Vector3 From, Lands; public bool Up => !It.Dead && !It.Fight.Beaten; }
    // They come down where he sees them, in the open and not behind the heap: one before him and one on his other side.
    private static Vector3 Before(World world, int who)
    {
        var hero = world.Hero; var at = hero.Feet; var mid = Tower - at; double to = Math.Atan2(mid.X, -mid.Z); if (at.Y - Tower.Y > 1.5f || Exact.Length(mid with { Y = 0 }) < 6) return Yards + new Vector3(who * 4.5f, 0, 0);
        foreach (float far in (float[])[9, 7.5f, 11]) for (int i = 0; i < 9; i++)
        {
            double turn = to + (who == 0 ? -1 : 1) * (.55 - (i + 1) / 2 * .22 * (i % 2 == 0 ? 1 : -1)); var way = Exact.Direction(turn, 0); var spot = at + new Vector3(way.X * far, .4f, way.Z * far); spot = world.Level.Floor(spot);
            if (MathF.Abs(spot.Y - Tower.Y) < .8f && world.Level.Sees(hero.Eye, spot + new Vector3(0, .7f, 0)) && world.Level.Sees(hero.Eye, spot + new Vector3(0, 2.2f, 0))) return spot;
        }
        return Yards + new Vector3(who * 4.5f, 0, 0);
    }
    private readonly List<Keeper> _keepers = []; private Keeper? _mourns;
    // Along the ramp from a turn around the middle, and over the floor to the sledges.
    private static List<Vector3> Way(float from) { var way = new List<Vector3>(); for (float a = from - .16f; a > RoundTower.From; a -= .16f) way.Add(RoundTower.Ramp(a)); if (way.Count > 0) way.Add(RoundTower.Ramp(RoundTower.From) + new Vector3(2.5f, 0, 2)); way.Add(RoundTower.Stand(2) + new Vector3(4, 0, 0)); return way; }
    private static void Down(World world, OldOne it, float from) => it.Fight.Send(world, [.. Way(from)], 4.2f);
    // Fire on the ramp holds them up until it has burnt down. Whoever mourns goes away when nobody touches it.
    private void Keep(World world)
    {
        foreach (var k in _keepers)
        {
            if (k.Air < Flight)
            {
                if (++k.Air < 1) continue; var at = Glide(k.It.Id == "keeper-0" ? 0 : 1, k.Air / (float)Flight); var way = at - k.It.Feet; k.It.Put(at, way.X * way.X + way.Z * way.Z > 1e-6f ? (float)Math.Atan2(way.X, -way.Z) : k.It.Yaw); if (k.Air < Flight) continue;
                world.Say("slam", at, Vector3.UnitY, .7f, k.It.Id, "body"); k.It.Attack(4.5f); k.It.Fight.Lair(Yards, 32).Hunts = true; Down(world, k.It, k.It.Id == "keeper-0" ? Top : Top - .16f);
            }
            // Where the ramp comes over the heads of the men they let go of it and sail down into the yard.
            if (k.Hop is > 0 and < Leap)
            {
                float t = ++k.Hop / (float)Leap; var to = k.Lands; var at = Exact.Scale(k.From, 1 - t) + Exact.Scale(to, t) + new Vector3(0, 5.5f * t * (1 - t), 0); var way = at - k.It.Feet; k.It.Put(at, (float)Math.Atan2(way.X, -way.Z)); if (k.Hop < Leap) continue;
                k.It.Put(world.Level.Floor(to), k.It.Yaw); k.It.Attack(k.It.Life); world.Say("slam", to, Vector3.UnitY, .8f, k.It.Id, "body");
            }
            if (!k.Up || k == _mourns) continue; var fight = k.It.Fight; float up = k.It.Feet.Y - Tower.Y;
            // Whoever hides from them behind the sledges is not safe there for ever: one that has lost him for ten seconds comes to where he is.
            if (up < 1.2f && k.Hop != 0 && fight.Idle && k.It.Feet - world.Hero.Feet is var off && Exact.Length(off) > 6) { if (++k.Lost > 600) { k.Lost = 0; var near = Paths.Find(world.Level, k.It.Feet, world.Hero.Feet, 2.5f, false, 6000); if (near.Length > 0) { fight.Send(world, near, 4.2f); continue; } } } else k.Lost = 0;
            if (up < 1.2f && !fight.Sent && k.Stood == 0) continue; bool burns = world.Fray.Fire(k.It.Feet, 3.4f) != null;
            if (up > 1.2f && up < Edge && k.Hop == 0 && !k.It.Fight.Works) { k.Hop = 1; k.From = k.It.Feet; k.Lands = Before(world, k.It.Id == "keeper-0" ? 0 : 1); k.It.Foe = false; k.It.Act("fly"); world.Say("piping", k.It.Head, default, 1, k.It.Id, "elder"); continue; }
            if (burns && (fight.Sent || k.Stood > 0)) { if (k.Stood++ == 0) { fight.Stance = "recoil"; fight.Wait(true); world.Say("piping", k.It.Head, default, 1, k.It.Id, "elder"); } }
            else if (k.Stood > 0) { k.Stood = 0; fight.Wait(false); Down(world, k.It, RoundTower.From + up / RoundTower.High * RoundTower.Turns); }
            // A shot or a long way makes it forget where it was going, but up there it has nothing else to do.
            else if (!fight.Sent && fight.Idle) Down(world, k.It, RoundTower.From + up / RoundTower.High * RoundTower.Turns);
        }
        if (_mourns is { It: { Dead: false, Arrived: true } it } last)
        {
            if (last.Stood++ == 0) { it.Target = RoundTower.Stand(2) + new Vector3(0, .6f, 0); it.Act("mourn"); } if (last.Stood == 200) world.Say("piping", it.Head, default, .4f, it.Id, "elder");
            // It has said what it had to say, and goes down to the others.
            if (last.Stood == 520) { world.Know("petrol.spared"); it.Target = null; it.Act(null); it.Go(1.3f, Tower + new Vector3(-6, 0, -24), Tower + new Vector3(0, 0, -31), Tower + new Vector3(0, 0, -44)); }
        }
    }
}
