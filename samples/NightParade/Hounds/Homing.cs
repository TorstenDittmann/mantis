using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// Once the last sign in the teacher's hut can be made whole, the animals know it before anybody else. From the afternoon on they all go one way. Three hinds step over the road, crows fly over it without a sound, a wolf goes past and does not turn its head.
/// None of them is afraid, and none of them runs. Whoever stops sees the dog look the same way. Round the hut they stand between the trees, those who eat and those who are eaten, and look at its light.
/// It is no mark and no arrow, and nobody says a word about it.
/// </summary>
internal sealed class Homing
{
    private static readonly ConditionalWeakTable<ProjectGame, Homing> Games = []; public static Homing Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    internal static Vector3 Hut => field == default ? field = Ground.On(Isle.Of("hermit").At) : field;
    /// <summary>From the afternoon until the night is over, as long as the stroke has not been cut.</summary>
    internal static bool Now(ProjectGame w) => w.Chapter == Chapter.Free && w.Hour is > 15.5f or < 3 && w.Running == null && Tale.Eve.Called(w);

    private const float Near = 95; private const int Between = 70 * 60;
    /// <summary>What goes by, in turn. The number says how many.</summary>
    private static readonly (Kin? Kin, int Many)[] Turns = [(Kin.Hind, 3), (null, 7), (Kin.Wolf, 1), (Kin.Hind, 2), (null, 9), (Kin.Serow, 1), (Kin.Boar, 1)];
    internal sealed record Goer(Creature Body, Vector3 Line, float Pace) { public Vector3 Was; public int Held, Side = 1, Age; }
    public List<Goer> Going { get; } = []; public int Passed { get; private set; }
    private int _wait = 12 * 60, _turn, _still, _looks; private bool _treads; private Vector3 _from, _on; private int _flown = -1, _many; private readonly HashSet<Kin> _asked = [];
    private Creature[]? _round; private readonly Crow.Many _crows = new() { Size = 1.25f };
    /// <summary>For stages: the first of them comes at once.</summary>
    internal bool Eager;

    public static void Tick(ProjectGame w)
    {
        if (!Now(w)) { if (Games.TryGetValue(w, out var old)) { old.Lets(w); Games.Remove(w); } return; } Of(w).Lives(w);
    }
    private void Lets(ProjectGame w) { if (_treads) { _treads = false; if (w.Dog.Treads?.Act == "harks") w.Dog.Treads = null; } }
    private void Lives(ProjectGame w)
    {
        var h = w.Hunter; float far = Far(h.Feet, Hut); Looks(w, far); if (_flown >= 0 && ++_flown > 60 * 16) _flown = -1;
        for (int i = Going.Count - 1; i >= 0; i--)
        {
            var (c, line, pace) = Going[i]; var to = c.Feet + Scale(line, 8); var off = Flat(c.Feet - h.Feet); float near = Length(off);
            // What does not get on goes round by the side, and by the other side the next time.
            var g = Going[i]; if (w.Tick % 60 == 0) { if (Far(g.Was, c.Feet) < .5f * pace) (g.Held, g.Side) = (100, -g.Side); g.Was = c.Feet; } if (g.Held > 0) { g.Held--; to = c.Feet + Scale(Unit(Scale(line, .25f) + Scale(Right(line), g.Side)), 8); }
            // Round you, as round a stone.
            if (near < 3 && near > .1f) to = c.Feet + Scale(Unit(line + Scale(Unit(off), 1.2f * (3 - near))), 8); c.Begin(); c.Graze = c.Flight = 0; c.Alert = .25f; c.Watch = null; c.Do(c.Is == Kin.Wolf ? "wolf" : null); c.Walk(to, pace, .05f); c.Settle(w, false);
            if (near > 95 || ++g.Age > 5400 && near > 12 && !Sees(h, c.Feet) || near > 34 && Dot(line, off) > 0 && !Sees(h, c.Feet)) Going.RemoveAt(i);
        }
        Stands(w, far); if (Eager) { Eager = false; _wait = 0; } if (far < Near + 40 || w.Rival != null || h.Seated || w.Reading || Going.Count > 0 || _flown >= 0) return; if (_wait-- > 0) return;
        var (kin, many) = Turns[_turn++ % Turns.Length]; _wait = Comes(w, kin, many) ? Between + (int)(Between * .6f * SeededNoise.At(_turn, 3, 0, 9611)) : 120;
    }
    private static bool Sees(Blade.Hunter h, Vector3 at) => Dot(Unit(Flat(at - h.Feet)), h.Ahead) > .35f;

    /// <summary>Over the way before you, from where you do not look to where the hut is.</summary>
    private bool Comes(ProjectGame w, Kin? kin, int many)
    {
        var h = w.Hunter; var on = Unit(Flat(Hut - h.Feet)); float side = Dot(Right(on), h.Ahead) >= 0 ? 1 : -1; var over = h.Feet + Scale(h.Ahead, 11) + Scale(Right(on), side * 2);
        // Whoever walks is somewhere else by the time they come: they cross where you will be, along the road if you are on one.
        float speed = MathF.Min(3.2f, Far(h.Feet, h.FeetBefore) * 60), pace = kin == Kin.Wolf ? 2.3f : 1.95f; IReadOnlyList<Vector3>? road = null; float s = 0; if (speed > .5f) foreach (var bed in Isle.Beds) { var (at, off) = Onward.On(bed, h.Feet); if (off < 6) { (road, s) = (bed, at); break; } }
        Vector3 Meets(float time) { if (speed <= .5f) return over; float on = 13 + speed * time; if (road == null) return h.Feet + Scale(h.Ahead, on); float way = Dot(Flat(Onward.Point(road, s + 4) - Onward.Point(road, s - 4)), h.Ahead) >= 0 ? 1 : -1; return Onward.Point(road, s + way * on); }
        if (kin is not { } body) { if (Skies.Air.Dark(w) && Skies.Air.Night(w) > .9f) return false; (_from, _on, _many, _flown) = (over - Scale(on, 60), on, many, 0); w.Cue("wings", over - Scale(on, 20) + new Vector3(0, 9, 0), .35f); Passed++; return true; }
        // Its shape is fetched two seconds before it comes, whether it is there by then or not: nothing here may wait for the disk.
        if (_asked.Add(body)) { Pelts.Ahead(body); _turn--; return false; }
        for (float back = 14; back < 58; back += 4)
        {
            var start = Ground.On(Meets(back / pace) - Scale(on, back)); float far = Far(start, h.Feet); if (far < 22 || far > 88 || Sees(h, start) && far < 56 || start.Y < Isle.Sea + 1 || MathF.Abs(start.Y - h.Feet.Y) > 14) continue;
            for (int i = 0; i < many; i++) { var c = new Creature(body, i + _turn); c.Place(start - Scale(on, 3.4f * i) + Scale(Right(on), 1.9f * (i % 2) - .3f * i), on); Going.Add(new(c, on, pace - .04f * i)); } Passed++; return true;
        }
        return false;
    }

    /// <summary>When you stop, the dog looks where all of them go.</summary>
    private void Looks(ProjectGame w, float far)
    {
        var h = w.Hunter; var d = w.Dog; bool quiet = Far(h.Feet, h.FeetBefore) < .004f && d.Mood == Dogs.Heel && w.Rival == null && !h.Seated && !w.Reading && (d.Treads == null || _treads) && far > 30; _still = quiet ? _still + 1 : 0;
        if (_treads) { if (!quiet || ++_looks > 300) { Lets(w); _still = -1500; } return; } if (_still < 170 || Far(d.Feet, d.Before) > .003f || Far(d.Feet, h.Feet) > 7) return;
        (_treads, _looks) = (true, 0); var at = d.Feet; d.Treads = (at, at + Scale(Unit(Flat(Hut - at)), 20) + new Vector3(0, 2, 0), "harks", p => Ground.Height(p.X, p.Z)); w.Cue("whine", at, .3f);
    }

    private static readonly (Kin Kin, float Turn, float Off)[] Round = [(Kin.Hind, .2f, 15), (Kin.Hind, .42f, 17), (Kin.Wolf, .75f, 14), (Kin.Serow, 1.15f, 18), (Kin.Hind, 1.5f, 15), (Kin.Boar, 1.9f, 16), (Kin.Hind, 2.35f, 17), (Kin.Wolf, 2.65f, 15), (Kin.Hind, 3.4f, 16), (Kin.Wolf, 4.2f, 15), (Kin.Hind, 5.0f, 17), (Kin.Hind, 5.5f, 15)];
    /// <summary>Between the trees, in the last hour before it is dark and later. Whoever comes through them is let through.</summary>
    private void Stands(ProjectGame w, float far)
    {
        if (far > Near + 60) { _round = null; return; } if (_round == null)
        {
            foreach (var kin in (Kin[])[Kin.Hind, Kin.Wolf, Kin.Serow, Kin.Boar]) Pelts.Ahead(kin); var all = new List<Creature>();
            for (int i = 0; i < Round.Length; i++)
            {
                var (kin, turn, off) = Round[i]; for (int k = 0; k < 24; k++) { var (s, c) = SinCos(turn + .05f * (k % 6)); var at = Ground.On(Hut + new Vector3((float)s, 0, (float)c) * (off + 1.5f * (k / 6))); if (at.Y - Hut.Y is > 4.5f or < -7 || MathF.Abs(Ground.Height(at.X + .7f, at.Z) - Ground.Height(at.X - .7f, at.Z)) + MathF.Abs(Ground.Height(at.X, at.Z + .7f) - Ground.Height(at.X, at.Z - .7f)) > 1.1f || Ground.Around(at).Any(p => Far(p.Foot, at) < p.Radius + .9f) || all.Any(o => Far(o.Feet, at) < 2)) continue; var one = new Creature(kin, i); one.Place(at, Unit(Flat(Hut - at))); all.Add(one); break; }
            }
            _round = [.. all];
        }
        for (int i = 0; i < _round.Length; i++)
        {
            var c = _round[i];
            var off = Flat(c.Feet - w.Hunter.Feet); float near = Length(off); c.Begin(); c.Graze = c.Flight = 0; c.Alert = .3f; c.Do(c.Is == Kin.Wolf ? "wolf-sits" : null);
            if (near < 4.5f) { c.Do(c.Is == Kin.Wolf ? "wolf" : null); c.Watch = null; c.Walk(c.Feet + Scale(Unit(off), 3), 1.1f, .06f); } else
            {
                // One after the other looks round at who comes, and back to the light.
                c.Halt(); c.Watch = near < 16 && (w.Tick / 60 + i * 5) % 17 < 5 ? w.Hunter.Eyes : Hut + new Vector3(0, 1.6f, 0);
            } c.Settle(w, false);
        }
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n)) return; foreach (var g in n.Going) if (canvas.Sees(g.Body.Feet, 2, 90)) g.Body.Draw(canvas, 90, true); if (n._round != null) foreach (var c in n._round) if (canvas.Sees(c.Feet, 2, 80)) c.Draw(canvas, 80, true, 16);
        if (n._flown < 0) return; n._crows.Eye = canvas.Eye; float t = (n._flown + canvas.Blend) / 60;
        for (int i = 0; i < n._many; i++) { float own = Craft.Roll(i, 61), high = 8.5f + 3 * Craft.Roll(i, 62); var at = n._from + n._on * (8.4f * t - 2.2f * i - own) + Right(n._on) * ((i % 2 == 0 ? 1 : -1) * (.8f + .7f * i * .5f) + .4f * MathF.Sin(t * .9f + i)); at.Y = Ground.Height(at.X, at.Z) + high + .25f * MathF.Sin(t * 1.3f + i * 2); n._crows.Fly(at, n._on, .05f * MathF.Sin(t + i), t * 3.4f + own * 5, .75f, false); }
        n._crows.Draw(canvas.Scene);
    }

    /// <summary>For looks: "homing:1200,-200,90:2" lets the third of them go by there.</summary>
    internal void Begins(int turn) { _turn = turn; Eager = true; }
}
