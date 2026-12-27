using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 2, by Ice. Drill, blast and drive dogs through pressure ridges, until Lake finds a print in slate that is older than any foot.</summary>
internal sealed class Print() : Chapter(2, "print", "The Print", "The southern base, 86° 7' South. December 1930")
{
    public override Air Air => new() { SunHeight = 24, SunWay = 20, Wind = new(5, 1), Drift = .25f, Cold = -22 };

    private static readonly Vector3 Crack = new(30, 0, -520), Pit = new(60, 0, -900);
    private readonly Chasm _chasm = new(); private readonly Derrick _rig = new(); private readonly Slates _slates = new(); private readonly Pressure _ridges = new(); private readonly Station _base = new();

    private Beat[]? _beats;
    public override Beat[] Beats => _beats ??=
    [
        new("drill", Upland.Way(0, 4), 0, Drilling, "print.blast"),
        new("ridges", Upland.Way(12, -60), 0, Ridges, "print.ridges"),
        new("dogs", Upland.Way(30, -494), 0, Dogs, "print.dogs"),
        new("chasm", Upland.Way(36.6f, -512.6f), 0, Below, "print.up"),
        new("slab", Upland.Way(54, -876), 0, Slab, "print.found"),
    ];
    public override string[] Packs => [.. ((string[])["c01", "c02", "climb", Matter.Pack("pine"), Matter.Pack("canvas"), Matter.Pack("rope"), Matter.Pack("rust"), Matter.Pack("slate"), .. CampLook.Packs, .. Cockpit.Packs]).Distinct()];
    public override Place[] Places() => [new Rough((world, level) =>
    {
        level.Land(Upland.Height, new(20, -450), 640, 2);
    }), _chasm, _rig, _base, _ridges, _slates, new Menagerie("dog"), new Lashed(Sledge.Usual)];
    public override void Set(World world)
    {
        _gave = false; world.Bring(new Person("pabodie", world.Level.On(2, -9))); world.Bring(new Person("lake", world.Level.On(57, -896), 2)); world.Bring(new Person("atwood", world.Level.On(-6, 2))); for (int i = 0; i < 7; i++) world.Bring(new Dog($"dog-{i}", world.Level.On(12 + i % 2, -64 - i)));
    }
    /// <summary>Pabodie's pride: swing the engine on, lean on the bar, screw on rods, lay the cores into their box. Then the charge. In between, for the length of a few breaths, the open bore is heard.</summary>
    private IEnumerable<Func<bool>> Drilling(World w)
    {
        var rig = _rig; var pab = w.Find<Person>("pabodie")!; var atw = w.Find<Person>("atwood")!; pab.Put(rig.At(-1.55f, 0, 1.0f), 2.6f); atw.Put(rig.At(3.6f, 0, 4.5f), .4f); atw.Act("write");
        w.Aim("Help Pabodie start the engine", rig.Hub + new Vector3(0, .5f, .9f)); yield return w.Near(rig.Hub + new Vector3(0, 0, .9f), 1.5f); w.Be(new Crank(rig)); yield return w.Walking(); w.Play("awe", .25f);
        w.Aim("Take the bar of the drill", rig.Stand + new Vector3(0, .9f, 0)); pab.Go(1.2f, rig.At(-1.2f, .1f, .58f)); yield return w.Near(rig.Stand, 1.2f); w.Speak(Lines02.Drill); var bore = new Boring(rig); w.Be(bore); w.Aim("Drill to the rock", rig.Hub); bool sung = false, rods = false, stone = false, marks = false; int gave = 0, spoke = 0; var beside = rig.At(1.10f, 0, -.60f); var bench = rig.Bench + new Vector3(-.44f, 0, -.95f);
        yield return () => { if (bore.Sings && !sung) { sung = true; w.Speak(Lines02.Sings); } if (bore.Now == Boring.Phase.Take && !rods) { rods = true; } else if (bore.Now == Boring.Phase.Down && rods) { rods = false; } if (bore.Now == Boring.Phase.Take && rig.Next <= 1) pab.Hold(w, _ => (rig.At(-.62f, 1.42f, .18f), rig.At(-.62f, 1.02f, .18f))); Stone(); return bore.Fell || w.Role is Walk; };
        // The second rod brings up stone. There is something in it, and Atwood takes it away before one has understood what.
        void Stone()
        {
            if (bore.Now == Boring.Phase.Raise && bore.Rod == 2 && !stone) { stone = true; atw.Act(null); atw.Go(1.5f, rig.At(3.0f, 0, 1.6f), beside); w.Speak(Lines02.Core); }
            if (bore.Seen && !marks) { marks = true; spoke = w.Tick; w.Speak(Lines02.Marks); }
            if (stone && gave == 0) { bore.Wanted = (marks ? w.Talk.Now is { Who: "atwood" } && w.Talk.Since > 20 || w.Talk.Now == null && w.Tick - spoke > 120 : w.Talk.Now == null) && atw.Arrived && Exact.Length(atw.Feet - beside) < .9f; if (atw.Arrived) atw.Look(w.Hero.Eye - atw.Feet); }
            if (bore.Gave && gave == 0) { gave = w.Tick; rig.Bearer = atw; } if (rig.Bearer == null) return; atw.Hold(w, _ => { var on = Exact.Direction(atw.Yaw, 0); var side = new Vector3(-on.Z, 0, on.X); var mid = atw.Feet + on * .40f + new Vector3(0, 1.08f, 0); return (mid - side * .16f, mid + side * .16f); });
            if (w.Tick - gave == 45) atw.Go(1.0f, rig.At(3.0f, 0, 1.6f), bench); if (w.Tick - gave > 60 && atw.Arrived) { rig.Bearer = null; rig.Cores = [-1, -1, 0]; w.Say("set", bench, Vector3.UnitY, .6f, "atwood", "stone"); atw.Act("write"); }
        }
        // It fell into nothing. The engine dies, and what is left is a very low note out of the ground. Nobody speaks about it.
        w.Play("", 0); w.Rest(); int fell = w.Tick; bool Pipes() { float t = (w.Tick - fell) / 60f - 3.2f; if (t > 0 && w.Tick % 6 == 0 && !rig.Open) w.Say("pipe", rig.Hole, Vector3.UnitY, (.16f + .10f * Mantis.Core.SeededNoise.Gradient(t * .23f, 883)) * MathF.Min(1, t / 3), "bore"); return t > 0; }
        yield return Then(w.Walking(), () => Pipes()); foreach (var man in (Person[])[pab, atw]) man.Act("listen"); int quiet = w.Tick; yield return Then(() => w.Tick - quiet > 60 * 4, () => Pipes()); pab.Act(null); atw.Act(null);

        // The men draw the tower aside while the cores are laid away.
        rig.Bearer = null; rig.Cores = [1, 2, 0]; rig.Leave(); w.Aim("Lay the cores into their box", rig.Bench + new Vector3(0, .7f, .9f)); int leaves = w.Tick; pab.Go(1.2f, rig.At(-2.2f, 0, 2.2f)); void Drawn() { Pipes(); if (rig.Aside >= 1) return; float t = Math.Clamp((w.Tick - leaves) / 60f / 17, 0, 1); rig.Aside = MathF.Min(.999f, t); if (w.Tick % 40 == 0) w.Say("runners", rig.At(-13 * t, 0, -6 * t), new(-1, 0, 0), .8f, "drill", "snow"); if (w.Tick % 97 == 0) w.Say("creak", rig.At(-13 * t, 4, -6 * t), Vector3.UnitY, .8f, "drill", "wood"); if (t >= 1) rig.Arrive(); }
        var clear = w.Near(rig.Bench + new Vector3(0, 0, .95f), 1.2f); /* Whoever has jumped onto the bench cannot reach what lies at his feet. */ yield return Then(() => clear() && w.Hero.Feet.Y < rig.Bench.Y + .35f, Drawn); var cores = new Cores(rig); w.Be(cores); yield return Then(w.Walking(), Drawn); if (cores.Flaws == 0) w.Know("print.cores"); w.Aim("Take the charge to the bore", rig.At(0, .5f, .9f)); yield return Then(() => rig.Aside >= 1 && w.Hero.Flat(rig.At(0, 0, .8f)) < 1.2f, Drawn);

        // The charge, the wire, the plunger.
        w.Speak(Lines02.Charge); w.Be(new Lower(rig)); yield return Then(w.Walking(), () => Pipes()); rig.Wire.Add(rig.At(0, .04f, 0)); rig.Wire.Add(rig.At(.2f, .03f, .5f)); var box = Upland.Way(Derrick.Plunger.X, Derrick.Plunger.Y); w.Aim("Lay the wire to the plunger", box + new Vector3(0, .4f, .7f)); pab.Go(2.4f, box + new Vector3(-1.2f, 0, .4f));
        // Atwood brings the cores behind the wall of snow, and he does not hurry for anybody.
        rig.Cores = null; atw.Go(1.0f, rig.At(3.2f, 0, 1.2f), rig.At(6.5f, 0, 9), box + new Vector3(3.2f, 0, -2.4f), box + new Vector3(1.6f, 0, .8f)); yield return Then(() => w.Hero.Flat(box) < 1.5f, () => { Pipes(); rig.End = Hand(w); }); rig.End = rig.Pusher + new Vector3(.12f, -.36f, .1f);
        w.Level.Add(new("plunger", rig.Pusher, "Push the plunger") { Hold = .7f, Grip = "pull" }); w.Aim("Look whether they are all behind the wall", handle: "plunger"); yield return Then(() => w.Level.Handle("plunger") is { Used: true }, () => { Pipes(); rig.Plunge = MathF.Max(rig.Plunge, 0); });
        bool safe = atw.Feet.Z > box.Z - 1.2f; w.Speak(Lines02.Blast); int down = w.Tick; w.Aim("Keep your head down", box + new Vector3(0, .4f, .7f));
        // The eyes go to the hole by themselves. The fuse takes as long as one needs to hope that it has gone out.
        yield return () => { int t = w.Tick - down; rig.Plunge = MathF.Min(1, t / 9f); Look(rig.At(0, 2.2f, 0), t < 62 ? .10 : 0); return t > 66; }; rig.Blast(w); w.Hero.Feel.Push(new(0, -.05f, .05f), new(.05f, .02f, .03f)); w.Hero.Stumble(.9f, .8f); w.Rest(); if (!safe) { w.Know("print.careless"); w.Facts.Remove("print.cores"); atw.Act("hurt"); }

        // Blocks come down for a while. Then the hole takes up its note again, deeper than before.
        int blown = w.Tick; yield return () => { float t = (w.Tick - blown) / 60f; if (t < .8f) Look(rig.At(0, 5 + 14 * t, 0), .05); if (t is > 1.1f and < 4 && w.Tick % 13 == 0) w.Say("thud", rig.At(6 * MathF.Sin(w.Tick), 0, 6 * MathF.Cos(w.Tick)), Vector3.UnitY, .7f, "ice"); if (t > 6 && w.Tick % 6 == 0) w.Say("pipe", rig.Hole, Vector3.UnitY, .05f * MathF.Min(1, (t - 6) / 3), "bore"); if (!safe && t is > 5 and < 5.03f) atw.Act(null); return t > 10; };
        void Look(Vector3 at, double quick) { var hero = w.Hero; var way = at - hero.Eye; double yaw = Math.Atan2(way.X, -way.Z) - hero.Yaw, pitch = Math.Atan2(way.Y, Math.Sqrt(way.X * way.X + way.Z * way.Z)); yaw -= Math.Round(yaw / Math.Tau) * Math.Tau; hero.Yaw += yaw * quick; hero.Pitch += (pitch - hero.Pitch) * quick; }
    }
    private static Vector3 Hand(World w) { var hero = w.Hero; return hero.Eye + Exact.Direction(hero.Yaw, 0) * .25f + new Vector3(0, -.75f, 0); }
    // Something that goes on while a condition is waited for.
    private static Func<bool> Then(Func<bool> done, Action always) => () => { always(); return done(); };
    /// <summary>Through the pressure ridges. The way forks three times, and the wind knows it. In the middle the ice moves. At the last fork the dogs hear something out of a hole and will not go on.</summary>
    private IEnumerable<Func<bool>> Ridges(World w)
    {
        yield return w.Veil(); var crack = w.Level.On(Crack.X, Crack.Z + 26); var ice = _ridges; bool told = false, sees = false; int balks = -1; var sledge = new Sledge(crack, 7) { Soft = Lanes.Soft, Course = at => Course(at) }; w.Be(sledge); w.Aim("Take the dogs to Lake, through the ridges", crack); ice.Team = sledge.Team;
        yield return Then(() =>
        {
            var at = sledge.Team.At; ice.Blow(w, at); if (!told && at.Z < Lanes.South_ + 14) { told = true; w.Speak(Lines02.Wind); }
            if (ice.Began < 0 && sledge.Team.Lead.Z < -281 && sledge.Team.Lead.X > 20 && sledge.Team.Lead.Z > -300) { ice.Move(w); w.Speak(Lines02.Heave); w.Play("danger", .8f); } else if (ice.Began > 0 && w.Tick - ice.Began == 60 * 14) w.Play("", 0);
            // The hole lies low in the wall, where the way forks for the last time. No wind goes into it, and none comes out.
            if (balks < 0 && sledge.Team.Lead.Z < -357) { balks = w.Tick; sledge.Team.Stop(210); } if (balks > 0) { int since = w.Tick - balks; if (since < 420 && since % 6 == 0) w.Say("pipe", Upland.Way(Mouth.X, Mouth.Y) + new Vector3(0, .4f, 0), Vector3.UnitY, .15f * MathF.Min(1, since / 90f) * MathF.Min(1, (420 - since) / 120f), "ridge"); }
            return w.Role is Walk || w.Hero.Flat(crack) < 9 && sledge.Team.At.Z < crack.Z + 9;
        }, () => { }); yield return w.Walking();

        // The one who plays by himself follows the wind, and goes around when the ice has closed the way.
        Vector3 Course(Vector3 at)
        {
            bool shut = ice.Began >= 0 && w.Tick - ice.Began > 60 * 2 && !(at.X > 20 && at.Z < -313); Vector2[] way = shut || sees ? [.. Lanes.All[0].Points, .. Lanes.All[1].Points, .. Lanes.All[3].Points.Take(3), .. Lanes.All[4].Points, .. Lanes.All[5].Points.Skip(3), .. Lanes.All[6].Points, .. Lanes.All[8].Points] : [.. Lanes.All[0].Points, .. Lanes.All[1].Points, .. Lanes.All[3].Points, .. Lanes.All[6].Points, .. Lanes.All[8].Points]; if (shut) sees = true;
            float best = 1e9f; int on = 1; float share = 0; for (int i = 1; i < way.Length; i++) { var d = way[i] - way[i - 1]; float ll = d.X * d.X + d.Y * d.Y; if (ll < .01f) continue; float t = Math.Clamp(((at.X - way[i - 1].X) * d.X + (at.Z - way[i - 1].Y) * d.Y) / ll, 0, 1); var p = way[i - 1] + d * t; float far = (p.X - at.X) * (p.X - at.X) + (p.Y - at.Z) * (p.Y - at.Z); if (far < best) (best, on, share) = (far, i, t); }
            float go = 8; var here = way[on - 1] + (way[on] - way[on - 1]) * share; while (go > 0) { var d = way[on] - here; float l = MathF.Sqrt(d.X * d.X + d.Y * d.Y); if (l > go) { here += d * (go / l); break; } go -= l; here = way[on]; if (on == way.Length - 1) break; on++; } return new(here.X, 0, here.Y);
        }
    }
    /// <summary>A gap under a slab, at the last fork.</summary>
    private static readonly Vector2 Mouth = new(6, -372);
    /// <summary>Over the bridge of snow that looks like firm ground. Pabodie went ahead with a pole, and he does not like what he hears.</summary>
    private IEnumerable<Func<bool>> Dogs(World w)
    {
        yield return w.Veil(); var dogs = w.Beings.OfType<Dog>().Take(7).ToArray(); var over = w.Level.On(30, -540); if (w.Find<Person>("pabodie") is { } man) man.Put(w.Level.On(26.6f, -513.6f), .9f);
        var sledge = new Sledge(over, 6) { From = (Upland.Way(30, -491), 0) }; w.Be(sledge); w.Aim("Cross the bridge of snow", over); yield return () => sledge.Team.At.Z < -503; w.Play("", 0);
        yield return () => sledge.Team.At.Z < Chasm.Lip(30).Z + 5.1f; _chasm.Break(w); w.Play("danger", .9f); var hold = new Belay(sledge.Team, dogs); w.Be(hold); w.Speak(Lines02.Crevasse); w.Aim("Hold them!", Chasm.Lip(30)); if (w.Find<Person>("pabodie") is { } helps) { helps.Go(3.4f, w.Level.On(28.3f, -515.1f)); }
        yield return () => hold.Bites; w.Aim("Get them up, one after the other", Chasm.Lip(30)); yield return w.Walking(); w.Play("awe", .2f);
    }
    // ---- In the crack

    private static readonly string[] Kennel = ["dog-0", "dog-2", "dog-1", "dog-3", "dog-4", "dog-5", "dog-6"];
    /// <summary>Two dogs lie on what is left of an older bridge. There is one rope, the snow is thin, and the crack has not finished opening.</summary>
    private IEnumerable<Func<bool>> Below(World w)
    {
        _chasm.Open(); foreach (string id in (string[])["dog-0", "dog-2"]) w.Facts.Remove($"print.lost.{id}"); var near = w.Find<Dog>("dog-2")!; var far = w.Find<Dog>("dog-0")!; near.Put(Chasm.OnShelf(36.8f, -1.2f), 2.6f); far.Put(Chasm.OnShelf(44.6f, 0), 1.6f); foreach (var dog in (Dog[])[near, far]) { dog.Act("fear"); dog.Watch = dog.Feet + new Vector3(5, -14, -2); }
        int n = 0; for (int i = 2; i < 7; i++) if (w.Find<Dog>(Kennel[i]) is { } dog) { if (w.Facts.Contains($"print.lost.{Kennel[i]}")) { w.Beings.Remove(dog); continue; } if (dog.Feet.Y < Upland.High - 1 || dog.Feet.Z < Chasm.Lip(30).Z) dog.Put(Upland.Way(28.8f + n++ * .9f, -510.5f + n % 2), 0); dog.Watch = Chasm.OnShelf(39, 0); }
        var knot = Chasm.Knot; var foot = Chasm.Foot; if (w.Find<Person>("pabodie") is { } man) { man.Put(Upland.Way(Chasm.RopeX - .5f, knot.Z + 2.1f), 0); man.Act("haul"); } (_chasm.Line, _chasm.Swings, _chasm.Over) = (foot + new Vector3(0, .4f, 0), true, Chasm.RopeX);
        w.Speak(Lines02.Low); w.Level.Add(new("rope", knot + new Vector3(0, .25f, .35f), "Go down on the rope") { Hold = .4f, Grip = "take", Reach = 2.8f }); w.Aim("Two of them are still alive down there", handle: "rope");
        // Whoever falls over the edge and lives is down there too.
        bool fell = false; yield return () => w.Done("rope")() || (fell = w.Hero.Grounded && w.Hero.Feet.Y < Upland.High - 7);
        _chasm.Line = null; if (!fell) { w.Hero.Feet = Upland.Way(Chasm.RopeX, knot.Z + .3f); w.Be(new Descend(knot, foot, new(0, 0, -1))); } w.Play("", 0); w.Rest(); yield return () => w.Hero.Feet.Y < Upland.High - 7; w.Speak(Lines02.Rope); yield return w.Walking(); w.Be(new Careful()); _chasm.Line = foot + new Vector3(0, .5f, 0);

        // The near one first. While he rises, the other has to be fetched.
        int up = -1; Dog? on = null; float share = 0; var harness = new Handle("near", near.Feet + new Vector3(0, .6f, 0), "Buckle the rope to his harness") { Hold = 1.5f, Grip = "take" }; w.Level.Add(harness); w.Aim("Get the rope on the near one", handle: "near"); yield return Then(w.Done("near"), Deep);
        Hoist(near); w.Level.Add(new("collar", far.Feet + new Vector3(0, .55f, 0), "Take him by the collar") { Hold = 1.1f, Grip = "take", Reach = 1.9f }); w.Speak(Lines02.Thin); w.Aim("Crawl out to the other one", handle: "collar"); float load = 0; int creaks = 0, back = 0; bool follows = false, both = false, self = false;
        yield return Then(() =>
        {
            Lift(); var feet = w.Hero.Feet;
            // Thin snow carries somebody who lies on it, for a while. Whoever stands goes through.
            if (feet.X > Chasm.Tongue + .1f && feet.Y > Upland.High - Chasm.Shelf - .5f) { load += World.Dt * (w.Hero.Crouched ? .055f : .62f); if (load > .3f * (creaks + 1)) { creaks++; w.Say("crack", feet, Vector3.UnitY, .7f + .2f * creaks, "tongue", "ice"); _chasm.Spill(w, feet - new Vector3(0, .4f, 0)); } if (load > 1) { load = -9; Fell(Math.Clamp((int)((feet.X - Chasm.Tongue) / ((Chasm.End - Chasm.Tongue) / 3)), 0, 2)); } }
            if (!follows && w.Level.Handle("collar") is { Used: true }) { follows = true; far.Watch = null; far.Act(null); far.Follow(() => w.Hero.Feet, 1.0f, 2.2f); w.Aim("Bring him to the rope", foot); }
            // The rope is down again, and in the same moment the crack moves.
            if (on == null && back == 0) { back = w.Tick; _chasm.Want = .45f; w.Say("crack", _chasm_, Vector3.UnitY, 1.8f, "wall", "ice"); w.Play("danger", .7f); if (!self) w.Level.Add(new("self", foot + new Vector3(0, 1.45f, .1f), "Tie the rope around yourself") { Hold = 1.2f, Grip = "take" }); }
            if (back > 0) { float t = (w.Tick - back) / 60f; if (t > 9) Fell(2); if (t > 14) Fell(1); if (t > 19) Fell(0); if (t > 34 && !_chasm.Given) { _chasm.Want = 1.5f; _chasm.Give(w); } if (follows && !both && w.Level.Handle("far") == null && Exact.Length(far.Feet - foot) < 2.4f) { w.Level.Add(new("far", foot + new Vector3(-.4f, .6f, -.5f), "Buckle the rope to his harness") { Hold = 1.5f, Grip = "take" }); w.Aim("One rope. Him or you", handle: "far"); } }
            both = w.Level.Handle("far") is { Used: true }; self = w.Level.Handle("self") is { Used: true }; if (!w.Beings.Contains(far) && back > 0 && !self && !_gave) { _gave = true; w.Speak(Lines02.Gone); w.Aim("Tie the rope around yourself", handle: "self"); } return both || self;
        }, Deep);

        if (both)
        {
            // He goes up, and there is no rope any more for the one who stays.
            far.Stop(); Hoist(far); w.Know("print.both"); _chasm.Want = 1.5f; w.Say("crack", _chasm_, Vector3.UnitY, 2, "wall", "ice"); w.Speak(Lines02.Run2); w.Play("danger", 1); var wall = _chasm.Climb(w.Level); w.Aim("Out! Climb where the ice is blue", handle: "chasm"); int left = w.Tick; yield return Then(() => { Lift(); if (w.Tick - left > 60 * 15) _chasm.Give(w); if (w.Role is Climb && w.Hero.Eye.Y > Upland.High - 5) _chasm.Shed(w); if (w.Role is Climb && (w.Tick - left) % 190 == 0) _chasm.Spill(w, wall.Point(1.4f * MathF.Sign(w.Tick % 3 - .5f), wall.Tall - 1)); return w.Role is Climb && w.Tick - left > 240 || w.Hero.Feet.Y > Upland.High - 1.5f; }, Deep); _chasm.Give(w); yield return Then(() => { Lift(); if (w.Hero.Eye.Y > Upland.High - 5) _chasm.Shed(w); return w.Role is Walk && w.Hero.Feet.Y > Upland.High - 1.5f; }, Deep);
        }
        else { _chasm.Line = null; bool left = w.Beings.Contains(far); w.Be(new Drawn(foot, knot, Upland.Way(Chasm.RopeX, knot.Z + 1.4f))); w.Rest(); if (left) { far.Stop(); far.Act("howl"); far.Watch = null; } int since = w.Tick; yield return Then(() => { if (w.Tick - since > 60 * 5) _chasm.Give(w); if (_chasm.Given && w.Beings.Contains(far)) { far.Act("hang"); far.Put(far.Feet - new Vector3(0, .05f + (w.Tick - since - 300) * .0027f, 0), far.Yaw); if (far.Feet.Y < Upland.High - 40) w.Beings.Remove(far); } return w.Role is Walk; }, Deep); w.Know("print.lost.dog-0"); }
        if (w.Find<Person>("pabodie") is { } stands) stands.Act(null); bool all = !Kennel.Any(id => w.Facts.Contains($"print.lost.{id}")); if (all) w.Know("print.saved"); w.Play("awe", .2f); w.Rest(); yield return w.After(1.5f); w.Speak(Lines02.Lost); yield return w.Hush();
        yield return w.Veil(); var pit = w.Level.On(Pit.X - 6, Pit.Z + 24); w.Be(new Sledge(pit, 7) { From = (Upland.Way(60, -712), 0) }); w.Aim("Drive on to Lake", pit); yield return w.Walking();

        void Hoist(Dog dog) { on = dog; share = 0; up = w.Tick; dog.Stop(); _chasm.Line = null; w.Say("rope", foot, Vector3.UnitY, 1, "hero", "creak"); }
        void Lift()
        {
            if (on is not { } dog) return; float t = (w.Tick - up) / 60f, rise = MathF.Min(1, t / 8.5f); var from = foot + new Vector3(0, 0, -.2f); float y = Exact.Lerp(from, knot, rise).Y - .55f; if (rise < 1) { if (dog.Doing != "hang") { dog.Watch = null; dog.Act("hang"); } share = MathF.Min(1, share + .04f); dog.Put(Exact.Lerp(dog.Feet, new(knot.X + .12f * SeededNoise_(t), MathF.Max(from.Y, y), from.Z), .12f), dog.Yaw + .004f); _chasm.Swings = false; _chasm.Line = dog.Feet + Exact.Direction(dog.Yaw, 0) * .18f + new Vector3(0, .82f, 0); if (w.Tick % 76 == 0) w.Say("rope", dog.Head, Vector3.UnitY, .7f, dog.Id, "creak"); return; }
            if (dog.Doing == "hang") { dog.Put(Upland.Way(knot.X + .8f, knot.Z + 1), 3.1f); dog.Act(null); dog.Go(3, Upland.Way(33.5f, -510)); w.Say("bark", dog.Head, Vector3.UnitY, .7f, dog.Id); } float down = Math.Clamp((t - 9.5f) / 3.5f, 0, 1); // The second time they let it down beside the wall that one can climb. It does not reach the shelf.
            _chasm.Swings = true; if (dog == far) _chasm.Over = Chasm.WallX + 1.25f; var over = dog == far ? new Vector3(_chasm.Over, knot.Y, knot.Z) : knot; _chasm.Line = Exact.Lerp(over - new Vector3(0, .6f, 0), (dog == far ? new Vector3(over.X, foot.Y + 3.6f, foot.Z) : foot) + new Vector3(0, .5f, 0), down); if (down >= 1) on = null;
        }
        void Fell(int part)
        {
            if (!_chasm.Thin(w, part)) return; float edge = Chasm.Tongue + part * (Chasm.End - Chasm.Tongue) / 3; if (far.Feet.X > edge - .2f && w.Beings.Contains(far) && far.Doing != "hang") { w.Say("yelp", far.Feet, -Vector3.UnitY, 1.4f, "dog-0"); w.Beings.Remove(far); w.Know("print.lost.dog-0"); w.Level.Handle("collar")!.Used = true; follows = true; }
        }
        Func<bool> Then(Func<bool> until, Action also) => () => { also(); return until(); };
        // Down there something blows over the crack as over the neck of a bottle. Nobody speaks about it.
        void Deep() { if (w.Hero.Feet.Y < Upland.High - 4 && w.Tick % 6 == 0) w.Say("pipe", new(52, Upland.High - 45, Upland.Bridge.Y), Vector3.UnitY, .06f + .10f * SeededNoise_(w.Tick * .004f), "chasm"); if (w.Hero.Feet.Y < Upland.High - 26) w.Lose("fell"); }
        static float SeededNoise_(float t) => Mantis.Core.SeededNoise.Gradient(t, 882);
    }
    private bool _gave; private static readonly Vector3 _chasm_ = new(36, Upland.High - 8, Upland.Bridge.Y - 3);
    /// <summary>The quiet end. Lake has not said a word since noon. Three pieces of slate lie on a tray, and what is in them only shows when the light goes flat over it.</summary>
    private IEnumerable<Func<bool>> Slab(World w)
    {
        _slates.Lay(w, w.Level); var at = _slates.At - new Vector3(0, Slates.High, 0); var lake = w.Find<Person>("lake")!; var atwood = w.Find<Person>("atwood")!; lake.Put(at + new Vector3(-1.02f, 0, -.16f), 1.62f); lake.Act("kneel"); void Rests() => lake.Hold(w, _ => (_slates.On(new(-.50f, -.26f), .03f), _slates.On(new(-.50f, -.05f), .03f))); atwood.Put(at + new Vector3(-3.6f, 0, 6.4f), .5f); if (w.Find<Person>("pabodie") is { } pab) { pab.Put(at + new Vector3(-6.5f, 0, 14), .4f); pab.Go(1.3f, at + new Vector3(-1.9f, 0, 3.2f)); }
        w.Play("", 0); w.Aim("Find Lake at his boring", at + new Vector3(0, .8f, .8f)); yield return Then(() => w.Hero.Flat(at) < 17, Rests); w.Speak(Lines02.Lake); yield return Then(w.Near(at + new Vector3(0, 0, .85f), 1.2f), Rests);
        var work = new Imprint(_slates); w.Be(work); w.Aim("Wipe the slate clean"); yield return Then(() => work.Now >= Imprint.Step.Fit, Rests); w.Speak(Lines02.Fits); w.Aim("Put the third piece to the others");
        yield return () => work.Now >= Imprint.Step.Light; w.Speak(Lines02.Ripple); w.Aim("Tilt it against the light"); yield return () => work.Now >= Imprint.Step.Hand; w.Play("wrong", .5f); w.Speak(Lines02.Print, Lines02.InStep); w.Aim("Lay your hand into it");
        yield return w.Walking(); lake.Act(null); lake.Put(at + new Vector3(-1.02f, 0, -.16f), 1.9f); atwood.Go(1.1f, at + new Vector3(1.2f, 0, 1.5f)); w.Aim(""); w.Speak(Lines02.West, Lines02.Doubt); w.Rest(); yield return w.Hush();
    }
}
