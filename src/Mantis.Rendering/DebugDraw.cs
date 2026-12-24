using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>What happens to the parts of a debug shape that lie behind the world.</summary>
public enum DebugDepth
{
    /// <summary>Hidden parts stay visible but faint.</summary>
    Faint,
    /// <summary>Hidden parts are left out, as on a real object.</summary>
    Test,
    /// <summary>Everything shows, whatever is in front of it.</summary>
    None
}

/// <summary>One line, dot, letter or label plate as the GPU reads it. See debug.vert.wgsl.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct DebugShape(Vector4 A, Vector4 B, Vector4 Color, Vector4 Extra);

/// <summary>
/// Lines, boxes, spheres, arrows and labels at places in the world, for looking at what a game computes. A game reaches
/// it through Game.DebugDraw, which is null unless a host was asked to draw debug shapes, so
/// <c>DebugDraw?.Line(a, b)</c> costs a null check otherwise. Shapes drawn during a tick show for that tick, or for as
/// many as asked. Shapes drawn during Draw show for that frame. Nothing here changes the game, so a replay
/// is the same with and without it. See docs/debug-drawing.md.
/// </summary>
public sealed partial class DebugDraw
{
    /// <summary>Most lines, dots and letters in one frame.</summary>
    public const int Limit = 1 << 18;
    private const int CircleSteps = 32;

    private readonly List<(DebugShape Shape, int Until)> _tickLines = [], _tickLetters = [];
    private readonly List<DebugShape> _frameLines = [], _frameLetters = [], _shapes = [];
    private int _tick;
    private bool _inFrame;

    public DebugDraw(DebugLayers layers = DebugLayers.All) => Layers = layers;

    /// <summary>The ready-made views to draw. The game's own shapes always show.</summary>
    public DebugLayers Layers { get; set; }

    /// <summary>Width of lines in pixels.</summary>
    public float LineWidth
    {
        get;
        set => field = value > 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 2;

    /// <summary>Lines, dots and letters of the last finished frame.</summary>
    public int Count => _shapes.Count;
    /// <summary>What the last finished frame left out: shapes past <see cref="Limit"/> or without a finite position.</summary>
    public int Dropped { get; private set; }

    internal ReadOnlySpan<DebugShape> Shapes => CollectionsMarshal.AsSpan(_shapes);

    // ---- Shapes. Every position is in world units.

    /// <summary>A straight line between two points.</summary>
    /// <param name="ticks">How many ticks the shape shows, starting with the current one. Shapes from Draw ignore it.</param>
    public void Line(Vector3 from, Vector3 to, Vector4? color = null, int ticks = 1, DebugDepth depth = DebugDepth.Faint) =>
        Add(from, to, LineWidth, color, ticks, depth);

    /// <summary>A round dot with a size in pixels.</summary>
    public void Point(Vector3 at, Vector4? color = null, float size = 8, int ticks = 1, DebugDepth depth = DebugDepth.Faint)
    {
        if (!(size > 0) || !float.IsFinite(size)) throw new ArgumentOutOfRangeException(nameof(size));
        Add(at, at, size, color, ticks, depth);
    }

    /// <summary>A line with a head at its end.</summary>
    public void Arrow(Vector3 from, Vector3 to, Vector4? color = null, int ticks = 1, DebugDepth depth = DebugDepth.Faint)
    {
        Line(from, to, color, ticks, depth);
        var along = to - from;
        float length = along.Length();
        if (!(length > 0)) return;
        along /= length;
        var (side, up) = Around(along);
        float head = MathF.Min(length * .3f, .25f);
        var neck = to - along * head;
        foreach (var way in (ReadOnlySpan<Vector3>)[side, -side, up, -up]) Line(to, neck + way * (head * .5f), color, ticks, depth);
    }

    /// <summary>The edges of an axis-aligned box.</summary>
    public void Box(Vector3 min, Vector3 max, Vector4? color = null, int ticks = 1, DebugDepth depth = DebugDepth.Faint) =>
        OrientedBox((min + max) / 2, (max - min) / 2, Quaternion.Identity, color, ticks, depth);

    /// <summary>The edges of a box turned around its center.</summary>
    public void OrientedBox(Vector3 center, Vector3 halfSize, Quaternion rotation, Vector4? color = null, int ticks = 1,
        DebugDepth depth = DebugDepth.Faint)
    {
        Vector3 x = Vector3.Transform(Vector3.UnitX * halfSize.X, rotation), y = Vector3.Transform(Vector3.UnitY * halfSize.Y, rotation),
            z = Vector3.Transform(Vector3.UnitZ * halfSize.Z, rotation);
        for (int i = 0; i < 4; i++)
        {
            float a = (i & 1) == 0 ? -1 : 1, b = (i & 2) == 0 ? -1 : 1;
            Line(center - x + y * a + z * b, center + x + y * a + z * b, color, ticks, depth);
            Line(center - y + x * a + z * b, center + y + x * a + z * b, color, ticks, depth);
            Line(center - z + x * a + y * b, center + z + x * a + y * b, color, ticks, depth);
        }
    }

    /// <summary>A circle around an axis.</summary>
    public void Circle(Vector3 center, Vector3 axis, float radius, Vector4? color = null, int ticks = 1, DebugDepth depth = DebugDepth.Faint)
    {
        var (side, up) = Around(Vector3.Normalize(axis));
        Arc(center, side * radius, up * radius, 0, MathF.Tau, color, ticks, depth);
    }

    /// <summary>Three circles around a point.</summary>
    public void Sphere(Vector3 center, float radius, Vector4? color = null, int ticks = 1, DebugDepth depth = DebugDepth.Faint)
    {
        Circle(center, Vector3.UnitX, radius, color, ticks, depth);
        Circle(center, Vector3.UnitY, radius, color, ticks, depth);
        Circle(center, Vector3.UnitZ, radius, color, ticks, depth);
    }

    /// <summary>A capsule around the line between two points.</summary>
    public void Capsule(Vector3 from, Vector3 to, float radius, Vector4? color = null, int ticks = 1, DebugDepth depth = DebugDepth.Faint)
    {
        var along = to - from;
        if (!(along.LengthSquared() > 0))
        {
            Sphere(from, radius, color, ticks, depth);
            return;
        }
        along = Vector3.Normalize(along);
        var (side, up) = Around(along);
        Circle(from, along, radius, color, ticks, depth);
        Circle(to, along, radius, color, ticks, depth);
        foreach (var way in (ReadOnlySpan<Vector3>)[side, up])
        {
            Line(from + way * radius, to + way * radius, color, ticks, depth);
            Line(from - way * radius, to - way * radius, color, ticks, depth);
            Arc(to, way * radius, along * radius, 0, MathF.PI, color, ticks, depth);
            Arc(from, way * radius, along * radius, MathF.PI, MathF.Tau, color, ticks, depth);
        }
    }

    /// <summary>What an eye sees: every direction within an angle in radians of forward, up to a range.</summary>
    public void Cone(Vector3 eye, Vector3 forward, float halfAngle, float range, Vector4? color = null, int ticks = 1,
        DebugDepth depth = DebugDepth.Faint)
    {
        forward = Vector3.Normalize(forward);
        var (side, up) = Around(forward);
        halfAngle = Math.Clamp(halfAngle, 0, MathF.PI);
        float reach = range * MathF.Cos(halfAngle), wide = range * MathF.Sin(halfAngle);
        foreach (var way in (ReadOnlySpan<Vector3>)[side, up])
        {
            Line(eye, eye + forward * reach + way * wide, color, ticks, depth);
            Line(eye, eye + forward * reach - way * wide, color, ticks, depth);
            Arc(eye, forward * range, way * range, -halfAngle, halfAngle, color, ticks, depth);
        }
        if (wide > range * 1e-3f) Circle(eye + forward * reach, forward, wide, color, ticks, depth);
    }

    /// <summary>Lines from each point to the next, with a dot on every corner and an arrow at the end.</summary>
    public void Path(IReadOnlyList<Vector3> points, Vector4? color = null, int ticks = 1, DebugDepth depth = DebugDepth.Faint)
    {
        ArgumentNullException.ThrowIfNull(points);
        for (int i = 1; i < points.Count; i++)
        {
            if (i == points.Count - 1) Arrow(points[i - 1], points[i], color, ticks, depth);
            else
            {
                Line(points[i - 1], points[i], color, ticks, depth);
                Point(points[i], color, 6, ticks, depth);
            }
        }
    }

    /// <summary>The axes of a transform: X in red, Y in green and Z in blue.</summary>
    public void Axes(Matrix4x4 transform, float size = 1, int ticks = 1, DebugDepth depth = DebugDepth.Faint)
    {
        var at = transform.Translation;
        Arrow(at, at + Vector3.TransformNormal(Vector3.UnitX, transform) * size, new(1, .25f, .2f, 1), ticks, depth);
        Arrow(at, at + Vector3.TransformNormal(Vector3.UnitY, transform) * size, new(.3f, .9f, .25f, 1), ticks, depth);
        Arrow(at, at + Vector3.TransformNormal(Vector3.UnitZ, transform) * size, new(.3f, .5f, 1, 1), ticks, depth);
    }

    /// <summary>
    /// A label centered above a point, on a dark plate. It keeps its size in pixels at every distance. The
    /// <see cref="PixelFont"/> has ASCII letters, drawn as capitals, and a new line starts another row.
    /// </summary>
    public void Text(Vector3 at, string text, Vector4? color = null, int scale = 2, int ticks = 1, DebugDepth depth = DebugDepth.None)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(scale);
        if (text.Length == 0) return;
        var ink = color ?? Vector4.One;
        float hidden = Hidden(depth);
        var size = PixelFont.Measure(text, scale);
        // Whole pixels, so the letters stay sharp. The shader rounds the point itself.
        float left = -MathF.Floor(size.X / 2), top = -size.Y - 8;
        float margin = 2 * scale;
        Keep(new(new(at, -1), new(left - margin, top - margin, 0, hidden), new(0, 0, 0, .6f * ink.W),
            new(size.X + 2 * margin, size.Y + 2 * margin, 0, 0)), ticks, letter: true);
        float y = top;
        foreach (var line in text.AsSpan().EnumerateLines())
        {
            float x = left;
            foreach (char c in line)
            {
                if (c != ' ')
                {
                    var columns = PixelFont.Columns(c);
                    Keep(new(new(at, -2), new(x, y, scale, hidden), ink, new(5 * scale, 7 * scale,
                        columns[0] | columns[1] << 7 | columns[2] << 14, columns[3] | columns[4] << 7)), ticks, letter: true);
                }
                x += PixelFont.Advance * scale;
            }
            y += PixelFont.LineHeight * scale;
        }
    }

    // ---- Lifetimes. GameSession and Game.DrawFrame call these. A game that owns its loop calls them itself.

    /// <summary>Forget every shape, as before tick 0 of a new run.</summary>
    public void Restart()
    {
        _tickLines.Clear();
        _tickLetters.Clear();
        _tick = _looks = _listens = 0;
        _inFrame = false;
    }

    /// <summary>Start a tick. Shapes whose time is over go, and new ones belong to this tick until <see cref="BeginFrame"/>.</summary>
    public void BeginTick(int tick)
    {
        _tick = tick;
        _inFrame = false;
        _tickLines.RemoveAll(s => s.Until < tick);
        _tickLetters.RemoveAll(s => s.Until < tick);
        _looks = _listens = 0;
        Mantis.Core.Perception.Observer = Shows(DebugLayers.Sight | DebugLayers.Sounds) ? this : null;
    }

    /// <summary>End a tick. Checks of <see cref="Mantis.Core.Perception"/> are no longer drawn.</summary>
    public void EndTick()
    {
        if (ReferenceEquals(Mantis.Core.Perception.Observer, this)) Mantis.Core.Perception.Observer = null;
    }

    /// <summary>Start a frame. New shapes belong to it alone until <see cref="EndFrame"/>.</summary>
    public void BeginFrame()
    {
        _frameLines.Clear();
        _frameLetters.Clear();
        _found.Clear();
        _inFrame = true;
    }

    /// <summary>Finish the frame: the shapes of the current tick and of the frame, with labels on top.</summary>
    public void EndFrame()
    {
        _inFrame = false;
        _shapes.Clear();
        Dropped = 0;
        void Take(DebugShape shape)
        {
            if (_shapes.Count < Limit && Finite(shape.A) && Finite(shape.B)) _shapes.Add(shape);
            else Dropped++;
        }
        foreach (var (shape, _) in _tickLines) Take(shape);
        foreach (var shape in _frameLines) Take(shape);
        foreach (var (shape, _) in _tickLetters) Take(shape);
        foreach (var shape in _frameLetters) Take(shape);
    }

    // ---- Parts.

    private void Arc(Vector3 center, Vector3 x, Vector3 y, float from, float to, Vector4? color, int ticks, DebugDepth depth)
    {
        int steps = Math.Max(2, (int)MathF.Ceiling(CircleSteps * (to - from) / MathF.Tau));
        var last = At(from);
        for (int i = 1; i <= steps; i++)
        {
            var next = At(from + (to - from) * i / steps);
            Line(last, next, color, ticks, depth);
            last = next;
        }
        Vector3 At(float angle) => center + x * MathF.Cos(angle) + y * MathF.Sin(angle);
    }

    // Two directions across an axis. Level ground gives a level side.
    private static (Vector3 Side, Vector3 Up) Around(Vector3 axis)
    {
        var side = Vector3.Normalize(Vector3.Cross(MathF.Abs(axis.Y) > .99f ? Vector3.UnitZ : Vector3.UnitY, axis));
        return (side, Vector3.Cross(axis, side));
    }

    private void Add(Vector3 from, Vector3 to, float width, Vector4? color, int ticks, DebugDepth depth)
    {
        Keep(new(new(from, width), new(to, Hidden(depth)), color ?? Vector4.One, default), ticks, letter: false);
    }

    private void Keep(in DebugShape shape, int ticks, bool letter)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticks);
        if (_inFrame) (letter ? _frameLetters : _frameLines).Add(shape);
        else (letter ? _tickLetters : _tickLines).Add((shape, (int)Math.Min((long)_tick + ticks - 1, int.MaxValue)));
    }

    private static float Hidden(DebugDepth depth) => depth switch
    {
        DebugDepth.Faint => .22f,
        DebugDepth.Test => 0,
        DebugDepth.None => 1,
        _ => throw new ArgumentOutOfRangeException(nameof(depth))
    };

    // A body that flew off to NaN is a reason to look, so it must not end the capture.
    private static bool Finite(Vector4 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
}
