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
        if (n.Row < 4)
        {
            Beacons.Draw(w, n, canvas); Bystanders.Draw(n, canvas);
            // The fog before them is blue, so that hats and lanterns stand before a cool ground, and the moon lies on their shoulders from one side.
            canvas.Lights.Add(LocalLight.Point(Parade.On(n.S + 11) + new Vector3(0, 15, 0), Parade.Hue(n.Row) * (n.Row > 0 ? 300 : 170), 34) with { Scatter = n.Row > 0 ? 0 : 1 });
            // Behind the first outlines the fog itself has the colour of the row. Its light lies under the road, so that nobody sees where it comes from.
            if (n.Row > 0) { float you = Parade.Find(canvas.Eye).S; foreach (var (ahead, side, much) in ((float, float, float)[])[(19, -5, .55f), (31, 5, 1), (46, -3, 1.5f)]) canvas.Lights.Add(LocalLight.Point(Parade.On(you + ahead, side) - new Vector3(0, 3.6f, 0), Parade.Hue(n.Row) * (300 * much), 24) with { Scatter = 1 }); }
            canvas.Lights.Add(LocalLight.Point(Parade.On(n.S - 3, -4.5f) + new Vector3(0, n.Row > 0 ? 8.5f : 5.2f, 0), new Vector3(.36f, .56f, 1) * 28, n.Row > 0 ? 15 : 13) with { Scatter = 0 });
        }
        else if (Parade.Wide(w) is > 0 and var clear)
        {
            // The same blue, over those who go ahead and over the road between them and you.
            float you = Parade.Find(w.Hunter.Feet).S; var ahead = n.Row == 4 ? Parade.On(Reading.File(n) + 3) : canvas.Eye + new Vector3(canvas.Front.X, 0, canvas.Front.Z) * 13;
            canvas.Lights.Add(LocalLight.Point(ahead + new Vector3(0, 15, 0), new Vector3(.16f, .34f, 1) * (400 * clear * Parade.Dark(w)), 36) with { Scatter = n.Row == 4 ? 0 : n.Row == 5 ? .28f : .7f });
            if (n.Row == 4) canvas.Lights.Add(LocalLight.Point(Parade.On(you + 7, -4) + new Vector3(0, 12, 0), new Vector3(.20f, .38f, 1) * (150 * clear), 28) with { Scatter = .6f });
        }
        Moves(w, n); Beheld.Draw(canvas, w); _ranks.Clear(); var kasa = new List<Instance>(); var balls = new List<Instance>(); var baskets = new List<Instance>();
        if (n.Row == 7) RoundEnds.Ready(); foreach (var a in n.All)
        {
            if (a.Lifts < -5 || a.Fell >= 1 && a.Kind is Parade.Kind.Kappa) continue; float fell = float.Lerp(a.FellBefore, a.Fell, canvas.Blend); var feet = canvas.Between(a.Before, a.Feet); if (!canvas.Sees(feet + new Vector3(0, 1.2f, 0), 2.6f, 90)) continue; float looks = MathF.Max(float.Lerp(a.LooksBefore, a.Looks, canvas.Blend), Peeks(n, a, canvas.Time)), went = float.Lerp(a.WentBefore, a.Went, canvas.Blend), lifts = float.Lerp(a.LiftsBefore, a.Lifts, canvas.Blend), bows = float.Lerp(a.BowsBefore, a.Bows, canvas.Blend), go = Math.Clamp(n.V / Parade.Pace, 0, 1);
            var shade = n.Row == 7 ? Round.Of(n, a) : null; int first = canvas.Scene.Batches.Count, of = kasa.Count, eyes = balls.Count, hoods = baskets.Count;
            switch (a.Kind)
            {
                case Parade.Kind.Lamp: if (_lamps.TryGetValue(a.Seed, out var lamp)) {
                    lamp.Shape.Draw(canvas, lamp.Motion.Before, lamp.Motion.Now, .37f, false, .92f, light: false, bright: 4.5f); float beat = Skies.Candle.Flicker(canvas.Time + a.Seed * 3.7f); var fire = canvas.Between(lamp.Motion.Before.Fire, lamp.Motion.Now.Fire);
                    canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, -.05f, 0), new Vector3(1, .47f, .16f) * (n.Row == 3 ? 1.7f : n.Row == 4 ? Reading.File(n) > 0 ? 2.4f : Reading.Bright(a) * (1 - .55f * Reading.Shines(n)) : 1.9f) * beat * lamp.Motion.Now.Flame, 11) with { Scatter = n.Row == 4 ? .07f : .26f, Layers = LocalLight.AllLayers & ~LanternShape.Own });
                } break;
                case Parade.Kind.Kappa: _wet.Draw(canvas.Scene, Steps(canvas.Eye, feet), _pond.Before, _pond.Now, canvas.Blend, 1); break;
                case Parade.Kind.Armour when n.Row == 7: { var (level, reach) = Round.Of(n, a)?.Point ?? default; var aim = Vector3.Normalize(a.Ahead + new Vector3(0, .06f, 0)); _ranks.Add(new RankPose(feet, a.Ahead, 1 - fell, level, reach, .04f + .55f * bows + .5f * fell, 0, go > .02f ? went * 4.6f + .01f : 0, aim).Gives(shade == null ? default : Blade.Give.Push(canvas, w, shade)), a.Seed % 4 == 0 ? 1 : -1, a.Seed, Bears.Spear, false, Ground.Height(feet.X, feet.Z), RankShape.Seen(Vector3.Distance(canvas.Eye, feet))); break; }
                case Parade.Kind.Armour:
                    // Their spears stand upright, and only the hat turns.
                    var to = Vector3.Normalize(Vector3.Lerp(a.Ahead, Vector3.Normalize((canvas.Eye - feet) with { Y = 0 }), looks)); _ranks.Add(new(feet, a.Ahead, 1, 0, 0, .04f + .55f * bows, .03f * Sin(went * 3), go > .02f ? went * 4.6f + .01f : 0, to), a.Seed % 4 == 0 ? 1 : -1, a.Seed, Bears.Spear, false, Ground.Height(feet.X, feet.Z), RankShape.Seen(Vector3.Distance(canvas.Eye, feet))); break;
                case Parade.Kind.Kasa: Umbrella(canvas, a, feet, looks, lifts, bows, kasa, balls, fell); break;
                case Parade.Kind.Person when Beheld.Cape(w, a): Remains.Goes(w, canvas, feet - new Vector3(0, 1.1f * RoundEnds.Drops(fell), 0), a.Ahead, went, looks); break;
                case Parade.Kind.Person: if (fell > 0) RoundEnds.Left(canvas, a, feet, fell); var hood = RoundEnds.Basket(fell); if (RoundEnds.Drops(fell) < 1) Folk.People.Draw(canvas, new(a.Id, feet - new Vector3(0, 1.45f * RoundEnds.Drops(fell), 0), a.Ahead, null, Bow: .05f + .6f * bows, Headless: true, Holds: n.Row is 4 or 6 && a.Took < .05f, Takes: a.Takes, Took: a.Took)); if (!Folk.People.Has(a.Id)) break;
                    // Under the basket is nobody. It turns round all by itself, as far as it has to, and the shoulders go on.
                    float tall = a.Id.StartsWith("monk") ? 1 : .95f, nods = .05f * Sin(went / Parade.Pace * 60 / Parade.Beat * Tau); baskets.Add(new(Matrix4x4.CreateScale(Hoods[a.Seed % 3]) * Matrix4x4.CreateRotationX(.06f + nods * go + .10f * looks + .5f * bows) * Matrix4x4.CreateRotationY(Atan2(a.Ahead.X, a.Ahead.Z) + looks * Behind(canvas, feet, a.Ahead)) * Matrix4x4.CreateRotationX(1.62f * hood.Tips) * Matrix4x4.CreateRotationY(a.Seed * hood.Tips) * Matrix4x4.CreateTranslation(feet + new Vector3(0, float.Lerp(.15f, (1.31f - .16f * bows) * tall, hood.High), 0) + a.Ahead * (.035f + .34f * bows + .50f * hood.Rolls)), Vector4.One)); break;
                case Parade.Kind.Doll: Small(n, w, a, feet, went, looks, go, canvas); break;
                case Parade.Kind.Neck: Long(n, a, feet, canvas); break;
                case Parade.Kind.Wet: if (fell > 0) RoundEnds.Left(canvas, a, feet, fell); if (RoundEnds.Drops(fell) >= 1) break; feet.Y -= 1.5f * RoundEnds.Drops(fell); Folk.People.Draw(canvas, new(a.Id, feet, a.Ahead, looks > .3f ? canvas.Eye : null, Bow: .22f + .2f * bows, Holds: true, Ragged: true, Years: .4f)); Arms(n, a, feet, went, canvas); break;
            }
            // In the last round they can be hit. Umbrellas, eyes and baskets are drawn all at once further below, so each gives way in its own list.
            if (shade != null && a.Kind != Parade.Kind.Armour && Blade.Give.Tilt(canvas, w, shade) is { } tilt) { Blade.Give.Sway(canvas, w, shade, first); foreach (var (list, from) in ((List<Instance>, int)[])[(kasa, of), (balls, eyes), (baskets, hoods)]) for (int i = from; i < list.Count; i++) list[i] = list[i] with { Model = list[i].Model * tilt }; }
        }
        if (w.Fact("dolls.coat") == "dog") Coat(w, canvas);
        _ranks.Show(canvas, "parade-men"); int k = 0; if (kasa.Count > 0) foreach (var mesh in Kasa.Value) canvas.Scene.Batches.Add(new(mesh, [.. kasa]) { Id = "parade-kasa" + k++ }); if (baskets.Count > 0) foreach (var mesh in Hood.Value) canvas.Scene.Batches.Add(new(mesh, [.. baskets]) { Id = "parade-hood" + k++ }); if (balls.Count > 0) canvas.Scene.Batches.Add(new(Eye, [.. balls]));
    }
    /// <summary>In the row nobody looks at one alone, so whoever comes from the pond is drawn as if one stood four steps away.</summary>
    private static Vector3 Steps(Vector3 eye, Vector3 feet) { var to = eye - feet; float far = to.Length(); return far is > 4.4f or < .01f ? eye : feet + to / far * 4.4f; }
    /// <summary>An umbrella cannot keep its eye to itself. Now and then one of them turns round for a moment while it jumps along, only to see who that is. It means nothing.</summary>
    private static float Peeks(Parade.Now n, Parade.Walker a, float t) { if (a.Kind != Parade.Kind.Kasa || n.Row > 3) return 0; float s = (t + a.Seed * 7.3f) % 24; return s > 4.2f ? 0 : Mantis.Core.Easing.Smooth(Math.Clamp(MathF.Min(s, 4.2f - s) / .7f, 0, 1)); }
    /// <summary>How far somebody has to turn the head to see the hunter, in radians to the left.</summary>
    private static float Behind(Canvas canvas, Vector3 feet, Vector3 ahead) { var to = canvas.Eye - feet; return IEEERemainder(Atan2(to.X, to.Z) - Atan2(ahead.X, ahead.Z), Tau); }

    // ---------------------------------------------------------------- those with the arms

    /// <summary>A wet sleeve along +Z, one long: closed over the shoulder, wide at its hem, and its lower edge hangs.</summary>
    private static readonly Homes.House Sleeve = new("parade-sleeve", (m, _, _) => { foreach (int face in (int[])[1, -1]) m.Sheet(Homes.Looks.Indigo, (w, v) =>
    {
        // Its hem has been wet for a long time: it hangs in tongues of different length, and frays between them.
        float u = face > 0 ? w : 1 - w, frays = MathF.Pow(v, 6) * (.10f * (Maker.Dice((int)(u * 60) % 60, 4405) - .6f) + .055f * Sin(u * Tau * 5 + 1) - .03f);
        float a = u * Tau, z = -.17f + 1.09f * v + frays, r = (.088f + .036f * v * v - (face < 0 ? .0035f : 0) + .010f * v * v * v * Sin(u * Tau * 11)) * Sqrt(Min(1, v * 9 + .001f)) * (1 + .07f * Sin(a * 5 + v * 4) * v + .04f * Sin(a * 9 - v * 9)); return new(Cos(a) * r, Sin(a) * r - .05f * v * v * Max(0, -Sin(a)), z);
    }, 60, 16, Vector3.UnitY, (u, v) => new(u * .7f, v * .45f), (u, v) => new((v > .80f + .05f * Sin(u * Tau * 5 + 1) ? new Vector3(4.2f, 4.6f, 4.0f) : new Vector3(1.7f, 2.3f, 2.5f)) * (.85f + .3f * Maker.Dice((int)(u * 9), 4420)), 1)); }, .4f);
    private readonly Dictionary<int, (Bone[] Bones, SkinPose Pose)> _arms = []; private static readonly float[] Slack = Blade.Curls.Of("loose"), Spread = Blade.Curls.Of("flat"), Fist = Blade.Curls.Of("wring");
    /// <summary>Their arms are so long that the fingers drag along the road. One of them lies across the way: the palm is up, and it opens and closes.</summary>
    private void Arms(Parade.Now n, Parade.Walker a, Vector3 feet, float went, Canvas canvas)
    {
        var place = Matrix4x4.CreateRotationY(Atan2(a.Ahead.X, a.Ahead.Z)) * Matrix4x4.CreateTranslation(feet); float step = went / Parade.Pace * 60 / Parade.Beat * PI + a.Seed; bool bars = n.Row == 1 && n.Hand >= 0 && MathF.Abs(Parade.Waits[n.Hand] - a.Back) < .1f && a.Side < 0;
        for (int side = -1; side <= 1; side += 2)
        {
            // X points away from the body here, on both sides. One of the two arms is mirrored.
            var hangs = new Vector3(.25f, .26f + .03f * Sin(step + side), -.12f + .13f * Sin(step + side)); var turn = Limbs.Facing(new(0, -1, -.25f), new(1, 0, .15f)); var curl = Slack; float size = 1.42f; var shoulder = new Vector3(.125f, 1.245f, -.015f);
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

    private static readonly Homes.House[] Bags = [.. Enumerable.Range(0, 6).Select(i => new Homes.House("parade-doll" + i, (m, _, _) => White.Doll.Make(m, i * 3 + 1, .08f + .05f * i, i % 3 == 0, false, 1), .4f))], Heads = [.. Enumerable.Range(0, 3).Select(i => new Homes.House("parade-head" + i, (m, _, _) => { m.At = Matrix4x4.CreateTranslation(0, -White.Doll.Neck, 0) * m.At; White.Doll.Head(m, i * 2 + 1, .2f + .2f * i, fine: true); }, .3f))];
    private static readonly Homes.House Jacket = new("parade-coat", (m, _, _) => White.Doll.Coat(m), .4f);
    /// <summary>They have no legs. They rock from one side of the bag to the other, and in this way they come along quite well. When they look, the head goes round as far as it likes.</summary>
    private static void Small(Parade.Now n, ProjectGame w, Parade.Walker a, Vector3 feet, float went, float looks, float go, Canvas canvas)
    {
        var (fell, last) = RoundEnds.Doll(float.Lerp(a.FellBefore, a.Fell, canvas.Blend)); float size = 1.60f + .62f * Maker.Dice(a.Seed, 4410), step = went / Parade.Pace * 60 / 14 * PI + a.Seed * .4f, rock = .19f * Sin(step) * go; var sees = n.Pull > .45f || n.Calls > 0 && n.Calls < 60 ? w.Dog.Feet : canvas.Eye; float turns = n.Pull > .45f ? Max(looks, Math.Clamp((n.Pull - .45f) * 4, 0, 1)) : Max(looks, last);
        var to = sees - feet; float yaw = Atan2(a.Ahead.X, a.Ahead.Z), round = IEEERemainder(Atan2(to.X, to.Z) - yaw, Tau) * turns, up = Atan2(to.Y - .5f, Max(.3f, Sqrt(to.X * to.X + to.Z * to.Z))) * turns;
        var place = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(.05f) * Matrix4x4.CreateRotationZ(rock + 1.45f * fell) * Matrix4x4.CreateRotationY(yaw + .16f * Cos(step) * go) * Matrix4x4.CreateTranslation(feet + new Vector3(0, .012f + .10f * Abs(rock) + a.Lifts + .20f * Abs(Sin(fell)), 0)); Bags[a.Seed % 6].Draw(canvas, place, moves: true, copy: a.Seed);
        Heads[a.Seed % 3].Draw(canvas, Matrix4x4.CreateScale(1.30f) * Matrix4x4.CreateRotationX(.08f - Math.Clamp(up, -.3f, .75f)) * Matrix4x4.CreateRotationZ(-rock * .6f) * Matrix4x4.CreateRotationY(round) * Matrix4x4.CreateTranslation(0, White.Doll.Neck, 0) * place, moves: true, copy: a.Seed);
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
        for (int i = 1; i <= 7; i++) { float t = i / 8f, s = 1 - t; var p = collar * (s * s * s) + up * (3 * s * s * t) + down * (3 * s * t * t) + head * (t * t * t); way.Add(p + side * (.24f * far * Sin(t * Tau) * (.55f + .45f * Sin(canvas.Time * .5f + a.Seed)))); }
        way.Add(head); var crown = Vector3.Normalize(Vector3.UnitY - look * Vector3.Dot(Vector3.UnitY, look) + new Vector3(0, .25f, 0)); if (far < .9f) way.RemoveRange(2, 7);
        _neck.Draw(canvas, way, crown, look, [], 1, 1); LongNeckShow.Head(canvas, _neck.Top, true, n.In || n.Asks, true);
    }

    // No two of them wear the same: one is plain, one low and broad, one tall.
    private static readonly Vector3[] Hoods = [new(1.02f), new(1.18f, .86f, 1.18f), new(.94f, 1.26f, .94f)];
    /// <summary>The basket that begging monks once wore over the whole head, with a window in front. Its rim is at 0.</summary>
    private static readonly Lazy<Mesh[]> Hood = new(() =>
    {
        // A bell of broad flat strips, over and under. It is wide below and leans a little back, and the rim is a thick roll.
        var m = new Maker(); const int Round = 14, Rows = 8; static float Wide(float y) => y > 1 ? 0 : (.128f + .070f * Pow(1 - y, 2.2f)) * Pow(1 - Pow(y, 7), .5f);
        static Vector3 Bell(float a, float y, float off) { var (s, c) = SinCos(a); float r = Wide(y) + off; return new(s * r, .47f * y, c * r - .035f * y * y); }
        for (int i = 0; i < Round * Rows; i++)
        {
            int col = i % Round, row = i / Round; bool over = (col + row) % 2 == 0; float a0 = col * Tau / Round, y0 = row / (float)Rows, tone = .82f + .36f * Maker.Dice(i, 4415);
            m.Sheet(Looks.Straw, (u, v) => { float across = over ? u : v, out_ = .020f * Sin(PI * (over ? v : u)) + (over ? .003f : 0) - .004f * Pow(Abs(across * 2 - 1), 4); return Bell(a0 + (u * 1.04f - .02f) * Tau / Round, Min(.999f, y0 + (v * 1.04f - .02f) / Rows), out_); }, 4, 4, Vector3.UnitY, (u, v) => over ? new(v * .1f, u * .1f) : new(u * .1f, v * .1f), (u, v) => new(new Vector3(.95f, .78f, .48f) * tone * (over ? 1.05f : .74f), 1), (u, v, q) => { var (s, c) = SinCos(a0 + u * Tau / Round); float up = .15f + 1.4f * Pow(y0 + v / Rows, 5) + (over ? .5f * (v - .5f) : 0); return Vector3.Normalize(new Vector3(s, up, c) + (over ? default : new Vector3(c, 0, -s) * .5f * (u - .5f) * 2)); });
        }
        var rim = new Vector3[29]; for (int i = 0; i <= 28; i++) rim[i] = Bell(i * Tau / 28, .004f, .004f); m.Tube(Looks.Straw, rim, _ => .015f, new(.80f, .62f, .36f), 6);
        // Dark inside, so that nothing is seen through it, and that is also all that is in it.
        m.Sheet(Looks.Smoked, (u, v) => { var (s, c) = SinCos(u * Tau); float r = Max(0, Wide(v * .97f) - .014f); return new(s * r, .01f + .44f * v, c * r - .035f * v * v); }, 20, 8, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(.10f, .08f, .06f, 1));
        m.Box(Looks.Smoked, new(.150f, .075f, .020f), Matrix4x4.CreateRotationX(-.06f) * Matrix4x4.CreateTranslation(0, .235f, .150f), new(.03f, .02f, .02f)); for (int i = 0; i < 4; i++) m.Tube(Looks.Straw, [new(-.054f + .036f * i, .190f, .168f), new(-.054f + .036f * i, .282f, .162f)], _ => .0065f, new(.7f, .6f, .45f), 5);
        return m.Done();
    });

    // ---------------------------------------------------------------- the umbrellas

    private static readonly Lazy<Mesh[]> Kasa = new(() => { var m = new Maker(); Build(m, new(.36f, .032f, .018f), new(2.2f, 21, 27)); return m.Done(); }), Blue = new(() => { var m = new Maker(); Build(m, new(.045f, .085f, .165f), new(17, 8, 3)); return m.Done(); });
    private const int Ribs = 12; private const float Tip = 1.62f, Hem = .50f, Eyed = .43f;
    // It is half open: narrow above, a wide skirt below, and its top is bent like an old hat. The paper hangs in between few strong ribs, and the hem has seen better years.
    private static Vector3 Cloth(float a, float down, float off = 0)
    {
        float hangs = Abs(Sin(a * Ribs / 2)), r = (.030f + .41f * Pow(down, 1.35f)) * (1 - .17f * hangs * Min(1, down * 1.6f)) + off, tear = down > .9f ? .06f * hangs + .05f * Maker.Dice((int)(a / Tau * Ribs * 2), 4401) : 0; var (s, c) = SinCos(a); float bent = .15f * Pow(1 - down, 2.4f); return new(s * r + bent, Tip - (Tip - Hem) * down + tear - .25f * bent, c * r - .4f * bent);
    }
    private static Vector3 Plane(float a, float side) { float f = a / Tau * Ribs; f -= Floor(f); var (s, c) = SinCos(a + .75f * (.5f - f)); return Vector3.Normalize(new Vector3(s, .38f, c)) * side; }
    private static void Build(Maker m, Vector3 oiled, Vector3 band)
    {
        static float Old(float a, float d) => .72f + .28f * Maker.Dice((int)(a * 7) * 31 + (int)(d * 9), 4402);
        // One dye, a broad band of white, and the dye again, each with a clear edge.
        foreach (var (from, to, dye) in ((float, float, Vector3)[])[(0, .70f, Vector3.One), (.70f, .87f, band), (.87f, 1, new(.75f))])
            m.Sheet(Looks.Paper, (u, v) => Cloth(u * Tau, float.Lerp(from, to, v)), Ribs * 6, from == 0 ? 9 : 2, Vector3.UnitY, (u, v) => new(u * 1.6f, float.Lerp(from, to, v)), (u, v) => new(oiled * Old(u * Tau, float.Lerp(from, to, v)) * dye, 1), (u, _, _) => Plane(u * Tau, 1));
        m.Sheet(Looks.Paper, (u, v) => Cloth((1 - u) * Tau, v, -.006f), Ribs * 4, 6, -Vector3.UnitY, (u, v) => new(u * 1.6f, v), (_, _) => new(.18f, .10f, .06f, 1), (u, _, _) => Plane((1 - u) * Tau, -1));
        for (int i = 0; i < Ribs; i++) { float a = i * Tau / Ribs; m.Tube(Looks.Cane, [Cloth(a, .02f, .003f), Cloth(a, .35f, .004f), Cloth(a, .7f, .004f), Cloth(a, 1.05f, .003f)], t => .006f + .006f * t, new(.55f, .42f, .26f), 5); }
        var top = Cloth(0, 0) with { Z = -.06f }; m.Tube(Looks.Smoked, [top - new Vector3(.02f, .06f, -.01f), top + new Vector3(.01f, .03f, -.01f), top + new Vector3(.05f, .10f, -.02f)], t => .044f - .026f * t, new(.3f, .3f, .3f), 9, null, 0, true); for (int i = 0; i < 5; i++) m.Tube(Looks.Rope, [top - new Vector3(0, .03f, 0), top + new Vector3(.06f * Sin(i * 1.26f), -.07f, .06f * Cos(i * 1.26f)), top + new Vector3(.085f * Sin(i * 1.26f), -.19f, .085f * Cos(i * 1.26f))], _ => .007f, null, 4);
        // Where a handle would be there is a leg: a strong thigh, a knob of a knee, a round calf and a thin ankle, and a foot that is far too large.
        var flesh = new Vector3(.72f, .46f, .32f); m.Tube(Looks.Clay, [new(0, .86f, -.03f), new(0, .64f, .02f), new(0, .47f, .075f), new(0, .41f, .080f), new(0, .30f, .015f), new(0, .20f, -.020f), new(0, .12f, -.020f), new(0, .075f, -.01f)], t => .030f + .055f * Pow(Max(0, 1 - t * 2.1f), .8f) + .022f * Exp(-Pow((t - .47f) / .06f, 2)) + .036f * Exp(-Pow((t - .68f) / .10f, 2)), flesh, 12);
        m.Slab(Looks.Clay, new(0, .082f, .055f), new(.105f, .056f, .245f), 0, flesh, 3); for (int i = 0; i < 5; i++) m.Slab(Looks.Clay, new(-.044f + .021f * i, .076f, .190f - .014f * Abs(i - 1)), new(i == 1 ? .027f : .019f, .030f, .046f), 0, flesh * 1.08f, 2.5f);
        // One hem of paper is torn into a mouth, and out of it hangs what an umbrella has no use for.
        m.Sheet(Looks.Clay, (u, v) => { var p = Cloth((u - .5f) * 1.25f, .585f + .16f * v * Sin(u * PI), .030f); return p + new Vector3(0, -.05f * Sin(u * PI), 0); }, 16, 6, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(.03f, .008f, .008f, 1));
        m.Sheet(Looks.Clay, (u, v) => { var from = Cloth(.08f, .69f, .040f); return from + new Vector3((u - .5f) * (.15f - .05f * v * v) + .06f * Sin(v * 5), -.52f * v * v - .05f * v, .20f * Sin(v * 2.4f) + .028f * Cos((u - .5f) * PI)); }, 6, 18, Vector3.UnitZ, (u, v) => new(u * .2f, v * .4f), (u, v) => new Vector4(.80f, .24f, .26f, 1) * (.75f + .25f * Abs(u - .5f) * 2)); 
        m.Sheet(Looks.Clay, (u, v) => { var from = Cloth(.08f, .69f, .034f); return from + new Vector3((.5f - u) * (.15f - .05f * v * v) + .06f * Sin(v * 5), -.52f * v * v - .05f * v, .20f * Sin(v * 2.4f) + .012f * Cos((u - .5f) * PI)); }, 6, 18, -Vector3.UnitZ, (u, v) => new(u * .2f, v * .4f), (_, _) => new(.40f, .06f, .05f, 1));
        // The lid of its one eye.
        for (int s = -1; s <= 1; s += 2) { int up = s; m.Sheet(Looks.Clay, (u, v) => { float x = (u - .5f) * 2; var at = Cloth(0, Eyed, .005f); float open = (up > 0 ? .086f : .078f) * (1 - x * x); return at + new Vector3(x * .155f, up * (open + v * (up > 0 ? .038f : .035f)) + (up > 0 ? .028f * x : 0), (up > 0 ? .050f : .080f) * (1 - x * x) * (1 - v * v) - .060f * x * x); }, 12, 4, Vector3.UnitZ, (u, v) => new(u * .3f, v * .1f), (_, v) => new(v < .3f ? new Vector3(.03f, .012f, .012f) : oiled * 1.5f, 1)); }
    }
    private static readonly Mesh Eye = Ball();
    private static Mesh Ball()
    {
        // White, a ring of amber and a black slit, all in the colours of its points.
        var from = Solid.Sphere(1, 48, 32).Mesh; var to = new Vertex[from.Vertices.Length]; for (int i = 0; i < to.Length; i++) { var v = from.Vertices[i]; v = v with { Position = new(v.Position.X, -v.Position.Z, v.Position.Y), Normal = new(v.Normal.X, -v.Normal.Z, v.Normal.Y) }; /* its rings lie round the pupil */ float off = Sqrt(v.Position.X * v.Position.X + v.Position.Y * v.Position.Y); bool front = v.Position.Z > 0; to[i] = v with { Color = front && off < .20f ? new(.004f, .003f, .003f, 1) : front && off < .50f ? new(.52f, .25f, .03f, 1) : front && off < .56f ? new(.05f, .02f, .01f, 1) : new(.72f, .66f, .54f, 1) }; }
        return new(to, from.Indices) { Material = new PbrMaterial(Vector4.One, 0, .12f) };
    }

    private static void Umbrella(Canvas canvas, Parade.Walker a, Vector3 feet, float looks, float lifts, float bows, List<Instance> kasa, List<Instance> balls, float fell = 0, bool shoe = true)
    {
        // It bends its knee before it jumps, and the paper opens a little while it falls. When all the others stand it has to keep its balance.
        var end = RoundEnds.Kasa(fell); lifts += end.Lifts; bool shut = fell > .08f; fell = end.Lies; float t = canvas.Time, press = (lifts < .02f ? 1 : 1 + .10f * lifts) * (1 - .12f * a.Wide), wide = 1 / Sqrt(press) + .12f * lifts + .55f * a.Wide + .02f * a.Wide * Sin(t * 31), still = 1 - Math.Clamp(lifts * 8, 0, 1), turn = Atan2(a.Ahead.X, a.Ahead.Z) + looks * Behind(canvas, feet, a.Ahead);
        var lean = Matrix4x4.CreateRotationX(.10f + .55f * bows + .05f * still * Sin(t * 1.9f + a.Seed)) * Matrix4x4.CreateRotationZ(.07f * still * Sin(t * 1.3f + a.Seed * 2)); var place = Matrix4x4.CreateScale(wide * end.Open, press, wide * end.Open) * lean * Matrix4x4.CreateRotationX(-1.42f * fell) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(feet + new Vector3(0, lifts + .20f * fell, 0)); kasa.Add(new(place, Vector4.One));
        if (shoe) canvas.Scene.Batches.Add(new(Geta.Mesh, [new(Matrix4x4.CreateScale(1.35f, 1, 1.28f) * Matrix4x4.CreateRotationY(PI) * Matrix4x4.CreateTranslation(0, .0f, .055f) * place, new(0, .4f, 0, 0))]) { Passes = RenderPass.Both });
        var at = Cloth(0, Eyed, -.018f); Matrix4x4.Invert(place, out var back); var to = Vector3.Transform(canvas.Eye, back) - at; var gaze = looks > .1f ? Vector3.Normalize(to) : new Vector3(.12f * Sin(t * .8f + a.Seed), -.1f, 1); float left = Math.Clamp(Atan2(gaze.X, gaze.Z), -.6f, .6f), high = Math.Clamp(gaze.Y, -.5f, .5f);
        float blink = 1; float w = (t + a.Seed * 1.7f) % 4.7f; if (w < .16f || shut) blink = .12f; balls.Add(new(Matrix4x4.CreateScale(.110f, .110f * blink, .100f) * Matrix4x4.CreateRotationX(-high) * Matrix4x4.CreateRotationY(left) * Matrix4x4.CreateTranslation(at) * place, Vector4.One));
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
        Umbrellas(); Goods(); MantisProject.Show.Add("dolls", canvas =>
        {
            // Two from the front, two from behind, one from the side, as they pass by.
            for (int i = 0; i < 6; i++) { var at = Matrix4x4.CreateRotationY(((float[])[.2f, PI + .25f, -.5f, PI - .4f, 1.2f, 0])[i]) * Matrix4x4.CreateTranslation((i - 2.5f) * .34f, .9f, 0); Bags[i].Draw(canvas, at, moves: true, copy: i); Heads[i % 3].Draw(canvas, Matrix4x4.CreateTranslation(0, White.Doll.Neck, 0) * at, moves: true, copy: i); }
        });
    }
    private static void Goods() { var all = ((string, Func<Homes.House[]>)[])[("byway", () => Byway.Shown), ("bed", () => Bed.Shown), ("basket", () => Basket.Shown), ("ice", () => Evening.Shown), ("parcel", () => Parting.Shown), ("capes", () => Remains.Shown), ("rice", () => Meal.Shown)]; foreach (var (name, what) in all) MantisProject.Show.Add("tale-" + name, canvas => { int i = 0; var row = what(); foreach (var house in row) house.Draw(canvas, Matrix4x4.CreateRotationY(.4f) * Matrix4x4.CreateTranslation((i++ - (row.Length - 1) / 2f) * (name == "rice" ? .16f : name is "parcel" or "basket" ? .6f : 1.3f), 0, 0)); }); }
    private static void Umbrellas() => MantisProject.Show.Add("kasa", canvas => { for (int i = 0; i < 3; i++) foreach (var mesh in Hood.Value) canvas.Scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateScale(Hoods[i]) * Matrix4x4.CreateRotationY(.4f * i) * Matrix4x4.CreateTranslation(.55f * i - 1.5f, .8f, 0), Vector4.One)])); var kasa = new List<Instance>(); var balls = new List<Instance>(); var a = new Parade.Walker(Parade.Kind.Kasa, 0, 0, 3); Umbrella(canvas, a, default, 0, 0, 0, kasa, balls); foreach (var mesh in Kasa.Value) canvas.Scene.Batches.Add(new(mesh, [.. kasa])); canvas.Scene.Batches.Add(new(Eye, [.. balls])); });
}
