using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Coast;
using MantisProject.Island;
using static MantisProject.Homes.Maker;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>
/// What makes a village of the two houses at the bay, seen from the road: a tower with a light for those who are still out, six huts on stilts of three kinds, none as high as its neighbour, and flags for a good catch.
/// All points are in the numbers of the pier, see <see cref="Amagaura.On"/>.
/// </summary>
internal static class Harbour
{
    private static readonly Look Tar = new("smoked", new Wear(.5f, .3f, .05f, .7f) { Uneven = 1, Tint = new(.62f, .57f, .54f, 1) }), Post = new("cedar", new Wear(.7f, .5f, .15f, .4f) { Uneven = 1, Relief = 1.3f, Tint = new(.70f, .69f, .67f, 1) });
    private static readonly Look Cloth = new("canvas", new Wear(.05f, 0) { Both = true, Uneven = .3f, Tint = new(.78f, .76f, .72f, .30f), Thin = new(.40f, .38f, .34f) });

    /// <summary>Where each hut stands, how it is turned, of which kind it is and how large.</summary>
    internal static readonly (float X, float Z, float Turn, int Kind, float Size)[] Huts = [(30, -53, 2.75f, 2, 1), (42, -46, 3.45f, 0, 1.04f), (7, -71, .30f, 0, 1), (-5, -77, -.20f, 1, 1.12f), (-26, -63.5f, .55f, 1, 1), (-43, -67, -.15f, 2, 1.1f)];
    internal static readonly (float X, float Z, int Kind)[] Flags = [(3.9f, -38.4f, 0), (-4.4f, -39.2f, 1), (28.5f, -60.5f, 1), (-26.8f, -41.8f, 2)];
    internal static readonly Vector2 Light = new(31, -34.5f);
    internal const float Grand = 1.5f, Foot = 2.7f, Deck = 8.6f; private const float Lamp = Deck + 1.25f, Floor = .9f;

    /// <summary>A point of the tower in the world. X runs to the left of who looks out to sea, Z out to sea, and Y from the ground up, all before it was made larger.</summary>
    internal static Vector3 Up(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), _tower.Value);
    private static readonly Lazy<Matrix4x4> _tower = new(() => Set(On(Light.X, Light.Y), 0, Grand));
    /// <summary>Where its lamp hangs, and how bright it is now, from 0 to 1.</summary>
    internal static Vector3 LampAt => Up(0, Lamp, 0);
    internal static float Lit(ProjectGame w) => LightTower.Burns(w) * Dark(w.Hour);

    internal static Vector3 On(float x, float z, float up = 0) { var p = Amagaura.On(x, 0, z); return p with { Y = Ground.Height(p.X, p.Z) + up }; }
    private static Matrix4x4 Set(Vector3 at, float turn, float size = 1) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(Amagaura.Turn + turn) * Matrix4x4.CreateTranslation(at);
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 5200 + row);

    // ---------------------------------------------------------------- the huts

    internal static readonly (float X, float Z, float Wall)[] Sizes = [(3.3f, 1.8f, 2.05f), (2.1f, 1.9f, 2.0f), (1.95f, 2.2f, 4.3f)];
    internal static ThatchRoof Reed(int kind) { var (x, z, wall) = Sizes[kind]; float plate = Floor + wall; return new() { Long = x + .95f, Deep = z + 1.0f, Eave = plate + .08f, Ridge = plate + (kind == 0 ? 2.75f : 3.7f), Gable = plate + (kind == 0 ? 1.7f : 2.4f), Top = x - (kind == 0 ? 1.2f : .9f), Hand = .5f, Straw = Shed.Salted }; }

    private static readonly House[] Made = [.. Enumerable.Range(0, 3).Select(kind => new House("harbour-hut" + kind, (m, fine, _) => Hut(m, fine, kind), 6) { Plain = 34, Joined = 26 })];
    private static readonly House[] Panes = [.. Enumerable.Range(0, 3).Select(kind => new House("harbour-pane" + kind, (m, _, _) => { foreach (var (x, y, w, h) in Windows(kind)) m.Flat(Looks.Lit, new(x, y, Sizes[kind].Z + .055f), new(w, 0, 0), new(0, h, 0), Vector3.UnitZ); }, 1) { Throws = false })];
    internal static (float X, float Y, float W, float H)[] Windows(int kind) => kind switch { 0 => [(.55f, Floor + .62f, 1.9f, .95f)], 1 => [(-1.65f, Floor + .62f, 1.25f, .95f)], _ => [(-1.25f, Floor + 2.75f, 2.5f, .90f)] };

    /// <param name="open">Whether one can go in: then the front has a real door and a real window, and the boards of the floor are laid by <see cref="Menders"/>.</param>
    internal static void Hut(Maker m, Maker fine, int kind, bool open = false)
    {
        var (X, Z, wall) = Sizes[kind]; float plate = Floor + wall; int k = 0; Vector3 Tone(float a = .75f, float b = .5f) => new Vector3(1, .97f, .93f) * (a + b * Dice(++k + kind * 200));
        // Stilts, black as high as the sea ever came, with a cross between them.
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 4; i++) { float x = -X + i * 2 * X / 3; m.Log(Tar, new(x + .06f * (Dice(++k) - .5f), -1.3f, s * Z), new(x, Floor, s * Z), .17f, .14f, default, Tone(), .08f, 7); m.Stone(Looks.Field, new(x, .04f, s * Z), new(.72f, .40f, .66f), k, .8f, Tone(.6f, .3f), 7); }
        foreach (int s in (int[])[-1, 1]) m.Log(Tar, new(s * X, .1f, -Z), new(s * X, Floor - .1f, Z), .06f, .05f, default, null, .05f, 6);
        if (!open) m.Box(Tar, new(2 * X + .5f, .16f, 2 * Z + .5f), new Vector3(0, Floor - .06f, 0), new(.9f)); m.Box(Post, new(2 * X, .10f, .95f), new Vector3(0, Floor - .02f, Z + .66f), new(1.1f));
        // Boards that stand, each of its own width and age, and a rail that holds them.
        float door = kind == 0 ? -1.5f : kind == 1 ? .85f : 0; void Side(Vector3 a, Vector3 b, Vector3 out_, float low = Floor, float high = 0) { bool whole = high == 0; if (whole) high = plate; float l = Vector3.Distance(a, b), t = 0; var way = (b - a) / l; while (t < l - .05f) { float w = MathF.Min(.24f + .16f * Dice(++k), l - t); var p = a + way * (t + w / 2) + out_ * .02f * Dice(k, 1); m.Timber(Tar, p with { Y = low }, p with { Y = high - .03f * Dice(k, 2) }, w - .012f, .05f, way, Tone(.62f, .75f), .004f); t += w; } if (whole) foreach (float y in (float[])[.35f, .97f]) m.Timber(Post, a + out_ * .06f + new Vector3(0, float.Lerp(Floor, plate, y), 0), b + out_ * .06f + new Vector3(0, float.Lerp(Floor, plate, y), 0), .10f, .06f, Vector3.UnitY, Tone()); }
        if (!open) Side(new(-X, 0, Z), new(X, 0, Z), Vector3.UnitZ);
        else { var (wx, wy, ww, wh) = Windows(kind)[0]; void Front(float x0, float x1, float low = Floor, float high = 0) => Side(new(x0, 0, Z), new(x1, 0, Z), Vector3.UnitZ, low, high); Front(-X, door - .5f); Front(door - .5f, door + .5f, Floor + 1.88f, plate); Front(door + .5f, wx); Front(wx, wx + ww, Floor, wy); Front(wx, wx + ww, wy + wh, plate); Front(wx + ww, X); }
        Side(new(-X, 0, -Z), new(X, 0, -Z), -Vector3.UnitZ); Side(new(X, 0, -Z), new(X, 0, Z), Vector3.UnitX); Side(new(-X, 0, -Z), new(-X, 0, Z), -Vector3.UnitX);
        foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) m.Timber(Post, new(a * X, Floor, b * Z), new(a * X, plate + .1f, b * Z), .20f, .20f, Vector3.UnitX, Tone(), .006f);
        // The frame of the window, its bars, and the shutter that a stick holds up over it.
        foreach (var (x, y, w, h) in Windows(kind))
        {
            float z = Z + .08f; foreach (float v in (float[])[y - .05f, y + h + .05f]) m.Timber(Post, new(x - .1f, v, z), new(x + w + .1f, v, z), .11f, .10f, Vector3.UnitY, new(.8f)); int n = (int)(w / .42f); for (int i = 0; i <= n; i++) m.Timber(Post, new(x + w * i / n, y, z), new(x + w * i / n, y + h, z), i is 0 || i == n ? .11f : .055f, .08f, Vector3.UnitX, new(.75f));
            m.Box(Tar, new(w + .25f, .05f, .85f), Matrix4x4.CreateTranslation(0, 0, .42f) * Matrix4x4.CreateRotationX(.42f) * Matrix4x4.CreateTranslation(x + w / 2, y + h + .16f, Z + .06f), new(1.15f)); m.Log(Post, new(x + w * .8f, y, z), new(x + w * .8f, y + h - .15f, Z + .75f), .025f, .02f, default, null, 0, 5);
        }
        if (!open) m.Box(Looks.Rubbed, new(.95f, 1.78f, .07f), new Vector3(door, Floor + .91f, Z + .06f), new(.55f, .46f, .40f)); foreach (int s in (int[])[-1, 1]) m.Timber(Post, new(door + s * .52f, Floor, Z + .08f), new(door + s * .52f, Floor + 1.88f, Z + .08f), .10f, .10f, Vector3.UnitX, new(.8f)); m.Timber(Post, new(door - .62f, Floor + 1.88f, Z + .08f), new(door + .62f, Floor + 1.88f, Z + .08f), .12f, .12f, Vector3.UnitY, new(.8f));
        for (int i = 0; i < 3; i++) m.Timber(Post, new(door - .5f, Floor - .26f - i * .27f, Z + 1.28f + i * .30f), new(door + .5f, Floor - .26f - i * .27f, Z + 1.28f + i * .30f), .30f, .06f, Vector3.UnitZ, Tone());
        var roof = Reed(kind); roof.Build(m, fine, 60); Shed.Forks(m, fine, roof, 60 + kind * 7);
        // A net dries on the side to the sea, and what a day needs stands before the wall.
        if (kind != 1) Shed.Drape(fine, new(X + .30f, plate - .3f, -Z + .3f), new(X + .30f, plate - .4f, Z - .3f), MathF.Min(1.5f, wall * .6f), 20 + kind); if (kind != 2) for (int i = 0; i < 3; i++) m.Log(Post, new(-X - .25f - .12f * i, .1f, -Z + .5f), new(-X - .18f - .05f * i, plate + .2f + .5f * i, -Z + 1.4f), .045f, .03f, default, Tone(1, .3f), .04f, 6);
        Things.Put(m, new(kind == 0 ? 2.6f : kind == 1 ? -1.2f : 1.5f, Floor + .03f, Z + .72f), .4f, q => Things.Tub(q, .30f, .50f, false, .8f));
    }

    // ---------------------------------------------------------------- the tower

    private static readonly House Tower = new("harbour-tower", (m, fine, _) =>
    {
        int k = 0; Vector3 Tone(float a = .8f, float b = .4f) => new Vector3(1, .97f, .92f) * (a + b * Dice(++k, 3)); static float Slope(float y) => 1.75f + 1.75f * Pow(1 - Math.Clamp(y / Foot, 0, 1), 1.7f); static float Half(float y) => float.Lerp(1.45f, 1.02f, (y - Foot) / (Deck - Foot));
        // The foot is a wall without mortar that curves like that of a castle, of stones as large as a man can roll.
        for (int side = 0; side < 4; side++)
        {
            var turn = Matrix4x4.CreateRotationY(side * PI / 2); Vector3 T(Vector3 p) => Vector3.Transform(p, turn); m.Sheet(Looks.Field, (u, v) => { float y = -1.2f + (Foot + 1.2f) * v, h = Slope(y) - .10f; return T(new((u * 2 - 1) * h, y, h)); }, 6, 6, T(new(0, .3f, 1)), (u, v) => new(u * 5, v * 3), (_, _) => new(.42f, .42f, .43f, 1));
            for (int row = 0; row < 5; row++) { float y = .15f + row * .56f, h = Slope(y), x = -h + .1f; while (x < h - .1f) { float w = MathF.Min(.62f + .55f * Dice(++k, 4), h - x + .1f); m.Stone(Looks.Field, T(new(x + w / 2, y + .05f * (Dice(k, 5) - .5f), h - .12f)), new Vector3(w * 1.04f, .64f, .62f), side * PI / 2 + .12f * (Dice(k, 6) - .5f), .8f, new Vector3(.80f, .82f, .84f) * (.62f + .5f * Dice(k, 7)), 9); x += w; } }
        }
        m.Slab(Looks.Granite, new(0, Foot + .02f, 0), new(3.7f, .22f, 3.7f), 0, new(.9f));
        // Four trunks that lean together, boards between them, and a ladder up the back.
        foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) m.Log(Post, new(a * Half(Foot), Foot, b * Half(Foot)), new(a * Half(Deck), Deck + .1f, b * Half(Deck)), .19f, .15f, default, Tone(), .05f, 8);
        for (int side = 0; side < 4; side++)
        {
            var turn = Matrix4x4.CreateRotationY(side * PI / 2); Vector3 T(Vector3 p) => Vector3.Transform(p, turn); float low = Foot + .1f, high = Deck - 1.15f;
            for (int i = 0; i < 15; i++) { float y = low + (high - low) * i / 15, h = Half(y) + .05f, next = (high - low) / 15; m.Timber(Tar, T(new(-h, y + next / 2, h + .02f * Dice(++k, 8))), T(new(h, y + next / 2, h + .02f * Dice(k, 9))), next * 1.12f, .05f, T(new(0, 1, -.10f)), Tone(.6f, .75f), .004f); }
            foreach (int s in (int[])[-1, 1]) m.Log(Post, T(new(s * Half(high), high, Half(high))), T(new(-s * Half(Deck) * .9f, Deck, Half(Deck))), .07f, .06f, default, Tone(), .04f, 6);
            foreach (float x in (float[])[-1, 0, 1]) m.Timber(Post, T(new(x * .9f, Deck - .75f, Half(Deck) - .1f)), T(new(x * 1.7f, Deck, 1.78f)), .10f, .12f, null, Tone());
            // The rail of the gallery.
            foreach (float y in (float[])[.45f, .85f]) if (side != 2) m.Log(Post, T(new(-1.98f, Deck + y, 1.78f)), T(new(1.98f, Deck + y, 1.78f)), .045f, .04f, default, Tone(1, .3f), .03f, 6); else foreach (int s in (int[])[-1, 1]) m.Log(Post, T(new(s * 1.98f, Deck + y, 1.78f)), T(new(s * .56f, Deck + y, 1.78f)), .045f, .04f, default, Tone(1, .3f), .03f, 6); for (int i = 0; i < 4; i++) m.Timber(Post, T(new(-1.78f + i * 1.187f, Deck, 1.78f)), T(new(-1.78f + i * 1.187f, Deck + .95f, 1.78f)), .10f, .10f, null, Tone());
            // The room of the light: bars before paper.
            for (int i = 0; i < 5; i++) m.Timber(Post, T(new(-.95f + i * .475f, Deck, .95f)), T(new(-.95f + i * .475f, Deck + 2.35f, .95f)), i is 0 or 4 ? .17f : .06f, i is 0 or 4 ? .17f : .08f, T(Vector3.UnitX), new(.75f)); foreach (float y in (float[])[.12f, 1.2f, 2.28f]) m.Timber(Post, T(new(-1, Deck + y, .97f)), T(new(1, Deck + y, .97f)), y == 1.2f ? .06f : .16f, .09f, Vector3.UnitY, new(.75f));
            // A roof that is much too large, with corners that point up.
            Vector3 Roof(float u, float v) { float t = u * 2 - 1, r = 2.45f * (1 - v), lift = .55f * Pow(Abs(t), 3) * Pow(1 - v, 2); return T(new(t * r, Deck + 2.32f + 2.35f * Pow(v, 1.35f) + .32f * v + lift, r)); }
            m.Sheet(Looks.Shingle, Roof, 10, 10, T(new(0, 1, .6f)), (u, v) => new(u * 4.6f * (1 - v), v * 3.4f), (u, v) => { float row = v * 10 - Floor_(v * 10); float d = Dice((int)(v * 10) * 13 + (int)(u * 9) + side * 200, 10); return new(new Vector3(1.0f, .96f, .90f) * (.55f + .30f * row + .30f * d), 1); });
            m.Sheet(Tar, (u, v) => { var p = Roof(u, v * .75f); return p - new Vector3(0, .14f, 0); }, 6, 3, -Vector3.UnitY, (u, v) => new(u * 4, v * 2), (_, _) => new(.8f, .74f, .68f, 1)); m.Sheet(Post, (u, v) => Roof(u, 0) - new Vector3(0, .15f * v, 0), 10, 1, T(Vector3.UnitZ), (u, v) => new(u * 4.6f, v * .15f), (_, _) => new(.8f, .78f, .75f, 1));
            m.Log(Post, Roof(0, .02f) + new Vector3(0, .05f, 0), Roof(0, .96f) + new Vector3(0, .05f, 0), .085f, .07f, new(0, -.24f, 0), new(.9f), .03f, 7);
        }
        m.Box(Post, new(3.9f, .13f, 3.9f), new Vector3(0, Deck, 0), new(1.05f)); m.Turned(Looks.Iron, new(0, Deck + 4.9f, 0), [new(.26f, 0), new(.16f, .14f), new(.05f, .24f), new(.035f, 1.0f), new(0, 1.02f)], null, 8);
        // The ladder stands free before the wall and ends where the rail is open.
        foreach (int s in (int[])[-1, 1]) { m.Log(Post, new(s * .24f, Foot - .2f, Rungs), new(s * .24f, Deck + .95f, Rungs), .050f, .045f, default, Tone(1, .3f), .03f, 7); foreach (float y in (float[])[4.4f, 6.4f]) m.Timber(Post, new(s * .24f, y, Rungs), new(s * .24f, y, -Half(y)), .06f, .06f, null, Tone()); } for (int i = 0; i < 25; i++) { float y = Foot + .16f + i * Rung; m.Log(Post, new(-.28f, y, Rungs), new(.28f, y, Rungs), .026f, .026f, default, Tone(1, .3f), .03f, 6); }
        // A rope across the gap in the rail, for whoever walks there in the dark.
        m.Cord(Looks.Rope, .022f, new Vector3(-.60f, Deck + .80f, -1.78f), new Vector3(0, Deck + .62f, -1.80f), new Vector3(.60f, Deck + .80f, -1.78f));
        // Steps up the stone, cut into its lee side.
        for (int i = 0; i < 9; i++) { float y = .30f * i; m.Slab(Looks.Granite, new(0, y - .5f, -Slope(y) - .22f), new(1.25f, 1.0f, .75f), 0, Tone(.75f, .3f)); }
        for (int i = 0; i < 6; i++) { float a = 2.2f * i + .6f; m.Stone(Looks.Field, new(Cos(a) * 4.3f, .1f, Sin(a) * 4.1f), new Vector3(1.3f, .9f, 1.1f) * (.6f + .7f * Dice(i, 11)), a, .7f, new(.55f, .57f, .60f), 10); }
    }, 12) { Plain = 70, Joined = 34 };
    /// <summary>Where the ladder stands, and how far one rung is from the next.</summary>
    internal const float Rungs = -2.03f, Rung = .235f;
    private static float Floor_(float x) => MathF.Floor(x);
    private static readonly House Bright = new("harbour-light", (m, _, _) => { for (int i = 0; i < 4; i++) { var turn = Matrix4x4.CreateRotationY(i * PI / 2); Vector3 T(Vector3 p) => Vector3.TransformNormal(p, turn); m.Flat(Looks.Glow, T(new(-.92f, Deck + .1f, .90f)), T(new(1.84f, 0, 0)), new(0, 2.2f, 0), T(Vector3.UnitZ)); } }, 1.4f) { Throws = false };
    /// <summary>A fish of iron on the roof that swims against the wind.</summary>
    private static readonly House Fish = new("harbour-fish", (m, _, _) =>
    {
        m.Sheet(Looks.Coal, (u, v) => { float x = (u - .5f) * 2, body = .34f * Pow(MathF.Max(0, 1 - x * x), .7f) * (1 - .35f * x), tail = MathF.Max(0, -x - .72f) * 1.5f; return new(x * 1.05f, (v * 2 - 1) * (body + tail + .035f), .055f * (1 - Pow(v * 2 - 1, 2)) * 1); }, 20, 6, Vector3.UnitZ, (u, v) => new(u * 2, v)); m.Sheet(Looks.Coal, (u, v) => { float x = (u - .5f) * 2, body = .34f * Pow(MathF.Max(0, 1 - x * x), .7f) * (1 - .35f * x), tail = MathF.Max(0, -x - .72f) * 1.5f; return new(x * 1.05f, (v * 2 - 1) * (body + tail + .035f), -.055f * (1 - Pow(v * 2 - 1, 2))); }, 20, 6, -Vector3.UnitZ, (u, v) => new(u * 2, v));
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Coal, (u, v) => new(.25f - .5f * u - .25f * v, s * (.28f + .30f * v * (1 - u)), 0), 3, 2, Vector3.UnitZ, (u, v) => new(u, v)); m.Tube(Looks.Iron, [new(0, -.6f, 0), new(0, 0, 0)], _ => .05f, null, 6);
    }, 1.2f) { Throws = false };

    // ---------------------------------------------------------------- the flags

    private const float Tall = 8.2f, Long = 5.6f, Wide = 1.35f;
    private static readonly House Mast = new("harbour-mast", (m, _, _) => { m.Bamboo(Looks.Bamboo, new(0, -.8f, 0), new(.10f, Tall + .7f, 0), .062f, null, 8); m.Bamboo(Looks.Bamboo, new(-.1f, Tall, 0), new(Wide + .2f, Tall + .05f, 0), .024f, null, 6); m.Lash(Looks.Rope, new(.09f, Tall, 0), Vector3.UnitY, .08f, .02f, 4); for (int i = 0; i < 9; i++) m.Stalk(Looks.Green, new(.1f, Tall + .6f, 0), new(.1f + .5f * Cos(i * 2.4f), Tall + 1.0f + .25f * Dice(i, 12), .5f * Sin(i * 2.4f)), .035f, new(.6f, .8f, .4f)); for (int i = 0; i < 5; i++) m.Stone(Looks.Field, new(.32f * Cos(i * 1.26f), .06f, .32f * Sin(i * 1.26f)), new(.42f, .34f, .36f), i, .6f, new(.75f), 7); }, 5) { Plain = 40, Casts = 0b0011 };
    private static readonly House[] Banner = [.. Enumerable.Range(0, 3).Select(kind => new House("harbour-flag" + kind, (m, _, _) => m.Sheet(Cloth, (u, v) => new(.10f + u * Wide, Tall - .04f - v * Long, .10f * u * Sin(v * 9 + u * 2) + .16f * u * v * Sin(v * 4 + 1)), 26, 104, Vector3.UnitZ, (u, v) => new(u * Wide, v * Long), (u, v) => new(Dyed(kind, u * Wide, v * Long) * (1.05f - .15f * v + .10f * Sin(v * 9 + u * 2)), 1)), 5) { Casts = 0b0011, Plain = 30 })];
    /// <summary>The colour at a point, in metres from the upper corner. Above the sun, below it the catch, and at the foot the sea.</summary>
    private static Vector3 Dyed(int kind, float x, float y)
    {
        Vector3 white = new(1.25f, 1.20f, 1.08f), blue = new(.07f, .19f, .46f), ochre = new(1.15f, .52f, .07f), pale = new(.22f, .48f, .72f); var ground = kind switch { 0 => blue, 1 => ochre, _ => white }; var other = kind switch { 0 => ochre, 1 => blue, _ => blue };
        // The sea: rows of waves, each a half round with a white edge.
        float sea = 3.95f + .10f * Sin(x * 9); if (y > sea) { int row = (int)((y - sea) / .30f); float dx = (x + (row % 2) * .27f) / .54f; dx = (dx - MathF.Floor(dx) - .5f) * .54f; float r = Sqrt(dx * dx + Pow(y - sea - row * .30f - .30f, 2)); return r is > .20f and < .27f ? white : r is > .09f and < .14f ? white : kind == 0 ? pale : blue; }
        if (Vector2.Distance(new(x, y), new(Wide / 2, .95f)) is var d && d < .48f) return other; if (d is > .54f and < .60f) return kind == 2 ? other : white;
        // The fish leaps: its back along an arc, a tail in two points, an eye.
        float s = (y - 1.75f) / 1.75f; if (s is > 0 and < 1) { float mid = Wide / 2 + .22f * Sin(s * PI) - .12f, w = s < .78f ? .30f * Pow(Sin(PI * MathF.Min(1, s / .80f)), .7f) + .03f : .04f + (s - .78f) * 1.3f, off = x - mid; if (s > .92f && Abs(off) < (s - .92f) * 2.2f) return ground; if (Vector2.Distance(new(off, y), new(.08f, 2.02f)) < .045f) return ground; if (Abs(off) < w) return Abs(off) > w - .035f ? white : off > .02f ? (kind == 2 ? blue : white) : (kind == 0 ? pale : kind == 1 ? blue : pale); }
        return x < .05f || x > Wide - .05f ? other : ground;
    }

    // ---------------------------------------------------------------- fish that dry

    /// <summary>Where the frames stand on which squid and flat fish dry, and how they are turned.</summary>
    internal static readonly (float X, float Z, float Turn)[] Racks = [(23, -45, .2f), (22, -40.5f, .3f), (-14, -59.5f, .1f), (-31, -56, -.3f)];
    private static readonly House Rack = new("harbour-rack", (m, fine, _) =>
    {
        int k = 0; foreach (float x in (float[])[-2.6f, 0, 2.6f]) foreach (int s in (int[])[-1, 1]) m.Log(Post, new(x, -.3f, s * .75f), new(x + .04f, 2.35f, -s * .16f), .055f, .045f, default, new Vector3(.9f + .3f * Dice(++k, 14)), .05f, 6);
        foreach (var (y, z) in ((float, float)[])[(2.12f, 0), (1.55f, .30f), (1.55f, -.30f), (.98f, .52f)])
        {
            m.Log(Looks.Bamboo, new(-2.95f, y, z), new(2.95f, y + .03f, z), .035f, .03f, new(0, -.06f, 0), null, .02f, 6);
            for (int i = 0; i < 17; i++) { if (Dice(++k, 15) < .14f) continue; float x = -2.6f + i * .325f + .05f * Dice(k, 16), l = .34f + .14f * Dice(k, 17), w = .095f + .03f * Dice(k, 18); bool squid = y > 2 || i % 3 == 0; var tone = squid ? new Vector3(1.25f, .98f, .74f) : new Vector3(.80f, .70f, .62f); tone *= .8f + .35f * Dice(k, 19); m.Sheet(Cloth, (u, v) => { float half = squid ? w * (v < .55f ? 1.1f - .5f * Abs(v - .25f) : .5f + .25f * Sin(u * 20)) : w * (v < .8f ? Sin(PI * MathF.Min(1, .12f + v)) + .1f : .35f + (v - .8f) * 3); return new(x + (u * 2 - 1) * half, y - .03f - v * l, z + .03f * Sin(v * 3 + k) + .03f * Pow(u * 2 - 1, 2)); }, 3, 5, Vector3.UnitZ, (u, v) => new(u * .3f, v * .5f), (_, v) => new(tone * (1.05f - .2f * v), 1)); }
        }
    }, 3) { Plain = 40, Joined = 18 };

    // ---------------------------------------------------------------- the place

    public static void Solids(Plan plan)
    {
        var none = new Vector4(1, 1, 1, 0); foreach (var (x, z, turn, kind, size) in Huts.Where((_, i) => i != Menders.Hut)) { var (X, Z, wall) = Sizes[kind]; var at = On(x, z); plan.Box(at - new Vector3(0, 1, 0), new Vector3(2 * X + .3f, Floor + wall + (kind == 0 ? 3.4f : 4.4f), 2 * Z + .3f) * new Vector3(size, 1, size), Amagaura.Turn + turn, none); var step = Vector3.Transform(new(0, 0, Z + .75f), Set(at, turn, size)); plan.Box(step with { Y = at.Y - 1 }, new(2 * X * size, 1 + Floor * size, 1.15f * size), Amagaura.Turn + turn, none); }
        var foot = On(Light.X, Light.Y); plan.Box(foot - new Vector3(0, 1.5f, 0), new(5.6f * Grand, 1.5f + Foot * Grand, 5.6f * Grand), Amagaura.Turn, none); plan.Box(foot, new(3.0f * Grand, Deck * Grand - .4f, 3.0f * Grand), Amagaura.Turn, none);
        // Up there: the boards of the gallery, the room of the lamp, and the rail, open where the ladder ends.
        plan.Box(Up(0, Deck - .10f, 0), new(3.9f * Grand, .165f * Grand, 3.9f * Grand), Amagaura.Turn, none); plan.Box(Up(0, Deck, 0), new(2.0f * Grand, 3.6f, 2.0f * Grand), Amagaura.Turn, none);
        foreach (int s in (int[])[-1, 1]) { plan.Box(Up(s * 1.80f, Deck, 0), new(.12f, 1.35f, 3.8f * Grand), Amagaura.Turn, none); plan.Box(Up(s * 1.24f, Deck, -1.80f), new(1.24f * Grand, 1.35f, .12f), Amagaura.Turn, none); } plan.Box(Up(0, Deck, 1.80f), new(3.8f * Grand, 1.35f, .12f), Amagaura.Turn, none); plan.Box(Up(0, Deck, -1.84f), new(1.3f * Grand, 1.35f, .10f), Amagaura.Turn, none); foreach (var (x, z, _) in Flags) plan.Post(On(x, z), .2f, 9); foreach (var (x, z, turn) in Racks) plan.Box(On(x, z, -.3f), new(5.6f, 2.6f, 1.2f), Amagaura.Turn + turn, none);
    }
    public static bool Bare(Vector3 p) { var o = p - Amagaura.On(0, 0, 0); if (o.X * o.X + o.Z * o.Z > 130 * 130) return false; foreach (var h in Huts) if (Exact.Far(p, Amagaura.On(h.X, 0, h.Z)) < 3.4f) return true; return Exact.Far(p, Amagaura.On(Light.X, 0, Light.Y)) < 6.8f; }
    /// <summary>Nothing taller than grass stands around the houses, nor before the tower on the side where the road from Momiji comes over the rise.</summary>
    public static bool Open(Vector3 p)
    {
        var o = p - Amagaura.On(0, 0, 0); if (o.X * o.X + o.Z * o.Z > 190 * 190) return false; foreach (var h in Huts) if (Exact.Far(p, Amagaura.On(h.X, 0, h.Z)) < 7) return true; var foot = Amagaura.On(Light.X, 0, Light.Y); if (Exact.Far(p, foot) < 12) return true;
        foreach (var eye in Eyes) { var d = Exact.Unit(Exact.Flat(eye - foot)); float s = (p.X - foot.X) * d.X + (p.Z - foot.Z) * d.Z, a = Abs((p.X - foot.X) * d.Z - (p.Z - foot.Z) * d.X); if (s > 0 && s < Exact.Far(eye, foot) && a < 5) return true; } return false;
    }
    private static readonly Vector3[] Eyes = [new(-256, 0, 501), new(-344, 0, 618)];

    /// <summary>The wall beside the door of each hut, at the height of the eyes. See Folk/Bailed.cs.</summary>
    public static Matrix4x4[] Doors => _doors ??= [.. Huts.Select(h => Matrix4x4.CreateTranslation(new Vector3(h.Kind == 0 ? -2.45f : h.Kind == 1 ? 1.72f : 1.12f, Floor + 1.22f, Sizes[h.Kind].Z + .07f)) * Set(On(h.X, h.Z), h.Turn, h.Size))];
    private static Matrix4x4[]? _doors;
    /// <summary>The ground before the steps of a hut. Z goes away from it.</summary>
    public static Matrix4x4 Yard(int hut) { var h = Huts[hut]; return Matrix4x4.CreateTranslation(h.Kind == 0 ? .9f : h.Kind == 1 ? -1.0f : 1.4f, 0, Sizes[h.Kind].Z + 2.7f) * Set(On(h.X, h.Z), h.Turn, h.Size); }

    public static IEnumerable<Action> Parts() { foreach (var one in (House[])[.. Made, .. Panes, Tower, Bright, Fish, Rack, Mast, .. Banner]) yield return () => { while (one.Ahead()) { } }; }

    /// <summary>In which hours the lamp of the tower burns. Whoever tends it is late in the morning.</summary>
    private static float Dark(float hour) => Math.Clamp(MathF.Max(6.9f - hour, hour - 17.1f) * 2.2f, 0, 1);
    private static readonly List<Instance> _lit = [];
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var mid = Amagaura.On(0, 0, -50); float away = Vector3.Distance(canvas.Eye, mid); if (away > 560 || !canvas.Sees(mid, 70, 560)) return; float t = canvas.Time, dark = Dark(w.Hour); var warm = new Vector3(1, .56f, .24f); _lit.Clear();
        for (int i = 0; i < Huts.Length; i++)
        {
            var (x, z, turn, kind, size) = Huts[i]; var at = Set(On(x, z), turn, size); if (!canvas.Sees(at.Translation + new Vector3(0, 3, 0), 7, 420)) continue; if (i != Menders.Hut) Made[kind].Draw(canvas, at, copy: i); else if (Vector3.Distance(canvas.Eye, at.Translation) < Menders.Real) continue;
            // One goes to bed early, one never.
            float own = Dice(i, 13), burns = i == 3 ? dark : dark * Math.Clamp((21.3f + 2.2f * own - (w.Hour < 12 ? w.Hour + 24 : w.Hour)) * 3, 0, 1); if (w.Hour < 12) burns = MathF.Max(burns, dark * Math.Clamp((w.Hour - 4.4f - own) * 3, 0, 1)); float far = Vector3.Distance(canvas.Eye, at.Translation); if (far > 260) continue;
            Panes[kind].Draw(canvas, at, RenderPass.Color, copy: i, light: .25f + .60f * burns); if (burns <= .02f || far > 90) continue; var (wx, wy, ww, wh) = Windows(kind)[0]; canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new(wx + ww / 2, wy + wh * .4f, Sizes[kind].Z + .9f), at), warm * (.55f * burns * (1 + .04f * Sin(t * 7 + i))), 8, false) with { Falloff = 1.3f, Scatter = .15f });
        }
        for (int i = 0; i < Racks.Length; i++) { var (x, z, turn) = Racks[i]; if (canvas.Sees(On(x, z, 1), 4, 200)) Rack.Draw(canvas, Set(On(x, z), turn), copy: i); }
        // As long as something asks for a ladle out there nobody has a catch to show.
        bool tied = Folk.Bailed.Fears(w); foreach (var (x, z, kind) in Flags)
        {
            var foot = On(x, z); if (!canvas.Sees(foot + new Vector3(0, 5, 0), 6, 380)) continue; float blow = 2.3f + .22f * Sin(t * .7f + x) + .10f * Sin(t * 1.9f + z); var at = Matrix4x4.CreateScale(1.25f) * Matrix4x4.CreateRotationY(blow) * Matrix4x4.CreateTranslation(foot); Mast.Draw(canvas, at, moves: true, copy: (int)x + 60); (tied ? Folk.Bailed.Furled : Banner[kind]).Draw(canvas, at, moves: true, copy: (int)x + 60);
        }
        var base_ = On(Light.X, Light.Y); if (!canvas.Sees(base_ + new Vector3(0, 10, 0), 14, 560)) return; var tower = Set(base_, 0, Grand); Tower.Draw(canvas, tower); Fish.Draw(canvas, Matrix4x4.CreateScale(Grand) * Matrix4x4.CreateRotationY(.8f + .5f * Sin(t * .23f) + .15f * Sin(t * 1.1f)) * Matrix4x4.CreateTranslation(base_ + new Vector3(0, (Deck + 6.4f) * Grand, 0)), RenderPass.Color, moves: true);
        dark = Lit(w); Bright.Draw(canvas, tower, RenderPass.Color, light: .25f + .55f * dark); LightTower.Draw(canvas, w); if (dark <= 0) return; var flame = base_ + new Vector3(0, Lamp * Grand, 0); float near = Vector3.Distance(canvas.Eye, flame), wide = Math.Clamp((near - 40) / 120, 0, 1), flicker = 1 + .05f * Sin(t * 6.1f) + .04f * Sin(t * 15.7f);
        var to = Exact.Unit(Exact.Flat(canvas.Eye - flame)); if (near > 7 && Island.Wayside.Burning(canvas, flame + to * 1.3f, 1.5f, .020f, 1.7f * dark * flicker, 77) is { } one) { _lit.Add(one); Island.Wayside.Flames(canvas, _lit, "harbour-flame"); }
        // Its light lies on its own roof and gallery, and on the stones at its foot.
        canvas.Lights.Add(LocalLight.Point(flame + to * 3.8f + new Vector3(0, .7f, 0), warm * ((7 + 13 * wide) * dark * flicker), 26 + 14 * wide, false) with { Falloff = 1.4f, Scatter = .35f + .5f * wide });
    }
}
