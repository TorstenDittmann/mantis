using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Chapter 1, by Ice. The landing on Ross Island: boats between floes, orcas that hunt them, loads on ice that drifts away, and the dogs up the ice barrier.</summary>
internal sealed class WhiteSouth() : Chapter(1, "south", "The White South", "Ross Island, Antarctica. 9 November 1930")
{
    public override string Page => "I am forced into speech because men of science have refused to follow my advice without knowing why. Doubt of the real facts, as I must reveal them, is inevitable; yet, if I suppressed what will seem extravagant and incredible, there would be nothing left.";
    public override Air Air => new() { SunHeight = 14, SunWay = 60, Wind = new(3, 2), Cold = -9, Cloud = .15f };

    private static readonly Vector3 Sled = new(6, 0, -62), Top = new(0, South.Top, -432), Mast = new(6, South.Top, -452);
    private readonly Sea _sea = new(); private Whaleboat? _boat, _other; private Row? _row;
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

    public override Place[] Places() => [new Rough((world, level) =>
    {
        level.Land(South.Height, new(0, -160), 460, stuff: (x, z) => z > -96 ? Stuff.Gravel : Stuff.Snow);
        // The deck of the brig.
        var b = South.Brig; level.Stub(b + new Vector3(-20, -2, -4.4f), b + new Vector3(20, 3.2f, 4.4f), Stuff.Wood); level.Stub(b + new Vector3(-20, 3.2f, 4.2f), b + new Vector3(20, 4.3f, 4.4f), Stuff.Wood); level.Stub(b + new Vector3(-20, 3.2f, -4.4f), b + new Vector3(-8, 4.3f, -4.2f), Stuff.Wood); level.Stub(b + new Vector3(-4, 3.2f, -4.4f), b + new Vector3(20, 4.3f, -4.2f), Stuff.Wood);
        foreach (float x in (ReadOnlySpan<float>)[-9, 7]) level.Stub(b + new Vector3(x - .25f, 3, -.25f), b + new Vector3(x + .25f, 29, .25f), Stuff.Wood);
    }), _sea];

    public override void Set(World world)
    {
        world.Bring(new Person("pabodie", new(6, 3.2f, 259), .5f)); world.Bring(new Person("lake", world.Level.On(-6, -52))); world.Bring(new Person("gedney", world.Level.On(5, -60), 2)); world.Bring(new Person("danforth", world.Level.On(-3, -440)));
        for (int i = 0; i < 6; i++) world.Bring(new Person($"sailor-{i}", new(2 + i, 3.2f, 260)));
        for (int i = 0; i < 12; i++) world.Bring(new Penguin($"penguin-{i}", world.Level.On(-14 + i * 5 % 31, -50 - i * 7 % 19), i)); for (int i = 0; i < 7; i++) world.Bring(new Dog($"dog-{i}", world.Level.On(6 + i % 2, -68 - i * 1.1f)));
    }

    public override void Tick(World world)
    {
        // The men sit on their thwarts and face the stern.
        if (_boat != null) Seat(world, _boat, 0); if (_other != null) Seat(world, _other, 4);
        if (_other != null && _boat != null && _keep != null)
        {
            var (pull, steer, ship) = _other.Pilot(South.Ahead(_other.At, 7)); bool wait = Length(_other.At - _boat.At) > _keep() && _other.At.Z < _boat.At.Z; (_other.Pull, _other.Steer, _other.Shipped) = (wait ? 0 : pull, steer, ship); if (_other.At.Z < -29) _other.Pull = 0; _other.Row(world);
        }
        if (_deep > 0) Deep(world);
        static void Seat(World world, Whaleboat boat, int first) { for (int i = 0; i < 4; i++) if (world.Find<Person>($"sailor-{first + i}") is { } man && boat.Men[i]) { man.Feet = boat.Out(new(-Whaleboat.Side(i) * .28f, -.12f, Whaleboat.Thwarts[i])); man.Yaw = boat.Yaw + MathF.PI; man.Act("row"); } }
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
        if (_sea.Floes.Where(f => !f.Held && f.Radius > 4 && Length(f.At - boat.At) is > 8 and < 34 && Dot(f.At - boat.At, boat.Ahead) > 4).OrderBy(f => Length(f.At - boat.At)).FirstOrDefault() is { } floe) b.Strike(floe); yield return () => Along() > 7.4f;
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
        first.Leave(); second.Leave(); w.Play("", 0); w.Speak(Lines01.Gone); yield return w.After(4); w.Aim("Rest on the oars. Not a sound", boat.At); row.Course = boat.At + boat.Ahead * 40; _deep = 1; w.Say("deep", boat.At - new Vector3(0, 8, 0), strength: 2); yield return () => _deep == 0;
        w.Speak(Lines01.Deep); yield return w.After(2.5f);

        // The barrier answers.
        var fall = new Vector3(-74, 20, South.Edge(-74)); w.Say("calve", fall, Vector3.UnitZ, 3, "barrier"); row.Course = null; w.Play("danger", 1); w.Aim("Bow to the wave!", new Vector3(boat.At.X, 0, -60)); w.Speak(Lines01.Calve); yield return w.After(2); _sea.Surge(MathF.Min(-6, boat.At.Z - 62)); row.Course = new(boat.At.X, 0, -200);
        yield return () => float.IsNaN(_sea.Wave) || _sea.Wave > boat.At.Z - 3; float slant = MathF.Abs(MathF.Sin(boat.Yaw)); if (slant > .55f || boat.Ahead.Z > 0) { boat.Slam(w, boat.Out(new(1, .3f, 0)), new(0, .3f, .9f), 2.2f); boat.Hull.Pour(0, .55f * slant); } w.Say("wave", boat.At, Vector3.UnitZ, 1.5f); yield return w.After(3); row.Course = null;
        w.Aim("Pull hard for the beach", South.Landing); w.Speak(Lines01.Home); var last = Swim(w, "orca-3", boat.At + new Vector3(4, 0, 34)); last.Shadow(boat, 4.5f); int run = w.Tick; bool struck = false; yield return () => { if (!struck && w.Tick - run > 60 * 9 && boat.At.Z > 10) { struck = true; last.Bite(boat, boat.Men[1] ? 1 : 2); } return boat.At.Z < -29 || boat.At.Z < -16 && w.Tick - run > 60 * 12 && MathF.Abs(boat.Speed) < .1f; };
        if (last.Now != Orca.Aim.Gone) last.Leave(); int lost = boat.Men.Count(m => !m); if (lost > 0) w.Know("south.taken"); w.Hero.Feet = South.Landing; w.Be(new Walk(), cut: true); _keep = null;
    }

    // Something passes under the boat. It is forty metres long and makes no sound.
    public Vector3 DeepAt { get; private set; }
    private bool _noise;
    private void Deep(World w)
    {
        _deep += World.Dt; var boat = _boat!; DeepAt = boat.At + new Vector3(-46 + _deep * 7.2f, -7.4f, 26 - _deep * 4.6f); if (boat.Hard && MathF.Abs(boat.Pull) > .1f && !_noise && _deep is > 3 and < 9) { _noise = true; boat.Slam(w, boat.Out(new(-.6f, -.2f, 0)), new(.3f, 1, 0), 1.1f); }
        if (w.Tick % 6 == 0) _sea.Water.Ripples!.Splash(new(DeepAt.X, DeepAt.Z), 6, .035f); if (_deep > 13) _deep = 0;
    }
    public bool DeepNow => _deep > 0;

    // ---- The beach

    /// <summary>What stands on the ice foot, and what the expedition will miss if it goes down with it.</summary>
    private static readonly (string Name, string Text, Vector2 At)[] Loads = [("dynamite", "Lift the dynamite", new(-2.6f, 1.6f)), ("fuel", "Lift the petrol", new(1.8f, 2.4f)), ("rifle", "Lift the rifle case", new(-.6f, 3.2f)), ("food", "Lift the dogs' food", new(3.2f, .4f)), ("rope", "Lift the ropes", new(-3.6f, -.4f))];
    private IEnumerable<Func<bool>> Beach(World w)
    {
        w.Speak(Lines01.Landing); yield return w.After(1);
        foreach (var (name, text, spot) in Loads) { var on = w.Level.Floor(new(-7 + spot.X, 3, -48 + spot.Y)); w.Level.Add(new(name, on + new Vector3(0, .5f, 0), text) { Hold = .4f, Grip = "take" }); }
        foreach (var (load, _, _) in Loads)
        {
            w.Aim("Save the loads from the ice", handle: load); yield return w.Done(load); w.Hero.Held = load; w.Level.Add(new("sledge", w.Level.Floor(Sled with { Y = 5 }) + new Vector3(0, .6f, 0), $"Lash the {load} down") { Hold = .6f, Grip = "pull" }); w.Aim("Save the loads from the ice", handle: "sledge"); yield return w.Done("sledge"); w.Hero.Held = null; w.Know($"load.{load}");
        }
    }

    private static IEnumerable<Func<bool>> Barrier(World w) { w.Speak(Lines01.Barrier); w.Be(new Sledge(Top)); w.Aim("Drive the dogs up the barrier", Top); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Camp(World w) { w.Play("awe", .4f); w.Aim("Raise the wireless mast", Mast); yield return w.Near(Mast, 3); w.Be(new Job("Haul on the rope", Mast + new Vector3(0, 3, 0), 6, "haul")); yield return w.Walking(); w.Speak(Lines01.Mast); w.Rest(); yield return w.Hush(); }
}
