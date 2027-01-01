using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>What stands on the skin where a blade goes in, and so what flies away.</summary>
internal enum Coat { None, Hair, Mane, Shell, Cloth, Wood, Paper, Ice, Plate, Straw, Feather }

/// <summary>What was cut lies there afterwards: tufts of the mane, splinters of a shell, of a stem, of ice, scraps of a sleeve or of a paper, straw, feathers, lacquered scales. What is light sinks slowly, what is hard jumps. The rules never read it.</summary>
internal static class Tufts
{
    private const int Lies = 60 * 60;
    private readonly record struct One(Vector3 From, Vector3 Way, float Size, float Lands, Vector3 Rest, Vector3 Up, float Turn, int Shape);
    private static readonly Dictionary<Landed, One[]> Known = [];
    private static readonly Mesh[] Hair = [.. Enumerable.Range(0, 3).Select(Tuft)], Shell = [.. Enumerable.Range(0, 3).Select(i => Flake(i, .10f, new(Vector4.One, 0, .38f)))], Cloth = [.. Enumerable.Range(0, 3).Select(i => Flake(i + 9, .02f, new(Vector4.One, 0, .92f), .5f))], Ice = [.. Enumerable.Range(0, 3).Select(i => Flake(i + 30, .22f, new(Vector4.One, 0, .12f)))], Split = [.. Enumerable.Range(0, 3).Select(Splinter)];

    /// <summary>For the loading bar.</summary>
    internal static IEnumerable<Mesh> Meshes => [.. Hair, .. Shell, .. Cloth, .. Ice, .. Split];

    // Thirty hairs that were held by one bit of skin: close together at the root, and each with a bend of its own.
    private static Mesh Tuft(int kind)
    {
        var points = new List<Vertex>(); var corners = new List<uint>(); const int Hairs = 34, Steps = 4;
        for (int i = 0; i < Hairs; i++)
        {
            float R(int k) => SeededNoise.At(i + kind * 100, k); float a = R(1) * MathF.Tau, wide = .06f * MathF.Sqrt(R(2)), length = .55f + .45f * R(3), bend = (.25f + .35f * R(4)) * (kind == 1 ? 1.5f : 1), thin = .011f + .008f * R(6);
            var root = new Vector3(MathF.Cos(a) * wide, MathF.Sin(a) * wide * .6f, 0); var side = new Vector3(MathF.Cos(a + 1.6f), MathF.Sin(a + 1.6f), 0); uint first = (uint)points.Count; float tone = .55f + .6f * R(7);
            for (int s = 0; s <= Steps; s++)
            {
                float t = s / (float)Steps; var at = root * (1 + 2.2f * t) + new Vector3(.10f * MathF.Sin(R(8) * 6 + t * 3) * t, bend * t * t * .55f, length * t); float w = thin * (1 - .8f * t); var color = new Vector4(new Vector3(tone * (.7f + .5f * t)), 1);
                var n = Vector3.Normalize(Vector3.Cross(side, new Vector3(0, bend * t, length))); if (n.Y < 0) n = -n; points.Add(new(at - side * w, n, color, new(0, t))); points.Add(new(at + side * w, n, color, new(1, t)));
                if (s == Steps) break; uint k = first + (uint)s * 2; corners.AddRange([k, k + 1, k + 2, k + 1, k + 3, k + 2, k, k + 2, k + 1, k + 1, k + 2, k + 3]);
            }
        }
        return new([.. points], [.. corners]) { Material = new(Vector4.One, 0, .62f) };
    }

    // A splinter: four long sides that run out to a point at one end and are torn off at the other.
    private static Mesh Splinter(int kind)
    {
        var points = new List<Vertex>(); var corners = new List<uint>(); float R(int k) => SeededNoise.At(kind + 60, k);
        void Tri(Vector3 a, Vector3 b, Vector3 c, float tone) { var n = Vector3.Normalize(Vector3.Cross(b - a, c - a)); uint k = (uint)points.Count; var color = new Vector4(new Vector3(tone), 1); points.Add(new(a, n, color, default)); points.Add(new(b, n, color, default)); points.Add(new(c, n, color, default)); corners.AddRange([k, k + 1, k + 2]); }
        Vector3 Root(int i) { float a = i * MathF.PI / 2; return new(-.8f - .35f * R(10 + i), .07f * MathF.Sin(a), .13f * MathF.Cos(a)); } Vector3 Waist(int i) { float a = i * MathF.PI / 2 + .4f * R(5); return new(.1f, .06f * MathF.Sin(a) + .05f * R(6), .10f * MathF.Cos(a)); } var tip = new Vector3(1, .10f * R(7), .06f * (R(8) - .5f));
        for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; float tone = i % 2 == 0 ? 1.25f : .75f; Tri(Root(i), Root(j), Waist(i), tone); Tri(Root(j), Waist(j), Waist(i), tone); Tri(Waist(i), Waist(j), tip, tone * 1.1f); Tri(new(-.7f, 0, 0), Root(j), Root(i), 1.8f); }
        return new([.. points], [.. corners]) { Material = new(Vector4.One, 0, .80f) };
    }

    // A broken bit: seven uneven corners, a rim, and a slight bow.
    private static Mesh Flake(int kind, float thick, PbrMaterial made, float bow = .18f)
    {
        var points = new List<Vertex>(); var corners = new List<uint>(); const int Rim = 7;
        Vector3 At(int i, float up) { float a = i * MathF.Tau / Rim + .5f * SeededNoise.At(i + kind * 20, 1), r = .45f + .55f * SeededNoise.At(i + kind * 20, 2); float x = MathF.Cos(a) * r, z = MathF.Sin(a) * r * .6f; return new(x, up + bow * (x * x - z), z); }
        void Tri(Vector3 a, Vector3 b, Vector3 c, float tone) { var n = Vector3.Normalize(Vector3.Cross(b - a, c - a)); uint k = (uint)points.Count; var color = new Vector4(new Vector3(tone), 1); points.Add(new(a, n, color, default)); points.Add(new(b, n, color, default)); points.Add(new(c, n, color, default)); corners.AddRange([k, k + 1, k + 2]); }
        for (int i = 0; i < Rim; i++)
        {
            int j = (i + 1) % Rim; Vector3 a = At(i, thick), b = At(j, thick), c = At(i, -thick), d = At(j, -thick);
            Tri(new(0, thick, 0), b, a, 1); Tri(new(0, -thick, 0), c, d, 1.5f); Tri(a, b, d, 1.9f); Tri(a, d, c, 1.9f);
        }
        return new([.. points], [.. corners]) { Material = made };
    }

    // How far something has come after t seconds that the air holds back.
    private static (float Drag, float Falls) Air(Coat coat) => coat switch { Coat.Hair or Coat.Mane => (4.2f, 1.05f), Coat.Cloth => (3.4f, 1.4f), Coat.Paper => (4.6f, .9f), Coat.Feather => (5.2f, .55f), Coat.Straw => (3.0f, 1.9f), Coat.Wood => (1.0f, 12f), _ => (.5f, 19f) };
    /// <summary>Where something is that has flown for so many seconds.</summary>
    internal static Vector3 Way(Vector3 from, Vector3 way, Coat coat, float t) { var (k, falls) = Air(coat); float s = (1 - MathF.Exp(-k * t)) / k; return from + way * s - new Vector3(0, falls * (t - s), 0); }
    private static Vector3 Way(in One o, Coat coat, float t) => Way(o.From, o.Way, coat, t);
    /// <summary>The three shapes that such pieces have.</summary>
    internal static Mesh[] Shapes(Coat coat) => coat switch { Coat.Hair or Coat.Mane => Hair, Coat.Straw or Coat.Wood or Coat.Feather => Split, Coat.Ice => Ice, Coat.Shell or Coat.Plate => Shell, _ => Cloth };

    private static One[] Throw(Landed b, Vector3 eye)
    {
        var seen = Vector3.Normalize(eye - b.At); var way = Vector3.Normalize(b.Way + seen * .45f + new Vector3(0, .45f, 0)); int n = b.Coat switch { Coat.Hair or Coat.Mane => b.Heavy ? 24 : 14, Coat.Shell or Coat.Plate => b.Heavy ? 16 : 9, Coat.Ice or Coat.Wood => b.Heavy ? 26 : 11, Coat.Straw or Coat.Feather or Coat.Paper => b.Heavy ? 15 : 7, _ => b.Heavy ? 7 : 4 }; var all = new One[n];
        for (int i = 0; i < n; i++)
        {
            float R(int k) => (SeededNoise.Hash((int)b.Tick, 300 + i, k) & 0xffff) / 65535f; var round = new Vector3(R(1) * 2 - 1, R(2) * 2 - 1, R(3) * 2 - 1);
            float size = b.Coat switch { Coat.Hair or Coat.Mane => .07f + .11f * R(4) * R(9), Coat.Shell or Coat.Plate => .008f + .024f * R(4) * R(5), Coat.Ice => .012f + .042f * R(4) * R(5), Coat.Wood => .022f + .075f * R(4) * R(5), Coat.Straw => .05f + .07f * R(4), Coat.Feather => .035f + .035f * R(4), _ => .018f + .030f * R(4) }, fast = b.Coat is Coat.Shell or Coat.Plate or Coat.Ice or Coat.Wood ? 1.6f + 2.4f * R(6) : 2.6f + 4.4f * R(6);
            var one = new One(b.At + seen * .06f + round * .04f, way * fast + round * (.35f * fast), size, 0, default, Vector3.UnitY, R(7) * MathF.Tau, (int)(R(8) * 2.99f));
            float t = .05f; var p = one.From; for (; t < 5; t += .03f) { p = Way(one, b.Coat, t); if (p.Y <= Ground.Floor(p with { Y = b.At.Y }) + .008f) break; }
            float h = Ground.Floor(p with { Y = b.At.Y }); bool boards = h > Ground.Height(p.X, p.Z) + .02f; float dx = boards ? 0 : Ground.Height(p.X + .1f, p.Z) - h, dz = boards ? 0 : Ground.Height(p.X, p.Z + .1f) - h; all[i] = one with { Lands = t, Rest = new(p.X, h + .009f, p.Z), Up = Vector3.Normalize(new(-dx, .1f, -dz)) };
        }
        return all;
    }

    private static readonly List<Instance>[] Lists = [.. Enumerable.Range(0, 3).Select(_ => new List<Instance>())];
    public static void Draw(Canvas canvas, ProjectGame game)
    {
        foreach (var coat in (Coat[])[Coat.Hair, Coat.Mane, Coat.Shell, Coat.Cloth, Coat.Wood, Coat.Paper, Coat.Ice, Coat.Plate, Coat.Straw, Coat.Feather])
        {
            foreach (var list in Lists) list.Clear(); var tint = coat switch { Coat.Hair => new Vector4(.125f, .098f, .074f, 1), Coat.Mane => new(.52f, .48f, .42f, 1), Coat.Shell => new(.085f, .095f, .055f, 1), Coat.Wood => new(.42f, .26f, .13f, 1), Coat.Paper => new(.74f, .62f, .42f, 1), Coat.Ice => new(.50f, .72f, .84f, 1), Coat.Plate => new(.22f, .045f, .035f, 1), Coat.Straw => new(.46f, .35f, .15f, 1), Coat.Feather => new(.060f, .055f, .075f, 1), _ => new(.035f, .040f, .055f, 1) };
            foreach (var b in game.Hunter.Blows)
            {
                if (b.Coat != coat) continue; float t = (game.Tick - b.Tick + canvas.Turns) / 60; if (t < 0 || t * 60 > Lies) continue;
                if (!Known.TryGetValue(b, out var all)) { if (Known.Count > 40) Known.Clear(); Known[b] = all = Throw(b, game.Hunter.Eyes); }
                foreach (var o in all)
                {
                    bool lies = t >= o.Lands; float s = MathF.Min(t, o.Lands), spin = coat is Coat.Shell or Coat.Plate or Coat.Ice or Coat.Wood ? 17 : 5; var at = lies ? o.Rest : Way(o, coat, t);
                    // In the last moment it turns flat, so that it does not jump when it lies.
                    float flat = Math.Clamp((o.Lands - s) * 5, 0, 1); var turn = Matrix4x4.CreateFromYawPitchRoll(o.Turn + s * spin * .3f, MathF.Sin(o.Turn + s * spin) * 1.2f * flat, MathF.Cos(o.Turn * 2 + s * spin * .8f) * 1.1f * flat);
                    var height = coat is Coat.Hair or Coat.Mane ? .30f + .70f * flat : 1; float size = o.Size * Math.Clamp((Vector3.Distance(at, canvas.Eye) - .4f) / 1.1f, .05f, 1); Lists[o.Shape].Add(new(turn * Matrix4x4.CreateScale(size, size * height, size) * Canvas.Upright(Vector3.Lerp(o.Up, Vector3.UnitY, flat)) * Matrix4x4.CreateTranslation(at), tint));
                }
            }
            var shapes = Shapes(coat);
            for (int i = 0; i < 3; i++) if (Lists[i].Count > 0) canvas.Scene.Batches.Add(new(shapes[i], [.. Lists[i]]) { Id = "tufts", Passes = RenderPass.Color });
        }
    }
}
