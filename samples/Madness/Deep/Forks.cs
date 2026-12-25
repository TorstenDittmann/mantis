using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What tells the mouths of the burrows apart for somebody who runs. Air comes down the way home from outside: it is clear and cold, and hoarfrost has grown thick
/// and white around that mouth. The other mouths are warm: mist creeps out of them, black slime hangs from their rims, and birds stand in them.
/// </summary>
internal sealed class Forks
{
    /// <summary>Where a mouth begins, in metres from the middle of its fork.</summary>
    private const float Mouth = 4.4f;
    private static readonly float[] Homes = [.. Burrows.Forks.Select(f => Burrows.Home.Near(f).S)];

    /// <summary>How much hoarfrost lies at a place, from 0 to 1.</summary>
    public static float Cold(Vector3 p)
    {
        var (s, off) = Burrows.Home.Near(p + new Vector3(0, -Burrows.Half, 0)); if (off > 3.1f) return 0; float best = 0;
        foreach (float from in Homes) { float ahead = s - from; best = MathF.Max(best, MathF.Min(Math.Clamp((ahead - 3) / 1.4f, 0, 1), Math.Clamp((15 - ahead) / 9, 0, 1))); } return best * Math.Clamp((3.1f - off) / .5f, 0, 1) * (1 - Warm(p));
    }
    /// <summary>How much warm air comes out of a wrong mouth at a place, from 0 to 1.</summary>
    public static float Warm(Vector3 p)
    {
        float best = 0; foreach (var path in Burrows.Wrong) { var (s, off) = path.Near(p + new Vector3(0, -Burrows.Half, 0)); if (off < 4) best = MathF.Max(best, MathF.Min(Math.Clamp((s - 1.5f) / 2.5f, 0, 1), Math.Clamp((path.Length - 3 - s) / 6, 0, 1))); } return best;
    }
    /// <summary>How thick the mist wants to be there: gone where the cold air blows, twice as thick in the warm mouths.</summary>
    public static float Mist(Vector3 p)
    {
        float warm = Warm(p); var (s, off) = Burrows.Home.Near(p); float draught = off < 3.2f ? Homes.Max(from => Math.Clamp((s - from - 1) / 2, 0, 1) * Math.Clamp((26 - s + from) / 6, 0, 1)) : 0; return Math.Clamp(1 + warm * .95f - draught * (1 - warm), 0, 1.95f);
    }

    private Batch? _frost, _slime; private static readonly Mesh Flake = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.34f, .38f, .41f, 1), 0, .5f) };
    public void Load()
    {
        var random = new Mason(911); var blades = new List<Instance>(); var hanging = new List<Instance>();
        foreach (float from in Homes) for (int i = 0; i < 3400; i++)
        {
            // Thickest on the rim itself, and thinner the further one goes in. It grows toward the wind.
            float deep = MathF.Pow(random.Next(), 2.6f), s = from + Mouth + deep * 8, w = (random.Next() - .5f) * 15.6f; if (MathF.Abs(w) < 1.3f) continue; var (at, into) = Bore.Outline(w); Vector3 right = Burrows.Home.Right(s), way = Burrows.Home.Way(s), p = Burrows.Home.At(s) + right * at.X + new Vector3(0, at.Y, 0), n = right * into.X + new Vector3(0, into.Y, 0);
            if (SeededNoise.Fractal(new Vector2(s * 1.3f, w * 1.1f), 2, 611) < -.22f + deep * .4f) continue; float size = (.07f + .30f * MathF.Pow(random.Next(), 3)) * (1.15f - .75f * deep);
            var up = Vector3.Normalize(n * .75f + way * .8f + new Vector3(random.Next() - .5f, random.Next() - .5f, random.Next() - .5f) * .9f); var side = Vector3.Normalize(Vector3.Cross(up, MathF.Abs(up.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var front = Vector3.Cross(side, up); p -= n * .015f; float wide = size * .42f, white = .75f + .3f * random.Next();
            blades.Add(new(new Matrix4x4(side.X * wide, side.Y * wide, side.Z * wide, 0, up.X * size, up.Y * size, up.Z * size, 0, front.X * wide, front.Y * wide, front.Z * wide, 0, p.X, p.Y, p.Z, 1), new(white, white, white, 1)));
        }
        foreach (var path in Burrows.Wrong) for (int i = 0; i < 110; i++)
        {
            float s = Mouth + 3.5f * MathF.Pow(random.Next(), 2), w = 8 - 3.6f * random.Next(); if (random.Next() < .5f) w = -w; var (at, _) = Bore.Outline(w); float size = .12f + .95f * MathF.Pow(random.Next(), 3), thick = .022f + .03f * random.Next(); hanging.Add(new(Matrix4x4.CreateScale(thick, size, thick) * Matrix4x4.CreateRotationY(i) * Matrix4x4.CreateTranslation(path.At(s) + path.Right(s) * at.X + new Vector3(0, at.Y + .015f, 0)), Vector4.One));
        }
        // A fern of ice: a stem with needles on both sides, two of them through each other. It is dark where it grows out of the rock, and only the tips are pale.
        var points = new List<Vertex>(); var order = new List<uint>();
        void Needle(Vector3 from, Vector3 to, Vector3 across, Vector3 face, float dark, float pale)
        {
            for (int turn = -1; turn <= 1; turn += 2)
            {
                uint first = (uint)points.Count; var n = Vector3.Normalize(face * turn + across * .5f + Vector3.UnitY * .3f); points.Add(new(from - across, n, new(dark, dark, dark, 1), default)); points.Add(new(from + across, n, new(dark, dark, dark, 1), default)); points.Add(new(to, n, new(pale, pale, pale, 1), default));
                order.AddRange(Vector3.Dot(Vector3.Cross(across, to - from), face * turn) > 0 ? [first, first + 1, first + 2] : [first, first + 2, first + 1]);
            }
        }
        for (int k = 0; k < 2; k++)
        {
            Vector3 side = k == 0 ? Vector3.UnitX : Vector3.UnitZ, face = k == 0 ? Vector3.UnitZ : Vector3.UnitX; Needle(default, Vector3.UnitY, side * .035f, face, .5f, 1.1f);
            for (int i = 0; i < 6; i++) for (int turn = -1; turn <= 1; turn += 2) { float y = .10f + i * .135f + (turn > 0 ? .05f : 0), far = .42f * (1 - y * .85f); var root = new Vector3(0, y, 0); Needle(root, root + side * (turn * far) + new Vector3(0, far * .95f, 0) + face * (turn * .08f), new Vector3(0, .020f, 0), face, .5f + .2f * y, .7f + .4f * y); }
        }
        _frost = new(new Mesh([.. points], [.. order]) { Material = new PbrMaterial(new(.30f, .35f, .39f, 1), 0, .38f) { Translucency = new(.20f, .25f, .29f) } }, [.. blades]) { Id = "hoarfrost", Passes = RenderPass.Color, StaticTransforms = true };
        _slime = new(Bore.Thread, [.. hanging]) { Id = "slime-mouths", Passes = RenderPass.Color, StaticTransforms = true };
    }

    public void Draw(Scene scene, in Sight sight)
    {
        var eye = sight.Eye; if (Burrows.Forks.Min(f => Vector3.DistanceSquared(f, eye)) > 45 * 45) return; if (_frost is { } frost) scene.Batches.Add(frost); if (_slime is { } slime) scene.Batches.Add(slime);
        // The slime of a wrong mouth gives light from behind the next bend, so that they stand before it as shapes.
        foreach (var path in Burrows.Wrong) if (Vector3.DistanceSquared(path.At(0), eye) < 30 * 30) sight.Lights.Add(LocalLight.Point(path.At(15.5f) + new Vector3(0, 2.4f, 0), new Vector3(.50f, .80f, .40f) * (34 + 6 * MathF.Sin(sight.Seconds * .9f)), 20) with { Scatter = .22f });
        // The frost keeps a little light of its own, so that the mouth is there before the torch finds it.
        foreach (float from in Homes) if (Vector3.DistanceSquared(Burrows.Home.At(from), eye) < 30 * 30) sight.Lights.Add(LocalLight.Point(Burrows.Home.At(from + 6.6f) + new Vector3(0, 2.4f, 0), new Vector3(.54f, .68f, .82f) * 4.5f, 8) with { Scatter = 0 });
        // Splinters of ice that the draught carries out of the way home. In the beam they are streaks.
        var flakes = new List<Instance>();
        foreach (float from in Homes)
        {
            if (Vector3.DistanceSquared(Burrows.Home.At(from), eye) > 30 * 30) continue;
            for (int i = 0; i < 150; i++)
            {
                float a = Hash(i, from), b = Hash(i + 500, from), c = Hash(i + 900, from), fast = 3.6f + 2.4f * c, gone = (a + sight.Seconds * fast / 17) % 1, s = from + 14 - gone * 17, spread = 1.5f * MathF.Sqrt(b), turn = c * 40 + s * .5f; var way = Burrows.Home.Way(s); var (sin, cos) = MathF.SinCos(turn);
                var p = Burrows.Home.At(s) + Burrows.Home.Right(s) * (sin * spread) + new Vector3(0, 2.1f + cos * spread, 0); var side = Burrows.Home.Right(s); float fade = MathF.Min(1, MathF.Min(gone, 1 - gone) * 8), thin = .0035f * fade, long_ = .035f + .05f * c;
                flakes.Add(new(new Matrix4x4(side.X * thin, side.Y * thin, side.Z * thin, 0, 0, thin, 0, 0, way.X * long_, 0, way.Z * long_, 0, p.X, p.Y, p.Z, 1), Vector4.One));
            }
        }
        if (flakes.Count > 0) scene.Batches.Add(new(Flake, [.. flakes]) { Id = "draught", Passes = RenderPass.Color });
        static float Hash(int i, float s) { float x = MathF.Sin(i * 12.9898f + s * 3.17f) * 43758.547f; return x - MathF.Floor(x); }
    }
}
