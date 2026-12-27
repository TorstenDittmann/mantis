using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Hounds;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Mountain;

/// <summary>
/// Your teacher's hut: one room under a roof of moss, empty for a month, and somebody has tidied it. The dog lies down before the door, in the hollow that it has worn there.
/// On the post in the middle of the room stands one stroke for each year since the last parade. The last one is yours to make.
/// X runs along its front, Z out to the road, and Y is 0 on the ground under its middle.
/// </summary>
internal static class Hermit
{
    internal const float Ken = Farmhouse.Ken, X = 1.5f * Ken, Z = Ken, F = .46f, Plate = F + 2.12f, Lintel = F + 1.80f, Out = .84f, Pit = .40f;
    internal static readonly Vector3 Fire = new(1.05f, F, .02f), Pole = new(-.5f * Ken, F, 0), Desk = new(-1.95f, F, -1.32f), Drunk = Fire + new Vector3(-.72f, 0, .30f), Second = Fire + new Vector3(-.70f, 0, -.34f);
    internal static readonly ThatchRoof Reed = new() { Sinks = OwnRoof.Sinks, Long = X + 1.02f, Deep = Z + 1.24f, Eave = Plate + .02f, Ridge = Plate + 2.95f, Gable = Plate + 1.85f, Top = X - 1.20f, Straw = new("thatch", new Wear(.42f, .05f, .80f) { Uneven = 1, Relief = 1.35f, Tint = new(1.25f, 1.08f, .70f, 1) }) };

    private static readonly Look Trunk = new("floor", new Wear(.35f, .5f, .15f) { Uneven = .8f, Tint = new(.57f, .57f, .54f, 1) });
    private static readonly Look Post = new("cedar", new Wear(.7f, .45f, .22f, .15f) { Uneven = 1, Relief = 1.3f, Tint = new(.56f, .50f, .44f, 1) }), Board = new("cedar", new Wear(.7f, .3f, .22f, .15f) { Uneven = 1, Tint = new(.54f, .49f, .43f, 1) }), Grey = new("cedar", new Wear(.5f, .5f, .12f) { Uneven = .9f, Tint = new(.95f, .92f, .88f, .6f) }),
        Handled = new("floor", new Wear(.05f, .85f) { Uneven = .5f, Tint = new(.95f, .80f, .68f, 1) }), Cut = new("smoked", new Wear(.4f, 0) { Tint = new(.34f, .27f, .21f, .4f) }), Fresh = new("hinoki", new Wear(0, 0) { Uneven = .2f, Tint = new(1.45f, 1.25f, 1.0f, .8f) }), Bitten = new("hinoki", new Wear(.35f, .7f) { Uneven = 1, Relief = 1.7f, Tint = new(.80f, .66f, .52f, .9f) }),
        Soot = new("clay", new Wear(.25f, 0) { Uneven = .7f, Relief = .8f, Tint = new(.70f, .64f, .58f, .9f) }), Tea = new("ash", default) { Plain = new(new(.085f, .075f, .018f, 1), 0, .05f) }, Needles = new("straw", new Wear(.3f, 0) { Uneven = .6f, Both = true, Tint = new(.36f, .22f, .12f, .8f) }), Mossy = new("fieldstone", new Wear(.4f, .3f, .85f) { Uneven = 1 }, 1, true);
    private static float Dice(int k) => Maker.Dice(k, 1810); private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>It stands where the road bends, and looks down the way that one comes up.</summary>
    public static readonly Homestead Home = new()
    {
        House = new("hermit", (m, fine, inside) => { Hounds.Few.Steps(m, fine, inside); Frame(m, fine); Walls(m, fine, inside); Reed.Build(m, fine, 1500); Farmhouse.Rafters(m, inside, Reed, X, Z); Around(m, fine); Yard(m, fine); Room(inside); m.Painted(m.Coarse ? .7f : .6f); }, 8) { Plain = 22, Within = Shades.Rooms },
        At = new(-827.4f, 0, 299.2f), Turn = 1.36f, Walls = Boxes, Room = new(X, 0, Z), Daylit = .35f, Rise = F, Near = 22
    };
    internal static float Low(float x, float z) { var p = Home.On(x, 0, z); return Ground.Height(p.X, p.Z) - Home.On(0, 0, 0).Y; }
    /// <summary>Where the dog has always lain.</summary>
    private static readonly Vector2 Hollow = new(1.12f, Z + Out + .72f); private static readonly Vector2 Struck = new(-2.35f, Z + 4.1f), Bowl_ = new(X + 1.65f, Z + 1.1f);
    public static Vector3 Lair => Home.On(Hollow.X, 0, Hollow.Y);
    /// <summary>Nothing grows where one walks, and no tree stands on the roof.</summary>
    public static bool Tended(Vector3 p) { var o = p - Home.At; var (s, c) = SinCos(Home.Turn); float x = o.X * c - o.Z * s, z = o.X * s + o.Z * c; return Abs(x) < X + 1.6f && z > -Z - 1.4f && z < Z + 2.4f || Abs(x - Struck.X) < 1.3f && Abs(z - Struck.Y) < 1.3f || x > -.9f && x < 2.6f && z > 0 && z < Z + 5.4f; }

    /// <summary>In the shade of the roof and of the rock the ground has grown over.</summary>
    public static float Moss(float x, float z) { float dx = x - Home.At.X, dz = z - Home.At.Z, far = Sqrt(dx * dx + dz * dz); return far > 20 ? 0 : 1.1f * Smooth(17, 7, far); }

    // ---------------------------------------------------------------- what is solid, and what one can do

    public static void Solids(Plan plan)
    {
        void Box(float x0, float x1, float z0, float z1, float low, float high) => Home.Solid(plan, (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, low, high); const float t = .08f;
        Box(-X, X, -Z, Z, -.4f, F); Box(-X, X, Z, Z + Out, -.4f, F - .03f); Box(-.62f, .62f, Z + Out, Z + Out + .50f, -.4f, .22f);
        Box(-X - t, X + t, -Z - t, -Z + t, F, Plate); foreach (int s in (int[])[-1, 1]) Box(s * X - t, s * X + t, -Z, Z, F, Plate); Box(-X, -.5f * Ken, Z - t, Z + t, F, Plate); Box(.5f * Ken, X, Z - t, Z + t, F, Plate);
        plan.Post(Home.On(Pole.X, F, Pole.Z), .13f, 2.2f); Box(Fire.X - Pit, Fire.X + Pit, Fire.Z - Pit, Fire.Z + Pit, F, F + .09f); Box(-X, Desk.X + .52f, -Z, Desk.Z + .24f, F, F + .34f); Box(-X, -X + .62f, .35f, Z - .1f, F, F + .5f); Box(X - .34f, X, -1.5f, -.2f, F, F + .8f);
        plan.Post(Home.On(X + .12f, 0, Z + Out + .08f), .12f, 2.2f);
        Box(-X - .62f, -X - .1f, -1.4f, 1.0f, -.4f, 1.15f); plan.Post(Home.On(Struck.X, 0, Struck.Y), .17f, 1.9f); plan.Post(Home.On(X + 2.5f, 0, -.9f), 1.0f, 1.1f); plan.Post(Home.On(X + 3.3f, 0, .5f), .6f, .8f); plan.Post(Home.On(-3.7f, 0, Z + 1.9f), .42f, .6f); plan.Post(Home.On(OwnBath.Middle.X, 0, OwnBath.Middle.Z), .58f, .9f); Box(Bowl_.X - .40f, Bowl_.X + .40f, Bowl_.Y - .34f, Bowl_.Y + .34f, -.4f, .46f);

        void Do(string id, Vector3 at, string text, float reach, Func<ProjectGame, bool> when, Action<ProjectGame, Vector3> use) { var p = Home.On(at.X, at.Y, at.Z); plan.Handles.Add(new("hermit." + id, p, text, g => use(g, p)) { Reach = reach, When = when }); }
        Do("stroke", Last + new Vector3(0, 0, .02f), "Cut the stroke for this year", 1.7f, g => g.Fact("hermit.stroke") == "", (g, p) => { g.Facts["hermit.stroke"] = "1"; _cut = g.Tick; g.Cue("cut", p, .30f); g.Cue("wood", p, .35f); g.Tell("Fifty-nine. The sign is not finished.", 330); });
        // The place of the last one. By day, and as long as it is not time, there is only a place for a thumb.
        Do("last", Place(11, .5f, .80f) + new Vector3(0, 0, .02f), "Cut the last stroke", 1.7f, Tale.Eve.May, (g, p) => { Tale.Eve.Cuts(g); g.Cue("cut", p, .30f); g.Cue("wood", p, .35f); });
        Do("thumb", Place(11, .5f, .80f) + new Vector3(0, 0, .02f), "Put your thumb on the empty place", 1.7f, Tale.Eve.Room, (g, p) => { g.Cue("rub", p, .35f); Tale.Eve.Feel(g); });
        Do("tea", Drunk + new Vector3(0, .06f, 0), "Drink the tea", 2.4f, g => g.Fact("hermit.tea") == "", (g, p) => { g.Facts["hermit.tea"] = "1"; g.Facts["hermit.drank"] = "1"; g.Cue("gulp", p, .5f); g.Cue("cup", p, .4f); g.Tell("Cold and bitter. There was no dust on it.", 300); });
        Do("second", Second + new Vector3(0, .06f, 0), "Drink the tea", 2.4f, g => g.Fact("hermit.tidy") != "" && g.Fact("hermit.second") == "", (g, p) => { g.Facts["hermit.second"] = "1"; g.Cue("gulp", p, .5f); g.Cue("cup", p, .4f); g.Tell("It is warm.", 240); });
        Do("ash", Fire + new Vector3(0, -.06f, .12f), "Draw a finger through the ash", 2.4f, g => g.Fact("hermit.ash") == "", (g, p) => { g.Facts["hermit.ash"] = "1"; g.Cue("rub", p, .4f); if (g.Fact("hermit.combed") == "") { g.Facts["hermit.combed"] = "1"; g.Tell("Somebody has combed it today.", 280); } });
        // Four things that somebody needs who goes along in the last night, and only their places on the wall. Whoever looks knows where such a thing can be found.
        for (int i = 0; i < Tale.Eve.Pegs.Length; i++) { int k = i; Do("peg" + k, new(Hangs[k], Nail - .22f, -Z + .06f), "Look at the pale place on the wall", 2.1f, g => g.Fact("hermit.peg" + k) == "", (g, p) => { g.Cue("rub", p, .3f); Tale.Eve.Looks(g, k); }); }
        Do("wait", Fire + new Vector3(.55f, .02f, .55f), "Sit down until it is dark", 2.1f, Tale.Eve.Waits, (g, p) => { g.Cue("cloth", p, .6f); g.Hour = 19.1f; g.Tell("At some time the dog comes in.", 280); });
        Do("rope", Leash + new Vector3(0, -.25f, 0), "Touch the rope", 1.7f, g => g.Fact("hermit.rope") == "", (g, p) => { g.Facts["hermit.rope"] = "1"; g.Cue("rub", p, .5f); g.Tell("Tied twice.", 240); });
    }
    /// <summary>When the last stroke was cut, to see it come. Not kept: afterwards it is simply there.</summary>
    private static int _cut = int.MinValue / 2;

    /// <summary>The dog, the lamp and whoever tidies up here. All of it happens where nobody looks.</summary>
    public static void Step(ProjectGame w)
    {
        var feet = w.Hunter.Feet; float far = Exact.Far(feet, Home.At); if (far > 150) return; var d = w.Dog;
        // It runs ahead as soon as it knows where it is, and stays until one goes on.
        bool mine = d.Lies && d.Goes is { } at && Exact.Far(at, Lair) < .2f;
        if (!mine && far is < 58 and > 6 && w.Rival == null && w.Running == null && w.Chapter == Chapter.Free && d.Lent == null && d.Goes == null && d.Mood is Dogs.Heel or Dogs.Sit && w.Tick % 30 == 0 && w.Fact("hermit.leaves") == "")
        {
            if (w.Fact("hermit.dog") == "") { w.Facts["hermit.dog"] = "1"; w.Cue("whine", d.Feet, .7f); } d.Lies = true; d.Visit(Lair, Home.On(1.0f, 0, 12));
        }
        if (mine && (w.Rival != null || w.Fact("hermit.in") != "" && far > 15)) { d.Lies = false; d.Leave(); w.Facts["hermit.leaves"] = "1"; w.Facts.Remove("hermit.in"); }
        if (!mine && d.Lies && d.Goes == null && far < 60) d.Lies = false;
        if (far < 4) w.Facts["hermit.in"] = "1"; if (far > 70) { w.Facts.Remove("hermit.leaves"); w.Facts.Remove("hermit.in"); }
        // By night there is light behind the paper, until one comes near. In the night in which one is awaited it stays on, and goes out with the sign over the roof.
        bool night = w.Hour is > 19 or < 4.6f, awaited = Mountain.Sign.Share(w) > .5f; if (awaited) w.Facts.Remove("hermit.out"); if (night && !awaited && far < 27 && w.Fact("hermit.out") == "" && !Own.Burns(w)) { w.Facts["hermit.out"] = "1"; _out = w.Tick; w.Cue("lamp-out", Home.On(1.8f, F + .5f, .5f), .55f); } if (!night && w.Fact("hermit.out") != "") w.Facts.Remove("hermit.out");
        // Bamboo that fills, tips over and strikes the stone.
        if (far < 60 && w.Tick % Fills == 0) w.Cue("wood", Home.On(Bowl_.X - .30f, .55f, Bowl_.Y), .42f);
        // Whoever is called already when they come for the first time need not go away for half a night: whoever has drunk the tea and looks away from the hut out in the yard finds it done, and so does whoever closes their eyes here.
        if (w.Tick % 60 == 0 && w.Fact("hermit.stroke") != "" && w.Fact("hermit.tidy") == "" && w.Fact("hermit.tea") != "" && Tale.Eve.Called(w) && (far > 3.6f && Vector3.Dot(w.Hunter.Ahead, Vector3.Normalize(Home.At - feet)) < .35f || Own.Lid(w, 1) >= 1)) w.Facts["hermit.tidy"] = "1";
        if (far > 80 && w.Tick % 60 == 0) { w.Facts.Remove("hermit.ash"); if (!Tale.After.First(w)) w.Facts.Remove("hermit.tea"); if (w.Fact("hermit.stroke") != "") w.Facts["hermit.tidy"] = "1"; }
    }
    private static int _out = int.MinValue / 2; private const int Fills = 1020;

    // ---------------------------------------------------------------- the house

    private static void Frame(Maker m, Maker fine)
    {
        foreach (float x in (float[])[-X, -.5f * Ken, .5f * Ken, X]) foreach (float z in (float[])[-Z, 0, Z])
        {
            bool edge = Abs(z) > 1 || Abs(x) > 2; if (!edge) continue; int k = (int)(x * 3 + z * 11) + 60; float low = Low(x, z); var tone = new Vector3(1, .97f, .93f) * (.8f + .3f * Dice(k));
            float ox = Abs(x) > 2 ? Sign(x) * .055f : 0, oz = Abs(z) > 1 ? Sign(z) * .055f : 0, big = .78f + .30f * Dice(k + 1); m.Stone(Mossy, new(x + ox * 1.6f, low + .04f, z + oz * 1.6f), new(big, .50f, big * (.74f + .2f * Dice(k + 3))), Dice(k + 1) * 6, .85f, new Vector3(.80f, .84f, .86f) * (.85f + .3f * Dice(k + 4)), 10); m.Log(Trunk, new(x + ox, low + .22f, z + oz), new(x + ox, Plate + .04f, z + oz), .150f + .025f * Dice(k + 5), .100f + .020f * Dice(k + 6), new(Abs(ox) * .7f * Sign(ox) + .05f * (Dice(k + 2) - .5f) * (ox == 0 ? 1 : 0), 0, oz * .6f), tone, .10f, 10);
        }
        foreach (int s in (int[])[-1, 1]) { m.Log(Trunk, new(-X - .55f, Plate + .03f, s * (Z + .03f)), new(X + .48f, Plate + .05f, s * (Z + .03f)), .175f, .125f, new(0, .05f, 0), new(.9f), .09f, 10); m.Log(Trunk, new(s * (X + .03f), Plate - .02f, -Z - .42f), new(s * (X + .03f), Plate, Z + .5f), .125f, .165f, new(0, .04f, 0), new(.9f), .09f, 10); m.Timber(Post, new(-X - .1f, F - .10f, s * Z), new(X + .1f, F - .10f, s * Z), .13f, .15f, Vector3.UnitZ, null, .006f); m.Timber(Post, new(s * X, F - .10f, -Z), new(s * X, F - .10f, Z), .13f, .15f, Vector3.UnitX, null, .006f); }
        // The boards of the room run toward the door. Knees have polished them round the fire, and feet between the door and the post.
        int n = 0; for (float x = -X; x < X - .02f; n++)
        {
            float w = Min(.22f + .11f * Dice(n + 100), X - x), hole = Pit - .05f; if (x < Fire.X - hole && x + w > Fire.X - hole) w = Fire.X - hole - x; else if (x >= Fire.X - hole - .001f && x < Fire.X + hole - .001f) w = Min(w, Fire.X + hole - x); if (w < .004f) { x += .004f; continue; } bool over = x + w / 2 > Fire.X - hole && x + w / 2 < Fire.X + hole; float tone = .62f + .42f * Dice(n + 140);
            void Laid(float a, float b) => m.Flat(Looks.Floor, new(x, F, b), new(0, 0, a - b), new(w, 0, 0), Vector3.UnitY, null, 10, 1, 0, p => new(new Vector3(1.02f, .98f, .94f) * tone * (1 + .45f * Exp(-Pow((p.X - .1f) / .55f, 2)) * Smooth(-.2f, 1.2f, p.Z)), 1));
            if (over) { Laid(-Z, Fire.Z - hole); Laid(Fire.Z + hole, Z); } else Laid(-Z, Z); x += w;
        }
        m.Flat(Post, new(-X, F - .04f, Z), new(0, 0, -2 * Z), new(2 * X, 0, 0), -Vector3.UnitY);
        // Outside: four boards, silver, with a dip where one sits to tie one's shoes.
        float laid = Z + .03f; for (int r = 0; r < 3; r++) { float broad = r == 0 ? .235f : r == 1 ? .345f : .225f; for (int part = 0; part < 2; part++) { float cut = r % 2 == 0 ? .7f : -.9f, a = part == 0 ? -X - .10f - .03f * Dice(r + 170) : cut + .003f, b = part == 0 ? cut - .003f : X + .10f + .03f * Dice(r + 175), z = laid + broad / 2; m.Timber(Grey, new(a - .10f * Dice(r + part + 185), F - .062f - .004f * r, z), new(b + .10f * Dice(r + part + 190), F - .062f - .004f * r, z), broad - .012f, .066f, Vector3.UnitZ, new Vector3(.86f, .82f, .77f) * (.72f + .5f * Dice(r * 2 + part + 180)), .0039f, default, .010f); } laid += broad; }
        foreach (float x in (float[])[-X, -.5f * Ken, .5f * Ken, X]) { float z = Z + Out - .12f, low = Low(x, z); m.Stone(Mossy, new(x, low + .02f, z), new Vector3(.58f, .36f, .50f) * (.8f + .4f * Dice((int)(x * 7) + 90)), x, .85f, new(.82f, .86f, .88f), 9); m.Log(Trunk, new(x, low + .10f, z), new(x, F - .08f, z), .105f, .085f, default, null, .08f, 8); m.Timber(Post, new(x, F - .115f, Z), new(x, F - .115f, Z + Out - .04f), .07f, .07f, Vector3.UnitX, null, .004f); }
        // One post holds the edge of the roof. It has grown crooked and was taken because of that.
        foreach (int s in (int[])[-1, 1]) { float x = s * (X + .12f), z = Z + Out + .02f; m.Stone(Mossy, new(x, Low(x, z) + .03f, z + .08f), new Vector3(.82f, .50f, .70f) * (s < 0 ? 1.12f : .92f), s, .85f, new(.82f, .86f, .88f), 10); float top = Reed.Under(x, z) - .22f, foot = Low(x, z) + .20f, bend = s < 0 ? -.17f : .09f; m.Tube(Trunk, [new(x, foot, z + .08f), new(x + bend * .55f, foot + (top - foot) * .22f, z + .07f), new(x + bend, foot + (top - foot) * .46f, z + .04f), new(x + bend * .30f, foot + (top - foot) * .74f, z), new(x, top + .06f, z)], t => .165f - .16f * t * (1 - .62f * t), new(1.1f, 1.05f, 1), 10, (t, turn) => 1 + .10f * Maker.Wave(t * 5 + Cos(turn), Sin(turn) + s, 1830), 7 + s, true); m.Log(Trunk, new(x + bend * .2f, top - .55f, z), new(x - s * .62f, top + .10f, z), .070f, .060f, new(-s * .04f, -.09f, 0), new(.95f), .08f, 8); }
        m.Log(Trunk, new(-X - .78f, Reed.Under(0, Z + Out) - .15f, Z + Out), new(X + .72f, Reed.Under(0, Z + Out) - .12f, Z + Out), .125f, .085f, new(0, .07f, 0), new(1, .95f, .9f), .10f, 10);
        // The stone before the door. Its left half is worn deeper: whoever lived here stepped up with the same foot.
        m.Slab(Mossy, new(0, .02f, Z + Out + .25f), new(1.62f, .44f, .66f), .03f, new(.88f, .89f, .90f), 6, p => .16f * Exp(-Pow((p.X + .28f) * 3.2f, 2) - Pow(p.Z * 1.6f, 2)));
    }

    internal static void Clay(Maker m, Maker inside, Farmhouse.Bay b, float low, float high, bool boards)
    {
        m.Flat(Looks.Clay, b.On(.05f, low, .026f), b.Along * (Ken - .1f), new(0, high - low, 0), b.Out, null, 8, 9, .010f, p => { float wet = Smooth(1.5f, .4f, p.Y + .3f * Maker.Wave(p.X * 2 + p.Z * 2, 1, 1811)), under = Smooth(Plate - .7f, Plate, p.Y); return new(Vector3.Lerp(new(.80f, .78f, .74f), new(.40f, .38f, .31f), wet) * (1 - .4f * under), 1); });
        inside.Flat(Soot, b.On(.05f, low, -.026f), b.Along * (Ken - .1f), new(0, high - low, 0), -b.Out, null, 12, 14, .006f, Smoked);
        if (!boards) return; int seed = (int)(b.On(0, 0).X * 31 + b.On(0, 0).Z * 17); int i = 0; for (float x = .07f; x < Ken - .08f; i++) { float w = .19f + .27f * Dice(seed + i + 300); if (x + w > Ken - .22f) w = Ken - .07f - x; float lean = .030f * (Dice(seed + i + 315) - .5f); m.Timber(Board, b.On(x + w / 2 - lean, .14f + .09f * Dice(seed + i + 330), .058f + .022f * Dice(seed + i + 345)), b.On(x + w / 2 + lean, F + .74f - .12f * Dice(seed + i + 390), .058f + .022f * Dice(seed + i + 345)), w - .010f, .040f, b.Along, new Vector3(1, .98f, .94f) * (.72f + .5f * Dice(seed + i + 420)), .003f, default, .003f); x += w; }
        m.Timber(Post, b.On(.02f, F + .66f + .03f * Dice(seed), .105f), b.On(Ken - .02f, F + .66f + .03f * Dice(seed + 1), .105f), .115f, .06f, Vector3.UnitY, null, .0039f, new(0, .02f, 0));
    }
    /// <summary>Forty years of one small fire. It lies thickest high up and near the hearth.</summary>
    internal static Vector4 Smoked(Vector3 p) { float near = Exp(-Pow(Vector2.Distance(new(p.X, p.Z), new(Fire.X, Fire.Z)) / 3.2f, 2)), high = Smooth(F + .1f, F + 1.5f, p.Y + .20f * Maker.Wave(p.X * 1.3f + p.Z, p.Y * .7f, 1812)); float tone = float.Lerp(1.25f, .34f, Math.Clamp(high * (.62f + .45f * near), 0, 1)); return new(Vector3.Lerp(new(.92f, .94f, 1.12f), new(1.04f, 1, .96f), Smooth(.4f, 1, tone)) * tone, 1); }

    private static void Walls(Maker m, Maker fine, Maker inside)
    {
        // Behind: loam, and one long wall for what one hangs up. To the sides a window that a cat could use.
        // The smoke has drawn on two walls what once hung there. They are made finely and thinned afterwards, or one could not tell the things apart.
        var drawn = new Maker { Coarse = inside.Coarse };
        OwnAlcove.Outside(m, drawn); for (int i = 0; i < 2; i++) Clay(m, new Maker(), Farmhouse.Back(X - i * Ken, -Z), F - .02f, Plate - .08f, true); Pegs(drawn); inside.Take(drawn.Painted(drawn.Coarse ? .5f : .18f));
        for (int i = 0; i < 2; i++) { Clay(m, inside, Farmhouse.Right(Z - i * Ken, X), F - .02f, Plate - .08f, true); if (i == 0) { Clay(m, inside, Farmhouse.Left(-Z, -X), F - .02f, F + .72f, true); Clay(m, inside, Farmhouse.Left(-Z, -X), F + 1.42f, Plate - .08f, false); var b = Farmhouse.Left(-Z, -X); foreach (float y in (float[])[F + .74f, F + 1.42f]) m.Timber(Post, b.On(.05f, y, 0), b.On(Ken - .05f, y, 0), .06f, .12f, Vector3.UnitY, null, .003f); for (float q = .16f; q < Ken - .1f; q += .135f) m.Bamboo(Looks.Bamboo, b.On(q, F + .74f, .02f), b.On(q, F + 1.42f, .02f), .014f, new(.7f, .62f, .5f), 8); } else Clay(m, inside, Farmhouse.Left(0, -X), F - .02f, Plate - .08f, true); }
        // Before: loam with the swords of wood on it, the open door, and two leaves of paper.
        Clay(m, inside, Farmhouse.Front(-X, Z), F - .02f, Plate - .08f, true);
        for (int i = 1; i < 3; i++) { var b = Farmhouse.Front(-X + i * Ken, Z); m.Timber(Post, b.On(0, Lintel + .03f, 0), b.On(Ken, Lintel + .03f, 0), .15f, .11f, Vector3.UnitY, null, .004f); m.Flat(Looks.Clay, b.On(.05f, Lintel + .08f, .02f), b.Along * (Ken - .1f), new(0, Plate - Lintel - .15f, 0), b.Out, new(.55f, .53f, .50f), 4, 2, .006f); inside.Flat(Soot, b.On(.05f, Lintel + .08f, -.02f), b.Along * (Ken - .1f), new(0, Plate - Lintel - .15f, 0), -b.Out, new(.30f), 4, 2, .006f); m.Timber(Looks.Floor, b.On(.02f, F + .010f, 0), b.On(Ken - .02f, F + .010f, 0), .15f, .028f, b.Out, new(1.05f, 1, .95f), .001f); }
        // The two leaves of paper are drawn by OwnDoor, since one can paper them anew.
        Farmhouse.Paper(m, Farmhouse.Front(-X, Z), .86f, F + .028f, .885f, Lintel - F - .07f, -.075f, 3, 6, .34f, 1829);
        // Where it was shut in, it wanted out: marks of claws on the lowest board, inside. The paper above them is new, and closed with a blossom.
        var paper = Farmhouse.Front(.5f * Ken, Z); for (int i = 0; i < 26; i++) { float x = .16f + .52f * Dice(i + 500), y = F + .09f + .16f * Dice(i + 530), l = .07f + .13f * Dice(i + 560), lean = .05f * (Dice(i + 590) - .5f); for (int k = 0; k < 3; k++) { var a = paper.On(x + k * .013f, y + l, .0135f - .021f); fine.Quad(Fresh, a, a + paper.Along * .0035f, a + paper.Along * (.0025f + lean) - new Vector3(0, l, 0), a + paper.Along * lean - new Vector3(0, l, 0), -paper.Out, new(.75f, .72f, .66f, 1), default, new(.01f, 0), new(.01f, .1f), new(0, .1f)); } }
        Leashed(inside);
    }
    private static void Doors(Action<float, float, int> each) { each(.03f, .03f, 0); each(.885f, -.015f, 1); }
    /// <summary>The same paper with a lamp behind it.</summary>
    private static readonly House[] Panes = [.. Enumerable.Range(0, 2).Select(one => new House("hermit-panes-" + one, (m, _, _) => Doors((x, z, k) =>
    {
        if (k != one) return;
        var b = Farmhouse.Front(.5f * Ken, Z); float low = F + .37f, high = Lintel - F - .46f; m.Sheet(Looks.Lit, (u, v) => b.On(x + .032f + u * .82f, low + v * high, z - .0045f), 6, 8, b.Out, (u, v) => new(u * .82f, v * high), (u, v) => { float dx = x + u * .82f - .75f, dy = v * high - .10f; return new(new Vector3(1, .84f, .66f) * (.10f + .95f * Exp(-(dx * dx + dy * dy) * 2.4f)), 1); });
    }), 4) { Layers = 1 << 5 })];

    // ---------------------------------------------------------------- the four pegs

    private static readonly float[] Hangs = [.10f, .58f, 1.30f, 2.12f]; private const float Nail = F + 1.52f;
    private static float Round(Vector2 p, Vector2 half, float r) { var q = Vector2.Abs(p) - half + new Vector2(r); return Min(Max(q.X, q.Y), 0) + Vector2.Max(q, default).Length() - r; }
    /// <summary>How far a place on the wall lies outside of what hung there: a board with a cut top, a ladle, a towel over its peg, and a small coat.</summary>
    private static float Hung(int i, Vector2 p) => i switch
    {
        0 => Max(Round(p + new Vector2(0, .38f), new(.055f, .40f), .004f), Abs(p.X) * .9f + p.Y - .035f), 1 => Min(Round(p + new Vector2(.004f * p.Y, .16f), new(.011f, .18f), .008f), (p + new Vector2(0, .375f)).Length() - .062f),
        2 => Min(Round(p + new Vector2(.055f, .25f), new(.062f, .28f), .015f), Round(p + new Vector2(-.060f, .20f), new(.060f, .235f), .015f)),
        _ => Min(Round(p + new Vector2(0, .215f), new(.085f + .10f * Math.Clamp(-p.Y - .10f, 0, .4f), .215f), .03f), Min(Sleeve(p, 1), Sleeve(p, -1)))
    };
    private static float Sleeve(Vector2 p, int s) { var q = p - new Vector2(s * .135f, -.105f); const float c = .94f, n = .34f; q = new(q.X * c - s * q.Y * n, s * q.X * n + q.Y * c); return Round(q, new(.085f, .050f), .02f); }
    private static void Pegs(Maker m)
    {
        float x0 = -.5f * Ken + .05f, x1 = X - .05f, y0 = F, y1 = Plate - .08f; Vector3 At(float u, float v) { float x = float.Lerp(x1, x0, u), y = float.Lerp(y0, y1, v); return new(x, y, -Z + .026f + .006f * Maker.Wave(x * 1.3f, y * 1.3f, 1813)); }
        m.Sheet(Soot, At, 230, 116, Vector3.UnitZ, (u, v) => new(u * (x1 - x0), -v * (y1 - y0)), (u, v) =>
        {
            var p = At(u, v); var c = Smoked(p); for (int i = 0; i < 4; i++)
            {
                float d = Hung(i, new(p.X - Hangs[i], p.Y - Nail)) + .004f * Maker.Wave(p.X * 22, p.Y * 22, 1814 + (uint)i); if (d > .05f) continue; var clean = new Vector3(1.55f, 1.46f, 1.32f) * (.92f + .12f * Maker.Wave(p.X * 5, p.Y * 5, 1819));
                // Three were left by the smoke. The fourth was drawn by a finger.
                float share = i < 3 ? Smooth(.010f, -.006f, d) : .80f * Smooth(.0085f, .003f, Abs(d)) * (.75f + .25f * Maker.Wave(p.X * 30, p.Y * 30, 1818)); c = new(Vector3.Lerp(new(c.X, c.Y, c.Z), clean, Math.Clamp(share, 0, 1)), 1);
            }
            return c;
        });
        for (int i = 0; i < 4; i++) { bool young = i == 3; var foot = new Vector3(Hangs[i], Nail, -Z + .02f); m.Log(young ? Fresh : Looks.Smoked, foot, foot + new Vector3(.004f * i, .020f, .095f), .0115f, .0095f, default, young ? null : new(.75f), .10f, 9); if (young) for (int k = 0; k < 3; k++) m.Stalk(Fresh, new(Hangs[i] + .03f * k - .04f, F + .004f, -Z + .10f + .03f * k), new(Hangs[i] + .03f * k - .01f, F + .010f, -Z + .12f), .006f, new(1, .9f, .75f), new(0, .008f, 0)); }
        // A rail between the posts, at the height at which it does not hide them.
        m.Timber(Post, new(-.5f * Ken, Plate - .10f, -Z + .05f), new(X, Plate - .10f, -Z + .05f), .07f, .05f, Vector3.UnitY, new(.5f), .003f); m.Timber(Looks.Smoked, new(.5f * Ken, F, -Z + .02f), new(.5f * Ken, Plate, -Z + .02f), .11f, .07f, Vector3.UnitX, null, .004f);
    }

    // ---------------------------------------------------------------- the post with the years

    /// <summary>Each sign stands for five years. Where one cuts tells how tall one is: they climb for fifteen years, stay, and sink again.</summary>
    private static readonly (float X, float Y, float Lean)[] Years = [(-.018f, .80f, .10f), (.010f, .97f, -.05f), (-.006f, 1.13f, .04f), (-.052f, 1.27f, .02f), (.026f, 1.28f, -.01f), (-.050f, 1.20f, 0), (.028f, 1.205f, .01f), (-.048f, 1.345f, -.02f), (.030f, 1.35f, .02f), (-.046f, 1.425f, .02f), (.032f, 1.415f, -.05f), (.030f, 1.12f, .08f)];
    private const float Sign = .058f; private static readonly float Face = .112f;
    private static Vector3 Place(int i, float x, float y) { var (px, py, lean) = Years[i]; float a = (x - .5f) * Sign, b = (.5f - y) * Sign; return new(Pole.X + px + a * Cos(lean) - b * Sin(lean), F + py + a * Sin(lean) + b * Cos(lean), Pole.Z + Face); }
    /// <summary>Where the stroke of this year goes: the fourth of the last sign.</summary>
    private static Vector3 Last => Place(11, .24f, .67f);
    private static readonly float[][] Strokes = [[.10f, .14f, .90f, .11f], [.52f, .13f, .51f, .88f], [.53f, .48f, .84f, .46f], [.24f, .46f, .25f, .88f], [.04f, .90f, .96f, .87f]];
    /// <summary>A cut with a knife: two flanks that meet in the wood, one dark and one that catches the light, and a splinter that stands at its lip.</summary>
    private static void Slit(Maker m, int sign, int stroke, float until = 1)
    {
        var s = Strokes[stroke]; int seed = sign * 5 + stroke; float age = seed / 58f, shake = sign > 9 ? .05f : sign < 2 ? .07f : .015f; float D(int k) => (Dice(seed * 4 + k + 700) - .5f) * 2 * shake; var a = Place(sign, s[0] + D(0), s[1] + D(1)); var b = Place(sign, s[2] + D(2), s[3] + D(3)); b = Vector3.Lerp(a, b, until);
        var way = Vector3.Normalize(b - a); var side = Vector3.Cross(Vector3.UnitZ, way); bool made = seed >= 58; float wide = made ? .0042f : .0034f + .001f * Dice(seed + 640); var old = made ? new Vector3(1.25f, 1.05f, .80f) : Vector3.Lerp(new(.34f, .27f, .21f), new(.95f, .78f, .58f), Pow(age, 2.6f)); var look = made || age > .8f ? Fresh : Bitten;
        foreach (int k in (int[])[-1, 1]) m.Sheet(look, (u, v) => { float end = Sqrt(Max(0, 1 - Pow(u * 2 - 1, 8))); return Vector3.Lerp(a, b, u) + side * (k * wide * v * end) + Vector3.UnitZ * (.0012f + .0004f * v); }, 10, 2, Vector3.UnitZ, (u, v) => new(u * .05f, v * .01f), (u, v) => new(old * (k * side.Y + k * side.X * .4f < 0 ? .40f + .15f * v : .85f + .35f * v), 1));
    }
    private static readonly House New = new("hermit-stroke", (m, _, _) => Slit(m, 11, 3), .3f), Half = new("hermit-stroke-half", (m, _, _) => Slit(m, 11, 3, .5f), .3f), Sixtieth = new("hermit-stroke-last", (m, _, _) => Slit(m, 11, 4), .3f), Begun = new("hermit-stroke-last-half", (m, _, _) => Slit(m, 11, 4, .5f), .3f);
    /// <summary>What falls from the knife.</summary>
    private static readonly House Curls = new("hermit-curls", (m, _, _) => { for (int i = 0; i < 9; i++) { float x = Pole.X + .02f + .16f * (Dice(i + 800) - .4f), z = Pole.Z + .17f + .12f * Dice(i + 810), a = Dice(i + 820) * Tau, r = .004f + .003f * Dice(i + 830); m.Sheet(Fresh, (u, v) => { float t = u * 5.2f; var q = new Vector3((v - .5f) * .005f, r + r * Sin(t), r * Cos(t) + u * .010f); return new Vector3(x + q.X * Cos(a) + q.Z * Sin(a), F + .001f + q.Y, z - q.X * Sin(a) + q.Z * Cos(a)); }, 12, 1, Vector3.UnitY, (u, v) => new(u * .05f, v * .01f)); } }, .4f);

    // ---------------------------------------------------------------- the room

    private static readonly Vector3 Leash = new(.5f * Ken - .02f, F + 1.42f, Z - .085f);
    private static void Leashed(Maker m)
    {
        m.Log(Looks.Smoked, Leash + new Vector3(0, 0, .03f), Leash + new Vector3(0, .015f, -.07f), .010f, .008f, default, null, .1f, 8);
        // A rope in four loops, grey with hair, and round it a red cord with two knots.
        for (int i = 0; i < 4; i++) { var ring = new Vector3[27]; float wide = .062f + .012f * i, fall = .40f + .035f * Dice(i + 840); for (int k = 0; k <= 26; k++) { float a = k / 26f * Tau; ring[k] = Leash + new Vector3(Sin(a) * wide * (1 - .5f * Cos(a)) + .006f * i, -fall / 2 + fall / 2 * Cos(a), -.045f - .008f * i + .010f * Sin(a * 2 + i)); } m.Tube(Looks.Rope, ring, _ => .0072f, new(.82f, .74f, .64f), 7, null, i, false, .06f); }
        var knot = Leash + new Vector3(.01f, -.26f, -.060f); m.Lash(Looks.Dyed, knot, Vector3.UnitY, .036f, .0042f, 3, false); foreach (float y in (float[])[0, -.032f]) { m.Stone(Looks.Dyed, knot + new Vector3(.004f, y, -.040f), new(.020f, .017f, .016f), y * 90, .2f, null, 10); }
        foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Dyed, [knot + new Vector3(s * .005f, -.032f, -.042f), knot + new Vector3(s * .020f, -.075f, -.040f), knot + new Vector3(s * .016f, -.125f, -.034f)], t => .0036f - .0006f * t, null, 6);
        m.Turned(Looks.Rubbed, Leash + new Vector3(-.055f, -.40f, -.055f), [new(0, -.02f), new(.014f, -.018f), new(.017f, 0), new(.014f, .018f), new(0, .02f)], null, 14);
    }

    private static void Room(Maker m)
    {
        // The post in the middle. Hands have made it round and dark at the height of a hand.
        m.Stone(Looks.Field, Pole + new Vector3(0, -.06f, 0), new(.44f, .20f, .44f), 1, .6f, new(.6f), 14); m.Sheet(Handled, (u, v) => { float a = u * Tau, r = Face / Pow(Pow(Abs(Cos(a)), 7) + Pow(Abs(Sin(a)), 7), 1 / 7f), y = v * (Plate + .12f - F); r *= 1 + .010f * Maker.Wave(a * 1.5f, y * 1.1f, 1815) * (Abs(Sin(a) - 1) < .25f ? 0 : 1); return Pole + new Vector3(Cos(a) * r, y, Sin(a) * r); }, 64, 30, Vector3.UnitY, (u, v) => new(u * .8f, v * 2.2f), (u, v) => { float y = v * (Plate + .12f - F), hand = Exp(-Pow((y - 1.0f) / .38f, 2)); return new(Vector3.Lerp(new(.62f, .54f, .47f), new(.98f, .80f, .62f), hand) * (1 - .55f * Smooth(1.3f, 2.1f, y)), 1); }, (u, v, n) => { float a = u * Tau; return Vector3.Dot(n, new(Cos(a), 0, Sin(a))) < 0 ? -n : n; });
        for (int i = 0; i < 12; i++) for (int k = 0; k < 5; k++) if (i * 5 + k < 58) Slit(m, i, k);
        // Beams, black, and the pole over the fire.
        foreach (float x in (float[])[-.5f * Ken, .5f * Ken]) m.Log(Looks.Smoked, new(x, Plate + .12f, -Z - .12f), new(x, Plate + .12f, Z + .12f), .115f, .10f, new(0, .16f, 0), null, .08f, 12); m.Log(Looks.Smoked, new(-X, Plate + .34f, Fire.Z), new(X, Plate + .34f, Fire.Z), .080f, .075f, new(0, .03f, 0), null, .06f, 12);

        // The hearth is cold.
        const float r = Pit; for (int k = 0; k < 4; k++) { float a = k * PI / 2; var o = new Vector3(Cos(a), 0, Sin(a)); var s = new Vector3(-Sin(a), 0, Cos(a)); m.Timber(Looks.Pillar, Fire + o * (r - .055f) - s * (r - (k % 2) * .11f), Fire + o * (r - .055f) + s * (r - (k % 2) * .11f), .11f, .080f, o, new(1.2f, 1.15f, 1.1f), .001f, default, .008f); m.Flat(Looks.Stove, Fire + o * (r - .11f) - s * r + new Vector3(0, -.30f, 0), s * r * 2, new(0, .28f, 0), -o, new(.5f, .46f, .42f), 6, 3, .008f); }
        float high = Plate + .34f - F; var top = Fire + new Vector3(0, high, 0); m.Cord(Looks.Rope, .010f, top + new Vector3(0, .08f, 0), top + new Vector3(0, -.24f, 0)); m.Lash(Looks.Rope, top, Vector3.UnitX, .088f, .011f, 5); m.Bamboo(Looks.Cane, top + new Vector3(0, -.18f, 0), Fire + new Vector3(0, 1.02f, 0), .026f, new(.6f, .55f, .5f)); m.Tube(Looks.Iron, [Fire + new Vector3(0, 1.1f, 0), Fire + new Vector3(0, .62f, 0), Fire + new Vector3(.012f, .555f, 0), Fire + new Vector3(.034f, .545f, 0), Fire + new Vector3(.045f, .575f, 0)], _ => .0075f, null, 8, null, 0, true); Put(m, Fire + new Vector3(.034f, .345f, 0), .8f, TeaKettle);
        for (int k = 0; k < 2; k++) m.Tube(Looks.Iron, [Fire + new Vector3(.24f, -.16f, .20f + k * .012f), Fire + new Vector3(.25f, .06f, .21f + k * .016f), Fire + new Vector3(.252f, .13f, .213f + k * .016f)], _ => .0032f, null, 6, null, 0, true);

        // One seat, grey where one sat, and beside it nothing but a tray.
        var used = new Maker(); Put(used, Fire + new Vector3(-.98f, 0, 0), 2, Seat, 0, 0, 1.06f); m.Take(used.Tone(_ => new(.58f, .52f, .46f))); m.Box(Looks.Black, new(.24f, .012f, .20f), Drunk + new Vector3(0, .007f, 0), new(1.4f, 1.3f, 1.2f), .004f); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Black, new(.24f, .020f, .007f), Drunk + new Vector3(0, .016f, s * .098f), null, .003f);
        foreach (var (a, b, w, d) in ((float, float, float, float)[])[(-.02f, -.05f, .86f, 1.75f), (Fire.X, 1.08f, 1.7f, .86f), (Fire.X, -1.02f, 1.7f, .86f)]) m.Sheet(Looks.Mat, (u, v) => { float x = (u - .5f) * w, z = (v - .5f) * d, lift = .010f * Pow(Abs(u * 2 - 1), 16) * Maker.Wave(a * 3 + v * 2, b, 1816); return new(a + x, F + .006f + .003f * Maker.Wave(x * 5 + a, z * 5, 1817) + Max(0, lift), b + z); }, 22, 22, Vector3.UnitY, (u, v) => w > d ? new(v * d, u * w) : new(u * w, v * d), (u, v) => new(new Vector3(.92f, .90f, .84f) * (.74f + .12f * Maker.Wave(u * 3 + a, v * 3 + b, 1816)), 1));

        // The desk: ink, a brush that was washed, a lamp, and the long stand on which the scroll lay. Where it lay the wood is dark.
        Put(m, Desk, 0, q =>
        {
            q.Timber(Looks.Floor, new(-.62f, .30f, 0), new(.62f, .30f, 0), .40f, .034f, Vector3.UnitZ, new(.9f, .82f, .74f), .001f, default, .006f); foreach (int s in (int[])[-1, 1]) q.Box(Looks.Floor, new(.030f, .285f, .34f), new Vector3(s * .52f, .142f, 0), new(.8f, .72f, .64f));
            q.Sheet(Looks.Dusty, (u, v) => new(-.36f + u * .72f, .3178f, -.17f + v * .24f), 30, 12, Vector3.UnitY, (u, v) => new(u * .7f, v * .24f), (u, v) => new(new Vector3(.95f, .90f, .82f) * (Abs(u - .5f) < .40f && Abs(v - .5f) < .20f ? .42f : .85f), 1)); foreach (int s in (int[])[-1, 1]) q.Box(Looks.Black, new(.024f, .055f, .12f), new Vector3(s * .30f, .345f, -.05f), null, .004f);
            q.Box(Looks.Coal, new(.085f, .020f, .14f), new Vector3(.47f, .328f, .02f), new(1.4f, 1.4f, 1.45f), .006f); q.Tube(Looks.Bamboo, [new(.36f, .323f, .12f), new(.52f, .324f, .145f)], _ => .0042f, null, 8); q.Tube(Looks.Hemp, [new(.36f, .323f, .12f), new(.325f, .322f, .114f)], t => .0045f * (1 - .85f * t), new(.5f, .45f, .4f), 8); Put(q, new(-.50f, .317f, .02f), 0, b => Bowl(b, Looks.Bowl, .034f, .030f));
        }); Put(m, Desk + new Vector3(.86f, 0, .02f), .2f, Lamp);
        // Bedding, folded as it is folded only by somebody who does not come back tomorrow. One pillow.
        for (int i = 0; i < 4; i++) { int k = i; m.Sheet(i % 2 == 0 ? Looks.Indigo : Looks.Hemp, (u, v) => { float a = v * Tau, c = Cos(a), s = Sin(a), q = Pow(Abs(u * 2 - 1), 10), n = 5; float d = Pow(Pow(Abs(c), n) + Pow(Abs(s), n), -1 / n); return new(-X + .36f + .25f * c * d * (1 - .04f * q) + .008f * Maker.Wave(u * 3 + k, v * 4, 1821), F + .062f + k * .108f + .052f * s * d * (1 - .25f * q) + .006f * Maker.Wave(u * 4, v * 3 + k, 1822), .98f + (u - .5f) * 1.02f); }, 20, 30, Vector3.UnitY, (u, v) => new(u, v * .7f), (u, v) => new(Vector3.One * (k % 2 == 0 ? .9f : .62f), 1), (u, v, n) => { float a = v * Tau; return Vector3.Dot(n, new(Cos(a), Sin(a), 0)) < 0 ? -n : n; }); }
        Put(m, new(-X + .36f, F + .44f, .98f), PI / 2, q => { q.Box(Looks.Hinoki, new(.26f, .07f, .09f), new Vector3(0, .04f, 0), new(.6f, .5f, .4f), .012f); q.Tube(Looks.Linen, [new(-.12f, .095f, 0), new(.12f, .095f, 0)], t => .036f, null, 12, null, 0, true); });
        // One of each on the shelf, washed, with its mouth down.
        foreach (float y in (float[])[F + .78f, F + 1.16f]) { m.Timber(Looks.Smoked, new(X - .17f, y, -1.55f), new(X - .17f, y, -.18f), .25f, .024f, Vector3.UnitX, null, .002f); foreach (float z in (float[])[-1.46f, -.27f]) m.Timber(Looks.Smoked, new(X - .27f, y - .02f, z), new(X - .05f, y - .20f, z), .035f, .03f, Vector3.UnitZ, null, .002f); }
        Put(m, new(X - .18f, F, -1.25f), .4f, q => Jar(q, .52f)); Put(m, new(X - .20f, F, -.60f), 0, q => Tub(q, .17f, .19f)); Put(m, new(X - .17f, F + .79f, -1.32f), 1, q => Jar(q, .24f, false)); Put(m, new(X - .17f, F + .79f, -.94f), 1, q => Jar(q, .17f, false)); foreach (var (z, big) in ((float, float)[])[(-.62f, .066f), (-.40f, .052f)]) Put(m, new(X - .17f, F + .792f + big * .85f, z), 0, b => Bowl(b, Looks.Red, big, big * .85f), PI); foreach (float d in (float[])[0, .012f]) m.Tube(Looks.Black, [new(X - .10f + d, F + .795f, -.62f), new(X - .10f + d * .5f, F + .795f, -.42f)], t => .0036f - .0016f * t, null, 6);
        for (int i = 0; i < 3; i++) Put(m, new(X - .17f, F + 1.175f, -1.30f + i * .42f), i, q => Basket(q, .11f + .02f * i, .10f + .03f * i)); m.Log(Looks.Smoked, new(X - .06f, F + 1.55f, .9f), new(X - .15f, F + 1.57f, .9f), .010f, .009f); Put(m, new(X - .10f, F + 1.52f, .9f), -PI / 2, Hat);
        // The bowl of the dog, turned over and clean.
        Put(m, new(.52f, F + .075f, Z - .22f), 0, b => Bowl(b, Looks.Jar, .11f, .075f), PI);
    }
    /// <summary>The ash: combed in rings like the gravel of a temple, or with the line of a finger through it.</summary>
    private static House Ashes(bool touched) => new(touched ? "hermit-ash-touched" : "hermit-ash", (m, _, _) => m.Sheet(Looks.Ash, (u, v) =>
    {
        float x = (u - .5f) * (Pit - .10f) * 2, z = (v - .5f) * (Pit - .10f) * 2, d = Sqrt(x * x + z * z), comb = .0062f * Sin(d * 150) * Smooth(.05f, .09f, d) * Smooth(.29f, .26f, Max(Abs(x), Abs(z))), line = 0; if (touched) { float t = Math.Clamp((x + .15f) / .27f, 0, 1), off = Abs(z - .12f - .030f * Sin(t * 4)) + Max(0, Abs(x + .015f) - .135f); line = -.016f * Exp(-Pow(off / .013f, 2)) + .008f * Exp(-Pow((off - .026f) / .010f, 2)); comb *= 1 - Exp(-Pow(off / .024f, 4)); }
        return Fire + new Vector3(x, -.075f + .025f * Exp(-Pow(d / .16f, 2)) + comb + line, z);
    }, 56, 56, Vector3.UnitY, (u, v) => new(u * .6f, v * .6f), (_, _) => new(.92f, .91f, .90f, 1)), .5f);
    private static readonly House Combed = Ashes(false), Touched = Ashes(true);
    private static House Cup(string id, Vector3 at, bool full, Look look) => new("hermit-" + id, (m, _, _) => { Put(m, at + new Vector3(0, .013f, 0), .4f, b => Bowl(b, look, .056f, .062f, look == Looks.Celadon ? new(.80f, .78f, .72f) : null)); if (full) m.Sheet(Tea, (u, v) => at + new Vector3(Cos(u * Tau) * v * .0505f, .013f + .046f, Sin(u * Tau) * v * .0505f), 28, 1, Vector3.UnitY, (u, v) => new(u, v)); else m.Sheet(Tea, (u, v) => at + new Vector3(Cos(u * Tau) * v * .016f + .004f, .013f + .0125f, Sin(u * Tau) * v * .014f), 16, 1, Vector3.UnitY, (u, v) => new(u, v)); }, .3f);
    private static readonly House Full = Cup("tea", Drunk, true, Looks.Celadon), Empty = Cup("tea-drunk", Drunk, false, Looks.Celadon), Yours = Cup("second", Second, true, Looks.Bowl), YoursDrunk = Cup("second-drunk", Second, false, Looks.Bowl);

    /// <summary>The room as boxes, for the light that bounces.</summary>
    private static IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Boxes()
    {
        Vector3 loam = new(.16f, .13f, .10f), floor = new(.22f, .14f, .09f), earth = new(.10f, .10f, .07f), straw = new(.055f, .040f, .028f), paper = new(.72f, .66f, .54f); const float t = .06f;
        (Vector3, Vector3, float, Vector3) Box(float x0, float x1, float y0, float y1, float z0, float z1, Vector3 c) => (new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new(x1 - x0, y1 - y0, z1 - z0), 0, c);
        yield return Box(-20, 20, -.6f, 0, -20, 20, earth); yield return Box(-X, X, F - .12f, F, -Z, Z + Out, floor); yield return Box(-X, X, F, Plate, -Z - t, -Z + t, loam); foreach (int s in (int[])[-1, 1]) yield return Box(s * X - t, s * X + t, F, Plate + .4f, -Z, Z, loam);
        yield return Box(-X, -.5f * Ken, F, Plate, Z - t, Z + t, loam); yield return Box(-.5f * Ken, X, Lintel, Plate, Z - t, Z + t, loam); yield return Box(.5f * Ken, X, F, Lintel, Z - .03f, Z + .03f, paper);
        float rise = Reed.Ridge - Reed.Eave, run = Reed.Deep, slope = Sqrt(rise * rise + run * run), pitch = Atan2(rise, run); foreach (int s in (int[])[-1, 1]) yield return (new(0, (Reed.Ridge + Reed.Eave) / 2 - .1f, s * run / 2), new(Reed.Long * 2 - 1.2f, .3f, slope), s * pitch, straw);
        foreach (int s in (int[])[-1, 1]) yield return Box(s * Reed.Top - .2f, s * Reed.Top + .2f, Plate + .5f, Reed.Ridge, -1.5f, 1.5f, straw);
    }

    // ---------------------------------------------------------------- outside

    private static void Around(Maker m, Maker fine)
    {
        // Wood for a winter, split small. A few pieces are gone from the end by the door.
        Put(fine, new(-X - .36f, Low(-X - .36f, -.2f) + .02f, -.2f), PI / 2, q => Firewood(q, 2.3f, 1.1f, .40f)); Put(fine, new(X + .10f, F - .02f, Z + .22f), -.3f, Broom, -.10f);
        // Two swords of wood on their pegs. One is as long as an arm and a half, the other was made for a child.
        foreach (var (y, l, x0) in ((float, float, float)[])[(F + 1.52f, 1.02f, -X + .28f), (F + 1.30f, .64f, -X + .30f)]) { foreach (float q in (float[])[.16f, .80f]) fine.Log(Post, new(x0 + l * q, y - .028f, Z + .02f), new(x0 + l * q, y - .012f, Z + .115f), .010f, .009f, default, null, .1f, 7); fine.Sheet(Handled, (u, v) => { float a = v * Tau, taper = u > .955f ? Sqrt(Max(0, 1 - Pow((u - .955f) / .045f, 2))) : u < .008f ? .8f : 1; return new(x0 + u * l, y + .030f * u * u * l + Cos(a) * (.0165f - .004f * u) * taper, Z + .075f + Sin(a) * (.0115f - .002f * u) * taper); }, 40, 12, Vector3.UnitY, (u, v) => new(u * l, v * .09f), (u, _) => new(Vector3.Lerp(new(.62f, .50f, .40f), new(1.0f, .84f, .66f), Smooth(.24f, .30f, u)), 1), (u, v, n) => { float a = v * Tau; return Vector3.Dot(n, new(0, Cos(a), Sin(a))) < 0 ? -n : n; }); }
        // Where the dog lies: earth pressed smooth, and round it a wall of needles that it has pushed together in ten years.
        m.Sheet(Looks.Doma, (u, v) => { float a = u * Tau, rx = .52f * v * 1.35f, rz = .41f * v * 1.35f, w = 1 + .05f * Sin(a * 3 + 1); var p = Hollow + new Vector2(Cos(a) * rx, Sin(a) * rz) * w; return new(p.X, Low(p.X, p.Y) + .012f + .055f * Exp(-Pow((v - .78f) / .13f, 2)) - .03f * Smooth(.88f, 1, v), p.Y); }, 56, 16, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * .6f, Sin(u * Tau) * v * .5f), (u, v) => new(Vector3.Lerp(new(.30f, .27f, .23f), new(.42f, .34f, .27f), Smooth(.45f, .75f, v)) * (.8f + .4f * Dice((int)(u * 56) * 17 + (int)(v * 16) + 7000)), 1));
        for (int i = 0; i < 420; i++) { float a = Dice(i + 9000) * Tau, v = .58f + .62f * Dice(i + 11000), w = 1 + .05f * Sin(a * 3 + 1); var p = Hollow + new Vector2(Cos(a) * .702f, Sin(a) * .5535f) * v * w; float y = Low(p.X, p.Y) + .014f + .055f * Exp(-Pow((v - .78f) / .13f, 2)), turn = a + PI / 2 + 1.6f * (Dice(i + 13000) - .5f), l = .09f + .10f * Dice(i + 15000); fine.Stalk(Needles, new(p.X, y, p.Y), new(p.X + Cos(turn) * l, y + .020f * Dice(i + 17000), p.Y + Sin(turn) * l), .0085f, Vector3.One * (.6f + .8f * Dice(i + 19000)), new(0, .008f, 0)); }
    }

    private static void Yard(Maker m, Maker fine)
    {
        // Stones from the road to the door, set for short steps.
        for (int i = 0; i < 9; i++) { float z = Z + Out + .92f + i * .56f, x = .16f * Sin(i * 1.4f) + .10f * (Dice(i + 5100) - .5f), low = Low(x, z); m.Slab(Mossy, new(x, low + .005f, z), new(.44f + .12f * Dice(i + 5110), .15f, .36f + .08f * Dice(i + 5120)), Dice(i + 5130) * 3, new Vector3(.80f, .82f, .74f) * (.8f + .3f * Dice(i + 5140)), 3.2f); }
        // The post one strikes. The rope is gone where the wood hits it, at the shoulder of a grown person, and lower down, where a child hits.
        float foot = Low(Struck.X, Struck.Y); const float high = 1.86f; float Bite(float y, float a) { float front = Exp(-Pow(Atan2(Sin(a - .5f), Cos(a - .5f)) / .75f, 2)); return front * (.034f * Exp(-Pow((y - 1.40f) / .11f, 2)) + .022f * Exp(-Pow((y - .84f) / .085f, 2))); }
        m.Sheet(Bitten, (u, v) => { float a = u * Tau, y = v * high, r = .118f * (1 + .03f * Maker.Wave(Cos(a) * 1.5f + y, Sin(a) * 1.5f, 1823)) - Bite(y, a) * (1 + .5f * Maker.Wave(a * 6, y * 26, 1824)); return new(Struck.X + Sin(a) * r, foot - .1f + y, Struck.Y + Cos(a) * r); }, 26, 46, Vector3.UnitY, (u, v) => new(u * .74f, v * high), (u, v) => { float b = Bite(v * high, u * Tau) / .034f; return new(Vector3.Lerp(new Vector3(.40f, .37f, .33f) * (.7f + .3f * Smooth(0, .4f, v)), new(.92f, .78f, .60f), Smooth(.15f, .8f, b)), 1); }, (u, v, n) => { float a = u * Tau; return Vector3.Dot(n, new(Sin(a), 0, Cos(a))) < 0 ? -n : n; });
        m.Sheet(Bitten, (u, v) => new(Struck.X + Sin(u * Tau) * .118f * v, foot - .1f + high + .012f * (1 - v), Struck.Y + Cos(u * Tau) * .118f * v), 24, 3, Vector3.UnitY, (u, v) => new(v * Cos(u * Tau) * .2f, v * Sin(u * Tau) * .2f), (_, v) => new(Vector3.One * (.5f + .2f * v), 1));
        var path = new List<Vector3>(); int part = 0; void End() { if (path.Count > 2) fine.Tube(Looks.Rope, path.ToArray(), _ => .0115f, new Vector3(1.25f, 1.12f, .90f) * (.85f + .3f * Dice(part + 5200)), 4, null, part, false, .06f); path.Clear(); part++; }
        const int round = 18; for (int i = 0; i < round * 54; i++) { float a = i * Tau / round, y = .44f + i * .0225f / round, bite = Bite(y, a); if (bite > .0065f + .003f * Dice(i / 5 + 5300)) { if (path.Count > 0) { var p = path[^1]; var o = new Vector3(Sin(a), 0, Cos(a)); path.Add(p + o * .02f + new Vector3(0, -.03f - .05f * Dice(i + 5500), 0)); } End(); continue; } path.Add(new(Struck.X + Sin(a) * .128f, foot - .1f + y, Struck.Y + Cos(a) * .128f)); if (path.Count > 40) { var p = path[^1]; End(); path.Add(p); } } End();
        // A wall without mortar holds the terrace where the slope begins, and three rocks have always lain here.
        for (int row = 0; row < 3; row++) for (int i = 0; i < 26 - row; i++)
        {
            float t = (i + .5f * row + .3f * Dice(i + row * 40 + 5700)) / 26, a = float.Lerp(-2.75f, -1.05f, t); var p = new Vector2(Sin(a) * 5.0f - .2f, Cos(a) * 4.1f + .2f); if (row == 2 && Dice(i + 5790) < .35f) continue; float size = .40f - .04f * row; var low = Low(p.X, p.Y);
            m.Stone(Mossy, new(p.X + .08f * Dice(i + row * 30 + 5800), low - .05f + row * .25f, p.Y - .05f * row), new(size * (1.05f + .5f * Dice(i + row * 30 + 5900)), .30f + .06f * Dice(i + row * 30 + 6000), size), a + PI / 2 + .3f * Dice(i + 6100), .75f, new Vector3(.74f, .76f, .70f) * (.8f + .35f * Dice(i + row * 30 + 6200)), 8);
        }
        foreach (var (rx, rz, s, k) in ((float, float, float, int)[])[(X + 2.5f, -.9f, 1.9f, 1), (X + 3.3f, .5f, 1.1f, 2), (-3.7f, Z + 1.9f, .8f, 3)]) m.Stone(Mossy, new(rx, Low(rx, rz) + .22f * s, rz), new(s * 1.2f, s * .95f, s), k * 1.7f, .62f, new(.78f, .80f, .74f), 34);

        // Water comes through a bamboo from the rock. A second one fills, tips, and strikes the stone.
        float at = Low(Bowl_.X, Bowl_.Y); var bowl = new Vector3(Bowl_.X, at, Bowl_.Y);
        m.Sheet(Mossy, (u, v) => { float a = u * Tau; var (r, y) = v < .45f ? (float.Lerp(.44f, .40f, v / .45f), v / .45f * .42f) : v < .6f ? (float.Lerp(.40f, .26f, (v - .45f) / .15f), .42f + .02f * Sin((v - .45f) / .15f * PI)) : (.26f * (1 - .5f * Smooth(.6f, 1, v)), .42f - .20f * Smooth(.58f, .9f, v)); r *= 1 + .10f * Maker.Wave(Cos(a) * 1.3f, Sin(a) * 1.3f + 4, 1825) + .03f * Maker.Wave(Cos(a) * 4, Sin(a) * 4 + y * 5, 1826); return bowl + new Vector3(Cos(a) * r, y - .06f, Sin(a) * r * .86f); }, 48, 26, Vector3.UnitY, (u, v) => new(u * 2.4f, v * 1.2f), (u, v) => new(new Vector3(.74f, .76f, .70f) * (v > .6f ? .5f : 1), 1), (u, v, n) => { float a = u * Tau; var o = new Vector3(Cos(a), 0, Sin(a)); return v < .45f ? (Vector3.Dot(n, o) < 0 ? -n : n) : n.Y < 0 ? -n : n; });
        m.Sheet(Looks.Water, (u, v) => bowl + new Vector3(Cos(u * Tau) * v * .27f, .325f, Sin(u * Tau) * v * .235f), 30, 2, Vector3.UnitY, (u, v) => new(u, v)); for (int i = 0; i < 5; i++) { float a = 2.1f + i * .8f; var p = Bowl_ + new Vector2(Cos(a), Sin(a)) * (.62f + .18f * Dice(i + 5600)); m.Stone(Mossy, new(p.X, Low(p.X, p.Y) + .04f, p.Y), new(.34f + .2f * Dice(i + 5610), .24f, .30f), i, .6f, new(.75f, .78f, .70f), 14); }
        var spout = bowl + new Vector3(.66f, .98f, -.30f); m.Bamboo(Looks.Bamboo, spout + new Vector3(1.9f, .24f, -.75f), spout, .030f, new(.75f, .72f, .6f), 12); foreach (float k in (float[])[.12f, .72f]) { var p = spout + new Vector3(1.9f, .24f, -.75f) * k; float low = Low(p.X, p.Z); foreach (int s in (int[])[-1, 1]) m.Log(Looks.Bamboo, new(p.X - s * .10f, low - .1f, p.Z + s * .16f), new(p.X + s * .035f, p.Y + .12f, p.Z - s * .06f), .014f, .012f, default, new(.6f, .54f, .42f), .05f, 8); m.Lash(Looks.Rope, p + new Vector3(0, -.01f, 0), Vector3.Normalize(new(1.9f, .24f, -.75f)), .034f, .006f, 4); }
        // Two short posts hold the one that tips.
        foreach (int s in (int[])[-1, 1]) m.Log(Post, new(Hinge.X + .03f, at - .1f, Hinge.Z + s * .075f), new(Hinge.X, Hinge.Y + .09f, Hinge.Z + s * .075f), .022f, .019f, default, null, .06f, 8); m.Log(Post, Hinge + new Vector3(0, 0, -.10f), Hinge + new Vector3(0, 0, .10f), .009f, .009f);
        m.Stone(Mossy, new(Hinge.X + .36f, at + .20f, Hinge.Z), new(.24f, .42f, .24f), 1, .7f, new(.8f, .82f, .76f), 14);
    }
    private static readonly Lazy<float> Basin = new(() => Low(Bowl_.X, Bowl_.Y)); private static Vector3 Hinge => new(Bowl_.X + .46f, Basin.Value + .62f, Bowl_.Y + .02f);
    /// <summary>A joint of bamboo, open toward the bowl and cut slanting. Its axle is Z.</summary>
    private static readonly House Tips = new("hermit-tips", (m, _, _) => { m.Bamboo(Looks.Green, new(-.44f, 0, 0), new(.36f, 0, 0), .036f, new(.9f, .82f, .6f), 14); m.Sheet(Looks.Dark, (u, v) => new(-.4415f, Sin(u * Tau) * v * .029f, Cos(u * Tau) * v * .029f), 18, 1, -Vector3.UnitX, (u, v) => new(u, v)); }, .5f);
    /// <summary>Water that falls from the spout, clear and thin.</summary>
    private static readonly House Falls = new("hermit-falls", (m, _, _) => { var from = new Vector3(Bowl_.X + .66f, Basin.Value + .965f, Bowl_.Y - .30f); m.Tube(Looks.Water, [from, from + new Vector3(-.045f, -.05f, .02f), from + new Vector3(-.075f, -.20f, .035f), from + new Vector3(-.09f, -.62f, .04f)], t => .0065f - .0025f * t, new(2), 7); }, .7f);
    /// <summary>How it leans, from the ticks since it last struck the stone.</summary>
    private static float Leans(float t) { t %= Fills; const float rest = -.34f, down = .52f; if (t < 26) return rest - .07f * Exp(-t / 7) * Abs(Sin(t * .42f)); float full = Fills - 70; if (t < full) return rest + .05f * Pow(t / full, 4); float f = t - full; return f < 22 ? float.Lerp(rest + .05f, down, Pow(f / 22, 2)) : f < 50 ? down : float.Lerp(down, rest, Pow((f - 50) / 20, 2)); }

    // ---------------------------------------------------------------- pictures

    /// <summary>Where somebody stands who looks at one thing here, and what they look at.</summary>
    internal static (Vector3 At, Vector3 To) From(string what)
    {
        var (a, b) = what switch { "door" => (new Vector2(.5f, 8.5f), new Vector2(.2f, 0)), "pegs" => (new(.1f, .75f), new(1.1f, -Z)), "rope" => (new(.1f, .4f), new(Leash.X, Leash.Z)), "fire" => (new(-.1f, 1.2f), new(Fire.X, Fire.Z)), "tidy" => (new(.3f, 1.0f), new(Second.X + .15f, Second.Z)), "years" => (new(Pole.X + .15f, 1.05f), new(Pole.X, Pole.Z)), _ => (new Vector2(Pole.X + .1f, .75f), new Vector2(Pole.X, Pole.Z)) }; return (Home.On(a.X, what == "door" ? 0 : F + 1.1f, a.Y), Home.On(b.X, 0, b.Y));
    }

    private static readonly House[] Parts = [Home.House, .. Panes, New, Half, Sixtieth, Begun, Curls, Combed, Touched, Full, Empty, Yours, YoursDrunk, Tips, Falls]; private static Task? _coming;
    /// <summary>Whether all of it is made. It is made beside the game while one is still on the road.</summary>
    public static bool Stands(Canvas canvas)
    {
        if (Vector3.Distance(canvas.Eye, Home.On(0, 1, 0)) > 260) return false; if (OperatingSystem.IsBrowser()) { foreach (var part in Parts) if (part.Ahead()) return false; return true; }
        _coming ??= Backstage.Run(() => { foreach (var part in Parts) while (part.Ahead()) { } }); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); if (Show.Stage != null) _coming.Wait(); return _coming.IsCompleted;
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Stands(canvas)) return; var here = Home.Place; float far = Vector3.Distance(canvas.Eye, here.Translation);
        bool night = w.Hour is > 19 or < 4.6f; float lit = night ? w.Fact("hermit.out") == "" ? 1 : Math.Clamp(1 - (w.Tick - 1 + canvas.Turns - _out) / 26, 0, 1) : 0; if (Own.Burns(w)) lit = night || w.Hour is > 17.2f or < 6.2f ? 1 : 0; for (int k = 0; k < 2; k++) if (lit > 0 && Own.Papered(w, k)) Panes[k].Draw(canvas, here, RenderPass.Color, light: Homestead.Glow(canvas) * 1.25f * lit * (1 + .05f * Sin(canvas.Time * 7.1f) * Sin(canvas.Time * 2.3f)));
        // The lamp stands by the hearth, and its light falls out through the door as far as the first stones.
        if (lit > 0 && far < 110 && !Own.Burns(w)) canvas.Lights.Add(LocalLight.Point(Home.On(1.3f, F + .75f, .7f), new Vector3(1, .58f, .26f) * (.55f * lit), 9));
        float day = Easing.Smooth((6.6f - Abs(w.Hour - 12)) / 1.6f);
        // The lights that rise over the roof lie warm on the thatch and on the yard, and each brightens it a little while it leaves.
        if (day < 1 && far < 110 && Mountain.Sign.Share(w) * (1 - day) is > .02f and var sign) { canvas.Lights.Add(LocalLight.Point(Mountain.Sign.Foot + new Vector3(0, 2.2f, 0), new Vector3(1, .55f, .22f) * (7f * sign * (1 + .15f * Sin(canvas.Time * .42f))), 28)); canvas.Lights.Add(LocalLight.Point(Home.On(.6f, F + 1.0f, Z + 1.7f), new Vector3(1, .58f, .26f) * (1.6f * sign), 13)); }
        // By night the moon stands behind the bars and draws the desk and the edges of the posts out of the dark.
        if (day < 1 && lit < 1 && far < 24) { float moon = (1 - day) * (1 - lit); canvas.Lights.Add(LocalLight.Point(Home.On(-X + .45f, F + 1.35f, -.55f), new Vector3(.50f, .74f, 1.15f) * (.085f * moon), 4.5f)); canvas.Lights.Add(LocalLight.Point(Home.On(.5f, F + .9f, Z - .25f), new Vector3(.46f, .66f, 1.1f) * (.13f * moon), 5)); }
        if (far > 45) return; float t = w.Tick - 1 + canvas.Turns; Falls.Draw(canvas, here, RenderPass.Color); Tips.Draw(canvas, Matrix4x4.CreateRotationZ(-Leans(t)) * Matrix4x4.CreateTranslation(Hinge) * here, moves: true);
        if (far > 14) return; if (far < 7) (w.Fact("hermit.ash") == "" ? Combed : Touched).Draw(canvas, here, RenderPass.Color); (w.Fact("hermit.tea") == "" ? Full : Empty).Draw(canvas, here);
        if (w.Fact("hermit.stroke") != "") { (t - _cut < 22 ? Half : New).Draw(canvas, here, RenderPass.Color); if (w.Fact("hermit.tidy") == "" || Tale.Eve.Cut(w)) Curls.Draw(canvas, here); if (Tale.Eve.Whole(w)) (Tale.Eve.Since(w) < 22 ? Begun : Sixtieth).Draw(canvas, here, RenderPass.Color); }
        if (w.Fact("hermit.tidy") != "") { bool warm = w.Fact("hermit.second") == ""; (warm ? Yours : YoursDrunk).Draw(canvas, here); if (warm && far < 9) { _steam ??= new(EffectLibrary.Smoke(.022f, .5f).Layers[0].Effect, 77, Home.On(Second.X, F + .07f, Second.Z), 0); _steam.Advance(canvas.Time); _steam.Draw(canvas.Scene); } }
    }
    private static ParticleEmitter? _steam;
}
