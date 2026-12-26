using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Chapter 1, by Ice. The landing on Ross Island: boats between floes, orcas that hunt them, loads on ice that drifts away, and the dogs up the ice barrier.</summary>
internal sealed class WhiteSouth() : Chapter(1, "south", "The White South", "Ross Island, Antarctica. 9 November 1930")
{
    public override Air Air => new() { SunHeight = 7, SunWay = 112, Wind = new(3, 2), Cold = -9, Cloud = 1, Snow = .10f, Lid = .9f, Dark = .30f, Mist = .15f };

    private static readonly Vector3 Sled = new(6, 0, -62), Top = new(0, South.Top, -432), Look = new(57, South.Top, -121), Mast = new(66, South.Top, -152);
    private readonly Sea _sea = new(); private readonly Calving _calving = new(); private Arkham _ship = null!; private Berg _berg = null!; private Cargo _cargo = null!; private Collapse _fall = null!; private readonly Aerial _mast = new(Mast); private Whaleboat? _boat, _other; private Row? _row; private Basking? _seals;
    private Beat[]? _beats;
    public override Beat[] Beats => _beats ??=
    [
        new("deck", South.Brig + new Vector3(-7.7f, 3.2f, 1.7f), .34f, Deck, "south.boat"),
        new("floes", South.Launch, 0, Floes, "south.floes"),
        new("hunt", South.At(6.4f), 0, Hunt, "south.landed"),
        new("beach", South.Landing, 0, Beach, "south.loaded"),
        new("barrier", Sled + new Vector3(0, 0, 4), 0, Barrier, "south.barrier"),
        new("camp", Look, 3.3f, Camp, "south.done"),
    ];

    public override string[] Packs => ["c01", Matter.Pack("pine"), Matter.Pack("paint"), Matter.Pack("canvas"), Matter.Pack("rope"), Matter.Pack("rust"), Matter.Pack("rubble"), Matter.Pack("glacier"), Knitted.Pack];
    // The flare pistol, for the last look back.
    public override string[] Later => ["arms"];
    public override Place[] Places() { var barrier = new Barrier(); return [barrier, _calving, _ship = new Arkham(South.Brig), _sea, _berg = new Berg(_sea), _cargo = new Cargo(_sea) { Waits = (Sled with { Y = South.Height(Sled.X, Sled.Z) }, Lashed) }, _fall = new Collapse(barrier), _mast, new Menagerie("dog", "penguin", "seal", "orca")]; }

    public override void Set(World world)
    {
        (_answer, _seals, _saved, _deep) = (0, null, false, 0); (_boat, _other, _row, _keep, _lost) = (null, null, null, null, null);
        world.Bring(new Person("pabodie", South.Brig + new Vector3(-4, 3.2f, -3), .5f)); world.Bring(new Person("lake", world.Level.On(-6, -52))); world.Bring(new Person("gedney", world.Level.On(5, -60), 2)); world.Bring(new Person("danforth", world.Level.On(Mast.X - 2, Mast.Z + 3)));
        for (int i = 0; i < 6; i++) world.Bring(new Person($"sailor-{i}", South.Brig + new Vector3(i - 8, 3.2f, -2)));
        for (int i = 0; i < 12; i++) world.Bring(new Penguin($"penguin-{i}", world.Level.On(-14 + i * 5 % 31, -50 - i * 7 % 19), i)); for (int i = 0; i < 7; i++) world.Bring(new Dog(i == 0 ? "juno" : $"dog-{i}", world.Level.On(Sled.X + (i == 0 ? 0 : i % 2 == 1 ? -.48f : .48f), Sled.Z - SledgeLook.Lead + (i + 1) / 2 * SledgeLook.Pair))); for (int i = 0; i < 3; i++) world.Bring(new Seal($"seal-{i}", world.Level.On(-22 - i * 4, -47), i));
    }

    public override void Tick(World world)
    {
        // The men sit on their thwarts and face the stern, and the one from the water on the crate.
        if (_boat != null) { Seat(world, _boat, 0); if (_keep != null) Ride(world, _boat, "gedney", -2.95f, 0); if (_saved) { _lost!.Feet = _boat.Out(new(-.44f, -.05f, 1.68f)); _lost.Yaw = _boat.Yaw + MathF.PI * .8f; _lost.Act("sit"); } } if (_other != null) { Seat(world, _other, 4); if (_keep != null) { Ride(world, _other, "lake", 3.0f, 1); Ride(world, _other, "pabodie", -2.95f, 0); } }
        if (_other != null && _boat != null && _keep != null)
        {
            var (pull, steer, ship) = _other.Pilot(South.Ahead(_other.At, 7)); bool wait = _deep > 0 || Length(_other.At - _boat.At) > _keep() && _other.At.Z < _boat.At.Z; (_other.Pull, _other.Steer, _other.Shipped) = (wait ? 0 : pull, steer, ship); if (_other.At.Z < -29) _other.Pull = 0; _other.Row(world);
        }
        _seals?.Tick(world); if (_answer > 0 && world.Tick >= _answer) Answer(world);
        if (_deep > 0) Deep(world); if (world.Beat.Name == "camp" && world.Hero.Feet.Y < South.Top - 9) world.Lose("fell");
        // Who does not row sits in the bow, or stands at the steering oar.
        static void Ride(World world, Whaleboat boat, string who, float z, float turn) { if (world.Find<Person>(who) is not { } man) return; if (turn > 0) { BoatLook.Helm(world, boat, man); return; } man.Feet = boat.Out(new(0, -.12f, z)); man.Yaw = boat.Yaw; man.Act("sit"); }
        static void Seat(World world, Whaleboat boat, int first) { for (int i = 0; i < 4; i++) if (world.Find<Person>($"sailor-{first + i}") is { } man && boat.Men[i]) BoatLook.Seat(world, boat, i, man); }
    }

    private Row Board(World w, Vector3 at, float yaw) { if (_boat == null) _boat = new("ours", _sea, w.Level.Rigid, at, yaw); else _sea.Place(_boat, at, yaw); for (int i = 0; i < 4; i++) _boat.Men[i] = true; _row = new(_boat, _sea); w.Be(_row, cut: true); if (w.Facts.Contains("south.flare") || !w.Arms.Has.Contains(Weapon.Flare)) w.Arms.Give(Weapon.Flare, 3); return _row; }

    // ---- The brig

    private IEnumerable<Func<bool>> Deck(World w)
    {
        w.Play("departure", .3f); w.Level.Add(new("boat", South.Brig + new Vector3(-6, 3.9f, -4.7f), "Climb down into the boat") { Hold = .5f, Grip = "take" });
        // One gap in the clouds, for as long as somebody needs to say a name. Then the lid closes, and it stays closed until the beach.
        w.Blow(Air with { SunHeight = 6.5f, Cloud = .30f, Lid = 1, Dark = 0, Mist = .10f, Low = .8f, Snow = 0 }, 0);
        // Below her side the boat waits with its men, and the other one is already on the water.
        Vector3 waits = South.Brig + new Vector3(-6.4f, 0, -6.05f), off = South.Launch + new Vector3(-3.5f, 0, -6); _boat = new("ours", _sea, w.Level.Rigid, waits, -MathF.PI / 2); _other = new("lake's", _sea, w.Level.Rigid, off, -.35f); foreach (var boat in (Whaleboat[])[_boat, _other]) { for (int i = 0; i < 4; i++) boat.Men[i] = boat == _boat || i < 2; boat.Shipped = true; }
        if (w.Find<Person>("pabodie") is { } pabodie) { pabodie.Put(South.Brig + new Vector3(-4.35f, 3.2f, -3.35f), .32f); pabodie.Act("point"); } if (w.Find<Person>("danforth") is { } danforth) { danforth.Put(South.Brig + new Vector3(-7.75f, 3.2f, -3.3f), .55f); danforth.Act("talk"); }
        yield return w.After(1.2f); w.Speak(Lines01.Deck, Lines01.Erebus); w.Aim("Go down to the boat", handle: "boat"); int since = w.Tick; bool shut = false; var handle = w.Level.Handle("boat")!;
        yield return () =>
        {
            foreach (var boat in (Whaleboat[])[_boat, _other]) { _sea.Moor(boat, boat == _boat ? waits : off, boat == _boat ? -MathF.PI / 2 : -.35f); boat.Shipped = true; boat.Row(w); } if (w.Tick - since == 60 * 5) w.Find<Person>("pabodie")?.Act(null); if (!shut && w.Tick - since > 60 * 7) { shut = true; w.Blow(Air, 16); }
            // Whoever simply walks through the gate has found the ladder too.
            return handle.Used || w.Hero.Feet.Z < South.Brig.Z - 4.75f && w.Hero.Feet.Y < 3.3f;
        };
        w.Find<Person>("danforth")?.Put(w.Level.On(Mast.X - 2, Mast.Z + 3), 0); w.Find<Person>("danforth")?.Act(null);
    }

    // ---- Between the floes: what a boat can do, and who else is here

    private IEnumerable<Func<bool>> Floes(World w)
    {
        yield return w.Veil(); _sea.Press = .4f; var row = Board(w, South.Launch, 0); var boat = row.Boat; if (_other == null) _other = new("lake's", _sea, w.Level.Rigid, South.At(1.5f), -.3f); else _sea.Place(_other, South.At(1.5f), -.3f); for (int i = 0; i < 4; i++) _other.Men[i] = true; var seals = _seals = new Basking(w, _sea, 5.6f, 4); w.Aim("Follow the lamp of the other boat", South.Landing); w.Speak(Lines01.Pull); Lead(_other, w, () => 21);
        // The first floe comes out of the smoke and goes along the planks.
        yield return () => Along() > .7f; var near = _sea.Floes.Where(f => !f.Held && f.Radius is > 2 and < 7 && Dot(f.At - boat.At, boat.Ahead) > 2).OrderBy(f => Length(f.At - boat.At)).FirstOrDefault(); int since = w.Tick;
        yield return () => { if (near is { Gone: false }) { var to = boat.Out(new(near.At.X > boat.At.X ? 1.2f + near.Radius : -1.2f - near.Radius, 0, -1)); _sea.Drive(near, to, .8f); if (Sea.Gap(near, boat.At) < 1.7f && w.Tick % 40 == 0) w.Say("strain", near.At, Vector3.UnitY, .6f, "floe"); } return Along() > 1.6f || w.Tick - since > 60 * 12; };
        // Then something goes along below, from the stern to the bow. Nobody has said the word whale yet.
        float under = 0; bool knocked = false; _sea.Press = .8f; yield return () => { under += World.Dt; var way = boat.Ahead; _sea.Bulk = .15f; _sea.Below = (boat.At + Scale(way, -16 + under * 6) with { Y = -2.1f }, way); if (!knocked && under > 2.6f) { knocked = true; boat.Slam(w, boat.Out(new(.3f, -.2f, -1)), new(.2f, 1, 0), .35f); w.Speak(Lines01.Bump, Lines01.Gate); } return under > 6.5f; };
        _sea.Below = null; _sea.Bulk = 1; yield return () => Along() > 2.6f; w.Aim("Oars in, and through the gap", South.Landing); _sea.Press = 1; yield return () => Along() > 3.2f; w.Speak(Lines01.Song);
        // All the seals go at once. Nobody has frightened them.
        yield return () => Along() > 4.62f; w.Say("flee", South.At(5.3f), what: "seals"); seals.Flee(); w.Speak(Lines01.Seals);
        // Where the channel ends one of them stands up in the water beside an oar, looks at the man who holds it, and goes.
        yield return () => Along() > 5.05f; w.Play("", 0); int oar = Clear(boat); var a = Swim(w, "orca-1", South.Ahead(boat.At, 14) with { Y = -5 }).Peer(boat, oar); int began = w.Tick; yield return () => a.Looking || w.Tick - began > 60 * 8;
        // Nobody says a word. The two who sit nearest stop, look round, and go on looking at the place where it was.
        var place = a.Head; int turned = w.Tick; var beside = Enumerable.Range(0, 4).Where(i => boat.Men[i] && Whaleboat.Side(i) == Whaleboat.Side(oar)).Select(i => w.Find<Person>($"sailor-{i}")).ToArray();
        yield return () => { if (a.Looking) place = a.Head with { Y = MathF.Max(.3f, a.Head.Y) }; if (w.Tick - turned == 130) foreach (var man in beside) man?.Face(() => place); return a.Now != Orca.Aim.Look || w.Tick - began > 60 * 18; };
        yield return w.After(1.2f); foreach (var man in beside) man?.Face(null); w.Speak(Lines01.Orcas); yield return () => Along() > 6.2f || w.Tick - began > 60 * 24;
    }
    // The oar with the most room beside it.
    private int Clear(Whaleboat boat) => Enumerable.Range(0, 4).Where(i => boat.Men[i]).OrderByDescending(i => _sea.Floes.Min(f => Sea.Gap(f, boat.Out(new(Whaleboat.Side(i) * 2.6f, 0, Whaleboat.Thwarts[i]))))).First();
    private float Along() => South.Find(_boat!.At.X, _boat.At.Z).Along;
    private Orca Swim(World w, string id, Vector3 at) => w.Find<Orca>(id) ?? (Orca)w.Bring(new Orca(id, at with { Y = MathF.Min(-3, at.Y) }, _sea));
    private Func<float>? _keep;
    private void Lead(Whaleboat boat, World w, Func<float> ahead) => _keep = ahead;

    // ---- The hunt

    private Person? _lost; private bool _saved; private float _deep;
    private IEnumerable<Func<bool>> Hunt(World w)
    {
        _sea.Press = 1; var row = _boat != null && w.Role is Row now ? now : Board(w, South.At(6.4f), -.2f); var boat = row.Boat; _other ??= new("lake's", _sea, w.Level.Rigid, South.At(7.8f), -.6f); var first = Swim(w, "orca-1", boat.At + new Vector3(12, 0, -2)); var second = Swim(w, "orca-2", boat.At + new Vector3(-9, 0, 4)); w.Play("danger", .8f); second.Circle(South.Ahead(boat.At, 15), 6, 3.4f);
        w.Aim("Stay with the other boat", South.Landing); _keep ??= () => 18; first.Strike(_other); yield return () => first.Now == Orca.Aim.Dive || first.Age > 60 * 9; var at = _other.Out(new(4, 0, -1)); _other.Men[1] = false; _lost = w.Find<Person>("sailor-5")!; _lost.Act("overboard"); var man = at; w.Say("splash", at, Vector3.UnitY, 1, "sailor-5"); w.Speak(Lines01.Overboard);
        // Forty seconds are what the water leaves him, and less if they get there first.
        var handle = new Handle("man", man, "Haul him in", x => { x.Know("south.saved"); _saved = true; }) { Reach = 4.6f, Hold = 1.8f, Grip = "pull" }; row.Reach = handle; bool clings = false, shouted = false; int since = w.Tick, bitten = 0; w.Aim("Get him out of the water", man); second.Circle(man, 7, 3.6f);
        yield return () =>
        {
            // The bow pushes him aside. Whoever has planks beside him takes hold of them, and works his way along to the one with a free hand.
            var beside = boat.In(man with { Y = boat.At.Y }); float along = MathF.Abs(beside.Z) / (Whaleboat.Long / 2 + .4f), clear = along < 1 ? 1.62f * MathF.Sqrt(1 - along * along * along) : 0, side = beside.X < 0 ? -1 : 1; if (MathF.Abs(beside.X) < clear + .1f && along < .9f) clings = true;
            if (clings) { beside.Z += Math.Clamp(1.9f - beside.Z, -.02f, .02f); man = boat.Out(beside with { X = beside.X + (side * clear - beside.X) * .2f }); } else if (MathF.Abs(beside.X) < clear) man += Scale((boat.Out(beside with { X = side * clear }) - man) with { Y = 0 }, .2f);
            float x = man.X + (clings ? 0 : .6f * MathF.Sin((w.Tick - since) * .01f)); _lost!.Feet = new(_lost.Feet.X + (x - _lost.Feet.X) * .2f, _sea.Height(man) - (clings ? .95f : 1.25f), man.Z); if (clings) { var planks = boat.At - _lost.Feet; _lost.Yaw += Math.Clamp(MathF.IEEERemainder(MathF.Atan2(planks.X, -planks.Z) - _lost.Yaw, MathF.Tau), -.05f, .05f); } handle.At = _lost.Feet + new Vector3(0, 1.4f, 0); row.Course = handle.At; float t = (w.Tick - since) / 60f;
            second.Around(man); first.Around(man);
            // One comes at the oars and the other stays with the man, then they change. The shout comes when it can be seen.
            if (bitten == 0 && t > 2.5f) { bitten = 1; second.Bite(boat, second.Choose(boat)); } if (!shouted && second.Biting) { shouted = true; w.Speak(Lines01.Bite); } if (bitten == 1 && t > 22 && second.Now != Orca.Aim.Bite) { bitten = 2; first.Bite(boat, first.Choose(boat)); }
            if (t > 40 && !handle.Used) { second.Strike(_other!); w.Say("taken", _lost.Head, -Vector3.UnitY, 1, second.Id, "sailor-5"); w.Know("south.drowned"); w.Beings.Remove(_lost); w.Speak(Lines01.Taken); return true; }
            return handle.Used;
        };
        row.Reach = null; row.Course = null; _berg.Loose = true; if (handle.Used) { w.Speak(Lines01.Saved); } yield return w.After(3);

        // Along the foot of the berg. The orcas are gone, all in the same moment, and the wall drops what the summer has loosened.
        first.Leave(); second.Leave(); w.Play("", 0); w.Speak(Lines01.Gone, Lines01.Foot); w.Aim("Along the ice, but not too near", South.At(10.3f)); yield return () => Along() > 9.6f;
        _berg.Loose = false; w.Aim("Rest on the oars. Not a sound", boat.At); _deep = 1; _noise = false; _whence = Vector3.Normalize(boat.Ahead with { Y = 0 } * .8f + Vector3.Cross(boat.Ahead, Vector3.UnitY) with { Y = 0 } * .6f); w.Say("deep", boat.At + Scale(_whence, 12) - new Vector3(0, 8, 0), strength: 2); yield return () => _deep == 0; w.Speak(Lines01.Deep); yield return w.After(1.5f);

        // The barrier answers.
        _calving.Begin(); w.Blow(Hours.Crown with { Mist = .24f, Low = 1 }, 2.5f); row.Course = null; w.Play("danger", 1); w.Aim("Bow to the wave!", new Vector3(boat.At.X, 0, -60)); w.Speak(Lines01.Calving); yield return w.After(1); _sea.Surge(MathF.Min(-6, boat.At.Z - 40)); row.Course = new(boat.At.X, 0, -200);
        yield return () => float.IsNaN(_sea.Wave) || _sea.Wave > boat.At.Z - 3; float slant = MathF.Abs(MathF.Sin(boat.Yaw)); if (slant > .55f || boat.Ahead.Z > 0) { boat.Slam(w, boat.Out(new(1, .3f, 0)), new(0, .3f, .9f), 2.2f); boat.Hull.Pour(0, .55f * slant); } w.Say("wave", boat.At, Vector3.UnitZ, 1.5f); yield return w.After(2); row.Course = null;

        // Round the corner of the berg the sea runs in on the beach. Whoever pulls when it lifts him is carried, whoever lies across it is rolled over.
        _sea.Surf = true; w.Aim("Pull hard when the wave lifts you", South.Landing); w.Speak(Lines01.Home); var last = Swim(w, "orca-3", boat.At + new Vector3(4, 0, 19)); last.Shadow(boat, 4.5f); int run = w.Tick; bool struck = false, out_ = false; w.Blow(Hours.Crown with { Mist = .48f, Low = .3f, Dark = .32f }, 6);
        // The smoke closes behind the wave. When it sinks again, the barrier hangs right over them.
        yield return () => { if (!out_ && boat.At.Z < 4) { out_ = true; w.Blow(Hours.Crown with { Mist = .22f, Low = 1, Dark = .05f }, 4); } if (!struck && w.Tick - run > 60 * 7 && boat.At.Z > 6) { struck = true; last.Bite(boat, last.Choose(boat)); } if (boat.At.Z < -7 && last.Now == Orca.Aim.Shadow) last.Leave(); return boat.At.Z < -29 || boat.At.Z < -16 && w.Tick - run > 60 * 12 && MathF.Abs(boat.Speed) < .1f; };
        yield return w.Veil(); _sea.Surf = false; if (last.Now != Orca.Aim.Gone) last.Leave(); int lost = boat.Men.Count(m => !m); if (lost > 0) w.Know("south.taken"); w.Hero.Feet = South.Landing; w.Be(new Walk(), cut: true); _keep = null; if (_saved) { w.Beings.Remove(_lost!); _saved = false; }
    }

    // Something passes under the boat. It is forty metres long and makes no sound. It comes from ahead on the right, where everybody who steers is looking.
    public Vector3 DeepAt { get; private set; }
    private bool _noise; private Vector3 _whence = Vector3.UnitX;
    private void Deep(World w)
    {
        _deep += World.Dt; var boat = _boat!; DeepAt = boat.At + Scale(_whence, 48 - _deep * 7.2f) with { Y = -3.9f }; if (boat.Hard && MathF.Abs(boat.Pull) > .1f && !_noise && _deep is > 3 and < 10) { _noise = true; boat.Slam(w, boat.Out(new(-.6f, -.2f, 0)), new(.3f, 1, 0), 1.1f); }
        if (w.Tick % 6 == 0) _sea.Water.Ripples!.Splash(new(DeepAt.X, DeepAt.Z), 6, .035f); if (_deep > 12) _deep = 0; _sea.Below = _deep > 0 ? (DeepAt, -_whence) : null;
    }
    public bool DeepNow => _deep > 0;

    // ---- The beach

    /// <summary>The ice in front of the beach breaks off, with everything on it that the first boats brought.</summary>
    private IEnumerable<Func<bool>> Beach(World w)
    {
        foreach (var (who, x, z) in (ReadOnlySpan<(string, float, float)>)[("lake", -4.6f, -35.6f), ("gedney", -11, -34), ("pabodie", 2.5f, -47)]) if (w.Find<Person>(who) is { } man) { man.Put(w.Level.On(x, z), MathF.PI); man.Act("stand"); }
        // He steps out and turns round to the water, because there lies what he has to save. Lake points at it.
        var at = new Vector3(-10.5f, 0, -20); (w.Hero.Yaw, w.Hero.Pitch, w.Cut) = (MathF.Atan2(at.X - w.Hero.Feet.X, w.Hero.Feet.Z - at.Z), -.04, true); if (w.Find<Person>("lake") is { } points) { points.Yaw = MathF.Atan2(at.X - points.Feet.X, points.Feet.Z - at.Z); points.Act("point"); }
        for (int i = 9; i < 12; i++) if (w.Find<Penguin>($"penguin-{i}") is { } curious) { curious.Put(w.Level.On(i * 1.1f - 12.6f, -34.6f - i % 2 * 1.3f), 2.4f + i); }
        w.Speak(Lines01.Landing); w.Say("crack", at, Vector3.UnitY, 1.6f, "shelf"); _cargo.Gather(w); _sea.Press = 0; w.Be(new Haul(_cargo, _sea)); _cargo.Drifts = true; w.Speak(Lines01.Shelf); w.Aim("Save the loads from the ice", at); w.Mark(_cargo.Marks);
        var fish = Swim(w, "orca-1", new(-12, -3, 8)); int start = w.Tick, strikes = 0, passed = 0; float lane = 0; bool any = true, told = false; int shut = 0;
        yield return () =>
        {
            float t = (w.Tick - start) / 60f; // The ice drifts apart. When no way leads to a load any more, nobody has to wait for it.
            if (w.Tick % 30 == 0) shut = _cargo.Open() || _sea.Under(w.Hero.Feet) != null || w.Hero.Feet.Z > -30 ? 0 : shut + 1; any = shut < 12; // A swell opens a gap for a moment and closes it again.
            // Whoever picks up the first of them hears whose it is.
            if (!told && _cargo.Loads.Any(l => l.Now == Cargo.State.Hands)) { told = true; w.Speak(Lines01.Load); }
            if (w.Tick == start + 60 * 11 && w.Find<Person>("lake") is { } lake) { lake.Act("stand"); lake.Face(() => w.Hero.Eye); }
            // Gedney runs along the edge to be where the player is, Lake stays.
            if (w.Find<Person>("gedney") is { } man && w.Tick % 20 == 0 && !_cargo.Runs("gedney")) { var to = w.Level.On(Math.Clamp(w.Hero.Feet.X, -17, -7), -33); if (MathF.Abs(to.X - man.Feet.X) > 1) man.Go(3.4f, to); else man.Face(() => w.Hero.Eye); }
            int out_ = _cargo.Loads.Count(l => l.Now is Cargo.State.Ice or Cargo.State.Hands or Cargo.State.Air);
            if (strikes < 1 && passed == 0 && t > 7.5f)
            {
                // It needs some seconds to come. It takes the ice over deep water, and rather one that is empty.
                strikes++; Floe? aim = null; float worth = -99; foreach (var on in _cargo.Shelf) if (!on.Gone && South.Height(on.At.X, on.At.Z) < -2.6f && on.At.Z + (_cargo.Loads.Any(l => l.On == on && l.Now == Cargo.State.Ice) ? 0 : 20) is var good && good > worth) (worth, aim) = (good, on);
                if (aim != null) { w.Speak(Lines01.Orcas); w.Play("danger", .7f); fish.Waits = true; fish.Strike(aim); }
            }
            // It begins its run while he looks out over the water, so that he sees the fin come.
            if (fish.Waits && (t > 18 || fish.Ready && w.Hero.Forward.Z > .3f)) fish.Waits = false;
            // Then the orca goes, and the water between the floes turns dark from one side to the other, for as long as it takes. Nobody says a word.
            if (passed == 0 && (t > 42 || t > 20 && !fish.Waits && fish.Now != Orca.Aim.Strike && out_ < 4) && _sea.Under(w.Hero.Feet) != null) { passed = w.Tick; for (int i = 0; i < 7; i++) w.Find<Penguin>($"penguin-{i}")?.Go(.8f, w.Level.On(-11.5f + i * 1.5f, -38.5f - i * 5 % 4)); lane = Math.Clamp(w.Hero.Feet.Z + 2.9f, -17, 4); fish.Leave(); w.Play("", 0); }
            if (passed > 0)
            {
                float gone = (w.Tick - passed) / 60f; if (gone > 3 && gone < 27) { float x = -46 + (gone - 3) * 3.4f; var middle = new Vector3(x, 0, lane + .8f * MathF.Sin(x * .12f)); _sea.Bulk = .24f; _sea.Below = (middle with { Y = MathF.Max(-1.05f, South.Height(x, middle.Z) + .8f) }, Vector3.UnitX); if (w.Tick % 7 == 0) _sea.Water.Ripples!.Splash(new(x + 17 - 40 * ((w.Tick * 37 % 100) / 100f), middle.Z), 1.5f, .07f); } else _sea.Below = null;
            }
            return !any || t > 130;
        };
        fish.Leave(); _sea.Below = null; _sea.Bulk = 1; w.Play("", 0); int kept = _cargo.Loads.Count(l => l.Now == Cargo.State.Saved); if (kept == _cargo.Loads.Count) w.Know("load.all"); w.Be(new Walk()); w.Speak(kept > 3 ? Lines01.Kept : Lines01.Sunk); if (w.Find<Person>("gedney") is { } g) g.Go(3.4f, w.Level.On(1.5f, -35)); w.Find<Person>("lake")?.Go(1.6f, w.Level.On(4, -40));
        // The leader has better things to do. Gedney shows how one calls her, and she takes no notice.
        if (w.Find<Dog>("juno") is { } juno)
        {
            var post = w.Level.On(Sled.X, Sled.Z - SledgeLook.Lead); var fetch = new Fetch(juno, post, w.Level.On(-7, -40), new(South.Gully(-150).Middle, 14, -150)); juno.Put(w.Level.On(-7, -36.5f), 1.5f); yield return w.Hush(); w.Speak(Lines01.Juno.First(2)); w.Be(fetch); w.Aim("Get Juno back to the sledge", Sled); yield return w.Walking();
            // She runs ahead to her place. He ties her in himself, and the others behind her.
            int called = w.Tick; yield return () => Vector3.Distance(juno.Feet, post) < .8f || w.Tick - called > 60 * 12;
            w.Level.Add(new("juno", juno.Feet + new Vector3(0, .55f, 0), "Put Juno into the traces") { Hold = 1.6f, Reach = 3, Grip = "tie", Fine = true }); w.Aim("Put Juno into the traces", handle: "juno"); yield return w.Done("juno");
            if (w.Find<Dog>("dog-1") is { } next) { w.Level.Add(new("team", next.Feet + new Vector3(0, .55f, 0), "Put the others behind her") { Hold = 2.6f, Reach = 3, Grip = "tie", Fine = true }); w.Aim("Put the others behind her", handle: "team"); yield return w.Done("team"); }
        }
        w.Aim("Take your place at the sledge", Sled); yield return w.Near(Sled, 3);
    }

    // ---- Up through the barrier

    /// <summary>What is on the sledge: the tents and the wireless, and whatever was saved from the ice.</summary>
    private static string[] Lashed(World w) => ["tents", "wireless", .. Cargo.Plan.Select(p => p.Name).Where(n => w.Facts.Contains($"load.{n}")).Reverse()];
    private IEnumerable<Func<bool>> Barrier(World w)
    {
        yield return w.Veil(); _cargo.Leave(w); if (w.Talk.Hushed) w.Speak(Lines01.Barrier); var sledge = new Sledge(Top, 7) { From = (Sled, 0), Loads = Lashed(w), Course = _fall.Course, Home = at => at.Z > South.Front - 14 ? new(South.Gully(at.Z - 22).Middle, 0, MathF.Min(at.Z - 9, South.Front - 6)) : null, Lost = (x, load) => x.Facts.Remove($"load.{load}"), Slick = p => South.Slick(p.X, p.Z), Soft = p => p.Z < -270 && p.Z > -318 && p.X > Collapse.Island.X + 3 ? .7f : 0 };
        w.Be(sledge); w.Aim("Drive the dogs up the barrier", Top); w.Play("awe", .5f); yield return () => sledge.Team.At.Z < -136; w.Say("calve", new(0, 20, -120), Vector3.UnitZ, 3, "barrier"); _fall.Begin(-104); sledge.Team.Force = 1.55f; w.Play("danger", .9f); w.Speak(Lines01.Gully);
        // A hole in the ice, far too round. The dogs know of it before the page does, and it knows the tune.
        var hole = _fall.Mouth; bool told = false; yield return () => { var team = sledge.Team; if (!told && team.Lead.Z < hole.Z + 27) { told = true; team.Shuns = hole; w.Play("", 0); w.Say("whistle", hole, default, 1, "hole"); } if (told) foreach (var being in w.Beings) if (being is Dog dog) dog.Watch = team.Shuns; if (told && team.Shuns == null && team.At.Z < hole.Z - 20) return true; return w.Role is Walk; };
        foreach (var being in w.Beings) if (being is Dog dog) dog.Watch = null; w.Play("danger", .9f); yield return w.Walking();
        // The powder of the whole gully comes up behind them and over them. When it has blown away they stand on the brink of the barrier, with the sea below.
        var fine = w.Coming; w.Say("calve", w.Hero.Feet + new Vector3(0, 0, 40), Vector3.UnitY, 1.5f, "barrier"); w.Play("", 0); w.Blow(fine with { Mist = 1, Snow = .9f }, 1.4f); yield return w.After(1.7f); yield return w.Veil(); w.Hero.Place(w, w.Level.Floor(Look + new Vector3(0, 2, 0), 1, 8), 3.3f); w.Hero.Pitch = -.09; w.Rest(); w.Cut = true; w.Blow(fine, 3.5f);
    }

    private static readonly Vector3 Inland = new(90, South.Top + 25, -1150); private int _answer;
    private static void Turned(World w, Vector3? to) { foreach (var being in w.Beings) { if (being is Dog dog) { dog.Watch = to; dog.Act(to == null ? null : "listen"); if (to is { } where) dog.Look(where - dog.Feet); } if (being is Person { Id: "lake" or "gedney" or "danforth" } man) man.Face(to is { } far ? () => far : null); } }
    // Something inland blows as she did, and then one blast too many. Everybody stands still and looks that way, and Danforth says what he sees.
    private void Answer(World w)
    {
        int since = w.Tick - _answer; if (since is 0 or 380 or 760 or 1290) w.Say("horn", Inland, Vector3.UnitZ, 1, "inland"); if (since is 66 or 1310) Turned(w, Inland); if (since == 300) Turned(w, null); if (since == 1290) (w.Role as Heave)?.Hush(310); if (since == 1200) w.Say("hush", w.Hero.Eye, strength: 9);
        if (since == 1610) w.Speak(Lines01.Top); if (since > 1700) { _answer = 0; Turned(w, null); w.Play("awe", .4f); }
    }

    /// <summary>
    /// The last look back. From the brink of the barrier the whole way lies below: the beach, the berg, the lead between the floes, and the ship, as long as a finger. She blows for them; whoever shows her a light gets an answer. Then
    /// the answer comes a second time, from the other side, where nobody is. It counts one more than she did. Whoever would rather work goes to the mast.
    /// </summary>
    /// <summary>High in the sky before him.</summary>
    public static IEnumerable<Vector3> Overhead(World w) => [w.Hero.Eye + Scale(Direction(w.Hero.Yaw, .8), 60)];
    private IEnumerable<Func<bool>> Farewell(World w)
    {
        Func<bool> Busy(Func<bool> until) => () => until() || w.Hero.Feet.Z < Mast.Z + 9;
        if (w.Arms.Count(Weapon.Flare) == 0) w.Arms.Give(Weapon.Flare, 1); w.Arms.Take(Weapon.Flare); int stars = w.Fray.Stars;
        yield return w.After(4.2f); _ship.Blow(); yield return w.After(1.8f); w.Say("horn", _ship.Now, Vector3.UnitY, 1, "arkham"); Turned(w, _ship.Now); yield return w.After(1.6f); w.Speak(Lines01.Horn); w.Aim("Fire a flare into the sky"); w.Mark(Overhead);
        yield return Busy(() => w.Fray.Stars > stars); if (w.Fray.Stars == stars) { Turned(w, null); _ship.Sail(); yield break; }
        // Three times she blows. The steam stands white over her before the sound has come up the ice.
        w.Rest(); yield return w.After(2.4f); w.Play("", 0); yield return w.Hush(); w.Aim("Count the blasts", Look + new Vector3(-.8f, 1.2f, 4.2f));
        for (int i = 0; i < 3; i++) { _ship.Blow(); yield return w.After(1.8f); w.Say("horn", _ship.Now, Vector3.UnitY, 1, "arkham"); yield return w.After(2.7f); }
        _ship.Sail(); w.Blow(w.Coming with { Mist = MathF.Max(w.Coming.Mist, .24f) }, 60); w.Say("hush", w.Hero.Eye, strength: 34); yield return w.After(1.2f);
        // The answer begins while they still look at her. They go to work, and it goes on behind them, three times, and once more when nobody listens any longer.
        _answer = w.Tick + 1; yield return w.After(3.2f); w.Rest();
    }

    private IEnumerable<Func<bool>> Camp(World w)
    {
        Vector3 Brink(float x, float z) => w.Level.Floor(new(x, South.Top + 3, z), 1, 8);
        if (w.Find<Person>("lake") is { } lake) lake.Put(Brink(52, -117.6f), MathF.PI); if (w.Find<Person>("gedney") is { } g) g.Put(Brink(62.5f, -122), 3.3f); for (int i = 0; i < 7; i++) w.Find<Dog>(i == 0 ? "juno" : $"dog-{i}")?.Put(w.Level.On(65 + i % 3 * 1.3f, -128 - i / 3 * 1.6f), 3.1f);
        w.Play("awe", .4f); var mast = w.Level.On(Mast.X, Mast.Z); _mast.Share = 0; _fall.Close(w);
        foreach (var step in Farewell(w)) yield return step;
        w.Aim("Raise the wireless mast", mast + new Vector3(0, 0, 9)); yield return w.Near(mast + new Vector3(0, 0, 9), 2); if (w.Find<Person>("lake") is { } first) { first.Put(w.Level.On(Mast.X - .42f, Mast.Z + 5.6f), .95f); first.Act("haul"); } if (w.Find<Person>("gedney") is { } second) { second.Put(w.Level.On(Mast.X + .50f, Mast.Z + 6.9f), -.95f); second.Act("haul"); } w.Be(new Heave("Haul on the rope", mast + new Vector3(0, 4, 0), 9, done: (_, share) => _mast.Share = share, rig: _mast)); yield return w.Walking(); _mast.Share = 1; w.Find<Person>("lake")?.Act(null); w.Find<Person>("gedney")?.Act(null); w.Speak(Lines01.Mast); w.Rest(); yield return w.Hush();
    }
}
