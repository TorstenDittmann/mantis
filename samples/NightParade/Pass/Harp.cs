using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The harp of ice. A fall has frozen into ten strings, and Setsu, who cannot see, plays on them what the wind has taught her. She lacks the end. The wind plays it to whoever is quiet, on strings that
/// she does not reach, and only somebody with eyes sees on which. The last one is not ice. It is hair.
/// Points are metres east (X) and south (Z, toward the road) of the middle of the strings.
/// Facts: harp.wind when one has heard the end, harp.hair when one has looked at the last string, harp.end is "heard" when one has struck it, and "hair" when one has told her what it is.
/// </summary>
internal static class Harp
{
    private static readonly Vector3 Middle = Ground.On(Isle.Of("icefall").At + new Vector3(-2, 0, -14.6f));
    public static Vector3 On(float x, float z, float up = 0) => Ground.On(Middle + new Vector3(x, 0, z), up);
    private static Vector3 On(Vector2 p, float up = 0) => On(p.X, p.Y, up);
    private static Vector3 L(float x, float z, float up = 0) => new(x, On(x, z).Y - Middle.Y + up, z);
    private static float Dice(int k, uint s = 0) => Maker.Dice(k, 2700 + s); private static float Smooth(float a, float b, float x) => Snow.Smooth(a, b, x);
    private static float Max(float a, float b) => MathF.Max(a, b);

    /// <summary>The ten strings of ice from the lowest to the highest, and the one of hair.</summary>
    public const int Strings = 11; private const int Hair = 10;
    private static float X(int i) => i == Hair ? 1.98f : -1.62f + .335f * i; private static float Z(int i) => i == Hair ? -.20f : .06f * Sin(i * 1.9f);
    private const float Top = 5.35f;
    /// <summary>What she plays, and what comes after it. She stands at the middle, and her arms are as long as arms are.</summary>
    private static readonly int[] Song = [4, 6, 5, 4, 2, 4, 5, 3], End = [8, 7, 9, Hair];
    private static readonly Vector2 Place_ = new(-.32f, .62f), Listens = new(-.55f, 1.25f), Holds = new(1.70f, .32f);

    /// <summary>Whether something that grows there would stand in the rock, or between it and the road.</summary>
    public static bool Stands(float x, float z, float round) { float a = x - Middle.X, b = z - Middle.Z; return Abs(a) < 11.5f + round && b > -14 - round && b < 1 || Abs(a) < 8 + round && b is >= 1 and < 13; }

    // ---------------------------------------------------------------- what one game remembers

    private sealed class Now
    {
        public Vector2 At = Place_, Was = Place_; public Vector3 Ahead = new(0, 0, -1), Hand; public float Took, TookBefore, Up, Speed, Fall; public bool Busy, Waits, Gone; public readonly long[] Struck = [.. Enumerable.Repeat(-9999L, Strings)]; public readonly float[] Hard = new float[Strings];
        public int Found, Still, Rest = 60, Loud; public string Text = ""; public long Said; public IEnumerator<Func<bool>>? Does; public Vector3 Feet;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>For pictures a stage at the harp can end in :wind, :end, :after or :hair.</summary>
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ =>
    {
        var n = new Now(); bool Is(string word) => Show.Stage?.Contains(word, StringComparison.Ordinal) == true; if (Show.Stage?.Contains("at:-13", StringComparison.Ordinal) == true) { if (Is(":wind")) n.Does = Blows(w, n).GetEnumerator(); if (Is(":after")) w.Facts["harp.end"] = "heard"; if (Is(":hair")) w.Facts["harp.end"] = "hair"; if (Is(":end")) n.Does = Ends(w, n).GetEnumerator(); }
        if (Ended(w) == "heard") (n.Fall, n.Gone) = (1, true); if (Ended(w) == "hair") (n.At, n.Was, n.Took, n.TookBefore, n.Hand, n.Ahead) = (Holds, Holds, 1, 1, Point(Hair, 1.12f), Vector3.Normalize(new Vector3(.45f, 0, -.9f))); return n;
    });
    private static string Ended(ProjectGame w) => w.Fact("harp.end"); private static bool There(ProjectGame w) => w.Chapter == Chapter.Free;
    private static Vector3 Point(int i, float up) => Middle + new Vector3(X(i), up, Z(i));

    private static void Says(ProjectGame w, Now n, string text) { (n.Text, n.Said) = (text, w.Tick); w.Speak(text, 100 + text.Length * 4); }
    private static Vector3 Mouth(Now n) => On(n.At, 1.40f);
    /// <summary>Where the mouth is that says this.</summary>
    public static Vector3? Mouth(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n.Text == text && w.VoiceTicks > 0 ? Mouth(n) : null;
    public static string Thought(ProjectGame w) => Ended(w) switch { "heard" => "I know how it ends.", "hair" => "She has the last string in her hands.", _ => w.Fact("harp.hair") != "" ? "Ten strings of ice, and one of hair." : w.Fact("harp.wind") != "" ? "The wind knows the end." : w.Fact("harp.met") != "" ? "A song that stops, always at the same place." : "" };

    /// <summary>A string sounds, and what lay on it falls down.</summary>
    private static void Strike(ProjectGame w, Now n, int i, float hard) { n.Struck[i] = w.Tick; n.Hard[i] = hard; w.Cue("harp-" + i, Point(i, 1.4f), hard); }

    public static void Tick(ProjectGame w)
    {
        if (!There(w)) return; var h = w.Hunter; float far = Exact.Far(h.Feet, Middle); if (far > 160) return; var n = Of(w); (n.Was, n.TookBefore, n.Speed) = (n.At, n.Took, 0);
        n.Still = Exact.Far(h.Feet, n.Feet) < .004f && w.Rival == null ? n.Still + 1 : 0; n.Feet = h.Feet; if (n.Loud > 0) n.Loud--;
        if (n.Does != null) { if (n.Does.Current is { } wait && !wait()) return; if (n.Does.MoveNext()) return; n.Does = null; n.Busy = false; n.Rest = 70; }
        string end = Ended(w); if (end == "heard") return; if (end == "hair") { n.Took = 1; n.Hand = Point(Hair, 1.12f); if (far < 60 && --n.Rest < 0) n.Does = Hums(w, n).GetEnumerator(); return; }
        if (far > 70 || w.Rival != null) return; if (--n.Rest < 0) n.Does = Plays(w, n).GetEnumerator();
    }

    // ---------------------------------------------------------------- what she does

    private static Func<bool> Waits(int ticks, Action<int>? each = null) { int t = 0; return () => { each?.Invoke(t); return ++t > ticks; }; }
    private static Func<bool> Goes(ProjectGame w, Now n, float pace, Vector2 to, Vector3 then)
    {
        then = Vector3.Normalize(then);
        return () =>
        {
            var way = to - n.At; float left = way.Length(); if (left < .05f) { n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, then, .12f)); return Vector3.Dot(n.Ahead, then) > .97f; } float step = Min(left, pace / 60); way /= left; n.At += way * step; n.Speed = pace; n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, Exact.Unit(new Vector3(way.X, 0, way.Y) + then * .6f), .10f)); return false;
        };
    }
    /// <summary>One note: the hands go to the string, and at the end of the way it sounds.</summary>
    private static Func<bool> Note(ProjectGame w, Now n, int i, int ticks, float hard) { var from = n.Hand == default ? Point(i, 1.2f) : n.Hand; var to = Point(i, 1.16f + .10f * Sin(i * 2.3f)) + new Vector3(0, 0, .03f); return Waits(ticks, t => { float q = Min(1, t / (ticks * .7f)); n.Hand = Vector3.Lerp(from, to, Easing.Smooth(q)) + new Vector3(0, .04f, .10f) * Sin(q * PI); n.Took = Min(1, n.Took + .05f); if (t == (int)(ticks * .7f)) Strike(w, n, i, hard); }); }

    /// <summary>The song as far as she knows it. Then she listens, and whoever is quiet as well hears more.</summary>
    private static IEnumerable<Func<bool>> Plays(ProjectGame w, Now n)
    {
        if (Vector2.Distance(n.At, Place_) > .1f) yield return Goes(w, n, .7f, Place_, new(0, 0, -1)); int[] beats = [44, 30, 30, 52, 44, 30, 30, 66];
        for (int k = 0; k < Song.Length; k++) yield return Note(w, n, Song[k], beats[k], .8f);
        // Her hands stay in the air, and she turns her ear up.
        int t = 0, quiet = 0; n.Waits = true; float near = Exact.Far(w.Hunter.Feet, Middle);
        yield return () => { t++; near = Exact.Far(w.Hunter.Feet, Middle); n.Took = Max(.55f, n.Took - .01f); n.Up = Min(1, n.Up + .02f); quiet = n.Still > 0 && w.VoiceTicks <= 0 && n.Loud <= 0 ? quiet + 1 : 0; return near < 13 && quiet > 170 || t > (near < 13 ? 420 : 240); };
        n.Waits = false;
        if (near < 13 && quiet > 170) { foreach (var part in Blows(w, n)) yield return part; }
        else if (near < 13)
        {
            if (w.VoiceTicks <= 0) { w.Facts["harp.met"] = "1"; Says(w, n, Next(w, "harp.loud", "“Stand still,” says the player. “It hears you.”", "“You have boots,” she says. “The wind does not play for boots.”", "“It was just going to,” she says.")); } yield return Waits(200, _ => { n.Took = Max(0, n.Took - .02f); n.Up = Max(0, n.Up - .02f); });
        }
        yield return Waits(60, _ => { n.Took = Max(0, n.Took - .03f); n.Up = Max(0, n.Up - .03f); });
    }

    /// <summary>Three strings out of her reach, and one that she has never found.</summary>
    private static IEnumerable<Func<bool>> Blows(ProjectGame w, Now n)
    {
        w.Cue("harp-wind", Middle + new Vector3(3, 4, -1), 1); yield return Waits(90); int[] beats = [50, 38, 38, 150]; for (int k = 0; k < End.Length; k++) { Strike(w, n, End[k], k == 3 ? .7f : 1); yield return Waits(beats[k]); }
        bool first = w.Fact("harp.wind") == ""; w.Facts["harp.met"] = w.Facts["harp.wind"] = "1"; Says(w, n, first ? "“There,” says the player. “You have eyes. Which ones were they?”" : Next(w, "harp.again", "“Four,” she says. “I have counted them. I only find six.”", "“Every winter it tells me,” she says. “And every winter I ask: which ones?”", "“There,” she says."));
        yield return Waits(360, _ => { n.Took = Max(0, n.Took - .02f); n.Up = Max(0, n.Up - .01f); });
        // She waits for a while, so that somebody can answer her.
        if (first || n.Found > 0) { int t = 0; yield return () => ++t > 900 && n.Found == 0 || t > 2400; }
    }
    private static string Next(ProjectGame w, string id, params string[] lines) { int i = int.TryParse(w.Fact("said." + id), out int k) ? k : 0; w.Facts["said." + id] = $"{i + 1}"; return lines[Math.Min(i, lines.Length - 1)]; }

    /// <summary>What to do here now, in one plain line, and where. Tale puts it on the screen. Null when there is nothing to do here at the moment.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (!There(w) || Ended(w) != "") return null; var n = Of(w);
        if (w.Fact("harp.met") == "") return ("[look] Talk to the blind woman at the ice", Mouth(n));
        if (w.Fact("harp.wind") == "") return ("Stand still beside her until the wind plays", On(Listens));
        if (w.Fact("harp.three") == "") return ("[look] Strike the three strings that the wind moved", Point(End[Math.Min(n.Found, 2)], 1.3f));
        return w.Fact("harp.hair") == "" ? ("[look] Look at the last string on the right", Point(Hair, 1.25f)) : ("[look] Strike the last string, or tell her that it is hair", Point(Hair, 1.25f));
    }

    /// <summary>One strikes a string for her.</summary>
    private static void Try(ProjectGame w, int i)
    {
        var n = Of(w); Strike(w, n, i, .95f); n.Loud = 200; if (w.Fact("harp.wind") == "" || Ended(w) != "" || n.Busy) { if (w.VoiceTicks <= 0 && Ended(w) == "" && !n.Busy) Says(w, n, Next(w, "harp.touch", "“That is not how it goes,” says the player.", "“Listen first,” she says.")); return; }
        if (i == End[n.Found]) n.Found++; else { bool was = n.Found > 0; n.Found = i == End[0] ? 1 : 0; if (n.Found == 0) Says(w, n, was ? "“No,” she says. “But so it begins.”" : Next(w, "harp.no", "“No,” she says.", "“Further away from me,” she says. “I would have found that one.”", "“No,” she says. “Wait until it plays again.”")); }
        if (n.Found == 1 && w.Fact("said.harp.one") == "") { w.Facts["said.harp.one"] = "1"; Says(w, n, "“Yes,” she says, and does not breathe."); } if (n.Found == 3) { n.Busy = true; n.Does = Lacks(w, n).GetEnumerator(); }
    }
    private static IEnumerable<Func<bool>> Lacks(ProjectGame w, Now n)
    {
        yield return Waits(70); Says(w, n, "“And one more,” says the player. “I have felt along the ice from one side to the other. There are ten.”"); yield return Waits(420); n.Waits = false; w.Facts["harp.three"] = "1"; n.Busy = false; int t = 0; yield return () => ++t > 3600;
    }

    /// <summary>The last string is struck. She plays the song from the beginning, with its end, and nobody has to play it again.</summary>
    private static IEnumerable<Func<bool>> Ends(ProjectGame w, Now n)
    {
        n.Busy = true; n.Took = 0; w.Facts["harp.end"] = "heard"; Strike(w, n, Hair, 1); yield return Waits(260); Says(w, n, "“So low,” says the player. “I have always looked for it above.”"); yield return Waits(330); int[] beats = [44, 30, 30, 52, 44, 30, 30, 60];
        for (int k = 0; k < Song.Length; k++) yield return Note(w, n, Song[k], beats[k], 1); for (int k = 0; k < 4; k++) { Strike(w, n, End[k], 1); yield return Waits(k == 3 ? 170 : 44, _ => n.Took = Max(0, n.Took - .02f)); }
        yield return Goes(w, n, .8f, Listens + new Vector2(-1.2f, 2.0f), new(.4f, 0, -.9f)); w.Cue("ice-crack", Middle + new Vector3(0, 4, 0), 1.1f); yield return Waits(80); w.Cue("harp-falls", Middle + new Vector3(0, 2, 0), 1); w.Hunter.Shake = Max(w.Hunter.Shake, .6f); yield return Waits(150, t => n.Fall = t / 150f); n.Fall = 1; yield return Waits(120);
        Says(w, n, "“Water,” says the player. “In the middle of the winter.”"); yield return Waits(300); Says(w, n, "“Then I can go on,” she says. “Thank you for your eyes.”"); yield return Waits(260); yield return Goes(w, n, .75f, new(-3.2f, 7.5f), new(-.4f, 0, .9f)); yield return Goes(w, n, .8f, new(-7.5f, 13.5f), new(-.8f, 0, .5f));
        yield return () => { var to = new Vector2(-34, 24.6f) - n.At; float left = to.Length(); to /= left; n.At += to * .85f / 60; n.Speed = .85f; n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, new(to.X, 0, to.Y), .08f)); return left < 1 || Exact.Far(w.Hunter.Feet, On(n.At)) > 60; }; n.Gone = true;
    }

    /// <summary>One has told her what it is.</summary>
    private static IEnumerable<Func<bool>> Learns(ProjectGame w, Now n)
    {
        n.Busy = true; w.Facts["harp.end"] = "hair"; yield return Waits(150); Says(w, n, "“Hair,” says the player."); yield return Waits(260); yield return Goes(w, n, .5f, Holds, Vector3.Normalize(new Vector3(.45f, 0, -.9f))); var to = Point(Hair, 1.12f); n.Hand = to + new Vector3(-.1f, -.2f, .2f); var from = n.Hand; yield return Waits(130, t => { n.Took = Easing.Smooth(t / 130f); n.Hand = Vector3.Lerp(from, to, Easing.Smooth(t / 130f)); }); n.Took = 1; n.Hand = to; w.Cue("rub", to, .4f); yield return Waits(200);
        Says(w, n, "“My sister went ahead, to see whether the road was free,” says the player. “She always sang the end.”"); yield return Waits(470); Says(w, n, "“I thought that the wind had learned it from somebody,” she says."); yield return Waits(400);
    }
    /// <summary>She knows the comb by the tooth that is missing.</summary>
    private static IEnumerable<Func<bool>> Combs(ProjectGame w, Now n) { n.Busy = true; w.Cue("rub", n.Hand, .5f); yield return Waits(170); Says(w, n, "“The seventh tooth,” says the player. “That was me. She never said a word about it.”"); yield return Waits(480); Says(w, n, "“Is she sitting?” she says. “Then it is good.”"); yield return Waits(360); n.Busy = false; }

    /// <summary>From then on the song needs no end. She holds the last string, and the wind plays the rest.</summary>
    private static IEnumerable<Func<bool>> Hums(ProjectGame w, Now n) { int[] beats = [60, 40, 40, 74, 60, 40, 40, 300]; for (int k = 0; k < Song.Length; k++) { Strike(w, n, Song[k], .55f); int long_ = beats[k]; yield return Waits(long_, _ => { n.Took = 1; n.Hand = Point(Hair, 1.12f); }); } if (w.Fact("sister.comb") == "given") for (int k = 0; k < 3; k++) { Strike(w, n, End[k], .45f); yield return Waits(46, _ => { n.Took = 1; n.Hand = Point(Hair, 1.12f); }); } yield return Waits(700); }

    private static string Line(ProjectGame w, Now n)
    {
        if (Ended(w) == "hair") return Next(w, "harp.held", "“It is not cold,” says the player. “Come and feel.”", "“It does not need an end,” she says. “It needs somebody who holds it.”", "“When it thaws, I will comb it,” she says.");
        if (w.Fact("harp.three") != "") return Next(w, "harp.three", "“There must be one more,” she says. “I do not find it. Do you see it?”", "“Do not tell me that there is none,” she says.");
        if (w.Fact("harp.wind") != "") return Next(w, "harp.which", "“Which ones?” she says. “You only have to strike them.”", "“I do not see them move,” she says. “I do not see anything.”", "“Stand still, and it plays them again,” she says.");
        return Next(w, "harp.talk", "“Do you hear that it stops?” says the player. “It does not stop there.”", "“I have it from the wind,” she says. “It plays the end only when nobody makes a noise.”", "“Stand still,” she says. “Then listen.”");
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!There(w) || !Games.TryGetValue(w, out var n) || Exact.Far(w.Hunter.Feet, Middle) > 9) yield break; string end = Ended(w);
        if (end == "heard") { if (n.Fall >= 1 && n.Gone) yield return new("harp.gone", Point(Hair, 1.2f), "Look where the last string was", x => x.Tell("Water runs over the stone. The hair is gone. Nobody has cut it.", 280)) { Reach = 3.2f }; yield break; }
        if (!n.Busy) yield return new("talk.harp", Mouth(n), "Talk to the player", x => { var now = Of(x); x.Facts["harp.met"] = "1"; now.Loud = 260; Says(x, now, Line(x, now)); }) { Reach = 2.7f };
        if (Blade.Hands.Given(w, "warm") && w.Fact("harp.warm") == "" && !n.Busy) yield return new("harp.warm", On(n.At, .95f), "Warm the hands of the player", x => Blade.WarmBreath.On(x, On(Of(x).At, .95f), y => { y.Facts["harp.warm"] = "1"; Says(y, Of(y), "“Now I feel the strings again,” says the player. “For days I have only heard them.”"); })) { Reach = 2.2f };
        if (end == "hair" && w.Fact("sister.comb") == "taken" && !n.Busy) yield return new("harp.comb", Mouth(n) - new Vector3(0, .55f, 0), "Give her the comb", x => { var now = Of(x); x.Facts["sister.comb"] = "given"; now.Does = Combs(x, now).GetEnumerator(); }) { Reach = 2.7f };
        if (end == "hair") yield break; var h = w.Hunter;
        for (int i = 0; i < Hair; i++) { int me = i; var at = Point(i, Math.Clamp(h.Eyes.Y - Middle.Y - .28f, .9f, 1.7f)); if (Exact.Far(On(n.At), at) < .45f && n.Took > .2f) continue; yield return new("harp.string" + i, at, "Strike this string", x => Try(x, me)) { Reach = 2.1f }; }
        var last = Point(Hair, 1.25f); if (w.Fact("harp.hair") == "") yield return new("harp.look", last, "Look at the last string", x => { x.Facts["harp.hair"] = "1"; x.Tell("It is not ice. It is hair, black, and as long as the fall is high.", 280); }) { Reach = 2.3f };
        else if (w.Fact("harp.three") != "" && !n.Busy) { yield return new("harp.last", last, "Strike the last string", x => { var now = Of(x); now.Does = Ends(x, now).GetEnumerator(); }) { Reach = 2.3f }; yield return new("harp.tell", Mouth(n) - new Vector3(0, .55f, 0), "Tell her that it is hair", x => { var now = Of(x); x.Speak("“It is hair,” you say.", 120); now.Does = Learns(x, now).GetEnumerator(); }) { Reach = 2.7f }; }
        else yield return new("harp.string10", last, "Strike the last string", x => { var now = Of(x); Strike(x, now, Hair, .5f); now.Loud = 200; if (x.VoiceTicks <= 0) Says(x, now, "“What was that?” says the player."); }) { Reach = 2.3f };
    }

    // ---------------------------------------------------------------- what cannot be walked through

    public static void Solids(Plan plan)
    {
        Vector4 none = new(1, 1, 1, 0); for (float x = -9.5f; x < 9.5f; x += 2) for (float z = -1.7f; z > -11; z -= 2) { if (Blade.Sister.Hollow(x + 1, z)) continue; float high = Rock(x + 1, z) ; if (high - L(x + 1, z).Y > .9f) plan.Box(Middle + new Vector3(x + 1, L(x + 1, z).Y - 1, z), new(2.02f, high - L(x + 1, z).Y + 1, 2.02f), 0, none); }
        plan.Box(Middle + new Vector3(0, -.5f, -.35f), new(9.2f, 6, .5f), 0, none); foreach (var (x, z, r) in ((float, float, float)[])[(-2.9f, .15f, .62f), (2.75f, .15f, .55f), (-4.0f, .1f, .5f), (3.8f, .1f, .5f)]) plan.Post(On(x, z), r, 5);
    }

    // ---------------------------------------------------------------- how it is made

    internal static readonly Look Cliff = new("fieldstone", new Wear(.45f, .5f, .30f) { Uneven = 1, Tint = new(.52f, .53f, .56f, .7f) }, 1.9f, true); internal static readonly Look Strands = new("ash", default) { Plain = new(new(.010f, .009f, .011f, 1), 0, .34f) };
    /// <summary>How high the top of the rock is. At its sides it goes down to the land, and behind it the land comes up to it.</summary>
    private static float Rock(float x, float z)
    {
        // It has broken in great blocks, each with its own height, and it rises to the right as the neck of the harp does.
        float land = L(x, z).Y, far = Abs(x), q = (x + 40) / 2.3f, cell = Floor(q), at = Smooth(.90f, 1, q - cell); float Of(float c) { float mid = Abs(c * 2.3f - 40 + 1.15f); return (6.7f + 1.9f * Smooth(-3, 4.5f, c * 2.3f - 40 + 1.15f) + 1.5f * (Dice((int)c + 700, 54) - .5f) * Smooth(2.2f, 4, mid)) * Smooth(10.6f, 5.4f, .65f * mid + .35f * far); }
        float back = Smooth(-13.5f, -7.5f, z), top = land + (float.Lerp(Of(cell), Of(cell + 1), at)) * back, foot = land - .15f - .9f * Smooth(9.4f, 10.8f, far); return Max(foot, float.Lerp(foot, top, Smooth(11.0f, 9.0f, far)));
    }
    private static float Face(float x, float y)
    {
        // Blocks that lie on each other in rows, each row a little further back than the one below, and a hollow in the middle that the water has washed out.
        float row = Math.Clamp(Floor(y / Course), 0, 5), hollow = 1.25f * Smooth(2.7f, 1.7f, Abs(x)) * Smooth(6.1f, 5.1f, y), rough = 1 - Smooth(0, .3f, hollow); return -.75f + .06f * Maker.Wave(x * 1.3f, y * .9f, 2705) + rough * (.75f * (Block(x, row) - .4f) - .26f * row) * (1 - Smooth(2.3f, 1.9f, Abs(x - 6.1f)) * Smooth(3.6f, 3.4f, y)) - (1 - rough) * .10f * y - hollow - Blade.Sister.Recess(x, y);
    }
    private const float Course = 1.75f, Broad = 2.2f;
    private static float Block(float x, float row) => Dice((int)Floor((x + row * .95f + 30) / Broad) * 13 + (int)row * 57, 53);

    private static void Build(Maker m, Maker fine)
    {
        // The rock: up its face, over the lip, and back to the hill.
        const float wide = 11.4f; Vector3 Skin(float u, float v)
        {
            float x = (u * 2 - 1) * wide; if (v < .55f) { float q = v / .55f, z = Face(x, 0), foot = L(x, 0).Y - .5f, top = Max(foot + .2f, Rock(x, -1.7f)), y = float.Lerp(foot, top, q); z = Face(x, y - L(x, 0).Y); float round = Smooth(.86f, 1, q); return new(x, y - .25f * round - 1.3f * Smooth(8.8f, 10.4f, Abs(x)), z - .5f * round); }
            float b = (v - .55f) / .45f, zz = float.Lerp(-1.75f, -13.6f, b); return new(x, Rock(x, zz), zz);
        }
        // Every block has its own tone, and what looks up is lighter than what looks down.
        Vector4 Shade(float u, float v) { float x = (u * 2 - 1) * wide, y = v / .55f * 7.5f, dark = v < .55f ? Smooth(2.9f, 1.9f, Abs(x)) * Smooth(6.2f, 5.2f, y) : 0, row = Math.Clamp(Floor(y / Course), 0, 5), edge = Smooth(.80f, 1, y / Course - row), block = Block(x, row); return new(Vector3.Lerp(new(.55f, .57f, .72f), new(1.55f, 1.42f, 1.28f), block) * (.75f + .5f * edge) * (1 - .55f * dark), 1); }
        // Two sheets, because the ceiling of the hollow looks down and the top looks up.
        m.Sheet(Cliff, (u, v) => Skin(u, v * .55f), 150, 34, Vector3.UnitZ, (u, v) => new(u * 2 * wide, v * 11.55f), (u, v) => Shade(u, v * .55f)); m.Sheet(Cliff, (u, v) => Skin(u, .55f + .45f * v), 60, 16, Vector3.UnitY, (u, v) => new(u * 2 * wide, 11.55f + v * 9.45f), (u, v) => Shade(u, .55f + .45f * v));
        // Loose blocks at its foot.
        for (int i = 0; i < 13; i++) { float x = (Dice(i, 1) * 2 - 1) * 9.5f, z = .1f + 1.5f * Dice(i, 2) * Dice(i, 3); if (Abs(x) < 3.4f) continue; float size = i < 3 ? 1.5f + .4f * i : .35f + .8f * Dice(i, 4) * Dice(i, 5); m.Stone(Cliff, L(x, z, size * .15f), new(size * 1.3f, size * .85f, size), Dice(i, 6) * Tau, .85f, new(.8f + .3f * Dice(i, 7)), 12); }
        // The fall is the frame of the harp: on the left one heavy column, on the right two, and over them a thick neck that rises to the right. Each stands on a broad foot.
        var ice = new Vector3(.62f, 0, 0);
        void Column(float x, float z, float top, float r, float leans, int seed) => m.Sheet(Snow.Ice, (u, v) => { float a = u * Tau, foot = L(x, .2f).Y - .15f, wide = r * Pow(Smooth(-.02f, .10f, v), .6f) * (.80f + .30f * Pow(1 - v, 4) - .22f * Sin(v * PI) + .75f * Pow(v, 6)) * (1 + .07f * Sin(v * 9 + seed)) * (1 + .13f * Cos(a * 5 + seed + v * 1.4f)); return new(x + leans * Sin(v * PI) + Sin(a) * wide, float.Lerp(top, foot, v), z + .16f * v + Cos(a) * wide * .8f); }, 16, 12, Vector3.UnitZ, (u, v) => new(u * r * 5, v * 6), (_, v) => new(ice * (1.15f - .3f * v), 1), (u, _, n) => { var o = new Vector3(Sin(u * Tau), 0, Cos(u * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        Column(-2.88f, -.02f, 6.5f, .60f, -.16f, 1); Column(-3.80f, -.30f, 5.2f, .34f, .05f, 2); Column(2.72f, .02f, 7.6f, .38f, .04f, 3); Column(3.52f, -.10f, 8.5f, .68f, .22f, 4);
        m.Sheet(Snow.Ice, (u, v) => { float x = -3.45f + 7.5f * u, t = v * PI, ends = Pow(Smooth(-.02f, .10f, Min(u, 1 - u)), .6f), lump = 1 + .22f * Sin(x * 1.7f) + .10f * Sin(x * 4.3f + 1), high = 6.25f + 2.35f * Pow(u, 1.6f) - .45f * Sin(u * PI) + .10f * Sin(x * 2.1f), low = Top + .02f, mid = (high + low) / 2; return new(x, mid + (high - low) / 2 * Cos(t) * ends, -.30f + (.50f + .28f * u) * Sin(t) * lump * ends + .12f * v); }, 26, 8, Vector3.UnitZ, (u, v) => new(u * 6, v * 1.6f), (_, v) => new(ice * (1.2f - .3f * v), 1));
        // Between the strings hang a few points, long at the sides and short in the middle.
        for (int i = 0; i < 9; i++) { float x = -2.15f + 4.35f * (i + .6f * Dice(i, 10)) / 9; if (Enumerable.Range(0, Strings).Min(s => Abs(X(s) - x)) < .10f) x += .13f; float l = (.22f + 1.25f * Pow(Abs(x) / 2.2f, 2)) * (.6f + .7f * Dice(i, 11)); m.Tube(Snow.Ice, [new(x, Top + .16f, .04f), new(x, Top - l * .25f, .05f), new(x + .01f, Top - l * .6f, .05f), new(x + .01f, Top - l, .05f)], t => (.055f + .05f * l) * Pow(1 - t, .8f) + .003f, ice, 6); }
        Vector3 Edge(float x, int row) { float foot = L(x, 0).Y; return new(x, foot + row * Course - .10f, Face(x, row * Course - .15f) + .02f); } Castle.Curtain(m, Edge(-6.4f, 3), Edge(-4.5f, 3), Vector3.UnitZ, 2.1f, .10f, 71, -99); Castle.Curtain(m, Edge(5.0f, 3), Edge(7.6f, 3), Vector3.UnitZ, 1.7f, .10f, 72, -99);
        // Where the strings stand on the ground the ice has made a sill.
        m.Sheet(Snow.Ice, (u, v) => { float x = -2.7f + 5.4f * u, t = v * PI, lump = .6f + .4f * Abs(Sin(x * 2.3f + .7f * Sin(x * 1.1f))); return L(x, .04f - .42f * Cos(t) * (.7f + .5f * lump), .34f * Sin(t) * lump * Smooth(0, .06f, Min(u, 1 - u)) - .03f); }, 28, 6, Vector3.UnitY, (u, v) => new(u * 5, v), (_, _) => new(ice, 1));
        // What she has with her: a stick and a bundle in a cloth, on a stone that she has swept.
        m.Slab(Looks.Field, L(-2.75f, 1.75f, .10f), new(.85f, .34f, .55f), .3f, new(.8f), 5, null, 12);
    }
    private static void Bundle(Maker m) { var at = L(-2.62f, 1.72f, .28f); m.Sheet(Looks.Indigo, (u, v) => { float a = u * Tau, q = Sin(v * PI * .5f); return at + new Vector3(Cos(a) * .20f * q * (1 + .06f * Sin(a * 5)), .24f * Cos(v * PI * .5f) + .02f * Sin(a * 3) * q, Sin(a) * .14f * q); }, 26, 12, Vector3.UnitY, (u, v) => new(u, v * .4f)); foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Indigo, .018f, at + new Vector3(0, .24f, 0), at + new Vector3(s * .07f, .30f, .02f), at + new Vector3(s * .12f, .25f, .05f)); }
    private static readonly House Stick = new("pass-harp-stick", (m, _, _) => { Bundle(m); m.Log(Looks.Clean, L(-2.98f, 1.95f, 0), L(-3.12f, .46f, 1.52f), .013f, .011f, new(.02f, 0, 0), new(.75f, .62f, .48f), .05f, 8); }, 2);

    /// <summary>One string from its middle. The low ones are as thick as a wrist, and the high ones as a finger.</summary>
    private static readonly House[] Lines = [.. Enumerable.Range(0, Hair).Select(i => new House("pass-harp-string" + i, (m, _, _) =>
    {
        float r = float.Lerp(.058f, .018f, Pow(i / 9f, .8f)) * (1 + .22f * (Dice(i, 51) - .5f)), foot = L(X(i), 0).Y; float bead = .25f + .5f * Dice(i, 52); m.Tube(Snow.Ice, [.. Enumerable.Range(0, 17).Select(k => { float t = k / 16f; return new Vector3(.018f * Maker.Wave(t * 3, i, 2720), float.Lerp(Top + .12f, foot - .02f, t), .018f * Maker.Wave(t * 3, i, 2721)); })], t => r * (1 + 3.4f * Pow(1 - t, 11) + 3.0f * Pow(t, 13) + .9f * Exp(-Pow((t - bead) / .035f, 2)) + .16f * Sin(t * 11 + i * 2)), new(.30f + .25f * Dice(i, 20), 0, 0), 6);
    }, 3) { Casts = 0b0001 })];
    /// <summary>The last one. It comes out of the ice over the hollow, and at its end it is still combed.</summary>
    private static readonly House Long = new("pass-harp-hair", (m, _, _) =>
    {
        for (int i = 0; i < 15; i++) { float a = Dice(i, 21) * Tau, q = Sqrt(Dice(i, 22)), end = .62f + .30f * Dice(i, 23); m.Tube(Strands, [.. Enumerable.Range(0, 14).Select(k => { float t = k / 13f, y = float.Lerp(Top + .30f, end, t), wide = .022f + .040f * Smooth(.55f, 1, t) + .030f * Pow(1 - t, 9); return new Vector3(Cos(a + t * 2.6f) * q * wide + .012f * Sin(t * 5), y, Sin(a + t * 2.6f) * q * wide + .010f * Sin(t * 7)); })], t => .0115f * (1 - .85f * Smooth(.75f, 1, t)), null, 4); }
        // Somebody tied it once.
        m.Tube(Looks.Red, [.. Enumerable.Range(0, 25).Select(k => new Vector3(Cos(k * Tau / 8) * .029f + .012f * Sin(.86f * 5), 1.02f + .0009f * k, Sin(k * Tau / 8) * .029f))], _ => .0036f, null, 5); m.Cord(Looks.Red, .0030f, new(.02f, 1.02f, .02f), new(.05f, .97f, .035f), new(.045f, .88f, .03f));
    }, 3) { Casts = 0b0001 };
    /// <summary>What comes after it: water that runs over the lip, and pieces of what hung there.</summary>
    private static readonly House Shards = new("pass-harp-shards", (m, _, _) => { for (int i = 0; i < 26; i++) { float x = -2.0f + 3.9f * Dice(i, 24), z = .15f + 1.5f * Dice(i, 25), a = Dice(i, 26) * PI, l = .08f + .38f * Dice(i, 27) * Dice(i, 28), r = .020f + .040f * Dice(i, 29); var on = new Vector3(Cos(a) * l, .02f * Dice(i, 30), Sin(a) * l); var p = L(x, z, r + .06f); m.Tube(Snow.Ice, [p - on, p, p + on], t => r * (1 - .3f * t), new(.45f, 0, 0), 5, null, 0, true); } }, 3) { Casts = 0b0001 };
    private static readonly House Running = new("pass-harp-fall", (m, _, _) =>
    {
        for (int i = 0; i < 11; i++)
        {
            float x = -1.75f + 3.6f * (i + .7f * Dice(i, 41)) / 11, r = .030f + .120f * Pow(Dice(i, 42), 2), foot = L(x, .3f).Y + .04f, off = .10f + .16f * Dice(i, 43);
            m.Tube(Snow.Ice, [.. Enumerable.Range(0, 13).Select(k => { float t = k / 12f, out_ = Smooth(0, .12f, t); return new Vector3(x + .06f * Maker.Wave(t * 3, i, 2730), float.Lerp(Top + .30f, foot, t * t * .35f + t * .65f), -.12f + (.12f + off) * out_ + .08f * t); })], t => r * (1.5f - .9f * Smooth(0, .3f, t) + .35f * Maker.Wave(t * 8, i, 2731) + 1.1f * Pow(t, 14)), new(.30f + .5f * Dice(i, 44), .7f + .3f * Dice(i, 45), 0), 7);
        }
    }, 3) { Casts = 0 };
    /// <summary>Where it runs then: from the foot of the rock through the snow and down to the west. 1 in the middle of the water.</summary>
    private static readonly Vector2[] Rill = [new(-1.0f, 1.0f), new(-1.3f, 2.9f), new(-2.6f, 4.6f), new(-5.2f, 5.9f), new(-9.4f, 7.6f)];
    private static float Wet(float x, float z) { float d = Max(0, new Vector2(Max(0, Abs(x - .05f) - 1.55f), z - .55f).Length() - .42f); for (int i = 0; i + 1 < Rill.Length; i++) d = Min(d, Ground.SegmentFar(new(x, 0, z), new(Rill[i].X, 0, Rill[i].Y), new(Rill[i + 1].X, 0, Rill[i + 1].Y))); return 1 - Smooth(.16f, .62f, d + .12f * Maker.Wave(x * 1.7f, z * 1.7f, 2745)); }
    private static readonly Lazy<Mesh> Water = new(() =>
    {
        var v = new List<Vertex>(); var ix = new List<uint>(); void Net(int nu, int nv, Func<float, float, (Vector2 At, float Edge)> at, Vector2 runs) { uint first = (uint)v.Count; for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) { var (p, edge) = at(i / (float)nu, j / (float)nv); v.Add(new(L(p.X, p.Y, .055f), new(.96f, .28f, 0), new(edge, 1, 0, 1), runs)); } for (uint j = 0; j < nv; j++) for (uint i = 0; i < nu; i++) { uint q = first + j * (uint)(nu + 1) + i, r = q + (uint)nu + 1; ix.AddRange([q, r, q + 1, q + 1, r, r + 1]); } }
        Net(26, 8, (a, b) => (new(-2.1f + 4.3f * a, -.2f + 1.5f * b), Pow(Abs(b * 2 - 1), 3)), new(.02f, .10f));
        for (int k = 0; k + 1 < Rill.Length; k++) { var (from, to) = (Rill[k], Rill[k + 1]); var way = Vector2.Normalize(to - from); var side = new Vector2(-way.Y, way.X); float long_ = Vector2.Distance(from, to); Net(4, 10, (a, b) => (Vector2.Lerp(from, to, b * 1.03f) - side * (a - .5f) * .9f, Pow(Abs(a * 2 - 1), 2)), way * .55f); }
        return new([.. v], [.. ix]) { Shading = Snow.Spring };
    });

    private static readonly Lazy<(House Fall, Mesh Snow, Mesh After)> Made = new(() => (new House("pass-harp", (m, fine, _) => Build(m, fine), 8) { Plain = 30, Casts = 0b0111 }, Lies(false), Lies(true)));
    private static Mesh Lies(bool after)
    {
        var snow = new Snow();
        // It lies on the rock, on the thick columns, and before them up to the ankles. Only she has walked here, always the same way.
        snow.Sheet(44, 20, (u, v) => { float x = (u * 2 - 1) * 9.6f, z = float.Lerp(-1.35f, -12.6f, v), edge = Sqrt(Max(0, 1 - Pow(1 - Min(1, v * 9), 2))) * Smooth(0, .08f, Min(u, 1 - u)); return new(x, Min(Rock(x, z), Min(Rock(x - .34f, z), Rock(x + .34f, z))) + (.34f + .12f * Maker.Wave(x * .8f, z * .8f, 2740)) * edge - .05f, z + .14f * (1 - Min(1, v * 9)) * Maker.Wave(x * 1.5f, 2, 2741)); });
        // On every ledge of the rock lies a cushion.
        for (int row = 0; row < 4; row++) for (int c = 0; c < 10; c++)
        {
            float x0 = (c + 9) * Broad - 30 - row * .95f + .08f, x1 = x0 + Broad - .16f, mid = (x0 + x1) / 2, y = (row + 1) * Course; if (Abs(mid) > 8.6f || Abs(mid) < 3.9f || Min(Rock(x0, -1.7f) - L(x0, 0).Y, Rock(x1, -1.7f) - L(x1, 0).Y) < y + .4f) continue; float front = Face(mid, y - .2f) + .05f, back = Face(mid, y + .3f) - .1f; if (front - back < .22f) continue; int k = row * 10 + c;
            snow.Sheet(8, 5, (u, v) => { float x = float.Lerp(x0, x1, u), e = Sqrt(Max(0, 1 - Pow(2 * u - 1, 4))), z = float.Lerp(back, front + .07f, v); return new(x, L(x, 0).Y + y - .06f + (.20f + .12f * Dice(k, 55)) * e * Sqrt(Max(0, 1 - Pow(v, 5))) - .10f * Pow(v, 6), z); });
        }
        snow.Sheet(80, 56, (u, v) => { var (x, z) = (float.Lerp(-9.5f, 9.5f, u), float.Lerp(-.25f, 12.0f, v)); float rim = Smooth(0, .14f, Min(u, 1 - u)) * Smooth(0, .22f, 1 - v), trod = Trod(x, z), wet = after ? Wet(x, z) : 0, rock = .30f * Exp(-Pow((z - .2f) / .8f, 2)) * Smooth(2.4f, 4.2f, Abs(x)); return L(x, z, (.20f * (1 - .80f * trod) * (1 + .5f * Maker.Wave(x * .6f, z * .6f, 2742)) + rock + .06f * Exp(-Pow((trod - .3f) / .2f, 2))) * rim * (1 - wet) + .02f - .10f * (1 - rim)); }, (u, v) => { var (x, z) = (float.Lerp(-9.5f, 9.5f, u), float.Lerp(-.25f, 12.0f, v)); return new(after ? Wet(x, z) : 0, .8f * Trod(x, z), 0, 1); });
        return snow.Done(.5f);
    }
    private static readonly Vector2[] Track = [new(-.32f, .7f), new(-1.2f, 1.7f), new(-2.6f, 2.6f), new(-2.9f, 5.0f), new(-3.8f, 8.0f), new(-6.4f, 11.6f)];
    private static float Trod(float x, float z) { float d = 99; for (int i = 0; i + 1 < Track.Length; i++) d = Min(d, Ground.SegmentFar(new(x, 0, z), new(Track[i].X, 0, Track[i].Y), new(Track[i + 1].X, 0, Track[i + 1].Y))); d = Min(d, Max(0, new Vector2(Max(0, Abs(x + .3f) - .9f), z - .8f).Length())); return 1 - Smooth(.22f, .72f, d + .14f * Maker.Wave(x * 2.3f, z * 2.3f, 2744)); }
    public static IEnumerable<Action> Parts() { yield return () => { while (Made.Value.Fall.Ahead()) { } }; yield return () => { foreach (var h in (House[])[.. Lines, Long, Shards, Running, Stick]) while (h.Ahead()) { } _ = Water.Value; }; foreach (var part in Folk.People.Ahead(("setsu", Folk.Likeness.Kind.Out, false))) yield return part; }

    // ---------------------------------------------------------------- the picture

    private static readonly PuffField Dust = new(220, new PuffStyle { Erosion = .6f, Translucency = .6f, Billows = 1.4f, Strokes = 1 });
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!There(w) || !canvas.Sees(Middle + new Vector3(0, 3, 0), 15, 420)) return; var n = Of(w); var (fall, before, after) = Made.Value; var snow = n.Fall > .5f ? after : before; float far = Vector3.Distance(canvas.Eye, Middle), t = canvas.Time; var here = Matrix4x4.CreateTranslation(Middle); bool gone = Ended(w) == "heard" && n.Gone;
        fall.Draw(canvas, here); canvas.Scene.Batches.Add(new(snow, [new(here, Vector4.One)]) { StaticTransforms = true, Id = n.Fall > .5f ? "pass-harp-thawed" : "pass-harp-snow", Passes = RenderPass.Color, Layers = Shades.Fine }); if (far > 170) return; Dust.Clear(); float now = w.Tick + canvas.Blend;
        for (int i = 0; i < Strings; i++)
        {
            float since = (now - n.Struck[i]) / 60, hard = n.Hard[i], at = X(i), out_ = 0; if (since is >= 0 and < 3) { float swing = hard * Exp(-since * 2.4f) * (i == Hair ? .10f : .030f); at += swing * Sin(since * (i == Hair ? 7 : 46 + 6 * i)); out_ = swing * .5f * Cos(since * (i == Hair ? 5 : 39 + 5 * i)); }
            // When it is over they come down one after the other, from the middle outward.
            float drop = Math.Clamp(n.Fall * 1.8f - .08f * Abs(i - 5) - .1f, 0, 1); if (drop >= 1) continue; float down = -4.9f * drop * drop * 1.1f; var p = Matrix4x4.CreateRotationZ(drop * .5f * (Dice(i, 31) - .5f)) * Matrix4x4.CreateTranslation(at, down, Z(i) + out_ + drop * .3f) * here;
            if (i == Hair) { if (n.Fall < .5f) Long.Draw(canvas, p, RenderPass.Both, true); } else Lines[i].Draw(canvas, p, moves: since is >= 0 and < 3 || drop > 0);
            if (since is >= 0 and < 1.6f && i != Hair && far < 40) for (int k = 0; k < 9; k++) { float age = since / 1.6f, y = .9f + 3.6f * Dice(i * 9 + k, 32) - 1.1f * age * age; Dust.Add(new Puff(Point(i, y) + new Vector3((Dice(i * 9 + k, 33) - .5f) * .35f * age, 0, .06f + .25f * age * Dice(k, 34)), .03f + .11f * age, new(.80f, .85f, .92f), .30f * hard * Easing.Smooth((1 - age) * 1.5f) * Easing.Smooth(age * 8), Dice(k, 35), 0, age, since, MathF.Min(.5f, .45f + 1.65f * age))); }
        }
        if (n.Fall > 0)
        {
            float runs = Easing.Smooth(Math.Clamp(n.Fall * 2 - 1, 0, 1)); if (n.Fall > .55f) Shards.Draw(canvas, here); if (runs > 0) { canvas.Scene.Batches.Add(new(Water.Value, [new(here, Vector4.One)]) { StaticTransforms = true, Id = "pass-harp-water", Passes = RenderPass.Color, Layers = Shades.Fine }); Running.Draw(canvas, Matrix4x4.CreateScale(1, runs, 1, new Vector3(0, Top + .3f, 0)) * here, moves: runs < 1); }
            if (far < 60) for (int i = 0; i < 36; i++) { float life = 2.2f + Dice(i, 36), clock = t / life + Dice(i, 37), age = clock - Floor(clock); Dust.Add(new Puff(Middle + new Vector3(-1.5f + 3.2f * Dice(i, 38), .25f + 1.3f * age, .25f + .8f * age * Dice(i, 39)), .18f + .55f * age, new(.72f, .77f, .84f), .13f * runs * Easing.Smooth(age * 5) * Easing.Smooth((1 - age) * 1.5f), Dice(i, 40), 0, .3f + .7f * age, t - age * life, .5f)); }
        }
        if (Dust.Count > 0) Dust.Draw(canvas.Scene); if (gone) return; if (Ended(w) != "heard" || n.Fall < 1) Stick.Draw(canvas, here);
        var feet = canvas.Between(On(n.Was), On(n.At)); string? says = w.VoiceTicks > 0 && w.Voice == n.Text ? n.Text : null; float took = float.Lerp(n.TookBefore, n.Took, canvas.Blend); var ear = feet + n.Ahead * 2 + new Vector3(.5f * n.Up, 1.15f + 1.2f * n.Up, 0);
        Folk.People.Draw(canvas, new("setsu", feet, n.Ahead, ear, false, says, (w.Tick - n.Said) / 60f, .04f, Speed: n.Speed, Holds: took <= 0, Takes: took > 0 ? n.Hand : null, Took: took));
    }
}
