using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Great;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// Every foot in the snow: yours, those of your dog, and those of whoever calls <see cref="Foot"/> or <see cref="Paw"/>. New snow fills them in the course of a few minutes, so an old
/// line is shallow and a fresh one deep. Nothing here reaches the rules, but it always tells the truth about them.
/// </summary>
internal sealed class Snowed
{
    private static readonly ConditionalWeakTable<ProjectGame, Snowed> Games = [];
    public static Snowed Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    private SnowTracks? _all; private float _went, _ran; private int _steps, _paws, _last;
    private static SnowTracks Fresh() => new(new WeatherTimeline(7, null, new WeatherKey(0) { Snow = .12f, Temperature = -2 }), 1024, .025f) { Thickness = .10f };

    /// <summary>Whether there is enough snow at a place to take a print. The ice of the lake takes none.</summary>
    public static bool Lies(ProjectGame w, Vector3 at) => Tarn.Shore(at) > -.2f && Air.Over(w, at).White > .3f;
    private void Press(ProjectGame w, Vector3 from, Vector3 to, float wide, float deep)
    {
        int now = (int)Math.Min(int.MaxValue, w.Tick); if (_all == null || now < _last) _all = Fresh(); _last = now; _all.Press(new(now, Ground.On(from), Ground.On(to), wide, deep));
    }

    /// <summary>A sandal of straw. The heel goes in first and deepest.</summary>
    public void Foot(ProjectGame w, Vector3 at, Vector3 ahead, bool left, float size = 1)
    {
        if (!Lies(w, at)) return; float side = left ? -1 : 1; var foot = at + Scale(Right(ahead), .085f * side * size); var way = Unit(ahead + Scale(Right(ahead), .14f * side));
        Press(w, foot - Scale(way, .10f * size), foot - Scale(way, .05f * size), .085f * size, .70f); Press(w, foot - Scale(way, .05f * size), foot + Scale(way, .08f * size), .080f * size, .52f); Press(w, foot + Scale(way, .07f * size), foot + Scale(way, .12f * size), .100f * size, .64f);
    }
    /// <summary>One paw. In soft snow its toes draw a short line before they lift.</summary>
    public void Paw(ProjectGame w, Vector3 at, Vector3 ahead, float wide = .065f, float deep = .55f)
    {
        if (!Lies(w, at)) return; Press(w, at - Scale(ahead, wide * .16f), at + Scale(ahead, wide * .22f), wide, deep); Press(w, at + Scale(ahead, wide * .4f), at + Scale(ahead, wide * 1.5f), wide * .45f, deep * .28f);
    }
    /// <summary>Something that was drawn through it.</summary>
    public void Line(ProjectGame w, Vector3 from, Vector3 to, float wide, float deep) { if (Lies(w, from)) Press(w, from, to, wide, deep); }
    /// <summary>A body that lay or fell there.</summary>
    public void Dent(ProjectGame w, Vector3 at, float wide, float deep) { if (Lies(w, at)) Press(w, at, at, wide, deep); }

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; var way = Flat(h.Feet - h.FeetBefore); float went = Length(way);
        if (went is > .002f and < 1) { _went += went; if (_went > .70f) { _went = 0; Foot(w, h.Feet, h.Ahead, _steps++ % 2 == 0); } }
        var d = w.Dog; if (d.Mood == Dogs.Away) return; bool wears = Whiteout.Wears(w); way = Flat(d.Feet - d.Before); went = Length(way);
        if (went is > .002f and < 1) { _ran += went; if (wears && _ran > FoxMotion.Stride) { _ran = 0; Paw(w, d.Feet + Scale(Right(d.Ahead), _paws++ % 2 == 0 ? -.012f : .012f), d.Ahead, .13f, .78f); } else if (!wears && _ran > .31f) { _ran = 0; Paw(w, d.Feet + Scale(Right(d.Ahead), _paws++ % 2 == 0 ? -.055f : .055f), d.Ahead, .115f, .66f); } }
    }

    /// <summary>Called when the weather is in the picture.</summary>
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (canvas.Scene.Weather is { SnowCover: > 0 } && !Great.Fireside.Snowy(w) && Of(w)._all is { } all) all.Update(canvas.Scene, Of(w)._last = (int)Math.Min(int.MaxValue, w.Tick));
    }
}
