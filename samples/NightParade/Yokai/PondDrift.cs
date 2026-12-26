using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>What the flood throws up and carries along: drops around legs, and the things that lay in the yard. For the eye only, nothing here changes the game.</summary>
internal sealed class PondDrift
{
    private sealed class Drop { public Vector3 At, Was, Go; public float Size; }
    private readonly List<Drop> _drops = []; private uint _dice = 7;
    private float Any() { _dice = _dice * 1664525 + 1013904223; return (_dice >> 8) / 16777216f; }

    /// <summary>Water jumps up around a point. It goes the way of what hit it.</summary>
    public void Throw(Vector3 at, Vector3 pace, int count, float wide, float high)
    {
        for (int i = 0; i < count * 3 && _drops.Count < 480; i++)
        {
            float a = Any() * Tau, up = high * (.35f + .65f * Any()); var out_ = new Vector3(Sin(a), 0, Cos(a)); var from = at + out_ * wide * (.5f + .5f * Any());
            _drops.Add(new() { At = from, Was = from, Go = out_ * (.35f + 1.1f * Any()) * Sqrt(high) * .55f + pace * (.4f + .6f * Any()) + new Vector3(0, up, 0), Size = .0022f + .010f * Pow(Any(), 4) });
        }
    }
    /// <returns>Where drops fall back into the water, for small rings.</returns>
    public void Step(float level, Action<Vector3> falls)
    {
        foreach (var d in _drops) { d.Was = d.At; d.Go -= new Vector3(0, 9.81f / 60, 0); d.At += d.Go / 60; if (d.At.Y < level && d.Size > .008f) falls(d.At); }
        _drops.RemoveAll(d => d.At.Y < level - .02f);
    }
    public void Draw(Canvas canvas)
    {
        if (_drops.Count == 0) return; float blend = canvas.Blend;
        // A drop is drawn along its way, as the eye sees it.
        canvas.Scene.Batches.Add(new(Bead, [.. _drops.Select(d => { var up = d.Go.LengthSquared() > .01f ? Vector3.Normalize(d.Go) : Vector3.UnitY; var x = Vector3.Normalize(Vector3.Cross(up, Abs(up.X) > .8f ? Vector3.UnitZ : Vector3.UnitX)); var z = Vector3.Cross(x, up); float s = d.Size * Math.Clamp((Vector3.Distance(d.At, canvas.Eye) - .2f) / 1.4f, .10f, 1), l = s * (1.1f + .75f * d.Go.Length()); var p = Vector3.Lerp(d.Was, d.At, blend); return new Instance(new Matrix4x4(x.X * s, x.Y * s, x.Z * s, 0, up.X * l, up.Y * l, up.Z * l, 0, z.X * s, z.Y * s, z.Z * s, 0, p.X, p.Y, p.Z, 1), Vector4.One); })]));
    }
    // White as torn water is, and thin: a lantern behind it shines through.
    private static Mesh Bead => field ??= new(KappaLook.Bead.Vertices, KappaLook.Bead.Indices) { Material = new PbrMaterial(new(.34f, .38f, .37f, 1), 0, .10f) { Translucency = new(.5f) } };

    // ---- What lay in the yard

    private static float Dice(int i) => Noise.Dice(i, 3, 811);
    private static readonly House Plank = new("drift-plank", (m, _, _) => { m.Timber(Looks.Damp, new(-.82f, 0, 0), new(.78f, 0, .02f), .19f, .034f, Vector3.UnitZ, new(1.5f, 1.4f, 1.25f), .006f); m.Timber(Looks.Damp, new(-.55f, .030f, -.13f), new(-.52f, .030f, .13f), .07f, .026f); }, 1.2f);
    private static readonly House Pail = new("drift-pail", (m, fine, _) =>
    {
        const int staves = 13; for (int i = 0; i < staves; i++) { float a = i * Tau / staves; var o = new Vector3(Cos(a), 0, Sin(a)); m.Timber(Looks.Damp, o * .125f, o * .150f + new Vector3(0, .25f, 0), .070f, .014f, new Vector3(-o.Z, 0, o.X), new Vector3(1.5f, 1.35f, 1.15f) * (.85f + .3f * Dice(i + 20)), .002f); }
        foreach (float y in (float[])[.06f, .19f]) { var ring = new Vector3[33]; for (int i = 0; i <= 32; i++) { float a = i * Tau / 32; ring[i] = new(Cos(a) * (.137f + .1f * y), y, Sin(a) * (.137f + .1f * y)); } m.Tube(Looks.Bamboo, ring, _ => .009f, null, 6); }
        m.Turned(Looks.Damp, new(0, .02f, 0), [new(.002f, 0), new(.12f, 0), new(.12f, .012f), new(.002f, .012f)]); fine.Cord(Looks.Rope, .008f, new Vector3(-.15f, .25f, 0), new Vector3(-.08f, .33f, .10f), new Vector3(.08f, .32f, .13f), new Vector3(.15f, .25f, 0));
    }, 1);
    private static readonly House Hat = new("drift-hat", (m, _, _) => m.Sheet(Looks.Straw, (u, v) => { float a = u * Tau, r = .24f * v; return new(Cos(a) * r, .13f * (1 - v * v * .8f) + .003f * Sin(a * 60) * v + .0025f * Sin(v * 60), Sin(a) * r); }, 80, 24, Vector3.UnitY, (u, v) => new Vector2(u * 3, v * .3f)), 1);
    private static readonly House Reeds = new("drift-reeds", (m, _, _) => { for (int i = 0; i < 26; i++) { float s = (Dice(i + 60) - .5f) * .20f, y = .05f * Dice(i + 90), l = .45f + .35f * Dice(i + 120), o = (Dice(i + 150) - .5f) * .25f; m.Stalk(Looks.Straw, new(o - l, y, s * 1.5f + .1f * (Dice(i + 180) - .5f)), new(o + l, y, s * 1.6f + .2f * (Dice(i + 210) - .5f)), .010f, new Vector3(1.1f, 1, .8f) * (.7f + .5f * Dice(i + 240))); } m.Lash(Looks.Rope, new(0, .02f, 0), Vector3.UnitX, .10f, .008f, 3, true); }, 1.2f);
    private static readonly House Creel = new("drift-basket", (m, _, _) => Homes.Things.Basket(m, .20f, .24f), 1) { Plain = 7, Casts = 0b0001 };
    /// <summary>Canes that hold a net across the pond. In the flood only their upper ends look out.</summary>
    private static readonly House Canes = new("pond-canes", (m, fine, _) =>
    {
        var tops = new List<Vector3>(); for (int i = 0; i < 11; i++) { var foot = new Vector3(-3.0f + i * .62f, 0, .5f * Sin(i * .5f) + .1f * Dice(i + 300)); float x = MillPond.Middle.X + Net.X + foot.X, z = MillPond.Middle.Z + Net.Y + foot.Z; foot.Y = Ground.Height(x, z) - MillPond.Level - .2f; var top = foot with { Y = .50f + .42f * Dice(i + 320) } + new Vector3(.24f * (Dice(i + 340) - .5f), 0, .24f * (Dice(i + 360) - .5f)); m.Bamboo(Looks.Bamboo, foot, top, .015f + .006f * Dice(i + 380)); tops.Add(Vector3.Lerp(foot, top, .86f)); }
        for (int i = 0; i + 1 < tops.Count; i++) if (i != 6) { var middle = (tops[i] + tops[i + 1]) / 2 - new Vector3(0, .07f + .06f * Dice(i + 400), 0); fine.Cord(Looks.Rope, .006f, tops[i], middle, tops[i + 1]); }
    }, 4);
    private static readonly Vector2 Net = new(-2.5f, -6.4f);

    // Where each lies while the yard is dry, how it is turned, how deep it swims, and what it is.
    private static readonly (House What, Vector2 At, float Turn, float Draught)[] Things_ = [(Plank, new(9.6f, -6.0f), .4f, .012f), (Plank, new(-4.5f, 11.2f), 2.1f, .012f), (Pail, new(11.8f, 1.8f), 0, .11f), (Hat, new(3.4f, 11.6f), 1, .02f), (Reeds, new(-11.0f, -4.4f), 1.1f, .04f), (Reeds, new(7.2f, -10.4f), 2.6f, .04f), (Creel, new(-9.4f, 3.0f), 0, .07f), (Plank, new(-7.4f, -9.6f), 1.2f, .012f)];
    // The water moves once per tick, so what swims on it lies between where it lay a tick ago and where it lies now.
    private readonly (float Y, Vector3 Up, float Lift)[] _was = new (float, Vector3, float)[8], _lies = new (float, Vector3, float)[8]; private long _tick = -1;
    /// <param name="risen">How high the water stands above its level of a dry day.</param>
    /// <param name="tick">The tick of the world that the water has reached.</param>
    public void Things(Canvas canvas, Water water, float risen, long tick)
    {
        bool moved = tick != _tick, anew = _tick < 0 || Math.Abs(tick - _tick) > 4; if (moved) _lies.CopyTo(_was, 0); _tick = tick;
        var m = MillPond.Middle; Canes.Draw(canvas, Matrix4x4.CreateTranslation(m.X + Net.X, MillPond.Level, m.Z + Net.Y));
        for (int i = 0; i < Things_.Length; i++)
        {
            var (what, at, turn, draught) = Things_[i]; float x = m.X + at.X, z = m.Z + at.Y, ground = Ground.Height(x, z), lift = Math.Clamp((MillPond.Level + risen - draught - ground) / .06f, 0, 1), time = canvas.Time * .11f + i * 1.7f;
            x += .32f * Sin(time) * lift; z += .28f * Sin(time * .83f + 2) * lift; float H(float a, float b) => Ground.Height(a, b); var up = Vector3.Normalize(new(H(x - .3f, z) - H(x + .3f, z), .6f, H(x, z - .3f) - H(x, z + .3f))); float y = Ground.Height(x, z) + .02f;
            if (lift > 0 && water.Sample(x, z, out var s) && s.Depth > 0) { y = Math.Max(y, s.Height - draught); up = Vector3.Normalize(Vector3.Lerp(up, s.Normal + new Vector3(.05f * Sin(time * 7), 0, .05f * Cos(time * 6)), lift)); }
            if (moved) _lies[i] = (y, up, lift); if (anew) _was[i] = _lies[i]; y = float.Lerp(_was[i].Y, _lies[i].Y, canvas.Blend); up = Vector3.Normalize(Vector3.Lerp(_was[i].Up, _lies[i].Up, canvas.Blend)); lift = float.Lerp(_was[i].Lift, _lies[i].Lift, canvas.Blend);
            float a = turn + lift * .5f * Sin(time * .6f); var side = Vector3.Normalize(Vector3.Cross(up, new(Sin(a), 0, Cos(a)))); var front = Vector3.Cross(side, up);
            what.Draw(canvas, new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, front.X, front.Y, front.Z, 0, x, y, z, 1), RenderPass.Both, true, i);
        }
    }
}
