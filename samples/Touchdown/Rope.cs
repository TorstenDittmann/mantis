namespace MantisProject;

/// <summary>A cable as a chain of points held at fixed distances. Wind, gravity and hanging weights pull it; it can snap.</summary>
public sealed class Rope
{
    public readonly Vector3[] At, Was, Drawn; readonly float[] _weight; readonly bool[] _held; readonly float _link; readonly float _wide;
    public int Cut = -1;
    readonly int _heap; readonly int[] _slots; readonly Works _works; Vector3 _eye;

    public Rope(Works works, Vector3 a, Vector3 b, float slack, int links, float wide)
    {
        (_works, _wide) = (works, wide); At = new Vector3[links + 1]; Was = new Vector3[links + 1]; Drawn = new Vector3[links + 1]; _weight = new float[links + 1]; _held = new bool[links + 1]; _slots = new int[links];
        float length = Vector3.Distance(a, b) * (1 + slack); _link = length / links; float sag = Vector3.Distance(a, b) * Sqrt(slack * .375f);
        for (int i = 0; i <= links; i++) { float k = i / (float)links; At[i] = Vector3.Lerp(a, b, k) - new Vector3(0, 4 * sag * k * (1 - k), 0); Was[i] = Drawn[i] = At[i]; _weight[i] = 1; }
        _held[0] = _held[links] = true; _heap = works.Stock.Heap(Forms.Tube(5, 1, false), Stuff.Dark);
        for (int i = 0; i < links; i++) _slots[i] = works.Stock.Put(_heap, Link(At[i], At[i + 1]), Vector4.One, default);
    }

    public void Weigh(int i, float times) => _weight[i] = times;
    public void Let(int i) => _held[i] = false;
    public void Hold(int i, Vector3 at) { At[i] = at; _held[i] = true; }

    Matrix4x4 Link(Vector3 a, Vector3 b)
    {
        var m = (a + b) * .5f; var y = b - a; float l = Max(y.Length(), .001f); y /= l; var x = Vector3.Normalize(Vector3.Cross(y, Abs(y.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var z = Vector3.Cross(x, y);
        l *= 1.02f; float wide = Max(_wide, Vector3.Distance(m, _eye) * .0013f); x *= wide; z *= wide; y *= l;
        return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, m.X, m.Y, m.Z, 1);
    }

    public void Step(Storm storm, float t)
    {
        const float dt = 1f / 60;
        for (int i = 0; i < At.Length; i++)
        {
            var old = At[i];
            if (!_held[i])
            {
                var v = (At[i] - Was[i]) / dt; var u = storm.Wind(At[i], t) - v;
                // Heavy points answer the wind less than the thin cable does.
                var a = u * (u.Length() * .012f / _weight[i] * (_weight[i] > 1 ? 14 : 1)); float most = u.Length() * 20; if (a.Length() > most) a *= most / a.Length();
                At[i] += v * dt * .996f + (a - new Vector3(0, 9.81f, 0)) * dt * dt;
                float ground = _works.Pieces.Ground(At[i].X, At[i].Z) + _wide; if (At[i].Y < ground) { At[i].Y = ground; At[i] = Vector3.Lerp(At[i], old with { Y = At[i].Y }, .5f); }
            }
            Was[i] = old;
        }
        for (int k = 0; k < 14; k++)
        for (int i = 0; i < At.Length - 1; i++)
        {
            if (i == Cut) continue;
            var d = At[i + 1] - At[i]; float l = d.Length(); if (l <= _link || l < 1e-5f) continue;
            float wa = _held[i] ? 0 : 1 / _weight[i], wb = _held[i + 1] ? 0 : 1 / _weight[i + 1]; if (wa + wb == 0) continue;
            d *= (l - _link) / l / (wa + wb); At[i] += d * wa; At[i + 1] -= d * wb;
        }
    }

    /// <summary>Move the drawn links. Far cables keep the width of a pixel, so that they stay whole lines.</summary>
    public void Pose(float blend, Vector3 eye)
    {
        _eye = eye;
        for (int i = 0; i < At.Length; i++) Drawn[i] = Vector3.Lerp(Was[i], At[i], blend);
        for (int i = 0; i < _slots.Length; i++) _works.Stock.Set(_heap, _slots[i], i == Cut ? Matrix4x4.CreateScale(0) * Matrix4x4.CreateTranslation(0, -60, 0) : Link(Drawn[i], Drawn[i + 1]));
    }
}
