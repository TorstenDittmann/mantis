using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// What comes to the boat on a night without rain, when its rope is tight and nobody moves. First one hears water, then wood on wood, three times, and then somebody asks for a ladle.
/// Six people drowned here nine years ago, and nobody rowed out. They want to empty their boat, and they empty it into the one that is there.
/// Whoever gives a whole ladle gets the sea with it. One without a bottom carries nothing. Whoever says nothing hears that they have hands, too.
/// </summary>
internal sealed class Knocks
{
    private static readonly ConditionalWeakTable<ProjectGame, Knocks> Games = [];
    public static Knocks Of(ProjectGame w) => Games.GetValue(w, _ => new());

    public enum Part { None, Near, Raps, Asks, Pours, Leaves }
    public Part Now { get; private set; } public int Since { get; private set; }
    /// <summary>On which side of the boat they are: 1 is the left of whoever looks at the bow.</summary>
    public int Side { get; private set; } = 1;
    /// <summary>What they have in their hands: nothing, a whole ladle, or one without a bottom.</summary>
    public string With { get; private set; } = "";
    /// <summary>What the boat hook has done: until when each of them stays away, and how many have had enough. After the last one they go.</summary>
    private readonly int[] _away = new int[5]; public int Taken { get; private set; } public const int All = 10;
    private int _still, _asked, _rap; private bool _over;
    internal const int Cycle = 96, Most = 5; private const int Raising = 4 * 60, Ends = 10 * Cycle;

    /// <summary>What the hunter has taken from the last post: "whole", "open", or nothing.</summary>
    public static string Ladle(ProjectGame w) => w.Fact("coast.ladle");
    /// <summary>Every still evening a new one hangs there.</summary>
    public static bool Hangs(ProjectGame w) => w.Fact("coast.took") == "" && Lend.Done(w) is not ("killed" or "settled");
    public static bool Calm(ProjectGame w) => Lend.Done(w) == "" && w.Hour is > 18.6f or < 4.6f && Air.Over(w, Bay.Village).Rain < .05f;

    /// <summary>The night of the contract, or null. It decides who comes, on which side and with what.</summary>
    internal Bout? Fight { get; private set; }
    internal void Begins(Bout bout, bool again, bool atOnce) { Fight = bout; (With, _asked, _rap, _over, Side) = ("whole", 0, 0, false, bout.Peg); Go(atOnce ? Part.Pours : Part.Raps); }
    internal void Quits() { Fight = null; Reset(); }
    /// <summary>How far one of them is in its turn, and the first tick from this one on at which it can begin a new one.</summary>
    internal static int Turn(int i, int since) => (since + Cycle * 9 - Place(i).Late) % Cycle; internal static int Even(int i, int since) => since + (Cycle - Turn(i, since)) % Cycle;
    internal bool Bare(int i) => Fight != null ? !Fight.Arms[i].Ladle : With == ""; internal bool There(int i) => Fight?.There(i) ?? true;
    /// <summary>The boat to which one of them holds on, in the numbers of this one.</summary>
    internal Matrix4x4 On(int i, Canvas canvas) => Fight?.Boat(i, canvas.Blend, canvas.Time) ?? Matrix4x4.Identity;

    /// <summary>How hard they hold on to the rail while they work, from 0 to 1.</summary>
    public float Holds => Now == Part.Pours && With != "open" ? Easing.Smooth(Since / 240f) * (With == "whole" ? 1 : .6f) : 0;
    /// <summary>Two sit on one side and three on the other. The first is where it knocked.</summary>
    internal (float Side, float Z, int Late) Seat(int i) { if (Fight != null) { var (s, at) = Fight.Seat(i); return (s, at, Place(i).Late); } var (side, z, late) = Place(i); return (side * Side, z, late); }
    // Each begins with a cup that is under water, and with a ladle without a bottom nobody begins what he cannot finish.
    private int Begins(int i) => (i * (With == "open" ? 200 : Raising) + Cycle - 1) / Cycle * Cycle + Seat(i).Late;
    /// <summary>Whether one of them scoops and pours at this tick.</summary>
    internal bool Works(int i, int since) { if (Fight != null) return Fight.Works(i, since); int begins = Begins(i); return i < (With == "open" ? 2 : With == "whole" ? Most : 3) && since >= begins && since >= _away[i] && (With != "open" || since + Cycle - (since - begins) % Cycle <= Ends); }
    private static (float Side, float Z, int Late) Place(int i) => i switch { 0 => (1, -.35f, 0), 1 => (-1, .55f, 41), 2 => (1, 1.05f, 67), 3 => (-1, -1.10f, 18), _ => (1, -1.75f, 82) };

    public void Reset() { (Now, Since, _still, _asked, _over, With) = (Part.None, 0, 0, 0, false, ""); }
    private void Go(Part part) { (Now, Since) = (part, 0); if (part == Part.Pours) { Array.Clear(_away); Taken = 0; } }

    public void Tick(ProjectGame w, Skiff boat)
    {
        // In the morning a new ladle hangs there, and what was asked at night is over.
        if (w.Hour is >= 6 and < 18 && (_over || !Hangs(w))) { _over = false; w.Facts.Remove("coast.took"); }
        if (Fight == null && (!boat.Aboard || !Calm(w) || boat.Tied)) { if (Now is not Part.None) { if (Now == Part.Pours && boat.Tied) Gone(w); Go(Part.None); } _still = 0; return; }
        Since++; var h = w.Hunter;
        switch (Now)
        {
            case Part.None:
                // The rope has to be tight for a while. Whoever pulls on it is not yet waiting.
                _still = Fight == null && !_over && boat.Out > Skiff.Rope - .9f && !boat.Busy ? _still + 1 : 0;
                if (_still > 7 * 60) { Side = boat.Where.X > 0 ? -1 : 1; Go(Part.Near); if (w.Dog.Mood != Dogs.Away) w.Cue("whine", w.Dog.Feet + new Vector3(0, .5f, 0), .8f); }
                break;
            case Part.Near:
                // Something is moved through the water, closer each time, and drops fall from it.
                if (Since % 105 == 40) { float far = 12 * (1 - Since / 560f) + 1.6f; w.Cue("water-stirs", boat.To(new(Side * far, .1f, -1.2f)), .7f + .5f * Since / 560f); }
                if (Since > 560) { _rap = 0; Go(Part.Raps); }
                break;
            case Part.Raps:
                // Now it is against this boat, and one feels it in the feet.
                if (Since % 41 == 1 && _rap < 3) { _rap++; w.Cue("hull-knock", boat.To(new(Side * .8f, .3f, -.2f)), 1); boat.Pushed(new(-Side * .030f, .012f, 0), new(Side * .8f, .3f, -.2f)); }
                if (Since > 41 * 3 + 130) { Ask(w); Go(Part.Asks); }
                break;
            case Part.Asks:
                if (Since == 9 * 60 && Fight == null) Ask(w);
                // They have asked three times. Now they use what they have.
                if (Fight != null && Since > 7 * 60) { Go(Part.Pours); break; } if (Since > 17 * 60) { With = ""; Go(Part.Pours); w.Speak("Nobody asks any more. Something wet lays itself on the rail, and then more of it.", 260); }
                break;
            case Part.Pours:
                if (Fight != null) { Fight.Tick(w, boat); if (Fight is { Over: true }) Go(Part.Leaves); break; }
                for (int i = 0; i < Most; i++)
                {
                    var (side, z, late) = Seat(i); int at = (Since + Cycle * 9 - late) % Cycle; if (!Works(i, Since)) continue;
                    if (at == 6) w.Cue("ladle-dips", boat.To(new(side * 1.2f, .1f, z)), With == "" ? .5f : 1);
                    if (at == 52 && With != "open") { boat.Pour(With == "whole" ? .036f : .020f); w.Cue(With == "whole" ? "ladle-pours" : "hands-pour", boat.To(new(side * .4f, .3f, z)), 1); }
                    if (at == 52 && With == "open") w.Cue("drip", boat.To(new(side * .7f, .6f, z)), .8f);
                }
                if (With == "open" && Since > Ends) { w.Speak("“Thank you,” says the voice, already further away. “It will be empty soon.”", 330); Gone(w); Go(Part.Leaves); }
                break;
            case Part.Leaves: if (Since > 5 * 60) Go(Part.None); break;
        }
    }

    /// <summary>For the studio: skiff:out:pours shows them at work, and raps, asks, late, bare and leaves the rest of it.</summary>
    internal static bool Staged(ProjectGame w) => Ladle(w) is "raps" or "asks" or "late" or "pours" or "bare" or "leaves";
    internal void Shown(ProjectGame w) { string what = Ladle(w); w.Facts.Remove("coast.ladle"); (With, Now, Since) = what switch { "raps" => ("", Part.Raps, 1), "asks" => ("", Part.Asks, 1), "late" => ("", Part.Asks, 720), "bare" => ("", Part.Pours, 1), "leaves" => ("open", Part.Pours, Ends - 100), _ => ("whole", Part.Pours, 5 * Raising + Cycle) }; Yokai.Drowned.Of(w).Settle(this); }
    /// <summary>Where the voice comes from: close over the water, beside the place where it knocked.</summary>
    internal static Vector3? Voice(ProjectGame w, string text)
    {
        var n = Of(w); return n.Now != Part.None && (text.Contains("beside the boat") || text.Contains("says the voice") || text.Contains("the first ladle comes back")) && Skiff.Of(w) is { } boat ? boat.To(new Vector3(n.Side * (text.Contains("further away") ? 5 : 1.05f), .15f, -.35f)) : null;
    }
    private void Ask(ProjectGame w) => w.Speak(_asked++ switch
    {
        0 => "“Good evening,” says somebody beside the boat, close to the water. “Would you lend us a ladle?”",
        _ => "“Only a ladle,” says the voice, just as friendly. “We are nearly done.”"
    }, 330);

    private void Gone(ProjectGame w) { w.Facts["coast.knocks"] = With == "" ? "silent" : With; _over = true; }
    private void Give(ProjectGame w, string which)
    {
        With = which; w.Facts.Remove("coast.ladle"); if (Fight != null) { if (which == "open") Fight.Opens(); With = "whole"; } Go(Part.Pours); w.Cue("wood", w.Hunter.Eyes, .4f);
        w.Speak(which == "whole" ? "A hand takes it, cold as a fish and quite careful. “Thank you,” says somebody. Then the first ladle comes back over the rail, and it is full." : "A hand takes it. For a while one hears only drops.", 300);
    }

    /// <summary>What of each of them is up over the rail so many ticks from now, in the numbers of the boat. Only that can be hooked.</summary>
    private Vector3? High(int i, int ahead)
    {
        if (Now != Part.Pours || !Works(i, Since + ahead) || Goes(i, Since + ahead) is { Up: < .8f } or { Over: < .4f }) return null; if (Fight != null && Fight.Arms[i].Hers) return null; if (!Bare(i)) return Vector3.Transform(new(0, -.12f, 0), Held(i, Since + ahead)); var (side, z, _) = Seat(i); return new(side * .62f, .74f, z);
    }
    internal IEnumerable<Vector3> Up(int ahead = 0, bool ladles = false) { for (int i = 0; i < Most; i++) if ((!ladles || !Bare(i)) && High(i, ahead) is { } at) yield return at; }
    /// <summary>How far away the one is that somebody looks at, so many ticks from now, or nothing.</summary>
    internal float? Aimed(Skiff boat, Vector3 eyes, Vector3 sight, int ahead)
    {
        float best = .90f; float? far = null; foreach (var p in Up(ahead)) { var d = boat.To(p) - eyes; float l = Length(d), on = Dot(d, sight) / l; if (on > best) (best, far) = (on, l * on); } return far;
    }
    /// <summary>The boat hook reaches over the rail. It pulls a ladle out of a hand, or thrusts a hand off the rail, but only what is up out of the water. Another one comes in its place after a while.</summary>
    internal bool Met(ProjectGame w, Skiff boat, Vector3 from, Vector3 tip, bool pulls)
    {
        if (Now != Part.Pours || With == "open" || Fight == null && pulls != (With == "whole")) return false; float best = .24f; int met = -1; var near = Mix(from, tip, .55f);
        for (int i = 0; i < Most; i++) { if (High(i, 0) is not { } p) continue; var at = boat.To(p); var (_, _, far) = Closest(near, tip, at, at + new Vector3(0, .02f, 0)); if (far < best) (best, met) = (far, i); }
        if (met < 0) return false; if (Fight != null) return Fight.Met(w, boat, met, pulls); Taken++; var (side, z, late) = Seat(met); int back = Since + 4 * 60; _away[met] = back + (Cycle - (back + Cycle * 9 - late) % Cycle) % Cycle; w.Cue(pulls ? "ladle-wrested" : "hand-slips", boat.To(new(side * 1.2f, .1f, z)), 1);
        if (Taken >= All) { With = "hook"; Gone(w); Go(Part.Leaves); w.Speak("“Keep it, then,” says the voice, and now it is tired. For a long time something moves away through the water.", 330); }
        return true;
    }

    // ---------------------------------------------------------------- what the hands can do

    private static readonly Vector3 Cup = Pier.Ladle + new Vector3(.17f, .95f, -.02f);
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); var boat = Skiff.Of(w); string has = Ladle(w); if (Far(w.Hunter.Feet, Skiff.Landing) > 40) yield break;
        if (Hangs(w) && has == "" && !boat.Aboard && w.Fact("coast.lent") != "") yield return new("ladle.take", Amagaura.On(Cup.X, Cup.Y, Cup.Z), "Take the ladle", g => { g.Facts["coast.ladle"] = "whole"; g.Facts["coast.took"] = "1"; g.Cue("cloth", g.Hunter.Eyes, .5f); });
        // The nail that carried it also opens it.
        if (has == "whole" && !boat.Aboard) yield return new("ladle.open", Amagaura.On(Pier.Ladle.X + .1f, 1.42f, Pier.Ladle.Z), "Knock out its bottom on the nail", g => { g.Facts["coast.ladle"] = "open"; g.Cue("wood", g.Hunter.Eyes, 1); });
        if (!boat.Aboard || n.Now != Part.Asks || has == "") yield break;
        yield return new("ladle.give", boat.To(new(n.Side * .85f, .75f, .1f)), has == "open" ? "Hand over the ladle without a bottom" : "Hand over the ladle", g => Of(g).Give(g, has)) { Reach = 3.4f, Fights = true };
    }

    // ---------------------------------------------------------------- the picture

    public static bool Ahead() => Pier.Fresh.Beside() || Pier.Whole.Beside() || Pier.Open.Beside();
    private static readonly Lazy<Mesh> Fall = new(() =>
    {
        // Water that falls out of a cup: a sheet that gets thinner and tears.
        var at = new List<Vertex>(); var ix = new List<uint>(); const int rows = 12, round = 9; for (int j = 0; j <= rows; j++) for (int i = 0; i <= round; i++) { float v = j / (float)rows, a = i / (float)round * MathF.Tau, r = (.021f - .012f * v) * (1 + .35f * MathF.Sin(a * 2 + v * 9) + .25f * MathF.Sin(v * 31 + a)); var n = new Vector3(MathF.Cos(a), .1f, MathF.Sin(a)); at.Add(new(new(n.X * r * 1.6f, -v, n.Z * r), Vector3.Normalize(n), Vector4.One, new(i / (float)round, v))); }
        for (uint j = 0; j < rows; j++) for (uint i = 0; i < round; i++) { uint q = j * (round + 1) + i; ix.AddRange([q, q + round + 1, q + 1, q + 1, q + round + 1, q + round + 2]); } return new([.. at], [.. ix]) { Material = new PbrMaterial(new(.045f, .05f, .05f, 1), 0, .22f) };
    });

    private static float S(float a, float b, float x) => Easing.Smooth((x - a) / (b - a));
    /// <summary>How far one of them is out of the water, over the rail, and tipped.</summary>
    internal (float Up, float Over, float Tips) Goes(int i, float now) { float t = (now + Cycle * 9 - Seat(i).Late) % Cycle / Cycle; return (S(.04f, .30f, t) * (1 - S(.80f, .98f, t)), S(.17f, .42f, t) * (1 - S(.72f, .88f, t)), S(.44f, .58f, t) * (1 - S(.66f, .78f, t))); }
    /// <summary>Where the end of a handle is in the space of the boat. The handle runs down from there, along -Y.</summary>
    internal Matrix4x4 Held(int i, float now)
    {
        // Up out of the water, over the rail, emptied with a turn of the wrist, and back the same way.
        var (side, z, _) = Seat(i); var (up, over, tip) = Goes(i, now); float x = 1.42f - .90f * over, y = -.22f + 1.10f * up;
        return Matrix4x4.CreateTranslation(0, Pier.Grip, 0) * Matrix4x4.CreateRotationY(1.95f * tip * side) * Matrix4x4.CreateRotationZ(-MathF.PI / 2 + .62f - .84f * over) * Matrix4x4.CreateRotationY(side > 0 ? 0 : MathF.PI) * Matrix4x4.CreateTranslation(side * x, y, z + .03f * MathF.Sin(now * .03f + i));
    }
    /// <param name="boat">Where the boat is in this picture.</param>
    public void Draw(Canvas canvas, ProjectGame w, Matrix4x4 boat, Matrix4x4 pier)
    {
        if (Hangs(w)) Pier.Fresh.Draw(canvas, pier); Yokai.Drowned.Of(w).Draw(canvas, this, boat, Tides.Level(w)); if (Now != Part.Pours) return; var falls = new List<Instance>(); float now = Since + canvas.Blend - 1;
        for (int i = 0; i < Most; i++)
        {
            if (!Works(i, Since)) continue; var (side, z, late) = Seat(i); float t = (now + Cycle * 9 - late) % Cycle / Cycle, y = .88f, x = .52f; var to = On(i, canvas) * boat; if (!Bare(i)) (With == "open" ? Pier.Open : Pier.Whole).Draw(canvas, Held(i, now) * to, moves: true, copy: i, light: .42f); else (x, y) = (.62f, .74f);
            float pours = S(.49f, .54f, t) * (1 - S(.64f, .72f, t)), thin = With == "open" ? .25f * pours : Bare(i) ? .55f * pours : pours; if (pours > .02f) falls.Add(new(Matrix4x4.CreateScale(thin, MathF.Max(.05f, y - .28f), thin) * Matrix4x4.CreateTranslation(side * x, y - .05f, z + (Bare(i) ? 0 : .10f)) * to, Vector4.One));
        }
        if (falls.Count > 0) canvas.Scene.Batches.Add(new(Fall.Value, [.. falls]) { Passes = RenderPass.Color, Id = "knock-water" });
    }
}
