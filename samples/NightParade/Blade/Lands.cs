using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>What the strokes on the ground are painted with: the glow of a fire, water, wind or frost.</summary>
internal enum Tone { Fire, Water, Wind, Frost }

/// <summary>
/// Where the blow lands that is on its way, and how far it reaches. Whoever stands outside is not touched, and the same numbers decide both. It is a part of a circle in front of somebody, or a lane.
/// It is painted on the ground in few strokes: the edge is there at once, and a second row runs toward it and arrives with the blow. See <see cref="Foe.Marks"/>.
/// </summary>
/// <param name="Half">Half the angle of the part of the circle. Pi is a whole one.</param>
/// <param name="Broad">Half the width of the lane, or 0 when it is a part of a circle.</param>
/// <param name="In">In how many ticks the blow is there.</param>
/// <param name="Of">How many ticks it takes from the first sign.</param>
/// <param name="Stays">For how many ticks one must not step into it afterwards.</param>
internal readonly record struct Lands(Vector3 From, Vector3 Way, float Reach, float Half, float Broad, int In, int Of, int Stays, Tone Tone)
{
    public static Lands Fan(Vector3 from, Vector3 way, float reach, float cos, int in_, int of, Tone tone, int stays = 0) => new(from, way, reach, MathF.Acos(cos), 0, in_, of, stays, tone);
    public static Lands Ring(Vector3 at, float reach, int in_, int of, Tone tone, int stays = 0) => new(at, Vector3.UnitZ, reach, MathF.PI, 0, in_, of, stays, tone);
    public static Lands Lane(Vector3 from, Vector3 to, float broad, int in_, int of, Tone tone, int stays = 0) => new(from, Unit(Flat(to - from)), Length(Flat(to - from)), 0, broad, in_, of, stays, tone);

    /// <summary>How far a point is outside of it, or less than 0 within, and the shortest way out.</summary>
    public (float Out, Vector3 Way) Leave(Vector3 p)
    {
        var to = Flat(p - From); var side = Right(Way); float x = Dot(to, side), z = Dot(to, Way);
        if (Broad > 0) { if (z < 0 || z > Reach) return (MathF.Max(-z, z - Reach), Way); return (MathF.Abs(x) - Broad, Scale(side, x < 0 ? -1 : 1)); }
        float far = Length(to), over = far - Reach; var out_ = far > .05f ? Unit(to) : Way; if (Half > 3) return (over, out_);
        float off = MathF.Abs(MathF.Atan2(x, z)) - Half, beside = off > MathF.PI / 2 ? far : far * MathF.Sin(off); if (off > 0) return (beside, out_); float s = x < 0 ? -1 : 1; return over > beside ? (over, out_) : (beside, Unit(Scale(side, s * MathF.Cos(Half)) - Scale(Way, MathF.Sin(Half))));
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Mesh[] Strokes_ = [Paint.Drawn(new(.96f, .50f, .14f, 1), new(.30f, .095f, .014f)), Paint.Drawn(new(.80f, .92f, .96f, 1), new(.055f, .080f, .090f)), Paint.Drawn(new(.90f, .88f, .74f, 1), new(.075f, .070f, .050f)), Paint.Drawn(new(.20f, .50f, .82f, 1), new(.012f, .050f, .105f))];
    /// <summary>For the loading bar.</summary>
    public static IEnumerable<Mesh> Meshes => Strokes_;
    private static float Any(int i, int k) => Maker.Dice(i, 5200 + (uint)k);

    public void Draw(Canvas canvas)
    {
        float left = In - canvas.Blend, gone = -left - Stays; if (gone >= Dries || !canvas.Sees(From, Reach + 1, 60)) return; var me = this; var all = new List<Instance>(); float shown = Math.Clamp((Of - left) / 14, 0, 1), dry = Math.Clamp(gone / Dries, 0, 1), near = Math.Clamp(1 - left / 10, 0, 1) * (1 - dry), k = Math.Clamp((Of - left) / Of, 0, 1);
        // Water is painted on its surface: its height is the height of From.
        float Lies(Vector3 q) => me.Tone == Tone.Water ? MathF.Max(Ground.Floor(q), me.From.Y) : Ground.Floor(q);
        // A lane that comes out of the air is a slope of wind: from whoever flies down to the ground before you, and on along it. So one sees it as well with the eyes on them.
        float high = Broad > 0 ? From.Y - Lies(From) : 0, falls = MathF.Max(1, Reach - 4.6f); float Air(Vector3 p) => high < 1 ? 0 : me.From.Y * MathF.Max(0, 1 - Dot(p - me.From, me.Way) / falls) + Lies(p) * MathF.Min(1, Dot(p - me.From, me.Way) / falls) - Lies(p);
        // A stroke along a way on the ground. It lies as the ground lies.
        void Pull(int i, Vector3 p, Vector3 along, float long_, float wide)
        {
            if (wide < .008f) return; if (Air(p) is > .05f and var air) { var on = new Vector3(p.X, Lies(p) + air, p.Z); var to = p + along * .3f; along = Vector3.Normalize(new Vector3(to.X, Lies(to) + Air(to), to.Z) - on); var seen = canvas.Eye - on; float thin = Math.Clamp(1.15f - Dot(p - me.From, me.Way) / falls, 0, 1); all.Add(new(Paint.Facing(on, Vector3.Normalize(seen), along, wide * (.62f - .40f * thin) * Math.Clamp(seen.Length() / 4, .35f, 1), long_ * 1.3f), Vector4.One)); return; }
            var up = Vector3.Normalize(new(Lies(new(p.X - .3f, p.Y, p.Z)) - Lies(new(p.X + .3f, p.Y, p.Z)), .6f, Lies(new(p.X, p.Y, p.Z - .3f)) - Lies(new(p.X, p.Y, p.Z + .3f)))); all.Add(new(Paint.Facing(new(p.X, Lies(p) + .045f + .004f * (i % 5), p.Z), up, along, wide, long_), Vector4.One));
        }
        // One line of dabs along a curve from 0 to 1. The brush is set down in the middle, and it runs dry here and there.
        void Line(int seed, float metres, Func<float, Vector3> at, float wide, float grown, float gaps)
        {
            int many = Math.Max(3, (int)(metres / .46f)); for (int i = 0; i < many; i++)
            {
                float t = (i + .5f + .3f * (Any(seed + i, 1) - .5f)) / many; if (Any(seed + i, 2) < gaps || MathF.Abs(t - .5f) * 2 > grown + .001f) continue; var p = at(t); var along = Flat(at(MathF.Min(1, t + .02f)) - at(MathF.Max(0, t - .02f))); if (along.LengthSquared() < 1e-8f) continue; along = Vector3.Normalize(along); var side = new Vector3(along.Z, 0, -along.X);
                Pull(seed + i, p + side * (.09f * (Any(seed + i, 3) - .5f)), Vector3.Normalize(along + side * (.34f * (Any(seed + i, 4) - .5f))), metres / many * (1.15f + .5f * Any(seed + i, 5)), wide * (.65f + .7f * Any(seed + i, 6)));
            }
        }
        var right = Right(Way); Vector3 On(float a, float r) => me.From + right * (MathF.Sin(a) * r) + me.Way * (MathF.Cos(a) * r); float edge = (.115f + .055f * near) * (1 - dry), runs = .075f * (1 - dry) * MathF.Min(1, k * 4); float at_ = k * k * (3 - 2 * k);
        if (Broad > 0)
        {
            for (int s = -1; s <= 1; s += 2) { int o = s; Line(100 + 60 * s, Reach, t => me.From + me.Way * (t * me.Reach) + right * (o * me.Broad), edge, shown, high > 1 ? .30f : .10f); }
            // Out of the air come single pulls of wind that run down the slope, faster the nearer the blow is.
            if (high > 1) { for (int i = 0; i < 9 && left > 0; i++) { float t = Any(i, 21) + at_ * 1.6f; t -= MathF.Floor(t); var p = me.From + me.Way * (t * me.Reach) + right * ((Any(i, 22) - .5f) * 1.7f * me.Broad); Pull(700 + i, p, me.Way, .9f + .7f * Any(i, 23), runs * 1.5f * MathF.Sin(t * MathF.PI)); } }
            else for (int j = 0; j < 3; j++) { float z = Reach * at_ - j * .5f; if (z > 0 && left > 0) Line(300 + 20 * j, Broad * 1.7f, t => me.From + me.Way * (z - MathF.Abs(t - .5f) * .8f) + right * ((t - .5f) * 1.7f * me.Broad), runs, 1, .1f); }
        }
        else
        {
            Line(100, 2 * Half * Reach, t => On((t * 2 - 1) * me.Half, me.Reach), edge, shown, .08f);
            if (Half < 3) for (int s = -1; s <= 1; s += 2) { int o = s; float from = MathF.Min(.8f, Reach * .3f); Line(400 + 40 * s, Reach - from, t => On(o * me.Half, from + t * (me.Reach - from)), edge * .8f, shown, .15f); }
            if (left > 0) for (int j = 0; j < 2; j++) { float r = Reach * at_ - j * .28f; if (r > .35f) Line(600 + 80 * j, 2 * Half * r * .92f, t => On((t * 2 - 1) * me.Half * .92f, r), runs * (1 - .4f * j), 1, .22f + .2f * j); }
        }
        if (all.Count > 0) canvas.Scene.Batches.Add(new(Strokes_[(int)Tone], [.. all]) { Id = "lands", Passes = RenderPass.Color });
    }
    private const float Dries = 9;
}
