using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Homes;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>What lies about in the fight with Satori, as a picture: green bamboo, boughs with their load, snow that comes down. And how a tested player fights.</summary>
internal static class SatoriFight
{
    // ---------------------------------------------------------------- the picture

    private static readonly House Canes = new("satori-bamboo", (m, _, _) =>
    {
        for (int i = 0; i < 3; i++) { float a = -.5f + i * .45f; var o = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); m.Tube(Looks.Green, [o * .52f + new Vector3(0, .05f, 0), o * .25f + new Vector3(0, .12f, 0), o * -.02f + new Vector3(0, .19f + .02f * i, 0)], t => .021f + .004f * MathF.Pow(MathF.Abs(MathF.Sin(t * 9.4f + i)), 12), null, 12, null, i, true); }
    }, .8f);
    private static readonly Mesh White = Heap(), Crumb = Heap(8, 5), Spark = Solid.Box(new(1)).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(9, 3.6f, .7f)));
    // Wet snow as it lies on a branch: round above, torn below, and no two sides alike.
    private static Mesh Heap(int n = 22, int m = 14)
    {
        var v = new List<Vertex>(); var ix = new List<uint>(); Vector3 At(int i, int k) { float a = i % n * MathF.Tau / n, t = k * MathF.PI / m; var d = new Vector3(MathF.Sin(t) * MathF.Cos(a), MathF.Cos(t), MathF.Sin(t) * MathF.Sin(a)); float r = .82f + .30f * Maker.Wave(d.X * 1.7f, d.Z * 1.7f + d.Y, 871) + .12f * Maker.Wave(d.X * 5, d.Z * 5 + d.Y * 3, 872); d *= r; if (d.Y < 0) d.Y *= .45f; return d; }
        for (int k = 0; k <= m; k++) for (int i = 0; i <= n; i++) { var p = At(i, k); var x = At(i + 1, k) - At(i + n - 1, k); var y = At(i, Math.Min(m, k + 1)) - At(i, Math.Max(0, k - 1)); var o = Vector3.Cross(y, x); o = o.LengthSquared() < 1e-9f ? Vector3.UnitY * (k == 0 ? 1 : -1) : Vector3.Normalize(o); if (Vector3.Dot(o, p) < 0) o = -o; v.Add(new(p, o, Vector4.One, default)); }
        for (int k = 0; k < m; k++) for (int i = 0; i < n; i++) { int q = k * (n + 1) + i; foreach (int c in (int[])[q, q + 1, q + n + 1, q + 1, q + n + 2, q + n + 1]) ix.Add((uint)c); }
        return new([.. v], [.. ix]) { Material = new PbrMaterial(new(.80f, .84f, .90f, 1), 0, .85f) };
    }
    /// <summary>Five low boughs of a fir that hang under their load. X and Z go out from the trunk.</summary>
    private static Vector3 Along(int bough, float t) { float a = bough * 1.2566f + .4f * D(bough, 200), l = 1.5f + .7f * D(bough, 201); return new(MathF.Cos(a) * l * t, 3.35f + .45f * D(bough, 202) + .18f * t - .62f * t * t, MathF.Sin(a) * l * t); }
    private static readonly House Limbs = new("satori-boughs", (m, fine, _) =>
    {
        for (int b = 0; b < 5; b++)
        {
            m.Tube(Looks.Cedar, [.. Enumerable.Range(0, 7).Select(i => Along(b, i / 6f))], t => .046f * (1 - .8f * t), new(.45f, .38f, .32f), 8, null, b, true); var side = Vector3.Normalize(Vector3.Cross(Along(b, 1) - Along(b, .6f), Vector3.UnitY));
            for (int i = 0; i < 190; i++) { float t = .18f + .82f * D(i, b + 210), s = i % 2 * 2 - 1; var p = Along(b, t); var way = Vector3.Normalize(side * s * (.9f + .3f * D(i, b + 220)) + (Along(b, 1) - Along(b, 0)) * .28f + new Vector3(0, -.45f * D(i, b + 230), 0)); float l = (.20f + .30f * D(i, b + 240)) * (1.15f - .6f * t); m.Stalk(Looks.Leafy, p, p + way * l, .013f, new Vector3(.45f, .60f, .42f) * (.6f + .6f * D(i, b + 250))); }
        }
    }, 3);
    private static float D(int a, int b) => SeededNoise.At(a, b, 861);

    /// <summary>What is left of a flame when Satori stands beside it, from 1 down to a tenth. It lies flat, as the fire did.</summary>
    /// <summary>After the silence of its last blow the night opens, and one sees who sits there.</summary>
    private static float Seen(Satori it, float blend) => it.Mood == Hears.Kneels ? Easing.Smooth(Math.Clamp((it.Ticks + blend - Satori.Kindles + 20) / 70, 0, 1)) * 1.25f : 0;
    public static float Cowers(Canvas canvas, ProjectGame w, Vector3 lamp) => Fireside.Of(w).It is { Here: true } it ? .06f + .94f * Easing.Smooth(Math.Clamp((Vector3.Distance(it.Feet with { Y = lamp.Y }, lamp) - .7f) / 4.3f, 0, 1)) : 1;

    /// <summary>White hair needs a fraction of the light that dark hair needs, and in the dark even less.</summary>
    public static float Pale(ProjectGame w) => Fireside.Of(w).It is { Here: true } it ? .45f - .33f * it.Late : 1;

    public static void Draw(Canvas canvas, ProjectGame w, Satori it)
    {
        // The eye would make a bright day of an evening in the snow. Here it stays evening.
        if (it.Late > 0 && canvas.Scene.HdrExposure is { } stops) canvas.Scene.HdrExposure = stops - 2.1f * MathF.Min(1, it.Late * 1.8f) * (1 - Seen(it, canvas.Blend));
        if (it.Bamboo != null) Canes.Draw(canvas, Matrix4x4.CreateTranslation(Charcoal.Fire)); else if (it is { Stock: > 0, Dark: false }) Canes.Draw(canvas, Matrix4x4.CreateRotationY(1.9f) * Matrix4x4.CreateTranslation(Charcoal.On(-1.15f, .35f, -.03f)));
        var snow = new List<Instance>(); var crumbs = new List<Instance>(); void Bit(Vector3 at, Vector3 size, float turn, float tip) => crumbs.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateRotationX(tip) * Matrix4x4.CreateTranslation(at), Vector4.One)); void Lump(Vector3 at, Vector3 size, float turn = 0) => snow.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), Vector4.One));
        for (int k = 0; k < it.Boughs.Count; k++)
        {
            var bough = it.Boughs[k]; float fell = bough.Fell < 0 ? -1 : (bough.Fell + canvas.Blend) / 60;
            var turn = Matrix4x4.CreateRotationY(k * 1.9f); var drift = bough.Onto - bough.At with { Y = bough.Onto.Y }; if (drift.Length() > 1.5f) drift *= 1.5f / drift.Length(); Limbs.Draw(canvas, turn * Matrix4x4.CreateTranslation(bough.At));
            for (int i = 0; i < 25; i++)
            {
                // It lies along the boughs in lumps that grow into each other, and slides off from the tips inward.
                int on = i / 5; float along = .26f + .16f * (i % 5) + .05f * D(i, k), late = .16f * (1 - along) + .05f * D(i, k + 30); var p = Along(on, along) + new Vector3(0, .07f, 0); var at = bough.At + Vector3.Transform(p, turn); float a = -MathF.Atan2(p.Z, p.X) + k * 1.9f, wide = 1.15f - .55f * along;
                var size = new Vector3(.27f + .08f * D(i, k + 90), .115f + .06f * D(i, k + 120), (.23f + .09f * D(i, k + 150)) * wide); float t = fell - late;
                if (t <= 0) { Lump(at, size, a); continue; }
                // On the way down it breaks: a few slabs, many crumbs, and a veil that stays behind.
                for (int j = 0; j < 34; j++)
                {
                    bool slab = j < 2; int o = i * 34 + j; var off = new Vector3(D(o, 311) - .5f, D(o, 312) - .5f, D(o, 313) - .5f); float lag = slab ? .03f * j : .16f * D(o, 314), q = MathF.Max(0, t - lag), y = p.Y + off.Y * .16f - (slab ? 5.6f : 4.6f) * q * q; var side = off with { Y = 0 } * (.34f + (slab ? .35f : .9f) * MathF.Min(q, .9f));
                    var bit = slab ? size * new Vector3(.50f - .16f * j, .80f - .2f * j, .55f) * (1 - .45f * MathF.Min(1, q)) : new Vector3(.012f + .050f * D(o, 315) * D(o, 316) * D(o, 318)); var spot = at + side + drift * MathF.Min(1, q / .75f);
                    if (y > .06f) { if (slab && q < .25f) Lump(spot with { Y = bough.At.Y + y }, bit, a); else Bit(spot with { Y = bough.At.Y + y }, bit * new Vector3(1, slab ? 1.1f : 1 + 3.2f * MathF.Min(q, .9f), 1), a + j, slab ? 3 * q * (D(o, 317) - .5f) : .16f * (D(o, 317) - .5f)); }
                    else Bit(Ground.On(spot, slab ? 0 : .01f), slab ? bit * new Vector3(1.6f, .55f, 1.6f) : bit, a + j, 0);
                }
            }
            // The veil that hangs where it came through the air.
            if (fell is > .05f and < 3) for (int i = 0; i < 320; i++) { float born = .75f * D(i, 401), t = fell - born; if (t < 0 || t > 1.9f) continue; float a = i * 2.4f, r = 1.9f * MathF.Sqrt(D(i, 402)) + .12f * t; Bit(bough.At + drift * born / .75f + new Vector3(MathF.Cos(a) * r, 3.2f - 5.2f * born * born - .55f * t, MathF.Sin(a) * r), new((.005f + .013f * D(i, 403)) * (1 - t / 1.9f)), i, 0); }
            // Powder stands in the air where it has come down.
            if (fell is > .7f and < 2.6f) for (int i = 0; i < 260; i++) { float t = fell - .7f, a = i * 2.4f, out_ = (.5f + 2.6f * D(i, 7)) * (1 - MathF.Exp(-2.4f * t)), s = (.006f + .022f * D(i, 8) * D(i, 10)) * (1 - t / 1.9f); Bit(bough.At + drift + new Vector3(MathF.Cos(a) * out_, .1f + 1.5f * D(i, 9) * (1 - MathF.Exp(-3 * t)) - .3f * t, MathF.Sin(a) * out_), new(s), i, 0); }
        }
        if (it.Carries) { var hands = it.Feet + Scale(it.Ahead, .50f) + new Vector3(0, .74f, 0); Lump(hands, new(.17f, .10f, .14f)); Lump(hands + new Vector3(.05f, .07f, .02f), new(.10f, .07f, .09f)); }
        float dark = (w.Tick - it.Doused + canvas.Blend) / 60; if (it.Dark) for (int i = 0; i < 7; i++) { float a = i * .9f; Lump(Charcoal.Fire + new Vector3(MathF.Cos(a) * .16f * (i % 3), .07f + .04f * D(i, 3), MathF.Sin(a) * .16f * (i % 3)), new Vector3(.15f, .06f, .13f) * Math.Clamp(dark * 8, .01f, 1), a); }
        if (snow.Count > 0) canvas.Scene.Batches.Add(new(White, [.. snow])); if (crumbs.Count > 0) canvas.Scene.Batches.Add(new(Crumb, [.. crumbs]));
        // Splinters and sparks out of the fire.
        float burst = (w.Tick - it.Burst + canvas.Blend) / 60; if (burst is >= 0 and < 1.4f)
        {
            canvas.Lights.Add(LocalLight.Point(Charcoal.Fire + new Vector3(0, .6f, 0), new Vector3(1, .55f, .2f) * 7 * MathF.Exp(-9 * burst), 14));
            var all = new Instance[70]; for (int i = 0; i < 70; i++) { float a = i * 2.4f, up = 1.2f + 3.2f * D(i, 1), out_ = .6f + 3.4f * D(i, 2), life = .4f + 1.0f * D(i, 4), t = MathF.Min(burst, life); all[i] = new(Matrix4x4.CreateScale(burst > life ? 1e-5f : .006f, burst > life ? 1e-5f : .022f, .006f) * Matrix4x4.CreateRotationZ(a) * Matrix4x4.CreateTranslation(Charcoal.Fire + new Vector3(MathF.Cos(a) * out_ * t, .15f + up * t - 3.2f * t * t, MathF.Sin(a) * out_ * t)), Vector4.One); }
            canvas.Scene.Batches.Add(new(Spark, all) { Passes = RenderPass.Color });
        }
    }

    // ---------------------------------------------------------------- the pilot

    /// <summary>How the tested player thinks: 0 lays accidents and looks away, 1 stares at what he has laid, 2 only cuts.</summary>
    internal static int Mind;

    public static PlayerCommand Guide(ProjectGame w, Fireside.Now n, Satori it, SeededRandom random, float skill)
    {
        var h = w.Hunter; if (n.Wait > 0) n.Wait--; float far = Far(it.Feet, h.Feet); PlayerCommand Press(PlayerButtons b, int wait = 24) { n.Wait = wait; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c, double share = .16) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * share, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * share, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to, bool run = false) { n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 40 : -40; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: run ? Sprint : None)); }
        // Somewhere, with the eyes on the beast.
        PlayerCommand Drift(Vector3 to) { var way = Scale(Unit(Flat(to - h.Feet)), .98f); return Look(it.Heart, new(MoveX: Dot(way, Right(h.Ahead)), MoveY: Dot(way, h.Ahead))); }
        if (it.Mood == Hears.Kneels)
        {
            if (n.Wish == Verdict.None) n.Wish = w.Wishes(random);
            if (it.Ticks < 120) return Look(it.Heart, default, .06); if (far > 1.3f) return Walk(it.Feet); if (n.Wish == Verdict.Bound) return Look(h.Eyes - Unit(Flat(it.Feet - h.Feet)), new(Held: Reload)); return Look(it.Heart, n.Wait > 0 ? default : Press(n.Wish == Verdict.Settled ? Interact : Fire));
        }
        if (it.Mood != n.Last) { n.Last = it.Mood; n.Answer = random.Value() < skill ? 1 : random.Chance(.5f) ? 2 : 0; }
        if (it.Mood == Hears.Strikes && it.Ticks < 50) return n.Answer == 1 ? Look(it.Heart, new(Held: it.Ticks >= 36 ? Aim : None), .3) : n.Answer == 2 ? Look(it.Heart, new(MoveY: -1, Held: it.Ticks == 38 ? Jump : None, Pressed: it.Ticks == 38 ? Jump : None)) : Look(it.Heart, default);
        PlayerCommand Swing() { if (far > 1.35f) return Walk(it.Feet, far > 3); double side = n.Cuts % 3 == 0 ? .5 : n.Cuts % 3 == 1 ? -.5 : 0; if (h.Act == Act.Ready || h.Act == Act.Recover && h.Ticks == 4) { n.Cuts++; return Look(it.Heart, new(MoveX: side, Held: Fire, Pressed: Fire), .25); } return Look(it.Heart, new(MoveY: far > 1 ? .4 : 0), .25); }
        if (it.Open) return it.Ticks > 12 + (1 - skill) * 40 ? Swing() : Look(it.Heart, default);
        if (Mind == 2) return far < 2.6f && h.Guard > 30 ? Swing() : Look(it.Heart, new(MoveY: far > 2.2f ? .8 : 0));
        if (Mind == 0 && w.Offer?.Id != "kiln.open" && Repairs.AtKiln(w).Any() && it.Dark) return Far(h.Feet, Charcoal.On(2.35f, .75f)) > .5f ? Walk(Charcoal.On(2.35f, .75f), far > 3) : Look(Repairs.Mouth, default); if (Mind == 0 && w.Offer?.Id == "kiln.open" && it.Dark) return Look(Repairs.Mouth, n.Wait == 0 ? Press(Interact) : default);
        if (Mind == 0 && Repairs.Loud(w)) return h.Guard > 30 ? Swing() : Look(it.Heart, new(MoveY: far > 2.6f ? .7 : 0));
        bool stares = Mind == 1 || random.Chance((1 - skill) * .004f) && n.Plan < 0; if (stares && Mind != 1) n.Plan = 70; if (n.Plan > 0) { n.Plan--; if (n.Plan == 0) n.Plan = -1; }
        if (!it.Dark && it.Bamboo is { } laid) return Mind == 1 || n.Plan > 0 ? Look(laid.At + new Vector3(0, .1f, 0), default) : Far(h.Feet, laid.At) > 2.2f ? Drift(laid.At) : Look(it.Heart, default);
        if (it is { Dark: false, Stock: > 0 }) return Far(h.Feet, Charcoal.Fire) > 1.7f ? Walk(Charcoal.Fire) : Look(Charcoal.Fire + new Vector3(0, .15f, 0), w.Offer?.Id == "satori.bamboo" && n.Wait == 0 ? Press(Interact) : default);
        // A tree with a load on it, and a cut that goes past the beast into the trunk.
        if (it.Boughs.Where(b => b.Fell < 0 && b.Fuse < 0 && !b.Known).OrderBy(b => Far(b.At, h.Feet)).FirstOrDefault() is { } tree)
        {
            if (Mind == 1 && Far(tree.At, h.Feet) < 3) return Look(tree.At + new Vector3(0, 4, 0), default);
            if (Far(tree.At, h.Feet) > 1.45f) return Walk(tree.At, far > 4); var on = Unit(Flat(it.Feet - h.Feet)); if (Dot(on, Unit(Flat(tree.At - h.Feet))) > .12f && far < 2.8f && Dot(on, h.Ahead) > .75f && h.Act == Act.Ready && n.Wait == 0) { n.Wait = 90; n.Cuts++; return Look(it.Heart, new(MoveX: n.Cuts % 2 == 0 ? .5 : -.5, Held: Fire, Pressed: Fire)); }
            // It goes round you. Go round the trunk.
            return Dot(on, Unit(Flat(tree.At - h.Feet))) > .12f ? Look(it.Heart, default) : Look(it.Heart, new(MoveX: n.Cuts % 2 == 0 ? .7 : -.7));
        }
        return far < 2.6f && h.Guard > 40 && random.Chance(.02f) ? Swing() : Look(it.Heart, new(MoveY: far > 2.6f ? .7 : 0));
    }
}
