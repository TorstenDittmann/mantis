using System.Numerics;
using static System.MathF;

namespace MantisProject.Hounds;

/// <summary>
/// Keeps the feet of an animal where they stand. The gait says where a foot would like to be beside the body. While it bears weight it stays at its place on the ground instead, also
/// when the body turns, starts or stops. In the air it finds back into the gait, and a foot that is left behind too far makes a small step of its own.
/// </summary>
internal sealed class Footing(float size, float most)
{
    private struct Foot { public Vector3 World, Off, From; public bool Down; public int Step; }
    private readonly Foot[] _feet = new Foot[4]; private const int Long = 11;
    public void Clear() => Array.Clear(_feet);

    /// <param name="foot">Left fore, right fore, left hind, right hind.</param>
    /// <param name="want">Where the gait has it, beside the body.</param>
    /// <param name="down">Whether it bears weight.</param>
    /// <param name="hold">False for somebody who lies or flies: then only the pose counts.</param>
    public Vector3 Hold(int foot, Vector3 want, bool down, bool hold, float go, Vector3 at, float yaw)
    {
        ref var f = ref _feet[foot]; var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -yaw); var there = Vector3.Transform(want * size, turn) + at; there.Y = 0; float lift = 0;
        if (!hold || !down) { f.Off *= hold ? .80f : .72f; f.Down = false; f.Step = 0; }
        else if (f.Step > 0)
        {
            f.Step++; float t = f.Step / (float)Long; f.Off = f.From * (1 - t * t * (3 - 2 * t)); lift = Sin(PI * t) * Min(.035f, .012f + f.From.Length() * .25f); if (f.Step >= Long) { f.Step = 0; f.Off = default; f.World = there; }
        }
        else
        {
            if (!f.Down) { f.Down = true; f.World = there + f.Off; }
            f.Off = f.World - there; float far = f.Off.Length();
            // Two steps never at the same side or the same end, unless it would fall.
            if (far > most * (1 + go) && (_feet[foot ^ 1].Step == 0 && _feet[(foot + 2) % 4].Step == 0 || far > most * 2.5f)) { f.Step = 1; f.From = f.Off; }
        }
        return want + Vector3.Transform(f.Off, Quaternion.Conjugate(turn)) / size + new Vector3(0, lift, 0);
    }
}
