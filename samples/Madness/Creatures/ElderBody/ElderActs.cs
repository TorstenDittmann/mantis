using System.Numerics;
using static System.MathF;
using static MantisProject.Elderly;

namespace MantisProject;

/// <summary>
/// The acts of an Old One, drawn over a body that already stands, walks and looks around. Outside a fight: "frozen", "lying", "cut", "thaw", "stand",
/// "listen", "pipe", "examine", "prowl", "shadow", "tear", "grab", "carve", "recoil", "retreat", "warm", "mourn", "fly", "dead" and "headless". In a
/// fight: "lash", "grasp", "slam", "throw", "rush", "spread", "climb" and "drop".
/// </summary>
internal static class ElderActs
{
    /// <summary>Seconds that it takes to go over into an act.</summary>
    public static float Fade(string? act, string phase, bool dead) => dead ? .22f : phase switch { "strike" => .05f, "windup" => .16f, "recover" => .20f, _ => act switch { "recoil" => .10f, "thaw" => .3f, "listen" or "stand" => .8f, "fly" or "tear" or "grab" => .35f, "frozen" or "cut" or "lying" or "headless" => .01f, _ => .5f } };

    private static float Soft(float t) => Grain.Smooth(0, 1, t);
    private static float Soft(float a, float b, float t) => Grain.Smooth(a, b, t);
    private static readonly Vector3 Up = Vector3.UnitY;
    /// <summary>The sides sorted by how well they reach a point.</summary>
    private static int Near(Vector3 at, int rank) { float way = Atan2(at.X, -at.Z) * Sides / Tau; int first = (int)Round(way); if (rank == 0) return M(first); int other = way > first ? 1 : -1; return M(first + (rank % 2 == 1 ? other : -other) * ((rank + 1) / 2)); static int M(int i) => (i % Sides + Sides) % Sides; }
    private static Vector3 Flat(Vector3 v) { v.Y = 0; return v.LengthSquared() < 1e-6f ? new(0, 0, -1) : Vector3.Normalize(v); }

    /// <param name="target">In the space of the creature, as everything here.</param>
    public static void Play(ElderPose p, string? act, string phase, float share, float t, float time, Vector3? target, Vector3 speed, Vector3 fall)
    {
        var to = target ?? new Vector3(0, 1.2f, -1.2f); var way = Flat(to);
        // A hand that reaches for something ends a hand's length before it.
        void Reach(int side, Vector3 at, float splay, float curl, float much = 1, float bow = .12f, float stretch = 1)
        {
            var from = p.Shoulder(side); var line = at - from; float far = line.Length(), hand = .34f * stretch; var wrist = far < hand + .05f ? from + line * .4f : at - line / far * hand; p.Arms[side] = Limb.Lerp(p.Arms[side], new(wrist, Up * bow, splay, curl, stretch, .35f), much);
        }
        void Lie(Vector3 on, float high, float roll)
        {
            // Along the ground, resting on the belly of the barrel and on limp limbs.
            on = Flat(on); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(on * (PI / 2 - .04f)) * Quaternion.CreateFromAxisAngle(Up, roll)); p.Shift = new Vector3(0, high + .47f - Low, 0) - on * .85f; p.Bend = new Vector2(on.Z, -on.X) * .06f; p.Depth = 0; p.Nod = new Vector2(on.Z, -on.X) * .25f; p.Stand();
            for (int s = 0; s < Sides; s++)
            {
                var side = Vector3.Transform(Out(Way(s)), p.Lean); var from = p.Shoulder(s); var hand = from + side * .15f + on * .12f * Sin(s * 2.1f + 1); hand.Y = Math.Max(high + .06f, from.Y - .34f); var root = p.On(new(0, Low, 0)).At; var foot = root - on * (.62f + .12f * Sin(s * 1.7f)) + side * .34f; foot.Y = high + .02f + Math.Max(0, side.Y) * .22f; p.Arms[s] = new(hand, side * .05f, .42f, .10f, 1, .05f); p.Feet[s] = new(foot, Vector3.Normalize(Up - on * .3f), .02f); p.Lids[s] = .12f; p.Stalk[s] = .6f; p.Gaze[s] = Vector3.Normalize(side * .4f + on * .3f - Up * .8f);
            }
            p.Points = -1.0f; p.Pipes = -.2f; p.Bells = .1f;
        }
        switch (act)
        {
            case "frozen": p.Asleep(); break;
            case "lying": { p.Asleep(); var on = -Vector3.UnitZ; p.Lean = ElderMotion.Tilt(on * (PI / 2)) * Quaternion.CreateFromAxisAngle(Up, .63f); p.Shift = new Vector3(0, .46f - Low, 0) - on * .85f; p.Stand(); var bind = new ElderPose().Asleep(); for (int s = 0; s < Sides; s++) { var turn = p.Lean; Vector3 T(Vector3 v) => Vector3.Transform(v - new Vector3(0, Low - .18f, 0), turn) + new Vector3(0, Low, 0) + p.Shift; p.Arms[s] = bind.Arms[s] with { Wrist = T(bind.Arms[s].Wrist), Bow = Vector3.Transform(bind.Arms[s].Bow, turn) }; p.Feet[s] = new(T(bind.Feet[s].At), Vector3.Transform(bind.Feet[s].Up, turn), 0); p.Gaze[s] = Vector3.Transform(bind.Gaze[s], turn); } break; }
            case "cut": Lie(-Vector3.UnitZ, 1.0f, .63f); break;
            case "dead": Lie(fall.LengthSquared() > .01f ? fall : -Vector3.UnitZ, 0, 0); break;
            case "headless": Lie(-Vector3.UnitZ, 0, .4f); p.Head = 0; break;
            case "thaw":
            {
                // First one finger, then a breath, an eye, and then all of it at once, dizzy.
                float open = Soft(4.5f, 7.5f, t), breath = Soft(1.8f, 3.5f, t); var calm = new ElderPose(); calm.Copy(p); p.Asleep(); p.Time = time; p.Depth = 2.6f * breath; p.Breath = time * .35f % 1; for (int s = 0; s < Sides; s++) { float mine = Soft(.6f + s * .7f, 1.4f + s * .7f, t); p.Arms[s] = p.Arms[s] with { Stir = 1.6f * mine, Curl = .3f - .9f * mine * Max(0, Sin(time * 5 + s * 2)) * (1 - open), Wrist = p.Arms[s].Wrist + Out(Way(s)) * .10f * mine }; p.Lids[s] = Soft(2.8f + s * .35f, 3.4f + s * .35f, t); }
                float sway = open * (1 - Soft(9, 14, t)); calm.Lean = Quaternion.Normalize(ElderMotion.Tilt(new Vector3(Sin(time * 1.9f), 0, Cos(time * 1.4f)) * .22f * sway) * calm.Lean); calm.Stand(); var asleep = new ElderPose(); asleep.Copy(p); p.Mix(asleep, calm, open); break;
            }
            case "listen": p.Points += .95f; p.Bend *= .3f; for (int s = 0; s < Sides; s++) { Reach(s, p.Shoulder(s) + Out(Way(s)) * .75f + Up * .10f, .95f, -.10f, .9f, .05f); p.Arms[s] = p.Arms[s] with { Stir = .15f }; p.Stalk[s] = 1.15f; } break;
            case "pipe": { float blow = .5f + .5f * Sin(t * 5.2f); p.Points -= .2f; p.Pipes = .95f + .08f * blow; p.Bells = .7f + .6f * blow; p.Long = 1.05f; p.Depth = 3; for (int s = 0; s < Sides; s++) Reach(s, p.Shoulder(s) + Out(Way(s)) * .62f - Up * .30f, .8f, -.3f, .8f); break; }
            case "examine":
            {
                // Two arms hold it, a third one feels along it, and three eyes bend down to look.
                float lean = .16f; p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * lean) * p.Lean); p.Stand(); int a = Near(to, 0), b = Near(to, 1), c = Near(to, 2); var side = Vector3.Cross(way, Up); Reach(a, to - side * .05f, .30f, .85f); Reach(b, to + side * .05f, .30f, .85f); Reach(c, to + new Vector3(.10f * Sin(time * 1.3f), .10f + .05f * Sin(time * 2.1f), .06f * Cos(time * 1.7f)), .22f, .35f, .85f); foreach (int s in (ReadOnlySpan<int>)[a, b, c]) { p.Gaze[s] = Vector3.Normalize(to - Out(Way(s)) * .36f - Up * 2.45f); p.Stalk[s] = 1.7f; p.Lids[s] = 1; } p.Nod += new Vector2(way.Z, -way.X) * -.35f; break;
            }
            case "prowl": p.Shift.Y -= .10f; p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .20f) * p.Lean); p.Stand(); for (int r = 0; r < 3; r++) { int s = Near(to, r); Reach(s, p.Shoulder(s) + Out(Way(s)) * .5f + way * .25f + Up * (.15f + .12f * Sin(time * 1.1f + s)), .6f, .25f, .85f, .2f); } break;
            case "shadow": { float rise = .5f + .5f * Sin(time * .6f); p.Long = 1.06f; p.Stand(); for (int s = 0; s < Sides; s++) Reach(s, p.Shoulder(s) + Out(Way(s)) * .72f + Up * (.35f + .45f * rise), .95f, .35f + .3f * Sin(time * 1.7f + s), .95f, .25f, 1.15f); break; }
            case "tear":
            {
                int a = Near(to, 0), b = Near(to, 1), c = Near(to, 2); var side = Vector3.Cross(way, Up); float pull = t * 1.3f % 1, apart = Soft(.3f, .55f, pull) * (1 - Soft(.8f, 1, pull)); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * (.22f - .16f * apart)) * p.Lean); p.Stand(); Reach(a, to - side * (.06f + .42f * apart) + Up * .25f, .35f, 1.0f, 1, .15f, 1.15f); Reach(b, to + side * (.06f + .42f * apart) + Up * .15f, .35f, 1.0f, 1, .15f, 1.15f); Reach(c, to + way * .35f * apart - Up * .25f, .9f, .1f, 1, .2f, 1.3f); break;
            }
            case "grab": { float go = Soft(0, .28f, t), back = Soft(.55f, 1.3f, t); var at = Vector3.Lerp(p.Shoulder(Near(to, 0)) + way * .3f, to, go); at = Vector3.Lerp(at, way * 1.05f + Up * 1.1f, back); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * (.30f * go - .34f * back)) * p.Lean); p.Stand(); var side = Vector3.Cross(way, Up); Reach(Near(to, 0), at - side * .1f, .8f - .5f * go, -.2f + 1.5f * Soft(.2f, .4f, t), 1, .05f, 1.35f); Reach(Near(to, 1), at + side * .12f - Up * .2f, .8f - .5f * go, -.2f + 1.5f * Soft(.2f, .4f, t), 1, .05f, 1.35f); break; }
            case "carve": { int a = Near(to, 0), b = Near(to, 1); var at = to + new Vector3(.12f * Sin(time * .9f), .16f * Sin(time * .63f), .12f * Cos(time * .9f)); Reach(a, at, .12f, .55f + .1f * Sin(time * 14)); Reach(b, to - Up * .35f, .7f, -.1f); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .08f) * p.Lean); break; }
            case "warm": { int a = Near(to, 0), b = Near(to, 1); Reach(a, to + Up * .3f, .85f, .55f + .08f * Sin(time * 2), 1, .2f, 1.15f); Reach(b, to - Up * .1f, .85f, .55f + .08f * Sin(time * 2 + 1), 1, .2f, 1.15f); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .14f) * p.Lean); break; }
            case "mourn": p.Shift.Y -= .14f; p.Bend += new Vector2(way.Z, -way.X) * -.35f; p.Nod += new Vector2(way.Z, -way.X) * -.5f; p.Points -= .35f; p.Pipes = -.2f; p.Stand(); for (int s = 0; s < Sides; s++) { p.Arms[s] = p.Arms[s] with { Wrist = p.Shoulder(s) + Out(Way(s)) * .10f - Up * .30f, Splay = .15f, Curl = .35f, Stir = .3f }; p.Lids[s] *= .5f; } Reach(Near(to, 0), to, .8f, .25f + .05f * Sin(time), .9f, .1f, 1.2f); break;
            case "recoil": { float back = Soft(0, .12f, t) * (1 - .6f * Soft(.5f, 1.3f, t)); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * -.42f * back) * p.Lean); p.Points -= .5f * back; p.Pipes += .8f * back; p.Bells += back; p.Stand(); for (int r = 0; r < 3; r++) { int s = Near(to, r); Reach(s, Vector3.Lerp(p.Shoulder(s), new Vector3(0, 2.1f, 0) + way * .75f, .85f), .9f, .2f, back, .3f); } for (int s = 0; s < Sides; s++) p.Lids[s] *= 1 - .75f * back; break; }
            case "retreat": for (int r = 0; r < 2; r++) { int s = Near(to, r); Reach(s, p.Shoulder(s) + way * .55f + Up * .45f, .95f, .05f, .9f, .25f); } break;
            case "fly" or "drop": Fly(p, time, speed, act == "drop"); break;
            // ---- Moves of a fight. The windup tells the player what comes, from far away.
            case "lash":
            {
                int a = Near(to, 0); var side = Vector3.Cross(way, Up) * (a % 2 == 0 ? 1 : -1); var from = p.Shoulder(a); if (phase == "windup") { p.Lean = Quaternion.Normalize(ElderMotion.Tilt((side * .20f - way * .12f) * Soft(share)) * p.Lean); p.Stand(); Reach(a, from + side * 1.05f * Soft(share) + Up * .55f * Soft(share) - way * .25f, .15f, -.25f, 1, .3f, 1.1f); }
                else if (phase == "strike") { float w = Soft(share); float far = Math.Min(3, (to - from).Length()); var arc = Vector3.Normalize(side * Cos(w * PI * .92f) + way * Sin(w * PI * .92f)); var at = from + arc * far * (.75f + .35f * Sin(w * PI)) + Up * (to.Y - from.Y) * Sin(w * PI * .5f); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .30f * Sin(w * PI) - side * .15f * w) * p.Lean); p.Stand(); Reach(a, at, .10f, .2f - .5f * (1 - w), 1, .05f, 1.5f); }
                else Reach(a, from - side * .55f + Up * -.35f + way * .3f, .3f, .4f, 1 - Soft(share), .1f, 1.2f); break;
            }
            case "grasp":
            {
                var side = Vector3.Cross(way, Up); float wide = phase == "windup" ? Soft(share) : 1 - Soft(0, .6f, phase == "strike" ? share : 1); float go = phase == "windup" ? -.25f * Soft(share) : phase == "strike" ? Soft(share) : 1 - Soft(share); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .34f * go) * p.Lean); p.Stand();
                for (int r = 0; r < 2; r++) { int s = Near(to, r); float o = Vector3.Dot(Out(Way(s)), side) > 0 ? 1 : -1; if (r == 1 && Vector3.Dot(Out(Way(Near(to, 0))), side) > 0 == o > 0) o = -o; var at = Vector3.Lerp(p.Shoulder(s) + way * .55f, to, Math.Max(0, go)) + side * o * (.14f + .55f * wide) + Up * .1f; Reach(s, at, .95f - .5f * Math.Max(0, go), -.3f + 1.5f * Math.Max(0, go), 1, .1f, 1.35f); } break;
            }
            case "slam":
            {
                float up = phase == "windup" ? Soft(share) : phase == "strike" ? 1 - Pow(share, 1.7f) : 0; float down = phase == "strike" ? Pow(share, 1.7f) : phase == "recover" ? 1 - Soft(share) : 0; p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * (-.22f * up + .50f * down)) * p.Lean); p.Long = 1 + .07f * up - .05f * down; p.Stand();
                for (int r = 0; r < 3; r++) { int s = Near(to, r); var high = new Vector3(0, 3.35f, 0) + way * .15f + Out(Way(s)) * .35f; var low = to with { Y = Math.Max(.12f, to.Y - .9f) } + Out(Way(s)) * .16f; Reach(s, Vector3.Lerp(p.Shoulder(s) + Out(Way(s)) * .5f, Vector3.Lerp(high, low, down), Math.Max(up, down)), .25f, .75f, Math.Max(up, down), .2f, 1.35f); } break;
            }
            case "throw":
            {
                float up = phase == "windup" ? Soft(share) : 0, go = phase == "strike" ? Soft(share) : 0; var hold = new Vector3(0, 2.95f, 0) - way * .35f; p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * (-.28f * up + .40f * go)) * p.Lean); p.Stand(); float much = phase == "recover" ? 1 - Soft(share) : 1; for (int r = 0; r < 2; r++) { int s = Near(to, r); Reach(s, Vector3.Lerp(Vector3.Lerp(way * .8f + Up * .3f, hold, up), way * 1.5f + Up * 2.1f, phase == "windup" ? 0 : Max(go, .3f)) + Out(Way(s)) * .22f, .7f - .4f * up + .3f * go, .9f - 1.2f * go, much, .15f, 1.2f); } break;
            }
            case "spread":
            {
                float open = phase == "windup" ? .85f * Soft(share) : phase == "strike" ? 1 : 1 - Soft(share), beat = phase == "strike" ? Sin(share * Tau) : 0; p.Long = 1.05f; p.Points += 1.3f; p.Pipes = .8f * open; p.Bells = open; for (int s = 0; s < Sides; s++) { float side = Vector3.Dot(Out(Way(s) + PI / Sides), way); p.Wings[s] = new(open, side * -.0f + beat * .55f * (s % 2 == 0 ? 1 : -1), .10f + .25f * beat, .35f + .35f * beat, .10f * beat); Reach(s, p.Shoulder(s) + Out(Way(s)) * .7f + Up * .3f, 1, -.3f, open, .2f, 1.1f); } break;
            }
            case "climb": { p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .30f) * p.Lean); p.Stand(); for (int s = 0; s < Sides; s++) { float step = Sin(time * 5 + s * 2.5f); Reach(s, p.Shoulder(s) + way * .62f + Out(Way(s)) * .35f + Up * (.55f + .4f * step), .9f, .4f, .95f, .1f, 1.15f); } break; }
        }
    }

    private static void Fly(ElderPose p, float time, Vector3 speed, bool drops)
    {
        // Five sails like the petals of a flower. The beat runs around it in the calm and is one stroke when it climbs.
        float flat = Sqrt(speed.X * speed.X + speed.Z * speed.Z); var way = flat > .2f ? new Vector3(speed.X, 0, speed.Z) / flat : default; float beat = time * (4.2f + Math.Clamp(speed.Y, -2, 3) * .8f), lean = Math.Min(1.05f, flat * .085f); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * lean) * p.Lean); p.Bend += new Vector2(-way.Z, way.X) * .25f * Math.Min(1, flat / 8); p.Shift += Up * (.35f - .06f * Sin(beat)); p.Stand();
        for (int s = 0; s < Sides; s++)
        {
            float a = beat - s * .22f, flap = drops ? .75f : .10f + .52f * Sin(a); p.Wings[s] = new(1, 0, flap, 1.32f - .30f * Cos(a), -.12f * Cos(a)); var root = p.On(new(0, Low, 0)).At; var out_ = Vector3.Transform(Out(Way(s)), p.Lean); var down = Vector3.Transform(-Up, p.Lean); p.Feet[s] = new(root + down * (.85f + .06f * Sin(time * 1.3f + s)) + out_ * (.26f + .05f * Sin(time * 1.7f + s * 2)) - way * .15f, Vector3.Normalize(out_ + Up * .05f), 0); p.Arms[s] = new(p.Shoulder(s) + out_ * .14f + down * .20f - way * .06f, out_ * .05f, .25f, .25f);
        }
    }
}
