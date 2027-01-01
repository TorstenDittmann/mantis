using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Great;

/// <summary>
/// The beast that was let out of the scroll, see <see cref="Blade.Called"/> for its rules. It is already alive on the paper, comes out of it, strikes, turns flat again and goes back to the scroll at the hip.
/// It wears its own body, but one that is painted: ink, bare paper and a little vermilion. It is no <see cref="Foe"/>, and nothing here changes the game.
/// </summary>
internal sealed class LetOut
{
    /// <summary>It begins to leave the paper, stands in the world, and the empty paper rolls up. And when it turns flat again.</summary>
    public const int Leaves = 14, Out = 38, Rolls = 32, Flat = 104; private const float Small = .74f;
    private static readonly ConditionalWeakTable<ProjectGame, LetOut> All = [];
    private static readonly ShaderMaterial Living = Assets.Load(typeof(ProjectGame).Assembly).Surface("great_living").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None });
    public static Mesh Inked(Mesh mesh) => mesh.WithShading(Living);

    private Ape? _ape; private readonly SkinPose?[] _poses = new SkinPose?[3], _quiet = new SkinPose?[3], _hands = new SkinPose?[3];
    private Yokai.KappaMotion? _kappa; private readonly Yokai.KappaShape _shape = new();
    private Yokai.LanternMotion? _lantern; private readonly Yokai.LanternShape _paper = new(); private int _was = -1;
    private SatoriMotion? _body; private SatoriPose _pose; private WingPose _wing; private HanzakiMotion? _giant; private readonly Vector3[] _line = new Vector3[HanzakiBones.Pieces];
    /// <summary>How large each is beside what it was. The hunter would see nothing but their backs.</summary>
    private static float Size(string who) => who switch { "ape" => Small, "monkey" => .43f, "abbot" => .62f, "giant" => .36f, _ => 1 };

    /// <summary>For how many ticks somebody is out, or -1.</summary>
    public static int Tick(ProjectGame w)
    {
        var c = Blade.Called.Of(w); if (c.Ticks < 0) { if (w.Tick % 120 == 60 && w.Rival is { Hostile: true }) Reads(w); if (All.TryGetValue(w, out var old)) old._was = -1; return -1; }
        All.GetValue(w, _ => new()).Moves(w, c); return c.Ticks;
    }

    private static readonly HashSet<string> Read = [];
    /// <summary>A fight has begun, and whoever is in the scroll may be called at any moment. So their bodies are read now, behind the picture.</summary>
    private static void Reads(ProjectGame w)
    {
        foreach (string who in Blade.Called.Inside(w)) if (Read.Add(who)) Backstage.Parts(who switch
        {
            "satori" => [() => SatoriLook.Model(0), () => SatoriLook.Model(1)], "monkey" => [() => SaruLook.Model(0), () => SaruLook.Model(1)], "abbot" => TenguLook.Parts(), "giant" => HanzakiLook.Parts().Take(1), _ => []
        });
    }

    private void Moves(ProjectGame w, Blade.Called c)
    {
        int t = c.Ticks; bool begins = _was < 0 || t < _was; _was = t; var at = c.At; var looks = c.Foe is { Here: true } foe ? foe.Head : at + c.Ahead * 3 + new Vector3(0, 1.2f, 0);
        switch (c.Who)
        {
            case "ape":
                // Both fists go up while it leaves the paper, and come down when it lands on somebody.
                if (begins || _ape == null) { _ape = new(w, Nature.All[0], 7); _ape.Place(at, c.Ahead, Mood.Perch); }
                _ape.Feet = at; _ape.Ahead = c.Ahead; int into = t - Blade.Called.Lands_ + _ape.Wind(Blow.Slam) + Blow.Slam.Strike; if (into < 0) _ape.Study(Mood.Perch, null, 40 + t, 0, looks); else _ape.Study(Mood.Attack, Blow.Slam, into, 0, looks); break;
            case "kappa":
                if (begins) _kappa = new(); int leaps = t - Blade.Called.Lands_ + 53; (_kappa ??= new()).Tick(at, c.Ahead, leaps < 0 ? "stalk" : "leap", leaps < 0 ? t : leaps, looks, p => Ground.Height(p.X, p.Z)); _shape.Tick(_kappa.Now); break;
            case "satori":
                // It lifts one hand, looks at you and not at the foe, and then it touches the place where the blow will come from.
                int lays = t - Blade.Called.Lands_ + 45; float up = S(lays / 32f) * (lays < 41 ? 1 : 0), down = lays < 41 ? 0 : 1 - S((lays - 62) / 26f); var q = SatoriPose.Mix(SatoriPose.Squat, SatoriPose.Stand, S((t - 34) / 14f)); q.Tilt = .30f; q.Lids = 1; q.Front = Looks(at, c.Ahead, looks, 1);
                q.WristR = Vector3.Lerp(Vector3.Lerp(q.WristR, new(.20f, 1.72f, -.12f), up), new(-.02f, 1.05f, -.66f), down); q.AlongR = Vector3.Lerp(Vector3.Lerp(q.AlongR, new(0, 1, -.2f), up), new(-.1f, -.35f, -.9f), down); q.PalmR = Vector3.Lerp(q.PalmR, new(-.1f, -.3f, -1), MathF.Max(up, down)); q.Spine += new Vector3(0, .1f, .2f * up - .35f * down);
                if (begins || _body is null or RobedMotion) (_body, begins) = (new(SatoriBones.Body), true); Poses(q, .28f, begins); break;
            case "monkey":
                // Both arms wide, a leap, and then it holds on with everything it has.
                int leap = t - Blade.Called.Lands_; float wide = S((t - 30) / 20f), shut = S((leap + 6) / 8f), lets = S((t - Blade.Called.Lands_ - 8) / 14f); shut *= 1 - lets; wide *= 1 - lets; var m = SatoriPose.Mix(SaruPose.Perch, SaruPose.Stand, S((t - 30) / 16f)); m.Front = Looks(at, c.Ahead, looks, SaruBones.Size * .43f); m.Lids = 1; m.Mouth = .4f * wide * (1 - shut);
                m.WristL = Vector3.Lerp(Vector3.Lerp(m.WristL, new(-.90f, 1.35f, -.25f), wide), new(.12f, 1.02f, -.62f), shut); m.WristR = m.WristL with { X = -m.WristL.X, Y = m.WristL.Y + .10f * shut }; m.AlongL = Vector3.Lerp(new(-.7f, .6f, -.4f), new(.95f, 0, -.3f), shut); m.AlongR = m.AlongL with { X = -m.AlongL.X }; m.PalmL = Vector3.Lerp(new(.2f, 0, -1), new(.1f, 0, 1), shut); m.PalmR = m.PalmL with { X = -m.PalmL.X }; m.ElbowL = new(-1, -.25f, .1f); m.ElbowR = new(1, -.25f, .1f);
                // While it hangs there its legs go round the foe too, and it shakes with the effort.
                m.Hips += new Vector3(.012f * MathF.Sin(_age * .8f) * shut, 0, 0); m.FootL = Vector3.Lerp(m.FootL, new(-.24f, .42f, -.46f), shut); m.FootR = Vector3.Lerp(m.FootR, new(.24f, .38f, -.46f), shut); m.KneeL = Vector3.Lerp(m.KneeL, new(-1, .2f, -.6f), shut); m.KneeR = Vector3.Lerp(m.KneeR, new(1, .2f, -.6f), shut);
                if (begins || _body is not SaruMotion) (_body, begins) = (new SaruMotion(), true); Poses(m, .30f, begins); break;
            case "abbot":
                // He spreads what he has, and claps it together once.
                int claps = t - Blade.Called.Lands_ + 34; float spread = S(claps / 28f), clap = S((claps - 29) / 7f), home = S((claps - 54) / 26f); var b = TenguPose.Stand; b.Front = Looks(at, c.Ahead, looks, TenguBones.Size * .62f); b.Spine = new(0, 1, -.30f + .30f * spread - .55f * clap * (1 - home)); b.Mouth = .7f * spread * (1 - home); b.Lids = 1; b.WristL = Vector3.Lerp(b.WristL, new(-.50f, .95f, -.20f), spread); b.WristR = Vector3.Lerp(b.WristR, new(.50f, .95f, -.20f), spread);
                var w_ = WingPose.Mix(WingPose.Mix(WingPose.Folded with { Open = spread, Lift = .85f * spread, Hand = .3f * spread, Load = .3f }, new() { Open = 1, Lift = -.25f, Hand = .25f, Back = -.95f, Pitch = .5f, Load = 1 }, clap), WingPose.Folded, home);
                if (begins || _body is not TenguMotion) (_body, begins) = (new TenguMotion(), true); _wing = begins ? w_ : WingPose.Mix(_wing, w_, .45f); _pose = begins ? b : SatoriPose.Mix(_pose, b, .3f); ((TenguMotion)_body!).Tick(_pose, _wing, _wing, .3f, begins); break;
            case "giant":
                // Low over the ground, and then its head comes up under whatever is held before it.
                int bites = t - Blade.Called.Lands_; if (begins || _giant == null) (_giant, begins) = (new(), true); for (int i = 0; i < _line.Length; i++) { float far = i * HanzakiBones.Each * .9f; var place = at - c.Ahead * far + Exact.Right(c.Ahead) * (.30f * MathF.Sin(far * .9f - t * .16f) * MathF.Min(1, far / 2)); _line[i] = place with { Y = Ground.Height(place.X, place.Z) }; }
                _giant.Open = bites < -22 ? .1f : bites < 0 ? S((bites + 22) / 14f) : .25f * (1 - S(bites / 20f)); _giant.Rears = .9f * S((bites + 10) / 10f) * (1 - S((bites - 14) / 18f)); _giant.Up = .5f * S((bites + 10) / 10f) * (1 - S((bites - 14) / 18f)); _giant.Side = bites < -10 ? .15f * MathF.Sin(t * .2f) : 0; _giant.Tick(_line, [], p => at.Y, begins); break;
            default:
                // Nobody carries it. It hops on the tongue of the wind and breathes in, and the fire comes when it is there.
                if (begins) _lantern = new(); int spits = t - Blade.Called.Lands_ + 44; float hops = MathF.Abs(Exact.SinCos(t * .16f).Sin) * .07f;
                (_lantern ??= new()).Tick(at + new Vector3(0, 1.28f + hops, 0), c.Ahead, spits < 0 ? "gape" : "spit", spits < 0 ? t : spits, looks, Ground.Height(at.X, at.Z)); break;
        }
    }

    private int _age; private static float S(float x) => Mantis.Core.Easing.Smooth(Math.Clamp(x, 0, 1));
    private void Poses(in SatoriPose p, float quick, bool cut) { _age++; _pose = cut ? p : SatoriPose.Mix(_pose, p, quick); _body!.Tick(_pose, cut); }
    /// <summary>Where a head turns to, in its own numbers.</summary>
    private static Vector3 Looks(Vector3 at, Vector3 ahead, Vector3 to, float size) { var o = (to - at) / size; var l = Vector3.Normalize(new Vector3(Vector3.Dot(o, Exact.Right(ahead)), o.Y - 1.4f, -Vector3.Dot(o with { Y = 0 }, ahead))); return new(Math.Clamp(l.X, -.8f, .8f), Math.Clamp(l.Y, -.7f, .5f), -MathF.Max(.35f, MathF.Abs(l.Z))); }

    public static void Draw(Canvas canvas, ProjectGame w, Vector3 right, Vector3 up, Vector3 front) { var c = Blade.Called.Of(w); if (c.Ticks >= 0 && All.TryGetValue(w, out var it)) it.Shows(canvas, w, c, right, up, front); }

    private void Shows(Canvas canvas, ProjectGame w, Blade.Called c, Vector3 right, Vector3 up, Vector3 front)
    {
        float t = MathF.Max(0, c.Ticks - 1 + canvas.Blend); int first = canvas.Scene.Batches.Count, lights = canvas.Lights.Count; var (high, wide) = c.Who switch { "ape" => (2.5f * Small, 2.3f * Small), "kappa" => (1.5f, 1.3f), "satori" => (1.7f, 1.0f), "monkey" => (1.75f, 1.5f), "abbot" => (1.9f, 2.0f), "giant" => (.7f, 2.2f), _ => (1.5f, .9f) }; var at = Vector3.Lerp(c.Before, c.At, canvas.Blend); float yaw = MathF.Atan2(-c.Ahead.X, -c.Ahead.Z);
        switch (c.Who)
        {
            case "ape" when _ape != null: ApeLook.Draw(canvas, _ape, _poses); break;
            case "kappa" when _kappa != null: _shape.Draw(canvas.Scene, canvas.Eye, _kappa.Before, _kappa.Now, canvas.Blend, .2f); break;
            case "satori" when _body is { } it: SatoriLook.Draw(canvas, it, _quiet, at, yaw, 0); break;
            case "monkey" when _body is SaruMotion saru: SaruLook.Draw(canvas, saru, _hands, at, yaw, 0); break;
            case "abbot" when _body is TenguMotion bird: TenguLook.Draw(canvas, bird, at, Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw), 0); break;
            case "giant" when _giant != null: HanzakiLook.Draw(canvas, _giant, Matrix4x4.Identity, false, detail: 0); break;
            case "lantern" when _lantern != null: _paper.Draw(canvas, _lantern.Before, _lantern.Now, .3f, size: 1.5f); break;
        }
        var feet = Vector3.Lerp(c.Before, c.At, canvas.Blend); var small = Size(c.Who) != 1 ? Matrix4x4.CreateTranslation(-feet) * Matrix4x4.CreateScale(Size(c.Who)) * Matrix4x4.CreateTranslation(feet) : Matrix4x4.Identity;
        // What is made of light stays light, everything else is ink now.
        // It leaves the paper as one black shape, and only when it has dried one sees what is on it.
        float wet = MathF.Max(S((t - 9) / 7) * (1 - S((t - Out + 2) / 16)), S((t - Flat + 5) / 9)); var all = new List<Batch>(); int skin = 0;
        for (int i = first; i < canvas.Scene.Batches.Count; i++)
        {
            var b = canvas.Scene.Batches[i]; if ((b.Passes & RenderPass.Color) != 0) skin++; else if (b.Passes == RenderPass.Shadow) { if (t is > Out and < Flat) all.Add(b with { Instances = [.. b.Instances.Select(o => o with { Model = o.Model * small })] }); continue; }
            if (b.Passes == RenderPass.Transparent || !Binding.Bends(b.Mesh)) { all.Add(b with { Instances = [.. b.Instances.Select(o => o with { Model = o.Model * small })] }); continue; }
            float kind = c.Who switch { "ape" => skin <= 4 ? 1 : 4, "kappa" => 2, "lantern" => 5, "giant" => 6, _ => 4 }; all.Add(b with { Mesh = Inked(b.Mesh), Data = null, Passes = b.Passes & RenderPass.Both, Instances = [.. b.Instances.Select(o => new Instance(o.Model * small, new(kind, wet, feet.X, feet.Z)))] });
        }
        canvas.Scene.Batches.RemoveRange(first, canvas.Scene.Batches.Count - first); if (t < Out && canvas.Lights.Count > lights) canvas.Lights.RemoveRange(lights, canvas.Lights.Count - lights);
        var middle = feet + new Vector3(0, high * .45f, 0);
        if (t < Out)
        {
            // The way out is the way in, backwards. It lives on the paper before it leaves it.
            if (Binding.Paper(canvas, w, right, up, front) is not { Shown: > .05f } p) return; float age = Binding.In * (1 - Math.Clamp((t - Leaves) / (Out - Leaves), 0, 1));
            var (moved, rim, near) = Binding.Flies(canvas, middle, new(wide, high), canvas.Eye, age, p.Paper, p.Middle, Binding.Room.X, Binding.Room.Y, right * .30f + up * .08f, p.Shown); Binding.Press(canvas, all, moved, MathF.Max(rim, .010f * (1 - age / Binding.In)), near); return;
        }
        if (t < Flat) { Binding.Press(canvas, all, Matrix4x4.Identity, .010f, false); return; }
        // Home to the left hip, where the scroll hangs. The sword stays in the hand.
        var hip = canvas.Eye + front * .42f - right * .52f - up * .46f; var flies = Binding.Flies(canvas, middle, new(wide, high), canvas.Eye, (t - Flat) / (Blade.Called.Back - Flat) * Binding.In, Binding.Basis(right, up, -front), hip, .12f, .16f, -right * .2f + up * .15f); Binding.Press(canvas, all, flies.Moved, MathF.Max(flies.Rim, .002f), flies.Near);
    }
}
