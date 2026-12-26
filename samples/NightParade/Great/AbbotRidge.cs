using System.Numerics;
using Mantis.Core;
using MantisProject.Blade;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The second half, on the ridge of the hall. It is three steps wide and fourteen long, and there are no fans up there. He asks along it, and he blows across it. Whoever has friends in the yard is not alone:
/// they turn their fans. Whoever steps too far slides down the bark and over the eaves, and he comes to fetch them.
/// </summary>
internal sealed partial class Abbot
{
    /// <summary>Half the width on which one can stand, and half of the length.</summary>
    private const float Stands = 1.5f, Long = 6.5f;
    /// <summary>He argues up there now, and not in the yard.</summary>
    public bool Top { get; private set; }
    /// <summary>For the tests: how often he has taken you up, how often you slid down, and how often somebody in the yard has turned a fan for you.</summary>
    public int Taken, Slid, Helped;
    /// <summary>Which way he blows across the ridge, for the leaves. Null while he does not.</summary>
    public Vector3? Across => Mood == Sermon.Gales ? Scale(Side, _gale) : null;
    private bool _wants; private int _gale = 1, _slid = -9999, _asked = -9999, _friends = -1; private Vector3 _eaves; private float _perch;

    private static Vector3 Middle => Mix(LongWind.Ridge.From, LongWind.Ridge.To, .5f); private static Vector3 Axis => Unit(LongWind.Ridge.To - LongWind.Ridge.From); private static Vector3 Side => Right(Axis);
    private static float At_(Vector3 p) => Dot(Flat(p - Middle), Axis); private static float Off(Vector3 p) => Dot(Flat(p - Middle), Side);
    private static Vector3 On(float along) => Middle + Scale(Axis, Math.Clamp(along, -Long, Long));
    /// <summary>Somebody stands on the ridge or on the step beside it.</summary>
    public static bool Aloft(Vector3 p) => p.Y > Middle.Y - 1.1f && p.Y < Middle.Y + 1.2f && MathF.Abs(Off(p)) < Stands && MathF.Abs(At_(p)) < 7.1f;
    /// <summary>The place under a point: the ridge while he argues there, or the yard.</summary>
    private Vector3 Under(Vector3 p) => Top ? On(At_(p)) : Ground.On(p);

    /// <summary>What happens to whoever is up there. Nobody falls to their death: one slides, and it costs time, a little blood and some pride.</summary>
    private void Slips(Hunter h)
    {
        if (h.Act == Act.Held || h.Feet.Y < Yard + 3 || Aloft(h.Feet) || h.Deck != null) return;
        float Up(Vector3 p) => LongWind.Roof(p.X, p.Z) ?? -99; float here = Up(h.Feet); if (here < 0) return; var x = new Vector3(.3f, 0, 0); var z = new Vector3(0, 0, .3f); var out_ = Unit(new Vector3(Up(h.Feet - x) - Up(h.Feet + x), 0, Up(h.Feet - z) - Up(h.Feet + z)) + Scale(Side, Off(h.Feet) > 0 ? .02f : -.02f));
        if (Age - _slid > 200) { _slid = Age; if (Hostile) Slid++; _w.Cue("claws-bark", h.Feet, 1); if (Slid == 1 && Hostile) _w.Once("The bark is wet. You slide.", 90); }
        h.Shove(Scale(out_, .055f + .0011f * Math.Min(70, Age - _slid))); if ((Age - _slid) % 13 == 6) _w.Cue("claws-bark", h.Feet, .6f); if (Up(h.Feet + Scale(out_, .9f)) > 0) return;
        // Over the eaves. It is five metres, and down there lies what the nine have swept together.
        _eaves = h.Feet; long from = _w.Tick; h.Throw(Scale(out_, 2.6f), .1f, Hostile ? 9 : 0); var end = Ground.Height(h.Feet.X + out_.X * 2.6f, h.Feet.Z + out_.Z * 2.6f); _w.Cue("whoosh", h.Feet, .8f);
        h.Deck = by => { float k = Math.Clamp((_w.Tick - from + 1) / (float)Hunter.Flies, 0, 1); var p = h.Feet + Flat(by); p.Y = float.Lerp(_eaves.Y, end, k * k); if (k >= 1) { h.Deck = null; _w.Cue("leaves", p, 1.2f); } return p; };
        if (!Hostile) return; Says(Slid == 1 ? "“Oh,” he says up there. “You have left.”" : Slid == 2 ? "“Everybody leaves,” he says." : "“Was it something I said?”", 170);
    }

    /// <summary>Whether he now does something that belongs to the ridge. True if the tick is his.</summary>
    private void Heights(Hunter h)
    {
        if (!Hostile) return; bool up = Aloft(h.Feet);
        // Whoever is down again is fetched, and whoever climbs up by themselves is welcome.
        if (Top && !up && h.Act != Act.Held && Age - _slid > 150 && h.Feet.Y < Yard + 3 && Mood is Sermon.Waits or Sermon.Walks or Sermon.Gales or Sermon.GetsUp or Sermon.Circles) { Top = false; _wants = true; if (Flies) Chooses(h); else Go(Sermon.Crouches); }
    }
    /// <summary>A lesson that is worth it is held where one can see something.</summary>
    private void Fetches(Hunter h)
    {
        // Slower than when he asks, with open hands. One can step aside, and then he lies in the yard like before.
        if (Ticks == 1) { _w.Cue("abbot-dives", Feet, .8f); if (Taken == 0) Says("“Come up! One cannot see anything down here!”", 150); _long = 64; } if (Ticks <= 34) { _spot = h.Feet; _dir = Unit(Flat(_spot - _start)); }
        Ahead = Turn(Ahead, _dir, .2f); float k = Ticks / (float)_long; var end = Ground.On(_spot + Scale(_dir, 1.2f)) + new Vector3(0, .5f, 0); var next = Bend(_start, Ground.On(_spot - Scale(_dir, 3.4f)) + new Vector3(0, .9f, 0), end, k * (.62f + .38f * k)); _go = Scale(next - Feet, 60); Feet = next;
        if (k > .55f && !h.Dodging && !h.Flying && Length(Flat(Heart - h.Feet)) < 1.35f) { Taken++; _start = Feet; _perch = -2.6f; h.Seated = false; h.Seized(); _w.Cue("seized", Heart, .8f); _w.Cue("abbot-beat", Heart, 1.3f); Go(Sermon.Carries); return; }
        if (k >= 1) { Missed++; _most = 5.5f; Falls_(); if (Missed is 1 or 3) _w.Once("He wanted to take you with him.", 100); }
    }
    /// <summary>The second half from its first moment: you at one end, he at the other.</summary>
    public void Begins(Hunter h)
    {
        (Health, Glad, _stormed, Top, Pride, Taken, _perch) = (48, true, true, true, 3, 1, -2.6f); h.Place(On(_perch), Axis); h.Feet = h.FeetBefore = On(_perch); Feet = On(3.4f); Ahead = Scale(Axis, -1); (_from, _faced) = (Feet, Ahead); Go(Sermon.Waits); Stand(); Array.Copy(Body, Before, Body.Length);
    }
    private const int Carried = 118;
    /// <summary>He has you, and you do not look at him any more but down.</summary>
    internal bool Soars => Mood == Sermon.Carries && Ticks > 11;
    private void Carries(Hunter h)
    {
        float k = Ticks / (float)Carried, s = k * k * (3 - 2 * k); var end = On(_perch) + new Vector3(0, 1.9f, 0); var out_ = Scale(Unit(Flat(_start - Middle)), 7); var high = Mix(_start, end, .5f) with { Y = end.Y + 4.5f } + out_; var next = Bend(_start, high, end, s); _go = Scale(next - Feet, 60); Feet = next; if (Length(Flat(_go)) > 1.5f) Ahead = Turn(Ahead, Unit(Flat(_go)), .07f); if (Ticks % 24 == 12) _w.Cue("abbot-beat", Heart, 1.2f);
        // While the wing is before your eyes, your head falls forward. When it opens, the yard with its lamps is already small under your feet, and only near the ridge you look up again.
        if (Ticks == 14) { _w.Facts["wind.fight"] = "ridge"; if (!Top) _w.Facts["wind.lights"] = _w.Tick.ToString(); } if (Ticks is > 12 and < 20) { h.Pitch = h.PitchBefore = -1.02f; } else if (Ticks > 74) h.Pitch += (-.06 - h.Pitch) * .07;
        // You hang in front of him, held at the collar.
        var hangs = Feet + Scale(Ahead, .75f) - new Vector3(0, 1.15f, 0); h.Feet = Ticks < 10 ? Mix(h.Feet, hangs, .3f) : hangs; if (Ticks > Carried - 16) h.Feet = Mix(h.Feet, On(_perch), Easing.Smooth((Ticks - Carried + 16) / 16f)); if (Ticks < Carried) return;
        h.Feet = On(_perch); h.Freed(default); Top = true; _wants = false; _w.Facts["wind.fight"] = "ridge"; _w.Cue("tread", h.Feet, .8f); if (Taken == 1) Says("“There. Now say it again.”", 200); _start = Feet; Go(Sermon.Lands);
    }
    /// <summary>Three stabs, and he lets go. What is under you then is up to you.</summary>
    public override void Stabbed(int count)
    {
        if (Mood != Sermon.Carries) return; _w.Cue("flesh", Heart, .7f); Lose(.8f, 3); if (count < 4) return; var h = _w.Hunter; h.Freed(default); Answered(); _w.Facts["wind.fight"] = Top ? "ridge" : "1"; long from = _w.Tick; float high = h.Feet.Y, end = LongWind.Roof(h.Feet.X, h.Feet.Z) ?? Ground.Height(h.Feet.X, h.Feet.Z); h.Throw(Scale(Unit(Flat(_go)), 1.5f), .1f, MathF.Min(14, 2.2f * (high - end)));
        h.Deck = by => { float k = Math.Clamp((_w.Tick - from + 1) / (float)Hunter.Flies, 0, 1); var p = h.Feet + Flat(by); float low = LongWind.Roof(p.X, p.Z) ?? Ground.Height(p.X, p.Z); p.Y = MathF.Max(low, float.Lerp(high, end, k * k)); if (k >= 1) h.Deck = null; return p; }; _wants = true; Lifted();
    }
    /// <summary>He sets himself down at the other end, as on a branch.</summary>
    private void Alights()
    {
        float k = Easing.Smooth(Ticks / 58f); var end = On(-MathF.Sign(_perch) * 3.4f); var next = Bend(_start, Mix(_start, end, .6f) + new Vector3(0, 3.4f, 0), end, k); _go = Scale(next - Feet, 60); Feet = next; if (Ticks == 20) _w.Cue("abbot-beat", Heart, 1); if (Ticks < 58) return; Feet = end; _pecks = 0; Go(Sermon.Walks);
    }

    /// <summary>How often in a row nobody has answered him. After two he no longer believes it.</summary>
    public int Quiet => _silent;
    /// <summary>For the leaves and the pose: how hard it blows across the ridge, from 0 to 1.</summary>
    public float Blowing => Mood != Sermon.Gales ? 0 : Easing.Smooth((Ticks - 40) / 14f) * (1 - Easing.Smooth((Ticks - 98) / 12f));
    /// <summary>He opens both wings, and the wind goes across. Whoever crouches stays. Whoever has crept close to him meanwhile finds him out of breath.</summary>
    private void Gales(Hunter h)
    {
        if (Ticks == 1) { _gale = _dice.Chance(.5f) ? 1 : -1; _bled = 0; _w.Cue("cloth", Heart, 1.3f); } if (Ticks == 14 && _gales++ < 2) _w.Tell("He opens his wings to the wind. Crouch.", 130); if (Ticks is 36 or 60 or 84) { _w.Cue("whoosh-big", h.Feet, 1.1f); _w.Cue("abbot-beat", Heart, .8f); }
        float blows = Blowing; if (blows > 0 && Aloft(h.Feet)) { h.Shove(Scale(Side, _gale * blows * (h.Crouched ? .003f : .040f))); if (!h.Crouched && h.Shake < .3f) h.Shake = .3f; }
        if (Ticks == 112) _w.Cue("breath", Head, 1.1f); if (Ticks > 196) Go(Sermon.Crouches);
    }
    private int _gales; private bool Spent => Mood == Sermon.Gales && Ticks > 104;

    /// <summary>Those in the yard who like you. You have whispered to them, eaten with them, or answered the lesson, and you have not shouted.</summary>
    private static int Friends(ProjectGame w) { int n = 0; foreach (string f in (string[])["wind.whispered", "wind.ate"]) if (w.Fact(f) != "") n++; if (w.Fact("wind.lesson") is "answered" or "unknown") n++; if (Tenth.Hangs(w)) n++; if (w.Fact("wind.loud") != "") n--; return Math.Max(0, n); }
    private readonly List<(long At, int Fan, int Way)> _turning = [];
    private void Turning() { for (int k = _turning.Count - 1; k >= 0; k--) if (_w.Tick >= _turning[k].At) { LongWind.Turn(_w, _turning[k].Fan, _turning[k].Way); _turning.RemoveAt(k); } }
    /// <summary>While he hangs over the ridge, one of the nine may turn a fan. The first is always the youngest.</summary>
    private void Fans(Hunter h, Vector3 toward)
    {
        if (!Top || Ticks != 10) return; if (_friends < 0) { _friends = Friends(_w); if (Patient) _friends = Math.Max(2, _friends + 1); if (_friends == 0) { _w.Tell("Nine faces look up from the yard. Nobody moves.", 220); return; } } if (_friends == 0 || Age - _asked < (Patient ? 700 : 1300)) return; _asked = Age; _friends--;
        Span<int> was = stackalloc int[3]; for (int i = 0; i < 3; i++) was[i] = LongWind.Tall(_w, i); int goal = 0; for (int q = 0; q < 4; q++) { goal = q; if (Dot(LongWind.Toward(q), toward) < -.6f) break; }
        // One begins, and the others do as he does.
        int first = (Helped) % 3; for (int k = 0; k < 3; k++) { int i = (first + k) % 3; if (was[i] == goal) continue; if (k == 0) LongWind.Turn(_w, i, goal); else _turning.Add((_w.Tick + k * 13, i, goal)); _fans[i] = goal; } Helped++; _w.Facts["wind.helps"] = Helped.ToString(); _last = -1; _w.Tell(Helped == 1 ? "Down in the yard the youngest has turned his fan." : Helped == 2 ? "The one with the broom has turned his." : "And now a third.", 200);
    }
    /// <summary>He is bound to the ridge as long as he walks there.</summary>
    private void Keeps_() { if (!Top || Flies) return; var on = On(At_(Feet)); Feet = Mix(Feet, on, Mood is Sermon.Crashes ? .2f : .35f); }
}
