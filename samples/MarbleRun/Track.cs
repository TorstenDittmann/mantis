using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>What a piece is made of.</summary>
internal enum Finish { Red, Yellow, Blue, Green, Oak, Walnut, Stone, Glass }

/// <summary>One solid at its place. A piece with Hits also stops marbles.</summary>
internal readonly record struct Piece(Solid Solid, Finish Finish, Vector3 At, Quaternion Turn, bool Hits = true)
{
    public Matrix4x4 Place => CreateFromQuaternion(Turn) * CreateTranslation(At);
}

/// <summary>
/// The whole run: every gutter, stair, bowl and pipe is a solid built here from a few numbers. The physics and the picture
/// use the same solids, so what a marble touches is what you see.
/// </summary>
internal static class Track
{
    public const float Marble = .12f, Gate = 2.3f;
    private const float Inner = .2f, Outer = .25f, Middle = .9f;

    // Quarter turns, written out so that no trigonometry is needed.
    private const float Half = .70710678f;
    private static readonly Quaternion Flat = new(-Half, 0, 0, Half), Right = new(0, -Half, 0, Half), Left = new(0, Half, 0, Half);

    private static readonly Outline Gutter = Outline.Band(Inner, Outer, 172, 196, 12);

    /// <summary>The way through the run, in order. The stairs and the bowl count as straight lines.</summary>
    public static readonly Curve[] Path = Ways();
    /// <summary>Where each part of the way starts, measured from the top.</summary>
    public static readonly float[] Starts = [.. Path.Select((_, i) => Path[..i].Sum(p => p.Length))];
    public static float Length => Starts[^1] + Path[^1].Length;

    public static readonly Vector3 Tray = new(3.75f, 0, Middle);
    public static readonly Piece[] Pieces = [.. Build()];

    private static Curve[] Ways()
    {
        // Two bends, then a coil of two and a half turns. The last handle runs along the start of the coil.
        const float climb = -1.6f, turns = 2.5f, radius = .85f;
        Vector3 coil = new(2.3f, 5.45f, radius), slope = new(1, climb / (turns * 2 * MathF.PI * radius), 0);
        var top = Curve.Bezier(new(-4.4f, 6.45f, -.4f), new(-3.4f, 6.32f, -.4f), new(-2.4f, 6.19f, -.9f), new(-1.4f, 6.05f, -.4f),
                new(-.4f, 5.91f, .1f), coil - slope * 1.3f, coil)
            .Then(Curve.Helix(radius, climb, turns, coil with { Z = 0 }));
        Vector3 low = new(coil.X, coil.Y + climb, -radius);
        var back = slope with { X = -1 };
        top = top.Then(Curve.Line(low, low + back * .9f));
        Vector3 step = low + back * .9f;
        var stairs = Curve.Line(step, new(-.6f, 2.83f, -radius));
        var chute = Curve.Bezier(new(-.6f, 2.83f, -radius), new(-1.2f, 2.72f, -radius), new(-1.8f, 2.6f, -.62f), new(-2.6f, 2.52f, -.62f));
        var bowl = Curve.Line(new(-2.6f, 2.52f, -.62f), Hole);
        var pipe = Curve.Bezier(Hole, Hole - Vector3.UnitY * .55f, new(-2.75f, .86f, Middle - .3f), new(-1.9f, .81f, Middle - .1f),
            new(-1.5f, .787f, Middle), new(-1.3f, .772f, Middle), new(-.9f, .75f, Middle));
        var last = Curve.Line(new(-.9f, .75f, Middle), new(2.95f, .52f, Middle));
        return [top.WithUp(Vector3.UnitY), stairs, chute.WithUp(Vector3.UnitY), bowl, pipe, last.WithUp(Vector3.UnitY)];
    }

    private static Vector3 Hole => new(-2.9f, 1.42f, .1f);

    private static IEnumerable<Piece> Build()
    {
        var still = Quaternion.Identity;
        yield return new(Solid.RoundedBox(new(11.2f, .4f, 6), .12f), Finish.Oak, new(0, -.2f, .35f), still);

        yield return new(Solid.Sweep(Gutter, Path[0]), Finish.Red, default, still);
        var stop = Path[0].At(.02f);
        yield return new(Solid.Cylinder(Outer, .05f), Finish.Red, stop.Position, new Quaternion(0, 0, Half, Half));

        // The gate slides up in a small arch.
        var gate = Path[0].At(Gate);
        yield return new(Solid.Arch(.56f, .62f, .09f, .12f, 24), Finish.Oak, gate.Position - Vector3.UnitY * .3f, Right, false);

        // Six steps between two sides.
        const int steps = 6;
        const float rise = .15f, run = .31f, wide = .62f;
        Vector3 foot = new(Path[1].At(Path[1].Length).Position.X + .02f, 2.6f, -.85f);
        yield return new(Solid.Stairs(steps, wide, rise, run), Finish.Yellow, foot, Right);
        var side = Solid.Extrude(Outline.Polygon([new(0, 0), new(steps * run, 0), new(steps * run, steps * rise + .28f), new(0, .3f)]), .06f);
        foreach (float z in (float[])[-1, 1]) yield return new(side, Finish.Walnut, foot + new Vector3(0, 0, z * (wide / 2 + .03f)), still);

        // The chute starts wide enough for a bouncing marble and ends narrow.
        yield return new(Solid.Sweep(Gutter, Path[2], t => 1.45f - .45f * Ease(t)), Finish.Blue, default, still);

        yield return new(Solid.Turned(
        [
            new(.28f, 0), new(.42f, .05f), new(.64f, .17f), new(.88f, .37f), new(1.06f, .62f), new(1.13f, .86f),
            new(1.19f, .86f), new(1.12f, .58f), new(.93f, .31f), new(.67f, .1f), new(.44f, -.03f), new(.28f, -.08f)
        ], 48, 60, ring: true), Finish.Green, Hole + Vector3.UnitY * .08f, still);

        // Three marbles that meet in a hole hold each other up unless all three fit through.
        yield return new(Solid.Tube(Path[4], .3f, .035f, 24), Finish.Glass, default, still);
        yield return new(Solid.Sweep(Gutter, Path[5], t => 1.45f - .45f * t), Finish.Yellow, default, still);
        foreach (float x in (float[])[-.1f, .85f, 1.8f]) yield return new(Solid.Arch(.72f, .78f, .15f, .34f, 24), Finish.Stone, new(x, 0, Middle), Left);

        var rim = Outline.Rectangle(1.9f, 1.3f, .3f, 8).WithHole(Outline.Rectangle(1.7f, 1.1f, .2f, 8));
        yield return new(Solid.Extrude(rim, .2f), Finish.Walnut, Tray + new Vector3(0, .1f, 0), Flat);

        // Two cones that spread the marbles out, or they would queue back into the gutter.
        yield return new(Solid.Cone(.15f, .3f), Finish.Blue, Tray + new Vector3(.05f, .15f, .07f), still);
        yield return new(Solid.Cone(.15f, .3f), Finish.Red, Tray + new Vector3(.5f, .15f, -.12f), still);

        foreach (var post in Posts()) yield return post;
    }

    /// <summary>Turned posts that hold the track up, wherever a straight one down to the table is free.</summary>
    private static IEnumerable<Piece> Posts()
    {
        var made = new List<Vector2>();
        foreach (int way in (int[])[0, 2, 5])
            for (float at = .12f; at < Path[way].Length - .1f; at += .1f)
            {
                var head = Path[way].At(at).Position - Vector3.UnitY * (Outer + .01f);
                if (made.Any(m => Vector2.Distance(m, new(head.X, head.Z)) < 1.15f) || Blocked(way, at, head)) continue;
                made.Add(new(head.X, head.Z));
                yield return Post(head);
            }
        // The stairs and the bowl stand on their own.
        foreach (float x in (float[])[-.2f, .95f]) yield return Post(new(x, 2.6f, -.85f));
        foreach (var (x, z) in ((float, float)[])[(-.72f, -.42f), (-.72f, .42f), (.72f, -.42f), (.72f, .42f)])
            yield return Post(Hole + new Vector3(x, .3f, z));
    }

    private static Piece Post(Vector3 head)
    {
        float h = head.Y;
        return new(Solid.Turned([new(0, 0), new(.17f, 0), new(.17f, .05f), new(.08f, .11f), new(.055f, .2f), new(.055f, h - .12f), new(.1f, h - .03f), new(.1f, h), new(0, h)], 20, 40),
            Finish.Oak, head with { Y = 0 }, Quaternion.Identity, false);
    }

    private static bool Blocked(int way, float from, Vector3 head)
    {
        for (int i = 0; i < Path.Length; i++)
            for (float at = 0; at < Path[i].Length; at += .1f)
            {
                var p = Path[i].At(at).Position;
                if (p.Y > head.Y + .1f || i == way && MathF.Abs(at - from) < .5f) continue;
                float reach = i == 3 ? 1.25f : i == 1 ? .55f : .45f;
                if (Vector2.Distance(new(p.X, p.Z), new(head.X, head.Z)) < reach) return true;
            }
        return false;
    }

    private static float Ease(float t) => t * t * (3 - 2 * t);
}
