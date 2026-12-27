using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Lake's boring: heaps of slate that his charges have thrown out, and a crate with a tray on it, where three pieces of one plate lie under their dust. In the plate is
/// the print: a triangle a foot wide with ribs like a fan. <see cref="Imprint"/> wipes it, puts it together and tilts it until the low sun shows what it is.
/// </summary>
internal sealed class Slates : Place
{
    /// <summary>The middle of the crate on the snow, and how high the tray lies on it.</summary>
    public static readonly Vector2 Middle = new(60, -900); public const float High = .765f;
    /// <summary>How thick the plate is, and how far it reaches at most.</summary>
    public const float Thick = .034f, Wide = .30f;
    public Vector3 At { get; private set; }
    /// <summary>How the tray leans: around X and around Z, in radians.</summary>
    public Vector2 Lean { get; set; }
    /// <summary>Where the third piece lies beside its place, and how it is turned. Nothing of both when it fits.</summary>
    public Vector2 Off { get; set; } public float Spin { get; set; }
    public static readonly Vector2 Apart = new(.150f, .060f); public const float Turned = 1.35f;

    public override void Lay(World world, Level level)
    {
        At = Upland.Way(Middle.X, Middle.Y) + new Vector3(0, High, 0); (Lean, Off, Spin) = (default, Apart, Turned); (_wasLean, _wasOff, _wasSpin) = (Lean, Off, Spin); Array.Fill(_dust, 1); _dirty = true;
        level.Solid([RigidShape.Box(new(.47f, .37f, .36f))], At - new Vector3(0, .40f, 0), null, Stuff.Wood);
        // Slate splits into plates. They lie on each other as they slid, the large ones at the foot, and some stand.
        _plates.Clear(); _batches = null; int n = 0; foreach (var (x, z, wide, high, many) in (ReadOnlySpan<(float, float, float, float, int)>)[(4.6f, -5.2f, 2.9f, 1.25f, 210), (-4.2f, -6.8f, 2.3f, .95f, 150), (9.4f, -2.0f, 1.7f, .6f, 90), (-.6f, -9.6f, 2.0f, .7f, 90)])
        {
            var foot = On(x, z); for (int i = 0; i < many; i++)
            {
                float H(int k) => SeededNoise.At(n, k, 0, 941); n++; float share = (i + .5f) / many, r = MathF.Sqrt(share) * wide * (.92f + .25f * H(1)); var (s, c) = SinCos(i * 2.39996323 + x); float size = .28f + .62f * H(2) * H(2) + .35f * share * H(3), rise = high * MathF.Pow(MathF.Max(0, 1 - r / wide), .85f), slope = MathF.Atan2(high, wide) * (r < wide ? 1 : .2f); bool stands = H(4) < .05f;
                var turn = Mul(Turn(Vector3.UnitY, MathF.Atan2((float)s, (float)c) + 1.2f * (H(5) - .5f)), Mul(Turn(Vector3.UnitX, stands ? 1.1f + .4f * H(6) : slope + .55f * (H(6) - .5f)), Turn(Vector3.UnitY, H(7) * 6.28f))); _plates.Add(((int)(H(8) * 9) % 9, foot + new Vector3((float)s * r, rise * (.72f + .35f * H(9)) + (stands ? size * .25f : .03f), (float)c * r), turn, new(size, size * (.09f + .13f * H(10)), size * (.65f + .4f * H(11))), .75f + .5f * H(12)));
            }
            var hull = new List<Vector3>(); for (int k = 0; k < 9; k++) { var (s, c) = SinCos(k * Math.Tau / 9); hull.Add(new((float)s * wide * .92f, -.1f, (float)c * wide * .92f)); hull.Add(new((float)s * wide * .30f, high * .74f + .01f * k, (float)c * wide * .30f)); } level.Solid([RigidShape.Convex(ConvexHull.FromPoints([.. hull]))], foot, null, Stuff.Rock);
        }
        for (int i = 0; i < 60; i++) { float H(int k) => SeededNoise.At(i, k, 1, 942); float size = .05f + .16f * H(1) * H(1); _plates.Add(((int)(H(2) * 9) % 9, On(-6 + 13 * H(3), -7.5f + 8.5f * H(4)) + new Vector3(0, size * .05f, 0), Mul(Turn(Vector3.UnitX, .3f * (H(5) - .5f)), Turn(Vector3.UnitY, H(6) * 6)), new(size, size * .16f, size * .8f), .7f + .5f * H(7))); }
        Vector3 On(float x, float z) => Upland.Way(Middle.X + x, Middle.Y + z);
    }
    private readonly List<(int Kind, Vector3 At, Quaternion Turn, Vector3 Size, float Tone)> _plates = []; private Batch[]? _batches; private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    // ---- The plate

    /// <summary>Three cracks run from the middle to the rim. Between them lie the pieces; the last is the one that is apart.</summary>
    private static float Crack(int k, float r) => k switch { 0 => 1.80f, 1 => 3.85f, 2 => 5.75f, _ => 1.80f + MathF.Tau } + .016f * MathF.Min(1, r / .05f) * SeededNoise.Fractal(new Vector2(r * 26, k % 3 * 7.3f), 3, 931) * 2 / MathF.Max(r, .03f);
    private static float Rim(float a) { float c = MathF.Cos(a), s = MathF.Sin(a), box = 1 / MathF.Pow(MathF.Pow(MathF.Abs(c) / .285f, 5) + MathF.Pow(MathF.Abs(s) / .225f, 5), .2f); return box * (1 + .07f * SeededNoise.Fractal(new Vector2(c, s) * 2.4f, 4, 932)); }
    private static Vector2 Point(int piece, float along, float out_) { float r = out_ * .30f; for (int i = 0; i < 2; i++) { float a = Angle(piece, along, r); r = out_ * Rim(a); } float b = Angle(piece, along, r); return new(MathF.Cos(b) * r, MathF.Sin(b) * r); }
    private static float Angle(int piece, float along, float r) { float gap = MathF.Min(.5f, .0007f / MathF.Max(r, .001f)); return float.Lerp(Crack(piece, r) + gap, Crack(piece + 1, r) - gap, along); }
    /// <summary>The middle of the third piece. It turns around it.</summary>
    public static readonly Vector2 Heart = new(.125f, .075f);

    /// <summary>How much of a place belongs to the print, from 0 to 1, and how far the ribs stand up there.</summary>
    public static (float In, float Rib) Print(float x, float z)
    {
        // It opens like a fan away from the one who looks at it. Every rib runs out into a blunt point.
        (x, z) = (x / 1.13f, z / 1.10f); float bend = .012f * MathF.Sin(z * 14), v = (.158f - z) / .316f, half = .026f + .148f * MathF.Pow(Math.Clamp(v, 0, 1), .92f), u = (x - bend) / half, wave = MathF.Cos(u * MathF.PI * 5), end = 1.0f - .075f * (.5f - .5f * wave) - .10f * u * u;
        float inside = Smooth(1.06f, .93f, MathF.Abs(u)) * Smooth(end + .02f, end - .045f, v) * Smooth(-.02f, .05f, v); return (inside, (.5f + .5f * wave) * (.55f + .45f * Smooth(0, .4f, v)));
    }
    /// <summary>Height of the stone over the tray.</summary>
    public static float Stone(float x, float z)
    {
        var p = new Vector2(x, z); float bed = SeededNoise.Fractal(p * 7, 3, 933), step = .0022f * Smooth(.04f, .07f, SeededNoise.Fractal(p * 5 + new Vector2(3, 9), 3, 934)); var (inside, rib) = Print(x, z); float lip = inside * (1 - inside) * 4;
        return Thick + .0022f * bed + step * (1 - inside) + .0006f * SeededNoise.Fractal(p * 90, 2, 935) - inside * (.0165f - .0100f * rib) + .0028f * lip;
    }
    private const int Across = 120, Out = 120, DustA = 52, DustR = 46;
    private static Mesh Piece(int piece, ShaderMaterial look)
    {
        var points = new List<Vertex>(); var corners = new List<uint>(); Vector3 P(int i, int j) { float o = MathF.Max(.004f, j / (float)Out); var p = Point(piece, i / (float)Across, o); float edge = MathF.Min(1 - o, .02f) / .02f, chip = .5f + .5f * SeededNoise.Fractal(p * 34, 3, 936); return new(p.X, Stone(p.X, p.Y) - (1 - edge) * (.0015f + .0075f * chip * chip), p.Y); }
        var at = new Vector3[(Across + 1) * (Out + 1)]; for (int j = 0; j <= Out; j++) for (int i = 0; i <= Across; i++) at[j * (Across + 1) + i] = P(i, j);
        for (int j = 0; j <= Out; j++) for (int i = 0; i <= Across; i++)
        {
            var p = at[j * (Across + 1) + i]; const float e = .0011f; float dx = Stone(p.X + e, p.Z) - Stone(p.X - e, p.Z), dz = Stone(p.X, p.Z + e) - Stone(p.X, p.Z - e); var n = Vector3.Normalize(new(-dx, 2 * e, -dz)); var (inside, rib) = Print(p.X, p.Z); float shade = 1 - .42f * inside * (1 - rib), old = 1 - .10f * inside; points.Add(new(p, n, new(.52f * old * shade, .54f * old * shade, .57f * old * shade, 1), new(p.X, p.Z)));
        }
        for (uint j = 0; j < Out; j++) for (uint i = 0; i < Across; i++) { uint a = j * (Across + 1) + i, b = a + 1, d = a + Across + 1, f = d + 1; corners.AddRange([a, f, d, a, b, f]); }
        // The broken sides, in thin beds, down to the tray.
        var loop = new List<(int I, int J)>(); for (int j = 1; j < Out; j++) loop.Add((0, j)); for (int i = 0; i < Across; i++) loop.Add((i, Out)); for (int j = Out; j > 0; j--) loop.Add((Across, j)); const int Beds = 6;
        for (int k = 0; k + 1 < loop.Count; k++)
        {
            var (a, b) = (At_(k), At_(k + 1)); var out_ = Vector3.Cross(Vector3.UnitY, b - a); if (out_.LengthSquared() < 1e-12f) continue; out_ = -Vector3.Normalize(out_); if (Vector3.Dot(out_, a - Mid()) < 0) out_ = -out_; uint first = (uint)points.Count;
            for (int h = 0; h <= Beds; h++) foreach (var (q, n) in (ReadOnlySpan<(Vector3, int)>)[(a, k), (b, k + 1)]) { float t = h / (float)Beds, in_ = h == 0 ? 0 : .0035f * SeededNoise.At(h, (n + h * 5) / 9, piece, 937), tone = .36f + .25f * SeededNoise.At(h, piece, 1, 938); points.Add(new(q with { Y = q.Y * (1 - t) } - out_ * in_, out_, new(tone, tone * 1.02f, tone * 1.06f, 1), new(q.X + q.Z, q.Y * (1 - t)))); }
            for (uint h = 0; h < Beds; h++) { uint p = first + h * 2; bool flip = Vector3.Dot(Vector3.Cross(points[(int)p + 1].Position - points[(int)p].Position, points[(int)p + 2].Position - points[(int)p].Position), out_) < 0; corners.AddRange(flip ? [p, p + 2, p + 1, p + 1, p + 2, p + 3] : [p, p + 1, p + 2, p + 1, p + 3, p + 2]); }
        }
        return new([.. points], [.. corners]) { Shading = look };
        Vector3 At_(int k) => at[loop[k].J * (Across + 1) + loop[k].I]; Vector3 Mid() { var m = Point(piece, .5f, .55f); return new(m.X, 0, m.Y); }
    }

    // ---- The dust. It is thin on the ribs and stays longest between them.

    private readonly float[] _dust = new float[3 * (DustA + 1) * (DustR + 1)]; private bool _dirty = true; private readonly Mesh?[] _veil = new Mesh?[3]; private static Vector3[]? _bed; private static float[]? _floor;
    private static void Beds()
    {
        if (_bed != null) return; var bed = new Vector3[3 * (DustA + 1) * (DustR + 1)]; _floor = new float[bed.Length]; for (int k = 0; k < 3; k++) for (int j = 0; j <= DustR; j++) for (int i = 0; i <= DustA; i++) { var p = Point(k, i / (float)DustA, MathF.Max(.006f, j / (float)DustR * .992f)); int n = Index(k, i, j); bed[n] = new(p.X, Stone(p.X, p.Y), p.Y); _floor[n] = Thick + .0022f * SeededNoise.Fractal(p * 7, 3, 933) + .0022f + .0022f * SeededNoise.Fractal(p * 22, 3, 939); } _bed = bed;
    }
    private static int Index(int k, int i, int j) => (k * (DustR + 1) + j) * (DustA + 1) + i;
    /// <summary>Wipe with a glove at a place on the tray. Gives how much dust went.</summary>
    /// <param name="hard">How fast the glove moves over it, from 0 to 1.</param>
    public float Wipe(Vector2 at, float hard)
    {
        Beds(); float gone = 0; for (int n = 0; n < _dust.Length; n++)
        {
            if (_dust[n] <= 0) continue; var p = new Vector2(_bed![n].X, _bed[n].Z); if (n >= Index(2, 0, 0)) p = Lies(p); var d = p - at; float far = d.X * d.X / (.052f * .052f) + d.Y * d.Y / (.075f * .075f); if (far > 1) continue; var (inside, rib) = Print(_bed[n].X, _bed[n].Z);
            float take = MathF.Min(_dust[n], hard * .16f * (1 - far) * (1 - .72f * inside * (1 - rib))); _dust[n] -= take; gone += take;
        }
        if (gone > 0) _dirty = true; return gone;
    }
    /// <summary>How much dust still lies on the print, from 1 to 0, and a place where there is much of it.</summary>
    public (float Much, Vector2 Where) Left()
    {
        Beds(); float sum = 0, all = 0, most = 0; Vector2 where = default; for (int n = 0; n < _dust.Length; n++) { float x = _bed![n].X, z = _bed[n].Z; float inside = Print(x, z).In; if (inside < .3f) continue; float area = n / (DustA + 1) % (DustR + 1) / (float)DustR; all += area; sum += _dust[n] * area; if (_dust[n] * (.4f + area) > most + .1f) { most = _dust[n] * (.4f + area); where = n >= Index(2, 0, 0) ? Lies(new(x, z)) : new(x, z); } } return (sum / MathF.Max(.01f, all), where);
    }
    /// <summary>Where a point of the third piece lies now.</summary>
    public Vector2 Lies(Vector2 p) { var (s, c) = SinCos(Spin); var d = p - Heart; return Heart + Off + new Vector2((float)(c * d.X + s * d.Y), (float)(-s * d.X + c * d.Y)); }
    /// <summary>What is left of the dust is brushed away at once, for a chapter that begins later.</summary>
    public void Clean() { for (int n = 0; n < _dust.Length; n++) _dust[n] *= .1f; _dirty = true; (Off, Spin) = (default, 0); }
    private Mesh Veil(int k)
    {
        var points = new Vertex[(DustA + 1) * (DustR + 1)]; Vector3 P(int i, int j) { int n = Index(k, Math.Clamp(i, 0, DustA), Math.Clamp(j, 0, DustR)); float a = _dust[n], full = MathF.Max(_floor![n], _bed![n].Y + .0009f); return _bed[n] with { Y = _bed[n].Y + (full - _bed[n].Y) * MathF.Min(1, a * 1.15f) - .0016f * Smooth(.12f, 0, a) }; }
        for (int j = 0; j <= DustR; j++) for (int i = 0; i <= DustA; i++) { var p = P(i, j); var n = Vector3.Cross(P(i, j + 1) - P(i, j - 1), P(i + 1, j) - P(i - 1, j)); n = n.LengthSquared() < 1e-14f ? Vector3.UnitY : Vector3.Normalize(n); if (n.Y < 0) n = -n; float g = .85f + .3f * SeededNoise.At(i, j, k, 940), a = _dust[Index(k, i, j)]; points[j * (DustA + 1) + i] = new(p, n, new(new Vector3(.40f, .375f, .335f) * g * (.72f + .28f * a), 1), new(p.X * 3, p.Z * 3)); }
        return new(points, _veilCorners) { Shading = Looks.Climb };
    }
    private static readonly uint[] _veilCorners = [.. Enumerable.Range(0, DustR).SelectMany(j => Enumerable.Range(0, DustA).SelectMany(i => { uint a = (uint)(j * (DustA + 1) + i), b = a + 1, d = a + DustA + 1, f = d + 1; return (uint[])[a, f, d, a, b, f]; }))];

    // ---- What stands around it

    private static readonly Vector3 Pine = Maker.Tone(0xb08a5c), Iron = Maker.Tone(0x3a3b3e);
    private static Matrix4x4 Put(Vector3 p, float turn = 0, float pitch = 0, float roll = 0) => Matrix4x4.CreateFromYawPitchRoll(turn, pitch, roll) * Matrix4x4.CreateTranslation(p);
    /// <summary>The lid of a crate with a rim: three boards, two battens, and sacking under the stone.</summary>
    private static Maker TrayShape()
    {
        var m = new Maker(); for (int i = 0; i < 4; i++) m.Beam(Finish.Planks, new(-.50f, -.022f, -.255f + i * .17f), new(.50f, -.022f, -.255f + i * .17f), .165f, .018f, Pine * (.70f + .22f * Maker.Hash(i, 3))); foreach (float z in (ReadOnlySpan<float>)[-.345f, .345f]) m.Beam(Finish.Timber, new(-.51f, -.008f, z), new(.51f, -.008f, z), .020f, .046f, Pine * .85f); foreach (float x in (ReadOnlySpan<float>)[-.505f, .505f]) m.Beam(Finish.Timber, new(x, -.008f, -.335f), new(x, -.008f, .335f), .020f, .046f, Pine * .78f);
        for (int i = 0; i < 4; i++) foreach (float x in (ReadOnlySpan<float>)[-.44f, .44f]) m.Add(Finish.Iron, Solid.Cylinder(.005f, .004f, 8), Put(new(x, -.012f, -.255f + i * .17f)), Iron * 1.6f); return m;
    }
    private static IEnumerable<Maker> Around(Vector3 at)
    {
        // The crate under the tray, a second one with his hammer and chisel, a brush, a canvas bag, and the spades of the men who have stopped digging.
        var m = new Maker(); var foot = at - new Vector3(0, High, 0); m.Join(Wares.Of("crate", new(.46f, .355f, .33f), 71), Put(foot, .02f)); yield return m; m = new Maker(); m.Join(Wares.Of("crate", new(.30f, .20f, .22f), 73), Put(foot + new Vector3(1.05f, 0, -.42f), .5f)); m.Join(Wares.Of("chest", new(.34f, .18f, .22f), 74), Put(foot + new Vector3(-2.1f, 0, -.9f), -.7f));
        yield return m; m = new Maker(); var top = foot + new Vector3(1.05f, .41f, -.42f); m.Beam(Finish.Timber, top + new Vector3(-.17f, .018f, .06f), top + new Vector3(.11f, .018f, -.04f), .026f, .022f, Pine * .7f).Add(Finish.Iron, Solid.RoundedBox(new(.032f, .034f, .12f), .006f, 3), Put(top + new Vector3(.12f, .02f, -.045f), -.33f), Iron * 1.5f); m.Add(Finish.Steel, Solid.Cylinder(.009f, .19f, 6), Put(top + new Vector3(-.02f, .01f, -.12f), .8f, MathF.PI / 2), Iron * 2.2f); m.Beam(Finish.Timber, top + new Vector3(-.20f, .014f, -.08f), top + new Vector3(-.08f, .014f, -.14f), .03f, .016f, Pine * .5f);
        m.Join(Wares.Spade(), Put(Upland.Way(Middle.X + 3.0f, Middle.Y - 4.0f), .4f, .12f, .08f)).Join(Wares.Spade(), Put(Upland.Way(Middle.X - 2.4f, Middle.Y - 5.6f), 2.0f, -.10f, .1f)); yield return m;
    }

    private readonly Standing _still = new(); private (Finish, Mesh)[] _tray = []; private readonly Mesh?[] _piece = new Mesh?[3]; private Vector2 _wasLean, _wasOff; private float _wasSpin;
    public override IEnumerable<float> Load(World world)
    {
        if (_tray.Length > 0) yield break; _tray = TrayShape().Done(false); yield return .1f; int n = 0; foreach (var maker in Around(At)) { yield return .12f + .06f * n; _still.Add($"lake-{n++}", maker, false); yield return .15f + .06f * n; } Beds(); yield return .4f; var look = Matter.Of("slate", new Wear(.35f, .45f) { Relief = .8f }, .42f); for (int k = 0; k < 3; k++) { _piece[k] = Piece(k, look); yield return .5f + .15f * k; } for (int k = 0; k < 3; k++) _veil[k] = Veil(k); yield return 1;
    }
    public override void Tick(World world) { (_wasLean, _wasOff, _wasSpin) = (Lean, Off, Spin); if (_piece[2] != null && (_dirty && world.Tick % 3 == 0 || _veil[0] == null)) { _dirty = false; for (int k = 0; k < 3; k++) _veil[k] = Veil(k); } }
    /// <summary>The way up on the tray.</summary>
    public Vector3 Up => Rotate(Vector3.UnitY, Turn_);
    private Quaternion Turn_ => Mul(Turn(Vector3.UnitX, Lean.X), Turn(Vector3.UnitZ, Lean.Y));
    /// <summary>A place on the tray, in the world.</summary>
    public Vector3 On(Vector2 at, float up = Thick) => At + Rotate(new(at.X, up, at.Y), Turn_);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_piece[2] == null || Vector3.Distance(sight.Eye, At) > 220) return; if (_batches == null) { var stone = Matter.Round("slate", new Wear(.45f, .5f) { Snow = .22f, Hard = .4f }, .8f); _batches = [.. _plates.GroupBy(p => (p.Kind, Small: p.Size.X < .85f)).Select(g => new Batch(Rubble.Bare(g.Key.Kind, stone, g.Key.Small), [.. g.Select(p => new Instance(Matrix4x4.CreateScale(p.Size) * Matrix4x4.CreateFromQuaternion(p.Turn) * Matrix4x4.CreateTranslation(p.At), new(new Vector3(1.25f * p.Tone), 1)))]) { StaticTransforms = true, Id = "slate-heap" })]; } foreach (var batch in _batches) scene.Batches.Add(batch); _still.AppendTo(scene); var lean = Vector2.Lerp(_wasLean, Lean, sight.Blend); var tray = Matrix4x4.CreateRotationZ(lean.Y) * Matrix4x4.CreateRotationX(lean.X) * Matrix4x4.CreateTranslation(At);
        foreach (var (finish, mesh) in _tray) scene.Batches.Add(new(mesh, [new(tray, Vector4.One)]) { Id = $"tray-{finish}" }); if (Vector3.Distance(sight.Eye, At) > 40) return; var off = Heart + Vector2.Lerp(_wasOff, Off, sight.Blend); var third = Matrix4x4.CreateTranslation(-Heart.X, 0, -Heart.Y) * Matrix4x4.CreateRotationY(float.Lerp(_wasSpin, Spin, sight.Blend)) * Matrix4x4.CreateTranslation(off.X, 0, off.Y) * tray;
        for (int k = 0; k < 3; k++) { var at = k == 2 ? third : tray; scene.Batches.Add(new(_piece[k]!, [new(at, Vector4.One)]) { Id = $"slate-{k}" }); if (_veil[k] is { } veil) scene.Batches.Add(new(veil, [new(at, new(0, 0, 0, 1))]) { Id = $"slate-dust-{k}" }); }
    }
}
