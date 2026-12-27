using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The thousand steps: a hill of flooded fields, one above the other. All of them are planted but one, and an old farmer plants that one every morning. He counts the mornings in the
/// walls of his shed, and there are 14 600. Behind the first post, lower than all of them, he has cut that he is finished. Whoever tells him so finds rice here later, and whoever sends him home finds weeds.
/// </summary>
internal static class Terraces
{
    /// <summary>The middle of the hill, how far it reaches, and how much higher each field is than the one below.</summary>
    private static readonly Vector3 Hill = new(-1303, 0, 512); private const float Reach = 74, Rise = 1.25f; private const int Most = 16;
    private static readonly Lazy<float> Base = new(() => Isle.Before(Isle.Of("terraces").At.X, Isle.Of("terraces").At.Z));

    // ---------------------------------------------------------------- the land

    /// <summary>The number of the field at a point, with what is missing to the next one. Below 1 it is the plain. Where the road passes the hill bends inwards, so that one sees all of it.</summary>
    private static float Up(float x, float z)
    {
        var p = new Vector3(x, 0, z); float far = Far(p, Hill); if (far > Reach + 14) return 0; float t = Math.Clamp(1 - far / Reach, 0, 1), wide = Math.Clamp((Reach - far) / 12, 0, 1);
        float bend = Far(p, new(-1301, 0, 571)) / 27; bend = MathF.Max(0, 1 - bend * bend);
        float wild = 3.6f * (SeededNoise.Value(new Vector2(x / 33, z / 33), 171) - .5f) + 1.1f * (SeededNoise.Value(new Vector2(x / 14, z / 14), 172) - .5f);
        return MathF.Min(Most + .5f, (Most + 1.4f) * t * (1.12f - .12f * t) + (wild - 3.0f * bend * bend) * wide);
    }
    private static Vector3 Steep(float x, float z) => new(Up(x + .5f, z) - Up(x - .5f, z), 0, Up(x, z + .5f) - Up(x, z - .5f));
    private static float Level(int k) => Base.Value + k * Rise;
    private static bool Near(float x, float z, float more) => MathF.Abs(x - Hill.X) < Reach + more && MathF.Abs(z - Hill.Z) < Reach + more;

    /// <summary>The land with the steps in it. The ground has a point for each metre, so each step begins a little behind its wall, and the wall hides the slope.</summary>
    public static float Raise(float x, float z, float high)
    {
        if (!Near(x, z, 26)) return high; float far = Far(new(x, 0, z), Hill); if (far > Reach + 24) return high;
        float flat = Mix(Base.Value, high, Easing.Smooth((far - Reach - 2) / 22)); if (z > 586) flat = Mix(flat, high, Easing.Smooth((z - 586) / 6)); if (far > Reach + 2) return flat;
        // Below the stones of the way the land climbs evenly, because one cannot walk where it is steep, stones or not.
        float at = Up(x, z); if (at > 1 && MathF.Abs(Aside(x, z)) < .9f) return Base.Value + (at - 1) * Rise - .35f;
        float up = at - 1.35f * Length(Steep(x, z)); return up < 1 ? flat : Level((int)up);
    }
    /// <summary>Whether rice stands at a point: in a field, away from its walls.</summary>
    public static bool Planted(float x, float z)
    {
        if (!Near(x, z, 2)) return false; float up = Up(x, z); if (up < 1 || MathF.Abs(Aside(x, z)) < 1.3f) return false; float steep = Length(Steep(x, z)), rest = up - MathF.Floor(up); return rest > 1.35f * steep && 1 - rest > .55f * steep && !(up > Most - .2f && Far(new(x, 0, z), Seat) < 2.6f);
    }
    /// <summary>The rice in his own field. He has got as far as he always gets at this hour.</summary>
    public static PlacedPlant[] Sown(int kind)
    {
        var all = new List<PlacedPlant>(); for (int i = 0; i < 12; i++) for (int j = 0; j < 5; j++) { if (kind == 0 && i * 5 + j > 27) continue; all.Add(new(Own.X - Ox + 1.0f + i * 1.2f, Own.Z - Oz + 1.1f + j * 1.2f) { Turn = (i * 3 + j) % 2 * .5f, Stretch = .9f + .2f * Dice(i * 7 + j, 30) }); } return [.. all];
    }
    public static PlacedPlant[] Tufts(int kind)
    {
        var all = new List<PlacedPlant>(); int n = 0; foreach (var (k, line, round) in Walls.Value) { float side = Side(line, round); for (int i = 0; i < line.Length; i++) for (int m = 0; m < 4; m++) { n++; if (Dice(n, 31) < .15f || MathF.Abs(Aside(line[i].X, line[i].Y)) < 1.1f) continue; var q = In(line, i, round) * side; float in_ = -.02f + .42f * Dice(n, 32), along = m * .26f + .2f * Dice(n, 33); all.Add(new(line[i].X + q.X * in_ + q.Y * along, line[i].Y + q.Y * in_ - q.X * along) { Height = Level(k) + .13f, Turn = Dice(n, 34), Scale = (kind == 2 ? 1.3f : .62f) + .6f * Dice(n, 35) }); } }
        for (int i = 0; i < 150; i++) { bool wide = i < 100; float s = i % 2 * 2 - 1, t = Dice(i, 36) * 2 - 1, o = .5f * (Dice(i, 37) - .5f); var p = Own + (wide ? new Vector3(t * Ox, 0, s * Oz + o) : new Vector3(s * Ox + o, 0, t * Oz)); all.Add(new(p.X, p.Z) { Height = Ground.Height(p.X, p.Z) + .08f, Turn = Dice(i, 38), Scale = (kind == 2 ? 1.1f : .5f) + .5f * Dice(i, 39) }); }
        return [.. all];
    }
    /// <summary>His field, on the plain beside the road: its middle, half its sides, and whether rice is in it. He has set two rows and a half.</summary>
    private static readonly Vector3 Own = new(-1289.5f, 0, 588.2f); private const float Ox = 7.6f, Oz = 3.5f;
    private static readonly Vector3 Shed = new(-1312.5f, 0, 589.3f), Seat = new(-1303.5f, 0, 516);

    // The way up, straight from the road to the highest field.
    private static readonly Vector3 From = new(-1301, 0, 596.6f), To = new(-1303, 0, 517.5f);
    private static readonly Vector3 On = Unit(Flat(To - From));
    private static float Aside(float x, float z) { var d = new Vector3(x, 0, z) - From; float s = Dot(d, On); return s < 0 || s > Far(From, To) ? 99 : Dot(d, Right(On)); }
    /// <summary>Where the way meets each wall.</summary>
    private static readonly Lazy<(float S, int K)[]> Flights = new(() =>
    {
        var all = new List<(float, int)>(); float long_ = Far(From, To); int now = 0; for (float s = 0; s < long_; s += .1f) { var p = From + Scale(On, s); int k = (int)Up(p.X, p.Z); if (k > now) { all.Add((s, now + 1)); now++; } } return [.. all];
    });

    public static bool Open(Vector3 p) => Near(p.X, p.Z, 9) && Far(p, Hill) < Reach + 8 || Far(p, Shed) < 6 || p.X is > -1345 and < -1255 && p.Z is > 560 and < 604;
    public static bool Tended(Vector3 p) => Near(p.X, p.Z, 0) && Up(p.X, p.Z) > .8f || MathF.Abs(p.X - Own.X) < Ox + .5f && MathF.Abs(p.Z - Own.Z) < Oz + .5f || Far(p, Shed) < 3.6f || MathF.Abs(Aside(p.X, p.Z)) < 1.1f;

    // ---------------------------------------------------------------- the walls

    /// <summary>The line of every wall, a point for each metre or so. The higher side is on the left of the way it runs.</summary>
    private static readonly Lazy<(int K, Vector2[] Line, bool Round)[]> Walls = new(() =>
    {
        const float cell = 1.5f; int n = (int)(2 * (Reach + 3) / cell); float x0 = Hill.X - n * cell / 2, z0 = Hill.Z - n * cell / 2; var up = new float[n + 1, n + 1]; for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++) up[i, j] = Up(x0 + i * cell, z0 + j * cell);
        var all = new List<(int, Vector2[], bool)>();
        for (int k = 1; k <= Most; k++)
        {
            var next = new Dictionary<(int, int, int), ((int, int, int) To, Vector2 At)>(); var ends = new HashSet<(int, int, int)>();
            // Every triangle that the line crosses gives a piece from one of its edges to another.
            void Cut((int I, int J) a, (int I, int J) b, (int I, int J) c)
            {
                (int I, int J)[] q = [a, b, c]; int high = 0; for (int m = 0; m < 3; m++) if (up[q[m].I, q[m].J] >= k) high |= 1 << m; if (high is 0 or 7) return; int odd = high switch { 1 or 6 => 0, 2 or 5 => 1, _ => 2 }; bool one = high is 1 or 2 or 4;
                ((int, int, int) Key, Vector2 At) Edge((int I, int J) p, (int I, int J) r) { float u = up[p.I, p.J], v = up[r.I, r.J], t = (k - u) / (v - u); var key = p.J < r.J || p.J == r.J && p.I < r.I ? (p, r) : (r, p); return ((key.Item1.I + key.Item1.J * 4096, key.Item2.I - key.Item1.I, key.Item2.J - key.Item1.J), new(x0 + (p.I + (r.I - p.I) * t) * cell, z0 + (p.J + (r.J - p.J) * t) * cell)); }
                var before = Edge(q[odd], q[(odd + 2) % 3]); var after = Edge(q[odd], q[(odd + 1) % 3]); if (!one) (before, after) = (after, before); next[after.Key] = (before.Key, after.At); ends.Add(before.Key);
            }
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { Cut((i, j), (i + 1, j), (i, j + 1)); Cut((i + 1, j), (i + 1, j + 1), (i, j + 1)); }
            while (next.Count > 0)
            {
                var start = next.Keys.First(); foreach (var key in next.Keys) if (!ends.Contains(key)) { start = key; break; } var line = new List<Vector2>(); var at = start; while (next.Remove(at, out var piece)) { line.Add(piece.At); at = piece.To; } bool round = at == start; if (line.Count < 9) continue;
                for (int smooth = 0; smooth < 3; smooth++) { var was = line.ToArray(); for (int i = round ? 0 : 1; i < (round ? was.Length : was.Length - 1); i++) line[i] = (was[(i + was.Length - 1) % was.Length] + was[i] * 2 + was[(i + 1) % was.Length]) / 4; } if (round) line.Add(line[0]);
                // The same number of metres between all points, or stones would be wide here and narrow there.
                var even = new List<Vector2> { line[0] }; float left = 1.05f; for (int i = 0; i + 1 < line.Count; i++) { Vector2 a = line[i], b = line[i + 1]; float l = Vector2.Distance(a, b); while (l > left) { a += (b - a) * (left / l); l -= left; left = 1.05f; even.Add(a); } left -= l; } if (round) even.Add(line[0]); all.Add((k, [.. even], round));
            }
        }
        return [.. all];
    });
    /// <summary>To the higher side of a line.</summary>
    private static Vector2 In(Vector2[] line, int i, bool round) { int n = line.Length - 1; Vector2 a = i == 0 ? round ? line[n - 1] : line[0] : line[i - 1], b = i == n ? round ? line[1] : line[n] : line[i + 1]; var d = Vector2.Normalize(b - a); return new(d.Y, -d.X); }
    /// <summary>Which of the two sides the triangles gave is asked of the hill itself.</summary>
    private static float Side(Vector2[] line, bool round) { int i = line.Length / 2; var q = In(line, i, round); return Up(line[i].X + q.X * .7f, line[i].Y + q.Y * .7f) >= Up(line[i].X - q.X * .7f, line[i].Y - q.Y * .7f) ? 1 : -1; }

    // ---------------------------------------------------------------- what happens

    private static string End(ProjectGame w) => w.Fact("steps.end");
    private static bool By(ProjectGame w, Vector3 at, float far) => Far(w.Hunter.Feet, at) < far;
    private static bool Day(ProjectGame w) => w.Hour is > 5.4f and < 17.6f;
    /// <summary>In the first hours of the night he is in the field again, and knows nothing of it.</summary>
    private static bool Takes(ProjectGame w) => w.Hour is > 20.4f or < 2.2f;
    private static Vector3? Feet(ProjectGame w) => End(w) switch { "weeds" => null, "rice" => Day(w) ? Ground.On(Shed + new Vector3(1.0f, 0, 2.7f)) : null, _ => Day(w) ? Ground.On(Own + new Vector3(-1.2f, 0, -.5f)) : Takes(w) ? Ground.On(Own + new Vector3(-4.2f, 0, 1.9f)) : Ground.On(Shed + new Vector3(1.0f, 0, 2.7f)) };
    private static bool Sits(ProjectGame w) => End(w) == "rice" || !Day(w) && !Takes(w);
    private static readonly Vector3 First = Shed + new Vector3(-2.12f, 0, 1.55f);

    /// <summary>What grows here: 0 is young rice, 1 ripe rice, 2 weeds. The wood asks for it.</summary>
    public static int Grows { get; private set; }
    public static bool Shown { get; private set; }
    public static void Tick(ProjectGame w)
    {
        Shown = By(w, Hill, Reach + 120); Grows = End(w) switch { "rice" => 1, "weeds" => 2, _ => 0 };
        if (w.Tick % 60 == 0 && End(w) is "told" or "sent" && !By(w, Hill, 175)) w.Facts["steps.end"] = End(w) == "told" ? "rice" : "weeds";
    }

    /// <summary>Where his words come from, for the ears.</summary>
    internal static Vector3? Voice(ProjectGame w, string text) => (text.Contains("says the farmer") || text.Contains(" he says")) && By(w, Shed, 48) && Feet(w) is { } him ? him + new Vector3(0, Sits(w) ? .85f : 1.42f, 0) : null;
    private static Vector3 Rest => Ground.On(Shed + new Vector3(1.0f, 0, 1.6f), .4f);
    /// <summary>What to do here now, in one plain line, and where. See Steps.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return null; string end = End(w); if (end is "rice" or "weeds") return w.Fact("steps.thanks") != "" ? null : (end == "rice" ? "[look] Eat the rice in the farmer's shed" : "[look] Lift the hat in the shed", Ground.On(Shed + new Vector3(-.35f, 0, 1.0f), .62f)); if (end != "" || Feet(w) is not { } him) return null;
        bool takes = Takes(w); var face = him + new Vector3(0, Sits(w) ? .85f : 1.42f, 0); if (takes && w.Fact("steps.night") == "") return ("[look] Speak to the farmer, who works in the dark", face); if (!takes && w.Fact("steps.talk") == "") return ("[look] Talk to the farmer", face);
        if (w.Fact("steps.word") == "") return ("[look] Look behind the first post of the farmer's shed", Ground.On(First + new Vector3(.10f, 0, -.14f), .42f)); return takes ? ("[look] Sit down in the shed and wait for the morning", Rest) : ("[look] Tell the farmer that he is finished, or send him home", face);
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!By(w, Shed, 48)) yield break; string end = End(w); bool later = end is "rice" or "weeds";
        if (end == "" && Takes(w) && By(w, Rest, 3.5f)) yield return Island.Steps.Morning("steps.morning", Rest, "Far down in the field water runs for a long time. Then it is light, and he stands where he stood yesterday.");
        var wall = Ground.On(Shed + new Vector3(.55f, 0, -1.2f), 1.35f); if (By(w, wall, 4)) yield return new("steps.count", wall, "Count the notches", g => { g.Cue("rub", wall, .3f); g.Tell(end switch { "rice" => "Fourteen thousand six hundred. Nobody has cut one since.", "weeds" => "Fourteen thousand six hundred, and one that stops halfway.", _ => "In tens, and tens of tens. Fourteen thousand six hundred. This morning's is still pale." }, 320); }) { Reach = 2.9f };
        var word = Ground.On(First + new Vector3(.10f, 0, -.14f), .42f); if (w.Fact("steps.word") == "" && By(w, word, 3)) yield return new("steps.word", word, "Look behind the first post", g => { g.Facts["steps.word"] = "1"; g.Cue("rub", word, .4f); g.Tell("One word, lower than the first notch and as grey as the wood. “Finished.” It is the same knife.", 380); }) { Reach = 2.6f };
        var basket = Ground.On(Own + new Vector3(-Ox - .9f, 0, 2.2f), .35f); if (!later && w.Fact("steps.basket") == "" && By(w, basket, 3)) yield return new("steps.basket", basket, "Look into the basket", g => { g.Facts["steps.basket"] = "1"; g.Cue("rub", basket, .4f); g.Tell("Seedlings for one field. Mud hangs between the roots. These have been planted before.", 320); }) { Reach = 2.7f };
        if (later && w.Fact("steps.thanks") == "" && Ground.On(Shed + new Vector3(-.35f, 0, 1.0f), .62f) is var gift && By(w, gift, 4)) yield return new("steps.thanks", gift, end == "rice" ? "Eat the rice" : "Lift the hat", g => { g.Facts["steps.thanks"] = "1"; g.Charms++; g.Cue("paper", gift, .7f); if (end == "rice") g.Hunter.Health = 100; g.Tell(end == "rice" ? "Still warm. Under the bowl lies a charm, folded from the husk of the first ear in forty years." : "Under it a handful of seed rice, dry, and a charm. He has not taken anything with him.", 360); }) { Reach = 2.9f };
        if (Feet(w) is not { } him || !By(w, him, 3.4f)) yield break; var face = him + new Vector3(0, Sits(w) ? .85f : 1.42f, 0);
        if (Takes(w) && end == "") { yield return new("steps.night", face, "Speak to him", g => { g.Facts["steps.night"] = "1"; g.Cue("wade", him, .4f); g.Tell("He pulls up a seedling, rinses it and lays it into the basket. His eyes are open. He does not see the lamp or you.", 420); }) { Reach = 3.1f }; yield break; }
        if (end == "" && w.Fact("steps.word") != "")
        {
            var to = Unit(Flat(him - w.Hunter.Feet)); Vector3 Beside(float by) => new(-to.Z * by, 0, to.X * by);
            yield return new("steps.say.told", face + Beside(-.42f), "“You are finished. You cut it yourself.”", g => { g.Facts["steps.end"] = "told"; g.Cue("wade", him, .5f); g.Speak("He straightens up, and that takes a while. He looks at the hill as if somebody had just put it there. “Then I must hurry,” he says. “It is nearly ripe.”", 480); }) { Reach = 3.1f };
            yield return new("steps.say.sent", face + Beside(.42f), "“Go home, old man.”", g => { g.Facts["steps.end"] = "sent"; g.Cue("wade", him, .5f); g.Speak("“Home,” he says, like the name of a field that belongs to somebody else. He leaves the seedlings where they are.", 420); }) { Reach = 3.1f };
        }
        else yield return new("steps.talk", face, "Talk to the farmer", g =>
        {
            int n = int.TryParse(w.Fact("steps.talk"), out int was) ? was : 0; if (end == "") g.Facts["steps.talk"] = Math.Min(3, n + 1).ToString();
            g.Speak(end switch { "told" => "“Nearly ripe,” says the farmer.", "sent" => "He says nothing. He looks at his hands.", "rice" => "“I kept planting,” he says. “It never occurred to me to look up.”", _ => n switch { 0 => "“Only this one,” says the farmer. “All the others are planted. When this one is done, I can rest.”", 1 => "“Every morning it is empty again,” he says. “The herons, I think.”", _ => "“I will know when I am finished,” he says. “I will write it down.”" } }, 380);
        }) { Reach = 3.1f };
    }

    public static void Solids(Plan plan)
    {
        var clear = new Vector4(1, 1, 1, 0);
        // The walls with the earth behind them. Where the way goes up they are left out.
        foreach (var (k, line, round) in Walls.Value)
        {
            float side = Side(line, round);
            for (int i = 0, e; i + 1 < line.Length; i = e)
            {
                e = Math.Min(line.Length - 1, i + (MathF.Abs(Aside(line[i].X, line[i].Y)) < 6 ? 1 : 3)); Vector2 a = line[i], b = line[e], mid = (a + b) / 2, d = b - a; float l = MathF.Sqrt(d.X * d.X + d.Y * d.Y); if (l < .05f) continue; var up = new Vector2(d.Y / l, -d.X / l) * side; float off = Aside(mid.X, mid.Y); if (MathF.Abs(off) < 1.8f) continue;
                var c = mid + up * .68f; float top = Level(k) + .10f; plan.Blocks.Add(new(new(c.X, top - .85f, c.Y), new((l + .5f) / 2, .85f, .74f), new(up.X, 0, up.Y), clear));
            }
        }
        foreach (var (at, size) in Steps()) plan.Blocks.Add(new(at - new Vector3(0, size.Y / 2, 0), Scale(size, .5f), On, clear));
        // His field has a low bank round it.
        foreach (int s in (int[])[-1, 1]) { plan.Box(Ground.On(Own + new Vector3(0, 0, s * Oz)), new(Ox * 2 + .5f, .20f, .5f), 0, clear); plan.Box(Ground.On(Own + new Vector3(s * Ox, 0, 0)), new(.5f, .20f, Oz * 2), 0, clear); }
        foreach (int s in (int[])[-1, 1]) { plan.Post(Ground.On(Shed + new Vector3(s * 2.12f, 0, 1.55f)), .12f, 2.4f); plan.Box(Ground.On(Shed + new Vector3(s * 2.12f, 0, 0)), new(.16f, 2.3f, 2.7f), 0, clear); } plan.Box(Ground.On(Shed + new Vector3(0, 0, -1.4f)), new(4.3f, 2.4f, .16f), 0, clear); plan.Box(Ground.On(Shed + new Vector3(-.35f, 0, 1.0f)), new(1.1f, .5f, .45f), 0, clear); plan.Post(Ground.On(Own + new Vector3(-Ox - .9f, 0, 2.2f)), .26f, .4f);
    }

    /// <summary>The stones of the way: a middle at the top of each and its size, as right, up and ahead. On the fields it lies flat on a bank, and six steps lead over each wall.</summary>
    private static IEnumerable<(Vector3 At, Vector3 Size)> Steps()
    {
        const int many = 6; float s = 0; var flights = Flights.Value;
        for (int i = 0; i <= flights.Length; i++)
        {
            float until = i < flights.Length ? flights[i].S : Far(From, To), deep = i < flights.Length ? MathF.Min(.34f, MathF.Max(1.0f, until + .3f - s) / many) : .34f, foot = i < flights.Length ? MathF.Max(s, until + .3f - many * deep) : until, y = i == 0 ? Base.Value + .04f : Level(flights[i - 1].K) + .12f; Vector3 P(float t) => From + Scale(On, t);
            if (foot > s + .03f) yield return (P((s + foot) / 2) with { Y = y }, new(1.5f, i == 0 ? .3f : 1.6f, foot - s + .06f)); if (i == flights.Length) yield break; float next = Level(flights[i].K) + .12f;
            for (int k = 1; k <= many; k++) { float at = foot + (k - .5f) * deep; yield return (P(at) with { Y = y + (next - y) * k / many }, new(1.5f, (i == 0 ? .30f : 1.2f) + (next - y) * k / many, deep + .05f)); } s = foot + many * deep;
        }
    }

    // ---------------------------------------------------------------- shapes

    /// <summary>The stone that one builder took: ochre from the brook, blue from the mountain, or pale from the field.</summary>
    private static Vector3 Stone(int who) { float kind = Dice(who, 22), light = .84f + .34f * Dice(who, 27); return (kind < .36f ? new Vector3(1.38f, 1.14f, .84f) : kind < .66f ? new Vector3(.86f, .94f, 1.06f) : new Vector3(1.36f, 1.30f, 1.14f)) * light; }
    /// <summary>What rain and years have made of a wall: its foot is dark and green, moss climbs up in tongues, water from the field runs down in dark streaks, and its top is bleached.</summary>
    private static Vector3 Weathered(Vector3 tone, float at, float v, int k)
    {
        float wide = Maker.Wave(at * .33f, v * 1.4f + k, 1123), climbs = Easing.Smooth((.62f * Maker.Wave(at * .52f + 9, k, 1127) + .22f - v) / .22f), runs = Easing.Smooth((Maker.Wave(at * 1.15f, k + 30, 1128) - .62f) / .10f);
        var c = tone * (.80f + .40f * wide) * (.70f + .42f * v); c = Vector3.Lerp(c, new Vector3(.52f, .92f, .34f) * (.70f + .5f * wide), .80f * climbs); return c * (1 - .42f * runs * (1 - climbs));
    }
    private static readonly Look Dry = new("drywall", new Wear(.35f, .3f, .25f, .1f) { Uneven = 1, Relief = 1.2f }), Bank = new("loam", new Wear(.3f, 0, .95f) { Uneven = 1, Tint = new(.44f, .72f, .20f, .75f) }, 1, true), Tread = new("granite", new Wear(.4f, .6f, .35f) { Uneven = 1 }, 1, true), Grey = new("cedar", new Wear(.6f, .5f, .06f) { Uneven = 1, Relief = 1.1f, Tint = new(.56f, .56f, .55f, .8f) });
    private static readonly Look Wet = new("ash", default) { Plain = new(new(.020f, .024f, .017f, 1), 0, .06f) }, Cuts = new("ash", default) { Plain = new(new(.020f, .015f, .011f, 1), 0, 1) }, Fresh = new("ash", default) { Plain = new(new(.46f, .33f, .19f, 1), 0, .9f) };
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 1121 + row);
    private static Vector3 G(Vector3 p) => p - new Vector3(Hill.X, Base.Value, Hill.Z);

    private static readonly House Fields = new("steps-hill", (m, _, _) =>
    {
        // ---- the water: every triangle of the hill, cut where a wall goes through
        const float cell = 1.5f; int n = (int)(2 * (Reach + 3) / cell); float x0 = Hill.X - n * cell / 2, z0 = Hill.Z - n * cell / 2; var up = new float[n + 1, n + 1]; for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++) up[i, j] = Up(x0 + i * cell, z0 + j * cell);
        void Lies(Vector3 a, Vector3 b, Vector3 c)
        {
            int low = Math.Max(1, (int)MathF.Min(a.Y, MathF.Min(b.Y, c.Y))), top = (int)MathF.Max(a.Y, MathF.Max(b.Y, c.Y));
            for (int k = low; k <= top; k++)
            {
                List<Vector3> face = [a, b, c]; foreach (int s in (int[])[1, -1]) { float edge = s > 0 ? k : k + 1; var cut = new List<Vector3>(); for (int i = 0; i < face.Count; i++) { var p = face[i]; var q = face[(i + 1) % face.Count]; float u = (p.Y - edge) * s, v = (q.Y - edge) * s; if (u >= 0) cut.Add(p); if (u >= 0 != v >= 0) cut.Add(Vector3.Lerp(p, q, u / (u - v))); } face = cut; }
                for (int i = 1; i + 1 < face.Count; i++) { Vector3 F(int q) => G(face[q] with { Y = Level(k) + .08f }); var (p, q, r) = (F(0), F(i), F(i + 1)); m.Sheet(Wet, (s, t) => t < .5f ? p : s < .5f ? q : r, 1, 1, Vector3.UnitY, (_, _) => default, null, (_, _, _) => Vector3.UnitY); }
            }
        }
        Vector3 P(int i, int j) => new(x0 + i * cell, up[i, j], z0 + j * cell); int step = 1;
        for (int j = 0; j < n; j += step) for (int i = 0; i < n; i += step) { if (MathF.Max(MathF.Max(up[i, j], up[i + 1, j]), MathF.Max(up[i, j + 1], up[i + 1, j + 1])) < 1) continue; Lies(P(i, j), P(i + 1, j), P(i, j + 1)); Lies(P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)); }

        // ---- the walls: stone set without mortar, leaning in, and a bank of earth on top that holds the water
        foreach (var (k, line, round) in Walls.Value)
        {
            float side = Side(line, round); int last = line.Length - 1;
            Vector3 On_(float t, float in_, float y) { float at = t * last; int i = Math.Min((int)at, last - 1); float f = at - i; var p = Vector2.Lerp(line[i], line[i + 1], f); var q = Vector2.Normalize(Vector2.Lerp(In(line, i, round), In(line, i + 1, round), f)) * side; float wild = .10f * (Maker.Wave(p.X * .9f, p.Y * .9f + y * .8f, 1122) - .5f); return G(new(p.X + q.X * (in_ + wild), Level(k) + y, p.Y + q.Y * (in_ + wild))); }
            for (int from = 0; from < last; from += 8)
            {
                int to = Math.Min(last, from + 8); float a = from / (float)last, b = to / (float)last; var q = In(line, (from + to) / 2, round) * side; var out_ = new Vector3(-q.X, .3f, -q.Y); int along = (to - from) * (m.Coarse ? 3 : 1); float T(float u) => a + (b - a) * u;
                // Every eight metres another man has built: other stones, another colour. Where two of them met stand two large blocks, one on the other.
                int who = k * 131 + from / 8; bool turned = Dice(who, 20) < .5f; float shift = 5.2f * Dice(who, 21); var tone = Stone(who); Vector3 before = from > 0 ? Stone(who - 1) : tone, after = to < last ? Stone(who + 1) : tone;
                // Where two builders met, the stones of both lie mixed for two steps.
                Vector3 Mixed(float u, float v) { float edge = .16f + .10f * (Dice(who, 30 + (uint)(v * 4)) - .5f); return u < edge ? Vector3.Lerp((before + tone) / 2, tone, u / edge) : u > 1 - edge ? Vector3.Lerp(tone, (tone + after) / 2, (u - 1 + edge) / edge) : tone; }
                if (!m.Coarse && from > 0) for (int s = 0; s < 2; s++) { float high = s == 0 ? .62f : .50f, y = s == 0 ? -Rise + .16f : -Rise + .70f; var along_ = Vector3.Normalize(On_(Math.Min(1, a + .01f), 0, 0) - On_(a, 0, 0)); m.Slab(Tread, On_(a, -.08f + .16f * (y + Rise) / Rise, y), new(.52f + .16f * Dice(who, 23 + (uint)s), high, .30f), MathF.Atan2(-along_.Z, along_.X) + .10f * (Dice(who, 25 + (uint)s) - .5f), tone * 1.05f, 5, null, 9); }
                m.Sheet(Dry, (u, v) => On_(T(u), -.30f + .30f * v, -Rise - .15f + v * (Rise + .20f)), along, m.Coarse ? 2 : 4, out_, (u, v) => new((turned ? -u : u) * (to - from) * 1.05f + shift, -v * 1.42f + k * .37f), (u, v) => new(Weathered(Mixed(u, v), T(u) * last, v, k), 1));
                m.Sheet(Bank, (u, v) => On_(T(u), v < .3f ? (-.06f + .1f * v) - (m.Coarse ? .16f : 0) : .02f + (v - .3f) * .85f, (m.Coarse ? -.10f : .04f) + (m.Coarse ? .46f : .17f) * MathF.Sin(MathF.Min(1, v * 1.25f + .10f) * MathF.PI)), along, m.Coarse ? 3 : 5, Vector3.UnitY, (u, v) => new((from + u * (to - from)) * 1.05f, v * .7f), (u, v) => new(Vector3.One * (m.Coarse ? 1.25f : 1) * (.75f + .4f * Maker.Wave(T(u) * last * .8f, v * 3 + k, 1124)), 1));
            }
        }
    }, Reach) { Plain = Reach + 60, Joined = Reach + 90, Casts = 0b0111 };

    private static readonly House Stairs = new("steps-way", (m, _, _) =>
    {
        int i = 0; var right = Right(On);
        foreach (var (at, size) in Steps())
        {
            i++; if (size.Z < .6f) { m.Box(Dry, new(size.X * .90f, size.Y - .1f, size.Z), Matrix4x4.CreateRotationY(MathF.Atan2(On.X, On.Z)) * Matrix4x4.CreateTranslation(G(at) - new Vector3(0, size.Y / 2 + .05f, 0) + On * .03f), null, .02f); m.Slab(Tread, G(at) - new Vector3(0, .115f, 0) + right * (.05f * (Dice(i) - .5f)), new(size.X * (.94f + .1f * Dice(i, 1)), .23f, size.Z + .06f), MathF.Atan2(On.X, On.Z) + .05f * (Dice(i, 2) - .5f), Vector3.One * (.85f + .3f * Dice(i, 3)), 5, null, m.Coarse ? 6 : 14); continue; }
            // Flat stones on a bank between two fields.
            float turn = MathF.Atan2(On.X, On.Z); m.Box(Bank, new(size.X + .35f, size.Y, size.Z), Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(G(at) - new Vector3(0, size.Y / 2 + .035f, 0)), null, .06f);
            int many = Math.Max(1, (int)(size.Z / .82f)); for (int k = 0; k < many; k++) m.Slab(Tread, G(at) + On * ((k + .5f) / many - .5f) * size.Z + right * (.22f * (Dice(i * 9 + k, 4) - .5f)) - new Vector3(0, .045f, 0), new(.95f + .3f * Dice(i * 9 + k, 5), .10f, size.Z / many * (.80f + .12f * Dice(i * 9 + k, 6))), turn + .16f * (Dice(i * 9 + k, 7) - .5f), Vector3.One * (.8f + .35f * Dice(i * 9 + k, 8)), 4, null, m.Coarse ? 6 : 14);
        }
    }, 40) { Plain = 60, Joined = 70, Casts = 0b0011 };

    /// <summary>His field and the bank round it.</summary>
    private static readonly House Plot = new("steps-own", (m, fine, _) =>
    {
        m.Flat(Wet, new(-Ox, .08f, -Oz), new(Ox * 2, 0, 0), new(0, 0, Oz * 2), Vector3.UnitY);
        foreach (int s in (int[])[-1, 1]) foreach (bool wide in (bool[])[true, false]) { float l = wide ? Ox : Oz; m.Sheet(Bank, (u, v) => { float a = (u * 2 - 1) * (l + .1f), b = (v - .5f) * .64f + .04f * MathF.Sin(a * 2.3f + s), y = .20f * MathF.Cos((v - .5f) * MathF.PI) - .02f + .025f * Maker.Wave(a * 2, v * 3 + s, 1125); return wide ? new(a, y, s * Oz + b) : new(s * Ox + b, y, a); }, m.Coarse ? 8 : 30, m.Coarse ? 3 : 6, Vector3.UnitY, (u, v) => new(u * l * 2, v * .7f)); }
        Things.Put(fine, new(-Ox - .9f, 0, 2.2f), .4f, q => Things.Basket(q, .27f, .30f));
    }, 8.5f) { Casts = 0b0001 };

    private const int Mornings = 14600;
    /// <summary>The shed: four posts, boards on three sides, a roof of reed, and a notch for every morning.</summary>
    private static readonly House Hut = new("steps-shed", (m, fine, _) =>
    {
        int sides = m.Coarse ? 7 : 14; foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Log(Grey, new(x * 2.12f, -.3f, z * 1.55f - (z < 0 ? -.05f : 0)), new(x * 2.10f, z > 0 ? 2.42f : 2.16f, z * 1.55f - (z < 0 ? -.05f : 0)), .115f, .10f, default, new(1.15f, 1.1f, 1.02f), .05f, sides);
        for (int i = 0; i < 18; i++) m.Timber(Grey, new(-2.0f + i * .2353f, -.1f, -1.44f), new(-2.0f + i * .2353f, 2.12f, -1.44f), .228f, .03f, Vector3.UnitX, Vector3.One * (1.15f + .35f * Dice(i, 10)), .004f); foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 12; i++) m.Timber(Grey, new(s * 2.14f, -.1f, -1.30f + i * .2353f), new(s * 2.14f, 2.14f + .02f * i, -1.30f + i * .2353f), .228f, .03f, Vector3.UnitZ, Vector3.One * (1.15f + .35f * Dice(i + s * 20, 11)), .004f);
        foreach (int z in (int[])[-1, 1]) m.Log(Grey, new(-2.5f, z > 0 ? 2.48f : 2.22f, z * 1.52f), new(2.5f, z > 0 ? 2.50f : 2.20f, z * 1.52f), .085f, .075f, new(0, -.03f, 0), new(1.1f, 1.05f, 1), .05f, sides); for (int i = 0; i < 7; i++) m.Log(Grey, new(-2.3f + i * .766f, 2.70f, 2.25f), new(-2.3f + i * .766f, 2.20f, -2.05f), .05f, .04f, default, Vector3.One, .05f, 7);
        // Reed in three layers, thick at the front edge.
        for (int r = 0; r < 3; r++) { float z0 = 2.35f - r * 1.35f, z1 = z0 - 1.85f; int n = r; m.Sheet(Looks.Thatch, (u, v) => { float x = -2.75f + 5.5f * u, z = float.Lerp(z0, z1, v), y = 2.76f + .116f * (z - 2.25f); return new(x, y + .24f - .14f * v + .03f * Maker.Wave(x * 3, z * 2 + n, 1126) - .06f * MathF.Pow(MathF.Abs(u * 2 - 1), 6), z + (v < .02f ? .05f * Maker.Wave(x * 3, n, 1127) : 0)); }, m.Coarse ? 8 : 40, m.Coarse ? 2 : 8, Vector3.UnitY, (u, v) => new(u * 5.5f, v * 1.9f)); m.Sheet(Looks.Ends, (u, v) => { float x = -2.75f + 5.5f * u; return new(x, 2.76f + .116f * (z0 - 2.25f) + .24f * v + (v > .5f ? .03f * Maker.Wave(x * 3, z0 * 2 + n, 1126) : 0) - .06f * MathF.Pow(MathF.Abs(u * 2 - 1), 6), z0 + .05f * Maker.Wave(x * 3, n, 1127)); }, m.Coarse ? 8 : 40, 1, Vector3.UnitZ, (u, v) => new(u * 5.5f, v * .24f)); }
        m.Sheet(Looks.Reed, (u, v) => { float z = float.Lerp(2.33f, -2.2f, v); return new(-2.72f + 5.44f * u, 2.745f + .116f * (z - 2.25f), z); }, 2, 2, -Vector3.UnitY, (u, v) => new(u * 5.4f, v * 4.5f)); foreach (float z in (float[])[1.3f, -.2f, -1.6f]) m.Log(Looks.Bamboo, new(-2.8f, 2.98f + .116f * (z - 2.25f), z), new(2.8f, 2.98f + .116f * (z - 2.25f), z), .03f, .03f, default, null, 0, 7);
        // A bench to eat on, and what a farmer needs.
        fine.Timber(Grey, new(-.90f, .46f, 1.0f), new(.20f, .46f, 1.0f), .42f, .05f, Vector3.UnitZ, Vector3.One * 1.4f, .006f); foreach (float x in (float[])[-.75f, .05f]) fine.Timber(Grey, new(x, -.05f, 1.0f), new(x, .44f, 1.0f), .34f, .05f, Vector3.UnitZ, Vector3.One * 1.2f, .005f); Things.Put(fine, new(1.7f, 0, -.9f), .5f, Things.Hoe, .12f); Things.Put(fine, new(1.45f, 0, -1.05f), 1.2f, Things.Hoe, .10f); Things.Put(fine, new(1.55f, 0, .5f), .3f, q => Things.Tub(q, .24f, .32f)); Things.Put(fine, new(1.2f, 0, -.7f), .8f, q => Things.Bale(q));
        if (m.Coarse) return;
        // ---- the mornings. They begin on the left wall beside the first post, go round, and end on the right one. Every tenth is longer.
        int count = 0; const int column = 112;
        void Notch(Vector3 at, Vector3 along, Vector3 out_, bool ten, bool fresh) { float w = ten ? .040f : .026f, h = .0042f; int k = count; float lean = .004f * (Dice(k, 12) - .5f); var c = at + along * (.006f * (Dice(k, 13) - .5f)); m.Sheet(fresh ? Fresh : Cuts, (u, v) => c + along * ((u - .5f) * w) + Vector3.UnitY * ((v - .5f) * (fresh ? h * 1.8f : h * (1.2f - .8f * u)) + (u - .5f) * lean) + out_ * .0012f, 1, 1, out_, (_, _) => default, null, (_, _, _) => out_); count++; }
        (Vector3 From, Vector3 Along, Vector3 Out, float Long)[] walls = [(new(-2.1235f, 0, 1.36f), new(0, 0, -1), new(1, 0, 0), 2.66f), (new(-1.98f, 0, -1.4235f), new(1, 0, 0), new(0, 0, 1), 3.96f), (new(2.1235f, 0, -1.30f), new(0, 0, 1), new(-1, 0, 0), 2.66f)]; float all = walls.Sum(q => q.Long); int columns = (Mornings + column - 1) / column; float each = all / columns;
        for (int c = 0; c < columns; c++) { float s = (c + .5f) * each; int k = 0; while (s > walls[k].Long && k < 2) { s -= walls[k].Long; k++; } var q = walls[k]; for (int r = 0; r < column && count < Mornings; r++) Notch(q.From + q.Along * s + new Vector3(0, .24f + r * .0162f + .003f * (r / 10), 0), q.Along, q.Out, r % 10 == 9, count == Mornings - 1); }
        // Behind the first post, where nobody looks.
        Brushed.Write(m, "止", new(-2.12f + .035f, .50f, 1.55f - .121f), new(-.10f, 0, 0), new(0, -.10f, 0), .13f);
    }, 3.6f) { Plain = 26, Casts = 0b0111 };
    private static readonly House Meal = new("steps-meal", (m, _, _) => { Things.Bowl(m, Looks.Red, .075f, .07f); m.Stone(Looks.Lime, new(0, .055f, 0), new(.13f, .07f, .13f), 0, .1f, new(1.3f, 1.28f, 1.2f), 18); foreach (float z in (float[])[-.012f, .012f]) m.Box(Looks.Hinoki, new(.20f, .007f, .007f), new Vector3(.02f, .003f, .14f + z), null, .002f); }, .3f), Hat = new("steps-hat", (m, _, _) => Things.Hat(m), .5f);

    // ---------------------------------------------------------------- the picture

    public static void Draw(ProjectGame w, Canvas canvas, Action<Vector3, float, float, float, int> burn)
    {
        var middle = G(default) * -1; float far = Far(canvas.Eye, Hill); string end = End(w); if (far > 900) return;
        if (Fields.Beside() | Stairs.Beside() | Hut.Beside() | Plot.Beside()) { if (Show.Stage == null) return; while (Fields.Ahead() | Stairs.Ahead() | Hut.Ahead() | Plot.Ahead()) { } }
        Matrix4x4 Set(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); Fields.Draw(canvas, Set(middle)); if (far < 330) { Stairs.Draw(canvas, Set(middle)); Hut.Draw(canvas, Set(Ground.On(Shed))); Plot.Draw(canvas, Set(Ground.On(Own))); }
        if (Far(canvas.Eye, Shed) > 110) return; float t = canvas.Time;
        if (end is "rice" or "weeds" && w.Fact("steps.thanks") == "") (end == "rice" ? Meal : Hat).Draw(canvas, Set(Ground.On(Shed + new Vector3(-.35f, 0, 1.0f), .49f), .4f));
        bool night = !Day(w); if (night && end != "weeds")
        {
            // The lamp hangs in the shed, or it stands on the bank beside him.
            var lamp = Takes(w) && end == "" ? Ground.On(Own + new Vector3(-5.3f, 0, Oz), .42f) : Ground.On(Shed + new Vector3(1.0f, 0, 1.3f), 1.9f); Finds.Lantern(canvas, lamp, .55f); burn(lamp, .22f, .004f, 1.2f, 24); canvas.Lights.Add(LocalLight.Point(lamp + new Vector3(0, .1f, 0), new Vector3(1, .54f, .22f) * .95f * (1 + .06f * MathF.Sin(t * 7.3f)), 10, false) with { Scatter = .10f });
        }
        if (Feet(w) is not { } feet) return; var eyes = w.Hunter.Eyes; bool near = Vector3.Distance(eyes, feet) < 5 && !(Takes(w) && end == "");
        People.Draw(canvas, new("isaku/steps", feet, near && !Sits(w) ? Unit(Flat(eyes - feet)) : Sits(w) ? new(.25f, 0, 1) : new(-.9f, 0, .4f), near ? eyes : null, Sits(w), Bow: near || Sits(w) ? 0 : .62f, Holds: !Sits(w)));
    }
}
