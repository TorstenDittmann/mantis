using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A snow monkey, modeled in code: a bare red face and ears, short fur over the head and body, and long hair in a ruff
/// around the face and down the shoulders. Metres, Y up, facing +Z, with the head's joint at the origin.
/// </summary>
internal sealed class Monkey
{
    /// <summary>One amount of detail: how finely the skin is cut, the layers of fur and the share of the long hairs.</summary>
    public sealed record Detail(Mesh Face, Mesh Ears, Mesh HeadFur, Mesh HeadHair, Mesh BodyFur, Mesh BodyHair, Mesh FurShadow, Mesh BodyShadow)
    {
        public int Triangles => (Face.IndexCount + Ears.IndexCount + HeadFur.IndexCount + HeadHair.IndexCount + BodyFur.IndexCount + BodyHair.IndexCount) / 3;
    }

    public static readonly Vector3 LeftEye = new(.0178f, .0085f, .0475f), Body = new(0, -.215f, -.045f);
    public const float EyeSize = .0098f;

    public Detail[] Levels { get; }
    public Mesh Eye { get; }
    public Mesh Catchlight { get; }
    public Mesh Lid { get; }

    public Monkey(Assets assets)
    {
        var skin = assets.Surface("skin").CreateMaterial(new PbrMaterial(Vector4.One, 0, .47f)
        {
            Scatter = new(.52f, .2f, .12f), ScatterDepth = .005f
        });
        // Ears are thin enough for light to pass through.
        var ear = assets.Surface("skin").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f)
        {
            Scatter = new(.5f, .2f, .12f), ScatterDepth = .004f, Translucency = new(.85f, .32f, .22f)
        });
        var fur = assets.Surface("hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .42f) { Hair = new(Depth: .02f, Backlight: .55f, Upright: true) });
        var hair = assets.Surface("hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .36f) { Hair = new(Depth: .022f, Backlight: .8f) });
        var map = FurShells.Map(256, 40, .6f, seed: 4);

        // The fur's own skin dives below the bare face at its edge.
        var head = Wrap(p => Skull(p) + .0016f * Smooth(1.25f, .95f, FaceEdge(p)), Vector3.Zero, .02f, .125f, 132, 104, HeadColor);
        var body = Wrap(Torso, Body, .05f, .36f, 128, 88, BodyColor);
        var headHair = Ruff(head);
        var bodyHair = Coat(body);
        var face = Wrap(Skull, Vector3.Zero, .02f, .125f, 300, 220, FaceColor);
        var ears = Ears(28);
        Levels =
        [
            Build(face, ears, 26, 1, 0),
            Build(Wrap(Skull, Vector3.Zero, .02f, .125f, 150, 110, FaceColor), Ears(14), 11, .4f, 4),
            Build(Wrap(Skull, Vector3.Zero, .02f, .125f, 76, 56, FaceColor), Ears(7), 6, .3f, 2)
        ];
        Eye = Ball(EyeSize, 40, d =>
        {
            float a = Acos(Math.Clamp(d.Z, -1, 1));
            float angle = Atan2(d.Y, d.X);
            float rays = .5f + .31f * Sin(angle * 23 + a * 3) + .19f * Sin(angle * 13 - a * 6);
            var iris = Vector3.Lerp(new(.085f, .034f, .014f), new(.29f, .12f, .041f), rays);
            iris *= .22f + .78f * Smooth(.65f, .51f, a);
            var eye = Vector3.Lerp(new(.004f), iris, Smooth(.28f, .33f, a));
            return Vector3.Lerp(eye, new(.11f, .064f, .039f), Smooth(.66f, .74f, a));
        }, new PbrMaterial(Vector4.One, 0, .14f));
        Catchlight = Ball(.00059f, 8, _ => Vector3.One, new PbrMaterial(Vector4.One, 0, .4f, new(1.8f, 2, 2.2f)));
        Lid = LidShell(skin);

        Detail Build(Mesh face, Mesh ears, int shells, float keep, int pieces)
        {
            var headFur = Fur(head, HeadCover, .017f, HeadComb, 7, shells);
            var bodyFur = Fur(body, _ => 1, .03f, BodyComb, 9, shells);
            return new(With(face, skin), With(ears, ear), headFur, Hairs(headHair, keep, pieces), bodyFur, Hairs(bodyHair, keep, pieces),
                Fur(head, HeadCover, .017f, HeadComb, 7, 4), Fur(body, _ => 1, .03f, BodyComb, 9, 4));
        }
        Mesh Fur(Mesh on, Func<Vertex, float> cover, float length, Func<Vertex, Vector3> comb, float tiling, int shells)
        {
            var mesh = FurShells.Build(on, fur.Factors, map, length, tiling, shells, comb, cover);
            return new(mesh.Vertices, mesh.Indices) { Shading = fur, Maps = mesh.Maps, Uv1 = mesh.Uv1 };
        }
        Mesh Hairs(List<HairStrand> strands, float keep, int pieces)
        {
            var mesh = HairStrands.Build(strands, hair.Factors, keep, pieces);
            return new(mesh.Vertices, mesh.Indices) { Shading = hair };
        }
    }

    private static Mesh With(Mesh mesh, ShaderMaterial look) => new(mesh.Vertices, mesh.Indices) { Shading = look };

    private static float Smooth(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    // Distances to simple solids, and a union that melts two of them together.
    private static float Egg(Vector3 p, Vector3 at, Vector3 r)
    {
        p -= at;
        float a = (p / r).Length(), b = (p / (r * r)).Length();
        return b < 1e-6f ? -Min(r.X, Min(r.Y, r.Z)) : a * (a - 1) / b;
    }

    private static float Rod(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
    {
        var ab = b - a;
        float t = Math.Clamp(Vector3.Dot(p - a, ab) / ab.LengthSquared(), 0, 1);
        return Vector3.Distance(p, a + ab * t) - float.Lerp(ra, rb, t);
    }

    private static float Melt(float a, float b, float k)
    {
        float h = Max(k - Abs(a - b), 0) / k;
        return Min(a, b) - h * h * k * .25f;
    }

    private static float Carve(float a, float b, float k) => -Melt(-a, b, k);

    private static float Skull(Vector3 p)
    {
        // Both halves are alike.
        var q = p with { X = Abs(p.X) };
        float d = Egg(q, new(0, .016f, -.012f), new(.054f, .053f, .064f));
        d = Melt(d, Egg(q, new(0, -.012f, .022f), new(.040f, .046f, .036f)), .02f);
        // Brow, cheekbones and the short muzzle.
        d = Melt(d, Rod(q, new(0, .0225f, .0500f), new(.031f, .0195f, .0400f), .0078f, .0068f), .012f);
        d = Melt(d, Egg(q, new(.027f, -.011f, .038f), new(.014f, .012f, .013f)), .014f);
        d = Melt(d, Egg(q, new(0, -.031f, .050f), new(.0225f, .0185f, .0245f)), .018f);
        d = Melt(d, Egg(q, new(0, -.047f, .046f), new(.0165f, .0110f, .0165f)), .012f);
        // Sockets, and a soft bag below each eye.
        d = Carve(d, Egg(q, new(.0180f, .0085f, .0590f), new(.0105f, .0066f, .0110f)), .007f);
        d = Melt(d, Rod(q, new(.0095f, -.0015f, .0530f), new(.0255f, -.0010f, .0480f), .0022f, .0022f), .006f);
        // The bridge of the nose, its broad tip and two slanted nostrils.
        d = Melt(d, Rod(q, new(0, .0120f, .0530f), new(0, -.0150f, .0700f), .0046f, .0056f), .010f);
        d = Melt(d, Egg(q, new(.0046f, -.0190f, .0720f), new(.0056f, .0042f, .0046f)), .005f);
        d = Carve(d, Rod(q, new(.0030f, -.0215f, .0775f), new(.0062f, -.0190f, .0755f), .0016f, .0012f), .0025f);
        // The closed mouth follows the muzzle, with a slight drop at each corner.
        float crease = Rod(q, new(0, -.0375f, .0745f), new(.0125f, -.0372f, .0690f), .0003f, .0003f);
        crease = Min(crease, Rod(q, new(.0125f, -.0372f, .0690f), new(.0225f, -.039f, .0520f), .0003f, .0003f));
        d += .0022f * Exp(-crease * crease / 3.2e-6f);
        // Lips swell on both sides of it, and a groove runs down from the nose.
        d -= .00051f * Exp(-(crease - .0045f) * (crease - .0045f) / 5e-6f);
        d += .0007f * Exp(-q.X * q.X / 2e-6f) * Smooth(-.036f, -.030f, p.Y) * Smooth(-.021f, -.025f, p.Y) * Smooth(.05f, .06f, p.Z);
        // Wrinkles fan out from the corners of the eyes and cross the brow.
        float brow = Smooth(.016f, .026f, p.Y) * Smooth(.045f, .032f, p.Y) * Smooth(.02f, .04f, p.Z);
        d += .00016f * brow * Sin(p.Y * 1500 + 3 * Cos(p.X * 60) + 1.5f * Sin(p.X * 210));
        float bag = Smooth(.014f, .0f, Abs(p.Y + .006f)) * Smooth(.004f, .012f, q.X) * Smooth(.036f, .026f, q.X) * Smooth(.03f, .045f, p.Z);
        d += .000067f * bag * Sin(p.Y * 1900 - q.X * 420 + 2.5f * Sin(q.X * 310 + p.Y * 130));
        return d;
    }

    private static float Torso(Vector3 p)
    {
        var q = p with { X = Abs(p.X) };
        float d = Egg(q, new(0, -.27f, -.045f), new(.118f, .165f, .105f));
        d = Melt(d, Egg(q, new(.088f, -.185f, -.030f), new(.058f, .075f, .060f)), .06f);
        d = Melt(d, Rod(q, new(0, -.16f, -.045f), new(0, -.02f, -.020f), .072f, .046f), .05f);
        return d;
    }

    /// <summary>Lay a net around a solid by walking out from a point inside. It is finest straight ahead.</summary>
    private static Mesh Wrap(Func<Vector3, float> solid, Vector3 center, float from, float to, int columns, int rows, Func<Vector3, Vector3, Vector3> paint)
    {
        var vertices = new Vertex[(columns + 1) * (rows + 1)];
        Parallel.For(0, rows + 1, r =>
        {
            float y = 2f * r / rows - 1;
            // Rows crowd together a little below the horizon, where the features are.
            float up = PI / 2 * (.55f * y + .45f * y * y * y) - .22f * (1 - y * y);
            for (int c = 0; c <= columns; c++)
            {
                float x = 2f * c / columns - 1, around = PI * (.42f * x + .58f * x * x * x);
                var way = new Vector3(Cos(up) * Sin(around), Sin(up), Cos(up) * Cos(around));
                // Step inward from outside, then halve the last step.
                float far = to, near = to;
                while (near > from && solid(center + way * near) > 0) { far = near; near -= .0025f; }
                for (int k = 0; k < 12; k++)
                {
                    float middle = (near + far) / 2;
                    if (solid(center + way * middle) > 0) far = middle; else near = middle;
                }
                var p = center + way * near;
                const float e = .0004f;
                var normal = Vector3.Normalize(new Vector3(
                    solid(p + new Vector3(e, 0, 0)) - solid(p - new Vector3(e, 0, 0)),
                    solid(p + new Vector3(0, e, 0)) - solid(p - new Vector3(0, e, 0)),
                    solid(p + new Vector3(0, 0, e)) - solid(p - new Vector3(0, 0, e))) + way * 1e-6f);
                // Equal steps of the coordinates cover about equal lengths, so that hairs stay the same size.
                vertices[r * (columns + 1) + c] = new(p, normal, new(paint(p, normal), 1), new(around / Tau, up / PI * .8f));
            }
        });
        var indices = new uint[columns * rows * 6];
        for (int r = 0, n = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                uint a = (uint)(r * (columns + 1) + c), b = a + (uint)columns + 1;
                foreach (uint i in (ReadOnlySpan<uint>)[a, a + 1, b + 1, a, b + 1, b]) indices[n++] = i;
            }
        return new(vertices, indices);
    }

    // 1 at the edge of the bare face, less inside. The face is a heart: wide at the eyes, with a peak of fur on the brow.
    private static float FaceEdge(Vector3 p)
    {
        if (p.Z < .004f) return 3;
        float x = Abs(p.X) / .0385f, y = (p.Y + .010f) / (p.Y > -.010f ? .040f + .006f * Min(x, 1) : .046f);
        return Sqrt(x * x + y * y) + Smooth(.03f, .004f, p.Z);
    }

    private static float HeadCover(Vertex v) => .10f * Smooth(.90f, 1.1f, FaceEdge(v.Position)) + .90f * Smooth(1.0f, 1.9f, FaceEdge(v.Position));

    private static Vector3 Along(Vector3 way, Vector3 normal) => way - normal * Vector3.Dot(way, normal);

    private static Vector3 HeadComb(Vertex v)
    {
        // Back over the crown, out and down along the cheeks.
        var p = v.Position;
        var way = new Vector3(p.X * 12, p.Y > .02f ? .25f : -.7f, -1f);
        return Along(Vector3.Normalize(way), v.Normal) * 1.1f;
    }

    private static Vector3 BodyComb(Vertex v)
    {
        var p = v.Position;
        // Small clumps break up the straight parting below the chin.
        float curl = .12f * Sin(p.X * 153 + 2 * Sin(p.Y * 92)) + .08f * Cos(p.Z * 180 - p.Y * 41);
        return Along(Vector3.Normalize(new Vector3(p.X * 3 + curl, -1, -.2f)), v.Normal) * 1.2f;
    }

    // Colors are linear light.
    private static readonly Vector3 Pale = new(.50f, .37f, .25f), Brown = new(.15f, .090f, .048f), Grey = new(.25f, .175f, .115f);

    private static float Patches(Vector3 p) => .5f + .25f * Sin(p.X * 71 + 2 * Sin(p.Y * 53)) + .25f * Sin(p.Z * 63 + p.Y * 47);

    private static Vector3 HeadColor(Vector3 p, Vector3 n) =>
        Vector3.Lerp(Vector3.Lerp(Pale, Grey, Smooth(1.2f, 2.2f, FaceEdge(p))), Brown, .45f * Patches(p) * Smooth(1.3f, 2.5f, FaceEdge(p)));

    private static Vector3 BodyColor(Vector3 p, Vector3 n) =>
        Vector3.Lerp(Vector3.Lerp(Grey, Pale, Smooth(.2f, .9f, n.Z) * Smooth(.1f, .03f, Abs(p.X))), Brown, .5f * Patches(p * .6f));

    private static Vector3 FaceColor(Vector3 p, Vector3 n)
    {
        var q = p with { X = Abs(p.X) };
        var color = new Vector3(.60f, .235f, .175f);
        float eyes = Exp(-(Vector3.DistanceSquared(q, new(.018f, .008f, .052f)) / 1.6e-4f));
        float cheeks = Exp(-(Vector3.DistanceSquared(q, new(.028f, -.014f, .046f)) / 1.8e-4f));
        color = Vector3.Lerp(color, new(.56f, .135f, .10f), .75f * Max(eyes, cheeks));
        color = Vector3.Lerp(color, new(.66f, .33f, .25f), .7f * Exp(-Vector3.DistanceSquared(q, new(0, -.034f, .068f)) / 2.4e-4f));
        color = Vector3.Lerp(color, new(.50f, .15f, .115f), .6f * Exp(-Vector3.DistanceSquared(q, new(0, -.017f, .076f)) / 5e-5f));
        // Dark rims of the lids, nostrils and mouth.
        float rim = Smooth(.0035f, 0, Abs(Egg(q, new(.0180f, .0085f, .0560f), new(.0105f, .0066f, .0110f))));
        return Vector3.Lerp(color, new(.17f, .045f, .035f), .55f * rim);
    }

    private static Mesh Ears(int n)
    {
        // A shallow cup with a rolled rim, one on each side, half buried in the fur.
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        foreach (int side in (int[])[1, -1])
        {
            var place = Matrix4x4.CreateRotationY(side * .95f) * Matrix4x4.CreateRotationZ(-side * .12f) * Matrix4x4.CreateTranslation(side * .0600f, .012f, -.004f);
            foreach (int face in (int[])[1, -1])
            {
                int start = vertices.Count;
                Vector3 At(float r, float a)
                {
                    var (s, c) = SinCos(a);
                    float lobe = 1 + .10f * s - .10f * Smooth(.3f, 1, -s);
                    float x = .0185f * r * c * lobe, y = .0240f * r * s * lobe;
                    float z = .0075f * r * r - .0030f * Smooth(.82f, 1, r) + .0022f * Exp(-(r - .55f) * (r - .55f) / .012f) * Smooth(-.4f, .6f, s);
                    return new(x, y, z + face * .0007f * (1 - r * r * r * r));
                }
                for (int j = 0; j <= n; j++)
                    for (int k = 0; k <= 2 * n; k++)
                    {
                        float r = Max((float)j / n, .001f), a = Tau * k / (2 * n);
                        var p = At(r, a);
                        var normal = Vector3.Normalize(Vector3.Cross(At(r + .004f, a) - p, At(r, a + .004f / r) - p)) * face;
                        var tone = Vector3.Lerp(new(.55f, .16f, .12f), new(.62f, .25f, .19f), r);
                        vertices.Add(new(Vector3.Transform(p, place), Vector3.TransformNormal(normal, place), new(tone, 1), new(.1f * p.X / .02f, .1f * p.Y / .02f)));
                        if (j == n || k == 2 * n) continue;
                        uint i = (uint)(start + j * (2 * n + 1) + k), o = i + (uint)(2 * n) + 1;
                        indices.AddRange(face > 0 ? [i, o, o + 1, i, o + 1, i + 1] : [i, o + 1, o, i, i + 1, o + 1]);
                    }
            }
        }
        return new([.. vertices], [.. indices]);
    }

    // Long hair in a ring around the face and over the crown.
    private static List<HairStrand> Ruff(Mesh head)
    {
        var roots = HairStrands.Scatter(head, 15000, 7, v => Smooth(1.08f, 1.5f, FaceEdge(v.Position)) * (.35f + .65f * Smooth(3, 1.6f, FaceEdge(v.Position))));
        return Grow(roots, HeadComb, HeadColor, r => float.Lerp(.022f, .043f, Smooth(.02f, -.03f, r.Position.Y) * Smooth(-.05f, .0f, r.Position.Z)));
    }

    private static List<HairStrand> Coat(Mesh body)
    {
        var roots = HairStrands.Scatter(body, 15000, 11, v => Smooth(-.36f, -.30f, v.Position.Y));
        return Grow(roots, BodyComb, BodyColor, _ => .052f);
    }

    private static List<HairStrand> Grow(HairRoot[] roots, Func<Vertex, Vector3> comb, Func<Vector3, Vector3, Vector3> paint, Func<HairRoot, float> length)
    {
        var strands = new List<HairStrand>(roots.Length);
        foreach (var root in roots)
        {
            float a = root.Random, b = a * 97 % 1, c = a * 1013 % 1, long_ = length(root) * (.6f + .4f * b);
            var lean = comb(new(root.Position, root.Normal, default, default));
            // Neighbors lean the same way, which gathers the hair into locks.
            var cell = root.Position * 150;
            var lock_ = new Vector3(Sin(cell.X + 2 * Sin(cell.Y)), Sin(cell.Y * 1.3f + cell.Z), Sin(cell.Z * 1.1f + 2 * Sin(cell.X))) * .22f;
            var stray = new Vector3(a - .5f, b - .5f, c - .5f) * .35f;
            var points = new Vector3[8];
            var at = root.Position;
            for (int k = 0; k < points.Length; k++)
            {
                points[k] = at;
                float t = (float)k / (points.Length - 1);
                var way = root.Normal * (.85f - .55f * t) + lean * (.35f + .5f * t) + (lock_ + stray) * (.3f + t) - Vector3.UnitY * (.45f * t * t);
                at += Vector3.Normalize(way) * long_ / (points.Length - 1);
            }
            var tone = paint(root.Position, root.Normal) * (.75f + .5f * c);
            strands.Add(new(points, .00016f) { Root = tone * .45f, Tip = Vector3.Lerp(tone, Pale, .45f) });
        }
        return strands;
    }

    private static Mesh Ball(float size, int n, Func<Vector3, Vector3> paint, PbrMaterial material)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int j = 0; j <= n; j++)
            for (int k = 0; k <= 2 * n; k++)
            {
                // The pole looks ahead, so rings of vertices follow the iris.
                float a = PI * j / n * (.35f + .65f * j / n), b = PI * k / n;
                var d = new Vector3(Sin(a) * Cos(b), Sin(a) * Sin(b), Cos(a));
                // The cornea stands out over the iris.
                vertices.Add(new(d * size * (1 + .06f * Smooth(.62f, .2f, a)), d, new(paint(d), 1), default));
                if (j == n || k == 2 * n) continue;
                uint i = (uint)(j * (2 * n + 1) + k), o = i + (uint)(2 * n) + 1;
                indices.AddRange([i, o, o + 1, i, o + 1, i + 1]);
            }
        return new([.. vertices], [.. indices]) { Material = material };
    }

    // Half a ball that turns around the eye's axis: the upper lid, or the lower one upside down.
    private static Mesh LidShell(ShaderMaterial skin)
    {
        const int N = 28;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int j = 0; j <= N; j++)
            for (int k = 0; k <= N; k++)
            {
                // From the rim, which lies in the plane that faces ahead, up and over to the back.
                float around = PI * k / N, over = PI * .75f * j / N;
                var d = new Vector3(Cos(around), Sin(around) * Sin(over), Sin(around) * Cos(over));
                float thick = 1.075f + .035f * Exp(-j * j / 3f);
                var tone = Vector3.Lerp(new(.20f, .05f, .04f), new(.52f, .15f, .115f), Smooth(0, 5, j));
                vertices.Add(new(d * EyeSize * thick, d, new(tone, 1), new(d.X * .1f, over * .06f)));
                if (j == N || k == N) continue;
                uint i = (uint)(j * (N + 1) + k), o = i + N + 1;
                indices.AddRange([i, i + 1, o + 1, i, o + 1, o]);
            }
        return new([.. vertices], [.. indices]) { Shading = skin };
    }
}
