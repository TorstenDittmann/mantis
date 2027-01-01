using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Great;

/// <summary>
/// What one sees when a beast is bound. While the knot is tied a long paper unrolls in the air, and ink gathers on it. Then the
/// beast loses its depth like a thing that was only painted, goes into the paper and is a picture, and the paper rolls itself up.
/// It follows from <see cref="ProjectGame.Bound"/> and <see cref="ProjectGame.Pictures"/>, so every contract that binds somebody has it.
/// </summary>
internal static class Binding
{
    /// <summary>In how many ticks the beast is flat, is in the paper, and when the paper rolls up.</summary>
    public const int Flat = 16, In = 54, Rolls = 104;
    private const int Opens = 26; private const float Wide = .40f, Tall = .58f;

    private sealed class Now { public int Had = -1, Since = -1, Before = -1; public float Out, Was, Bound, Blot, BlotWas; }
    private sealed record Kept(Foe Who, long Tick, Batch[] All, Vector3 Middle, Vector2 Size);
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static readonly ConditionalWeakTable<ProjectGame, List<Kept>> Seen = [];

    public static void Tick(ProjectGame w)
    {
        var n = Games.GetOrCreateValue(w); (n.Was, n.BlotWas, n.Before) = (n.Out, n.Blot, n.Since);
        if (n.Since >= 0 && ++n.Since > Rolls + Opens + 2) n.Since = n.Before = -1;
        if (n.Had >= 0 && w.Pictures > n.Had && n.Bound > .9f) { (n.Since, n.Before) = (0, 0); if (n.Out < .9f) n.Out = n.Was = .9f; }
        bool out_ = w.Bound > .04f || n.Since is >= 0 and < Rolls; n.Out = Math.Clamp(n.Out + (out_ ? 1f : -1f) / Opens, 0, 1);
        n.Blot = n.Since >= 0 ? n.Blot : w.Bound > 0 ? w.Bound : Math.Max(0, n.Blot - .08f); if (n.Out <= 0) n.Blot = 0;
        (n.Had, n.Bound) = (w.Pictures, w.Bound);
    }

    /// <summary>Call it right after somebody was drawn. While a knot is being tied, their picture is kept, because whoever is bound is gone at once.</summary>
    /// <param name="first">The first of the batches they are made of.</param>
    public static void Keep(Canvas canvas, ProjectGame w, Foe foe, int first)
    {
        if (w.Bound <= 0 || foe.Body.Length == 0) return; var all = Seen.GetOrCreateValue(w); all.RemoveAll(k => k.Who == foe || k.Tick < w.Tick - 5); if (Exact.Far(foe.Feet, w.Hunter.Feet) > 9) return;
        var drawn = new List<Batch>(); for (int i = first; i < canvas.Scene.Batches.Count; i++) { var b = canvas.Scene.Batches[i]; if (!b.FirstPerson && (b.Passes & RenderPass.Color) != 0 && b.Id != "ink" && b.Instances.Length is > 0 and < 400) drawn.Add(b with { Passes = b.Passes & RenderPass.Color }); }
        Vector3 low = new(1e9f), high = new(-1e9f); foreach (var bone in foe.Body) foreach (var p in (Vector3[])[bone.A, bone.B]) { low = Vector3.Min(low, p - new Vector3(.2f)); high = Vector3.Max(high, p + new Vector3(.2f)); } /* a mane or a hat stands above the bones */ high.Y += .12f * (high.Y - low.Y);
        all.Add(new(foe, w.Tick, [.. drawn], (low + high) / 2, new(new Vector2(high.X - low.X, high.Z - low.Z).Length(), high.Y - low.Y)));
    }

    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    public static void Draw(Canvas canvas, ProjectGame w, Vector3 right, Vector3 up, Vector3 front)
    {
        if (!Games.TryGetValue(w, out var n) || MathF.Max(n.Out, n.Was) <= 0) return; float open = Smooth(float.Lerp(n.Was, n.Out, canvas.Blend)), age = n.Since < 0 ? -1 : float.Lerp(n.Before, n.Since, canvas.Blend); if (open < .01f) return;
        // It hangs to the left of the view and sways a little. When it is rolled up it comes down to the hand.
        float gone = age > Rolls ? Smooth((age - Rolls) / Opens) : 0, sways = MathF.Sin(canvas.Time * 1.7f); var top = canvas.Eye + front * (1.06f - .35f * gone) - right * (.36f - .18f * gone) + up * (.30f - .62f * gone);
        var faces = Vector3.Normalize(canvas.Eye - (top - up * (Tall / 2)) + right * (.16f + .05f * sways)); var x = Vector3.Normalize(Vector3.Cross(up, faces)); var y = Vector3.Cross(faces, x); var paper = Basis(x, y, faces);
        float long_ = Tall * open; void Add(Mesh mesh, Matrix4x4 at, Vector4 color) => canvas.Scene.Batches.Add(new(mesh, [new(at, color)]) { Id = "binding", Passes = RenderPass.Color });
        foreach (var part in (Mesh[])[Sheet, Silk]) Add(part, Matrix4x4.CreateScale(1, long_, 1) * paper * Matrix4x4.CreateTranslation(top), Vector4.One);
        Add(Roller, Matrix4x4.CreateScale(1, .62f, .62f) * paper * Matrix4x4.CreateTranslation(top), Vector4.One); float thick = .8f + 1.1f * (1 - open); Add(Roller, Matrix4x4.CreateScale(1, thick, thick) * paper * Matrix4x4.CreateTranslation(top - y * long_ + faces * .006f), Vector4.One);
        var middle = top - y * (long_ * .5f); float shown = MathF.Min(1, open * 1.02f);
        // Wet ink gathers where the picture will be.
        float blot = Smooth(float.Lerp(n.BlotWas, n.Blot, canvas.Blend) * 1.15f) * (age < 0 ? 1 : 1 - .8f * Smooth((age - Flat) / (In - Flat))); if (blot > .02f) Add(Blade.Paint.Blots[1], Matrix4x4.CreateScale(.20f * blot, .17f * blot * shown, .2f) * paper * Matrix4x4.CreateTranslation(middle + faces * .004f), new(.05f, .045f, .055f, 1));
        if (age < 0 || !Seen.TryGetValue(w, out var all) || all.MinBy(k => Exact.Far(k.Middle, w.Hunter.Feet)) is not { } kept) return;
        // From a body to a picture of it: first the depth goes, then the size and the place.
        var to = Vector3.Normalize((canvas.Eye - kept.Middle) with { Y = 0 } + new Vector3(0, 0, .0001f)); var body = Basis(Vector3.Cross(Vector3.UnitY, to), Vector3.UnitY, to); Matrix4x4.Invert(body, out var still);
        float flat = float.Lerp(1, .05f, Smooth(age / Flat)), goes = Math.Clamp((age - Flat * .6f) / (In - Flat * .6f), 0, 1), much = goes * goes * (2.2f - 1.2f * goes), least = MathF.Min((Wide - .03f) / kept.Size.X, (Tall - .12f) / kept.Size.Y);
        var turn = Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Quaternion.CreateFromRotationMatrix(body), Quaternion.CreateFromRotationMatrix(paper), much)); var goal = middle + faces * .010f; var at = Vector3.Lerp(kept.Middle, goal, much) + (right * .55f + up * .16f) * MathF.Sin(MathF.PI * MathF.Min(1, much));
        // It seems to shrink evenly, though it comes nearer.
        float Away(Vector3 p) => (p - canvas.Eye).Length(); float size = Away(at) * float.Lerp(1 / Away(kept.Middle), least / Away(goal), much);
        // It is rolled up with the paper.
        var moved = Matrix4x4.CreateTranslation(-kept.Middle) * still * Matrix4x4.CreateScale(size, size * (age > In ? shown : 1), size * flat) * turn * Matrix4x4.CreateTranslation(at); float rim = .012f * Smooth(age / 8) * float.Lerp(1, .16f, much);
        foreach (var b in kept.All)
        {
            canvas.Scene.Batches.Add(b with { Instances = [.. b.Instances.Select(o => o with { Model = o.Model * moved })] });
            if (b.Mesh.Stored == null && b.Mesh.Shading?.Shader.Vertex == null) canvas.Scene.Batches.Add(b with { Mesh = Blade.Paint.Inked(b.Mesh), Passes = RenderPass.Color, Id = "ink", Data = null, Instances = [.. b.Instances.Select(o => new Instance(o.Model * moved, new(rim, 0, 0, 1)))] });
        }
    }

    private static Matrix4x4 Basis(Vector3 x, Vector3 y, Vector3 z) => new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1);

    // Washi between two bands of indigo silk, one wide and hanging down one from its top, a little hollow as paper is that was rolled.
    private static readonly Mesh Sheet = Made_(false), Silk = Made_(true), Roller = Turned_();
    public static IEnumerable<Mesh> Meshes => [Sheet, Silk, Roller];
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
}
