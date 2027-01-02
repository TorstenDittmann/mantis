using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Great;

/// <summary>
/// What one sees when a beast is bound. While the knot is tied the left hand throws a scroll open and ink gathers on it. Then the
/// beast loses its depth like a thing that was only painted, goes into the paper and is a picture, and the paper rolls itself up.
/// It follows from <see cref="ProjectGame.Bound"/> and <see cref="ProjectGame.Pictures"/>, so every contract that binds a foe has it. Whoever draws
/// somebody who is no foe calls <see cref="Keep(Canvas, ProjectGame, object, IReadOnlyList{ValueTuple{Vector3, float}}, int)"/>. An offer whose name ends with ".bind" needs no knot.
/// The way back is <see cref="LetOut"/>: the same scroll opens, and the picture comes out of it and is a beast again, but one of ink.
/// </summary>
internal static class Binding
{
    /// <summary>In how many ticks the beast is flat, is in the paper, and when the paper rolls up. And how long it takes to open.</summary>
    public const int Flat = 16, In = 54, Rolls = 104, Opens = 26;
    private const float Wide = .40f, Tall = .58f, Held = .46f;

    private sealed class Now { public int Had = -1, Since, Before; public bool Runs, Asked; public float Out, Was, Bound, Blot, BlotWas; }
    private sealed record Kept(object Who, long Tick, Batch[] All, Vector3 Middle, Vector2 Size, Vector3 Eye);
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static readonly ConditionalWeakTable<ProjectGame, List<Kept>> Seen = [];

    private static Vector3 Hand(ProjectGame w) => w.Hunter.Eyes + Exact.Scale(w.Hunter.Ahead, .45f) - new Vector3(0, .1f, 0);

    public static void Tick(ProjectGame w)
    {
        var n = Games.GetOrCreateValue(w); (n.Was, n.BlotWas, n.Before) = (n.Out, n.Blot, n.Since);
        if (n.Runs)
        {
            n.Since++; if (n.Since == 10) w.Cue("scroll-ink", Hand(w)); if (n.Since == Rolls) w.Cue("scroll-close", Hand(w)); if (n.Since > Rolls + Opens + 2) n.Runs = false;
        }
        // Whoever unrolls it without a knot finds it still closed. Then it opens first, and the beast waits.
        if (n.Had >= 0 && w.Pictures > n.Had && (n.Bound > .9f || n.Asked)) { n.Runs = true; n.Since = n.Before = n.Out > .9f ? 0 : -Opens; if (n.Since < 0) w.Cue("scroll-open", Hand(w)); }
        bool was = n.Out > 0, out_ = w.Bound > 0 || n.Runs && n.Since < Rolls; int called = LetOut.Tick(w);
        if (!n.Runs && w.Bound > 0 && n.Bound <= 0) { if (n.Out < .5f) w.Cue("scroll-open", Hand(w)); w.Cue("scroll-knot", Hand(w)); } if (!n.Runs && w.Bound <= 0 && n.Bound > 0) w.Cue("scroll-close", Hand(w), .8f);
        // Whoever lets somebody out is in a fight and has less time.
        bool calls = called is >= 0 and < LetOut.Rolls; n.Out = Math.Clamp(n.Out + (calls ? 1f / 13 : out_ ? 1f / Opens : called >= 0 ? -1f / 14 : -1f / Opens), 0, 1); n.Blot = n.Runs ? MathF.Max(n.Blot, .25f) : w.Bound > 0 ? w.Bound : MathF.Max(0, n.Blot - .08f); if (n.Out <= 0) n.Blot = 0;
        (n.Had, n.Bound, n.Asked) = (w.Pictures, w.Bound, w.Offer?.Id.EndsWith(".bind") == true);
    }

    /// <summary>Call it right after a foe was drawn. While a knot is being tied, their picture is kept, because whoever is bound is gone at once.</summary>
    /// <param name="first">The first of the batches they are made of.</param>
    public static void Keep(Canvas canvas, ProjectGame w, Foe foe, int first)
    {
        if (foe.Body.Length == 0 || !Wants(w, out _)) return;
        var corners = new List<(Vector3, float)>(); foreach (var bone in foe.Body) { corners.Add((bone.A, bone.Radius + .05f)); corners.Add((bone.B, bone.Radius + .05f)); }
        // A mane or a hat stands above the bones.
        corners.Add((foe.Head + new Vector3(0, .12f * MathF.Max(0, foe.Head.Y - foe.Feet.Y), 0), .2f)); Keep(canvas, w, foe, corners, first);
    }
    /// <summary>It is on its way into the paper, and whoever draws it no longer does.</summary>
    public static bool Takes(ProjectGame w, object who) => Games.TryGetValue(w, out var n) && n.Runs && Seen.TryGetValue(w, out var all) && all.MinBy(k => Exact.Far(k.Middle, w.Hunter.Feet))?.Who == who;
    private static bool Wants(ProjectGame w, out Now? n) => Games.TryGetValue(w, out n) && !n.Runs && (w.Bound > 0 || n.Asked);

    /// <summary>The same for somebody who is no foe, with points on them and how far the body reaches around each.</summary>
    public static void Keep(Canvas canvas, ProjectGame w, object who, IReadOnlyList<(Vector3 At, float Wide)> body, int first)
    {
        if (!Wants(w, out _)) return; var all = Seen.GetOrCreateValue(w); all.RemoveAll(k => k.Who == who || k.Tick < w.Tick - 5); var middle = Vector3.Zero; foreach (var (at, _) in body) middle += at / body.Count; if (Exact.Far(middle, w.Hunter.Feet) > 9) return;
        var drawn = new List<Batch>(); for (int i = first; i < canvas.Scene.Batches.Count; i++) { var b = canvas.Scene.Batches[i]; if (!b.FirstPerson && (b.Passes & RenderPass.Color) != 0 && b.Id != "ink" && b.Instances.Length is > 0 and < 400) drawn.Add(b with { Passes = b.Passes & RenderPass.Color }); }
        // Only as wide as it looks from here.
        var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, (canvas.Eye - middle) with { Y = 0 } + new Vector3(0, 0, .0001f))); Vector2 low = new(1e9f), high = new(-1e9f);
        foreach (var (at, wide) in body) { var seen = new Vector2(Vector3.Dot(at - middle, side), at.Y - middle.Y); low = Vector2.Min(low, seen - new Vector2(wide)); high = Vector2.Max(high, seen + new Vector2(wide)); }
        var off = (low + high) / 2; all.Add(new(who, w.Tick, [.. drawn], middle + side * off.X + Vector3.UnitY * off.Y, high - low, canvas.Eye));
    }

    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    // In the space of the eyes, where -Z is ahead: the end of the rod that the left hand holds, and where the rod points. First the hand comes up, and then the paper falls open.
    private static (Vector3 Grip, Vector3 Way, float Free, float Open)? Held_(ProjectGame w, float blend, float time)
    {
        if (!Games.TryGetValue(w, out var n) || MathF.Max(n.Out, n.Was) <= 0) return null; float out_ = float.Lerp(n.Was, n.Out, blend), free = Smooth(out_ * 2.3f), open = Smooth((out_ - .30f) / .70f);
        // The arm gives a little when the paper has run out.
        float jerk = MathF.Exp(-MathF.Abs(out_ - .9f) * 14) * (n.Out > n.Was ? 1 : 0); return (new(-.285f + .003f * MathF.Sin(time * 1.3f), .085f + .004f * MathF.Sin(time * 1.9f) - .018f * jerk, -.43f), Vector3.Normalize(new(1, -.05f + .012f * MathF.Sin(time * 1.1f), -.16f)), free, open);
    }

    /// <summary>How far the scroll is up, from 0 to 1. The right hand lets its weapon sink as far.</summary>
    public static float Up(ProjectGame w, float blend) => Held_(w, blend, 0)?.Free ?? 0;

    /// <summary>The left hand on the rod of the scroll, in its mirror, for <see cref="Blade.Limbs.Hand"/>.</summary>
    public static (Vector3, Quaternion, float[], float)? Fingers(ProjectGame w, float blend, float time)
    {
        if (Held_(w, blend, time) is not { } held) return null; static Vector3 Mirrored(Vector3 v) => new(-v.X, v.Y, v.Z);
        var (at, turn, curl) = Blade.Limbs.Around(Mirrored(held.Grip), Mirrored(held.Way), new(.25f, .80f, .55f), .0076f); return (at, turn, curl, held.Free);
    }

    public static void Draw(Canvas canvas, ProjectGame w, Vector3 right, Vector3 up, Vector3 front)
    {
        LetOut.Draw(canvas, w, right, up, front); if (Held_(w, canvas.Blend, canvas.Time) is not { } held || !Games.TryGetValue(w, out var n) || held.Free < .45f) return; float open = held.Open, age = float.Lerp(n.Before, n.Since, canvas.Blend);
        var (paper, top, _) = Hangs(canvas, held, right, up, front); var y = new Vector3(paper.M21, paper.M22, paper.M23); float long_ = MathF.Max(.004f, Tall * open);
        void Add(Mesh mesh, Matrix4x4 at, Vector4 color) => canvas.Scene.Batches.Add(new(mesh, [new(at * Matrix4x4.CreateScale(Held) * paper * Matrix4x4.CreateTranslation(top), color)]) { Id = "binding", Passes = RenderPass.Color, FirstPerson = true, Layers = 1 | Blade.Limbs.Layer });
        foreach (var part in (Mesh[])[Sheet, Silk]) Add(part, Matrix4x4.CreateScale(1, long_, 1), Vector4.One);
        Add(Roller, Matrix4x4.Identity, Vector4.One); Add(Stick, Matrix4x4.CreateRotationZ(MathF.PI / 2), Vector4.One); float thick = .8f + 1.1f * (1 - open); Add(Roller, Matrix4x4.CreateScale(1, thick, thick) * Matrix4x4.CreateTranslation(0, -long_, .006f), Vector4.One);
        var middle = top - y * (Held * long_ * .5f); float shown = MathF.Min(1, open * 1.02f);
        // Wet ink gathers where the picture will be.
        float blot = Smooth(float.Lerp(n.BlotWas, n.Blot, canvas.Blend) * 1.15f) * (n.Runs ? 1 - .8f * Smooth((age - Flat) / (In - Flat)) : 1); if (blot > .02f) Add(Blade.Paint.Blots[1], Matrix4x4.CreateScale(.29f * blot, .25f * blot * shown, .2f) * Matrix4x4.CreateTranslation(0, -long_ * .5f, .004f), new(.016f, .014f, .018f, 1));
        if (!n.Runs || !Seen.TryGetValue(w, out var all) || all.MinBy(k => Exact.Far(k.Middle, w.Hunter.Feet)) is not { } kept) return;
        var (moved, rim, near) = Flies(canvas, kept.Middle, kept.Size, kept.Eye, age, paper, middle, (Wide - .03f) * Held, (Tall - .11f) * Held, right * .46f + up * .10f, shown); Press(canvas, kept.All, moved, rim, near);
    }

    /// <summary>From a body to a picture of it: first the depth goes, then the size and the place.</summary>
    /// <param name="age">Ticks since it was bound: 0 is the body, <see cref="In"/> the picture.</param><param name="goal">The middle of the paper, and how much room there is on it.</param><param name="bow">How far it swings aside on its way.</param>
    internal static (Matrix4x4 Moved, float Rim, bool Near) Flies(Canvas canvas, Vector3 from, Vector2 size_, Vector3 eye, float age, in Matrix4x4 paper, Vector3 goal, float wide, float tall, Vector3 bow, float shown = 1)
    {
        var to = Vector3.Normalize((eye - from) with { Y = 0 } + new Vector3(0, 0, .0001f)); var body = Basis(Vector3.Cross(Vector3.UnitY, to), Vector3.UnitY, to); Matrix4x4.Invert(body, out var still); var faces = new Vector3(paper.M31, paper.M32, paper.M33);
        float flat = float.Lerp(1, .05f, Smooth(age / Flat)), goes = Math.Clamp((age - Flat * .6f) / (In - Flat * .6f), 0, 1), much = MathF.Min(1, goes * goes * (2.2f - 1.2f * goes)), least = MathF.Min(wide / size_.X, tall / size_.Y); goal += faces * (.008f + .03f * least);
        var turn = Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Quaternion.CreateFromRotationMatrix(body), Quaternion.CreateFromRotationMatrix(paper), much)); var at = Vector3.Lerp(from, goal, much) + bow * (MathF.Sin(MathF.PI * much) * (1 - .45f * much));
        // It seems to shrink evenly, though it comes nearer.
        float Away(Vector3 p) => (p - canvas.Eye).Length(); float size = Away(at) * float.Lerp(1 / Away(from), least / Away(goal), much);
        // It is rolled up with the paper.
        return (Matrix4x4.CreateTranslation(-from) * still * Matrix4x4.CreateScale(size, size * (much >= 1 ? shown : 1), size * flat) * turn * Matrix4x4.CreateTranslation(at), .012f * Smooth(age / 8) * float.Lerp(1, .075f, much), much > .55f);
    }

    /// <summary>Draws these pieces somewhere else, with a line of ink around them.</summary>
    internal static void Press(Canvas canvas, IEnumerable<Batch> all, Matrix4x4 moved, float rim, bool near)
    {
        foreach (var b in all)
        {
            canvas.Scene.Batches.Add(b with { Instances = [.. b.Instances.Select(o => o with { Model = o.Model * moved })], FirstPerson = near, Layers = near ? b.Layers | Blade.Limbs.Layer : b.Layers });
            if (rim > 0 && Bends(b.Mesh)) canvas.Scene.Batches.Add(b with { Mesh = Blade.Paint.Inked(b.Mesh), Passes = RenderPass.Color, Id = "ink", Data = null, FirstPerson = near, Instances = [.. b.Instances.Select(o => new Instance(o.Model * moved, new(rim, 0, 0, 1)))] });
        }
    }
    /// <summary>Another surface can be painted on it, because it does not move its own points.</summary>
    internal static bool Bends(Mesh mesh) => mesh.Stored == null && mesh.Shading?.Shader.Vertex == null;

    /// <summary>Where the paper is now, its middle, and how much of it is open. Null while there is none.</summary>
    internal static (Matrix4x4 Paper, Vector3 Middle, float Shown)? Paper(Canvas canvas, ProjectGame w, Vector3 right, Vector3 up, Vector3 front)
    {
        if (Held_(w, canvas.Blend, canvas.Time) is not { } held) return null; var (paper, top, eyes) = Hangs(canvas, held, right, up, front); return (paper, top - new Vector3(paper.M21, paper.M22, paper.M23) * (Held * Tall * .5f * held.Open), MathF.Min(1, held.Open * 1.02f));
    }
    /// <summary>The room on it, in metres.</summary>
    internal static Vector2 Room => new Vector2(Wide - .03f, Tall - .11f) * Held;

    private static (Matrix4x4 Paper, Vector3 Top, Matrix4x4 Eyes) Hangs(Canvas canvas, (Vector3 Grip, Vector3 Way, float Free, float Open) held, Vector3 right, Vector3 up, Vector3 front)
    {
        var eyes = new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, -front.X, -front.Y, -front.Z, 0, canvas.Eye.X, canvas.Eye.Y, canvas.Eye.Z, 1); var grip = held.Grip - new Vector3(.06f, .46f, -.10f) * (1 - held.Free);
        // The paper hangs from the rod, and its lower end swings a little toward the eyes.
        var x = Vector3.TransformNormal(held.Way, eyes); var y = Vector3.Normalize(Vector3.TransformNormal(new(.05f, 1, -.07f), eyes)); y = Vector3.Normalize(y - x * Vector3.Dot(x, y)); return (Basis(x, y, Vector3.Cross(x, y)), Vector3.Transform(grip, eyes) + x * (Held * (.236f + .11f)), eyes);
    }

    internal static Matrix4x4 Basis(Vector3 x, Vector3 y, Vector3 z) => new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1);

    // Washi between two bands of indigo silk, one wide and hanging down one from its top, a little hollow as paper is that was rolled.
    private static readonly Mesh Sheet = Made_(false), Silk = Made_(true), Roller = Turned_(), Stick = Rod();
    public static IEnumerable<Mesh> Meshes => [Sheet, Silk, Roller, Stick];
    private static Mesh Made_(bool silk)
    {
        const int A = 22, B = 48; var v = new List<Vertex>(); var f = new List<uint>();
        for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++)
        {
            float s = i / (float)A, t = j / (float)B; float fibre = SeededNoise.At(i * 7 + j * 131, 5), cloud = .5f + .5f * MathF.Sin(s * 5 + t * 7 + 2 * MathF.Sin(t * 4));
            var color = silk ? new Vector3(.030f, .038f, .062f) * (.85f + .3f * fibre) : new Vector3(.40f, .345f, .245f) * (.86f + .09f * cloud + .07f * fibre);
            v.Add(new(new((s - .5f) * Wide, -t, .016f * (1 - 4 * (s - .5f) * (s - .5f)) * -1 + .016f), Vector3.Normalize(new(-.16f * (s - .5f), 0, 1)), new(color, 1), new(s, t)));
            bool Rim(int a, int b) => a is < 1 or >= A - 1 || b is < 3 or >= B - 3;
            if (i < A && j < B && Rim(i, j) == silk) { uint a = (uint)(j * (A + 1) + i), c = a + A + 1; f.AddRange([a, c, a + 1, a + 1, c, c + 1, a, a + 1, c, a + 1, c + 1, c]); }
        }
        return new([.. v], [.. f]) { Material = silk ? new(Vector4.One, 0, .75f) : new(Vector4.One, 0, .85f, new(.040f, .034f, .024f)) };
    }
    private static Mesh Turned_()
    {
        const int N = 14; var v = new List<Vertex>(); var f = new List<uint>(); (float X, float R, Vector3 C)[] rings = [(-.236f, .0f, new(.05f, .018f, .012f)), (-.236f, .014f, new(.05f, .018f, .012f)), (-.204f, .016f, new(.09f, .022f, .014f)), (-.203f, .019f, new(.50f, .44f, .33f)), (.203f, .019f, new(.50f, .44f, .33f)), (.204f, .016f, new(.09f, .022f, .014f)), (.236f, .014f, new(.05f, .018f, .012f)), (.236f, .0f, new(.05f, .018f, .012f))];
        for (int k = 0; k < rings.Length; k++) for (int i = 0; i <= N; i++) { var (sin, cos) = MathF.SinCos(i * MathF.Tau / N); v.Add(new(new(rings[k].X, cos * rings[k].R, sin * rings[k].R), k == 0 ? -Vector3.UnitX : k == rings.Length - 1 ? Vector3.UnitX : new(0, cos, sin), new(rings[k].C, 1), default)); if (k > 0 && i < N) { uint a = (uint)((k - 1) * (N + 1) + i), c = a + N + 1; f.AddRange([a, a + 1, c, a + 1, c + 1, c]); } }
        return new([.. v], [.. f]) { Material = new(Vector4.One, 0, .55f) };
    }
    // The rod goes on to the left, as far as a hand is wide.
    private static Mesh Rod() => Solid.Turned([new(0, .22f), new(.0155f, .22f), new(.0165f, .40f), new(.0165f, .47f), new(.021f, .475f), new(.021f, .492f), new(0, .496f)], 14).With(new PbrMaterial(new(.09f, .022f, .014f, 1), 0, .45f));
}
