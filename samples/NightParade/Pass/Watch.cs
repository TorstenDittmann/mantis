using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The last watchman. Every night Yohei lights a fire on the brow of the hill for the town below, strikes his clappers twice, and listens for the watchman of the town to strike back. The town has lain
/// under the snow for twelve winters. Everybody who comes by tells him that it is well. He burns its beams, and he has set a stick with a name for everybody whom he has found.
/// Whoever goes down in the night and strikes the clappers in the tower answers him. Whoever tells him the truth lets him sleep. The fire burns on without him.
/// Points are metres east (X) and south (Z) of the road at the middle of the place.
/// Facts: watch.knows when one has seen what he burns, or where the town was. watch.end is "answered" or "told". watch.gone from the time on when he is no longer there.
/// </summary>
internal static class Watch
{
    private static readonly Vector3 Middle = Ground.On(Isle.Of("watch").At);
    public static Vector3 On(float x, float z, float up = 0) => Ground.On(Middle + new Vector3(x, 0, z), up);
    private static Vector3 On(Vector2 p, float up = 0) => On(p.X, p.Y, up);
    private static Vector3 L(float x, float z, float up = 0) => new(x, On(x, z).Y - Middle.Y + up, z); private static Vector3 L(Vector2 p, float up = 0) => L(p.X, p.Y, up);
    private static float Dice(int k, uint s = 0) => Maker.Dice(k, 3100 + s); private static float Smooth(float a, float b, float x) => Snow.Smooth(a, b, x); private static float Max(float a, float b) => MathF.Max(a, b);

    private static readonly Vector2 Fire = new(-13.0f, -.6f), Hut = new(-8.0f, 6.2f), Pile = new(-9.4f, 1.9f), Sled = new(-14.7f, 5.6f), Tower = new(-62, 5), Stands_ = new(-11.7f, .55f), Brow = new(-13.9f, 1.5f);
    private static readonly Vector2 Front = Vector2.Normalize(Fire - Hut); private static readonly float Turn = Atan2(Front.X, Front.Y);
    private static readonly Matrix4x4 House_ = Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(On(Hut));
    private static Vector3 At(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), House_);
    /// <summary>The way that he pulls the sledge, from the fire down to the tower.</summary>
    private static readonly Vector2[] Track = [new(-12.4f, 1.6f), new(-14.4f, 7), new(-15.6f, 14), new(-19, 20.5f), new(-26, 25), new(-36, 26), new(-46, 22), new(-54, 15.5f), new(-60, 8.2f)];
    /// <summary>What still looks out of the snow: ridges of roofs. Where, how it is turned, how long, how high.</summary>
    private static readonly (float X, float Z, float Turn, float Long, float High)[] Roofs = [(-60, -6, .10f, 7, 1.35f), (-61, 17, -.15f, 6, 1.00f), (-70.5f, -8, .05f, 8, 1.60f), (-71, 15.5f, .10f, 7.5f, 1.25f), (-80, -5, -.10f, 6.5f, .95f), (-80.5f, 17, .20f, 7, 1.50f), (-89, -9, .10f, 7, .85f), (-89, 12, -.05f, 8, 1.10f), (-68, -19, .30f, 6, .80f), (-50, -9, -.25f, 5, .60f)];
    private static readonly Vector2 Hole = new(-59.2f, -4.75f);
    /// <summary>One stick for each. The last one has no name.</summary>
    private const int Sticks = 24; private static Vector2 Stick(int i) => new(-66.6f - 1.25f * (i / 4) + .12f * (Dice(i, 1) - .5f), .2f + 1.35f * (i % 4) + .12f * (Dice(i, 2) - .5f));

    /// <summary>Whether something that grows there would stand on the hill, or where the snow came down.</summary>
    public static bool Stands(float x, float z, float round) { float a = x - Middle.X, b = z - Middle.Z; if (a > 0 || a < -98) return false; float half = float.Lerp(15, 25, Smooth(-14, -55, a)), mid = float.Lerp(1, 5, Smooth(-14, -50, a)); return Abs(b - mid) < half + round + 2.5f * Maker.Wave(a * .11f, b > mid ? 1 : 2, 3150) && a < -5 + round || a > -30 && b is > 0 and < 30 && a < -8; }

    // ---------------------------------------------------------------- what one game remembers

    private sealed class Now
    {
        public Vector2 At, Was; public Vector3 Ahead = new(-1, 0, 0); public float Speed, Beat, Strikes = 0; public bool Sits, Sleeps, Lamp, Busy, Asks, Knows; public string Text = "", Said = ""; public long Since; public int Rest = 240, Heard, Answers, Flare; public IEnumerator<Func<bool>>? Does; public bool Night; public readonly List<(long When, Action Do)> Soon = [];
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static readonly Vector2 Bench = new Vector2(House_.M41 - Middle.X, House_.M43 - Middle.Z) + Front * .55f;
    /// <summary>For pictures a stage at the hill can end in :strike, :ask, :told, :come or :gone.</summary>
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ =>
    {
        var n = new Now { Night = Night(w) }; (n.At, n.Was) = n.Night ? (Stands_, Stands_) : (Bench, Bench); n.Sits = !n.Night; if (n.Sits) n.Ahead = new(Front.X, 0, Front.Y); bool Is(string word) => Show.Stage?.Contains(word, StringComparison.Ordinal) == true; if (Show.Stage?.Contains("at:-1", StringComparison.Ordinal) != true) return n;
        if (Is(":strike")) n.Rest = 20; if (Is(":ask")) { n.Asks = true; n.Knows = true; n.Rest = 100000; Says(w, n, "“Do you hear them?” asks the watchman.", 100000); } if (Is(":told")) { w.Facts["watch.end"] = "told"; } if (Is(":come")) n.Does = Hears(w, n).GetEnumerator(); if (Is(":gone")) { w.Facts["watch.end"] = "answered"; w.Facts["watch.gone"] = "1"; } return n;
    });
    private static bool There(ProjectGame w) => w.Chapter == Chapter.Free; private static bool Night(ProjectGame w) => w.Hour is > 17.3f or < 6.2f; private static string Ended(ProjectGame w) => w.Fact("watch.end"); private static bool Gone(ProjectGame w) => w.Fact("watch.gone") != "";
    private static void Says(ProjectGame w, Now n, string text, int ticks = 0) { (n.Text, n.Since) = (text, w.Tick); w.Speak(text, ticks > 0 ? ticks : 110 + text.Length * 4); }
    public static Vector3? Mouth(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n.Text == text && w.VoiceTicks > 0 ? On(n.At, n.Sits ? 1.1f : 1.45f) : null;
    private static string Next(ProjectGame w, string id, params string[] lines) { int i = int.TryParse(w.Fact("said." + id), out int k) ? k : 0; w.Facts["said." + id] = $"{i + 1}"; return lines[Math.Min(i, lines.Length - 1)]; }
    public static string Thought(ProjectGame w) => Ended(w) switch { "answered" when Gone(w) => "The fire burns. Below somebody answers.", "told" when Gone(w) => "The fire burns on without him.", "answered" => "They have answered.", "told" => "He has known it for twelve winters.", _ => w.Fact("watch.sticks") != "" ? "Twenty-three names, and one stick without." : w.Fact("watch.knows") != "" ? "He burns the town." : w.Fact("watch.met") != "" ? "A fire for a town. Which town?" : "" };
    /// <summary>Where the fire is, while it burns.</summary>
    internal static Vector3? Blaze(ProjectGame w) => Night(w) ? On(Fire, .9f) : null;
    public static bool Warm(ProjectGame w, Vector3 at) => Night(w) && Vector3.Distance(at, On(Fire)) < 3.4f;

    public static void Tick(ProjectGame w)
    {
        if (!There(w)) return; var h = w.Hunter; float far = Exact.Far(h.Feet, Middle); if (Ended(w) != "" && !Gone(w) && w.Hour is > 11 and < 12) { w.Facts["watch.gone"] = "1"; Games.Remove(w); }
        if (far > 190) return; var n = Of(w); (n.Was, n.Speed) = (n.At, 0); if (n.Flare > 0) n.Flare--; for (int i = 0; i < n.Soon.Count; i++) if (w.Tick >= n.Soon[i].When) { var next = n.Soon[i].Do; n.Soon.RemoveAt(i--); next(); } if (n.Asks) n.Heard++; if (w.Fact("watch.knows") == "" && Exact.Far(h.Feet, On(Tower)) < 14) { w.Facts["watch.knows"] = "1"; w.Tell("Ridges of roofs, in two rows. Between them there was a street.", 280); }
        if (Gone(w)) return; if (n.Does != null) { if (n.Does.Current is { } wait && !wait()) return; if (n.Does.MoveNext()) return; (n.Does, n.Busy, n.Asks) = (null, false, false); n.Rest = 1500; }
        bool night = Night(w); if (Ended(w) != "") { if (Ended(w) == "told" && !n.Sleeps) { (n.At, n.Was) = (Bench, Bench); n.Sits = n.Sleeps = true; n.Ahead = new(Front.X, 0, Front.Y); } return; }
        if (night != n.Night) { n.Night = night; n.Does = (night ? Lights(w, n) : Rests(w, n)).GetEnumerator(); return; } if (night && !n.Asks && w.Rival == null && --n.Rest < 0) n.Does = Calls(w, n).GetEnumerator();
    }

    // ---------------------------------------------------------------- what he does

    private static Func<bool> Waits(int ticks, Action<int>? each = null) { int t = 0; return () => { each?.Invoke(t); return ++t > ticks; }; }
    private static Vector3 Way(Vector2 v) => Vector3.Normalize(new(v.X, 0, v.Y));
    private static Func<bool> Goes(Now n, float pace, Vector2 to, Vector3 then)
    {
        then = Vector3.Normalize(then); return () =>
        {
            var way = to - n.At; float left = way.Length(); if (left < .05f) { n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, then, .10f)); return Vector3.Dot(n.Ahead, then) > .97f; }
            float step = Min(left, pace / 60); way /= left; n.At += way * step; n.Speed = pace; n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, Exact.Unit(new Vector3(way.X, 0, way.Y) + then * (left < 1 ? .5f : 0)), .08f)); return false;
        };
    }
    private static readonly Vector3 Down = Way(new(-1, .10f)), ToFire = Way(Fire - Stands_);
    /// <summary>He strikes the two pieces of wood against each other, twice.</summary>
    private static Func<bool> Claps(ProjectGame w, Now n, int beat = 46) { n.Beat = 1; n.Strikes = 1; return Waits(beat * 2 + 26, t => { n.Beat = Min(2, t / (float)beat); if (t == beat || t == beat * 2) w.Cue("watch-clap", On(n.At, 1.2f), 1); if (t > beat * 2) n.Beat = 2; if (t == beat * 2 + 26) n.Strikes = 0; }); }

    private static IEnumerable<Func<bool>> Lights(ProjectGame w, Now n) { n.Sits = false; yield return Waits(60); yield return Goes(n, .7f, Pile + new Vector2(-1.1f, -.3f), Way(new(1, .2f))); w.Cue("wood", On(Pile, .5f), .8f); yield return Waits(70); yield return Goes(n, .7f, Stands_, ToFire); w.Cue("wood", On(Fire, 1.4f), .8f); w.Cue("kindle", On(Fire, 1.4f), 1); yield return Waits(200); }
    private static IEnumerable<Func<bool>> Rests(ProjectGame w, Now n) { yield return Goes(n, .6f, Bench, Way(Front)); n.Sits = true; yield return Waits(60); }

    /// <summary>What he does all night: two strokes down into the dark, and then he listens.</summary>
    private static IEnumerable<Func<bool>> Calls(ProjectGame w, Now n)
    {
        n.Said = ""; yield return Goes(n, .6f, Brow, Down); yield return Claps(w, n); yield return Waits(50); bool near = Exact.Far(w.Hunter.Feet, On(n.At)) < 9; if (near && w.VoiceTicks <= 0) Says(w, n, Next(w, "watch.call", "“Mind the fire!” calls the watchman into the dark.", "“The gates are shut, all is well!” he calls.", "“Mind the fire!” he calls."));
        // He hears what comes back.
        int t = 0; yield return () => ++t > 420; near = Exact.Far(w.Hunter.Feet, On(n.At)) < 7.5f;
        if (near && w.VoiceTicks <= 0 && int.TryParse(w.Fact("said.watch.ask"), out int often) is var known && (!known || often < 4))
        {
            w.Facts["said.watch.ask"] = $"{(known ? often : 0) + 1}"; w.Facts["watch.met"] = "1"; n.Knows = w.Fact("watch.knows") != ""; Says(w, n, "“Do you hear them?” asks the watchman.", 100000); n.Heard = 0; n.Said = ""; n.Asks = true; t = 0;
            yield return () => { n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, Exact.Unit((w.Hunter.Feet - On(n.At)) with { Y = 0 }), .05f)); return n.Said != "" || ++t > 1100 || Exact.Far(w.Hunter.Feet, On(n.At)) > 11; }; n.Asks = false; w.Speak("", 0); string said = n.Said;
            if (said == "truth") { foreach (var part in Told(w, n)) yield return part; yield break; }
            if (said == "yes") { w.Speak("“Yes,” you say.", 80); w.Facts["watch.lied"] = "1"; yield return Waits(150); Says(w, n, Next(w, "watch.yes", "“Good,” says the watchman. “Everybody hears them. Only I do not.”", "“Good,” he says, and does not look at you.")); }
            else if (said == "no") { w.Speak("“No,” you say.", 80); yield return Waits(150); Says(w, n, "“The wind,” says the watchman. “They will strike again.”"); }
            else Says(w, n, "“The wind,” says the watchman."); yield return Waits(360);
        }
        yield return Goes(n, .6f, Stands_, ToFire);
    }

    /// <summary>One has said it. He has waited for that longer than for the town.</summary>
    private static IEnumerable<Func<bool>> Told(ProjectGame w, Now n)
    {
        n.Busy = true; w.Speak("“There is no town,” you say.", 120); yield return Waits(330); Says(w, n, "“No,” says the watchman."); yield return Waits(300); w.Facts["watch.end"] = "told"; Says(w, n, "“Twelve winters. It came down in the night, and I had the watch.”"); yield return Waits(470);
        yield return Goes(n, .5f, Stands_, ToFire); Says(w, n, "“What do you think I am burning?”"); yield return Waits(360); Says(w, n, "“Everybody brings me greetings from them,” he says. “You are the first who has not.”"); yield return Waits(520); Says(w, n, "“Then I can sleep.”"); yield return Waits(260);
        yield return Goes(n, .5f, Bench, Way(Front)); n.Sits = true; yield return Waits(200); n.Sleeps = true;
    }

    /// <summary>Somebody has struck in the tower. He strikes once more, to be sure.</summary>
    private static IEnumerable<Func<bool>> Hears(ProjectGame w, Now n)
    {
        n.Busy = true; n.Sits = n.Sleeps = false; int had = n.Answers; w.Speak("", 0); yield return Goes(n, 1.4f, Brow, Down); yield return Waits(60); yield return Claps(w, n, 30); if (Exact.Far(w.Hunter.Feet, On(Tower)) < 25) w.Tell("Far above somebody strikes twice, quickly.", 220);
        for (int k = 0; k < 4 && n.Answers == had && had < 2; k++) { int t = 0; yield return () => n.Answers > had || ++t > 1500; if (n.Answers == had) { yield return Claps(w, n, 40); } } if (n.Answers == had && had < 2 && Show.Stage?.Contains(":come", StringComparison.Ordinal) != true) { n.Busy = false; yield break; }
        w.Facts["watch.end"] = "answered"; yield return Waits(200); w.Cue("watch-clap", On(n.At, 1.2f), .7f); n.Beat = 2; yield return Waits(60);
        // He waits for whoever comes up, or for as long as one needs for the way.
        int s = 0; yield return () => Exact.Far(w.Hunter.Feet, On(n.At)) < 6 || ++s > 9000; bool here = Exact.Far(w.Hunter.Feet, On(n.At)) < 8; if (here)
        {
            yield return Waits(40, _ => n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, Exact.Unit((w.Hunter.Feet - On(n.At)) with { Y = 0 }), .07f))); Says(w, n, "“They have answered,” says the watchman."); yield return Waits(330); w.Tell("He looks at the snow on your knees, up to where it reaches.", 240); yield return Waits(300); Says(w, n, "“Good,” he says. “Good.”"); yield return Waits(300); Says(w, n, "“Then I am relieved.”"); yield return Waits(260);
        }
        n.Lamp = true; foreach (var p in Track.Skip(1)) { var next = p; yield return () => { var to = next - n.At; float left = to.Length(); to /= Max(left, .01f); n.At += to * .85f / 60; n.Speed = .85f; n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, new(to.X, 0, to.Y), .06f)); return left < .4f; }; }
        yield return Goes(n, .6f, Stick(Sticks - 1) + new Vector2(.75f, .1f), Way(new(-1, 0))); yield return Waits(420); w.Facts["watch.gone"] = "1"; w.Cue("lamp-out", On(n.At, .8f), .5f);
    }

    /// <summary>One strikes the clappers in the tower, or those on the hut once he is gone.</summary>
    private static void Strikes(ProjectGame w, bool below)
    {
        var n = Of(w); var at = below ? On(Tower, 1.3f) : At(1.36f, 1.35f, 1.30f); w.Cue("watch-clap", at, 1); n.Soon.Add((w.Tick + 46, () => w.Cue("watch-clap", at, 1)));
        if (below) { if (Ended(w) != "" || Gone(w)) { w.Tell(Night(w) ? "Above, the fire rises for a moment." : "Nobody answers.", 220); n.Flare = 200; return; } if (!Night(w)) { w.Tell("Nobody answers. By day he sleeps.", 220); return; } if (n.Asks || n.Busy && n.Answers == 0) return; n.Answers++; if (!n.Busy) n.Does = Hears(w, n).GetEnumerator(); return; }
        n.Flare = 260; bool answers = Ended(w) == "answered" && Night(w); if (answers) { n.Soon.Add((w.Tick + 230, () => w.Cue("watch-clap", On(Tower, 1.3f), 1))); n.Soon.Add((w.Tick + 276, () => w.Cue("watch-clap", On(Tower, 1.3f), 1))); n.Soon.Add((w.Tick + 330, () => w.Tell("Below somebody has struck back, twice.", 240))); } else w.Tell(Night(w) ? "The fire rises for a moment. Nobody answers." : "Nobody answers.", 220);
    }

    // ---------------------------------------------------------------- what one can say and do

    private static readonly (Mantis.Game.PlayerButtons Press, string Does)[] Sayings = [(Interact, "yes"), (Reload | Inventory, "no")];
    public static bool Asks(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Asks;
    public static (string Do, string Then)[]? Choices(ProjectGame w) => Asks(w) ? [("“Yes.”", ""), (Of(w).Knows ? "“There is no town.”" : "“No.”", "")] : null;
    public static bool Hands(ProjectGame w, Mantis.Game.PlayerCommand input)
    {
        if (!Asks(w)) return false; var n = Of(w); if (n.Heard < 30) return false; foreach (var (press, does) in Sayings) if ((input.Pressed & press) != 0) { n.Said = does == "no" && n.Knows ? "truth" : does; return true; } return false;
    }

    private static string Line(ProjectGame w, Now n)
    {
        if (Ended(w) != "") return n.Sleeps ? "" : "“I am relieved,” he says."; bool lied = w.Fact("watch.lied") != "", night = Night(w);
        if (night) return Next(w, "watch.night", "“So that they find home,” says the watchman, and lays on another piece.", "“They used to strike back,” he says. “Two strokes, always a little late.”", "“There are clappers in the tower as well,” he says. “Somebody only has to be awake.”");
        return Next(w, "watch.day", "“You come over the pass,” says the watchman. “Then you have not seen them yet. A good town. Loud.”", "“By day I fetch wood,” he says. “There is always some down there.”", lied ? "“You heard them,” he says. “So.”" : "“Come at night,” he says. “You hear further at night.”");
    }

    /// <summary>What to do here now, in one plain line, and where. Tale puts it on the screen. Null when there is nothing to do here at the moment.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (!There(w) || Gone(w)) return null; bool met = w.Fact("watch.met") != ""; var him = Games.TryGetValue(w, out var n) ? On(n.At, 1.4f) : On(Fire, 1.4f);
        if (Ended(w) == "told") return null; if (Ended(w) != "") return n is { Lamp: true } ? ("Go with the watchman", him) : ("Go back to the watchman", him);
        if (!Night(w)) return ("[look] Sit down at the watchman's fire until dark", On(Fire, .6f));
        if (!met) return ("[look] Talk to the watchman", him); if (w.Fact("watch.knows") == "") return ("[look] Look at his firewood", On(Pile, .85f));
        return ("[look] Strike the clappers in the tower in the snow", On(Tower, 1.35f));
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!There(w) || !Games.TryGetValue(w, out var n) || n.Asks) yield break; var feet = w.Hunter.Feet; float up = Exact.Far(feet, On(Hut)), down = Exact.Far(feet, On(Tower)); bool gone = Gone(w);
        if (up < 16)
        {
            if (!gone && !n.Busy && !n.Sleeps) yield return new("talk.watch", On(n.At, n.Sits ? 1.05f : 1.4f), "Talk to the watchman", x => { x.Facts["watch.met"] = "1"; var now = Of(x); Says(x, now, Line(x, now)); }) { Reach = 2.7f };
            if (n.Sleeps && !gone) yield return new("watch.sleeps", On(n.At, 1.0f), "Look at the watchman", x => x.Tell("He sleeps. His hands still hold something that they no longer have.", 260)) { Reach = 2.4f };
            if (!Night(w) && Ended(w) == "") yield return new("watch.wait", On(Fire, .6f), "Sit down until dark", x => { x.Hour = 17.8f; x.Cue("cloth", x.Hunter.Feet, .5f); x.Tell("It gets dark early up here. The watchman takes up his clappers.", 260); }) { Reach = 2.6f };
            yield return new("watch.wood", On(Pile, .85f), "Look at the firewood", x => { x.Facts["watch.knows"] = "1"; x.Tell(Gone(x) ? "The pile has not grown smaller." : "Beams with holes for other beams. Half a sign: sake. A post with the marks of a child that grew.", 380); }) { Reach = 2.6f };
            if (Ended(w) != "" && (gone || n.Sleeps || n.Lamp)) yield return new("watch.clap", At(1.36f, 1.35f, 1.30f), "Strike the clappers", x => Strikes(x, false)) { Reach = 2.4f };
            if (gone) yield return new("watch.bed", At(-.3f, .75f, -.3f), "Look at the bed", x => x.Tell(Ended(x) == "answered" ? "The blanket is folded. Nobody will need it tonight." : "The straw is still pressed down where he lay. It is cold.", 260)) { Reach = 2.4f };
        }
        if (down < 30)
        {
            yield return new("watch.tower", On(Tower, 1.35f), "Strike the clappers", x => Strikes(x, true)) { Reach = 2.5f };
            var s = Stick(Sticks - 1); yield return new("watch.last", On(s, .55f), "Look at the last stick", x => { x.Facts["watch.sticks"] = x.Facts["watch.knows"] = "1"; x.Tell(Gone(x) && Ended(x) == "answered" ? "Now it has a name: Yohei, watchman." : "This one is new. No name stands on it yet.", 260); }) { Reach = 2.0f };
            var m = Stick(9); yield return new("watch.sticks", On(m + new Vector2(.6f, 0), .5f), "Read the sticks", x => { x.Facts["watch.sticks"] = x.Facts["watch.knows"] = "1"; x.Tell("Twenty-three names, all in the same hand. The snow has been swept from every one of them, this morning.", 340); }) { Reach = 2.4f };
            yield return new("watch.hole", On(Hole, .8f), "Look into the roof", x => { x.Facts["watch.knows"] = "1"; x.Tell("A ladder goes down into a room. The floor has been swept. On the table stand four bowls, and only one of them has been used.", 340); }) { Reach = 2.6f };
        }
    }

    // ---------------------------------------------------------------- what cannot be walked through

    public static void Solids(Plan plan)
    {
        Vector4 none = new(1, 1, 1, 0); plan.Post(On(Fire), .62f, 1.9f); void Wall(float x, float z, float wide, float deep, float high) => plan.Box(At(x, -.4f, z), new(wide, high + .4f, deep), Turn, none);
        Wall(0, -1.18f, 3.3f, .16f, 2.4f); Wall(-1.6f, 0, .16f, 2.4f, 2.4f); Wall(1.6f, -.1f, .16f, 2.2f, 2.4f); plan.Box(On(Pile, -.3f), new(2.3f, 1.35f, 1.0f), .25f, none); plan.Box(On(Sled, -.3f), new(.75f, .7f, 1.6f), .5f, none);
        foreach (var r in Roofs) plan.Box(On(r.X, r.Z, -1), new(r.Long, 1 + r.High, 1.1f), r.Turn, none); foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) plan.Post(On(Tower + new Vector2(a, b) * .78f), .11f, 3.6f);
    }

    // ---------------------------------------------------------------- how it is made

    private static readonly Look Grey = new("cedar", new Wear(.62f, .62f, .10f) { Uneven = 1, Tint = new(.60f, .55f, .50f, .85f) }), Plank = new("cedar", new Wear(.55f, .7f, .06f) { Uneven = 1, Tint = new(.70f, .60f, .50f, .85f) }), Smoked_ = new("cedar", new Wear(.5f, .8f, .12f) { Uneven = 1, Tint = new(.34f, .28f, .24f, .85f) }), Rust = new("castiron", new Wear(.65f, .5f) { Tint = new(.55f, .36f, .25f, .55f) }), Cut = new("ash", default) { Plain = new(new(.020f, .013f, .010f, 1), 0, .9f) }, Hollow = new("ash", default) { Plain = new(new(.004f, .005f, .007f, 1), 0, 1) }, Old = new("thatch", new Wear(.5f, .3f, .4f) { Uneven = 1, Relief = 1.2f, Tint = new(.60f, .52f, .44f, 1) });

    private static readonly Vector3 Hill = L(-11.2f, .6f);
    /// <summary>A basket of iron on three trunks, so high that one sees the fire from below.</summary>
    private static void Beacon(Maker m, Maker fine)
    {
        var f = L(Fire); float up = f.Y + 1.18f; for (int i = 0; i < 3; i++) { float a = i * Tau / 3 + .5f; var foot = new Vector3(Fire.X + Cos(a) * .78f, 0, Fire.Y + Sin(a) * .78f); foot = L(foot.X, foot.Z, -.15f); m.Log(Smoked_, foot, new(Fire.X - Cos(a) * .10f, up + .20f, Fire.Y - Sin(a) * .10f), .072f, .056f, default, null, .06f, 11); }
        m.Lash(Looks.Rope, new(Fire.X, up + .02f, Fire.Y), Vector3.UnitY, .135f, .014f, 6);
        foreach (var (r, y) in ((float, float)[])[(.24f, .10f), (.38f, .34f), (.47f, .62f)]) m.Tube(Rust, [.. Enumerable.Range(0, 37).Select(i => new Vector3(Fire.X + Cos(i * Tau / 36) * r, up + y, Fire.Y + Sin(i * Tau / 36) * r))], _ => .016f, null, 7);
        for (int i = 0; i < 16; i++) { float a = i * Tau / 16; Vector3 P(float r, float y) => new(Fire.X + Cos(a) * r, up + y, Fire.Y + Sin(a) * r); m.Tube(Rust, [P(.04f, .06f), P(.24f, .10f), P(.38f, .34f), P(.47f, .62f), P(.52f, .80f)], t => .013f * (1 - .4f * Smooth(.8f, 1, t)), null, 6); }
        for (int i = 0; i < 13; i++) { float a = i * 2.1f, r = .20f; m.Timber(Looks.Dark, new(Fire.X + Cos(a) * r, up + .16f + .035f * i, Fire.Y + Sin(a) * r), new(Fire.X - Cos(a + .5f) * r * 1.5f, up + .24f + .045f * i, Fire.Y - Sin(a + .5f) * r * 1.5f), .085f, .07f, null, new Vector3(1), .006f); }
        for (int i = 0; i < 19; i++) { float a = i * Tau / 19 + .3f * Dice(i, 10), r = 1.05f + .20f * Dice(i, 11), size = .17f + .20f * Dice(i, 12); m.Stone(Looks.Field, L(Fire.X + Cos(a) * r, Fire.Y + Sin(a) * r, size * .10f), new(size * 1.3f, size * .8f, size), Dice(i, 13) * Tau, .8f, new(.62f), 11); }
        // Coal and ash of twelve winters.
        m.Sheet(Looks.Ash, (u, v) => { float a = u * Tau, r = v * 1.05f; return L(Fire.X + Cos(a) * r, Fire.Y + Sin(a) * r, .10f * (1 - v * v) + .02f * Maker.Wave(Cos(a) * r * 4, Sin(a) * r * 4, 3101)); }, 30, 10, Vector3.UnitY, (u, v) => new(u * 3, v), (u, v) => new(new Vector3(.45f + .3f * Maker.Wave(u * 9, v * 5, 3102)), 1));
        for (int i = 0; i < 34; i++) { float a = Dice(i, 14) * Tau, r = .95f * Sqrt(Dice(i, 15)); fine.Stone(Looks.Coal, L(Fire.X + Cos(a) * r, Fire.Y + Sin(a) * r, .10f * (1 - r * r)), new(.05f + .07f * Dice(i, 16), .035f, .05f), a * 3, .8f, null, 8); }
    }

    /// <summary>What he burns. It has all been something.</summary>
    private static void Wood(Maker m, Maker fine)
    {
        const float turn = .25f; var o = L(Pile); Vector3 P(float x, float y, float z) => o + new Vector3(x * Cos(turn) + z * Sin(turn), y, -x * Sin(turn) + z * Cos(turn)); var side = P(0, 0, 1) - o; int k = 0;
        for (int row = 0; row < 6; row++) for (int i = 0; i < 6 - (row > 4 ? 3 : 0); i++)
        {
            k++; float z = -.40f + .155f * i + .02f * Dice(k, 20), y = .02f + .145f * row, l = 1.02f + .16f * Dice(k, 21), a = -l + .10f * (Dice(k, 22) - .5f), w = .105f + .035f * Dice(k, 23), shade = .62f + .5f * Dice(k, 24); var look = k % 4 == 0 ? Smoked_ : k % 4 == 2 ? Plank : Grey; var tilt = new Vector3(0, .02f * (Dice(k, 25) - .5f), 0);
            m.Timber(look, P(a, y, z) - tilt, P(a + 2 * l, y, z) + tilt, w, w, side, new(shade), .005f); if (k % 3 != 1) continue;
            // Holes for the beams that went through it, and sawn ends that are still light.
            float at = a + .3f + 1.2f * Dice(k, 26); if (i == 5 - (row > 4 ? 3 : 0)) m.Box(Cut, new(.13f, w * .52f, .012f), Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(P(at, y, z + w / 2)), null, .001f); if (row >= 4) m.Box(Cut, new(.13f, .012f, w * .5f), Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(P(at, y + w / 2, z)), null, .001f);
        }
        // Half a sign from over a door: sake.
        m.Timber(Plank, P(-.55f, .02f, .70f), P(-.63f, 1.02f, .47f), .46f, .045f, P(1, 0, 0) - o, new(.95f, .85f, .72f), .003f, default, .006f); { var a = P(-.78f, .93f, .52f); Brushed.Write(m, "酒", a, (P(1, 0, 0) - o) * .37f, (P(-.55f, .02f, .70f) - P(-.63f, 1.02f, .47f)) * .40f, .13f, Cut); }
        // The post with the marks: twelve years, each with its line, and the last one is no higher than a shoulder.
        var foot = P(.62f, -.02f, .86f); var top = P(.44f, 1.78f, .40f); var along = Vector3.Normalize(top - foot); var face = Vector3.Normalize(Vector3.Cross(P(1, 0, 0) - o, along)); m.Timber(Smoked_, foot, top, .125f, .125f, P(1, 0, 0) - o, new(1.35f, 1.15f, .95f), .003f, default, .008f); if (Vector3.Dot(face, side) < 0) face = -face; var across = P(1, 0, 0) - o;
        for (int i = 0; i < 12; i++) { float y = .62f + .078f * i - .0022f * i * i; var c = foot + along * y + face * .0645f; fine.Timber(Looks.Clean, c - across * .055f, c + across * (.015f + .02f * Dice(i, 27)), .007f, .003f, along, new(1.3f, 1.1f, .85f), 0); for (int j = 0; j < 3; j++) fine.Timber(Cut, c + across * (.030f + .009f * j) + along * (.004f + .012f * Dice(i * 3 + j, 28)), c + across * (.034f + .009f * j) - along * (.006f + .010f * Dice(i * 3 + j, 29)), .0035f, .002f, across, null, 0); }
        // A door of lattice, broken over a knee.
        for (int i = 0; i < 7; i++) m.Timber(Smoked_, P(-1.05f + .03f * i, .02f, -.62f - .02f * i) + side * (-.06f * i), P(-1.0f + .10f * i, 1.0f, -.52f) + side * (-.04f * i), .025f, .02f, side, new(.9f), .002f);
    }

    /// <summary>His hut: three walls, a roof and a place to sit from which one sees the fire.</summary>
    private static readonly House Lodge = new("pass-watch-hut", (m, fine, _) =>
    {
        const float x1 = 1.55f, z0 = -1.12f, z1 = 1.12f, F = .46f; float Top(float z) => 2.32f + .22f * z; float Land(float x, float z) => Ground.Height(At(x, 0, z).X, At(x, 0, z).Z) - House_.M42;
        foreach (float x in (float[])[-x1, x1]) foreach (float z in (float[])[z0, z1]) { m.Slab(Looks.Field, new(x, Land(x, z) + .04f, z), new(.38f, .22f, .36f), x + z, new(.75f), 5, null, 18); m.Log(Grey, new(x, Land(x, z) - .05f, z), new(x, Top(z) - .04f, z), .068f, .058f, new(.015f * x, 0, 0), null, .05f, 11); }
        foreach (float z in (float[])[z0, z1]) m.Log(Grey, new(-x1 - .32f, Top(z), z), new(x1 + .32f, Top(z), z), .060f, .055f, default, null, .05f, 10); foreach (float x in (float[])[-x1, x1]) { m.Log(Grey, new(x, F - .09f, z0 - .1f), new(x, F - .09f, z1 + .12f), .055f, .05f, default, null, .04f, 9); m.Log(Grey, new(x, Top(z0) - .02f, z0 - .3f), new(x, Top(z1) + .07f, z1 + .42f), .048f, .045f, default, null, .05f, 9); }
        for (int i = 0; i < 9; i++) { float z = z0 + .14f + i * (z1 - z0 - .06f) / 8.4f; m.Timber(Plank, new(-x1, F - .02f, z), new(x1, F - .02f, z), (z1 - z0) / 8.7f, .032f, Vector3.UnitZ, new Vector3(.7f + .3f * Dice(i, 30)), .002f); }
        // The walls are planks from other houses, each with its own colour.
        for (int i = 0; i < 13; i++) { float x = -x1 + .06f + i * (2 * x1 - .12f) / 12; var l = Dice(i, 31) > .66f ? Smoked_ : Dice(i, 31) > .3f ? Grey : Plank; m.Timber(l, new(x, .16f, z0 - .07f), new(x, Top(z0) + .02f - .08f * Dice(i, 32), z0 - .07f), .245f, .026f, Vector3.UnitX, new Vector3(.7f + .5f * Dice(i, 33)), .003f); }
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 8; i++) { float z = z0 + .08f + i * .262f; var l = Dice(i + 20 * s + 40, 34) > .5f ? Grey : Smoked_; m.Timber(l, new(s * (x1 + .065f), .14f, z), new(s * (x1 + .065f), Top(z) + .01f - .06f * Dice(i + 9 * s + 10, 35), z), .25f, .026f, Vector3.UnitZ, new Vector3(.7f + .5f * Dice(i + 30 * s + 60, 36)), .003f); }
        for (int row = 0; row < 5; row++) for (int i = 0; i < 13; i++) { float x = -x1 - .36f + (i + .5f) * (2 * x1 + .72f) / 13, a = z1 + .50f - row * .56f, b = Max(z0 - .40f, a - .68f); m.Timber(Looks.Shingle, new(x, Top(a) + .070f + .018f * row % .04f, a), new(x, Top(b) + .085f, b), .288f, .024f, Vector3.UnitX, new Vector3(.6f + .4f * Dice(row * 20 + i, 37)), .002f); }
        foreach (float z in (float[])[-.7f, .15f, .95f]) m.Log(Grey, new(-x1 - .38f, Top(z) + .135f, z), new(x1 + .38f, Top(z) + .125f, z), .035f, .030f, default, null, .06f, 8); for (int i = 0; i < 9; i++) m.Stone(Looks.Field, new(-x1 + .1f + i % 3 * 1.4f + .3f * Dice(i, 38), Top(-.7f + i / 3 * .82f) + .19f, -.62f + i / 3 * .82f), new(.24f, .15f, .20f), i, .6f, new(.8f), 11);
        // Inside: straw, a blanket, a shelf with one bowl, and a hook.
        m.Sheet(Looks.Straw, (u, v) => { float x = -1.40f + 2.2f * u, z = -.98f + .85f * v; return new(x, F + .02f + .12f * Pow(Sin(PI * Math.Clamp(u * .98f + .01f, 0, 1)) * Sin(PI * Math.Clamp(v * .98f + .01f, 0, 1)), .35f) + .02f * Maker.Wave(u * 9, v * 5, 3103), z); }, 40, 18, Vector3.UnitY, (u, v) => new(u * 2.2f, v * .9f), (u, v) => new(new Vector3(.75f, .66f, .48f) * (.8f + .3f * Maker.Wave(u * 20, v * 9, 3104)), 1));
        m.Sheet(Looks.Quilt, (u, v) => { float x = -1.30f + .62f * u, z = -.92f + .66f * v, q = Pow(Sin(PI * u) * Sin(PI * v) + .001f, .28f); return new(x, F + .10f + .20f * q + .012f * Sin(u * 21) * q, z); }, 26, 22, Vector3.UnitY, (u, v) => new(u * .8f, v * .7f), (u, v) => new(new Vector3(.8f) * (.85f + .2f * Sin(v * 26)), 1));
        m.Timber(Plank, new(.45f, 1.42f, z0 + .10f), new(1.45f, 1.42f, z0 + .10f), .20f, .024f, Vector3.UnitZ, null, .002f); m.Turned(Looks.Jar, new(.70f, 1.433f, z0 + .11f), [new(0, .012f), new(.03f, 0), new(.034f, .012f), new(.062f, .045f), new(.068f, .07f), new(.063f, .07f), new(.054f, .042f), new(0, .022f)], null, 22); m.Turned(Looks.Jar, new(1.12f, 1.433f, z0 + .11f), [new(0, 0), new(.055f, 0), new(.082f, .07f), new(.075f, .15f), new(.034f, .19f), new(.036f, .215f), new(.028f, .215f), new(.02f, .18f)], new(.6f, .5f, .42f), 24);
        m.Log(Looks.Iron, new(x1 - .07f, 1.62f, z1 + .05f), new(x1 - .19f, 1.64f, z1 + .17f), .007f, .005f, default, null, 0, 6); Snow.Icicles(fine, new(-x1 - .3f, Top(z1 + .5f) + .04f, z1 + .5f), new(x1 + .3f, Top(z1 + .5f) + .04f, z1 + .5f), .42f, 91); m.Slab(Looks.Field, new(-.1f, Land(-.1f, z1 + .48f) + .08f, z1 + .46f), new(.95f, .24f, .42f), .08f, new(.8f), 5, null, 24);
    }, 3.2f);

    /// <summary>Two pieces of hard wood on one cord.</summary>
    private static readonly House Blocks = new("pass-watch-clappers", (m, _, _) => { foreach (int s in (int[])[-1, 1]) { m.Box(Looks.Rubbed, new(.036f, .21f, .036f), Matrix4x4.CreateRotationZ(s * .10f) * Matrix4x4.CreateTranslation(s * .030f, -.33f, 0), new(.9f, .62f, .42f), .005f); m.Cord(Looks.Red, .0042f, new(0, 0, 0), new(s * .012f, -.10f, .004f), new(s * .022f, -.23f, 0)); } }, .5f);

    private static readonly Vector3 Heart = L(-70, 2);
    private static void Town(Maker m, Maker fine)
    {
        for (int k = 0; k < Roofs.Length; k++)
        {
            var r = Roofs[k]; float c = Cos(r.Turn), s = Sin(r.Turn); Vector3 P(float x, float y, float z) { float a = r.X + x * c + z * s, b = r.Z - x * s + z * c; return new(a, L(r.X, r.Z).Y + (L(a, b).Y - L(r.X, r.Z).Y) * .6f + y, b); } float half = r.Long / 2, high = r.High; var up = Vector3.UnitY;
            // The ridge with its crossed boards. The straw below it is black with age, and one side of it the wind keeps free.
            m.Log(Smoked_, P(-half, high + .07f, 0), P(half, high + .03f, 0), .105f, .095f, new(0, .05f * (Dice(k, 40) - .5f), 0), null, .05f, 11); m.Tube(Old, [.. Enumerable.Range(0, 21).Select(i => { float t = i / 20f; return P(-half + .15f + (r.Long - .3f) * t, high - .10f + .03f * Maker.Wave(t * 6, k, 3105), 0); })], t => .23f + .03f * Maker.Wave(t * 9, k, 3106), new(.8f), 14, null, k, true);
            int pairs = (int)(r.Long / 1.1f); for (int i = 0; i < pairs; i++) { if (Dice(k * 9 + i, 41) < .22f) continue; float x = -half + .5f + i * (r.Long - 1) / Math.Max(1, pairs - 1); foreach (int w in (int[])[-1, 1]) m.Timber(Smoked_, P(x + .04f * w, high - .55f, w * .62f), P(x + .04f * w, high + .42f - .18f * Dice(k * 9 + i + 5 * w, 42), -w * .27f), .115f, .06f, P(1, 0, 0) - P(0, 0, 0), new(.9f + .3f * Dice(k * 9 + i, 43)), .004f); }
            m.Sheet(Old, (u, v) => P(-half * .92f + r.Long * .92f * u, high + .02f - 1.75f * v - .05f * Maker.Wave(u * 8, v * 3, 3107 + (uint)k), .12f + 1.10f * v), 30, 12, Vector3.Normalize(new(0, 1, .8f)), (u, v) => new(u * r.Long, v * 2.0f), (u, v) => new(new Vector3(.62f, .55f, .48f) * (.75f + .5f * Dice((int)(u * 70), 44)), 1));
        }
        // The hole that he has cut into the first roof, with a frame of its own rafters and a ladder.
        { var h = L(Hole, .62f); var out_ = Vector3.Normalize(new Vector3(-.05f, .82f, .57f)); var x = Vector3.UnitX; var y = Vector3.Normalize(Vector3.Cross(out_, x)); m.Quad(Hollow, h - x * .55f - y * .48f + out_ * .10f, h + x * .55f - y * .48f + out_ * .10f, h + x * .55f + y * .48f + out_ * .10f, h - x * .55f + y * .48f + out_ * .10f, out_, Vector4.One, default, Vector2.UnitX, Vector2.One, Vector2.UnitY); foreach (int s in (int[])[-1, 1]) { m.Timber(Grey, h + x * s * .58f - y * .62f + out_ * .12f, h + x * s * .58f + y * .62f + out_ * .12f, .10f, .09f, x, null, .004f); m.Timber(Grey, h - x * .66f + y * s * .52f + out_ * .11f, h + x * .66f + y * s * .52f + out_ * .11f, .09f, .08f, y, null, .004f); }
          foreach (int s in (int[])[-1, 1]) m.Bamboo(Looks.Bamboo, h + new Vector3(s * .20f, -.35f, .10f), h + new Vector3(s * .20f, 1.02f, .42f), .026f, null, 8); for (int i = 0; i < 4; i++) m.Log(Looks.Bamboo, h + new Vector3(-.25f, .02f + .28f * i, .185f + .066f * i), h + new Vector3(.25f, .02f + .28f * i, .185f + .066f * i), .015f, .015f, default, null, .02f, 7); }
        // What he has got out today, and the saw.
        for (int i = 0; i < 5; i++) { var a = L(-57.6f + .18f * i, -3.2f - .1f * i, .10f + .10f * (i / 3)); m.Timber(i % 2 == 0 ? Smoked_ : Grey, a, L(-56.9f + .16f * i, -1.4f, .10f + .10f * (i / 3)), .13f, .12f, null, new(.9f + .2f * Dice(i, 45)), .005f); }
        Yagura(m, fine);
        for (int i = 0; i < Sticks; i++)
        {
            var s = Stick(i); float lean = .06f * (Dice(i, 46) - .5f), high = .74f + .10f * Dice(i, 47); bool last = i == Sticks - 1; var a = L(s, -.05f); var b = a + new Vector3(lean, high, .05f * (Dice(i, 48) - .5f)); float age = last ? 1.45f : .62f + .5f * i / Sticks; m.Timber(last ? Looks.Clean : Plank, a, b, .072f, .013f, Vector3.UnitZ, new Vector3(age, age * .93f, age * .84f), .001f, default, .002f); if (last) continue;
            // Three or four signs, from the top down.
            int signs = 3 + i % 2; for (int k = 0; k < signs; k++) for (int j = 0; j < 4; j++) { var c = Vector3.Lerp(b, a, .13f + .125f * k + .075f * Dice(i * 40 + k * 5 + j, 49)) + new Vector3(.0085f, 0, .034f * (Dice(i * 40 + k * 5 + j, 50) - .5f)); bool flat = j % 2 == 0; fine.Timber(Cut, c, c + (flat ? new Vector3(0, .003f, .024f + .010f * Dice(i * 40 + k + j, 51)) : new Vector3(0, -.028f, .006f)), .005f, .0018f, flat ? Vector3.UnitY : Vector3.UnitZ, null, 0); }
        }
    }
    /// <summary>The tower from which they looked for fires. Three storeys of it are below the snow.</summary>
    private static void Yagura(Maker m, Maker fine)
    {
        var t = L(Tower); float y = t.Y; Vector3 P(float x, float h, float z) => new(Tower.X + x + .055f * h, y + h, Tower.Y + z - .03f * h);
        foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) m.Timber(Smoked_, P(a * .82f, -.7f, b * .82f), P(a * .66f, 3.55f, b * .66f), .15f, .15f, Vector3.UnitX, null, .006f, default, .01f);
        foreach (int a in (int[])[-1, 1]) { foreach (float h in (float[])[.62f, 3.48f]) { m.Timber(Smoked_, P(-.92f, h, a * .76f), P(.92f, h, a * .76f), .10f, .085f, Vector3.UnitY, null, .004f); m.Timber(Smoked_, P(a * .76f, h + .06f, -.92f), P(a * .76f, h + .06f, .92f), .10f, .085f, Vector3.UnitY, null, .004f); } } m.Timber(Smoked_, P(-.76f, 3.40f, 0), P(.76f, 3.40f, 0), .12f, .10f, Vector3.UnitY, null, .004f);
        foreach (int w in (int[])[0, 1, 2, 3]) { var q = Matrix4x4.CreateRotationY(w * PI / 2); for (int row = 0; row < 3; row++) for (int i = 0; i < 9; i++) { float x = (i - 4) * .27f, a = 1.24f - row * .36f, b = Max(.02f, a - .46f); if (Abs(x) > a + .10f || Dice(w * 40 + row * 9 + i, 52) < .07f) continue; Vector3 R(float x, float d) { var p = Vector3.Transform(new Vector3(x, 0, d), q); return P(p.X, 4.32f - .66f * d, p.Z); } m.Timber(Looks.Shingle, R(x * Min(1, a / 1.1f), a), R(x * Min(1, b / 1.1f), b), .262f, .024f, Vector3.Transform(Vector3.UnitX, q), new Vector3(.55f + .4f * Dice(w * 40 + row * 9 + i, 53)), .002f); } var c0 = Vector3.Transform(new Vector3(1, 0, 1), q); m.Timber(Smoked_, P(c0.X * 1.24f, 3.56f, c0.Z * 1.24f), P(0, 4.36f, 0), .085f, .07f, Vector3.UnitY, null, .003f); }
        m.Turned(Rust, P(0, 2.68f, 0), [new(0, .50f), new(.035f, .56f), new(.03f, .49f), new(.10f, .45f), new(.145f, .36f), new(.155f, .10f), new(.175f, 0), new(.150f, .0f), new(.13f, .12f), new(.115f, .34f), new(0, .40f)], new(.75f, .85f, .72f), 30); m.Tube(Looks.Rope, [P(0, 3.18f, 0), P(.01f, 3.28f, 0), P(0, 3.42f, 0)], _ => .014f, null, 7);
        m.Log(Rust, P(.86f, 1.66f, .70f), P(.86f, 1.74f, .80f), .008f, .007f, default, null, 0, 6); foreach (int s in (int[])[-1, 1]) m.Log(Grey, P(-.98f, -.3f, s * .20f), P(-.74f, 3.3f, s * .20f), .034f, .030f, default, null, .04f, 8); for (int i = 0; i < 9; i++) if (i != 3) m.Log(Grey, P(-.965f + .025f * i, .1f + .36f * i, -.24f), P(-.965f + .025f * i, .1f + .36f * i + .03f * Dice(i, 54), .24f), .020f, .018f, default, null, .04f, 7);
        Snow.Icicles(fine, P(-1.2f, 3.50f, 1.24f), P(1.2f, 3.50f, 1.24f), .40f, 95); Snow.Icicles(fine, P(1.24f, 3.50f, -1.2f), P(1.24f, 3.50f, 1.2f), .34f, 96);
    }
    internal static readonly House Sledge = new("pass-watch-sled", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1]) { m.Tube(Grey, [new(s * .28f, .05f, -.80f), new(s * .28f, .04f, .5f), new(s * .28f, .12f, .82f), new(s * .28f, .38f, 1.0f)], _ => .030f, null, 9); foreach (float z in (float[])[-.6f, 0, .55f]) m.Log(Grey, new(s * .28f, .04f, z), new(s * .27f, .26f, z), .024f, .022f, default, null, .04f, 8); m.Log(Grey, new(s * .27f, .27f, -.82f), new(s * .27f, .27f, .80f), .028f, .026f, default, null, .04f, 8); } foreach (float z in (float[])[-.6f, 0, .55f]) m.Log(Grey, new(-.34f, .28f, z), new(.34f, .28f, z), .026f, .024f, default, null, .04f, 8);
        for (int i = 0; i < 3; i++) m.Timber(i == 1 ? Smoked_ : Grey, new(-.17f + .17f * i, .36f, -.9f + .1f * i), new(-.16f + .16f * i, .36f, .74f + .08f * i), .14f, .12f, Vector3.UnitX, new(.9f), .005f); foreach (float z in (float[])[-.4f, .4f]) m.Tube(Looks.Rope, [new(-.30f, .28f, z), new(-.26f, .43f, z), new(0, .445f, z), new(.26f, .43f, z), new(.30f, .28f, z)], _ => .010f, null, 6); m.Cord(Looks.Rope, .010f, new(-.28f, .36f, .98f), new(-.10f, .12f, 1.5f), new(.12f, .05f, 1.7f), new(.28f, .36f, .98f));
    }, 1.3f);

    // ---------------------------------------------------------------- the snow

    private static float FromTrack(float x, float z) { float d = 99; for (int i = 0; i + 1 < Track.Length; i++) d = Min(d, Ground.SegmentFar(new(x, 0, z), new(Track[i].X, 0, Track[i].Y), new(Track[i + 1].X, 0, Track[i + 1].Y))); return d; }
    /// <summary>How much feet and the sledge have pressed it on the hill, and how much the fire has left of it.</summary>
    private static float Trod(float x, float z) { var p = new Vector3(x, 0, z); float D(Vector2 a, Vector2 b) => Ground.SegmentFar(p, new(a.X, 0, a.Y), new(b.X, 0, b.Y)); float d = Min(Min(D(Stands_, Brow), D(Stands_, Hut + Front * 1.6f)), Min(Min(D(Hut + Front * 1.6f, Pile + new Vector2(-1.2f, 0)), D(new(0, 1), new(-6.2f, -.2f))), Min(D(new(-6.2f, -.2f), Stands_ + new Vector2(.6f, 0)), FromTrack(x, z)))); return 1 - Smooth(.38f, .90f, d + .20f * Maker.Wave(x * 1.7f, z * 1.7f, 3110)); }
    private static float Left(float x, float z) => Smooth(1.15f, 2.6f, Vector2.Distance(new(x, z), Fire) + .30f * Maker.Wave(x * 1.6f, z * 1.6f, 3111)) * Smooth(.95f, 1.25f, Max(Abs(Vector2.Dot(new Vector2(x, z) - Hut, new(Front.Y, -Front.X))) / 1.45f, Abs(Vector2.Dot(new Vector2(x, z) - Hut, Front)) / 1.05f));
    private static float Mound(float x, float z) { float up = 0; foreach (var r in Roofs) { float c = Cos(r.Turn), s = Sin(r.Turn), a = (x - r.X) * c - (z - r.Z) * s, b = (x - r.X) * s + (z - r.Z) * c; if (Abs(a) > r.Long || Abs(b) > 5) continue; float end = Smooth(r.Long / 2 + 1.1f, r.Long / 2 - .5f, Abs(a)), lee = b > 0 ? .55f : 0; up = Max(up, end * ((r.High - .04f) * Pow(Max(0, 1 - Abs(b) / 3.7f), 1.25f) - lee * r.High * Smooth(0, .35f, b) * Smooth(2.1f, 1.0f, b) * 1.15f)); } return up; }
    private static readonly Lazy<(House All, House Below, Mesh Snow, Mesh Deep)> Made = new(() =>
    {
        var snow = new Snow(); (float, float) S(float u, float v) => (float.Lerp(-19.5f, .2f, u), float.Lerp(-9.5f, 12.5f, v));
        snow.Sheet(150, 160, (u, v) => { var (x, z) = S(u, v); float ragged = .055f * Maker.Wave(x * .45f, z * .45f, 3117) + .02f * Maker.Wave(x * 1.5f, z * 1.5f, 3118) - .05f, rim = Smooth(0, .12f, Min(u, 1 - u) + ragged) * Smooth(0, .12f, Min(v, 1 - v) + ragged), trod = Trod(x, z), left = Left(x, z); return L(x, z, (.05f + .19f * (1 - trod) * (1 + .55f * Maker.Wave(x * .7f, z * .7f, 3112)) + .06f * Exp(-Pow((trod - .3f) / .2f, 2)) + .018f * Maker.Wave(x * 4, z * 4, 3113)) * rim * left - .09f * (1 - rim) - .10f * (1 - left)); }, (u, v) => { var (x, z) = S(u, v); return new(.55f * (1 - Left(x, z)), .85f * Trod(x, z), 0, 1); }, (u, v) => { var (x, z) = S(u, v); return Left(x, z) < .05f; });
        // Down the hill: two lines of the sledge, and feet between them.
        float length = 0; for (int i = 1; i + 1 < Track.Length; i++) length += Vector2.Distance(Track[i], Track[i + 1]); (Vector2 On, Vector2 Way) Along(float t) { t *= length; for (int i = 1; i + 1 < Track.Length; i++) { float l = Vector2.Distance(Track[i], Track[i + 1]); if (t <= l || i + 2 == Track.Length) return (Vector2.Lerp(Track[i], Track[i + 1], Min(1, t / l)), Vector2.Normalize(Track[i + 1] - Track[i])); t -= l; } return default; }
        Vector2 Point(float u, float v) { var (a, w0) = Along(Max(0, u - .012f)); var (b, w1) = Along(Min(1, u + .012f)); var on = (a + b + Along(u).On) / 3; var w = Vector2.Normalize(w0 + w1); return on + new Vector2(-w.Y, w.X) * (v - .5f) * 3.2f; }
        snow.Sheet(260, 22, (u, v) => { var p = Point(u, v); float side = (v - .5f) * 3.2f, run = Exp(-Pow((Abs(side) - .28f) / .055f, 2)), d = Abs(side) + .08f * Maker.Wave(u * 70, side, 3114), feet = Smooth(.45f, .2f, d), bank = .13f * Exp(-Pow((d - .66f) / .20f, 2)) * (1 + .5f * Maker.Wave(u * 60, v * 3, 3115)), ends = Smooth(0, .02f, u) * Smooth(0, .02f, 1 - u); return L(p.X, p.Y, (.12f + bank - .05f * feet - .04f * run + .02f * Maker.Wave(p.X * 4, p.Y * 4, 3116)) * ends * Smooth(1.6f, 1.15f, Abs(side)) - .06f * Smooth(1.25f, 1.6f, Abs(side))); }, (u, v) => new(0, .9f * Smooth(.60f, .35f, Abs(v - .5f) * 3.2f), 0, 1));
        snow.At = Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(L(Hut)); snow.Load(-1.93f, 1.93f, -1.52f, 1.60f, (_, z) => 2.44f + .22f * z, .30f, 3120); snow.At = Matrix4x4.Identity; { float c = Cos(.25f), s = Sin(.25f); snow.Sheet(26, 14, (u, v) => { float x = (u - .5f) * 2.1f, z = (v - .5f) * .92f, e = Pow(Max(0, 1 - Pow(Abs(u * 2 - 1), 6)) * Max(0, 1 - Pow(Abs(v * 2 - 1), 4)), .5f); return L(Pile) + new Vector3(x * c + z * s, .80f + .13f * e + .02f * Maker.Wave(x * 3, z * 3, 3121), -x * s + z * c); }); }
        // What lies over the town. It is as smooth as a blanket that somebody has drawn up.
        var deep = new Snow(); (float, float) T(float u, float v) => (float.Lerp(-95, -44, u), float.Lerp(-24, 25, v)); float Swept(float x, float z) { float d = Min(FromTrack(x, z), Min(Ground.SegmentFar(new(x, 0, z), new(-60, 0, 8), new(-59.6f, 0, -2.8f)), Ground.SegmentFar(new(x, 0, z), new(-62, 0, 6.6f), new(-66, 0, 2.4f)))); float yard = new Vector2(Max(0, Abs(x + 69.6f) - 3.6f), Max(0, Abs(z - 2.2f) - 2.3f)).Length(); return 1 - Smooth(.42f, .95f, Min(d, Min(yard, Vector2.Distance(new(x, z), Tower) - .7f)) + .2f * Maker.Wave(x * 1.6f, z * 1.6f, 3122)); }
        deep.Sheet(230, 220, (u, v) => { var (x, z) = T(u, v); float ragged = .055f * Maker.Wave(x * .20f, z * .20f, 3119) + .02f * Maker.Wave(x * .8f, z * .8f, 3118) - .05f, rim = Smooth(0, .10f, Min(u, 1 - u) + ragged) * Smooth(0, .10f, Min(v, 1 - v) + ragged), trod = Swept(x, z); return L(x, z, (Mound(x, z) + .05f + .20f * (1 - trod) * (1 + .5f * Maker.Wave(x * .35f, z * .35f, 3123)) + .05f * Exp(-Pow((trod - .3f) / .2f, 2)) + .02f * Maker.Wave(x * 2.3f, z * 2.3f, 3124)) * rim - .10f * (1 - rim)); }, (u, v) => { var (x, z) = T(u, v); return new(0, .8f * Swept(x, z), 0, 1); }, (u, v) => { var (x, z) = T(u, v); return Vector2.Distance(new(x, z), Hole) < .72f; });
        { float y = L(Tower).Y; foreach (int w in (int[])[0, 1, 2, 3]) { var q = Matrix4x4.CreateRotationY(w * PI / 2); deep.Sheet(18, 10, (u, v) => { float d = float.Lerp(.02f, 1.30f, v), x = (u * 2 - 1) * d, e = Sqrt(Max(0, 1 - Pow(v, 5))); var p = Vector3.Transform(new Vector3(x, 0, d), q); float h = 4.36f - .66f * d; return new(Tower.X + p.X + .055f * h, y + h + .20f * e, Tower.Y + p.Z - .03f * h); }); } }
        for (int i = 0; i < Sticks - 1; i++) deep.Cap(L(Stick(i), .72f + .10f * Dice(i, 47)), .030f, .035f, i, .045f);
        return (new House("pass-watch", (m, fine, _) => { m.At = fine.At = Matrix4x4.CreateTranslation(-Hill); Beacon(m, fine); Wood(m, fine); }, 5) { Plain = 40, Casts = 0b0011 }, new House("pass-watch-town", (m, fine, _) => { m.At = fine.At = Matrix4x4.CreateTranslation(-Heart); Town(m, fine); }, 24) { Plain = 30, Casts = 0b0011 }, snow.Done(.32f), deep.Done(.22f));
    });
    public static IEnumerable<Action> Parts() { yield return () => { while (Made.Value.All.Ahead()) { } while (Made.Value.Below.Ahead()) { } }; yield return () => { foreach (var h in (House[])[Lodge, Blocks, Sledge, Guests]) while (h.Ahead()) { } }; foreach (var part in Folk.People.Ahead(("yohei", Folk.Likeness.Kind.Out, false))) yield return part; }

    // ---------------------------------------------------------------- the picture

    private static ParticleEmitter[]? _fire; private static ParticleEmitter? _smoke;
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!There(w) || Vector3.Distance(canvas.Eye, Middle) > 460) return; var n = Of(w); var here = Matrix4x4.CreateTranslation(Middle); float t = canvas.Time; var (all, below, snow, deep) = Made.Value; bool gone = Gone(w), night = Night(w);
        if (canvas.Sees(On(-9.5f, 1.5f, 1), 13, 300))
        {
            all.Draw(canvas, Matrix4x4.CreateTranslation(Hill) * here); Lodge.Draw(canvas, House_); Sledge.Draw(canvas, Matrix4x4.CreateRotationY(-2.6f) * Matrix4x4.CreateTranslation(L(Sled, .10f)) * here); if (Ended(w) != "" && (gone || n.Sleeps || n.Lamp)) Blocks.Draw(canvas, Matrix4x4.CreateTranslation(1.36f, 1.64f, 1.29f) * House_, RenderPass.Color);
        }
        if (canvas.Sees(On(-25, 10), 30, 330)) canvas.Scene.Batches.Add(new(snow, [new(here, Vector4.One)]) { StaticTransforms = true, Id = "pass-watch-snow", Passes = RenderPass.Color, Layers = Shades.Fine });
        if (canvas.Sees(On(-70, 2), 38, 330)) { below.Draw(canvas, Matrix4x4.CreateTranslation(Heart) * here); canvas.Scene.Batches.Add(new(deep, [new(here, Vector4.One)]) { StaticTransforms = true, Id = "pass-watch-town-snow", Passes = RenderPass.Color, Layers = Shades.Fine }); var hang = On(Tower + new Vector2(.86f, .80f), 1.70f); Blocks.Draw(canvas, Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(hang), RenderPass.Color); if (gone && Ended(w) == "answered" && night) { var lamp = On(Tower + new Vector2(-.30f, .72f), 2.75f); Pool_.Draw(canvas, Matrix4x4.CreateTranslation(lamp), RenderPass.Color); canvas.Lights.Add(LocalLight.Point(lamp + new Vector3(0, .02f, 0), new Vector3(1, .52f, .20f) * .55f, 9, false) with { Scatter = .4f }); } }
        // The hut turns its back to the road, and so a lantern hangs there for whoever comes up.
        if (night && !gone && canvas.Sees(On(Hut, 2), 3, 330)) { var lamp = At(1.95f, 1.80f, -1.62f); Guests.Draw(canvas, Matrix4x4.CreateRotationZ(.05f * Sin(t * .9f)) * Matrix4x4.CreateTranslation(lamp), RenderPass.Color, moves: true); canvas.Lights.Add(LocalLight.Point(lamp - new Vector3(0, .3f, 0), new Vector3(1, .54f, .20f) * 3.2f * (1 + .04f * Sin(t * 3.1f)), 15, false) with { Scatter = .3f }); }
        var fire = On(Fire, 1.55f); float far = Vector3.Distance(canvas.Eye, fire), flare = Smooth(0, 60, n.Flare) * Smooth(260, 200, n.Flare);
        if (far < 330) { (_smoke ??= new(EffectLibrary.Smoke(.75f, .72f).Layers[0].Effect, 131, On(Fire, 2.9f), 0)).Advance(t); _smoke.Draw(canvas.Scene); }
        if (night)
        {
            if (far < 330) foreach (var one in _fire ??= [new(EffectLibrary.Flames(1.05f), 132, fire, 0), new(EffectLibrary.Embers(.75f), 133, fire, 0)]) { one.Advance(t); one.Draw(canvas.Scene); }
            canvas.Lights.Add(LocalLight.Point(fire + new Vector3(.05f * Sin(t * 7), .55f, .05f * Cos(t * 5)), new Vector3(1, .42f, .13f) * (5.5f + 5 * flare) * (1 + .10f * Sin(t * 8.3f) + .08f * Sin(t * 21.7f)), 34, far < 24) with { Scatter = .45f, Falloff = 1.3f });
        }
        else canvas.Lights.Add(LocalLight.Point(fire - new Vector3(0, .1f, 0), new Vector3(1, .30f, .08f) * .10f, 3, false));
        if (gone) return; var feet = canvas.Between(On(n.Was), On(n.At)); if (n.Sits) feet = At(0, .46f, .55f); if (!canvas.Sees(feet, 2.5f, 150)) return; string? says = w.VoiceTicks > 0 && w.Voice == n.Text ? n.Text : null; bool claps = n.Strikes > 0;
        var look = says != null || Vector3.Distance(canvas.Eye, feet) < 3 && !claps && !n.Lamp ? canvas.Eye : n.Lamp || claps ? feet + n.Ahead * 9 + new Vector3(0, -1.5f, 0) : night ? fire : On(-40, 6, -4);
        Folk.People.Draw(canvas, new("yohei", feet, n.Ahead, n.Sleeps ? null : look, n.Sits, says, (w.Tick - n.Since) / 60f, .06f, Asleep: n.Sleeps, Speed: n.Speed, Lamp: n.Lamp, Holds: !claps && !n.Lamp, Does: claps ? Folk.Work.Clappers : Folk.Work.None, Beat: claps ? n.Beat : null));
    }
    private static readonly House Guests = new("pass-watch-guests", (m, _, _) => { Dress.Lantern(m, default, .20f, Looks.Lit, .46f); m.Timber(Grey, new(-.55f, .34f, .45f), new(.06f, .34f, -.05f), .07f, .07f); m.Tube(Looks.Rope, [new(0, .34f, 0), new(0, .16f, 0)], _ => .014f, null, 5); }, 1.2f) { Throws = false };
    private static readonly House Pool_ = new("pass-watch-lamp", (m, _, _) => Dress.Lantern(m, default, .15f, Looks.Lit, .30f), 1);
}
