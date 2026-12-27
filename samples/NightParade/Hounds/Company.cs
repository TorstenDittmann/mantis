using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Tale;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// On the last night whoever has been good to an animal does not walk alone. In each row of the parade one goes before you between the two files, if it has a reason to: the fox from the snare in the first one, the white one from the marsh
/// among those who do not breathe, and a wolf among the dolls. They have other ears than people. Before the row stands, long before a lantern is lifted, they sit down, and they get up a moment before it goes on. Nobody says so.
/// Beside the wet ones, whoever has killed a mother meets those whom she had. They do not come along, and they do nothing.
/// </summary>
internal sealed class Company
{
    private static readonly ConditionalWeakTable<ProjectGame, Company> Games = [];
    public static Company Of(ProjectGame w) => Games.GetValue(w, _ => new());

    /// <summary>Who it is, or nobody.</summary>
    internal enum Who { None, Fox, White, Wolf, Young }
    public Who Is { get; private set; } public bool Sits { get; private set; } public Vector3 Feet { get; private set; } public bool Here => Is != Who.None;
    private Vector3 _ahead; private float _pace; private int _ticks, _row = -1; private FoxAct _act = FoxAct.Sits;
    private FoxMotion? _body; private FoxSight? _sight; private Creature? _wolf; private Creature[]? _young;
    /// <summary>How many ticks before the row stands it knows. The lanterns rise half as long before.</summary>
    internal const int Knows = 100;

    private static Who Comes(ProjectGame w, int row) => row switch
    {
        0 => w.Fact("astray.snare") == "freed" ? Who.Fox : Who.None, 2 => w.Fact("fox.end") == "settled" ? Who.White : Who.None, 3 => w.Fact("wolves.walked") == "1" ? Who.Wolf : Who.None,
        1 => w.Facts.Any(f => f.Key.StartsWith("sow.", StringComparison.Ordinal) && f.Value == "dead") ? Who.Young : Who.None, _ => Who.None,
    };
    private float Off => Is == Who.Wolf ? -.32f : .30f;

    public void Tick(ProjectGame w)
    {
        if (w.Running is not Parade) { _row = -1; Is = Who.None; return; } var n = Parade.Of(w); if (n.S <= 0 || n.Row > 3) { Is = Who.None; _row = -1; return; }
        if (_row < 0) { if (Comes(w, 3) == Who.Wolf) Pelts.Ahead(Kin.Wolf); if (Comes(w, 1) == Who.Young) Pelts.Ahead(Kin.Shoat); }
        var h = w.Hunter; var (s, side) = Parade.Find(h.Feet); int k = n.Clock % (n.Goes + n.Stands); Sits = n.Held || k > n.Goes - Knows && k < n.Goes + n.Stands - 34; _ticks++;
        if (n.Row != _row) { _row = n.Row; Is = Comes(w, _row); Place(Is == Who.Young ? Parade.On(n.From + Parade.Long + 15, 3.7f) : Parade.On(s + 8, Off), Parade.Along(s).Ahead); }
        if (Is == Who.None) return;
        if (Is == Who.Young)
        {
            for (int i = 0; i < _young!.Length; i++) { var y = _young[i]; y.Begin(); y.Halt(); y.Graze = 0; y.Alert = 1; y.Watch = h.Eyes; if (Far(y.Feet, h.Feet) < 14) y.Face(h.Feet, .02f); y.Settle(w, false); } return;
        }
        // Before you, in the middle between the two files, where nobody else walks. Those beside it look over it.
        var to = Parade.On(s + (Is == Who.Wolf ? 8 : 7.8f), Off + .16f * SinCos(w.Tick * .011).Sin); float far = Far(Feet, to); if (far > 40) Place(to, Parade.Along(s).Ahead); bool goes = !Sits && far > (_pace > .1f ? .4f : 1.4f) || far > 9;
        if (Is == Who.Wolf)
        {
            var c = _wolf!; c.Begin(); c.Watch = null; if (goes) { c.Do("wolf"); c.Walk(to, Math.Clamp(.5f + far * .55f, .9f, 4.5f), .08f); } else { c.Halt(); c.Watch = h.Eyes; if (Sits && c.Pace < .1f) c.Do("wolf-sits"); else c.Do("wolf"); } _pace = c.Pace; Feet = c.Feet; c.Settle(w, false); return;
        }
        _pace = Mix(_pace, goes ? Math.Clamp(.4f + far * .55f, .8f, 3.4f) : 0, goes ? .08f : .2f); if (_pace < .06f) _pace = 0; if (goes) _ahead = Turn(_ahead, Unit(Flat(to - Feet)), .10f);
        if (_pace > 0) { var was = Feet; Feet = Ground.On(Ground.Walk(Feet, Scale(_ahead, _pace / 60), .16f)); if (goes && Far(was, Feet) < _pace / 60 * .4f) _ahead = Turn(_ahead, Right(_ahead), .12f); }
        var act = _pace > 0 ? FoxAct.Goes : Sits ? FoxAct.Sits : FoxAct.Stands; if (act != _act) (_act, _ticks) = (act, 0); _body!.Tick(Feet, MathF.Atan2(_ahead.X, -_ahead.Z), _act, _ticks, _pace > 0 ? null : h.Eyes, 1);
    }
    private void Place(Vector3 at, Vector3 ahead)
    {
        (Feet, _ahead, _pace) = (Ground.On(at), Unit(Flat(ahead)), 0);
        if (Is == Who.Wolf) { _wolf ??= new(Kin.Wolf, 1); _wolf.Place(Feet, _ahead); Pelts.Ahead(Kin.Wolf); } else if (Is is Who.Fox or Who.White) { _body = new(Is == Who.Fox ? 9 : 5); _sight = null; }
        else if (Is == Who.Young) { Pelts.Ahead(Kin.Shoat); _young ??= [.. Enumerable.Range(0, 5).Select(i => new Creature(Kin.Shoat, i))]; for (int i = 0; i < 5; i++) { float D(int q) => SeededNoise.At(i, q, 0, 9571) - .5f; _young[i].Place(Feet + Scale(_ahead, (i - 2) * .62f + .3f * D(1)) + Scale(Right(_ahead), .7f * D(2)), Scale(Right(_ahead), -1)); } }
    }

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (!Games.TryGetValue(w, out var n) || !n.Here) return; var at = n.Feet; if (!canvas.Sees(at, 2.5f, 60)) return;
        if (n.Is == Who.Wolf) n._wolf!.Draw(canvas, 60, true); else if (n.Is == Who.Young) foreach (var y in n._young!) y.Draw(canvas, 60); else { var coat = n.Is == Who.Fox ? FoxCoat.Red : FoxCoat.White; if (!FoxSight.Ready(coat)) return; (n._sight ??= new(n._body!, coat)).Draw(canvas.Scene, canvas.Eye, canvas.Blend); }
        // A cold edge from above and behind, so that it stands out from the wood and not in front of the lanterns.
        var from = at + new Vector3(0, 3.6f, 0) + Vector3.Normalize(Flat(at - canvas.Eye) + new Vector3(.01f, 0, 0)) * 1.8f; canvas.Lights.Add(LocalLight.Spot(from, new Vector3(.50f, .68f, 1) * 5, 8, Vector3.Normalize(at + new Vector3(0, .3f, 0) - from), .30f, .62f) with { Scatter = 0 });
    }
}
