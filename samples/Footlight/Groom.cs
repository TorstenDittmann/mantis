using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Beard, moustache, brows, lashes, the hair below the cap and the down on the cheeks, hair by hair. Every hair stands on a
/// triangle of the skin and takes over its shapes, so a smile lifts the beard and a blink lowers the lashes.
/// </summary>
internal sealed class Groom
{
    private readonly record struct Root(int A, int B, int C, Vector3 Share, Vector3 At, Vector3 Normal, float Random, Vector4 Paint);

    private readonly SkinnedModel _rig;
    private readonly Mesh _skin;
    private readonly string[] _names;
    private readonly Vector3[][] _shaped;
    private readonly Vector3[] _eyes;

    public Groom(SkinnedModel rig)
    {
        (_rig, _skin) = (rig, rig.Parts[0].Mesh);
        _names = [.. rig.Parts[0].Morphs];
        _shaped = new Vector3[_names.Length][];
        _eyes = [Storyteller.Rest(rig, Storyteller.EyeL), Storyteller.Rest(rig, Storyteller.EyeR)];
        var pose = rig.CreatePose();
        var weights = new float[rig.Morphs.Count];
        for (int s = 0; s < _names.Length; s++)
        {
            weights[rig.FindMorph(_names[s])] = 1;
            pose.SetMorphs(weights);
            _shaped[s] = [.. pose.Meshes[0].Vertices.Select(v => v.Position)];
            weights[rig.FindMorph(_names[s])] = 0;
        }
    }

    // The same places on every machine, spread evenly over the area.
    private List<Root> Scatter(int count, int seed, Func<Vertex, float> density)
    {
        var (v, t) = (_skin.Vertices, _skin.Indices);
        var share = v.Select(density).ToArray();
        var sum = new double[t.Length / 3];
        double all = 0;
        for (int i = 0; i < sum.Length; i++)
        {
            Vertex a = v[t[3 * i]], b = v[t[3 * i + 1]], c = v[t[3 * i + 2]];
            sum[i] = all += Vector3.Cross(b.Position - a.Position, c.Position - a.Position).Length() * (share[t[3 * i]] + share[t[3 * i + 1]] + share[t[3 * i + 2]]);
        }
        var random = new Random(seed);
        var roots = new List<Root>(count);
        for (int k = 0; k < count; k++)
        {
            int i = Array.BinarySearch(sum, (k + random.NextDouble()) / count * all);
            i = Math.Min(i < 0 ? ~i : i, sum.Length - 1);
            float p = Sqrt(random.NextSingle()), q = random.NextSingle();
            roots.Add(On(i, new(1 - p, p * (1 - q), p * q), random.NextSingle()));
        }
        return roots;
    }

    private Root On(int triangle, Vector3 w, float random)
    {
        int a = (int)_skin.Indices[3 * triangle], b = (int)_skin.Indices[3 * triangle + 1], c = (int)_skin.Indices[3 * triangle + 2];
        Vertex x = _skin.Vertices[a], y = _skin.Vertices[b], z = _skin.Vertices[c];
        return new(a, b, c, w, x.Position * w.X + y.Position * w.Y + z.Position * w.Z, Vector3.Normalize(x.Normal * w.X + y.Normal * w.Y + z.Normal * w.Z), random, x.Color * w.X + y.Color * w.Y + z.Color * w.Z);
    }

    // The closest corner of a triangle is close enough for a lash.
    private Root Closest(Vector3 p, float random)
    {
        int best = 0;
        float far = float.MaxValue;
        for (int i = 0; i < _skin.Indices.Length; i++)
        {
            float d = Vector3.DistanceSquared(_skin.Vertices[_skin.Indices[i]].Position, p);
            if (d < far) (best, far) = (i, d);
        }
        return On(best / 3, (best % 3) switch { 0 => Vector3.UnitX, 1 => Vector3.UnitY, _ => Vector3.UnitZ }, random);
    }

    private SkinPart Grow(string name, List<(Root Root, HairStrand Hair)> hairs, int sides = 3, bool lash = false)
    {
        var mesh = HairStrands.Build([.. hairs.Select(h => h.Hair)], new PbrMaterial(Vector4.One, 0, .5f), sides: sides);
        var shapes = new List<MorphTarget>();
        var still = new Vector3[mesh.Vertices.Length];
        for (int s = 0; s < _names.Length; s++)
        {
            var to = _shaped[s];
            var by = new Vector3[mesh.Vertices.Length];
            int at = 0;
            bool any = false;
            foreach (var (root, hair) in hairs)
            {
                int count = hair.Points.Length * sides;
                Vector3 a = _skin.Vertices[root.A].Position, b = _skin.Vertices[root.B].Position, c = _skin.Vertices[root.C].Position, foot = a * root.Share.X + b * root.Share.Y + c * root.Share.Z;
                Vector3 moved = to[root.A] * root.Share.X + to[root.B] * root.Share.Y + to[root.C] * root.Share.Z - foot;
                if (moved.LengthSquared() > 2.5e-9f)
                {
                    any = true;
                    Quaternion turn;
                    if (lash)
                    {
                        // A lid slides around the eye.
                        var eye = _eyes[foot.X > 0 ? 0 : 1];
                        Vector3 f = foot - eye, g = foot + moved - eye;
                        turn = Quaternion.CreateFromAxisAngle(Vector3.UnitX, Atan2(f.Y, f.Z) - Atan2(g.Y, g.Z));
                    }
                    else turn = Between(Vector3.Normalize(Vector3.Cross(b - a, c - a)), Vector3.Normalize(Vector3.Cross(to[root.B] - to[root.A], to[root.C] - to[root.A]) + new Vector3(1e-12f)));
                    for (int k = 0; k < count; k++)
                    {
                        var p = mesh.Vertices[at + k].Position - foot;
                        by[at + k] = moved + Vector3.Transform(p, turn) - p;
                    }
                }
                at += count;
            }
            if (any) shapes.Add(new(_names[s], by, still));
        }
        return Storyteller.Part(_rig, name, mesh, [Storyteller.Head, Storyteller.Neck], Hold, [.. shapes]);

        // The skin of the throat follows the neck too.
        Vector4 Hold(int i)
        {
            float head = Storyteller.Ease(1.555f, 1.60f, mesh.Vertices[i].Position.Y);
            return new(head, 1 - head, 0, 0);
        }
    }

    private static Quaternion Between(Vector3 a, Vector3 b)
    {
        float d = Vector3.Dot(a, b);
        if (!(d > -.9f)) return Quaternion.Identity;
        var c = Vector3.Cross(a, b);
        return Quaternion.Normalize(new(c, 1 + d));
    }

    private static float Hash(float x) { x = Sin(x * 127.1f + 311.7f) * 43758.547f; return x - Floor(x); }
    private static float Wave(Vector3 p, float size, float seed) => Sin(p.X / size + seed + 2 * Sin(p.Y / size * 1.3f + seed * 2)) * Cos(p.Y / size * .9f + p.Z / size + seed * 3);

    // One hair that leaves the skin at an angle and then lies down along a direction.
    private static HairStrand Hair(Root root, Vector3 way, float length, float lift, float curl, float width, int points, float pale, float flat = .75f)
    {
        var n = root.Normal;
        way = Vector3.Normalize(way - n * Vector3.Dot(way, n) + n * 1e-5f);
        var side = Vector3.Cross(n, way);
        var line = new Vector3[points];
        float turn = Hash(root.Random * 91.7f) * Tau, bend = Hash(root.Random * 17.3f) - .5f;
        line[0] = root.At - n * .0004f;
        var p = root.At;
        float step = length / (points - 1);
        for (int k = 1; k < points; k++)
        {
            float t = (k - .5f) / (points - 1), up = lift * (1 - flat * t);
            var d = Vector3.Normalize(way * (1 - .4f * up) + n * up + side * (bend * .5f + curl * Sin(turn + t * 4.2f)) + n * curl * .35f * Cos(turn * 1.7f + t * 4.8f));
            line[k] = p += d * step;
        }
        return new(line, width) { Root = new(pale, 0, root.Random), Tip = new(pale, 1, root.Random) };
    }

    // Thin, isolated hairs disappear between pixels. Represent small locks with one
    // wider taper each, retaining the spread and curl of the individual strands.
    public SkinPart Beard()
    {
        var hairs = new List<(Root, HairStrand)>();
        foreach (var r in Scatter(3600, 11, v => v.Position.Y < 1.665f ? Pow(Math.Clamp(v.Color.Z, 0, 1), .8f) * (v.Position.Y > 1.622f && Abs(v.Position.X) < .036f ? 1.9f : 1) : 0))
        {
            float x = Abs(r.At.X), side = r.At.X < 0 ? -1 : 1, thick = Storyteller.Ease(.1f, .8f, r.Paint.Z), a = Hash(r.Random * 31.1f), b = Hash(r.Random * 57.9f);
            bool lip = r.At.Y > 1.622f && x < .036f && r.At.Z > .13f;
            float chin = Storyteller.Ease(.045f, .012f, x) * Storyteller.Ease(1.612f, 1.592f, r.At.Y) * Storyteller.Ease(.09f, .12f, r.At.Z);
            var way = lip ? new Vector3(side * (.35f + 1.5f * Storyteller.Ease(.002f, .022f, x)), -1, .1f) : new Vector3(-side * .18f * Storyteller.Ease(.03f, .06f, x), -1, .30f + .5f * chin);
            // Neighbors lean the same way and so form small tufts.
            way += .42f * new Vector3(Wave(r.At, .0042f, 1), 0, Wave(r.At, .0042f, 2)) + .2f * new Vector3(Wave(r.At, .0016f, 3), 0, Wave(r.At, .0016f, 4));
            float length = (lip ? .0074f : .0085f + .0095f * chin) * (.35f + .65f * thick) * (.6f + .55f * a);
            float pale = .34f + .36f * chin + .14f * Wave(r.At, .012f, 5) + .55f * (b - .5f);
            hairs.Add((r, Hair(r, way, length, lip ? .38f : .62f, .26f, .00047f + .00019f * a, 6, Math.Clamp(pale, 0, 1))));
        }
        return Grow("beard", hairs);
    }

    public SkinPart Brows()
    {
        var hairs = new List<(Root, HairStrand)>();
        foreach (var r in Scatter(540, 23, v => v.Position.Z > .112f ? Math.Clamp(v.Color.Y, 0, 1) : 0))
        {
            float x = Abs(r.At.X), side = r.At.X < 0 ? -1 : 1, out_ = Storyteller.Ease(.012f, .030f, x), a = Hash(r.Random * 31.1f), b = Hash(r.Random * 57.9f);
            var way = new Vector3(side * (.35f + out_), 1.0f - 1.25f * out_ - .35f * Storyteller.Ease(.035f, .05f, x), 0) + .35f * new Vector3(Wave(r.At, .003f, 1), Wave(r.At, .003f, 2), 0);
            // Old brows have a few hairs that never stop growing.
            float length = (.0072f + .0035f * a) * (b > .9f ? 1.5f : 1);
            hairs.Add((r, Hair(r, way, length, .26f + (b > .9f ? .45f : 0), .14f, .00057f + .00022f * a, 7, Math.Clamp(.40f + .6f * (Hash(r.Random * 77) - .5f), 0, 1), .55f)));
        }
        return Grow("brows", hairs);
    }

    // The edges of the lids of his left eye, from the nose to the temple.
    private static readonly Vector3[] Upper = [new(.0200f, 1.6902f, .1466f), new(.0214f, 1.6910f, .1475f), new(.0238f, 1.6921f, .1489f), new(.0271f, 1.6931f, .1496f), new(.0308f, 1.6938f, .1494f), new(.0342f, 1.6936f, .1490f),
            new(.0373f, 1.6931f, .1481f), new(.0397f, 1.6925f, .1466f), new(.0415f, 1.6919f, .1453f), new(.0427f, 1.6911f, .1439f), new(.0440f, 1.6904f, .1417f)],
        Lower = [new(.0211f, 1.6881f, .1464f), new(.0227f, 1.6877f, .1462f), new(.0247f, 1.6873f, .1468f), new(.0276f, 1.6869f, .1483f), new(.0309f, 1.6866f, .1488f), new(.0346f, 1.6865f, .1483f), new(.0378f, 1.6867f, .1468f),
            new(.0398f, 1.6872f, .1446f), new(.0417f, 1.6877f, .1425f), new(.0440f, 1.6888f, .1402f)];

    private static Vector3 Along(Vector3[] line, float t)
    {
        t = Math.Clamp(t, 0, 1) * (line.Length - 1);
        int i = Math.Min((int)t, line.Length - 2);
        return Vector3.Lerp(line[i], line[i + 1], t - i);
    }

    public SkinPart Lashes()
    {
        var hairs = new List<(Root, HairStrand)>();
        foreach (float side in (ReadOnlySpan<float>)[1, -1])
        foreach (bool upper in (ReadOnlySpan<bool>)[true, false])
        {
            int count = upper ? 105 : 58;
            for (int i = 0; i < count; i++)
            {
                float a = Hash(i * 3.1f + side + (upper ? 7 : 0)), b = Hash(i * 5.7f + side * 2 + (upper ? 9 : 0)), t = (i + .8f * a) / count;
                if (t < .06f) continue;
                Vector3 p = Along(upper ? Upper : Lower, t) * new Vector3(side, 1, 1), eye = _eyes[side > 0 ? 0 : 1];
                var root = Closest(p, a);
                // Out of the lid, forward and then up. They fan out towards the corners and lean together in small groups.
                float group = Hash(Floor(i / 3.4f) + 40 * side) - .5f, fan = (t - .42f) * 1.25f + .30f * group;
                float length = (upper ? .0068f : .0042f) * (.65f + .45f * b) * (.65f + .7f * Sin(PI * Math.Clamp(t * .85f + .12f, 0, 1)) * .6f);
                var out_ = Vector3.Normalize(new Vector3(side * fan, upper ? -.10f : -.45f, 1));
                const int Points = 7;
                var line = new Vector3[Points];
                line[0] = p - out_ * .0004f;
                for (int k = 1; k < Points; k++)
                {
                    float s = (k - .5f) / (Points - 1);
                    var d = Vector3.Normalize(out_ + new Vector3(0, (upper ? 1.35f : -.20f) * s, 0));
                    line[k] = line[k - 1] + d * (length / (Points - 1));
                }
                // The hair moves with the lid from its own foot.
                hairs.Add((root, new(line, upper ? .000105f : .00008f) { Root = new(.12f + .3f * b, .3f, a), Tip = new(.12f + .3f * b, 1, a) }));
            }
        }
        return Grow("lashes", hairs, lash: true);
    }

    public SkinPart Temples()
    {
        var hairs = new List<(Root, HairStrand)>();
        foreach (var r in Scatter(1850, 37, v => v.Position.Z <= .112f && v.Position.Y < 1.75f ? Math.Clamp(v.Color.Y, 0, 1) : 0))
        {
            float side = r.At.X < 0 ? -1 : 1, a = Hash(r.Random * 31.1f), b = Hash(r.Random * 57.9f);
            var way = new Vector3(side * .05f, -1, -.55f) + .35f * new Vector3(0, Wave(r.At, .006f, 1), Wave(r.At, .006f, 2));
            hairs.Add((r, Hair(r, way, (.017f + .008f * a) * (r.At.Z < .02f ? .6f : 1), .35f, .14f, .0005f + .00016f * a, 7, Math.Clamp(.55f + .5f * (b - .5f), 0, 1))));
        }
        return Grow("temples", hairs);
    }

    /// <summary>The head a little below its skin. It casts the shadows, so that light which grazes the skin meets no corners of its triangles.</summary>
    public SkinPart Core()
    {
        const float Deep = .0036f;
        var part = _rig.Parts[0];
        var v = _skin.Vertices.Select(p => p with { Position = p.Position - p.Normal * Deep }).ToArray();
        var still = new Vector3[v.Length];
        return new("core", new(v, _skin.Indices), [.. part.Palette], [.. part.Palette.Select(b => Matrix4x4.CreateTranslation(-Storyteller.Rest(_rig, b)))], [.. part.Influences],
            [.. _names.Select((name, s) => new MorphTarget(name, [.. _shaped[s].Select((p, i) => p - _skin.Vertices[i].Position)], still))]);
    }

    /// <summary>Loose fibers of the wool.</summary>
    public static Mesh Fuzz(Mesh cloth, int count, float length) => HairStrands.Build([.. HairStrands.Scatter(cloth, count, 3).Select(r =>
    {
        float a = Hash(r.Random * 31.1f) * Tau, b = Hash(r.Random * 57.9f);
        var side = Vector3.Normalize(Vector3.Cross(r.Normal, new(Cos(a), Sin(a), .3f)));
        float l = length * (.4f + .8f * b);
        return new HairStrand([r.Position, r.Position + (r.Normal * .55f + side * .3f) * l * .4f, r.Position + (r.Normal * .75f + side * .9f) * l * .75f, r.Position + (r.Normal * (.6f + .5f * b) + side * 1.4f) * l], .00004f);
    })], new PbrMaterial(Vector4.One, 0, .5f));

    /// <summary>Down that only shows where light grazes the face.</summary>
    public SkinPart Down()
    {
        var hairs = new List<(Root, HairStrand)>();
        foreach (var r in Scatter(2800, 51, v => Abs(v.Position.X) > .048f && v.Position.Z > .03f && v.Position.Y is > 1.59f and < 1.70f && v.Color.X > .35f ? 1 - Math.Clamp(v.Color.Z + v.Color.Y, 0, 1) : 0))
        {
            float side = r.At.X < 0 ? -1 : 1, a = Hash(r.Random * 31.1f);
            if (Vector3.Distance(r.At, _eyes[side > 0 ? 0 : 1]) < .0205f) continue;
            hairs.Add((r, Hair(r, new Vector3(side * .5f, -1, -.2f) + .5f * new Vector3(Wave(r.At, .007f, 1), 0, Wave(r.At, .007f, 2)), .0011f + .0011f * a, .55f, .1f, .00003f, 4, 1)));
        }
        return Grow("down", hairs);
    }
}
