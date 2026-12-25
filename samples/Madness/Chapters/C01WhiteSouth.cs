using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Chapter 1, by Ice. The landing on Ross Island: boats between floes, orcas that hunt them, loads on ice that drifts away, and the dogs up the ice barrier.</summary>
internal sealed class WhiteSouth() : Chapter(1, "south", "The White South", "Ross Island, Antarctica. 9 November 1930")
{
    public override Air Air => new() { SunHeight = 7, SunWay = 112, Wind = new(3, 2), Cold = -9, Cloud = 1, Snow = .10f, Lid = .9f, Dark = .30f, Mist = .15f };

    private static readonly Vector3 Sled = new(6, 0, -62), Top = new(0, South.Top, -432), Mast = new(6, South.Top, -452);
    private readonly Sea _sea = new(); private readonly Calving _calving = new(); private Cargo _cargo = null!; private Collapse _fall = null!; private readonly Aerial _mast = new(Mast); private Whaleboat? _boat, _other; private Row? _row;
    private Beat[]? _beats;
    public override Beat[] Beats => _beats ??=
    [
        new("deck", new(11, 3.2f, 260), 0, Deck, "south.boat"),
        new("floes", South.Launch, 0, Floes, "south.floes"),
        new("hunt", South.At(7.6f), 0, Hunt, "south.landed"),
        new("beach", South.Landing, 0, Beach, "south.loaded"),
        new("barrier", Sled + new Vector3(0, 0, 4), 0, Barrier, "south.barrier"),
        new("camp", Top, 0, Camp, "south.done"),
    ];

    public override string[] Packs => ["c01", Matter.Pack("pine"), Matter.Pack("paint"), Matter.Pack("canvas"), Matter.Pack("rope"), Matter.Pack("rust"), Matter.Pack("rubble"), Matter.Pack("glacier"), Knitted.Pack];
    public override Place[] Places() { var barrier = new Barrier(); return [barrier, _calving, new Arkham(South.Brig), _sea, _cargo = new Cargo(_sea), _fall = new Collapse(barrier), _mast, new Menagerie("dog", "penguin", "seal", "orca")]; }

    public override void Set(World world)
    {
        world.Bring(new Person("pabodie", new(6, 3.2f, 259), .5f)); world.Bring(new Person("lake", world.Level.On(-6, -52))); world.Bring(new Person("gedney", world.Level.On(5, -60), 2)); world.Bring(new Person("danforth", world.Level.On(-3, -440)));
        for (int i = 0; i < 6; i++) world.Bring(new Person($"sailor-{i}", new(2 + i, 3.2f, 260)));
        for (int i = 0; i < 12; i++) world.Bring(new Penguin($"penguin-{i}", world.Level.On(-14 + i * 5 % 31, -50 - i * 7 % 19), i)); for (int i = 0; i < 7; i++) world.Bring(new Dog(i == 0 ? "juno" : $"dog-{i}", world.Level.On(6 + i % 2, -68 - i * 1.1f))); for (int i = 0; i < 3; i++) world.Bring(new Seal($"seal-{i}", world.Level.On(-22 - i * 4, -47), i));
    }

    public override void Tick(World world)
    {
        // The men sit on their thwarts and face the stern.
        if (_boat != null) { Seat(world, _boat, 0); if (_keep != null) Ride(world, _boat, "gedney", -2.95f, 0); } if (_other != null) { Seat(world, _other, 4); if (_keep != null) { Ride(world, _other, "lake", 3.0f, 1); Ride(world, _other, "pabodie", -2.95f, 0); } }
        if (_other != null && _boat != null && _keep != null)
        {
            var (pull, steer, ship) = _other.Pilot(South.Ahead(_other.At, 7)); bool wait = Length(_other.At - _boat.At) > _keep() && _other.At.Z < _boat.At.Z; (_other.Pull, _other.Steer, _other.Shipped) = (wait ? 0 : pull, steer, ship); if (_other.At.Z < -29) _other.Pull = 0; _other.Row(world);
        }
        if (_deep > 0) Deep(world);
        // Who does not row sits in the bow, or stands at the steering oar.
        static void Ride(World world, Whaleboat boat, string who, float z, float turn) { if (world.Find<Person>(who) is not { } man) return; if (turn > 0) { BoatLook.Helm(world, boat, man); return; } man.Feet = boat.Out(new(0, -.12f, z)); man.Yaw = boat.Yaw; man.Act("sit"); }
        static void Seat(World world, Whaleboat boat, int first) { for (int i = 0; i < 4; i++) if (world.Find<Person>($"sailor-{first + i}") is { } man && boat.Men[i]) BoatLook.Seat(world, boat, i, man); }
    }

    private Row Board(World w, Vector3 at, float yaw) { _boat ??= new("ours", _sea, w.Level.Rigid, at, yaw); for (int i = 0; i < 4; i++) _boat.Men[i] = true; _row = new(_boat, _sea); w.Be(_row, cut: true); if (w.Facts.Contains("south.flare") || !w.Arms.Has.Contains(Weapon.Flare)) w.Arms.Give(Weapon.Flare, 3); return _row; }

    // ---- The brig

    private IEnumerable<Func<bool>> Deck(World w)
    {
        w.Play("departure", .3f); w.Level.Add(new("boat", new(4, 3.9f, 257.3f), "Climb down into the boat") { Hold = .5f, Grip = "take" }); yield return w.After(.5f); w.Speak(Lines01.Deck, Lines01.Erebus); w.Aim("Go down to the boat", handle: "boat"); yield return w.Done("boat");
    }

    // ---- Between the floes: what a boat can do, and who else is here

    private IEnumerable<Func<bool>> Floes(World w)
    {
        _sea.Press = .4f; var row = Board(w, South.Launch, 0); var boat = row.Boat; _other = new("lake's", _sea, w.Level.Rigid, South.At(1.6f), -.3f); w.Aim("Steer for the beach", South.Landing); w.Speak(Lines01.Pull); Lead(_other, w, () => 24);
        yield return () => Along() > 1.5f; w.Speak(Lines01.Gate); yield return () => Along() > 3.6f; w.Speak(Lines01.Song); _sea.Press = 1;
        // All the seals go at once. Nobody has frightened them.
        yield return () => Along() > 4.6f; w.Say("flee", South.At(6), what: "seals"); foreach (var being in w.Beings) if (being is Seal) being.Act("flee"); yield return w.After(2.5f); w.Speak(Lines01.Seals);
        var a = Swim(w, "orca-1", South.At(8) + new Vector3(14, -3, 0)).Shadow(boat, 7); yield return () => Along() > 5.8f || a.Age > 60 * 12; w.Speak(Lines01.Orcas); var b = Swim(w, "orca-2", South.At(8.5f) + new Vector3(-16, -3, 0)); w.Play("danger", .5f);
        // They show what they can do.
        if (_sea.Floes.Where(f => !f.Held && f.Radius > 4 && Length(f.At - boat.At) is > 8 and < 34 && Dot(f.At - boat.At, boat.Ahead) > 4).OrderBy(f => Length(f.At - boat.At)).FirstOrDefault() is { } floe) b.Strike(floe); yield return () => Along() > 6.7f; w.Blow(Hours.Crown, 5); yield return () => Along() > 7.4f;
    }
    private float Along() => South.Find(_boat!.At.X, _boat.At.Z).Along;
    private Orca Swim(World w, string id, Vector3 at) => w.Find<Orca>(id) ?? (Orca)w.Bring(new Orca(id, at with { Y = -3 }, _sea));
    private Func<float>? _keep;
    private void Lead(Whaleboat boat, World w, Func<float> ahead) => _keep = ahead;

    // ---- The hunt

    private Person? _lost; private float _deep;
    private IEnumerable<Func<bool>> Hunt(World w)
    {
        _sea.Press = 1; var row = _boat != null && w.Role is Row now ? now : Board(w, South.At(7.6f), -.6f); var boat = row.Boat; _other ??= new("lake's", _sea, w.Level.Rigid, South.At(9.2f), 0); var first = Swim(w, "orca-1", boat.At + new Vector3(12, 0, -6)); var second = Swim(w, "orca-2", boat.At + new Vector3(-14, 0, -10)); w.Play("danger", .8f);
        w.Aim("Stay with the other boat", South.Landing); _keep ??= () => 18; first.Strike(_other); yield return () => first.Now == Orca.Aim.Dive || first.Age > 60 * 9; var at = _other.Out(new(4, 0, -1)); _other.Men[1] = false; _lost = w.Find<Person>("sailor-5")!; _lost.Act("overboard"); var man = at; w.Say("splash", at, Vector3.UnitY, 1, "sailor-5"); w.Speak(Lines01.Overboard);
        // Fifty seconds are what the water leaves him, and less if they get there first.
        var handle = new Handle("man", man, "Haul him in", x => { x.Know("south.saved"); _lost.Act("sit"); }) { Reach = 4.6f, Hold = 1.8f, Grip = "pull" }; row.Reach = handle; int since = w.Tick, bitten = 0; w.Aim("Get him out of the water", man); second.Circle(man, 9, 4);
        yield return () =>
        {
            var p = _lost!.Feet; float x = man.X + .6f * MathF.Sin((w.Tick - since) * .01f); _lost.Feet = new(x, _sea.Height(man) - 1.25f, man.Z); handle.At = _lost.Feet + new Vector3(0, 1.4f, 0); row.Course = handle.At; float t = (w.Tick - since) / 60f;
            if (bitten == 0 && t > 7) { bitten = 1; first.Bite(boat, boat.Men[2] ? 2 : 1); w.Speak(Lines01.Bite); } if (bitten == 1 && t > 26 && first.Now != Orca.Aim.Bite) { bitten = 2; first.Bite(boat, boat.Men[3] ? 3 : 0); }
            if (t > 52 && !handle.Used) { second.Strike(_other!); w.Say("taken", _lost.Head, -Vector3.UnitY, 1, second.Id, "sailor-5"); w.Know("south.drowned"); w.Beings.Remove(_lost); w.Speak(Lines01.Taken); return true; }
            return handle.Used;
        };
        row.Reach = null; row.Course = null; if (handle.Used) { w.Speak(Lines01.Saved); w.Beings.Remove(_lost!); } yield return w.After(3);

        // They are gone, all in the same moment. Whatever comes now is not an orca.
        first.Leave(); second.Leave(); w.Play("", 0); w.Speak(Lines01.Gone); yield return w.After(4); w.Aim("Rest on the oars. Not a sound", boat.At); _deep = 1; w.Say("deep", boat.At - new Vector3(0, 8, 0), strength: 2); yield return () => _deep == 0;
        w.Speak(Lines01.Deep); yield return w.After(2.5f);

        // The barrier answers.
        _calving.Begin(); w.Blow(Hours.Crown with { Mist = .24f, Low = 1 }, 2.5f); row.Course = null; w.Play("danger", 1); w.Aim("Bow to the wave!", new Vector3(boat.At.X, 0, -60)); w.Speak(Lines01.Calving); yield return w.After(2); _sea.Surge(MathF.Min(-6, boat.At.Z - 62)); row.Course = new(boat.At.X, 0, -200);
        yield return () => float.IsNaN(_sea.Wave) || _sea.Wave > boat.At.Z - 3; float slant = MathF.Abs(MathF.Sin(boat.Yaw)); if (slant > .55f || boat.Ahead.Z > 0) { boat.Slam(w, boat.Out(new(1, .3f, 0)), new(0, .3f, .9f), 2.2f); boat.Hull.Pour(0, .55f * slant); } w.Say("wave", boat.At, Vector3.UnitZ, 1.5f); yield return w.After(3); row.Course = null;
        w.Aim("Pull hard for the beach", South.Landing); w.Speak(Lines01.Home); var last = Swim(w, "orca-3", boat.At + new Vector3(4, 0, 34)); last.Shadow(boat, 4.5f); int run = w.Tick; bool struck = false, out_ = false; w.Blow(Hours.Crown with { Mist = .48f, Low = .3f, Dark = .32f }, 9);
        // The smoke closes behind the wave. When it sinks again, the barrier hangs right over them.
        yield return () => { if (!out_ && boat.At.Z < 4) { out_ = true; w.Blow(Hours.Crown with { Mist = .22f, Low = 1, Dark = .05f }, 4); } if (!struck && w.Tick - run > 60 * 9 && boat.At.Z > 10) { struck = true; last.Bite(boat, boat.Men[1] ? 1 : 2); } return boat.At.Z < -29 || boat.At.Z < -16 && w.Tick - run > 60 * 12 && MathF.Abs(boat.Speed) < .1f; };
        if (last.Now != Orca.Aim.Gone) last.Leave(); int lost = boat.Men.Count(m => !m); if (lost > 0) w.Know("south.taken"); w.Hero.Feet = South.Landing; w.Be(new Walk(), cut: true); _keep = null;
    }

    // Something passes under the boat. It is forty metres long and makes no sound.
    public Vector3 DeepAt { get; private set; }
    private bool _noise;
    private void Deep(World w)
    {
        _deep += World.Dt; var boat = _boat!; DeepAt = boat.At + new Vector3(-46 + _deep * 7.2f, -7.4f, 26 - _deep * 4.6f); if (boat.Hard && MathF.Abs(boat.Pull) > .1f && !_noise && _deep is > 3 and < 9) { _noise = true; boat.Slam(w, boat.Out(new(-.6f, -.2f, 0)), new(.3f, 1, 0), 1.1f); }
        if (w.Tick % 6 == 0) _sea.Water.Ripples!.Splash(new(DeepAt.X, DeepAt.Z), 6, .035f); if (_deep > 13) _deep = 0; _sea.Below = _deep > 0 ? (DeepAt, Vector3.Normalize(new(7.2f, 0, -4.6f))) : null;
    }
    public bool DeepNow => _deep > 0;

    // ---- The beach

    /// <summary>The ice in front of the beach breaks off, with everything on it that the first boats brought.</summary>
    private IEnumerable<Func<bool>> Beach(World w)
    {
        foreach (var (who, x, z) in (ReadOnlySpan<(string, float, float)>)[("lake", -4.5f, -34), ("gedney", -11, -34), ("pabodie", 2.5f, -47)]) if (w.Find<Person>(who) is { } man) { man.Put(w.Level.On(x, z), MathF.PI); man.Act("stand"); }
        var at = new Vector3(-10.5f, 0, -20); w.Speak(Lines01.Landing); w.Say("crack", at, Vector3.UnitY, 1.6f, "shelf"); w.Be(new Haul(_cargo, _sea)); _cargo.Drifts = true; w.Speak(Lines01.Shelf); w.Aim("Save the loads from the ice", at);
        var fish = Swim(w, "orca-1", new(-12, -3, 8)); int start = w.Tick, strikes = 0, passed = 0; float lane = 0; bool any = true;
        yield return () =>
        {
            float t = (w.Tick - start) / 60f; // The ice drifts apart. When no way leads to a load any more, nobody has to wait for it.
            if (w.Tick % 30 == 0) any = _cargo.Open() || _sea.Under(w.Hero.Feet) != null || w.Hero.Feet.Z > -30;
            // Gedney runs along the edge to be where the player is, Lake stays.
            if (w.Find<Person>("gedney") is { } man && w.Tick % 20 == 0) { var to = w.Level.On(Math.Clamp(w.Hero.Feet.X, -17, -7), -33); if (MathF.Abs(to.X - man.Feet.X) > 1) man.Go(3.4f, to); else man.Face(() => w.Hero.Eye); }
            int out_ = _cargo.Loads.Count(l => l.Now is Cargo.State.Ice or Cargo.State.Hands or Cargo.State.Air);
            if (strikes < 1 && passed == 0 && t > 26) { strikes++; Floe? aim = null; foreach (var load in _cargo.Loads) if (load is { Now: Cargo.State.Ice, On: { Gone: false } on } && on.At.Z > -23 && (aim == null || on.At.Z > aim.At.Z)) aim = on; if (aim != null) { w.Speak(Lines01.Orcas); w.Play("danger", .7f); fish.Strike(aim); } }
            // Then the orca goes, and the water between the floes turns dark from one side to the other, for as long as it takes. Nobody says a word.
            if (passed == 0 && (t > 42 || t > 14 && out_ < 4) && _sea.Under(w.Hero.Feet) != null) { passed = w.Tick; lane = Math.Clamp(w.Hero.Feet.Z + 2.9f, -17, 4); fish.Leave(); w.Play("", 0); }
            if (passed > 0)
            {
                float gone = (w.Tick - passed) / 60f; if (gone > 3 && gone < 27) { float x = -46 + (gone - 3) * 3.4f; var middle = new Vector3(x, 0, lane + .8f * MathF.Sin(x * .12f)); _sea.Bulk = .24f; _sea.Below = (middle with { Y = MathF.Max(-1.05f, South.Height(x, middle.Z) + .8f) }, Vector3.UnitX); if (w.Tick % 7 == 0) _sea.Water.Ripples!.Splash(new(x + 17 - 40 * ((w.Tick * 37 % 100) / 100f), middle.Z), 1.5f, .07f); } else _sea.Below = null;
            }
            return !any || t > 130;
        };
        fish.Leave(); _sea.Below = null; _sea.Bulk = 1; w.Play("", 0); int kept = _cargo.Loads.Count(l => l.Now == Cargo.State.Saved); if (kept == _cargo.Loads.Count) w.Know("load.all"); w.Be(new Walk()); w.Speak(kept > 3 ? Lines01.Kept : Lines01.Sunk); if (w.Find<Person>("gedney") is { } g) g.Go(3.4f, w.Level.On(3, -54)); w.Aim("Go to the sledge", Sled); yield return w.Near(Sled, 3);
    }

    // ---- Up through the barrier

    /// <summary>What is on the sledge: the tents and the wireless, and whatever was saved from the ice.</summary>
    private static string[] Lashed(World w) => ["tents", "wireless", .. Cargo.Plan.Select(p => p.Name).Where(n => w.Facts.Contains($"load.{n}")).Reverse()];
    private IEnumerable<Func<bool>> Barrier(World w)
    {
        w.Speak(Lines01.Barrier); var sledge = new Sledge(Top, 7) { From = (Sled, 0), Loads = Lashed(w), Course = _fall.Course, Lost = (x, load) => x.Facts.Remove($"load.{load}"), Soft = p => p.Z < -270 && p.Z > -318 && p.X > Collapse.Island.X + 3 ? .7f : 0 };
        w.Be(sledge); w.Aim("Drive the dogs up the barrier", Top); w.Play("awe", .5f); yield return () => sledge.Team.At.Z < -136; w.Say("calve", new(0, 20, -120), Vector3.UnitZ, 3, "barrier"); _fall.Begin(-104); w.Play("danger", .9f); w.Speak(Lines01.Gully); yield return w.Walking(); w.Play("awe", .5f);
    }

    private IEnumerable<Func<bool>> Camp(World w)
    {
        if (w.Find<Person>("lake") is { } lake) lake.Put(w.Level.On(3, -441), 0); if (w.Find<Person>("gedney") is { } g) g.Put(w.Level.On(-2.5f, -446), 0); w.Play("awe", .4f); var mast = w.Level.On(Mast.X, Mast.Z); _mast.Share = 0; w.Aim("Raise the wireless mast", mast + new Vector3(0, 0, 9)); yield return w.Near(mast + new Vector3(0, 0, 9), 2); if (w.Find<Person>("lake") is { } first) { first.Put(w.Level.On(Mast.X - .42f, Mast.Z + 5.6f), .95f); first.Act("haul"); } if (w.Find<Person>("gedney") is { } second) { second.Put(w.Level.On(Mast.X + .50f, Mast.Z + 6.9f), -.95f); second.Act("haul"); } w.Be(new Heave("Haul on the rope", mast + new Vector3(0, 4, 0), 9, done: (_, share) => _mast.Share = share, rig: _mast)); yield return w.Walking(); _mast.Share = 1; w.Find<Person>("lake")?.Act(null); w.Find<Person>("gedney")?.Act(null); w.Speak(Lines01.Mast); w.Rest(); yield return w.Hush();
    }
}
