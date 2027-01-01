using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The bamboo that listens. The road goes through a grove so high and close that it is dusk there at noon, and nobody says a word in it: travellers put a pebble under the tongue. Beside the
/// road stands a stem that was cut as high as an ear. It repeats the last thing that was said here, years later. It has the voice of your teacher, and later it has yours.
/// </summary>
internal static class Hushed
{
    private static readonly Vector3 Middle = Isle.Of("bamboo").At; private const float Long = 30, Deep = 17;
    /// <summary>Where one listens, on the north side of the road, and where the small way to it begins.</summary>
    private static readonly Lazy<Vector3> Ear = new(() => { var road = Nearest(Middle); return Ground.On(road + new Vector3(-1.5f, 0, -8.2f)); });
    private static readonly Lazy<Vector3> Turnoff = new(() => Nearest(Ear.Value + new Vector3(3.2f, 0, 0)));
    private static Vector3 Nearest(Vector3 p) { var best = p; float far = 1e9f; foreach (var bed in Isle.Beds) for (int i = 0; i + 1 < bed.Count; i++) { if (Far(bed[i], p) > 40) continue; for (int k = 0; k < 10; k++) { var q = Mix(bed[i], bed[i + 1], k / 10f); if (Far(q, p) < far) (best, far) = (q, Far(q, p)); } } return best; }
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 1161 + row);
    private static float Edge(Vector3 p) { float x = (p.X - Middle.X) / Long, z = (p.Z - Middle.Z) / Deep; return MathF.Sqrt(x * x + z * z); }

    /// <summary>Every stem: where it stands, how thick and high it is, and where it leans. The ones beside the road lean over it.</summary>
    internal static readonly Lazy<(Vector3 Foot, float Scale, float Stretch, float Turn, int Kind)[]> Stems = new(() =>
    {
        var all = new List<(Vector3, float, float, float, int)>(); const float gap = 1.16f; int n = 0;
        for (int j = -17; j <= 17; j++) for (int i = -30; i <= 30; i++)
        {
            n++; var p = Middle + new Vector3((i + .85f * (Dice(n) - .5f)) * gap, 0, (j + .85f * (Dice(n, 1) - .5f)) * gap); float edge = Edge(p); if (edge > .96f + .1f * Dice(n, 2) || Dice(n, 3) > 1.15f - .35f * edge) continue;
            float road = Isle.RoadOff(p.X, p.Z); if (road < 2.5f || Far(p, Ear.Value) < 2.5f || Ground.SegmentFar(p, Turnoff.Value, Ear.Value) < 1.05f || Blade.Still.Clear(p) || NightLights.Clear(p)) continue;
            // Away from the light of the road is where it is dark, so everything leans to it.
            var to = Flat(Nearest(p) - p); float turn = MathF.Atan2(-to.Z, to.X) / MathF.Tau + .16f * (Dice(n, 4) - .5f) + (road > 9 ? .5f * (Dice(n, 5) - .5f) : 0); all.Add((Ground.On(p), .78f + .42f * Dice(n, 6), .92f + .22f * Dice(n, 7) - .18f * edge * edge, turn - MathF.Floor(turn), n % 2));
        }
        // The young ones stand outside, where there is light, and their leaves close the grove down to the ground.
        for (int i = 0; i < 260; i++)
        {
            float a = i * 2.39996f, e = .84f + .24f * Dice(i, 14); var p = Middle + new Vector3(MathF.Cos(a) * Long * e, 0, MathF.Sin(a) * Deep * e); if (Isle.RoadOff(p.X, p.Z) < 3.2f) continue; float s = .20f + .36f * Dice(i, 15) * Dice(i, 16); all.Add((Ground.On(p), s, 1.05f, Dice(i, 17), i % 2));
        }
        return [.. all];
    });
    public static PlacedPlant[] Grown(int kind) => [.. Stems.Value.Where(s => s.Kind == kind).Select((s, i) => new PlacedPlant(s.Foot.X, s.Foot.Z) { Height = s.Foot.Y - .05f, Scale = s.Scale, Stretch = s.Stretch, Turn = s.Turn, Tint = Vector3.Lerp(new(.075f, .125f, .030f), new(.20f, .185f, .060f), MathF.Pow(Dice(i * 2 + kind, 8), 2.2f)) * (.8f + .35f * Dice(i * 2 + kind, 9)) })];

    public static bool Open(Vector3 p) => MathF.Abs(p.X - Middle.X) < Long + 6 && MathF.Abs(p.Z - Middle.Z) < Deep + 6 && Edge(p) < 1.18f;
    /// <summary>Under bamboo nothing grows. There is only what it has let fall.</summary>
    public static bool Tended(Vector3 p) => MathF.Abs(p.X - Middle.X) < Long + 2 && MathF.Abs(p.Z - Middle.Z) < Deep + 2 && Edge(p) < 1.0f;
    public static bool In(Vector3 p) => MathF.Abs(p.X - Middle.X) < Long && Edge(p) < .95f;

    // ---------------------------------------------------------------- what happens

    private static bool By(ProjectGame w, Vector3 at, float far) => Far(w.Hunter.Feet, at) < far;
    private static readonly Lazy<Vector3[]> Boards = new(() => [.. ((int[])[-1, 1]).Select(s => { var q = Nearest(Middle + new Vector3(s * (Long + 2.2f), 0, 0)); return Ground.On(q + new Vector3(0, 0, -2.5f)); })]);
    private static readonly Vector3 Low = new(1.35f, 0, -.75f);
    /// <summary>It keeps what you said until you have gone far away.</summary>
    public static void Tick(ProjectGame w)
    {
        if (w.Tick % 60 == 0 && w.Fact("hush.said") is "here" or "where" && w.Fact("hush.kept") == "" && !By(w, Middle, 110)) w.Facts["hush.kept"] = "1";
        if (int.TryParse(w.Fact("hush.bows"), out int left)) { if (left <= 1) w.Facts.Remove("hush.bows"); else w.Facts["hush.bows"] = (left - 1).ToString(); if (left is 200 or 120 or 60) w.Cue("leaves", Ear.Value + new Vector3(left == 120 ? 4 : -3, 5, left == 60 ? 3 : -2), .8f); }
    }

    /// <summary>What comes out of the bamboo comes out of the stem at which one listens.</summary>
    internal static Vector3? Voice(ProjectGame w, string text) => text.Contains("It is your voice") || text.Contains("your teacher's voice") ? Ear.Value + new Vector3(0, 1.36f, 0) : text.Contains("as small as this stem") ? Ear.Value + Low + new Vector3(0, .52f, 0) : null;
    /// <summary>What to do here now, in one plain line, and where. See Steps.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return null; bool kept = w.Fact("hush.kept") != "", heard = w.Fact("hush.heard") != ""; var ear = Ear.Value + new Vector3(0, 1.36f, 0); if (kept) return w.Fact("hush.thanks") == "" ? ("[look] Put your ear to the cut stem again", ear) : null; if (w.Fact("hush.said") != "") return null;
        if (!heard && w.Fact("hush.pebble") == "") return ("[look] Take a pebble from the bowl at the edge of the grove", Boards.Value.MinBy(b => Far(b, w.Hunter.Feet)) + new Vector3(0, .62f, .16f)); return (heard ? "[look] Answer the voice in the bamboo" : "[look] Put your ear to the cut stem in the grove", ear);
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!By(w, Middle, 44)) yield break; string said = w.Fact("hush.said"); bool kept = w.Fact("hush.kept") != "", heard = w.Fact("hush.heard") != "";
        for (int i = 0; i < 2; i++) if (w.Fact("hush.pebble") == "" && Boards.Value[i] + new Vector3(0, .62f, .16f) is var bowl && By(w, bowl, 3.4f)) yield return new("hush.pebble", bowl, "Take a pebble", g => { g.Facts["hush.pebble"] = "1"; g.Cue("rub", bowl, .5f); g.Tell("One puts it under the tongue and leaves it in the other bowl. It is smooth from many mouths.", 330); }) { Reach = 2.7f };
        var ear = Ear.Value + new Vector3(0, 1.36f, 0); if (!By(w, ear, 4)) yield break;
        if (!heard || kept) yield return new("hush.listen", ear, "Put an ear to the cut stem", g =>
        {
            g.Facts["hush.heard"] = kept ? "2" : "1"; g.Cue("leaves", ear, .5f);
            if (!kept) g.Speak("“Go on ahead. I am only resting.” It is your teacher's voice, and it is young. Nobody ever told you who went on ahead.", 460);
            else { bool first = g.Fact("hush.thanks") == ""; g.Facts["hush.thanks"] = "1"; if (first) g.Charms++; g.Speak((said == "where", first) switch { (true, true) => "“Where are you?” It is your voice, and it is old. Something slides down inside the stem: a charm, brown with age. You have not folded it yet.", (true, _) => "“Where are you?” It is your voice, and it is old.", (_, true) => "“I am still here.” It is your voice, and it is old. Something slides down inside the stem: a charm, brown with age. You have not folded it yet.", _ => "“I am still here.” It is your voice, and it is old." }, 500); }
        }) { Reach = 2.7f };
        if (heard && !kept && said == "")
        {
            var to = Unit(Flat(ear - w.Hunter.Feet)); Vector3 Beside(float by) => new(-to.Z * by, 0, to.X * by); void Bow(ProjectGame g, string what) { g.Facts["hush.said"] = what; g.Facts["hush.bows"] = "240"; g.Tell("It is the first word that anybody has said here in a long time. There is no wind, and the whole grove bows.", 400); }
            yield return new("hush.say.here", ear + Beside(-.40f), "“I am still here.”", g => Bow(g, "here")) { Reach = 2.7f }; yield return new("hush.say.where", ear + Beside(.40f), "“Where are you?”", g => Bow(g, "where")) { Reach = 2.7f };
        }
        var plug = Ear.Value + Low + new Vector3(0, .52f, 0); if (w.Fact("hush.plug") == "" && By(w, plug, 3)) yield return new("hush.plug", plug, "Pull the stopper", g => { g.Facts["hush.plug"] = "1"; g.Cue("knock", plug, .3f); g.Speak("“Quiet. Now it is listening,” somebody whispers, as small as this stem is low. The stopper is still wet.", 420); }) { Reach = 2.4f };
    }

    public static void Solids(Plan plan)
    {
        foreach (var s in Stems.Value) plan.Post(s.Foot, .052f * s.Scale + .01f, 9); plan.Post(Ear.Value, .13f, 1.4f); plan.Post(Ground.On(Ear.Value + Low), .06f, .5f); foreach (var b in Boards.Value) plan.Post(b, .20f, 1.6f);
    }

    // ---------------------------------------------------------------- shapes

    /// <summary>
    /// One stem of fourteen metres with its leaves, that bends toward +X. The stem is pale below every knot and dark above it, and the leaves hang in fans from two branches at each knot.
    /// All steps have the same branches, and what a step has less in leaves it has in their size, so that the grove stays as dense. Step 3 is for the other side of the valley, and 4 only throws the shadow: long and thin, so that the light on the ground keeps its stripes.
    /// </summary>
    public static Shape Stem(int kind, int level)
    {
        var shape = new Shape(); const float tall = 14; const int Knots = 28, Low = 14; float hook = kind == 0 ? 2.9f : 2.2f;
        // The knots stand close together at the foot and at the top.
        float Up(float t) => tall * (t * (1.12f - .12f * t)); Vector3 At(float t) { float q = MathF.Max(0, t - .15f) / .85f; return new(hook * MathF.Pow(q, 2.5f), Up(t) - .9f * MathF.Pow(q, 6), .10f * MathF.Sin(t * 5 + kind)); } float Wide(float t) => .052f * MathF.Pow(1 - t, .62f) + .004f;
        void Pipe(int sides, (float T, float Wide, float Tone)[] rows) => shape.Grid(sides, rows.Length - 1, true, (i, j) => { var (t, wide, tone) = rows[j]; float a = i * MathF.Tau / sides, r = Wide(t) * wide; float foot = .55f + .45f * MathF.Min(1, t * 9); return (At(t) + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r), new(new Vector3(1, 1, .95f) * tone * foot, 1), Undergrowth.Spot); });
        // A knot is a dark ring between the upper edge of the piece below, pale with bloom, and the foot of the next one. The higher ones, and those some metres away, have only the two edges.
        if (level < 2)
        {
            Pipe(level == 0 ? 8 : 4, [(0, 1, .8f), .. Enumerable.Range(1, Low).SelectMany(n => { float t = n / (float)Knots; return ((float, float, float)[])(level == 0 && n < 11 ? [(t - .0016f, 1.01f, 1.22f), (t, 1.10f, .42f), (t + .0016f, .97f, .90f)] : [(t - .0008f, 1.07f, 1.28f), (t + .0010f, .97f, .58f)]); })]);
            int bits = level == 0 ? 6 : 4; Pipe(level == 0 ? 5 : 3, [.. Enumerable.Range(0, bits + 1).Select(n => (.5f + .5f * n / bits, 1f, .95f))]);
        }
        else { int bits = level == 2 ? 4 : 2; Pipe(3, [.. Enumerable.Range(0, bits + 1).Select(n => (n / (float)bits, 1.25f, .95f))]); }

        var (fans, leaves, size, broad) = level switch { 0 => (2, 6, .34f, .021f), 1 => (1, 5, .54f, .034f), 2 => (1, 3, 1.00f, .066f), 3 => (1, 2, 1.80f, .135f), _ => (1, 2, 1.70f, .09f) };
        for (int n = 10; n < Knots; n++) for (int b = 0; b < 2; b++)
        {
            var dice = new Dice(701 + 13 * (uint)kind + 97 * (uint)(n * 2 + b)); float t = (n + .02f) / Knots, a = n * MathF.PI + b * .9f + dice.Around() * .5f, l = (1.75f - 1.15f * (t - .36f) / .64f) * dice.Between(.75f, 1.15f); if (n < 13) l *= .55f; if (level > 2 && (n + b) % 3 != 0) continue;
            var foot = At(t); var way = Vector3.Normalize(new(MathF.Cos(a), .62f, MathF.Sin(a))); Vector3 P(float s) => foot + way * l * s + new Vector3(0, -.42f * l * s * s, 0);
            if (level < 2) { uint one = shape.Point(foot, Vector3.UnitY, new(.8f, .8f, .65f, 1), Undergrowth.Spot), two = shape.Point(foot - new Vector3(0, level == 0 ? .018f : .03f, 0), Vector3.UnitY, new(.7f, .7f, .55f, 1), Undergrowth.Spot), end = shape.Point(P(.9f), Vector3.UnitY, new(.9f, .9f, .7f, 1), Undergrowth.Spot); shape.Face(one, two, end); }
            for (int h = 0; h < fans; h++)
            {
                var from = P(fans == 1 ? .55f : h == 0 ? .42f : .92f); float turn = a + (h == 0 && fans > 1 ? (b == 0 ? .9f : -.9f) : 0);
                for (int k = 0; k < leaves; k++) Leaf(shape, from, turn + (k - (leaves - 1) * .5f) * (2.1f / leaves) + dice.Around() * .35f, dice.Between(-1.5f, -.15f), size * dice.Between(.78f, 1.22f), broad, dice.Between(.8f, 1.35f) * (.7f + .5f * t), level < 2);
            }
        }
        return shape;
    }

    /// <summary>One leaf of bamboo: a long point that is widest near its stalk. A <paramref name="whole"/> one bends there, a far one has only the point.</summary>
    private static void Leaf(Shape shape, Vector3 from, float turn, float down, float l, float wide, float tone, bool whole)
    {
        var way = Vector3.Normalize(new(MathF.Cos(turn), down, MathF.Sin(turn))); var side = new Vector3(-MathF.Sin(turn), 0, MathF.Cos(turn)) * wide; var light = Vector3.Normalize(new(MathF.Cos(turn) * .5f, 1, MathF.Sin(turn) * .5f)); var color = new Vector3(1.05f, 1.45f, .85f) * tone;
        uint Put(Vector3 at, float open) => shape.Point(at, light, new(color * open, 1), Undergrowth.Spot); var mid = from + way * l * (whole ? .36f : .06f); uint a = Put(mid - side, .92f), b = Put(mid + side, .92f), tip = Put(from + way * l - new Vector3(0, .16f * l, 0), 1.12f);
        shape.Face(a, b, tip); if (whole) shape.Face(Put(from, .74f), b, a);
    }

    private static readonly Look Culm = new("bamboo", new Wear(.45f, .2f, .22f) { Uneven = 1, Tint = new(.50f, .60f, .30f, .6f) }), Raw = new("bamboo", new Wear(.05f, 0) { Uneven = .5f, Tint = new(1.0f, .92f, .66f, .8f) }), Fresh = new("bamboo", new Wear(.1f, .1f) { Uneven = .5f, Tint = new(.34f, .52f, .16f, .4f) }), Post = new("cedar", new Wear(.6f, .5f, .25f) { Uneven = 1, Tint = new(.62f, .60f, .56f, .9f) });
    /// <summary>A cut stem: the wall, the rim that ears have polished, and the dark inside. It is cut at a slant, toward whoever listens.</summary>
    private static void Cut(Maker m, Look skin, float r, float high, float slant)
    {
        int sides = m.Coarse ? 12 : 36; float Rim(float a) => high + slant * MathF.Sin(a); m.Sheet(skin, (u, v) => { float a = u * MathF.Tau, y = v * Rim(a), node = MathF.Exp(-MathF.Pow((y % .46f - .23f) / .012f, 2)); return new(MathF.Cos(a) * (r + .005f * node), y - .1f * (1 - v), MathF.Sin(a) * (r + .005f * node)); }, sides, m.Coarse ? 6 : 60, Vector3.UnitY, (u, v) => new(v * high, u * .125f), (u, v) => new(Vector3.One * (.7f + .3f * MathF.Min(1, v * 4)) * (MathF.Abs(v * high % .46f - .23f) < .008f ? 1.6f : 1), 1), (u, _, _) => { float a = u * MathF.Tau; return new(MathF.Cos(a), 0, MathF.Sin(a)); });
        m.Sheet(Raw, (u, v) => { float a = u * MathF.Tau, q = r - .018f * v; return new(MathF.Cos(a) * q, Rim(a) + .003f * MathF.Sin(v * MathF.PI), MathF.Sin(a) * q); }, sides, 3, Vector3.UnitY, (u, v) => new(u * .5f, v * .013f)); m.Sheet(Looks.Dark, (u, v) => { float a = u * MathF.Tau, q = r - .013f; return new(MathF.Cos(a) * q, Rim(a) - .40f * v, MathF.Sin(a) * q); }, sides, 2, Vector3.UnitY, (u, v) => new(u, v), null, (u, _, _) => { float a = u * MathF.Tau; return new(-MathF.Cos(a), 0, -MathF.Sin(a)); }); m.Sheet(Looks.Dark, (u, v) => { float a = u * MathF.Tau, q = (r - .013f) * v; return new(MathF.Cos(a) * q, high - .38f, MathF.Sin(a) * q); }, sides, 1, Vector3.UnitY, (u, v) => new(u, v));
    }
    private static readonly House Listens = new("hush-ear", (m, fine, _) =>
    {
        Cut(m, Culm, .125f, 1.34f, -.13f);
        // A rope of straw with papers keeps everybody one step away, except from the front.
        (float X, float Z)[] posts = [(-1.35f, 1.05f), (-1.55f, -.95f), (.15f, -1.75f), (1.95f, -1.35f)]; foreach (var (x, z) in posts) m.Log(Culm, new(x, -.3f, z), new(x, .92f, z), .022f, .020f, default, null, 0, 8);
        for (int i = 0; i + 1 < posts.Length; i++) { Vector3 a = new(posts[i].X, .84f, posts[i].Z), b = new(posts[i + 1].X, .84f, posts[i + 1].Z); var line = Enumerable.Range(0, 13).Select(k => { float t = k / 12f; return Vector3.Lerp(a, b, t) - new Vector3(0, .16f * MathF.Sin(t * MathF.PI), 0); }).ToArray(); m.Tube(Looks.Straw, line, _ => .016f, null, m.Coarse ? 4 : 8); for (int k = 1; k < 4; k++) { var p = line[k * 3]; int n = i * 3 + k; fine.At = Matrix4x4.CreateRotationY(MathF.Atan2(b.X - a.X, b.Z - a.Z) + 1.57f + .3f * (Dice(n, 20) - .5f)) * Matrix4x4.CreateTranslation(p); Things.Strip(fine, .15f); } fine.At = Matrix4x4.Identity; }
        // Where many have stood the earth is bare, and there are bowls for what they brought.
        fine.Slab(Looks.Field, new(0, .015f, .62f), new(.62f, .10f, .42f), .2f, null, 5, null, 22); Things.Put(fine, new(.34f, .0f, .22f), 0, q => Things.Bowl(q, Looks.Jar, .06f, .045f)); Things.Put(fine, new(-.30f, .0f, .16f), 0, q => Things.Bowl(q, Looks.Celadon, .045f, .04f));
        for (int i = 0; i < 9; i++) { float a = i * 2.4f, d = .035f * MathF.Sqrt(i); fine.Stone(Looks.Pebble, new(.34f + MathF.Cos(a) * d * .5f, .035f + .004f * i, .22f + MathF.Sin(a) * d * .5f), new(.026f, .015f, .020f), i, 0, null, 8); }
    }, 2.6f) { Plain = 18, Casts = 0b0011 };
    /// <summary>The small one that nobody mentions, with a stopper of wood.</summary>
    private static readonly House Small = new("hush-low", (m, _, _) => Cut(m, Fresh, .042f, .50f, .012f), .5f), Stopper = new("hush-stopper", (m, _, _) => m.Turned(Looks.Hinoki, default, [new(0, 0), new(.026f, 0), new(.032f, .055f), new(.040f, .058f), new(.038f, .078f), new(0, .082f)], new(.75f, .68f, .6f), 16), .2f);
    private static readonly House Board = new("hush-board", (m, fine, _) =>
    {
        m.Log(Post, new(0, -.4f, 0), new(0, 1.72f, 0), .055f, .048f, default, new(1.1f, 1.05f, 1), .05f, m.Coarse ? 6 : 12); m.Timber(Post, new(0, .98f, .062f), new(0, 1.60f, .062f), .34f, .032f, Vector3.UnitX, new(1.75f, 1.70f, 1.6f), .004f); foreach (int s in (int[])[-1, 1]) m.Timber(Post, new(0, 1.70f, .05f), new(s * .27f, 1.60f, .05f), .15f, .022f, Vector3.UnitY, new(1.1f, 1.05f, 1), .003f); Brushed.Write(m, "止口", new(-.10f, 1.52f, .080f), new(.20f, 0, 0), new(0, -.20f, 0), .13f);
        m.Timber(Post, new(-.17f, .55f, .14f), new(.17f, .55f, .14f), .24f, .03f, Vector3.UnitZ, new(1.3f, 1.25f, 1.2f), .004f); Things.Put(fine, new(0, .567f, .14f), 0, q => Things.Bowl(q, Looks.Jar, .10f, .07f)); for (int i = 0; i < 26; i++) { float a = i * 2.4f, d = .013f * MathF.Sqrt(i); fine.Stone(Looks.Pebble, new(MathF.Cos(a) * d, .625f + .005f * (i % 4) - d * .25f, .14f + MathF.Sin(a) * d), new Vector3(.030f, .018f, .024f) * (.8f + .4f * Dice(i, 21)), i, 0, Vector3.One * (.7f + .7f * Dice(i, 22)), 8); }
    }, 1.2f) { Casts = 0b0011 };

    // ---------------------------------------------------------------- the picture

    public static void Draw(ProjectGame w, Canvas canvas, Action<Vector3, float, float, float, int> burn)
    {
        if (Far(canvas.Eye, Middle) > 120) return; if (Listens.Beside() | Board.Beside() | Small.Beside() | Stopper.Beside()) { if (Show.Stage == null) return; while (Listens.Ahead() | Board.Ahead() | Small.Ahead() | Stopper.Ahead()) { } }
        Matrix4x4 Set(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); Listens.Draw(canvas, Set(Ear.Value)); var low = Ground.On(Ear.Value + Low); Small.Draw(canvas, Set(low)); if (Far(canvas.Eye, low) < 30) Stopper.Draw(canvas, w.Fact("hush.plug") == "" ? Set(low + new Vector3(0, .47f, 0)) : Matrix4x4.CreateRotationX(1.5f) * Set(low + new Vector3(.12f, .03f, .06f), .7f));
        for (int i = 0; i < 2; i++) Board.Draw(canvas, Set(Boards.Value[i]), copy: i);
    }
}
