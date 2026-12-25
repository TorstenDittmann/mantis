using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The wireless hut of the southern base, in chapter 5: two layers of boards on a frame, a stove, a bunk, and the set on its table under the chart. The mast
/// stands outside in the drift. Metres from the middle of its floor, X to the east and Z to the south, and heights from the snow.
/// </summary>
internal sealed class Hut : Place
{
    private const float Wide = 3, North = -3, South = 5, Floor = .3f, Eaves = 2.35f, Ridge = 3.35f, Door = .6f, DoorHigh = 2.25f, Top = Floor + .765f;
    /// <summary>The knob in the middle of the set, where a hand turns it.</summary>
    public static readonly Vector3 Dial = new Vector3(0, Top, -2.55f) + Receiver.Knob; private readonly Receiver _set = new();
    private static readonly Vector3 Lamp = new(-1.25f, 2.02f, -1.5f), Small = new(.80f, Top + .136f, -2.42f), Fire = new(2.2f, .75f, -2.1f);
    private static readonly Vector3 Deal = Maker.Tone(0x8f7552), Weather = Maker.Tone(0x8a7a66), Timber = Maker.Tone(0x7c6040), Paper = Maker.Tone(0xd8c9a4), Ink = Maker.Tone(0x1c1a22), Red = Maker.Tone(0x9c2a20), Wool = Maker.Tone(0x4a3a2c), Grey = Maker.Tone(0x5a5a54);
    private readonly Standing _inside = new(), _outside = new(); private bool _built; private float _dial = .5f, _signal; private long _tuned; private Vector3 _at;

    public override void Lay(World world, Level level)
    {
        _at = level.On(0, 0); void Box(Vector3 a, Vector3 b, Stuff stuff) => level.Box(_at + a, _at + b, stuff); const float T = .12f;
        Box(new(-Wide - T, -.3f, North - T), new(Wide + T, Floor, South + T), Stuff.Wood); Box(new(-Wide - T, Eaves + .3f, North - T), new(Wide + T, Ridge, South + T), Stuff.Wood); Box(new(-.8f, -.3f, South + T), new(.8f, .16f, South + .6f), Stuff.Wood);
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) { Box(new(MathF.Min(s * Wide, s * (Wide + T)), 0, North), new(MathF.Max(s * Wide, s * (Wide + T)), Ridge, South), Stuff.Wood); Box(new(MathF.Min(s * Door, s * (Wide + T)), 0, South), new(MathF.Max(s * Door, s * (Wide + T)), Ridge, South + T), Stuff.Wood); }
        Box(new(-Wide, 0, North - T), new(Wide, Ridge, North), Stuff.Wood); Box(new(-Door, DoorHigh, South), new(Door, Ridge, South + T), Stuff.Wood);
        Box(new(-1.0f, Floor, -2.95f), new(1.0f, Top, -2.1f), Stuff.Wood); Box(new(-2.98f, Floor, .7f), new(-2.05f, 1.0f, 2.8f), Stuff.Wood); Box(new(1.9f, Floor, -2.5f), new(2.55f, 1.0f, -1.8f), Stuff.Metal); Box(new(-2.9f, Floor, 3.15f), new(-1.85f, 1.45f, 3.95f), Stuff.Wood); foreach (var (at, half, _) in Stores()) Box(at - half with { Y = 0 }, at + half with { Y = half.Y * 2 }, Stuff.Wood);
        level.Zones.Add(new("cabin", _at + new Vector3(-Wide, -.2f, North), _at + new Vector3(Wide, Ridge, South), "cabin") { Shelter = 1, Warmer = 18 }); Planes.Lay(level, level.On(Stand.X, Stand.Y), 0, PlaneLook.Light);
    }
    /// <summary>Where the plane waits.</summary>
    public static readonly Vector2 Stand = new(30, 0);
    private static IEnumerable<(Vector3 At, Vector3 Half, string Thing)> Stores() => [(new(3.75f, 0, 1.2f), new(.48f, .355f, .36f), "crate"), (new(3.8f, 0, 2.3f), new(.48f, .355f, .36f), "chest"), (new(3.7f, .71f, 1.3f), new(.48f, .355f, .36f), "crate"), (new(3.8f, 0, 3.5f), new(.5f, .2f, .3f), "case")];

    // ---- Boards

    private readonly record struct Hole(float From, float To, float Low, float High);
    // Boards that lie one above the other, from one end of a wall to the other, as high as the roof lets them, with a hole for a door or a window.
    private static void Boards(Maker m, Func<float, float, Vector3> at, float from, float to, float low, Func<float, (float From, float To)> reach, float high, Hole? hole, Vector3 tone, int seed)
    {
        const float Each = .172f; int row = 0; for (float y = low; y < high - .02f; y += Each, row++)
        {
            float tall = MathF.Min(Each, high - y), middle = y + tall / 2; var (a, b) = reach(y + tall); (a, b) = (MathF.Max(a, from), MathF.Min(b, to)); if (b - a < .1f) continue; float joint = a + (b - a) * (.3f + .4f * Maker.Hash(row, seed));
            var spans = new List<(float, float)> { (a, joint - .002f), (joint + .002f, b) }; if (hole is { } h && middle > h.Low && middle < h.High) spans = [.. spans.SelectMany(s => ((float, float)[])[(s.Item1, MathF.Min(s.Item2, h.From)), (MathF.Max(s.Item1, h.To), s.Item2)]).Where(s => s.Item2 - s.Item1 > .03f)];
            foreach (var (p, q) in spans) { float bow = .004f * (Maker.Hash(row, seed + (int)(p * 9)) - .5f); m.Beam(Finish.Planks, at(p, middle + bow), at(q, middle - bow), .024f, tall - .005f, tone * (.62f + .42f * Maker.Hash(row + 40, seed + (int)(p * 7)))); }
        }
    }
    private static Matrix4x4 To(float x, float y, float z, float turn = 0) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, y, z);
    private static readonly Hole Pane = new(-1.0f, .1f, 1.55f, 2.15f), Way = new(-Door, Door, 0, DoorHigh);

    private static IEnumerable<(Maker Inside, Maker Outside)> Shell()
    {
        var inside = new Maker(); var outside = new Maker();
        (float, float) All(float y) => (-99, 99); (float, float) Gable(float y) { float half = y < Eaves ? 99 : Wide * (Ridge - y) / (Ridge - Eaves) + .06f; return (-half, half); }
        foreach (var (outer, off, tone, low) in ((bool, float, Vector3, float)[])[(false, 0, Deal, Floor), (true, .09f, Weather, -.15f)])
        {
            var m = outer ? outside : inside;
            Boards(m, (s, y) => new(-Wide - off, y, s), North - off, South + off, low, All, Eaves, null, tone, 3); Boards(m, (s, y) => new(Wide + off, y, s), North - off, South + off, low, All, Eaves, Pane, tone, 7);
            Boards(m, (s, y) => new(s, y, North - off), -Wide - off, Wide + off, low, Gable, Ridge, null, tone, 11); yield return (inside, outside); (inside, outside) = (new(), new()); m = outer ? outside : inside; Boards(m, (s, y) => new(s, y, South + off), -Wide - off, Wide + off, low, Gable, Ridge, Way, tone, 17); yield return (inside, outside); (inside, outside) = (new(), new());
        }
        // The frame: posts, plates, ties and rafters, and the boards of the floor and the roof.
        for (int i = 0; i <= 6; i++) { float z = North + .06f + i * (South - North - .12f) / 6; foreach (float s in (ReadOnlySpan<float>)[-1, 1]) { if (!(s > 0 && z > Pane.From - .05f && z < Pane.To + .05f)) inside.Beam(Finish.Timber, new(s * (Wide - .045f), Floor, z), new(s * (Wide - .045f), Eaves, z), .06f, .06f, Timber); inside.Beam(Finish.Timber, new(s * (Wide - .02f), Eaves + .01f, z), new(0, Ridge - .03f, z), .05f, .09f, Timber); } if (i % 2 == 1) inside.Beam(Finish.Timber, new(-Wide, Eaves + .02f, z), new(Wide, Eaves + .02f, z), .06f, .10f, Timber * .9f); }
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) { inside.Beam(Finish.Timber, new(s * (Wide - .05f), Eaves, North), new(s * (Wide - .05f), Eaves, South), .09f, .07f, Timber); foreach (float x in (ReadOnlySpan<float>)[1.2f, 2.2f]) { inside.Beam(Finish.Timber, new(s * x, Floor, North + .045f), new(s * x, Ridge - x / Wide - .06f, North + .045f), .06f, .06f, Timber); inside.Beam(Finish.Timber, new(s * x, Floor, South - .045f), new(s * x, Ridge - x / Wide - .06f, South - .045f), .06f, .06f, Timber); } }
        for (int i = 0; i < 30; i++) { float x = -Wide + .1f + i * .2f, joint = North + (South - North) * (.25f + .5f * Maker.Hash(i, 5)); inside.Beam(Finish.Planks, new(x, Floor - .016f, North), new(x, Floor - .016f, joint), .194f, .03f, Deal * (.42f + .25f * Maker.Hash(i, 8))).Beam(Finish.Planks, new(x, Floor - .016f, joint + .004f), new(x, Floor - .016f, South + .1f), .194f, .03f, Deal * (.42f + .25f * Maker.Hash(i, 9))); }
        float slope = MathF.Atan2(Ridge - Eaves, Wide); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) for (int i = 0; i < 18; i++) { float x = (i + .5f) * 3.42f / 18, y = Ridge + .055f - x * (Ridge - Eaves) / Wide; if (x < Wide + .05f) inside.Beam(Finish.Planks, new(s * x, y, North - .05f), new(s * x, y, South + .05f), .196f, .022f, Deal * (.5f + .3f * Maker.Hash(i, 12)), s * -slope); outside.Beam(Finish.Planks, new(s * x, y + .03f, North - .35f), new(s * x, y + .03f, South + .35f), .2f, .022f, Weather * (.6f + .3f * Maker.Hash(i, 13)), s * -slope); }
        // Boards along the slope close the gable, inside and outside.
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) foreach (float z in (ReadOnlySpan<float>)[North, South]) { float d = z < 0 ? 1 : -1; inside.Beam(Finish.Planks, new(s * (Wide + .05f), Eaves - .06f, z + d * .022f), new(s * -.02f, Ridge - .06f, z + d * .022f), .024f, .25f, Deal * .7f); outside.Beam(Finish.Planks, new(s * (Wide + .35f), Eaves - .13f, z - d * .115f), new(s * -.02f, Ridge - .02f, z - d * .115f), .024f, .24f, Weather * .7f); }
        yield return (inside, outside); (inside, outside) = (new(), new());
        // The frames of the door and the window, and a door that somebody has left open.
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) { inside.Beam(Finish.Timber, new(s * Door, Floor, South + .045f), new(s * Door, DoorHigh, South + .045f), .05f, .15f, Timber, MathF.PI / 2); inside.Beam(Finish.Timber, new(Wide + .045f, Pane.Low, s < 0 ? Pane.From : Pane.To), new(Wide + .045f, Pane.High, s < 0 ? Pane.From : Pane.To), .16f, .05f, Timber); }
        inside.Beam(Finish.Timber, new(-Door - .05f, DoorHigh, South + .045f), new(Door + .05f, DoorHigh, South + .045f), .15f, .05f, Timber); foreach (float y in (ReadOnlySpan<float>)[Pane.Low, Pane.High]) inside.Beam(Finish.Timber, new(Wide + .045f, y, Pane.From - .05f), new(Wide + .045f, y, Pane.To + .05f), .16f, .05f, Timber); float half = (Pane.From + Pane.To) / 2; inside.Beam(Finish.Timber, new(Wide + .04f, Pane.Low, half), new(Wide + .04f, Pane.High, half), .035f, .03f, Timber);
        inside.Add(Finish.Glass, Solid.Box(new(.004f, Pane.High - Pane.Low, Pane.To - Pane.From)), To(Wide + .05f, (Pane.Low + Pane.High) / 2, half), Vector3.One);
        var leaf = new Maker(); for (int i = 0; i < 7; i++) leaf.Beam(Finish.Planks, new(.085f + i * .168f, 0, 0), new(.085f + i * .168f, DoorHigh - Floor - .03f, 0), .163f, .028f, Weather * (.6f + .35f * Maker.Hash(i, 21))); foreach (float y in (ReadOnlySpan<float>)[.3f, 1.6f]) leaf.Beam(Finish.Timber, new(.03f, y, -.03f), new(1.15f, y, -.03f), .03f, .12f, Timber).Beam(Finish.Iron, new(-.02f, y, .02f), new(.5f, y, .02f), .006f, .035f, Grey); leaf.Beam(Finish.Timber, new(.1f, .34f, -.03f), new(1.1f, 1.56f, -.03f), .03f, .1f, Timber); outside.Join(leaf, To(-Door, Floor, South + .12f, -1.9f));
        outside.Beam(Finish.Planks, new(-.8f, .13f, South + .22f), new(.8f, .13f, South + .22f), .2f, .05f, Weather).Beam(Finish.Planks, new(-.8f, .13f, South + .44f), new(.8f, .13f, South + .44f), .2f, .05f, Weather * .9f);
        yield return (inside, outside);
    }

    // ---- What is in it

    private IEnumerable<Maker> Furnish()
    {
        foreach (var part in _set.Parts()) { var set = new Maker(); set.Join(part, To(0, Top, -2.55f)); yield return set; }
                var m = new Maker();
        m.Join(Wares.Table(.95f, .42f, .765f), To(0, Floor, -2.52f)).Join(Wares.Stool(), To(-1.35f, Floor, -1.95f, .5f)).Join(Wares.Mug(), To(-.82f, Top, -2.3f, 2)); yield return m; m = new(); LabTent.Hurricane(m, Matrix4x4.CreateTranslation(Lamp), 1); LabTent.Hurricane(m, Matrix4x4.CreateTranslation(Small), .8f); m.Beam(Finish.Iron, Lamp + new Vector3(0, .25f, 0), new(Lamp.X, Eaves, Lamp.Z), .006f, .006f, Grey);
        for (int i = 0; i < 3; i++) LabTent.Book(m, Matrix4x4.CreateFromYawPitchRoll(i * .4f + .2f, MathF.PI / 2, 0) * Matrix4x4.CreateTranslation(-.78f, Top + .02f + .036f * i, -2.72f), .035f, .22f, .15f, Maker.Tone(i % 2 == 0 ? 0x5a3a24 : 0x20304e));
        yield return m; m = new();
        // The sheets on which he has written the hours, and nothing behind them.
        for (int k = 0; k < 3; k++) { var q = Matrix4x4.CreateRotationY(.3f - .35f * k) * Matrix4x4.CreateTranslation(-.42f + .10f * k, Top + .002f + .0012f * k, -2.24f); m.Sheet(Finish.Paper, (u, v) => Vector3.Transform(new((v - .5f) * .15f, .003f * MathF.Pow(MathF.Abs(v * 2 - 1), 3), (u - .5f) * .21f), q), new(.21f, .15f), 6, 6, Paper); if (k == 2) for (int r = 0; r < 9; r++) m.Beam(Finish.Ink, Vector3.Transform(new(-.06f, .0045f, -.085f + r * .02f), q), Vector3.Transform(new(-.035f, .0045f, -.085f + r * .02f), q), .0012f, .0004f, Ink).Beam(Finish.Ink, Vector3.Transform(new(-.01f, .0045f, -.085f + r * .02f), q), Vector3.Transform(new(.05f - .02f * Maker.Hash(r, 3), .0045f, -.085f + r * .02f), q), .001f, .0004f, Ink); }
        yield return m; m = new();
        // The chart: the coast, the way that Lake flew, and a pin where he said that he was.
        Vector3 On(float x, float y, float lift = 0) => new(x, 1.86f + y, North + .022f + lift + .02f * MathF.Pow(MathF.Max(0, -y / .3f - .4f), 2)); m.Sheet(Finish.Paper, (u, v) => On((u - .5f) * .92f, (v - .5f) * .62f), new(.92f, .62f), 20, 20, Paper * .92f);
        void Pen(Vector2[] line, Vector3 tone, float thick) { for (int i = 0; i + 1 < line.Length; i++) { bool upright = line[i].X == line[i + 1].X; m.Beam(Finish.Ink, On(line[i].X, line[i].Y, .003f), On(line[i + 1].X, line[i + 1].Y, .003f), upright ? thick : .005f, upright ? .005f : thick, tone); } }
        var coast = new Vector2[34]; for (int i = 0; i < 34; i++) { float t = i / 33f; coast[i] = new(-.40f + .52f * t + .03f * MathF.Sin(t * 19) + .012f * MathF.Sin(t * 47), .26f - .42f * t * t + .04f * MathF.Sin(t * 13) + .012f * MathF.Sin(t * 61)); } Pen(coast, Ink, .0022f); for (int k = 1; k < 5; k++) { Pen([new(-.44f, -.3f + k * .12f), new(.44f, -.3f + k * .12f)], Ink * 3, .0015f); Pen([new(-.44f + k * .176f, -.29f), new(-.44f + k * .176f, .29f)], Ink * 3, .0015f); } Pen([new(.30f, -.20f), new(.12f, -.06f), new(-.10f, .02f), new(-.31f, .04f)], Red, .003f); foreach (var p in (Vector2[])[new(.30f, -.20f), new(-.31f, .04f)]) m.Add(Finish.Brass, Solid.Sphere(.008f, 12, 8), Matrix4x4.CreateTranslation(On(p.X, p.Y, .008f)), Maker.Tone(0xb0883c));
        yield return m; m = new();
        // Two bunks with blankets as they were thrown back this morning.
        foreach (float y in (ReadOnlySpan<float>)[.72f, 1.62f])
        {
            foreach (float x in (ReadOnlySpan<float>)[-2.94f, -2.08f]) m.Beam(Finish.Timber, new(x, y, .72f), new(x, y, 2.78f), .04f, .12f, Timber); foreach (float z in (ReadOnlySpan<float>)[.72f, 2.78f]) m.Beam(Finish.Timber, new(-2.96f, y, z), new(-2.06f, y, z), .04f, .12f, Timber); int seed = (int)(y * 7);
            m.Sheet(Finish.Fur, (u, v) => { float z = .74f + u * 2.02f, x = -2.92f + v * .82f, fold = .035f * MathF.Sin(x * 11 + 2.2f * MathF.Sin(z * 3 + seed)) + .025f * MathF.Sin(z * 9 + x * 6 + seed), heap = .16f * MathF.Exp(-MathF.Pow((z - 1.5f - .3f * x - .7f) * 3, 2)); return new(x, y + .07f + .05f * MathF.Sin(v * MathF.PI) + fold * .6f + heap * (.7f + .5f * MathF.Sin(x * 9)), z); }, new(2, .82f), 60, 28, seed % 2 == 0 ? Wool : Grey);
        }
        foreach (float z in (ReadOnlySpan<float>)[.70f, 2.80f]) m.Beam(Finish.Timber, new(-2.06f, Floor, z), new(-2.06f, 1.95f, z), .06f, .06f, Timber); m.Add(Finish.Canvas, Solid.Capsule(.09f, .42f, 16, 8), Matrix4x4.CreateRotationZ(MathF.PI / 2) * To(-2.5f, .86f, 2.55f), Paper * .8f);
        var stove = new Maker(); LabTent.Stove(stove); m.Join(stove, Matrix4x4.CreateTranslation(-1.62f, 0, 2.25f) * Matrix4x4.CreateRotationY(-.6f) * Matrix4x4.CreateTranslation(2.22f, Floor, -2.15f));
        yield return m; m = new();
        // A shelf with what a winter needs, and coats beside the door.
        foreach (float y in (ReadOnlySpan<float>)[1.25f, 1.62f]) { m.Beam(Finish.Planks, new(2.83f, y, 1.0f), new(2.83f, y, 3.2f), .24f, .025f, Deal * .7f); for (int i = 0; i < 9; i++) { float z = 1.15f + i * .23f, h = Maker.Hash(i, (int)(y * 10)); if (h < .2f) continue; if (h < .5f) LabTent.Book(m, Matrix4x4.CreateRotationY(MathF.PI / 2) * To(2.83f, y + .125f, z), .04f, .22f, .15f, Maker.Tone(h < .35f ? 0x5a2a22 : 0x2c3a34)); else m.Add(Finish.Steel, Solid.Turned([new(.002f, 0), new(.048f, 0), new(.05f, .004f), new(.05f, .11f), new(.048f, .114f), new(.002f, .112f)], 28), To(2.83f, y + .013f, z), Maker.Tone(h < .75f ? 0x9c4a30 : 0xa8a090)); } }
        for (int i = 0; i < 3; i++) { float x = 1.05f + i * .55f; int seed = i * 5; m.Beam(Finish.Timber, new(x, 1.98f, South), new(x, 2.01f, South - .12f), .022f, .022f, Timber).Sheet(i == 1 ? Finish.Canvas : Finish.Fur, (u, v) => { float a = (.5f - u) * 2, y = 2.0f - v * 1.05f, w = .06f + .17f * MathF.Pow(v, .4f); return new(x + a * w, y - .05f * a * a * (1 - v), South - .07f - .10f * MathF.Sqrt(MathF.Max(0, 1 - a * a)) - .02f * MathF.Sin(a * 8 + seed) * v); }, new(.5f, 1.05f), 28, 30, i == 1 ? Paper * .6f : i == 0 ? Wool : Grey); }
        yield return m; m = new();
        // A line over the stove with what has to dry, skis in the corner, and boxes that are still full.
        Vector3 one = new(.9f, 2.22f, -1.2f), two = new(2.95f, 2.2f, -.95f); m.Rope(one, two, .07f, .004f); for (int i = 0; i < 6; i++) { float k = .12f + i * .15f; var on = Vector3.Lerp(one, two, k) - new Vector3(0, .07f * 4 * k * (1 - k), 0); int seed = i; float tall = i % 3 == 2 ? .20f : .34f, broad = i % 3 == 2 ? .055f : .045f; m.Sheet(Finish.Fur, (u, v) => { float a = u * MathF.Tau, w = broad * (1 + .25f * MathF.Sin(v * 3)) * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(v, 6))); return on + new Vector3(MathF.Cos(a) * w + .03f * v * v * (seed % 2), -v * tall, MathF.Sin(a) * w * .45f); }, new(.3f, tall), 18, 14, i % 3 == 0 ? Paper * .55f : i % 3 == 1 ? Red * .5f : Wool); }
        for (int i = 0; i < 4; i++) m.Beam(Finish.Planks, new(-2.75f + i * .13f, Floor, 4.72f), new(-2.86f + i * .13f, 2.45f, 4.90f), .08f, .018f, Deal * (.7f + .1f * i));
        m.Join(Wares.Of("crate", new(.48f, .355f, .36f), 41), To(-2.35f, Floor, 3.55f, .05f)).Join(Wares.Of("chest", new(.40f, .24f, .28f), 43), To(-2.38f, Floor + .71f, 3.55f, -.12f)).Join(Wares.Tin(8), To(2.65f, Floor, 3.75f, .3f)).Join(Wares.Tin(9), To(2.62f, Floor, 4.15f, .9f));
        m.Bank(new(-.55f, Floor + .03f, South - .1f), new(.55f, Floor + .03f, South - .1f), .07f, .3f, 4);
        yield return m;
    }

    // Snow that leans against a wall from outside. It lies to the left of the way from one point to the other.
    private static void Drift(Maker m, Vector3 from, Vector3 to, float high, float wide, int seed)
    {
        var way = to - from; float length = way.Length(); way /= length; var side = Vector3.Cross(Vector3.UnitY, way);
        m.Sheet(Finish.Snow, (u, v) => { float s = u * length, end = MathF.Sqrt(Math.Clamp(MathF.Min(u, 1 - u) * length / 1.8f, 0, 1)), out_ = v * wide * (.8f + .3f * Aloft.Noise(s * .7f, seed, 2)), lump = 1 + .22f * Aloft.Noise(s * .32f, seed, v) + .035f * Aloft.Noise(s * 1.9f, seed, v * 4); return from + way * s + side * out_ + new Vector3(0, high * lump * end * MathF.Pow(1 - v, 1.7f) - .10f, 0); }, new(length, wide), (int)(length / .12f), 22, Vector3.One);
    }
    private static IEnumerable<Maker> Yard()
    {
        var m = new Maker();
        // Snow on the roof, deeper on the side away from the wind, and drifts against the walls.
        m.Sheet(Finish.Snow, (u, v) => { float x = (v - .5f) * 6.9f, z = North - .38f + u * (South - North + .76f), edge = MathF.Min(1, MathF.Min(MathF.Min(u, 1 - u) * 14, MathF.Min(v, 1 - v) * 12)); return new(x, Ridge + .10f - MathF.Abs(x) * (Ridge - Eaves) / Wide + MathF.Sqrt(edge) * (.10f + .08f * v + .05f * Aloft.Noise(x * .8f, 3, z * .6f) + .02f * Aloft.Noise(x * 3, 5, z * 3)) - .02f, z); }, new(8.7f, 6.9f), 60, 60, Vector3.One);
        Drift(m, new(-Wide - .1f, 0, South + .5f), new(-Wide - .1f, 0, North - 1.2f), 1.25f, 2.6f, 5); Drift(m, new(-Wide - .9f, 0, North - .1f), new(Wide + 1.1f, 0, North - .1f), 1.5f, 3.0f, 9); Drift(m, new(Wide + .1f, 0, North - .9f), new(Wide + .1f, 0, .5f), .8f, 1.5f, 12); Drift(m, new(-Door - .35f, 0, South + .1f), new(-Wide - .8f, 0, South + .1f), .7f, 1.3f, 14); Drift(m, new(Wide + .5f, 0, South + .1f), new(Door + .5f, 0, South + .1f), .35f, .9f, 15);
        foreach (var (at, half, thing) in Stores()) m.Join(Wares.Of(thing, half, (int)(at.Z * 31)), To(at.X, at.Y, at.Z)); m.Join(Wares.Tin(4), To(4.7f, 0, 2.0f, .4f)).Join(Wares.Tin(6), To(4.75f, 0, 2.5f, 1.1f)).Join(Wares.Spade(), Matrix4x4.CreateRotationZ(-1.35f) * To(1.5f, .60f, South + .28f, 1.4f));
        yield return m; m = new();
        // Two masts and the wire between them, from which a line comes down to the set. The gale has bent the first one.
        Vector3 a = new(-4.6f, 0, -4.4f), b = new(-5.2f, 0, 17), top = new(-4.1f, 8.8f, -4.2f), far = new(-5.2f, 8.4f, 17); m.Beam(Finish.Timber, a - new Vector3(0, .4f, 0), top, .11f, .11f, Timber).Beam(Finish.Timber, b - new Vector3(0, .4f, 0), far, .11f, .11f, Timber).Rope(top, far, .7f, .006f, 0x302820).Rope(top - new Vector3(0, .1f, 0), new(-.6f, Ridge - .2f, North - .1f), .3f, .006f, 0x302820);
        foreach (var (foot, head) in ((Vector3, Vector3)[])[(a, top), (b, far)]) foreach (var way in (ReadOnlySpan<Vector3>)[new(-3.4f, 0, 1.5f), new(1.4f, 0, -3.6f), new(-1.5f, 0, -3.3f)]) m.Rope(head - new Vector3(0, 1, 0), foot + way, .1f, .009f).Beam(Finish.Timber, foot + way - new Vector3(0, .1f, 0), foot + way * 1.03f + new Vector3(0, .3f, 0), .04f, .04f, Timber);
        yield return m;
    }

    // ---- The picture

    public override IEnumerable<float> Load(World world)
    {
        // A finish at a time, then a part at a time.
        foreach (var finish in Enum.GetValues<Finish>()) if (finish is not (Finish.Ink or Finish.Flesh or Finish.Glass or Finish.Wet or Finish.Dark or Finish.Flame or Finish.Spirit)) { CampLook.Of(finish, false, true); yield return .1f; CampLook.Of(finish, false); yield return .2f; }
        Instance[] here = [new(Matrix4x4.CreateTranslation(_at), Vector4.One)]; int part = 0; foreach (var (a, b) in Shell()) { yield return .4f; _inside.Add($"hut-{++part}", a.Done(false, inside: true), here); yield return .45f; _outside.Add($"walls-{part}", b.Done(false), here); yield return .5f; }
        foreach (var m in Furnish()) { yield return .6f; _inside.Add($"things-{++part}", m.Done(false, inside: true), here); yield return .65f; } foreach (var m in Yard()) { yield return .8f; _outside.Add($"yard-{++part}", m.Done(false), here); yield return .85f; } _set.Make(); _built = true; yield return 1;
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        float far = Vector3.Distance(sight.Eye, _at); if (far > 900) return; if (!_built) foreach (float _ in Load(world)) { }
        _outside.AppendTo(scene); if (far < 90) _inside.AppendTo(scene); if (far > 45) return; var tune = world.Role as Tune; if (tune != null) (_dial, _signal, _tuned) = (tune.Dial, tune.Signal, world.Tick); float dial = tune == null ? _dial : float.Lerp(tune.Before.Dial, _dial, sight.Blend), signal = tune == null ? _signal * MathF.Pow(.95f, world.Tick - 1 + sight.Blend - _tuned) : float.Lerp(tune.Before.Signal, _signal, sight.Blend); _set.Draw(scene, _at + new Vector3(0, Top, -2.55f), dial, signal, sight.Seconds);
        float t = sight.Seconds, a = 1 + .035f * MathF.Sin(t * 9) + .03f * MathF.Sin(t * 23), b = 1 + .05f * MathF.Sin(t * 7 + 2) + .04f * MathF.Sin(t * 19 + 1), c = 1 + .16f * MathF.Sin(t * 5) + .1f * MathF.Sin(t * 13 + 3);
        sight.Lights.Add(LocalLight.Point(_at + Lamp, new Vector3(1, .60f, .27f) * (6 * a), 9, shadows: true)); sight.Lights.Add(LocalLight.Point(_at + Small + new Vector3(0, .015f, 0), new Vector3(1, .57f, .24f) * (2.2f * b), 5, shadows: true)); sight.Lights.Add(LocalLight.Point(_at + Fire + new Vector3(-.3f, 0, .2f), new Vector3(1, .30f, .08f) * (1.6f * c), 4));
        // The day at the window and in the door, and what the boards send back.
        sight.Lights.Add(LocalLight.Point(_at + new Vector3(2.75f, 1.85f, -.45f), new Vector3(.62f, .80f, 1) * 1.5f, 4)); sight.Lights.Add(LocalLight.Point(_at + new Vector3(0, 1.4f, 4.7f), new Vector3(.62f, .80f, 1) * 2.2f, 5)); sight.Lights.Add(LocalLight.Point(_at + new Vector3(.6f, 1.5f, -.2f), new Vector3(1, .66f, .38f) * (1.1f * a), 5.5f));
    }
}
