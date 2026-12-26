using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The white vixen of the shut pass, before she wears any face. She hunts mice on the road behind the forty men in the snow. When she has seen you she sits down and looks at you for longer
/// than an animal does, and your dog lies down on your feet. Then she goes ahead, waits, and leaves the road. Behind her runs one line of small prints, straight as a string: whoever has looked
/// at it here knows it again when somebody with a lantern walks before him. Nobody says so.
/// </summary>
internal sealed class Vixen
{
    private static readonly ConditionalWeakTable<ProjectGame, Vixen> Games = [];
    public static Vixen Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    internal enum Does { Hunts, Sees, Leads, Flees, Gone }
    public Does Now { get; private set; }
    public Vector3 Feet, Ahead = new(-1, 0, 0); public FoxAct Act = FoxAct.Listens; public int Ticks; private float _pace, _went; private int _since, _still, _waits, _left, _mice, _prints; private bool _begun, _turned; private Vector3 _leap, _off, _lay; private Vector3? _look;
    public readonly FoxMotion Body = new(3); private FoxSight? _sight;

    /// <summary>The road from the forty men to the wolf shrine, and where on it she hunts.</summary>
    private static readonly Lazy<(IReadOnlyList<Vector3> Bed, float From, float To)> Way = new(() =>
    {
        Vector3 men = Isle.Of("snowmen").At, wolves = Isle.Of("wolves").At; var bed = Isle.Beds.MinBy(b => Onward.On(b, men).Off + Onward.On(b, wolves).Off)!; return (bed, Onward.On(bed, men).S, Onward.On(bed, wolves).S);
    });
    /// <summary>So many metres behind the forty men, and so many to the right of the middle of the road.</summary>
    public static Vector3 On(float far, float side = 0)
    {
        var (bed, from, to) = Way.Value; float way = to < from ? -1 : 1; var a = Onward.Point(bed, from + way * far); var b = Onward.Point(bed, from + way * (far + 1)); return Ground.On(a + Scale(Right(Unit(Flat(b - a))), side));
    }
    internal static float Along(Vector3 at) { var (bed, from, to) = Way.Value; return (Onward.On(bed, at).S - from) * (to < from ? -1 : 1); }
    private const float Starts = 44, Leaves = 118;

    private void Do(FoxAct act) { if (Act != act) (Act, Ticks) = (act, 0); }
    private void To(Does now) => (Now, _since) = (now, 0);
    private void Turn(Vector3 to, float share) { var way = Flat(to - Feet); if (Length(way) < .05f) return; way = Unit(way); if (Dot(way, Ahead) < -.9f) way = Right(Ahead); Ahead = Unit(Mix(Ahead, way, share)); }

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; if (Now == Does.Gone || w.Fact("fox") != "" || Far(h.Feet, On(Starts)) > 170) return;
        if (!_begun) { _begun = true; Feet = On(Starts, .6f); Ahead = Unit(Flat(On(Starts + 4) - Feet)); }
        Ticks++; _since++; _look = null; _still = Far(h.Feet, h.FeetBefore) < .004f ? _still + 1 : 0; float far = Far(h.Feet, Feet); var before = Feet;
        // A blade, an arrow or somebody who runs at her: then she is an animal like any other.
        bool afraid = Now is Does.Sees or Does.Leads && far < 26 && (h.Act == MantisProject.Blade.Act.Cut || h.Bow.Drawn > 0 || h.Bow.Flown.Count > 0) || Now != Does.Flees && far < (w.Fact("astray.snare") == "freed" ? 1.3f : 3.2f); if (afraid) { To(Does.Flees); w.Cue("whine", Feet, .5f); }
        switch (Now)
        {
            case Does.Hunts: Hunts(w, far); break;
            case Does.Sees:
                // She looks at you. After a while one is no longer sure who has found whom.
                _look = h.Eyes; Turn(h.Feet, .10f); Do(_since < 46 ? FoxAct.Stands : FoxAct.Sits); if (_since > 520 || _since > 240 && _still > 170 || far < 6.5f) To(Does.Leads); break;
            case Does.Leads: Leads(w, far); break;
            case Does.Flees: if (Length(_off) < .1f) _off = Aside(h.Feet); Goes(_off, 7.4f); if (far > 40 || _since > 420) Ends(w, "scared"); break;
        }
        if (Now is Does.Sees or Does.Leads && w.Rival == null) Lies(w);
        float went = Far(before, Feet); _went += went; float each = _pace > 4 ? .62f : FoxMotion.Stride; if (Act == FoxAct.Goes && _went > each) { _went = 0; Snowed.Of(w).Paw(w, Feet + Scale(Right(Ahead), _prints++ % 2 == 0 ? -.012f : .012f), Ahead, .088f, .70f); }
        float dark = Math.Clamp((w.Hour < 12 ? 6.6f - w.Hour : w.Hour - 17.4f) / 1.6f, 0, 1); Body.Tick(Feet, MathF.Atan2(Ahead.X, -Ahead.Z), Act, Ticks, _look, dark, MathF.Atan(Ground.Height(Feet.X + Ahead.X * .35f, Feet.Z + Ahead.Z * .35f) / .7f - Ground.Height(Feet.X - Ahead.X * .35f, Feet.Z - Ahead.Z * .35f) / .7f));
    }

    /// <summary>She listens, goes a little nearer, listens, and leaps. Two of three leaps are for nothing.</summary>
    private void Hunts(ProjectGame w, float far)
    {
        if (Act == FoxAct.Leaps)
        {
            if (Ticks == 1) _leap = Feet; if (Ticks == FoxMotion.Up) w.Cue("cloth", Feet, .3f);
            float t = Math.Clamp((Ticks - FoxMotion.Up) / (float)(FoxMotion.Down - FoxMotion.Up), 0, 1); Feet = Ground.On(_leap + Scale(Ahead, 1.7f * t));
            if (Ticks == FoxMotion.Down) { _mice++; var s = Snowed.Of(w); s.Dent(w, Feet + Scale(Ahead, .34f), .34f, .74f); s.Paw(w, Feet + Scale(Ahead, .1f) - Scale(Right(Ahead), .05f), Ahead, .09f, .7f); s.Paw(w, Feet + Scale(Ahead, .1f) + Scale(Right(Ahead), .06f), Ahead, .09f, .7f); w.Cue("splash", Feet, .25f); }
            if (Ticks < FoxMotion.Down + 84) return; Do(FoxAct.Stands);
        }
        bool sees = far < 19 && Ticks > 30; if (sees) { To(Does.Sees); return; }
        // Up and down on her piece of road, never far.
        float along = Along(Feet); var next = On(along > Starts + 9 ? Starts - 4 : along + 6, MathF.Sin(_mice * 2.4f) * 1.3f); if (along > Starts + 9) _turned = true; else if (along < Starts - 3) _turned = false; if (_turned) next = On(along - 6, -.8f);
        if (Act == FoxAct.Stands) { if (Ticks > 70) Do(FoxAct.Goes); }
        else if (Act == FoxAct.Goes) { Goes(next, .85f); if (Ticks > 150) Do(FoxAct.Listens); }
        else { _look = Feet + Scale(Ahead, 1.7f); if (Ticks > 190) Do(FoxAct.Leaps); }
    }

    /// <summary>She goes ahead as your dog does, and looks back. Where the road bends she goes in among the trees.</summary>
    private void Leads(ProjectGame w, float far)
    {
        var h = w.Hunter; float along = Along(Feet); if (along > Leaves) { if (Length(_off) < .1f) _off = Feet + Scale(Unit(Flat(On(Leaves, 30) - Feet)), 34); bool there = !Goes(_off, 2.4f); if (there || Far(Feet, On(Leaves)) > 16 && far > 16) Ends(w, "met"); return; }
        // She waits until you are near, but not for ever.
        _waits = _waits > 0 ? far < 12 ? 0 : _waits + 1 : far > 20 + 14 * _left ? 1 : 0; if (_waits > 900) { _waits = 0; _left++; } if (_waits > 0) { _look = h.Eyes; Do(FoxAct.Stands); _pace = 0; if (far > 60) Ends(w, "met"); return; }
        if (Act != FoxAct.Goes && Ticks < 30) return; Goes(On(along + 3, .5f), far < 9 ? 3 : 2.3f);
    }
    private bool Goes(Vector3 to, float pace)
    {
        var way = Flat(to - Feet); float far = Length(way); if (far < .15f) return false; Do(FoxAct.Goes); Turn(to, .10f); _pace = Mix(_pace, pace, .07f); var was = Feet; Feet = Ground.Walk(Feet, Scale(Ahead, MathF.Min(far, _pace / 60)), .16f);
        if (Far(was, Feet) < _pace / 60 * .4f) Ahead = Unit(Mix(Ahead, Right(Ahead), .25f)); return true;
    }
    private Vector3 Aside(Vector3 from) { var way = Unit(Flat(Feet - from)); var a = Right(On(Along(Feet) + 1) - On(Along(Feet))); return Feet + Scale(Unit(way + Scale(a, Dot(a, way) < 0 ? -1.4f : 1.4f)), 60); }

    /// <summary>It does not bark. It lies down on your feet, so that you cannot follow.</summary>
    private void Lies(ProjectGame w)
    {
        var d = w.Dog; var h = w.Hunter; if (d.Mood == Dogs.Away || d.Mood == Dogs.Hurt) return;
        if (d.Goes is { } at) { if (Far(at, _lay) < .1f && Far(h.Feet, _lay) > 3.4f) Up(w); return; }
        if (_still < 24 || Now == Does.Leads && _since > 400) return; _lay = Ground.On(h.Feet + Scale(Unit(Flat(Feet - h.Feet)), .55f)); d.Lies = true; d.Visit(_lay, Feet);
    }
    private void Up(ProjectGame w) { if (!w.Dog.Lies) return; w.Dog.Lies = false; w.Dog.Leave(); }
    private void Ends(ProjectGame w, string how) { To(Does.Gone); w.Facts["fox"] = how; w.Facts["fox.hour"] = w.Hour.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); Up(w); }

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); if (n._begun) FoxSight.Ready(FoxCoat.White); if (!n._begun || n.Now == Does.Gone || !canvas.Sees(n.Feet, 1.2f, 90)) return; (n._sight ??= new(n.Body)).Draw(canvas.Scene, canvas.Eye, canvas.Blend);
    }
}
