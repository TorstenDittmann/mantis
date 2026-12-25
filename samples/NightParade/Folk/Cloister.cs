using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>What the monks of the long wind wear, and the towel of the umbrella maker.</summary>
internal sealed partial class Likeness
{
    /// <summary>Whose head is shaved to the skin, so that no hair is combed on it.</summary>
    private static bool Shorn(string name) => name is "dokai" or "wheel" || Monk(name);
    private static bool Monk(string name) => name is "donen" or "tenzo" or "rosen" or "shoan" or "eko" or "gyoku" or "doan";

    /// <summary>For whoever sits on an edge: how high the lower side of the thighs is when somebody stands, and how far behind the edge the hips are.</summary>
    internal static readonly (float Down, float Back) Edged = (.665f, .285f);

    /// <summary>A head that is shaved has no parting: what grows beside the line in the middle grows on it as well.</summary>
    private static Vertex[] Unparted(Mesh skin)
    {
        var at = skin.Vertices.ToArray(); float top = at.Max(v => v.Position.Y); var beside = at.Where(v => Abs(v.Position.X) is > .013f and < .026f && v.Position.Y > top - .16f).Select(v => (v.Position, v.Color.Y)).ToArray(); if (beside.Length == 0) return at;
        for (int k = 0; k < at.Length; k++)
        {
            var p = at[k].Position; if (Abs(p.X) > .013f || p.Y < top - .16f) continue; float near = 9, grows = 0; foreach (var (q, y) in beside) { float dy = q.Y - p.Y, dz = q.Z - p.Z, d = dy * dy + dz * dz; if (d < near) (near, grows) = (d, y); } at[k] = at[k] with { Color = at[k].Color with { Y = MathF.Max(at[k].Color.Y, grows) } };
        }
        return at;
    }

    /// <summary>
    /// A piece of other cloth on the robe: the same folds once more, a hair further out, cut straight at its edges. Side is 1 for the front and -1 for the back.
    /// </summary>
    private static void Patch(List<SkinPart> parts, SkinnedModel from, string name, float left, float right, float low, float high, int side, float off, Vector4 tone, Vector4 other, Vector4 cut)
    {
        var silk = parts.First(p => p.Name == "silk"); var at = silk.Mesh.Vertices.ToArray(); const float More = .05f; bool Body(uint k) => at[(int)k].Color.Z is < .5f or > .9f;
        bool Around(uint k) { var p = at[(int)k].Position; return Body(k) && p.X > left - More && p.X < right + More && p.Y > low - More && p.Y < high + More && p.Z * side > -.02f && at[(int)k].Normal.Z * side > .05f; } bool Inside(uint k) { var p = at[(int)k].Position; return p.X > left && p.X < right && p.Y > low && p.Y < high; }
        uint[] kept = [.. silk.Mesh.Indices.ToArray().Chunk(3).Where(t => t.All(Around) && t.Any(Inside)).SelectMany(t => t)]; if (kept.Length == 0) return;
        Vector3 On(Vertex v) { var p = v.Position + v.Normal * off; return new(Math.Clamp(p.X, left + .003f * Sin(p.Y * 70), right + .003f * Sin(p.Y * 60 + 1)), Math.Clamp(p.Y, low + .003f * Sin(p.X * 64), high + .003f * Sin(p.X * 58 + 2)), p.Z); }
        parts.Add(new(name, new Mesh([.. at.Select(v => v with { Position = On(v) })], kept) { Shading = Worn("folk_robe", true).With("tone", tone).With("other", other).With("cut", cut) }, [.. silk.Palette], [.. Undo(from, silk)], [.. silk.Influences], []));
    }

    /// <summary>Below the knees the skirt goes with the lower leg, so that it hangs down when somebody sits on an edge. And the bag of a sleeve goes with its arm.</summary>
    private static void Kneed(List<SkinPart> parts, SkinnedModel from, bool loose)
    {
        int i = parts.FindIndex(p => p.Name == "silk"); var silk = parts[i]; var at = silk.Mesh.Vertices.ToArray(); var held = silk.Influences.ToArray(); if (loose) Unsewn(silk, from, at, held); var rest = Worlds([.. from.Bones]); int[] knees = [from.FindBone("knee.L"), from.FindBone("knee.R")], thighs = [from.FindBone("thigh.L"), from.FindBone("thigh.R")]; float high = rest[knees[0]].Translation.Y;
        var undo = Undo(from, silk).ToList(); var palette = silk.Palette.ToArray().ToList(); foreach (int k in knees) if (!palette.Contains(k)) { palette.Add(k); Matrix4x4.Invert(rest[k], out var back); undo.Add(back); }
        for (int k = 0; k < at.Length; k++)
        {
            float t = Math.Clamp((high + .07f - at[k].Position.Y) / .14f, 0, 1); if (t <= 0 || at[k].Color.Z is >= .5f and <= .9f) continue; t = t * t * (3 - 2 * t); var w = held[k]; var by = new Dictionary<int, float>(); void Add(int j, float x) { if (x > 0) by[j] = by.GetValueOrDefault(j) + x; }
            foreach (var (j, x) in new[] { (w.A, w.Weights.X), (w.B, w.Weights.Y), (w.C, w.Weights.Z), (w.D, w.Weights.W) }) { int side = Array.IndexOf(thighs, palette[j]); if (side < 0) { if (palette[j] == knees[0] || palette[j] == knees[1]) Add(j, x); else { float l = Math.Clamp(.5f + at[k].Position.X / .12f, 0, 1); Add(j, x * (1 - t)); Add(palette.IndexOf(knees[0]), x * t * l); Add(palette.IndexOf(knees[1]), x * t * (1 - l)); } } else { Add(j, x * (1 - t)); Add(palette.IndexOf(knees[side]), x * t); } }
            var most = by.OrderByDescending(b => b.Value).Take(4).ToList(); while (most.Count < 4) most.Add(new(most[0].Key, 0)); float all = most.Sum(b => b.Value); held[k] = new(most[0].Key, most[1].Key, most[2].Key, most[3].Key, new Vector4(most[0].Value, most[1].Value, most[2].Value, most[3].Value) / all);
        }
        parts[i] = new(silk.Name, new Mesh(at, [.. silk.Mesh.Indices]) { Shading = silk.Mesh.Shading }, [.. palette], [.. undo], held, []);
    }

    /// <summary>A brown habit that has been given on from one to the next. Everybody has put a patch where he wore it through, and on the breast lies the small square of many pieces that each of them has sewn himself.</summary>
    private static void Habit(List<SkinPart> parts, SkinnedModel from, Model who, bool sits)
    {
        if (!sits) Kneed(parts, from, !OfShore(who.Name));
        float down = sits ? Worlds([.. from.Bones])[from.FindBone("neck")].Translation.Y - 1.225f : 0; var tone = Outfits[who.Name].Tone; int seed = who.Name.Sum(c => c); float Dice(int k) => Mantis.Core.SeededNoise.At(seed + k, 921);
        Vector4 Brown(int k) => new(Vector3.Lerp(tone.AsVector3() * (1.35f + .7f * Dice(k)), new(.085f, .088f, .098f), Dice(k + 40) > .6f ? .75f : .1f), .90f); var thread = new Vector4(.24f, .21f, .16f, 0); var plain = new Vector4(0, .02f, .9f, 0);
        if (!sits)
        {
            // The knees, for whoever scrubs floors, one hip and the seat.
            float x = Dice(1) > .5f ? .035f : -.150f; Patch(parts, from, "patch", x, x + .115f, .40f, .40f + .13f + .05f * Dice(2), 1, .0032f, Brown(3), thread, plain); Patch(parts, from, "patch", -.185f, -.10f, .60f + .06f * Dice(4), .74f, 1, .0032f, Brown(5), thread, plain); Patch(parts, from, "patch", -.09f + .04f * Dice(6), .075f, .56f, .72f, -1, .0032f, Brown(7), thread, plain); Patch(parts, from, "patch", .02f, .11f, .24f, .34f + .04f * Dice(8), -1, .0032f, Brown(9), thread, plain);
        }
        Patch(parts, from, "patch", -.13f, -.055f, 1.10f + down, 1.19f + down, -1, .0032f, Brown(10), thread, plain);
        // Two bands from the shoulders and the square between them, in the colour of dead leaves, with a border.
        var leaf = new Vector4(.150f, .098f, .040f, .86f); Band(parts, from, .066f, .150f, .0075f, .0022f, .013f, false, (_, _) => new(.075f, .052f, .026f));
        Patch(parts, from, "bib", -.082f, .082f, .935f + down, 1.075f + down, 1, .0075f, leaf * new Vector4(.62f, .62f, .62f, 1), thread, plain); for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) Patch(parts, from, "bib", -.073f + i * .050f, -.073f + i * .050f + .046f, .944f + j * .064f + down, .944f + j * .064f + .058f + down, 1, .0088f, leaf * new Vector4(.85f + .5f * Dice(20 + i + j * 3), .85f + .5f * Dice(20 + i + j * 3), .85f + .5f * Dice(20 + i + j * 3), 1), thread, new(1, .012f, .3f, 0));
    }

    /// <summary>A cotton towel that lies round the neck, with both ends on the breast. It has wiped glue for a year.</summary>
    private static void Towel(List<SkinPart> parts, SkinnedModel from) => Band(parts, from, .050f, .205f, .019f, .0085f, .008f, true, (t, fold) => MathF.Min(t, 1 - t) is > .03f and < .045f or > .055f and < .062f ? new(.07f, .11f, .20f) : new Vector3(.43f, .41f, .35f) * (.80f + .20f * fold));

    /// <summary>Something that lies round the neck and hangs down on both sides of the breast: how far apart its ends are, how far below the neck they end, and how wide and thick it is.</summary>
    private static void Band(List<SkinPart> parts, SkinnedModel from, float apart, float low, float broad, float deep, float off, bool soft, Func<float, float, Vector3> dye)
    {
        var bones = Worlds([.. from.Bones]); int chest = from.FindBone("chest"); Matrix4x4.Invert(bones[chest], out var undo); var neck = bones[from.FindBone("neck")].Translation; var robe = parts.First(p => p.Name == "silk").Mesh.Vertices.ToArray();
        // How far forward the breast is at a place, with nothing of the sleeves.
        float Breast(float x, float y) => robe.Where(v => Abs(v.Position.X - x) < .022f && Abs(v.Position.Y - y) < .022f && v.Color.Z is < .5f or > .9f && v.Position.Z < .2f).Select(v => v.Position.Z).DefaultIfEmpty(.09f).Max();
        var way = new List<Vector3>(); for (int s = -1; s <= 1; s += 2) { var half = new List<Vector3>(); for (int i = 0; i <= 5; i++) { float y = neck.Y - low + (low - .025f) / 5 * i, x = s * (apart + (.065f - apart) / 5 * i); half.Add(new(x, y, Breast(x, y) + off)); } half.Add(neck + new Vector3(s * .072f, .012f, .035f)); half.Add(neck + new Vector3(s * .066f, .040f, -.030f)); if (s > 0) half.Reverse(); if (s > 0) way.Add(neck + new Vector3(0, .050f, -.068f)); way.AddRange(half); }
        Vector3 On(float t) { float f = Math.Clamp(t, 0, 1) * (way.Count - 1); int i = Math.Min((int)f, way.Count - 2); f -= i; Vector3 P(int k) => way[Math.Clamp(k, 0, way.Count - 1)]; Vector3 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2); return .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f); }
        const int Along = 60, Round = 10; var at = new List<Vertex>(); var ix = new List<uint>();
        for (int j = 0; j <= Along; j++)
        {
            float t = j / (float)Along; var p = On(t); var go = Vector3.Normalize(On(t + .01f) - On(t - .01f)); var side = Vector3.Normalize(Vector3.Cross(go, Vector3.Normalize(p - (neck with { Y = p.Y - .02f })))); var out_ = Vector3.Cross(side, go); float end = soft ? Exp(-Pow(MathF.Min(t, 1 - t) / .10f, 2)) : 0, wide = broad * (1 + .7f * end), thick = deep * (1 - .47f * end), rough = soft ? .0016f : 0;
            for (int i = 0; i <= Round; i++) { float a = i / (float)Round * Tau; var o = side * Cos(a) * wide + out_ * Sin(a) * (thick + rough * Sin(a * 5 + t * 30)); at.Add(new(p + o, Vector3.Normalize(side * Cos(a) / wide + out_ * Sin(a) / thick), new(dye(t, Sin(a * 5 + t * 30)), 1), new(a * .02f, t * .8f))); }
        }
        for (uint j = 0; j < Along; j++) for (uint i = 0; i < Round; i++) { uint q = j * (Round + 1) + i, r = q + Round + 1; ix.AddRange([q, r + 1, r, q, q + 1, r + 1]); }
        for (int k = 0; k < ix.Count; k += 3) { var (a, b, c) = (at[(int)ix[k]], at[(int)ix[k + 1]], at[(int)ix[k + 2]]); if (Vector3.Dot(Vector3.Cross(b.Position - a.Position, c.Position - a.Position), a.Normal) < 0) (ix[k + 1], ix[k + 2]) = (ix[k + 2], ix[k + 1]); }
        parts.Add(new(soft ? "towel" : "bands", new Mesh([.. at], [.. ix]) { Material = new PbrMaterial(Vector4.One, 0, .9f) }, [chest], [undo], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), at.Count)], []));
    }
}
