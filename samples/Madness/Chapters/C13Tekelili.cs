using System.Numerics;

namespace MantisProject;

/// <summary>
/// Chapter 13, by Shoggoth, with Deep. Four bodies without heads, a mist, a voice. Then the chase, and each part of it asks for something else: run and
/// dodge, read the walls, be quiet among the birds, bring down the roof, and hold the light.
/// </summary>
internal sealed class Tekelili() : Chapter(13, "chase", "Tekeli-li", "Below the city. 26 January 1931")
{
    public override Air Air => new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Cold = 4, Mist = .3f };
    public override string[] Packs => ["masterwork", .. DeepFinish.Packs, Matter.Pack("clearice"), "copies", "c12"];

    private static readonly Vector3 P = BlindBirds.Polished; private const float Dead = 78, Side = 41, North = 3.14159f;
    private static Path Down => Burrows.Down; private static Path Round => Burrows.Round; private static Path Home => Burrows.Home; private static Path Out => Burrows.Out;
    public override Beat[] Beats { get; } =
    [
        new("four", P + new Vector3(0, 0, -5), 0, Four, "chase.four"), new("run", Down.At(Dead - 3), North, Run, "chase.run"), new("signs", Round.At(Round.Length - 7), -.8f, Signs, "chase.signs"),
        new("birds", Home.At(Home.Length - 5), North, Birds, "chase.birds"), new("roof", Out.At(3), North, Roof, "chase.roof"), new("light", Out.At(LastHall.Middle + 1.5f), 0, Light, "chase.away"),
    ];
    public override Place[] Places() => [new Burrows(), new Chase(), new Menagerie("bird")];

    public override void Set(World world)
    {
        (_down, _paces, _lead, _each) = (0, null, null, null); world.Hero.Lit = true; world.Hero.Held = "torch"; world.Arms.Give(Weapon.Revolver, 18); world.Arms.Give(Weapon.Flare, 4);
        ((Person)world.Bring(new Person("danforth", world.Level.Floor(world.Beat.Feet + new Vector3(.9f, .5f, 0))))).Lit = true;
        for (int i = 0; i < 4; i++) { var at = Down.At(Dead + 1.5f + i * 1.7f) + Down.Right(Dead) * (i % 2 * 2.2f - 1.1f); world.Bring(new OldOne($"dead-{i}", world.Level.Floor(at + new Vector3(0, .5f, 0)), i * 1.9f).Act("headless")); }
    }

    private static Person Danforth(World w) => w.Find<Person>("danforth")!;

    // ---- What Danforth does while they run

    // While somebody helps him the thing comes on more slowly, or nobody could.
    private int _down; private (float, float, float)? _paces;
    /// <summary>He runs a few steps ahead on a path, and waits for nobody but the player.</summary>
    private void Lead(World w, Path path, float ahead)
    {
        if (_down != 0) return; var he = Danforth(w); float s = path.Near(he.Feet).S, me = path.Near(w.Hero.Feet).S; he.Go(Math.Clamp(4.2f + (me + ahead - s) * .7f, .5f, 6), Chase.Along(path, s, MathF.Min(path.Length, s + 7), 2));
    }
    /// <summary>He falls. Whoever leaves him there loses him.</summary>
    private void Trip(World w)
    {
        var he = Danforth(w); _down = 1; if (w.Find<Shoggoth>("it") is { } it) { _paces ??= it.Paces; var (near, middle, far) = _paces.Value; it.Paces = (near * .5f, middle * .6f, far * .8f); } he.Stop().Act("fall"); w.Say("fall", he.Feet, Vector3.UnitY, 1, "danforth"); w.Speak(Lines13.Down);
        w.Level.Add(new("friend", he.Feet + new Vector3(0, .6f, 0), "Pull him up", x => { _down = -42; he.Act("kneel").Face(() => x.Hero.Eye); x.Say("pull", he.Head, who: "danforth"); }) { Hold = .4f, Grip = "pull", Reach = 2.8f });
    }
    /// <summary>He never stays behind where the way closes. If the birds have held him up he is at the player's heels again, where nobody was looking.</summary>
    private static void Beside(World w, Path path)
    {
        var he = Danforth(w); float me = path.Near(w.Hero.Feet).S; if (Exact.Length(he.Feet - w.Hero.Feet) < 7) return; float s = MathF.Max(0, me - 2.4f); he.Put(w.Level.Floor(path.At(s) + new Vector3(0, .5f, 0)), (float)w.Hero.Yaw);
    }
    private Path? _lead; private float _ahead; private Func<World, bool>? _each;
    public override void Tick(World w)
    {
        // He falls, turns over and sees who comes. Then he gets up over one knee.
        if (_down > 0 && ++_down == 12) Danforth(w).Act("hurt").Face(() => w.Hero.Eye); else if (_down < 0) { _down++; if (_down == -18) { var on = _lead is { } path ? path.At(MathF.Min(path.Length, path.Near(Danforth(w).Feet).S + 9)) : Danforth(w).Feet; Danforth(w).Act(null).Face(() => on); } if (_down == 0) { Danforth(w).Face(null); if (_paces is { } had && w.Find<Shoggoth>("it") is { } it) it.Paces = had; _paces = null; } }
        if (_lead != null) Lead(w, _lead, _ahead); _each?.Invoke(w);
        for (int i = 0; i < w.Beings.Count; i++) if (w.Beings[i] is Shoggoth it) { if (it.Caught(w)) Chase.Of(w).Take(w, it); else if (_down > 0 && it.Foe && Exact.Length(it.Feet - Danforth(w).Feet) < 2.6f) w.Lose("danforth"); }
    }
    private static Tekelili Me(World w) => (Tekelili)w.Chapter;
    /// <summary>The one that hunts them: the same as in the beat before, or a new one after a fall.</summary>
    private static Shoggoth It(World w, Vector3 at, float yaw, bool anew = false)
    {
        var it = w.Find<Shoggoth>("it"); if (it != null && !anew) return it; if (it != null) w.Beings.Remove(it); return (Shoggoth)w.Bring(new Shoggoth("it", at, yaw));
    }

    // ---- The beats

    private static IEnumerable<Func<bool>> Four(World w)
    {
        var he = Danforth(w); he.Follow(() => w.Hero.Feet, 2); w.Play("dread", .6f); w.Aim("Go down, slowly", Down.At(Dead - 2), way: Chase.Along(Down, 4, Dead - 4)); yield return w.Near(Down.At(12), 4);
        // Something has frightened the birds. They run up past the two and do not care about them.
        for (int i = 0; i < 4; i++) { var bird = w.Bring(new Penguin($"flees-{i}", Down.At(40 + i * 2.5f) + Down.Right(40) * (i % 3 - 1) * 1.3f, 3, true)); bird.Go(3.4f, Chase.Along(Down, 38, 0, 5)); if (i % 2 == 0) w.Say("squawk", bird.Head, default, 1, bird.Id); }
        yield return w.Near(Down.At(30), 4); w.Say("squawk", Down.At(20), default, 1, "flees-1"); yield return w.Near(Down.At(48), 4); w.Say("breath", Down.At(Down.Length - 4), -Down.Way(100), 1, "it"); w.Play("dread", .8f);
        yield return w.Near(Down.At(Dead - 2), 4); w.Play("wrong", 1); var body = w.Find<OldOne>("dead-0")!; w.Level.Add(new("neck", body.Feet + new Vector3(0, .5f, 0), "Hold the light to it") { Hold = .7f, Reach = 3 }); w.Speak(Lines13.Four); w.Aim("Look at them", handle: "neck"); yield return w.Done("neck");
        var wall = Down.At(Dead + 4) + Down.Right(Dead + 4) * 2.1f + new Vector3(0, 1.5f, 0); ((Burrows)w.Level.Places.First(p => p is Burrows)).Dots = new(wall, 1.7f); w.Level.Add(new("dots", wall, "Hold the light to the wall") { Hold = .7f, Reach = 3 }); w.Speak(Lines13.Slime); w.Aim("What is on the wall?", handle: "dots"); yield return w.Done("dots"); w.Rest(); yield return w.Hush();
        // It answers him.
        var it = It(w, Down.At(Down.Length - 2), North); it.Go(2.2f, Chase.Along(Down, Down.Length - 2, Dead, 3)); w.Say("piping", it.Feet, default, 2, "it"); w.Blow(w.Coming with { Mist = .5f }, 5); w.Speak(Lines13.Voice); w.Play("shoggoth", 1);
        he.Stop().Act("frozen"); w.Level.Add(new("friend", he.Head, "Take his arm") { Hold = .35f, Grip = "pull", Reach = 3 }); w.Aim("Get him away from here", handle: "friend"); yield return () => { if (Exact.Length(it.Feet - w.Hero.Feet) < 5) Chase.Of(w).Take(w, it); return w.Done("friend")(); };
    }

    private static IEnumerable<Func<bool>> Run(World w)
    {
        var me = Me(w); w.Be(new Flee()); w.Play("shoggoth", 1); w.Blow(w.Coming with { Mist = .16f }, 0); var it = It(w, Down.At(Dead + 16), North); it.Chase(Chase.Along(Down, Down.Near(it.Feet).S, Dead - 3, 2)); (me._lead, me._ahead) = (Down.Back(), 4); w.Speak(Lines13.Hurt);
        // One of the four came this far.
        w.Bring(new OldOne("dead-round", w.Level.Floor(Round.At(Marks.Dead) + Round.Right(Marks.Dead) * 1.3f + new Vector3(0, .5f, 0)), 1.1f).Act("headless"));
        w.Aim("Run", Down.At(6), way: Chase.Along(Down, Dead - 5, 8)); yield return () => Down.Near(w.Hero.Feet).S < Side + 13;
        // Something comes down the way back, too. There is a hole in the wall.
        var other = (Shoggoth)w.Bring(new Shoggoth("other", Down.At(12), 0)); other.Go(4.6f, Chase.Along(Down, 12, Side - 7, 2)); w.Say("piping", other.Feet, default, 2, "other"); (me._lead, me._ahead) = (Round, 5); w.Aim("Not back! Through the hole", Round.At(Round.Length - 5), way: [Round.At(1), .. Chase.Along(Round, 2, Round.Length - 6)]);
        (float At, string Kind)[] arms = [(24, "low"), (39, "high"), (54, "gap"), (74, "right"), (86, "low"), (92, "high"), (106, "gap"), (113, "left"), (128, "high"), (134, "low")]; foreach (var (at, kind) in arms) Chase.Bar(w, Round, at, kind);
        yield return () => { if (Exact.Length(other.Feet - w.Hero.Feet) < 3) Chase.Of(w).Take(w, other); return Round.Near(w.Hero.Feet) is { S: > 14, Off: < 3 }; }; w.Beings.Remove(other);
        yield return () => Round.Near(w.Hero.Feet).S > 60; me.Trip(w);
        // From here on the arms wait longer before they show themselves.
        yield return () => Round.Near(w.Hero.Feet).S > 82; Chase.Of(w).Early = 10.5f; w.Say("piping", it.Feet, default, 2, "it"); yield return w.Near(Round.At(Round.Length - 6), 3);
    }

    private static IEnumerable<Func<bool>> Signs(World w)
    {
        var me = Me(w); w.Be(new Flee()); w.Play("shoggoth", 1); w.Blow(w.Coming with { Mist = .55f }, 1); var it = It(w, Round.At(Round.Length - 22), 0); if (!it.Foe) it.Chase(Chase.Along(Round, Round.Length - 22, Round.Length - 7, 2)); (me._lead, me._ahead) = (null, 0); Danforth(w).Follow(() => w.Hero.Feet, 1.6f, 5.6f);
        for (int i = 0; i < Burrows.Wrong.Length; i++) { var path = Burrows.Wrong[i]; Chase.Bar(w, path, path.Length * .4f, i % 2 == 0 ? "low" : "high"); Chase.Bar(w, path, path.Length * .66f, i % 2 == 0 ? "left" : "right"); }
        // Birds live where the air is warm. Two stand in each wrong mouth, and whoever comes near drives them deeper into it.
        var birds = new List<(Being Bird, Path Path, float S, float Side)>(); for (int i = 0; i < Burrows.Wrong.Length; i++) for (int k = 0; k < 2; k++) { var path = Burrows.Wrong[i]; float s = 5.2f + k * 1.7f, side = k == 0 ? -.9f : .9f; birds.Add((w.Bring(new Penguin($"mouth-{i}-{k}", w.Level.Floor(path.At(s) + path.Right(s) * side + new Vector3(0, .5f, 0)), i * 2 + k * 1.3f, true)), path, s, side)); }
        var said = new bool[Burrows.Wrong.Length];
        me._each = x => { for (int i = 0; i < said.Length; i++) if (!said[i] && Burrows.Wrong[i].Near(x.Hero.Feet) is { S: > 8, Off: < 2 } && Home.Near(x.Hero.Feet).Off > 3) { said[i] = true; x.Speak(i == 1 ? Lines13.Astray6 : Lines13.Astray); } foreach (var (bird, path, s, side) in birds) { if (!bird.Arrived || path.Near(bird.Feet).S > s + 3 || Exact.Length(bird.Feet - x.Hero.Feet) > 6.5f) continue; bird.Go(3.2f, Chase.Along(path, s, MathF.Min(path.Length - 6, s + 11), 3)); x.Say("squawk", bird.Head, default, 1, bird.Id); } return true; };
        w.Aim("Five points show the way home", Home.At(Home.Length - 5), way: Chase.Along(Home, 0, Home.Length - 6, 3)); w.Riddle(); w.Speak(Lines13.Which); yield return () => Home.Near(w.Hero.Feet) is { S: > 40, Off: < 3 }; w.Say("piping", it.Feet, default, 2, "it"); yield return w.Near(Home.At(Home.Length - 5), 3);
    }

    private static IEnumerable<Func<bool>> Birds(World w)
    {
        // The light goes down. A flock waddles through the cave to the way out, away from what comes, and hides whoever keeps among it. Whoever is loud is found.
        var me = Me(w); (me._lead, me._down) = (null, 0); w.Be(new Flee(true)); w.Blow(w.Coming with { Mist = .34f, Dark = 1 }, 2); w.Speak(Lines13.Birds); w.Play("dread", 1); Danforth(w).Act(null).Face(null).Follow(() => w.Hero.Feet, 1.2f, 3);
        var chase = Chase.Of(w); var flock = (Flock)w.Bring(new Flock("flock", w.Level.Floor(P + new Vector3(3, .5f, -3)), 13) { Ears = 4.5f }); flock.Gather(w); chase.Herd = flock; float gone = 0; bool moves = false;
        // A bird that one pushes runs off, and what it cries is louder than two men who hold their breath.
        Penguin? close = null; var hand = w.Level.Add(new("push", flock.Home, "Push it away", x => { if (close is not { } bird) return; var way = Exact.Direction(x.Hero.Yaw, 0); bird.Go(2.8f, bird.Feet + way * 4, P + new Vector3(way.X > 0 ? 5.5f : -5.5f, 0, way.Z > 0 ? 8 : -9)); x.Say("squawk", bird.Head, way, 1, bird.Id); }) { Again = true, Reach = 1.6f });
        me._each = x =>
        {
            // He does what the player does with his light.
            Danforth(x).Lit = x.Hero.Lit; close = null; float near = 1e9f; foreach (var bird in flock.Birds) if (!bird.Dead && bird.Arrived && Exact.Length(bird.Feet - x.Hero.Feet) is var far && far < near) (close, near) = (bird, far); if (close != null) hand.At = close.Feet + new Vector3(0, .9f, 0);
            // They stop while it is among them, and make room for it.
            if (moves && !flock.Hushed) gone = MathF.Min(1, gone + World.Dt / 22); var home = Exact.Lerp(P + new Vector3(3, 0, -3), P + new Vector3(.8f, 0, 7.5f), gone); if (x.Find<Shoggoth>("it") is { } it && home - it.Feet is var off && Exact.Length(off with { Y = 0 }) is var gap && gap is < 4 and > .1f) home += Exact.Scale(off with { Y = 0 }, (4 - gap) / gap);
            flock.Home = new(Math.Clamp(home.X, P.X - 5, P.X + 5), P.Y, Math.Clamp(home.Z, P.Z - 8, P.Z + 8.5f)); return true;
        };
        var it = It(w, Home.At(Home.Length - 24), North).Rest(); it.Lantern = .055f; w.Say("piping", it.Feet, default, 1, "it"); w.Aim("Put out the light. Hide among the birds", P + new Vector3(2.6f, 0, -2.6f), way: [P + new Vector3(4.6f, 0, -6)]); yield return w.After(1.5f); it.Go(3.4f, Chase.Along(Home, Home.Near(it.Feet).S, Home.Length, 2));
        // It goes past them and stays before the way out. Then it looks elsewhere, and the birds begin to move.
        yield return () => it.Arrived; chase.Prowls = it; yield return () => chase.Looked > Chase.Barred || Out.Near(w.Hero.Feet).S > 6 && Out.Near(w.Hero.Feet).Off < 3;
        moves = true; w.Aim("The way out is not polished. Go with the birds", Out.At(6), way: [P + new Vector3(2.5f, 0, 2), P + new Vector3(1, 0, 8)]);
        yield return w.Near(Out.At(6), 2.5f); chase.Prowls = null; chase.Herd = null; it.Lantern = 0; w.Level.Handles.Remove(hand);
    }

    private static IEnumerable<Func<bool>> Roof(World w)
    {
        var me = Me(w); w.Be(new Flee()); w.Hero.Lit = Danforth(w).Lit = true; me._each = null; w.Blow(w.Coming with { Mist = .35f, Dark = 0 }, 2); w.Play("shoggoth", 1); var chase = Chase.Of(w); var it = It(w, P + new Vector3(0, 0, -5), North); it.Hold(w, 2.2f + 1.1f * Math.Min(w.Again, 4), "surprise"); it.Chase(P + new Vector3(0, 0, 4), Out.At(1), Out.At(3)); w.Say("piping", it.Feet, default, 2, "it"); (me._lead, me._ahead) = (Out, 5); chase.Offer(w); Beside(w, Out); w.Speak(Lines13.Roof);
        for (int i = 0; i < 3 && chase.Shut < 0; i++)
        {
            int k = i; float s = Burrows.Arches[k]; w.Aim(k == 0 ? "The roof is cracked. Bring it down behind you" : "There is another arch", handle: $"arch-{k}"); yield return () => w.Done($"arch-{k}")() || chase.Shut >= 0 || Out.Near(w.Hero.Feet).S > s + 7; if (chase.Shut >= 0) break;
            w.Aim("Away from it!", Out.At(s + 14), way: Chase.Along(Out, s, s + 12)); int since = w.Tick; yield return () => chase.Shut >= 0 || w.Tick - since > chase.Fuse * 60 + 30 || Out.Near(w.Hero.Feet).S > s + 15;
        }
        if (chase.Shut is int kept and >= 0)
        {
            // Quiet. Then something throws itself against the stones, and the second time it looks through. Who does not wait for that may run on.
            float at = Burrows.Arches[kept]; var heap = Chase.Arch(kept) + new Vector3(0, CrackedRoof.GapHigh, 0); var friend = Danforth(w); me._lead = null; friend.Stop().Face(() => heap); w.Play("dread", 1);
            // He holds the light on the stones from where the dust ends. Nearer than that one sees nothing.
            w.Level.Add(new("heap", heap, "Hold the light on the stones") { Hold = 2, Reach = 8.5f }); w.Aim("Listen", handle: "heap");
            yield return () => w.Tick - chase.Down[kept] > (CrackedRoof.Pushes[1] + 1.5f) * 60 || Out.Near(w.Hero.Feet).S > at + 19; me._lead = Out; w.Play("shoggoth", .5f);
        }
        w.Aim("On, up to the vault", Out.At(LastHall.Middle + 2), way: Chase.Along(Out, Out.Near(w.Hero.Feet).S, LastHall.Middle + 1)); yield return () => Out.Near(w.Hero.Feet).S > LastHall.Middle;
    }

    private static IEnumerable<Func<bool>> Light(World w)
    {
        // It is quiet for a breath. Then it comes, and there is nothing left but the light.
        var me = Me(w); w.Be(new Flee()); w.Blow(w.Coming with { Mist = .12f }, 3); w.Play("dread", 1); var he = Danforth(w); (me._lead, me._down) = (null, 0); Beside(w, Out); he.Stop().Act("frozen"); float s = Burrows.Arches[2] + 4.5f; var chase = Chase.Of(w);
        // A fuse may still burn at the last arch. If its stones lie between them, it throws itself against them, and at last it comes through.
        yield return () => !chase.Burns(2); bool shut = chase.Down[2] >= 0; if (shut) chase.Shut = 2; int came = w.Tick; var it = It(w, Out.At(s - 15), North, true); it.Go(4, Chase.Along(Out, s - 15, shut ? Burrows.Arches[2] - 6 : s - 3, 2)); w.Say("piping", it.Feet, default, 2, "it");
        w.Level.Add(new("friend", he.Head, "Make him look", x => he.Act("shine").Face(() => it.Feet)) { Hold = .35f, Grip = "pull", Reach = 3 }); w.Aim("Both torches on it", handle: "friend"); int since = w.Tick; yield return () => w.Done("friend")() || w.Tick - since > 420; bool both = w.Done("friend")(); w.Level.Handles.RemoveAll(h => h.Id == "friend");
        if (shut) { yield return () => w.Tick - came > 330 && w.Tick - chase.Down[2] >= 456; chase.Break(w); it.Act("hunt"); it.Go(6, Out.At(s - 3)); yield return w.After(.8f); }
        w.Speak(Lines13.Torches); it.Stop(); it.Eyes = .7f; var dazzle = new Dazzle(it, both ? he : null); w.Be(dazzle); w.Aim("Keep the light on its eyes"); w.Mark(_ => [it.Head]); LastHall.Up.Mend(); yield return () => { LastHall.Up.Step(w, it); return dazzle.Blind >= 1; };
        w.Say("burst", it.Head, default, 3, "it"); it.Act("burst"); yield return w.After(1.1f); it.Glare = 0; w.Be(new Flee()); w.Speak(Lines13.Look, Lines13.Subway); w.Aim("Run", Out.At(Out.Length - 8), way: Chase.Along(Out, s + 4, Out.Length - 6)); (me._lead, me._ahead) = (Out, 4); it.Chase(Out.At(s)); it.Paces = (3.4f, 4.2f, 5.5f); it.Hold(w, 3.5f, "light");
        yield return w.Near(Out.At(Out.Length - 8), 2.5f); w.Beings.Remove(it); me._lead = null; w.Rest(); w.Play("grief", .3f); yield return w.Hush();
    }
}
