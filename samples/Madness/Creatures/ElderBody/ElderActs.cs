using System.Numerics;
using static System.MathF;
using static MantisProject.Elderly;

namespace MantisProject;

/// <summary>
/// The acts of an Old One, drawn over a body that already stands, walks and looks around. Outside a fight: "frozen", "lying", "cut", "rise", "thaw", "stand",
/// "listen", "pipe", "examine", "lamp" (it holds a ring at its target), "prowl", "shadow", "pass", "tear", "grab", "carve", "recoil", "retreat", "squeeze", "warm", "mourn", "fly", "dead" and "headless". In a
/// fight: "lash", "grasp", "slam", "throw", "rush", "spread", "climb", "drop" and "crawl".
/// </summary>
internal static class ElderActs
{
    /// <summary>Seconds that it takes to go over into an act.</summary>
    public static float Fade(string? act, string phase, bool dead) => dead ? .22f : phase switch { "strike" => .05f, "windup" => .16f, "recover" => .20f, _ => act switch { "recoil" => .10f, "thaw" => .3f, "rise" => .2f, "jink" => .07f, "crawl" => .9f, "listen" or "stand" => .8f, "fly" or "tear" or "grab" => .35f, "frozen" or "cut" or "lying" or "headless" => .01f, _ => .5f } };

    private static float Soft(float t) => Grain.Smooth(0, 1, t);
    private static float Soft(float a, float b, float t) => Grain.Smooth(a, b, t);
    private static readonly Vector3 Up = Vector3.UnitY;
    /// <summary>The sides sorted by how well they reach a point.</summary>
    private static int Near(Vector3 at, int rank) { float way = Atan2(at.X, -at.Z) * Sides / Tau; int first = (int)Round(way); if (rank == 0) return M(first); int other = way > first ? 1 : -1; return M(first + (rank % 2 == 1 ? other : -other) * ((rank + 1) / 2)); static int M(int i) => (i % Sides + Sides) % Sides; }
    private static Vector3 Flat(Vector3 v) { v.Y = 0; return v.LengthSquared() < 1e-6f ? new(0, 0, -1) : Vector3.Normalize(v); }

    /// <param name="target">In the space of the creature, as everything here.</param>
    public static void Play(ElderPose p, string? act, string phase, float share, float t, float time, Vector3? target, Vector3 speed, Vector3 fall, float bench = 1)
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
            case "cut": Lie(-Vector3.UnitZ, bench, .63f); break;
            case "dead": Die(p, t, time, () => Lie(fall.LengthSquared() > .01f ? fall : -Vector3.UnitZ, 0, 0)); break;
            case "rise": Rise(p, t, time, bench, () => Lie(-Vector3.UnitZ, bench, .63f)); break;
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
            case "lamp":
            {
                // One arm holds a ring from above, as still as a hook. Only the body behind it breathes.
                int a = Near(to, 0); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .10f) * p.Lean); p.Stand(); var from = p.Shoulder(a); var line = to - from; line.Y = 0; float far = Math.Max(.05f, line.Length()); p.Arms[a] = new(to + Up * .17f - line / far * Math.Min(.10f, far * .3f), Up * .26f, .10f, .95f, .85f, .04f); break;
            }
            case "prowl": p.Shift.Y -= .10f; p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .20f) * p.Lean); p.Stand(); for (int r = 0; r < 3; r++) { int s = Near(to, r); Reach(s, p.Shoulder(s) + Out(Way(s)) * .5f + way * .25f + Up * (.15f + .12f * Sin(time * 1.1f + s)), .6f, .25f, .85f, .2f); } break;
            case "pass":
            {
                // It goes by without a step. For a breath the five points turn to whoever stands there, and one wing opens a hand's width.
                float sees = Soft(.15f, .55f, t) * (1 - Soft(1.25f, 1.9f, t)); p.Nod += new Vector2(way.Z, -way.X) * -1.35f * sees; p.Points += .8f * sees; p.Bend *= .4f; int near = Near(Vector3.Cross(way, Up), 0);
                for (int s = 0; s < Sides; s++) { var o = Out(Way(s)); p.Feet[s] = new(o * .52f + Up * .03f, Up, 0); p.Arms[s] = p.Arms[s] with { Wrist = p.Shoulder(s) + o * .16f - Up * .42f, Splay = .12f, Curl = .3f, Stir = .3f }; } p.Wings[near] = new(.30f * sees, .1f, .2f, .8f); break;
            }
            case "shadow": { float rise = .5f + .5f * Sin(time * .6f); p.Long = 1.06f; p.Stand(); for (int s = 0; s < Sides; s++) Reach(s, p.Shoulder(s) + Out(Way(s)) * .72f + Up * (.35f + .45f * rise), .95f, .35f + .3f * Sin(time * 1.7f + s), .95f, .25f, 1.15f); break; }
            case "tear":
            {
                int a = Near(to, 0), b = Near(to, 1), c = Near(to, 2); var side = Vector3.Cross(way, Up); float pull = t * 1.3f % 1, apart = Soft(.3f, .55f, pull) * (1 - Soft(.8f, 1, pull)); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * (.22f - .16f * apart)) * p.Lean); p.Stand(); Reach(a, to - side * (.06f + .42f * apart) + Up * .25f, .35f, 1.0f, 1, .15f, 1.15f); Reach(b, to + side * (.06f + .42f * apart) + Up * .15f, .35f, 1.0f, 1, .15f, 1.15f); Reach(c, to + way * .35f * apart - Up * .25f, .9f, .1f, 1, .2f, 1.3f); break;
            }
            case "grab": { float go = Soft(0, .28f, t), back = Soft(.55f, 1.3f, t); var at = Vector3.Lerp(p.Shoulder(Near(to, 0)) + way * .3f, to, go); at = Vector3.Lerp(at, way * 1.05f + Up * 1.1f, back); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * (.30f * go - .34f * back)) * p.Lean); p.Stand(); var side = Vector3.Cross(way, Up); Reach(Near(to, 0), at - side * .1f, .8f - .5f * go, -.2f + 1.5f * Soft(.2f, .4f, t), 1, .05f, 1.35f); Reach(Near(to, 1), at + side * .12f - Up * .2f, .8f - .5f * go, -.2f + 1.5f * Soft(.2f, .4f, t), 1, .05f, 1.35f); break; }
            case "carve": { int a = Near(to, 0), b = Near(to, 1); var at = to + new Vector3(.12f * Sin(time * .9f), .16f * Sin(time * .63f), .12f * Cos(time * .9f)); Reach(a, at, .12f, .55f + .1f * Sin(time * 14)); Reach(b, to - Up * .35f, .7f, -.1f); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .08f) * p.Lean); break; }
            case "warm": { int a = Near(to, 0), b = Near(to, 1); Reach(a, to + Up * .3f, .85f, .55f + .08f * Sin(time * 2), 1, .2f, 1.15f); Reach(b, to - Up * .1f, .85f, .55f + .08f * Sin(time * 2 + 1), 1, .2f, 1.15f); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .14f) * p.Lean); break; }
            case "mourn": p.Shift.Y -= .14f; p.Bend += new Vector2(way.Z, -way.X) * -.35f; p.Nod += new Vector2(way.Z, -way.X) * -.5f; p.Points -= .35f; p.Pipes = -.2f; p.Stand(); for (int s = 0; s < Sides; s++) { p.Arms[s] = p.Arms[s] with { Wrist = p.Shoulder(s) + Out(Way(s)) * .10f - Up * .30f, Splay = .15f, Curl = .35f, Stir = .3f }; p.Lids[s] *= .5f; } Reach(Near(to, 0), to, .8f, .25f + .05f * Sin(time), .9f, .1f, 1.2f); break;
            case "recoil":
            {
                // The blow folds it over the place where it struck, then it sways back and forth and one arm feels for the wound.
                var push = fall.LengthSquared() > .01f ? Flat(fall) : -way; float snap = Soft(0, .07f, t) * Exp(-3.2f * t), swing = Exp(-2.4f * t) * Sin(t * 9.5f), holds = Soft(.18f, .42f, t) * (1 - Soft(1.0f, 1.5f, t));
                p.Bend += new Vector2(-push.Z, push.X) * -.95f * snap + new Vector2(push.Z, -push.X) * .30f * swing; p.Lean = Quaternion.Normalize(ElderMotion.Tilt(push * (.30f * snap + .24f * swing)) * p.Lean); p.Shift += push * .16f * snap - Up * (.17f * snap + .07f * holds); p.Long *= 1 - .07f * snap; p.Points += .8f * snap - .5f * holds; p.Pipes += 1.0f * snap; p.Bells += snap; p.Depth = 1 + 2 * holds; p.Stand(); int hurt = Near(-push, 0);
                for (int s = 0; s < Sides; s++) { var o = Out(Way(s)); float late = Soft(.02f * s, .10f + .02f * s, t) * Exp(-2.6f * t); Reach(s, p.Shoulder(s) + o * .55f - push * .45f + Up * (.25f + .15f * Sin(t * 13 + s)), 1, -.35f, late, .25f, 1.15f); p.Lids[s] *= 1 - .85f * snap; } Reach(hurt, p.On(-push * .47f + Up * 1.25f).At, .55f, .95f, holds, -.05f); break;
            }
            case "shield": { p.Shift.Y -= .08f; p.Points -= .35f; p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .12f) * p.Lean); p.Stand(); for (int s = 0; s < Sides; s++) { var o = Out(Way(s)); Reach(s, new Vector3(0, 2.30f, 0) + o * .36f + way * .10f + Vector3.Cross(o, Up) * .16f, .85f, .75f, .97f, .30f, 1.05f); p.Lids[s] *= .45f; p.Stalk[s] = .3f; } break; }
            case "jink": { float flat = Sqrt(speed.X * speed.X + speed.Z * speed.Z); var go = flat > .1f ? new Vector3(speed.X, 0, speed.Z) / flat : default; float dip = Soft(0, .08f, t); p.Shift.Y -= .20f * dip; p.Long *= 1 - .06f * dip; p.Lean = Quaternion.Normalize(ElderMotion.Tilt(go * .38f * dip) * p.Lean); p.Bend += new Vector2(go.Z, -go.X) * -.45f * dip; p.Points -= .4f * dip; p.Stand(); for (int s = 0; s < Sides; s++) Reach(s, p.Shoulder(s) + Out(Way(s)) * .35f - go * .60f, .2f, .15f, dip, .1f, 1.1f); break; }
            // Into a crack: two arms go ahead and pull, three lie along the body and push, and the head bends into the way.
            case "squeeze": for (int r = 0; r < Sides; r++) { int s = Near(to, r); float pull = Sin(time * 5.1f + r * 2.2f); if (r < 2) Reach(s, p.Shoulder(s) + way * (.95f + .16f * pull) + Up * (.30f - .5f * r), .85f, .25f - .2f * pull, 1, .10f, 1.1f); else Reach(s, p.Shoulder(s) - way * (.55f + .10f * pull) - Up * (.35f + .1f * r), .25f, .1f, 1, .05f); p.Lids[s] = Math.Min(p.Lids[s], .35f); } p.Nod += new Vector2(way.Z, -way.X) * .3f; p.Points -= .6f; break;
            case "retreat": for (int r = 0; r < 2; r++) { int s = Near(to, r); Reach(s, p.Shoulder(s) + way * .55f + Up * .45f, .95f, .05f, .9f, .25f); } break;
            case "drop" when phase == "windup":
            {
                // At the edge of a roof. It folds itself small, the hands hang over, and the points of the head look down.
                float low = Soft(0, .7f, share), out_ = Soft(.6f, 1, share); p.Shift += -Up * .20f * low + way * (.10f * low + .20f * out_); p.Long *= 1 - .10f * low; p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * (.42f * low + .35f * out_)) * p.Lean); p.Bend += new Vector2(way.Z, -way.X) * .45f * low; p.Points += 1.25f * out_ - .5f * low; p.Stand();
                for (int s = 0; s < Sides; s++) { float ahead = Vector3.Dot(Out(Way(s)), way); if (ahead > -.2f) Reach(s, p.Shoulder(s) + way * .55f + Out(Way(s)) * .30f - Up * (.55f - .75f * out_), .45f + .5f * out_, .55f - .9f * out_, low, .25f, 1.15f); p.Wings[s] = new(.28f * out_, 0, .2f, .9f); } break;
            }
            case "drop" when phase == "recover":
            {
                // Six hundred pounds arrive. The barrel sinks between the legs, everything slaps down after it, and it draws itself up again.
                float sink = Exp(-4.2f * share) * (1 - .35f * Sin(share * 16)), rest = 1 - Soft(.25f, .9f, share); p.Shift += -Up * .24f * sink; p.Long *= 1 - .13f * sink; p.Girth *= 1 + .10f * sink; p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .30f * rest) * p.Lean); p.Bend += new Vector2(way.Z, -way.X) * .35f * sink; p.Points -= .9f * sink; p.Stand();
                for (int s = 0; s < Sides; s++) { var o = Out(Way(s)); Reach(s, (o * 1.02f + way * .28f) with { Y = .10f + .35f * (1 - rest) }, .95f, .15f, rest, .32f, 1.15f); p.Wings[s] = new(.45f * (1 - Soft(0, .45f, share)), 0, .55f, 1.1f); p.Lids[s] *= 1 - .8f * sink; } break;
            }
            case "fly" or "drop": Fly(p, time, speed, act == "drop"); if (phase == "strike") { p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * .30f) * p.Lean); p.Stand(); for (int r = 0; r < 3; r++) { int s = Near(to, r); Reach(s, p.Shoulder(s) + way * .85f + Out(Way(s)) * .45f - Up * .35f, 1, -.35f, Soft(0, .35f, share), .2f, 1.35f); } } break;
            // ---- Moves of a fight. The windup tells the player what comes, from far away.
            case "lash":
            {
                // A whip as long as a man. The barrel coils and leans away, holds for a moment, and unwinds: first the body, then the stalk, and the tips last.
                int a = Near(to, 0); var side = Vector3.Cross(way, Up) * (a % 2 == 0 ? 1 : -1); float hand = a % 2 == 0 ? 1 : -1;
                float coil = phase == "windup" ? Soft(0, .75f, share) : phase == "strike" ? 1 - 1.75f * Soft(0, .55f, share) : -.75f * (1 - Soft(.1f, 1, share)), quiver = phase == "windup" ? Soft(.6f, 1, share) : 0;
                float bow = phase == "windup" ? -.17f * Soft(0, .8f, share) : phase == "strike" ? float.Lerp(-.17f, .42f, Soft(0, .5f, share)) : .42f * (1 - Soft(0, .8f, share)); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(way * bow + side * .20f * coil) * p.Lean * Quaternion.CreateFromAxisAngle(Up, .55f * coil * hand)); p.Bend += new Vector2(way.Z, -way.X) * bow * .8f; p.Shift += way * bow * .30f - Up * .10f * Abs(coil); p.Points += .5f * Math.Max(0, coil); p.Stand(); var from = p.Shoulder(a);
                if (phase == "windup") { float up = Soft(0, .8f, share); var held = side * 1.05f - way * .55f + Up * (.95f + .02f * Sin(t * 41) * quiver); p.Arms[a] = Limb.Lerp(p.Arms[a], new(from + held * .62f, side * .30f - Up * .12f, .10f + .20f * quiver, -.55f, 1.05f + .15f * up, .2f), up); }
                else
                {
                    float w = phase == "strike" ? Soft(share) : 1 + .22f * Soft(0, .35f, share), angle = w * PI * .92f, far = Math.Clamp((to - from).Length(), .9f, 3), crack = phase == "strike" ? Exp(-Pow((share - .52f) / .20f, 2)) : 0, open = phase == "strike" ? 1 : 1 - Soft(.25f, 1, share), late = 1 - .30f * (1 - crack);
                    var arc = side * Cos(angle) + way * Sin(angle); var along = -side * Sin(angle) + way * Cos(angle); float high = float.Lerp(.75f, to.Y - from.Y, Soft(0, .5f, w)) - .45f * Soft(.6f, 1.1f, w), wrist = Math.Max(.45f, far * late - .62f); var end = from + arc * wrist + Up * high; end.Y = Math.Max(end.Y, .12f);
                    // The middle of the stalk runs ahead of its end, and the branches trail behind it until it cracks.
                    var lash = new Limb(end, along * (.42f * (1 - crack) * (phase == "strike" ? 1 : .2f)) + arc * wrist * .18f + Up * (high * .45f + .06f + .34f * crack), .07f + .22f * crack + .15f * (1 - open), -.50f * (1 - crack) + .25f * crack, 1.25f + .55f * crack, .15f); p.Arms[a] = Limb.Lerp(p.Arms[a], lash, open);
                }
                // The others go the other way and keep the balance.
                for (int s = 0; s < Sides; s++) if (s != a) Reach(s, p.Shoulder(s) + Out(Way(s)) * .42f - way * bow * .9f + side * coil * .18f - Up * .12f, .45f, .10f, .65f * Math.Min(1, Abs(coil) + Abs(bow)), .12f); break;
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

    /// <summary>How long "rise" takes in seconds, and how far behind the table it then stands.</summary>
    public const float Rising = 11.5f, Behind = 1.45f;
    /// <summary>
    /// It wakes on a table and gets up. A finger, a breath, one eye. The hands find the edges and push, slip once, and push again.
    /// Its legs come down one by one behind the table, and it stands there, swaying, far too tall for the tent.
    /// </summary>
    private static void Rise(ElderPose p, float t, float time, float bench, Action lie)
    {
        var stand = new ElderPose(); stand.Copy(p); stand.Stand(); lie(); var laid = new ElderPose(); laid.Copy(p); var gaze = (Vector3[])stand.Gaze.Clone();
        float breath = Soft(1.4f, 3.2f, t), plant = Soft(3.6f, 4.7f, t), first = Soft(4.9f, 6.0f, t), slips = Soft(6.05f, 6.28f, t), again = Soft(7.0f, 9.0f, t), effort = (Soft(4.7f, 5.2f, t) - Soft(6.0f, 6.2f, t) + Soft(6.9f, 7.3f, t) - Soft(8.7f, 9.2f, t));
        float up = .36f * first - .20f * slips + .84f * again + .006f * effort * Sin(time * 37) + .004f * effort * Sin(time * 23), slide = Soft(6.5f, 8.7f, t), awake = Soft(9.0f, 10.8f, t); var behind = new Vector3(0, 0, Behind);
        p.Lean = Quaternion.Slerp(laid.Lean, stand.Lean, up); float sway = Soft(8.4f, 9.2f, t) * Exp(-.9f * Math.Max(0, t - 9)); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(new Vector3(Sin(time * 2.3f) * .10f, 0, Cos(time * 1.9f) * .14f) * sway) * p.Lean);
        p.Shift = Vector3.Lerp(laid.Shift, stand.Shift + behind, slide) + Up * (.10f * Sin(PI * slide) - .05f * slips * (1 - again)) - Up * .16f * Soft(8.2f, 8.8f, t) * (1 - Soft(8.8f, 10.2f, t)); p.Bend = new Vector2(1, 0) * (.40f * effort * (1 - again * .6f) + .30f * again * (1 - awake)); p.Depth = 3.2f * breath * (1 - .5f * awake) + .4f * awake; p.Breath = time * (.22f + .25f * effort) % 1; p.Long = 1 + .05f * effort; p.Time = time;
        p.Nod = Vector2.Lerp(laid.Nod, stand.Nod, awake) + new Vector2(.45f * again * (1 - awake), .12f * Sin(time * 11) * Soft(9.4f, 9.7f, t) * (1 - Soft(10.1f, 10.6f, t))); p.Points = float.Lerp(laid.Points, stand.Points, awake) - .3f * effort + .9f * Soft(10.2f, 11, t); p.Pipes = float.Lerp(laid.Pipes, .55f, effort) * (1 - awake) + stand.Pipes * awake; p.Bells = .8f * effort; p.Stand();
        for (int s = 0; s < Sides; s++)
        {
            // One finger first. Then the hands go to the edges of the table, and leave them again when the legs carry it.
            var o = Vector3.Transform(Out(Way(s)), laid.Lean); float side = Abs(o.X) < .25f ? (s % 2 == 0 ? 1 : -1) * .5f : Sign(o.X), twitch = s == 1 ? Soft(.5f, .8f, t) * (1 - Soft(3, 3.6f, t)) : Soft(1.8f + s * .3f, 2.3f + s * .3f, t) * (1 - plant), leave = Soft(8.3f + s * .22f, 9.4f + s * .22f, t); var hand = laid.Arms[s] with { Curl = .10f + 1.1f * twitch * Max(0, Sin(time * (s == 1 ? 5.5f : 8) + s)), Stir = .05f + .5f * twitch };
            var edge = new Vector3(side * .46f, bench + .135f + .03f * effort * Sin(time * 29 + s), -.35f + .42f * (s % 3) + .25f * slide); var push = new Limb(edge, new(side * .30f, .22f, 0), .95f, .10f + .12f * effort, 1.05f, .10f); var free = stand.Arms[s] with { Wrist = p.Shoulder(s) + (stand.Arms[s].Wrist - stand.Shoulder(s)) }; p.Arms[s] = Limb.Lerp(Limb.Lerp(hand, push, Soft(3.6f + s * .16f, 4.5f + s * .16f, t)), free, leave);
            float down = Soft(6.3f + s * .34f, 7.3f + s * .34f, t); var foot = Fin.Lerp(laid.Feet[s], new Fin(stand.Feet[s].At + behind, Up, 0), down); foot.At += Up * .22f * Sin(PI * down); if (down <= 0) foot.At += Up * .05f * breath * Max(0, Sin(time * 3.1f + s * 2)) ; p.Feet[s] = foot;
            float open = s == 0 ? Soft(2.7f, 3.5f, t) : Soft(5.2f + s * .7f, 5.7f + s * .7f, t); p.Lids[s] = float.Lerp(laid.Lids[s], stand.Lids[s], open) * (1 - .8f * slips * (1 - Soft(6.4f, 6.8f, t))); p.Stalk[s] = float.Lerp(.35f, stand.Stalk[s], open); p.Gaze[s] = Vector3.Normalize(Vector3.Lerp(laid.Gaze[s], gaze[s], open) + new Vector3(0, 1e-4f, 0));
        }
    }

    /// <summary>Seconds after the last wound until it begins to fall, and until it lies.</summary>
    public const float Topples = 1.02f, Falls = Topples + .34f;
    /// <summary>
    /// What is different about the body on the table when the light comes back. Every number is a little worse than the one before. It never moves while
    /// somebody looks: whoever sets the number does it in the dark.
    /// </summary>
    /// <param name="n">1 an arm hangs over the edge, 2 the points of the head have come off the neck and one eye is open, 3 the arm is back and holds the edge of the table, 4 two eyes look at the player and a sail has come out of its furrow, 5 the head has turned, and three hands hold the table.</param>
    public static void Stray(ElderPose p, int n, Vector3? watch, float bench)
    {
        int right = 0, left = 0; float most = -2, least = 2; for (int s = 0; s < Sides; s++) { float x = Vector3.Transform(Out(Way(s)), p.Lean).X; if (x > most) (most, right) = (x, s); if (x < least) (least, left) = (x, s); }
        Limb Hold(int s, float side, float z) => new(new(side * .47f, bench + .12f, p.Shoulder(s).Z + z), new(side * .22f, .14f, 0), .80f, .75f, 1.05f, 0);
        if (n is 1 or 2) p.Arms[right] = new(new(.60f, bench - .40f, p.Shoulder(right).Z + .10f), new(.16f, .10f, 0), .30f, .22f, 1.05f, .03f);
        if (n >= 3) p.Arms[right] = Hold(right, 1, -.18f); if (n >= 5) { p.Arms[left] = Hold(left, -1, -.10f); p.Lean = Quaternion.Normalize(ElderMotion.Tilt(new(0, 0, .07f)) * p.Lean); }
        if (n >= 2) p.Points += .55f + .12f * n; if (n >= 4) { p.Wings[right] = new(.02f * n - .03f, .1f, -.1f, .2f); p.Feet[left] = p.Feet[left] with { At = p.Feet[left].At + new Vector3(0, .10f, -.16f) }; }
        // The eyes that open are those nearest to whoever holds the lamp.
        var top = p.On(new(0, High, 0)).At; var at = watch ?? top + new Vector3(1, .6f, 0); int first = 0, second = 0; float one = -9, two = -9; for (int s = 0; s < Sides; s++) { float near = Vector3.Dot(Vector3.Transform(Out(Way(s)), p.Lean), Vector3.Normalize(at - top)); if (near > one) (two, second, one, first) = (one, first, near, s); else if (near > two) (two, second) = (near, s); }
        void Open(int s, float lid) { p.Lids[s] = lid; p.Stalk[s] = .8f; p.Gaze[s] = Vector3.Normalize(at - top); } if (n == 2) { Open(first, .55f); p.Gaze[first] = new(0, .8f, -.6f); } if (n >= 3) Open(first, .55f); if (n >= 4) { Open(first, .85f); Open(second, .7f); }
        if (n >= 5) { var turn = Vector3.Normalize(at - top); p.Nod += new Vector2(turn.Z, -turn.X) * .30f; p.Pipes = .15f; }
    }

    /// <summary>Every arm flies up. It stands and sways for a second and does not understand it, then the legs give way, and six feet of muscle fall at once. The eyes go out one after another.</summary>
    private static void Die(ElderPose p, float t, float time, Action lie)
    {
        var stand = new ElderPose(); stand.Copy(p); stand.Stand(); lie(); var laid = new ElderPose(); laid.Copy(p); float f = Math.Clamp((t - Topples) / .34f, 0, 1), e = f * f, after = t - Falls; if (after > 0) e -= .055f * Exp(-5 * after) * Abs(Sin(after * 13)); float fling = Soft(0, .12f, t) * (1 - Soft(.45f, 1.0f, t)), buckle = Soft(.25f, Topples, t) * (1 - e), sway = Soft(.18f, .5f, t) * (1 - e);
        p.Mix(stand, laid, e); p.Shift -= Up * .22f * buckle; var tips = ElderMotion.Tilt(new Vector3(Sin(t * 4.6f) * .13f, 0, Cos(t * 3.7f) * .10f)); p.Lean = Quaternion.Normalize(Quaternion.Slerp(Quaternion.Identity, tips, sway) * p.Lean); p.Bend += new Vector2(Sin(t * 3.9f + .6f), Cos(t * 4.4f)) * .16f * sway; p.Pipes = float.Lerp(1.1f * fling, laid.Pipes, Soft(1.0f, 2.2f, t)); p.Bells = float.Lerp(fling, .15f, Soft(1.0f, 2.2f, t)); p.Points = float.Lerp(stand.Points + 1.2f * fling, laid.Points, Soft(1.2f, 2.0f, t)); p.Depth = Exp(-1.4f * t) * 2; p.Time = time; p.Stand();
        for (int s = 0; s < Sides; s++)
        {
            float late = Soft(1.05f + .06f * s, 1.75f + .10f * s, t); var o = Vector3.Transform(Out(Way(s)), p.Lean); var up = new Limb(p.Shoulder(s) + o * .42f + Up * (.42f + .10f * Sin(t * 23 + s)), Up * .2f, 1, -.45f, 1.2f, 1); p.Arms[s] = Limb.Lerp(Limb.Lerp(stand.Arms[s] with { Wrist = p.Shoulder(s) + stand.Arms[s].Wrist - stand.Shoulder(s) }, up, Soft(0, .14f, t)), laid.Arms[s], late); p.Arms[s].Stir = .9f * (1 - Soft(1.2f, 3.4f, t)) + .02f;
            float twitch = Soft(2.6f + .37f * s, 2.75f + .37f * s, t) * (1 - Soft(2.9f + .37f * s, 3.25f + .37f * s, t)); p.Arms[s].Curl += .75f * twitch; p.Lids[s] = float.Lerp(stand.Lids[s], laid.Lids[s], Soft(1.6f + .42f * s, 2.2f + .42f * s, t)); p.Stalk[s] = float.Lerp(.9f, laid.Stalk[s], Soft(1, 2.4f, t));
        }
    }

    /// <summary>
    /// Beaten, it drags itself away over the snow. Two arms at a time reach ahead, take hold and pull, the barrel follows with a jerk, and the legs trail behind.
    /// When it rests, it breathes and turns an eye to whoever stands behind it.
    /// </summary>
    /// <param name="on">The way that it goes, and <paramref name="pulls"/> how many pulls it has made.</param>
    /// <param name="going">1 while it pulls and 0 while it rests.</param>
    public static void Crawl(ElderPose p, Vector3 on, float pulls, float going, float time)
    {
        var right = Vector3.Cross(on, Up); var gaze = (Vector3[])p.Gaze.Clone(); var lids = (float[])p.Lids.Clone(); float beat = pulls % 1, tug = Soft(.10f, .45f, beat) * (1 - Soft(.55f, 1, beat)) * going, rock = Sin(pulls * PI) * going, faint = .5f + .5f * Sin(time * 1.5f);
        p.Lean = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(on, .16f * rock) * ElderMotion.Tilt(on * (PI / 2 - .10f - .16f * tug)) * Quaternion.CreateFromAxisAngle(Up, 0)); p.Shift = new Vector3(0, .43f - Low + .03f * tug, 0) - on * (.85f - .10f * tug) + right * .04f * rock; p.Long = 1 + .07f * tug; p.Bend = new Vector2(on.Z, -on.X) * (-.24f - .22f * tug) + new Vector2(right.Z, -right.X) * .14f * rock; p.Depth = 2.6f; p.Breath = time * .42f % 1; p.Time = time;
        p.Nod = new Vector2(on.Z, -on.X) * (.38f * (1 - going) - .30f * tug); p.Points = -1.0f + .7f * tug + .15f * faint * (1 - going); p.Pipes = .35f + .30f * faint * (1 - going); p.Bells = .5f * faint; p.Stand();
        for (int s = 0; s < Sides; s++)
        {
            var o = Vector3.Transform(Out(Way(s)), p.Lean); float wide = Vector3.Dot(o, right), hand = wide < 0 ? -1 : 1; var from = p.Shoulder(s);
            if (Abs(wide) > .4f)
            {
                // The hands of both sides take turns. One full turn is two pulls long.
                float turn = (pulls * .5f + (hand > 0 ? 0 : .5f) + (o.Y > 0 ? .12f : 0)) % 1, back = Soft(0, .55f, turn), reach = Soft(.58f, .95f, turn), place = 1 - back + reach, lift = Sin(PI * Soft(.58f, .98f, turn)); var at = from + on * float.Lerp(-.18f, .62f, place) + right * hand * (.26f + .10f * lift); at.Y = .10f + .24f * lift; p.Arms[s] = new(at, right * hand * .14f + Up * (.20f + .12f * lift), .85f - .4f * lift, .10f + .30f * (1 - lift) * (turn < .55f ? 1 : 0), 1.1f, .10f);
            }
            else { var at = from + o * .16f - on * (.34f + .05f * Sin(time + s)); at.Y = Math.Max(.08f, Math.Min(at.Y, from.Y + .02f)); p.Arms[s] = new(at, o * .10f, .30f, .20f, 1, .25f); }
            var root = p.On(new(0, Low, 0)).At; var foot = root - on * (.78f + .12f * Sin(s * 1.7f) - .07f * tug) + right * (wide * .42f + .05f * Sin(pulls * PI + s)); foot.Y = .02f + Math.Max(0, o.Y) * .12f; p.Feet[s] = new(foot, Vector3.Normalize(Up - on * .4f), .02f); p.Wings[s] = new(0);
            p.Lids[s] = Math.Min(lids[s], .32f + .22f * faint); p.Gaze[s] = gaze[s]; p.Stalk[s] = float.Lerp(1.0f, .5f, going);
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
