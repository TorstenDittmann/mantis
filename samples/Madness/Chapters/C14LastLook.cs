using Mantis.Rendering;
using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 14, by City, with Flight. Up the ramp of the tower into the evening, over the pass once more, and Danforth looks back.</summary>
internal sealed class LastLook() : Chapter(14, "last", "The Last Look", "The city, the pass, the camp. 26 January 1931")
{
    public override Air Air => new() { SunHeight = 1, SunWay = 203, Dark = .25f, Wind = new(9, 4), Gusts = .5f, Drift = .3f, Cloud = .12f, Cold = -36 };
    public override string[] Packs => [.. DeepFinish.Packs, "c08", "land", Matter.Pack("glacier"), Matter.Pack("clearice"), .. Cockpit.Packs, .. Bagfuls.Packs];

    // The rim of the tower lies 250 m before the plane, which stands where it stood in chapter 8. South is ahead, and there is the pass.
    private static readonly Vector3 Middle = new(Range.Landing.X + 14, Range.Plateau + 50, Range.Landing.Z - 250), Rim = new(0, 0, 0), Plane = new(-14, 9, 250), Gap = Range.Gap - Middle, Rampart = new(16, 0, 155);
    private readonly Cyclopean _walls = new(); private readonly Parked _parked = new(new(Plane.X, Plane.Z)); private float? _mist; private int _looms; private readonly LongStreet _street = new([new(-10, 0, 244), new(27, 0, 186), new(17, 0, 155), new(22, 0, 121), new(12, 0, 90), new(4, 0, 40), new(1, 0, 14)]);
    public override Beat[] Beats { get; } = [new("rim", new(0, 0, 0), 3.14f, Out), new("street", new(8, 5.7f, 70), 3.14f, Out), new("star", new(14, 7.3f, 136), 3.14f, Out, "last.out"), new("engine", Plane + new Vector3(4, 0, -6), 0, Engine, "last.engine"), new("heap", Plane + new Vector3(4, 0, -6), 0, Heap), new("flight", Plane + new Vector3(4, 0, -4), 3.14f, Flight, "last.flown"), new("after", Plane + new Vector3(4, 0, -4), 3.14f, After, "last.told")];
    public override Place[] Places() => [_walls, new Rough((world, level) => Lay(level)), _parked, new Bagfuls(new Vector2(Plane.X, Plane.Z) + Bagfuls.Off, evening: true), _street, new Megalopolis(Middle, new(-110, -90, 110, 330)), new Mountains(Middle, new(-300, -240, 300, 460)), new Cliffs(Gap), new Mouths(Middle), new Follower(() => _mist), new Sticks("sticks"), new Looming(() => _mist, () => _looms), new Speck()];
    private void Lay(Level level)
    {
        level.Land((x, z) => Range.Height(x + Middle.X, z + Middle.Z) - Middle.Y, new(0, 110), 420, 2); Planes.Lay(level, level.On(Plane.X, Plane.Z), 0, PlaneLook.Light); 
        // Something has pushed over two more of its walls since the morning. Whoever runs from the mist runs straight through the star, and not into a corner of it.
        DeadCity.Star(level, _walls, Rampart, thrown: true);
        // What is left of the tower: a broken ring with one gap, and behind it the head of the ramp.
        for (int i = 1; i < 12; i++) { float a = .30f + i * .4731f, b = a + .4731f; Vector2 P(float t) => new(17 * Exact.SinCos(t).Sin, 17 * Exact.SinCos(t).Cos - 7); _walls.Wall(level, level.On, P(a), P(b), 5 + 9 * Masonry.Hash(i, 14, 1), 2.4f, 140 + i, .6f); }
        // Houses to both sides of the way, broken down to their foundations or higher than one can see from below.
        _street.Clear(); for (int side = -1; side <= 1; side += 2) for (int k = 0; k < 9; k++) for (int row = 0; row < 2; row++)
        {
            float H(int n) => Masonry.Hash(k * 2 + row, side, 1400 + n); float wide = 13 + 9 * H(1), deep = 14 + 7 * H(2), near = (side < 0 ? 25 : 34) + row * 27 + 5 * H(3), z = -42 + k * 24 + 5 * H(4); if (z > 70) near += side < 0 ? 12 : 34; float x0 = side < 0 ? -near - wide : near, tall = row == 0 ? 3 + 13 * H(5) * H(5) : 8 + 20 * H(5); var at = level.On(x0 + wide / 2, z + deep / 2); bool visited = side < 0 && k == 6 && row == 0; if (visited) tall = 8.5f; if (row == 0) _street.House(new(x0, at.Y, z), new(x0 + wide, at.Y + tall, z + deep), visited);
            _walls.Add(level, new(x0, at.Y - 4, z), new(x0 + wide, at.Y + tall, z + deep), at.Y, true);
        }
        foreach (var (x, z, broken) in ((float, float, int)[])[(9, 34, 1), (-9, 41, 2), (10, 78, 2), (31, 104, 1)]) _walls.Sheaf(level, level.On(x, z), broken);
    }
    private static readonly Vector3[] Way = [new(4, 0, 40), new(12, 0, 90), new(22, 0, 121), new(17, 0, 155), new(27, 0, 186)];
    private static void Back(World w, Vector3 plane) => w.Aim("Back to the plane", plane, way: [.. Way.Where(p => p.Z > w.Hero.Feet.Z + 2).Select(p => w.Level.On(p.X, p.Z))]);
    public override void Set(World world) { (_mist, _looms) = (null, 0); _parked.Cover(); if (world.Beat.Name is "heap" or "flight" or "after") _parked.Open(); _street.Set(); world.Bring(new Person("danforth", world.Level.On(world.Beat.Feet.X + 2, world.Beat.Feet.Z + 1))).Follow(() => world.Hero.Feet, 2.4f); }
    /// <summary>Where Danforth stops to look at the mountains, and the mist behind them that comes out of the ground.</summary>
    private static readonly Vector2[] Stops = [new(8, 44), new(20, 124)];
    private static IEnumerable<Func<bool>> Out(World w)
    {
        // The way is three beats long, so that nobody walks it twice. Whoever comes from one into the next only goes on.
        var last = (LastLook)w.Chapter; int part = w.Beat.Name switch { "rim" => 0, "street" => 1, _ => 2 }; if (part == 0) w.Speak(Lines14.Out); if (last._mist == null) { w.Play("city", .5f); w.Arms.Give(Weapon.Revolver, 12); w.Arms.Give(Weapon.Flare, 3); } var friend = w.Find<Person>("danforth")!; var plane = w.Level.On(Plane.X + 4, Plane.Z - 6); float mist = last._mist ?? w.Hero.Feet.Z - 34; int stop = part, born = 0, until = 0, looks = 0; Vector3 shape = default; bool held = false;
        Back(w, plane); yield return () =>
        {
            // Whoever was caught before gets a slower one, and while he drags or fights it creeps, near enough to feel it. What was below comes up behind them. It is as fast as a man who walks, and while Danforth looks at it, it rolls up to thirty metres and waits there.
            bool busy = held; foreach (var being in w.Beings) busy |= being is Shed { Foe: true, Dead: false }; float back = MathF.Min(w.Hero.Feet.Z, friend.Feet.Z); mist = MathF.Max(mist + (looks == 0 ? (busy ? back - mist < (held ? 24 : 18) ? 0 : back - mist < 24 ? .4f : 2.4f : (back - mist < 20 ? 1.2f : 2.4f) - .3f * Math.Min(w.Again, 4)) : back - mist > 30 ? 4.5f : 0) * World.Dt, back - 46); if (w.Tick % 50 == 0) w.Say("mist", w.Level.On(friend.Feet.X, mist), Vector3.UnitZ, Math.Clamp(1.4f - (back - mist) / 40, .2f, 1.4f), "mist");
            ((LastLook)w.Chapter)._mist = mist; if (back < mist) { w.Lose("mist"); return true; }
            var side = ((LastLook)w.Chapter)._street; if (!side.Shook && w.Hero.Feet.Z > 27) side.Shake(w); if (!side.Came && stop == 1 && !held && w.Hero.Feet.Z > 66) side.Come(w);
            // As long as it lies up there he cannot look anywhere else. Farther on he goes backwards, so that nothing comes from behind.
            foreach (var cue in w.Heard) if (cue.Name == "looms") (shape, until) = (cue.At + new Vector3(0, 9, 0), w.Tick + 170);
            // Whenever something stands up in the mist he has seen it first, and runs backwards until it is gone.
            bool sees = w.Tick < until; if (!held) { friend.Backs = sees || friend.Feet.Z is > 140 and < 187; friend.Face(side.Visitor is { } there ? () => there : sees ? () => shape : null); }
            if (!held && stop < Stops.Length && friend.Feet.Z > Stops[stop].Y)
            {
                held = true; friend.Backs = false; friend.Stop(); w.Say("stops", friend.Head, default, 1, "danforth");
                // The first time he turns round, before he says a word, and there it stands in the mist. Whoever wonders what he sees, sees it too.
                if (stop > 0) Stands(); else { last._looms = Looming.Now(w.Tick, last._looms); looks = w.Tick + Looming.Seen - (w.Tick - last._looms) % Looming.Turn; friend.Face(() => w.Level.On(w.Hero.Feet.X + Looming.Aside((w.Tick - last._looms) / Looming.Turn), mist - 10) + new Vector3(0, 3, 0)); w.Aim("What is he looking at?", friend.Head); }
            }
            if (looks > 0 && w.Tick >= looks) { looks = 0; Stands(); }
            void Stands()
            {
                int now = stop; friend.Face(() => new(-3000, 900, friend.Feet.Z)); if (now == 0) w.Speak(Lines14.West);
                w.Level.Add(new($"drag-{now}", friend.Feet + new Vector3(0, 1.2f, 0), "Drag him on", x =>
                {
                    // He goes backwards, his eyes on the mountains, until they are out of his mind.
                    x.Say("tear", friend.Head, default, .6f, "danforth"); x.Aim("Drag Danforth away from it", plane, way: [.. Way.Where(p => p.Z > x.Hero.Feet.Z + 2).Select(p => x.Level.On(p.X, p.Z))]);
                    Walk.Pull(x, friend, "drag-on", "Drag him on", 7 + now, y => { held = false; stop++; friend.Face(null).Follow(() => y.Hero.Feet, 1.4f, 4.4f); Back(y, plane); });
                }) { Hold = .5f, Grip = "pull" }); w.Aim("Drag Danforth away from it", handle: $"drag-{now}");
                // Something small is always faster than the rest.
                if (now > 0) for (int i = 0; i < 2; i++) { var shed = w.Bring(new Shed($"stray-{born++}", w.Level.On(friend.Feet.X - 9 + i * 13, friend.Feet.Z - 24))); (shed.Foe, shed.Life, shed.Fierce) = (true, 1, (3.4f - .3f * Math.Min(w.Again, 3), .15f - .025f * Math.Min(w.Again, 3))); }
            }
            if (part < 2) return !held && stop == part + 1 && w.Hero.Feet.Z > (part == 0 ? 66 : 132);
            return !held && stop == Stops.Length && w.Hero.Flat(plane) < 34;
        };
        if (part < 2 && w.Lost == null) yield break; friend.Backs = false; last._mist = null; w.Rest();
    }
    // The engines are cold and covered. Whoever pulls a cover off has no hand free, and each time Danforth tries an engine more of them hear it.
    private static IEnumerable<Func<bool>> Engine(World w)
    {
        w.Arms.Give(Weapon.Rifle, 25); w.Arms.Give(Weapon.Flare, 6); w.Arms.Give(Weapon.Dynamite, 4); w.Play("fight", 1); w.Speak(Lines14.Engine); var parked = ((LastLook)w.Chapter)._parked; int born = 0; string[] names = ["the nose", "the left engine", "the right engine"];
        void Come(float x) { var shed = w.Bring(new Shed($"shed-{born++}", w.Level.On(x, Plane.Z - 46))); (shed.Foe, shed.Life, shed.Fierce) = (true, 1, (4 - .4f * Math.Min(w.Again, 3), .12f - .02f * Math.Min(w.Again, 3))); }
        var off = new Queue<int>(); for (int i = 0; i < 3; i++) { int e = i; w.Level.Add(new($"cover-{i}", parked.Hem(w, i), $"Pull the cover off {names[i]}", x => { parked.Pull(x, e); off.Enqueue(e); }) { Hold = 1.5f, Reach = 2.6f, Grip = "pull" }); }
        for (int i = 0; i < 3; i++) { Come(-44 + i * 21); if (i < 2) yield return w.After(2); }
        for (int done = 0; done < 3; done++)
        {
            if (off.Count == 0) { int next = Enumerable.Range(0, 3).Where(i => !parked.Bare(i)).MinBy(i => w.Hero.Flat(parked.Hem(w, i))); w.Aim("Pull the covers off the engines", handle: $"cover-{next}"); }
            yield return () => off.Count > 0; int bare = off.Dequeue(); yield return w.After(1.4f); parked.Try(w, bare); Come(bare == 2 ? 8 : -48); yield return w.After(1.2f); if (done > 0 && w.Again < 2) Come(bare == 2 ? -40 : 2);
        }
        w.Aim("Keep them away from the plane"); w.MarkFoes(); yield return () => w.Beings.Count(b => b is Shed { Foe: true }) <= 2;
    }
    // The engines are free, and whoever falls from now on does not have to pull the covers off again.
    private static IEnumerable<Func<bool>> Heap(World w)
    {
        var parked = ((LastLook)w.Chapter)._parked; if (w.Arms.Count(Weapon.Dynamite) < 2) w.Arms.Give(Weapon.Dynamite, 2); if (w.Arms.Count(Weapon.Rifle) < 10) w.Arms.Give(Weapon.Rifle, 10);
        // When only a few are left they turn away from him, and more come from both sides that do not look at him either. All of them creep to one place and become one heap.
        w.Rest(); w.Play("dread", 1); var heap = w.Level.On(Plane.X + 3, Plane.Z - 27); foreach (float x in (float[])[-26, -17, 19, 28]) w.Bring(new Shed($"late-{x}", w.Level.On(Plane.X + x, Plane.Z - 38 + MathF.Abs(x) * .3f)));
        foreach (var it in w.Beings) if (it is Shed && !it.Dead) { it.Foe = false; it.Go(4.6f, heap); } int since = w.Tick; yield return () => w.Beings.All(b => b is not Shed || b.Dead || Exact.Length(b.Feet - heap) < 1.6f) || w.Tick - since > 60 * 10;
        w.Beings.RemoveAll(b => b is Shed && !b.Dead); var risen = (Risen)w.Bring(new Risen("risen", heap, 3.14f)); (risen.Life, risen.Foe, risen.Fierce) = (5, true, (1.6f, .27f)); yield return () => risen.Up || risen.Dead; w.Play("fight", 1); w.Aim(w.Arms.Count(Weapon.Dynamite) > 0 ? "Stop it. You still have dynamite" : "Stop it. Shoot when it shows a head"); w.MarkFoes();
        // Whoever has thrown his last stick gets two more, beside the plane. The way there is what they cost.
        var won = w.Won(); int empty = 0; yield return () =>
        {
            if (risen.Dead || w.Arms.Count(Weapon.Dynamite) > 0 || w.Level.Handle("sticks") is { Used: false }) empty = 0; else if (++empty == 60 * 5) { w.Level.Add(new("sticks", w.Level.On(Plane.X + 3.4f, Plane.Z - 3.5f) + new Vector3(0, .03f, 0), "Take two sticks of dynamite", x => { x.Arms.Give(Weapon.Dynamite, 2); x.Aim("Stop it. You still have dynamite"); x.MarkFoes(); }) { Hold = .6f, Reach = 2.4f, Grip = "take" }); w.Aim("Danforth has put more dynamite beside the plane", handle: "sticks"); }
            return won();
        };
        // Nobody flies away from him while he lies in the snow.
        if (w.Find<Person>("danforth") is { Down: true } friend) { w.Aim("Pull Danforth up", handle: "help-danforth"); yield return () => !friend.Down; }
        parked.Try(w, 0); w.Rest(); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Flight(World w)
    {
        foreach (var wait in Flights.Home(w, Plane, Gap)) yield return wait; w.Rest(); yield return w.Hush();
    }
    // Behind the pass it is quiet, and he says what he saw, a few words at a time. Whoever turns round sees an evening.
    private static IEnumerable<Func<bool>> After(World w)
    {
        yield return w.Veil(); w.Blow(w.Coming with { Wind = new(3, 2), Gusts = 0, Drift = 0, Snow = 0, Mist = 0, Cloud = .35f, SunHeight = 2.5f }, 0); var fly = new Fly([Gap + new Vector3(0, 150, 1500), Gap + new Vector3(0, 120, 4200), Gap + new Vector3(0, 60, 14000)]) { Sea = 20000 * .3048f, Ceiling = 7750, Fuel = .12f, Endurance = 1500, Stays = true }; w.Be(fly, cut: true); Flights.Followed(fly, .9f); w.Play("departure", .35f); w.Aim("Fly on"); bool looked = false; int silence = 0;
        foreach (var (wait, line) in ((float, Line)[])[(6, Lines14.Pit), (5, Lines14.Rim), (7, Lines14.Wings), (6, Lines14.Eyes), (8, Lines14.Promise), (6, Lines14.Poem)])
        {
            silence = (int)(wait * 60); yield return () =>
            {
                if (!looked && w.Talk.Now == null && Vector3.Dot(w.Hero.Forward, Vector3.Transform(-Vector3.UnitZ, fly.Plane.Turn)) < -.35f) { looked = true; w.Speak(Lines14.Dont); }
                return w.Talk.Now == null && --silence <= 0;
            };
            w.Speak(line); yield return w.Hush();
        }
        // The engines stop with the picture. What he says last is said in the dark.
        yield return w.After(5); w.Say("silence", w.Hero.Eye); w.Rest(); yield return w.Veil(); w.Be(new Shut(), cut: true); yield return w.After(3); w.Speak(Lines14.Undying); yield return w.Hush(); yield return w.After(3.5f);
    }
}

/// <summary>The mist that came up the ramp and follows whoever leaves. It fills the street from wall to wall, and nothing can be seen in it.</summary>
internal sealed class Follower(Func<float?> front) : Place
{
    private const int Balls = 260;
    private readonly PuffField _puffs = new(Balls, new() { Erosion = .5f, Translucency = .7f, Billows = 2 });
    public override void Lay(World world, Level level) { }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (front() is not { } z) return; float t = sight.Seconds; _puffs.Clear();
        for (int i = 0; i < Balls; i++)
        {
            // Up where the last sun still reaches it, the mist is darker by itself, or it would burn white before the evening sky and hide what stands in it.
            // Every ball rolls over the front: it comes out of the wall high up, sinks before it, and is drawn in again below.
            float H(int n) => Masonry.Hash(i, n, 77); float turn = (t * (.05f + .05f * H(0)) + H(1)) % 1, x = -58 + 122 * H(2), deep = H(3), wide = 10 + 9 * H(4) + 12 * deep;
            float ahead = 5 * MathF.Sin(turn * MathF.PI) + 5 * (Range.Noise(x / 17 + 3, t * .06f) - .5f), high = (4 + 20 * deep) * (1 - turn * turn) + 1.5f, cover = .97f * MathF.Min(1, MathF.Min(turn, 1 - turn) * 6);
            _puffs.Add(new(world.Level.On(x, z - wide * .5f - deep * 26 + ahead) + new Vector3(0, high, 0), wide, Vector3.Lerp(new(.62f, .72f, .66f), new(.86f, .90f, .86f), turn) * Vector3.Lerp(new(.80f), new(.17f, .15f, .22f), Range.Smooth(1.5f, 8, high)), cover, H(5), Wear: .05f + .4f * turn, Height: wide * .75f));
        }
        _puffs.Draw(scene);
    }
}
