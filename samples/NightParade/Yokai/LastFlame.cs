using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Blade;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>
/// How the sending lantern ends. Its flame does not go out, it leaves: it runs along the steel that has cut it, leaps from the point, and lands in the old lantern that it came out of. For a second that
/// one and every lamp nearby burn up, since the light it has lived on goes back. What it had for a face comes off the hoops, sails down and stays on the ground. An ember is left, and that one can ask.
/// The rules know only when it began. All else is drawn from that tick.
/// </summary>
internal sealed class LastFlame
{
    /// <summary>In ticks since the last cut: the flame leaps from the point, has seen what is left of it, is in the old lantern, and all is dark again. After that it waits for its ending.</summary>
    public const int Leaps = 13, Sees = 48, Lands = 82, Over = 152;
    private static readonly ConditionalWeakTable<ProjectGame, LastFlame> All = [];
    public static void Forget(ProjectGame w) => All.Remove(w);

    private long _tick; private bool _blade; private Vector3 _from, _way, _to; private float _turn, _size; private Vector3? _point; private Vector3 _pace, _was;

    /// <param name="blade">Whether it was steel that ended it. Thrown to the ground it leaps from there.</param>
    public static void Begin(ProjectGame w, Spirit s, bool blade)
    {
        var way = Exact.Unit(Exact.Flat(s.Feet - w.Hunter.Feet)); All.Remove(w);
        All.Add(w, new() { _tick = w.Tick, _blade = blade, _from = s.Heart, _way = way, _to = s.Husk.Lies ? s.Husk.Joints.Fire : s.Heart + Exact.Scale(way, 8) + new Vector3(0, 3.5f, 0), _turn = MathF.Atan2(-way.X, -way.Z), _size = s.Size });
    }

    private static float Soft(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private float Age(Canvas canvas, ProjectGame w) => w.Tick - _tick + canvas.Turns;
    /// <summary>How high the lamps burn that have got their light back, from 0 to 1.</summary>
    private static float Back(float age) => Soft(Lands - 3, Lands + 4, age) * (1 - Soft(Lands + 26, Over - 8, age)) * (1 + .12f * Sin(age * .9f) * Sin(age * .31f));
    public static float Back(Canvas canvas, ProjectGame w) => All.TryGetValue(w, out var f) ? Back(f.Age(canvas, w)) : 0;

    // ---------------------------------------------------------------- the picture

    /// <summary>Called when every other lamp has its light.</summary>
    public static void Draw(Canvas canvas, ProjectGame w) { if (All.TryGetValue(w, out var f)) f.Show(canvas, w); }

    private void Show(Canvas canvas, ProjectGame w)
    {
        float age = Age(canvas, w); if (age < 0 || !canvas.Sees(_from, 60, 40) && Vector3.Distance(canvas.Eye, _from) > 60) return;
        // Whatever burns within a stone's throw burns up.
        float back_ = Back(age); if (back_ > .01f) for (int i = 0; i < canvas.Lights.Count; i++) if (canvas.Lights[i] is var l && l.Layers != Limbs.Layer && l.Intensity.X > l.Intensity.Z * 2 && Vector3.Distance(l.Position, _to) < 34) canvas.Lights[i] = l with { Intensity = l.Intensity * (1 + 1.5f * back_) };
        // The old lantern throws its light over the road, so that one sees it also with one's back to it.
        if (back_ > .01f) canvas.Lights.Add(LocalLight.Point(_to + new Vector3(0, .55f, 0), new Vector3(1, .47f, .16f) * (.95f * back_), 17) with { Scatter = .5f, Falloff = 1.1f });
        if (age < Lands + 4) Flight(canvas, w, age); Face(canvas, age);
    }

    /// <summary>A place on the steel as it is drawn, from 0 at the hand to 1 at the point.</summary>
    private static Vector3 Steel(Canvas canvas, Hunter h, float t)
    {
        var c = Carry.Between(h.SwordBefore, h.Sword, canvas.Blend); var front = canvas.Front; var right = Vector3.Normalize(Vector3.Cross(front, Vector3.UnitY)); var up = Vector3.Cross(right, front); var p = c.Hilt + c.Point * (Hunter.Edge * t);
        return canvas.Eye + right * p.X + up * p.Y + front * p.Z;
    }

    private void Flight(Canvas canvas, ProjectGame w, float age)
    {
        List<Instance> steel = [], air = []; float flicker = 1 + .12f * Sin(age * 1.7f) + .08f * Sin(age * .73f); Vector3 at;
        void Tongue(List<Instance> to, Vector3 p, Vector3 rise, float tall, float wide, float strong, int own, float least = 0) { var eye = Vector3.Normalize(canvas.Eye - p); rise = Vector3.Normalize(rise - eye * Vector3.Dot(rise, eye)); var side = Vector3.Cross(rise, eye) * (tall * wide); rise *= Math.Max(tall, least); to.Add(new(new(side.X, side.Y, side.Z, 0, rise.X, rise.Y, rise.Z, 0, eye.X, eye.Y, eye.Z, 0, p.X, p.Y, p.Z, 1), new(strong, own * .37f, 0, 0))); }
        if (_blade && age < Leaps)
        {
            // It licks along the edge, highest where it is, and thin where it has been.
            float head = .58f + .42f * Soft(0, Leaps, age); at = Steel(canvas, w.Hunter, head); var along = Vector3.Normalize(Steel(canvas, w.Hunter, 1) - Steel(canvas, w.Hunter, 0)); _pace = at - _was; _was = at; _point = Steel(canvas, w.Hunter, 1);
            for (int i = 0; i < 13; i++) { float t = i / 12f, on = head - t * (.12f + .30f * Soft(0, Leaps, age)); Tongue(steel, Steel(canvas, w.Hunter, on), Vector3.UnitY - along * .9f, (.21f - .15f * t) * flicker * (.8f + .35f * Sin(i * 2.4f + age * .8f)), .62f, 2.6f - 1.4f * t, i); }
        }
        else
        {
            // From the point it leaps to where it has lived, and hangs there for a moment over the paper. Then it knows where else there is a lantern, and goes round you, never through your eyes.
            var from = _blade ? _point ?? _from : _from; float begins = _blade ? Leaps : 0; var over = _from + _way * .06f + new Vector3(0, .34f, 0); var far = _to - over; var side = Vector3.Cross(_way, Vector3.UnitY); if (Vector3.Dot(far, side) < 0) side = -side;
            var toss = from + new Vector3(0, .55f, 0); if (_pace.Length() is > .01f and var quick) toss += _pace / quick * .35f; var bend = over + _way * .9f + side * 2.4f + new Vector3(0, .7f, 0); var before = _to + new Vector3(0, 1.0f, 0) + side * .4f;
            static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) { float o = 1 - t; return a * (o * o * o) + b * (3 * o * o * t) + c * (3 * o * t * t) + d * (t * t * t); }
            Vector3 On(float t) => t < 1 ? Curve(from, toss, over + new Vector3(0, .30f, 0), over, Math.Max(0, t)) : Curve(over, bend, before, _to, Math.Min(1, t - 1));
            float Goes(float a) { float t = Math.Clamp((a - begins) / (Sees - 10 - begins), 0, 1), u = Math.Clamp((a - Sees) / (Lands - Sees), 0, 1); return 1 - (1 - t) * (1 - t) + u * u * (1.5f - .5f * u); }
            at = On(Goes(age)); float ends = 1 - Soft(Lands - 2, Lands + 4, age); for (int i = 0; i < 26; i++) { float t = i / 25f, u = Goes(age - i * .5f); var p = On(u); var next = On(Goes(age - (i + 1) * .5f)); var back = next - p; if (i > 0 && age - i * .5f < begins) break; Tongue(air, p, Vector3.UnitY * .3f + back * 70, (.24f - .19f * t) * (1 - .5f * Soft(0, .02f, back.Length()) * t) * flicker * ends * (i == 0 || back.Length() > .003f ? 1 : 0), .60f, i == 0 ? 2.4f : .9f - .7f * t, i, back.Length() * 4.5f); }
            // Sparks fall out of it and go out before they are down.
            for (int i = 0; i < 16; i++) { float R(int k) => Noise.Dice(i, k, 83); float born = begins + (Lands - begins) * R(1), t = (age - born) / 60, life = .25f + .45f * R(2); if (t < 0 || t > life) continue; var p = On(Goes(born)) + new Vector3(R(3) - .5f, .5f * R(4), R(5) - .5f) * (1.3f * t) - new Vector3(0, 1.6f * t * t, 0); Tongue(air, p, Vector3.UnitY, .030f * (1 - t / life) + .004f, .7f, 2, i); }
        }
        if (steel.Count > 0) canvas.Scene.Batches.Add(new(LanternLook.Flame, [.. steel]) { Passes = RenderPass.Transparent, FirstPerson = true }); if (air.Count > 0) canvas.Scene.Batches.Add(new(LanternLook.Flame, [.. air]) { Passes = RenderPass.Transparent });
        canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, .10f, 0), new Vector3(1, .46f, .15f) * (.17f * flicker * (1 - Soft(Lands - 2, Lands + 4, age))), 9) with { Scatter = .5f, Falloff = 1.2f });
    }

    /// <summary>The paper with its eyes, drawn off the hoops and laid open: a little rolled at both ends, for it was round for forty years.</summary>
    /// <summary>Made when the spirit comes, not when it falls.</summary>
    public static Mesh Sheet => field ??= Make();
    private static Mesh Make()
    {
        // From behind one ear to behind the other, and from the tear to the lid. Where it came off it is torn.
        const float Wide = 2.35f, Low = .205f, High = .515f; var flesh = new Flesh();
        float Torn(float a, float y) { float edge = .16f * (Noise.At(new Vector3(a * 1.7f, y * 9, 5)) - .5f) + .05f * (Noise.Dice((int)Floor(a * 9 + 90), (int)(y * 40), 15) - .5f); return Math.Min(Math.Min(Wide - Math.Abs(a) * (1 + .22f * (y - .3f)) - .25f + edge * 1.6f, (y - Low) * 5 - .06f + edge * .8f), (High - y) * 5 - .06f - edge * .7f); }
        for (int side = 0; side < 2; side++) flesh.Sheet(66, 20, (u, v) =>
            {
                float a = (u - .5f) * 2 * Wide, y = Low + (High - Low) * v, k = Math.Abs(a) / Wide; float curl = .085f * k * k * k + .012f * Sin(a * 2.3f + y * 11) * (.4f + k) + .004f * Sin(y * 121) + .030f * Soft(.44f, .515f, y) * (.5f + .5f * Sin(a * 1.6f + 1)); return new(a * .165f * (1 - .16f * k * k), curl + .008f, -(y - .36f));
            }, (_, _) => new(0, 1), (u, v, _) => new((u - .5f) * 2 * Wide / Tau, Low + (High - Low) * v, .5f, LanternBody.Paper), (u, v) => { float a = (u - .5f) * 2 * Wide, y = Low + (High - Low) * v; return new(1 - .6f * Soft(.10f, 0, Torn(a, y)), Math.Clamp(LanternBody.Hole(a, y) / .04f, 0, 1)); }, side == 1,
            p => { float y = .36f - p.Z, x = p.X, a = x / .165f; for (int n = 0; n < 4; n++) { float k = Math.Abs(a) / Wide; a = x / .165f / (1 - .16f * k * k); } return LanternBody.Hole(a, y) < 0 || Torn(a, y) < 0; });
        return flesh.Net(LanternLook.Wood);
    }

    private void Face(Canvas canvas, float age)
    {
        if (!canvas.Sees(_from, 2, 45)) return;
        // It opens as it comes off, drifts to and fro like a leaf, and lies down beside the lantern with the eyes up.
        float t = age / 60, down = Soft(.10f, 1, t / 1.9f), sway = Sin(t * 4.2f) * (1 - down) * Soft(0, .3f, t); var side = Vector3.Cross(_way, Vector3.UnitY); var lies = Ground.On(_from + _way * .34f - side * .46f, .012f); var start = _from + new Vector3(0, .10f, 0);
        var at = Vector3.Lerp(start, lies, Soft(0, .9f, down)) + side * (.16f * sway); at.Y = float.Lerp(start.Y + .16f * Soft(0, .25f, t), lies.Y, down * down * .4f + down * .6f);
        float e = .12f; var ground = Vector3.Normalize(new Vector3(Ground.Height(lies.X - e, lies.Z) - Ground.Height(lies.X + e, lies.Z), 2 * e, Ground.Height(lies.X, lies.Z - e) - Ground.Height(lies.X, lies.Z + e)));
        var lay = Quaternion.CreateFromAxisAngle(Vector3.UnitY, _turn - .35f); var up = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, ground) is { } axis && axis.Length() > 1e-4f ? axis : Vector3.UnitX); lay = Quaternion.CreateFromAxisAngle(up, Acos(Math.Clamp(ground.Y, -1, 1))) * lay;
        // In the lantern it stood upright and looked at you.
        var stood = Quaternion.CreateFromAxisAngle(Vector3.UnitY, _turn) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.15f); var turn = Quaternion.Slerp(stood, lay, down) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .40f * sway) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, .25f * Sin(t * 3.1f + 1) * (1 - down));
        float size = float.Lerp(_size * .7f, 1.12f, Soft(0, .35f, t)), ember = Math.Max(.9f * (1 - Soft(0, 1.6f, t)), .10f * (1 - Soft(6, 20, t)));
        canvas.Scene.Batches.Add(new(Sheet, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at), new(ember, 9, 0, 1))]));
    }
}
