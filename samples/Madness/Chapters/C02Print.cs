using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 2, by Ice. Drill, blast and drive dogs through pressure ridges, until Lake finds a print in slate that is older than any foot.</summary>
internal sealed class Print() : Chapter(2, "print", "The Print", "The southern base, 86° 7' South. December 1930")
{
    public override Air Air => new() { SunHeight = 24, SunWay = 20, Wind = new(5, 1), Drift = .25f, Cold = -22 };

    private static readonly Vector3 Drill = new(0, 0, -14), Plunger = new(9, 0, 10), Crack = new(30, 0, -520), Pit = new(60, 0, -900);
    private readonly Chasm _chasm = new();

    private Beat[]? _beats;
    public override Beat[] Beats => _beats ??=
    [
        new("drill", Upland.Way(0, 4), 0, Drilling, "print.blast"),
        new("ridges", Upland.Way(12, -60), 0, Ridges, "print.ridges"),
        new("dogs", Upland.Way(30, -494), 0, Dogs, "print.dogs"),
        new("chasm", Upland.Way(36.6f, -512.6f), 0, Below, "print.up"),
        new("slab", Upland.Way(54, -876), 0, Slab, "print.found"),
    ];
    public override string[] Packs => ["c01", "c02", Matter.Pack("pine"), Matter.Pack("canvas"), Matter.Pack("rope"), Matter.Pack("rust"), Matter.Pack("glacier")];
    public override Place[] Places() => [new Rough((world, level) =>
    {
        level.Land(Upland.Height, new(20, -450), 640, 2); foreach (var (x, z) in (ReadOnlySpan<(float, float)>)[(-3, -18), (4, -17), (0, -21), (55, -905), (63, -908), (58, -912)]) { var at = level.On(x, z); level.Stub(at - new Vector3(2, 1, 1.5f), at + new Vector3(2, 1.4f, 1.5f), Stuff.Rock, x); }
        level.Stub(level.On(9, 10) - new Vector3(.2f, .5f, .2f), level.On(9, 10) + new Vector3(.2f, .5f, .2f), Stuff.Wood); level.Stub(level.On(-12, 6) - new Vector3(3, .5f, 2), level.On(-12, 6) + new Vector3(3, 2.4f, 2), Stuff.Cloth);
    }), _chasm, new Menagerie("dog")];
    public override void Set(World world)
    {
        _gave = false; world.Bring(new Person("pabodie", world.Level.On(2, -9))); world.Bring(new Person("lake", world.Level.On(57, -896), 2)); world.Bring(new Person("atwood", world.Level.On(-6, 2))); for (int i = 0; i < 7; i++) world.Bring(new Dog($"dog-{i}", world.Level.On(12 + i % 2, -64 - i)));
    }
    private static IEnumerable<Func<bool>> Drilling(World w)
    {
        var drill = w.Level.Floor(Drill with { Y = Upland.High + 4 }); w.Aim("Help Pabodie with the drill", drill); yield return w.Near(drill, 2.4f); w.Speak(Lines02.Drill); w.Be(new Job("Drill", drill, 12, "drill")); yield return w.Walking();
        w.Level.Add(new("charge", drill + new Vector3(0, .3f, 0), "Lower the dynamite") { Hold = 1.5f, Grip = "take" }); w.Aim("Lower the dynamite into the hole", handle: "charge"); yield return w.Done("charge");
        w.Level.Add(new("plunger", w.Level.Floor(Plunger with { Y = Upland.High + 4 }), "Push the plunger") { Hold = .4f, Grip = "pull" }); w.Aim("Get back to the plunger", handle: "plunger"); yield return w.Done("plunger"); w.Say("blast", drill, Vector3.UnitY, 3); w.Speak(Lines02.Blast); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Ridges(World w) { var crack = w.Level.On(Crack.X, Crack.Z); w.Be(new Sledge(crack, 7)); w.Aim("Take the dogs to Lake, through the ridges", crack); yield return w.Walking(); }
    /// <summary>Over the bridge of snow that looks like firm ground. Pabodie went ahead with a pole, and he does not like what he hears.</summary>
    private IEnumerable<Func<bool>> Dogs(World w)
    {
        var dogs = w.Beings.OfType<Dog>().Take(7).ToArray(); var over = w.Level.On(30, -540); if (w.Find<Person>("pabodie") is { } man) man.Put(w.Level.On(26.6f, -513.6f), .9f);
        var sledge = new Sledge(over, 6) { From = (Upland.Way(30, -491), 0) }; w.Be(sledge); w.Aim("Cross the bridge of snow", over); yield return () => sledge.Team.At.Z < -503; w.Speak(Lines02.Bridge); w.Play("", 0);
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
        var knot = Chasm.Knot; var foot = Chasm.Foot; if (w.Find<Person>("pabodie") is { } man) { man.Put(Upland.Way(Chasm.RopeX - .5f, knot.Z + 2.1f), 0); man.Act("haul"); } _chasm.Line = foot + new Vector3(0, .4f, 0);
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
            far.Stop(); Hoist(far); w.Know("print.both"); _chasm.Want = 1.5f; w.Say("crack", _chasm_, Vector3.UnitY, 2, "wall", "ice"); w.Speak(Lines02.Run2); w.Play("danger", 1); var wall = _chasm.Climb(w.Level); w.Aim("Out! Climb where the ice is blue", handle: "chasm"); int left = w.Tick; yield return Then(() => { Lift(); if (w.Tick - left > 60 * 15) _chasm.Give(w); if (w.Role is Climb && (w.Tick - left) % 190 == 0) _chasm.Spill(w, wall.Point(1.4f * MathF.Sign(w.Tick % 3 - .5f), wall.Tall - 1)); return w.Role is Climb && w.Tick - left > 240 || w.Hero.Feet.Y > Upland.High - 1.5f; }, Deep); _chasm.Give(w); yield return Then(() => { Lift(); return w.Role is Walk && w.Hero.Feet.Y > Upland.High - 1.5f; }, Deep);
        }
        else { _chasm.Line = null; bool left = w.Beings.Contains(far); w.Be(new Drawn(foot, knot, Upland.Way(Chasm.RopeX, knot.Z + 1.4f))); w.Rest(); if (left) { far.Stop(); far.Act("howl"); far.Watch = null; } int since = w.Tick; yield return Then(() => { if (w.Tick - since > 60 * 5) _chasm.Give(w); if (_chasm.Given && w.Beings.Contains(far)) { far.Act("hang"); far.Put(far.Feet - new Vector3(0, .05f + (w.Tick - since - 300) * .0027f, 0), far.Yaw); if (far.Feet.Y < Upland.High - 40) w.Beings.Remove(far); } return w.Role is Walk; }, Deep); w.Know("print.lost.dog-0"); }
        if (w.Find<Person>("pabodie") is { } stands) stands.Act(null); bool all = !Kennel.Any(id => w.Facts.Contains($"print.lost.{id}")); if (all) w.Know("print.saved"); w.Play("awe", .2f); w.Rest(); yield return w.After(1.5f); w.Speak(Lines02.Lost); yield return w.Hush();
        var pit = w.Level.On(Pit.X - 6, Pit.Z + 24); w.Be(new Sledge(pit, 7) { From = (Upland.Way(60, -545), 0) }); w.Aim("Drive on to Lake", pit); yield return w.Walking();

        void Hoist(Dog dog) { on = dog; share = 0; up = w.Tick; dog.Stop(); _chasm.Line = null; w.Say("rope", foot, Vector3.UnitY, 1, "hero", "creak"); }
        void Lift()
        {
            if (on is not { } dog) return; float t = (w.Tick - up) / 60f, rise = MathF.Min(1, t / 8.5f); var from = foot + new Vector3(0, 0, -.2f); float y = Exact.Lerp(from, knot, rise).Y - .55f; if (rise < 1) { if (dog.Doing != "hang") { dog.Watch = null; dog.Act("hang"); } share = MathF.Min(1, share + .04f); dog.Put(Exact.Lerp(dog.Feet, new(knot.X + .12f * SeededNoise_(t), MathF.Max(from.Y, y), from.Z), .12f), dog.Yaw + .004f); _chasm.Line = dog.Feet + Exact.Direction(dog.Yaw, 0) * .18f + new Vector3(0, .82f, 0); if (w.Tick % 76 == 0) w.Say("rope", dog.Head, Vector3.UnitY, .7f, dog.Id, "creak"); return; }
            if (dog.Doing == "hang") { dog.Put(Upland.Way(knot.X + .8f, knot.Z + 1), 3.1f); dog.Act(null); dog.Go(3, Upland.Way(33.5f, -510)); w.Say("bark", dog.Head, Vector3.UnitY, .7f, dog.Id); } float down = Math.Clamp((t - 9.5f) / 3.5f, 0, 1); _chasm.Line = Exact.Lerp(knot - new Vector3(0, .6f, 0), foot + new Vector3(0, .5f, 0), down); if (down >= 1) on = null;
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
    private static IEnumerable<Func<bool>> Slab(World w)
    {
        var slab = w.Level.On(Pit.X - 3, Pit.Z) + new Vector3(0, .7f, 0); w.Level.Stub(slab - new Vector3(.5f, .7f, .3f), slab + new Vector3(.5f, 0, .3f), Stuff.Rock); w.Level.Add(new("slab", slab, "Brush the slate clean") { Hold = 3, Grip = "wipe" }); w.Aim("Find Lake at his boring", handle: "slab"); yield return w.Done("slab");
        w.Play("wrong", .5f); w.Speak(Lines02.Print, Lines02.West, Lines02.Doubt); w.Rest(); yield return w.Hush();
    }
}
