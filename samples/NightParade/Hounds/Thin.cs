using System.Numerics;
using Mantis.Core;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// Where the slot lies that nobody sees: a crack in the hill, five metres wide and as deep as a house, over which the wind has built a roof of snow. It runs along x, from a blind end in the hill to where the slope falls away
/// and one can walk into it. Points are metres along it, up from its floor, and across, with the road on the side of the larger z.
/// </summary>
internal static class Slot
{
    public const float From = -10, To = 31, RoofTo = 9.5f, Base = 22;
    public static readonly Vector3 Middle = new(-939.378f, 0, -554.577f), Dir = new(.97693f, 0, -.21357f), Near = new(.21357f, 0, .97693f);
    public static readonly Matrix4x4 Its = new(Dir.X, 0, Dir.Z, 0, 0, 1, 0, 0, Near.X, 0, Near.Z, 0, Middle.X, Base, Middle.Z, 1);

    private static float Smooth(float a, float b, float x) => Easing.Smooth(Math.Clamp((x - a) / (b - a), 0, 1));
    /// <summary>It is not straight, because no stone breaks along a ruler.</summary>
    public static float Mid(float l) => .55f * SinCos(l * .23 + .8).Sin + .28f * SinCos(l * .61).Sin - .39f;
    /// <summary>Half its width, above and at the foot.</summary>
    public static float Rim(float l) => (.5f + 2.0f * Smooth(-10.5f, -5, l) + 1.3f * Smooth(12, 30, l)) * (1 + .10f * SinCos(l * .83 + 2).Sin);
    public static float Foot(float l) => .25f + 1.05f * Smooth(-9.5f, -5.5f, l) + .45f * Smooth(12, 30, l);
    /// <summary>Its floor falls toward the light. At the blind end stones have come down.</summary>
    public static float Bed(float l) => -.045f * l + 2.6f * Smooth(-6.5f, -10, l) + .10f * SinCos(l * 1.3).Sin;

    public static (float L, float Z) In(float x, float z) { float dx = x - Middle.X, dz = z - Middle.Z; return (dx * Dir.X + dz * Dir.Z, dx * Near.X + dz * Near.Z); }
    public static Vector3 At(float l, float y, float z) => new(Middle.X + Dir.X * l + Near.X * z, Base + y, Middle.Z + Dir.Z * l + Near.Z * z);
    /// <summary>The land at a point, seen from the floor of the slot.</summary>
    public static float High(float l, float z) { var p = At(l, 0, z); return Ground.Height(p.X, p.Z) - Base; }

    public static float Dig(float x, float z, float land)
    {
        if (x is < -954 or > -905 || z is < -575 or > -538) return land; var (l, k) = In(x, z); if (l is < From - 1.5f or > To + 2) return land; float off = MathF.Abs(k - Mid(l)), rim = Rim(l), foot = Foot(l); if (off >= rim || l < From) return land;
        return MathF.Min(land, Mix(Base + Bed(l), land, Smooth(foot, rim, off) * .999f));
    }
    /// <summary>Where nothing grows: in it, on its roof, and on the smooth snow around that.</summary>
    public static bool Tended(Vector3 p) { if (p.X is < -958 or > -900 || p.Z is < -580 or > -532) return false; var (l, k) = In(p.X, p.Z); return l is > From - 2.5f and < To + 3 && MathF.Abs(k - Mid(l)) < Rim(l) + (l < RoofTo + 3 ? 2.3f : .8f); }
    /// <summary>Below everything in it, around it as far as a step of the far land goes, and nothing elsewhere.</summary>
    public static float? Under(float x, float z) { if (x is < -985 or > -875 || z is < -605 or > -510) return null; var (l, k) = In(x, z); return l is > From - 11 and < To + 11 && MathF.Abs(k) < 14 ? Base - 3 : null; }
    /// <summary>Somebody stands on its floor.</summary>
    public static bool Within(Vector3 p) { var (l, k) = In(p.X, p.Z); return l is > From and < 31 && p.Y < Base + 3 && MathF.Abs(k - Mid(l)) < Foot(l) + .35f; }
    public static bool Open(Vector3 p) { if (p.X is < -970 or > -890 || p.Z is < -590 or > -525) return false; var (l, k) = In(p.X, p.Z); return l is > From - 5 and < To + 7 && MathF.Abs(k - Mid(l)) < Rim(l) + 4.5f; }

    /// <summary>How far one is under or on the roof, from 0 at its edge to its middle, in metres. Nothing if one is beside it.</summary>
    public static float Over(float l, float z) => MathF.Min(Rim(l) - MathF.Abs(z - Mid(l)), MathF.Min(l - From + .5f, RoofTo - l));
    /// <summary>The roof hangs from one edge to the other. In the middle it is a hand lower, and that is all that one can see.</summary>
    public static float Roof(float l, float z)
    {
        float mid = Mid(l), rim = Rim(l) + 1.35f, t = Math.Clamp((z - mid + rim) / (2 * rim), 0, 1); return Mix(High(l, mid - rim), High(l, mid + rim), t) + .05f - .13f * SinCos(t * Math.PI).Sin;
    }
}

/// <summary>
/// The dog is wrong here. He smells fish, runs out onto snow that is too smooth, and it sounds hollow under him. Whoever has seen that the track of a sled ends there, and that the hare has gone round, whistles in time.
/// A rope lies in the snow. Who pulls on it, or shoots into the roof, brings it down from where it is safe. Who walks on goes with it. Below stands the sled of the winter post, and its driver has gone away on one of its runners.
/// Facts: "sled.roof" is how it came down: rope, arrow, dog or you. "sled.called" when he was whistled back. "sled.box" is open, "letter.WHO" is has or given, "sled.fish" is his.
/// </summary>
internal sealed class Thin
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProjectGame, Thin> Games = [];
    public static Thin Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    /// <summary>In ticks: he looks across, runs out to the middle, and stands there until it gives.</summary>
    private const int Looks = 100, Runs = 170, Holds = 190;
    private long _broke = -1; private float _first; private int _laid = -99999, _on, _under, _play = -1, _back = -1, _pulls, _pull, _falls = -1; private Vector3 _from, _at; private bool _decked;
    /// <summary>Whether the roof still hangs there.</summary>
    public static bool Whole(ProjectGame w) => w.Fact("sled.roof") == "";
    /// <summary>What he does out there, for tests: "looks", "runs", "stands", "back", "below" or nothing.</summary>
    public string Dog => _falls >= 0 ? "below" : _back >= 0 ? "back" : _play < 0 ? "" : _play < Looks ? "looks" : _play < Looks + Runs ? "runs" : "stands";

    private static float Land(Vector3 p) { var (l, z) = Slot.In(p.X, p.Z); return Slot.Over(l, z) > -1.3f ? Slot.Base + Slot.Roof(l, z) : Ground.Height(p.X, p.Z); }
    private static Vector3 Up(float l, float z) => Slot.At(l, Slot.Roof(l, z), z);

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var h = w.Hunter; float far = Far(h.Feet, Slot.Middle); var n = Of(w); if (far > 260) { n._laid = -99999; return; }
        if (far < 170 && w.Tick - n._laid > 60 * 240) { n._laid = (int)w.Tick; Trails(w); } if (far > 60 && n._play < 0 && n._falls < 0) return;
        if (Whole(w)) n.Hangs(w); n.Dogs_(w);
    }

    // ---------------------------------------------------------------- the roof

    private void Hangs(ProjectGame w)
    {
        var h = w.Hunter; var (l, z) = Slot.In(h.Feet.X, h.Feet.Z); float over = Slot.Over(l, z), y = h.Feet.Y - Slot.Base; bool above = y > Slot.Roof(l, z) - 1.2f;
        if (over > -.6f && above)
        {
            // Snow carries whoever is quick for as long as one can say so.
            if (!_decked) { _decked = true; h.Deck = by => { var p = h.Feet + Flat(by); return p with { Y = Land(p) }; }; }
            if (over > 0) { if (_on++ == 0) w.Cue("snow-gives", h.Feet, .35f); if (_on is 14 or 26) w.Cue("ice-crack", h.Feet, .5f); if (_on > 36 || over > 1.5f) { Breaks(w, "you", l); return; } } else _on = 0;
        }
        else { _on = 0; Undeck(h); }
        // From below one sees the light through it, and hears what walks on it.
        if (over > .3f && !above) { if (++_under == 240 && _play < 0 && w.Dog.Mood == Hounds.Dogs.Heel && Far(w.Dog.Feet, h.Feet) < 45 && w.Rival == null) { _play = Looks; _from = Up(Math.Clamp(l + 2, -5, 7), 4.5f); } } else _under = 0;
        foreach (var a in h.Bow.Flown) { var (al, az) = Slot.In(a.At.X, a.At.Z); if (Slot.Over(al, az) > .2f && a.At.Y < Slot.Base + Slot.Roof(al, az) + .1f && a.Before.Y > a.At.Y) { Breaks(w, "arrow", al); return; } }
        if (_pull > 0 && --_pull == 0) { if (_pulls >= 2) Breaks(w, "rope", -.6f); }
    }
    private void Undeck(Blade.Hunter h) { if (!_decked) return; _decked = false; h.Deck = null; }
    private void Breaks(ProjectGame w, string how, float l)
    {
        w.Facts["sled.roof"] = how; w.Facts["astray.sled"] = how; (_broke, _first) = (w.Tick, l); var h = w.Hunter; Undeck(h); var at = Up(l, Slot.Mid(l));
        w.Cue("snow-gives", at, 1.3f); w.Cue("ice-crack", at, 1); w.Cue("stone-feet", Slot.At(l, 0, Slot.Mid(l)), .8f); w.Quake(at, .9f); Snowed.Of(w).Dent(w, at, 1, .4f);
        if (how == "you") Pass.Cold.Add(w, .7f);
        var (dl, dz) = Slot.In(w.Dog.Feet.X, w.Dog.Feet.Z); if (_play >= Looks && Slot.Over(dl, dz) > 0) { _falls = 0; _at = w.Dog.Feet; w.Cue("yelp", _at, 1.1f); } else if (w.Dog.Mood == Hounds.Dogs.Heel) w.Cue("bark", w.Dog.Feet, .9f);
        _play = _back = -1; if (_falls < 0) w.Dog.Treads = null;
    }

    // ---------------------------------------------------------------- the dog

    private void Dogs_(ProjectGame w)
    {
        var d = w.Dog; var h = w.Hunter;
        if (_falls >= 0)
        {
            // Down there he lies between the pieces, and does not get up before somebody is with him.
            _falls++; var lies = Slot.At(1.6f, Slot.High(1.6f, Slot.Mid(1.6f)) + .16f, Slot.Mid(1.6f)); float high = MathF.Max(0, _at.Y - lies.Y), t = _falls / 60f, y = MathF.Max(lies.Y, _at.Y - 4.9f * t * t), u = high < .1f ? 1 : Math.Clamp((_at.Y - y) / high, 0, 1); var at = Mix(_at, lies, u) with { Y = y };
            d.Treads = (at, h.Eyes, u < 1 ? "drops" : _falls < 150 ? "lands" : "hurt", p => at.Y); if (_falls > 150 && _falls % 230 == 40) w.Cue("whine", at + new Vector3(0, .4f, 0), 1.1f); if (Far(h.Feet, at) > 120) Lifted(w); return;
        }
        if (_back >= 0)
        {
            // He comes back, much faster than he went.
            _back++; float far = Far(_from, _at), u = MathF.Min(1, _back * 5.4f / 60 / MathF.Max(.1f, far)); var at = Mix(_from, _at, u); at.Y = Land(at); d.Treads = (at, h.Eyes, u < 1 ? null : _back < 260 ? "harks" : "glum", Floor); if (_back == 30) w.Cue("ice-crack", Up(0, 0), 1); if (_back == 34) w.Cue("snow-gives", Up(0, 0), .5f);
            if (u >= 1 && _back > 420) { _back = -1; d.Treads = null; } return;
        }
        if (_play < 0)
        {
            if (!Whole(w) || w.Fact("sled.called") != "" || d.Showing != Astray.Sled || d.Notices != "there" || Far(h.Feet, d.Feet) > 8.5f || w.Rival != null) return; _play = 0; _from = d.Feet;
        }
        if (w.Rival != null) { _play = -1; d.Treads = null; return; }
        _play++; var out_ = Up(.3f, Slot.Mid(.3f) - .3f); var away = Up(1, -8);
        if (_play < Looks) { if (_play == 20) w.Cue("pant", d.Feet, .7f); if (_play == 74) w.Cue("sniff", d.Feet, .8f); d.Treads = (_from, away, _play < 74 ? "point" : "track", Floor); return; }
        float go = Easing.Smooth(MathF.Min(1, (_play - Looks) / (float)Runs)); var now = Mix(_from, out_, go); now.Y = Land(now);
        if (_play == Looks + Runs / 2 + 20) { w.Cue("ice-crack", now, .5f); w.Tell("It sounds hollow under him.", 240); }
        if (_play == Looks + Runs + 30) w.Cue("bell", now + new Vector3(0, .5f, 0), .3f); if (_play == Looks + Runs + 70) w.Cue("bark", now, .7f); if (_play == Looks + Runs + 110) w.Cue("ice-crack", now, .9f); if (_play == Looks + Runs + 130) w.Cue("snow-gives", now, .5f);
        d.Treads = (now, go < 1 ? away : h.Eyes, go < 1 ? null : _play > Looks + Runs + 112 ? "harks" : "come", Floor); if (_play > Looks + Runs + Holds) Breaks(w, "dog", .3f);
    }
    private static float Floor(Vector3 p) => Land(p);
    /// <summary>Somebody whistles while he is out there, or on his way.</summary>
    public static bool Called(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || n._play < 0 && n._falls < 0) return false; var d = w.Dog; w.Cue("whistle", w.Hunter.Eyes, .8f); if (n._falls >= 0) { w.Cue("whine", d.Feet, 1.2f); return true; }
        w.Facts["sled.called"] = "1"; w.Facts["astray.sled"] = "called"; (n._from, n._play, n._back) = (d.Feet, -1, 0); var h = w.Hunter.Feet; var (l, z) = Slot.In(h.X, h.Z); z = MathF.Max(z + .5f, Slot.Mid(0) + Slot.Rim(0) + 2.2f); n._at = Ground.On(Slot.At(Math.Clamp(l + 1.2f, -4, 6), 0, z)); return true;
    }
    private void Lifted(ProjectGame w) { _falls = -1; var d = w.Dog; d.Treads = null; d.Place(d.Feet, Hounds.Dogs.Hurt); d.Rest = 60 * 150; w.Cue("whine", d.Feet, .5f); w.Cue("cloth", d.Feet, .5f); }

    // ---------------------------------------------------------------- what lies in the snow

    /// <summary>Two runners and one man between them, from the road to where the snow is smooth. The hare that came later went round. Below, one foot and one stick go toward the light.</summary>
    private static void Trails(ProjectGame w)
    {
        var way = Astray.Sled; var snow = Snowed.Of(w); float all = way.Length + 1.2f; Vector3 P(float s) => s <= way.Length ? Astray.Point(way, s) : Ground.On(way.Way[^1] + Scale(Astray.On(way, way.Length - 2), s - way.Length));
        for (float s = 3; s < all; s += 1.6f) { var on = Astray.On(way, MathF.Min(s, way.Length - 2)); foreach (float side in (float[])[-.36f, .36f]) snow.Line(w, P(s) + Scale(Right(on), side), P(MathF.Min(all, s + 1.62f)) + Scale(Right(on), side), .075f, .62f); }
        int k = 0; for (float s = 3; s < all; s += .62f, k++) { var on = Astray.On(way, MathF.Min(s, way.Length - 2)); snow.Foot(w, P(s), on, k % 2 == 0); }
        Vector3[] round = [Slot.At(5.5f, 0, 7.5f), Slot.At(2, 0, 4.2f), Slot.At(-5, 0, 4.4f), Slot.At(-12.5f, 0, 3), Slot.At(-14, 0, -2), Slot.At(-9, 0, -6), Slot.At(-2, 0, -9)];
        for (int i = 0; i + 1 < round.Length; i++) { float far = Far(round[i], round[i + 1]); var on = Unit(Flat(round[i + 1] - round[i])); for (float s = 0; s < far; s += 1.05f) { var at = Ground.On(round[i] + Scale(on, s)); var side = Right(on); snow.Paw(w, at + Scale(side, .07f), on, .055f, .6f); snow.Paw(w, at - Scale(side, .07f), on, .055f, .6f); snow.Paw(w, at - Scale(on, .26f), on, .04f, .5f); snow.Paw(w, at - Scale(on, .40f), on, .04f, .5f); } }
        for (float l = 5.5f; l < 42; l += .74f) { var p = Slot.At(l, 0, Slot.Mid(MathF.Min(l, 31)) + .2f * SinCos(l * .7).Sin); snow.Foot(w, Ground.On(p), Slot.Dir, true); snow.Line(w, Ground.On(p + Scale(Slot.Near, .34f) + Scale(Slot.Dir, .1f)), Ground.On(p + Scale(Slot.Near, .34f) + Scale(Slot.Dir, .34f)), .045f, .8f); }
    }

    /// <summary>Where the end of the rope lies, a good way back from the edge.</summary>
    private static Vector3 Loop => Ground.On(Slot.At(-.9f, 0, Slot.Mid(-.9f) + Slot.Rim(-.9f) + 3.1f), .06f);
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var h = w.Hunter; if (Far(h.Feet, Slot.Middle) > 45) yield break; var n = Of(w);
        if (Whole(w) && n._play < Looks && n._pull == 0) yield return new("sled.rope", Loop, n._pulls == 0 ? "Pull on the rope" : "Pull harder", g => { var t = Of(g); t._pull = 26; if (++t._pulls == 1) g.Tell("It gives by a hand, and then something heavy holds it. A bell rings under the snow.", 300); g.Cue("rope", Loop, .9f); g.Cue("snow-gives", Up(-.9f, 1.8f), .3f); g.Cue("bell", Slot.At(2, 1, 0), .5f); }) { Reach = 2.6f };
        if (n._falls > 150) yield return new("sled.dog", w.Dog.Feet + new Vector3(0, .35f, 0), "Hold him until he stands", g => Of(g).Lifted(g)) { Reach = 2.4f };
    }

    // ---------------------------------------------------------------- for the eye

    public static IEnumerable<Action> Parts() => ThinShape.Parts();
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var n = Of(w); float age = Whole(w) ? -1 : n._broke < 0 ? 999 : (w.Tick - n._broke + canvas.Blend) / 60f; ThinShape.Draw(canvas, age, n._first); Mail.Draw(canvas, w);
    }
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Contains("open")) { w.Facts["sled.roof"] = "rope"; w.Facts["astray.sled"] = "rope"; } if (words.Contains("box")) w.Facts["sled.box"] = "open"; if (words.Contains("called")) { w.Facts["sled.called"] = "1"; w.Facts["astray.sled"] = "called"; }
        (Vector3, double) See(Vector3 at, Vector3 to) => (at, Math.Atan2(-(to.X - at.X), -(to.Z - at.Z)));
        if (words.Contains("mouth")) return See(Ground.On(Slot.At(34, 0, Slot.Mid(31))), Slot.At(0, 0, 0)); if (words.Contains("below")) return See(Ground.On(Slot.At(10, 0, Slot.Mid(10))), Slot.At(0, 0, 0)); return Astray.Stage(w, Astray.Sled, words);
    }
}
