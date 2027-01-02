using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Hounds;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The long road over the pass in three stretches, each with a face of its own, so that one knows from a single picture where one is. From the shut gate to the forty men goes the sledge road: two lines of runners and
/// tall poles with straw that show the way when everything is white. The ridge belongs to the wolves: a rope with paper hangs across the road at both ends, and between them somebody has walked whose prints are as long as an arm.
/// Down to Yunomori the wind has its way: it lays drifts across the road, has bent every tree to one side, and at a wall of rock a fall has frozen. The common tracks of Art/island/snow.glsl are left out here.
/// Places are metres along the road (S) and to the right of its middle, for somebody who comes from the gate.
/// </summary>
internal static class WhiteRoads
{
    private const int Road = 4;
    private static float Dice(int k, uint of) => Maker.Dice(k, 2300 + of);
    private static Vector3 On(float s, float side, float up = 0) => Roadside.On(Road, s, side) + new Vector3(0, up, 0);
    private static float Along(float s) { var d = On(s + 1.5f, 0) - On(s - 1.5f, 0); return Atan2(d.X, d.Z); }
    private static bool Winter(ProjectGame w) => Skies.Year.At(w, Region.Shut) == Region.Shut;
    private static Matrix4x4 Set(Vector3 at, float turn, float size = 1) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);

    // ---------------------------------------------------------------- the sledge road

    private static readonly Lazy<(Vector3 At, float Turn, float Size)[]> Poles = new(() => [.. Enumerable.Range(0, 14).Select(k => { float s = 632 + k * 16.4f + 4 * Dice(k, 1), side = (k % 2 == 0 ? 1 : -1) * (3.3f + .5f * Dice(k, 2)); return (On(s, side), Along(s) + (side > 0 ? PI : 0) + .5f * (Dice(k, 3) - .5f), 1.02f + .30f * Dice(k, 4)); })]);
    private static readonly Lazy<(Vector3 At, float Turn)> Left = new(() => (On(706, 3.9f), Along(706) + .35f));

    private static readonly House[] Pole = [.. Enumerable.Range(0, 3).Select(k => new House("white-pole-" + k, (m, _, _) =>
    {
        // It leans as it was driven in, and the straw is bound on where a man on a sledge can still reach it.
        float lean = .16f + .14f * k; Vector3 At(float y) => new(lean * y * .30f * (k == 1 ? -1 : 1), y, .05f * Sin(y)); m.Log(Wolves.Raw, At(-.4f), At(4.5f), .095f, .065f, default, new(.62f, .50f, .46f), .02f, 7);
        m.Tube(Looks.Straw, [At(3.05f), At(3.25f), At(3.55f), At(3.95f), At(4.22f), At(4.40f)], t => t < .1f ? .12f : t < .3f ? .27f : t < .5f ? .20f : t < .75f ? .24f : .10f, new(1.65f, 1.28f, .74f), 8); foreach (float y in (float[])[3.42f, 4.02f]) m.Lash(Looks.Rope, At(y), Vector3.UnitY, .21f, .022f, 2);
        // A strip of yellow cloth that the wind has torn.
        var knot = At(3.42f); m.Sheet(Looks.Hemp, (u, v) => knot + new Vector3(.18f + u * (.95f - .25f * k * .5f), .04f - v * .30f * (1 - .35f * u) - .34f * u * u, .12f * Sin(u * 5 + k)), 5, 2, Vector3.UnitZ, (u, v) => new(u, v * .3f), (u, _) => new(new Vector3(1.75f, .98f, .22f) * (1 - .25f * u), 1));
    }, 2.6f))];
    private static readonly House Sledge = new("white-sledge", (m, fine, _) =>
    {
        var wood = new Vector3(.80f, .62f, .50f);
        foreach (int s in (int[])[-1, 1]) { m.Tube(Wolves.Raw, [new(s * .43f, .05f, -1.35f), new(s * .43f, .04f, .7f), new(s * .43f, .10f, 1.15f), new(s * .43f, .34f, 1.50f), new(s * .43f, .66f, 1.58f)], _ => .055f, wood, 6); for (int k = 0; k < 3; k++) m.Timber(Wolves.Raw, new(s * .43f, .05f, -1.05f + k * .85f), new(s * .43f, .40f, -1.05f + k * .85f), .08f, .07f, Vector3.UnitX, wood); m.Timber(Wolves.Raw, new(s * .43f, .42f, -1.35f), new(s * .43f, .42f, 1.2f), .08f, .07f, Vector3.UnitY, wood * 1.1f); }
        for (int k = 0; k < 4; k++) m.Timber(Wolves.Raw, new(-.56f, .48f, -1.2f + k * .75f), new(.56f, .48f, -1.2f + k * .75f), .10f, .05f, Vector3.UnitY, wood * (.85f + .1f * k)); m.Timber(Wolves.Raw, new(-.52f, .62f, 1.55f), new(.52f, .62f, 1.55f), .06f, .06f, Vector3.UnitY, wood);
        // Bales of charcoal under one rope. Nobody came back for them.
        for (int k = 0; k < 5; k++) { float x = k < 3 ? -.36f + k * .36f : -.18f + (k - 3) * .36f, y = k < 3 ? .70f : 1.02f, off = .10f * (Dice(k, 5) - .5f); m.Tube(Looks.Straw, [new(x, y, -1.02f + off), new(x, y, -.90f + off), new(x, y, .72f + off), new(x, y, .84f + off)], t => t is < .05f or > .95f ? .10f : .185f, new(1.30f, 1.02f, .66f), 8); }
        foreach (float z in (float[])[-.6f, .4f]) m.Tube(Looks.Rope, [new(-.58f, .50f, z), new(-.56f, .80f, z), new(-.30f, 1.19f, z), new(0, 1.24f, z), new(.30f, 1.19f, z), new(.56f, .80f, z), new(.58f, .50f, z)], _ => .024f, null, 5);
    }, 2) { Casts = 0b0001 };

    /// <summary>Two sledges have gone here, one with a load and one that came back empty, and their lines cross.</summary>
    private static Mesh Runners(int part)
    {
        var snow = new Snow(); float from = 612 + part * 66; int many = 72; // The one that came back lies a little higher, else the two flicker where they cross.
        foreach (var (away, wide, deep) in ((float, float, float)[])[(0, .095f, 1.3f), (9, .070f, .9f)]) foreach (int s in (int[])[-1, 1])
            snow.Sheet(2, many, (u, v) => { float at = from + v * 66, side = (away == 0 ? .30f * Sin(at * .047f) : .62f * Sin(at * .083f + 2) + .25f) + s * .44f; float end = Snow.Smooth(612, 622, at) * (1 - Snow.Smooth(864, 876, at)); return Ground.On(On(at, side + (u - .5f) * 2 * wide * end), away == 0 ? .035f : .043f); }, (_, _) => Sunk with { Z = deep });
        return snow.Done();
    }
    /// <summary>What is pressed into the snow is a clear blue, also where the road itself lies in the shade.</summary>
    private static readonly Vector4 Sunk = new(0, 0, 1.5f, .75f);
    private static readonly Lazy<Mesh[]> Lines = new(() => [.. Enumerable.Range(0, 4).Select(Runners)]);

    // ---------------------------------------------------------------- the ridge of the wolves

    private static readonly float[] Ropes = [886, 1029];
    private const float Half = 3.35f, High = 3.55f;
    private static readonly House Rope = new("white-rope", (m, _, _) =>
    {
        // The ground is not level from post to post, so they go down deep.
        foreach (int s in (int[])[-1, 1]) { m.Log(Wolves.Raw, new(s * Half, -1.2f, 0), new(s * (Half - .14f), High + .35f, 0), .15f, .11f, new(.04f * s, 0, .02f), new(.50f, .40f, .42f), .05f, 9); m.Lash(Looks.Rope, new(s * (Half - .13f), High - .05f, 0), Vector3.UnitY, .125f, .030f, 4); }
        Wolves.Twist(m, [.. Enumerable.Range(0, 25).Select(i => { float t = i / 24f * 2 - 1; return new Vector3(t * (Half - .15f), High - .58f * (1 - t * t), 0); })], .085f, 13);
        for (int i = 0; i < 5; i++) { float t = (i - 2) * .36f; Wolves.Paper(m, new(t * (Half - .15f), High - .62f * (1 - t * t), .02f), i == 2 ? .30f : .24f); }
        for (int i = 0; i < 4; i++) { float t = (i - 1.5f) * .36f, y = High - .60f * (1 - t * t); m.Tube(Looks.Straw, [new(t * Half, y, 0), new(t * Half + .01f, y - .30f, .02f), new(t * Half, y - .62f, 0)], q => .045f + .05f * q, new(1.5f, 1.2f, .74f), 5); }
    }, 4);

    /// <summary>Prints as flat blue strokes in the snow: a pad and four toes with claws. One is as long as an arm and goes in the middle of the road. Two smaller ones come to it out of the wood, and at the last rope all of them leave the road together.</summary>
    private static Mesh Trail(int part)
    {
        var snow = new Snow(); float from = 878 + part * 62, until = from + 62;
        void Egg(Vector3 at, Vector3 ahead, float x, float y, float rx, float ry, float turn, int sides)
        {
            var right = Exact.Right(ahead); float c = Cos(turn), s = Sin(turn);
            snow.Sheet(sides, 1, (u, v) => { float a = u * Tau, r = v < .5f ? 0 : 1, p = Cos(a) * rx * r, q = Sin(a) * ry * r; var g = at + right * (x + p * c - q * s) + ahead * (y + p * s + q * c); return Ground.On(g, .035f); }, (_, _) => Sunk);
        }
        void Paw(float s, float side, float way, float size)
        {
            if (s < from || s >= until) return; var at = On(s, side); var d = On(s + 1, side) - On(s - 1, side); var ahead = Exact.Unit(Exact.Flat(d)); ahead = Vector3.Normalize(ahead * Cos(way) + Exact.Right(ahead) * Sin(way));
            // The pad is broad behind and has a dent there, and a claw stands before each toe: too long and too narrow for a dog.
            var right = Exact.Right(ahead); bool near = size > .8f; snow.Sheet(near ? 12 : 8, 1, (u, v) => { float a = u * Tau, r = v < .5f ? 0 : 1 - .16f * Max(0, -Cos(a)) + .13f * Cos(a * 3); return Ground.On(at + right * (Sin(a) * .205f * r * size) + ahead * ((Cos(a) * .185f * r - .15f) * size), .035f); }, (_, _) => Sunk);
            for (int k = 0; k < 4; k++) { float o = k - 1.5f, y = Abs(o) < 1 ? .25f : .09f; Egg(at, ahead, o * .125f * size, y * size, .055f * size, .115f * size, -o * .20f, near ? 7 : 5); if (near) Egg(at, ahead, o * .150f * size, (y + .185f) * size, .016f * size, .050f * size, -o * .20f, 4); }
        }
        for (int i = 0; i < 130; i++) { float s = 878 + i * 1.42f; float off = s > 1046 ? -.16f * (s - 1046) * (s - 1046) : .5f * Sin(s * .06f); Paw(s, off + (i % 2 == 0 ? .34f : -.34f), s > 1046 ? -.32f * (s - 1046) * .5f : .03f * Cos(s * .06f), 1); if (off < -14) break; }
        foreach (var (joins, side, lane) in ((float, int, float)[])[(912, 1, 1.75f), (978, -1, -1.85f)])
            for (int i = 0; i < 200; i++) { float s = joins - 9 + i * .82f, t = Snow.Smooth(joins - 9, joins + 7, s), off = side * float.Lerp(15, Abs(lane), t) + .22f * Sin(s * .21f + joins); if (s > 1048) break; Paw(s, off + (i % 2 == 0 ? .13f : -.13f), -side * (1 - t) * .9f, .50f); }
        return snow.Done();
    }
    private static readonly Lazy<Mesh[]> Prints = new(() => [.. Enumerable.Range(0, 3).Select(Trail)]);

    // ---------------------------------------------------------------- the road of the wind

    private static readonly float[] Drifts = [1093, 1107, 1137, 1152, 1167];
    /// <summary>A drift comes from the left, higher than a man's hip beside the road, and runs out across it in a long tongue: gentle where the wind comes from, and steep behind.</summary>
    private static Mesh Drift(int k)
    {
        var snow = new Snow(); float s0 = Drifts[k], reach = 3.2f + 1.6f * Dice(k, 20), high = .95f + .45f * Dice(k, 21), bend = 2.2f + 1.8f * Dice(k, 22);
        snow.Sheet(26, 15, (u, v) =>
        {
            float side = float.Lerp(-8.5f, reach, u), along = float.Lerp(-3.4f, 2.0f, v), run = (side + 8.5f) / (reach + 8.5f), wide = Pow(Sin(PI * Pow(Math.Clamp(run * .93f + .035f, 0, 1), .62f)), .55f), at = s0 + along * wide + bend * run * run;
            float ridge = along < .6f ? Pow(Snow.Smooth(-3.4f, .6f, along), 1.5f) : 1 - Snow.Smooth(.6f, 1.9f, along), crest = high * float.Lerp(1, .19f, Snow.Smooth(.30f, .66f, run)) * wide * (1 + .16f * Maker.Wave(side * .8f, k * 3, 2321));
            return On(at, side, crest * ridge - .06f);
        }, (u, v) => new(0, 0, 0, 1));
        return snow.Done();
    }
    private static readonly Lazy<Mesh[]> Lying = new(() => [.. Enumerable.Range(0, Drifts.Length).Select(Drift)]);

    private static readonly Lazy<(Vector3 At, float Turn, float Size)[]> Bent = new(() => [.. (((float S, float Side)[])[(1088, -6.2f), (1099, 5.6f), (1113, -5.4f), (1131, -6.4f), (1144, 5.8f), (1156, -5.6f), (1172, 6.1f)]).Select((p, k) => (On(p.S, p.Side, -.15f), Along(p.S) + .35f * (Dice(k, 30) - .5f), .80f + .45f * Dice(k, 31)))]);
    private static readonly House[] Tree = [.. Enumerable.Range(0, 2).Select(k => new House("white-bent-" + k, (m, _, _) =>
    {
        // Every winter has pushed it a little further to the right of the road, and only on that side has it any boughs left.
        Vector3 At(float t) => new(-(.25f * t + 2.6f * t * t * (k == 0 ? 1 : .72f)), 4.3f * Sin(t * 1.35f) * (k == 0 ? 1 : 1.15f), .22f * Sin(t * 5 + k)); var bark = new Vector3(.52f, .42f, .46f);
        m.Tube(Wolves.Raw, [.. Enumerable.Range(0, 9).Select(i => At(i / 8f))], t => .20f * (1 - .80f * t), bark, 8);
        for (int i = 0; i < 6; i++)
        {
            float t = .42f + .56f * i / 5f; var a = At(t); float l = (1.5f - .7f * t) * (.75f + .5f * Dice(i + k * 9, 32)), z = (Dice(i + k * 9, 33) - .5f) * 1.3f; var b = a + new Vector3(-l * .6f, .18f, z * .5f); var c = a + new Vector3(-l, .10f + .20f * Dice(i + k * 9, 34), z); m.Tube(Wolves.Raw, [a, b, c], q => .055f * (1 - .7f * q), bark, 5);
            // A flat cushion of needles with its tips torn away from the wind.
            var mid = c + new Vector3(.12f * l, .06f, 0); float r = .62f + .35f * Dice(i + k * 9, 35); m.Sheet(Looks.Green, (u, v) => { float an = u * Tau, q = v * PI, tip = 1 + .55f * Max(0, -Cos(an)) + .16f * Sin(an * 5 + i); return mid + new Vector3(Cos(an) * Sin(q) * r * tip, Cos(q) * r * .27f, Sin(an) * Sin(q) * r * .72f); }, 9, 4, Vector3.UnitY, (u, v) => new(u * 2, v), (_, v) => new(new Vector3(.34f, .50f, .40f) * (1.25f - .7f * v), 1), (u, v, n) => { var o = new Vector3(Cos(u * Tau) * Sin(v * PI), Cos(v * PI), Sin(u * Tau) * Sin(v * PI)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        }
    }, 3.6f))];

    private const float FallS = 1122, FallSide = 8.4f;
    private static readonly Lazy<(Vector3 At, float Turn)> Fall = new(() => { var at = On(FallS, FallSide); var to = On(FallS, 0) - at; return (at, Atan2(to.X, to.Z)); });
    /// <summary>X along the wall, Z toward the road. The rock is six large blocks, and the ice hangs over it in five folds and has run out toward the road.</summary>
    private static readonly House Frozen = new("white-fall", (m, _, _) =>
    {
        foreach (var (at, size, turn, tone) in ((Vector3, Vector3, float, float)[])[(new(-3.5f, 1.3f, -.9f), new(3.6f, 5.6f, 3.0f), .3f, .82f), (new(-.6f, 2.3f, -1.7f), new(4.2f, 7.2f, 3.2f), -.2f, .66f), (new(2.9f, 1.9f, -1.0f), new(3.4f, 6.6f, 2.9f), .5f, .92f), (new(5.4f, .4f, -.4f), new(2.5f, 3.4f, 2.3f), 1.2f, .74f), (new(-5.9f, .1f, -.3f), new(2.4f, 2.6f, 2.0f), -.7f, .70f), (new(.6f, 5.0f, -2.3f), new(4.6f, 2.4f, 2.9f), .1f, .88f)]) m.Stone(Looks.Field, at, size, turn, .85f, new Vector3(.80f, .74f, .92f) * tone, 13);
        var ice = new Vector3(.62f, .005f, 0);
        foreach (var (x, top, r, leans, seed) in ((float, float, float, float, int)[])[(-1.75f, 4.6f, .52f, -.12f, 1), (-.85f, 5.9f, .74f, .10f, 2), (.35f, 6.2f, .58f, -.06f, 3), (1.35f, 5.5f, .82f, .14f, 4), (2.35f, 4.1f, .40f, .10f, 5)])
            m.Sheet(Snow.Ice, (u, v) => { float a = u * Tau, wide = r * Pow(Snow.Smooth(-.02f, .10f, v), .6f) * (.80f - .20f * Sin(v * PI) + .85f * Pow(v, 6)) * (1 + .12f * Cos(a * 5 + seed + v * 1.4f)); return new(x + leans * Sin(v * PI) + Sin(a) * wide, float.Lerp(top, -.35f, v), .10f + .55f * v + Cos(a) * wide * .8f); }, 11, 9, Vector3.UnitZ, (u, v) => new(u * r * 5, v * 6), (_, v) => new(ice * (1.2f - .4f * v), 1), (u, _, n) => { var o = new Vector3(Sin(u * Tau), 0, Cos(u * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        for (int i = 0; i < 9; i++) { float x = -2.5f + 5.6f * i / 8f, l = .5f + 1.5f * Dice(i, 40), y = 3.6f + 1.4f * Dice(i, 41); m.Tube(Snow.Ice, [new(x, y + .2f, .35f), new(x, y - l * .5f, .52f), new(x, y - l, .55f)], t => .12f * (1 - .93f * t), ice, 6); }
        // It has run out over the ground in three steps.
        for (int k = 0; k < 3; k++) { float r = 2.9f - k * .75f, up = .02f + k * .13f; m.Sheet(Snow.Ice, (u, v) => { float a = (u - .5f) * PI, q = r * v * (1 + .10f * Sin(a * 4 + k)); return new(.3f + Sin(a) * q * 1.15f, up + .10f * (1 - v * v) - (v > .9f ? .30f : 0), .4f + Cos(a) * q); }, 12, 5, Vector3.UnitY, (u, v) => new(u * 5, v * 3), (_, _) => new(ice * (.9f + .12f * k), 1)); }
    }, 7.5f);
    /// <summary>The snow on its blocks follows their round backs. Each has the middle of its top, how wide it lies, and how far its edge hangs down.</summary>
    private static readonly Lazy<Mesh> Crown = new(() =>
    {
        var s = new Snow(); foreach (var (at, wide, hangs, k) in ((Vector3, float, float, int)[])[(new(-3.5f, 3.80f, -.9f), 1.35f, .80f, 0), (new(.6f, 5.95f, -2.2f), 1.85f, .62f, 1), (new(2.9f, 4.90f, -1.0f), 1.30f, .85f, 2), (new(5.4f, 1.90f, -.4f), .95f, .45f, 3), (new(-5.9f, 1.20f, -.3f), .90f, .36f, 4)])
            s.Sheet(18, 7, (u, v) => { float a = u * Tau, q = Sin(v * PI / 2), w = 1 + .16f * Maker.Wave(Cos(a) * 1.4f + k * 7, Sin(a) * 1.4f, 2345); return at + new Vector3(Cos(a) * wide * q * w, .42f * Cos(v * PI / 2) - hangs * q * q * w, Sin(a) * wide * .82f * q * w); });
        return s.Done();
    });

    // ---------------------------------------------------------------- how it is part of the island

    public static Vector3 Middle => On(900, 0);
    public static IEnumerable<Action> Parts()
    {
        foreach (var h in (House[])[.. Pole, Sledge, Rope, .. Tree, Frozen]) yield return () => { while (h.Ahead()) { } };
        yield return () => _ = Lines.Value; yield return () => _ = Prints.Value; yield return () => _ = Lying.Value; yield return () => _ = Crown.Value;
    }
    public static void Solids(Plan plan)
    {
        foreach (var (at, _, size) in Poles.Value) plan.Post(at, .10f, 4 * size); plan.Box(Left.Value.At + new Vector3(0, .6f, 0), new(1.1f, 1.2f, 2.9f), Left.Value.Turn, new(1, 1, 1, 0));
        foreach (float s in Ropes) foreach (int side in (int[])[-1, 1]) plan.Post(On(s, side * Half), .18f, 3.8f); foreach (var (at, _, size) in Bent.Value) plan.Post(at, .24f * size, 3);
        var (foot, turn) = Fall.Value; plan.Box(foot + Vector3.Transform(new Vector3(0, 2.6f, -1.2f), Matrix4x4.CreateRotationY(turn)), new(12.6f, 6, 2.9f), turn, new(1, 1, 1, 0));
    }
    private static readonly Lazy<(Vector2 At, float R)[]> Taken = new(() => [.. Poles.Value.Select(p => (Flat(p.At), .7f)), (Flat(Left.Value.At), 2.1f), .. Ropes.SelectMany(s => new[] { (Flat(On(s, Half)), .9f), (Flat(On(s, -Half)), .9f) }), .. Bent.Value.Select(p => (Flat(p.At), 2.6f)), (Flat(Fall.Value.At), 7.6f), .. Drifts.Select(s => (Flat(On(s, -4.5f)), 3.6f))]);
    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
    /// <summary>Whether something that grows there would stand in one of these.</summary>
    public static bool Stands(Vector3 p, float more) { if (p.X is > -880 or < -1475 || p.Z > -260) return false; foreach (var (at, r) in Taken.Value) if (Vector2.DistanceSquared(at, new(p.X, p.Z)) < (r + more) * (r + more)) return true; return false; }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        bool winter = Winter(w); void Lay(Mesh mesh, Matrix4x4 at, string id) => canvas.Scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { StaticTransforms = true, Id = id, Passes = RenderPass.Color, Layers = Shades.Fine });
        for (int k = 0; k < Poles.Value.Length; k++) { var (at, turn, size) = Poles.Value[k]; if (canvas.Sees(at, 5, 190)) Pole[k % 3].Draw(canvas, Set(at, turn, size), copy: k); }
        if (canvas.Sees(Left.Value.At, 3, 130)) Sledge.Draw(canvas, Set(Left.Value.At, Left.Value.Turn));
        for (int k = 0; k < Ropes.Length; k++) { var at = On(Ropes[k], 0); if (canvas.Sees(at, 6, 190)) Rope.Draw(canvas, Set(at, Along(Ropes[k])), copy: k); }
        if (winter) for (int k = 0; k < 4; k++) if (canvas.Sees(On(645 + k * 66, 0), 37, 120)) Lay(Lines.Value[k], Matrix4x4.Identity, "white-lines-" + k);
        if (winter) for (int k = 0; k < 3; k++) if (canvas.Sees(On(909 + k * 62, 0), 36, 110)) Lay(Prints.Value[k], Matrix4x4.Identity, "white-prints-" + k);
        if (winter) for (int k = 0; k < Drifts.Length; k++) if (canvas.Sees(On(Drifts[k], -3), 9, 190)) Lay(Lying.Value[k], Matrix4x4.Identity, "white-drift-" + k);
        for (int k = 0; k < Bent.Value.Length; k++) { var (at, turn, size) = Bent.Value[k]; if (canvas.Sees(at, 6, 190)) Tree[k % 2].Draw(canvas, Set(at, turn, size), copy: k); }
        var (foot, way) = Fall.Value; if (!canvas.Sees(foot, 9, 220)) return; Frozen.Draw(canvas, Set(foot, way)); if (winter) Lay(Crown.Value, Set(foot, way), "white-crown");
    }

    /// <summary>roads:sledge, :wolves and :wind, and with :back the other way.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        float s = (words.Length > 1 ? words[1] : "") switch { "wolves" => 878, "wind" => 1086, _ => 692 }; int way = words.Length > 2 && words[2] == "back" ? -1 : 1; if (way < 0) s += s < 700 ? 90 : s < 900 ? 182 : 86; var from = On(s, .2f); var d = On(s + 6 * way, 0) - from; return (from, Math.Atan2(-d.X, -d.Z));
    }
}
