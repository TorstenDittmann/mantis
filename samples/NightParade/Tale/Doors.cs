using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

using Now = Parade.Now;
using Kind = Parade.Kind;
using Walker = Parade.Walker;

/// <summary>
/// Whoever has walked along and never taken the lantern comes with all of them into the street of Momiji, at four in the morning. They stop before each door. Before those that somebody opens stands a bowl of rice,
/// and a bowl is all they want: one of them goes there, bows, eats, and they go on. At the others they knock three times, and then they push. One can lean against such a door while they push, and get one's breath back while they do not.
/// Or one looks at what the people do who have never had any trouble. Granny Suma always cooks for eight. Whoever carries one of her bowls to another step before they come has no door to hold there.
/// Whom one has helped on this island opens by themselves, and nobody says so. A door that they push open is a house that stands empty in the morning.
/// Facts: "parade.end" = town, "street.lost" and "street.fed" the numbers of the houses.
/// </summary>
internal static class Doors
{
    private const float From = -44, Walks = 1.05f, Near = 1.35f; private const int Pushes = 170, Rests = 110, Times = 4, First = 200;

    private sealed class House(int number, string[] who)
    {
        public readonly int Number = number; public readonly string[] Who = who; public Vector3 At, Out; public float U, V;
        /// <summary>Whether somebody in there opens by themselves, how many full bowls stand on the step, and how many empty ones.</summary>
        public bool Opens; public int Bowls, Empty;
        /// <summary>Who has come out of the row to this door, since when he stands there, and how far he has pushed it open.</summary>
        public Walker? Guest; public int Stands = -1, Eats; public float Pushed, PushedBefore; public bool Held, Lost, Done;
        public bool Presses => Stands >= First && (Stands - First) % (Pushes + Rests) < Pushes && Eats == 0 && !Done;
    }
    private sealed class Sleeper { public string Id = ""; public Vector3 Feet, Before, Ahead; public float Back, Side; public int Since; }
    private sealed class Street
    {
        public readonly House[] All = [.. Homes_.Select(h => { var home = new House(h.Number, h.Who); (home.At, home.Out) = Step(h.Number); home.U = Dot(home.At - Wake.On(0, 0), Wake.Along); home.V = Dot(home.At - Wake.On(0, 0), Right(Wake.Along)); return home; })];
        public float S = From, V; public int Stop, Ticks, Ends; public bool Carries, Tired; public float Strength = 1; public int Holding, Took = 999, Knocked; public readonly List<Sleeper> Along = [];
    }
    private static readonly ConditionalWeakTable<Now, Street> Games = [];
    private static readonly (int Number, string[] Who)[] Homes_ = [(22, ["genzo"]), (24, ["jinbei", "wife", "kichi"]), (14, ["gonta", "sada"]), (23, ["suma"]), (15, ["otama"]), (31, ["tadasuke", "chiyo"])];
    private static readonly int[][] Stops = [[22], [24, 14], [23, 15], [31]]; private static readonly int[] Guests = [5, 23, 6, 4, 12, 16];
    internal static (Vector3 At, Vector3 Out) Step(int number) => number == 31 ? (Ground.On(Town.Head + Scale(Town.Out(false), .35f)), Town.Out(false)) : Momiji.Doors.First(d => d.House == number) is var d ? (d.At, d.Out) : default;
    /// <summary>Down the middle of the street, and round the old maple where it ends.</summary>
    internal static Vector3 On(float s, float side = 0) { float off = MathF.Abs(s - Maple.Value) / 8.5f, round = off < 1 ? Easing.Smooth(1 - off) : 0; return Wake.On(s, .35f + side + 3.7f * round); }
    private static readonly Lazy<float> Maple = new(() => Dot(Island.Isle.Of("momiji").At - Wake.On(0, 0), Wake.Along));

    /// <summary>Whom one has helped. Nobody says it, and one sees it only by the bowl.</summary>
    private static bool Friendly(ProjectGame w, int number) => number switch
    {
        23 => true, 22 => w.Fact("ground") != "", 24 => w.Fact("hunt.ape") == "settled", 14 => w.Fact("hunt.mill") == "settled", 15 => w.Fact("otama") is "told" or "quiet", 31 => w.Fact("seal.given") == "board" || w.Fact("oyuki.home") == "headman", _ => false
    };

    internal static IEnumerable<Func<bool>> Step(ProjectGame w)
    {
        Parade.Forget(w); var n = Parade.Of(w); n.Row = 6; n.Lid = n.LidBefore = 1; n.Ticks = 90; w.Hour = 4.05f; w.Hunter.Lamp.Lit = false; foreach (string f in (string[])["street.lost", "street.fed", "parade.end"]) w.Facts.Remove(f);
        var l = new Street(); Games.AddOrUpdate(n, l); foreach (var home in l.All) if (home.Opens = Friendly(w, home.Number)) { home.Bowls = home.Number == 23 ? 4 : 1; w.Facts["door." + home.Number] = "ajar"; }
        n.All = [.. Reading.Members(w)]; int k = 0; foreach (var a in n.All) { (a.Back_, a.Side_) = (k / 2 * 1.05f + (k % 2) * .35f, (k % 2 == 0 ? -1 : 1) * (a.Kind == Kind.Doll ? .45f : .78f + .1f * (a.Seed % 3))); k++; a.Feet = a.Before = On(l.S - a.Back_, a.Side_); a.Ahead = Wake.Along; }
        var h = w.Hunter; h.Feet = h.FeetBefore = On(-9.5f, 0); h.Face(On(From, 0) + new Vector3(0, 1.4f, 0)); w.Dog.Place(On(-8.4f, 1.0f), Hounds.Dogs.Heel); w.Cue("knock-gate", On(From), .5f);
        yield return () => l.Stop >= Stops.Length;
        // That was the last door. All of them bow to the street, and then they are gone.
        yield return () => ++l.Ends > 330; n.Shuts = true; w.Cue("lamp-out", w.Hunter.Eyes, .6f); int t = 0; yield return () => ++t > 70;
        w.Facts["street.lost"] = string.Join(",", l.All.Where(x => x.Lost).Select(x => x.Number)); w.Facts["street.fed"] = string.Join(",", l.All.Where(x => x.Empty > 0).Select(x => x.Number)); foreach (var x in l.All) w.Facts.Remove("door." + x.Number); w.Facts["parade.end"] = "town"; w.Hour = 6.6f; w.Finish(Verdict.None);
    }

    /// <summary>How far a door stands open just now, for the picture of the street. Less than nothing if this is not the night for it.</summary>
    internal static float Width(ProjectGame w, int house)
    {
        if (w.Running is not Parade || Parade.Of(w) is not { Row: 6 } n || !Games.TryGetValue(n, out var l) || Array.Find(l.All, x => x.Number == house) is not { } home) return -1; if (home.Lost) return .78f; if (home.Opens) return -1;
        return .34f * home.Pushed + (home.Presses ? .006f * MathF.Max(0, MathF.Sin(w.Tick * .9f)) : 0);
    }
    /// <summary>Whether the lamp of a house is out, in this night or on the morning after.</summary>
    internal static bool Dark(ProjectGame w, int house) => w.Running is Parade ? Parade.Of(w) is { Row: 6 } n && Games.TryGetValue(n, out var l) && l.All.Any(x => x.Number == house && x.Lost) : Lost(w, house);
    internal static bool Lost(ProjectGame w, int house) => w.Fact("street.lost") is { Length: > 0 } all && all.Split(',').Contains(house.ToString());
    internal static bool Gone(ProjectGame w, string id) => w.Running is not Parade && w.Fact("street.lost") != "" && Homes_.Any(h => h.Who.Contains(id) && Lost(w, h.Number));

    // ---------------------------------------------------------------- what happens

    internal static void Tick(ProjectGame w, Now n)
    {
        if (!Games.TryGetValue(n, out var l)) return; l.Ticks++; l.Took++; n.DoubtBefore = n.Doubt; var h = w.Hunter;
        foreach (var a in n.All) (a.Before, a.WentBefore, a.LooksBefore, a.LiftsBefore, a.BowsBefore) = (a.Feet, a.Went, a.Looks, a.Lifts, a.Bows); foreach (var x in l.All) x.PushedBefore = x.Pushed;
        // They go to the next door, and stand there until everybody has come back into the row.
        var stop = l.Stop < Stops.Length ? l.All.Where(x => Stops[l.Stop].Contains(x.Number)).ToArray() : []; float to = stop.Length > 0 ? MathF.Min(35.2f, stop.Average(x => x.U) + 2.6f) : l.S; bool there = l.S >= to - .02f; float want = there ? 0 : Math.Clamp((to - l.S) * 1.2f, .12f, Walks); l.V += Math.Clamp(want - l.V, -.03f, .02f); if (!there) l.S = MathF.Min(to, l.S + l.V / 60); n.V = l.V;
        n.Lift += ((there ? 1 : 0) - n.Lift) * .05f; bool bows = l.Stop >= Stops.Length && l.Ends > 60; bool falls = l.V > .4f && w.Tick % 40 == 0; int turn = (int)(w.Tick / 40);
        for (int i = 0; i < n.All.Length; i++)
        {
            var a = n.All[i]; if (l.All.Any(x => x.Guest == a)) continue; var goal = On(l.S - a.Back_, a.Side_); Go(a, goal, Walks * 1.7f); if (Far(a.Feet, goal) < .3f) a.Ahead = Turn(a.Ahead, Wake.Along, .05f); a.Lifts = a.Kind == Kind.Lamp ? n.Lift : a.Kind == Kind.Kasa ? Hops(w, a) : 0; a.Bows += ((bows ? .9f : 0) - a.Bows) * .04f; a.Looks *= .95f;
            if (falls && (a.Seed + turn) % 3 == 0) w.Cue(Sound(a), a.Feet, .4f);
        }
        if (there && stop.Length > 0) { foreach (var x in stop) Visits(w, n, l, x); if (stop.All(x => x.Done && x.Guest == null)) l.Stop++; }
        Hold(w, l); foreach (var s in l.Along) { s.Before = s.Feet; s.Since++; var goal = On(l.S - 13.2f - s.Back, s.Side); var way = Flat(goal - s.Feet); if (s.Since > 50 && Length(way) > .05f) { s.Ahead = Turn(s.Ahead, Unit(way), .06f); s.Feet = Ground.On(s.Feet + Scale(Unit(way), MathF.Min(Length(way), 1.15f / 60))); } else if (s.Since > 200) s.Ahead = Turn(s.Ahead, Wake.Along, .04f); }
        w.Hour = 4.05f + .9f * Math.Clamp((l.S - From) / (36 - From), 0, 1);
    }
    private static string Sound(Walker a) => a.Kind switch { Kind.Kasa => "comes-kasa", Kind.Kappa => "comes-kappa", Kind.Wet => "comes-wet", Kind.Armour => "comes-iron", Kind.Doll => "comes-doll", Kind.Lamp => "comes-lamp", _ => "comes-straw" };
    private static float Hops(ProjectGame w, Walker a) { float u = (w.Tick + a.Seed * 5) % 34 / 34f; return .30f * 4 * u * (1 - u) * MathF.Min(1, Far(a.Feet, a.Before) * 60); }
    private static bool Go(Walker a, Vector3 to, float pace) { var way = Flat(to - a.Feet); float far = Length(way), step = MathF.Min(far, pace / 60 * Math.Clamp(far * 2, .15f, 1)); if (far > 9) { a.Feet = a.Before = to; return true; } if (far > .04f) { a.Feet = Ground.On(a.Feet + Scale(Unit(way), step)); a.Went += step; if (far > .3f) a.Ahead = Turn(a.Ahead, Unit(way), .08f); } return far < .12f; }

    /// <summary>One of them goes to the door. What stands on the step is enough for him. If nothing stands there he knocks three times, and then he leans on it, four times, with a pause in between.</summary>
    private static void Visits(ProjectGame w, Now n, Street l, House x)
    {
        if (x.Done && x.Guest == null) return; if (x.Guest == null) { int seed = Guests[Array.IndexOf(Homes_.Select(o => o.Number).ToArray(), x.Number)]; x.Guest = n.All.FirstOrDefault(a => a.Seed == seed) ?? n.All.First(a => a.Seed == 10); } var a = x.Guest!; if (a.Kind == Kind.Kasa) a.Lifts = Hops(w, a);
        if (x.Done) { if (Go(a, On(l.S - a.Back_, a.Side_), 1.5f)) x.Guest = null; a.Bows *= .94f; return; }
        // He leaves room for whoever leans against the door.
        var step = Ground.On(x.At + Scale(x.Out, x.Held && x.Eats == 0 ? .95f : .55f)); if (x.Stands < 0) { if (Go(a, step, 1.3f)) x.Stands = 0; return; } Go(a, step, .8f); a.Ahead = Turn(a.Ahead, Scale(x.Out, -1), .08f); var door = x.At + new Vector3(0, 1.2f, 0) - Scale(x.Out, .4f); x.Stands++;
        int since = x.Stands - First, phase = since % (Pushes + Rests), time = since / (Pushes + Rests);
        if (x.Eats > 0)
        {
            x.Eats++; a.Bows += ((x.Eats < 190 ? 1 : 0) - a.Bows) * .05f; if (x.Eats == 90) { x.Bowls--; x.Empty++; w.Cue("gulp", a.Feet + new Vector3(0, .6f, 0), .6f); } if (x.Eats == 180) w.Cue("cup", x.At, .7f); if (x.Eats > 250) x.Done = true; if (x.Pushed > 0) x.Pushed = MathF.Max(0, x.Pushed - .006f); return;
        }
        // He looks down before he knocks, and each time that he gets his breath back.
        if (x.Bowls > 0 && !x.Presses && x.Stands > 25) { x.Eats = 1; return; }
        if (since < 0) { if (x.Stands == 45) { w.Cue("knock", door, 1); l.Knocked++; } if (x.Stands == 130) w.Cue("knock", door, 1.2f); return; }
        if (time >= Times) { x.Done = true; w.Cue("sigh", a.Feet + new Vector3(0, 1, 0), .5f); return; }
        a.Bows += ((x.Presses ? .45f : 0) - a.Bows) * .08f; if (phase == 0) w.Cue("bar-knock", door, 1); if (!x.Presses) return; if (phase % 34 == 17) w.Cue("wood", door, x.Held ? .5f : .9f);
        x.Pushed = Math.Clamp(x.Pushed + (x.Held ? -.0030f : .0046f), 0, 1); if (x.Pushed < 1) return;
        // It is open. The lamp goes out, and whoever lives there comes out as if somebody had called them.
        x.Lost = x.Done = true; x.Held = false; w.Cue("door", door, 1.2f); w.Cue("lamp-out", door, .8f); int k = l.Along.Count; foreach (string id in x.Who) { l.Along.Add(new() { Id = id, Feet = x.At - Scale(x.Out, .1f), Before = x.At - Scale(x.Out, .1f), Ahead = x.Out, Back = k / 2 * 1.0f, Side = k % 2 == 0 ? -.5f : .5f, Since = -(k - l.Along.Count + 1) * 60 }); k++; }
    }

    /// <summary>Whoever leans against a door for too long has no arms left for it. It comes back while one does not lean.</summary>
    private static void Hold(ProjectGame w, Street l)
    {
        var h = w.Hunter; House? mine = null; if (l.Holding > 0 && !l.Carries) mine = l.All.Where(x => !x.Opens && !x.Done && Far(h.Feet, x.At) < Near && Dot(h.Ahead, x.Out) < -.2f).MinBy(x => Far(h.Feet, x.At)); l.Holding = Math.Max(0, l.Holding - 1);
        foreach (var x in l.All) x.Held = x == mine && !l.Tired; if (mine != null) l.Strength -= mine.Presses ? 1 / 240f : 1 / 400f; else l.Strength += 1 / 210f; if (l.Tired && mine != null) l.Strength += 1 / 150f; l.Strength = Math.Clamp(l.Strength, 0, 1); if (l.Strength <= 0 && !l.Tired) { l.Tired = true; w.Cue("breath", h.Eyes, 1); } else if (l.Strength > .3f) l.Tired = false;
    }

    internal static void Hands(ProjectGame w, Now n, PlayerCommand input) { if (Games.TryGetValue(n, out var l) && (input.Held & Interact) != 0) l.Holding = 2; }

    internal static IEnumerable<Handle> Handles(ProjectGame w, Now n)
    {
        if (!Games.TryGetValue(n, out var l) || n.Shuts) yield break; var h = w.Hunter;
        foreach (var x in l.All)
        {
            if (x.Lost || Far(h.Feet, x.At) > 2.4f) continue; var step = Slot(x, 1) + new Vector3(0, .08f, 0);
            if (l.Carries && (x.Bowls == 0 || x.Number == 23)) yield return new("street.put." + x.Number, step, "Put the bowl down", g => { l.Carries = false; l.Took = 0; x.Bowls++; g.Cue("cup", step, .6f); }) { Reach = 2.3f };
            else if (!l.Carries && x.Bowls > 0 && x.Eats == 0) yield return new("street.take." + x.Number, step, "Take a bowl", g => { l.Carries = true; l.Took = 0; x.Bowls--; g.Cue("cup", step, .5f); }) { Reach = 2.3f };
            else if (!l.Carries && !x.Opens && !x.Done && x.Bowls == 0) yield return new("street.hold." + x.Number, x.At + new Vector3(0, 1.25f, 0) - Scale(x.Out, .42f), "Hold it shut", _ => { }) { Reach = 2.3f };
        }
    }

    internal static string Tell(ProjectGame w) => w.Running is Parade && Games.TryGetValue(Parade.Of(w), out var l) ? $"s {l.S:0.0} stop {l.Stop} arms {l.Strength:0.0} bowl {l.Carries} " + string.Join(" ", l.All.Select(x => $"{x.Number}:{x.Bowls}/{x.Pushed:0.0}{(x.Done ? "d" : "")}{(x.Lost ? "L" : "")}")) : "";

    // ---------------------------------------------------------------- the picture

    private static readonly Homes.House Candle = new("street-candle", (m, _, _) => m.Tube(Looks.Cake, [new(0, 0, 0), new(0, .135f, 0)], _ => .011f, new(1.0f, .92f, .78f), 10, null, 0, true), .2f), Full = new("street-rice", (m, _, _) => Things.Rice(m, false), .2f), Eaten = new("street-eaten", (m, _, _) => Things.Eaten(m), .2f), Over = new("street-over", (m, _, _) => Things.Put(m, new(0, .06f, 0), 0, q => Things.Bowl(q, Looks.Bowl, .062f, .058f), MathF.PI), .2f);
    private static Vector3 Slot(House x, int i) => Ground.On(x.At + Scale(Right(x.Out), x.Number == 23 ? (i - 1.5f) * .20f : i * .20f) + Scale(x.Out, .40f));
    private static readonly Blade.Limbs Arms = new();

    internal static void Draw(ProjectGame w, Now n, Canvas canvas)
    {
        if (!Games.TryGetValue(n, out var l)) return;
        foreach (var x in l.All) { if (!canvas.Sees(x.At, 1, 40)) continue; for (int i = 0; i < x.Bowls + x.Empty; i++) (i < x.Empty ? Eaten : Full).Draw(canvas, Matrix4x4.CreateTranslation(Slot(x, i)), copy: x.Number * 8 + i); Flame(canvas, x); }
        foreach (var s in l.Along) Folk.People.Draw(canvas, new(s.Id, canvas.Between(s.Before, s.Feet), s.Ahead, null, Bow: .16f, Asleep: false, Barefoot: true, Speed: Far(s.Before, s.Feet) * 60, Idles: false));
    }
    /// <summary>Whoever puts out a bowl puts a light beside it, so that nobody treads on it.</summary>
    private static void Flame(Canvas canvas, House x)
    {
        if (!x.Opens) return; var at = Ground.On(x.At + Scale(Right(x.Out), x.Number == 23 ? .52f : .26f) + Scale(x.Out, .34f)); Candle.Draw(canvas, Matrix4x4.CreateTranslation(at)); float beat = Skies.Candle.Flicker(canvas.Time + x.Number); var fire = at + new Vector3(0, .150f, 0);
        canvas.Glow(Matrix4x4.CreateScale(.006f, .017f * beat, .006f) * Matrix4x4.CreateTranslation(fire)); if (Vector3.Distance(canvas.Eye, at) < 45) canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, .03f, 0), new Vector3(1, .56f, .24f) * .13f * beat, 3.2f) with { Scatter = .3f });
    }
    /// <summary>On the morning after the washed bowls stand on the steps, with the bottom up.</summary>
    /// <summary>In the days after, an umbrella dries before a door behind which nobody has one.</summary>
    internal static void Dries(ProjectGame w, Canvas canvas)
    {
        var (at, out_) = Step(24); at = Ground.On(at + Scale(out_, .85f) + Scale(Right(out_), 1.1f)); if (!canvas.Sees(at, 1, 60)) return;
        var place = Matrix4x4.CreateRotationX(1.02f) * Matrix4x4.CreateRotationY(MathF.Atan2(out_.X, out_.Z) + .4f) * Matrix4x4.CreateTranslation(at + new Vector3(0, .42f, 0)); Instance[] one = [new(place, new(.52f, .10f, .06f, 1))]; Coast.Workshop.Open[0].Many(canvas, one, "dries", RenderPass.Both); Coast.Workshop.Under.Many(canvas, [new(place, Vector4.One)], "dries"); Coast.Workshop.Handle.Many(canvas, [new(place, Vector4.One)], "dries");
    }
    internal static void Washed(ProjectGame w, Canvas canvas) { foreach (string house in w.Fact("street.fed").Split(',')) if (int.TryParse(house, out int number) && Step(number) is var (at, out_) && canvas.Sees(at, 1, 40)) Over.Draw(canvas, Matrix4x4.CreateTranslation(Ground.On(at + Scale(out_, .40f))), copy: number); }

    /// <summary>A bowl in both hands, or both hands flat against a door.</summary>
    internal static bool Holds(Canvas canvas, ProjectGame w, Blade.Limbs limbs, in Matrix4x4 eyes)
    {
        if (w.Running is not Parade || Parade.Of(w) is not { Row: 6 } n || !Games.TryGetValue(n, out var l)) return false; var held = Array.Find(l.All, x => x.Held); float time = canvas.Time; if (!l.Carries && held == null) return false;
        if (l.Carries)
        {
            float t = Easing.Smooth(Math.Clamp((l.Took + canvas.Blend) / 22f, 0, 1)); var at = new Vector3(0, -.20f + .004f * MathF.Sin(time * 1.7f), -.40f) + new Vector3(0, -.22f, .06f) * (1 - t); int k = 0; foreach (var mesh in Full.Near) canvas.Scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(at) * eyes, Vector4.One)]) { FirstPerson = true, Layers = 1 | Blade.Limbs.Layer, Id = "street-bowl" + k++ });
            // It lies in the palms, and the thumbs are over its rim.
            var right = at + new Vector3(.070f, .012f, .035f); limbs.Right = (right, Blade.Limbs.Facing(new(-.35f, .10f, -.9f), new(.75f, -.62f, .1f)), Blade.Curls.Of("loose"), 1); limbs.Hand = limbs.Right;
        }
        else
        {
            float push = held!.Presses ? (.010f + .016f * (1 - l.Strength)) * MathF.Sin(time * 23) : 0; var palm = new Vector3(.17f, -.10f + push * .4f, -.46f + push); limbs.Right = (palm, Blade.Limbs.Facing(new(-.12f, .98f, -.12f), new(0, .10f, 1)), Blade.Curls.Of("flat"), 1); limbs.Hand = limbs.Right;
        }
        limbs.Bare = true; limbs.Twist = 0; limbs.Shoulders = new(0, -.30f, .06f); limbs.Wide = .06f; limbs.Wring = limbs.Off = limbs.Over = limbs.Falls = 0; limbs.Inside = limbs.Sticks = false; limbs.Draw(canvas.Scene, Blade.Strokes.Low, eyes); (limbs.Right, limbs.Hand, limbs.Bare, limbs.Wide) = (null, null, false, 0); return true;
    }

    // ---------------------------------------------------------------- the pilot

    internal static (Vector3 At, Vector3 To) Begins => (On(-9.5f), On(From));
    /// <summary>A good player sees the four bowls at one door and carries three of them to where nothing stands. A middling one runs from door to door and holds. Without any skill one only looks.</summary>
    /// <summary>What one does here, for <see cref="Goals"/>: a bowl from where there are two to where there is none, and a hand on the door that somebody pushes at.</summary>
    internal static (string Do, Vector3? At) Next(ProjectGame w, Now n)
    {
        if (!Games.TryGetValue(n, out var l)) return ("Go from door to door", null); var bare = l.All.Where(x => !x.Opens && !x.Done && x.Bowls == 0 && !x.Lost).OrderBy(x => Array.FindIndex(Stops, s => s.Contains(x.Number))).ToArray(); if (bare.Length == 0) return ("Stay in the street until they have gone by", null); var suma = l.All.First(x => x.Number == 23);
        if (l.Carries) return ("[look] Put the bowl down before the shut door", Slot(bare[0], 1) + new Vector3(0, .08f, 0)); if (bare.FirstOrDefault(x => x.Presses) is { } pushed) return ("[look] Hold this door shut", pushed.At + new Vector3(0, 1.25f, 0) - Scale(pushed.Out, .42f));
        if (suma.Bowls > 1) return ("[look] Take a bowl from Granny Suma’s step", Slot(suma, 1) + new Vector3(0, .08f, 0)); return ("[look] Hold this door shut", bare[0].At + new Vector3(0, 1.25f, 0) - Scale(bare[0].Out, .42f));
    }
    internal static PlayerCommand Guide(ProjectGame w, Now n, Func<Vector3, PlayerCommand, PlayerCommand> look, float skill)
    {
        if (!Games.TryGetValue(n, out var l) || skill < .1f) return default; var h = w.Hunter; PlayerCommand To(Vector3 at, float near, Vector3 sees, PlayerButtons press)
        {
            float far = Far(h.Feet, at); if (far < near) return look(sees, new(Held: press, Pressed: press != default && n.Ticks % 12 == 0 ? press : default)); var mid = MathF.Abs(Dot(at - h.Feet, Wake.Along)) > 2.5f ? On(Dot(h.Feet - Wake.On(0, 0), Wake.Along) + MathF.Sign(Dot(at - h.Feet, Wake.Along)) * 2.2f, 1.9f * (Dot(h.Feet - Wake.On(0, 0), Right(Wake.Along)) > .35f ? 1 : -1)) : at; return look(mid with { Y = h.Eyes.Y - .3f }, new(MoveY: 1, Held: far > 3 ? Sprint : default));
        }
        var bare = l.All.Where(x => !x.Opens && !x.Done && x.Bowls == 0 && !x.Lost).OrderBy(x => Array.FindIndex(Stops, s => s.Contains(x.Number))).ToArray(); var suma = l.All.First(x => x.Number == 23);
        if (skill > .6f)
        {
            if (l.Carries && bare.Length > 0) { bool offers = w.Offer?.Id == "street.put." + bare[0].Number; return To(bare[0].At + Scale(bare[0].Out, .8f), .7f, Slot(bare[0], 1) + new Vector3(0, .08f, 0), offers ? Interact : default); }
            if (!l.Carries && suma.Bowls > 1 && bare.Length > 0) { bool offers = w.Offer?.Id == "street.take.23"; return To(suma.At + Scale(suma.Out, .8f), .7f, Slot(suma, 1) + new Vector3(0, .08f, 0), offers ? Interact : default); }
        }
        var first = bare.Where(x => x.Stands >= 0).MaxBy(x => x.Pushed) ?? bare.FirstOrDefault(); if (first == null) return default; return To(first.At + Scale(first.Out, .35f), .45f, first.At + new Vector3(0, 1.25f, 0) - Scale(first.Out, .42f), first.Presses || skill < .4f ? Interact : default);
    }
}
