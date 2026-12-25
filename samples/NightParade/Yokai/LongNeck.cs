using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>
/// A neck without an end. The head goes where it wants, the neck follows on the way the head took, and what lies behind draws itself straight and sags. It grows out of a collar
/// and goes back into it. The rules read it, so it runs in the tick on plain arithmetic.
/// </summary>
internal sealed class LongNeck
{
    /// <summary>The distance between two points, and the lowest height above the ground.</summary>
    public const float Step = .16f, Low = .55f;
    private readonly List<Vector3> _line = []; private List<Vector3> _before = [];
    /// <summary>From the collar to the last whole step before the head.</summary>
    public IReadOnlyList<Vector3> Line => _line; public IReadOnlyList<Vector3> Before => _before;
    public Vector3 Head { get; private set; } public Vector3 HeadBefore { get; private set; }
    /// <summary>Where the face looks, and where the head was a tick ago.</summary>
    public Vector3 Ahead = new(0, 0, 1), AheadBefore = new(0, 0, 1);
    public float Long => _line.Count * Step;
    /// <summary>Something is swallowed far away from the stomach. How far each gulp has come, in metres from the head.</summary>
    public readonly List<float> Gulps = [];
    private int _tick; private float _speed;

    public void Place(Vector3 collar, Vector3 up, Vector3 ahead) { _line.Clear(); for (int i = 0; i < 3; i++) _line.Add(collar + Scale(up, i * Step)); Head = HeadBefore = _line[^1] + Scale(up, Step * .5f); Ahead = AheadBefore = ahead; _before = [.. _line]; Gulps.Clear(); _speed = 0; }

    /// <summary>One tick in which the head wants to be at a place, at most so fast in metres a second.</summary>
    public void Go(Vector3 goal, float most, Vector3 look)
    {
        Begin(look); var to = goal - Head; float far = Length(to), want = Math.Min(most, far * 2.2f); _speed += Math.Clamp(want - _speed, -.05f, .03f); if (far > .002f) Head += Scale(to, Math.Min(1, _speed / 60 / far));
        while (Length(Head - _line[^1]) > Step * 1.5f) _line.Add(_line[^1] + Scale(Unit(Head - _line[^1]), Step)); Settle();
    }
    /// <summary>One tick on the way home: the head goes back along its own neck. True when it is home.</summary>
    public bool Home(float speed, Vector3 look)
    {
        Begin(look); float left = speed / 60; while (left > 0 && _line.Count > 3) { var to = _line[^1] - Head; float far = Length(to); if (far > left) { Head += Scale(to, left / far); left = 0; } else { Head = _line[^1]; _line.RemoveAt(_line.Count - 1); left -= far; } }
        Settle(); return _line.Count <= 3;
    }
    private void Begin(Vector3 look) { _tick++; _before = [.. _line]; HeadBefore = Head; AheadBefore = Ahead; var way = look - Head; if (Length(way) > .05f) Ahead = Unit(Mix(Ahead, Unit(way), .055f)); }

    private void Settle()
    {
        // The first three points stand in the collar. The others draw together, sag, and keep off the ground.
        for (int i = 3; i < _line.Count; i++)
        {
            var next = i + 1 < _line.Count ? _line[i + 1] : Head; var middle = Scale(_line[i - 1] + next, .5f); var p = Mix(_line[i], middle, .10f); p.Y -= .0034f; float slow = SinCos(_tick * .011 + i * .21).Sin; p += Scale(Unit(Cross(next - _line[i - 1], new(0, 1, 0))), .0010f * slow);
            float floor = Ground.Height(p.X, p.Z) + Low; if (p.Y < floor) p.Y = Mix(p.Y, floor, .25f); _line[i] = p;
        }
        for (int i = Gulps.Count - 1; i >= 0; i--) { Gulps[i] += 1.9f / 60; if (Gulps[i] > Long) Gulps.RemoveAt(i); }
    }
    /// <summary>The point of the neck that is nearest to a place.</summary>
    public (int At, float Far) Nearest(Vector3 to) { int at = 0; float far = 1e9f; for (int i = 0; i < _line.Count; i++) if (Length(_line[i] - to) is var d && d < far) (at, far) = (i, d); return (at, far); }
}
