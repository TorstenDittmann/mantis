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

    private Ape? _ape; private readonly SkinPose?[] _poses = new SkinPose?[3];
    private Yokai.KappaMotion? _kappa; private readonly Yokai.KappaShape _shape = new();
    private Yokai.LanternMotion? _lantern; private readonly Yokai.LanternShape _paper = new(); private int _was = -1;

    /// <summary>For how many ticks somebody is out, or -1.</summary>
    public static int Tick(ProjectGame w)
    {
        var c = Blade.Called.Of(w); if (c.Ticks < 0) { if (All.TryGetValue(w, out var old)) old._was = -1; return -1; }
        All.GetValue(w, _ => new()).Moves(w, c); return c.Ticks;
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
            default:
                // Nobody carries it. It hops on the tongue of the wind and breathes in, and the fire comes when it is there.
                if (begins) _lantern = new(); int spits = t - Blade.Called.Lands_ + 44; float hops = MathF.Abs(Exact.SinCos(t * .16f).Sin) * .07f;
                (_lantern ??= new()).Tick(at + new Vector3(0, 1.28f + hops, 0), c.Ahead, spits < 0 ? "gape" : "spit", spits < 0 ? t : spits, looks, Ground.Height(at.X, at.Z)); break;
        }
    }

    public static void Draw(Canvas canvas, ProjectGame w, Vector3 right, Vector3 up, Vector3 front) { var c = Blade.Called.Of(w); if (c.Ticks >= 0 && All.TryGetValue(w, out var it)) it.Shows(canvas, w, c, right, up, front); }

    private void Shows(Canvas canvas, ProjectGame w, Blade.Called c, Vector3 right, Vector3 up, Vector3 front)
    {
        float t = MathF.Max(0, c.Ticks - 1 + canvas.Blend); int first = canvas.Scene.Batches.Count, lights = canvas.Lights.Count; var (high, wide) = c.Who switch { "ape" => (2.5f * Small, 2.3f * Small), "kappa" => (1.5f, 1.3f), _ => (1.5f, .9f) };
        switch (c.Who)
        {
            case "ape" when _ape != null: ApeLook.Draw(canvas, _ape, _poses); break;
            case "kappa" when _kappa != null: _shape.Draw(canvas.Scene, canvas.Eye, _kappa.Before, _kappa.Now, canvas.Blend, .2f); break;
            case "lantern" when _lantern != null: _paper.Draw(canvas, _lantern.Before, _lantern.Now, .3f, size: 1.5f); break;
        }
        // The ape is not as large as it was, or the hunter would see nothing but its back.
        var feet = Vector3.Lerp(c.Before, c.At, canvas.Blend); var small = c.Who == "ape" ? Matrix4x4.CreateTranslation(-feet) * Matrix4x4.CreateScale(Small) * Matrix4x4.CreateTranslation(feet) : Matrix4x4.Identity;
        // What is made of light stays light, everything else is ink now.
        // It leaves the paper as one black shape, and only when it has dried one sees what is on it.
        static float S(float x) => Mantis.Core.Easing.Smooth(Math.Clamp(x, 0, 1)); float wet = MathF.Max(S((t - 9) / 7) * (1 - S((t - Out + 2) / 16)), S((t - Flat + 5) / 9)); var all = new List<Batch>(); int skin = 0;
        for (int i = first; i < canvas.Scene.Batches.Count; i++)
        {
            var b = canvas.Scene.Batches[i]; if ((b.Passes & RenderPass.Color) != 0) skin++; else if (b.Passes == RenderPass.Shadow) { if (t is > Out and < Flat) all.Add(b with { Instances = [.. b.Instances.Select(o => o with { Model = o.Model * small })] }); continue; }
            if (b.Passes == RenderPass.Transparent || !Binding.Bends(b.Mesh)) { all.Add(b with { Instances = [.. b.Instances.Select(o => o with { Model = o.Model * small })] }); continue; }
            float kind = c.Who switch { "ape" => skin <= 4 ? 1 : 4, "kappa" => 2, _ => 5 }; all.Add(b with { Mesh = Inked(b.Mesh), Data = null, Passes = b.Passes & RenderPass.Both, Instances = [.. b.Instances.Select(o => new Instance(o.Model * small, new(kind, wet, feet.X, feet.Z)))] });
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
