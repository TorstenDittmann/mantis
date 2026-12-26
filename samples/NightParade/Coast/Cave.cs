using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// The cave of the diving women in the west bank, which only a boat reaches, and only at low water: a low way through the rock, where one lies on one's back and pulls the boat along a rope, and behind it a hall into which the light comes from below.
/// Eight women of Amagaura dived from here. Seven cloths hang over a shelf, each with a star sewn in one line, so that nothing else can wear it, and an eighth that lacks a stitch.
/// It lies inside the hill, so while the eyes are in it <see cref="CavePicture"/> draws it instead of the land.
/// Points: X to the side (south), Y up from the full sea, Z into the hill. Facts: "cave.been", "cave.cloths" and "cave.open" for what one has looked at, "cave.told" when Isa has spoken of it.
/// </summary>
internal sealed partial class Cave
{
    // ---------------------------------------------------------------- the shape

    public static readonly Vector3 Mouth = new(-259, Isle.Sea, 712), Hall = new(1.6f, 0, 27); public const float Long = 18.5f, Half = 1.9f, Roof = .55f, Round = 9, Deep = 5, Rope = .16f;
    public static readonly Matrix4x4 Place = Matrix4x4.CreateRotationY(-MathF.PI / 2) * Matrix4x4.CreateTranslation(Mouth);
    public static Vector3 On(float x, float y, float z) => new(Mouth.X - z, Mouth.Y + y, Mouth.Z + x);
    public static Vector3 In(Vector3 p) => new(p.Z - Mouth.Z, p.Y - Mouth.Y, Mouth.X - p.X);
    /// <summary>The way bends a little, so one does not see the hall from its beginning, but the light on the wall.</summary>
    public static float Middle(float z) => Hall.X * Easing.Smooth(Math.Clamp((z - 6) / 12, 0, 1));
    private static float Off(Vector3 q) => MathF.Sqrt((q.X - Hall.X) * (q.X - Hall.X) + (q.Z - Hall.Z) * (q.Z - Hall.Z));
    /// <summary>Whether a point lies in the way or in the hall.</summary>
    public static bool Within(Vector3 p) { var q = In(p); return q.Y is < 9 and > -Deep - 1 && (q.Z is > 1.2f and < 20 && MathF.Abs(q.X - Middle(q.Z)) < 2.4f && q.Y < 1 || Off(q) < Round + 1); }
    /// <summary>How high the ground is for a keel, or nothing outside.</summary>
    public static float? Floor(float x, float z) { var q = In(new(x, Isle.Sea, z)); return q.Z is > -6 and <= 18 ? MathF.Abs(q.X - Middle(q.Z)) < Half + .6f ? Isle.Sea - Deep : null : Off(q) < Round + 3 ? Isle.Sea - Deep : null; }

    /// <summary>Where the rock of the hall stands in the way of a point of the boat: which way it pushes, and how deep the point is in it, in metres.</summary>
    public static (Vector3 Way, float Deep) Rock(Vector3 at)
    {
        var q = In(at); float deep = Off(q) - 8.0f; var way = new Vector3(Hall.X - q.X, 0, Hall.Z - q.Z); if (q.Z < 19.5f && MathF.Abs(q.X - Middle(q.Z)) < Half - .3f) (deep, way) = (17.2f - q.Z, Vector3.UnitZ); if (q.Z - (Shelf.Z - 1.3f) is var shelf && MathF.Abs(q.X - Shelf.X) < 3.2f && shelf > deep) (deep, way) = (shelf, -Vector3.UnitZ);
        foreach (var (x, z, r) in Stones) { var from = new Vector3(q.X - x, 0, q.Z - z); if (r - from.Length() > deep) (deep, way) = (r - from.Length(), from); }
        return deep <= 0 ? default : (Unit(On(way.X, 0, way.Z) - On(0, 0, 0)), deep);
    }
    private static readonly (float X, float Z, float R)[] Stones = [(9.4f, 25, 2.1f), (-6.4f, 23, 1.8f), (8, 31.4f, 2.0f), (-3.2f, 34.6f, 1.8f)];

    /// <summary>Whether a boat fits below the stone.</summary>
    public static bool Passes(float hour) => Tides.Ebb(hour) > .62f;

    // ---------------------------------------------------------------- the way in and out

    private static readonly ConditionalWeakTable<ProjectGame, Cave> Games = [];
    public static Cave Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    private const float Before = -6, Behind = 23.5f, Lies_ = 80;
    /// <summary>One lies on one's back in the boat, and both hands are on the rope.</summary>
    public bool Lies { get; private set; } private bool _in; private float _s, _began, _pull, _pullWas, _beat, _beatWas, _down, _downWas, _fromHeads; private int _half; private Vector3 _from;
    /// <summary>How far the mast lies, from 0 to 1.</summary>
    public float Laid(float blend) => Easing.Smooth(float.Lerp(_downWas, _down, blend));

    private static (Vector3 At, float Heads) Way(float s, bool inward) { float x = Middle(s), ahead = Middle(s + .5f) - Middle(s - .5f); var goes = On(ahead, 0, 1) - On(0, 0, 0); if (!inward) goes = -goes; return (On(x, 0, s), MathF.Atan2(goes.X, goes.Z)); }
    private void Begin(ProjectGame w, Mine boat, bool inward)
    {
        (Lies, _in, _s, _began, _pull, _from, _fromHeads) = (true, inward, Math.Clamp(In(boat.To(default)).Z, Before, Behind), 0, 0, boat.To(default), boat.Turned); boat.Rig.Set(w, false, boat.To(Rig.Cleat)); w.Cue("wood", boat.To(new(0, 1, .5f)), .7f); w.Cue("rope-down", boat.To(Rig.Cleat), .4f);
        var h = w.Hunter; h.Seated = true; w.Once("[move] Pull yourself along the rope", 260);
    }
    private void End(ProjectGame w) { Lies = false; w.Hunter.Seated = false; w.Hunter.Low = 1.02f; if (_in && w.Fact("cave.been") == "") { w.Facts["cave.been"] = "1"; w.Speak("The sun is under the hill. It comes up through the water.", 420); } }
    /// <summary>After the water has moved the boat, the hands on the rope do.</summary>
    public void Tick(ProjectGame w, Mine boat, PlayerCommand input)
    {
        (_pullWas, _beatWas, _downWas) = (_pull, _beat, _down); bool within = Within(boat.To(default)); Waiting(w, boat); if (w.Fact("cave.way") != "") { w.Facts.Remove("cave.way"); Begin(w, boat, true); _began = Lies_; _down = _downWas = 1; } _down = Math.Clamp(_down + (Lies || within ? .02f : -.02f), 0, 1); if (!boat.Aboard && Lies) End(w); if (!Lies) return;
        var h = w.Hunter; h.Seated = true; h.Low = Mix(h.Low, .64f, .06f); _began++; float ready = Easing.Smooth(MathF.Min(1, _began / Lies_));
        if (_began < 70) h.Pitch += (.40f - h.Pitch) * .05f;
        _pull = Mix(_pull, _began > Lies_ * .7f ? Math.Clamp((float)input.MoveY, -1, 1) : 0, .10f); if (MathF.Abs(_pull) < .01f) _pull = 0; float a = _beat * MathF.PI, hard = MathF.Sin(a); hard *= hard;
        _beat += .023f * _pull; int half = (int)MathF.Floor(_beat); if (half != _half) { _half = half; w.Cue("rope-wet", w.Hunter.Eyes + new Vector3(0, .4f, 0), .28f); if (half % 3 == 0) w.Cue("wade", boat.To(new(half % 2 == 0 ? .8f : -.8f, 0, 1)), .12f); }
        _s += (_in ? 1 : -1) * .020f * _pull * (.35f + 1.3f * hard); var (at, heads) = Way(_s, _in); at.Y = boat.To(default).Y; float turn = (float)Math.IEEERemainder(heads - _fromHeads, 2 * Math.PI);
        boat.Put(Mix(_from with { Y = at.Y }, at, ready), _fromHeads + turn * ready, ready);
        if (_s > Behind && _in || _s < Before && !_in) End(w); else if (_s < Before - .3f || _s > Behind + .3f) { _in = !_in; End(w); }
    }
    /// <summary>Where the hands have the rope, and which way it runs. While one pulls, the other reaches ahead.</summary>
    public (Vector3 Left, Vector3 Right, Vector3 Way)? Grips(ProjectGame w, Canvas canvas)
    {
        if (!Lies || _began < 40) return null; var eye = In(canvas.Eye); float beat = float.Lerp(_beatWas, _beat, canvas.Blend) / 2, sign = _in ? 1 : -1; Vector3 Hand(float phase)
        {
            float u = beat + phase; u -= MathF.Floor(u); float ahead = u < .6f ? float.Lerp(.68f, .42f, u / .6f) : float.Lerp(.42f, .68f, Easing.Smooth((u - .6f) / .4f)), falls = u < .6f ? 0 : .09f * MathF.Sin((u - .6f) / .4f * MathF.PI), z = eye.Z + sign * ahead; return On(Middle(z), Rope - falls, z);
        }
        return (Hand(.5f), Hand(0), Unit(On(Middle(eye.Z + sign) - Middle(eye.Z), 0, sign) - On(0, 0, 0)));
    }

    // ---------------------------------------------------------------- what the hands find

    public static readonly Vector3 Shelf = new(3.2f, .62f, 34.1f);
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) yield break;
        if (w.Fact("cave.open") != "" && w.Fact("cave.told") == "" && w.Running == null && Neighbours.Of(w)["isa"] is { Settled: true } isa && Far(isa.Feet, w.Hunter.Feet) < 5) yield return new("cave.isa", isa.Feet + new Vector3(0, .8f, 0), "Ask Isa about the eighth cloth", g => { g.Facts["cave.told"] = "1"; g.Friends++; g.Speak("“Eight of us dived there,” says Isa. “The sea sends up one who has your own face, and holds out a shell to you. The star tells you which of the two you are.” She looks for her thimble. “Mine lacks a stitch. When I sew it, I am done with waiting for them.”", 760); }) { Reach = 3 };
        foreach (var shows in Shells(w)) yield return shows; var boat = Mine.Of(w); if (!boat.Aboard || boat.Busy(w)) yield break; var n = Of(w); foreach (var answer in Answers(w, n, boat)) yield return answer; if (n.Lies || n._waits > 0) yield break; var q = In(boat.To(default)); bool low = Passes(w.Hour);
        if (q.Z is > -13 and < 0 && MathF.Abs(q.X) < 7)
        {
            if (low) yield return new("cave.in", On(0, Rope, -.6f), "Lay the mast down and lie back", g => Of(g).Begin(g, Mine.Of(g), true)) { Reach = 14 };
            else yield return new("cave.shut", On(0, .3f, -.4f), "Look at the low hole", g => g.Speak("The sea stands up to the stone. At low water a boat would go through.", 360)) { Reach = 14 };
        }
        if (!Within(boat.To(default))) yield break;
        if (Off(q) < 6.5f) yield return low ? new("cave.out", On(Middle(18), Rope, 17.5f), "Lie back and pull yourself out", g => Of(g).Begin(g, Mine.Of(g), false)) { Reach = 14 } : new("cave.wait", On(Middle(18), .1f, 17.5f), "Wait until the sea falls", g => Of(g)._waits = 1) { Reach = 14 };
        yield return new("cave.cloths", On(Shelf.X - .9f, Shelf.Y + 1.1f, Shelf.Z), "Look at the seven cloths", g => { g.Facts["cave.cloths"] = "1"; g.Speak("Seven cloths for the hair. On each a star, sewn in one line that comes back to where it began. Below each lies what its woman dived with.", 560); }) { Reach = 9 };
        foreach (var stitch in Stitches(w)) yield return stitch; if (w.Fact("cave.whole") == "" && w.Fact("cave.shell") != "star") yield return new("cave.open", On(Shelf.X + 1.75f, Shelf.Y + 1.2f, Shelf.Z), "Look at the eighth cloth", g => { g.Facts["cave.open"] = "1"; g.Speak("Nothing lies below the eighth. Its star lacks one stitch, and the needle still hangs from the thread.", 480); }) { Reach = 9 };
    }
    /// <summary>One lies down in the boat until the sea has fallen again.</summary>
    private int _waits; private const int Closes = 100, Dark = 80, Opens = 110;
    private void Waiting(ProjectGame w, Mine boat)
    {
        if (_waits == 0) return; if (_comes > 0) { Visit(w, boat); return; } var h = w.Hunter; h.Seated = true; h.Low = Mix(h.Low, .64f, .06f); if (++_waits == Closes + 10 && Comes(w, boat)) return; if (_waits == Closes + Dark / 2) w.Hour = w.Hour is > 9 and < 17 ? 14.7f : 6.9f; if (_waits is Closes + 10 or Closes + 50) w.Cue("wade", h.Eyes, .3f);
        if (_waits < Closes + Dark + Opens) return; _waits = 0; h.Seated = false; h.Low = 1.02f; Wakes(w);
    }
    /// <summary>How far the eyes are closed: while one waits, and for a moment where the edge of the stone goes over the face.</summary>
    public static float Lid(ProjectGame w, float blend)
    {
        if (!Games.TryGetValue(w, out var n)) return 0; float waits = 0; if (n._comes > 0) return n.Shut(blend); if (n._waits > 0) { float t = n._waits - 1 + blend; waits = Easing.Smooth(Math.Clamp(t < Closes ? (t - 30) / (Closes - 30) : t < Closes + Dark ? 1 : 1 - (t - Closes - Dark) / 70, 0, 1)); }
        if (!n.Lies) return waits; float z = In(w.Hunter.Eyes).Z; return MathF.Max(waits, Easing.Smooth(1 - MathF.Abs(z - 1.2f) / 1.1f));
    }

    /// <summary>cave:mouth before the hole at low water, cave:way on the rope, cave:hall in the light, cave:shut in the hall when the sea is high, and cave:twin (or cave:noon) when something comes up.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        Mine.Stage(w, ["row", "out"]); float z = words[1] == "mouth" ? -9 : words[1] == "way" ? 5 : 24; w.Hour = words[1] is "shut" or "twin" ? 21 : words[1] == "noon" ? 12 : 9; if (words[1] is "twin" or "noon") { w.Facts["cave.cloths"] = w.Facts["cave.open"] = "1"; Of(w)._waits = Closes; if (words.Length > 2) Of(w)._says = words[2]; } var at = On(Middle(z), 0, z); w.Facts["boat.at"] = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{at.X} {at.Z} {-Math.PI / 2:0.000}"); w.Facts["boat.shown"] = "out"; if (words[1] == "way") w.Facts["cave.way"] = "1"; return (at, Math.PI / 2);
    }
}
