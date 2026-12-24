using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The land of chapter 1: the black beach, the wall of ice two hundred feet high with the gully through it, and Mount Erebus smoking behind.</summary>
internal sealed class Barrier : Place
{
    private TerrainGeometry? _ground; private readonly List<Mesh> _wall = []; private Mesh? _peak; private ParticleEmitter? _smoke; private Level _level = null!;
    /// <summary>The top of the volcano. It is 3800 metres high and sixteen kilometres away.</summary>
    public static readonly Vector3 Crater = new(6400, 3790, -15200);

    public override void Lay(World world, Level level) { _level = level; level.Land(South.Height, new(0, -160), 460, stuff: (x, z) => z > -92 ? Stuff.Gravel : Stuff.Snow); }

    // ---- The wall follows the coast from west to east and goes into the gully and out again.

    private static List<(Vector2 At, Vector2 Out)> Line()
    {
        var points = new List<Vector2>(); for (float x = -2400; x < -420; x += 9) points.Add(new(x, South.Edge(x))); var (left, right) = (Mouth(-1), Mouth(1)); for (float x = -420; x < left.X; x += 1.1f) points.Add(new(x, South.Edge(x)));
        for (float z = left.Y; z > -428; z -= 1.1f) { var (m, h) = South.Gully(z); points.Add(new(m - h, z)); } for (float z = -428; z < right.Y; z += 1.1f) { var (m, h) = South.Gully(z); points.Add(new(m + h, z)); } for (float x = right.X; x < 420; x += 1.1f) points.Add(new(x, South.Edge(x))); for (float x = 420; x < 2400; x += 9) points.Add(new(x, South.Edge(x)));
        // Smooth the corners at the mouth, then find which way is out: the left hand side of the way west to east is the land.
        for (int pass = 0; pass < 5; pass++) { var old = points.ToArray(); for (int i = 1; i < old.Length - 1; i++) points[i] = old[i] * .5f + (old[i - 1] + old[i + 1]) * .25f; }
        var line = new List<(Vector2, Vector2)>(); for (int i = 0; i < points.Count; i++) { var d = points[Math.Min(points.Count - 1, i + 3)] - points[Math.Max(0, i - 3)]; d = Vector2.Normalize(d); line.Add((points[i], new(-d.Y, d.X))); } return line;
        static Vector2 Mouth(int side) { float z = South.Front; for (int i = 0; i < 6; i++) { var (m, h) = South.Gully(z); z = South.Edge(m + side * h); } var (middle, half) = South.Gully(z); return new(middle + side * half, z); }
    }

    /// <summary>How far the ice stands out from the plain line: buttresses, slabs that split off, layers that weathered back, and a cornice.</summary>
    private static float Relief(float along, float y, float top, out float crack)
    {
        // Vertical cracks lean and wander. Between two of them the face is a slab with its own depth.
        float lean = along + 1.9f * MathF.Sin(y * .07f + along * .02f) + 3.5f * (SeededNoise.Fractal(new Vector2(along * .06f, y * .045f), 3, 21) - .5f); var a = SeededNoise.Cells(new Vector2(lean / 13, y / 95 + 5), 22); var b = SeededNoise.Cells(new Vector2(lean / 4.6f, y / 24), 23);
        float edgeA = a.Second - a.Nearest, edgeB = b.Second - b.Nearest; crack = MathF.Max(1 - South.Smooth(0, .13f, edgeA), .55f * (1 - South.Smooth(0, .11f, edgeB)));
        float slab = 5.2f * a.Id + 1.5f * b.Id, high = y / top; float big = 7 * (SeededNoise.Fractal(new Vector2(along / 46, 3), 3, 24) - .3f);
        float layers = .55f * SeededNoise.Value(y * .55f + SeededNoise.Value(along * .02f, 27) * 4, 25) + .3f * SeededNoise.Fractal(new Vector2(along * .5f, y * .9f), 3, 26); return MathF.Max(.2f, big + slab + layers - 3.4f * crack + 1.2f * South.Smooth(.90f, .99f, high) + 2.6f * MathF.Pow(1 - high, 3));
    }

    public override IEnumerable<float> Load(World world)
    {
        _wall.Clear(); var line = Line(); var far = new float[line.Count]; for (int i = 1; i < far.Length; i++) far[i] = far[i - 1] + Vector2.Distance(line[i].At, line[i - 1].At); const int up = 58, part = 160; yield return .02f;
        for (int start = 0; start < line.Count - 1; start += part)
        {
            int count = Math.Min(part, line.Count - 1 - start); var at = new Vector3[count + 1, up + 3]; var tone = new Vector4[count + 1, up + 3]; var uv = new Vector2[count + 1, up + 3];
            for (int i = 0; i <= count; i++)
            {
                int k = start + i; var (p, o) = line[k]; float along = far[k], foot = MathF.Max(-2.5f, South.Height(p.X + o.X * 3, p.Y + o.Y * 3)) - 1.2f, top = South.Plateau(p.X - o.X * 6, p.Y - o.Y * 6) + .05f, whole = MathF.Max(.4f, top - foot), narrow = Math.Clamp((whole - 4) / 30, 0, 1); bool gully = p.Y < -140 && MathF.Abs(p.X) < 40; float calm = gully ? .42f * narrow : narrow;
                for (int j = 0; j < up + 3; j++)
                {
                    float v = MathF.Min(1, j / (float)up), y = foot + whole * v, back = j <= up ? 0 : j == up + 1 ? 2.5f : 8; float r = Relief(along, (y - foot) * (South.Top / whole), South.Top, out float crack) * calm; if (j > up) { r = r * .7f - back; y = top + .15f; }
                    at[i, j] = new(p.X + o.X * r, y, p.Y + o.Y * r); float rounding = South.Smooth(.965f, 1, v); if (j == up) at[i, j].Y -= .25f; tone[i, j] = new(j >= up ? 1 : .55f * rounding + .33f * South.Smooth(.5f, .95f, v) * SeededNoise.Value(new Vector2(along / 7, y / 3), 29), Math.Clamp(.18f + .75f * crack + .35f * MathF.Pow(1 - v, 2), 0, 1), 0, 1 - .55f * crack); uv[i, j] = j <= up ? new(along, y) : new(p.X + o.X * r, p.Y + o.Y * r);
                }
            }
            var points = new Vertex[(count + 1) * (up + 3)]; var corners = new List<uint>(); for (int i = 0; i <= count; i++) for (int j = 0; j < up + 3; j++) { var du = at[Math.Min(count, i + 1), j] - at[Math.Max(0, i - 1), j]; var dv = at[i, Math.Min(up + 2, j + 1)] - at[i, Math.Max(0, j - 1)]; var n = Vector3.Cross(du, dv); points[i * (up + 3) + j] = new(at[i, j], n.LengthSquared() > 1e-9f ? Vector3.Normalize(n) : new(line[start + i].Out.X, 0, line[start + i].Out.Y), tone[i, j], uv[i, j]); }
            for (int i = 0; i < count; i++) for (int j = 0; j < up + 2; j++) { uint a = (uint)(i * (up + 3) + j), b = a + up + 3; corners.Add(a); corners.Add(b); corners.Add(b + 1); corners.Add(a); corners.Add(b + 1); corners.Add(a + 1); } _wall.Add(new(points, [.. corners]) { Shading = Looks.Cliff }); yield return .1f + .6f * start / line.Count;
        }
        _ground = new(_level.Ground!, (at, n) => { float shore = South.Smooth(1.1f, 2.2f, at.Y + 1.4f * (SeededNoise.Fractal(new Vector2(at.X, at.Z) / 13, 3, 51) - .5f)), inland = South.Smooth(-70, -100, at.Z + 14 * (SeededNoise.Fractal(new Vector2(at.X, at.Z) / 17, 3, 52) - .5f)); float drift = South.Smooth(.52f, .72f, SeededNoise.Fractal(new Vector2(at.X / 15, at.Z / 6), 3, 53)); return new(MathF.Max(inland, shore * drift * South.Smooth(.62f, .82f, n.Y)), 0, 0, 1); }) { Shading = Looks.Land }; _level.GroundDrawn = true; yield return .8f;
        // The volcano: a wide shield, a steeper cone on it, and ridges that the snow leaves bare.
        float High(float x, float z)
        {
            float dx = x - Crater.X, dz = z - Crater.Z, r = MathF.Sqrt(dx * dx + dz * dz); var p = new Vector2(x, z); p += new Vector2(SeededNoise.Fractal(p / 3100, 3, 54), SeededNoise.Fractal(p / 3100, 3, 58)) * 1500; float ridge = 1 - MathF.Abs(SeededNoise.Fractal(p / 1900, 5, 55) * 2 - 1), folds = SeededNoise.Fractal(p / 5200, 4, 56) - .5f;
            float cone = 3700 / (1 + MathF.Pow(r / 5600, 1.75f)) + 420 * MathF.Exp(-r * r / (900f * 900f)), rim = r < 300 ? -200 * (1 - r / 300) : 0; return cone + rim + ((ridge - .7f) * 760 + folds * 900) * South.Smooth(200, 3800, r) * MathF.Exp(-r / 14000) - 420 * South.Smooth(9000, 15500, r);
        }
        var peak = new Shape(); peak.Sheet((u, v) => { float a = -u * MathF.Tau, r = 16500 * MathF.Pow(1 - v, 1.7f); float x = Crater.X + MathF.Cos(a) * r, z = Crater.Z + MathF.Sin(a) * r; return new(x, High(x, z), z); }, 260, 120, (u, v) => { float a = -u * MathF.Tau, r = 16500 * MathF.Pow(1 - v, 1.7f); return new(MathF.Cos(a) * r / 40, MathF.Sin(a) * r / 40); }, (u, v) => { float a = -u * MathF.Tau, r = 16500 * MathF.Pow(1 - v, 1.7f), x = Crater.X + MathF.Cos(a) * r, z = Crater.Z + MathF.Sin(a) * r; float steep = MathF.Abs(High(x + 60, z) - High(x - 60, z)) / 120 + MathF.Abs(High(x, z + 60) - High(x, z - 60)) / 120, rough = SeededNoise.Fractal(new Vector2(x, z) / 420, 4, 57); return new(1 - .95f * South.Smooth(.78f, 1.08f, steep + (rough - .5f) * 1.5f), 0, 0, 1); });
        _peak = peak.Build(Looks.Land.With("span", new Vector4(700, 900, 260, 8)).With("tone", new Vector4(.30f, .28f, .28f, 0))); yield return .9f;
        _smoke = new(new ParticleEffect { Capacity = 160, Rate = .55f, Lifetime = 230, Shape = ParticleShape.Sphere, ShapeSize = new(120), Direction = Vector3.Normalize(new(.35f, 1, .1f)), Spread = .16f, Speed = new(9, 14), Gravity = new(.012f, 0, .006f), Drag = .004f, Size = new(330, 460), SizeCurve = new(.35f, 1.0f, 1.9f, 3.0f), Opacity = new(.0f, .75f, .42f, 0), StartColor = new(.52f, .50f, .49f), EndColor = new(.80f, .80f, .82f), Look = ParticleLook.Puff }, 11, Crater - new Vector3(0, 60, 0), -300); yield return 1;
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_ground == null) return; _ground.AppendVisible(scene, 1920, 1080); var still = new[] { new Instance(Matrix4x4.Identity, Vector4.One) }; foreach (var wall in _wall) scene.Batches.Add(new(wall, still) { StaticTransforms = true, Id = "barrier" });
        if (_peak != null) scene.Batches.Add(new(_peak, still) { StaticTransforms = true, Passes = RenderPass.Color, Id = "erebus" }); if (_smoke != null) { _smoke.Advance(sight.Seconds); _smoke.Draw(scene); }
    }
}
