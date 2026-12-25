using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>What people wear on the rain coast: the cloth is hitched up to the calf and the sleeves are tied back, since everybody stands in water or in wet nets, and a cotton cloth keeps the rain and the hair out of the eyes.</summary>
internal sealed partial class Likeness
{
    private static bool OfShore(string name) => Outfits[name].Straw is "shore" or "ferry";

    /// <summary>The sleeves end in the middle of the forearm and lie closer to the arm, as if a cord held them, and below the hem are bare legs in straw sandals.</summary>
    private static void Shore(List<SkinPart> parts, SkinnedModel from, Model who, bool sits)
    {
        int i = parts.FindIndex(p => p.Name == "silk"); parts[i] = Hitched(parts[i], from); if (!sits) Legs(parts, from, who, Worlds([.. from.Bones]));
    }

    private static SkinPart Hitched(SkinPart silk, SkinnedModel from)
    {
        var rest = Worlds([.. from.Bones]); var at = silk.Mesh.Vertices.ToArray(); var along = new float[at.Length]; var held = silk.Influences.ToArray();
        // The sleeve is a bag that is sewn on only at the shoulder. What of it lies at the side goes with the arm alone, or a raised arm would pull a web out of the belt. The colour says which panel it was cut from, and UV where in it.
        for (int k = 0; k < at.Length; k++)
        {
            if (at[k].Color.Z is < .5f or > .9f) continue; float sewn = Math.Clamp(1 - (Abs(at[k].UV.X) - .285f) / .07f, 0, 1) * Math.Clamp((.27f - at[k].UV.Y) / .07f, 0, 1); if (sewn >= 1) continue; var w = held[k]; int[] on = [w.A, w.B, w.C, w.D]; float[] by = [w.Weights.X, w.Weights.Y, w.Weights.Z, w.Weights.W]; float arms = 0;
            for (int i = 0; i < 4; i++) if (Of(on[i])) arms += by[i]; if (arms <= .02f) { int first = Array.IndexOf(silk.Palette.ToArray(), from.FindBone(at[k].Position.X > 0 ? "arm.L" : "arm.R")); if (first < 0) continue; int free = Array.IndexOf(by, by.Min()); (on[free], by[free], arms) = (first, .02f, .02f); }
            float rest_ = 0; for (int i = 0; i < 4; i++) if (!Of(on[i])) rest_ += by[i] *= sewn; for (int i = 0; i < 4; i++) if (Of(on[i])) by[i] *= (1 - rest_) / arms; held[k] = new(on[0], on[1], on[2], on[3], new(by[0], by[1], by[2], by[3]));
        }
        bool Of(int j) => from.Bones[silk.Palette[j]].Name is var n && (n.StartsWith("arm") || n.StartsWith("elbow") || n.StartsWith("hand"));
        foreach (string side in (string[])[".L", ".R"])
        {
            int e = silk.Palette.ToArray().ToList().IndexOf(from.FindBone("elbow" + side)); if (e < 0) continue; var elbow = rest[from.FindBone("elbow" + side)].Translation; var hand = rest[from.FindBone("hand" + side)].Translation; var fore = Vector3.Normalize(hand - elbow); float l = Vector3.Distance(hand, elbow);
            for (int k = 0; k < at.Length; k++)
            {
                var w = held[k]; float on = (w.A == e ? w.Weights.X : 0) + (w.B == e ? w.Weights.Y : 0) + (w.C == e ? w.Weights.Z : 0) + (w.D == e ? w.Weights.W : 0); if (on < .02f) continue; var d = at[k].Position - elbow; float t = Vector3.Dot(d, fore), far = (d - fore * t).Length(); var off = far > 1e-5f ? (d - fore * t) / far : Vector3.Zero;
                // What hung below the arm is gathered up to it, in the folds that a cord makes.
                float round = Atan2(off.Y, off.X), snug = far < .050f ? far : .050f + (far - .050f) * .22f + .0035f * Sin(round * 9 + t * 40); along[k] = on > .5f ? t / l : 0; float ends = (.62f + .015f * Sin(round * 3 + 1)) * l; if (on > .5f) t = MathF.Min(t, ends); far = float.Lerp(far, snug, Math.Clamp(on * 1.6f, 0, 1)); at[k] = at[k] with { Position = elbow + fore * t + off * far };
            }
            // And what hung between the upper arm and the side goes up to the arm as well, or it would be a web when the arm is raised.
            int u = silk.Palette.ToArray().ToList().IndexOf(from.FindBone("arm" + side)); if (u < 0) continue; var shoulder = rest[from.FindBone("arm" + side)].Translation; var down = Vector3.Normalize(elbow - shoulder); float long_ = Vector3.Distance(elbow, shoulder);
            for (int k = 0; k < at.Length; k++)
            {
                var w = held[k]; float on = (w.A == u ? w.Weights.X : 0) + (w.B == u ? w.Weights.Y : 0) + (w.C == u ? w.Weights.Z : 0) + (w.D == u ? w.Weights.W : 0); if (on < .15f) continue; var d = at[k].Position - shoulder; float t = Math.Clamp(Vector3.Dot(d, down), 0, long_); var off = d - down * t; float far = off.Length(); if (far < .062f) continue;
                at[k] = at[k] with { Position = shoulder + down * t + off / far * float.Lerp(far, .062f + (far - .062f) * .30f, Math.Clamp((on - .15f) * 1.8f, 0, 1) * Math.Clamp(t / long_ * 2.2f - .2f, 0, 1)) };
            }
        }
        uint[] kept = [.. silk.Mesh.Indices.ToArray().Chunk(3).Where(t => t.Min(k => along[k]) < .61f).SelectMany(t => t)]; 
        // Scraps that the cut has left behind belong to nobody.
        int[] up = [.. Enumerable.Range(0, at.Length)]; int Root(int k) { while (up[k] != k) k = up[k] = up[up[k]]; return k; } var one = new Dictionary<Vector3, int>(); for (int k = 0; k < at.Length; k++) if (one.TryGetValue(at[k].Position, out int same)) up[Root(k)] = Root(same); else one[at[k].Position] = k;
        foreach (var t in kept.Chunk(3)) { up[Root((int)t[1])] = Root((int)t[0]); up[Root((int)t[2])] = Root((int)t[0]); } var size = kept.Chunk(3).CountBy(t => Root((int)t[0])).ToDictionary(); kept = [.. kept.Chunk(3).Where(t => size[Root((int)t[0])] * 50 > kept.Length / 3).SelectMany(t => t)];
        return new(silk.Name, new Mesh(at, kept) { Shading = silk.Mesh.Shading }, [.. silk.Palette], [.. Undo(from, silk)], held, []);
    }

    /// <summary>The form of a head with its hair: how far it reaches in each direction from its middle, smoothed, because cloth spans over what is hollow.</summary>
    private sealed class Shell
    {
        private const int Around = 48, Up = 24; private readonly float[,] _far = new float[Around, Up + 1]; public static readonly Vector3 Middle = new(0, 1.425f, -.005f); private const float Low = -1.05f, High = PI / 2;
        public Shell(IEnumerable<Vector3> points)
        {
            foreach (var p in points) { var d = p - Middle; float r = d.Length(), up = Asin(Math.Clamp(d.Y / r, -1, 1)); if (up < Low || r > .20f) continue; int a = ((int)Round(Atan2(d.X, d.Z) / Tau * Around) + Around) % Around, b = (int)Round((up - Low) / (High - Low) * Up); _far[a, b] = MathF.Max(_far[a, b], r); }
            for (int round = 0; round < 12; round++)
            {
                var was = (float[,])_far.Clone(); for (int a = 0; a < Around; a++) for (int b = 0; b <= Up; b++) { float sum = 0; int n = 0; for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) { int v = b + y; if (v < 0 || v > Up || was[(a + x + Around) % Around, v] == 0) continue; sum += was[(a + x + Around) % Around, v]; n++; } if (n > 0) _far[a, b] = round < 4 ? MathF.Max(was[a, b], sum / n) : sum / n; }
                float top = 0; for (int a = 0; a < Around; a++) top += _far[a, Up] / Around; for (int a = 0; a < Around; a++) _far[a, Up] = top;
            }
        }
        public Vector3 On(float a, float up, float off)
        {
            float u = ((a / Tau % 1) + 1) % 1 * Around, v = Math.Clamp((up - Low) / (High - Low) * Up, 0, Up - .001f); int i = (int)u % Around, j = (int)v, k = (i + 1) % Around; float r = float.Lerp(float.Lerp(_far[i, j], _far[k, j], u - (int)u), float.Lerp(_far[i, j + 1], _far[k, j + 1], u - (int)u), v - j) + off; return Middle + new Vector3(Sin(a) * Cos(up), Sin(up), Cos(a) * Cos(up)) * r;
        }
    }

    /// <summary>What is on the head: a cloth over the hair, tied in the nape, or a towel twisted into a band.</summary>
    private static IEnumerable<SkinPart> Tied(Model who, SkinnedModel from, int head, Matrix4x4 undo, int level)
    {
        bool cloth = who.Name is "isa" or "haru" or "tome" or "fuki", band = who.Name is "heita"; if (!cloth && !band) yield break;
        var form = new Shell(from.Parts.Single(p => p.Name == "skin").Mesh.Vertices.ToArray().Concat(Rig($"folk_{who.Made}_hair").Parts[0].Mesh.Vertices.ToArray()).Select(v => v.Position)); var at = new List<Vertex>(); var ix = new List<uint>(); int fine = level switch { 0 => 1, 1 => 2, _ => 4 };
        void Sheet(int across, int along, Func<float, float, Vector3> f, Func<float, float, Vector2> uv, Func<float, float, Vector3> tint)
        {
            uint start = (uint)at.Count; for (int j = 0; j <= along; j++) for (int i = 0; i <= across; i++) { float u = i / (float)across, v = j / (float)along; const float E = .004f; var n = Vector3.Cross(f(u, MathF.Min(1, v + E)) - f(u, MathF.Max(0, v - E)), f(u + E, v) - f(u - E, v)); var p = f(u, v); if (n.LengthSquared() < 1e-16f) n = p - Shell.Middle; at.Add(new(p, Vector3.Normalize(n), new(tint(u, v), 1), uv(u, v))); }
            for (uint j = 0; j < along; j++) for (uint i = 0; i < across; i++) { uint q = start + j * (uint)(across + 1) + i, r = q + (uint)across + 1; ix.AddRange([q, r, r + 1, q, r + 1, q + 1]); }
        }
        // The tail of a cloth: a strip that hangs from a knot and turns over once.
        void End(Vector3 root, Vector3 to, float wide, float curl) => Sheet(8 / fine + 1, 14 / fine + 1, (u, v) => { var p = Vector3.Lerp(root, to, v) + new Vector3(0, .012f * Sin(v * PI), -.012f * v * v); float w = wide * (.30f + .70f * Smooth(0, .5f, v)), s = (u - .5f) * 2; return p + new Vector3(Cos(curl * v) * s * w, 0, Sin(curl * v) * s * w) + new Vector3(0, 0, .004f * Cos(s * 5 + v * 3)); }, (u, v) => new(u * wide * 2, v * .09f), (_, _) => Vector3.UnitX);
        if (cloth)
        {
            // Straight over the brow, above the ears, and down to the nape, where it is tied.
            float Edge(float a) { a = Abs(IEEERemainder(a, Tau)); return .30f - .32f * Smooth(.35f, 1.35f, a) - .56f * Smooth(1.75f, 2.7f, a); }
            float Pull(float a, float up) { float back = Smooth(1.2f, 2.8f, Abs(IEEERemainder(a, Tau))), low = Smooth(1.1f, -.4f, up); return .0075f + back * low * .0024f * Sin(a * 26 + up * 7) + .0012f * Sin(a * 7 + up * 5 + who.Name.Length); }
            Vector3 On(float u, float v) { float a = Tau * u + PI, edge = Edge(a), t = MathF.Min(1, v / .94f), up = PI / 2 + (edge - PI / 2) * t; float fold = Math.Clamp((v - .94f) / .06f, 0, 1); return form.On(a, up + .012f * Sin(fold * PI), Pull(a, up) + .0028f * Sin(fold * PI * .5f + PI * .5f * MathF.Min(1, MathF.Max(0, (t - .97f) / .03f))) - .0050f * fold); }
            Sheet(96 / fine, 40 / fine, On, (u, v) => { var p = On(u, v); return new(p.X + p.Z * .3f, p.Z - p.Y * .8f); }, (_, _) => Vector3.UnitX);
            if (level < 2) { var knot = form.On(PI, -.30f, .010f); Sheet(16 / fine, 10 / fine, (u, v) => knot + new Vector3(Sin(Tau * u) * Sin(PI * v) * .017f, Cos(PI * v) * .012f, Cos(Tau * u) * Sin(PI * v) * .012f) * (1 + .14f * Sin(Tau * u * 3 + v * 5)), (u, v) => new(u * .06f, v * .04f), (_, _) => Vector3.UnitX); End(knot + new Vector3(.006f, -.004f, 0), knot + new Vector3(.034f, -.060f, -.006f), .017f, .9f); End(knot + new Vector3(-.006f, -.004f, 0), knot + new Vector3(-.026f, -.072f, -.004f), .016f, -.7f); }
            var (tone, other, cut) = who.Name switch { "isa" => (new Vector4(.050f, .080f, .135f, .92f), new Vector4(.42f, .42f, .39f, 0), new Vector4(4, .022f, .4f, 0)), "haru" => (new(.40f, .37f, .32f, .92f), new(.13f, .045f, .035f, 0), new(1, .040f, .5f, 0)), _ => (new Vector4(.33f, .32f, .29f, .92f), new Vector4(.08f, .11f, .15f, 0), new Vector4(2, .028f, .4f, 0)) };
            yield return new("cloth", new Mesh([.. at], [.. ix]) { Shading = Worn("folk_robe", true).With("tone", tone).With("other", other).With("cut", cut) }, [head], [undo], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), at.Count)], []);
        }
        else
        {
            // Two ends of a towel wound round each other.
            Vector3 Line(float a) { float near = Abs(IEEERemainder(a, Tau)); return form.On(a, .36f - .30f * Smooth(.5f, 2.6f, near), .0025f); }
            for (int s = 0; s < 2; s++) { float half = s * PI; Vector3 Way(float a) { var p = Line(a); var o = Vector3.Normalize((p - Shell.Middle) with { Y = 0 }); float w = a * 11 + half; return p + (o * Cos(w) * .8f + Vector3.UnitY * Sin(w)) * .0052f; } Sheet(220 / fine, 8 / fine + 2, (v, u) => { float a = Tau * v + .9f; var c = Way(a); var t = Vector3.Normalize(Way(a + .02f) - Way(a - .02f)); var x = Vector3.Normalize(Vector3.Cross(t, Vector3.UnitY)); var y = Vector3.Cross(x, t); return c + (x * Cos(Tau * u) + y * Sin(Tau * u)) * (.0066f + .0006f * Sin(a * 60)); }, (u, v) => new(u, v), (u, v) => Vector3.Lerp(new(.40f, .37f, .31f), new(.06f, .09f, .17f), Sin(Tau * v) > .82f ? .8f : 0)); }
            if (level < 2) for (int s = -1; s <= 1; s += 2) { var knot = Line(.9f); var o = Vector3.Normalize((knot - Shell.Middle) with { Y = 0 }); var to = knot + o * .010f + new Vector3(0, s * .016f + .003f, 0) + Vector3.Cross(o, Vector3.UnitY) * (.024f * s); Sheet(10 / fine + 2, 12 / fine + 1, (u, v) => { var p = Vector3.Lerp(knot - o * .002f, to, v); var x = Vector3.Normalize(Vector3.Cross(to - knot, o)); float r = .0062f + .0030f * Sin(v * 2.6f); return p + (x * Cos(Tau * u) + o * Sin(Tau * u) * .55f) * r * (v > .98f ? 0 : 1); }, (u, v) => new(u, v), (_, v) => new Vector3(.40f, .37f, .31f) * (.75f + .25f * v)); }
            yield return new("cloth", new Mesh([.. at], [.. ix]) { Material = new PbrMaterial(Vector4.One, 0, .9f), Shading = null }, [head], [undo], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), at.Count)], []);
        }
        static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    }
}
