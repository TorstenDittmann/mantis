using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The land of chapter 1: the black beach, the wall of ice two hundred feet high with the gully through it, and Mount Erebus smoking behind.</summary>
internal sealed class Barrier : Place
{
    private Blanket? _ground; private readonly List<Mesh> _wall = []; private Mesh? _peak; private ParticleEmitter? _smoke, _plume; private Level _level = null!;
    /// <summary>The top of the volcano. It is 3800 metres high and sixteen kilometres away.</summary>
    public static readonly Vector3 Crater = new(6400, 3790, -15200);

    public override void Lay(World world, Level level)
    {
        _level = level; level.GroundDrawn = _ground != null; Array.Fill(_left, -999); Array.Fill(_right, 999); level.Land(South.Height, new(0, -160), 460, stuff: (x, z) => z > -92 ? Stuff.Gravel : Stuff.Snow);
        // The brink where the camp looks out over the sea hangs twelve metres before the line of the coast. One can stand on it.
        for (float x = 40; x < 100; x += 2) { float edge = South.Edge(x + 1), high = South.Plateau(x + 1, edge - 6) + .2f; level.Box(new(x, high - 3, edge - 3), new(x + 2, high, edge + Brink(x + 1) - .4f), Stuff.Snow); Rail(x, edge + Brink(x + 1) - .9f, x + 2); }
        // Nobody takes the last step by mistake: at the brink, beside it and along the gully something as high as a belt holds him.
        void Rail(float from, float z, float to) => level.Box(new(from, South.Top - 3, z), new(to, South.Top + .55f, z + .4f), Stuff.Snow); Rail(24, South.Front - 3, 40); Rail(100, South.Front - 3, 150); level.Box(new(39.6f, South.Top - 3, South.Front - 3), new(40, South.Top + .55f, South.Front + 12), Stuff.Snow); level.Box(new(100, South.Top - 3, South.Front - 3), new(100.4f, South.Top + .55f, South.Front + 12), Stuff.Snow); level.Box(new(24, South.Top - 3, -270), new(24.4f, South.Top + .55f, South.Front - 3), Stuff.Snow);
        // In the gully the ice stands out of the land behind it. Boxes follow what can be touched of it.
        var line = Line(); float mouth = South.Gully(South.Front).Middle; for (int i = 0; i < line.Count - 3; i += 3)
        {
            var (p, o) = line[i]; if (p.Y > South.Front + 4 || p.Y < -424 || MathF.Abs(p.X - South.Gully(p.Y).Middle) > 34) continue; float most = .3f; for (int k = 0; k < 3; k++) { var c = Of(line[i + k].At, line[i + k].Out, i + k < line.Count / 2, mouth); for (float y = 1.6f; y < 3.8f; y += .7f) most = MathF.Max(most, Stands(c, c.Foot + y, true, out _)); }
            var way = line[i + 3].At - p; float long_ = MathF.Sqrt(way.X * way.X + way.Y * way.Y), yaw = MathF.Atan2(way.X, way.Y); var middle = p + way * .5f + o * (most - 1.1f); float floor = South.Height(p.X + o.X * 3.5f, p.Y + o.Y * 3.5f); if (long_ > 4) continue; bool west = p.X < South.Gully(p.Y).Middle; float face = p.X + o.X * most; for (int z = (int)MathF.Ceiling(MathF.Min(p.Y, line[i + 3].At.Y)); z <= MathF.Max(p.Y, line[i + 3].At.Y); z++) if (-z is >= 0 and < 430) { ref var side = ref west ? ref _left[-z] : ref _right[-z]; side = west ? MathF.Max(side, face) : MathF.Min(side, face); }
            level.Solid([RigidShape.Box(new(1, 3, long_ / 2 + .15f))], new(middle.X, floor + 2.4f, middle.Y), Exact.Turn(Vector3.UnitY, yaw), Stuff.Ice);
        }
    }

    private static float Brink(float x) { var p = new Vector2(x, South.Edge(x)); return Stands(Of(p, Vector2.UnitY, false, South.Gully(South.Front).Middle), South.Top - 1.5f, true, out _); }
    // How far the wall is drawn before its line, so many metres above its foot.
    private readonly float[] _left = new float[430], _right = new float[430];
    /// <summary>Between which places on X the gully is free from wall to wall.</summary>
    public (float Left, float Right) Free(float z) { int k = Math.Clamp((int)-z, 0, 429); var (middle, half) = South.Gully(z); return (MathF.Max(_left[k], middle - half), MathF.Min(_right[k], middle + half)); }
    private List<(Vector2 At, Vector2 Out)>? _line;
    /// <summary>A place on the ice of the gully's west or east wall, so far inland and so high, and the way out of it.</summary>
    public (Vector3 At, Vector3 Out) Skin(float z, bool west, float y)
    {
        var line = _line ??= Line(); int half = line.Count / 2, low = west ? 0 : half, best = low; float near = 99; for (int i = low; i < (west ? half : line.Count); i++) { float off = MathF.Abs(line[i].At.Y - z); if (off < near && line[i].At.X is > -200 and < 200) (near, best) = (off, i); }
        var (p, o) = line[best]; float r = Stands(Of(p, o, west, South.Gully(South.Front).Middle), y, true, out _); return (new(p.X + o.X * r, y, z + o.Y * r), new(o.X, 0, o.Y));
    }
    /// <summary>The middle of the mouth of the round hole, on the ice.</summary>
    public Vector3 Hole => _hole ??= Even(South.HoleZ, South.Slope(South.HoleZ) + South.HoleHigh); private Vector3? _hole;
    // The west wall there without its small steps, on a net of points a quarter of a metre apart that is made once.
    private float[,]? _even; private const int Broad = 53, Tall = 53;
    private float[,] Net()
    {
        var raw = new float[Broad + 4, Tall + 4]; float low = South.Slope(South.HoleZ) + South.HoleHigh - 6.5f; var line = _line ??= Line(); var near = new List<(Vector2 At, Vector2 Out)>(); for (int i = 0; i < line.Count / 2; i++) if (MathF.Abs(line[i].At.Y - South.HoleZ) < 9 && line[i].At.X is > -200 and < 200) near.Add(line[i]); float mouth = South.Gully(South.Front).Middle;
        Parallel.For(0, Broad + 4, i => { float z = South.HoleZ + (i - 28) * .25f; var (p, o) = near.MinBy(l => MathF.Abs(l.At.Y - z)); var c = Of(p, o, true, mouth); for (int j = 0; j < Tall + 4; j++) raw[i, j] = p.X + o.X * Stands(c, low + (j - 2) * .25f, true, out _); });
        var net = new float[Broad, Tall]; for (int i = 0; i < Broad; i++) for (int j = 0; j < Tall; j++) { float x = 0; for (int a = 0; a < 5; a++) for (int b = 0; b < 5; b++) x += raw[i + a, j + b] / 25; net[i, j] = x; } return net;
    }
    private Vector3 Even(float z, float y)
    {
        var net = _even ??= Net(); float a = Math.Clamp((z - South.HoleZ) * 4 + 26, 0, Broad - 1.001f), b = Math.Clamp((y - South.Slope(South.HoleZ) - South.HoleHigh + 6.5f) * 4, 0, Tall - 1.001f); int i = (int)a, j = (int)b; (a, b) = (a - i, b - j); return new(float.Lerp(float.Lerp(net[i, j], net[i + 1, j], a), float.Lerp(net[i, j + 1], net[i + 1, j + 1], a), b), y, z);
    }
    private static float Beside(Vector3 at, Vector3 hole) { var off = at - hole; return (off - South.HoleWay * Vector3.Dot(off, South.HoleWay)).Length(); }
    /// <summary>The hole itself: a lip of ice that melted and froze again, and behind it a smooth way that bends off into the dark.</summary>
    private Mesh Bore()
    {
        var hole = Hole; var way = South.HoleWay; var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(side, way); var s = new Shape(); const int around = 72;
        Vector3 Ring(float u, float wide) { var (b, a) = MathF.SinCos(u * MathF.Tau); return side * (a * wide) + up * (b * wide); }
        // Five shallow grooves wind along it.
        float Wide(float u, float v) => South.HoleWide * (1 + .022f * MathF.Cos((u * 5 + v * 1.6f) * MathF.Tau));
        Vector3 Lip(float u, float v)
        {
            float wide = Wide(u, 0) + v * 1.15f; var from = hole + Ring(u, wide); float t = 0; for (int i = 0; i < 7; i++) { var p = from + way * t; t += (Even(p.Z, p.Y).X - p.X) / way.X * .8f; } return from + way * t + new Vector3(.02f + .42f * MathF.Sin(MathF.Min(1, v * 1.25f + .18f) * MathF.PI) - .25f * v * v, 0, 0);
        }
        var rim = new Vector3[around + 1]; for (int i = 0; i <= around; i++) rim[i] = Lip(i / (float)around, 0); Vector3 Start(float u) { float k = u * around; int i = Math.Min((int)k, around - 1); return Vector3.Lerp(rim[i], rim[i + 1], k - i); }
        s.Sheet((u, v) => Lip(u, v), around, 8, (u, v) => new(u * 15, v * 1.2f), (_, v) => new(0, .66f - .3f * v, 0, 1 - .25f * (1 - v)));
        s.Sheet((u, v) => { float deep = v * 13; var bend = hole + way * deep + new Vector3(0, -.012f * deep * deep, -.030f * deep * deep); var on = bend + Ring(u, Wide(u, v) * (1 - South.Smooth(.86f, 1, v))); return Vector3.Lerp(Start(u), on, South.Smooth(0, .22f, v)); }, around, 26, (u, v) => new(u * 15, 7 + v * 13), (_, v) => new(0, .86f, South.Smooth(.05f, .62f, v), 1 - .6f * v)); return s.Build(Looks.Cliff).Drawn();
    }
    private Mesh? _bore;
    private readonly record struct Column(float Along, float Foot, float Top, float Whole, float Inner, float Calm, float Lift);
    private static Column Of(Vector2 p, Vector2 o, bool west, float mouth)
    {
        float along = South.Along(p.X, p.Y, west), foot = MathF.Max(-2.5f, South.Height(p.X + o.X * 16, p.Y + o.Y * 16)) - 1.2f; if (p.Y < South.Front - 4 && MathF.Abs(p.X - mouth) < 60) foot = South.Height(p.X + o.X * 3, p.Y + o.Y * 3) - 1.2f;
        float top = South.Plateau(p.X - o.X * 6, p.Y - o.Y * 6) + .05f, whole = MathF.Max(.4f, top - foot), narrow = Math.Clamp((whole - 4) / 30, 0, 1), inner = South.Inner(p.X, p.Y);
        return new(along, foot, top, whole, inner, float.Lerp(1, .42f, inner) * narrow, 14 * South.Smooth(.5f, 1, South.Smooth(South.Front - 6, South.Front - 26, p.Y)));
    }
    private static float Stands(in Column c, float y, bool near, out WallShape.Place here) { here = WallShape.At(c.Along, MathF.Max(0, (y - c.Foot - 1.2f) * (South.Top / c.Whole)) + c.Lift, near); return MathF.Max(.3f, (here.Out - 3 * c.Inner) * c.Calm + 1.2f * c.Inner); }

    // ---- The wall follows the coast from west to east and goes into the gully and out again.

    private static List<(Vector2 At, Vector2 Out)> Line()
    {
        var points = new List<Vector2>(); for (float x = -2400; x < -420; x += x < -1100 ? 9 : 3) points.Add(new(x, South.Edge(x))); var (left, right) = (Mouth(-1), Mouth(1)); for (float x = -420; x < left.X; x += x < -245 ? 1.6f : .6f) points.Add(new(x, South.Edge(x)));
        for (float z = left.Y; z > -428; z -= .8f) { var (m, h) = South.Gully(z); points.Add(new(m - h, z)); if (MathF.Abs(z - South.HoleZ) < 6) for (int k = 1; k < 4; k++) { var (n, g) = South.Gully(z - k * .2f); points.Add(new(n - g, z - k * .2f)); } } for (float z = -428; z < right.Y; z += .8f) { var (m, h) = South.Gully(z); points.Add(new(m + h, z)); } for (float x = right.X; x < 420; x += x > 170 ? 1.6f : .6f) points.Add(new(x, South.Edge(x))); for (float x = 420; x < 2400; x += x > 1100 ? 9 : 3) points.Add(new(x, South.Edge(x)));
        // Smooth the corners at the mouth, then find which way is out: the left hand side of the way west to east is the land.
        for (int pass = 0; pass < 9; pass++) { var old = points.ToArray(); for (int i = 1; i < old.Length - 1; i++) points[i] = old[i] * .5f + (old[i - 1] + old[i + 1]) * .25f; }
        var line = new List<(Vector2, Vector2)>(); for (int i = 0; i < points.Count; i++) { var d = points[Math.Min(points.Count - 1, i + 3)] - points[Math.Max(0, i - 3)]; d = Vector2.Normalize(d); line.Add((points[i], new(-d.Y, d.X))); } return line;
        static Vector2 Mouth(int side) { float z = South.Front; for (int i = 0; i < 6; i++) { var (m, h) = South.Gully(z); z = South.Edge(m + side * h); } var (middle, half) = South.Gully(z); return new(middle + side * half, z); }
    }

    public override IEnumerable<float> Load(World world)
    {
        _wall.Clear(); var line = Line(); const int part = 128; float mouth = South.Gully(South.Front).Middle; var hole = Hole; yield return .01f; foreach (float done in Looks.Prepare()) yield return .01f + .09f * done;
        for (int start = 0; start < line.Count - 1; start += part)
        {
            int count = Math.Min(part, line.Count - 1 - start), first = start; bool near = Enumerable.Range(start, count + 1).Any(k => MathF.Abs(line[k].At.X) < 245); int up = near ? 112 : 56; var at = new Vector3[count + 1, up + 3]; var tone = new Vector4[count + 1, up + 3]; var uv = new Vector2[count + 1, up + 3]; var open = new bool[count + 1, up + 3];
            Parallel.For(0, count + 1, i =>
            {
                var (p, o) = line[first + i]; var c = Of(p, o, first + i < line.Count / 2, mouth); var (along, foot, top, whole) = (c.Along, c.Foot, c.Top, c.Whole);
                for (int j = 0; j < up + 3; j++)
                {
                    float v = MathF.Min(1, j / (float)up), y = foot + whole * v; float r = Stands(c, y, near, out var here); if (j > up) { r = j == up + 1 ? r * .7f - 2.5f : MathF.Min(r * .7f - 8, -5); y = top + (j == up + 1 ? .15f : -.3f); }
                    at[i, j] = new(p.X + o.X * r, y, p.Y + o.Y * r); if (first + i < line.Count / 2 && MathF.Abs(p.Y - hole.Z) < 9 && Beside(at[i, j], hole) < South.HoleWide + .3f) open[i, j] = true; if (j == up) at[i, j].Y -= .25f; tone[i, j] = new(j >= up ? 1 : MathF.Max(.8f * South.Smooth(.975f, 1, v), .5f * here.Ledge * South.Smooth(.35f, .8f, v)), here.Blue, 0, j > up ? 1 : here.Shade); uv[i, j] = j <= up ? new(along, y) : new(p.X + o.X * r, p.Y + o.Y * r);
                }
            });
            var points = new Vertex[(count + 1) * (up + 3)]; var corners = new List<uint>(); for (int i = 0; i <= count; i++) for (int j = 0; j < up + 3; j++) { var du = at[Math.Min(count, i + 1), j] - at[Math.Max(0, i - 1), j]; var dv = at[i, Math.Min(up + 2, j + 1)] - at[i, Math.Max(0, j - 1)]; var n = Vector3.Cross(du, dv); points[i * (up + 3) + j] = new(at[i, j], n.LengthSquared() > 1e-9f ? Vector3.Normalize(n) : new(line[start + i].Out.X, 0, line[start + i].Out.Y), tone[i, j], uv[i, j]); }
            for (int i = 0; i < count; i++) for (int j = 0; j < up + 2; j++) { if (open[i, j] || open[i + 1, j] || open[i, j + 1] || open[i + 1, j + 1]) continue; uint a = (uint)(i * (up + 3) + j), b = a + (uint)up + 3; corners.Add(a); corners.Add(b); corners.Add(b + 1); corners.Add(a); corners.Add(b + 1); corners.Add(a + 1); } _wall.Add(new Mesh(points, [.. corners]) { Shading = Looks.Cliff }.Drawn()); yield return .1f + .6f * start / line.Count;
        }
        _level.Blanket = _ground = new(_level, _level.Ground!, (at, n) => { float shore = South.Smooth(1.1f, 2.2f, at.Y + 1.4f * (SeededNoise.Fractal(new Vector2(at.X, at.Z) / 13, 3, 51) - .5f)), inland = South.Smooth(-70, -100, at.Z + 14 * (SeededNoise.Fractal(new Vector2(at.X, at.Z) / 17, 3, 52) - .5f)); float drift = South.Smooth(.52f, .72f, SeededNoise.Fractal(new Vector2(at.X / 15, at.Z / 6), 3, 53)); return new(MathF.Max(inland, shore * drift * South.Smooth(.62f, .82f, n.Y)), South.Slick(at.X, at.Z), 0, 1); }, Looks.Land); _level.GroundDrawn = true; foreach (float done in _ground.Load()) yield return .7f + .1f * done; yield return .8f; _bore = Bore(); yield return .8f;
        // The volcano: a wide shield, a steeper cone on it, and ridges that the snow leaves bare.
        float High(float x, float z)
        {
            float dx = x - Crater.X, dz = z - Crater.Z, r = MathF.Sqrt(dx * dx + dz * dz); var p = new Vector2(x, z); p += new Vector2(SeededNoise.Fractal(p / 3100, 3, 54), SeededNoise.Fractal(p / 3100, 3, 58)) * 1500; float ridge = 1 - MathF.Abs(SeededNoise.Fractal(p / 1900, 5, 55) * 2 - 1), folds = SeededNoise.Fractal(p / 5200, 4, 56) - .5f;
            float cone = 3700 / (1 + MathF.Pow(r / 5600, 1.75f)) + 420 * MathF.Exp(-r * r / (900f * 900f)), rim = r < 300 ? -200 * (1 - r / 300) : 0; return cone + rim + ((ridge - .7f) * 760 + folds * 900) * South.Smooth(200, 3800, r) * MathF.Exp(-r / 14000) - 420 * South.Smooth(9000, 15500, r);
        }
        var peak = new Shape(); const int strips = 20; for (int strip = 0; strip < strips; strip++)
        {
            float V(float v) => (strip + v) / strips; peak.Sheet((u, v) => { v = V(v); float a = -u * MathF.Tau, r = 16500 * MathF.Pow(1 - v, 1.7f); float x = Crater.X + MathF.Cos(a) * r, z = Crater.Z + MathF.Sin(a) * r; return new(x, High(x, z), z); }, 260, 120 / strips, (u, v) => { v = V(v); float a = -u * MathF.Tau, r = 16500 * MathF.Pow(1 - v, 1.7f); return new(MathF.Cos(a) * r / 40, MathF.Sin(a) * r / 40); }, (u, v) => { v = V(v); float a = -u * MathF.Tau, r = 16500 * MathF.Pow(1 - v, 1.7f), x = Crater.X + MathF.Cos(a) * r, z = Crater.Z + MathF.Sin(a) * r; float steep = MathF.Abs(High(x + 60, z) - High(x - 60, z)) / 120 + MathF.Abs(High(x, z + 60) - High(x, z - 60)) / 120, rough = SeededNoise.Fractal(new Vector2(x, z) / 420, 4, 57); return new(1 - .95f * South.Smooth(.78f, 1.08f, steep + (rough - .5f) * 1.5f), 0, 0, 1); });
            yield return .8f + .1f * strip / strips;
        }
        _peak = peak.Build(Looks.Land.With("span", new Vector4(700, 900, 260, 8)).With("tone", new Vector4(.30f, .28f, .28f, 0))).Drawn(); yield return .9f;
        _plume = null; _smoke = new(new ParticleEffect { Capacity = 160, Rate = .55f, Lifetime = 230, Shape = ParticleShape.Sphere, ShapeSize = new(120), Direction = Vector3.Normalize(new(.35f, 1, .1f)), Spread = .16f, Speed = new(9, 14), Gravity = new(.012f, 0, .006f), Drag = .004f, Size = new(330, 460), SizeCurve = new(.35f, 1.0f, 1.9f, 3.0f), Opacity = new(.0f, .75f, .42f, 0), StartColor = new(.52f, .50f, .49f), EndColor = new(.80f, .80f, .82f), Look = ParticleLook.Puff }, 11, Crater - new Vector3(0, 60, 0), -300); yield return 1;
    }

    // From the ship the ice hides all but its tip, and it should be the first thing that anybody sees of this land. So it stands taller there.
    private const float Higher = 1.45f; private static float Rises(float z) => 1 + (Higher - 1) * South.Smooth(60, 150, z);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_ground == null) return; world.Level.Blanket ??= _ground; _ground.Draw(scene, world, sight.Eye); var still = new[] { new Instance(Matrix4x4.Identity, Vector4.One) }; foreach (var wall in _wall) scene.Batches.Add(new(wall, still) { StaticTransforms = true, Id = "barrier" });
        if (_bore != null) scene.Batches.Add(new(_bore, still) { StaticTransforms = true, Id = "barrier" }); if (_peak != null) { float tall = Rises(sight.Eye.Z); scene.Batches.Add(new(_peak, tall == 1 ? still : [new(Matrix4x4.CreateScale(1, tall, 1), Vector4.One)]) { StaticTransforms = tall == 1, Passes = RenderPass.Color, Id = "erebus" }); } if (_smoke != null) { var smoke = _smoke; if (Rises(sight.Eye.Z) > 1.3f) smoke = _plume ??= new(_smoke.Effect, 11, Crater * new Vector3(1, Higher, 1) - new Vector3(0, 60, 0), sight.Seconds - 300); smoke.Advance(sight.Seconds); smoke.Draw(scene); }
    }
}
