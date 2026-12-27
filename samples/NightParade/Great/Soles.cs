using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>Two feet that stay where they stand. When the body has gone on far enough, the one that is further behind is lifted and comes down as far ahead. For the eye alone.</summary>
/// <param name="size">How much larger it is than the pose was measured.</param>
internal sealed class Soles(float size)
{
    private readonly Vector3[] _sole = new Vector3[2], _from = new Vector3[2]; private readonly int[] _air = new int[2]; private Vector3 _stood;
    /// <summary>Which way the arms swing against the feet, from -1 to 1. And which foot has just come down: 0 left, 1 right, -1 none.</summary>
    public float Arms { get; private set; } public int Down { get; private set; } = -1;
    public Vector3 At(int foot) => _sole[foot];

    public void Step(ref SatoriPose p, Vector3 feet, Vector3 ahead, bool cut)
    {
        Down = -1; float slow = MathF.Sqrt(size); Vector3 goes = cut ? default : Flat(feet - _stood), side = Right(ahead); _stood = feet; int most = (int)(Math.Clamp(17 - 70 * Length(goes) / slow, 9, 17) * slow); if (Length(goes) > .5f) (cut, goes) = (true, default);
        Vector3 Rest(Vector3 foot) => feet + Scale(side, foot.X * size) + Scale(ahead, -foot.Z * size);
        for (int i = 0; i < 2; i++)
        {
            var rest = Rest(i == 0 ? p.FootL : p.FootR); if (cut) { _sole[i] = rest; _air[i] = 0; } float behind = Far(_sole[i], rest);
            if (_air[i] == 0 && _air[1 - i] == 0 && behind > Length(goes) * most * .45f + .05f * size && behind >= Far(_sole[1 - i], Rest(i == 0 ? p.FootR : p.FootL)) - .001f) { _air[i] = 1; _from[i] = _sole[i]; }
            float lift = 0; if (_air[i] > 0)
            {
                float k = MathF.Min(1, _air[i] / (float)most); _sole[i] = Mix(_from[i], rest + Scale(goes, most * (1 - k) + most * .5f), k * k * (3 - 2 * k)); lift = MathF.Sin(MathF.PI * k) * MathF.Min(.13f * size, .03f * size + .35f * Far(_from[i], rest)); Arms = Mix(Arms, (i == 0 ? -1 : 1) * MathF.Cos(MathF.PI * k), .3f);
                if (k >= 1) { _air[i] = 0; Down = i; } else _air[i]++;
            }
            else Arms *= .97f;
            var way = Flat(_sole[i] - feet); var foot = new Vector3(Dot(way, side), Ground.Floor(_sole[i] with { Y = feet.Y }) - feet.Y + lift, -Dot(way, ahead)) / size; if (i == 0) p.FootL = foot; else p.FootR = foot;
        }
    }
}
