using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>The southern base in chapter 2: five tents like pyramids, half sunk in their own drifts, stores under a sail, flags on bamboo, the line of the dogs and two of the four planes.</summary>
internal sealed class Station : Place
{
    private static readonly (float X, float Z, float Turn)[] Tents = [(-13.5f, -31, .3f), (-20.5f, -27.5f, -.2f), (-8.0f, -38.5f, .9f), (-17, -41, .1f), (15.5f, -35, -.5f)];
    private static readonly (Vector2 At, float Yaw)[] Parked = [(new(-36, -66), 2.35f), (new(42, -62), 3.7f)];
    private const float Wide = 1.35f, High = 2.55f;

    public override void Lay(World world, Level level)
    {
        foreach (var (x, z, turn) in Tents) { var at = Upland.Way(x, z); level.Solid([RigidShape.Convex(ConvexHull.FromPoints([new(-Wide, -.2f, -Wide), new(Wide, -.2f, -Wide), new(Wide, -.2f, Wide), new(-Wide, -.2f, Wide), new(-.12f, High, -.12f), new(.12f, High, -.10f), new(.10f, High, .12f)]))], at, Turn(Vector3.UnitY, turn), Stuff.Cloth); }
        foreach (var (at, yaw) in Parked) MantisProject.Planes.Lay(level, Upland.Way(at.X, at.Y), yaw, PlaneLook.Whole); var heap = Upland.Way(Stores.X, Stores.Y); level.Box(heap + new Vector3(-1.9f, -.1f, -1.0f), heap + new Vector3(1.9f, 1.15f, 1.0f), Stuff.Wood);
    }
    private static readonly Vector2 Stores = new(-3.4f, -28.5f);

    // ---- What it is made of

    private static readonly Vector3 Cloth = Maker.Tone(0xa48a5c), Pine = Maker.Tone(0xb08a5c), Bamboo = Maker.Tone(0xa08848);
    private static Matrix4x4 Put(Vector3 p, float turn = 0, float pitch = 0, float roll = 0) => Matrix4x4.CreateFromYawPitchRoll(turn, pitch, roll) * Matrix4x4.CreateTranslation(p);
    private static Maker Tent(int seed)
    {
        var m = new Maker(); float H(int k) => Maker.Hash(seed, k); Vector3 Foot(int k) => new(k is 0 or 3 ? -Wide : Wide, -.05f, k < 2 ? -Wide : Wide); Vector3 Head(int k) => new(k is 0 or 3 ? -.10f : .10f, High, k < 2 ? -.10f : .10f); var tone = Vector3.Lerp(Cloth, Maker.Tone(0x8f8468), H(1)) * (.75f + .25f * H(2));
        for (int k = 0; k < 4; k++)
        {
            // The pole stands on past the cloth, and between two poles the cloth hangs in, pressed by wind and snow.
            var (a, b, c, d) = (Foot(k), Foot((k + 1) % 4), Head(k), Head((k + 1) % 4)); m.Beam(Finish.Timber, a, c + (c - a) * .10f, .038f, .038f, Pine * (.6f + .3f * H(k + 3))); var out_ = Vector3.Normalize(Vector3.Cross(c - a, b - a)); if (Vector3.Dot(out_, a + b) < 0) out_ = -out_; float hollow = .13f + .16f * H(k + 9); bool door = k == 2;
            Vector3 At(float u, float v)
            {
                var p = Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(c, d, u), v); float across = MathF.Sin(u * MathF.PI), down = 1 - v; float sag = -hollow * across * MathF.Pow(MathF.Sin(MathF.Min(1, v * 1.15f) * MathF.PI), .8f) * down * 1.6f;
                // Folds that run from the head to the pegs, and a wrinkle along each pole.
                float fold = (.016f * MathF.Sin(u * 23 + 5 * v + seed) + .010f * MathF.Sin(u * 51 - 9 * v)) * across * down + .012f * MathF.Sin(v * 26 + k * 2 + seed) * MathF.Pow(1 - across, 2) * down; return p + out_ * (.024f + sag + fold);
            }
            m.Sheet(Finish.Canvas, (u, v) => At(u, v), new(Wide * 2, High * 1.1f), 40, 34, tone * (k == 1 ? .92f : 1), (u, v) => .15f);
            // The seams, twice sewn, and the band at the foot that lies under the snow.
            foreach (float u in (ReadOnlySpan<float>)[.335f, .665f]) { float w = u; m.Sheet(Finish.Canvas, (s, t) => At(w + (s - .5f) * .014f, t * .97f) + out_ * .004f, new(.035f, High), 2, 34, tone * .72f); }
            if (door) { m.Add(Finish.Canvas, Solid.Tube(Curve.Through([At(.5f, .27f) - out_ * .1f, At(.5f, .25f) + out_ * .16f, At(.5f, .21f) + out_ * .34f + new Vector3(0, -.05f, 0)]), .34f, sides: 26), Matrix4x4.Identity, tone * .8f); m.Add(Finish.Rope, Solid.Torus(.335f, .014f, 30, 8), Matrix4x4.CreateWorld(At(.5f, .21f) + out_ * .33f + new Vector3(0, -.05f, 0), out_, Vector3.UnitY), Maker.Tone(0xb8a888)); }
            // Lines to the pegs, and what the wind has laid against the foot.
            m.Rope(Vector3.Lerp(a, c, .62f), a * 1.75f + new Vector3(0, .08f, 0), .02f, .008f); m.Beam(Finish.Timber, a * 1.72f + new Vector3(0, .32f, 0), a * 1.82f - new Vector3(0, .15f, 0), .035f, .035f, Pine * .5f); m.Bank(a * 1.06f + out_ * .10f, b * 1.06f + out_ * .10f, k == 0 ? .85f : .34f + .25f * H(k + 13), k == 0 ? .95f : .5f, seed * 7 + k);
        }
        // The pipe of the stove at the top.
        m.Add(Finish.Iron, Solid.Cylinder(.045f, .42f, 18), Put(new(.16f, High - .15f, -.05f), 0, .1f, .06f), Maker.Tone(0x2c2a2a)); return m;
    }
    private static Maker Goods()
    {
        // Crates and tins under a sail that is lashed over half of them.
        var m = new Maker(); (float X, float Y, float Z, float Turn, string Kind)[] set = [(-1.35f, 0, .35f, .05f, "crate"), (-.35f, 0, .40f, -.04f, "crate"), (.65f, 0, .35f, .08f, "crate"), (-.9f, .56f, .30f, .1f, "chest"), (.15f, .56f, .36f, -.1f, "crate"), (1.6f, 0, -.2f, .6f, "chest"), (-1.1f, 0, -.5f, 0, "chest"), (.1f, 0, -.45f, .03f, "flat")];
        for (int i = 0; i < set.Length; i++) { var s = set[i]; m.Join(Wares.Of(s.Kind, s.Kind == "crate" ? new(.44f, .28f, .32f) : new(.40f, .20f, .26f), 90 + i), Put(new(s.X, s.Y, s.Z), s.Turn)); } for (int i = 0; i < 7; i++) m.Join(Wares.Tin(20 + i), Put(new(2.3f + .27f * (i % 3), 0, .5f - .27f * (i / 3)), .1f * MathF.Sin(i * 3)));
        m.Sheet(Finish.Canvas, (u, v) => { float x = -1.95f + 2.5f * u, z = .85f - 1.75f * v, over = 1.0f * South.Smooth(.0f, .18f, v) * South.Smooth(1.0f, .70f, v); return new(x + .05f * MathF.Sin(v * 9), .06f + over * (.93f + .08f * MathF.Sin(u * 7)) * South.Smooth(0, .10f, u) * South.Smooth(1.05f, .93f, u) + .02f * MathF.Sin(u * 31 + v * 13), z); }, new(2.5f, 2.4f), 44, 40, Maker.Tone(0x857a60), (_, _) => .2f);
        m.Bank(new(-2.4f, 0, 1.1f), new(2.0f, 0, 1.15f), .35f, .6f, 57).Bank(new(-2.2f, 0, -1.1f), new(-2.3f, 0, 1.0f), .5f, .7f, 58); m.Join(Wares.Spade(), Put(new(2.0f, 0, -.75f), .7f, .15f, .1f)); return m;
    }
    private static Maker Flag(int seed) { var m = new Maker(); float bend = .10f + .12f * Maker.Hash(seed, 4); m.Add(Finish.Timber, Solid.Tube(Curve.Through([new(0, -.3f, 0), new(bend * .3f, 1.1f, 0), new(bend, 2.3f, .02f)]), .011f, sides: 8), Matrix4x4.Identity, Bamboo).Sheet(Finish.Canvas, (u, v) => new(bend * (.8f + .2f * v) + .015f + u * .42f, 1.92f + v * .34f - .10f * u * u, .06f * MathF.Sin(u * 8 + v * 2 + seed) * u), new(.42f, .34f), 16, 10, Maker.Tone(0x241c1a), (_, _) => 1); return m; }
    /// <summary>A wire along the snow with stakes, where the dogs were tied, and their holes in the snow.</summary>
    private static Maker Line() { var m = new Maker(); for (int i = 0; i < 7; i++) { float x = i * 1.9f; m.Beam(Finish.Timber, new(x, -.2f, 0), new(x + .03f, .42f, .02f), .045f, .045f, Pine * .55f); if (i < 6) m.Rope(new(x, .34f, 0), new(x + 1.9f, .34f, 0), .11f, .007f); m.Bank(new(x + .5f, 0, .9f), new(x + 1.4f, 0, .95f), .22f, .4f, 80 + i); } return m; }

    private readonly Standing _still = new(); private bool _ready; private static (float X, float Z)[] Flags => [(5, -40), (9, -58), (12, -76), (13, -94), (13, -112), (-4, 3), (6, -8)];
    public override IEnumerable<float> Load(World world)
    {
        if (_ready) yield break; for (int i = 0; i < 3; i++) { var tent = Tent(i + 1); yield return .1f + i * .15f; int kind = i; _still.Add($"pyramid-{i}", tent.Done(false), [.. Tents.Where((_, n) => n % 3 == kind).Select(t => new Instance(Matrix4x4.CreateRotationY(t.Turn) * Matrix4x4.CreateTranslation(Upland.Way(t.X, t.Z)), Vector4.One))]); yield return .2f + i * .15f; }
        var goods = Goods(); yield return .55f; _still.Add("stores", goods.Done(false), [new(Put(Upland.Way(Stores.X, Stores.Y), .12f), Vector4.One)]); yield return .6f; for (int i = 0; i < 2; i++) { int kind = i; _still.Add($"flag-{i}", Flag(i).Done(false), [.. Flags.Where((_, n) => n % 2 == kind).Select(f => new Instance(Put(Upland.Way(f.X, f.Z), .15f * f.X), Vector4.One))]); } yield return .65f;
        _still.Add("line", Line().Done(false), [new(Put(Upland.Way(19, -48), 1.35f), Vector4.One)]); yield return .7f; foreach (float part in MantisProject.Planes.Ready(PlaneLook.Whole)) yield return .7f + part * .3f; _ready = true;
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (!_ready || sight.Eye.Z < -330) return; _still.AppendTo(scene); foreach (var (at, yaw) in Parked) MantisProject.Planes.Draw(scene, MantisProject.Planes.Standing(Upland.Way(at.X, at.Y), yaw), PlaneLook.Whole, eye: sight.Eye);
    }
}
