using System.Numerics;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The hall of the monastery of the long wind: a room of five bays under a roof of bark that weighs more than all the rest, a veranda around it, and a ridge as broad as a bench.
/// Somebody sits up there, so the ridge has a cushion. X runs along the front and Z out of it into the yard, in metres from the middle of the yard.
/// </summary>
internal static class LongHall
{
    /// <summary>The height of the floor, half the length of the room, and where its front, its back and its middle are.</summary>
    public const float F = .85f, X = 8.1f, Front = -14.4f, Back = -23.6f, M = -19, Out = 1.5f;
    private const float Bay = 3.24f, Post = 5.10f, Wide = 11.4f, Deep = 7.9f, G = 7.2f, Eave = 5.10f, Peak = 6.85f, Thick = .38f;
    /// <summary>The top of the ridge, where one can walk, and half of its length.</summary>
    public const float Ridge = Eave + Peak + .40f, Along = G - .25f;
    /// <summary>Where a ladder leans against the eaves behind the hall. From there another one lies on the bark up to the ridge.</summary>
    public static readonly Vector3 Up = new(6.2f, 0, M - Deep - 1.35f);
    private static float Dice(int k) => Maker.Dice(k, 2610);

    private static readonly Look Wood = new("cedar", new Wear(.5f, .4f, .10f) { Uneven = 1, Tint = new(.46f, .40f, .35f, .6f) }, .9f), Shade = new("cedar", new Wear(.5f, .1f) { Tint = new(.27f, .23f, .20f, .6f) }), Bark = new("cedar", new Wear(.5f, .1f, .40f) { Uneven = 1, Relief = 1.4f, Tint = new(.42f, .36f, .31f, .5f) }),
        Deck = new("floor", new Wear(.35f, .7f) { Uneven = .8f, Tint = new(.74f, .66f, .58f, .8f) }), Gilt = new("brass", new Wear(.6f, .3f) { Tint = new(.62f, .52f, .36f, 1) });

    // ---------------------------------------------------------------- the roof

    /// <summary>It hangs like a cloth, flat at the eaves and steep above. The last step before the ridge, an arm's length and a half, is so gentle that one can stand on it.</summary>
    private static float Rise(float d) { float hang = Eave + 6.35f / .81f * d * (.45f + .55f * d / .81f), stand = Eave + Peak - .62f * (1 - d) / .19f, near = Math.Clamp(.5f + .5f * (stand - hang) / .5f, 0, 1); return float.Lerp(stand, hang, near) - .125f * near * (1 - near) * 2; }
    /// <summary>How high the roof is over a place of the yard, or nothing beside it. The ridge counts as well.</summary>
    public static float? Over(float x, float z)
    {
        float off = Abs(z - M), side = Abs(x); if (off < .47f && side < Along) return Ridge; float d = 1 - off / Deep; if (side > G) d = Min(d, .5f * (Wide - side) / (Wide - G)); return d < 0 ? null : Rise(d);
    }
    private static float Half(float d) => d < .5f ? float.Lerp(Wide, G, d * 2) : G;
    private static float Lift(float t, float d) => d < .5f ? .46f * Pow(Abs(t), 5) * (1 - 2 * d) * (1 - 2 * d) : 0;
    /// <summary>A place on the roof. The long sides go up to the ridge, the short ones end under the gables. T runs from -1 to 1 along the eaves and d from there to the top.</summary>
    public static Vector3 Cover(int side, float t, float d)
    {
        int s = side % 2 == 0 ? 1 : -1; float off = Deep * (1 - d); if (side < 2) return new(t * Half(d), Rise(d) + Lift(t, d), M + s * off);
        return new(s * (d < .5f ? Half(d) : G - (d - .5f) * 8.4f), Rise(d) + Lift(t, d), M + t * off);
    }
    private static float Cut(float x) => x - Floor(x);

    private static void Roof(Maker m, Maker fine)
    {
        m.Spare = true;
        for (int side = 0; side < 4; side++)
        {
            int q = side; bool long_ = side < 2; int s = side % 2 == 0 ? 1 : -1; float top = long_ ? 1 : .575f, half = long_ ? Wide : Deep, run = long_ ? 9.3f : 6; var flat = long_ ? new Vector3(0, 0, s) : new Vector3(s, 0, 0); var out_ = flat + Vector3.UnitY;
            // Slabs of bark as long as a person, each with a tone and a torn foot of its own, and dark below where one lies on the next. Moss stays where the sun does not come.
            int beds = long_ ? 13 : 8; float bed = top / beds; bool north = q == 0 || q == 2;
            Vector4 Tone(int k, float u, float v) { float old = .5f + .5f * Maker.Wave(u * 6 + q * 5, v * 5, 2622), dice = Dice(k * 7 + q); var tone = Vector3.Lerp(new(.86f, .79f, .72f), north ? new(.60f, .74f, .40f) : new(.70f, .70f, .52f), old * old * (north ? 1 : .6f)); if (dice > .86f) tone = Vector3.Lerp(tone, new(1.05f, .84f, .62f), .7f); return new(tone * (.62f + .60f * Dice(k * 3 + q + 50)), .3f + .7f * old); }
            m.Sheet(Bark, (u, v) => Cover(q, u * 2 - 1, v * top) + new Vector3(0, .004f, 0), long_ ? 26 : 16, beds, out_, (u, v) => new((u * 2 - 1) * half, (1 - v) * run), (u, v) => new Vector4(.34f, .30f, .32f, .4f));
            for (int j = 0; j < beds; j++)
            {
                float low = j * bed, wide = (float)Math.Round(2 * (low < .5f ? long_ ? Half(low) : Deep * (1 - low) : half) / 1.25f); int slabs = Math.Max(3, (int)wide); if (m.Coarse) slabs = Math.Max(2, slabs / 2);
                for (int i = 0; i <= slabs; i++)
                {
                    // Every second row begins with half a slab.
                    int k = j * 40 + i; float half_ = j % 2 * .5f, u0 = Math.Clamp((i - half_ + .10f * (Dice(k + 200 + q) - .5f)) / slabs, 0, 1), u1 = Math.Clamp((i + 1 - half_ + .10f * (Dice(k + 201 + q) - .5f)) / slabs - .012f, 0, 1); if (u1 - u0 < .01f) continue;
                    float l = low - (j == 0 ? 0 : bed * (.06f + .24f * Dice(k + 300 + q))), r = low - (j == 0 ? 0 : bed * (.06f + .24f * Dice(k + 400 + q))), thick = .050f + .030f * Dice(k + 500 + q), high = Min(top, low + bed * 1.04f); var tone = Tone(k, (u0 + u1) / 2, low);
                    m.Sheet(Bark, (u, v) => { float w = Max(0, v * 3 - 1) / 2, d = float.Lerp(float.Lerp(l, r, u), high, w); return Cover(q, float.Lerp(u0, u1, u) * 2 - 1, Max(0, d)) + new Vector3(0, v < .32f ? v * 3 * thick : thick * (1 - .8f * w), 0) - flat * (v < .1f ? .015f : 0); }, m.Coarse ? 3 : 2, m.Coarse ? 9 : 3, out_, (u, v) => new((float.Lerp(u0, u1, u) * 2 - 1) * half + k * .37f, (1 - low - v * bed) * run), (_, v) => v < .3f ? tone with { X = tone.X * .5f, Y = tone.Y * .46f, Z = tone.Z * .5f } : tone);
                }
            }
            // The edge: as thick as an arm is long to the elbow, cut clean, in many layers.
            m.Sheet(Looks.Ends, (u, v) => { bool tucked = v < .01f; float w = Math.Clamp((v * 8 - 1) / 7, 0, 1); return Cover(q, u * 2 - 1, 0) + new Vector3(0, tucked ? .05f : .03f - w * Thick, 0) - flat * (tucked ? .08f : .11f * w * w); }, long_ ? 52 : 32, 8, flat, (u, v) => new((u * 2 - 1) * half, v * Thick), (u, v) => new(new Vector3(.70f, .58f, .47f) * (v < .2f ? 1 : .62f + .38f * Cut(v * 7)), 1));
            m.Sheet(Shade, (u, v) => { var p = Cover(q, u * 2 - 1, .012f + v * .50f); return p - new Vector3(0, Thick - .05f, 0); }, long_ ? 30 : 20, 10, -out_, (u, v) => new((u * 2 - 1) * half, v * 4), (_, v) => new(Vector3.One * (1.05f - .35f * v), 1));
            // Rafters in one row, close to each other. Their ends are what one sees of a temple from below.
            m.Across = true; int many = (int)(half * 2 / .40f); for (int i = 0; i <= many; i++)
            {
                float a = (i / (float)many * 2 - 1) * (half - .16f), inner = long_ ? G : Deep * .5f, end = Abs(a) > inner ? .5f * (half - Abs(a)) / (half - inner) : .47f; end = Min(end, .47f); if (end < .05f) continue;
                Vector3 At(float d) { float w = long_ ? Half(d) : Deep * (1 - d); return Cover(q, Math.Clamp(a / w, -1, 1), d) - new Vector3(0, Thick + .045f, 0); }
                m.Timber(Shade, At(.022f), At(end * .55f), .085f, .11f, long_ ? Vector3.UnitX : Vector3.UnitZ, new(1.45f, 1.32f, 1.18f), .0015f); m.Timber(Shade, At(end * .55f), At(end), .085f, .11f, long_ ? Vector3.UnitX : Vector3.UnitZ, new(1.2f, 1.1f, 1), 0);
                m.Timber(Looks.Lime, At(.022f) + flat * .004f, At(.022f) + flat * .010f, .074f, .098f, long_ ? Vector3.UnitX : Vector3.UnitZ, new(.92f, .86f, .74f), 0);
            }
            m.Across = false; foreach (float d in (float[])[.045f, .235f]) for (int i = 0; i < 8; i++) { Vector3 P(int k) => Cover(q, k / 4f - 1, d) - new Vector3(0, Thick + .13f, 0); m.Timber(Shade, P(i), P(i + 1), .09f, .06f, Vector3.UnitY, new(1.4f, 1.28f, 1.15f), .001f); }
        }
        // A round bar along the eaves holds the snow, and whoever slips. At the back lies the ladder of those who mend the bark.
        for (int side = 0; side < 4; side++) { int q = side; for (int i = 0; i < 6; i++) m.Log(Wood, Cover(q, i / 3f - 1, .062f) + new Vector3(0, .22f, 0), Cover(q, (i + 1) / 3f - 1, .062f) + new Vector3(0, .22f, 0), .062f, .058f, default, new(.9f, .84f, .76f), .03f, 9); for (int i = 0; i < 12; i++) { var p = Cover(q, (i + .5f) / 6 - 1, .062f); m.Timber(Looks.Iron, p - new Vector3(0, .02f, 0), p + new Vector3(0, .20f, 0), .05f, .016f, Vector3.UnitX, null, .001f); } }
        foreach (float o in (float[])[-.24f, .24f]) for (int i = 0; i < 9; i++) { Vector3 P(float t) { float dd = float.Lerp(.02f, .93f, t); var p = Cover(1, (Up.X + o) / Half(dd), dd); return p + new Vector3(0, .12f, -.05f); } m.Bamboo(Looks.Bamboo, P(i / 9f), P((i + 1) / 9f), .034f, new(.9f, .85f, .75f), 8); }
        for (int i = 0; i < 26; i++) { float dd = float.Lerp(.04f, .92f, i / 25f); var p = Cover(1, Up.X / Half(dd), dd) + new Vector3(0, .15f, -.05f); m.Bamboo(Looks.Bamboo, p - new Vector3(.30f, 0, 0), p + new Vector3(.30f, 0, 0), .020f, null, 7); }
        { var a = Up with { Y = 0 }; var b = Cover(1, Up.X / Wide, 0) + new Vector3(0, .75f, .25f); foreach (float o in (float[])[-.24f, .24f]) m.Bamboo(Looks.Bamboo, a + new Vector3(o * 1.15f, 0, 0), b + new Vector3(o, 0, 0), .036f, new(.9f, .85f, .75f), 9); for (int i = 1; i < 16; i++) { var p = Vector3.Lerp(a, b, i / 16f); m.Bamboo(Looks.Bamboo, p - new Vector3(.32f, 0, 0), p + new Vector3(.32f, 0, 0), .020f, null, 7); } }
        // Under each corner a beam runs out, and carries a bell without a tongue.
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1])
        {
            Vector3 H(float d) => Cover(z > 0 ? 0 : 1, x, d) - new Vector3(0, Thick + .11f, 0); m.Timber(Wood, H(.01f), H(.24f), .19f, .20f, Vector3.UnitY, new(1, .92f, .84f), .003f); m.Timber(Wood, H(.24f), H(.47f), .19f, .20f, Vector3.UnitY, new(.9f, .82f, .74f), .003f);
            var hook = H(.035f) - new Vector3(0, .10f, 0); fine.Tube(Looks.Iron, [hook, hook - new Vector3(0, .10f, 0)], _ => .006f, null, 5); fine.Turned(Gilt, hook - new Vector3(0, .36f, 0), [new(.085f, 0), new(.098f, .004f), new(.088f, .05f), new(.074f, .18f), new(.050f, .245f), new(0, .262f)], new(.7f, .95f, .8f), 18); fine.Turned(Looks.Dark, hook - new Vector3(0, .358f, 0), [new(0, 0), new(.084f, 0), new(.084f, .002f), new(0, .002f)], null, 14);
        }
        // The gables: boards, two struts, and a carved board that hangs where the edges meet, against fire.
        foreach (int s in (int[])[-1, 1])
        {
            float x = s * (G - .55f), y0 = Rise(.5f) - .1f; Vector3 E(float d, int z, float o = 0) => new(s * (G + .02f + o), Rise(d) - .16f, M + z * Deep * (1 - d));
            m.Sheet(Shade, (u, v) => { float d = .5f + .5f * v; return new(x, Rise(d) - .10f, M + (u * 2 - 1) * Deep * (1 - d)); }, 14, 10, new(s, 0, 0), (u, v) => new(v * 3, (u * 2 - 1) * 4), (u, v) => new(Vector3.One * (.95f + .35f * Dice((int)(u * 14) + 40)), 1));
            for (float z = -3.3f; z < 3.4f; z += .30f) { float d = 1 - Abs(z) / Deep; float up = Rise(d) - .30f; if (up > y0 + .35f) m.Timber(Wood, new(x + s * .03f, y0, M + z), new(x + s * .03f, up, M + z), .055f, .05f, Vector3.UnitZ, new(.9f, .84f, .76f), .001f); }
            foreach (float y in (float[])[y0 + .28f, y0 + 1.15f]) { float w = 0; for (float d = .5f; d < 1; d += .02f) if (Rise(d) > y + .2f) { w = Deep * (1 - d); break; } m.Timber(Wood, new(x + s * .07f, y, M - w), new(x + s * .07f, y, M + w), .13f, .08f, Vector3.UnitY, new(.95f, .88f, .80f), .002f); }
            foreach (int z in (int[])[-1, 1]) for (int i = 0; i < 6; i++) { float a = .5f + i / 12f, b = .5f + (i + 1) / 12f; m.Timber(Wood, E(a - .004f, z), E(Min(b + .004f, .997f), z), .34f, .075f, Vector3.UnitY, new(1.05f, .97f, .88f), .001f); m.Timber(Bark, E(a - .004f, z, -.04f) + new Vector3(0, .17f, 0), E(Min(b + .004f, .997f), z, -.04f) + new Vector3(0, .17f, 0), .22f, .09f, Vector3.UnitX, new(.8f, .74f, .68f), .002f); }
            var hang = new Vector3(s * (G + .075f), Rise(1) - .62f, M); m.Sheet(Wood, (u, v) => { float a = u * Tau, r = v * (.30f + .07f * Cos(a * 3 + PI) + .03f * Cos(a * 6)); return hang + new Vector3(s * .02f * (1 - v * v), Cos(a) * r * 1.15f, Sin(a) * r); }, 42, 6, new(s, 0, 0), (u, v) => new(Sin(u * Tau) * v * .3f, Cos(u * Tau) * v * .3f), (_, v) => new(Vector3.One * (1.1f - .3f * v), 1)); m.Turned(Gilt, hang + new Vector3(s * .02f, .02f, 0), [new(.055f, 0), new(.05f, .016f), new(.02f, .024f), new(0, .025f)], null, 14, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -s * PI / 2));
        }
        // The ridge. Along its middle it is bright, as a step is that somebody uses every day.
        float y1 = Eave + Peak; for (int i = 0; i < 3; i++) m.Box(i % 2 == 0 ? Wood : Shade, new(Along * 2 - i * .10f, .13f, .86f - .08f * i), new Vector3(0, y1 + .02f + i * .115f, M), Vector3.One * (.85f - .08f * i), .012f);
        for (int i = 0; i < 8; i++) { float w = Along * 2 / 8; m.Timber(Deck, new(-Along + i * w + .006f, Ridge - .03f, M), new(-Along + (i + 1) * w - .006f, Ridge - .03f, M), .94f, .06f, Vector3.UnitZ, new Vector3(.80f, .74f, .66f) * (.85f + .3f * Dice(i + 60)), .003f); }
        foreach (int s in (int[])[-1, 1]) { m.Box(Shade, new(.34f, .78f, 1.02f), new Vector3(s * (Along - .02f), y1 + .20f, M), new(1.1f, 1, .9f), .05f); foreach (int z in (int[])[-1, 1]) m.Tube(Wood, [new(s * (Along + .08f), y1 + .36f, M + z * .18f), new(s * (Along + .16f), y1 + .74f, M + z * .20f), new(s * (Along + .02f), y1 + .98f, M + z * .34f)], t => .07f - .045f * t, new(.9f, .82f, .74f), 9, null, 0, true); }
        // Leaves that have come up from the yard, and stayed.
        for (int i = 0; i < 420; i++) { int side = Dice(i + 100) < .72f ? 0 : i % 3 + 1; float d = side < 2 ? Dice(i + 600) * .97f : Dice(i + 600) * .5f; var p = Cover(side, Dice(i + 1100) * 1.94f - .97f, d); if (Dice(i + 1600) < .4f) p = new(p.X * .95f, Ridge - .36f + .1f * Dice(i + 2100), M + (side == 1 ? -1 : 1) * (.50f + .2f * Dice(i + 2600))); Ruin.Leaf(fine, p + new Vector3(0, .055f, 0), Dice(i + 3100) * Tau, .05f + .025f * Dice(i + 3600), i + 4100); }
    }

    // ---------------------------------------------------------------- posts, walls and floor

    private static IEnumerable<(Vector3 At, Vector3 Out, Vector3 Way, int Bay)> Bays()
    {
        for (int i = 0; i < 5; i++) { yield return (new(-X + i * Bay, 0, Front), Vector3.UnitZ, Vector3.UnitX, i); yield return (new(X - i * Bay, 0, Back), -Vector3.UnitZ, -Vector3.UnitX, 10 + i); }
        float deep = (Front - Back) / 3; for (int i = 0; i < 3; i++) { yield return (new(X, 0, Front - i * deep), Vector3.UnitX, -Vector3.UnitZ, 20 + i); yield return (new(-X, 0, Back + i * deep), -Vector3.UnitX, Vector3.UnitZ, 30 + i); }
    }
    private static float Width(int bay) => bay < 20 ? Bay : (Front - Back) / 3;

    private static void Body(Maker m, Maker fine)
    {
        m.Spare = true;
        foreach (var (at, out_, way, bay) in Bays())
        {
            float w = Width(bay); var tone = new Vector3(1.05f, .96f, .87f); var end = at + way * w;
            m.Slab(Looks.Granite, at + new Vector3(0, .04f, 0), new(.66f, .34f, .66f), 0, new(.78f), 6, null, 22); m.Log(Wood, at + new Vector3(0, .18f, 0), at + new Vector3(0, Post, 0), .185f, .170f, default, tone, .012f, 18);
            // What rests on the post: a block, arms along the wall and out of it, and small blocks that carry the beams.
            var head = at + new Vector3(0, Post, 0); m.Box(Wood, new(.44f, .20f, .44f), head + new Vector3(0, .08f, 0), tone, .02f); bool corner = bay % 10 == 0; var to = corner ? Vector3.Normalize(out_ - way) : out_;
            m.Timber(Wood, head + new Vector3(0, .27f, 0) - way * (corner ? .1f : .68f), head + new Vector3(0, .27f, 0) + way * .68f, .19f, .15f, Vector3.UnitY, tone, .002f); m.Timber(Wood, head + new Vector3(0, .27f, 0) - to * .1f, head + new Vector3(0, .27f, 0) + to * (corner ? 1.10f : .78f), .19f, .15f, Vector3.UnitY, tone, .002f);
            foreach (var p in (Vector3[])[way * .60f, corner ? default : way * -.60f, to * (corner ? .98f : .70f), default]) m.Box(Wood, new(.23f, .14f, .23f), head + p + new Vector3(0, .42f, 0), tone * .95f, .016f);
            m.Timber(Wood, at + new Vector3(0, Post + .56f, 0) - way * .1f, end + new Vector3(0, Post + .56f, 0) + way * .1f, .17f, .16f, Vector3.UnitY, tone * .9f, .003f); m.Timber(Wood, at + new Vector3(0, Post + .54f, 0) + out_ * .70f - way * .75f, end + new Vector3(0, Post + .54f, 0) + out_ * .70f + way * .75f, .17f, .15f, Vector3.UnitY, tone * .9f, .003f);
            // Beams that go around the whole room: over the floor, over the doors, and under the blocks.
            foreach (var (y, high) in ((float, float)[])[(F - .12f, .24f), (F + 2.62f, .20f), (Post - .16f, .22f)]) m.Timber(Wood, at + new Vector3(0, y, 0) + out_ * .05f, end + new Vector3(0, y, 0) + out_ * .05f, high, .20f, Vector3.UnitY, tone * (y < 1 ? .82f : .95f), .003f);
            m.Flat(Looks.Lime, at + new Vector3(0, F + 2.72f, 0) + out_ * .02f, way * w, new(0, Post - F - 2.72f, 0), out_, new(.92f, .88f, .80f), 8, 3, .006f); m.Flat(Looks.Lime, at + new Vector3(0, Post, 0) + out_ * .01f, way * w, new(0, 2.02f, 0), out_, new(.80f, .76f, .69f), 6, 3, .004f); m.Flat(Shade, at + new Vector3(0, F + 2.72f, 0) - out_ * .04f, way * w, new(0, 2.4f, 0), -out_, new(.8f, .74f, .66f));
            if (bay == 2) { Doors(m, at, way, out_, w); continue; }
            if (bay is 1 or 3) { Open(m, at, way, out_, w); continue; }
            if (bay is 0 or 4) { Lattice(m, at + way * .19f + new Vector3(0, F + .02f, 0), way * (w - .38f), new(0, 2.5f, 0), out_, .03f); Pane(m, at + way * .19f + new Vector3(0, F + .02f, 0) - out_ * .04f, way * (w - .38f), 2.5f, -out_); continue; }
            // Boards below, and above them the white of lime with rain in it.
            m.Flat(Looks.Lime, at + way * .15f + new Vector3(0, F + .95f, 0) + out_ * .015f, way * (w - .30f), new(0, 1.60f, 0), out_, null, 12, 8, .008f, p => new(Vector3.One * float.Lerp(.72f, 1, Math.Clamp((p.Y - F - .9f) / .8f + .3f * Maker.Wave(p.X + p.Z, p.Y, 2630), 0, 1)), 1)); m.Flat(Looks.Sooty, at + way * .15f + new Vector3(0, F, 0) - out_ * .05f, way * (w - .30f), new(0, 2.6f, 0), -out_, new(.9f, .84f, .76f), 8, 6, .008f);
            m.Across = true; for (int i = 0; i < 11; i++) { float s = (w - .34f) / 11; var p = at + way * (.17f + (i + .5f) * s) + out_ * .045f; m.Timber(Wood, p + new Vector3(0, F, 0), p + new Vector3(0, F + .95f, 0), s - .008f, .03f, way, tone * (.72f + .4f * Dice(bay * 13 + i + 200)), .002f); } m.Across = false; m.Timber(Wood, at + new Vector3(0, F + .97f, 0) + out_ * .07f, end + new Vector3(0, F + .97f, 0) + out_ * .07f, .12f, .07f, Vector3.UnitY, tone * .9f, .002f);
        }
        // The floor, polished by socks. It lies on beams, and under it one sees nothing.
        m.Sheet(Looks.Dark, (u, v) => new(float.Lerp(-X - Out, X + Out, u), F - .22f, float.Lerp(Back - .2f, Front + Out, v)), 1, 1, -Vector3.UnitY, (u, v) => new(u, v)); foreach (float z in (float[])[Front + .9f, Back - .1f]) m.Flat(Looks.Dark, new(-X - .9f, -.1f, z), new(X * 2 + 1.8f, 0, 0), new(0, F - .1f, 0), new(0, 0, Sign(z - M))); foreach (int s in (int[])[-1, 1]) m.Flat(Looks.Dark, new(s * (X + .9f), -.1f, Back), new(0, 0, Front + .9f - Back), new(0, F - .1f, 0), new(s, 0, 0));
        m.Across = true; for (int i = 0; i < 48; i++) { float w = (X * 2 - .1f) / 48, x = -X + .05f + (i + .5f) * w; m.Timber(Looks.Floor, new(x, F - .03f, Back + .1f), new(x, F - .03f, Front - .06f), w - .004f, .06f, Vector3.UnitX, new Vector3(.86f, .78f, .70f) * (.8f + .35f * Dice(i + 300)), .0008f); }
        // The veranda. Its boards run outward, so that water does not stay.
        for (int i = 0; i < 74; i++) { float w = (X + Out) * 2 / 74, x = -X - Out + (i + .5f) * w; m.Timber(Deck, new(x, F - .055f + .004f * Dice(i + 400), Front - .02f), new(x, F - .075f, Front + Out), w - .008f, .055f, Vector3.UnitX, Vector3.One * (.72f + .42f * Dice(i + 500)), .0009f); }
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 36; i++) { float w = (Front - Back) / 36, z = Back + (i + .5f) * w; m.Timber(Deck, new(s * (X - .02f), F - .055f + .004f * Dice(i + 600 + s), z), new(s * (X + Out), F - .075f, z), w - .008f, .055f, Vector3.UnitZ, Vector3.One * (.72f + .42f * Dice(i + 700 + s * 50)), .0009f); }
        m.Across = false; m.Timber(Wood, new(-X - Out, F - .17f, Front + Out - .12f), new(X + Out, F - .17f, Front + Out - .12f), .17f, .13f, Vector3.UnitY, new(.9f, .82f, .74f), .003f); foreach (int s in (int[])[-1, 1]) m.Timber(Wood, new(s * (X + Out - .12f), F - .17f, Back), new(s * (X + Out - .12f), F - .17f, Front + Out), .17f, .13f, Vector3.UnitY, new(.9f, .82f, .74f), .003f);
        for (int i = 0; i < 13; i++) { float x = -X - Out + .15f + i * (X + Out - .15f) / 6; if (Abs(x) < 1.3f) continue; Stud(new(x, 0, Front + Out - .12f)); } foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 5; i++) Stud(new(s * (X + Out - .12f), 0, Back + .1f + i * 2.2f));
        void Stud(Vector3 p) { m.Slab(Looks.Field, p with { Y = .02f }, new(.36f, .20f, .36f), p.X, new(.7f), 4, null, 14); m.Log(Wood, p with { Y = .1f }, p with { Y = F - .22f }, .075f, .07f, default, new(.8f, .74f, .66f), .02f, 9); }
        // A rail with knobs, but not before the three bays in the middle: there one sits, and looks at the yard.
        void Rail(Vector3 a, Vector3 b, int n) { for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); m.Timber(Wood, p, p + new Vector3(0, .70f, 0), .085f, .085f, Vector3.UnitX, new(1, .92f, .84f), .002f); if (i == 0 || i == n) m.Turned(Gilt, p + new Vector3(0, .70f, 0), [new(.052f, 0), new(.054f, .05f), new(.040f, .062f), new(.060f, .10f), new(.050f, .145f), new(.012f, .185f), new(0, .195f)], new(.7f, .9f, .75f), 14); } foreach (var (y, t) in ((float, float)[])[(.12f, .08f), (.40f, .055f), (.68f, .085f)]) m.Timber(Wood, a + new Vector3(0, y, 0), b + new Vector3(0, y, 0), t, t, Vector3.UnitY, new(.98f, .9f, .82f), .002f); }
        foreach (int s in (int[])[-1, 1]) { float x = s * (X + Out - .10f); Rail(new(x, F - .04f, Back + .1f), new(x, F - .04f, Front + Out - .10f), 7); Rail(new(x, F - .04f, Front + Out - .10f), new(s * 4.95f, F - .04f, Front + Out - .10f), 3); }
        // Five steps, and beside them a stone for sandals.
        for (int i = 0; i < 5; i++) { float y = F - .055f - (i + 1) * .155f, z = Front + Out + .14f + i * .27f; m.Timber(Deck, new(-1.45f, y, z), new(1.45f, y, z), .30f, .06f, Vector3.UnitZ, Vector3.One * (.86f + .2f * Dice(i + 800)), .003f); m.Flat(Shade, new(-1.4f, y - .15f, z - .13f), new(2.8f, 0, 0), new(0, .14f, 0), Vector3.UnitZ, new(.6f)); }
        foreach (int s in (int[])[-1, 1]) m.Timber(Wood, new(s * 1.50f, F - .10f, Front + Out + .02f), new(s * 1.50f, -.02f, Front + Out + 1.42f), .26f, .08f, Vector3.UnitY, new(.9f, .82f, .74f), .003f); m.Slab(Looks.Granite, new(0, .02f, Front + Out + 1.72f), new(3.3f, .22f, .56f), 0, new(.72f), 9, p => .16f * Exp(-p.X * p.X * 5), 40);
        fine.Across = true; for (int i = 0; i < 9; i++) { float x = 2.05f + i * .31f; foreach (int s in (int[])[-1, 1]) Put(fine, new(x + s * .055f, .0f, Front + Out + .62f + .03f * Dice(i + 820)), -PI / 2 + .06f * (Dice(i * 2 + s + 840) - .5f), q => Sandal(q, .245f)); }
    }
    private static float Sign(float x) => x < 0 ? -1 : 1;

    private static void Lattice(Maker m, Vector3 at, Vector3 along, Vector3 up, Vector3 out_, float off)
    {
        float w = along.Length(), h = up.Length(); var x = along / w; var y = up / h; at += out_ * off; var tone = new Vector3(.95f, .87f, .79f); int a = (int)(w / .175f), b = (int)(h / .175f);
        bool was = m.Across; m.Across = true; for (int i = 1; i < a; i++) m.Timber(Wood, at + x * (i * w / a), at + x * (i * w / a) + up, .030f, .026f, x, tone, .0004f); for (int i = 1; i < b; i++) m.Timber(Wood, at + y * (i * h / b) + out_ * .012f, at + y * (i * h / b) + out_ * .012f + along, .030f, .026f, y, tone, .0004f); m.Across = was;
        foreach (float f in (float[])[.02f, 1 - .02f]) { m.Timber(Wood, at + x * (w * f), at + x * (w * f) + up, .075f, .055f, x, tone * .92f, .001f); m.Timber(Wood, at + y * (h * f), at + y * (h * f) + along, .075f, .055f, y, tone * .92f, .001f); }
    }
    /// <summary>Set while only the light on the paper is made.</summary>
    [ThreadStatic] private static Maker? _lit;
    private static void Pane(Maker m, Vector3 at, Vector3 along, float high, Vector3 toward)
    {
        if (_lit is { } lit) lit.Sheet(Looks.Lit, (u, v) => at + along * u + new Vector3(0, v * high, 0) - toward * .006f, 6, 5, -toward, (u, v) => new(u * 3, v * high), (u, v) => new(new Vector3(1, .86f, .70f) * (.30f + .5f * Exp(-Pow((u - .5f) * 2, 2) - Pow((v - .3f) * 2, 2))), 1));
        else foreach (int s in (int[])[-1, 1]) m.Flat(Looks.Paper, at + toward * (s * .002f), along, new(0, high, 0), toward * s, new Vector3(.95f, .90f, .80f), 6, 5);
    }
    /// <summary>By day the lower half of a shutter is taken out, and the upper half hangs on hooks under the eaves.</summary>
    private static void Open(Maker m, Vector3 at, Vector3 way, Vector3 out_, float w)
    {
        var a = at + way * .19f; Lattice(m, a + new Vector3(0, F + .02f, 0), way * (w - .38f), new(0, .92f, 0), out_, .03f); var hinge = a + new Vector3(0, F + 2.50f, 0) + out_ * .14f; var up = Vector3.Normalize(out_ + new Vector3(0, .10f, 0)) * 1.45f; Lattice(m, hinge, way * (w - .38f), up, -Vector3.UnitY, .02f); foreach (float f in (float[])[.1f, .9f]) m.Tube(Looks.Iron, [hinge + way * ((w - .38f) * f) + up * .96f, hinge + way * ((w - .38f) * f) + up * .96f + new Vector3(0, 1.05f, 0)], _ => .011f, null, 6);
    }
    private static void Doors(Maker m, Vector3 at, Vector3 way, Vector3 out_, float w)
    {
        foreach (int s in (int[])[-1, 1])
        {
            // Two leaves on each side, folded back against the post. They have not been shut for a long time.
            var hinge = at + way * (w / 2 + s * (w / 2 - .19f)) + new Vector3(0, F + .03f, 0) + out_ * .16f; var leaf = Vector3.Normalize(out_ + way * s * .42f) * 1.18f; var face = Vector3.Normalize(Vector3.Cross(leaf, Vector3.UnitY)) * -s; for (int i = 0; i < 5; i++) m.Timber(Wood, hinge + leaf * ((i + .5f) / 5), hinge + leaf * ((i + .5f) / 5) + new Vector3(0, 2.46f, 0), .232f, .045f, leaf, Vector3.One * (.85f + .3f * Dice(i + 860 + s * 9)), .002f);
            foreach (float y in (float[])[.12f, .95f, 1.6f, 2.34f]) foreach (int o in (int[])[-1, 1]) { m.Timber(Wood, hinge + new Vector3(0, y, 0) + face * o * .035f, hinge + leaf + new Vector3(0, y, 0) + face * o * .035f, .12f, .03f, Vector3.UnitY, new(.9f, .82f, .74f), .001f); for (int i = 0; i < 4; i++) m.Turned(Gilt, hinge + leaf * (.14f + i * .24f) + new Vector3(0, y, 0) + face * o * .05f, [new(.026f, 0), new(.022f, .010f), new(0, .016f)], null, 9, Quaternion.CreateFromRotationMatrix(Turned(face * o))); }
        }
        m.Timber(Wood, at + new Vector3(0, F + .03f, 0) + out_ * .02f, at + way * w + new Vector3(0, F + .03f, 0) + out_ * .02f, .10f, .22f, Vector3.UnitY, new(1.2f, 1.1f, 1), .004f);
    }
    private static Matrix4x4 Turned(Vector3 up) { var x = Vector3.Normalize(Vector3.Cross(up, Vector3.UnitY)); var z = Vector3.Cross(x, up); return new(x.X, x.Y, x.Z, 0, up.X, up.Y, up.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1); }

    // ---------------------------------------------------------------- inside

    private static readonly Look Roll = new("canvas", new Wear(.2f, .1f) { Uneven = .6f, Tint = new(.40f, .37f, .33f, .4f) }), Habit = new("canvas", new Wear(.25f, .3f) { Uneven = .7f, Tint = new(.27f, .19f, .13f, .35f), Both = true });
    /// <summary>Where the words hang, where the wooden fish sleeps, and where the tenth bed would lie.</summary>
    public static readonly Vector3 Words = new(0, F + 1.95f, Back + .12f), Fish = new(-2.75f, F + .28f, -21.6f), Bed = new(X - .75f, F, -17.35f);

    private static void Inside(Maker m)
    {
        foreach (int s in (int[])[-1, 1]) { m.Log(Wood, new(s * 4.86f, F - .02f, -20.53f), new(s * 4.86f, 5.0f, -20.53f), .20f, .19f, default, new(.85f, .76f, .66f), .01f, 18); m.Log(Wood, new(s * 4.86f, 4.86f, Front), new(s * 4.86f, 4.86f, Back), .17f, .16f, new(0, .06f, 0), new(.7f, .62f, .54f), .03f, 14); m.Log(Wood, new(s * 1.62f, 4.90f, Front), new(s * 1.62f, 4.90f, Back), .17f, .16f, new(0, .06f, 0), new(.7f, .62f, .54f), .03f, 14); }
        m.Flat(Shade, new(-X, 5.12f, Back), new(X * 2, 0, 0), new(0, 0, Front - Back), -Vector3.UnitY, new(.85f, .76f, .66f), 6, 4); for (int i = 0; i < 12; i++) m.Timber(Shade, new(-X, 5.08f, Back + .4f + i * .76f), new(X, 5.08f, Back + .4f + i * .76f), .06f, .06f, Vector3.UnitY, new(1.1f, 1, .88f), .001f);
        // A step at the back, and on it a seat that nobody has used for a long time. What lay on it has left a round place without dust.
        m.Box(Deck, new(4.6f, .30f, 1.75f), new Vector3(0, F + .15f, Back + 1.05f), new(.80f, .72f, .64f), .02f); m.Box(Looks.RoofBlack, new(1.15f, .30f, 1.02f), new Vector3(0, F + .45f, Back + .95f), null, .03f); m.Flat(Looks.Tatami, new(-.53f, F + .602f, Back + .48f), new(1.06f, 0, 0), new(0, 0, .94f), Vector3.UnitY, new(.70f, .62f, .48f), 20, 18, .002f, p => { float r = Vector2.Distance(new(p.X, p.Z), new(0, Back + .95f)); return new(Vector3.One * (r < .33f ? 1.45f : 1), 1); });
        foreach (int s in (int[])[-1, 1]) { m.Turned(Looks.Iron, new(s * 1.45f, F + .30f, Back + 1.25f), [new(.11f, 0), new(.11f, .015f), new(.03f, .04f), new(.022f, .30f), new(.03f, .34f), new(.02f, .62f), new(.075f, .66f), new(.080f, .675f), new(0, .67f)], null, 16); m.Turned(Looks.Sheet, new(s * 1.45f, F + .97f, Back + 1.25f), [new(.020f, 0), new(.018f, .11f + .05f * s), new(0, .115f + .05f * s)], new(1.1f, .98f, .76f), 10); }
        // One sign on a long paper, in a hand that has never had to begin again.
        m.Flat(Looks.Sheet, new(-.62f, F + 1.02f, Back + .095f), new(1.24f, 0, 0), new(0, 2.05f, 0), Vector3.UnitZ, new(.86f, .80f, .68f), 4, 8); foreach (float y in (float[])[F + 1.0f, F + 3.08f]) m.Tube(Looks.Black, [new(-.70f, y, Back + .11f), new(.70f, y, Back + .11f)], _ => .024f, null, 9, null, 0, true); foreach (int s in (int[])[-1, 1]) m.Flat(Looks.Brocade, new(s * .56f - .06f, F + 1.02f, Back + .098f), new(.12f, 0, 0), new(0, 2.05f, 0), Vector3.UnitZ); Brushed.Write(m, "正", new(-.46f, F + 2.62f, Back + .102f), new(.92f, 0, 0), new(0, -1.02f, 0), .15f);
        // The wooden fish that gives the beat. Somebody has wrapped it into a blanket and tied it up.
        Put(m, Fish - new Vector3(0, .28f, 0), .3f, q => { q.Turned(Looks.Quilt, default, [new(0, 0), new(.27f, .01f), new(.31f, .05f), new(.27f, .10f), new(0, .11f)], null, 24); q.Stone(Roll, new(0, .32f, 0), new(.56f, .48f, .52f), 0, .2f, new(1.1f, 1, .9f), 28); foreach (float a in (float[])[0, PI / 2]) q.Tube(Looks.Rope, [.. Enumerable.Range(0, 25).Select(i => { float b = i * Tau / 24; return new Vector3(Cos(b) * .285f * Cos(a), .32f + Sin(b) * .245f, Cos(b) * .285f * Sin(a)); })], _ => .011f, null, 6); q.Lash(Looks.Rope, new(0, .565f, 0), Vector3.UnitY, .02f, .010f, 3); q.Log(Looks.Hinoki, new(.48f, .03f, -.2f), new(.44f, .03f, .28f), .014f, .014f, default, new(.8f, .7f, .6f)); q.Stone(Roll, new(.44f, .05f, .30f), new(.12f, .10f, .12f), 0, .1f, null, 12); });
        // Nine beds, rolled up against the wall. There is room for a tenth, and the boards there are as clean as if somebody had just taken it away.
        for (int i = 0; i < 9; i++) { float z = -22.9f + i * .62f; var a = new Vector3(X - 1.35f, F + .17f, z); m.Tube(Roll, [a, a + new Vector3(.5f, .01f, .01f), a + new Vector3(1.0f, 0, 0)], _ => .165f, Vector3.One * (.75f + .4f * Dice(i + 900)), 16, (t, turn) => 1 + .05f * Maker.Wave(turn * 2, t * 4 + i, 2640), i + 1, true); foreach (float x in (float[])[.25f, .75f]) m.Lash(Looks.Rope, a + new Vector3(x, 0, 0), Vector3.UnitX, .166f, .006f, 2, false); m.Box(Looks.Hinoki, new(.10f, .10f, .24f), a + new Vector3(.85f, .21f, 0), Vector3.One * (.7f + .3f * Dice(i + 910)), .02f); }
        m.Flat(Looks.Floor, new(Bed.X - .62f, F + .004f, Bed.Z - .26f), new(1.24f, 0, 0), new(0, 0, .52f), Vector3.UnitY, new(1.35f, 1.25f, 1.12f));
        for (int i = 0; i < 10; i++) { float z = -22.6f + i * .60f; m.Tube(Looks.Hinoki, [new(-X + .06f, F + 1.75f, z), new(-X + .20f, F + 1.78f, z)], _ => .014f, new(.8f, .7f, .6f), 7, null, 0, true); if (i < 9) { float w = .20f + .03f * Dice(i + 930); m.Sheet(Habit, (u, v) => new(-X + .13f + .05f * Sin(u * 9 + i) * v + .02f * Sin(u * 23 + v * 3), F + 1.78f - v * 1.12f - .03f * Abs(u - .5f), z + (u - .5f) * w * (1 + v * .7f)), 14, 12, Vector3.UnitX, (u, v) => new(u * .8f, v * 1.1f), (_, v) => new(Vector3.One * (.95f - .2f * v), 1)); } }
    }

    // ---------------------------------------------------------------- what stands and what is drawn

    /// <summary>All of it is written in the frame of the yard, but drawn from its own middle.</summary>
    private static readonly Matrix4x4 Centred = Matrix4x4.CreateTranslation(0, 0, -M);
    public static readonly House Made = new("long-hall", (m, fine, inside) => { Hounds.Few.Steps(m, fine, inside); m.At = fine.At = inside.At = Centred; Body(m, fine); Roof(m, fine); Inside(inside); }, 13) { Plain = 17, Joined = 62 };
    /// <summary>The paper of the outer bays with a lamp behind it.</summary>
    public static readonly House Panes = new("long-hall-panes", (m, _, _) => { _lit = m; m.At = Centred; var none = new Maker(); foreach (var (at, out_, way, bay) in Bays()) if (bay is 0 or 4) Pane(none, at + way * .19f + new Vector3(0, F + .02f, 0) - out_ * .04f, way * (Bay - .38f), 2.5f, -out_); _lit = null; }, 9);
    /// <summary>What lies on the ridge by day. Its cord is the one from the empty peg.</summary>
    public static readonly House Cushion = new("long-cushion", (m, _, _) =>
    {
        m.Sheet(Looks.Silk, (u, v) => { float a = u * Tau, b = (v - .5f) * PI, x = Cos(b) * Cos(a), z = Cos(b) * Sin(a), p = Pow(Pow(Abs(x), 4) + Pow(Abs(z), 4), -.25f); if (!float.IsFinite(p)) p = 1; float r = Cos(b) * p, hole = Exp(-(x * x + z * z) * 9); return new(Cos(a) * r * .36f, .085f + Sin(b) * (.085f - .055f * hole) * Pow(Max(0, 1 - r * .55f), .5f) * 1.35f, Sin(a) * r * .36f); }, 40, 18, Vector3.UnitY, (u, v) => new(u * 2, v * .6f), (u, v) => new(new Vector3(.9f, .7f, .6f) * (.7f + .4f * v), 1), (u, v, n) => Vector3.Dot(n, new(Cos(u * Tau) * Cos((v - .5f) * PI), Sin((v - .5f) * PI), Sin(u * Tau) * Cos((v - .5f) * PI))) < 0 ? -n : n);
        foreach (float a in (float[])[0, PI / 2]) m.Tube(Looks.Thread, [.. Enumerable.Range(0, 13).Select(i => { float t = i / 6f - 1; return new Vector3(Cos(a) * t * .37f, .10f + .055f * (1 - t * t) - .045f * Exp(-t * t * 9), Sin(a) * t * .37f); })], _ => .008f, null, 6); foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 12; k++) { float b = k * .52f; m.Tube(Looks.Thread, [new(s * .37f, .09f, s * .02f), new(s * .40f + Cos(b) * .012f, .05f, s * .02f + Sin(b) * .012f), new(s * .41f + Cos(b) * .020f, .005f, s * .02f + Sin(b) * .02f)], _ => .0022f, null, 4); }
    }, 1);
    /// <summary>Somebody who bends forward, with something folded behind the back. Only the sun sees it.</summary>
    public static readonly House Shadow = new("long-shadow", (m, _, _) => { m.Stone(Shade, new(0, .55f, 0), new(.75f, 1.15f, .70f), 0, .1f); m.Stone(Shade, new(0, 1.22f, .22f), new(.36f, .40f, .40f), 0, .1f); m.Tube(Shade, [new(0, 1.20f, .36f), new(0, 1.12f, .72f)], t => .09f - .08f * t, null, 7); foreach (int s in (int[])[-1, 1]) m.Tube(Shade, [new(s * .42f, .15f, -.12f), new(s * .56f, .85f, -.10f), new(s * .50f, 1.45f, -.12f), new(s * .30f, 1.72f, -.10f)], t => .10f + .16f * t * (1 - t) * 4 - .06f * t, null, 8, null, 0, true); }, 2);

    public static void Solids(Homestead home, Plan plan)
    {
        void Solid(float x, float z, float wide, float deep, float low, float high) => home.Solid(plan, x, z, wide, deep, low, high);
        Solid(0, (Back + Front + Out) / 2, (X + Out) * 2, Front + Out - Back, -.4f, F); for (int i = 0; i < 5; i++) Solid(0, Front + Out + .14f + i * .27f, 2.9f, .30f, -.4f, F - .02f - (i + 1) * .155f); Solid(0, Front + Out + 1.72f, 3.3f, .56f, -.3f, .12f);
        Solid(0, Back, X * 2 + .4f, .26f, F, 6); foreach (int s in (int[])[-1, 1])
        {
            Solid(s * X, M, .26f, Front - Back + .3f, F, 6); Solid(s * 2 * Bay, Front, Bay, .22f, F, 6); Solid(s * Bay, Front, Bay, .20f, F, F + .95f); Solid(s * Bay, Front, Bay, .20f, F + 2.45f, 6); Solid(s * Bay / 2, Front, .36f, .36f, F, 6); Solid(s * 1.75f, Front + .72f, .12f, 1.1f, F, F + 2.5f); Solid(s * 4.86f, -20.53f, .38f, .38f, F, 5);
            Solid(s * (X + Out - .1f), (Back + Front + Out) / 2, .10f, Front + Out - Back, F, F + .72f); Solid(s * 7.2f, Front + Out - .1f, 4.6f, .10f, F, F + .72f);
        }
        Solid(0, Front, Bay, .24f, F + 2.55f, 6); Solid(0, Back + 1.05f, 4.6f, 1.75f, F, F + .30f); Solid(0, Back + .95f, 1.15f, 1.02f, F, F + .60f); Solid(Fish.X, Fish.Z, .6f, .6f, F, F + .6f); Solid(X - .75f, -20.4f, 1.3f, 5.5f, F, F + .34f);
        // The roof in steps: whoever is set down up there stands, and whoever slips comes down over the eaves.
        for (int i = 0; i < 48; i++) { float a = i / 48f, b = (i + 1) / 48f; Solid(0, M, Half(a) * 2, Deep * (1 - a) * 2, i == 0 ? Eave - Thick : Rise(a) - .06f, Rise((a + b) / 2)); } Solid(0, M, Along * 2, .94f, Rise(.9f), Ridge); foreach (int s in (int[])[-1, 1]) { Solid(0, M + s * Deep * .938f, Wide * 1.9f, .12f, Eave, Rise(.062f) + .30f); Solid(s * (Wide - .52f), M, .12f, Deep * 1.9f, Eave, Rise(.062f) + .30f); }
    }
}
