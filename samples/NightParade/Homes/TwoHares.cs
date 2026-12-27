using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Pass;
using Rooms = MantisProject.Pass.Rooms;
using static MantisProject.Exact;

namespace MantisProject.Homes;

/// <summary>
/// The second rabbit. In the house of the fishers in Yunomori a rabbit of snow sits beside the fire and does not melt, and the child who made it says that it is alone. Whoever sets one of their own
/// beside it sees that one melt, until the child takes it into her hands. From then on both sit on the tray, and she sits with them at the fire and no longer by the door. What the woman of the snow
/// leaves behind when she is killed takes both of them with it.
/// Points are those of the room in <see cref="Rooms"/>: X along the front, Z out to the street.
/// Facts: "hares" is "asked" when one knows of it, "snow" while one carries it, "set" while yours stands there, "wet" when it has melted and she was not at home, and "kept" when both are there.
/// "hares.new" is "1" when she has made yours again and nobody has seen it yet, and "hares.sits" when she has moved to the fire.
/// </summary>
internal static class TwoHares
{
    private const float Raised = .60f, Seat = Raised + .028f, Door = -1.30f, Pace = 1.0f; private const int Melts = 60 * 24, Holds = 60 * 90;
    private static readonly Vector3 Tray = new(1.55f, Raised + .023f, .12f), Mine = new(1.52f, Raised + .004f, .40f), By = new(2.16f, Seat, .34f), Snow_ = new(Door + 2.05f, 0, 1.75f);
    private static Homestead Home => Yunomori.Fishers.At; private static float Front => Yunomori.Fishers.House.Z; private static Vector3 Cushion => new(-2.55f, Seat, .90f);
    private static Vector3 Local(Vector3 p) { var o = Home.On(0, 0, 0); p -= o; return new(Dot(p, Home.On(1, 0, 0) - o), p.Y, Dot(p, Home.On(0, 0, 1) - o)); }
    private static Vector3 On(Vector3 p) => Home.On(p.X, p.Y, p.Z);

    // ---------------------------------------------------------------- what one game remembers

    private sealed class Now
    {
        public Vector3 At, Was, Ahead; public bool Walks, Holds; public float Melt, MeltWas; public int Carried, Idle; public double Tilt = double.NaN; public string Who = "", Text = "", Step = ""; public long Said; public IEnumerator<Func<bool>>? Does;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => { var n = new Now(); Sits(w, n); if (State(w) == "wet") n.Melt = n.MeltWas = 1; return n; });
    /// <summary>Where she sits when nothing happens: by the door, or with the two at the fire.</summary>
    private static void Sits(ProjectGame w, Now n) { bool fire = w.Fact("hares.sits") != "" && !Gone(w); n.At = n.Was = fire ? By : Cushion; n.Ahead = fire ? Unit(new Vector3(-1, 0, -.25f)) : Unit(new Vector3(.8f, 0, -.6f)); }
    private static string State(ProjectGame w) => w.Fact("hares");
    private static void State(ProjectGame w, string to) => w.Facts["hares"] = to;
    /// <summary>Whether the winter has gone out of this house.</summary>
    private static bool Gone(ProjectGame w) => w.Fact("hunt.water") == "killed";
    private static bool Child(ProjectGame w) => Rooms.Home(w);
    private static bool Inside(Vector3 at) { var p = Local(at); return MathF.Abs(p.X) < Yunomori.Fishers.House.X && MathF.Abs(p.Z) < Front; }
    /// <summary>Nothing of this happens while somebody tells another story here.</summary>
    private static bool Free(ProjectGame w) => w.Chapter == Chapter.Free && w.Running is not Tale.Evening && !Tale.Quiet.Here(w) && !ColdWater.Night(w);

    /// <summary>Whether there is snow in the left hand.</summary>
    internal static bool Carries(ProjectGame w) => w.Fact("hares") == "snow";

    // ---------------------------------------------------------------- what happens

    private static void Says(ProjectGame w, Now n, string who, string text) { (n.Who, n.Text, n.Said) = (who, text, w.Tick); w.Speak(text, 100 + text.Length * 4); }
    private static Vector3 Head(Now n) => On(n.At + new Vector3(0, n.Walks ? 1.0f : .72f, 0));
    internal static Vector3? Mouth(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n.Text == text && w.VoiceTicks > 0 ? n.Who == "isaku" ? Rooms.AtFire + new Vector3(0, .85f, 0) : Head(n) : null;
    private static (string? Text, float Since) Lips(ProjectGame w, Now n, string who) => n.Who == who && w.VoiceTicks > 0 && w.Voice == n.Text ? (n.Text, (w.Tick - n.Said) / 60f) : (null, 0);
    /// <summary>What the old man says at his fire, for his lips.</summary>
    internal static (string? Text, float Since) Isaku(ProjectGame w) => Games.TryGetValue(w, out var n) ? Lips(w, n, "isaku") : (null, 0);

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var n = Of(w); if (w.Tick < 40 && !double.IsNaN(n.Tilt)) w.Hunter.Pitch = w.Hunter.PitchBefore = n.Tilt; (n.Was, n.MeltWas) = (n.At, n.Melt); string state = State(w); n.Idle = state == n.Step ? n.Idle + 1 : 0; n.Step = state;
        // Snow does not wait. Whoever walks about with it has water in the hand.
        if (state == "snow") { if (++n.Carried > Holds || !Free(w) || Far(w.Hunter.Feet, Home.At) > 32) { n.Carried = 0; State(w, "asked"); w.Cue("drip", w.Hunter.Feet, .6f); w.Tell("The snow has run through your fingers.", 220); } } else n.Carried = 0;
        if (n.Does != null) { if (Free(w) && Child(w)) { if (n.Does.Current is { } wait && !wait()) return; if (n.Does.MoveNext()) return; } else if (State(w) == "set") State(w, "wet"); n.Does = null; n.Walks = n.Holds = false; Sits(w, n); return; }
        if (!Free(w)) return; bool inside = Inside(w.Hunter.Feet);
        if (state == "set")
        {
            if (Child(w)) { n.Does = Keeps(w, n).GetEnumerator(); return; }
            Drips(w, n, 1); if (n.Melt < 1) return; State(w, "wet"); if (inside) w.Tell("It sits down, and then it is water. The other one is not even damp.", 300);
        }
        // While nobody looks she makes it again.
        if (state == "wet" && Child(w) && !Gone(w)) { if (inside) n.Does = Mends(w, n).GetEnumerator(); else { State(w, "kept"); w.Facts["hares.new"] = "1"; w.Facts["hares.sits"] = "1"; n.Melt = 0; Sits(w, n); } return; }
        if (inside && Child(w) && w.Fact("hares.new") != "") { w.Facts.Remove("hares.new"); n.Does = Again(w, n).GetEnumerator(); return; }
        if (inside && Rooms.Sits(w) && state == "kept" && w.Fact("hares.thanks") == "" && !Gone(w)) { if (w.VoiceTicks <= 0) n.Does = Pays(w, n).GetEnumerator(); return; }
        if (inside && Child(w) && state == "" && !Gone(w) && w.Fact("hares.look") == "" && w.VoiceTicks <= 0) { w.Facts["hares.look"] = "1"; Says(w, n, "koyuki", "“It is alone,” says Koyuki, and looks at the tray by the fire."); }
    }

    private static void Drips(ProjectGame w, Now n, float quick) { if (n.Melt < 1 && (int)(n.Melt * 14) != (int)((n.Melt + quick / Melts) * 14)) w.Cue("drip", On(Mine), .35f); n.Melt = MathF.Min(1, n.Melt + quick / Melts); }
    private static Func<bool> Waits(int ticks, Action<int>? each = null) { int t = 0; return () => { each?.Invoke(t); return ++t > ticks; }; }
    /// <summary>She walks round whoever stands in her way, which means that she waits a moment and then goes through between the legs.</summary>
    private static Func<bool> Goes(ProjectGame w, Now n, Vector3 to, bool melts = false)
    {
        int stood = 0; return () =>
        {
            if (melts) Drips(w, n, .7f); var way = Flat(to - n.At); float left = Length(way); if (left < .05f) return true; way = Unit(way); var next = On(n.At + Scale(way, .45f)); if (Far(next, w.Hunter.Feet) < .42f && ++stood < 150) return false;
            n.Ahead = Turn(n.Ahead, way, .12f); n.At = (n.At + Scale(way, MathF.Min(left, Pace / 60))) with { Y = Raised }; if (w.Tick % 26 == 0) w.Cue("tread", On(n.At), .25f); return false;
        };
    }
    private static Func<bool> Turns(Now n, Vector3 to) => () => { n.Ahead = Turn(n.Ahead, Unit(Flat(to)), .10f); return Dot(n.Ahead, Unit(Flat(to))) > .98f; };

    /// <summary>She gets up, for the first time in seven winters, and goes to the fire.</summary>
    private static IEnumerable<Func<bool>> Comes(ProjectGame w, Now n)
    {
        n.Walks = true; n.At.Y = Raised; w.Cue("cloth", On(n.At), .4f); yield return Goes(w, n, new(-1.6f, Raised, .92f), true); yield return Goes(w, n, new(2.02f, Raised, .92f), true); yield return Goes(w, n, By, true);
        yield return Turns(n, new(-1, 0, -.25f)); n.Walks = false; n.At = By; w.Cue("cloth", On(n.At), .4f); yield return Waits(50, _ => Drips(w, n, .7f));
    }
    private static IEnumerable<Func<bool>> Keeps(ProjectGame w, Now n)
    {
        yield return Waits(200, _ => Drips(w, n, 1.6f)); Says(w, n, "koyuki", "“Yours is crying,” says Koyuki."); yield return Waits(100, _ => Drips(w, n, 1)); foreach (var part in Comes(w, n)) yield return part;
        // It has been in hands all the time. These are other hands.
        n.Holds = true; w.Cue("snow-gives", On(Mine), .5f); yield return Waits(70); w.Cue("ice-grow", Head(n), .35f); float from = n.Melt; yield return Waits(130, t => n.Melt = from * (1 - Easing.Smooth(Math.Clamp(t / 110f, 0, 1)))); n.Melt = 0;
        Says(w, n, "koyuki", "“You have warm hands,” says Koyuki. “I do not.”"); yield return Waits(300); Kept(w, n); foreach (var part in Thanks(w, n)) yield return part;
    }
    /// <summary>It was already water when she came home.</summary>
    private static IEnumerable<Func<bool>> Mends(ProjectGame w, Now n)
    {
        yield return Waits(90); Says(w, n, "koyuki", "“Yours has gone out,” says Koyuki. “Wait.”"); yield return Waits(100); foreach (var part in Comes(w, n)) yield return part;
        w.Cue("ice-grow", On(Mine), .4f); n.Holds = true; yield return Waits(150, t => n.Melt = 1 - Easing.Smooth(Math.Clamp(t / 130f, 0, 1))); n.Melt = 0; yield return Waits(60); Kept(w, n); foreach (var part in Thanks(w, n)) yield return part;
    }
    private static IEnumerable<Func<bool>> Again(ProjectGame w, Now n) { yield return Waits(50); Says(w, n, "koyuki", "“Yours had gone out,” says Koyuki. “I made it again.”"); yield return Waits(300); foreach (var part in Thanks(w, n)) yield return part; }
    private static void Kept(ProjectGame w, Now n) { n.Holds = false; State(w, "kept"); w.Facts["hares.sits"] = "1"; w.Cue("cup", On(Tray), .3f); }
    private static IEnumerable<Func<bool>> Thanks(ProjectGame w, Now n)
    {
        yield return Waits(110); Says(w, n, "koyuki", "“Now they can talk,” says Koyuki."); yield return Waits(260); if (Rooms.Sits(w)) foreach (var part in Pays(w, n)) yield return part;
    }
    /// <summary>The old man sees it when he comes home, at the latest.</summary>
    private static IEnumerable<Func<bool>> Pays(ProjectGame w, Now n)
    {
        Says(w, n, "isaku", "“Seven winters she sat by the door,” says Isaku, and does not turn his head."); yield return Waits(400);
        w.Facts["hares.thanks"] = "1"; w.Charms++; w.Cue("paper", Rooms.AtFire + new Vector3(0, .4f, 0), .7f); w.Tell("He pushes a paper charm across the floor to you. It smells of fish.", 300); yield return Waits(120);
    }

    // ---------------------------------------------------------------- what the hands can do

    private static Vector3 Heap => Ground.On(Home.On(Snow_.X, 0, Front + Snow_.Z), .35f);
    private static string Again(ProjectGame w, string id, params string[] lines) { int i = int.TryParse(w.Fact("said." + id), out int k) ? k : 0; w.Facts["said." + id] = $"{i + 1}"; return lines[Math.Min(i, lines.Length - 1)]; }
    private static string Line(ProjectGame w) => (Gone(w), State(w)) switch
    {
        (true, "kept") => "“They went in one night,” says Koyuki. “Both of them.”", (true, _) => "“It went in one night,” says Koyuki. “I had not even gone to sleep.”",
        (_, "kept") => Again(w, "hares.kept", "“They talk at night,” says Koyuki. “I am not to tell what.”", "“Yours has one ear that listens,” says Koyuki, “and one that does not.”", "“It is not too hot for them,” says Koyuki. “I asked.”"),
        (_, "snow") => "“Beside it,” says Koyuki. “Quick.”", (_, "set" or "wet") => "“Wait,” says Koyuki.",
        _ => Again(w, "hares.ask", "“It has nobody to talk to,” says Koyuki. “Will you make another one? There is snow before the door.”", "“There is enough snow before the door,” says Koyuki.")
    };

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Free(w) || w.Rival != null) yield break; var n = Of(w); string state = State(w); bool gone = Gone(w);
        if (Child(w) && n.Does == null) yield return new("hares.child", Head(n), "Talk to the child", x => { var m = Of(x); string text = Line(x); if (State(x) == "" && !Gone(x)) State(x, "asked"); Says(x, m, "koyuki", text); }) { Reach = 2.7f };
        if (gone) { yield return new("hares.water", On(Tray + new Vector3(0, .03f, 0)), "Look at the tray", x => x.Tell(State(x) == "kept" ? "Water. Four leaves lie in it, and three berries." : "Water. Two leaves lie in it, and two berries.", 260)) { Reach = 2.2f }; yield break; }
        if (state is "" or "asked") yield return new("hares.touch", On(Tray + new Vector3(0, .06f, 0)), "Touch the rabbit of snow", x => { if (State(x) == "") State(x, "asked"); x.Cue("snow-gives", On(Tray), .3f); x.Tell("It sits an arm’s length from the fire, and it is not even wet. There is room for another one on the tray.", 320); }) { Reach = 2.2f };
        if (state == "asked") yield return new("hares.snow", Heap, "Take snow and make a rabbit", x => { State(x, "snow"); x.Cue("snow-gives", Heap, .8f); x.Tell("Two leaves for the ears. The second berry has rolled away.", 260); }) { Reach = 2.6f };
        if (state == "snow") yield return new("hares.set", On(Mine + new Vector3(0, .08f, 0)), "Set your rabbit down beside hers", x => { var m = Of(x); m.Melt = m.MeltWas = 0; State(x, "set"); x.Cue("snow-gives", On(Mine), .5f); }) { Reach = 2.4f };
    }

    // ---------------------------------------------------------------- the mark

    /// <summary>What is still to be done, once somebody has begun with it and stays near. After three minutes without a step it asks no more.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        string state = State(w); if (state is "" or "kept" || Gone(w) || !Free(w) || w.Running != null || w.Rival != null || Far(w.Hunter.Feet, Home.At) > 30) return null; var n = Of(w); if (state != "set" && n.Idle > 60 * 180) return null;
        return state switch { "asked" => ("[look] Take snow from before the door and make a rabbit", By_(w, Heap, false)), "snow" => ("[look] Set your rabbit down beside the other one", By_(w, On(Mine + new Vector3(0, .08f, 0)), true)), _ => n.Does != null || state == "set" ? ("Wait, and watch your rabbit", By_(w, On(Mine), true)) : null };
    }
    /// <summary>There is one way in, and it is the door.</summary>
    private static Vector3 By_(ProjectGame w, Vector3 to, bool within)
    {
        var p = Local(w.Hunter.Feet); if (Inside(w.Hunter.Feet) == within) return to; float inner = .75f, outer = Front + 1.5f; bool before = MathF.Abs(p.X - Door) < .30f || !within && Length(new(p.X - Door, 0, p.Z - inner)) < 1.25f || within && Length(new(p.X - Door, 0, p.Z - outer)) < 1.25f;
        return within ? before && p.Z < outer + 1.6f ? Home.On(Door, Raised, inner - .5f) : Ground.On(Home.On(Door, 0, outer)) : before ? Ground.On(Home.On(Door, 0, outer + .6f)) : Home.On(Door, Raised, inner);
    }

    // ---------------------------------------------------------------- how it looks

    private static readonly Look Wet = new("ash", default) { Plain = new(new(.022f, .017f, .013f, 1), 0, .07f) }, Ears = new("ash", default) { Own = () => Mantis.Game.Assets.Load(typeof(ProjectGame).Assembly).Surface("pass_bare").CreateMaterial(new PbrMaterial(new(.055f, .150f, .040f, 1), 0, .42f)) }; // No snow stays on a warm hand.
    /// <summary>Yours. The hands were too big for it: it leans, one ear hangs, and it has one eye.</summary>
    private static readonly House Yours = new("yunomori-hare-yours", (m, _, _) =>
    {
        m.Sheet(Looks.Flour, (u, v) =>
        {
            float a = u * MathF.Tau, q = v * MathF.PI / 2, c = MathF.Cos(a) * MathF.Sin(q), s = MathF.Sin(a) * MathF.Sin(q), dent = .010f * MathF.Exp(-(MathF.Pow((c - .25f) / .30f, 2) + MathF.Pow((s - .55f) / .28f, 2))) + .008f * MathF.Exp(-(MathF.Pow((c + .35f) / .28f, 2) + MathF.Pow((s + .55f) / .3f, 2)));
            float r = .070f * (1 + .22f * c) + .005f * Maker.Wave(c * 3, s * 3, 5601) - dent; return new(c * r + .010f * MathF.Cos(q), .092f * MathF.Cos(q) * (1 + .10f * c) + .004f * Maker.Wave(c * 5, s * 5, 5602) - dent * .5f * MathF.Cos(q), s * r * .84f + .012f * MathF.Cos(q));
        }, 40, 20, Vector3.UnitY, (u, v) => new(u * .3f, v * .1f), (_, _) => new(1.75f, 1.85f, 2.05f, 1), (u, v, n) => { var o = new Vector3(MathF.Cos(u * MathF.Tau) * MathF.Sin(v * MathF.PI / 2), MathF.Cos(v * MathF.PI / 2), MathF.Sin(u * MathF.Tau) * MathF.Sin(v * MathF.PI / 2)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        Leaf(m, new(.030f, .084f, .010f), new(-.108f, .062f, -.020f), .040f); Leaf(m, new(.026f, .080f, .030f), new(-.050f, -.022f, .098f), .042f); m.Add(Looks.Fruit, Solid.Sphere(.0115f, 10, 8).Mesh, Matrix4x4.CreateTranslation(.070f, .058f, .030f), new(1.2f, .15f, .10f));
    }, 1);
    private static void Leaf(Maker m, Vector3 from, Vector3 way, float wide) { var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); m.Sheet(Ears, (u, v) => from + way * v + new Vector3(0, .014f * MathF.Sin(v * MathF.PI), 0) + side * ((u - .5f) * wide * MathF.Sin(MathF.PI * Math.Clamp(v, .04f, .97f))), 6, 12, Vector3.UnitY, (u, v) => new(u * .02f, v * .06f), (_, v) => new(new Vector3(1.15f - .35f * v), 1)); }
    /// <summary>Water on boards, one metre wide.</summary>
    private static readonly House Pool = new("yunomori-hare-water", (m, _, _) => m.Sheet(Wet, (u, v) => { float a = u * MathF.Tau, r = .5f * v * (1 + .22f * MathF.Sin(a * 2 + .7f) + .13f * MathF.Sin(a * 3 + 2) + .08f * MathF.Sin(a * 5)); return new(MathF.Cos(a) * r, .004f * (1 - v * v), MathF.Sin(a) * r * .8f); }, 40, 6, Vector3.UnitY, (u, v) => new(u, v)), 1);
    /// <summary>What a rabbit of snow is when it is no longer one.</summary>
    private static readonly House Rest = new("yunomori-hare-rest", (m, _, _) => { Leaf(m, new(.02f, .006f, .02f), new(-.066f, .002f, .020f), .022f); Leaf(m, new(-.02f, .006f, -.03f), new(.050f, .002f, -.040f), .022f); m.Add(Looks.Fruit, Solid.Sphere(.0065f, 10, 8).Mesh, Matrix4x4.CreateTranslation(.045f, .009f, -.012f), new(1.2f, .15f, .10f)); m.Add(Looks.Fruit, Solid.Sphere(.0065f, 10, 8).Mesh, Matrix4x4.CreateTranslation(-.030f, .009f, .034f), new(1.2f, .15f, .10f)); }, 1);

    /// <summary>What was shovelled away from the door. When somebody has taken a handful there is a hollow in it.</summary>
    private static Mesh Bank(bool taken)
    {
        var snow = new Snow(); snow.Sheet(70, 26, (u, v) =>
        {
            float a = u * MathF.Tau, d = v * .62f * (1 + .16f * MathF.Sin(a * 2 + 1) + .10f * MathF.Sin(a * 3)), x = MathF.Cos(a) * d * 1.25f, z = MathF.Sin(a) * d; var p = Home.On(Snow_.X + x, 0, Front + Snow_.Z + z); float dent = taken ? .15f * MathF.Exp(-(MathF.Pow((x - .05f) / .15f, 2) + MathF.Pow((z - .10f) / .13f, 2))) : 0;
            return Ground.On(p, .40f * MathF.Pow(MathF.Cos(v * MathF.PI / 2), 1.3f) * (1 + .22f * Maker.Wave(x * 3, z * 3, 5610)) + .02f * Maker.Wave(x * 9, z * 9, 5611) * (1 - v) - .03f * v - dent) - Foot;
        }, (_, v) => new(.05f, .2f * (1 - v), 0, .95f)); return snow.Done();
    }
    private static Vector3 Foot => Ground.On(Home.On(Snow_.X, 0, Front + Snow_.Z)); private static readonly Lazy<Mesh> Whole = new(() => Bank(false)), Taken = new(() => Bank(true));
    internal static void Ahead() { foreach (var piece in (House[])[Yours, Pool, Rest]) while (piece.Ahead()) { } _ = Whole.Value; _ = Taken.Value; }

    /// <summary>A quarter bigger than snow in a hand would be, and then a little more: they are what this room is about.</summary>
    private static readonly Matrix4x4 Big = Matrix4x4.CreateScale(1.5f);
    private static Matrix4x4 Put(Vector3 at, float turn) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at) * Home.Place;
    /// <summary>The tray with what is on it, and the child. The first rabbit comes from <see cref="Rooms"/>.</summary>
    internal static void Draw(Canvas canvas, ProjectGame w, House hers)
    {
        var n = Of(w); string state = State(w); bool gone = Gone(w), both = state == "kept"; var aside = new Vector3(.598f, 0, -.801f);
        if (gone) { Pool.Draw(canvas, Matrix4x4.CreateScale(.30f, 1, .26f) * Put(Tray + new Vector3(0, .001f, 0), .3f), RenderPass.Color); Rest.Draw(canvas, Big * Put(Tray + new Vector3(0, .002f, 0), .4f), RenderPass.Color); if (both) Rest.Draw(canvas, Big * Put(Tray + new Vector3(.02f, .003f, 0), 2.3f), RenderPass.Color, copy: 1); }
        else hers.Draw(canvas, Big * Put(Tray + (both ? aside * -.080f : default), both ? 2.2f : 2.5f), RenderPass.Color);
        // A little of the daylight has come in with them.
        canvas.Lights.Add(LocalLight.Point(On(Tray + new Vector3(.10f, .55f, .16f)), new Vector3(.62f, .80f, 1) * (gone ? .10f : .20f), 1.9f, false) with { Falloff = 1.4f, Specular = .1f });
        float melt = Easing.Smooth(float.Lerp(n.MeltWas, n.Melt, canvas.Blend)); if (state is "set" or "wet" && !gone)
        {
            if (melt > .02f && !n.Holds || n.Holds) Pool.Draw(canvas, Matrix4x4.CreateScale(.12f + .38f * (n.Holds ? .6f : melt), 1, .12f + .34f * (n.Holds ? .6f : melt)) * Put(Mine + new Vector3(0, .001f, 0), .6f), RenderPass.Color);
            if (melt > .97f && !n.Holds) Rest.Draw(canvas, Big * Put(Mine + new Vector3(0, .003f, 0), .4f), RenderPass.Color); else if (!n.Holds) Yours.Draw(canvas, Sunk(melt) * Big * Put(Mine, 2.2f), RenderPass.Color);
        }
        if (both && !gone) Yours.Draw(canvas, Big * Put(Tray + aside * .092f, 2.9f), RenderPass.Color);
        if (!Child(w)) return; var at = On(canvas.Between(n.Was, n.At)); var o = Home.On(0, 0, 0); var ahead = Vector3.Normalize(On(n.Ahead) - o); var (says, since) = Lips(w, n, "koyuki");
        bool near = Vector3.Distance(canvas.Eye, at) < 3.2f && (canvas.Time + 2) % 13 < 5; var looks = says != null || n.Does == null && near ? canvas.Eye : On(state is "set" ? Mine + new Vector3(0, .05f, 0) : Tray + new Vector3(0, .05f, 0));
        Folk.People.Draw(canvas, new("koyuki", at, ahead, looks, !n.Walks, says, since, Holds: n.Holds, Within: true, Idles: false)); if (n.Holds && Folk.People.Has("koyuki")) Yours.Draw(canvas, Sunk(melt) * Matrix4x4.CreateScale(1.35f) * Folk.People.Held("koyuki"), RenderPass.Color);
    }
    /// <summary>It goes down in itself and gets broader, and its back goes first.</summary>
    private static Matrix4x4 Sunk(float melt) => Matrix4x4.CreateRotationZ(-.25f * melt) * Matrix4x4.CreateScale(1 + .30f * melt - .5f * MathF.Max(0, melt - .8f), 1 - .82f * melt, 1 + .34f * melt - .5f * MathF.Max(0, melt - .8f));

    /// <summary>The snow before the door, and some of it in the left hand, as long as it lasts. X is to the left for the hand.</summary>
    internal static readonly (Vector3, Quaternion, float[], float) Palm = (new(.158f, -.225f, -.455f), Blade.Limbs.Facing(new(-.20f, .10f, -.97f), new(.10f, -.98f, -.12f)), Blade.Curls.Of("loose"), 1);
    internal static void Hand(Canvas canvas, ProjectGame w)
    {
        if (canvas.Sees(Foot, 1.2f, 60)) { bool taken = State(w) is not ("" or "asked"); canvas.Scene.Batches.Add(new(taken ? Taken.Value : Whole.Value, [new(Matrix4x4.CreateTranslation(Foot), Vector4.One)]) { StaticTransforms = true, Id = taken ? "hares-bank-taken" : "hares-bank", Passes = RenderPass.Color, Layers = Shades.Fine }); }
        if (!Carries(w)) return; float melt = .55f * Of(w).Carried / Holds; var right = Vector3.Normalize(Vector3.Cross(canvas.Front, Vector3.UnitY)); var up = Vector3.Cross(right, canvas.Front); var at = canvas.Eye + canvas.Front * .53f - right * .150f - up * (.196f + .003f * MathF.Sin(canvas.Time * 2.1f)); int first = canvas.Scene.Batches.Count;
        Yours.Draw(canvas, Sunk(melt) * Matrix4x4.CreateRotationY(-.7f) * new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, -canvas.Front.X, -canvas.Front.Y, -canvas.Front.Z, 0, at.X, at.Y, at.Z, 1), RenderPass.Color);
        for (int i = first; i < canvas.Scene.Batches.Count; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { FirstPerson = true, Layers = 1 | Blade.Limbs.Layer };
    }

    /// <summary>Stages: hares, hares:asked, hares:snow, hares:set, hares:kept, hares:killed, hares:half and hares:hold for a moment that stays, and hares:door before the house. Add @10 for the hour.</summary>
    internal static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        foreach (string s in (string[])["asked", "snow", "set", "wet", "kept"]) if (words.Contains(s)) State(w, s); if (words.Contains("kept")) w.Facts["hares.sits"] = w.Facts["hares.thanks"] = "1"; if (words.Contains("killed")) w.Facts["hunt.water"] = "killed"; w.Facts["hares.look"] = "1";
        if (words.Contains("hold")) { State(w, "set"); var n = Of(w); (n.At, n.Was, n.Ahead, n.Holds, n.Melt, n.MeltWas) = (By, By, Unit(new Vector3(-1, 0, -.25f)), true, .35f, .35f); n.Does = Holding().GetEnumerator(); static IEnumerable<Func<bool>> Holding() { yield return () => false; } }
        if (words.Contains("half")) { State(w, "set"); var n = Of(w); (n.Melt, n.MeltWas) = (.5f, .5f); n.Does = Stays().GetEnumerator(); static IEnumerable<Func<bool>> Stays() { yield return () => false; } }
        var from = words.Contains("door") ? Ground.On(Home.On(Door, 0, Front + 3.4f)) : On(new(.95f, Raised, 1.0f)); var to = (words.Contains("door") ? On(new(Door + .8f, .9f, Front)) : On(Tray + new Vector3(.15f, .25f, 0))) - from - new Vector3(0, 1.6f, 0); Of(w).Tilt = Math.Atan2(to.Y, Length(Flat(to))); return (from, Math.Atan2(-to.X, -to.Z));
    }
}
