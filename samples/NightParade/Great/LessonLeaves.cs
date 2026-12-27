using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;

namespace MantisProject.Great;

/// <summary>
/// The leaves of the yard while he is there. They tell all that one has to know: where the wind goes, how strong it is, and where he will come down, because there they go out of the way. Only a picture, nothing in the
/// game asks them.
/// </summary>
internal sealed class LessonLeaves
{
    private const int Many = 420; private const float Wide = 13;
    private readonly Vector3[] _at = new Vector3[Many], _was = new Vector3[Many], _go = new Vector3[Many]; private readonly float[] _turn = new float[Many], _turned = new float[Many]; private bool _lie; private int _age;
    private static readonly House Leaf = new("lesson-leaf", (m, _, _) => Ruin.Leaf(m, default, 0, .085f, 5), 1);
    private static float D(int i, int k) => Maker.Dice(i + k * 977, 2917);
    private static float Floor => LongWind.Home.On(0, 0, 0).Y;

    public void Tick(ProjectGame w, Abbot? it)
    {
        var middle = LongWind.Home.On(0, 0, 3); float floor = Floor + .025f; _age++; if (!_lie) { _lie = true; for (int i = 0; i < Many; i++) { float a = D(i, 1) * MathF.Tau, r = Wide * MathF.Sqrt(D(i, 2)); _at[i] = _was[i] = middle with { Y = floor } + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r); _turn[i] = _turned[i] = i; } }
        _at.CopyTo(_was, 0); _turn.CopyTo(_turned, 0); var wind = LongWind.Blows(w); float strong = it == null ? .9f : .7f + .35f * it.Pride; var line = it?.Line; bool down = it is { Mood: Sermon.Crashes, Ticks: < 14 }, claps = it is { Mood: Sermon.Buffets, Ticks: > 28 and < 44 } or { Mood: Sermon.Storm } or { Mood: Sermon.Crouches, Ticks: > 12 };
        if (it == null) { int t = Lesson.Of(w).T; strong = t < 110 ? 0 : MathF.Min(1.6f, (t - 110) / 90f); }
        for (int i = 0; i < Many; i++)
        {
            float own = .5f + D(i, 3), gust = MathF.Max(0, MathF.Sin(_age * .021f * own + i * 1.9f - Vector3.Dot(_at[i], wind) * .35f)); var go = _go[i]; bool lies = _at[i].Y <= floor + .002f; float hold = lies ? .10f : .035f; var want = wind * (strong * gust * gust * 2.6f * own); go += (want - (go with { Y = 0 })) * hold; go.Y -= .055f;
            if (lies && gust * strong > .55f && D(i, 4 + _age / 9 % 40) > .82f) go.Y = .9f * strong * D(i, 5);
            // Along the line of his dive they go aside, as grass does before a boat.
            if (line is { } l) { var along = (l.To - l.From) with { Y = 0 }; float far = along.Length(); along /= MathF.Max(.1f, far); var o = (_at[i] - l.From) with { Y = 0 }; float on = Vector3.Dot(o, along); var off = o - along * on; float near = off.Length(); if (on > 0 && on < far + 2.5f && near < 1.5f && near > .01f) { go += off / near * ((1.5f - near) * .34f); if (lies) go.Y = .5f; } }
            if ((down || claps) && it != null) { var o = (_at[i] - it.Feet) with { Y = 0 }; float r = o.Length(); if (r is > .05f and < 4.5f) { go += o / r * ((4.5f - r) * (down ? .13f : .05f)); if (lies) go.Y = (down ? 2.6f : 1.2f) * (1 - r / 5) * own; } }
            float drag = lies ? .90f : .965f; go = new(go.X * drag, MathF.Max(go.Y, -.9f - .5f * own), go.Z * drag); _go[i] = go; var next = _at[i] + go / 60; if (next.Y < floor) next.Y = floor; _turn[i] += (lies ? .02f : .16f) * go.Length();
            // Whatever leaves the yard comes in again on the other side.
            var e = (next - middle) with { Y = 0 }; if (e.Length() > Wide) { next = (middle - e / e.Length() * (Wide - .3f)) with { Y = next.Y }; _was[i] = next; } _at[i] = next;
        }
    }
    public void Draw(Canvas canvas)
    {
        if (!_lie) return; var all = new Instance[Many]; float middle = Wide; var home = LongWind.Home.On(0, 0, 3);
        for (int i = 0; i < Many; i++)
        {
            var at = Vector3.Lerp(_was[i], _at[i], canvas.Blend); float turn = float.Lerp(_turned[i], _turn[i], canvas.Blend), up = MathF.Min(1, (at.Y - Floor) * 9), e = new Vector2(at.X - home.X, at.Z - home.Z).Length(), size = Math.Clamp((middle - e) / .8f, .02f, 1) * (.75f + .6f * D(i, 6)); float shade = .75f + .5f * D(i, 7);
            all[i] = new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(turn * 3 * up) * Matrix4x4.CreateRotationZ(turn * 1.7f * up) * Matrix4x4.CreateRotationY(i * 2.4f + turn * .4f) * Matrix4x4.CreateTranslation(at), new(shade, shade, shade, 1));
        }
        Leaf.Many(canvas, all, "yard");
    }
    /// <summary>What he blows across the ridge: leaves in long flat lines, first a few, and then so many that one lies down by oneself.</summary>
    public static void Gale(Canvas canvas, Vector3 across, Abbot it)
    {
        const int many = 300; var all = new Instance[many]; float t = it.Ticks - 1 + canvas.Blend, much = Math.Clamp((t - 6) / 40, 0, 1) * Math.Clamp((130 - t) / 20, 0, 1); var ridge = LongWind.Ridge; var middle = (ridge.From + ridge.To) / 2; var along = Vector3.Normalize(ridge.To - ridge.From);
        for (int i = 0; i < many; i++)
        {
            float pace = .012f + .010f * D(i, 41), k = (D(i, 42) + t * pace) % 1, x = -9 + 18 * k; bool goes = D(i, 43) < much; var at = middle + along * ((D(i, 44) - .5f) * 15) + across * x + Vector3.UnitY * (-.35f * MathF.Max(0, MathF.Abs(x) - 1.2f) + .15f + 2.1f * D(i, 45) * D(i, 45) + .18f * MathF.Sin(k * 11 + i)); float s = k * 40 + i, size = goes ? (1 + .6f * D(i, 46)) * MathF.Min(1, 8 * MathF.Min(k, 1 - k)) : .001f;
            all[i] = new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(s) * Matrix4x4.CreateRotationZ(s * .7f) * Matrix4x4.CreateTranslation(at), Vector4.One);
        }
        Leaf.Many(canvas, all, "gale");
    }
    /// <summary>One beat of his wings throws all the leaves past your face, and behind them the nine have gone.</summary>
    public static void Veil(Canvas canvas, ProjectGame w, float t)
    {
        const int many = 260; var all = new Instance[many]; var flat = w.Hunter.Sight; flat.Y = 0; var ahead = Vector3.Normalize(flat); var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)); var eye = canvas.Eye;
        for (int i = 0; i < many; i++)
        {
            float own = 26 * D(i, 21), k = (t - own) / (34 + 22 * D(i, 22)); if (k < 0 || k > 1) { all[i] = new(Matrix4x4.CreateScale(.001f) * Matrix4x4.CreateTranslation(eye - ahead * 4), Vector4.One); continue; }
            var at = eye + ahead * float.Lerp(5.5f, -1.5f, k) + right * ((D(i, 23) - .5f) * 6.5f + .5f * MathF.Sin(k * 7 + i)) + Vector3.UnitY * (float.Lerp(-1.4f, (D(i, 24) - .35f) * 2.4f, MathF.Sqrt(k))); float s = k * (9 + 9 * D(i, 25)) + i;
            all[i] = new(Matrix4x4.CreateScale(1.0f + .7f * D(i, 26)) * Matrix4x4.CreateRotationX(s) * Matrix4x4.CreateRotationZ(s * .6f) * Matrix4x4.CreateTranslation(at), Vector4.One);
        }
        Leaf.Many(canvas, all, "veil");
    }
}
