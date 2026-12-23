using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What became of those who came up this road before: stakes with their cloaks and helmets, wheels and cages, and the ravens that never leave.
/// Most of them crowd a ridge across the gorge, where the last red of the sky stands behind them. A few greet the guest beside the gate.
/// </summary>
internal static class Stakes
{
    private enum Load { Cloak, Bare, Wheel, Cage }
    // Cloaks of three houses, bleached and stiff with frost, and the black of the birds.
    private static readonly ShaderMaterial[] Cloaks =
    [
        StoneLook.Flag.With("tone", new Vector4(.085f, .078f, .070f, .9f)).With("other", new Vector4(.14f, .125f, .105f, .8f)).With("coat", new Vector4(.45f, 1, .6f, .8f)),
        StoneLook.Flag.With("tone", new Vector4(.035f, .042f, .062f, .9f)).With("other", new Vector4(.085f, .088f, .10f, .8f)).With("coat", new Vector4(.45f, 1, .6f, .8f)),
        StoneLook.Flag.With("tone", new Vector4(.105f, .014f, .014f, .9f)).With("other", new Vector4(.13f, .062f, .050f, .8f)).With("coat", new Vector4(.45f, 1, .6f, .8f)),
    ];
    private static readonly ShaderMaterial Feather = StoneLook.Banner.With("tone", new Vector4(.008f, .008f, .011f, .5f)).With("other", new Vector4(.016f, .016f, .022f, .6f)).With("coat", Vector4.Zero);

    // ---------------------------------------------------------------- the ridge

    private static readonly Vector3 East = new(-35, 0, 40), West = new(-52, 0, 54); private const float Breadth = 4.2f;
    private static readonly Vector3 Along = Vector3.Normalize(West - East), Across = new(-Along.Z, 0, Along.X);
    // The crest climbs toward the west. The place is given by the way along the ridge, 0 to 1, and across it, -1 to 1.
    private static float Crest(float t, float s) => float.Lerp(-3.4f, 2.6f, Relief.Smooth(-.1f, 1, t)) + 1.3f * (1 - s * s) + .9f * Relief.Noise(new(t * 4, 0, s), 6);
    private static Vector3 On(float t, float s) => Vector3.Lerp(East, West, t) + Across * (s * Breadth) + new Vector3(0, Crest(t, s), 0);

    public static void Rock(Shape shape)
    {
        float half = Vector3.Distance(East, West) / 2 + 3; var middle = (East + West) / 2; int first = shape.Vertices.Count;
        Crag.Sheet(shape, 200, 140, (u, v) =>
        {
            float a = u * Tau, cap = Relief.Smooth(.84f, .995f, v), rim = 1 - cap, down = 118 * Pow(1 - Min(1, v / .84f), 2.1f), out_ = .20f * down + 1.6f * Relief.Smooth(0, 4, down);
            // An oval with a blunt end toward the castle.
            float c = Cos(a), s = -Sin(a), l = Sign(c) * Pow(Abs(c), .75f) * rim, w = s * rim; float t = .5f + l * half / (2 * (half - 3)); var p = middle + Along * (l * half + c * out_) + Across * (w * (Breadth + 1.2f) + s * out_);
            return p with { Y = Crest(Math.Clamp(t, -.1f, 1.1f), Math.Clamp(w, -1, 1)) - down };
        }, (_, v) => .35f + 4.6f * Relief.Smooth(.89f, .74f, v), 6.5f, 97, closed: true);
        // The wind sweeps the steep sides nearly bare.
        for (int k = first; k < shape.Vertices.Count; k++) { var v = shape.Vertices[k]; shape.Vertices[k] = v with { Color = v.Color with { W = float.Lerp(.16f, 1, Relief.Smooth(-10, -3.5f, v.Position.Y + 2.4f * Relief.Noise(v.Position * .22f, 3))) } }; }
    }

    // ---------------------------------------------------------------- where they stand

    // Two by the bridge that the traveller passes, and those that line the way to the gate. The pole goes on below the foot, into the rock.
    private static readonly (Vector3 Foot, float Tall, float Turn, Load Load, int Cloth)[] Near =
    [
        (new(-5.7f, RoadHigh + .45f, 86.4f), 4.4f, .55f, Load.Cloak, 1), (new(-6.5f, RoadHigh + .5f, 90.3f), 3.2f, 1.1f, Load.Bare, 0),
        (new(-6.8f, -4.0f, 47.9f), 5.7f, .30f, Load.Cloak, 0), (new(6.9f, -4.0f, 47.6f), 6.1f, -.35f, Load.Wheel, 0), (new(6.1f, -3.0f, 45.4f), 5.6f, -.22f, Load.Cloak, 2), (new(-6.6f, -2.8f, 44.9f), 4.6f, .5f, Load.Cage, 0),
        (new(-14.6f, -3.0f, 42.2f), 5.8f, .4f, Load.Cloak, 1), (new(-18.8f, -3.4f, 37.7f), 5.2f, .3f, Load.Bare, 0), (new(-22.4f, -3.4f, 37.8f), 6.4f, .4f, Load.Wheel, 0), (new(14.8f, -3.0f, 42.0f), 6.1f, -.4f, Load.Cloak, 0), (new(19.6f, -3.4f, 37.7f), 5.6f, -.3f, Load.Cage, 0), (new(23.4f, -3.4f, 37.6f), 5.1f, -.4f, Load.Cloak, 2),
    ];

    /// <summary>Where living ravens sit on the stakes near the road, see <see cref="Ravens"/>. The ones on the ridge never move.</summary>
    public static IEnumerable<(Vector3 At, float Turn)> Seats()
    {
        uint seed = 9000; foreach (var (foot, tall, turn, load, _) in Near)
        {
            seed += 60; if (!Perched(seed)) continue; var dice = new Dice((int)seed, 3); var place = Matrix4x4.CreateFromYawPitchRoll(turn, dice.Swing(.07f), dice.Swing(.08f)) * Matrix4x4.CreateTranslation(foot);
            yield return (Vector3.Transform(Seat(load, tall, dice.Swing(.10f)), place), turn + .9f);
        }
    }
    // Every third stake has its bird.
    private static bool Perched(uint seed) => seed / 60 % 3 == 0;
    private static Vector3 Bent(float bend, float tall, float y) => new(bend * Sin(y / tall * 2.6f), y, bend * .5f * Sin(y / tall * 4));
    private static Vector3 Seat(Load load, float tall, float bend) => load switch
    {
        Load.Wheel => Bent(bend, tall, tall) + new Vector3(.56f, .10f, .25f), Load.Cloak => Bent(bend, tall, tall - .66f) + new Vector3(-.52f, .05f, 0), Load.Cage => Bent(bend, tall, tall) + new Vector3(.40f, .07f, 0), _ => Bent(bend, tall, tall),
    };

    public static void Solids(Level level) { foreach (var (foot, _, _, _, _) in Near) if (foot.Z > BridgeSouth) level.Box(foot.X - .11f, foot.X + .11f, foot.Y - 1, foot.Y + 2.6f, foot.Z - .11f, foot.Z + .11f); }

    public static void Build(Masonry st)
    {
        uint seed = 9000; foreach (var (foot, tall, turn, load, cloth) in Near) Stake(st, foot, tall, turn, load, cloth, seed += 60, false);
        // On the ridge they stand in no order, tallest on the crest. All of them look at the road.
        var dice = new Dice(9900); float facing = Atan2(38, 42);
        for (int k = 0; k < 34; k++)
        {
            float t = (k + dice.Range(.1f, .9f)) / 34, s = dice.Swing(.78f); var foot = On(t, s) - new Vector3(0, .5f, 0); var load = k % 9 == 4 ? Load.Wheel : k % 11 == 7 ? Load.Cage : dice.Chance(.24f) ? Load.Bare : Load.Cloak;
            Stake(st, foot, dice.Range(4.2f, 6.2f) + 1.9f * (1 - Abs(s)) + (load == Load.Wheel ? .8f : 0), facing + dice.Swing(.5f), load, (int)(dice.Next() * 2.99f), seed += 60, true);
        }
    }

    // ---------------------------------------------------------------- one stake

    private static void Stake(Masonry st, Vector3 foot, float tall, float turn, Load load, int cloth, uint seed, bool still)
    {
        var dice = new Dice((int)seed, 3); var place = Matrix4x4.CreateFromYawPitchRoll(turn, dice.Swing(.07f), dice.Swing(.08f)) * Matrix4x4.CreateTranslation(foot); bool sharp = load is Load.Cloak or Load.Bare;
        void Part(ShaderMaterial look, float y, Action<Shape, int> build) => st.Work(Vector3.Transform(new Vector3(0, y, 0), place), (all, level) => { var s = new Shape(); build(s, level); all.Append(s, place); }, look);
        float bend = dice.Swing(.10f); Vector3 Pole(float y) => Bent(bend, tall, y);
        Part(StoneLook.Bark, tall * .5f, (s, level) =>
        {
            Timber.Round(s, level, [Pole(-2.4f), Pole(tall * .33f), Pole(tall * .66f), Pole(tall - .42f)], .092f, .058f, seed, new Skin(1, .5f, dice.Next()), .34f, .012f);
            // The tip is cut with an axe, and four wedges hold the foot.
            Timber.Round(s, level, [Pole(tall - .44f), Pole(tall - .2f), Pole(tall)], .060f, sharp ? .006f : .05f, seed + 1, new Skin(1, .5f, .9f), .12f, .004f);
        });
        if (load == Load.Cloak) Cloak(Part, Pole, tall, cloth, seed, dice.Range(0, 9));
        else if (load == Load.Wheel) Wheel(Part, Pole(tall), seed, cloth);
        else if (load == Load.Cage) Cage(Part, Pole, tall, seed, cloth);
        if (still && Perched(seed)) Raven(Part, Seat(load, tall, bend), dice.Range(0, Tau), seed + 50);
    }

    // A crossbar with a cloak over it and the helmet of its owner on the tip. The wind of a whole winter has torn the hem.
    private static void Cloak(Action<ShaderMaterial, float, Action<Shape, int>> part, Func<float, Vector3> pole, float tall, int cloth, uint seed, float phase)
    {
        float bar = tall - .66f, tilt = .10f * Sin(phase), wide = .62f; var c = pole(bar);
        part(StoneLook.Bark, bar, (s, level) => Timber.Round(s, level, [c + new Vector3(-wide - .12f, -tilt * .7f, .07f), c + new Vector3(0, .02f, .09f), c + new Vector3(wide + .16f, tilt * .7f, .07f)], .042f, .034f, seed + 5, cell: .3f, rough: .006f));
        part(StoneLook.Rope, bar, (s, level) => { foreach (int e in (int[])[-1, 1]) Timber.Ring(s, level, c + new Vector3(0, 0, .02f), new(e * .7f, 1, 0), .088f, .022f, .024f, seed + 6); });
        part(Cloaks[cloth], bar - .8f, (s, level) => Tatters.Sheet(s, level, 28, 44, (u, v) =>
        {
            float a = (u - .5f) * 2, across = a * wide * (1 + .08f * Sin(v * 5 + phase) - .22f * v * Abs(a)), fall = v * (1.95f - .30f * a * a) + .10f * a * a * a * a, blow = Pow(v, 1.7f) * (.34f + .16f * Sin(phase));
            float fold = (.035f + .055f * v) * Sin(u * 21 + phase + v * 1.4f) + .05f * Relief.Noise(new(u * 3, v * 3, phase), 2) * v;
            return c + new Vector3(across + blow * .55f, tilt * .7f * a - fall + .03f, .13f + .05f * (1 - v) + fold - .14f * Pow(Abs(a), 3) * (1 - v));
        }, (u, v) => { float n = Relief.Cloud(new(u * 6, v * 5, phase), 3, (int)seed), hem = .60f + .42f * Relief.Cloud(new(u * 5.5f, phase, 0), 2, 4); return v > hem || v > .22f && n > .74f; }, new(1.3f, 1.95f), (int)seed, .010f));
        if (seed / 60 % 4 == 1) return;
        var tip = pole(tall - .30f); float nod = .16f * Sin(phase * 3), look = .3f * Sin(phase * 2); var worn = Matrix4x4.CreateFromYawPitchRoll(look, .10f + Abs(nod), nod) * Matrix4x4.CreateTranslation(tip); Vector3 P(float x, float y, float z) => Vector3.Transform(new(x, y, z), worn);
        part(StoneLook.Iron, tall - .15f, (all, level) =>
        {
            var s = new Shape(); Kit.Turned(s, default, [new(.110f, -.05f), new(.128f, -.04f), new(.136f, .06f), new(.134f, .17f), new(.118f, .245f), new(.080f, .285f), new(0, .298f)], level == 0 ? 22 : level == 1 ? 12 : 7, new Skin(1, .5f, .4f)); all.Append(s, worn);
            // Brow band, nose bar and the riveted cross that kept the sword out of the slit.
            if (level < 2) { Timber.Round(all, level, [P(-.125f, .125f, .058f), P(-.075f, .13f, .118f), P(0, .13f, .143f), P(.075f, .13f, .118f), P(.125f, .125f, .058f)], .010f, .010f, seed + 8, cell: .06f, rough: .001f); Timber.Round(all, level, [P(0, -.045f, .135f), P(0, .06f, .143f), P(0, .20f, .132f)], .011f, .009f, seed + 9, cell: .08f, rough: .001f); }
        });
        part(StoneLook.Coal, tall - .15f, (s, level) => { if (level < 2) foreach (int e in (int[])[-1, 1]) Timber.Beam(s, level, P(e * .022f, .092f, .1335f), P(e * .098f, .092f, .0935f), .016f, .017f, seed + 10, rough: 0); });
    }

    // A cartwheel on a pole, tilted by what it carried.
    private static void Wheel(Action<ShaderMaterial, float, Action<Shape, int>> part, Vector3 top, uint seed, int cloth)
    {
        var dice = new Dice((int)seed, 8); var axis = Vector3.Normalize(new Vector3(dice.Swing(.22f), 1, dice.Swing(.22f))); const float radius = .74f;
        part(StoneLook.Wood, top.Y, (s, level) => Timber.Wheel(s, null, level, top, axis, radius, 10, seed + 12, .12f)); part(StoneLook.Iron, top.Y, (s, level) => Timber.Wheel(s, s, level, top, axis, radius, 10, seed + 12));
        // Strips of cloth still hang from the spokes, and one chain.
        var x = Vector3.Normalize(Vector3.Cross(axis, Vector3.UnitZ)); var z = Vector3.Cross(axis, x);
        for (int k = 0; k < 4; k++)
        {
            float a = k * 1.7f + dice.Next(), r = radius - .08f - .22f * dice.Next(), wide = dice.Range(.20f, .42f), tall = dice.Range(.7f, 1.5f), phase = dice.Range(0, 9); var o = top + (x * Cos(a) + z * Sin(a)) * r; var side = Vector3.Normalize(z * Cos(a) - x * Sin(a)); var out_ = Vector3.Normalize(Vector3.Cross(side, Vector3.UnitY));
            part(Cloaks[(cloth + k) % 3], top.Y - .5f, (s, level) => Tatters.Sheet(s, level, 10, 28, (u, v) => o + side * ((u - .5f) * wide * (1 - .35f * v)) + new Vector3(.22f * v * v, .05f - v * tall, 0) + out_ * ((.02f + .03f * v) * Sin(u * 12 + phase + v * 2)), (u, v) => v > .55f + .5f * Relief.Cloud(new(u * 4, phase, 0), 2, 5) || Relief.Cloud(new(u * 5, v * 7, phase), 2, 3) > .80f, new(wide, tall), (int)seed + k, .009f));
        }
    }

    // A gallows arm with an iron cage, empty but for a rag.
    private static void Cage(Action<ShaderMaterial, float, Action<Shape, int>> part, Func<float, Vector3> pole, float tall, uint seed, int cloth)
    {
        var top = pole(tall - .12f); var end = top + new Vector3(1.05f, .06f, 0); float hang = end.Y - .55f, x = end.X - .10f, z = end.Z + .03f;
        part(StoneLook.Bark, tall - .3f, (s, level) => { Timber.Beam(s, level, top - new Vector3(.22f, .01f, 0), end + new Vector3(.10f, 0, 0), .10f, .12f, seed + 20, rough: .008f); Timber.Beam(s, level, pole(tall - .85f) + new Vector3(.03f, 0, 0), top + new Vector3(.62f, -.03f, 0), .07f, .08f, seed + 21, rough: .006f); });
        part(StoneLook.Iron, hang, (s, level) =>
        {
            const float body = 1.55f; float Wide(float v) => .10f + .20f * Sin(PI * Pow(v, .8f)) + .03f; Vector3 At(float a, float v) => new(x + Sin(a) * Wide(v), hang - v * body, z + Cos(a) * Wide(v));
            for (int k = 0; k < 5; k++) Timber.Ring(s, Math.Max(1, level), new(x, end.Y - .04f - k * .10f, z), k % 2 == 0 ? Vector3.UnitX : Vector3.UnitZ, .040f, .012f, .012f, seed + 22);
            for (int k = 0; k < 9; k++) { float a = k * Tau / 9; if (k == 3) { Timber.Round(s, level, [At(a, 0), At(a, .25f), At(a, .42f) + new Vector3(Sin(a), 0, Cos(a)) * .10f], .010f, .009f, seed + 23, cell: .2f, rough: .001f); continue; } Timber.Round(s, level, [new(x, hang + .05f, z), At(a, .02f), At(a, .25f), At(a, .5f), At(a, .78f), At(a, 1)], .010f, .010f, seed + 23 + (uint)k, cell: .2f, rough: .001f); }
            foreach (float v in (float[])[.03f, .34f, .66f, 1]) Timber.Ring(s, level, new(x, hang - v * body, z), Vector3.UnitY, Wide(v) + .008f, .012f, .035f, seed + 34);
            foreach (float a in (float[])[-.09f, 0, .09f]) Timber.Beam(s, level, new(x - Sqrt(.0169f - a * a), hang - body, z + a), new(x + Sqrt(.0169f - a * a), hang - body, z + a), .05f, .012f, seed + 35, rough: 0);
        });
        part(Cloaks[cloth], hang - .9f, (s, level) => Tatters.Sheet(s, level, 14, 28, (u, v) => { float a = u * 5.2f, r = .13f + .03f * Sin(u * 19 + v * 3) + .05f * v; return new(x + Sin(a) * r, hang - .52f - v * .95f, z + Cos(a) * r); }, (u, v) => v > .62f + .5f * Relief.Cloud(new(u * 5, seed, 0), 2, 5) || v < .16f * Relief.Cloud(new(u * 7, seed, 3), 2, 5) || Relief.Cloud(new(u * 5, v * 6, seed), 2, 7) > .74f, new(1, .95f), (int)seed, .010f));
    }

    // A raven with its wings folded, thirty centimetres from the breast to the end of the tail.
    public static void Raven(Action<ShaderMaterial, float, Action<Shape, int>> part, Vector3 feet, float turn, uint seed) => part(Feather, feet.Y, (all, level) =>
    {
        var s = new Shape(); bool sleeps = seed / 180 % 2 == 0; float head = sleeps ? .235f : .275f; Vector3[] spine = [new(0, .055f, -.27f), new(0, .095f, -.13f), new(0, .145f, .0f), new(0, .195f, .075f), new(0, head, .115f), new(0, head - .008f, .165f), new(0, head - .030f, .215f)]; Vector2[] span = [new(.060f, .012f), new(.085f, .040f), new(.130f, .115f), new(.125f, .125f), new(.080f, .078f), new(.030f, .034f), new(.006f, .008f)];
        Vector3 Line(float t) { float x = t * (spine.Length - 1); int i = Math.Min((int)x, spine.Length - 2); return Vector3.Lerp(spine[i], spine[i + 1], x - i); } Vector2 Span(float t) { float x = t * (span.Length - 1); int i = Math.Min((int)x, span.Length - 2); return Vector2.Lerp(span[i], span[i + 1], Relief.Smooth(0, 1, x - i)); }
        Timber.Sweep(s, Math.Min(level, 1), seed, .62f, Line, _ => Vector3.UnitY, Span, 1, new Skin(1, .5f, .4f), .05f, .002f);
        foreach (int e in (int[])[-1, 1])
        {
            Timber.Sweep(s, Math.Max(1, level), seed + 1, .30f, t => new(e * float.Lerp(.030f, .062f, Sin(PI * Min(1, t * 1.4f))), float.Lerp(.085f, .185f, t), float.Lerp(-.23f, .065f, t)), _ => Vector3.UnitY, t => new(.022f, .02f + .085f * Sin(PI * Pow(t, .8f))), 1, new Skin(1, .5f, .7f), .06f, .001f);
            if (level < 2) Timber.Round(s, 1, [new(e * .028f, .10f, .01f), new(e * .030f, .04f, .02f), new(e * .030f, -.01f, .03f)], .007f, .006f, seed + 3, cell: .05f, rough: 0);
        }
        all.Append(s, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(feet));
    });
}
