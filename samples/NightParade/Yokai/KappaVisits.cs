using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>
/// The kappa on a dry road, far from any pond. It steps out of the dark, waits until somebody asks for one of its blows, and does nothing by itself.
/// Whoever has the right answer is bowed to. The water runs out of its head, and it goes back to where it came from. Nobody can kill it here.
/// For the last night: Visits(from, to) in place of Place, then Ask as often as one likes, and Reply says how it went.
/// </summary>
internal sealed partial class Kappa
{
    /// <summary>The blows that one can ask for, and what answers them: step aside for push and leap, turn the blade into swipe and reach, or cut the arm that reaches.</summary>
    public static readonly string[] Questions = ["push", "leap", "swipe", "reach"];
    private Vector3? _from; private int _held; private bool _brushed;
    /// <summary>It is only here to ask.</summary>
    public bool Visiting => _from != null;
    /// <summary>It stands there and one may ask.</summary>
    public bool Waits => Visiting && _coming == "" && Reply != true && Mood == KappaMood.Rise && Far(Feet, Beside) <= .5f && Ticks > 12;
    /// <summary>How the last question went: true for the right answer, false for a hit, null as long as nothing is decided, also when it struck into the air or against a blade that only blocked.</summary>
    public bool? Reply { get; private set; }
    /// <summary>It has been answered, has bowed, and is gone.</summary>
    public bool Left => Visiting && Mood == KappaMood.Gone;

    /// <summary>It comes out of the dark at one place and walks to another.</summary>
    public void Visits(Vector3 from, Vector3 to)
    {
        _from = Ground.On(from); Reply = null; Place(from, to - from, KappaMood.Rise); Beside = Ground.On(to); Eyes = null; Pace = 1.15f; Motion.Full = 1; Health = 100;
    }
    /// <summary>
    /// One blow: push, leap, swipe or reach. If it stands too far away for it, it first walks up, and <see cref="Strikes"/> says when the blow begins.
    /// False when it cannot now: it is still on its way, in the middle of something, or somebody lies on the ground.
    /// </summary>
    public bool Ask(string blow)
    {
        if (!Waits || _coming != "" || Array.IndexOf(Questions, blow) < 0 || _w.Hunter.Act is Act.Down or Act.Held) return false; Reply = null; _coming = blow; Come(); return true;
    }
    private string _coming = "";
    /// <summary>Its blow has begun, or has just been made.</summary>
    public bool Strikes => Visiting && Mood is KappaMood.Sumo or KappaMood.Push or KappaMood.Leap or KappaMood.Swipe or KappaMood.Reach or KappaMood.Drag;
    private void Come()
    {
        var to = Flat(_w.Hunter.Feet - Feet); float far = Length(to), near = _coming switch { "push" => 2.3f, "swipe" => 2.2f, "reach" => 2.6f, _ => 4.4f };
        if (far > near) { Beside = _w.Hunter.Feet - Scale(Unit(to), near - .45f); Pace = 1.5f; return; }
        string blow = _coming; _coming = ""; _brushed = false; _last = blow; Ahead = Unit(to); Go(blow switch { "push" => KappaMood.Sumo, "leap" => KappaMood.Leap, "reach" => KappaMood.Reach, _ => KappaMood.Swipe }); _w.Cue("kappa-" + (blow == "push" ? "sumo" : blow), Head, 1);
    }

    /// <summary>What a visit does otherwise than a fight, before everything else in a tick. The pond is far away, and nothing here walks to it.</summary>
    private void Visit()
    {
        if (_coming != "") { if (Mood == KappaMood.Rise) Come(); else _coming = ""; }
        var h = _w.Hunter; bool blow = Mood is KappaMood.Push or KappaMood.Leap or KappaMood.Swipe or KappaMood.Reach;
        // It went past, and near enough that one had to do something about it.
        if (Mood is KappaMood.Push && Ticks is > 27 and < 52 || Mood is KappaMood.Leap && Ticks is > 30 and < 56) _brushed |= Far(Feet, h.Feet) < 2.8f;
        if (blow && !_hit && _brushed && Reply == null && Ticks > (Mood == KappaMood.Push ? 51 : 57)) Reply = true;
        if (Mood == KappaMood.Drag)
        {
            // On a dry road it cannot drag anybody anywhere. It holds on, and lets go.
            Reply = false; if (++_held > 150) { _held = 0; Release(true); } return;
        }
        _held = 0;
        if (Mood is KappaMood.Stalk or KappaMood.Fetch or KappaMood.Crawl or KappaMood.Dry) { if (Reply == true) Go(KappaMood.Bow); else Stays(); }
        if (Mood == KappaMood.Bow && Ticks > 205) { Beside = _from!.Value; Pace = .62f; Eyes = Beside + new Vector3(0, .6f, 0); Go(KappaMood.Rise); }
        if (Mood == KappaMood.Rise && Reply == true && Far(Feet, _from!.Value) < .6f) Go(KappaMood.Gone);
    }
    private void Stays() { Beside = Feet; Motion.Full = MathF.Max(Motion.Full, .6f); Go(KappaMood.Rise); }

    /// <summary>A cut on a visit. It hurts, and it is the right answer only for an arm that reaches.</summary>
    private float Nicked(int part, float force, Vector3 at)
    {
        if (Mood is KappaMood.Kneel or KappaMood.Dead or KappaMood.Gone) return 0; var push = Unit(Flat(Feet - _w.Hunter.Feet));
        if (part == Shell) { _w.Cue("stone", at, 1); _w.Cue("clash", at, .6f); Motion.Jolt(Scale(push, .05f)); return 0; }
        float cost = force * .27f; Hurt[part] += cost; Health = MathF.Max(60, Health - cost); _w.Cue("flesh", at, .6f); _w.Cue("cut", at, .8f); Motion.Jolt(Scale(push, .06f));
        if (part is ForeR or ArmR or ForeL or ArmL && Mood == KappaMood.Reach && !_hit && Ticks < 44) { _hit = true; Reply = true; Go(KappaMood.Stumble); _w.Cue("kappa-scream", Head, .8f); }
        // Whoever cuts a bowed neck is asked once more.
        else if (Mood == KappaMood.Bow && !Insulted) { Insulted = true; Reply = null; _w.Cue("kappa-cry", Head, 1); Stays(); }
        return cost;
    }
}
