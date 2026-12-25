using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The brig Arkham: a wooden whaler of 1890 with two masts, a funnel, and everything twenty men need for a year on her deck. She lies along X with her
/// bow to the left. The point given is the middle of her waterline.
/// </summary>
internal sealed class Arkham(Vector3 at) : Place
{
    public const float Deck = 3.2f, Half = 21, Beam = 4.4f;
    /// <summary>Half her width at a place along her, from -1 at the bow to 1 at the stern.</summary>
    public static float Wide(float t) => Beam * (t < 0 ? MathF.Pow(MathF.Max(0, 1 - MathF.Pow(-t, 3.4f)), .72f) : MathF.Pow(MathF.Max(0, 1 - .82f * MathF.Pow(t, 5)), .6f));
    /// <summary>Height of her rail.</summary>
    public static float Rail(float t) => Deck + 1.05f + 1.0f * MathF.Pow(MathF.Abs(t), 3);
    private static readonly float[] Masts = [-9, 7];
    /// <summary>The gap in the rail over the boat.</summary>
    private const float GateFrom = -6.95f, GateTo = -5.05f;
    private static bool Gap(float x) => x is > -7.8f and < -4.2f;
    /// <summary>Where the lantern hangs over the gap.</summary>
    public Vector3 Lamp => at + new Vector3(GateFrom - .06f, Deck + 2.02f, -Wide(GateFrom / Half) - .30f);

    /// <summary>What stands on deck: middle, size, what it is, and how it is turned.</summary>
    private static readonly (Vector3 At, Vector3 Size, char Kind, float Turn)[] Cargo =
    [
        (new(13.4f, 1.25f, 0), new(6.4f, 2.5f, 5.0f), 'h', 0), (new(-3.2f, .55f, 1.6f), new(3.2f, 1.1f, 2.4f), 'c', .03f), (new(-3.0f, 1.5f, 1.7f), new(1.5f, .8f, 1.1f), 'c', -.2f), (new(1.2f, .7f, 2.2f), new(3.6f, 1.4f, 2.6f), 't', 0),
        (new(1.4f, .45f, -2.4f), new(1.6f, .9f, 1.2f), 'c', .12f), (new(3.6f, .5f, -2.7f), new(1.2f, 1.0f, .9f), 'c', -.1f), (new(-13.2f, .4f, 0), new(1.6f, .8f, 1.3f), 'w', 0), (new(-6.2f, .28f, 2.6f), new(1.8f, .55f, 1.7f), 'w', 0),
    ];

    // ---- Under steam. From the top of the barrier she is a toy, and she leaves before the ice shuts.

    /// <summary>Where she is, the way she has turned from where she lay, and how fast she goes.</summary>
    public Vector3 Now { get; private set; }
    private float _turn, _pace; private Vector3 _was; private float _wasTurn; private bool _sails; private int _puffs; private ParticleEmitter? _smoke, _steam;
    private static Vector3 Funnel(Vector3 now, float turn) { var (s, c) = Exact.SinCos(turn); return now + new Vector3(12.85f * c, Deck + 8, -12.85f * s); }
    /// <summary>She has come in to the edge of the ice and waits.</summary>
    public void Wait(Vector3 where) => Now = _was = where;
    /// <summary>She turns her bow to the open sea and goes.</summary>
    public void Sail() => _sails = true;
    /// <summary>One blast of her horn. Whoever is far away sees the steam before the sound arrives.</summary>
    public void Blow() => _puffs++;
    public override void Tick(World world)
    {
        (_was, _wasTurn) = (Now, _turn); if (!_sails) return; _pace = MathF.Min(3.4f, _pace + .10f * World.Dt); _turn = MathF.Min(1.75f, _turn + _pace * .0135f * World.Dt); var (s, c) = Exact.SinCos(_turn); Now += Exact.Scale(new Vector3(-c, 0, s), _pace * World.Dt);
    }
    private static readonly ParticleEffect Coal = new() { Capacity = 220, Rate = 5.5f, Lifetime = new(18, 30), Shape = ParticleShape.Sphere, ShapeSize = new(.5f), Direction = Vector3.UnitY, Spread = .22f, Speed = new(1.6f, 2.6f), Gravity = new(0, -.02f, 0), Drag = .12f, Size = new(1.7f, 2.6f), SizeCurve = new(.5f, 1.6f, 3.4f, 6.0f), Opacity = new(.75f, .42f, .20f, 0), StartColor = new(.10f, .095f, .09f), EndColor = new(.36f, .36f, .37f), Look = ParticleLook.Puff };
    private static readonly ParticleEffect Steam = new() { Capacity = 120, Rate = 34, Duration = 1.9f, Lifetime = new(3, 6.5f), Shape = ParticleShape.Sphere, ShapeSize = new(.35f), Direction = Vector3.UnitY, Spread = .3f, Speed = new(11, 19), Drag = .8f, Size = new(3.4f, 6), SizeCurve = new(.4f, 1.4f, 2.3f, 3.2f), Opacity = new(1, .85f, .5f, 0), StartColor = new(.95f, .95f, .95f), EndColor = new(.9f, .92f, .95f), Look = ParticleLook.Puff };

    public override void Lay(World world, Level level)
    {
        (Now, _was, _turn, _wasTurn, _pace, _sails, _puffs) = (at, at, 0, 0, 0, false, 0); (_smoke, _steam, _drawn) = (null, null, 0);
        level.Box(at + new Vector3(-17, -2, -Beam), at + new Vector3(18, Deck, Beam), Stuff.Wood);
        // The rail in short pieces that follow her side. The last ones close bow and stern.
        for (int i = -9; i < 9; i++)
        {
            float a = i * 2 / Half, b = (i + 1) * 2 / Half, x = i * 2 + 1; if (MathF.Abs(x) > 17) { level.Box(at + new Vector3(x - .2f, Deck, -Beam), at + new Vector3(x + .2f, Deck + 2.4f, Beam), Stuff.Wood); continue; }
            foreach (int s in (ReadOnlySpan<int>)[-1, 1]) { if (s < 0 && Gap(x)) continue; Vector3 p = new(i * 2, Deck + .55f, s * Wide(a)), q = new(i * 2 + 2, Deck + .55f, s * Wide(b)), d = q - p; float length = MathF.Sqrt(d.X * d.X + d.Z * d.Z); level.Solid([RigidShape.Box(new(length / 2 + .03f, .55f, .09f))], at + (p + q) / 2, Exact.Turn(Vector3.UnitY, MathF.Asin(-d.Z / length)), Stuff.Wood); }
        }
        foreach (var (a, b) in (ReadOnlySpan<(float, float)>)[(-8, GateFrom), (GateTo, -4)]) { float z = -Wide((a + b) / 2 / Half); level.Box(at + new Vector3(a, Deck, z - .09f), at + new Vector3(b, Deck + 1.1f, z + .09f), Stuff.Wood); }
        foreach (float x in Masts) level.Box(at + new Vector3(x - .26f, Deck, -.26f), at + new Vector3(x + .26f, 28, .26f), Stuff.Wood); level.Box(at + new Vector3(-6.4f, Deck - .3f, -Beam - .7f), at + new Vector3(-5.6f, Deck - .1f, -Beam), Stuff.Wood);
        foreach (var (middle, size, kind, turn) in Cargo) level.Solid([RigidShape.Box(size / 2)], at + middle + new Vector3(0, Deck, 0), Exact.Turn(Vector3.UnitY, turn), kind == 'c' ? Stuff.Wood : Stuff.Wood);
    }

    private int _drawn; private readonly List<Mesh> _parts = [];
    public override IEnumerable<float> Load(World world)
    {
        _parts.Clear(); Shape hull = new(), wood = new(), spar = new(), canvas = new(), tar = new(), iron = new(), funnel = new(), paint = new(), sheet = new(), rope = new();
        // ---- The hull: planks from keel to rail, a rubbing strake against ice, and a painted line
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            Vector3 Side(float u, float v) { float t = s > 0 ? u * 2 - 1 : 1 - u * 2, y = -2.2f + v * (Rail(t) + 2.2f), low = Math.Clamp((y + 2.4f) / 4.4f, 0, 1), rake = t < 0 ? -(y + 1) * .32f * MathF.Pow(-t, 8) : (y + 1) * .16f * MathF.Pow(t, 8); float w = Wide(t) * (.55f + .45f * MathF.Pow(low, .55f)) + (y > Deck ? -.06f * (y - Deck) : 0); return new(t * Half + rake, y, s * w); }
            // On the side of the land the rail has a gate. The hull goes on below it.
            (float From, float To, bool Low)[] runs = s > 0 ? [(0, 1, false)] : [(0, (1 - GateTo / Half) / 2, false), ((1 - GateTo / Half) / 2, (1 - GateFrom / Half) / 2, true), ((1 - GateFrom / Half) / 2, 1, false)]; foreach (var (from, to, low) in runs) { float U(float u) => from + (to - from) * u; float V(float u, float v) => low ? v * (Deck - .02f + 2.2f) / (Rail(1 - 2 * U(u)) + 2.2f) : v; hull.Sheet((u, v) => Side(U(u), V(u, v)), Math.Max(4, (int)(64 * (to - from))), 22, (u, v) => { var p = Side(U(u), V(u, v)); return new(p.Y, p.X); }, (u, v) => new(1, 1, 1, v < .1f ? .6f : 1)); }
            foreach (var (from, to, low) in runs) { if (low) continue; float U(float u) => 1 - (to + (from - to) * u); int across = Math.Max(6, (int)(48 * (to - from))); wood.Sheet((u, v) => { var p = Side(1 - U(u), .70f + .30f * v); return p with { Y = MathF.Max(Deck - .1f, p.Y), Z = p.Z - s * .16f }; }, across, 3, (u, v) => { var p = Side(1 - U(u), v); return new(v * 1.1f, p.X); });
            float W(float u) => from + (to - from) * u; wood.Sheet((u, v) => { var p = Side(W(u), 1); return p + new Vector3(0, .05f + (v < .5f ? 0 : .02f), s * (.10f - .32f * v)); }, across, 1, (u, v) => new(v * .3f, W(u) * 42)); wood.Sheet((u, v) => { var p = Side(W(u), 1); return p + new Vector3(0, -.09f + .14f * v, s * .10f); }, across, 1, (u, v) => new(v * .14f, W(u) * 42)); }
            foreach (float y in (ReadOnlySpan<float>)[.62f, .80f]) wood.Sheet((u, v) => { float a = v * MathF.PI; var p = Side(u, y); return p + new Vector3(0, -.09f * MathF.Cos(a), s * (.08f * MathF.Sin(a) - .01f)); }, 56, 4, (u, v) => new(v * .3f, u * 42));
            // Timber heads that hold the rail.
            for (int i = -8; i <= 8; i++) { float t = i * 2 / Half; if (s < 0 && Gap(i * 2 + .01f)) continue; wood.Box(new(i * 2, Deck + .5f, s * (Wide(t) - .22f)), new(.14f, 1.1f, .12f), seed: (uint)(i + 40)); }
        }
        yield return .1f;
        // ---- Deck, bowsprit, wheel, house
        wood.Tone = new(1.05f, 1.05f, 1.05f, 1); for (int i = -16; i <= 16; i++) { float z = i * .27f; int parts = 14; for (int k = 0; k < parts; k++) { float a = -17.8f + k * 2.6f, b = a + 2.59f, w = MathF.Min(Wide(a / Half), Wide(b / Half)) - .1f; if (MathF.Abs(z) > w) continue; wood.Box(new((a + b) / 2, Deck - .03f, z), new(b - a, .06f, .262f), seed: (uint)(i * 31 + k + 900)); } } wood.Tone = Vector4.One;
        spar.Tube([new(-18.5f, 4.2f, 0), new(-24, 5.6f, 0), new(-29, 7.1f, 0)], t => .23f - .12f * t, 10); iron.Tube(new(-20.4f, 1.4f, 1.5f), new(-19.6f, 3.4f, 2.3f), .07f); iron.Box(new(-20.6f, 1.2f, 1.45f), new(.12f, .2f, 1.3f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, .5f));
        spar.Tube(new(17.6f, Deck, 0), new(17.6f, Deck + 1.0f, 0), .09f); for (int k = 0; k < 8; k++) { var (s, c) = MathF.SinCos(k * MathF.PI / 4); spar.Tube(new(17.45f, Deck + 1.05f, 0), new(17.45f, Deck + 1.05f + c * .72f, s * .72f), .022f, 5); } spar.Tube([.. Enumerable.Range(0, 25).Select(k => { var (s, c) = MathF.SinCos(k * MathF.Tau / 24); return new Vector3(17.45f, Deck + 1.05f + c * .56f, s * .56f); })], _ => .035f, 6, false);
        foreach (var (middle, size, kind, turn) in Cargo)
        {
            var p = middle + new Vector3(0, Deck, 0); var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn); Vector3 On(float x, float y, float z) => p + Vector3.Transform(new Vector3(x, y, z) * size / 2, q);
            if (kind == 'h')
            {
                paint.Tone = new(1, .97f, .9f, 1); int n = (int)(size.X / .22f); foreach (int s in (ReadOnlySpan<int>)[-1, 1]) for (int k = 0; k < n; k++) paint.Box(p + new Vector3(-size.X / 2 + (k + .5f) * size.X / n, 0, s * (size.Z / 2 - .03f)), new(size.X / n - .008f, size.Y, .06f), seed: (uint)k); foreach (int s in (ReadOnlySpan<int>)[-1, 1]) for (int k = 0; k < 22; k++) paint.Box(p + new Vector3(s * (size.X / 2 - .03f), 0, -size.Z / 2 + (k + .5f) * size.Z / 22), new(.06f, size.Y, size.Z / 22 - .008f), seed: (uint)k + 70); paint.Tone = Vector4.One;
                canvas.Sheet((u, v) => p + new Vector3((u - .5f) * (size.X + .5f), size.Y / 2 + .03f + .16f * (1 - 4 * (v - .5f) * (v - .5f)), (.5f - v) * (size.Z + .5f)), 6, 8); for (int k = 0; k < 4; k++) iron.Tube([.. Enumerable.Range(0, 13).Select(j => { var (s, c) = MathF.SinCos(j * MathF.Tau / 12); return p + new Vector3(-2.3f + k * 1.5f + .17f * c, .35f + .17f * s, -size.Z / 2 - .02f); })], _ => .03f, 6, false);
                wood.Box(p + new Vector3(-size.X / 2 - .02f, -.25f, .9f), new(.08f, 1.9f, .8f)); continue;
            }
            if (kind == 't') { sheet.Lump(p - new Vector3(0, .1f, 0), size / 2 * new Vector3(1.02f, 1.1f, 1.02f), 5, .10f, 28, 14, .75f); foreach (float x in (ReadOnlySpan<float>)[-.6f, 0, .6f]) rope.Tube([On(x, -1, -1.06f), On(x, .75f, -1.07f), On(x, 1.13f, -.7f), On(x, 1.16f, .7f), On(x, .75f, 1.07f), On(x, -1, 1.06f)], _ => .018f, 5, false); continue; }
            Crate(wood, iron, p, size, q, (uint)(middle.X * 7 + 90), kind == 'c');
        }
        yield return .2f;
        // ---- Funnel and ventilators
        funnel.Tube([new(12.6f, Deck + 2.4f, 0), new(12.7f, Deck + 5, 0), new(12.85f, Deck + 7.6f, 0)], _ => .62f, 20); iron.Tube([new(12.85f, Deck + 7.4f, 0), new(12.86f, Deck + 7.7f, 0)], _ => .68f, 20, false); paint.Tube([new(12.76f, Deck + 6.0f, 0), new(12.79f, Deck + 6.6f, 0)], _ => .635f, 20, false); foreach (int s in (ReadOnlySpan<int>)[-1, 1]) paint.Tube([new(9.4f, Deck, s * 1.9f), new(9.4f, Deck + 1.7f, s * 1.9f), new(9.3f, Deck + 2.0f, s * 1.9f), new(9.0f, Deck + 2.15f, s * 1.9f)], t => t < .6f ? .16f : .16f + .3f * (t - .6f), 12);
        // ---- Masts, yards with furled sails, shrouds with ratlines, stays
        for (int m = 0; m < 2; m++)
        {
            float x = Masts[m], top = m == 0 ? 27.5f : 29; spar.Tube([new(x, Deck - 1, 0), new(x + .1f, 14.5f, 0), new(x + .25f, top, 0)], t => .27f - .16f * t, 12); wood.Box(new(x + .1f, 13.6f, 0), new(1.5f, .1f, 2.2f)); wood.Box(new(x + .18f, 20.9f, 0), new(.9f, .08f, 1.4f));
            foreach (var (y, half) in (ReadOnlySpan<(float, float)>)[(10.4f, 7.6f), (15.4f, 6.4f), (19.8f, 5.2f), (23.6f, 3.9f)])
            {
                float turn = .10f * (m == 0 ? 1 : -1) + .02f * y % .05f; var side = new Vector3(MathF.Sin(turn), 0, MathF.Cos(turn)); var hub = new Vector3(x - .38f, y, 0); spar.Tube([hub - side * half, hub - side * half * .4f, hub + side * half * .4f, hub + side * half], t => .055f + .10f * (1 - MathF.Abs(t * 2 - 1)), 8);
                var furl = new Vector3[29]; for (int k = 0; k < 29; k++) { float t = k / 14f - 1; furl[k] = hub + side * (half * .93f * t) + new Vector3(-.05f, .15f - .07f * MathF.Abs(MathF.Sin(k * 1.57f)), 0); } canvas.Tube(furl, t => .06f + .15f * MathF.Pow(1 - MathF.Abs(t * 2 - 1), .5f) * (.8f + .35f * SeededNoise.Value(t * 23, (uint)(y * 3))), 9);
                for (int k = 2; k < 28; k += 3) rope.Tube([.. Enumerable.Range(0, 9).Select(j => { var (s, c) = MathF.SinCos(j * MathF.Tau / 8); return furl[k] + new Vector3(c * .24f, s * .24f - .02f, 0); })], _ => .012f, 4, false);
                foreach (int s in (ReadOnlySpan<int>)[-1, 1]) { tar.Rope(hub + side * (half * .97f * s), new(x + .2f, y + 3.2f, 0), .012f, 0, 1, 4); tar.Rope(hub + side * (half * .95f * s), new(x + 6.5f, Deck + 1.2f, s * 3.9f), .010f, .5f, 6, 4); tar.Rope(hub + side * (half * .95f * s) - new Vector3(0, .1f, 0), hub + side * (half * .1f * s) - new Vector3(0, .1f, 0), .010f, .55f, 6, 4); }
            }
            foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            {
                var foot = new Vector3[6]; for (int k = 0; k < 6; k++) { foot[k] = new(x + .1f + k * .62f, Rail((x + k * .62f) / Half) - .1f, s * (Wide((x + k * .62f) / Half) + .06f)); tar.Rope(foot[k], new(x + .1f, 13.5f, s * .12f), .019f, 0, 1, 5); wood.Tone = new(.35f, .33f, .3f, 1); wood.Lump(foot[k] + new Vector3(0, .1f, 0), new(.08f, .1f, .05f), 1, 0, 8, 6); wood.Tone = Vector4.One; }
                for (float h = .06f; h < .93f; h += .043f) { Vector3 a = Vector3.Lerp(foot[0], new(x + .1f, 13.5f, s * .12f), h), b = Vector3.Lerp(foot[5], new(x + .1f, 13.5f, s * .12f), h); tar.Rope(a, b, .009f, .02f, 3, 4); }
                for (int k = 0; k < 4; k++) tar.Rope(new(x + .1f + k * .25f, 13.6f, s * 1.05f), new(x + .2f, 20.8f, s * .08f), .014f, 0, 1, 4); tar.Rope(new(x + 4.4f, Rail(.2f) - .1f, s * 4.3f), new(x + .25f, top - 1, 0), .013f, 0, 1, 4);
                for (float h = .1f; h < .9f; h += .07f) tar.Rope(Vector3.Lerp(new(x + .1f, 13.6f, s * 1.05f), new(x + .2f, 20.8f, s * .08f), h), Vector3.Lerp(new(x + .85f, 13.6f, s * 1.05f), new(x + .2f, 20.8f, s * .08f), h), .008f, 0, 1, 4);
            }
            foreach (float y in (ReadOnlySpan<float>)[13.4f, 20.6f, top - .6f]) tar.Rope(new(x + .1f, y, 0), m == 0 ? new(-22 - (y - 13.4f) * .4f, 5.1f + (y - 13.4f) * .12f, 0) : new(Masts[0] + .3f, y * .62f, 0), .016f, .12f, 5, 4);
        }
        // The barrel for the lookout, and the gaff on the main mast.
        wood.Tube([new(Masts[0] + .22f, 21.0f, 0), new(Masts[0] + .22f, 21.6f, 0), new(Masts[0] + .22f, 22.2f, 0)], t => .46f + .06f * MathF.Sin(t * MathF.PI), 14, false); wood.Tube([new(Masts[0] + .22f, 22.2f, 0), new(Masts[0] + .22f, 21.05f, 0)], _ => .43f, 14); foreach (float y in (ReadOnlySpan<float>)[21.2f, 22.0f]) iron.Tube([new(Masts[0] + .22f, y, 0), new(Masts[0] + .22f, y + .05f, 0)], _ => .505f, 14, false);
        spar.Tube(new(7.4f, 7.2f, 0), new(19.5f, 7.6f, .4f), .13f); spar.Tube(new(7.4f, 13, 0), new(16, 16.6f, .3f), .10f); canvas.Tube([.. Enumerable.Range(0, 20).Select(k => new Vector3(7.7f + k * .6f, 7.45f + k * .02f + .05f * MathF.Sin(k * 1.9f), .02f * k))], t => .22f - .13f * t + .03f * MathF.Sin(t * 40), 10); tar.Rope(new(16, 16.6f, .3f), new(7.2f, 25, 0), .012f, 0, 1, 4);
        yield return .3f;
        // ---- Boats on davits on the far side, oil drums, sledges on the house, coils on the pins
        foreach (float x in (ReadOnlySpan<float>)[-2.5f, 13.5f]) for (int s = 0; s < 2; s++) iron.Tube([new(x + s * 5.6f - 2.8f, Deck + .2f, 4.35f), new(x + s * 5.6f - 2.8f, Deck + 2.4f, 4.5f), new(x + s * 5.6f - 2.8f, Deck + 3.1f, 4.9f), new(x + s * 5.6f - 2.8f, Deck + 3.3f, 5.6f)], _ => .055f, 8);
        for (int k = 0; k < 7; k++) { var p = new Vector3(5.2f + k % 4 * .66f, Deck, 2.4f + k / 4 * .66f); funnel.Tone = new(1.3f, .5f, .35f, 1); funnel.Tube([p, p + new Vector3(0, .9f, 0)], _ => .30f, 16); foreach (float y in (ReadOnlySpan<float>)[.02f, .3f, .6f, .88f]) funnel.Tube([p + new Vector3(0, y - .02f, 0), p + new Vector3(0, y + .02f, 0)], _ => .315f, 16, false); } funnel.Tone = Vector4.One;
        for (int k = 0; k < 9; k++) foreach (int s in (ReadOnlySpan<int>)[-1, 1]) { float x = -15 + k * 3.3f; if (s < 0 && Gap(x)) continue; var p = new Vector3(x, Deck + .75f, s * (Wide(x / Half) - .32f)); for (int j = 0; j < 4; j++) rope.Tube([.. Enumerable.Range(0, 13).Select(i => { var (sn, c) = MathF.SinCos(i * MathF.Tau / 12); return p + new Vector3(sn * (.13f + .02f * j), c * .24f - .1f, -s * (.02f + .02f * j)); })], _ => .014f, 5, false); }
        // The gate: two posts, a rope that hangs open beside it, and an iron with the lantern.
        foreach (float x in (ReadOnlySpan<float>)[GateFrom, GateTo]) { float z = -Wide(x / Half) + .06f; wood.Box(new(x, Deck + .62f, z), new(.16f, 1.34f, .30f), seed: (uint)(x * 9 + 300)); wood.Box(new(x, Deck + 1.31f, z), new(.22f, .06f, .36f), seed: (uint)(x * 9 + 310)); iron.Tube(new(x, Deck + .95f, z + .16f), new(x, Deck + .95f, z + .24f), .025f, 6); }
        { float z = -Wide(GateTo / Half) + .24f; rope.Rope(new(GateTo, Deck + .95f, z), new(GateTo + .05f, Deck + .02f, z + .05f), .016f, 0, 2); rope.Tube([.. Enumerable.Range(0, 30).Select(k => { var (sn, c) = MathF.SinCos(k * .62f); return new Vector3(GateTo + .12f + c * (.10f + .004f * k), Deck + .03f + .001f * k, z + .16f + sn * (.10f + .004f * k)); })], _ => .015f, 6, false); }
        { var p = Lamp - at; float z = -Wide(GateFrom / Half); iron.Tube([new(GateFrom - .06f, Deck + .5f, z + .14f), new(GateFrom - .06f, Deck + 1.9f, z + .14f), new(GateFrom - .06f, Deck + 2.13f, z + .02f), new(GateFrom - .06f, Deck + 2.12f, z - .30f), p + new Vector3(0, .0f, 0)], _ => .018f, 7); }
        // The ladder of rope down to the boat.
        for (int k = 0; k < 9; k++) wood.Box(new(-6, Deck - .1f - k * .34f, -4.62f), new(.5f, .035f, .11f)); foreach (float x in (ReadOnlySpan<float>)[-6.22f, -5.78f]) rope.Rope(new(x, Deck + .1f, -4.5f), new(x, .1f, -4.62f), .014f, 0, 2); wood.Box(new(-6, Deck - .2f, -Beam - .35f), new(.8f, .06f, .7f));
        foreach (var (shape, look) in new[] { (hull, Looks.Hull), (wood, Looks.Wood), (spar, Looks.Spar), (canvas, Looks.Canvas), (tar, Looks.Tar), (iron, Looks.Iron), (funnel, Looks.Funnel), (paint, Looks.Paint), (sheet, Looks.Tarpaulin), (rope, Looks.Rope) }) _parts.Add(shape.Build(look).Drawn()); yield return .4f;
    }

    /// <summary>A crate out of boards with battens, or a hatch with a coaming.</summary>
    public static void Crate(Shape wood, Shape iron, Vector3 at, Vector3 size, Quaternion turn, uint seed, bool crate = true)
    {
        Vector3 On(float x, float y, float z) => at + Vector3.Transform(new(x, y, z), turn); var h = size / 2; int n = Math.Max(2, (int)(size.Y / .19f)); float board = size.Y / n;
        if (!crate) { wood.Box(at, size, turn, seed); for (int k = 0; k < 5; k++) wood.Box(On(-h.X + (k + .5f) * size.X / 5, h.Y + .03f, 0), new(size.X / 5 - .02f, .06f, size.Z + .06f), turn, seed + (uint)k); foreach (int s in (ReadOnlySpan<int>)[-1, 1]) iron.Box(On(0, h.Y + .07f, s * h.Z * .6f), new(size.X + .1f, .02f, .06f), turn); return; }
        for (int k = 0; k < n; k++) { float y = -h.Y + (k + .5f) * board, tone = .85f + .3f * SeededNoise.At((int)seed, k, 5); wood.Tone = new(tone, tone, tone, 1); foreach (int s in (ReadOnlySpan<int>)[-1, 1]) { wood.Box(On(0, y, s * (h.Z - .035f)), new(size.X - .02f, board - .012f, .03f), turn, seed + (uint)(k * 4 + s)); wood.Box(On(s * (h.X - .035f), y, 0), new(.03f, board - .012f, size.Z - .02f), turn, seed + (uint)(k * 4 + s + 50)); } }
        int top = Math.Max(2, (int)(size.Z / .2f)); for (int k = 0; k < top; k++) wood.Box(On(0, h.Y - .02f, -h.Z + (k + .5f) * size.Z / top), new(size.X - .01f, .03f, size.Z / top - .012f), turn, seed + (uint)k + 200); wood.Tone = new(.92f, .92f, .92f, 1);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1]) foreach (int t in (ReadOnlySpan<int>)[-1, 1]) { wood.Box(On(s * (h.X - .05f), 0, t * (h.Z - .008f)), new(.1f, size.Y, .024f), turn, seed + 300); wood.Box(On(s * (h.X - .008f), 0, t * (h.Z - .05f)), new(.024f, size.Y, .1f), turn, seed + 301); wood.Box(On(0, t * (h.Y - .05f), s * (h.Z - .008f)), new(size.X, .1f, .022f), turn, seed + 302); } wood.Tone = Vector4.One;
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        // She rolls a little in what is left of the swell. The deck under the player does not.
        var now = Vector3.Lerp(_was, Now, sight.Blend); float turn = _wasTurn + (_turn - _wasTurn) * sight.Blend; var place = new Instance[] { new(Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(now), Vector4.One) }; foreach (var part in _parts) scene.Batches.Add(new(part, place) { StaticTransforms = !_sails, Id = "arkham" });
        if (Vector3.Distance(sight.Eye, Lamp) < 60 && !_sails) { float t = sight.Seconds; Lantern.Draw(scene, Lamp, 1, 0, new(.05f * MathF.Sin(t * 1.3f), .06f * MathF.Sin(t * 1.1f)), near: false); sight.Lights.Add(LocalLight.Point(Lantern.Mantle(Lamp), new Vector3(1, .60f, .27f) * (9 * (1 + .05f * MathF.Sin(t * 9) + .04f * MathF.Sin(t * 23.3f))), 14) with { Scatter = .3f }); }
        // The fire is always lit under her boiler, and the wind lays the smoke down over the water.
        var wind = new Vector3(world.Air.Wind.X, 0, world.Air.Wind.Y); _smoke ??= new(Coal, 7, Funnel(now, turn), sight.Seconds - 28); _smoke.Position = Funnel(now, turn); _smoke.Wind = wind; _smoke.Advance(sight.Seconds); _smoke.Draw(scene);
        if (_puffs > _drawn) { _drawn = _puffs; _steam = new(Steam, (uint)_puffs + 20, Funnel(now, turn) + new Vector3(-.9f, 1, 0), sight.Seconds); } if (_steam == null) return; _steam.Wind = wind; _steam.Advance(sight.Seconds); _steam.Draw(scene);
    }
}
