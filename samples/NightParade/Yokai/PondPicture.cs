using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>The water of the mill pond as one sees it: brown and deep, with rings around whatever moves in it and red leaves on top. It follows the ticks and changes nothing.</summary>
internal sealed class PondPicture
{
    private static readonly ConditionalWeakTable<ProjectGame, PondPicture> All = [];
    public static PondPicture Of(ProjectGame w) => All.GetValue(w, _ => new());

    private static readonly WaterLook Brown = WaterLook.River with { Absorption = new(1.5f, 1.15f, 1.9f), Scatter = new(.020f, .024f, .010f), Turbidity = 7, Foam = .25f };
    private readonly Water _water; private readonly WaterGeometry _drawn; private long _tick = -1; private Vector3 _hunter, _kappa;
    private readonly (Vector2 At, float Turn, float Size, float Tint)[] _leaves;

    private PondPicture()
    {
        var m = MillPond.Middle; _water = new(MillPond.Level, bed: new WaterBed(new(m.X - 20, m.Z - 20), 40, (x, z) => Exact.Far(new(x, 0, z), m) > MillPond.Yard + 1.6f ? MillPond.Level + 2 : Ground.Height(x, z), 161)) { Ripples = new(224, .10f) { Fade = 1.6f, WaveSpeed = 1.5f, Focus = new(m.X, m.Z) } };
        _drawn = new(_water) { Sea = Brown, Rivers = Brown, Distance = 40, Spray = false };
        // The wind has pushed them together at the northern side.
        _leaves = [.. Enumerable.Range(0, 340).Select(i => { float a = Noise.Dice(i, 1, 5) * Tau, r = MillPond.Wide * Pow(Noise.Dice(i, 2, 5), .42f); var at = new Vector2(m.X + Sin(a) * r, m.Z + Cos(a) * r * .95f - .8f * Noise.Dice(i, 6, 5)); return (at, Noise.Dice(i, 3, 5) * Tau, .035f + .035f * Noise.Dice(i, 4, 5), Noise.Dice(i, 5, 5)); }).Where(l => MillPond.Depth(new(l.at.X, 0, l.at.Y), 0) > .02f)];
    }

    public void Draw(Canvas canvas, ProjectGame w, Kappa? k)
    {
        if (_tick < 0 || w.Tick < _tick) _tick = w.Tick - 1;
        for (int n = (int)Math.Min(4, w.Tick - _tick); n > 0; n--)
        {
            _water.Level = MillPond.Level + (k?.Risen ?? 0); Wade(w.Hunter.Feet, ref _hunter, .20f, .10f);
            if (k is { Here: true }) { Wade(k.Feet, ref _kappa, .22f, .10f); if (k.Mood == KappaMood.Dip && k.Ticks == 34 || k.Mood == KappaMood.Flood && k.Ticks % 48 == 0) Splash(k.Motion.Now.Skull, .45f, .22f); if (k.Motion.Now.Spill > .004f) Splash(k.Motion.Now.Lip, .12f, .05f); if (k.Age % 70 == 0) Splash(k.Motion.Now.Skull, .17f, .032f); if (k.Motion.Trod >= 0) Splash((k.Motion.Trod == 0 ? k.Motion.Now.LeftLeg : k.Motion.Now.RightLeg).C, .13f, .07f); }
            _water.Step();
        }
        _tick = w.Tick; _drawn.Append(canvas.Scene, canvas.Blend); var list = new Instance[_leaves.Length];
        for (int i = 0; i < list.Length; i++) { var (at, turn, size, tint) = _leaves[i]; float drift = canvas.Time * .02f + i; float x = at.X + .10f * Sin(drift), z = at.Y + .10f * Cos(drift * 1.3f); var up = _water.Sample(x, z, out var s) ? s.Normal : Vector3.UnitY; float y = (s.Depth > 0 ? s.Height : MillPond.Level) - (i % 3 == 2 ? .10f * size : 0); var side = Vector3.Normalize(Vector3.Cross(up, new(Sin(turn), 0, Cos(turn)))); var front = Vector3.Cross(side, up); list[i] = new(new Matrix4x4(side.X * size, side.Y * size, side.Z * size, 0, up.X * size, up.Y * size, up.Z * size, 0, front.X * size, front.Y * size, front.Z * size, 0, x, y + .004f, z, 1), Vector4.Lerp(new(.34f, .045f, .012f, 1), new(.52f, .20f, .03f, 1), tint * tint)); }
        canvas.Scene.Batches.Add(new(Murk, [new(Matrix4x4.CreateTranslation(MillPond.Middle.X, _water.Level - .13f, MillPond.Middle.Z), Vector4.One)])); for (int kind = 0; kind < 3; kind++) { int of = kind; canvas.Scene.Batches.Add(new(Leaves[kind], [.. list.Where((_, i) => i % 3 == of)])); } canvas.Scene.SortTransparent(canvas.Eye);
    }
    private void Wade(Vector3 at, ref Vector3 was, float radius, float depth) { float went = Exact.Far(at, was); was = at; if (went is > .008f and < .5f && MillPond.Depth(at, _water.Level - MillPond.Level) > .05f) Splash(at, radius, depth * Math.Min(1, went * 18)); }
    private void Splash(Vector3 at, float radius, float depth) { if (Exact.Far(at, MillPond.Middle) < 11) _water.Ripples!.Splash(new(at.X, at.Z), radius, depth); }

    /// <summary>
    /// A hand below the surface the pond is only mud. That hides what stands in it, as in a real mill pond.
    /// It also keeps the mist right: mist counts up to the first solid thing, and without this it would count through the water and show everything under it as a pale shape.
    /// </summary>
    private static Mesh Murk => field ??= Disc();
    private static Mesh Disc()
    {
        const int n = 64; float wide = MillPond.Yard + 1.5f; var v = new List<Vertex> { new(default, Vector3.UnitY, Vector4.One, default) }; var f = new List<uint>();
        for (int i = 0; i < n; i++) { var (s, c) = SinCos(i * Tau / n); v.Add(new(new(s * wide, 0, c * wide), Vector3.UnitY, Vector4.One, default)); f.AddRange([0, (uint)i + 1, (uint)((i + 1) % n) + 1]); }
        return new([.. v], [.. f]) { Material = new PbrMaterial(new(.030f, .034f, .016f, 1), 0, 1) };
    }

    /// <summary>A leaf of a red maple: seven fingers, a little curled at the tips.</summary>
    private static Mesh[] Leaves => field ??= [Maple([.50f, .85f, 1.05f, 1.15f, 1.05f, .85f, .50f], .72f, 0, .42f), Maple([.62f, .98f, 1.2f, 1.02f, .70f], .80f, .22f, .30f), Maple([.42f, .92f, .88f, 1.05f, 1.12f, .60f, .30f], .66f, -.17f, .12f)];
    /// <param name="curl">How far the rim bends up, or down into the water.</param>
    private static Mesh Maple(float[] tip, float apart, float curl, float rough)
    {
        var v = new List<Vertex> { new(new(0, .06f, 0), Vector3.UnitY, Vector4.One, default) }; var f = new List<uint>();
        for (int i = 0; i < tip.Length; i++) { float a = (i - (tip.Length - 1) / 2f) * apart; void P(float turn, float r, float y) => v.Add(new(new(Sin(a + turn) * r, y + curl * r * r * (.6f + .4f * Sin(i * 2.3f)), -Cos(a + turn) * r), Vector3.Normalize(new(Sin(a) * .25f, 1, -Cos(a) * .25f)), Vector4.One, default)); P(-.36f, .30f, .04f); P(-.13f, tip[i] * .62f, .05f); P(0, tip[i], .16f); P(.13f, tip[i] * .62f, .05f); }
        uint n = (uint)v.Count - 1; for (uint i = 1; i < n; i++) f.AddRange([0, i + 1, i, 0, i, i + 1]); return new([.. v], [.. f]) { Material = new PbrMaterial(rough < .2f ? new(.42f, .36f, .34f, 1) : Vector4.One, 0, rough) { Translucency = new(rough < .2f ? .1f : .4f) } };
    }
}
