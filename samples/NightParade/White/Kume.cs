using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.White;

/// <summary>
/// The room of Kume, behind the door of <see cref="EarlyDoor"/>. In the whole village there is no child, no toy and no grave, and nobody asks why she shuts her door before the evening. Whoever goes in sees it: forty jars with the petals of
/// forty springs, a second quilt that is half as long as her own, and on the table a small bowl, heaped. Every evening she eats it herself.
/// Somebody can carry it out to the cord at the north road, where the small prints end. In the morning it has been licked clean, and from that day on her door stays open.
/// X runs along the front, Z out of it, from the middle of the room, as in <see cref="Homes.Dwelling"/>.
/// Facts: "door.155" when a hunter has pushed the door open. "kume.bowl" is "held", "set", "eaten" and then "seen"; "kume.since" is the hour at which it was set down.
/// </summary>
internal static class Kume
{
    private const float F = Homes.Dwelling.Raised, E = Homes.Dwelling.Earth;
    private static readonly Lazy<Homes.Dwelling> Made = new(() => { var d = Tokowa.Village[EarlyDoor.House_]; return new(d.House, d.At, 3.6f, 1, Things_, .95f) { Held = w => Tokowa.Hers(w) > .5f }; });
    public static Homes.Dwelling Room => Made.Value;
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 5900 + row);

    // ---------------------------------------------------------------- what the hands do

    public static bool Pushed(ProjectGame w) => w.Fact("door." + Room.Number) == "open";
    private static string State(ProjectGame w) => w.Fact("kume.bowl");
    public static bool Carries(ProjectGame w) => State(w) == "held";
    /// <summary>Whether she has stopped shutting her door.</summary>
    public static bool Waits(ProjectGame w) => State(w) is "eaten" or "seen";
    /// <summary>After the night of the roots nobody fills a bowl any more.</summary>
    private static bool Here(ProjectGame w) => w.Fact("hunt.roots") is "" or null;
    private static readonly Vector3 Table = new(.15f, F, .62f), Small = Table + new Vector3(.20f, .262f, -.05f), Little = new(.72f, F, -1.10f), Large = new(1.58f, F, -.72f), Jars = new(2.50f, F, 0), Light = new(.20f, F, -1.42f), Backs = new(-1.72f, 1.62f, -1.765f);
    /// <summary>Beside the cord, where somebody small has stood for a long time.</summary>
    private static Vector3 Spot => Yard.On(Yard.Stood.X + .05f, Yard.Stood.Y + .46f, .012f);

    public static void Solids(Plan plan)
    {
        Room.Solids(plan); void Box(float x, float z, float wide, float deep, float low, float high) => Room.Home.Solid(plan, x, z, wide, deep, low, high);
        Box(Table.X, Table.Z, .92f, .55f, F, F + .28f); Box(Jars.X, 0, .30f, 3.5f, F, F + 1.9f); Box(Light.X, Light.Z, .30f, .30f, F, F + .62f); Box(-2.24f, -1.34f, .62f, .62f, E, E + .8f); Box(Room.Edge - .30f, .55f, .44f, .95f, E, E + .20f);
    }
    public static void Tick(ProjectGame w) => Room.Tick(w);
    /// <summary>It happens in the night, and never while anybody looks.</summary>
    public static void Nights(ProjectGame w)
    {
        if (w.Since % 30 != 0 || State(w) != "set" || Exact.Far(w.Hunter.Feet, Spot) < 30) return; float since = float.TryParse(w.Fact("kume.since"), System.Globalization.CultureInfo.InvariantCulture, out float h) ? h : 12;
        if (w.Hour is > 23 or < 4.5f || w.Hour < since - .5f) w.Facts["kume.bowl"] = "eaten";
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var feet = w.Hunter.Feet; string state = State(w); if (w.Rival != null || Exact.Far(feet, Tokowa.Village[EarlyDoor.House_].Middle) > 80) yield break;
        if (state == "held") yield return new("kume.set", Spot + new Vector3(0, .10f, 0), "Set the small bowl down here", g => { g.Facts["kume.bowl"] = "set"; g.Facts["kume.since"] = g.Hour.ToString(System.Globalization.CultureInfo.InvariantCulture); g.Cue("dish", Spot, .5f); g.Tell("It stands between the two small prints. The bells on the cord do not ring.", 320); }) { Reach = 2.6f };
        if (state is "eaten" or "seen") yield return new("kume.look", Spot + new Vector3(0, .08f, 0), "Look into the small bowl", g => { bool first = State(g) == "eaten"; g.Facts["kume.bowl"] = "seen"; g.Cue("dish", Spot, .3f); g.Tell(first ? "Licked clean. A snail shell lies in it, a whole one, with its opening upward so that it does not roll." : "The snail shell is still there. Nobody has dared to take it in.", first ? 400 : 260); }) { Reach = 2.4f };
        if (!Room.Inside(feet)) yield break; Vector3 At(Vector3 p) => Room.On(p);
        if (state == "" && Here(w)) yield return new("kume.bowl", At(Small + new Vector3(0, .04f, 0)), "Take the small bowl", g => { g.Facts["kume.bowl"] = "held"; g.Cue("dish", At(Small), .6f); g.Tell("Rice from this morning, heaped as one heaps it for a child. At the cord by the north road somebody stood last night, and was hungry.", 420); }) { Reach = 2.3f };
        if (state == "held") yield return new("kume.back", At(Small + new Vector3(0, .04f, 0)), "Put the small bowl back", g => { g.Facts.Remove("kume.bowl"); g.Cue("dish", At(Small), .5f); }) { Reach = 2.0f };
        yield return new("kume.jars", At(Jars + new Vector3(-.18f, 1.10f, -.15f)), "Look along the jars", g => { g.Facts["kume.jars"] = "1"; g.Tell("Forty jars, and in each the petals of one spring. The first are as brown as tea. She has not thrown away a single one.", 400); }) { Reach = 2.2f };
        yield return new("kume.quilt", At(Little + new Vector3(0, .16f, .2f)), "Feel the small quilt", g => { g.Facts["kume.quilt"] = "1"; g.Cue("cloth", g.Hunter.Eyes, .4f); g.Tell("Aired, and folded back at one corner. It is stiff as on the first day. Nobody has ever lain in it.", 360); }) { Reach = 2.0f };
    }

    /// <summary>kume:road from the middle of the village, kume:door, kume:in, kume:jars, kume:beds and kume:cord. Behind it the state of the bowl.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Length > 2) { w.Facts["kume.bowl"] = words[2]; w.Facts["kume.since"] = "12"; } string which = words.Length > 1 ? words[1] : "in"; if (which is "in" or "jars" or "beds") w.Facts["door." + Room.Number] = "open";
        if (which == "cord") { var spot = Ground.On(Spot + new Vector3(.5f, 0, 1.5f)); var way = Spot - spot; return (spot, Atan2(-way.X, -way.Z)); } float l = Room.Left;
        var (stands, to) = which switch { "road" => (new Vector3(l - 3.2f, 0, Room.Z + 11), new Vector3(l + .4f, 0, Room.Z)), "door" => (new(l + .35f, 0, Room.Z + 2.1f), new(l + 1.5f, 0, -Room.Z)), "jars" => (new(.35f, F, 1.35f), new(Jars.X, 0, -.35f)), "beds" => (new(-.62f, F, .05f), new(1.3f, 0, -1.2f)), _ => (new(l + .42f, E, Room.Z - .5f), new(1.5f, 0, -.9f)) };
        var at = Room.On(stands); var d = Room.On(to with { Y = 0 }) - Room.On(stands with { Y = 0 }); return (which is "road" or "door" ? Ground.On(at) : at, Atan2(-d.X, -d.Z));
    }

    // ---------------------------------------------------------------- the picture

    private static void Quilt(Maker m, Vector3 at, float wide, float long_, float thick, Func<float, float, Vector3> dye) => Put(m, at, 0, q =>
    {
        q.Sheet(Looks.Hemp, (u, v) => { float e = Max(Pow(Abs(u * 2 - 1), 10), Pow(Abs(v * 2 - 1), 14)); return new((u - .5f) * wide, .07f * (1 - e) + .004f, (v - .5f) * long_); }, 14, 20, Vector3.UnitY, (u, v) => new(u * wide, v * long_), (_, _) => new(1.25f, 1.18f, 1.05f, 1));
        q.Sheet(Looks.Hemp, (u, v) => { float e = Max(Pow(Abs(u * 2 - 1), 12), Pow(Abs(v * 2 - 1), 16)), back = .30f * Max(0, 1 - (1 - u) * 2.2f - v * 2.2f); return new((u - .5f) * wide * 1.10f - back * .5f, .014f + (.07f + thick + .012f * Maker.Wave(u * 4 + at.X, v * 5, 5901)) * (1 - e) + back * .25f, long_ * .11f + (v - .5f) * long_ * .80f + back * .55f); }, 32, 40, Vector3.UnitY, (u, v) => new(u * wide, v * long_ * .8f), (u, v) => new(dye(u, v), 1));
        q.Tube(Looks.Hemp, [new(-wide * .24f, .115f, -long_ * .41f), new(0, .12f, -long_ * .413f), new(wide * .24f, .115f, -long_ * .41f)], t => .055f * (1 - .25f * Pow(Abs(t * 2 - 1), 4)), new(1.45f, 1.35f, 1.15f), 12, null, 0, true);
    });
    private static void Things_(Homes.Dwelling d, Maker m, Maker fine)
    {
        // Forty jars on four boards, and the petals in them go from the brown of tea to the white of this morning. One has to turn to see the last one.
        foreach (int s in (int[])[-1, 0, 1]) m.Timber(Looks.Smoked, new(Jars.X + .06f, F, s * 1.70f), new(Jars.X + .06f, F + 1.86f, s * 1.70f), .06f, .22f, Vector3.UnitZ, new(.8f, .7f, .6f), .002f);
        for (int row = 0; row < 4; row++)
        {
            float y = F + 1.40f - row * .40f; m.Timber(Looks.Floor, new(Jars.X, y - .016f, -1.74f), new(Jars.X, y - .016f, 1.74f), .25f, .032f, Vector3.UnitX, new(1.0f, .86f, .72f), .002f);
            for (int i = 0; i < 10; i++)
            {
                int k = row * 10 + i; float t = k / 39f, r = .098f + .012f * Dice(k), high = .190f + .025f * Dice(k, 1); var at = new Vector3(Jars.X - .01f + .012f * Dice(k, 2), y, -1.53f + i * .34f); 
                m.Turned(Looks.Bowl, at, [new(0, 0), new(r * .66f, 0), new(r, high * .42f), new(r * .98f, high * .72f), new(r * .80f, high * .94f), new(r * .86f, high), new(r * .74f, high), new(r * .70f, high * .9f)], Dice(k, 3) > .22f ? new Vector3(.30f, .20f, .15f) * (.8f + .6f * Dice(k, 4)) : new(.22f, .30f, .36f), 14);
                // Heaped over the rim. This year's jar is only half full: it is still spring.
                float up = k == 39 ? -.03f : .085f; var tone = Vector3.Lerp(new(.62f, .36f, .17f), new(1.55f, .92f, .60f), Min(1, t * 1.9f)); tone = Vector3.Lerp(tone, new(2.7f, 1.62f, 1.85f), Math.Clamp(t * 2.1f - .9f, 0, 1));
                m.Sheet(Looks.Hemp, (u, v) => { float a = u * Tau; return at + new Vector3(Cos(a) * r * .76f * v, high * .93f + up * Sqrt(Max(0, 1 - v * v)) + .010f * Maker.Wave(Cos(a) * v * 5 + k, Sin(a) * v * 5, 5902), Sin(a) * r * .76f * v); }, 14, 5, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(tone * (.80f + .5f * Dice((int)(u * 14) * 7 + (int)(v * 5) + k * 90, 5)), 1));
                for (int j = 0; j < 3; j++) { float a = Dice(k * 3 + j, 6) * Tau; var p = at + new Vector3(Cos(a) * r * .8f, high * .99f, Sin(a) * r * .8f); fine.Flat(Looks.Hemp, p, new(.030f * Cos(a + 1), .004f, .030f * Sin(a + 1)), new(.022f * Cos(a), .014f, .022f * Sin(a)), Vector3.UnitY, tone * 1.15f); }
                // A slip of paper on its belly with the strokes of its year.
                m.Flat(Looks.Sheet, at + new Vector3(-r - .003f, high * .36f, -.022f), new(0, 0, .044f), new(.003f, high * .40f, 0), -Vector3.UnitX, new(1.4f, 1.3f, 1.05f)); for (int j = 0; j <= k % 5; j++) m.Box(Looks.Dark, new(.001f, .004f, .026f), at + new Vector3(-r - .005f, high * (.42f + .06f * j), 0), null, .0002f);
            }
        }
        // Her own quilt is thin and has lost its blue. The small one is as it was made, yellow, with white blossoms.
        Quilt(m, Large, .92f, 1.80f, .03f, (u, v) => v < .10f ? new(1.5f, 1.42f, 1.25f) : new Vector3(.52f, .60f, .70f) * (.85f + .25f * Maker.Wave(u * 5, v * 6, 5903)));
        Quilt(m, Little, .54f, 1.06f, .09f, (u, v) => { var p = new Vector2(u * 4 % 1 - .5f, (v * 6 + (int)(u * 4) * .5f) % 1 - .5f); float a = Atan2(p.Y, p.X), r = p.Length(); return v < .10f ? new(2.2f, 2.1f, 1.85f) : r < .25f + .09f * Cos(a * 5) ? r < .06f ? new(1.6f, .50f, .15f) : new(2.3f, 2.2f, 1.95f) : new(1.75f, .92f, .16f); });
        // The table: her bowl, rinsed and turned over, and a seat on each side. The seat on the far side has no dent.
        m.Box(Looks.Floor, new(.86f, .036f, .48f), Table + new Vector3(0, .24f, 0), new(1.15f, .85f, .62f), .004f); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Floor, new(.035f, .22f, .40f), Table + new Vector3(s * .34f, .11f, 0), new(.8f, .6f, .45f), .003f); Put(m, Table + new Vector3(-.22f, .258f + .055f, .02f), 0, q => Bowl(q, Looks.Bowl, .066f, .055f, new(.55f, .46f, .40f)), PI);
        foreach (int s in (int[])[0, 1]) m.Tube(Looks.Hinoki, [Table + new Vector3(-.34f, .263f, .14f + .012f * s), Table + new Vector3(-.12f, .263f, .15f + .010f * s)], t => .0036f - .0014f * t, new(.5f, .3f, .25f), 5); Put(m, Table + new Vector3(-.15f, 0, .48f), 0, Seat); Put(m, Table + new Vector3(.20f, 0, -.48f), .4f, q => q.Box(Looks.Hemp, new(.34f, .07f, .34f), new Vector3(0, .035f, 0), new(1.75f, .92f, .16f), .03f));
        Put(m, Light, 0, Things.Lamp);
        // On the earth: the brooms that are not finished, the jar for water, a step, and the back of a mirror.
        Put(m, new(-2.24f, E, -1.34f), .6f, q => Jar(q, .70f)); for (int i = 0; i < 4; i++) Put(m, new(-1.62f + i * .20f, E, -1.62f), .5f * i, Broom, -.12f + .02f * i, .05f * (Dice(i, 7) - .5f)); m.Slab(Looks.Granite, new(d.Edge - .30f, E + .09f, .55f), new(.44f, .18f, .95f), 0, new(.8f)); var was = m.At; m.At = Matrix4x4.CreateTranslation(Backs) * was; Glass.Back(m, .17f, 70); m.At = was;
        // Two pairs of sandals on the step. Nobody has ever worn the small ones.
        foreach (int s in (int[])[-1, 1]) { int e = s; Put(fine, new(d.Edge - .30f, E + .182f, .78f + e * .055f), 0, q => Sandal(q, .23f)); Put(fine, new(d.Edge - .30f, E + .182f, .42f + e * .040f), 0, q => Sandal(q, .135f)); }
    }

    private static void Rice(Maker m, bool full)
    {
        Bowl(m, Looks.Celadon, .068f, .058f, new(1.25f, 1.20f, .95f)); if (full) m.Sheet(Looks.Hemp, (u, v) => { float a = u * Tau, r = .060f * v; return new(Cos(a) * r, .050f + .046f * Sqrt(Max(0, 1 - v * v)) + .0035f * Dice((int)(u * 22) * 9 + (int)(v * 9), 8), Sin(a) * r); }, 22, 9, Vector3.UnitY, (u, v) => new(u * .3f, v * .1f), (u, v) => new(new Vector3(2.6f, 2.5f, 2.25f) * (.85f + .2f * Dice((int)(u * 22) * 9 + (int)(v * 9), 9)), 1));
        else m.Tube(Looks.Celadon, [.. Enumerable.Range(0, 30).Select(i => { float t = i / 29f, a = t * Tau * 2.3f, r = .021f * (1 - .8f * t); return new Vector3(Cos(a) * r, .020f + .014f * t, Sin(a) * r); })], t => .011f * (1 - .75f * t), new(1.7f, 1.1f, .62f), 9, null, 0, true);
    }
    private static readonly House Full = new("kume-bowl", (m, _, _) => Rice(m, true), .2f) { Casts = 1 }, Empty = new("kume-bowl-empty", (m, _, _) => Rice(m, false), .2f) { Casts = 1 };
    public static IEnumerable<Action> Parts() { foreach (var one in (House[])[Room.Home.House, Full, Empty]) yield return () => { while (one.Ahead()) { } }; }

    public static bool Shows(Canvas canvas, ProjectGame w) => Tokowa.Village[EarlyDoor.House_].Close(canvas.Eye) && (Room.Shows(canvas, w) || Tokowa.Opened(w) > .02f);
    private static float _slid = -1, _time;
    /// <summary>How far the leaf stands open. Hers moves as she pushes it, and that of a hunter as fast as a hand does.</summary>
    public static float Slid(Canvas canvas, ProjectGame w) { float step = Math.Clamp(canvas.Time - _time, 0, .1f) * 2.1f, goal = Tokowa.Opened(w); _time = canvas.Time; bool far = Vector3.Distance(canvas.Eye, Room.Home.At) > 20; return _slid = _slid < 0 || far ? goal : _slid < goal ? Min(goal, _slid + step) : Max(goal, _slid - step); }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        string state = State(w); if (state is "set" or "eaten" or "seen") { if (canvas.Sees(Spot, .3f, 60)) (state == "set" ? Full : Empty).Draw(canvas, Matrix4x4.CreateScale(1.25f) * Matrix4x4.CreateTranslation(Spot)); }
        if (!Shows(canvas, w)) return; if (state == "" && Here(w)) Full.Draw(canvas, Matrix4x4.CreateScale(1.15f) * Matrix4x4.CreateTranslation(Small) * Room.Home.Place);
        // The lamp beside the small quilt burns all night, and it is the only one in the house.
        bool dark = w.Hour is > 17.1f or < 6.4f; float glow = Homestead.Glow(canvas), t = canvas.Time; canvas.Lights.Add(LocalLight.Point(Room.On(Light + new Vector3(0, .42f, 0)), new Vector3(1, .54f, .24f) * (dark ? 1.7f : .16f * Math.Clamp(glow * 1.6f, .30f, 1)) * (1 + .05f * Sin(t * 9) + .03f * Sin(t * 21)), dark ? 9 : 4, true) with { Scatter = .2f, Falloff = 1.4f });
    }
    /// <summary>The bowl in the left hand.</summary>
    public static void Hand(Canvas canvas, ProjectGame w)
    {
        if (!Carries(w)) return; var right = Vector3.Normalize(Vector3.Cross(canvas.Front, Vector3.UnitY)); var up = Vector3.Cross(right, canvas.Front); var at = canvas.Eye + canvas.Front * .50f - right * .150f - up * (.196f + .003f * Sin(canvas.Time * 2.1f)); int first = canvas.Scene.Batches.Count;
        Full.Draw(canvas, Matrix4x4.CreateScale(.86f) * new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, -canvas.Front.X, -canvas.Front.Y, -canvas.Front.Z, 0, at.X, at.Y, at.Z, 1), RenderPass.Color); for (int i = first; i < canvas.Scene.Batches.Count; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { FirstPerson = true, Layers = 1 | Blade.Limbs.Layer };
    }
}
