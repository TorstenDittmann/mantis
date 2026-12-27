using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>Many people wear the same robe in other colours, and some have the same head. What is the same lies in memory once.</summary>
internal sealed partial class Likeness
{
    /// <summary>What hangs on one bone, such as hair that is tied up, a hat, or an eye. It bends nowhere, so it is an ordinary mesh.</summary>
    private sealed record Pin(string Name, Mesh Mesh, int Bone, Matrix4x4 Undo);

    private static readonly ConcurrentDictionary<(ulong, int, int), Mesh> Meshes = []; private static readonly ConcurrentDictionary<(string, string, ulong), SkinPart> Parts = [];

    private static (SkinnedModel, Pin[]) Settled(string of, List<SkinPart> parts, SkinnedModel from, bool keep = true)
    {
        var rest = Worlds([.. from.Bones]); var pins = new List<Pin>(); var bend = new List<SkinPart>();
        foreach (var part in parts)
        {
            var m = part.Mesh; ulong sum = Sum<Vertex>(Sum<uint>(17, m.Indices), m.Vertices);
            if (part.Palette.Count == 1 && part.Morphs.Count == 0)
            {
                // Arrays of its own: the renderer packs a mesh that never bends into half the size.
                var one = !keep ? new([.. m.Vertices], [.. m.Indices]) : Meshes.GetOrAdd((sum, m.VertexCount, m.IndexCount), _ => new([.. m.Vertices], [.. m.Indices])); int bone = part.Palette[0];
                pins.Add(new(part.Name, Looks(one, m), bone, Matrix4x4.Invert(rest[bone], out var undo) ? undo : throw new InvalidDataException("A bone has no size.")));
            }
            else if (!keep) bend.Add(part);
            else
            {
                foreach (var w in part.Influences) sum = Mixed(Mixed(Mixed(sum, (ulong)(uint)(w.A | w.B << 8 | w.C << 16 | w.D << 24)), BitConverter.SingleToUInt32Bits(w.Weights.X) | (ulong)BitConverter.SingleToUInt32Bits(w.Weights.Y) << 32), BitConverter.SingleToUInt32Bits(w.Weights.Z)); foreach (int b in part.Palette) sum = Mixed(sum, (ulong)b);
                var one = Parts.GetOrAdd((of, part.Name + part.Morphs.Count, sum), _ => part); bend.Add(one == part ? part : one.With(Looks(one.Mesh, m)));
            }
        }
        return (new([.. bend], [.. from.Bones], []), [.. pins]);
    }
    // Under a hat or in the bath somebody has the same hair as at home.
    private static IEnumerable<Mesh> Combed(Model who, int level, bool wet)
    {
        if (Helmet(who, level, wet) is { } helm) return [helm];
        var made = Enumerable.Range(0, 3).Select(k => who.Pins[level + 3 * k]).FirstOrDefault(p => p != null && level > 0)?.Where(p => p.Name is "hair" or "veil").ToArray(); if (made is not { Length: > 0 }) return Comb(who, Rig($"folk_{who.Made}_hair").Parts[0], level, false, wet).Select(c => c.Mesh);
        var (locks, strand) = wet ? who.Drenched : (who.Lock, who.Strand); return made.Select((p, i) => new Mesh(p.Mesh.Vertices, p.Mesh.Indices) { Shading = p.Name == "veil" ? who.Veil : i == 0 ? locks : strand });
    }
    private static Mesh Looks(Mesh form, Mesh look) => look.Shading != null ? new(form.Vertices, form.Indices) { Shading = look.Shading } : new(form.Vertices, form.Indices) { Material = look.Material };
    private static ulong Mixed(ulong sum, ulong x) { sum = (sum ^ x) * 0x9E3779B97F4A7C15; return sum ^ sum >> 29; }
    private static ulong Sum<T>(ulong sum, T[] of) where T : unmanaged { foreach (ulong x in MemoryMarshal.Cast<T, ulong>(of)) sum = Mixed(sum, x); return of.Length % 2 == 1 && of is uint[] odd ? Mixed(sum, odd[^1]) : sum; }

    /// <summary>
    /// Brows and lashes lie in the model as rows of four points, as the hair does, and each is a tube with three sides here. UV holds a number for the hair and how thick it is.
    /// A shape of the face moves the points, and the tube is made anew from where they are then.
    /// </summary>
    private static SkinPart Bristles(SkinnedModel of, SkinPart part, ShaderMaterial look)
    {
        const int Points = 4, Sides = 3; var alone = new SkinnedModel([part], [.. of.Bones], []); var rows = part.Mesh.Vertices; int hairs = rows.Length / Points;
        (Vector3[], Vector3[]) Tubes(Vertex[] at)
        {
            var place = new Vector3[at.Length * Sides]; var normal = new Vector3[place.Length]; for (int h = 0; h < hairs; h++)
            {
                var side = Vector3.Zero; for (int k = 0; k < Points; k++)
                {
                    int i = h * Points + k; float t = k / (Points - 1f); var way = Vector3.Normalize(at[h * Points + Math.Min(k + 1, Points - 1)].Position - at[h * Points + Math.Max(k - 1, 0)].Position); side -= way * Vector3.Dot(side, way); if (side.LengthSquared() < 1e-6f) side = Vector3.Cross(way, Abs(way.Y) < .9f ? Vector3.UnitY : Vector3.UnitX); side = Vector3.Normalize(side); var up = Vector3.Cross(way, side);
                    for (int j = 0; j < Sides; j++) { var n = side * Cos(Tau * j / Sides) + up * Sin(Tau * j / Sides); place[i * Sides + j] = at[i].Position + n * (rows[i].UV.Y / 1000 * .5f * (1 - .8f * t * t)); normal[i * Sides + j] = n; }
                }
            }
            return (place, normal);
        }
        var (rest, out_) = Tubes(rows); var ix = new uint[hairs * (Points - 1) * Sides * 6]; int next = 0; for (int h = 0; h < hairs; h++) for (int k = 0; k + 1 < Points; k++) for (int j = 0; j < Sides; j++) { uint a = (uint)((h * Points + k) * Sides + j), b = (uint)((h * Points + k) * Sides + (j + 1) % Sides); foreach (uint i in (ReadOnlySpan<uint>)[a, b, b + Sides, a, b + Sides, a + Sides]) ix[next++] = i; }
        var shapes = new List<MorphTarget>(); var pose = alone.CreatePose(); var weights = new float[alone.Morphs.Count]; foreach (string shape in part.Morphs)
        {
            Array.Clear(weights); weights[alone.FindMorph(shape)] = 1; pose.SetMorphs(weights); var moved = pose.Mesh.Vertices; var (now, turned) = Tubes(moved);
            bool Still(int i) { int h = i / Sides / Points * Points; for (int k = 0; k < Points; k++) if ((moved[h + k].Position - rows[h + k].Position).LengthSquared() > 1e-10f) return false; return true; }
            shapes.Add(new(shape, [.. now.Select((p, i) => Still(i) ? default : p - rest[i])], [.. turned.Select((n, i) => Still(i) ? default : n - out_[i])]));
        }
        return new(part.Name, new Mesh([.. rest.Select((p, i) => new Vertex(p, out_[i], new(rows[i / Sides].UV.X, 0, 0, 1), new(rows[i / Sides].UV.X, i / Sides % Points / (Points - 1f))))], ix) { Shading = look }, [.. part.Palette], [.. Undo(of, part)], [.. Enumerable.Range(0, rest.Length).Select(i => part.Influences[i / Sides])], [.. shapes]);
    }
}
