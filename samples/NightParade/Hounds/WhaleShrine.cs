using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Hounds;

/// <summary>
/// The whale shrine above the bay of Amagaura. The gate is a jaw, the way to it goes between ribs, and the small house stands on a bone of the back. Two children sweep it on every morning, and nobody has told them why
/// there is only one stone. Behind it a second one lies under ferns. A row of shells leads down to a rock by the water, see <see cref="Whale"/>.
/// Points are metres to the bay side of the way (X) and along it (Z), from the road.
/// Facts: whale.stone (the second one seen), whale.ear ("mine", or "back" on the rock), whale.how (asked, charm, taken), whale.told (truth, lie), whale.end (sea, grave), whale.hand, whale.gift.
/// </summary>
internal static class WhaleShrine
{
    private static readonly Vector3 Middle = Ground.On(new(-379, 0, 641)); private static readonly float Turn = Atan2(.5f, .8660254f); private static readonly Matrix4x4 Place = Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(Middle);
    private static Vector3 World(float x, float z, float up = 0) => Ground.On(new(Middle.X + x * .8660254f + z * .5f, 0, Middle.Z - x * .5f + z * .8660254f), up);
    private static float Land(float x, float z) => World(x, z).Y - Middle.Y; private static Vector3 L(float x, float z, float up = 0) => new(x, Land(x, z) + up, z);
    private static Vector2 In(Vector3 p) { p -= Middle; return new(p.X * .8660254f - p.Z * .5f, p.X * .5f + p.Z * .8660254f); }
    private static float Dice(int k, uint salt = 0) => Maker.Dice(k, 4200 + salt); private static float S(float a, float b, float x) => Easing.Smooth(Math.Clamp((x - a) / (b - a), 0, 1));

    // ---------------------------------------------------------------- the ground

    private static readonly Vector2 House_ = new(0, 12.6f), Great_ = new(-1.95f, 11.5f), Small_ = new(1.15f, 14.9f), Mat_ = new(2.15f, 10.9f);
    /// <summary>The way of the shells, in the world: from the shrine down to the rock.</summary>
    private static readonly Vector3[] Shells = [World(2.3f, 9.3f), new(-352, 0, 646.5f), new(-332, 0, 645), new(-313, 0, 647.5f), new(-295, 0, 656), new(-282.5f, 0, 667), new(-276, 0, 677.5f), new(-271.6f, 0, 684.4f), new(-268.6f, 0, 687)];
    private static float Off(Vector3 p) { float best = 99; for (int i = 0; i + 1 < Shells.Length; i++) { Vector3 a = Shells[i], d = Exact.Flat(Shells[i + 1] - a); float t = Math.Clamp(Exact.Dot(Exact.Flat(p - a), d) / Exact.Dot(d, d), 0, 1); best = Min(best, Exact.Far(p, a + Exact.Scale(d, t))); } return best; }
    private static bool Yard(Vector3 p, float more) { if (Exact.Far(p, Middle) > 24) return false; var o = In(p); return Abs(o.X) < 2.9f + more && o.Y > 1.4f - more * .3f && o.Y < 14.0f + more * 1.6f; }
    /// <summary>No tree and no bush: from the shrine one looks down to the water.</summary>
    public static bool Open(Vector3 p) => Gap(p) || p.X is > -400 and < -255 && p.Z is > 630 and < 700 && (Yard(p, 1.6f) || Off(p) < 5.2f || OnRock(p, 2));
    /// <summary>The place at the road where the trees open on the bay, so that one sees her breath before one knows of her.</summary>
    private static bool Gap(Vector3 p) { if (p.X is < -334 or > -262 || p.Z is < 604 or > 650) return false; Vector3 a = new(-329, 0, 611), d = new(62, 0, 27); float t = Math.Clamp(Exact.Dot(Exact.Flat(p - a), d) / Exact.Dot(d, d), 0, 1); return Exact.Far(p, a + Exact.Scale(d, t)) < 3.5f + 5.5f * t; }
    /// <summary>Where feet or a broom have been, not even ferns.</summary>
    public static bool Swept(Vector3 p) => p.X is > -400 and < -255 && p.Z is > 630 and < 700 && (Yard(p, 0) || Off(p) < .55f || OnRock(p, .3f));

    // ---------------------------------------------------------------- the rock by the water

    public static readonly Vector3 Rock = new(-265.5f, Isle.Sea + High, 688.5f), Edge = new(-260.6f, Isle.Sea + .30f, 688.6f); private const float High = .58f, Long = 5.5f, Broad = 5.3f;
    public static bool OnRock(Vector3 p, float more = .4f) => Abs(p.X - Rock.X) < Broad + more && Abs(p.Z - Rock.Z) < Long + more;

    // ---------------------------------------------------------------- what stands there

    private static readonly Look Stone = new("granite", new Wear(.5f, .55f, .34f) { Uneven = .95f, Relief = .8f, Tint = new(.78f, .81f, .82f, .7f) }, .34f, true), Reef = new("fieldstone", new Wear(.35f, .5f, .10f) { Uneven = 1, Tint = new(.62f, .64f, .63f, .7f) }, 1.1f, true), Grey = new("cedar", new Wear(.6f, .45f, .22f) { Uneven = 1, Tint = new(.62f, .62f, .60f, .8f) }),
        Crushed = new("loam", new Wear(.05f, 0) { Uneven = .35f, Tint = new(1.75f, 1.66f, 1.50f, .6f) }), Pearl = new("lime", new Wear(.25f, .2f) { Uneven = .5f, Tint = new(1.05f, .98f, .92f, .8f) }), Ivory = new("lime", new Wear(.35f, .35f) { Uneven = .7f, Tint = new(.80f, .72f, .58f, .9f) }), Cut = new("granite", new Wear(.6f, 0) { Tint = new(.13f, .13f, .12f, .5f) }, .5f), Cloth = new("canvas", new Wear(.1f, .3f) { Tint = new(.50f, .055f, .040f, .3f), Both = true });

    private static void Build(Maker m, Maker fine)
    {
        // Sand of crushed shells, swept in arcs, and the edge of it is lost in the grass.
        Vector3 Sand(float u, float v) { float z = 1.2f + 12.8f * v, x = (u * 2 - 1) * (1.70f + .35f * Maker.Wave(z * 1.7f, u > .5f ? 3 : 8, 4215) + 1.15f * S(9.2f, 10.6f, z) - 1.5f * S(13.0f, 14.0f, z)) * (1 + .10f * Maker.Wave(z * .8f, u * 2, 4210)), edge = Max(Pow(Abs(u * 2 - 1), 7), S(.93f, 1, Abs(v * 2 - 1))); float arc = Sin(Vector2.Distance(new(x, z), new(Floor(z / 1.3f) % 2 * 1.6f - .8f, Floor(z / 1.3f) * 1.3f)) * Tau / .085f); return new(x, Land(x, z) + .042f - .10f * edge + .0045f * arc * (1 - edge) + .012f * Maker.Wave(x * 1.3f, z * 1.3f, 4211), z); }
        m.Sheet(Crushed, Sand, 60, 260, Vector3.UnitY, (u, v) => { var p = Sand(u, v); return new(p.X * 2.4f, p.Z * 2.4f); }, (u, v) => new(Vector3.One * (.84f + .22f * Maker.Wave(u * 9, v * 40, 4212)), 1));
        // A rope from jaw to jaw, with shells on it instead of paper.
        float up = Land(0, WhaleBody.Jaws) + 2.72f; Vector3 Rope(float t) => new((t * 2 - 1) * 1.56f, up - .26f * (1 - Pow(t * 2 - 1, 2)), WhaleBody.Jaws - .03f);
        for (int strand = 0; strand < 3; strand++) m.Tube(Looks.Straw, [.. Enumerable.Range(0, 121).Select(i => { float t = i / 120f, a = t * 15 * Tau + strand * Tau / 3; return Rope(t) + new Vector3(0, Cos(a), Sin(a)) * .021f; })], t => .021f * (.75f + .35f * Sin(PI * t)), new(1.02f, .96f, .80f), 7);
        for (int k = 0; k < 9; k++) { float t = .10f + .1f * k; var top = Rope(t); int many = 2 + (k * 5 % 3); fine.Tube(Looks.Hemp, [top, top - new Vector3(0, .13f * many + .05f, 0)], _ => .0022f, new(.7f, .6f, .5f), 5); for (int j = 0; j < many; j++) Put(fine, top - new Vector3(0, .10f + .13f * j, -.004f), Dice(k * 7 + j) * 6, q => Shell(q, .042f + .012f * Dice(k * 3 + j, 1), k * 9 + j), PI / 2); }
        // Cords with shells hang from the ribs as well, and turn in the wind.
        for (int k = 0; k < WhaleBody.Pairs - 1; k++) { float z = WhaleBody.First + (k + .55f) * WhaleBody.Apart; int s = k % 2 * 2 - 1; var from = new Vector3(s * 1.30f, Land(s * 1.3f, z) + 2.05f, z); fine.Tube(Looks.Hemp, [from + new Vector3(.12f * s, .25f, -.45f), from, from + new Vector3(.12f * s, .25f, .50f)], _ => .004f, new(.7f, .6f, .5f), 5); for (int c = 0; c < 3; c++) { var top = from + new Vector3(.02f, .05f * Abs(c - 1), (c - 1) * .17f); fine.Tube(Looks.Hemp, [top, top - new Vector3(0, .44f, 0)], _ => .0018f, new(.7f, .6f, .5f), 4); for (int j = 0; j < 3; j++) Put(fine, top - new Vector3(0, .14f + .14f * j, 0), Dice(k * 9 + c * 3 + j, 2) * 6, q => Shell(q, .034f + .014f * Dice(k + c + j, 3), k * 31 + c * 5 + j), PI / 2); } }
        Hokora(m, fine); Graves(m, fine); Around(m, fine);
    }
    /// <summary>A scallop, its hollow side down.</summary>
    private static void Shell(Maker m, float r, int k)
    {
        var tone = Vector3.Lerp(new(1.02f, .94f, .86f), k % 5 == 0 ? new(1.0f, .62f, .48f) : new(.86f, .82f, .80f), Dice(k, 4)); m.Sheet(Pearl, (u, v) => { float a = (u - .5f) * 2.7f, fold = Cos(u * Tau * 9), q = v * (1 + .035f * fold * v); return new(Sin(a) * q * r, .30f * r * Sin(PI * Min(1, .12f + .88f * (1 - v * .93f))) * (1 - .25f * Abs(u * 2 - 1)) + .035f * r * fold * v, (Cos(a) * q - .35f) * r); }, m.Coarse ? 6 : 27, m.Coarse ? 2 : 5, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(tone * (.80f + .24f * Sin(v * 26 + k) * v) * (1 - .22f * v), 1));
    }
    /// <summary>The house for her: two boards wide, with a roof like a boat that lies on its face.</summary>
    private static void Hokora(Maker m, Maker fine)
    {
        float up = Land(House_.X, House_.Y) + .40f; Vector3 P(float x, float y, float z) => new(House_.X + x, up + y, House_.Y + z);
        m.Slab(Looks.Granite, P(0, .035f, 0), new(1.02f, .09f, .92f), 0, new(.8f), 7, null, 28); foreach (int x in (int[])[-1, 1]) { foreach (int z in (int[])[-1, 1]) m.Timber(Grey, P(x * .33f, .06f, z * .29f), P(x * .33f, .98f, z * .29f), .07f, .07f, Vector3.UnitX, null, .003f); foreach (float y in (float[])[.16f, .92f]) m.Timber(Grey, P(x * .33f, y, -.38f), P(x * .33f, y, .38f), .06f, .05f, Vector3.UnitY, null, .003f); for (int k = 0; k < 3; k++) m.Timber(Looks.Cedar, P(x * .325f, .16f, -.20f + k * .20f), P(x * .325f, .94f, -.20f + k * .20f), .19f, .016f, Vector3.UnitZ, new(.75f + .2f * Dice(k + x, 5)), .002f); }
        foreach (float y in (float[])[.16f, .92f]) foreach (int z in (int[])[-1, 1]) m.Timber(Grey, P(-.42f, y, z * .29f), P(.42f, y, z * .29f), .065f, .05f, Vector3.UnitY, null, .003f); m.Box(Grey, new(.80f, .03f, .76f), P(0, .18f, 0), null, .004f, 2); for (int k = 0; k < 3; k++) m.Timber(Looks.Cedar, P(-.20f + k * .20f, .16f, .285f), P(-.20f + k * .20f, .94f, .285f), .19f, .016f, Vector3.UnitX, new(.8f + .2f * Dice(k, 6)), .002f);
        foreach (int s in (int[])[-1, 1]) { m.Box(Grey, new(.275f, .68f, .02f), P(s * .145f, .545f, -.275f), new(.95f), .004f, 2); for (int k = 0; k < 4; k++) m.Timber(Grey, P(s * .145f - .09f + k * .06f, .60f, -.290f), P(s * .145f - .09f + k * .06f, .86f, -.290f), .012f, .010f, Vector3.UnitX, null, .001f); foreach (float y in (float[])[.60f, .73f, .86f]) m.Timber(Grey, P(s * .145f - .12f, y, -.292f), P(s * .145f + .12f, y, -.292f), .012f, .010f, Vector3.UnitY, null, .001f); fine.Stone(Looks.Iron, P(s * .028f, .52f, -.292f), new(.028f, .028f, .016f), 0, .1f, null, 10); }
        // It is dark inside, and boards close the gables.
        m.Box(Looks.Black, new(.58f, .74f, .48f), P(0, .56f, .02f), new(.25f), .004f); foreach (int z in (int[])[-1, 1]) for (int k = 0; k < 5; k++) { float x = -.32f + k * .16f; m.Timber(Looks.Damp, P(x, .93f, z * .30f), P(x, 1.05f + .37f * (1 - Pow(Abs(x) / .62f, 1.7f)), z * .30f), .165f, .018f, Vector3.UnitX, new(.62f + .2f * Dice(k + z, 60)), .002f); }
        // The roof: planks of a boat, bent over a keel, with the stem and the stern still on it.
        Vector3 Hull(float a, float t) { float x = Sin(a), z = t * 2 - 1, slim = Sqrt(Max(0, 1 - Pow(Abs(z), 2.6f))), wide = .66f * (.35f + .65f * slim); return P(x * wide, 1.04f + .40f * (1 - Pow(Abs(x), 1.7f)) + .16f * Pow(Abs(z), 3), z * .84f); }
        for (int k = 0; k < 10; k++) { float a = -PI / 2 + k * PI / 10, b = a + PI / 10 + .03f; var tint = new Vector3(.58f + .38f * Dice(k, 7)); m.Sheet(Looks.Damp, (u, v) => { var p = Hull(float.Lerp(a, b, v), u); return p + new Vector3(0, .012f * (k < 5 ? v : 1 - v), 0); }, 24, 3, Vector3.UnitY, (u, v) => new(u * 1.7f, k * .3f + v * .16f), (u, v) => new(tint * (.88f + .2f * Maker.Wave(u * 14, k, 4213)), 1)); m.Sheet(Looks.Cedar, (u, v) => Hull(float.Lerp(a, b, v), u) - new Vector3(0, .022f, 0), 24, 3, -Vector3.UnitY, (u, v) => new(u * 1.7f, v * .16f), (_, _) => new(.5f, .5f, .5f, 1)); }
        m.Tube(Grey, [P(0, 1.50f, -1.05f), P(0, 1.48f, -.80f), P(0, 1.465f, -.4f), P(0, 1.465f, .4f), P(0, 1.48f, .80f), P(0, 1.50f, 1.05f)], _ => .034f, null, 10, null, 0, true); foreach (int z in (int[])[-1, 1]) m.Timber(Grey, P(0, 1.04f, z * .80f), P(0, 1.56f, z * .93f), .07f, .05f, Vector3.UnitZ, null, .004f);
        // Before the doors: water, salt, and a dried fish, which is what a child would like to be given.
        foreach (int s in (int[])[-1, 1]) Put(fine, P(s * .20f, .195f, -.35f), 0, q => { Bowl(q, Looks.Bowl, .045f, .035f); if (s < 0) q.Turned(Looks.Water, new(0, .028f, 0), [new(0, 0), new(.040f, 0), new(.040f, .001f), new(0, .001f)], null, 18); else q.Turned(Pearl, new(0, .026f, 0), [new(0, .030f), new(.012f, .020f), new(.036f, 0), new(0, 0)], new(1.2f), 14); });
    }
    private static void Graves(Maker m, Maker fine)
    {
        var at = L(Great_.X, Great_.Y); m.Slab(Stone, at + new Vector3(0, .08f, 0), new(.86f, .34f, .66f), .1f, new(.8f), 6, null, 32); m.Slab(Stone, at + new Vector3(0, .90f, .02f), new(.46f, 1.42f, .30f), .02f, new(.95f), 5, null, 36);
        var was = m.At; fine.At = Matrix4x4.CreateRotationY(PI) * Matrix4x4.CreateTranslation(at) * fine.At; Brushed.Write(fine, "鯨墓", new(-.115f, 1.40f, .1335f), new(.23f, 0, 0), new(0, -.25f, 0), .10f, Cut); Brushed.Scrawl(fine, new(.125f, 1.10f, .1330f), new(.030f, 0, 0), new(0, -.030f, 0), 5, 9, .15f); fine.At = was;
        foreach (int s in (int[])[-1, 1]) Put(fine, at + new Vector3(s * .27f, .25f, -.24f), 0, q => { q.Turned(Looks.Celadon, default, [new(0, 0), new(.030f, 0), new(.036f, .05f), new(.022f, .10f), new(.026f, .115f), new(.018f, .115f), new(0, .07f)], null, 16); for (int k = 0; k < 5; k++) q.Stalk(Looks.Leafy, new(0, .08f, 0), new(.07f * (Dice(k + s * 5, 8) - .5f), .24f + .07f * Dice(k, 9), .07f * (Dice(k + s, 10) - .5f)), .030f, new Vector3(.75f, 1.35f, .55f)); });
        // The second one: a round stone from the beach, as high as a hand.
        var low = L(Small_.X, Small_.Y); m.Stone(Stone, low + new Vector3(0, .085f, 0), new(.17f, .27f, .11f), .3f, .25f, new(.9f, .92f, .9f), 26);
    }
    private static void Around(Maker m, Maker fine)
    {
        // Where the children keep their things: a mat, a basket for the beach, and a row of what they found, the smallest one last.
        var mat = L(Mat_.X, Mat_.Y); m.Sheet(Looks.Mat, (u, v) => { float x = mat.X + (u - .5f) * .95f, z = mat.Z + (v - .5f) * 1.30f; return new(x, Land(x, z) + .062f + .006f * Maker.Wave(x * 5, z * 5, 4214), z); }, 16, 20, Vector3.UnitY, (u, v) => new(v * 1.3f, u * .95f), (_, _) => new(.62f, .58f, .50f, 1));
        Put(fine, L(2.62f, 12.05f, .03f), 0, q => { Basket(q, .19f, .20f); for (int k = 0; k < 16; k++) { float a = Dice(k, 11) * Tau, r = .13f * Sqrt(Dice(k, 12)); Put(q, new(Cos(a) * r, .15f + .05f * Dice(k, 13), Sin(a) * r), a, p => Shell(p, .040f + .02f * Dice(k, 14), k + 50), .5f * (Dice(k, 15) - .5f)); } });
        for (int k = 0; k < 9; k++) Put(fine, L(1.28f + k * .115f, 11.78f, .055f), 3 + .5f * Dice(k, 16), q => Shell(q, .062f - .0052f * k, k + 80));
        // Stones along both sides of the sand, white with salt.
        for (int k = 0; k < 44; k++) { int s = k % 2 * 2 - 1; float z = 1.6f + k / 2 * .62f; if (z > 13.4f) continue; float x = s * (1.62f + 1.10f * S(9.2f, 10.6f, z) + .12f * Dice(k, 17)); m.Stone(Looks.Field, L(x, z, .04f), new(.26f + .16f * Dice(k, 18), .20f + .10f * Dice(k, 19), .24f + .10f * Dice(k, 20)), Dice(k, 21) * 6, .6f, new(.85f), 12); }
        // What the wind has brought since they swept last.
        for (int k = 0; k < 130; k++) { float x = (Dice(k, 22) - .5f) * 4.6f, z = 1.6f + 13 * Dice(k, 23), a = Dice(k, 24) * Tau, r = .022f + .016f * Dice(k, 25); fine.Stalk(Looks.Straw, L(x, z, .056f), L(x + Cos(a) * r * 2.4f, z + Sin(a) * r * 2.4f, .060f), r, new Vector3(.62f, .46f, .30f) * (.6f + .7f * Dice(k, 26))); }
    }
    /// <summary>Ferns, as they grow over a stone, or bent aside by somebody who wanted to know.</summary>
    private static void Ferns(Maker m, bool parted)
    {
        m.At = Matrix4x4.CreateTranslation(-L(Small_.X, Small_.Y));
        for (int k = 0; k < 26; k++)
        {
            float a = k * 2.4f, r = .16f + .30f * Sqrt(Dice(k, 30)); var root = L(Small_.X + Cos(a) * r, Small_.Y + Sin(a) * r, -.02f); var lean = new Vector3(-Cos(a), 0, -Sin(a)) * (.10f + .32f * Dice(k, 31)); if (parted) { bool front = Sin(a) < .35f; if (front) { lean = new Vector3(Cos(a) >= 0 ? 1 : -1, 0, -.25f) * .55f; root += new Vector3(Cos(a) >= 0 ? .14f : -.14f, 0, 0); } else lean *= .4f; }
            float tall = (.24f + .17f * Dice(k, 32)) * (parted && Sin(a) < .35f ? .42f : 1); Vector3 On(float t) => root + new Vector3(0, tall * Sin(t * 1.9f) / .95f, 0) + lean * t * (1 + .6f * t); m.Tube(Looks.Leafy, [.. Enumerable.Range(0, 9).Select(i => On(i / 8f))], t => .0035f * (1 - .7f * t), new(.55f, .70f, .30f), 5);
            var tone = new Vector3(1.15f, 1.75f, .70f) * (.75f + .6f * Dice(k, 33)); for (int j = 0; j < 17; j++) { float t = .14f + .86f * j / 17; var p = On(t); var way = Vector3.Normalize(On(t + .02f) - On(t - .02f)); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); float l = .082f * Sin(PI * Pow(t, .7f)) + .008f; foreach (int s in (int[])[-1, 1]) m.Stalk(Looks.Leafy, p, p + (side * s + way * .38f) * l - new Vector3(0, .014f, 0), .013f, tone, new(0, -.012f, 0)); }
        }
    }
    private static void Bib(Maker m)
    {
        var at = L(Small_.X, Small_.Y); m.At = Matrix4x4.CreateRotationY(.3f); m.Sheet(Cloth, (u, v) => { float a = (u - .5f) * 2.5f, r = .012f + .012f * v; return new(Sin(a) * (.082f + r), .172f - .105f * v * (1 - .35f * Pow(Abs(u * 2 - 1), 2)) + .003f * Sin(u * 19), -Cos(a) * (.052f + r)); }, 24, 8, -Vector3.UnitZ, (u, v) => new(u * .3f, v * .12f)); m.Lash(Cloth, new(0, .176f, 0), Vector3.UnitY, .066f, .004f, 1); m.At = Matrix4x4.CreateTranslation(-at);
        for (int k = 0; k < 5; k++) Put(m, L(Small_.X - .16f + k * .08f, Small_.Y - .20f - .02f * Sin(k * 1.6f), .03f), 3 + Dice(k, 34), q => Shell(q, .034f, k + 90));
    }
    /// <summary>What Umi carries: a bone from a small whale's ear in a red coat. It is the bone that looks like a face, nobody carved it.</summary>
    private static void Doll(Maker m, bool dressed)
    {
        static Vector3 V(float x, float y, float z) => new(x, y, z); var c = new Clay().Egg(0, V(0, .058f, 0), V(.036f, .050f, .034f), .010f).Egg(0, V(0, .092f, -.010f), V(.030f, .026f, .030f), .012f).Rod(0, V(-.006f, .080f, -.032f), V(.002f, .062f, -.040f), .0075f, .0095f, 1, .010f).Rod(0, V(-.024f, .092f, -.028f), V(.024f, .094f, -.028f), .0060f, .0060f, 1, .008f).Rod(0, V(-.012f, .043f, -.031f), V(.012f, .042f, -.031f), .0060f, .0055f, 1, .006f);
        foreach (int s in (int[])[-1, 1]) c.Cut(V(s * .015f, .081f, -.050f), V(s * .014f, .081f, -.033f), .0065f, .0050f, .004f); c.Cut(V(-.018f, .051f, -.050f), V(.017f, .053f, -.047f), .0042f, .0036f, .003f).Cut(V(.050f, .10f, .010f), V(.030f, .040f, .020f), .014f, .010f, .008f);
        var hide = c.Skin(m.Coarse ? .006f : .0032f); m.Add(Ivory, new Mesh([.. hide.At.Select((p, i) => new Vertex(p, hide.Normal[i], Vector4.One, default))], hide.Faces), Matrix4x4.Identity); if (!dressed) return;
        m.Sheet(Cloth, (u, v) => { float a = u * Tau, open = .5f + .5f * Cos(a), r = .034f + .030f * v + .004f * Sin(a * 7 + 2) * v; return V(Sin(a) * r, .044f - .100f * v + .010f * open * (1 - v), Cos(a) * r * .9f); }, 40, 8, Vector3.UnitX, (u, v) => new(u * .3f, v * .12f), null, (_, _, n) => n); foreach (int s in (int[])[-1, 1]) m.Tube(Cloth, [V(s * .030f, .030f, 0), V(s * .062f, .005f, -.006f), V(s * .084f, -.030f, -.016f)], t => .013f + .008f * t, null, 10, null, 0, true); m.Lash(Looks.Hemp, V(0, .006f, 0), Vector3.UnitY, .043f, .003f, 2);
    }

    /// <summary>The rock: flat, because the sea has gone over it for a long time, with two pools in it, and white with barnacles where the tide ends.</summary>
    private static Vector3 Reefs(float u, float v)
    {
        float a = u * Tau, c = Cos(a), s = Sin(a), round = Pow(Pow(Abs(c), 6) + Pow(Abs(s), 6), -1 / 6f), top = Min(1, v / .62f), down = Max(0, (v - .62f) / .38f); float wild = 1 + .055f * Maker.Wave(c * 3, s * 3 + 5, 4220) + .025f * Maker.Wave(c * 9, s * 9, 4221); var o = new Vector2(c * Broad, s * Long) * (round * wild * top); float edge = S(.90f, 1, top);
        float y = High + .020f + .030f * Maker.Wave(o.X * .8f, o.Y * .8f, 4222) + .006f * Maker.Wave(o.X * 7, o.Y * 7, 4223) - .035f * Pow(1 - Min(1, Abs(Maker.Wave(o.X * .55f + 3, o.Y * .55f, 4229)) * 9), 2) - .16f * edge * edge; foreach (var (p, r) in Pools) y -= .15f * (1 - S(.55f, 1.05f, Vector2.Distance(o, p) / r + .15f * Maker.Wave(o.X * 3, o.Y * 3, 4224)));
        if (down > 0) { float ledge = .30f * Maker.Wave(a * 5, down * 7, 4225) + .16f * Maker.Wave(a * 14, down * 16, 4226); o *= 1 + (.05f * Sin(down * PI) + .16f * down * down + .045f * ledge * Min(1, down * 6)); y -= 5.9f * Pow(down, 1.25f); }
        return new(o.X, y, o.Y);
    }
    private static readonly (Vector2 At, float R)[] Pools = [(new(-1.7f, 2.7f), .95f), (new(1.9f, -2.6f), .72f)];
    private static void Skerry(Maker m)
    {
        m.Sheet(Reef, Reefs, 190, 110, Vector3.UnitY, (u, v) => { var p = Reefs(u, v); return v < .62f ? new(p.X, p.Z) : new(u * 34, p.Y + 9); }, (u, v) => { var p = Reefs(u, v); float band = S(.02f, .20f, p.Y) * (1 - S(.44f, .66f, p.Y)) * S(.35f, .6f, .5f + .5f * Maker.Wave(p.X * 5 + p.Z * 3, p.Y * 6, 4227)), weed = 1 - S(-.15f, .12f, p.Y); var tone = Vector3.Lerp(Vector3.One * (.92f + .30f * Maker.Wave(p.X * 1.7f, p.Z * 1.7f, 4228)), new(2.5f, 2.45f, 2.25f), band * .8f); return new(Vector3.Lerp(tone, new(.55f, .72f, .30f), weed), 1); },
            (u, v, n) => { var p = Reefs(u, v); return v < .62f ? n.Y < 0 ? -n : n : Vector3.Dot(n, new(p.X, .4f, p.Z)) < 0 ? -n : n; });
        foreach (var (p, r) in Pools) m.Turned(Looks.Water, new(p.X, High - .045f, p.Y), [new(0, 0), new(r * 1.02f, 0), new(r * 1.02f, .001f), new(0, .001f)], null, 32);
        for (int k = 0; k < 9; k++) { float a = Dice(k, 40) * Tau; var (p, r) = Pools[k % 2]; Put(m, new(p.X + Cos(a) * r * .45f, High - .115f, p.Y + Sin(a) * r * .45f), a, q => Shell(q, .03f + .02f * Dice(k, 41), k + 120)); }
        // Weed hangs over the edge into the water.
        for (int k = 0; k < 150; k++) { float u = Dice(k, 42); var from = Reefs(u, .64f + .05f * Dice(k, 43)); var out_ = Vector3.Normalize(new Vector3(from.X, 0, from.Z)); m.Stalk(Looks.Leafy, from + out_ * .02f, from + out_ * (.12f + .1f * Dice(k, 44)) - new Vector3(0, .28f + .4f * Dice(k, 45), 0), .045f, new Vector3(.52f, .42f, .14f) * (.6f + .6f * Dice(k, 46)), out_ * .06f); }
    }

    public static void Solids(Plan plan)
    {
        var clear = new Vector4(1, 1, 1, 0); foreach (int s in (int[])[-1, 1]) { plan.Post(World(s * 1.6f, WhaleBody.Jaws), .22f, 3.4f); for (int k = 0; k < WhaleBody.Pairs; k++) plan.Post(World(s * 1.58f, WhaleBody.First + k * WhaleBody.Apart), .15f, 2.6f); }
        plan.Box(World(House_.X, House_.Y), new(.98f, 1.9f, .92f), Turn, clear); plan.Box(World(Great_.X, Great_.Y), new(.86f, 1.6f, .62f), Turn, clear);
        var low = Rock with { Y = Isle.Sea - 5 }; plan.Box(low, new(Broad * 2 - .3f, 5 + High, Long * 2 - 2.6f), 0, clear); plan.Box(low, new(Broad * 2 - 2.8f, 5 + High, Long * 2 - .3f), 0, clear);
    }

    // ---------------------------------------------------------------- the children

    private sealed class Now { public string Text = "", Who = ""; public long Said; public bool Asks; public int Heard, Turns; public readonly Queue<(long At, string Who, string Text, Action? Then)> Next = []; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static Now Of(ProjectGame w) => Games.GetOrCreateValue(w); public static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>They come in the morning, when the nets are out, and nobody asks where they are.</summary>
    public static bool Morning(ProjectGame w) => w.Hour is >= 8 and < 12;
    private static bool Over_(ProjectGame w) => w.Fact("whale.end") != ""; private static bool Has(ProjectGame w) => w.Fact("whale.ear") == "mine"; private static bool Doll(ProjectGame w) => w.Fact("whale.ear") == "" && !Over_(w);
    private static bool Beside_(ProjectGame w) => w.Fact("whale.told") == "truth" || w.Fact("whale.end") == "grave";
    internal static Vector3 Little => World(Small_.X, Small_.Y, .15f); internal static Vector3 Umi => World(Mat_.X, Mat_.Y, .06f); private static Vector3 Sango(ProjectGame w) => Beside_(w) ? World(.45f, 14.2f, .04f) : World(-.75f, 10.3f, .04f);
    private static void Says(ProjectGame w, Now n, string who, string text) { (n.Text, n.Who, n.Said) = (text, who, w.Tick); w.Speak(text, 100 + text.Length * 4); }
    public static Vector3? Mouth(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n.Text == text && w.VoiceTicks > 0 ? (n.Who == "umi" ? Umi : Sango(w)) + new Vector3(0, n.Who == "umi" || Beside_(w) ? .72f : 1.1f, 0) : null;

    /// <summary>Somebody is still speaking and does not want to be asked.</summary>
    internal static bool Speaks(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Next.Count > 0;
    /// <summary>Until which hour one can sleep on the mat of the smallest child: until she comes, or until the bay is dark.</summary>
    internal static float? Until(ProjectGame w) => w.Chapter != Chapter.Free || w.Running != null || w.Rival != null || Tale.Quiet.Here(w) || Tale.Eve.Cut(w) && w.Fact("parade.end") == "" ? null : Doll(w) && !Morning(w) ? 8.3f : w.Fact("whale.end") == "grave" && w.Fact("whale.hand") == "" && w.Hour is > 5.1f and < 18.7f ? 19.6f : null;
    public static bool Asks(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Asks;
    private static (Mantis.Game.PlayerButtons Press, string Text, string Does)[] Sayings(ProjectGame w) => [(Mantis.Game.PlayerButtons.Interact, w.Fact("whale.stone") != "" ? "[look] “It is an ear. It belongs to her child.”" : "[look] “Where did you find it?”", w.Fact("whale.stone") != "" ? "truth" : "where"), w.Charms > 0 ? (Mantis.Game.PlayerButtons.Reload | Mantis.Game.PlayerButtons.Inventory, "[scroll] Offer a charm for it", "charm") : (Mantis.Game.PlayerButtons.Reload | Mantis.Game.PlayerButtons.Inventory, "[scroll] “It is only a stone.”", "lie"), (Mantis.Game.PlayerButtons.Use, "[charm] Let her keep it", "leave")];
    public static (string Do, string Then)[]? Choices(ProjectGame w) => Asks(w) ? [.. Sayings(w).Select(s => (s.Text, ""))] : null;
    public static bool Hands(ProjectGame w, Mantis.Game.PlayerCommand input)
    {
        if (!Asks(w)) return false; var n = Of(w); if (++n.Heard < 30) return true;
        foreach (var (press, _, does) in Sayings(w)) if ((input.Pressed & press) != 0) { n.Asks = false; w.Speak("", 0); Answer(w, n, does); break; } return true;
    }
    private static void Then(ProjectGame w, Now n, int after, string who, string text, Action? then = null) => n.Next.Enqueue((w.Tick + after, who, text, then));
    private static void Answer(ProjectGame w, Now n, string does)
    {
        n.Next.Clear(); switch (does)
        {
            case "where": Then(w, n, 20, "umi", "“Behind the house,” says Umi. “Where the ferns are. It was lying beside the little stone.”"); Then(w, n, 330, "sango", "“There is no little stone,” says Sango. “There is one stone. I wash it.”"); break;
            case "truth":
                w.Facts["whale.told"] = "truth"; Then(w, n, 60, "umi", "Umi holds it to her own ear. “Then it has heard everything I told it,” she says."); Then(w, n, 380, "sango", "“Our grandmother was there,” says Sango. “She said that they were hungry. She did not say that there were two.”");
                Then(w, n, 800, "umi", "“You take it,” says Umi. “I am not allowed down to the water.”", () => { w.Facts["whale.ear"] = "mine"; w.Facts["whale.how"] = "asked"; w.Cue("cloth", Umi, .6f); w.Cue("ear-hum", Umi + new Vector3(0, .4f, 0), .7f); }); break;
            case "charm": w.Charms--; Then(w, n, 40, "umi", "Umi looks at the charm for a long time. “This one does not hum,” she says, and gives you the doll.", () => { w.Facts["whale.ear"] = "mine"; w.Facts["whale.how"] = "charm"; w.Cue("paper", Umi, .6f); w.Cue("ear-hum", Umi + new Vector3(0, .4f, 0), .7f); }); break;
            case "lie": w.Facts["whale.told"] = "lie"; Then(w, n, 30, "umi", "“Stones do not hum,” says Umi."); break;
            default: Then(w, n, 30, "umi", "“It sleeps here at night,” says Umi. “In the house it hums, and then grandmother goes out.”"); break;
        }
    }
    private static void Talk(ProjectGame w, string who)
    {
        var n = Of(w); int k = n.Turns++ ; string One(params string[] all) => all[k % all.Length]; string end = w.Fact("whale.end"), how = w.Fact("whale.how"), told = w.Fact("whale.told");
        if (who == "umi")
        {
            if (Doll(w)) { Says(w, n, "umi", told == "lie" ? "“It was humming again,” says Umi. “All night.”" : "“It hums when it rains,” says Umi. “I do not know what it says.”"); (n.Asks, n.Heard) = (true, 0); w.VoiceTicks = 100000; return; }
            Says(w, n, "umi", end == "sea" ? One("“There are two now,” says Umi. “I counted them from here. One is very small.”", "“She does not call any more,” says Umi. “Now I hear only the rain.”") : end == "grave" ? One("“It hums under there,” says Umi. “But not so loud.”", "“She comes up to the shore at night,” says Umi. “Sango does not believe me.”") : how == "taken" ? "“It is gone,” says Umi. “I think that it went home. It was always looking at the water.”" : One("“Is it far down to the water?” asks Umi.", "“You have to put your light out,” says Umi. “It does not like light. I tried.”")); return;
        }
        Says(w, n, "sango", end == "sea" ? "“I do not have to wash the stone any more,” says Sango. “I do it anyway.”" : end == "grave" || told == "truth" ? One("“Two stones,” says Sango. “Then I need a second cloth.”", "“I asked grandmother,” says Sango. “She said that it was good meat. Then she cried.”") : how == "taken" ? "“She cried all morning,” says Sango. “It was only a bone.”" : One("“We sweep here every morning,” says Sango. “The grown-ups do not come. They say that it is because of their knees.”", "“When we do not sweep, she calls,” says Sango. “When we do, she calls as well.”", "“Umi wants to see her,” says Sango. “One must not take a light down there.”"));
    }

    public static void Step(ProjectGame w)
    {
        Whale.Tick(w); if (Exact.Far(w.Hunter.Feet, Middle) > 170 && !Games.TryGetValue(w, out _)) return; var n = Of(w);
        if (n.Asks && (Exact.Far(w.Hunter.Feet, Umi) > 5 || w.Rival != null || !Morning(w))) { n.Asks = false; w.Speak("", 0); }
        if (n.Next.TryPeek(out var next) && w.Tick >= next.At) { n.Next.Dequeue(); next.Then?.Invoke(); if (Morning(w) && Exact.Far(w.Hunter.Feet, Umi) < 30) Says(w, n, next.Who, next.Text); }
        // It hums in the rain, wherever it is.
        if (w.Tick % 540 == 77 && Skies.Air.Over(w, Middle).Rain > .15f && Hums(w) is { } at && Exact.Far(at, w.Hunter.Feet) < 14) w.Cue("ear-hum", at, Has(w) ? .35f : .8f);
        if (w.Fact("whale.ear") == "sinks" && w.Tick % 60 == 0) { int left = int.TryParse(w.Fact("whale.sinks"), out int t) ? t - 1 : 3; if (left > 0) w.Facts["whale.sinks"] = left.ToString(); else { w.Facts.Remove("whale.sinks"); w.Facts["whale.ear"] = "back"; w.Cue("splash", Back_, .6f); w.Tell("A wave lays it back on the rock. Nobody was there to take it.", 260); } }
    }
    internal static Vector3 Back_ => new(-261.9f, Isle.Sea + High + .05f, 689.4f); internal static Vector3 Step_ => Vector3.Transform(new Vector3(House_.X, Land(House_.X, House_.Y) + .60f, House_.Y - .33f), Place);
    private static Vector3? Hums(ProjectGame w) => Over_(w) ? w.Fact("whale.end") == "grave" ? World(Small_.X, Small_.Y, .1f) : null : w.Fact("whale.ear") switch { "mine" => w.Hunter.Feet + new Vector3(0, .9f, 0), "back" => Back_, "" => Morning(w) ? Umi + new Vector3(0, .4f, 0) : Step_, _ => null };

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var me = w.Hunter.Feet; bool up = Exact.Far(me, Middle) < 24, down = Exact.Far(me, Rock) < 12; if (!up && !down || Asks(w)) yield break; var n = Of(w);
        if (up)
        {
            var small = World(Small_.X, Small_.Y, .15f);
            yield return new("whale.name", World(Great_.X, Great_.Y - .15f, 1.1f), "Read the stone", g => { g.Facts["whale.read"] = "1"; g.Tell("“Whale.” Below it, smaller: “In the winter of hunger every house ate.” The stone is clean.", 330); }) { Reach = 2.5f };
            if (w.Fact("whale.stone") == "") yield return new("whale.ferns", small, "Part the ferns", g => { g.Facts["whale.stone"] = "1"; g.Cue("leaves", small, .8f); g.Tell("A second stone, as high as a hand. Nothing is written on it.", 300); }) { Reach = 2.7f };
            else if (Has(w)) yield return new("whale.bury", small, "Lay the bone under the small stone", g => { g.Facts["whale.end"] = "grave"; g.Facts.Remove("whale.ear"); g.Cue("stone", small, .6f); g.Cue("ear-hum", small, .8f); g.Tell("It hums once more. Down in the bay it is quiet.", 320); }) { Reach = 2.7f };
            if (Morning(w)) { var u = Umi + new Vector3(0, .62f, 0); var s = Sango(w) + new Vector3(0, Beside_(w) ? .62f : 1.05f, 0); if (n.Next.Count == 0) { yield return new("whale.umi", u, Doll(w) ? "Ask about the doll" : "Talk to Umi", g => Talk(g, "umi")) { Reach = 2.8f }; yield return new("whale.sango", s, "Talk to Sango", g => Talk(g, "sango")) { Reach = 2.8f }; } }
            else if (Doll(w)) yield return new("whale.take", Step_, "Take the doll", g => { g.Facts["whale.ear"] = "mine"; g.Facts["whale.how"] = "taken"; g.Cue("cloth", Step_, .6f); g.Cue("ear-hum", Step_, .8f); g.Tell("A doll in a red coat. Its face is a bone, and in the hand it hums.", 300); }) { Reach = 2.5f };
            if (!Morning(w) && Until(w) is { } until && !Doze.Now(w)) yield return new("whale.rest", Umi + new Vector3(0, .1f, 0), Doze.Says(w, until), g => Doze.Begin(g, until)) { Reach = 2.6f };
            if (Has(w)) yield return new("whale.return", Step_, "Lay the doll before the doors", g => { g.Facts.Remove("whale.ear"); g.Facts.Remove("whale.how"); g.Cue("cloth", Step_, .5f); }) { Reach = 2.5f };
        }
        if (!down) yield break; var whale = Whale.Of(w);
        if (Has(w)) yield return new("whale.give", Edge, "Lay the bone into the water", g => { var her = Whale.Of(g); if (her.Now == Whale.Does.Lies) { her.Give(g); return; } g.Facts["whale.ear"] = "sinks"; g.Facts["whale.sinks"] = "4"; g.Cue("splash", Edge, .4f); }) { Reach = 2.9f };
        if (w.Fact("whale.ear") == "back") yield return new("whale.again", Back_, "Pick up the bone", g => { g.Facts["whale.ear"] = "mine"; g.Cue("cup", Back_, .5f); }) { Reach = 2.6f };
        var flank = new Vector3(whale.Mother.At.X - 1.45f, whale.Mother.Sea + .35f, Math.Clamp(me.Z, whale.Mother.At.Z - 1, whale.Mother.At.Z + 4));
        if (whale.Curious) { var brow = whale.Calf.At with { Y = whale.Mother.Sea + .55f } + Exact.Scale(whale.Calf.Ahead, 1.3f); yield return new("whale.calf", brow, "Hold out a hand", g => { Whale.Of(g).Nudged = g.Tick; g.Cue("wade", brow, .5f); g.Cue("whale-answer", brow, .5f); }) { Reach = 3.4f }; }
        if (whale.Warm) yield return new("whale.hand", flank, "Lay a hand on her", g => { Whale.Of(g).Touched = g.Tick; g.Cue("wade", flank, .4f); g.Tell("She is warm.", 260); }) { Reach = 3.7f };
        if (w.Fact("whale.end") == "grave" && whale.Now == Whale.Does.Lies && w.Fact("whale.hand") == "") yield return new("whale.cold", flank, "Lay a hand on the bone", g => { g.Facts["whale.hand"] = "1"; g.Charms++; g.Tell("It is cold, and it trembles a little, like a boat. In the weed between the ribs hangs a charm of the old kind.", 340); g.Cue("paper", flank, .5f); }) { Reach = 3.7f };
        if (w.Fact("whale.end") == "sea" && whale.Now != Whale.Does.Meets && w.Fact("whale.gift") == "") yield return new("whale.gift", Back_, "Pick up what lies on the rock", g => { g.Facts["whale.gift"] = "1"; g.Charms++; g.Cue("paper", Back_, .7f); g.Tell("A strip of black horn from her mouth, with hair along one edge. Somebody could cut a charm from it. Somebody has.", 360); }) { Reach = 2.6f };
    }

    // ---------------------------------------------------------------- the picture

    private sealed record Things_(House All, House Rock, House Shell, House Doll, House Bone, House Wild, House Parted, House Bib, House Broom, House Candle, Mesh Raised, Mesh Afar, Mesh Drum, Mesh Low);
    private static readonly Lazy<Things_> Made = new(() => new(new("whale-shrine", (m, fine, _) => Build(m, fine), 10) { Plain = 45, FineLayer = Shades.Fine }, new("whale-rock", (m, _, _) => Skerry(m), 7) { Plain = 60 }, new("whale-shell", (m, _, _) => Shell(m, .062f, 3), .2f) { Casts = 0b0011, Joined = 0 }, new("whale-doll", (m, _, _) => Doll(m, true), .2f), new("whale-bone", (m, _, _) => Doll(m, false), .2f), new("whale-ferns", (m, _, _) => Ferns(m, false), 1), new("whale-parted", (m, _, _) => Ferns(m, true), 1), new("whale-bib", (m, _, _) => Bib(m), 1), new("whale-broom", (m, _, _) => Broom(m), 1), new("whale-candle", (m, _, _) => { var was = m.At; m.At = Matrix4x4.CreateRotationX(PI) * Matrix4x4.CreateTranslation(0, .045f, 0) * was; Shell(m, .105f, 5); m.At = was; m.Tube(Looks.Cake, [new(0, .01f, 0), new(0, .115f, 0)], v => .021f - .004f * v, new(1.0f, .92f, .78f), 10, null, 0, true); }, .2f),
        WhaleBody.Raised(Land, 1), WhaleBody.Raised(Land, .4f), WhaleBody.Drum(.56f, .46f, 1), WhaleBody.Drum(.56f, .46f, .4f)));
    private static readonly Lazy<Instance[]> Laid = new(() => { var all = new List<Instance>(); float left = .4f; int k = 0; for (int i = 0; i + 1 < Shells.Length; i++) { Vector3 a = Shells[i], d = Exact.Flat(Shells[i + 1] - a); float l = d.Length(); d /= l; for (; left < l; left += .85f + .5f * Dice(k, 50)) { k++; var p = a + d * left + new Vector3(-d.Z, 0, d.X) * (.34f * (k % 2 * 2 - 1) + .22f * (Dice(k, 51) - .5f)); if (OnRock(p, -.3f)) continue; p = Ground.On(p, .022f); float s = .85f + .75f * Dice(k, 52); all.Add(new(Matrix4x4.CreateScale(s) * Matrix4x4.CreateRotationX(.3f * (Dice(k, 53) - .5f)) * Matrix4x4.CreateRotationY(Dice(k, 54) * 6) * Matrix4x4.CreateTranslation(p), new(Vector3.One * (.85f + .3f * Dice(k, 55)), 1))); } left -= l; } return [.. all]; });
    private static Task? _coming;

    /// <summary>The children leave a candle in a shell before the small house every evening. Once somebody has parted the ferns, a smaller one stands before the other stone as well.</summary>
    private static void Burns(Canvas canvas, ProjectGame w, Things_ made, bool other)
    {
        if (!Wary.Dark(w.Hour)) return; var at = World(other ? Small_.X + .10f : .37f, other ? Small_.Y - .42f : House_.Y - .56f, other ? .02f : .03f); if (!canvas.Sees(at, 10, 120)) return;
        float size = other ? .7f : 1; int seed = other ? 83 : 71; made.Candle.Draw(canvas, Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at)); float beat = Skies.Candle.Flicker(canvas.Time, seed); var fire = at + new Vector3(0, .137f * size, 0) + Skies.Candle.Lean(canvas.Time, seed); canvas.Glow(Matrix4x4.CreateScale(.011f, .028f * beat, .011f) * Matrix4x4.CreateTranslation(fire));
        canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, .16f, 0), new Vector3(1, .56f, .24f) * ((other ? .12f : .33f) * beat), other ? 5 : 11, !other && Vector3.Distance(canvas.Eye, at) < 16) with { Scatter = .22f, Falloff = 1.2f, Specular = .3f });
    }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, Middle) is var far && far > 330 && Vector3.Distance(canvas.Eye, Rock) > 330) return;
        _coming ??= OperatingSystem.IsBrowser() ? Task.CompletedTask : Backstage.Run(() => { var t = Made.Value; _ = Laid.Value; foreach (var house in (House[])[t.All, t.Rock, t.Shell, t.Doll, t.Bone, t.Wild, t.Parted, t.Bib, t.Broom, t.Candle]) while (house.Ahead()) { } }); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); if (Show.Stage != null) _coming.Wait();
        Whale.Draw(w, canvas); if (!_coming.IsCompleted) return; var made = Made.Value;
        if (canvas.Sees(Rock, 9, 260)) made.Rock.Draw(canvas, Matrix4x4.CreateTranslation(Rock with { Y = Isle.Sea }));
        var near = Laid.Value.Where(i => Vector3.DistanceSquared(i.Model.Translation, canvas.Eye) < 42 * 42).ToArray(); made.Shell.Many(canvas, near, "way"); string ear = w.Fact("whale.ear"), end = w.Fact("whale.end");
        if (ear == "back" && canvas.Sees(Back_, 1, 40)) made.Bone.Draw(canvas, Matrix4x4.CreateRotationX(1.3f) * Matrix4x4.CreateRotationY(.8f) * Matrix4x4.CreateTranslation(Back_)); if (!canvas.Sees(World(0, 8), 12, 230)) return;
        made.All.Draw(canvas, Place); canvas.Scene.Batches.Add(WhaleBody.Laid(far < 38 ? made.Raised : made.Afar, Place, "whale-gate")); foreach (var (at, turn, id) in (((Vector3, float, string)[])[(L(House_.X, House_.Y, -.03f), 0, "whale-foot")])) canvas.Scene.Batches.Add(WhaleBody.Laid(far < 38 ? made.Drum : made.Low, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at) * Place, id)); if (far > 60) return;
        bool parted = w.Fact("whale.stone") != ""; var low = Matrix4x4.CreateTranslation(L(Small_.X, Small_.Y)) * Place; (parted ? made.Parted : made.Wild).Draw(canvas, low); if (Beside_(w)) made.Bib.Draw(canvas, low);
        Burns(canvas, w, made, false); if (parted) Burns(canvas, w, made, true);
        if (Doll(w) && !Morning(w)) made.Doll.Draw(canvas, Matrix4x4.CreateRotationX(-.25f) * Matrix4x4.CreateRotationY(Turn + .15f) * Matrix4x4.CreateTranslation(Step_ + new Vector3(0, .055f, 0)));
        if (!Morning(w)) { made.Broom.Draw(canvas, Matrix4x4.CreateRotationZ(-.25f) * Matrix4x4.CreateRotationY(.12f) * Matrix4x4.CreateTranslation(L(-.86f, 12.36f, .02f)) * Place); return; }
        var n = Of(w); var you = canvas.Eye; bool talks = w.VoiceTicks > 0 && w.Voice == n.Text; Vector3 Toward(Vector3 from, Vector3 to) => Vector3.Normalize(Exact.Flat(to - from)); string? Said(string who) => talks && n.Who == who && n.Text.Contains('“') ? n.Text[n.Text.IndexOf('“')..] : null; float since = (w.Tick - n.Said) / 60f;
        var umi = Umi; bool close = Exact.Far(umi, w.Hunter.Feet) < 5; var toBay = Toward(umi, World(9, 8)); var ahead = close ? Vector3.Normalize(Vector3.Lerp(toBay, Toward(umi, w.Hunter.Feet), .55f)) : toBay; People.Draw(canvas, new("umi", umi, ahead, close ? you : World(40, 9, 1), true, Said("umi"), since, Barefoot: true, Bow: .06f)); if (Doll(w)) made.Doll.Draw(canvas, Matrix4x4.CreateRotationX(-.35f) * Matrix4x4.CreateRotationY(Atan2(-ahead.X, -ahead.Z)) * Matrix4x4.CreateTranslation(umi + ahead * .25f + new Vector3(0, .27f, 0)), moves: true);
        var sango = Sango(w); bool kneels = Beside_(w), sees = Exact.Far(sango, w.Hunter.Feet) < 3.5f || Said("sango") != null; var front = kneels ? Toward(sango, World(Small_.X, Small_.Y)) : Said("sango") != null ? Toward(sango, w.Hunter.Feet) : Toward(sango, World(.6f, 6)); People.Draw(canvas, new("sango", sango, front, sees ? you : kneels ? World(Small_.X, Small_.Y, .1f) : null, kneels, Said("sango"), since, Barefoot: true, Does: kneels || Said("sango") != null ? Work.None : Work.Sweeps));
    }
}
