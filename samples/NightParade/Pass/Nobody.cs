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
/// The bathhouse for nobody. The water is always hot, and nobody heats it. On even nights it belongs to the others: their sandals stand before the door, seven pairs with two straps each, for three
/// toes, and no tracks lead to them. Whoever sits in the water then has to close their eyes, or everybody leaves and takes the heat along. With closed eyes one hears them come in, and is asked who is there.
/// Points are metres along the front (X) and toward the road (Z), from the middle of the house.
/// Facts: nobody.nights counts from the first bath on, even ones are theirs. nobody.end is "peg" when one has been nobody. nobody.cold is the night in which one has looked or has had a name.
/// </summary>
internal static class Nobody
{
    private static readonly Vector3 Middle = Ground.On(Isle.Of("bathhouse").At + new Vector3(-9.5f, 0, 8.5f), .42f);
    private const float S = .6f, C = -.8f; private static readonly float Turn = Atan2(S, C);
    private static readonly Matrix4x4 Place = Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(Middle);
    public static Vector3 On(float x, float z, float up = 0) => Ground.On(Middle + new Vector3(x * C + z * S, 0, -x * S + z * C), up);
    /// <summary>A point of the house. Up counts from the foot of its walls.</summary>
    private static Vector3 At(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), Place);
    private static Vector3 L(float x, float z, float up = 0) => new(x, On(x, z).Y - Middle.Y + up, z);
    private static Vector2 In(Vector3 p) { p -= Middle; return new(p.X * C - p.Z * S, p.X * S + p.Z * C); }
    private static float Dice(int k, uint s = 0) => Maker.Dice(k, 2600 + s); private static float Smooth(float a, float b, float x) => Snow.Smooth(a, b, x);

    private const float Half = 2.9f, Deep = 2.25f, F = .50f, Wall = 2.72f, Eave = 3.30f, Wing = 3.55f, Ridge = 4.42f, Pitch = .47f;
    private const float BathX = 2.05f, BathNear = .30f, BathFar = -1.98f, Level = F + .035f;
    private static float Roof(float z) => Ridge - Pitch * Sqrt(z * z + .02f);
    private static readonly Vector3 Seat = new(.15f, F - .06f, -1.52f); private const float Low = .56f;
    /// <summary>Whether something that grows there would stand in the house or before it.</summary>
    public static bool Stands(float x, float z, float round) { if (Abs(x - Middle.X) > 18 || Abs(z - Middle.Z) > 18) return false; var p = In(new(x, 0, z)); return Abs(p.X) < Wing + 1.2f + round && p.Y > -Eave - 1 - round && p.Y < Eave + 2.4f + round || Abs(p.X) < 3.2f + round * .5f && p.Y is > 0 and < 12; }

    // ---------------------------------------------------------------- what one game remembers

    private sealed class Now
    {
        public bool Sits, Shuts, Must, Asks, Quiet = true; public float Lid, LidBefore, Part, PartBefore, Rise, RiseBefore, Dark; public string Said = "", Text = ""; public Vector3 Mouth; public int Heard, Steps, Small, Backs, Sat, Keeps; public Action? Then; public int Shut; public IEnumerator<Func<bool>>? Does;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>For pictures a stage at the house can end in :in, :come, :ask, :cold, :odd or :peg.</summary>
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ =>
    {
        var n = new Now(); bool Is(string word) => Show.Stage?.Contains(word, StringComparison.Ordinal) == true; if (!Is("at:-13")) return n; if (Is(":peg")) w.Facts["nobody.end"] = "peg"; if (Is(":odd")) w.Facts["nobody.nights"] = "1"; if (Is(":cold")) w.Facts["nobody.cold"] = "0";
        if (Is(":in") || Is(":come") || Is(":ask")) Down(w, n); if (Is(":come")) (n.Steps, n.Part, n.PartBefore, n.Small) = (5, 1, 1, 4); if (Is(":ask")) { n.Shuts = true; n.Lid = n.LidBefore = 1; n.Asks = true; Says(w, n, new(1.1f, F + .5f, -.9f), "“Who is there?” asks somebody right beside you.", 100000); } return n;
    });
    private static int Nights(ProjectGame w) => int.TryParse(w.Fact("nobody.nights"), out int k) ? k : 0;
    private static bool Theirs(ProjectGame w) => Nights(w) % 2 == 0 && !Tale.Quiet.Here(w); private static bool Cold_(ProjectGame w) => w.Fact("nobody.cold") == $"{Nights(w)}"; private static bool Night(ProjectGame w) => w.Hour is > 18.6f or < 5.2f;
    private static bool There(ProjectGame w) => w.Chapter == Chapter.Free;

    /// <summary>How far the eyes are closed, from 0 to 1.</summary>
    public static float Lid(ProjectGame w, float blend) => Games.TryGetValue(w, out var n) ? Easing.Smooth(float.Lerp(n.LidBefore, n.Lid, blend)) : 0;
    /// <summary>The eyes are closed because the hunter closed them, and one press opens them.</summary>
    public static bool Listens(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Sits && n.Shuts;
    /// <summary>The heat of that water stays in the hands, long after everything else is cold again.</summary>
    public static bool Keeps(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Keeps > 0;
    public static bool Warm(ProjectGame w, Vector3 at) => Vector3.Distance(at, Middle) < 3.6f && !Cold_(w);
    public static string Thought(ProjectGame w) => w.Fact("nobody.end") == "peg" ? "I am Nobody there." : w.Fact("nobody.cold") != "" ? "They came, and I was somebody." : w.Fact("nobody.toes") != "" ? "Two straps on each sandal. Three toes." : w.Fact("nobody.board") != "" ? "On even nights it is for nobody." : "";

    private static void Says(ProjectGame w, Now n, Vector3 mouth, string text, int ticks = 0) { (n.Text, n.Mouth) = (text, At(mouth.X, mouth.Y, mouth.Z)); w.Speak(text, ticks > 0 ? ticks : 100 + text.Length * 4); }
    /// <summary>Where the mouth is that says this. Nobody sees one.</summary>
    public static Vector3? Mouth(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n.Text == text && w.VoiceTicks > 0 ? n.Mouth : null;

    private static void Down(ProjectGame w, Now n)
    {
        var h = w.Hunter; h.Feet = h.FeetBefore = At(Seat.X, Seat.Y, Seat.Z); h.Seated = true; h.Low = Low; var to = At(.1f, F + .5f, 4) - h.Eyes; h.Yaw = h.YawBefore = Math.Atan2(-to.X, -to.Z); h.Pitch = h.PitchBefore = -.10; h.Lamp.Lit = false; (n.Sits, n.Sat) = (true, 0); w.Dog.Visit(On(1.5f, 4.3f), On(0, 0));
    }
    private static void Up(ProjectGame w, Now n) { var h = w.Hunter; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = At(0, F, 1.15f); n.Sits = false; w.Dog.Leave(); }
    /// <summary>The eyes close, something happens, and they open again.</summary>
    private static void Blink(Now n, Action then, int dark = 30) => (n.Then, n.Shut) = (then, dark);

    public static void Tick(ProjectGame w)
    {
        if (!There(w)) return; var h = w.Hunter;
        // Nights are counted from the first one on.
        if (w.Fact("nobody.nights") != "" && w.Tick % 20 == 0) { /* Whoever sleeps past noon has seen it go by as well. */ if (w.Hour < 12) w.Facts["nobody.noon"] = "0"; else if (w.Fact("nobody.noon") == "0") { w.Facts["nobody.nights"] = $"{Nights(w) + 1}"; w.Facts["nobody.noon"] = "1"; if (Games.TryGetValue(w, out var old)) (old.Steps, old.Small, old.Backs, old.Dark) = (0, 0, 0, 0); } }
        if (Games.TryGetValue(w, out var kept) && kept.Keeps > 0) kept.Keeps--; if (Exact.Far(h.Feet, Middle) > 120) return;
        var n = Of(w); (n.LidBefore, n.PartBefore, n.RiseBefore) = (n.Lid, n.Part, n.Rise); bool shut = n.Shuts || n.Then != null; n.Lid = Math.Clamp(n.Lid + (shut ? 1 : -1) / 42f, 0, 1);
        if (n.Then != null && n.Lid >= 1 && --n.Shut <= 0) { var then = n.Then; n.Then = null; then(); }
        if (w.Rival != null && n.Sits) { Up(w, n); (n.Shuts, n.Must, n.Asks, n.Does) = (false, false, false, null); return; }
        if (n.Sits)
        {
            n.Sat++; h.Feet = h.FeetBefore = At(Seat.X, Seat.Y, Seat.Z); if (!Cold_(w)) { h.Health = Min(100, h.Health + .06f); n.Keeps = 36000; } else if (n.Sat % 60 == 0) Cold.Add(w, .03f);
            if (n.Does == null && Theirs(w) && Night(w) && !Cold_(w) && n.Quiet && n.Then == null && (n.Shuts && n.Lid >= 1 || n.Sat > 1500)) { n.Quiet = false; w.Facts["nobody.nights"] = $"{Nights(w)}"; n.Does = (w.Fact("nobody.end") == "peg" ? Again(w, n) : Come(w, n)).GetEnumerator(); }
            else if (n.Does == null && n.Shuts && n.Lid >= 1 && !(Theirs(w) && Night(w))) Sleeps(w, n);
        }
        // Whoever looks now sees what there is to see: nobody.
        if (n.Must && !n.Shuts && n.Lid < .75f) { n.Must = n.Asks = false; n.Does = Caught(w, n).GetEnumerator(); }
        if (n.Does != null) { if (n.Does.Current is { } wait && !wait()) return; if (!n.Does.MoveNext()) n.Does = null; }
    }

    // ---------------------------------------------------------------- the night

    private static Func<bool> Waits(int ticks, Action<int>? each = null) { int t = 0; return () => { each?.Invoke(t); return ++t > ticks; }; }
    private static readonly Vector3 Tall = new(1.15f, F + .62f, -1.0f), Little = new(-.9f, F + .12f, -.7f), Door = new(.2f, F + 1.9f, 2.5f);
    /// <summary>Where the feet are set down, from the door to the water: the left and the right one of somebody tall, and beside them somebody who has to hop.</summary>
    private static Vector3 Foot(int i) => new(.42f + .02f * i + (i % 2 * 2 - 1) * .13f, F + .004f, 1.98f - .335f * i); private static Vector3 Hop(int i) => new(-.42f - .10f * (i % 2) - .05f * i, F + .004f, 1.92f - .24f * i);
    private const int Strides = 5, Hops = 7;

    private static IEnumerable<Func<bool>> Come(ProjectGame w, Now n)
    {
        for (int i = 0; i < 4; i++) { w.Cue("step", On(.3f + .3f * (i % 2), 5.2f - .55f * i), .55f); yield return Waits(44); }
        w.Cue("wood", At(.3f, .3f, 2.8f), .5f); yield return Waits(50); w.Cue("cloth", At(Door.X, Door.Y, Door.Z), .8f); yield return Waits(40, t => n.Part = Easing.Smooth(t / 40f));
        for (int i = 0; i < Strides; i++) { n.Steps = i + 1; var f = Foot(i); w.Cue("foot-wet", At(f.X, f.Y, f.Z), 1.1f); yield return Waits(52); }
        for (int i = 0; i < Hops; i++) { n.Small = i + 1; var f = Hop(i); w.Cue("foot-wet", At(f.X, f.Y, f.Z), .5f); yield return Waits(i % 2 == 0 ? 24 : 13); }
        // They stand at the edge and give one time to be polite.
        int t = 0; yield return () => n.Shuts && n.Lid >= 1 || ++t > 330; if (!n.Shuts) { foreach (var part in Caught(w, n)) yield return part; yield break; }
        n.Must = true; w.Cue("wade", At(1.0f, F, -.2f), 1); yield return Waits(110, k => n.Rise = .035f * Easing.Smooth(k / 110f)); w.Tell("The water rises to your chin.", 150); yield return Waits(90);
        w.Cue("splash", At(Little.X, F, Little.Z), .45f); yield return Waits(70, k => n.Rise = .035f + .008f * Easing.Smooth(k / 70f));
        Says(w, n, Tall, "“It is full,” says a deep voice. “It was not full last time.”"); yield return Waits(330);
        Says(w, n, new(.75f, F + .5f, -1.35f), "“Who is there?” asks somebody right beside you.", 100000); n.Said = ""; n.Heard = 0; n.Asks = true; t = 0; yield return () => n.Said != "" || ++t > 1300; n.Asks = false; if (n.Said == "") n.Said = "silent"; w.Facts["nobody.said"] = n.Said; w.Speak("", 0);
        if (n.Said == "name")
        {
            w.Speak("“A hunter,” you say.", 110); yield return Waits(200); Says(w, n, Tall, "“That is somebody,” says the deep voice."); yield return Waits(280); n.Must = false; foreach (var part in Leave(w, n, true)) yield return part; n.Shuts = false; w.Tell("The water is cold. Outside the door no sandals stand any more.", 260); yield break;
        }
        if (n.Said == "nobody") { w.Speak("“Nobody.”", 90); yield return Waits(190); Says(w, n, Tall, "“Good,” says the deep voice. “For nobody it is always hot.”"); yield return Waits(330); }
        else { yield return Waits(60); Says(w, n, Tall, "“Nobody answers,” says the deep voice. “Good. For nobody it is always hot.”"); yield return Waits(350); }
        w.Cue("splash", At(Little.X, F, Little.Z), .25f); yield return Waits(80); Says(w, n, new(.2f, F - .2f, -.9f), "“It has ten,” says a small voice under the water. “Ten toes.”"); yield return Waits(330);
        Says(w, n, Tall, "“Hush,” says the deep one. “In the bath one does not count.”"); yield return Waits(420);
        for (int i = 0; i < 3; i++) { w.Cue("wood", At(-Half, 1.6f, 1.5f), .8f); yield return Waits(34); } Says(w, n, new(-Half + .5f, 1.7f, 1.4f), "“So that it does not have to look for one,” says somebody at the wall."); yield return Waits(360);
        w.Facts["nobody.end"] = "peg"; foreach (var part in Leave(w, n, false)) yield return part; n.Must = false; w.Tell("It is quiet. The water is as hot as before.", 240); w.Facts["nobody.turned"] = "1";
    }

    /// <summary>On every even night after the first.</summary>
    private static IEnumerable<Func<bool>> Again(ProjectGame w, Now n)
    {
        for (int i = 0; i < Strides; i++) { n.Steps = i + 1; var f = Foot(i); w.Cue("foot-wet", At(f.X, f.Y, f.Z), 1.1f); if (i == 0) w.Cue("cloth", At(Door.X, Door.Y, Door.Z), .8f); yield return Waits(46, k => n.Part = Max(n.Part, Min(1, k / 40f))); } for (int i = 0; i < Hops; i++) { n.Small = i + 1; var f = Hop(i); w.Cue("foot-wet", At(f.X, f.Y, f.Z), .5f); yield return Waits(i % 2 == 0 ? 24 : 13); }
        int t = 0; yield return () => n.Shuts && n.Lid >= 1 || ++t > 330; if (!n.Shuts) { foreach (var part in Caught(w, n)) yield return part; yield break; }
        n.Must = true; w.Cue("wade", At(1.0f, F, -.2f), 1); yield return Waits(130, k => n.Rise = .04f * Easing.Smooth(k / 130f)); int often = int.TryParse(w.Fact("nobody.often"), out int o) ? o : 0; w.Facts["nobody.often"] = $"{often + 1}";
        Says(w, n, Tall, (often % 3) switch { 0 => "“Good evening, Nobody,” says the deep voice.", 1 => "“Nobody is here already,” says the deep voice, and is content.", _ => "“Move over, Nobody,” says the deep voice. “It snows outside.”" }); yield return Waits(420);
        Says(w, n, new(.2f, F - .2f, -.9f), (often % 3) switch { 0 => "“Still ten,” says the small voice under the water.", 1 => "“I have three,” says the small voice. “Three is enough.”", _ => "“Nobody has cold knees,” says the small voice." }); yield return Waits(500);
        foreach (var part in Leave(w, n, false)) yield return part; n.Must = false; w.Tell("It is quiet. The water is as hot as before.", 240);
    }

    private static IEnumerable<Func<bool>> Leave(ProjectGame w, Now n, bool cold)
    {
        float high = n.Rise; w.Cue("wade", At(1.0f, F, -.2f), .9f); if (cold) { w.Facts["nobody.cold"] = $"{Nights(w)}"; w.Facts["nobody.nights"] = $"{Nights(w)}"; } yield return Waits(100, k => n.Rise = float.Lerp(high, cold ? -.10f : 0, Easing.Smooth(k / 100f)));
        for (int i = 0; i < 4; i++) { var f = Foot(4 - i); w.Cue("foot-wet", At(f.X, f.Y, f.Z), .9f - .1f * i); yield return Waits(cold ? 24 : 42); } w.Cue("cloth", At(Door.X, Door.Y, Door.Z), .7f); yield return Waits(50, k => n.Part = 1 - Easing.Smooth(k / 50f)); if (cold) n.Dark = 1;
    }

    /// <summary>One has looked. There is nothing to see, only prints that end at the water, and then it is over.</summary>
    private static IEnumerable<Func<bool>> Caught(ProjectGame w, Now n)
    {
        n.Must = n.Asks = false; w.Speak("", 0); yield return Waits(50); Says(w, n, Little, "“It looks,” says a small voice."); yield return Waits(150); foreach (var part in Leave(w, n, true)) yield return part; w.Cue("breath", At(0, 1.9f, 1.0f), .7f); yield return Waits(60); w.Tell("The water is cold. Nobody has been here.", 260);
    }

    /// <summary>When it is not their night, or not night yet.</summary>
    private static void Sleeps(ProjectGame w, Now n)
    {
        n.Shuts = false; n.Quiet = true; if (Cold_(w)) { w.Tell("In this water one does not close one's eyes.", 200); return; }
        if (Theirs(w)) { w.Hour = 20.4f; w.Hush(); w.Tell("You have slept in the hot water. It is dark outside, and somebody has lit the lantern.", 300); return; }
        w.Hour = (w.Hour + 2) % 24; w.Hush(); w.Tell("You hear the water, and yourself. Nobody comes.", 240);
    }

    // ---------------------------------------------------------------- the hands

    private static readonly (Mantis.Game.PlayerButtons Press, string Text, string Does)[] Sayings = [(Interact, "[look] “Nobody.”", "nobody"), (Reload | Inventory, "[scroll] “A hunter.”", "name"), (Use, "[charm] Say nothing", "silent")];
    public static bool Asks(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Asks;
    public static (string Do, string Then)[]? Choices(ProjectGame w) => Asks(w) ? [.. Sayings.Select(s => (s.Text, ""))] : null;
    /// <summary>What the hands press while one is asked.</summary>
    public static bool Hands(ProjectGame w, Mantis.Game.PlayerCommand input)
    {
        if (!Asks(w)) return false; var n = Of(w); if (++n.Heard < 45) return true; foreach (var (press, _, does) in Sayings) if ((input.Pressed & press) != 0) { n.Said = does; break; } return true;
    }

    /// <summary>What to do here now, in one plain line, and where. Tale puts it on the screen. Null when there is nothing to do here at the moment.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Fact("nobody.end") == "peg" || Tale.Quiet.Here(w)) return null; Games.TryGetValue(w, out var n); var water = At(0, F + .08f, .30f);
        if (n is { Asks: true }) return ("[look] Answer: nobody", water); if (n is { Sits: true } && Theirs(w) && Night(w) && !Cold_(w)) return n.Shuts ? ("Keep your eyes closed", water) : ("[look] Close your eyes", At(.05f, F + .42f, 1.4f));
        if (Cold_(w)) return null; /* In the cold water no time passes. By noon it is hot again. */
        if (n is { Sits: true }) return ("[look] Close your eyes and let the time pass", At(.05f, F + .42f, 1.4f));
        if (w.Fact("nobody.board") == "") return ("[look] Read the board beside the door", At(Board.X, Board.Y, Board.Z));
        if (w.Fact("nobody.nights") == "") return ("[look] Get into the hot water", water);
        return !Theirs(w) ? ("[look] Get into the water and let the day pass", water) : ("[look] Get into the hot water", water);
    }
    private static readonly Vector3 Board = new(3.05f, 1.42f, 4.35f), Blade_ = new(1.30f, F + .10f, .52f), Pegs = new(-Half + .12f, 1.62f, .55f), Mine = new(-Half + .12f, 1.66f, 1.62f), Row = new(0, .26f, 2.74f);
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!There(w) || Exact.Far(w.Hunter.Feet, Middle) > 14 || !Games.TryGetValue(w, out var n) || n.Then != null || n.Asks) yield break;
        if (n.Sits)
        {
            if (n.Shuts) { if (n.Lid >= 1) yield return new("nobody.open", w.Hunter.Eyes + Exact.Scale(w.Hunter.Sight, 1), "Open your eyes", x => Of(x).Shuts = false) { Reach = 3 }; yield break; }
            if (n.Must || n.Lid > 0) yield break; if (n.Quiet || n.Does != null) yield return new("nobody.close", At(.05f, F + .42f, 1.4f), "Close your eyes", x => Of(x).Shuts = true) { Reach = 5 };
            yield return new("nobody.out", At(Blade_.X, Blade_.Y, Blade_.Z), "Take the blade and get out", x =>
            {
                var now = Of(x); if (now.Does != null && now.Steps > 0 && !Cold_(x)) { x.Facts["nobody.cold"] = $"{Nights(x)}"; x.Facts["nobody.nights"] = $"{Nights(x)}"; now.Dark = 1; } now.Does = null; now.Part = 0;
                Blink(now, () => { Up(x, now); now.Rise = now.Rise < 0 ? now.Rise : 0; x.Cue("splash", At(0, F, .2f), .5f); if (x.Fact("nobody.turned") == "1") { x.Facts["nobody.turned"] = "2"; x.Tell("Your sandals have been turned round. They point to the road.", 270); } });
            }) { Reach = 4 }; yield break;
        }
        yield return new("nobody.board", At(Board.X, Board.Y, Board.Z), "Read the board", x => { x.Facts["nobody.board"] = "1"; x.Tell(Theirs(x) ? "“On odd nights for whoever comes. On even nights for nobody. Nobody looks.” A small tag hangs under it: even." : "“On odd nights for whoever comes. On even nights for nobody. Nobody looks.” A small tag hangs under it: odd.", 330); }) { Reach = 2.8f };
        if (Theirs(w) && !Cold_(w)) yield return new("nobody.row", At(Row.X, Row.Y, Row.Z), "Look at the sandals", x => { bool first = x.Fact("nobody.row") == ""; x.Facts["nobody.row"] = "1"; if (first) x.Tell("Seven pairs. The snow before them is untouched.", 260); else { x.Facts["nobody.toes"] = "1"; x.Tell("Each has two straps, and in each sole three toes have left their print.", 290); } }) { Reach = 2.6f };
        var mine = At(Mine.X, Mine.Y, Mine.Z); if (w.Fact("nobody.end") == "peg") yield return new("nobody.mine", mine, "Look at the last peg", x => x.Tell("The tag is new. It says: Nobody. It hangs exactly at the height of your hand.", 290)) { Reach = 2.1f };
        yield return new("nobody.pegs", At(Pegs.X, Pegs.Y, Pegs.Z), "Look at the pegs", x => x.Tell(x.Fact("nobody.end") == "peg" ? "Seven names that one cannot say, and one that everybody can." : "One hangs as low as a knee, and one right under the roof. The last peg has no tag.", 290)) { Reach = 2.1f };
        if (w.Rival == null && w.Running?.Asks(w) != true) yield return new("nobody.in", At(0, F + .08f, .30f), Cold_(w) ? "Get into the cold water" : "Lay down the blade and get in", x => { var now = Of(x); now.Quiet = true; Blink(now, () => { Down(x, now); x.Cue("splash", At(0, F, -.4f), .6f); if (Cold_(x)) x.Tell("It is as cold as the snow outside.", 200); }); }) { Reach = 2.5f };
    }

    // ---------------------------------------------------------------- what cannot be walked through

    public static void Solids(Plan plan)
    {
        Vector4 none = new(1, 1, 1, 0); void Box(float x, float z, float wide, float deep, float from, float to) => plan.Box(At(x, from, z), new(wide, to - from, deep), Turn, none);
        Box(0, -Deep, 2 * Half + .2f, .16f, -.6f, Wall + .5f); foreach (int s in (int[])[-1, 1]) Box(s * Half, 0, .16f, 2 * Deep + .16f, -.6f, Wall + .3f);
        Box(0, (Deep + BathNear) / 2, 2 * Half, Deep - BathNear, -.6f, F); foreach (int s in (int[])[-1, 1]) Box(s * (Half + BathX) / 2, (BathNear - Deep) / 2, Half - BathX, Deep + BathNear, -.6f, F); Box(0, 2.78f, 4.9f, .86f, -.5f, .24f);
        // Nobody walks into the water with shoes on.
        Box(0, (BathNear + BathFar) / 2 - .05f, 2 * BathX, BathNear - BathFar, -.6f, F + .95f); plan.Post(On(Board.X - .45f, Board.Z), .09f, 2); plan.Post(On(Board.X + .45f, Board.Z), .09f, 2); Box(2.35f, 1.35f, .8f, .9f, F, F + .6f);
    }

    // ---------------------------------------------------------------- how it is made

    private static readonly Look Grey = new("cedar", new Wear(.62f, .62f, .10f) { Uneven = 1, Tint = new(.60f, .54f, .48f, .85f) }), Within = new("hinoki", new Wear(.35f, .4f, .06f) { Uneven = .9f, Tint = new(.62f, .47f, .34f, 1) }), Rim = new("hinoki", new Wear(.15f, .5f) { Tint = new(.98f, .80f, .58f, 1) }),
        Wet = new("floor", new Wear(.15f, .5f, 0, .5f) { Tint = new(.95f, .76f, .58f, 1) }), Cloth = new("canvas", new Wear(.22f, .1f) { Both = true, Uneven = .7f, Tint = new(.50f, .045f, .026f, .35f), Thin = new(.46f, .040f, .018f) }), Ink = new("ash", default) { Plain = new(new(.018f, .012f, .010f, 1), 0, .9f) }, White = new("ash", default) { Plain = new(new(.62f, .58f, .50f, 1), 0, .95f) },
        Damp = new("ash", default) { Plain = new(new(.030f, .021f, .014f, 1), 0, .07f) }, Dent = new("ash", default) { Plain = new(new(.10f, .072f, .042f, 1), 0, .95f) };

    private static void Build(Maker m, Maker fine)
    {
        // Eight posts on stones, and boards that have gone grey outside and brown inside.
        foreach (float x in (float[])[-Half, Half]) foreach (float z in (float[])[-Deep, .1f, Deep]) { m.Timber(Grey, L(x, z, -.15f), new(x, Wall, z), .17f, .17f, Vector3.UnitX, null, .005f, default, .012f); m.Slab(Looks.Field, L(x, z, .02f), new(.46f, .28f, .46f), x * z, new(.75f), 4, null, 18); }
        foreach (int s in (int[])[-1, 1]) { m.Timber(Grey, new(s * Half, Wall + .06f, -Deep - .45f), new(s * Half, Wall + .06f, Deep + .75f), .20f, .16f, Vector3.UnitY, null, .005f); m.Timber(Grey, new(-Half - .5f, Wall - .06f, s * Deep), new(Half + .5f, Wall - .06f, s * Deep), .22f, .17f, Vector3.UnitY, null, .006f); }
        void Boards(Vector3 a, Vector3 b, Vector3 out_, Func<float, float> top, int seed) { float l = Vector3.Distance(a, b); int many = (int)(l / .215f); var along = Vector3.Normalize(b - a); for (int i = 0; i < many; i++) { var p = Vector3.Lerp(a, b, (i + .5f) / many); float foot = On(p.X, p.Z).Y - Middle.Y - .06f, t = top((i + .5f) / many); m.Timber(Grey, p with { Y = foot + .05f * Dice(i + seed) } + out_ * .012f, p with { Y = t } + out_ * .012f, l / many * .985f, .026f, along, new Vector3(.75f + .45f * Dice(i + seed, 1)), .003f); m.Timber(Within, p with { Y = F - .05f } - out_ * .016f, p with { Y = t } - out_ * .016f, l / many * .99f, .022f, along, new Vector3(.70f + .35f * Dice(i + seed, 2)), .002f); } }
        Boards(new(-Half, 0, -Deep), new(Half, 0, -Deep), -Vector3.UnitZ, _ => Wall, 0); foreach (int s in (int[])[-1, 1]) { Boards(new(s * Half, 0, -Deep), new(s * Half, 0, Deep), new(s, 0, 0), _ => Wall, 60 + 40 * s); for (int i = 0; i < 20; i++) { float z = -Deep + (i + .5f) * 2 * Deep / 20; m.Timber(Grey, new(s * (Half + .01f), Wall + .1f, z), new(s * (Half + .01f), Roof(z) - .16f, z), .222f, .028f, Vector3.UnitZ, new Vector3(.7f + .4f * Dice(i + s * 9 + 200)), .003f); } }
        foreach (int s in (int[])[-1, 1]) foreach (float y in (float[])[.95f, 1.95f]) m.Timber(Within, new(s * (Half - .045f), y, -Deep), new(s * (Half - .045f), y, Deep), .085f, .04f, Vector3.UnitY, null, .003f); m.Timber(Within, new(-Half, 1.95f, -Deep + .045f), new(Half, 1.95f, -Deep + .045f), .085f, .04f, Vector3.UnitY, null, .003f);
        // Tie beams, black from steam, and what carries the ridge.
        foreach (float x in (float[])[-Half, -.98f, .98f, Half]) { m.Timber(Grey, new(x, Wall + .15f, -Deep - .2f), new(x, Wall + .15f, Deep + .2f), .20f, .15f, Vector3.UnitY, new(.7f), .006f, new(0, .05f, 0)); m.Timber(Grey, new(x, Wall + .2f, 0), new(x, Ridge - .2f, 0), .15f, .14f, Vector3.UnitX, new(.7f), .004f); }
        m.Timber(Grey, new(-Wing + .1f, Ridge - .17f, 0), new(Wing - .1f, Ridge - .17f, 0), .16f, .14f, Vector3.UnitY, null, .005f); foreach (int s in (int[])[-1, 1]) m.Timber(Grey, new(-Wing + .05f, Roof(Eave - .25f) - .15f, s * (Eave - .25f)), new(Wing - .05f, Roof(Eave - .25f) - .15f, s * (Eave - .25f)), .11f, .10f, Vector3.UnitY, null, .004f);
        for (int i = 0; i < 17; i++) foreach (int s in (int[])[-1, 1]) { float x = -Wing + .08f + i * (2 * Wing - .16f) / 16; m.Timber(Grey, new(x, Roof(.04f) - .09f, s * .04f), new(x, Roof(Eave) - .09f, s * Eave), .08f, .06f, Vector3.UnitY, new(.85f), .002f); }
        for (int row = 0; row < 8; row++) foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 26; i++) { float x = -Wing - .08f + (i + .5f) * (2 * Wing + .16f) / 26, z0 = Eave + .08f - row * .42f, z1 = Max(.02f, z0 - .54f); if (z0 < .25f || row == 7 && Abs(x) < 1.0f) continue; m.Timber(Looks.Shingle, new(x, Roof(z0) - .028f + .010f, s * z0), new(x, Roof(z1) + .006f, s * z1), .272f, .022f, Vector3.UnitX, new Vector3(.58f + .42f * Dice(row * 60 + i + 9 * s, 3)), .0015f); }
        foreach (int s in (int[])[-1, 1]) foreach (int k in (int[])[-1, 1]) m.Timber(Grey, new(s * (Wing + .05f), Ridge + .08f, 0), new(s * (Wing + .05f), Roof(Eave + .14f) - .03f, k * (Eave + .14f)), .22f, .042f, Vector3.UnitY, null, .003f);
        // A small roof over the ridge lets the steam out.
        foreach (int s in (int[])[-1, 1]) { foreach (int k in (int[])[-1, 1]) m.Timber(Grey, new(s * .95f, Ridge - .25f, k * .34f), new(s * .95f, Ridge + .42f, k * .34f), .09f, .09f, null, null, .003f); for (int i = 0; i < 9; i++) m.Timber(Looks.Shingle, new(-1.2f + i * .3f, Ridge + .38f, s * .74f), new(-1.2f + i * .3f, Ridge + .74f, 0), .292f, .024f, Vector3.UnitX, new Vector3(.6f + .4f * Dice(i + s * 20, 4)), .002f); for (int i = 0; i < 4; i++) m.Timber(Grey, new(-.95f, Ridge + .02f + i * .095f, s * .35f), new(.95f, Ridge + .02f + i * .095f, s * .35f), .012f, .075f, Vector3.UnitY, null, .001f); }
        m.Log(Grey, new(-1.4f, Ridge + .78f, 0), new(1.4f, Ridge + .78f, 0), .06f, .055f, default, null, .03f, 9);

        // The floor of the front, worn in the middle, and boards along both sides of the water.
        for (int i = 0; i < 9; i++) { float z = BathNear + .10f + i * .2167f; m.Timber(Wet, new(-Half + .02f, F - .018f, z + .10f), new(Half - .02f, F - .018f, z + .10f), .212f, .036f, Vector3.UnitZ, new Vector3(.82f + .25f * Dice(i, 5)), .0025f); } m.Timber(Grey, new(-Half, F - .09f, Deep + .03f), new(Half, F - .09f, Deep + .03f), .17f, .08f, Vector3.UnitY, null, .005f, default, .01f);
        for (int i = 0; i < 28; i++) { float x = -Half + (i + .5f) * 2 * Half / 28; m.Timber(Grey, L(x, Deep, -.05f), new(x, F - .15f, Deep), .20f, .024f, Vector3.UnitX, new Vector3(.6f + .4f * Dice(i, 6)), .003f); } foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 4; i++) m.Timber(Wet, new(s * (BathX + .15f + i * .2f), F - .018f, -Deep), new(s * (BathX + .15f + i * .2f), F - .018f, BathNear + .1f), .195f, .036f, Vector3.UnitX, new Vector3(.8f + .25f * Dice(i + 9 * s, 7)), .0025f);
        // The bath. Its rim is as smooth as a hand.
        foreach (int s in (int[])[-1, 1]) m.Timber(Rim, new(s * BathX, F + .03f, BathFar - .08f), new(s * BathX, F + .03f, BathNear + .08f), .15f, .16f, Vector3.UnitX, null, .002f, default, .022f); foreach (float z in (float[])[BathFar, BathNear]) m.Timber(Rim, new(-BathX - .07f, F + .032f, z), new(BathX + .07f, F + .032f, z), .15f, .16f, Vector3.UnitZ, null, .002f, default, .022f);
        foreach (var (a, b, into) in ((Vector3, Vector3, Vector3)[])[(new(-BathX, 0, BathNear), new(BathX, 0, BathNear), -Vector3.UnitZ), (new(-BathX, 0, BathFar), new(BathX, 0, BathFar), Vector3.UnitZ), (new(-BathX, 0, BathFar), new(-BathX, 0, BathNear), Vector3.UnitX), (new(BathX, 0, BathFar), new(BathX, 0, BathNear), -Vector3.UnitX)]) m.Timber(Rim, a with { Y = F - .13f } + into * .07f, b with { Y = F - .13f } + into * .07f, .22f, .03f, Vector3.UnitY, new(.45f, .42f, .38f), .001f);
        // A split bamboo brings the water through the wall. It never stops.
        m.Bamboo(Looks.Bamboo, new(-1.05f, F + .74f, -Deep - .5f), new(-1.05f, F + .60f, -1.62f), .042f, null, 14); m.Timber(Within, new(-1.05f, F - .02f, -1.80f), new(-1.05f, F + .57f, -1.80f), .05f, .05f, null, null, .002f); m.Lash(Looks.Rope, new(-1.05f, F + .60f, -1.80f), Vector3.UnitX, .045f, .007f, 3);
        fine.Tube(Snow.Ice, [.. Enumerable.Range(0, 12).Select(i => { float t = i / 11f; return new Vector3(-1.05f + .004f * Sin(t * 9), F + .585f - .60f * t * t, -1.615f + .15f * t); })], t => .017f - .006f * t + .002f * Sin(t * 26), new(.10f, 0, 0), 9);

        // The long stone for shoes.
        for (int i = 0; i < 3; i++) m.Slab(Looks.Granite, new(-1.62f + i * 1.63f, .12f, 2.78f), new(1.60f, .26f, .82f), .01f * (i - 1), new(.82f), 7, p => .05f * Exp(-p.X * p.X * 4), 26);
        // Buckets, stools, a heap of folded towels, and a ladle that lies where somebody has put it down.
        void Bucket(float x, float z, float up, float lean = 0) => Put(m, new(x, F + up, z), x * 7, q => Tub(q, .15f, .17f), lean); for (int row = 0; row < 3; row++) for (int k = 0; k < 3 - row; k++) Bucket(2.62f, 1.05f + (k + row * .5f) * .325f, .0f + row * .172f); Bucket(2.18f, 1.72f, 0);
        foreach (float z in (float[])[.92f, 1.32f]) { m.Timber(Rim, new(2.02f, F + .20f, z), new(2.32f, F + .20f, z), .20f, .026f, Vector3.UnitZ, null, .001f, default, .006f); foreach (int s in (int[])[-1, 1]) m.Timber(Rim, new(2.17f + s * .11f, F, z), new(2.17f + s * .11f, F + .19f, z), .18f, .022f, Vector3.UnitZ, null, .001f); } Put(fine, new(1.75f, F + .115f, .32f), .9f, Ladle);
        Wall_(m, fine); Sign(m, fine); Snow.Icicles(fine, new(-Wing, Roof(Eave) - .06f, Eave + .06f), new(Wing, Roof(Eave) - .06f, Eave + .06f), .42f, 61); Snow.Icicles(fine, new(-Wing, Roof(Eave) - .06f, -Eave - .06f), new(Wing, Roof(Eave) - .06f, -Eave - .06f), .8f, 62);
    }

    /// <summary>How high each peg is, and where on the wall. One guest is as tall as the roof, and one has to have it at its knee.</summary>
    private static readonly (float Z, float Y)[] Hooks = [(-1.72f, 1.62f), (-1.22f, 2.42f), (-.72f, 1.50f), (-.24f, .92f), (.22f, 1.74f), (.68f, 1.56f), (1.14f, 1.38f), (1.62f, 1.66f)];
    private static void Wall_(Maker m, Maker fine)
    {
        for (int i = 0; i < Hooks.Length; i++)
        {
            var (z, y) = Hooks[i]; float x = -Half + .035f; m.Log(Rim, new(x, y, z), new(x + .115f, y + .022f, z), .013f, .011f, default, i == 7 ? new(1.25f, 1.2f, 1.1f) : null, .02f, 10); if (i == 7) continue; Tag(m, fine, z, y, q => Brushed.Scrawl(q, new(x + .030f, y + .235f, z + .026f), new(0, 0, -.052f), new(0, -.050f, 0), 300 + i * 7, 2, .13f));
            // A towel for each. The ones of the tall guest and of the small one are cut to their size.
            float wide = .30f, l = i switch { 1 => 1.05f, 3 => .30f, _ => .52f + .14f * Dice(i, 8) }; int kind = i;
            m.Sheet(Linen, (u, v) => { float pinch = .22f + .78f * Smooth(0, .30f, v), side = (u - .5f) * wide * pinch; return new(x + .040f + .040f * Smooth(0, .12f, v) + .016f * Sin(u * 10 + kind) * Smooth(0, .2f, v) + .008f * Sin(u * 23 + v * 3), y + .015f - v * l - .03f * Abs(u - .5f) * (1 - v), z + side); }, 24, 26, Vector3.UnitX, (u, v) => new(u * wide, v * l), (u, v) => { bool ink = (kind % 3) switch { 0 => v is > .80f and < .86f or > .90f and < .93f, 1 => v > .6f && (int)(u * 9) % 2 == 0, _ => v > .74f }; return new((ink ? new Vector3(.06f, .11f, .27f) : new Vector3(.92f, .90f, .84f)) * (1 - .12f * v), 1); });
        }
    }
    private static readonly Look Linen = new("canvas", new Wear(.12f, .1f) { Both = true, Uneven = .5f, Tint = new(.80f, .77f, .70f, .35f), Thin = new(.30f, .28f, .24f) }, 1.3f);
    private static void Tag(Maker m, Maker fine, float z, float y, Action<Maker> write) { float x = -Half + .042f; m.Timber(Rim, new(x, y + .10f, z), new(x, y + .27f, z), .080f, .014f, Vector3.UnitZ, null, .0008f, default, .004f); fine.Log(Looks.Iron, new(x, y + .252f, z), new(x + .014f, y + .252f, z), .004f, .005f, default, null, 0, 6); write(fine); }
    private static readonly House New = new("pass-nobody-tag", (m, fine, _) => { var (z, y) = Hooks[7]; m.Timber(Rim, new(-Half + .042f, y + .10f, z), new(-Half + .042f, y + .27f, z), .080f, .014f, Vector3.UnitZ, new(1.35f, 1.28f, 1.15f), .0008f, default, .004f); fine.Log(Looks.Steel, new(-Half + .042f, y + .255f, z), new(-Half + .056f, y + .255f, z), .004f, .005f, default, null, 0, 6); Brushed.Write(fine, "無人", new(-Half + .0655f - .015f, y + .240f, z + .030f), new(0, 0, -.060f), new(0, -.060f, 0), .13f, Ink); }, .5f);

    /// <summary>The board beside the way: whose bath it is, and when.</summary>
    private static void Sign(Maker m, Maker fine)
    {
        float x = Board.X, z = Board.Z; foreach (int s in (int[])[-1, 1]) m.Timber(Grey, L(x + s * .45f, z, -.2f), L(x + s * .45f, z, 1.98f), .085f, .085f, null, null, .004f); float g = L(x, z).Y; m.Timber(Grey, new(x - .62f, g + 1.90f, z), new(x + .62f, g + 1.90f, z), .08f, .07f, Vector3.UnitY, null, .003f);
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 5; i++) m.Timber(Looks.Shingle, new(x - .56f + i * .28f, g + 1.96f, z + s * .26f), new(x - .56f + i * .28f, g + 2.13f, z), .272f, .02f, Vector3.UnitX, new Vector3(.65f + .3f * Dice(i + s * 9, 9)), .001f); m.Timber(Within, new(x, g + .98f, z), new(x, g + 1.80f, z), .84f, .035f, Vector3.UnitX, new(1.35f, 1.35f, 1.35f), .003f, default, .008f);
        Brushed.Write(m, "無人湯", new(x + .13f, g + 1.755f, z + .0195f), new(.215f, 0, 0), new(0, -.215f, 0), .12f, Ink); for (int i = 0; i < 3; i++) Brushed.Scrawl(fine, new(x + .02f - i * .125f, g + 1.72f, z + .0195f), new(.082f, 0, 0), new(0, -.082f, 0), 340 + i * 11, 6 - i, .11f);
    }
    /// <summary>The tag below the board. On one side it says even, and on the other odd.</summary>
    private static readonly House Turns = new("pass-nobody-turns", (m, fine, _) => { m.Timber(Rim, new(0, -.24f, 0), new(0, -.05f, 0), .125f, .016f, Vector3.UnitX, new(1.1f), .001f, default, .004f); foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Rope, .0028f, new(s * .04f, -.055f, 0), new(s * .045f, .02f, 0)); Brushed.Write(fine, "二", new(-.05f, -.09f, .0095f), new(.10f, 0, 0), new(0, -.10f, 0), .14f, Ink); Brushed.Write(fine, "一", new(.05f, -.09f, -.0095f), new(-.10f, 0, 0), new(0, -.10f, 0), .14f, Ink); }, .4f);

    /// <summary>One panel of the curtain, from its rod down. On the middle three stands a sign.</summary>
    private const int Panels = 5; private const float PanelWide = (2 * Half - .5f) / Panels, PanelLong = .86f;
    private static House Panel(int i) => new("pass-nobody-panel" + i, (m, _, _) =>
    {
        const float w = PanelWide - .02f; Vector3 Hang(float u, float v) => new((u - .5f) * w * (1 - .05f * v), .02f - v * PanelLong, .028f * Sin(u * 7.5f + i * 1.9f) * (.2f + .8f * v) + .010f * Sin(u * 17 + i) * v);
        m.Sheet(Cloth, Hang, 26, 18, Vector3.UnitZ, (u, v) => new(u * w, v * PanelLong), (u, v) => new(new Vector3(1.05f, 1, 1) * (.85f + .25f * v) * (1 - .25f * Smooth(.92f, 1, v)), 1)); if (i is > 0 and < 4) { var ink = new Maker(); Brushed.Write(ink, "無人湯"[3 - i].ToString(), new(-.29f, -.12f, .006f), new(.58f, 0, 0), new(0, -.58f, 0), .10f, White); m.Join(Bent(ink, Hang), Matrix4x4.Identity); }
    }, 1) { Throws = true };
    /// <summary>What is painted on cloth lies in its folds.</summary>
    private static Maker Bent(Maker ink, Func<float, float, Vector3> hang) { const float w = PanelWide - .02f; return ink.Bend(p => { float v = Math.Clamp((.02f - p.Y) / PanelLong, 0, 1), u = Math.Clamp(p.X / (w * (1 - .05f * v)) + .5f, 0, 1); return p with { Z = hang(u, v).Z + .005f }; }); }
    private static readonly House[] Curtain = [.. Enumerable.Range(0, Panels).Select(Panel)];

    /// <summary>A sandal for three toes: two straps, and three dents. It points along X.</summary>
    private static void Three(Maker m, float l, int seed)
    {
        float W(float u) => l * .215f * (.80f + .34f * Smooth(.35f, .85f, u)) * Pow(Max(0, 1 - Pow(Abs(u * 2 - 1), 6)), .4f); m.Sheet(Looks.Straw, (u, v) => { float x = (u - .5f) * l, side = v * 2 - 1, dent = 0; for (int k = -1; k <= 1; k++) dent += Exp(-(Pow((u - .84f + .03f * Abs(k)) / .055f, 2) + Pow((side - k * .56f) / .17f, 2))); return new(x, .016f + .004f * Sin(u * l / .010f * PI) * (1 - Abs(side)) - .010f * Pow(Abs(side), 8) - .010f * dent, side * W(u)); }, 26, 12, Vector3.UnitY, (u, v) => new(v * l * .4f, u * l), (u, v) => { float side = v * 2 - 1, dent = Exp(-Pow((u - .22f) * 6, 2) - side * side); for (int k = -1; k <= 1; k++) dent += 1.6f * Exp(-(Pow((u - .84f + .03f * Abs(k)) / .055f, 2) + Pow((side - k * .56f) / .17f, 2))); return new(new Vector3(.95f, .86f, .70f) * (1 - .42f * Min(1, dent)) * (.85f + .3f * Dice(seed, 10)), 1); });
        m.Tube(Looks.Straw, [.. Enumerable.Range(0, 17).Select(i => { float u = .02f + .96f * (i < 9 ? i / 8f : 2 - i / 8f), s = i < 9 ? 1 : -1; return new Vector3((u - .5f) * l, .010f, s * W(u) * .98f); })], _ => .0075f, new(.85f, .76f, .6f), 4); foreach (int k in (int[])[-1, 1]) m.Cord(Looks.Red, .0045f, new Vector3(l * .30f, .018f, k * l * .062f), new Vector3(l * .14f, .055f * l / .25f, k * l * .11f), new Vector3(-l * .10f, .036f * l / .25f, k * l * .19f), new Vector3(-l * .18f, .012f, k * l * .19f));
    }
    /// <summary>Seven pairs, set down by seven who take care with small things.</summary>
    private static readonly House Rows = new("pass-nobody-row", (m, _, _) => { float[] sizes = [.27f, .31f, .25f, .52f, .12f, .29f, .24f]; float x = -2.02f; for (int i = 0; i < 7; i++) { float l = sizes[i], w = l * .52f; x += w + .055f; for (int s = -1; s <= 1; s += 2) Put(m, new(x + s * l * .245f, .247f, 2.74f + .02f * (Dice(i, 11) - .5f)), PI / 2 + .05f * (Dice(i * 2 + s, 12) - .5f), q => Three(q, l, i)); x += w + .055f; } }, 2.6f) { Casts = 0b0001 };
    /// <summary>Yours. Whoever goes in puts them down as they come, and afterwards they point to the road.</summary>
    private static readonly House Yours = new("pass-nobody-yours", (m, _, _) => { foreach (int s in (int[])[-1, 1]) Put(m, new(s * .075f, 0, 0), PI / 2, q => Sandal(q, .27f)); }, .4f) { Casts = 0b0001 };

    /// <summary>A wet print of three toes, as long as a hand and a half.</summary>
    private static readonly House Print = new("pass-nobody-print", (m, _, _) => { void Blot(float x, float z, float a, float b, int seed) => m.Sheet(Damp, (u, v) => { float t = u * Tau, r = v * (1 + .10f * Maker.Wave(Cos(t) * 2 + seed, Sin(t) * 2, 2620)); return new(x + Cos(t) * r * a, .0016f * (1 - v * v), z + Sin(t) * r * b); }, 18, 3, Vector3.UnitY, (u, v) => new(u, v)); Blot(0, -.015f, .064f, .070f, 1); Blot(.004f, .060f, .040f, .070f, 3); Blot(0, .120f, .043f, .050f, 2); for (int k = -1; k <= 1; k++) Blot(k * .060f, -.112f + .020f * Abs(k), .027f, .034f, 5 + k); }, .3f) { Throws = false };
    private static readonly Vector3 Front_ = new(1.9f, 2.25f, Deep + 1.0f);
    private static House Big(string id, Look paper) => new(id, (m, _, _) => Dress.Lantern(m, default, .28f, paper, .64f), 1) { Throws = false };
    private static readonly House Large = Big("pass-nobody-front", Looks.Lit), Pale = Big("pass-nobody-front-out", Looks.Pane);
    private static readonly House Paper = new("pass-nobody-lamp", (m, _, _) => Dress.Lantern(m, default, .15f, Looks.Lit, .30f), 1), Out = new("pass-nobody-lamp-out", (m, _, _) => Dress.Lantern(m, default, .15f, Looks.Pane, .30f), 1), Shelf = new("pass-nobody-shelf", (m, _, _) => { m.Slab(Looks.Damp, new(0, .035f, 0), new(1.04f, .020f, .30f), 0); foreach (float x in (float[])[-.36f, .36f]) m.Slab(Looks.Damp, new(x, .013f, 0), new(.06f, .030f, .28f), 0); }, 1);

    private static readonly Lazy<(House Hut, Mesh Snow, Mesh Water)> Made = new(() =>
    {
        // The heat of the vent keeps the top of the roof free, and what lies below it is heavy.
        var snow = new Snow { At = Matrix4x4.CreateRotationY(Turn) }; foreach (int s in (int[])[-1, 1]) snow.Load(-Wing - .2f, Wing + .2f, s < 0 ? -Eave - .1f : .10f, s < 0 ? -.10f : Eave + .1f, (_, z) => Roof(z) + .015f, .42f, 2630 + (uint)(s + 1), (x, z) => Smooth(.55f, 1.35f, Sqrt(Pow(Max(0, Abs(x) - .9f), 2) + z * z) + .25f * Maker.Wave(x * 2, z * 2, 2632)));
        snow.Load(Board.X - .68f, Board.X + .68f, Board.Z - .27f, Board.Z + .27f, (_, z) => L(Board.X, Board.Z).Y + 2.15f - .62f * Abs(z), .15f, 2634, null, .16f);
        // Nobody has walked here. Only along the warm stones it has gone.
        snow.Sheet(150, 160, (u, v) => { var (x, z) = (float.Lerp(-8, 8, u), float.Lerp(-6.5f, 9.5f, v)); float rim = Smooth(0, .16f, Min(u, 1 - u)) * Smooth(0, .16f, Min(v, 1 - v)), left = Left(x, z); return L(x, z, (.17f + .10f * Maker.Wave(x * .6f, z * .6f, 2636) + .030f * Maker.Wave(x * 2.3f, z * 2.3f, 2637) + .13f * Exp(-Pow((Walls(x, z) - 1.35f) / .5f, 2))) * rim * left - .08f * (1 - rim) - .10f * (1 - left)); }, (u, v) => new(.6f * (1 - Left(float.Lerp(-8, 8, u), float.Lerp(-6.5f, 9.5f, v))), 0, 0, 1), (u, v) => Left(float.Lerp(-8, 8, u), float.Lerp(-6.5f, 9.5f, v)) < .04f);
        var p = new List<Vertex>(); var ix = new List<uint>(); const int nx = 40, nz = 24; var aside = new Vector3(.96f, .28f, 0); for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float u = i / (float)nx, v = j / (float)nz, x = float.Lerp(-BathX, BathX, u), z = float.Lerp(BathFar, BathNear, v), spout = Exp(-(Pow(x + 1.05f, 2) + Pow(z + 1.46f, 2)) * 3.5f); p.Add(new(new(x, 0, z), aside, new(.75f * spout, 1, 0, 1), new(.02f, .03f))); }
        for (uint j = 0; j < nz; j++) for (uint i = 0; i < nx; i++) { uint q = j * (nx + 1) + i, r = q + nx + 1; ix.AddRange([q, r, q + 1, q + 1, r, r + 1]); }
        return (new House("pass-nobody", (m, fine, _) => Build(m, fine), 6) { Plain = 26, Casts = 0b0111 }, snow.Done(.5f), new Mesh([.. p], [.. ix]) { Shading = Snow.Spring });
    });
    /// <summary>Metres from the walls and from the stone before them.</summary>
    private static float Walls(float x, float z) { float D(float cx, float cz, float hx, float hz) => new Vector2(Max(0, Abs(x - cx) - hx), Max(0, Abs(z - cz) - hz)).Length(); return Min(D(0, 0, Half, Deep), D(0, 2.8f, 2.5f, .42f)); }
    private static float Left(float x, float z) => Smooth(.18f, .85f, Walls(x, z) + .16f * Maker.Wave(x * 2.1f, z * 2.1f, 2638));
    public static IEnumerable<Action> Parts() { yield return () => { while (Made.Value.Hut.Ahead()) { } }; yield return () => { foreach (var h in (House[])[.. Curtain, New, Turns, Rows, Yours, Print, Paper, Out, Shelf, Large, Pale]) while (h.Ahead()) { } }; }

    // ---------------------------------------------------------------- the picture

    private static readonly PuffField Steam = new(260, new PuffStyle { Erosion = .55f, Translucency = .75f, Billows = 1.6f, Strokes = 1 });
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!There(w) || !canvas.Sees(Middle, 12, 420)) return; var n = Of(w); var (hut, snow, water) = Made.Value; float far = Vector3.Distance(canvas.Eye, Middle), t = canvas.Time; bool cold = Cold_(w), theirs = Theirs(w) && !cold; float glow = Homestead.Glow(canvas); bool lit = (w.Hour is > 15.8f or < 7.2f) && !cold && n.Dark < 1;
        hut.Draw(canvas, Place); canvas.Scene.Batches.Add(new(snow, [new(Matrix4x4.CreateTranslation(Middle), Vector4.One)]) { StaticTransforms = true, Id = "pass-nobody-snow", Passes = RenderPass.Color, Layers = Shades.Fine });
        // And one outside, large enough to be seen from the road.
        if (far < 330) (lit ? Large : Pale).Draw(canvas, Matrix4x4.CreateRotationZ(.05f * Sin(t * .9f)) * Matrix4x4.CreateTranslation(Front_) * Place, RenderPass.Color, moves: true);
        // Behind the curtain a lamp hangs that nobody lights.
        var lamp = At(-1.45f, 2.60f, .95f); float sway = .03f * Sin(t * 1.1f), strong = Math.Clamp(glow * 1.6f, .30f, 1); if (far < 120) (lit ? Paper : Out).Draw(canvas, Matrix4x4.CreateTranslation(0, -.5f, 0) * Matrix4x4.CreateRotationZ(sway) * Matrix4x4.CreateTranslation(lamp + new Vector3(0, .5f, 0)), RenderPass.Color, true, 0, lit ? glow * .5f : 1);
        if (lit) canvas.Lights.Add(LocalLight.Point(lamp, new Vector3(1, .56f, .24f) * 1.9f * strong * (1 + .04f * Sin(t * 9) + .03f * Sin(t * 21)), 9, far < 16) with { Scatter = .25f, Falloff = 1.2f });
        if (lit) canvas.Lights.Add(LocalLight.Point(At(0, 1.7f, Deep + 1.5f), new Vector3(1, .54f, .20f) * 3.4f * strong, 16, false) with { Scatter = .08f, Falloff = 1.4f, Specular = .2f });
        float part = float.Lerp(n.PartBefore, n.Part, canvas.Blend); if (far < 160) for (int i = 0; i < Panels; i++)
        {
            float x = -Half + .25f + (i + .5f) * PanelWide, blows = .05f * Sin(t * .9f + i * .7f) + .03f * Sin(t * 2.3f + i * 1.9f), opens = part * Exp(-Pow((x - .25f) / .75f, 2)); Curtain[i].Draw(canvas, Matrix4x4.CreateRotationX(-blows - 1.05f * opens) * Matrix4x4.CreateRotationY(opens * .35f * MathF.Sign(x - .25f)) * Matrix4x4.CreateTranslation(x, 2.56f, Deep + .12f) * Place, moves: true);
        }
        if (far > 70) { Steams(canvas, w, n, cold); return; } float rise = float.Lerp(n.RiseBefore, n.Rise, canvas.Blend);
        canvas.Scene.Batches.Add(new(water, [new(Matrix4x4.CreateTranslation(0, Level + rise - (cold ? .03f : 0), 0) * Place, new Vector4(1, 1, 1, cold ? .15f : 1))]) { StaticTransforms = rise == n.Rise, Id = "pass-nobody-water", Passes = RenderPass.Color, Layers = Shades.Fine });
        if (far < 30) Turns.Draw(canvas, Matrix4x4.CreateRotationY(Theirs(w) ? 0 : PI) * Matrix4x4.CreateRotationZ(.05f * Sin(t * 1.4f)) * Matrix4x4.CreateTranslation(L(Board.X, Board.Z, .96f)) * Place, RenderPass.Color, true);
        if (theirs) Rows.Draw(canvas, Place); if (w.Fact("nobody.end") == "peg") New.Draw(canvas, Place, RenderPass.Color);
        if (n.Sits || w.Fact("nobody.turned") == "1") Yours.Draw(canvas, Matrix4x4.CreateRotationY(w.Fact("nobody.turned") == "1" ? PI : 0) * Matrix4x4.CreateTranslation(2.28f, .247f, 2.62f) * Place);
        if (far < 18) { for (int i = 0; i < n.Steps; i++) { var f = Foot(i); Print.Draw(canvas, Matrix4x4.CreateScale(1.05f, 1, 1.05f) * Matrix4x4.CreateRotationY(i % 2 == 0 ? .10f : -.10f) * Matrix4x4.CreateTranslation(f) * Place, RenderPass.Color); } for (int i = 0; i < n.Small; i++) { var f = Hop(i); Print.Draw(canvas, Matrix4x4.CreateScale(.40f, 1, .40f) * Matrix4x4.CreateRotationY(.3f * Sin(i * 2.1f)) * Matrix4x4.CreateTranslation(f) * Place, RenderPass.Color); } }
        if (n.Sits) { var on = Matrix4x4.CreateRotationY(.06f) * Matrix4x4.CreateTranslation(Blade_.X, F, Blade_.Z) * Place; Shelf.Draw(canvas, on); var lies = Matrix4x4.CreateRotationX(PI / 2) * Matrix4x4.CreateRotationY(PI / 2 + .06f) * Matrix4x4.CreateTranslation(Blade_.X + .1f, F + .062f, Blade_.Z) * Place; foreach (var (name, mesh) in Blade.Kit.Scabbard.Concat(Blade.Kit.Katana.Where(k => k.Name != "steel"))) canvas.Scene.Batches.Add(new(mesh, [new(lies, Vector4.Zero)]) { Id = "nobody-blade-" + name }); }
        Steams(canvas, w, n, cold);
    }

    /// <summary>The steam over the water, and the white column over the roof by which one finds the house. Where each puff is follows from the time alone.</summary>
    private static void Steams(Canvas canvas, ProjectGame w, Now n, bool cold)
    {
        if (cold) return; Steam.Clear(); float time = canvas.Time, far = Vector3.Distance(canvas.Eye, Middle); var pale = new Vector3(.62f, .66f, .70f);
        void Rise(Vector3 from, float life, float high, float a_, float b_, float cover, Vector3 blow, int own)
        {
            float clock = time / life + Dice(own * 7 + 1, 13); int turn = (int)Floor(clock); float age = clock - turn, a = Dice(own * 31 + turn * 17, 14), b = Dice(own * 37 + turn * 13, 15); var p = from + new Vector3(a - .5f, 0, b - .5f) * (.5f * a_ + age * b_ * .5f) + new Vector3(0, high * (1 - Pow(1 - age, 1.6f)), 0) + blow * (age * age * life);
            float size = float.Lerp(a_, b_, Pow(age, .7f)), seen = cover * Easing.Smooth(age * 5) * Easing.Smooth((1 - age) * 1.7f) * Easing.Smooth((Vector3.Distance(p, canvas.Eye) - size * .5f) / 1.2f); if (seen > .01f) Steam.Add(new Puff(p, size, pale, seen, a, 0, .25f + .75f * age, time - age * life, size * (1 + .5f * age)));
        }
        var wind = new Vector3(.16f, 0, .06f); if (far < 45) for (int i = 0; i < 64; i++) { float x = float.Lerp(-BathX, BathX, Dice(i, 16)), z = float.Lerp(BathFar + .2f, BathNear - .1f, Dice(i, 17)); if (n.Sits && z < -.9f) z += .9f; Rise(At(x, Level, z), 5 + 3 * Dice(i, 18), .7f + 1.4f * Dice(i, 19), .30f, .95f, n.Sits ? .10f : .16f, Vector3.Zero, i); }
        for (int i = 0; i < 54; i++) Rise(At(1.7f * (Dice(i, 20) - .5f), Ridge + .30f, (i % 2 * 2 - 1) * .5f), 10 + 5 * Dice(i, 21), 6 + 4 * Dice(i, 22), .6f, 4.4f, .60f, wind * 2.2f, i + 400);
        if (Steam.Count > 0) Steam.Draw(canvas.Scene);
    }
}
