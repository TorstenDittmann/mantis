using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Yokai.PaperHouse;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>The house to let as one sees it: the shell, the room, the windows of paper with what looks out of them, and the stones on the board.</summary>
internal static class PaperPicture
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly); private const int Many = Doors_ * Cells * Rows;
    private sealed class Seen { public float Time = -1, Slid, Hands; public Vector3 Held; public readonly float[] Open = new float[Many]; public readonly Vector2[] Gaze = new Vector2[Many]; public readonly Instance[] Panes = new Instance[Many]; public readonly List<Instance> Black = [], White = []; }
    private static readonly ConditionalWeakTable<ProjectGame, Seen> Games = [];
    private static float Dice(int k) => Maker.Dice(k, 5400);

    // A window with a hole writes no depth, or one would see the sky through it.
    private static readonly Lazy<Mesh> Pane = new(() => Window(null)), Rent = new(() => Window(false));
    private static Mesh Window(bool? depth) => new Mesh([new(new(-.5f, -.5f, 0), Vector3.UnitZ, Vector4.One, new(-.106f, -.117f)), new(new(.5f, -.5f, 0), Vector3.UnitZ, Vector4.One, new(.106f, -.117f)), new(new(.5f, .5f, 0), Vector3.UnitZ, Vector4.One, new(.106f, .117f)), new(new(-.5f, .5f, 0), Vector3.UnitZ, Vector4.One, new(-.106f, .117f))], [0, 1, 2, 0, 2, 3])
        { Shading = Files.Surface("yokai_papereye").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f) { Translucency = default }, new MaterialState { Blend = MaterialBlend.Opaque, DepthWrite = depth, Cull = MaterialCull.None }) };
    private static Mesh Lens(Vector3 color, float rough) { Vector2[] cut = [new(0, 0), new(.0060f, .0006f), new(.0098f, .0030f), new(.0104f, .0043f), new(.0098f, .0056f), new(.0060f, .0080f), new(0, .0086f)]; var m = new Maker(); m.Turned(new Look("ash", default) { Plain = new(new(color, 1), 0, rough) }, default, cut, null, 16); return m.Done(false, false)[0]; }
    private static readonly Lazy<(Mesh Black, Mesh White, Mesh Mark)> Lenses = new(() => { var m = new Maker(); m.Turned(new Look("ash", default) { Plain = new(new(.23f, .115f, .040f, 1), 0, .42f) }, default, [new(0, .00012f), new(.0098f, .00012f), new(.0104f, 0)], null, 22); return (Lens(new(.012f, .012f, .014f), .38f), Lens(new(.70f, .66f, .57f), .27f), m.Done(false, false)[0]); });

    /// <summary>One leaf of the door on the turntable, torn at one corner, with all its eyes open. The scroll is painted from it.</summary>
    internal static void Leaf(Canvas canvas)
    {
        Wood.Draw(canvas, Matrix4x4.Identity); var panes = new List<Instance>(); for (int x = 0; x < 3; x++) for (int y = 0; y < 5; y++) { int k = y * 3 + x + 3; panes.Add(new(Matrix4x4.CreateScale(.226f, .250f, 1) * Matrix4x4.CreateTranslation((x - 1) * .236f, .42f + y * .260f, 0), new(k % 7 == 2 ? .25f : .8f + .2f * Dice(k), .55f - .2f * Dice(k + 3), -.35f, k))); }
        canvas.Scene.Batches.Add(new(Pane.Value, [.. panes]) { Id = "let-leaf" });
    }
    private static readonly House Wood = new("paper-leaf", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Hinoki, new(s * .372f, .02f, 0), new(s * .372f, 1.62f, 0), .034f, .030f, Vector3.UnitX); foreach (float y in (float[])[.036f, .280f, 1.604f]) m.Timber(Looks.Hinoki, new(-.372f, y, 0), new(.372f, y, 0), .034f, .030f, Vector3.UnitY); m.Box(Looks.Hinoki, new(.72f, .24f, .010f), new Vector3(0, .158f, 0), null, .002f);
        foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Hinoki, new(s * .118f, .29f, .006f), new(s * .118f, 1.60f, .006f), .010f, .014f, Vector3.UnitX); for (int i = 1; i < 5; i++) m.Timber(Looks.Hinoki, new(-.36f, .290f + i * .260f, .006f), new(.36f, .290f + i * .260f, .006f), .010f, .014f, Vector3.UnitY);
    }, .3f);

    /// <summary>In pieces, while one is still far away.</summary>
    public static IEnumerable<Action> Parts() { foreach (var house in PaperHouse.All) yield return () => { while (house.Ahead()) { } }; yield return () => { _ = Pane.Value; _ = Rent.Value; _ = Lenses.Value; }; yield return () => PaperEyes.After(PaperEyes.Whole_); }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Home.At); if (far > 300) return; var s = Games.GetValue(w, _ => new()); float dt = s.Time < 0 ? 9 : Math.Clamp(canvas.Time - s.Time, 0, .1f); s.Time = canvas.Time; var at = Home.Place;
        Shell.Draw(canvas, at); if (far > 60) return; float wish = PaperEyes.Slid(w) ? .78f : 0; s.Slid += Math.Clamp(wish - s.Slid, -1.5f * dt, 1.5f * dt); Slide.Draw(canvas, Matrix4x4.CreateTranslation(s.Slid, 0, 0) * at, RenderPass.Both, true); if (Shows(canvas, w)) Inside(canvas, w, s, dt, at);
    }
    /// <summary>The room, for whoever draws rooms. False when nobody can see into it.</summary>
    public static bool Room(Canvas canvas, ProjectGame w) { if (Vector3.Distance(canvas.Eye, Home.At) > 60 || !Shows(canvas, w)) return false; PaperHouse.Draw(canvas, w); return true; }

    private static void Inside(Canvas canvas, ProjectGame w, Seen s, float dt, Matrix4x4 at)
    {
        var n = PaperEyes.Of(w); float open = float.Lerp(n.OpenBefore, n.Open, canvas.Blend), t = canvas.Time; var gaze = Vector3.Lerp(n.GazeBefore, n.Gaze, canvas.Blend); string doors = PaperEyes.Doors(w); int torn = PaperEyes.Number(w, "let.torn"); bool board = n.Mood is not (Eyes_.Beholds or Eyes_.Dark or Eyes_.Wakes); int k = 0;
        for (int leaf = 0; leaf < Doors_; leaf++) for (int x = 0; x < Cells; x++) for (int y = 0; y < Rows; y++, k++)
                {
                    var (corner, size) = Cell(leaf, x, y); var middle = corner + new Vector3(size / 2, 0); float order = Dice(k + 40), own = Dice(k), state = 0; char did = doors[leaf]; bool hole = Dice(k + 200) < .035f + .05f * torn;
                    if (did == 'p') state = 3000; else if (did == 'c' && Abs(x - (2.6f - y * .42f)) < .75f) state = 2000; else if (hole) state = 1000;
                    // One is the first, near the middle, and after each mistake there are more of them.
                    float near = Vector2.Distance(new(middle.X + .35f, middle.Y - 1.4f), default), turn = k == 57 ? 0 : .22f + .45f * order + .10f * near, share = .34f + .16f * torn, mine = Dice(k + 80) + .22f * (near - .8f) < share || k == 57 ? 1 : 0;
                    if (n.Mood is Eyes_.Beholds or Eyes_.Dark || n.Mood == Eyes_.Rushes) mine = 1; if (did == 'c') mine = 0; float wake = n.Mood == Eyes_.Wakes ? Math.Clamp((n.Ticks / 420f - turn) * 7, 0, 1) : 1;
                    float blink = (t * (.11f + .10f * own) + own * 9) % 1 * (1 / (.11f + .10f * own)); blink = blink < .20f && n.Mood is not (Eyes_.Beholds or Eyes_.Stares or Eyes_.Winces) ? Abs(blink - .10f) / .10f : 1; float want = open * mine * wake * (.86f + .28f * own) * blink; s.Open[k] += Math.Clamp(want - s.Open[k], -11 * dt, 5.5f * dt);
                    // The board is small and far away for them, so they show more than they would have to. Now and then one looks aside, unless it matters.
                    var to = gaze - middle; if (board) to += (gaze - PaperHouse.Point(9, 9)) * 5; var way = Vector3.Normalize(to); float still = Math.Clamp(1 - n.Warm * 1.2f, 0, 1), dart = still * (Dice((int)(t * (.7f + own)) + k * 31) > .86f ? 1 : 0); var g = new Vector2(way.X * 1.5f, way.Y * 1.5f + (board ? .35f : 0)) + dart * new Vector2(Dice(k + (int)(t * 1.3f)) - .5f, Dice(k + 9 + (int)(t * 1.3f)) - .5f) * 1.3f; if (g.Length() > 1) g /= g.Length();
                    s.Gaze[k] += (g - s.Gaze[k]) * Min(1, dt * (14 + 14 * own)); s.Panes[k] = new(Matrix4x4.CreateScale(size.X, size.Y, 1) * Matrix4x4.CreateTranslation(middle) * at, new(Math.Clamp(s.Open[k], 0, 1), s.Gaze[k].X, s.Gaze[k].Y, state + k));
                }
        canvas.Scene.Batches.Add(new(Pane.Value, [.. s.Panes.Where(q => q.Color.W is < 1000 or >= 3000)]) { Id = "let-panes" }); Instance[] rent = [.. s.Panes.Where(q => q.Color.W is >= 1000 and < 3000)]; if (rent.Length > 0) canvas.Scene.Batches.Add(new(Rent.Value, rent) { Id = "let-rent" }); Stones(canvas, w, n, s, dt, at);
    }

    private static void Stones(Canvas canvas, ProjectGame w, PaperEyes.Now n, Seen s, float dt, Matrix4x4 at)
    {
        s.Black.Clear(); s.White.Clear(); var (black, white, mark) = Lenses.Value; Matrix4x4 Lies(Vector3 p, int k, float tip = 0) => Matrix4x4.CreateRotationX(tip) * Matrix4x4.CreateRotationY(k * 1.7f) * Matrix4x4.CreateTranslation(p + new Vector3((Dice(k + 500) - .5f) * .0022f, 0, (Dice(k + 900) - .5f) * .0022f)) * at;
        var all = PaperEyes.Stones(w); for (int k = 0; k < 361; k++) if (all[k] != 0 && !(n.Flies is { } f && f.X == k % 19 && f.Y == k / 19)) (all[k] == 1 ? s.Black : s.White).Add(new(Lies(PaperHouse.Point(k % 19, k / 19, .0003f), k), Vector4.One));
        // A stone that comes: it rises out of the bowl, and falls the last bit.
        if (n.Flies is { } fly) { float all_ = fly.From.Y > F + .2f ? 24 : 46, u = Math.Clamp(1 - (n.Fly - canvas.Blend) / all_, 0, 1), e = u * u * (3 - 2 * u); var end = PaperHouse.Point(fly.X, fly.Y, .0003f); var p = Vector3.Lerp(fly.From, end, e) + new Vector3(0, .13f * Sin(PI * Pow(u, .8f)), 0); (fly.White ? s.White : s.Black).Add(new(Lies(p, fly.Y * 19 + fly.X, .5f * Sin(PI * u)), Vector4.One)); }
        else if (n.Swept is { } off && n.Mood == Eyes_.Winces) { float u = Math.Clamp((n.Ticks + canvas.Blend - 26) / 24f, 0, 1); var p = PaperHouse.Point(off.X, off.Y, .0003f); p = Vector3.Lerp(p, Mine + new Vector3(.06f, .10f, -.10f), u) + new Vector3(0, .05f * Sin(PI * u), 0); if (u < 1) (n.Was == Eyes_.Stares && PaperEyes.Laid(w) >= PaperEyes.Turn && false ? s.White : s.Black).Add(new(Lies(p, 7, u * 9), Vector4.One)); }
        bool holds = n.Points && n.Fly == 0 && w.Hunter.Seated && (n.Mood == Eyes_.Seeks || n.Mood == Eyes_.Stares && n.Holds); s.Hands += Math.Clamp((holds ? 1 : 0) - s.Hands, -5 * dt, 5 * dt); if (holds) { var aim = PaperHouse.Point(n.Cursor.X, n.Cursor.Y); s.Held = s.Hands < .05f ? aim : Vector3.Lerp(s.Held, aim, 1 - Exp(-22 * dt)); } if (s.Hands > .02f) (n.Holds ? s.White : s.Black).Add(new(Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateTranslation(s.Held + new Vector3(0, .016f + .05f * (1 - s.Hands), 0)) * at, Vector4.One));
        canvas.Scene.Batches.Add(new(black, [.. s.Black]) { Id = "let-black" }); canvas.Scene.Batches.Add(new(white, [.. s.White]) { Id = "let-white" });
        // The clean spot where the stone lay before somebody pushed it.
        if (!PaperEyes.Back(w) && w.Fact("hunt.let") != "settled") canvas.Scene.Batches.Add(new(mark, [new(Matrix4x4.CreateTranslation(PaperHouse.Point(PaperEyes.True.X, PaperEyes.True.Y, .0001f)) * at, Vector4.One)]) { Id = "let-mark", Passes = RenderPass.Color });
    }
}
