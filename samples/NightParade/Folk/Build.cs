using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>What a body is built like, so that one knows somebody by the outline alone. Everybody wears one of a few robes, and here it is filled in another way.</summary>
internal sealed partial class Likeness
{
    /// <summary>How wide somebody is at the shoulders, the breast, the waist, the hips and the hem; how far the belly stands out and the upper back is bent, in metres; how thick the arms are, how wide the cuffs, how large the hands and the head. Then how deep the folds of the skirt fall, how far the years have bent somebody, how far the skirt is pulled up, whether the sleeves are tied back, and whether there is an apron of leather. The shoulders stand further out by Broad, in metres, the bags of the sleeves hang deeper by Bag, whoever is Folded never lets the hands hang, and Leg says how thick the calves are.</summary>
    private sealed record Build(float Shoulder = 1, float Breast = 1, float Waist = 1, float Hip = 1, float Hem = 1, float Belly = 0, float Hump = 0, float Arm = 1, float Cuff = 1, float Hand = 1.12f, float Head = 1.12f, float Folds = .040f, float Bent = 0, float Short = 0, bool Bare = false, bool Apron = false, float Broad = 0, float Bag = 0, bool Folded = false, float Leg = 1);
    private static readonly Dictionary<string, Build> Builds = new()
    {
        // A wedge that stands on its point.
        ["genzo"] = new(1.42f, 1.30f, .98f, .88f, .80f, .015f, .035f, 1.16f, 1.20f, 1.34f, 1.10f, .040f, 0, .30f, true, true, .034f, 0, false, 1.22f),
        // A bell with a bent handle.
        ["oyuki"] = new(.90f, .92f, .96f, 1.02f, 1.10f, 0, .050f, .92f, 1.18f, 1.08f, 1.17f, .044f, 1.25f, 0, false, false, -.008f),
        // A reed: narrow shoulders and waist, a long line, and large sleeves.
        ["chiyo"] = new(.84f, .86f, .78f, .94f, 1.20f, 0, -.006f, .86f, 1.30f, 1.02f, 1.13f, .055f, 0, 0, false, false, -.010f, .85f, true),
        // A barrel on two short legs.
        ["gonta"] = new(1.06f, 1.18f, 1.32f, 1.20f, .84f, .150f, 0, 1.22f, 1.08f, 1.22f, 1.18f, .034f, 0, .34f, false, false, .012f, 0, false, 1.16f)
    };
    /// <summary>Whether somebody has a face and hair that are painted, see Art/folk/Bold.cs.</summary>
    private static bool Painted(string made) => Colours.ContainsKey(made);
    private static Build? Built(Model who) => Builds.GetValueOrDefault(who.Name) ?? Builds.GetValueOrDefault(who.Made);

    /// <summary>The same robe, filled by this body. Every bone has its own say about the places that hang on it.</summary>
    private static List<SkinPart> Filled(List<SkinPart> parts, SkinnedModel from, Build b, bool sits, int seed, int level)
    {
        float own = seed % 97 * .37f, calm = level == 2 ? .55f : 1; bool cloth = false;
        var rest = Worlds([.. from.Bones]); Vector3 On(string bone) => rest[from.FindBone(bone)].Translation; float hips = On("hips").Y, neck = On("neck").Y, Belt = .865f + (sits ? neck - 1.225f : 0), floor = sits ? hips - .30f : .06f; var axis = On("spine"); var kind = new int[from.Bones.Count]; var ends = new (Vector3 A, Vector3 B, float From, float To)[from.Bones.Count];
        for (int i = 0; i < kind.Length; i++)
        {
            string name = from.Bones[i].Name; string side = name.EndsWith(".L", StringComparison.Ordinal) ? ".L" : ".R"; if (name.StartsWith("arm", StringComparison.Ordinal)) { kind[i] = 1; ends[i] = (On("arm" + side), On("elbow" + side), Lerp(b.Shoulder, b.Arm, .6f), b.Arm); }
            else if (name.StartsWith("elbow", StringComparison.Ordinal)) { kind[i] = 1; ends[i] = (On("elbow" + side), On("hand" + side), b.Arm, b.Cuff); } else if (name is "root" or "hips" or "spine" or "chest" or "neck" || name.StartsWith("collar", StringComparison.Ordinal) || name.StartsWith("thigh", StringComparison.Ordinal) || name.StartsWith("knee", StringComparison.Ordinal)) kind[i] = 2;
        }
        float Wide(float y)
        {
            float t = (y - hips) / (neck - hips); if (t < 0) return Lerp(b.Hip, b.Hem, Smooth_(Math.Clamp((hips - y) / (hips - floor), 0, 1))); (float T, float V)[] k = [(0, b.Hip), (.28f, b.Waist), (.62f, b.Breast), (.90f, b.Shoulder), (1.1f, Lerp(1, b.Shoulder, .55f))]; int i = 0; while (i + 2 < k.Length && t > k[i + 1].T) i++; return Lerp(k[i].V, k[i + 1].V, Smooth_(Math.Clamp((t - k[i].T) / (k[i + 1].T - k[i].T), 0, 1)));
        }
        Vector3 Go(int bone, Vector3 p)
        {
            if (kind[bone] == 1) { var (a, c, f, g) = ends[bone]; var way = c - a; float t = Math.Clamp(Vector3.Dot(p - a, way) / way.LengthSquared(), 0, 1); var on = a + way * t; var off = (p - on) * Lerp(f, g, t); if (cloth) { off.Y -= MathF.Max(0, -off.Y) * (.10f + b.Bag); float l = off.Length(); if (l > 1e-4f) off *= 1 + .013f * calm * Sleeve(bone, t, off) / MathF.Max(l, .03f); } return on + off; }
            if (kind[bone] != 2) return p; if (cloth) { var out_ = new Vector3(p.X, 0, p.Z - axis.Z); p += out_ / MathF.Max(out_.Length(), .02f) * Fold(p).Out; } float w = Wide(p.Y), at = (p.Y - hips) / (neck - hips), front = Math.Clamp((p.Z - axis.Z) / .10f, -1, 1); return new(p.X * w, p.Y, axis.Z + (p.Z - axis.Z) * w + b.Belly * MathF.Max(0, front) * Exp(-(at - .20f) * (at - .20f) / .07f) * (1 - .35f * Math.Clamp(Abs(p.X) / .2f, 0, 1)) - b.Hump * MathF.Max(0, -front) * Exp(-(at - .80f) * (at - .80f) / .05f));
        }
        // Cloth hangs from the belt in a few folds that open toward the hem, round on the back and sharp in the valley, and no two of them are equal. Above the belt it bags, and runs in lines from the shoulders to the knot.
        (float Out, float Open) Fold(Vector3 p)
        {
            float round = Atan2(p.X, p.Z - axis.Z), d = Belt - p.Y; if (d > 0 && !sits)
            {
                float t = Math.Clamp(d / (Belt - floor), 0, 1), u = round * 9 / Tau + .42f * Sin(round * 2 + own) + .30f * Sin(round * 3 + own * 2.3f) + .16f * Sin(d * 5 + own + round), each = Mantis.Core.SeededNoise.At((int)((Floor(u) % 9 + 9) % 9) + seed % 50 * 9, 931), ridge = Pow(Abs(Sin(PI * u)), .65f), deep = (.35f + .65f * each) * (.18f + .82f * Pow(t, .7f)) * Math.Clamp(d / .05f, 0, 1);
                return (b.Folds * calm * 1.7f * deep * (ridge - .55f), 1 - 1.15f * MathF.Min(1, deep * 1.6f) * Pow(1 - ridge, 1.6f));
            }
            if (d > 0) return (0, 1); d = -d; float bag = Math.Clamp(d / .02f, 0, 1) * Exp(-(d - .035f) * (d - .035f) / .0011f), gather = Exp(-d / .055f) * Sin(round * 15 + 1.5f * Sin(round * 2 + own)), run = Sin((Abs(p.X) * .85f + d * .62f) * 40 + own) * Math.Clamp(d / .08f, 0, 1) * Math.Clamp((.44f - d) / .12f, 0, 1);
            return (calm * (.020f * bag + .008f * gather + .008f * run), 1 - .52f * MathF.Max(0, -gather) - .46f * MathF.Max(0, -run));
        }
        float Sleeve(int bone, float t, Vector3 off) => Sin(t * 13 + Atan2(off.Y, off.X) * 1.0f + own + bone);
        return [.. parts.Select(part => part.Name == "tail" ? part : part.With(Dressed_(part)))];
        Mesh Dressed_(SkinPart part)
        {
            cloth = part.Name is "silk" or "shade" or "apron"; const float E = .004f; var at = part.Mesh.Vertices.ToArray(); for (int i = 0; i < at.Length; i++)
            {
                var v = at[i]; var p = Place(part, i, v.Position); var u = Vector3.Normalize(Vector3.Cross(v.Normal, Abs(v.Normal.Y) < .9f ? Vector3.UnitY : Vector3.UnitX)); var w = Vector3.Cross(v.Normal, u); var n = Vector3.Cross(Place(part, i, v.Position + u * E) - p, Place(part, i, v.Position + w * E) - p); at[i] = v with { Position = p, Normal = n.LengthSquared() > 1e-14f ? Vector3.Normalize(n) : v.Normal, Color = part.Name is "silk" or "apron" ? v.Color with { X = v.Color.X * Shade(part, i, v.Position) } : v.Color };
            }
            return part.Mesh.Shading != null ? new(at, [.. part.Mesh.Indices]) { Shading = part.Mesh.Shading } : new(at, [.. part.Mesh.Indices]) { Material = part.Mesh.Material };
        }
        Vector3 Place(SkinPart part, int i, Vector3 p) { var w = part.Influences[i]; var to = Go(part.Palette[w.A], p) * w.Weights.X; if (w.Weights.Y > 0) to += Go(part.Palette[w.B], p) * w.Weights.Y; if (w.Weights.Z > 0) to += Go(part.Palette[w.C], p) * w.Weights.Z; if (w.Weights.W > 0) to += Go(part.Palette[w.D], p) * w.Weights.W; return to; }
        float Shade(SkinPart part, int i, Vector3 p)
        {
            var w = part.Influences[i]; float arm = 0, body = 0; int on = -1; foreach (var (j, x) in ((int, float)[])[(w.A, w.Weights.X), (w.B, w.Weights.Y), (w.C, w.Weights.Z), (w.D, w.Weights.W)]) if (kind[part.Palette[j]] == 1) { arm += x; if (x > 0) on = part.Palette[j]; } else body += x;
            float s = body * Fold(p).Open; if (on >= 0) { var (a, c, _, _) = ends[on]; var way = c - a; float t = Math.Clamp(Vector3.Dot(p - a, way) / way.LengthSquared(), 0, 1); s += arm * (1 - .47f * MathF.Max(0, -Sleeve(on, t, p - a - way * t))); } return s / MathF.Max(arm + body, 1e-4f);
        }
        static float Lerp(float a, float b, float t) => a + (b - a) * t; static float Smooth_(float t) => t * t * (3 - 2 * t);
    }

    /// <summary>Legs that carry somebody: a thin ankle, a full calf, a knee, and gaiters of dark cloth wound round the shin. Feet in sandals stand below them.</summary>
    private static void Calves(List<SkinPart> parts, SkinnedModel from, Model who, Matrix4x4[] rest, float thick, Vector4 cloth)
    {
        int[] thighs = [from.FindBone("thigh.L"), from.FindBone("thigh.R")], knees = [from.FindBone("knee.L"), from.FindBone("knee.R")]; Matrix4x4 Undo(int b) => Matrix4x4.Invert(rest[b], out var to) ? to : default; int[] four = [knees[0], thighs[0], knees[1], thighs[1]];
        for (int k = 0; k < parts.Count; k++) if (parts[k].Name is "sock" or "tabi") { var p = parts[k]; parts[k] = new(p.Name, new Mesh([.. p.Mesh.Vertices.Select(v => v with { Color = new(1, .06f, 0, 1), UV = new(v.Position.X, v.Position.Y + v.Position.Z) })], Only(p.Mesh, v => v.Position.Y < .092f)) { Shading = who.Flesh }, [.. p.Palette], [.. p.Palette.Select(Undo)], [.. p.Influences], []); }
        // How thick the leg is at a height, in front and behind.
        static float At(float y, ReadOnlySpan<float> v) { float t = Math.Clamp((y - .06f) / .07f, 0, v.Length - 1.001f); int i = (int)t; t -= i; t = t * t * (3 - 2 * t); return v[i] + (v[i + 1] - v[i]) * t; }
        parts.Add(Tube("legs", .30f, .62f, 6, 0, who.Flesh)); parts.Add(Tube("gaiter", .074f, .352f, 22, .005f, Worn("folk_robe", true).With("tone", cloth).With("other", cloth).With("cut", new Vector4(0, .02f, .2f, 0))));
        SkinPart Tube(string name, float low, float high, int rows, float over, ShaderMaterial of)
        {
            const int Round = 16; var at = new List<Vertex>(); var ix = new List<uint>(); var hold = new List<SkinWeights>(); for (int side = 0; side < 2; side++)
            {
                var knee = rest[knees[side]].Translation; float s = side == 0 ? 1 : -1; uint start = (uint)at.Count; for (int j = 0; j <= rows; j++) for (int n = 0; n <= Round; n++)
                {
                    float y = low + (high - low) * j / rows, a = Tau * n / Round, front = At(y, [.030f, .032f, .036f, .041f, .044f, .049f, .052f, .056f, .062f]), back = At(y, [.030f, .034f, .056f, .068f, .056f, .044f, .050f, .062f, .070f]), wide = At(y, [.030f, .034f, .045f, .053f, .049f, .046f, .051f, .060f, .068f]); float z = Cos(a);
                    float turn = over > 0 ? (y * 26 + s * a / Tau + 4) % 1 : 0, wound = over * (1 + .9f * turn) * (j == rows ? .2f : 1); var p = new Vector3(Sin(a) * (wide * thick + wound), y, z * ((z > 0 ? front : back) * thick + wound) - .006f); at.Add(new(p + new Vector3(knee.X, 0, knee.Z), Vector3.Normalize(new(Sin(a), .1f, z)), new(over > 0 ? turn < .16f ? .1f : 1 : .95f, .03f, 0, 1), new(a * .05f + side, y))); float t = Math.Clamp((y - knee.Y) / .09f + .5f, 0, 1); hold.Add(new(side * 2, side * 2 + 1, 0, 0, new(1 - t, t, 0, 0)));
                    if (j < rows && n < Round) { uint q = start + (uint)(j * (Round + 1) + n), up = q + Round + 1; ix.AddRange([q, q + 1, up + 1, q, up + 1, up]); }
                }
            }
            return new(name, new Mesh([.. at], [.. ix]) { Shading = of }, four, [.. four.Select(Undo)], [.. hold], []);
        }
    }
    private static ShaderMaterial Helm => field ??= Files.Surface("folk_helm").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f), Solid_);
    /// <summary>The locks of a painted head, or null for one whose hair is still made of hairs.</summary>
    private static Mesh? Helmet(Model who, int level, bool wet = false)
    {
        var parts = Rig($"folk_{who.Made}_hair").Parts; if (parts[0].Name != "helm") return null; int first = who.Name == "warashi" ? parts.ToList().FindIndex(p => p.Name == "helm_bob") : 0; var m = parts[first + level].Mesh; var (hair, grey, _) = Colours.GetValueOrDefault(who.Name, Colours["oyuki"]); float dark = wet ? .6f : 1; return new([.. m.Vertices], [.. m.Indices]) { Shading = Helm.With("tone", new Vector4(hair.AsVector3() * dark, 0)).With("grey", new Vector4(grey.AsVector3() * dark, grey.W)) };
    }
    /// <summary>The tail behind the tie as one thick rope of three strands.</summary>
    private static SkinPart Rope(Model who, SkinPart tail, SkinnedModel from, int level)
    {
        const int Points = 12; int around = level == 0 ? 18 : level == 1 ? 10 : 6; var rows = tail.Mesh.Vertices; int n = rows.Length / Points; var at = new List<Vertex>(); var ix = new List<uint>(); var weights = new List<SkinWeights>(); var middle = new Vector3[Points]; for (int k = 0; k < Points; k++) { for (int i = 0; i < n; i++) middle[k] += rows[i * Points + k].Position / n; }
        for (int k = 0; k < Points; k++)
        {
            float t = k / (Points - 1f), wide = (.0135f + .0085f * Sin(PI * MathF.Min(1, t * 1.25f))) * (1 - .85f * Pow(t, 4)); var way = Vector3.Normalize(middle[Math.Min(k + 1, Points - 1)] - middle[Math.Max(k - 1, 0)]); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ)); var up = Vector3.Cross(side, way);
            for (int a = 0; a <= around; a++) { float turn = Tau * a / around, lobe = Cos(3 * turn + t * 5); var o = side * Cos(turn) * 1.25f + up * Sin(turn) * .85f; at.Add(new(middle[k] + o * (wide * (1 + .20f * lobe)), Vector3.Normalize(o), new(.2f + .3f * (a * 3 / (around + 1)), .55f + .45f * lobe, 1, 1), new(t * .3f, turn * .02f))); weights.Add(tail.Influences[k]); }
            if (k > 0) for (int a = 0; a < around; a++) { uint q = (uint)((k - 1) * (around + 1) + a), r = q + (uint)around + 1; ix.AddRange([q, q + 1, r + 1, q, r + 1, r]); }
        }
        // Whichever way round it was drawn, the outside is outside.
        var p0 = at[(int)ix[0]]; if (Vector3.Dot(Vector3.Cross(at[(int)ix[1]].Position - p0.Position, at[(int)ix[2]].Position - p0.Position), p0.Normal) < 0) for (int i = 0; i < ix.Count; i += 3) (ix[i + 1], ix[i + 2]) = (ix[i + 2], ix[i + 1]);
        return new("tail", new Mesh([.. at], [.. ix]) { Shading = Helmet(who, 2)!.Shading }, [.. tail.Palette], [.. Undo(from, tail)], [.. weights], []);
    }
}
