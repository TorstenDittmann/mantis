using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>What somebody of the dark does when a lantern is held up before them.</summary>
internal enum Minds
{
    /// <summary>It does not matter to them, or nobody has thought about it yet.</summary>
    Nothing,
    /// <summary>They go back from it, and a hand goes before the eyes.</summary>
    Shrinks,
    /// <summary>It is warm, and they want it.</summary>
    Comes,
    /// <summary>They are not afraid. They look straight at it.</summary>
    Stares,
    /// <summary>It stings in their eyes, and for a while they only know where you stood.</summary>
    Dazzled
}

/// <summary>
/// The lantern in the raised hand, and how each foe answers it, see <see cref="Foe.Minds"/>. It takes both hands, so whoever holds it up has neither blade nor guard for what it gives.
/// Nobody is impressed for longer than some seconds. Then they have got used to it, and it takes as long until they have forgotten it again.
/// </summary>
internal sealed class Raised
{
    private sealed class One { public float Much, Was; public int Long; }
    private static readonly ConditionalWeakTable<ProjectGame, Raised> All = []; private readonly ConditionalWeakTable<Foe, One> _foes = [];
    public static void Forget(ProjectGame w) => All.Remove(w);
    /// <summary>For how many ticks it works, and how far it reaches.</summary>
    public const int Lasts = 260; public const float Reach = 8; /// <summary>Whoever comes down out of the dark sees it from further off.</summary>
    private const float Above = 14;

    /// <summary>The lantern is up and burns, and nothing else is in it.</summary>
    public static bool Up(ProjectGame w) => w.Hunter.Lamp is { Lit: true, Taken: false, Where: LampAt.Hand };
    /// <summary>How much it has to do with this one now, from 0 to 1.</summary>
    public static float On(ProjectGame w, Foe foe) => All.TryGetValue(w, out var n) && n._foes.TryGetValue(foe, out var one) ? one.Much : 0;
    /// <summary>The same between two ticks, for the picture.</summary>
    public static float Shown(Canvas canvas, ProjectGame w, Foe foe) => All.TryGetValue(w, out var n) && n._foes.TryGetValue(foe, out var one) ? float.Lerp(one.Was, one.Much, canvas.Blend) : 0;

    public static void Tick(ProjectGame w)
    {
        bool up = Up(w); if (!up && !All.TryGetValue(w, out _)) return; var n = All.GetValue(w, _ => new()); var h = w.Hunter;
        foreach (var foe in w.Foes)
        {
            if (foe.Minds == Minds.Nothing && !n._foes.TryGetValue(foe, out _)) continue; var one = n._foes.GetValue(foe, _ => new()); one.Was = one.Much; var to = Flat(foe.Feet - h.Feet);
            bool lit = up && foe.Minds != Minds.Nothing && foe.Here && foe.Hostile && Length(to) < (foe.Minds == Minds.Dazzled && !foe.Treads ? Above : Reach) && Dot(Unit(to), h.Ahead) > .55f; one.Long = Math.Clamp(one.Long + (lit ? 1 : -1), 0, Lasts + 240); bool minds = lit && one.Long < Lasts;
            if (minds && one.Much == 0 && one.Long < 30) foe.Lit(); one.Much = Math.Clamp(one.Much + (minds ? .07f : -.03f), 0, 1);
        }
    }

    /// <summary>How far a body leans from the flame or towards it, beside what a blow does to it. Level with the ground.</summary>
    public static Vector3 Leans(Canvas canvas, ProjectGame w, Foe foe)
    {
        float much = Shown(canvas, w, foe); if (much <= 0 || foe.Minds is not (Minds.Shrinks or Minds.Comes or Minds.Dazzled)) return default; var to = Flat(w.Hunter.Lamp.At - foe.Feet); if (Length(to) < .1f) return default;
        return Unit(to) * (Mantis.Core.Easing.Smooth(much) * (foe.Minds == Minds.Comes ? .45f : foe.Minds == Minds.Dazzled ? -.25f : -.55f));
    }

    // ---------------------------------------------------------------- eyes in the dark

    private static readonly Mesh Shine = Disc(); public static IEnumerable<Mesh> Meshes => [Shine];
    private static Mesh Disc()
    {
        const int Many = 14; var v = new List<Vertex> { new(default, Vector3.UnitZ, Vector4.One, default) }; var f = new List<uint>();
        for (int i = 0; i < Many; i++) { var (s, c) = MathF.SinCos(i * MathF.Tau / Many); v.Add(new(new(c, s, 0), Vector3.UnitZ, Vector4.One, default)); f.AddRange([0, (uint)i + 1, (uint)(i + 1) % Many + 1]); }
        return new([.. v], [.. f]) { Material = new(new Vector4(.02f, .03f, .02f, 1), 0, 1, new Vector3(.80f, 1.15f, .13f)) };
    }
    /// <summary>An eye that throws the light back, as those of a cat do. It faces the flame, so one sees it best from beside the lantern.</summary>
    public static void Gleams(Canvas canvas, Vector3 eye, float wide)
    {
        if (wide < .002f) return; var seen = canvas.Eye - eye; float far = seen.Length(); if (far is < .3f or > 30) return; seen /= far;
        canvas.Scene.Batches.Add(new(Shine, [new(Paint.Facing(eye + seen * .03f, seen, Vector3.UnitY, wide, wide), Vector4.One)]) { Id = "gleam", Passes = RenderPass.Color });
    }
}
