using System.Numerics;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>A way that somebody walks by the clock of the game alone: from point to point, with the corners taken a little round.</summary>
internal sealed class Footway
{
    private readonly Vector3[] _points; private readonly float[] _along;
    public float Long => _along[^1];
    public Footway(params Vector3[] points) { _points = points; _along = new float[points.Length]; for (int i = 1; i < points.Length; i++) _along[i] = _along[i - 1] + Flat(points[i] - points[i - 1]); }
    /// <summary>On what one walks, where it is not the bare land.</summary>
    public Func<Vector3, Vector3> Lies { get; init; } = v => Ground.On(v);
    private static float Flat(Vector3 v) => Sqrt(v.X * v.X + v.Z * v.Z);
    private Vector3 Point(float s) { s = Math.Clamp(s, 0, Long); int k = 1; while (k < _points.Length - 1 && s > _along[k]) k++; return Vector3.Lerp(_points[k - 1], _points[k], (s - _along[k - 1]) / Max(.001f, _along[k] - _along[k - 1])); }
    /// <summary>Where somebody is after so many metres, and where they look to. The height is that of the land.</summary>
    public (Vector3 At, Vector3 Ahead) On(float s) { float r = Min(.35f, Min(Max(s, 0), Max(0, Long - s))); var at = (Point(s - r) + Point(s) + Point(s + r)) / 3; var d = (Point(s + .3f) - Point(s - .3f)) with { Y = 0 }; return (Lies(at), d.Length() > .01f ? Vector3.Normalize(d) : Vector3.UnitZ); }
}
