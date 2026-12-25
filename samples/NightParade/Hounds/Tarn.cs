using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// A small lake in the wood below the pass road, and the path that an old man has trodden to it, who fishes there. The ice holds near the shore. Further out it speaks first, three times, and
/// then it opens. Nobody dies of it: one comes out wet, with a dead lantern and hands that no longer close.
/// </summary>
internal sealed class Tarn
{
    public static readonly Vector3 Middle = new(-1166, Level, -303);
    public const float Level = 22.6f; private const float Wide = 13.2f;
    /// <summary>From the road to the shore, along the shoulder of the hill, so that it hardly rises or falls.</summary>
    public static readonly Vector3[] Path = [new(-1127.5f, 0, -409.5f), new(-1120.5f, 0, -394), new(-1113.5f, 0, -376), new(-1110.5f, 0, -356), new(-1112.5f, 0, -337), new(-1122, 0, -321), new(-1137, 0, -312.5f), new(-1150.5f, 0, -307)];
    /// <summary>The old man's hole, close to the shore where the ice carries him. Pass furnishes it.</summary>
    public static readonly Vector3 Hole = new(-1157.5f, Level, -296.5f);

    // ---------------------------------------------------------------- the land

    private static float Edge(float x, float z)
    {
        float dx = x - Middle.X, dz = z - Middle.Z, far = MathF.Sqrt(dx * dx + dz * dz); if (far > 40) return far - Wide; if (far < .1f) return -Wide;
        // Two bays and a tongue of land, never a circle.
        float n = SeededNoise.Value(new Vector2(dx / far * 1.6f + 7, dz / far * 1.6f + 3), 431) - .5f; return far - Wide - 5.5f * n;
    }
    /// <summary>Metres to the shore: less than nothing on the ice.</summary>
    public static float Shore(Vector3 at) => Edge(at.X, at.Z);
    private static bool Near(float x, float z) => x is > -1210 and < -1090 && z is > -430 and < -265;
    /// <summary>How far a point lies from the middle of the path.</summary>
    public static float Off(float x, float z)
    {
        if (!Near(x, z)) return 99; float best = 99; var p = new Vector3(x, 0, z); for (int i = 0; i + 1 < Path.Length; i++) best = MathF.Min(best, Ground.SegmentFar(p, Path[i], Path[i + 1])); return best;
    }
    /// <summary>How far from the lake and from the path. No tree stands in the first metres.</summary>
    public static float Outside(float x, float z) => Near(x, z) ? MathF.Min(Edge(x, z), Off(x, z) - 1.1f) : 99;
    /// <summary>The land with the lake in it. The island asks for it.</summary>
    public static float Dig(float x, float z, float land)
    {
        if (!Near(x, z)) return land; float out_ = Edge(x, z); if (out_ <= 0) return Level; if (out_ > 13) return land;
        float bank = Level + .38f * Easing.Smooth(MathF.Min(1, out_ / 1.6f)); return Mix(bank, land, Easing.Smooth(Math.Clamp((out_ - 1.2f) / 11.8f, 0, 1)));
    }

    // ---------------------------------------------------------------- the rules

    private static readonly ConditionalWeakTable<ProjectGame, Tarn> Games = [];
    public static Tarn Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private const float Thick = 3.6f; private const int Opens = 225;

    /// <summary>Whether the ice carries somebody at this place for good.</summary>
    public static bool Holds(Vector3 at) => Shore(at) > -Thick;
    /// <summary>How many ticks somebody has been in the water, or -1.</summary>
    public int In { get; private set; } = -1;
    /// <summary>The place where it is about to open, or has opened, and how far it has come: 1 is open.</summary>
    public Vector3 At { get; private set; } public float Breaks { get; private set; } public bool Open { get; private set; }
    private float _stress; private int _pulls, _dry, _since; private bool _dog;

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; if (In < 0 && Far(h.Feet, Middle) > 60) { _stress = 0; return; } _since++; if (_dry > 0) _dry--;
        if (In >= 0) { Swim(w); return; }
        bool thin = !Holds(h.Feet) && _dry == 0; float before = _stress; bool runs = Far(h.Feet, h.FeetBefore) > .06f;
        _stress = Math.Clamp(_stress + (thin ? runs ? 2 : 1 : -.5f), 0, Opens); if (thin && !Open) At = Ground.On(h.Feet);
        foreach (int crack in (int[])[34, 112, 178]) if (before < crack && _stress >= crack) { w.Cue("ice-crack", h.Feet, .5f + crack / 300f); w.Cue("branch", h.Feet, .35f + crack / 400f); w.Quake(h.Feet, .10f + crack / 900f); }
        if (!Open) Breaks = _stress / Opens; if (_stress < Opens) return;
        (Open, Breaks, At, In, _pulls, _dog) = (true, 1, Ground.On(h.Feet), 0, 0, false); _stress = 0; h.Seated = true; h.Lamp.Lit = false; Pass.Cold.Freeze(w); w.Hush(); w.Cue("ice-break", h.Feet, 1); w.Cue("splash", h.Feet, 1.2f); w.Quake(h.Feet, .8f);
    }

    private const float Head = .30f;
    private void Swim(ProjectGame w)
    {
        var h = w.Hunter; In++; h.Wade(1); h.Feet = At; if (h.Act == Blade.Act.Down) { Out(w); return; }
        // Down, under, and up again. After that one hangs at the edge and slides back with every pull.
        float want = In < 26 ? Mix(1.02f, -.22f, Easing.Smooth(In / 26f)) : In < 62 ? Mix(-.22f, Head, Easing.Smooth((In - 26) / 36f)) : Head + .14f * _pulls + .025f * MathF.Sin(In * .06f); h.Low = In < 62 ? want : Mix(h.Low, want, .10f);
        if (In == 58) w.Cue("breath", h.Eyes, 1); if (In == 70 && w.Dog.Mood != Dogs.Away && w.Dog.Mood != Dogs.Hurt) { _dog = true; w.Dog.Lies = false; w.Dog.Visit(Shoreward(3.4f), At); } if (_dog && In % 95 == 80) w.Cue("bark", w.Dog.Feet, .8f);
    }
    private Vector3 Shoreward(float far) { var way = Unit(Flat(At - Middle)); if (Length(Flat(At - Middle)) < .3f) way = Unit(Flat(Path[^1] - Middle)); return Ground.On(At + Scale(way, far)); }
    private void Pull(ProjectGame w)
    {
        _pulls++; w.Cue("splash", At, .5f); w.Cue("cloth", w.Hunter.Eyes, .6f); if (_pulls < 4) return; Out(w); Snowed.Of(w).Dent(w, w.Hunter.Feet, .8f, .6f);
    }
    private void Out(ProjectGame w)
    {
        var h = w.Hunter; In = -1; h.Seated = false; h.Low = 1.02f; var to = Shoreward(1.9f); h.Feet = h.FeetBefore = to; _dry = 900; _stress = 0; if (_dog) w.Dog.Leave(); w.Facts["wet"] = "1";
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.In > 74) yield return new("ice.out", w.Hunter.Eyes + Scale(w.Hunter.Sight, .8f), "Pull yourself out", g => Of(g).Pull(g)) { Reach = 2, Fights = true };
    }

    // ---------------------------------------------------------------- the picture

    private static ShaderMaterial Look => field ??= Assets.Load(typeof(Tarn).Assembly).Surface("hounds_ice").CreateMaterial(new PbrMaterial(Vector4.One, 0, .1f));
    private static Mesh Sheet => field ??= Make();
    private static Mesh Make()
    {
        const int Around = 96, Rings = 26; var v = new List<Vertex>(); var f = new List<uint>();
        for (int r = 0; r <= Rings; r++) for (int a = 0; a <= Around; a++)
        {
            var (s, c) = MathF.SinCos(a * MathF.Tau / Around); float rim = 0; while (rim < 22 && Edge(Middle.X + c * rim, Middle.Z + s * rim) < .25f) rim += .1f; float at = rim * r / Rings; var p = new Vector3(c * at, .035f, s * at);
            // How far it is to the shore, for the picture: white and rough at the edge, black over deep water.
            v.Add(new(p, Vector3.UnitY, new(Math.Clamp((rim - at) / 12, 0, 1), 0, 0, 1), new(p.X, p.Z)));
        }
        for (int r = 0; r < Rings; r++) for (int a = 0; a < Around; a++) { uint i = (uint)(r * (Around + 1) + a), k = i + Around + 1; f.AddRange([i, k, i + 1, i + 1, k, k + 1]); }
        return new([.. v], [.. f]) { Shading = Look };
    }
    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (!canvas.Sees(Middle, 20, 170)) return; var n = Of(w); var o = n.At - Middle; float open = n.Open ? 1 : 0;
        canvas.Scene.Batches.Add(new(Sheet, [new(Matrix4x4.CreateTranslation(Middle), new(o.X, o.Z, n.Breaks, open))]) { Id = "tarn", Passes = RenderPass.Color });
    }
}
