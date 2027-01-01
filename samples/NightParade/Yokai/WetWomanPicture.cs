using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Yokai;

using Bone = Mantis.Rendering.Bone;

/// <summary>Draws the <see cref="WetWoman"/>: a body of twelve metres that hangs on the way her head has gone, a wet robe, hair that falls as a curtain, two hands and a tongue, and the child that becomes a stone. It decides nothing.</summary>
internal sealed class WetWomanPicture
{
    private static readonly ConditionalWeakTable<ProjectGame, WetWomanPicture> All = [];
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static ShaderMaterial Wet_ => field ??= Files.Surface("yokai_wetwoman").CreateMaterial(new PbrMaterial(Vector4.One, 0, .3f) { Scatter = new(.05f, .03f, .02f), ScatterDepth = .002f, Translucency = new(.02f) }, new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None });
    private static float Smooth(float a, float b, float x) => Clay.Smooth(a, b, x);
    private static float Dice(int i, uint b) => Maker.Dice(i, b);

    // ---------------------------------------------------------------- her body

    private const int Rings = 92; private const float Step = .125f, Long = (Rings - 1) * Step;
    /// <summary>Half of her width and of her depth so many metres below the throat.</summary>
    private static (float Wide, float Deep) Size(float s)
    {
        static float Way(float s, ReadOnlySpan<(float At, float Is)> p) { for (int i = 1; i < p.Length; i++) if (s < p[i].At) { float t = Smooth(p[i - 1].At, p[i].At, s); return p[i - 1].Is + (p[i].Is - p[i - 1].Is) * t; } return p[^1].Is; }
        return (Way(s, [(0, .052f), (.05f, .080f), (.13f, .172f), (.30f, .142f), (.46f, .116f), (.68f, .170f), (.95f, .178f), (1.6f, .215f), (3.2f, .290f), (5.6f, .270f), (8.2f, .165f), (10.4f, .062f), (Long, .008f)]), Way(s, [(0, .050f), (.05f, .060f), (.13f, .082f), (.30f, .100f), (.46f, .084f), (.68f, .120f), (.95f, .140f), (1.6f, .180f), (3.2f, .250f), (5.6f, .235f), (8.2f, .145f), (10.4f, .056f), (Long, .007f)]));
    }
    private static Hold Held(float s) { float t = Math.Clamp(s / Step, 0, Rings - 1.001f); int k = (int)t; t -= k; t = t * t * (3 - 2 * t); return new(k, 1 - t, k + 1, t); }
    private static readonly (Vector3 At, Quaternion Turn)[] Rest = [.. Enumerable.Range(0, Rings).Select(i => (new Vector3(0, -i * Step, 0), Quaternion.Identity))];
    private static readonly Lazy<SkinnedModel> Snake = new(() => Build(20, 140)), SnakePlain = new(() => Build(12, 80));
    private static SkinnedModel Build(int around, int rows)
    {
        // The belly is flat and the back has a ridge. The seam is at the belly.
        var body = new Flesh(); body.Sheet(around, rows, (u, v) => { float a = u * Tau, s = v * Long; var (w, d) = Size(s); float snake = Smooth(.7f, 1.3f, s), c = Cos(a), lie = c > 0 ? 1 - .22f * snake * c * c : 1 + .22f * snake * Pow(-c, 8); return new(Sin(a) * w, -s, c * d * lie); }, (_, v) => Held(v * Long), (u, v, _) => new(u, v * Long, Size(v * Long).Wide, 0), (u, v) => new(u, v * Long), true);
        var robe = new Flesh(); const float hem = 1.52f; float Neck(float a) => .026f + .085f * Exp(-Pow(a / .30f, 2)); float Folds(float a, float s) => (.5f + .5f * Sin(a * 7 + .8f * Sin(s * 3) + 1.2f * Sin(a * 3 + 2))) * Smooth(.45f, 1.05f, s);
        float Dent(float a, float s) => (.5f - .5f * Sin(a * 7 + .8f * Sin(s * 3) + 1.2f * Sin(a * 3 + 2))) * Smooth(.45f, 1.05f, s);
        Vector3 Cloth(float a, float s, float over) { var (w, d) = Size(s); float f = Folds(a, s), out_ = .010f + over + .075f * f * Smooth(.5f, 1.3f, s) + .020f * Smooth(.05f, .16f, s) * Smooth(.42f, .20f, s) + .150f * Smooth(.55f, hem, s); return new(Sin(a) * (w + out_), -s, Cos(a) * (d + out_)); }
        // Turned by half, so that its seam lies under the hair.
        float A(float u) => (u - .5f) * Tau; float S(float u, float v) => float.Lerp(Neck(A(u)), hem + .09f * Sin(A(u) * 3) + .05f * Sin(A(u) * 7 + 1), v);
        robe.Sheet(around * 2, rows / 7, (u, v) => Cloth(A(u), S(u, v), 0), (u, v) => Held(S(u, v)), (u, v, _) => new(u, S(u, v), Dent(A(u), S(u, v)), .4f), (u, v) => new(u, v), true);
        // The collar goes round the neck and down to where one side lies over the other, and a cord holds it.
        robe.Sheet(around * 2, 4, (u, v) => Cloth(A(u), Neck(A(u)) - .004f + .050f * v, .006f * Sin(PI * v) + .002f), (u, v) => Held(Neck(A(u)) + .05f * v), (u, v, _) => new(u, .2f + v * .05f, .25f * (1 - Sin(PI * v)), .4f), (u, v) => new(u, v), true);
        robe.Sheet(around * 2, 6, (u, v) => { float s = .415f + .085f * v; return Cloth(A(u), s, .010f + .006f * Abs(Sin(v * PI * 3))); }, (_, v) => Held(.415f + .085f * v), (u, v, _) => new(u, v * .1f, 1 - Abs(Sin(v * PI * 3)), .4f), (u, v) => new(3 + u, v), true);
        return new([body.Part("body", Wet_, Rest), robe.Part("robe", Wet_, Rest)], [.. Rest.Select((b, i) => new Bone($"b{i}", -1, b.At, b.Turn, Vector3.One))], []);
    }
    private readonly Bone[] _bones = new Bone[Rings]; private SkinPose? _near, _far; private readonly List<Vector3> _way = [], _line = []; private readonly Vector3[] _x = new Vector3[Rings], _y = new Vector3[Rings], _z = new Vector3[Rings];

    /// <summary>From the throat down through the hip to the ground, and then along the line that her head has gone.</summary>
    // How much of it each piece of her upper body goes along, from the head down.
    private static readonly float[] Bends = [1, .82f, .55f, .28f, .08f, 0];
    /// <summary>Before her head comes she does what a snake does: she draws back and up and opens her sleeves like a hood, and stays so, trembling. The moment the sleeves shut she is there. From 0 to 1, and then how far she is thrown forward.</summary>
    private static (float Hood, float Thrown) Strikes(WetWoman n, float t) { if (n.Mood != Wets.Lunges) return default; float at = n.Ticks + t; return (Smooth(2, 17, at) * (1 - Smooth(WetWoman.Rears - 2, WetWoman.Rears + 3, at)), Smooth(WetWoman.Rears - 1, WetWoman.Rears + 5, at) * (1 - Smooth(WetWoman.Darts + 6, WetWoman.Darts + 34, at))); }
    private void Spine(WetWoman n, float t, float time, Vector3 ahead, float high, float sunk)
    {
        Vector3 On(float back) { float k = Math.Clamp(back / WetWoman.Gap, 0, WetWoman.Points - 1.001f); int i = (int)k; return Vector3.Lerp(Vector3.Lerp(n.LineBefore[i], n.Line[i], t), Vector3.Lerp(n.LineBefore[i + 1], n.Line[i + 1], t), k - i); }
        float up = Smooth(.40f, 1.15f, high), breath = .008f * Sin(time * 1.7f); _way.Clear(); var (hood, thrown) = Strikes(n, t);
        ReadOnlySpan<(float Back, float High)> tall = [(.03f, .885f), (.055f, .750f), (.085f, .585f), (.10f, .400f), (.20f, .215f), (.48f, .105f)], low = [(.10f, .74f), (.28f, .60f), (.52f, .46f), (.74f, .37f), (.90f, .33f), (1.06f, .31f)];
        for (int i = 0; i < tall.Length; i++) { float back = float.Lerp(low[i].Back, tall[i].Back, up), y = float.Lerp(low[i].High, tall[i].High, up) * high; var p = On(back); _way.Add(p + new Vector3(0, MathF.Max(y, .10f) + (i < 3 ? breath : 0), 0) + Vector3.Cross(Vector3.UnitY, ahead) * (.022f * Sin(time * .8f + i * .7f) * up + .012f * hood * Sin(time * 47 + i)) + ahead * (Bends[i] * (.42f * thrown - .50f * hood)) + new Vector3(0, Bends[i] * (.24f * hood - .20f * thrown), 0)); }
        for (float s = 1.32f; s < WetWoman.Long; s += .25f) _way.Add(On(s) + new Vector3(0, Size(s + .5f * up).Deep * .80f + .30f * _arch * Smooth(2, 3, s) * Smooth(9.5f, 7.5f, s) * MathF.Max(0, Sin(s * 1.5f - time * .9f)), 0)); // In the fight her back stands up in humps.
        var last = _way[^1]; var on = Vector3.Normalize(last - _way[^3]); for (int i = 1; i < 14; i++) { var p = last + on * (i * .25f); p.Y = Max(Ground.Height(p.X, p.Z), WetWoman.Depth(p) > 0 ? WetWoman.Level - .06f : -99) + .03f; _way.Add(p); }
        // Points at equal steps along a smooth line.
        _line.Clear(); _line.Add(_way[0]); float left = Step; var was = _way[0]; for (int i = 0; i + 1 < _way.Count && _line.Count < Rings; i++) { Vector3 a = _way[Math.Max(0, i - 1)], b = _way[i], c = _way[i + 1], d = _way[Math.Min(_way.Count - 1, i + 2)]; for (int k = 1; k <= 8 && _line.Count < Rings; k++) { float f = k / 8f; var q = .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f); float far = Vector3.Distance(was, q); while (far >= left && far > 1e-6f && _line.Count < Rings) { was = Vector3.Lerp(was, q, left / far); _line.Add(was); far = Vector3.Distance(was, q); left = Step; } left -= far; was = q; } }
        while (_line.Count < Rings) _line.Add(_line[^1] + on * Step); float under = -1.5f * sunk; var z = ahead;
        for (int i = 0; i < Rings; i++)
        {
            var y = Vector3.Normalize(_line[Math.Max(0, i - 1)] - _line[Math.Min(Rings - 1, i + 1)]); var to = i * Step < 1.4f ? ahead * .9f - Vector3.UnitY : -Vector3.UnitY; to -= y * Vector3.Dot(to, y); if (to.LengthSquared() > .01f) z = Vector3.Normalize(Vector3.Lerp(Vector3.Normalize(z - y * Vector3.Dot(z, y)), Vector3.Normalize(to), .6f)); z = Vector3.Normalize(z - y * Vector3.Dot(z, y)); var x = Vector3.Cross(y, z); (_x[i], _y[i], _z[i]) = (x, y, z); _line[i] += new Vector3(0, under, 0);
            float swell = 1 + .025f * Sin(time * 1.7f - i * .12f) * Smooth(1, 3, i * Step); _bones[i] = new($"b{i}", -1, _line[i], Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1))), new Vector3(swell, 1, swell));
        }
    }

    // ---------------------------------------------------------------- her hair

    private const int Chains = 26, Nodes = 10; private const float Link = .165f;
    private static readonly Lazy<SkinnedModel> Curtain = new(() =>
    {
        var hair = new Flesh(); (Vector3 At, Quaternion Turn)[] rest = [.. Enumerable.Range(0, Chains * Nodes).Select(i => (new Vector3(i / Nodes, -(i % Nodes) * Link, 0), Quaternion.Identity))]; const float all = (Nodes - 1) * Link;
        for (int c = 0; c < Chains; c++) for (int l = 0; l < 4; l++)
        {
            bool thin = l > 2; int own = c * 13 + l; float off = l == 0 ? 0 : (Dice(own, 6001) - .5f) * (thin ? .095f : .050f), out_ = l == 0 ? 0 : thin ? .004f * Dice(own, 6002) : -.004f - .010f * Dice(own, 6002), wide = thin ? .005f + .005f * Dice(own, 6003) : .024f + .020f * Dice(own, 6003), ends = all * ((thin ? .45f : .62f) + (thin ? .55f : .38f) * Dice(own, 6004)), id = Dice(own, 6005); int bone = c * Nodes;
            hair.Sheet(thin ? 1 : 3, 16, (u, v) => { float s = v * ends, w = wide * Smooth(-.02f, .10f, v) * (1 - .94f * Smooth(.55f, 1, v)), x = (u - .5f) * 2; float free = Smooth(0, .16f, v); return new(c + free * off * (1 - (thin ? .1f : .62f) * Smooth(.15f, .8f, v)) + x * w + free * (thin ? .030f : .022f) * Sin(s * (thin ? 6 : 5) + own) * v, -s, free * out_ - .014f * x * x + .005f * Sin(s * 9 + own * 2) * v); }, (_, v) => { float k = Math.Clamp(v * ends / Link, 0, Nodes - 1.001f); int i = (int)k; k -= i; k = k * k * (3 - 2 * k); return new(bone + i, 1 - k, bone + i + 1, k); }, (_, _, _) => new(id, 0, 0, .25f), (u, v) => new(u, .04f + .96f * v));
        }
        return new([hair.Part("hair", Wet_, rest)], [.. rest.Select((b, i) => new Bone($"h{i}", -1, b.At, b.Turn, Vector3.One))], []);
    });
    private readonly Vector3[] _node = new Vector3[Chains * Nodes], _nodeWas = new Vector3[Chains * Nodes]; private readonly Bone[] _hairs = new Bone[Chains * Nodes]; private SkinPose? _hair; private bool _hung; private int _settles; private float _then = -1;
    private Vector3 _drag; private float _headAt;
    // They hang from a parting on the crown: most to the back and the sides, and nine straight over the face.
    private static float Round(int c) => c < 9 ? (c - 4) * .21f : 1.05f + (c - 9) * (Tau - 2.10f) / (Chains - 10);
    // Compiled well at once. Otherwise the runtime does it again while one walks past, and the picture waits 10 ms for it.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void Falls(Canvas canvas, in Matrix4x4 head, float veil, float dt, Vector3? pulls)
    {
        Matrix4x4.Invert(head, out var back); var middle = new Vector3(0, .105f, .012f); var skull = new Vector3(.098f, .134f, .118f); if (!_hung) _settles = _away > 40 ? 6 : 60; bool still = _settles > 0; int runs = !still ? 1 : Show.Still ? _settles : Math.Min(_settles, 6), turns = _away > 30 ? 2 : 6; // Far away nobody sees that it is still falling. It settles over ten pictures, so that none of them waits.
        _settles = Math.Max(0, _settles - runs); if (still) dt = 1 / 40f; var h = head; float part = 1 - veil;
        Vector3 Root(int c) { float a = Round(c); return Vector3.Transform(middle + new Vector3(Sin(a) * .040f + (c < 9 ? Sign(a + .01f) * .014f * part : 0), .124f, Cos(a) * .036f - .012f), h); }
        for (int r = 0; r < runs; r++)
        {
            for (int c = 0; c < Chains; c++)
            {
                int first = c * Nodes; float a = Round(c); var root = Root(c); if (!_hung && r == 0) for (int k = 0; k < Nodes; k++) _node[first + k] = _nodeWas[first + k] = root + Vector3.TransformNormal(new(Sin(a) * .1f * Min(k, 1), 0, Cos(a) * .1f * Min(k, 1)), h) - new Vector3(0, k * Link, 0);
                _node[first] = root; for (int k = 1; k < Nodes; k++) { ref var p = ref _node[first + k]; var go = (p - _nodeWas[first + k]) * Exp(-dt * 3.2f); _nodeWas[first + k] = p; float most = .30f; if (go.Length() > most) go *= most / go.Length(); p += go + (_drag - new Vector3(0, 9.8f, 0)) * dt * dt; if (pulls is { } hand && c is >= 9 and < 13 && k is 4 or 5) p = Vector3.Lerp(p, hand, .5f); }
                // Behind the ears it lies close to the skull, so that it stays on her back when she looks down.
                Vector3? pinned = null; if (c >= 9) { float behind = Smooth(.4f, -.9f, Cos(a)); pinned = Vector3.Transform(middle + new Vector3(Sin(a) * .103f, .062f - .030f * behind, Cos(a) * .124f), h); }
                for (int turn = 0; turn < turns; turn++)
                {
                    if (pinned is { } pin) _node[first + 1] = pin;
                    for (int k = 1; k < Nodes; k++) { ref var p = ref _node[first + k]; ref var q = ref _node[first + k - 1]; var way = p - q; float l = way.Length(); if (l < 1e-5f) continue; var fix = way * ((l - Link) / l); if (k == 1) p -= fix; else { p -= fix * .6f; q += fix * .4f; } }
                    for (int k = 1; k < Nodes; k++)
                    {
                        ref var p = ref _node[first + k]; var local = Vector3.Transform(p, back) - middle; var e = local / skull; float l = e.Length(); bool moved = false; if (l < 1) { local *= 1 / Max(l, .05f); moved = true; }
                        // When she opens her eyes, the curtain parts before them.
                        if (c < 9 && local.Z > 0 && local.Y is > -.24f and < .10f) { float side = Sign(Round(c) + .01f), least = .100f * part * Smooth(.10f, .02f, local.Y); if (local.X * side < least) { local.X = side * least; moved = true; } }
                        if (moved) p = Vector3.Transform(local + middle, h);
                        // Her shoulders and her back, as a row of balls.
                        for (int b = 0; b < 8; b++) { var off = p - _line[b]; var (w, d) = b == 0 ? (.062f, .062f) : Size(b * Step); float x = Vector3.Dot(off, _x[b]) / (w + .015f), y = Vector3.Dot(off, _y[b]) / .10f, z = Vector3.Dot(off, _z[b]) / (d + .018f), m = Sqrt(x * x + y * y + z * z); if (m is < 1 and > .05f) p = _line[b] + off / m; }
                        float floor = _floor + .012f + .010f * Dice(c * 3 + k, 6010); if (p.Y < floor) p.Y = floor;
                    }
                }
            }
            _hung = true;
        }
        for (int c = 0; c < Chains; c++)
        {
            float a = Round(c); var z = Vector3.TransformNormal(new(Sin(a), 0, Cos(a)), h); int first = c * Nodes;
            for (int k = 0; k < Nodes; k++) { var y = _node[first + Math.Max(0, k - 1)] - _node[first + Math.Min(Nodes - 1, k + 1)]; y = y.LengthSquared() < 1e-9f ? Vector3.UnitY : Vector3.Normalize(y); var to = z - y * Vector3.Dot(z, y); z = to.LengthSquared() < 1e-5f ? Vector3.Normalize(Vector3.Cross(y, Vector3.UnitX)) : Vector3.Normalize(to); var x = Vector3.Cross(y, z); _hairs[first + k] = new($"h{first + k}", -1, _node[first + k], Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1))), Vector3.One); }
        }
        _hair ??= Curtain.Value.CreatePose(SkinningMode.Gpu); _hair.SetLocal(_hairs); _hair.AddTo(canvas.Scene, Matrix4x4.Identity, Vector4.One);
    }
    private float _floor, _away;

    // ---------------------------------------------------------------- the tongue

    private const int Tip = 14; private static readonly Lazy<SkinnedModel> Tongue = new(() =>
    {
        var t = new Flesh(); (Vector3 At, Quaternion Turn)[] rest = [.. Enumerable.Range(0, Tip).Select(i => (new Vector3(0, -i * .05f, 0), Quaternion.Identity))]; const float all = (Tip - 1) * .05f; Hold On(float s) { float k = Math.Clamp(s / .05f, 0, Tip - 1.001f); int i = (int)k; return new(i, 1 - k + i, i + 1, k - i); }
        t.Sheet(10, 26, (u, v) => { float a = u * Tau, s = v * all, r = .0125f * (1 - .62f * v); return new(Sin(a) * r, -s, Cos(a) * r * .45f); }, (_, v) => On(v * all), (_, _, _) => new(0, 0, 0, .6f), (u, v) => new(u, v), true);
        foreach (int side in (int[])[-1, 1]) t.Sheet(6, 8, (u, v) => { float a = u * Tau, r = .0044f * (1 - .9f * v); return new(side * (.0025f + .030f * v * v) + Sin(a) * r, -all - .075f * v + .006f, Cos(a) * r); }, (_, _) => On(all), (_, _, _) => new(0, 0, 0, .6f), (u, _) => new(u, 1), true);
        return new([t.Part("tongue", Wet_, rest)], [.. rest.Select((b, i) => new Bone($"t{i}", -1, b.At, b.Turn, Vector3.One))], []);
    });
    private SkinPose? _tongue; private readonly Bone[] _tips = new Bone[Tip];
    private void Licks(Canvas canvas, in Matrix4x4 head, float out_, float time, bool down)
    {
        if (out_ < .06f) return; var ahead = Vector3.TransformNormal(Vector3.UnitZ, head); var side = Vector3.TransformNormal(Vector3.UnitX, head); var from = Vector3.Transform(new(0, .046f, .098f), head); float l = .62f * out_; var flat = Vector3.Normalize(ahead with { Y = 0 }); var end = from + flat * (.40f * l + .05f) + side * (.10f * Sin(time * 5.1f) * out_); end.Y = down ? Max(_floor + .02f + .02f * Max(0, Sin(time * 9)), from.Y - l * .85f) : from.Y - .12f * l + .05f * Sin(time * 8); var mid = from + ahead * (.36f * l + .03f); var last = from; var z = Vector3.TransformNormal(Vector3.UnitY, head);
        for (int i = 0; i < Tip; i++) { float t = i / (Tip - 1f), s = 1 - t; var p = from * (s * s) + mid * (2 * s * t) + end * (t * t); float n = t + .02f, m = 1 - n; var next = from * (m * m) + mid * (2 * m * n) + end * (n * n); var y = Vector3.Normalize(p - next); z = Vector3.Normalize(z - y * Vector3.Dot(z, y)); var x = Vector3.Cross(y, z); _tips[i] = new($"t{i}", -1, p, Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1))), Vector3.One); last = p; }
        _tongue ??= Tongue.Value.CreatePose(SkinningMode.Gpu); _tongue.SetLocal(_tips); _tongue.AddTo(canvas.Scene, Matrix4x4.Identity, Vector4.One);
    }

    // ---------------------------------------------------------------- the child, and what others left

    /// <summary>A small thing wound into cloth. It lies along X with its head at the far end, and the hood opens upward.</summary>
    private static readonly Lazy<Mesh> Child = new(() => Wound(.0062f)), Old = new(() => Wound(.0185f));
    private static Mesh Wound(float cell)
    {
        var clay = new Clay().Ball(0, new(-.005f, 0, 0), new(.128f, .084f, .094f), .03f).Ball(0, new(-.125f, -.006f, 0), new(.085f, .062f, .074f), .05f).Ball(0, new(.172f, .012f, 0), new(.080f, .080f, .084f), .055f).Ball(0, new(.238f, .020f, .006f), new(.034f, .020f, .030f), .03f, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .3f));
        clay.Press(p => -.0020f * Clay.Ridge(p.X - .096f, .020f), new(.096f, 0, 0), .14f);
        // The hood is a corner of the cloth, laid over twice: a thick rim, and inside it is dark.
        var hood = new Vector3(.172f, .080f, .018f); float Ring(Vector3 p, float round, float low, float thick) { var q = p - hood; q.Y -= q.Z * -.30f; float r = Sqrt(q.X * q.X * 1.20f + q.Z * q.Z) - round - .004f * Sin(Atan2(q.Z, q.X) * 3 + 1); return Sqrt(r * r + (q.Y + low) * (q.Y + low)) - thick; }
        clay.Add(0, p => Ring(p, .055f, .006f, .0125f), hood, .085f, .012f).Cut(p => Clay.Egg(p - hood, new(.046f, .066f, .052f)), hood, .068f, .008f).Add(0, p => Ring(p, .042f, .018f, .0085f), hood, .070f, .003f).Add(0, p => Ring(p, .031f, .030f, .0070f), hood, .060f, .002f);
        // It is wound in one long strip, each turn over the one before.
        clay.Press(p => { float a = Atan2(p.Z, p.Y), wound = p.X * 21 + a * 1.0f + .5f * Sin(a * 2 + p.X * 9), f = wound / Tau - Floor(wound / Tau), slack = .6f + .4f * Sin(a * 3 + Floor(wound / Tau) * 2.3f); return (.0110f * slack * Smooth(0, .07f, f) * (1 - f) + .0022f * Sin(a * 7 + p.X * 70 + 2 * Sin(a * 2)) * f - .002f) * Smooth(.100f, .06f, p.X); }, default, .32f);
        foreach (float x in (float[])[-.075f, .035f]) { clay.Press(p => .0055f * Clay.Ridge(p.X - x - .02f * Sin(Atan2(p.Z, p.Y) * 2), .0055f) - .009f * Clay.Ridge(p.X - x, .024f), new(x, 0, 0), .13f); clay.Limb(0, new(x - .008f, .066f, .030f), new(x + .012f, .078f, .034f), .011f, .009f, .006f).Limb(0, new(x, .074f, .034f), new(x + .034f, .064f, .058f), .0055f, .008f, .006f, .5f, Vector3.UnitY).Limb(0, new(x, .074f, .034f), new(x - .030f, .058f, .062f), .0055f, .008f, .006f, .5f, Vector3.UnitY); }
        var made = new Flesh(); made.Add(clay, clay.Cast(cell), (_, _) => .8f, clay.Distance, _ => new(0, 1)); return made.Net(Wet_);
    }
    // A hand no longer than a thumb. It is of two pieces, so that it can close.
    private static readonly Lazy<Mesh> Palm = new(() => { var clay = new Clay().Ball(0, new(.017f, 0, 0), new(.021f, .0100f, .0185f), .008f).Limb(0, new(-.055f, -.004f, 0), new(-.004f, 0, 0), .0165f, .0120f, .006f).Limb(0, new(.006f, -.003f, .012f), new(.022f, -.006f, .026f), .0068f, .0054f, .006f); clay.Press(p => -.0022f * Clay.Ridge(p.X + .004f, .0030f), new(-.004f, 0, 0), .02f); return Small(clay); });
    private static readonly Lazy<Mesh> Fingers = new(() => { var clay = new Clay(); for (int i = 0; i < 4; i++) { float z = (1.5f - i) * .0092f, l = i switch { 0 => .92f, 3 => .74f, _ => 1 }; clay.Limb(0, new(-.004f, -.0005f, z), new(.011f * l, .0005f, z * 1.05f), .0060f, .0056f, .003f).Limb(0, new(.011f * l, .0005f, z * 1.05f), new(.021f * l, -.0060f, z * 1.02f), .0055f, .0046f, .002f); } return Small(clay); });
    private static Mesh Small(Clay clay) { var made = new Flesh(); made.Add(clay, clay.Cast(.0016f), (_, _) => .95f, clay.Distance, _ => new(0, 1)); return made.Net(Wet_); }
    /// <summary>It comes out beside the hood, feels for the edge, and holds it. After that it does not move again.</summary>
    /// <param name="ticks">How long one has been near enough to see it.</param>
    private static void Reaches(Canvas canvas, in Matrix4x4 child, float ticks, float stone, float wet, bool near)
    {
        float out_ = Smooth(35, 85, ticks), open = Smooth(80, 100, ticks) - .8f * Smooth(104, 122, ticks) + .8f * Smooth(134, 150, ticks) - Smooth(158, 190, ticks), curl = 1.05f - .95f * Math.Clamp(open, 0, 1); if (out_ <= 0) return;
        var x = Vector3.Normalize(new Vector3(.62f, .74f - .30f * Smooth(150, 190, ticks), .10f)); var z = Vector3.Normalize(Vector3.Cross(x, new Vector3(-.5f, .8f, .1f))); var y = Vector3.Cross(z, x); var at = new Vector3(.076f, .086f, .040f) - x * (.075f * (1 - out_)); var hand = new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1) * child;
        void One(Mesh m, Matrix4x4 to, string id) => canvas.Scene.Batches.Add(new(m, [new(to, new(stone, wet, 0, 0))]) { Id = id + (near ? "-near" : ""), FirstPerson = near, Layers = near ? 1 | Limbs.Layer : 1, Passes = RenderPass.Color }); One(Palm.Value, hand, "wet-palm"); One(Fingers.Value, Matrix4x4.CreateRotationZ(-curl) * Matrix4x4.CreateTranslation(.033f, .001f, 0) * hand, "wet-fingers");
    }
    private static void Lay(Canvas canvas, Matrix4x4 at, float stone, string id, bool near = false) => canvas.Scene.Batches.Add(new(Child.Value, [new(at, new(stone, near ? .5f : 1, 0, 0))]) { Id = id, FirstPerson = near, Layers = near ? 1 | Limbs.Layer : 1, /* what moves and throws a shadow lets the map of the rain be drawn again */ Passes = RenderPass.Color });
    /// <summary>How much of it is stone.</summary>
    private static float Turned(float steps) => Smooth(14, WetWoman.Heavy - 6, steps);
    private static readonly House Guards = new("wet-guards", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1]) { var from = new Vector3(s * .07f, .035f, -.13f); var to = new Vector3(s * .12f, .030f, .12f); m.Tube(Looks.Indigo, [from, Vector3.Lerp(from, to, .5f) + new Vector3(0, -.006f, 0), to], t => .040f + .012f * t, new(.6f, .6f, .62f), 16, (t, a) => .62f + .38f * Abs(Cos(a)) + .05f * Sin(t * 20 + a), 0, true); for (int i = 0; i < 5; i++) { float a = -.8f + i * .4f; var o = new Vector3(Sin(a) * .044f, .034f * Cos(a), 0); m.Timber(Looks.Iron, Vector3.Lerp(from, to, .15f) + o, Vector3.Lerp(from, to, .85f) + o * 1.15f, .011f, .004f, null, new(.9f, .7f, .55f)); } foreach (float t in (float[])[.2f, .8f]) m.Lash(Looks.Rope, Vector3.Lerp(from, to, t), Vector3.Normalize(to - from), .043f + .008f * t, .0025f, 2); }
    }, .4f) { Casts = 0b0001 };

    /// <summary>The bundle lies on both arms, and the sleeves have wound themselves round the wrists.</summary>
    public static bool Cradle(Canvas canvas, ProjectGame w, Limbs limbs, in Matrix4x4 eyes, Vector3 low)
    {
        if (!w.Hunter.Cradles) return false; var n = WetWoman.Of(w); float load = w.Hunter.Load, time = canvas.Time, tired = load * load, pull = Math.Clamp(n.Pulls / (float)WetWoman.Out, 0, 1), tugs = pull > 0 ? Sin(time * 11) * .012f * Smooth(0, .2f, pull) : 0;
        var at = new Vector3(.004f * Sin(time * 9.3f) * tired, -.250f - .070f * load + .006f * Sin(time * 1.6f), -.485f + .02f * load) + low; var y = Vector3.Normalize(new Vector3(.02f * Sin(time * 1.1f), .86f, .52f)); var x = Vector3.Normalize(new Vector3(-1, .10f, .06f)); x = Vector3.Normalize(x - y * Vector3.Dot(x, y)); var z = Vector3.Cross(x, y);
        float breath = 1 + .012f * Sin(time * 2.6f) * (1 - Turned(n.Walked)); var lies = Matrix4x4.CreateScale(.80f, .80f * breath, .80f) * new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1); Lay(canvas, lies * eyes, Turned(n.Walked), "wet-child-near", true); Reaches(canvas, lies * eyes, n.Had + canvas.Blend, Turned(n.Walked), .5f, true);
        // One hand is under the back and one under the head. Both wrists are bound to it.
        Vector3 right = at + new Vector3(.120f, -.050f + tugs, .092f + pull * .06f), left = at + new Vector3(-.215f, -.058f - tugs, .070f + pull * .06f); static Vector3 Flip(Vector3 v) => new(-v.X, v.Y, v.Z);
        limbs.Right = (right, Limbs.Facing(new(-.97f, .02f, -.16f), new(-.10f, -.42f, .90f)), Curls.Of("loose"), 1); limbs.Hand = (Flip(left), Limbs.Facing(new(-.80f, .16f, -.58f), new(-.35f, -.62f, .70f)), Curls.Of("loose"), 1);
        foreach (var (wrist, side) in ((Vector3, int)[])[(right, 1), (left, -1)]) { var arm = Vector3.Normalize(new Vector3(side * .80f, -.42f, .42f)); var up = Vector3.Normalize(Vector3.UnitY - arm * arm.Y); var a = Vector3.Cross(up, arm); var on = wrist + arm * (.050f - .05f * pull); Cuff.Draw(canvas, new Matrix4x4(a.X, a.Y, a.Z, 0, up.X, up.Y, up.Z, 0, arm.X, arm.Y, arm.Z, 0, on.X, on.Y, on.Z, 1) * eyes, moves: true, copy: side + 1); }
        return true;
    }
    private static readonly Look Linen = new("canvas", new Wear(.10f, 0) { Uneven = .6f, Both = true, Tint = new(.80f, .79f, .72f, .4f), Thin = new(.10f, .10f, .08f) });
    private static readonly House Cuff = new("wet-cuff", (m, _, _) => { for (int i = 0; i < 6; i++) { float z = -.02f + i * .019f, lean = .010f * Sin(i * 2.1f); var ring = new Vector3[25]; for (int k = 0; k <= 24; k++) { float a = k * Tau / 24; ring[k] = new(Cos(a) * (.040f + .002f * i), Sin(a) * (.036f + .002f * i), z + lean * Sin(a) + .010f * k / 24); } m.Tube(Linen, ring, t => .0095f + .002f * Sin(t * 19 + i), new Vector3(.95f - .05f * (i % 3)), 7, (t, a) => 1 + .15f * Sin(a * 3 + t * 9), i); } }, .1f) { Casts = 0 };
    // Her own sleeves hang from the forearm to the ground, and drip. Each is one piece from the shoulder to the wrist.
    private const int Joints = 13; private static readonly Lazy<SkinnedModel> Sleeve = new(() =>
    {
        var cloth = new Flesh(); (Vector3 At, Quaternion Turn)[] rest = [.. Enumerable.Range(0, Joints).Select(i => (new Vector3(0, 0, i * .05f), Quaternion.Identity))]; const float all = (Joints - 1) * .05f;
        float Fold(float a, float v) => .5f + .5f * Sin(v * 26 + 2.2f * Sin(a * 2) + a * 3);
        // Soaked it lies on the arm, and what is too much of it hangs down in one heavy, narrow fold with a torn edge.
        cloth.Sheet(28, 26, (u, v) =>
        {
            float a = u * Tau, c = Cos(a), s = Sin(a), down = s < 0 ? Pow(-s, .62f) : 0, pocket = Smooth(.40f, .70f, v), f = Fold(a, v), w = .052f + .044f * Smooth(.26f, 0, v) + .050f * Smooth(.55f, 1, v) + .006f * f;
            float torn = .5f + .5f * Sin(v * 19 + 2 * Sin(v * 7)), hang = .050f + pocket * (.34f + .10f * torn + .20f * Smooth(.7f, 1, v)); return new(c * w * (1 - .80f * down * pocket) + (.014f * Sin(v * 23 + s * 5) + .010f * Sin(v * 9)) * down * pocket, s >= 0 ? s * w : -down * hang, v * all + .018f * down * pocket * Sin(a * 3 + v * 11));
        }, (_, v) => { float k = Math.Clamp(v * (Joints - 1), 0, Joints - 1.001f); int i = (int)k; k -= i; return new(i, 1 - k, i + 1, k); }, (u, v, _) => { float s = Sin(u * Tau), low = s < 0 ? Pow(-s, .62f) * Smooth(.40f, .70f, v) : 0; return new(u, 10 + v, low, .4f); }, (u, v) => new(u, v));
        return new([cloth.Part("sleeve", Wet_, rest)], [.. rest.Select((b, i) => new Bone($"s{i}", -1, b.At, b.Turn, Vector3.One))], []);
    });
    private readonly SkinPose?[] _sleeves = new SkinPose?[2]; private readonly Bone[] _folds = new Bone[Joints];
    private void Clothes(Canvas canvas, int which, Vector3 shoulder, Vector3 elbow, Vector3 wrist)
    {
        var from = shoulder + Vector3.Normalize(shoulder - elbow) * .055f; var to = wrist + Vector3.Normalize(elbow - wrist) * .055f; Vector3 On(float t) { const float corner = .46f, round = .15f; if (t < corner - round) return Vector3.Lerp(from, elbow, t / corner); if (t > corner + round) return Vector3.Lerp(elbow, to, (t - corner) / (1 - corner)); float f = (t - corner + round) / (2 * round); var a = Vector3.Lerp(from, elbow, 1 - round / corner); var b = Vector3.Lerp(elbow, to, round / (1 - corner)); return a * ((1 - f) * (1 - f)) + elbow * (2 * f * (1 - f)) + b * (f * f); }
        var y = Vector3.UnitY; for (int i = 0; i < Joints; i++)
        {
            float t = i / (Joints - 1f); var p = On(t); var z = Vector3.Normalize(On(Min(1, t + .04f)) - On(Max(0, t - .04f))); var up = Vector3.UnitY - z * z.Y; up = up.LengthSquared() < .02f ? y : Vector3.Normalize(up); y = Vector3.Normalize(up - z * Vector3.Dot(up, z)); var x = Vector3.Cross(y, z); float room = float.Lerp(1, Math.Clamp((p.Y - _floor - .01f) / .36f, .18f, 1), Smooth(.40f, .70f, t));
            _folds[i] = new($"s{i}", -1, p, Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1))), new(1, room, 1));
        }
        var pose = _sleeves[which] ??= Sleeve.Value.CreatePose(SkinningMode.Gpu); pose.SetLocal(_folds); pose.AddTo(canvas.Scene, Matrix4x4.Identity, Vector4.One);
        // It drips from the lowest edge, and she has never been dry.
        for (int i = 0; i < 14; i++)
        {
            float own = Dice(i + which * 20, 6140), turn = canvas.Time * (.9f + .5f * own) + own * 7, f = turn - Floor(turn); int round = (int)Floor(turn); float t = .55f + .45f * Dice(round * 14 + i, 6141 + (uint)which); var at = On(t) - Vector3.UnitY * (.20f + .06f * own); float hangs = .30f, falls = MathF.Max(0, f - hangs) * .85f, fast = 9.8f * falls; at.Y -= 4.9f * falls * falls; if (at.Y < _floor) continue;
            float thick = .0034f * Smooth(0, hangs, f), long_ = thick * (1.2f + .9f * fast); _drips.Add(new(Matrix4x4.CreateScale(thick, long_, thick) * Matrix4x4.CreateTranslation(at), Vector4.One));
        }
    }
    private static readonly List<Instance> _drips = [];
    private static Mesh Bead => field ??= new(KappaLook.Bead.Vertices, KappaLook.Bead.Indices) { Material = new PbrMaterial(new(.34f, .38f, .37f, 1), 0, .10f) { Translucency = new(.5f) } };

    // ---------------------------------------------------------------- all of her in one picture

    private Folk.Likeness? _she; private static readonly LongNeckPicture _neck = new(new Vector3(.37f, .325f, .29f)); private readonly Bone[]?[] _arms = new Bone[]?[2]; private readonly SkinPose?[] _poses = new SkinPose?[2];
    private readonly (Vector3 Wrist, Vector3 Fingers, Vector3 Back, float Curl)[] _hands = new (Vector3, Vector3, Vector3, float)[2]; private readonly Vector3[] _plants = new Vector3[2], _plantWas = new Vector3[2]; private readonly float[] _steps = [1, 1]; private bool _posed, _reaches = true;
    private static readonly float[] Open = [.30f, .15f, .12f, .18f, .16f, .20f, .12f, .14f, .20f, .12f, .16f, .20f, .12f, .20f, .22f, .14f, .05f], Claw = [.45f, .35f, .45f, .10f, .55f, .70f, .12f, .55f, .72f, .14f, .55f, .70f, .14f, .60f, .66f, .30f, .20f];

    private static readonly List<Instance> _old = [];
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, WetWoman.Middle) > 200) return; WetPool.Draw(canvas, w); var n = WetWoman.Of(w); float t = canvas.Blend; bool lost = w.Fact("wet.guards") == "lost";
        _old.Clear(); for (int i = 0; i < WetWoman.Others.Length; i++) { var p = WetWoman.Others[i]; if (!canvas.Sees(p, .5f, 45)) continue; var at = Matrix4x4.CreateRotationX(.4f * (Dice(i, 6020) - .5f)) * Matrix4x4.CreateRotationY(Tau * Dice(i, 6021)) * Matrix4x4.CreateTranslation(Ground.On(p, .012f)); _old.Add(new(at, new(1, 1, 0, 0))); if (i % 2 == 0) Guards.Draw(canvas, Matrix4x4.CreateRotationY(3 * i) * Matrix4x4.CreateTranslation(Ground.On(p + new Vector3(.24f, 0, .12f), .004f)), copy: i); }
        if (_old.Count > 0) canvas.Scene.Batches.Add(new(Old.Value, [.. _old]) { Id = "wet-others", Passes = RenderPass.Color });
        if (n.Lies_ is { } lies) { var turn = Matrix4x4.CreateRotationY(1.1f) * Matrix4x4.CreateTranslation(Ground.On(lies, .062f)); Lay(canvas, turn, n.Chipped ? 1 : Turned(n.Walked), "wet-child"); if (n.Walked > 3) Reaches(canvas, turn, 999, n.Chipped ? 1 : Turned(n.Walked), 1, false); if (lost && n.Stone) Guards.Draw(canvas, Matrix4x4.CreateRotationY(.4f) * Matrix4x4.CreateTranslation(Ground.On(lies + new Vector3(.05f, 0, .20f), .006f)), moves: true, copy: 90); }
        if (n.Mood is Wets.Away or Wets.Gone && !n.Ending || n.Sunk >= .999f) return; int first = canvas.Scene.Batches.Count; All.GetValue(w, _ => new()).Show_(canvas, w, n, t); Blade.Give.Sway(canvas, w, n, first); Blade.Paint.Outline(canvas, w, n, first);
    }
    private void Show_(Canvas canvas, ProjectGame w, WetWoman n, float t)
    {
        float dt = _then < 0 ? 0 : Math.Clamp(canvas.Time - _then, 0, .05f), time = canvas.Time; _then = canvas.Time; float sunk = float.Lerp(n.SunkBefore, n.Sunk, t), high = float.Lerp(n.HighBefore, n.High, t), veil = float.Lerp(n.VeilBefore, n.Veil, t), tongue = float.Lerp(n.TongueBefore, n.Tongue, t), holds = float.Lerp(n.HoldsBefore, n.Holds, t); var ahead = Vector3.Normalize(Vector3.Lerp(n.AheadBefore, n.Ahead, t)); var feet = Vector3.Lerp(n.LineBefore[0], n.Line[0], t);
        if (Vector3.Distance(feet, _was) > 1.5f) { _hung = false; _posed = false; } _was = feet; _arch += ((n.Mood is Wets.Circles or Wets.Lunges or Wets.Sweeps or Wets.Reels ? 1 : 0) - _arch) * (1 - Exp(-dt * 2)); Spine(n, t, time, ahead, high, sunk); float far = _away = Vector3.Distance(canvas.Eye, _line[0]); bool sees = canvas.Sees(_line[Rings / 2], 7, 160); if (!sees) return; _drips.Clear();
        var pose = far < 12 ? _near ??= Snake.Value.CreatePose(SkinningMode.Gpu) : _far ??= SnakePlain.Value.CreatePose(SkinningMode.Gpu); pose.SetLocal(_bones); pose.AddTo(canvas.Scene, Matrix4x4.Identity, Vector4.One);
        // Her head stands upright over the throat, however she lies. When she reads, her face is close to the ground.
        bool reads = n.Mood is Wets.Reads or Wets.Seeks or Wets.Follows, fights = n.Mood is Wets.Circles or Wets.Lunges or Wets.Sweeps or Wets.Reels; float up = Smooth(.40f, 1.15f, high); _floor = Max(Ground.Height(feet.X, feet.Z), WetWoman.Depth(feet) > 0 ? WetWoman.Level - .02f : -99) - 1.5f * sunk;
        float nod = n.Mood switch { Wets.Washes => -.42f, Wets.Sits => -.40f, Wets.Offers => -.16f, Wets.Coils => -.45f, Wets.Lies => -.30f, _ => reads ? -.62f : -.05f }; _nod = _posed ? float.Lerp(nod, _nod, Exp(-dt * 4)) : nod; var sway = Vector3.Cross(Vector3.UnitY, ahead) * (reads ? .22f * Sin(time * 1.9f) : n.Mood == Wets.Washes ? .20f : .06f * Sin(time * .7f)); var look = Vector3.Normalize(ahead + sway + new Vector3(0, _nod, 0));
        // In the fight she looks at whoever has put him down, wherever her body goes.
        if (fights && w.Hunter is { } h) { var to = Vector3.Normalize(Vector3.Lerp(h.FeetBefore, h.Feet, t) + new Vector3(0, h.Eye, 0) - _line[0] - new Vector3(0, .25f, 0)); float round = Math.Clamp(MathF.Atan2(Vector3.Dot(to, Vector3.Cross(Vector3.UnitY, ahead)), Vector3.Dot(to, ahead)), -1.35f, 1.35f); _turn = _posed ? float.Lerp(round, _turn, Exp(-dt * 9)) : round; look = Vector3.Normalize(ahead * Cos(_turn) + Vector3.Cross(Vector3.UnitY, ahead) * Sin(_turn) + new Vector3(0, to.Y, 0)); } else _turn = 0; var crown = Vector3.Normalize(Vector3.UnitY + look * (.10f - Vector3.Dot(look, Vector3.UnitY)) + Vector3.Cross(ahead, Vector3.UnitY) * (n.Mood == Wets.Washes ? .28f : n.Mood == Wets.Offers ? .12f : 0)); crown = Vector3.Normalize(crown - look * Vector3.Dot(crown, look));
        var throat = _line[0] - _y[0] * .02f; var skull = throat + Vector3.Normalize(Vector3.Lerp(ahead * .55f + Vector3.UnitY * .8f, Vector3.UnitY + ahead * .12f, up)) * .135f; _neck.Draw(canvas, [throat - _y[0] * .05f, throat, Vector3.Lerp(throat, skull, .5f) + ahead * (.012f * (1 - up)), skull], crown, look, [], .95f); var top = _neck.Top;
        if (far < 60 && Folk.Likeness.Here("nure"))
        {
            _she ??= new("nure"); float wide = fights ? 1 : 0, shut = Smooth(.4f, .9f, veil) * (n.Mood is Wets.Offers ? .55f : .92f); _she["eyeBlinkLeft"] = _she["eyeBlinkRight"] = shut; _she["eyeWideLeft"] = _she["eyeWideRight"] = .9f * wide; _she["jawOpen"] = Max(.32f * Smooth(0, .3f, tongue), n.Mood == Wets.Lunges ? .85f * Smooth(8, 24, n.Ticks) : .10f * wide); _she["browInnerUp"] = .6f * (1 - wide); _she["browDownLeft"] = _she["browDownRight"] = .8f * wide; _she.Gaze = default;
            if (_rest == null) { var bones = Folk.Likeness.Worlds([.. _she.Full.Bones]); _rest = bones[_she.Full.FindBone("neck")].Translation; } _she.Alone(canvas, Matrix4x4.CreateTranslation(-_rest.Value - new Vector3(0, .055f, .012f)) * top);
        }
        // Before the hair flies it is gathered on one side, high up. Then it goes round in front of her.
        _drag = default; if (n.Mood == Wets.Sweeps && n.Ticks is > 8 and < WetWoman.Round_ + 8) { float round = float.Lerp(-1.75f, 1.75f, Smooth(WetWoman.Swings - 5, WetWoman.Swings + 7, n.Ticks + t)), hard = n.Ticks < WetWoman.Swings - 5 ? 26 * Smooth(8, 26, n.Ticks) : 95; _drag = (ahead * Cos(round) + Vector3.Cross(ahead, Vector3.UnitY) * Sin(round)) * hard + Vector3.UnitY * (n.Ticks < WetWoman.Swings ? 11 : 9); }
        // Wet hair is heavy: when the head comes down and forward it comes down with it and trails behind, and does not stay standing over it.
        if (n.Mood == Wets.Lunges)
        {
            var (opens, flies) = Strikes(n, t); _drag = (Vector3.UnitY * 3 - ahead * 9) * opens - ahead * (14 * flies); float sinks = Math.Min(0, top.Translation.Y - _headAt);
            if (_hung && flies > 0 && sinks > -1) for (int i = 0; i < _node.Length; i++) { _node[i].Y += sinks; _nodeWas[i].Y += sinks; }
        }
        _headAt = top.Translation.Y;
        Licks(canvas, top, tongue, time, reads); Arms(canvas, w, n, dt, time, ahead, high, holds, up, reads, fights); Falls(canvas, top, veil, Max(dt, .001f), n.Mood == Wets.Washes ? _grip : null); _posed = true;
        if (holds > .02f && n.Mood == Wets.Offers) { var chest = Chest(); var y = Vector3.Normalize(Vector3.UnitY - ahead * .35f); var x = Vector3.Normalize(Vector3.Cross(y, -ahead)); var z = Vector3.Cross(x, y); var at = Vector3.Transform(new(0, -.055f, -.36f), chest) ; Lay(canvas, new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1), 0, "wet-child"); Reaches(canvas, new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1), n.Ticks + t - 60, 0, 1, false); }
        else if (n.Mood is Wets.Sits or Wets.Washes or Wets.Offers) { var chest = Chest(); var at = Vector3.Transform(n.Mood == Wets.Sits ? new(.02f, -.16f, -.19f) : new(-.16f, -.34f, -.12f), chest); var y = Vector3.Normalize(_z[1] + Vector3.UnitY * .8f); var x = Vector3.Normalize(_x[1] + Vector3.UnitY * .35f); x = Vector3.Normalize(x - y * Vector3.Dot(x, y)); var z = Vector3.Cross(x, y); Lay(canvas, new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1), 0, "wet-child"); }
    }
    private Vector3 _was, _grip; private float _arch, _nod, _turn; private Vector3? _rest;
    /// <summary>The space of her breast: X to her right, Y up, and -Z ahead of her.</summary>
    private Matrix4x4 Chest() { var y = _y[1]; var z = -_z[1]; var x = Vector3.Cross(y, z); var p = _line[1]; return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, p.X, p.Y, p.Z, 1); }

    private void Arms(Canvas canvas, ProjectGame w, WetWoman n, float dt, float time, Vector3 ahead, float high, float holds, float up, bool reads, bool fights)
    {
        var chest = Chest(); Matrix4x4.Invert(chest, out var back); var side = Vector3.Cross(ahead, Vector3.UnitY); var feet = n.Line[0]; float quick = fights ? 14 : 6; var limp = n.Mood == Wets.Lies; var (hood, _) = Strikes(n, canvas.Blend);
        if (fights && n.Mood != Wets.Lunges) { float over = Vector3.Dot((n.Lies_ ?? w.Hunter.Feet) - feet, side); if (Abs(over) > .4f) _reaches = over > 0; }
        for (int i = 0; i < 2; i++)
        {
            // Both arms are thought of as the right one, and the left one is drawn in a mirror.
            float s = i == 0 ? 1 : -1, own = i * 1.9f; Vector3 Side(Vector3 local) => new(local.X * s, local.Y, local.Z); Vector3 In(Vector3 world) => Side(Vector3.Transform(world, back)); Vector3 To(Vector3 way) => Side(Vector3.TransformNormal(way, back)); (Vector3 Wrist, Vector3 Fingers, Vector3 Back, float Curl) want;
            if (reads || limp || n.Mood == Wets.Coils && n.Lies_ is not null)
            {
                // Her hands walk ahead of her, one after the other, and stay where they are until they are far behind.
                Vector3 goal; if (n.Mood == Wets.Coils && n.Lies_ is { } stone) { var to = Vector3.Normalize((stone - feet) with { Y = 0 } + new Vector3(0, 0, .001f)); goal = Ground.On(stone - to * .06f + Vector3.Cross(to, Vector3.UnitY) * (s * .13f), .09f); } else goal = Ground.On(feet + ahead * (limp ? .30f : .42f) + side * (s * (limp ? .30f : .20f)), .035f);
                if (!_posed) _plants[i] = _plantWas[i] = goal; if (_steps[i] >= 1 && Vector3.Distance(goal, _plants[i]) > .27f && _steps[1 - i] > .55f) { (_plantWas[i], _plants[i], _steps[i]) = (_plants[i], goal + ahead * (reads ? .16f : 0), 0); } _steps[i] = Min(1, _steps[i] + dt * 3.6f); float f = Easing.Smooth(_steps[i]); var hand = Vector3.Lerp(_plantWas[i], _plants[i], f) + new Vector3(0, .10f * Sin(PI * f), 0);
                want = (In(hand - ahead * .05f + new Vector3(0, .028f, 0)), To(ahead + side * (s * .25f) - new Vector3(0, .22f - .4f * Sin(PI * f), 0)), To(Vector3.UnitY + ahead * .2f), .15f + .5f * Sin(PI * f)); quick = 40;
            }
            else if (fights)
            {
                // Her arms want nothing but the child. One reaches for him wherever he lies and opens and shuts its hand; the other holds the place where he was. When she comes, both go out as if to take him from one.
                float darts = n.Mood == Wets.Lunges ? Smooth(WetWoman.Rears - 4, WetWoman.Rears + 7, n.Ticks) : 0, grabs = .5f + .5f * Sin(time * 3.1f + own); var empty = (Wrist: new Vector3(.02f, -.17f, -.20f), Fingers: new Vector3(-.95f, .12f, -.25f), Back: new Vector3(0, -.45f, -.9f), Curl: .55f);
                var goal = n.Lies_ is { } lies ? lies + new Vector3(0, .1f, 0) : Vector3.Lerp(w.Hunter.FeetBefore, w.Hunter.Feet, canvas.Blend) + new Vector3(0, .9f, 0); var way = In(goal) - new Vector3(.15f, .01f, .01f); var on = Vector3.Normalize(way); bool mine = i == 0 == _reaches; if (on.Z > -.15f) on = Vector3.Normalize(on with { Z = -.15f }); if (on.X < -.35f) on = Vector3.Normalize(on with { X = -.35f });
                var reach = (Wrist: new Vector3(.15f, .01f, .01f) + on * (.56f + .05f * Sin(time * 1.3f)), Fingers: on + new Vector3(0, .25f * grabs, 0), Back: Vector3.Normalize(new Vector3(.1f, 1, .2f) - on * on.Y), Curl: .15f + .75f * grabs * grabs); var open = (Wrist: new Vector3(.15f, -.05f, -.60f), Fingers: new Vector3(-.10f, .10f, -1), Back: new Vector3(.75f, .6f, 0), Curl: .12f);
                want = mine ? reach : empty; want = (Vector3.Lerp(want.Wrist, open.Wrist, darts), Vector3.Lerp(want.Fingers, open.Fingers, darts), Vector3.Lerp(want.Back, open.Back, darts), float.Lerp(want.Curl, open.Curl, darts)); quick = darts > 0 ? 22 : 5;
                if (hood > .01f) { want = (Vector3.Lerp(want.Wrist, new(.60f, .06f + .015f * Sin(time * 41 + own), -.10f), hood), Vector3.Lerp(want.Fingers, new(.85f, .35f, -.35f), hood), Vector3.Lerp(want.Back, new(-.2f, .35f, .9f), hood), float.Lerp(want.Curl, .30f, hood)); quick = 16; }
            }
            else if (n.Mood == Wets.Offers) want = (Vector3.Lerp(new(.13f, -.20f, -.22f), new(.115f, -.140f, -.315f), holds), new(-.28f, .10f, -.95f), new(.20f, -.95f, .15f), .3f);
            else if (n.Mood == Wets.Sits) want = i == 0 ? (new(.20f, -.20f, -.17f), new(-.9f, .05f, -.4f), new(-.1f, -.6f, -.75f), .4f) : (new(.17f, -.13f, -.22f), new(-.85f, .30f, -.35f), new(0, -.5f, -.85f), .4f);
            else { float wrings = Sin(time * 1.3f), slides = .05f * wrings; want = i == 0 ? (new(.225f, -.17f + slides, -.25f), new(-.35f, .15f, -.90f), new(.90f, .1f, -.3f), .9f) : (new(-.10f, -.30f - slides, -.27f), new(-.80f, .15f, -.50f), new(.5f, .2f, -.85f), .9f); }
            if (!_posed) _hands[i] = want; else { float k = 1 - Exp(-dt * quick); var a = _hands[i]; _hands[i] = (Vector3.Lerp(a.Wrist, want.Wrist, k), Vector3.Lerp(a.Fingers, want.Fingers, k), Vector3.Lerp(a.Back, want.Back, k), float.Lerp(a.Curl, want.Curl, k)); }
            var p = _hands[i]; const float size = .92f; var curl = new float[Open.Length]; for (int k = 0; k < curl.Length; k++) curl[k] = float.Lerp(Open[k], Claw[k], p.Curl); var bones = _arms[i] ??= [.. SilkPicture.Lady.Bones]; var shoulder = new Vector3(.150f, .010f, .010f);
            Drowned.Bend(bones, p.Wrist, Limbs.Facing(p.Fingers, p.Back), shoulder, curl, size, reads ? 1.3f : .15f); var at = Matrix4x4.CreateScale(s, 1, 1) * chest; var skin = _poses[i] ??= SilkPicture.Lady.CreatePose(SkinningMode.Gpu); skin.SetLocal(bones); skin.AddTo(canvas.Scene, at, Vector4.One); if (i == 0) _grip = Vector3.Transform(p.Wrist + Vector3.Normalize(p.Fingers) * .09f, at);
            var from = bones[0].Translation; var elbow = from + Vector3.Transform(-Vector3.UnitZ, bones[0].Rotation) * Drowned.Upper * size; var wrist = Vector3.Transform(p.Wrist, at); var bent = Vector3.Transform(elbow, at); var start = Vector3.Transform(from, at);
            Clothes(canvas, i, start, bent, wrist);
        }
        if (_drips.Count > 0 && Vector3.Distance(canvas.Eye, _line[0]) < 14) canvas.Scene.Batches.Add(new(Bead, [.. _drips]) { Id = "wet-drips", Passes = RenderPass.Color });
    }

    public static IEnumerable<Action> Parts() => [() => _ = Snake.Value, () => _ = SnakePlain.Value, () => _ = Curtain.Value, () => _ = Tongue.Value, () => _ = Sleeve.Value, () => _ = Child.Value, () => _ = Palm.Value, () => _ = Fingers.Value, () => _ = Old.Value, () => _ = SilkPicture.Lady.Parts.Count, .. Houses.Select(h => (Action)(() => { while (h.Ahead()) { } })), .. WetPool.Parts(), .. _neck.Parts(), .. Folk.Likeness.Ahead("nure", Folk.Likeness.Kind.Within, false)];
    private static IEnumerable<House> Houses => [Guards, Cuff];
}

/// <summary>The rain pool: still water, rushes round it, flat stones that take no print, and the ditch that is left of her.</summary>
internal static class WetPool
{
    private static float Dice(int i, uint b) => Maker.Dice(i, b);
    private static readonly WaterLook Dark = WaterLook.River with { Absorption = new(1.1f, .9f, 1.3f), Scatter = new(.012f, .013f, .007f), Turbidity = 2.2f, Foam = 0, Painted = true };
    private static readonly Lazy<Water> Still = new(() => new(WetWoman.Level, new WaterWaves(new(.6f, .4f), 2.5f, .003f), new WaterBed(new(WetWoman.Pool.X - 27, WetWoman.Pool.Z - 27), 54, static (x, z) => Abs(x - WetWoman.Pool.X) > 24 || Abs(z - WetWoman.Pool.Z) > 17 ? WetWoman.Level + 3 : Woods.Heights.At(x, z), 137)) { Ripples = new(192, .1875f) });
    private static WaterGeometry? _drawn; private static long _tick = -1; private static uint _dice = 77;
    private static LiveReflection Mirror => field ??= new Func<LiveReflection>(() => { var one = LiveReflection.Floor(WetWoman.Pool, new(26, .15f, 19), .5f, 1024); one.Layers = Shades.Mirrored; one.LodError = 6; (one.Smallest, one.Every) = (8, 2); return one; })();
    private static float Any() { _dice = _dice * 1664525 + 1013904223; return (_dice >> 8) / 16777216f; }
    /// <summary>Water comes last in a picture.</summary>
    public static void Pour(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, WetWoman.Pool); if (far > 170 || !canvas.Sees(WetWoman.Pool, 24, 170)) return; long tick = w.Tick; var water = Still.Value; _drawn ??= new(water) { Sea = Dark, Rivers = Dark, Distance = 180, Spray = false }; var n = WetWoman.Of(w);
        water.Ripples!.Focus = new(WetWoman.Bath.X, WetWoman.Bath.Z + 6); if (_tick < 0 || tick < _tick || tick > _tick + 8) _tick = tick - 1; if (far > 60) _tick = tick; /* From there nobody sees a ring of two centimetres. */ float falls = WetWoman.Rain(w, WetWoman.Pool).Falls;
        for (; _tick < tick; _tick++)
        {
            // Drops, whoever wades, and she herself.
            for (int i = 0; i < 5; i++) if (Any() < falls) water.Ripples.Splash(new(WetWoman.Bath.X + (Any() - .5f) * 32, WetWoman.Bath.Z + 6 + (Any() - .5f) * 26), .10f + .08f * Any(), .010f + .014f * Any());
            var h = w.Hunter; if (h != null && WetWoman.Depth(h.Feet) > .03f && Vector3.Distance(h.Feet, h.FeetBefore) > .02f && _tick % 6 == 0) water.Ripples.Splash(new(h.Feet.X, h.Feet.Z), .28f, .030f);
            if (n.Here && _tick % 5 == 0) for (int k = 0; k < WetWoman.Points; k += 6) if (Vector3.Distance(n.Line[k], n.LineBefore[k]) > .006f && WetWoman.Depth(n.Line[k]) > .03f) water.Ripples.Splash(new(n.Line[k].X, n.Line[k].Z), .24f, .020f); water.Step();
        }
        if (far < 34 && canvas.Scene.LiveReflections.Count == 0) canvas.Scene.LiveReflections.Add(Mirror); Waters.Boats(canvas.Scene, _drawn, canvas.Blend, null);
    }

    private static readonly House Stones = new("wet-slabs", (m, _, _) => { for (int i = 0; i < WetWoman.Slabs.Length; i++) { var s = WetWoman.Slabs[i]; var p = Ground.On(new(s.X, 0, s.Z)) - Corner; m.Slab(Looks.Field, p + new Vector3(0, s.High - .20f, 0), new(s.R * .98f, .20f + .5f * s.High * .2f, s.R * .86f), s.X, new Vector3(1.75f, 1.75f, 1.62f) * (1 - .15f * Dice(i, 6101)), 4); } }, 26) { Plain = 60 };
    private static Vector3 Corner => WetWoman.Middle;
    private static readonly House Basin = new("wet-basin", (m, fine, _) =>
    {
        m.Turned(Looks.Damp, default, [new(.002f, .0f), new(.150f, 0), new(.185f, .105f), new(.170f, .107f), new(.140f, .018f), new(.002f, .016f)], new(.9f, .82f, .7f), 32); m.Lash(Looks.Rope, new(0, .055f, 0), Vector3.UnitY, .169f, .005f, 3, false);
        // A comb of boxwood lies over its edge.
        var at = new Vector3(.17f, .112f, .06f); fine.Box(Looks.Cedar, new Vector3(.105f, .008f, .022f), at, new(1.5f, 1.25f, .8f)); for (int i = 0; i < 22; i++) if (i is not (7 or 8 or 15)) fine.Box(Looks.Cedar, new Vector3(.0022f, .005f, .038f), at + new Vector3(-.047f + i * .0045f, 0, .028f), new(1.5f, 1.25f, .8f), .0005f);
    }, .3f) { Plain = 14, Casts = 0b0001 };

    private static readonly Lazy<Mesh[]> Clump = new(() => Rushes(34, false)), Few = new(() => Rushes(16, true));
    private static Mesh[] Rushes(int many, bool coarse)
    {
        var m = new Maker { Coarse = coarse }; for (int i = 0; i < many; i++) { float a = Tau * Dice(i, 6110), r = .26f * Sqrt(Dice(i, 6111)), high = .55f + .55f * Dice(i, 6112); var foot = new Vector3(Cos(a) * r, -.05f, Sin(a) * r); var lean = new Vector3(Cos(a), 0, Sin(a)) * (.06f + .22f * Dice(i, 6113)) + new Vector3(.05f, 0, .03f); bool dry = Dice(i, 6114) < .22f; var tint = dry ? new Vector3(1.05f, .82f, .46f) : new Vector3(.34f, .52f, .17f) * (.75f + .5f * Dice(i, 6115)); m.Stalk(Green, foot, foot + lean + new Vector3(0, high, 0), coarse ? .010f : .0042f, tint, new Vector3(lean.X, 0, lean.Z) * -.30f); if (!coarse && i % 6 == 0) m.Tube(Looks.Straw, [foot + lean * .92f + new Vector3(0, high * .93f, 0), foot + lean * .98f + new Vector3(0, high * .99f, 0)], t => .009f - .003f * t, new(.55f, .36f, .20f), 6, null, i, true); } return m.Done(casts: false);
    }
    private static readonly Look Green = new("straw", new Wear(.2f, 0) { Uneven = .5f, Both = true, Tint = new(.70f, .72f, .60f, 1), Thin = new(.05f, .07f, .02f) });
    private static readonly Lazy<Vector3[]> Shore = new(() =>
    {
        // They stand where the water ends, and leave her the place before the road.
        var all = new List<Vector3>(); for (int i = 0; i < 2600 && all.Count < 150; i++) { var p = new Vector3(WetWoman.Pool.X + (Dice(i, 6120) - .5f) * 46, 0, WetWoman.Pool.Z + (Dice(i, 6121) - .5f) * 32); float off = WetWoman.Level - Ground.Height(p.X, p.Z); if (off is < -.07f or > .24f || Vector3.Distance(p with { Y = 0 }, WetWoman.Bath with { Y = 0 }) < 2.6f || Dice(i, 6122) > .25f + .9f * Maker.Wave(p.X * .3f, p.Z * .3f, 6123) + .4f) continue; all.Add(Ground.On(p)); } return [.. all];
    });
    private static readonly List<Instance> _here = [], _there = [];
    private static void Stand(Canvas canvas, Vector3 p, float size, int own)
    {
        float d = Vector3.Distance(p, canvas.Eye); if (d > 95) return; float sway = .035f * Sin(canvas.Time * 1.4f + p.X * .7f + p.Z * .5f); var at = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(own * 2.4f) * Matrix4x4.CreateRotationZ(sway) * Matrix4x4.CreateTranslation(p); (d < 16 ? _here : _there).Add(new(at, Vector4.One));
    }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var n = WetWoman.Of(w); Stones.Draw(canvas, Matrix4x4.CreateTranslation(Corner)); var bath = WetWoman.Bath; if (n.Mood is not Wets.Away) Basin.Draw(canvas, Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(Ground.On(bath + new Vector3(1.05f, 0, -.75f), -.01f))); _here.Clear(); _there.Clear(); if (canvas.Sees(WetWoman.Pool, 25, 120)) for (int i = 0; i < Shore.Value.Length; i++) Stand(canvas, Shore.Value[i], .75f + .5f * Dice(i, 6124), i);
        // What is left of her: reeds, in the bends in which she lay.
        float grown = Clay.Smooth(0, 1, n.Ditch); if (grown > 0) { var line = n.Left(w); for (int i = 0; i < line.Length; i++) for (int k = 0; k < 2; k++) { var p = line[i] + new Vector3((Dice(i * 2 + k, 6130) - .5f) * .34f, 0, (Dice(i * 2 + k, 6131) - .5f) * .34f); Stand(canvas, Ground.On(p, -.55f * (1 - grown)), (.55f + .45f * Dice(i * 2 + k, 6132)) * (1 - .5f * i / line.Length), i * 2 + k); } }
        if (_here.Count > 0) foreach (var mesh in Clump.Value) canvas.Scene.Batches.Add(new(mesh, [.. _here]) { Id = "wet-rushes", Passes = RenderPass.Color }); if (_there.Count > 0) foreach (var mesh in Few.Value) canvas.Scene.Batches.Add(new(mesh, [.. _there]) { Id = "wet-rushes-far", Passes = RenderPass.Color });
    }
    public static IEnumerable<Action> Parts() => [() => { while (Stones.Ahead()) { } }, () => { while (Basin.Ahead()) { } }, () => _ = Clump.Value, () => _ = Few.Value, () => _ = Shore.Value];
}
