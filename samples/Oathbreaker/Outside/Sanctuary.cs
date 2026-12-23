using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The chapel and the great hall from outside. Their windows are true holes that meet the openings of the inside, where the glass stands.
/// The hall's roof has burnt: rafters and patches of slate, so that the sky shows wherever the vault below falls.
/// </summary>
internal static class Sanctuary
{
    private const float Side = ChapelHalf + 1, Front = ChapelSouth + 1, Back = ChapelNorth - 1, Eaves = ChapelTall + .35f, Ridge = 26.5f, HallSide = HallHalf + 1, HallFront = HallSouth + .9f, HallBack = HallNorth - 1, HallEaves = 20.6f, HallRidge = 37;
    public static readonly float[] ChapelWindows = [-15.5f, -22.5f, -29.5f, -36.5f], HallWindows = [-52, -60, -68, -76, -84, -94];

    public static void Solids(Level level)
    {
        // The portal's jambs stand out of the front, and so do the two piers beside it.
        foreach (int s in (int[])[-1, 1]) { level.Box(s > 0 ? 1.5f : -2.75f, s > 0 ? 2.75f : -1.5f, 0, 5, Front, Front + .55f); level.Box(s * 8.9f - .75f, s * 8.9f + .75f, 0, 12, Front, Front + 1.35f); var b = Bowl(s); level.Box(b.X - .5f, b.X + .5f, 0, 1.3f, b.Z - .5f, b.Z + .5f); }
    }

    /// <summary>Two torches still burn beside the door that is barred, and two great bowls before it.</summary>
    public static void Lights(in Sight sight) { sight.Fires.Add(new(Flame.Torch, Lamp + Kit.TorchFire(-Vector3.UnitX))); foreach (int s in (int[])[-1, 1]) { sight.Fires.Add(new(Flame.Torch, Torch(s) + Kit.TorchFire(Vector3.UnitZ))); sight.Fires.Add(new(Flame.Brazier, Bowl(s) + new Vector3(0, Kit.BowlFire, 0), 1.1f, Light: 1.6f)); } }
    private static Vector3 Bowl(int side) => new(side * 6.6f, 0, Front + 3.6f);
    private static readonly Vector3 Lamp = new(-Side, Gallery + 2.35f, RoofBridgeZ + 1.95f);
    private static Vector3 Torch(int side) => new(side * 3.55f, 2.6f, Front);

    public static void Build(Masonry st, Gothic far)
    {
        BuildFront(st, far); Kit.Torch(st, Lamp, -Vector3.UnitX, 4088); foreach (int s in (int[])[-1, 1]) Kit.Torch(st, Torch(s), Vector3.UnitZ, (uint)(4090 + s)); var way = new Masonry.Way(90, p => p.Y < 0 ? .6f : .06f, p => p.Y > 13 ? .03f : .006f, p => Relief.Smooth(1, -2, p.Y) * .6f);
        // The chapel's long sides. The crypt reaches under the eastern one.
        foreach (int s in (int[])[-1, 1])
        {
            var a = new Vector2(s * Side, s < 0 ? Back : Front); var b = new Vector2(s * Side, s < 0 ? Front : Back); float U(float z) => Abs(z - a.Y); var gaps = new List<Gap>(); uint seed = s < 0 ? 4100u : 4200u; var o = new Vector3(s, 0, 0);
            foreach (float z in ChapelWindows) { if (s < 0 && z > -16) continue; Kit.Opening(gaps, U(z), 9.6f, .8f, 2.6f, 1.55f); Kit.Pointed(st, new(s * Side, 9.6f, z), o, .8f, 2.6f, 1.55f, seed + (uint)-z, .36f); }
            if (s < 0) { Kit.Opening(gaps, U(RoofBridgeZ), Gallery, RoofBridgeHalf, 1.9f, 1.3f); Kit.Pointed(st, new(-Side, Gallery, RoofBridgeZ), o, RoofBridgeHalf, 1.9f, 1.3f, seed + 60, .55f, false); }
            float foot = s > 0 ? -1 : -2.6f; st.Wall(a, b, foot, Eaves, way with { Seed = 90 + s }, [.. gaps]); var track = Kit.Line(a, b); float run = Front - Back; Kit.String(st, track, 0, run, 8.6f, seed + 61); if (s < 0) Kit.Icicles(st, track, 0, run, _ => 8.6f, .13f, seed + 63, .6f, .5f); Kit.Row(st, track, 0, run, Eaves - .1f, .42f, .3f, .34f, .95f, seed + 62, chips: .35f, cut: (p, size) => { if (p.Y < 0 && p.Z > 0) p.Z *= .45f + .55f * (p.Y / size.Y + .5f) * 2; return p; });
            foreach (float z in (float[])[-19, -26, -33, -40.2f]) { Kit.Pier(st, new(s * Side, foot, z), o, 1.1f, 1.7f, 13.8f, seed + 70 + (uint)-z); far.Pinnacle(new(s * (Side + .28f), 13.7f, z), .72f, 1.9f, 3.4f, thorns: .2f); }
            // Posts of the dark core stand between the windows.
            var stops = new List<float> { Front - .13f }; foreach (float z in ChapelWindows) if (!(s < 0 && z > -16)) { stops.Add(z + 1.05f); stops.Add(z - 1.05f); } else { stops.Add(RoofBridgeZ + 1.35f); stops.Add(RoofBridgeZ - 1.35f); } stops.Add(Back + .13f);
            float x0 = Min(s * (Side - .13f), s * (Side - .22f)), x1 = Max(s * (Side - .13f), s * (Side - .22f)); for (int k = 0; k + 1 < stops.Count; k += 2) st.Core(new(x0, foot, stops[k + 1]), new(x1, Eaves, stops[k])); for (int k = 1; k + 1 < stops.Count; k += 2) { bool door = s < 0 && k == 1; st.Core(new(x0, foot, stops[k + 1]), new(x1, door ? Gallery - .1f : 9.5f, stops[k])); st.Core(new(x0, door ? Gallery + 3.3f : 13.9f, stops[k + 1]), new(x1, Eaves, stops[k])); }
            Vector3 low = new(s * (Side + .55f), Eaves + .2f, Front + .1f), end = low with { Z = Back - .2f }, ridge = new(0, Ridge, Front + .1f), last = ridge with { Z = Back - .2f }; bool Lost(float u, float v) => Relief.Cloud(new(u * 7, v * 2.4f, s * 3 + 9), 3, 17) > .52f - .25f * v || s > 0 && Pow((u - .42f) / .13f, 2) + Pow((v - .52f) / .34f, 2) < 1 + .4f * Relief.Noise(new(u * 40, v * 7, 1), 18);
            if (s > 0) Kit.Pitch(st, low, end, ridge, last, 4300, Lost); else Kit.Pitch(st, end, low, last, ridge, 4400, (u, v) => Lost(1 - u, v));
        }
        for (float z = Front - .5f; z > Back; z -= .62f) { float at = z; far.Pinnacle(new(0, Ridge - .1f, at), .10f, .12f, .55f, thorns: 0); }
        Gable(st, new(Side, Back), new(-Side, Back), -2.6f, Eaves, Ridge, way with { Seed = 97, Scale = 2 }, 4450, [new(Side - 2.1f, Side + 2.1f, -.4f, 5.2f)]);
        BuildHall(st, far);
        // The passage of the stairs between the two.
        foreach (int s in (int[])[-1, 1]) { st.Wall(new(s * (AnteHalf + 1), s < 0 ? AnteNorth : Back), new(s * (AnteHalf + 1), s < 0 ? Back : AnteNorth), -2.6f, 9.2f, way with { Seed = 99 + s, Scale = 2 }); Vector3 a = new(s * (AnteHalf + 1.4f), 9.2f, Back), b = a with { Z = HallFront }, c = new(0, 12.5f, Back), d = c with { Z = HallFront }; if (s > 0) Kit.Pitch(st, a, b, c, d, 4470, (_, _) => false, .45f, 2); else Kit.Pitch(st, b, a, d, c, 4480, (_, _) => false, .45f, 2); st.Core(new(s < 0 ? -AnteHalf - .87f : AnteHalf + .75f, -2.6f, AnteNorth), new(s < 0 ? -AnteHalf - .75f : AnteHalf + .87f, 9.2f, Back)); }
    }

    // A gable wall from a to b with a slope to its peak on both sides, topped by slabs.
    private static void Gable(Masonry st, Vector2 a, Vector2 b, float bottom, float eaves, float peak, Masonry.Way way, uint seed, List<Gap>? gaps)
    {
        var track = Kit.Line(a, b); float run = Vector2.Distance(a, b); float Top(float u) => eaves + (peak - eaves) * (1 - Abs(u / run * 2 - 1)); float Along(Vector3 p) => Vector2.Distance(a, new(p.X, p.Z)); var loss = way.Loss; st.Wall(a, b, bottom, peak, way with { Loss = p => p.Y > Top(Along(p)) - .1f ? 1 : loss?.Invoke(p) ?? 0 }, [.. gaps ?? []]);
        float slope = Atan2(peak - eaves, run / 2), length = Sqrt((peak - eaves) * (peak - eaves) + run * run / 4); int count = (int)(length / .95f); var (_, o) = track(0); var along = Vector3.Cross(Vector3.UnitY, o);
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < count; k++) { float t = (k + .5f) / count, u = s < 0 ? t * run / 2 : run - t * run / 2; var at = track(u).At with { Y = Top(u) + .12f } - o * .22f; st.Block(at, new(length / count - .02f, .34f, .82f), Quaternion.CreateFromAxisAngle(o, -s * slope) * Quaternion.CreateFromRotationMatrix(new(along.X, along.Y, along.Z, 0, 0, 1, 0, 0, o.X, o.Y, o.Z, 0, 0, 0, 0, 1)), seed + (uint)(k + (s > 0 ? 40 : 0)), .035f, .012f, .4f); }
        st.Core(s => { var c = new Skin(.12f, .5f, -1, 0).Color; Vector3 P(float u, float y, float back) => track(u).At with { Y = y } - o * back; foreach (float back in (float[])[.16f, .7f]) { var (l, r, m) = (P(0, eaves, back), P(run, eaves, back), P(run / 2, peak - .1f, back)); var n = back < .3f ? o : -o; uint i = s.Add(l, n, c), j = s.Add(r, n, c), k = s.Add(m, n, c); if (back < .3f) s.Triangle(i, j, k); else s.Triangle(j, i, k); } });
    }

    private static void BuildFront(Masonry st, Gothic far)
    {
        var way = new Masonry.Way(110, p => p.Y < 1.2f ? .4f : .03f, p => p.Y > 16 ? .03f : .004f, p => Relief.Smooth(1.6f, 0, p.Y) * .7f); var gaps = new List<Gap>(); const float half = 1.5f, jamb = 2.7f, rise = 2.3f;
        // The portal: four arches one inside the other, each a step further back.
        Kit.Opening(gaps, Side, -.4f, half + .78f, jamb + .4f, rise + 1.05f); Kit.Opening(gaps, Side, 6.2f, 1.9f, 3.8f, 2.83f); Kit.Opening(gaps, Side, 17.6f, .75f, .5f, 1.25f);
        for (int k = 0; k < 4; k++) { float grow = k * .27f; Kit.Pointed(st, new(0, 0, Front - .18f + k * .20f), Vector3.UnitZ, half + grow, jamb, rise + grow * 1.25f, 4500 + (uint)k * 7, .42f, false, .1f); }
        // Slender shafts stand in the steps, with rings and leaves at the top.
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 3; k++) { float x = s * (half + .20f + k * .27f), z = Front + .10f + k * .20f; int n = k; st.Work(new(x, 1.5f, z), (shape, level) => { Timber.Round(shape, level, [new(x, .22f, z), new(x, jamb - .30f, z)], .072f, .070f, (uint)(4540 + n), new Skin(1, .5f, .3f + .1f * n), .3f, .003f); shape.Hew(new(.24f, .24f, .24f), p => new Vector3(x, .11f, z) + p * (p.Y > .06f ? .8f : 1), new(1, .5f, .4f), (uint)(4550 + n), level, .02f, .004f, .2f); shape.Hew(new(.25f, .32f, .25f), p => new Vector3(x, jamb - .15f, z) + new Vector3(p.X * (.62f + 1.15f * (p.Y + .16f)), p.Y, p.Z * (.62f + 1.15f * (p.Y + .16f))), new(1, .5f, .5f), (uint)(4560 + n), level, .02f, .012f, .2f, .06f); }); }
        Kit.Pointed(st, new(0, 6.2f, Front), Vector3.UnitZ, 1.9f, 3.8f, 2.83f, 4570, .34f); Kit.Pointed(st, new(0, 17.6f, Front), Vector3.UnitZ, .75f, .5f, 1.25f, 4580, .5f);
        Gable(st, new(-Side, Front), new(Side, Front), -.4f, Eaves + .4f, Ridge + .7f, way, 4600, gaps); var front = Kit.Line(new(-Side, Front), new(Side, Front)); Kit.Icicles(st, front, 1.8f, Side - 2.9f, _ => 5.35f, .13f, 4655, .6f, .55f); Kit.Icicles(st, front, Side + 2.9f, 2 * Side - 1.8f, _ => 5.35f, .13f, 4656, .6f, .55f); Kit.String(st, front, 0, Side - 2.9f, 5.35f, 4650); Kit.String(st, front, Side + 2.9f, 2 * Side, 5.35f, 4651); Kit.String(st, front, 0, 2 * Side, 14.4f, 4652, .2f, .32f);
        Window(st, new(0, 6.2f, Front)); foreach (int s in (int[])[-1, 1]) Kit.Bowl(st, Bowl(s), (uint)(4900 + s * 20), ground: Ward.Top);
        // Blind lancets on both sides of the window, where saints stood before the siege.
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 2; k++) { var at = new Vector3(s * (3.75f + k * 1.95f), 7.1f, Front); Statue(st, at + new Vector3(0, .1f, .22f), s * .25f, 4700 + (uint)(k + s + 1), k == 0 && s < 0 || k == 1 && s > 0); foreach (var (y, wide, deep) in (ReadOnlySpan<(float, float, float)>)[(.02f, .96f, .74f), (-.13f, .80f, .58f), (-.28f, .60f, .42f), (-.42f, .38f, .28f)]) st.Block(at + new Vector3(0, y, deep / 2 - .15f), new(wide, .145f, deep), Quaternion.Identity, 4720 + (uint)(k * 3 + s + 1) * 5 + (uint)(y * -10 + 1), .045f, .010f, .4f); for (int j = 0; j < 3; j++) st.Block(at + new Vector3(0, 2.55f + j * .22f, .22f - j * .02f), new(.96f - j * .26f, .22f, .74f - j * .2f), Quaternion.Identity, (uint)(4730 + k * 6 + (s > 0 ? 3 : 0) + j), .03f, .01f, .4f); far.Pinnacle(at + new Vector3(0, 3.15f, .16f), .20f, .1f, 1.5f, thorns: .1f); }
        foreach (int s in (int[])[-1, 1]) { Kit.Pier(st, new(s * 8.9f, -.3f, Front), Vector3.UnitZ, 1.5f, 1.35f, 16.2f, (uint)(4800 + s)); far.Pinnacle(new(s * 8.9f, 16.1f, Front + .1f), 1.15f, 2.6f, 6.2f, thorns: .3f); Kit.Corner(st, s * Side, Front, -s, -1, -.4f, Eaves, (uint)(4820 + s)); }
        st.Core(new(-Side + .13f, -.4f, Front - .87f), new(-2.6f, Eaves, Front - .16f)); st.Core(new(2.6f, -.4f, Front - .87f), new(Side - .13f, Eaves, Front - .16f)); st.Core(new(-2.6f, 5.7f, Front - .87f), new(2.6f, 6.0f, Front - .16f)); st.Core(new(-2.6f, 13.1f, Front - .87f), new(2.6f, Eaves, Front - .16f)); foreach (int s in (int[])[-1, 1]) st.Core(new(s < 0 ? -2.6f : 2.15f, 6, Front - .87f), new(s < 0 ? -2.15f : 2.6f, 13.1f, Front - .16f));
    }

    /// <summary>The door's outer face, oak under iron, for as long as it is barred. Whoever draws the open leaves draws them whole.</summary>
    public static void BuildDoor(Masonry st)
    {
        const float jamb = 2.7f;
        foreach (int s in (int[])[-1, 1]) st.Work(new(0, 2, Front - .3f), (shape, level) => { for (int k = 0; k < 6; k++) { float x = s * (.13f + k * .245f), up = jamb + Max(0, Sqrt(Max(0, 2.51f * 2.51f - Pow(Abs(x) + 1.01f, 2)))); Timber.Beam(shape, level, new(x, .02f, Front - .38f), new(x, up, Front - .38f), .238f, .10f, (uint)(4830 + k + (s > 0 ? 8 : 0)), Vector3.UnitZ, skin: new Skin(.8f, .5f, 0, .3f)); } }, StoneLook.Wood);
        st.Work(new(0, 2, Front - .3f), (shape, level) => { foreach (int s in (int[])[-1, 1]) { for (int k = 0; k < 4; k++) { float y = .45f + k * .95f, z = Front - .322f; Timber.Beam(shape, level, new(s * 1.46f, y, z), new(s * .32f, y, z), .012f, .085f, 4860, round: .3f); foreach (int f in (int[])[-1, 1]) Timber.Round(shape, level, [new(s * .34f, y, z), new(s * .22f, y + f * .05f, z), new(s * .20f, y + f * .14f, z), new(s * .29f, y + f * .16f, z)], .014f, .008f, 4861, cell: .06f); } Timber.Ring(shape, level, new(s * .16f, 1.25f, Front - .28f), new Vector3(0, .15f, 1), .085f, .018f, .018f, 4862, round: 1); } }, StoneLook.Iron);
    }

    // Two lights and a ring of stone, glazed. The candles behind it are the only warm thing in the court.
    private static void Window(Masonry st, Vector3 sill)
    {
        const float half = 1.9f, jamb = 3.8f, rise = 2.83f, spring = 3.35f; float radius = (half * half + rise * rise) / (2 * half); var back = new Vector3(0, 0, -.27f);
        for (int k = 0; k < 7; k++) st.Block(sill + back + new Vector3(0, .02f + (k + .5f) * .56f, 0), new(.17f, .55f, .26f), Quaternion.Identity, 4940 + (uint)k, .035f, .005f, .25f);
        foreach (int s in (int[])[-1, 1])
        {
            st.Arch(sill + back + new Vector3(s * .985f, spring, 0), Vector3.UnitX, Vector3.UnitZ, .80f, .13f, .24f, 1, (uint)(4950 + s), 1.38f, .40f, bevel: .03f, chips: .2f);
            for (int k = 0; k < 5; k++) { st.Block(sill + back + new Vector3(s * 1.86f, .02f + (k + .5f) * .67f, 0), new(.13f, .66f, .24f), Quaternion.Identity, 4960 + (uint)(k + (s > 0 ? 8 : 0)), .03f, .005f, .25f); }
        }
        // The ring above them, in eight stones.
        var eye = sill + back + new Vector3(0, spring + 1.72f, 0); for (int k = 0; k < 8; k++) { float a = (k + .5f) * Tau / 8, tone = new Dice(k, 5).Next(); uint seed = 4980 + (uint)k; st.Work(eye, (shape, level) => shape.Hew(new(Tau / 8 * .61f - .01f, .13f, .24f), p => { float b = a + p.X / .61f, r = .61f + p.Y; return eye + new Vector3(Sin(b) * r, Cos(b) * r, p.Z); }, new(1, .5f, tone), seed, level, .03f, .004f, .2f, .12f)); }
        st.Work(sill + new Vector3(0, 2, 0), (shape, level) => { for (int k = 1; k < 6; k++) Timber.Round(shape, level, [sill + back + new Vector3(-half, k * .72f, .02f), sill + back + new Vector3(half, k * .72f, .02f)], .012f, .012f, 4990 + (uint)k, cell: 1); }, StoneLook.Iron);
        st.Work(sill + new Vector3(0, 2, 0), (shape, level) =>
        {
            // One sheet of glass in the shape of the opening.
            float Wide(float y) => y <= jamb ? half : Max(0, Sqrt(Max(0, radius * radius - (y - jamb) * (y - jamb))) - (radius - half)); const int rows = 14; int first = shape.Vertices.Count; var o = sill + back + new Vector3(0, 0, -.06f);
            for (int k = 0; k <= rows; k++) { float y = k < 4 ? jamb * k / 4 : jamb + rise * (k - 4) / (rows - 4) * .999f; foreach (int s in (int[])[-1, 0, 1]) { float x = s * (Wide(y) + .02f); shape.Add(o + new Vector3(x, y, 0), Vector3.UnitZ, new Skin(1, .5f, .3f).Color, new(x, y)); } }
            for (int k = 0; k < rows; k++) for (int j = 0; j < 2; j++) { uint a = (uint)(first + k * 3 + j); shape.Quad(a, a + 1, a + 4, a + 3); }
        }, StoneLook.Glass);
    }

    // A sworn knight in a long mantle and a hood, both hands on the sword that stands before him. Two of the four lost their heads, and all of them their faces.
    private static void Statue(Masonry st, Vector3 foot, float turn, uint seed, bool headless) => st.Work(foot + new Vector3(0, 1, 0), (shape, level) =>
    {
        int sides = level == 0 ? 40 : level == 1 ? 20 : 10, rings = level == 0 ? 34 : level == 1 ? 16 : 7, first = shape.Vertices.Count, start = shape.Indices.Count; var dice = new Dice((int)seed); float phase = dice.Range(0, 6); var spin = Quaternion.CreateFromYawPitchRoll(turn, 0, 0); float tall = headless ? 1.62f : 1.93f;
        float Wide(float y) => y < .1f ? .30f : y < 1.05f ? float.Lerp(.29f, .215f, (y - .1f) / .95f) : y < 1.38f ? float.Lerp(.215f, .245f, (y - 1.05f) / .33f) : y < 1.56f ? float.Lerp(.245f, .085f, Pow((y - 1.38f) / .18f, 1.6f)) : y < 1.64f ? .085f : .115f * Sqrt(Max(.01f, 1 - Pow((y - 1.775f) / .155f, 2)));
        for (int k = 0; k <= rings; k++) for (int j = 0; j <= sides; j++)
        {
            float y = tall * k / rings, a = (j % sides) * Tau / sides, r = Wide(y), body = Relief.Smooth(1.5f, 1.2f, y), folds = body * (.030f + .018f * Relief.Smooth(1, .1f, y)) * Sin(a * 9 + phase + 1.6f * Sin(y * 2.3f + a)) * (.6f + .4f * Relief.Noise(new(Sin(a) * 2, y * 1.6f, Cos(a) * 2), 3)); if (headless && y > 1.55f) r *= 1 - .8f * Relief.Smooth(1.56f, 1.62f, y) * (.6f + .4f * Relief.Noise(new(Sin(a) * 3, 1, Cos(a) * 3), 4));
            // The hood stands around a face that somebody has struck off.
            float before = Turn.Wrap(a); r += .040f * Relief.Smooth(1.57f, 1.66f, y) * Relief.Smooth(1.95f, 1.86f, y); r *= 1 - .62f * Exp(-Pow(before / .66f, 4)) * Exp(-Pow((y - 1.765f) / .105f, 4)); var p = new Vector3(Sin(a) * (r + folds), y, Cos(a) * (r * .78f + folds)); shape.Add(foot + Vector3.Transform(p, spin), Vector3.UnitY, new Skin(.7f + .3f * Math.Clamp(folds * 20 + .5f, 0, 1), Math.Clamp(.5f + folds * 7, 0, 1), .6f).Color);
        }
        for (int k = 0; k < rings; k++) for (int j = 0; j < sides; j++) { uint a = (uint)(first + k * (sides + 1) + j), b = a + 1, d = a + (uint)sides + 1, c = d + 1; shape.Quad(a, b, c, d); } shape.Soften(first, start);
        if (level == 2) return; Vector3 P(float x, float y, float z) => foot + Vector3.Transform(new(x, y, z), spin); var ahead = Vector3.Transform(Vector3.UnitZ, spin); var pale = new Skin(1, .5f, .6f);
        // Wide sleeves, the hands one over the other, and the sword with its point between the feet.
        foreach (int s in (int[])[-1, 1])
        {
            Timber.Sweep(shape, level, seed + 20, .62f, t => { var a = P(s * .215f, 1.42f, .01f); var b = P(s * .325f, 1.10f, .09f); var c = P(s * .045f, 1.075f, .285f); return Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t); }, _ => Vector3.UnitY, t => new Vector2(.135f + .025f * t, .150f + .075f * t * t), 1, pale, .045f, .008f);
            shape.Hew(new(.085f, .070f, .095f), p => P(s * .012f + p.X, 1.075f + s * .030f + p.Y, .300f + p.Z), pale, seed + 30 + (uint)s, level, .02f, .003f, .2f, .05f);
        }
        Timber.Beam(shape, level, P(0, .99f, .305f), P(0, .02f, .33f), .078f, .034f, seed + 40, ahead, round: .5f, skin: pale, rough: .003f); Timber.Beam(shape, level, P(-.165f, .985f, .305f), P(.165f, .985f, .305f), .040f, .044f, seed + 41, ahead, round: .4f, skin: pale, rough: .003f);
        Timber.Round(shape, level, [P(0, .98f, .305f), P(0, 1.165f, .303f)], .020f, .020f, seed + 42, pale, .05f, .002f); shape.Hew(new(.072f, .062f, .050f), p => P(p.X, 1.185f + p.Y, .303f + p.Z), pale, seed + 43, level, .018f, .003f, .2f, .04f);
    });

    private static void BuildHall(Masonry st, Gothic far)
    {
        var way = new Masonry.Way(130, null, p => p.Y > 18 ? .02f : .003f, Scale: 2);
        foreach (int s in (int[])[-1, 1])
        {
            var a = new Vector2(s * HallSide, s < 0 ? HallBack : HallFront); var b = new Vector2(s * HallSide, s < 0 ? HallFront : HallBack); float U(float z) => Abs(z - a.Y); var gaps = new List<Gap>(); uint seed = s < 0 ? 5000u : 5200u; var o = new Vector3(s, 0, 0);
            foreach (float z in HallWindows) { float half = z < -90 ? 2.18f : 1.45f, rise = z < -90 ? 2.84f : 2.84f; Kit.Opening(gaps, U(z), 7, half, 7.06f, rise); Kit.Pointed(st, new(s * HallSide, 7, z), o, half, 7.06f, rise, seed + (uint)-z, .36f); }
            st.Wall(a, b, -3, HallEaves, way with { Seed = 130 + s }, [.. gaps]); var track = Kit.Line(a, b); float run = HallFront - HallBack; Kit.Row(st, track, 0, run, HallEaves - .2f, .6f, .3f, .45f, 1.4f, seed + 110, chips: .3f); Kit.Row(st, track, 0, run, HallEaves + .4f, .9f, 0, .4f, 1.5f, seed + 111, chips: .5f, gone: p => Relief.Noise(new(p.Z * .3f, s, 0), 5) > .25f);
            float x0 = Min(s * (HallSide - .13f), s * (HallSide - .22f)), x1 = Max(s * (HallSide - .13f), s * (HallSide - .22f)), last = HallFront - .1f; foreach (float z in HallWindows) { float w = z < -90 ? 2.4f : 1.7f; st.Core(new(x0, -3, z + w), new(x1, HallEaves, last)); st.Core(new(x0, -3, z - w), new(x1, 6.9f, z + w)); st.Core(new(x0, 17.1f, z - w), new(x1, HallEaves, z + w)); last = z - w; } st.Core(new(x0, -3, HallBack + .1f), new(x1, HallEaves, last));
            // Buttresses like claws: piers that stand off, with arches that lean on the wall.
            foreach (float z in (float[])[-48.2f, -56, -64, -72, -80, -88.6f, -99.4f]) { far.Buttress(new(s * (HallSide + 3.6f), -7, z), o, 1.5f, 1.8f, 21, 5.2f); far.Buttress(new(s * (HallSide + 3.6f), -7, z), -o, 1.5f, .9f, 21, 0); far.Flyer(new(s * (HallSide + 3.4f), 13.4f, z), new(s * (HallSide - .05f), 19, z), .8f, 1.1f); Kit.Pier(st, new(s * HallSide, -3, z), o, 1.2f, .8f, 19.8f, seed + 120 + (uint)-z, .9f); }
            Vector3 low = new(s * (HallSide + .6f), HallEaves + .5f, HallFront), end = low with { Z = HallBack }, ridge = new(0, HallRidge, HallFront), far2 = ridge with { Z = HallBack }; bool Lost(float u, float v) => Relief.Cloud(new(u * 8, v * 2.6f, s * 4 + 5), 3, 27) > -.30f + .5f * Pow(1 - v, 3); if (s > 0) Kit.Pitch(st, low, end, ridge, far2, 5400, Lost, .5f, 1.5f); else Kit.Pitch(st, end, low, far2, ridge, 5500, (u, v) => Lost(1 - u, v), .5f, 1.5f);
        }
        var south = new List<Gap>(); foreach (int s in (int[])[-1, 1]) { Kit.Opening(south, HallSide + s * 11.5f, 7, 1.45f, 7.06f, 2.84f); Kit.Pointed(st, new(s * 11.5f, 7, HallFront), Vector3.UnitZ, 1.45f, 7.06f, 2.84f, (uint)(5600 + s), .36f); } south.Add(new(HallSide - 2.6f, HallSide + 2.6f, -9, 9)); Kit.Opening(south, HallSide, 23.5f, 1.8f, 3.2f, 2.9f); Kit.Pointed(st, new(0, 23.5f, HallFront), Vector3.UnitZ, 1.8f, 3.2f, 2.9f, 5610, .5f);
        Gable(st, new(-HallSide, HallFront), new(HallSide, HallFront), -3, HallEaves + .3f, HallRidge + .8f, way with { Seed = 140 }, 5620, south); foreach (int s in (int[])[-1, 1]) far.Tower(new(s * (HallSide + .6f), HallFront - .8f), 2.1f, -7, 27, 11, 8, thorns: .35f, storey: 7);
        // The north wall with its rose. Only the sky sees it.
        Gable(st, new(HallSide, HallBack), new(-HallSide, HallBack), -3, HallEaves + .3f, HallRidge + .8f, new Masonry.Way(141, Loss: p => new Vector2(p.X, p.Y - RoseWindow.Y).Length() < RoseRadius + .35f || Abs(Abs(p.X) - 11.5f) < 1.7f && p.Y is > 7 and < 16.8f ? 1 : 0, Scale: 2), 5700, null);
        foreach (int s in (int[])[-1, 1]) far.Tower(new(s * (HallSide + .6f), HallBack + .8f), 2.3f, -9, 30, 13, 8, thorns: .35f, storey: 7);
    }
}
