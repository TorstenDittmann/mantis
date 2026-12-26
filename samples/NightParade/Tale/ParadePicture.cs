using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Homes;
using MantisProject.Yokai;
using static System.MathF;

namespace MantisProject.Tale;

using Bone = Mantis.Rendering.Bone;
using Limbs = MantisProject.Blade.Limbs;

/// <summary>Everybody who walks in the last row: lanterns that nobody carries, umbrellas on one leg, somebody from the pond, two from the marsh, old people, and her with the neck.</summary>
internal sealed class ParadePicture
{
    private static readonly ConditionalWeakTable<ProjectGame, ParadePicture> All = [];
    public static void Draw(ProjectGame w, Parade.Now n, Canvas canvas) { if (n.S > 0 || n.Row > 3) All.GetValue(w, _ => new()).Show(w, n, canvas); if (n.Row == 4) Reading.Draw(w, n, canvas); if (n.Row == 5) Front.Draw(w, n, canvas); if (n.Row == 6) Doors.Draw(w, n, canvas); }

    private readonly RankShape _ranks = new(); private readonly LongNeckPicture _neck = new(); private readonly Dictionary<int, (LanternMotion Motion, LanternShape Shape)> _lamps = []; private readonly KappaMotion _pond = new(); private readonly KappaShape _wet = new(); private long _tick = -1; private int _woke; private Parade.Now? _of;

    private void Moves(ProjectGame w, Parade.Now n)
    {
        if (_of != n || _tick < 0 || w.Tick < _tick || w.Tick - _tick > 30) { _of = n; _tick = w.Tick - 12; } var eyes = w.Hunter.Eyes;
        for (; _tick < w.Tick; _tick++)
        {
            _woke = n.Doubt > .26f || n.Asks ? _woke + 1 : 0;
            foreach (var a in n.All)
            {
                if (a.Lifts < -5) continue; if (a.Kind == Parade.Kind.Lamp)
                {
                    if (!_lamps.TryGetValue(a.Seed, out var lamp)) _lamps[a.Seed] = lamp = (new(), new()); float sways = .05f * Sin(a.Went / Parade.Pace * 60 / Parade.Beat * Tau * .5f + a.Seed);
                    var hook = a.Feet + new Vector3(0, 1.42f + .34f * a.Lifts - .55f * a.Bows + .06f * (a.Seed % 3) - (n.Row == 3 ? .74f : 0) + Abs(sways) * .5f, 0) + a.Ahead * sways * 1.6f; if (n.Row == 7) { float stands = Ground.Height(a.Feet.X, a.Feet.Z); lamp.Motion.Tick(hook with { Y = float.Lerp(hook.Y, stands + .50f, a.Fell) }, a.Ahead, a.Act == "" ? "dark" : a.Act, a.Since, eyes, stands); continue; } lamp.Motion.Tick(hook, a.Ahead, a.Stares ? "still" : "carried", a.Stares ? _woke : 0, a.Stares ? eyes : hook + a.Ahead * 4, -99);
                }
                else if (a.Kind == Parade.Kind.Kappa) { _pond.Tick(a.Feet, a.Ahead, n.Row == 7 && a.Act != "" ? a.Act : a.Nods > 0 ? "bow" : "stand", n.Row == 7 && a.Act != "" ? a.Since : a.Nods > 0 ? a.Nods : (int)(w.Tick % 300), a.Stares ? eyes : a.Feet + a.Ahead * 5 + new Vector3(0, .9f, 0), p => Ground.Height(p.X, p.Z)); _wet.Tick(_pond.Now); }
            }
        }
    }

    private void Show(ProjectGame w, Parade.Now n, Canvas canvas)
    {
        Moves(w, n); Beheld.Draw(canvas, w); _ranks.Clear(); var kasa = new List<Instance>(); var balls = new List<Instance>(); var baskets = new List<Instance>();
        foreach (var a in n.All)
        {
            if (a.Lifts < -5 || a.Fell >= 1 && a.Kind is Parade.Kind.Kappa) continue; float fell = float.Lerp(a.FellBefore, a.Fell, canvas.Blend); var feet = canvas.Between(a.Before, a.Feet); if (!canvas.Sees(feet + new Vector3(0, 1.2f, 0), 2.6f, 90)) continue; float looks = float.Lerp(a.LooksBefore, a.Looks, canvas.Blend), went = float.Lerp(a.WentBefore, a.Went, canvas.Blend), lifts = float.Lerp(a.LiftsBefore, a.Lifts, canvas.Blend), bows = float.Lerp(a.BowsBefore, a.Bows, canvas.Blend), go = Math.Clamp(n.V / Parade.Pace, 0, 1);
            switch (a.Kind)
            {
                case Parade.Kind.Lamp: if (_lamps.TryGetValue(a.Seed, out var lamp)) {
                    lamp.Shape.Draw(canvas, lamp.Motion.Before, lamp.Motion.Now, .37f, false, .92f, light: false, bright: 4.5f); float beat = Skies.Candle.Flicker(canvas.Time + a.Seed * 3.7f); var fire = canvas.Between(lamp.Motion.Before.Fire, lamp.Motion.Now.Fire);
                    canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, -.05f, 0), new Vector3(1, .47f, .16f) * (n.Row == 3 ? 1.2f : 1.9f) * beat * lamp.Motion.Now.Flame, 11) with { Scatter = .7f, Layers = LocalLight.AllLayers & ~LanternShape.Own });
                } break;
                case Parade.Kind.Kappa: _wet.Draw(canvas.Scene, canvas.Eye, _pond.Before, _pond.Now, canvas.Blend, 1); break;
                case Parade.Kind.Armour when n.Row == 7: { var (level, reach) = Round.Of(n, a)?.Point ?? default; var aim = Vector3.Normalize(a.Ahead + new Vector3(0, .06f, 0)); _ranks.Add(new(feet, a.Ahead, 1 - fell, level, reach, .04f + .55f * bows + .5f * fell, 0, go > .02f ? went * 4.6f + .01f : 0, aim), a.Seed % 4 == 0 ? 1 : -1, a.Seed, Bears.Spear, false, Ground.Height(feet.X, feet.Z), RankShape.Seen(Vector3.Distance(canvas.Eye, feet))); break; }
                case Parade.Kind.Armour:
                    // Their spears stand upright, and only the hat turns.
                    var to = Vector3.Normalize(Vector3.Lerp(a.Ahead, Vector3.Normalize((canvas.Eye - feet) with { Y = 0 }), looks)); _ranks.Add(new(feet, a.Ahead, 1, 0, 0, .04f + .55f * bows, .03f * Sin(went * 3), go > .02f ? went * 4.6f + .01f : 0, to), a.Seed % 4 == 0 ? 1 : -1, a.Seed, Bears.Spear, false, Ground.Height(feet.X, feet.Z), RankShape.Seen(Vector3.Distance(canvas.Eye, feet))); break;
                case Parade.Kind.Kasa: Umbrella(canvas, a, feet, looks, lifts, bows, kasa, balls, fell); break;
                case Parade.Kind.Person when Beheld.Cape(w, a): Remains.Goes(w, canvas, feet - new Vector3(0, fell * 1.1f, 0), a.Ahead, went, looks); break;
                case Parade.Kind.Person: if (fell < 1) Folk.People.Draw(canvas, new(a.Id, feet - new Vector3(0, 1.45f * fell, 0), a.Ahead, null, Bow: .05f + .6f * bows + .3f * fell, Headless: true, Holds: n.Row is 4 or 6 && a.Took < .05f, Takes: a.Takes, Took: a.Took)); if (!Folk.People.Has(a.Id)) break;
                    // Under the basket is nobody. It turns round all by itself, as far as it has to, and the shoulders go on.
                    float tall = a.Id.StartsWith("monk") ? 1 : .95f, nods = .05f * Sin(went / Parade.Pace * 60 / Parade.Beat * Tau); baskets.Add(new(Matrix4x4.CreateRotationX(.06f + nods * go + .10f * looks + .5f * bows) * Matrix4x4.CreateRotationY(Atan2(a.Ahead.X, a.Ahead.Z) + looks * Behind(canvas, feet, a.Ahead)) * Matrix4x4.CreateRotationX(1.75f * fell * fell) * Matrix4x4.CreateRotationY(a.Seed * fell) * Matrix4x4.CreateTranslation(feet + new Vector3(0, float.Lerp((1.31f - .16f * bows) * tall, .15f, fell), 0) + a.Ahead * (.035f + .34f * bows + .25f * fell)), Vector4.One)); break;
                case Parade.Kind.Doll: Small(n, w, a, feet, went, looks, go, canvas); break;
                case Parade.Kind.Neck: Long(n, a, feet, canvas); break;
                case Parade.Kind.Wet: if (fell >= 1) break; feet.Y -= 1.5f * fell; Folk.People.Draw(canvas, new(a.Id, feet, a.Ahead, looks > .3f ? canvas.Eye : null, Bow: .22f + .2f * bows, Holds: true, Ragged: true, Years: .4f)); Arms(n, a, feet, went, canvas); break;
            }
        }
        if (w.Fact("dolls.coat") == "dog") Coat(w, canvas);
        _ranks.Show(canvas, "parade-men"); int k = 0; if (kasa.Count > 0) foreach (var mesh in Kasa.Value) canvas.Scene.Batches.Add(new(mesh, [.. kasa]) { Id = "parade-kasa" + k++ }); if (baskets.Count > 0) foreach (var mesh in Hood.Value) canvas.Scene.Batches.Add(new(mesh, [.. baskets]) { Id = "parade-hood" + k++ }); if (balls.Count > 0) canvas.Scene.Batches.Add(new(Eye, [.. balls]));
    }
    /// <summary>How far somebody has to turn the head to see the hunter, in radians to the left.</summary>
    private static float Behind(Canvas canvas, Vector3 feet, Vector3 ahead) { var to = canvas.Eye - feet; return IEEERemainder(Atan2(to.X, to.Z) - Atan2(ahead.X, ahead.Z), Tau); }

    // ---------------------------------------------------------------- those with the arms

    /// <summary>A wet sleeve along +Z, one long: closed over the shoulder, wide at its hem, and its lower edge hangs.</summary>
    private static readonly Homes.House Sleeve = new("parade-sleeve", (m, _, _) => { foreach (int face in (int[])[1, -1]) m.Sheet(Homes.Looks.Indigo, (w, v) =>
    {
        // Its hem has been wet for a long time: it hangs in tongues of different length, and frays between them.
        float u = face > 0 ? w : 1 - w, frays = MathF.Pow(v, 6) * (.10f * (Maker.Dice((int)(u * 60) % 60, 4405) - .6f) + .055f * Sin(u * Tau * 5 + 1) - .03f);
        float a = u * Tau, z = -.17f + 1.09f * v + frays, r = (.088f + .036f * v * v - (face < 0 ? .0035f : 0) + .010f * v * v * v * Sin(u * Tau * 11)) * Sqrt(Min(1, v * 9 + .001f)) * (1 + .07f * Sin(a * 5 + v * 4) * v + .04f * Sin(a * 9 - v * 9)); return new(Cos(a) * r, Sin(a) * r - .05f * v * v * Max(0, -Sin(a)), z);
    }, 60, 16, Vector3.UnitY, (u, v) => new(u * .7f, v * .45f)); }, .4f);
    private readonly Dictionary<int, (Bone[] Bones, SkinPose Pose)> _arms = []; private static readonly float[] Slack = Blade.Curls.Of("loose"), Spread = Blade.Curls.Of("flat"), Fist = Blade.Curls.Of("wring");
    /// <summary>Their arms are so long that the fingers drag along the road. One of them lies across the way: the palm is up, and it opens and closes.</summary>
    private void Arms(Parade.Now n, Parade.Walker a, Vector3 feet, float went, Canvas canvas)
    {
        var place = Matrix4x4.CreateRotationY(Atan2(a.Ahead.X, a.Ahead.Z)) * Matrix4x4.CreateTranslation(feet); float step = went / Parade.Pace * 60 / Parade.Beat * PI + a.Seed; bool bars = n.Row == 1 && n.Hand >= 0 && MathF.Abs(Parade.Waits[n.Hand] - a.Back) < .1f && a.Side < 0;
        for (int side = -1; side <= 1; side += 2)
        {
            // X points away from the body here, on both sides. One of the two arms is mirrored.
            var hangs = new Vector3(.25f, .26f + .03f * Sin(step + side), -.12f + .13f * Sin(step + side)); var turn = Limbs.Facing(new(0, -1, -.25f), new(1, 0, .15f)); var curl = Slack; float size = 1.30f; var shoulder = new Vector3(.125f, 1.245f, -.015f);
            if (side < 0 && bars)
            {
                float t = Mantis.Core.Easing.Smooth(float.Lerp(n.OutBefore, n.Out, canvas.Blend)), fist = Mantis.Core.Easing.Smooth(float.Lerp(n.FistBefore, n.Fist, canvas.Blend)), high = float.Lerp(n.LevelBefore, n.Level, canvas.Blend); var over = new Vector3(.93f, high + .012f * Sin(canvas.Time * 1.1f), .06f);
                hangs = Vector3.Lerp(hangs, over, t) + new Vector3(0, 0, .28f * Sin(t * PI)); turn = Quaternion.Slerp(turn, Limbs.Facing(new(1, .05f + .22f * fist, .04f), new(0, -1, .1f)), t); curl = new float[Blade.Curls.Size]; for (int i = 0; i < curl.Length; i++) curl[i] = float.Lerp(Slack[i], float.Lerp(Spread[i], Fist[i], fist), t);
            }
            if (side < 0 && a.Takes is { } wants && a.Took > 0)
            {
                Matrix4x4.Invert(place, out var into); var to = Vector3.Transform(wants, into) * new Vector3(-1, 1, 1) - shoulder; float far_ = to.Length(); to = shoulder + to / far_ * Min(far_, 1.45f); float t = Mantis.Core.Easing.Smooth(a.Took); hangs = Vector3.Lerp(hangs, to, t) + new Vector3(0, 0, .2f * Sin(t * PI)); turn = Quaternion.Slerp(turn, Limbs.Facing(Vector3.Normalize(to - shoulder), new(0, 1, .1f)), t);
            }
            int key = a.Seed * 2 + (side > 0 ? 1 : 0); if (!_arms.TryGetValue(key, out var arm)) _arms[key] = arm = ([.. Yokai.Drowned.Arm.Bones], Yokai.Drowned.Arm.CreatePose(SkinningMode.Gpu)); var flip = Matrix4x4.CreateScale(side, 1, 1);
            Yokai.Drowned.Bend(arm.Bones, hangs, turn, shoulder, curl, size); arm.Pose.SetLocal(arm.Bones); arm.Pose.AddTo(canvas.Scene, flip * place, new(a.Seed % 5, 1, 0, 0));
            // The sleeve ends above the elbow, because it was made for somebody with other arms.
            var top = arm.Bones[0]; var elbow = top.Translation + Vector3.Transform(arm.Bones[1].Translation * size, top.Rotation); var way = elbow - top.Translation; float far = way.Length(); way /= far; var back = Vector3.Normalize(new Vector3(0, .2f, -1) - way * Vector3.Dot(new(0, .2f, -1), way));
            Sleeve.Draw(canvas, Matrix4x4.CreateScale(1, 1, far * 1.02f) * Matrix4x4.CreateWorld(top.Translation, -way, back) * flip * place, moves: true, light: .30f);
        }
        if (bars && n.Gave == "open" || n.Gave != "" && a.Seed == 23) { var dip = Matrix4x4.CreateRotationZ(2.6f + .5f * Sin(canvas.Time * 2.2f)) * Matrix4x4.CreateTranslation(-.34f, .32f, .1f) * place; if (n.Gave == "open") Coast.Pier.Open.Draw(canvas, dip, moves: true); else Coast.Pier.Whole.Draw(canvas, dip, moves: true); }
    }

    // ---------------------------------------------------------------- the small ones

    private static readonly Homes.House[] Bags = [.. Enumerable.Range(0, 6).Select(i => new Homes.House("parade-doll" + i, (m, _, _) => White.Doll.Make(m, i * 3 + 1, .15f + .13f * i, i % 3 == 0, false, 1), .4f))], Heads = [.. Enumerable.Range(0, 3).Select(i => new Homes.House("parade-head" + i, (m, _, _) => { m.At = Matrix4x4.CreateTranslation(0, -White.Doll.Neck, 0) * m.At; White.Doll.Head(m, i * 2 + 1, .2f + .2f * i, fine: true); }, .3f))];
    private static readonly Homes.House Jacket = new("parade-coat", (m, _, _) => White.Doll.Coat(m), .4f);
    /// <summary>They have no legs. They rock from one side of the bag to the other, and in this way they come along quite well. When they look, the head goes round as far as it likes.</summary>
    private static void Small(Parade.Now n, ProjectGame w, Parade.Walker a, Vector3 feet, float went, float looks, float go, Canvas canvas)
    {
        float fell = float.Lerp(a.FellBefore, a.Fell, canvas.Blend), size = 1.72f + .32f * Maker.Dice(a.Seed, 4410), step = went / Parade.Pace * 60 / 14 * PI + a.Seed * .4f, rock = .19f * Sin(step) * go; var sees = n.Pull > .45f || n.Calls > 0 && n.Calls < 60 ? w.Dog.Feet : canvas.Eye; float turns = n.Pull > .45f ? Max(looks, Math.Clamp((n.Pull - .45f) * 4, 0, 1)) : looks;
        var to = sees - feet; float yaw = Atan2(a.Ahead.X, a.Ahead.Z), round = IEEERemainder(Atan2(to.X, to.Z) - yaw, Tau) * turns, up = Atan2(to.Y - .5f, Max(.3f, Sqrt(to.X * to.X + to.Z * to.Z))) * turns;
        var place = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(.05f) * Matrix4x4.CreateRotationZ(rock + 1.45f * fell) * Matrix4x4.CreateRotationY(yaw + .16f * Cos(step) * go) * Matrix4x4.CreateTranslation(feet + new Vector3(0, .012f + .10f * Abs(rock) + a.Lifts + .20f * fell, 0)); Bags[a.Seed % 6].Draw(canvas, place, moves: true, copy: a.Seed);
        Heads[a.Seed % 3].Draw(canvas, Matrix4x4.CreateRotationX(.08f - Math.Clamp(up, -.3f, .75f)) * Matrix4x4.CreateRotationZ(-rock * .6f) * Matrix4x4.CreateRotationY(round) * Matrix4x4.CreateTranslation(0, White.Doll.Neck, 0) * place, moves: true, copy: a.Seed);
    }
    /// <summary>The small coat on the back of the dog: its collar at the neck, open below.</summary>
    private static void Coat(ProjectGame w, Canvas canvas)
    {
        var dog = w.Dog; var moved = canvas.Between(dog.Before, dog.Feet) - dog.Feet; Vector3 neck = dog.Motion.Point(Hounds.DogBody.Neck), loin = dog.Motion.Point(Hounds.DogBody.Loin); var along = Vector3.Normalize(neck - loin); var down = Vector3.Normalize(-Vector3.UnitY + along * along.Y); var side = Vector3.Cross(along, down); float size = 1.55f;
        var turn = new Matrix4x4(side.X, side.Y, side.Z, 0, along.X, along.Y, along.Z, 0, down.X, down.Y, down.Z, 0, 0, 0, 0, 1); Jacket.Draw(canvas, Matrix4x4.CreateScale(size) * turn * Matrix4x4.CreateTranslation(neck + moved - along * .246f * size), moves: true);
    }

    // ---------------------------------------------------------------- her with the neck

    /// <summary>Her body walks along with the others, small steps, the hands folded. The neck goes up out of the collar, and where the head is, is another matter.</summary>
    private void Long(Parade.Now n, Parade.Walker a, Vector3 feet, Canvas canvas)
    {
        // At first she is a woman with her back to you.
        bool out_ = Parade.Out(n); Folk.People.Draw(canvas, new(a.Id, feet, a.Ahead, null, Bow: .04f, Headless: out_, Holds: true)); if (!out_ || !Folk.People.Has(a.Id)) return;
        var head = canvas.Between(n.HeadBefore, n.Head) + new Vector3(0, .05f * Sin(canvas.Time * 1.3f), 0); var collar = feet + new Vector3(0, 1.385f, 0) + a.Ahead * .015f; var look = Vector3.Normalize(n.Sees - head); var way = new List<Vector3> { collar - new Vector3(0, .22f, 0), collar - new Vector3(0, .05f, 0) };
        float far = Vector3.Distance(collar, head); var up = collar + new Vector3(0, .10f + .34f * Min(1.6f, far * .5f), 0); var down = head - look * (.35f + .10f * far) + new Vector3(0, -.10f + .12f * far, 0); var side = Exact.Right(a.Ahead);
        for (int i = 1; i <= 7; i++) { float t = i / 8f, s = 1 - t; var p = collar * (s * s * s) + up * (3 * s * s * t) + down * (3 * s * t * t) + head * (t * t * t); way.Add(p + side * (.13f * far * Sin(t * Tau) * Sin(canvas.Time * .5f + a.Seed))); }
        way.Add(head); var crown = Vector3.Normalize(Vector3.UnitY - look * Vector3.Dot(Vector3.UnitY, look) + new Vector3(0, .25f, 0)); if (far < .9f) way.RemoveRange(2, 7);
        _neck.Draw(canvas, way, crown, look, [], 1, 1); LongNeckShow.Head(canvas, _neck.Top, true, n.In || n.Asks, true);
    }

    /// <summary>The basket that begging monks once wore over the whole head, with a window in front. Its rim is at 0.</summary>
    private static readonly Lazy<Mesh[]> Hood = new(() =>
    {
        var m = new Maker(); var woven = new Maker(); Things.Basket(woven, .158f, .44f, Looks.Straw); m.Join(woven, Matrix4x4.CreateRotationX(PI) * Matrix4x4.CreateTranslation(0, .45f, 0));
        // Dark inside, so that nothing is seen through it, and that is also all that is in it.
        m.Sheet(Looks.Smoked, (u, v) => { var (s, c) = SinCos(u * Tau); float r = .146f * (.72f + .28f * Cos(v * PI / 2)) * Min(1, (1 - v) * 12); return new(s * r, .01f + .425f * v, c * r); }, 32, 10, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(.10f, .08f, .06f, 1));
        m.Box(Looks.Smoked, new(.135f, .060f, .012f), Matrix4x4.CreateRotationX(-.10f) * Matrix4x4.CreateTranslation(0, .225f, .143f), new(.03f, .02f, .02f)); for (int i = 0; i < 6; i++) m.Tube(Looks.Straw, [new(-.052f + .021f * i, .192f, .153f), new(-.052f + .021f * i, .258f, .149f)], _ => .0035f, new(.7f, .6f, .45f), 5);
        return m.Less(.55f).Done();
    });

    // ---------------------------------------------------------------- the umbrellas

    private static readonly Lazy<Mesh[]> Kasa = new(() => { var m = new Maker(); Build(m, new(.27f, .060f, .032f), new(2.4f, 8.0f, 12f)); return m.Done(); }), Blue = new(() => { var m = new Maker(); Build(m, new(.045f, .085f, .165f), new(11f, 5.6f, 2.5f)); return m.Done(); });
    private const int Ribs = 22; private const float Tip = 1.52f, Hem = .50f;
    // It is half open. The paper hangs between the ribs, and the hem has seen better years.
    private static Vector3 Cloth(float a, float down, float off = 0)
    {
        float rib = Abs(Sin(a * Ribs / 2)), r = (.018f + .30f * Pow(down, .82f)) * (1 - .10f * (1 - rib) * down) + off, tear = down > .9f ? .035f * Maker.Dice((int)(a / Tau * Ribs * 3), 4401) : 0; var (s, c) = SinCos(a); return new(s * r, Tip - (Tip - Hem) * down + tear, c * r);
    }
    private static void Build(Maker m, Vector3 oiled, Vector3 band)
    {
        static float Old(float a, float d) => .72f + .28f * Maker.Dice((int)(a * 7) * 31 + (int)(d * 9), 4402);
        m.Sheet(Looks.Paper, (u, v) => Cloth(u * Tau, v), Ribs * 6, 14, Vector3.UnitY, (u, v) => new(u * 1.6f, v), (u, v) => new(oiled * Old(u * Tau, v) * (v is > .80f and < .90f ? band : Vector3.One), 1), (u, v, p) => Vector3.Normalize(new(p.X, .25f, p.Z)));
        m.Sheet(Looks.Paper, (u, v) => Cloth((1 - u) * Tau, v, -.006f), Ribs * 4, 8, -Vector3.UnitY, (u, v) => new(u * 1.6f, v), (_, _) => new(.18f, .10f, .06f, 1), (u, v, p) => -Vector3.Normalize(new(p.X, .25f, p.Z)));
        for (int i = 0; i < Ribs; i++) { float a = i * Tau / Ribs; m.Tube(Looks.Cane, [Cloth(a, .02f, .003f), Cloth(a, .35f, .004f), Cloth(a, .7f, .004f), Cloth(a, 1.02f, .003f)], _ => .0042f, null, 5); }
        m.Tube(Looks.Smoked, [new(0, Tip - .05f, 0), new(0, Tip + .02f, 0), new(0, Tip + .07f, 0)], t => .024f - .012f * t, new(.3f, .3f, .3f), 12, null, 0, true); for (int i = 0; i < 9; i++) m.Tube(Looks.Rope, [new(0, Tip - .06f, 0), new(.03f * Sin(i), Tip - .10f, .03f * Cos(i)), new(.045f * Sin(i), Tip - .19f, .045f * Cos(i))], _ => .003f, null, 4);
        // Where a handle would be there is a leg, thin, with a knee, and at its end a sandal.
        var flesh = new Vector3(.72f, .50f, .36f); m.Tube(Looks.Clay, [new(0, .78f, -.02f), new(0, .55f, .02f), new(0, .40f, .055f), new(0, .33f, .05f), new(0, .20f, .005f), new(0, .11f, -.012f), new(0, .075f, -.01f)], t => t < .5f ? .062f - .034f * t : .046f - .020f * (t - .5f) * 2 + .011f * Exp(-Pow((t - .66f) / .10f, 2)), flesh, 16);
        m.Slab(Looks.Clay, new(0, .078f, .045f), new(.078f, .042f, .19f), 0, flesh, 3); for (int i = 0; i < 5; i++) m.Slab(Looks.Clay, new(-.030f + .015f * i, .071f, .145f - .010f * Abs(i - 1)), new(.014f, .020f, .032f), 0, flesh, 2.5f);
        // One hem of paper is torn into a mouth, and out of it hangs what an umbrella has no use for.
        m.Sheet(Looks.Clay, (u, v) => { var p = Cloth((u - .5f) * .70f, .60f + .10f * v, .008f - .02f * Sin(v * PI)); return p + new Vector3(0, -.035f * Sin(u * PI), 0); }, 16, 6, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(.03f, .008f, .008f, 1));
        m.Sheet(Looks.Clay, (u, v) => { var from = Cloth(.05f, .66f, .006f); return from + new Vector3((u - .5f) * (.085f - .03f * v) + .03f * Sin(v * 5), -.34f * v * v - .05f * v, .16f * Sin(v * 2.4f) + .012f * Cos((u - .5f) * PI)); }, 6, 18, Vector3.UnitZ, (u, v) => new(u * .2f, v * .4f), (u, v) => new Vector4(.62f, .10f, .085f, 1) * (.75f + .25f * Abs(u - .5f) * 2)); 
        m.Sheet(Looks.Clay, (u, v) => { var from = Cloth(.05f, .66f, .002f); return from + new Vector3((.5f - u) * (.085f - .03f * v) + .03f * Sin(v * 5), -.34f * v * v - .05f * v, .16f * Sin(v * 2.4f) - .010f); }, 6, 18, -Vector3.UnitZ, (u, v) => new(u * .2f, v * .4f), (_, _) => new(.40f, .06f, .05f, 1));
        // The lid of its one eye.
        for (int s = -1; s <= 1; s += 2) { int up = s; m.Sheet(Looks.Clay, (u, v) => { float x = (u - .5f) * 2; var at = Cloth(0, .36f, .012f) + new Vector3(0, 0, .0f); float open = .050f * (1 - x * x); return at + new Vector3(x * .098f, up * (open + v * .030f), .030f * (1 - x * x) * (1 - v) - .020f * Abs(x)); }, 16, 4, Vector3.UnitZ, (u, v) => new(u * .3f, v * .1f), (_, v) => new(oiled * (1.1f - .4f * v), 1)); }
    }
    private static readonly Mesh Eye = Ball();
    private static Mesh Ball()
    {
        // White, a ring of amber and a black slit, all in the colours of its points.
        var from = Solid.Sphere(1, 48, 32).Mesh; var to = new Vertex[from.Vertices.Length]; for (int i = 0; i < to.Length; i++) { var v = from.Vertices[i]; float off = Sqrt(v.Position.X * v.Position.X + v.Position.Y * v.Position.Y); bool front = v.Position.Z > 0; to[i] = v with { Color = front && off < .20f ? new(.004f, .003f, .003f, 1) : front && off < .50f ? new(.52f, .25f, .03f, 1) : front && off < .56f ? new(.05f, .02f, .01f, 1) : new(.72f, .66f, .54f, 1) }; }
        return new(to, from.Indices) { Material = new PbrMaterial(Vector4.One, 0, .12f) };
    }

    private static void Umbrella(Canvas canvas, Parade.Walker a, Vector3 feet, float looks, float lifts, float bows, List<Instance> kasa, List<Instance> balls, float fell = 0, bool shoe = true)
    {
        // It bends its knee before it jumps, and the paper opens a little while it falls. When all the others stand it has to keep its balance.
        float t = canvas.Time, press = lifts < .02f ? 1 : 1 + .10f * lifts, wide = 1 / Sqrt(press) + .12f * lifts, still = 1 - Math.Clamp(lifts * 8, 0, 1), turn = Atan2(a.Ahead.X, a.Ahead.Z) + looks * Behind(canvas, feet, a.Ahead);
        var lean = Matrix4x4.CreateRotationX(.10f + .55f * bows + .05f * still * Sin(t * 1.9f + a.Seed)) * Matrix4x4.CreateRotationZ(.07f * still * Sin(t * 1.3f + a.Seed * 2)); var place = Matrix4x4.CreateScale(wide, press, wide) * lean * Matrix4x4.CreateRotationX(1.42f * fell) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(feet + new Vector3(0, lifts + .20f * fell, 0)); kasa.Add(new(place, Vector4.One));
        if (shoe) canvas.Scene.Batches.Add(new(Geta.Mesh, [new(Matrix4x4.CreateScale(1.05f, 1, 1) * Matrix4x4.CreateRotationY(PI) * Matrix4x4.CreateTranslation(0, .0f, .045f) * place, new(0, .4f, 0, 0))]) { Passes = RenderPass.Both });
        var at = Cloth(0, .36f, -.012f); Matrix4x4.Invert(place, out var back); var to = Vector3.Transform(canvas.Eye, back) - at; var gaze = looks > .1f ? Vector3.Normalize(to) : new Vector3(.12f * Sin(t * .8f + a.Seed), -.1f, 1); float left = Math.Clamp(Atan2(gaze.X, gaze.Z), -.6f, .6f), high = Math.Clamp(gaze.Y, -.5f, .5f);
        float blink = 1; float w = (t + a.Seed * 1.7f) % 4.7f; if (w < .16f || fell > .5f) blink = .12f; balls.Add(new(Matrix4x4.CreateScale(.066f, .066f * blink, .060f) * Matrix4x4.CreateRotationX(-high) * Matrix4x4.CreateRotationY(left) * Matrix4x4.CreateTranslation(at) * place, Vector4.One));
    }

    /// <summary>One by itself, in blue: where it stands, how high it is in its jump, and whether it still has its sandal. Its shape is made beside the game.</summary>
    internal static void Alone(Canvas canvas, Vector3 feet, Vector3 ahead, float looks, float lifts, float bows, bool shoe)
    {
        if (!Blue.IsValueCreated && MantisProject.Show.Stage == null) return; var kasa = new List<Instance>(); var balls = new List<Instance>(); Umbrella(canvas, new Parade.Walker(Parade.Kind.Kasa, 0, 0, 5) { Ahead = ahead }, feet, looks, lifts, bows, kasa, balls, 0, shoe); int k = 0;
        foreach (var mesh in Blue.Value) canvas.Scene.Batches.Add(new(mesh, [.. kasa]) { Id = "blue-kasa" + k++ }); canvas.Scene.Batches.Add(new(Eye, [.. balls]));
    }
    internal static void MakeBlue() => _ = Blue.Value;

    /// <summary>For the turntable: "show:kasa".</summary>
    public static void Shows()
    {
        // For the scroll: a child that holds a ball, and one leaf of a door that looks.
        MantisProject.Show.Add("warashi", canvas => { Folk.People.Draw(canvas, new("warashi", default, Vector3.Normalize(new(.25f, 0, 1)), null, Within: true, Barefoot: true)); Yokai.SilkHouse.Ball.Draw(canvas, Matrix4x4.CreateTranslation(new(.34f, .06f, .22f)), moves: true, copy: 1); });
        MantisProject.Show.Add("paper-leaf", Yokai.PaperPicture.Leaf);
        Umbrellas(); MantisProject.Show.Add("dolls", canvas =>
        {
            // Two from the front, two from behind, one from the side, as they pass by.
            for (int i = 0; i < 6; i++) { var at = Matrix4x4.CreateRotationY(((float[])[.2f, PI + .25f, -.5f, PI - .4f, 1.2f, 0])[i]) * Matrix4x4.CreateTranslation((i - 2.5f) * .34f, .9f, 0); Bags[i].Draw(canvas, at, moves: true, copy: i); Heads[i % 3].Draw(canvas, Matrix4x4.CreateTranslation(0, White.Doll.Neck, 0) * at, moves: true, copy: i); }
        });
    }
    private static void Umbrellas() => MantisProject.Show.Add("kasa", canvas => { var kasa = new List<Instance>(); var balls = new List<Instance>(); var a = new Parade.Walker(Parade.Kind.Kasa, 0, 0, 3); Umbrella(canvas, a, default, 0, 0, 0, kasa, balls); foreach (var mesh in Kasa.Value) canvas.Scene.Batches.Add(new(mesh, [.. kasa])); canvas.Scene.Batches.Add(new(Eye, [.. balls])); });
}
