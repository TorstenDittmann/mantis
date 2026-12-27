using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Island;
using MantisProject.Mountain;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

using Now = Parade.Now;
using Kind = Parade.Kind;
using Walker = Parade.Walker;

/// <summary>
/// The front of the parade, on the road below the first gate. Somebody walks ahead with a lantern, and wherever that light goes, all of them go. That is the whole secret.
/// Whoever takes the lantern walks ahead from then on. The rule turns round: now they walk as you walk. They stand when you stand, and bow when you go low. Whoever runs makes the flame small, and whoever stands for too long has them at the sleeve.
/// The light gets on with the way that one has gone, not with the clock. When it comes, there is one less of them each time one looks round.
/// On the way somebody comes home late, with the back ahead. Whoever leads them into him has one more in the row until the morning.
/// Facts: "parade.end" is led, town (see <see cref="Doors"/>) or dark (see <see cref="Round"/>). "parade.hat" is where a hat lies on the road after that. "parade.dog" is his when the dog stayed with whoever let go, and yours when one has whistled. "sakubei.led" when he went along.
/// </summary>
internal static class Front
{
    private const float Gap = 5.2f, Near = 1.5f, Crumb = .4f, Walks = .95f; internal const float Dawns = 430, Turns = 62;

    // ---------------------------------------------------------------- the road

    /// <summary>From the gate down to the tea house, and then away from the houses along the road under the mountain.</summary>
    private sealed class Lane(Vector3[] points)
    {
        private readonly float[] _along = Sum(points); public float Length => _along[^1];
        private static float[] Sum(Vector3[] p) { var all = new float[p.Length]; for (int i = 1; i < p.Length; i++) all[i] = all[i - 1] + Far(p[i], p[i - 1]); return all; }
        public Vector3 On(float s, float side = 0) { s = Math.Clamp(s, 0, Length); int i = Math.Clamp(Array.FindIndex(_along, a => a > s), 1, points.Length - 1); if (s >= Length) i = points.Length - 1; float l = _along[i] - _along[i - 1]; var at = Mix(points[i - 1], points[i], l < .001f ? 0 : (s - _along[i - 1]) / l); return Ground.On(side == 0 ? at : at + Scale(Right(Way(s)), side)); }
        public Vector3 Way(float s) => Unit(Flat(On(Math.Min(Length, s + 1.5f)) - On(Math.Max(0, s - 1.5f))));
        public float Find(Vector3 p) { float best = 1e9f, at = 0; for (int i = 0; i + 1 < points.Length; i++) { float l = _along[i + 1] - _along[i]; if (l < .001f) continue; float t = Math.Clamp(Dot(Flat(p - points[i]), Flat(points[i + 1] - points[i])) / (l * l), 0, 1), far = Far(p, Mix(points[i], points[i + 1], t)); if (far < best) (best, at) = (far, _along[i] + l * t); } return at; }
    }
    private static readonly Lazy<(Lane Away, Lane Home, float Fork)> Roads = new(() =>
    {
        var gate = Isle.Of("firstgate").At; var tea = Isle.Of("tea").At; var down = Isle.Beds.First(b => b.Any(p => Far(p, gate) < 12) && b.Any(p => Far(p, tea) < 30)).ToList(); int g = down.IndexOf(down.MinBy(p => Far(p, gate))), t = down.IndexOf(down.MinBy(p => Far(p, tea))); if (g > t) { down.Reverse(); (g, t) = (down.Count - 1 - g, down.Count - 1 - t); } down = down[g..(t + 1)];
        var far = Isle.Of("tokowa").At; var under = Isle.Beds.First(b => b.Any(p => Far(p, far) < 12) && b.Any(p => Far(p, tea) < 30)).ToList(); int m = under.IndexOf(under.MinBy(p => Far(p, down[^1]))), e = under.IndexOf(under.MinBy(p => Far(p, far))); var away = e > m ? under[(m + 1)..] : Enumerable.Reverse(under[..m]).ToList(); var home = e > m ? Enumerable.Reverse(under[..m]).ToList() : under[(m + 1)..];
        var first = new Lane([.. down]); return (new Lane([.. down, .. away]), new Lane([.. down, .. home]), first.Length);
    });

    // ---------------------------------------------------------------- who walks

    private sealed class Lead
    {
        public readonly Walker One = new(Kind.Person, 0, 0, 90, "front/one"); public readonly List<Vector3> Track = []; public int Joins; public float His, First, Pace, Close = Gap, Gone; public bool Taken, Out; public int Stands, Dark, Since, Left; public readonly Followers Trail = new();
        /// <summary>How well the flame burns, from 0 to 1.</summary>
        public float Flame = 1;
        /// <summary>Whoever comes home late, with the back ahead: how far along the road, and whether they have him.</summary>
        public float Late = -1; public Vector3 LateAt, LateBefore, LateLooks; public bool Joined, Saw; public int LateStands;
        public float Walked => Track.Count * Crumb;
        public Vector3 At(float s, float side) { float k = Math.Clamp(s / Crumb, 0, Track.Count - 1.001f); int i = (int)k; var at = Mix(Track[i], Track[i + 1], k - i); if (side == 0) return Ground.On(at); var a = Track[Math.Max(0, i - 3)]; var b = Track[Math.Min(Track.Count - 1, i + 4)]; return Ground.On(at + Scale(Right(Unit(Flat(b - a))), side)); }
    }
    private static readonly ConditionalWeakTable<Now, Lead> All = [];
    /// <summary>The way down from the gate and round the bend, away from the houses.</summary>
    internal static Vector3 Down(float s) => Roads.Value.Away.On(s); internal static float Bend => Roads.Value.Fork;
    /// <summary>How far the morning is, from 0 to 1.</summary>
    internal static float Dawn(Now n) => All.TryGetValue(n, out var l) && l.Taken ? Easing.Smooth(Math.Clamp((l.Walked - l.First - Dawns * .55f) / (Dawns * .40f), 0, 1)) : 0;

    internal static IEnumerable<Func<bool>> Step(ProjectGame w)
    {
        var n = Parade.Of(w); if (n.Row != 5) { Parade.Forget(w); n = Parade.Of(w); n.Row = 5; n.Lid = n.LidBefore = 1; n.Ticks = 90; } var h = w.Hunter; h.Lamp.Lit = false; w.Hour = 3.7f; w.Facts["parade.rope"] = "off"; w.Facts.Remove("parade.dog"); if (w.Fact("after.cut") == "") w.Facts.Remove("parade.end"); else if (!Handed.TryGetValue(w, out _)) { w.Facts["after.cut"] = "2"; Leads(w); }
        var l = new Lead(); All.AddOrUpdate(n, l); var lane = Roads.Value.Home; float s = lane.Find(h.Feet); l.His = s + 21; l.Close = Gap; for (float at = 0; at <= l.His; at += Crumb) l.Track.Add(lane.On(at)); l.Gone = l.Walked - Gap;
        n.All = [.. Reading.Members(w)]; int k = 0; foreach (var a in n.All[..^1]) { (a.Back_, a.Side_) = (k / 2 * 1.05f + (k % 2) * .35f, (k % 2 == 0 ? -1 : 1) * (a.Kind == Kind.Doll ? .45f : .78f + .1f * (a.Seed % 3))); k++; a.Feet = a.Before = l.At(l.Gone - a.Back_, a.Side_); a.Ahead = lane.Way(l.His); }
        l.One.Feet = l.One.Before = lane.On(l.His); l.One.Ahead = lane.Way(l.His); n.Lift = 0;
        if (Handed.TryGetValue(w, out var back))
        {
            // They stood round about in the dark, and now there is a light again. Whoever is left goes behind it.
            Handed.Remove(w); var way = Roads.Value.Away; float here = way.Find(h.Feet); if (Far(way.On(here), h.Feet) > 14) { way = lane; here = s; } l.Track.Clear(); for (float at = Math.Max(0, here - 30); at < here - .5f; at += Crumb) l.Track.Add(way.On(at)); l.Track.Add(h.Feet); while (l.Track.Count < 4) l.Track.Insert(0, Ground.On(h.Feet - Scale(h.Ahead, l.Track.Count * Crumb)));
            var lamp = n.All[^1]; lamp.Lifts = -9; n.All = [.. back.All, lamp]; k = 0; foreach (var a in back.All) { a.Act = ""; a.Took = 0; a.Lifts = 0; (a.Back_, a.Side_) = (k / 2 * 1.05f + (k % 2) * .35f, (k % 2 == 0 ? -1 : 1) * .82f); k++; } l.Taken = true; l.First = l.Walked - back.Gone; l.Gone = l.Walked - Gap; l.Joins = 420; l.Late = 9999; l.Joined = true; l.One.Feet = l.One.Before = h.Feet - new Vector3(0, 60, 0); h.Lamp.Lit = true; h.Lamp.Lifts = 60; n.Lid = n.LidBefore = 0;
        }
        float until = l.His + Turns - 7 * Parade.Behind(w); yield return () => l.Taken || l.His > until;
        if (!l.Taken)
        {
            // Nobody has taken it. They go on, to where the houses are.
            if (Far(h.Feet, l.One.Feet) > 130) { Parade.Goes(w); yield break; } n.Shuts = true; int t = 0; yield return () => ++t > 60; yield break;
        }
        yield return () => l.Dark > 330 || n.All.Length <= 1 && Dawn(n) >= 1;
        if (l.Dark > 330) { Handed.AddOrUpdate(w, new([], l.Walked - l.First)); w.Facts["parade.hat"] = FormattableString.Invariant($"{l.One.Feet.X:0.0},{l.One.Feet.Z:0.0}"); Round.Enter(w, [.. n.All[..^1]]); yield return () => true; yield break; }
        // It is a road in the morning, and nobody is on it.
        int still = 0; yield return () => ++still > 200; w.Cue("breath", h.Lamp.Flame, .5f); h.Lamp.Lit = false; yield return () => ++still > 420; w.Facts["parade.end"] = "led"; After.Gone(w); foreach (string f in (string[])["hermit.tea", "hermit.tidy", "hermit.second"]) w.Facts[f] = "1"; if (w.Fact("parade.dog") == "his") { var from = l.At(Math.Max(0, l.Track.Count * Crumb - 38), 1); w.Finish(Verdict.None); w.Dog.Place(from, Hounds.Dogs.Heel); w.Cue("bell", from + new Vector3(0, .6f, 0), .45f); } else w.Finish(Verdict.None); w.Facts.Remove("hunt.parade");
    }

    private sealed record Left(Walker[] All, float Gone); private static readonly ConditionalWeakTable<ProjectGame, Left> Handed = [];
    /// <summary>Whoever has fought in the dark and lights the lantern after all goes on with whoever is left.</summary>
    internal static void Again(ProjectGame w, Walker[] all) { Handed.AddOrUpdate(w, new(all, Handed.TryGetValue(w, out var was) ? was.Gone : 0)); w.Open("front"); }

    /// <summary>On a seventh evening: all of them are behind you as soon as you have the light in your hand.</summary>
    internal static void Leads(ProjectGame w)
    {
        var h = w.Hunter; var all = Reading.Members(w).ToArray()[..^1]; int k = 0; foreach (var a in all) { a.Feet = a.Before = Ground.On(h.Feet - Scale(h.Ahead, 4 + k / 2 * 1.05f) + Scale(Right(h.Ahead), k % 2 == 0 ? -.8f : .8f)); a.Ahead = h.Ahead; k++; }
        if (w.Fact("lamp.lost") != "") h.Lamp.Find(); Handed.AddOrUpdate(w, new(all, Dawns * .2f));
    }

    /// <summary>Your whistle on this road: the dog comes along with you after all.</summary>
    internal static void Whistled(ProjectGame w, Now n) { if (All.TryGetValue(n, out var l) && l.Taken && w.Fact("parade.dog") == "his") { w.Facts["parade.dog"] = "yours"; w.Dog.Leave(); } }

    /// <summary>The arm holds it up all the way. The key that puts a lantern out still does that, and lights it again.</summary>
    internal static void Hands(ProjectGame w, Now n, PlayerCommand input)
    {
        if (!All.TryGetValue(n, out var l) || !l.Taken || (input.Pressed & HandLamp.Key) == 0 || !w.Hunter.Lamp.Yours) return; var y = w.Hunter.Lamp;
        if (l.Out) { if (l.Dark > 12) { l.Out = false; l.Dark = 0; l.Flame = .55f; y.Lit = true; w.Cue("paper", y.Flame, .6f); } } else if (l.Since > 60) { l.Out = true; y.Lit = false; }
    }

    internal static IEnumerable<Handle> Handles(ProjectGame w, Now n)
    {
        if (!All.TryGetValue(n, out var l) || l.Taken || n.Shuts) yield break; var lamp = n.All[^1]; var at = lamp.Feet + new Vector3(0, 1.0f, 0); if (Far(lamp.Feet, w.Hunter.Feet) > 2.1f) yield break;
        yield return new("parade.lamp", at, "Take the lantern", g =>
        {
            // The hand lets go at once.
            l.Taken = true; l.First = l.Walked; l.Since = 0; var y = g.Hunter.Lamp; if (g.Fact("lamp.lost") != "") y.Find(); y.Lit = true; y.Lifts = 130; g.Cue("wood", at, .5f); g.Cue("cloth", at, .5f); g.Facts["parade.dog"] = "his"; lamp.Lifts = -9;
        }) { Reach = 2.3f };
    }

    internal static void Tick(ProjectGame w, Now n)
    {
        if (!All.TryGetValue(n, out var l)) return; var h = w.Hunter; l.Since++; var one = l.One; one.Before = one.Feet; one.WentBefore = one.Went; one.BowsBefore = one.Bows; n.DoubtBefore = n.Doubt;
        foreach (var a in n.All) (a.Before, a.WentBefore, a.LooksBefore, a.LiftsBefore, a.BowsBefore) = (a.Feet, a.Went, a.Looks, a.Lifts, a.Bows); var lamp = n.All[^1]; float speed = Far(h.Feet, h.FeetBefore) * 60;
        if (!l.Taken)
        {
            l.His += Walks / 60; one.Ahead = Turn(one.Ahead, Roads.Value.Home.Way(l.His), .05f); one.Feet = Roads.Value.Home.On(l.His); one.Went += Walks / 60; if (Far(one.Feet, l.Track[^1]) >= Crumb) l.Track.Add(one.Feet);
            lamp.Ahead = one.Ahead; lamp.Feet = Ground.On(one.Feet + Scale(Right(one.Ahead), .40f) + Scale(one.Ahead, .30f)); if (lamp.Before == default) lamp.Before = lamp.Feet; lamp.Lifts = -1.0f; w.Dog.Visit(Ground.On(one.Feet + Scale(Right(one.Ahead), -.75f) + Scale(one.Ahead, .2f)), one.Feet + Scale(one.Ahead, 6)); w.Hour = 3.7f + .4f * Math.Clamp(l.His / 90, 0, 1);
        }
        else
        {
            // Whoever let go steps aside, and turns to where they have come from. The dog looks after you, and sits down.
            // Two who have sat at the same board know each other: before that, there is a bow.
            bool knows = Stones.Knows(w); int since = l.Since - (knows ? 130 : 0); one.Bows += ((knows && l.Since is > 25 and < 105 ? 1 : 0) - one.Bows) * .06f; if (since < 0) one.Ahead = Turn(one.Ahead, Unit(Flat(h.Feet - one.Feet)), .09f);
            var back = Scale(one.Ahead, -1); if (since is >= 0 and < 90) { var to = l.Track[Math.Clamp((int)(l.First / Crumb) - 1, 0, l.Track.Count - 1)]; one.Feet = Ground.On(one.Feet + Scale(Right(Roads.Value.Home.Way(l.His)), 1.5f / 90)); one.Went += 1.5f / 90; } else if (since is >= 0 and < 200) one.Ahead = Turn(one.Ahead, Scale(Roads.Value.Home.Way(l.His), -1), .03f);
            if (w.Fact("parade.dog") == "his") w.Dog.Visit(Ground.On(one.Feet + Scale(Right(Roads.Value.Home.Way(l.His)), .7f)), h.Feet); lamp.Feet = lamp.Before = h.Feet - new Vector3(0, 40, 0);
            if (Far(h.Feet, l.Track[^1]) >= Crumb) { var from = l.Track[^1]; int steps = Math.Min(40, (int)(Far(h.Feet, from) / Crumb)); for (int i = 1; i <= steps; i++) l.Track.Add(Ground.On(Mix(from, h.Feet, i / (float)steps))); }
            float gone = l.Walked - l.First; w.Hour = 4.1f + 2.8f * Math.Clamp(gone / Dawns, 0, 1); Burns(w, n, l, speed);
        }
        Follow(w, n, l, speed); Late(w, n, l); if (l.Taken) l.Trail.Tick(w, l.At, l.Walked, l.Gone, l.Walked - l.First, l.Out, l.Stands > 30, Dawn(n));
    }

    /// <summary>How far whoever has let go of the lantern bows to you just now.</summary>
    internal static float Bowed(ProjectGame w) => w.Running is Parade && All.TryGetValue(Parade.Of(w), out var l) ? l.One.Bows : 0;
    /// <summary>The flame does not like to be carried fast, and it does not like hands.</summary>
    private static void Burns(ProjectGame w, Now n, Lead l, float speed)
    {
        var y = w.Hunter.Lamp; if (!y.Yours) l.Out = true; float calm = Dawn(n);
        if (l.Out)
        {
            // It is dark. All of them stand, and all of them turn round. There is time to light it again.
            if (l.Dark++ == 0) { w.Cue("breath", y.Flame, .8f); w.Cue("silk-tightens", w.Hunter.Eyes, .6f); } n.Doubt = Math.Min(1, n.Doubt + .0032f); y.Lit = false; return;
        }
        l.Dark = 0; y.Lifts = Math.Max(y.Lifts, 20); float gain = speed > 4.2f ? -.0052f * (1 - calm) : l.Close < Near + .5f && speed < .3f ? -.0030f * (1 - calm) : .0026f; if (gain < 0 && w.Fact("stones.end") == "won") gain *= .75f; l.Flame = Math.Clamp(l.Flame + gain, 0, 1); n.Doubt = Math.Max(0, n.Doubt - .006f);
        if (l.Flame <= 0) { l.Out = true; y.Lit = false; return; } y.Lit = l.Flame > .30f || w.Tick % 9 < (l.Flame > .15f ? 7 : 4); if (l.Flame < .30f && w.Tick % 40 == 0) w.Cue("breath", y.Flame, .25f);
    }

    private static void Follow(ProjectGame w, Now n, Lead l, float speed)
    {
        var h = w.Hunter; if (l.Joins > 0) l.Joins--; float lead = l.Walked; if (l.Taken) { l.Stands = speed < .25f ? l.Stands + 1 : 0; float to = l.Stands > 240 ? Near : Gap; l.Close += Math.Clamp(to - l.Close, -.011f, .05f); }
        // They go when the light goes and stand when it stands.
        float left = lead - l.Close - l.Gone, want = l.Out || l.Joins > 300 || l.Trail.Waits ? 0 : Math.Clamp(left * 1.6f, 0, l.Taken ? 5.2f : 1.3f); l.Pace += Math.Clamp(want - l.Pace, -.07f, .05f); if (l.Pace < .03f && want == 0) l.Pace = 0; l.Gone += l.Pace / 60; n.V = MathF.Min(l.Pace, Parade.Pace * 1.6f); n.Lift += ((l.Taken && l.Stands > 30 ? .6f : -.1f) - n.Lift) * .05f; bool falls = l.Pace > .4f && w.Tick % 34 == 0; int turn = (int)(w.Tick / 34);
        for (int i = 0; i < n.All.Length - 1; i++)
        {
            var a = n.All[i]; var was = a.Feet; float at = l.Gone - a.Back_; if (at < 0) at = 0; a.Feet = l.At(at, a.Side_); if (l.Joins > 0) { var goes = Flat(a.Feet - was); float left_ = Length(goes); if (left_ > .05f) a.Feet = Ground.On(was + Scale(goes, Math.Min(left_, 2.6f / 60) / left_)); } if (Far(a.Feet, was) > 1.5f) a.Before = a.Feet; var way = Flat(l.At(Math.Min(l.Walked - .5f, at + 1.2f), 0) - l.At(Math.Max(0, at - .4f), 0)); if (Length(way) > .2f) a.Ahead = Turn(a.Ahead, Unit(way), .08f); a.Went += l.Pace / 60;
            a.Lifts = a.Kind == Kind.Lamp ? n.Lift : a.Kind == Kind.Kasa ? .30f * 4 * Air(w.Tick + a.Seed * 5) * Math.Min(1, l.Pace) : 0; float far = Far(a.Feet, h.Feet); a.Stares = l.Out || l.Flame < .30f && far < 6 || l.Joined && Far(a.Feet, l.LateAt) < 1.6f && l.LateStands < 200; a.Looks += ((a.Stares ? 1 : 0) - a.Looks) * .05f; a.Bows += ((l.Taken && h.Crouched ? .8f : 0) - a.Bows) * .05f;
            bool wants = l.Taken && a.Kind == Kind.Wet && l.Close < Near + .8f && speed < .3f; if (wants) a.Takes = h.Lamp.At; a.Took = Math.Clamp(a.Took + (wants ? 1 / 70f : -1 / 30f), 0, .92f);
            if (falls && (a.Seed + turn) % 3 == 0) w.Cue(a.Kind switch { Kind.Kasa => "geta", Kind.Kappa => "kappa-step", Kind.Wet => "wade", Kind.Armour => "bar-knock", Kind.Doll => "cloth", Kind.Lamp => "paper", _ => "sandal" }, a.Feet, .4f);
        }
        // In the first light there is one less of them each time one does not look.
        if (Dawn(n) > .12f && n.All.Length > 1 && l.Since > l.Left)
        {
            for (int i = n.All.Length - 2; i >= 0; i--) { var a = n.All[i]; var to = a.Feet + new Vector3(0, 1, 0) - h.Eyes; if (Dot(Unit(to), h.Sight) > .45f && Length(to) < 45 && Dawn(n) < 1) continue; n.All = [.. n.All.Where(x => x != a)]; l.Left = l.Since + (int)(165 - 70 * Dawn(n)); break; }
        }
        static float Air(long t) { float u = t % 34 / 34f; return u * (1 - u); }
    }

    // ---------------------------------------------------------------- somebody comes home late

    private static void Late(ProjectGame w, Now n, Lead l)
    {
        if (!l.Taken) return; var lane = Roads.Value.Away; var h = w.Hunter; float s = lane.Find(h.Feet); if (l.Late < 0) { if (s < Roads.Value.Fork + 45 || Far(h.Feet, lane.On(s)) > 20 || s > lane.Length - 70) return; l.Late = s + 52; l.LateAt = l.LateBefore = lane.On(l.Late); l.LateLooks = lane.Way(l.Late); }
        l.LateBefore = l.LateAt; if (l.Joined)
        {
            // For once he goes with the face ahead, because they go the way that he looks.
            l.LateStands++; if (n.All.Length <= 3 || Dawn(n) >= 1) return; l.LateAt = Ground.On(Mix(l.LateAt, l.At(Math.Max(0, l.Gone - 2.6f), .1f), .03f)); return;
        }
        var near = n.All[..^1].MinBy(a => Far(a.Feet, l.LateAt)); float gap = near == null ? 99 : Far(near.Feet, l.LateAt); if (!l.Out && gap < 1.55f) { l.Joined = true; w.Facts["sakubei.led"] = "1"; w.Cue("cloth", l.LateAt + new Vector3(0, 1.2f, 0), .8f); return; }
        // He sees them only when they are past him. Then he stands for a while, and has seen nothing.
        if (!l.Saw && l.Late < s - 3 && gap < 14) { l.Saw = true; l.LateStands = 1; } if (l.Saw && l.LateStands is > 0 and < 150) { if (++l.LateStands == 70) w.Speak("“I have seen nothing,” says Sakubei.", 210); return; }
        if (l.Late < 2) return; l.Late -= (l.Saw ? 1.5f : .82f) / 60; l.LateAt = lane.On(l.Late); l.LateLooks = lane.Way(l.Late); if (w.Tick % 40 == 0) w.Cue("sandal", l.LateAt, .35f);
    }
    internal static Vector3? Voice(ProjectGame w, string text) => text.Contains("I have seen nothing") && w.Running is Parade && All.TryGetValue(Parade.Of(w), out var l) ? l.LateAt + new Vector3(0, 1.45f, 0) : null;

    // ---------------------------------------------------------------- the picture

    internal static void Draw(ProjectGame w, Now n, Canvas canvas)
    {
        if (!All.TryGetValue(n, out var l)) return; if (!l.Taken || Far(l.One.Feet, w.Hunter.Feet) < 70 && Dawn(n) < .5f) Reading.One(canvas, l.One, false, bows: float.Lerp(l.One.BowsBefore, l.One.Bows, canvas.Blend));
        if (l.Taken) l.Trail.Draw(canvas); var y = w.Hunter.Lamp; if (l.Taken && y.Yours && y.Lit) canvas.Lights.Add(LocalLight.Point(canvas.Between(y.Before, y.At) - new Vector3(0, HandLamp.Hangs * .83f, 0), new Vector3(1, .50f, .19f) * .75f * (.35f + .65f * l.Flame) * (1 - .8f * Dawn(n)) * (1 + .05f * MathF.Sin(canvas.Time * 8.3f) + .03f * MathF.Sin(canvas.Time * 19)), 13) with { Scatter = .2f });
        if (l.Late >= 0 && Far(l.LateAt, w.Hunter.Feet) < 90) { var feet = canvas.Between(l.LateBefore, l.LateAt); Folk.People.Draw(canvas, new("sakubei", feet, l.LateLooks, l.Saw && l.LateStands < 150 ? canvas.Eye : null, Lamp: false)); }
    }

    // ---------------------------------------------------------------- the pilot

    internal static (Vector3 At, Vector3 To) From(string step) { var r = Roads.Value; return (Gate.On(.6f, 0, 2.5f), r.Home.On(16)); }
    /// <summary>A good player takes the lantern, walks, and goes far round whoever comes along the road. A bad one goes straight on. Without any skill one runs.</summary>
    /// <summary>What one does here, for <see cref="Goals"/>.</summary>
    internal static (string Do, Vector3? At) Next(ProjectGame w, Now n)
    {
        if (!All.TryGetValue(n, out var l)) return ("Go on with them", null); if (!l.Taken) return (Far(n.All[^1].Feet, w.Hunter.Feet) < 2.1f ? "[look] Take the lantern" : "Go to the front, to the one with the lantern", n.All[^1].Feet + new Vector3(0, 1.0f, 0));
        if (l.Out) return ("[lamp] Light the lantern again", null); if (l.Trail.Waits) return ("Stand still until they have come up behind you", null); var lane = Roads.Value.Away; return ("Lead them down the road. Walk, and look after the light", lane.On(lane.Find(w.Hunter.Feet) + 9, 0) + new Vector3(0, 1.2f, 0));
    }
    internal static PlayerCommand Guide(ProjectGame w, Now n, Func<Vector3, PlayerCommand, PlayerCommand> look, float skill)
    {
        if (!All.TryGetValue(n, out var l)) return default; var h = w.Hunter; if (!l.Taken)
        {
            if (skill >= 0 && w.Offer?.Id == "parade.lamp" && n.Ticks % 20 == 0) return new(Held: Interact, Pressed: Interact); var to = Ground.On(l.One.Feet + Scale(Right(l.One.Ahead), 1.3f) + Scale(l.One.Ahead, .5f)); float far = Far(to, h.Feet); return look((far < 1 ? n.All[^1].Feet + new Vector3(0, 1.0f, 0) : to + new Vector3(0, 1.4f, 0)), new(MoveY: far > 1 ? 1 : far > .4f ? .3f : 0));
        }
        if (l.Trail.Waits && skill > .3f) return look(l.Trail.Middle + new Vector3(0, 1.5f, 0), default); if (l.Out) return l.Dark == 40 && skill > .1f ? new(Held: HandLamp.Key, Pressed: HandLamp.Key) : default; var lane = Roads.Value.Away; float s = lane.Find(h.Feet), side = 0; if (skill > .5f && l.Late >= 0 && !l.Joined && l.Late > s - 20 && l.Late < s + 26) side = 6;
        return look(lane.On(s + 5, side) + new Vector3(0, 1.4f, 0), new(MoveX: l.Since > 60 && l.Stands > 0 ? w.Tick / 300 % 2 == 0 ? .9 : -.9 : 0, MoveY: 1, Held: skill < .1f ? Sprint : default));
    }
}
