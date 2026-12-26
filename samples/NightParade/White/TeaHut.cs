using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Homes.Things;

namespace MantisProject.White;

/// <summary>
/// The tea hut. Its host has kept the water hot since the last parade, for a guest who was to come that night. Two cups stand ready, and the one with the chip is yours, for you sit as your
/// teacher sat. Behind the hut lie fifty-eight camellias under a window, and a stone that two feet have worn hollow.
/// Points are metres in the hut: X along its front, Z out toward the road, from the middle of its room. Up counts from the ground there.
/// Facts: tea.met, tea.wind when one has been behind the hut, tea.told when the host knows it, tea.cups counts, and tea.end is "drunk" or "alone".
/// </summary>
internal static class TeaHut
{
    private static readonly Vector3 Middle = Ground.On(new(-777.2f, 0, 611.2f)); private const float Turn = PI + .20f;
    private static readonly Matrix4x4 Place = Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(Middle); private static readonly (float S, float C) Way = (Sin(Turn), Cos(Turn));
    private static Vector3 At(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), Place); private static Vector3 At(Vector3 p) => Vector3.Transform(p, Place);
    private static Vector3 On(float x, float z, float up = 0) => Ground.On(Middle + new Vector3(x * Way.C + z * Way.S, 0, -x * Way.S + z * Way.C), up);
    private static Vector2 In(Vector3 p) { p -= Middle; return new(p.X * Way.C - p.Z * Way.S, p.X * Way.S + p.Z * Way.C); }
    private static Vector3 L(float x, float z, float up = 0) => new(x, On(x, z).Y - Middle.Y + up, z);
    private static float Dice(int k, uint s = 0) => Maker.Dice(k, 4100 + s); private static float S(float a, float b, float x) => Pass.Snow.Smooth(a, b, x);

    private const float X = 1.42f, Z = 1.42f, F = .46f, Plate = 2.44f, Ceiling = 2.40f, Gate = 7.3f;
    private static readonly Vector3 Seat = new(.98f, F - .02f, .02f), Host = new(-.98f, F, -.02f), Fire = new(-.20f, F, -.20f), Mine = new(.44f, F, .04f), His = new(-.50f, F, .34f), Vase = new(.24f, F + .98f, -1.80f), Window = new(-.82f, F + .86f, -Z), Door = new(.75f, F + .34f, Z + .06f), Tag_ = new(-.72f, 1.18f, Z + .10f), Stone = new(-.82f, 0, -2.42f), Heap = new(-.78f, 0, -1.86f), Basin = new(2.45f, 0, 3.7f), Lamp_ = new(-1.75f, 0, 4.4f);

    /// <summary>How far the moss of its garden reaches. Below 1 is inside.</summary>
    private static float Garden(float x, float z) { float a = Atan2(z - 2.3f, x), n = Sqrt(Pow(x / 4.7f, 2) + Pow((z - 2.3f) / 5.3f, 2)); return n + .05f * Maker.Wave(Cos(a) * 2, Sin(a) * 2, 4180) + .030f * Maker.Wave(x * 1.6f, z * 1.6f, 4181) + .014f * Maker.Wave(x * 5, z * 5, 4182); }
    public static bool Stands(float x, float z, float round) { if (Abs(x - Middle.X) > 14 || Abs(z - Middle.Z) > 14) return false; var p = In(new(x, 0, z)); return Garden(p.X, p.Y) < .97f + round * .19f; }

    // ---------------------------------------------------------------- what one game remembers

    private sealed class Now
    {
        public bool Sits, Asks, Ready, Whisks, Held, Turned, Takes; public float Lid, LidBefore, Slide, SlideBefore, Lift, LiftBefore, Tilt, Spin, SpinBefore, Sip, SipBefore, SipTo, Level = 1; public int Shut, Heard, Drinks, Sat, Left = -1; public string Said = "", Text = ""; public long At; public Action? Then, After; public IEnumerator<Func<bool>>? Does;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; internal static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>For pictures a stage at the hut can end in :seat, :whisk, :bowl, :hold, :drink, :sip, :after or :cold.</summary>
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ =>
    {
        var n = new Now(); bool Is(string what) => Show.Stage?.EndsWith(":" + what, StringComparison.Ordinal) == true || Show.Stage?.Contains(":" + what + "@", StringComparison.Ordinal) == true; if (Show.Stage?.StartsWith("at:-77", StringComparison.Ordinal) != true) return n; if (Is("cold")) { w.Facts["tea.end"] = "drunk"; return n; }
        if (Is("seat") || Is("whisk") || Is("bowl") || Is("hold") || Is("drink") || Is("sip") || Is("after")) { if (Is("after")) w.Facts["tea.end"] = "drunk"; Down(w, n); n.Ready = !Is("whisk"); n.Whisks = Is("whisk"); if (!Is("seat") && !Is("whisk")) n.Slide = n.SlideBefore = 1; if (Is("hold") || Is("drink")) { n.Held = true; n.Lift = n.LiftBefore = 1; } if (Is("drink")) n.Drinks = 60; if (Is("sip")) { n.Takes = true; n.SipTo = n.Sip = n.SipBefore = 1; } } return n;
    });
    private static bool Gone(ProjectGame w) => w.Fact("tea.end") != ""; private static bool Told(ProjectGame w) => w.Fact("tea.told") != ""; private static bool Knows(ProjectGame w) => w.Fact("tea.wind") != "";
    private static bool There(ProjectGame w) => w.Chapter == Chapter.Free;
    public static float Lid(ProjectGame w, float blend) => Games.TryGetValue(w, out var n) ? Easing.Smooth(float.Lerp(n.LidBefore, n.Lid, blend)) : 0;
    public static bool Asks(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Asks;
    public static string Thought(ProjectGame w) => w.Fact("tea.end") == "drunk" ? "We drank it together." : w.Fact("tea.end") == "alone" ? "I left before the tea was drunk." : Told(w) ? "The host knows now who stood there." : Knows(w) ? "Somebody stands behind the wall every year." : w.Fact("tea.met") != "" ? "Mine is the cup with the chip." : "";
    private static void Says(ProjectGame w, Now n, string text, int ticks = 0) { (n.Text, n.At) = (text, w.Tick); w.Speak(text, ticks > 0 ? ticks : 110 + text.Length * 4); }
    public static Vector3? Mouth(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n.Text == text && w.VoiceTicks > 0 ? At(Host + new Vector3(.12f, .74f, 0)) : null;

    private static void Down(ProjectGame w, Now n) { var h = w.Hunter; h.Feet = h.FeetBefore = At(Seat); h.Seated = true; h.Low = .74f; var to = At(Host + new Vector3(0, .62f, -.10f)) - h.Eyes; h.Yaw = h.YawBefore = Math.Atan2(-to.X, -to.Z); h.Pitch = h.PitchBefore = -.10; h.Lamp.Lit = false; (n.Sits, n.Sat, n.Left) = (true, 0, -1); w.Dog.Visit(On(1.5f, 2.9f), On(.75f, 1.4f)); }
    private static void Up(ProjectGame w, Now n) { var h = w.Hunter; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = On(.80f, 2.75f); var to = On(-.2f, 6) - h.Feet; h.Yaw = h.YawBefore = Math.Atan2(-to.X, -to.Z); h.Pitch = h.PitchBefore = 0; n.Sits = n.Held = n.Whisks = n.Asks = n.Ready = n.Turned = n.Takes = false; n.Does = null; n.Lift = n.LiftBefore = n.Slide = n.SlideBefore = n.Tilt = n.Spin = n.SpinBefore = n.Sip = n.SipBefore = n.SipTo = 0; (n.Drinks, n.Level) = (0, 1); w.Dog.Leave(); }
    private static void Blink(Now n, Action then) => (n.Then, n.Shut) = (then, 26);

    public static void Tick(ProjectGame w)
    {
        if (!There(w) || Exact.Far(w.Hunter.Feet, Middle) > 60) return; var h = w.Hunter; var n = Of(w); (n.LidBefore, n.SlideBefore, n.LiftBefore, n.SpinBefore, n.SipBefore) = (n.Lid, n.Slide, n.Lift, n.Spin, n.Sip);
        n.Lid = Math.Clamp(n.Lid + (n.Then != null ? 1 : -1) / 26f, 0, 1); if (n.Then != null && n.Lid >= 1 && --n.Shut <= 0) { var then = n.Then; n.Then = null; then(); }
        // Whoever has told it and goes without drinking leaves the host alone with two cups.
        if (n.Left >= 0 && ++n.Left == 200) { w.Cue("cup", At(His), .8f); w.Facts["tea.end"] = "alone"; } if (n.Left == 330) w.Tell("Behind you the water has stopped singing.", 240);
        if (!n.Sits) return; if (w.Rival != null) { Up(w, n); return; }
        h.Feet = h.FeetBefore = At(Seat); n.Sat++; n.Lift = Math.Clamp(n.Lift + (n.Held ? 1 : -1) / 46f, 0, 1); n.Spin += Math.Clamp((n.Turned ? 1 : 0) - n.Spin, -.012f, .012f); n.Sip += Math.Clamp(n.SipTo - n.Sip, -.022f, .022f);
        if (n.Whisks && w.Tick % 22 == 0) w.Cue("brush", At(Host + new Vector3(.32f, .3f, 0)), .28f);
        n.Tilt = 0; if (n.Drinks > 0) { n.Drinks++; float t = n.Drinks; n.Tilt = S(0, 42, t) * (1 - S(96, 140, t)); if (n.Drinks == 40) w.Cue("gulp", h.Eyes, .5f); if (n.Drinks == 74) w.Cue("gulp", h.Eyes, .4f); if (n.Drinks is > 40 and < 96) n.Level = Max(0, n.Level - .5f / 55); if (n.Drinks == 74 && n.After != null) { var after = n.After; n.After = null; after(); } if (n.Drinks > 140) { n.Drinks = 0; n.Level = n.Level < .3f ? 0 : .5f; } }
        if (n.Does == null && !n.Ready && n.Sat == 40) n.Does = (Gone(w) ? Empty(w) : Meet(w, n)).GetEnumerator();
        if (n.Does != null) { if (n.Does.Current is { } wait && !wait()) return; if (!n.Does.MoveNext()) n.Does = null; }
    }

    // ---------------------------------------------------------------- the visit

    private static Func<bool> Waits(int ticks, Action<int>? each = null) { int t = 0; return () => { each?.Invoke(t); return ++t > ticks; }; }
    private static IEnumerable<Func<bool>> Empty(ProjectGame w) { yield return Waits(20); w.Tell(w.Fact("tea.end") == "drunk" ? "It smells of cold ash. Nobody has lit a fire here for a long time." : "The cup opposite is empty. Yours is full, and cold, and there is dust on it.", 300); }

    private static IEnumerable<Func<bool>> Meet(ProjectGame w, Now n)
    {
        bool first = w.Fact("tea.met") == ""; int cups = int.TryParse(w.Fact("tea.cups"), out int c) ? c : 0;
        Says(w, n, first ? "“You are late,” says the host. “Sit nearer. The water is just right.”" : (cups % 3) switch { 0 => "“Sit down,” says the host. “The water is just right.”", 1 => "“I had hoped that you were hungry for this,” says the host.", _ => "“It has not stopped singing,” says the host and nods at the kettle." }); yield return Waits(first ? 270 : 200);
        n.Whisks = true; yield return Waits(330); n.Whisks = false; w.Cue("cup", At(-.4f, F, .25f), .5f); yield return Waits(70, k => n.Slide = Easing.Smooth(Min(1, k / 66f))); n.Slide = 1; w.Cue("cup", At(Mine), .7f); yield return Waits(20);
        if (first)
        {
            w.Facts["tea.met"] = "1"; Says(w, n, "“Yours is the one with the chip,” says the host. “You did that yourself, the evening before the parade, and laughed.”"); yield return Waits(380);
            n.Said = ""; n.Heard = 0; n.Asks = true; int t = 0; yield return () => n.Said != "" || ++t > 1500; n.Asks = false; if (n.Said == "") n.Said = "silent"; w.Facts["tea.said"] = n.Said;
            if (n.Said == "other") { w.Speak("“That was not me,” you say.", 110); yield return Waits(150); Says(w, n, "“No,” says the host, and looks at you for a while. “But you sit just like that. Somebody has taught you. Drink, before it gets cold.”"); }
            else if (n.Said == "long") { w.Speak("“How long have you waited?”", 110); yield return Waits(150); Says(w, n, "“The water has boiled once,” says the host. “I have only put wood on it. Each spring the wind lays a flower on the sill. I have had fifty-nine.”"); }
            else { yield return Waits(60); Says(w, n, "“You did not talk much then either,” says the host. “Good. The kettle talks enough.”"); } yield return Waits(330);
        }
        n.Ready = true;
    }

    private static IEnumerable<Func<bool>> Tells(ProjectGame w, Now n)
    {
        n.Ready = false; w.Facts["tea.told"] = "1"; w.Speak("“That is not the wind,” you say. “Somebody comes every year, stands behind this wall, and lays the flower there.”", 330); yield return Waits(380);
        Says(w, n, "“Behind the wall,” says the host. He does not turn round."); yield return Waits(330); w.Cue("breath", At(Host + new Vector3(0, .7f, 0)), .4f); yield return Waits(120);
        Says(w, n, "“Then my guest was never late,” he says. “My guest knew that I go when I have drunk.”"); yield return Waits(420); n.Takes = true; w.Cue("cup", At(His), .6f); n.SipTo = .12f; yield return Waits(80); Says(w, n, "He takes the other cup in both hands. “It is not good to drink alone,” says the host."); yield return Waits(300); n.Ready = true;
    }

    private static void Drink(ProjectGame w, Now n)
    {
        bool last = n.Level < .7f, told = Told(w); n.Ready = false; n.Drinks = 1; if (told) n.SipTo = 1;
        if (!last) { n.Does = First(w, n, told).GetEnumerator(); return; }
        if (told) n.After = () => { w.Facts["tea.end"] = "drunk"; w.Hush(); w.Cue("lamp-out", At(0, F + .5f, 0), .5f); w.Hunter.Health = 100; n.Sip = n.SipBefore = n.SipTo = 0; n.Takes = false; }; n.Does = Last(w, n, told).GetEnumerator();
    }
    private static IEnumerable<Func<bool>> First(ProjectGame w, Now n, bool told)
    {
        yield return () => n.Drinks == 0; if (told) n.SipTo = .12f; yield return Waits(40);
        Says(w, n, told ? "“The water was right after all,” says the host." : n.Turned ? "“You turn it before you drink,” says the host. “I once had to tell somebody that every single time.”" : "“You do not turn it,” says the host. “My guest never did either, and had to be told every single time.”"); yield return Waits(told ? 220 : 330); n.Ready = true;
    }
    private static IEnumerable<Func<bool>> Last(ProjectGame w, Now n, bool told)
    {
        yield return () => n.Drinks == 0;
        if (told) { yield return Waits(110); w.Tell("The place opposite is empty. The ash is cold, and there is dust on the mats. Your cup is still warm.", 420); yield return Waits(200); n.Held = false; w.Cue("cup", At(Mine), .5f); yield break; }
        w.Hunter.Health = 100; int cups = int.TryParse(w.Fact("tea.cups"), out int c) ? c : 0; w.Facts["tea.cups"] = $"{cups + 1}"; yield return Waits(20); n.Held = false; yield return Waits(44); w.Cue("cup", At(Mine), .6f); yield return Waits(40);
        Says(w, n, cups == 0 ? "“It is good that somebody drinks it,” says the host. He has not touched his own. “I wait with mine.”" : "“Come when it rains,” says the host. “Then one hears the kettle better.”");
    }

    private static readonly (Mantis.Game.PlayerButtons Press, string Text, string Does)[] Sayings = [(Interact, "[look] “That was not me.”", "other"), (Reload | Inventory, "[scroll] “How long have you waited?”", "long"), (Use, "[charm] Say nothing", "silent")];
    public static (string Do, string Then)[]? Choices(ProjectGame w) => Asks(w) ? [.. Sayings.Select(s => (s.Text, ""))] : null;
    public static bool Hands(ProjectGame w, Mantis.Game.PlayerCommand input) { if (!Asks(w)) return false; var n = Of(w); if (++n.Heard < 45) return true; foreach (var (press, _, does) in Sayings) if ((input.Pressed & press) != 0) { n.Said = does; break; } return true; }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!There(w) || Exact.Far(w.Hunter.Feet, Middle) > 14 || !Games.TryGetValue(w, out var n) || n.Then != null || n.Asks) yield break; bool gone = Gone(w); var h = w.Hunter;
        if (n.Sits)
        {
            if (n.Held && n.Lift >= 1 && n.Ready)
            {
                var ahead = Exact.Unit(Exact.Flat(h.Sight)); if (!n.Turned) yield return new("tea.turn", h.Eyes + Exact.Scale(ahead, .42f) - new Vector3(0, .30f, 0), "Turn the cup", x => { Of(x).Turned = true; x.Cue("cup", x.Hunter.Eyes, .25f); }) { Reach = 2 };
                yield return new("tea.drink", At(Host + new Vector3(0, .66f, 0)), n.Level < .7f ? "Drink the rest" : "Drink", x => Drink(x, Of(x))) { Reach = 4 }; yield break;
            }
            if (n.Held) yield break;
            if (n.Ready && n.Level > .1f && !gone) yield return new("tea.take", At(Mine + new Vector3(0, .05f, 0)), "Take the cup with the chip", x => { Of(x).Held = true; x.Cue("cup", At(Mine), .4f); }) { Reach = 3 };
            if (n.Ready && !gone && Knows(w) && !Told(w)) yield return new("tea.tell", At(Window), "Tell who lays the flower there", x => { var now = Of(x); now.Does = Tells(x, now).GetEnumerator(); }) { Reach = 5 };
            if (n.Does == null) { yield return new("tea.scroll", At(.72f, F + 1.05f, -1.9f), "Look at the scroll", x => x.Tell("One sign: wait. The brush was full when it began, and nearly dry when it stopped.", 280)) { Reach = 5 }; if (gone && w.Fact("tea.end") == "drunk" && w.Fact("tea.charm") == "") yield return new("tea.charm", At(His + new Vector3(0, .05f, 0)), "Lift the other cup", x => { x.Facts["tea.charm"] = "1"; x.Charms++; x.Cue("paper", At(His), .7f); x.Tell("It is empty, and he has turned it. Under it lies a charm, folded small, for the way home of a guest.", 330); }) { Reach = 4 }; }
            if (n.Ready || n.Does == null) yield return new("tea.out", At(.72f, F + .35f, Z), "Go out and take the blade", x => { var now = Of(x); Blink(now, () => { bool alone = Told(x) && !Gone(x); Up(x, now); x.Cue("wood", At(Door), .5f); if (alone) now.Left = 0; }); }) { Reach = 5 };
            yield break;
        }
        yield return new("tea.tag", At(Tag_), "Look at the empty hooks", x => { x.Facts["tea.tag"] = "1"; x.Tell("The lower hooks have been kept free. On the tag stands for whom, and you know the hand: it has taught you to write.", 330); }) { Reach = 2.2f };
        yield return new("tea.stone", On(Stone.X, Stone.Z, .10f), "Look at the stone", x => { x.Facts["tea.wind"] = "1"; x.Tell("Two feet have worn it hollow. The toes point to the wall.", 260); }) { Reach = 2.6f };
        yield return new("tea.heap", On(Heap.X, Heap.Z, .12f), "Look at the flowers", x => { x.Facts["tea.wind"] = "1"; x.Tell("Camellias. The lowest are earth already, the one on top is a month old. In this valley none grow.", 330); }) { Reach = 2.6f };
        if (w.Rival == null && w.Running?.Asks(w) != true && n.Left is < 0 or > 330) yield return new("tea.in", At(Door), gone ? "Creep in" : "Hang up the blade and creep in", x => { var now = Of(x); x.Cue("cloth", x.Hunter.Feet + new Vector3(0, .8f, 0), .6f); Blink(now, () => { Up(x, now); Down(x, now); x.Cue("wood", At(Door), .5f); }); }) { Reach = 2.7f };
    }

    public static void Solids(Plan plan)
    {
        Vector4 none = new(1, 1, 1, 0); void Box(float x, float z, float wide, float deep, float from, float to) => plan.Box(At(x, from, z), new(wide, to - from, deep), Turn, none);
        Box(0, -.25f, 2 * X + .14f, 2 * Z + .64f, -.6f, 2.7f); foreach (float x in (float[])[-1.55f, 1.62f]) plan.Post(On(x, 2.55f), .07f, 1.8f); Box(.75f, 1.86f, .62f, .42f, -.3f, .20f); foreach (int s in (int[])[-1, 1]) plan.Post(On(s * .72f, Gate), .07f, 2.1f); plan.Post(On(Lamp_.X, Lamp_.Z), .24f, 1.4f); plan.Post(On(Basin.X, Basin.Z), .38f, .5f);
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < Rails; i++) { var (a, b) = (Rail(s, i), Rail(s, i + 1)); var c = (a + b) / 2; var d = b - a; plan.Box(On(c.X, c.Y, -.2f), new(d.Length(), 1.0f, .06f), Turn - Atan2(d.Y, d.X), none); }
    }
    private const int Rails = 4; private static Vector2 Rail(int s, int i) => new(s * (.80f + 1.02f * i - .03f * i * i), Gate - .10f * i * i + .05f);

    // ---------------------------------------------------------------- how it is made

    private static readonly Look Old = new("cedar", new Wear(.55f, .5f, .14f) { Uneven = 1, Tint = new(.56f, .50f, .44f, .85f) }), Bark = new("cedar", new Wear(.35f, .4f) { Uneven = 1, Relief = 1.5f, Tint = new(.40f, .29f, .20f, .9f) }), Ochre = new("clay", new Wear(.34f, .1f, .10f) { Uneven = 1, Tint = new(.70f, .62f, .50f, .55f) }), Within = new("clay", new Wear(.26f, .1f) { Uneven = .9f, Relief = .45f, Tint = new(.44f, .385f, .31f, .35f) }, .42f), Pale = new("hinoki", new Wear(.25f, .3f) { Uneven = .8f, Tint = new(.66f, .52f, .38f, .9f) }),
        Moss = new("loam", new Wear(.05f, 0, 0) { Uneven = 1, Relief = 1.6f, Tint = new(.50f, .64f, .17f, 0) }, .35f, true), Dusty = new("tatami", new Wear(.55f, 0) { Uneven = 1, Tint = new(.42f, .37f, .31f, .35f) }), Raku = new("stoneware", new Wear(.10f, .3f) { Uneven = .8f, Relief = .7f, Tint = new(.10f, .085f, .080f, .25f) }, .3f), Shino = new("glaze", new Wear(.15f, .1f) { Uneven = .8f, Tint = new(.92f, .80f, .70f, .6f) }, .4f),
        Tea = new("ash", new Wear(0, 0) { Uneven = .5f, Relief = .4f, Tint = new(.23f, .34f, .035f, .1f) }, .15f), Petal = new("washi", new Wear(.05f, 0) { Uneven = .3f, Both = true, Tint = new(1, 1, 1, 0), Thin = new(.16f, .02f, .02f) }), Rust = new("castiron", new Wear(.6f, .1f) { Uneven = 1, Tint = new(.62f, .30f, .15f, .5f) }), Hanging = new("washi", new Wear(.12f, 0) { Uneven = .4f, Tint = new(.82f, .76f, .64f, .6f) });

    /// <summary>A wall of clay from one corner to the other, with openings: from where to where along it, and from where to where up.</summary>
    private static void Clay(Maker m, Maker inside, Vector3 from, Vector3 along, Vector3 out_, float len, float top, params (float A, float B, float Low, float High)[] holes)
    {
        void Part(float a, float b, float low, float high)
        {
            if (b - a < .01f || high - low < .01f) return; Vector3 P(float u, float v, float off) { float s = float.Lerp(a, b, u), y = float.Lerp(low, high, v); return from + along * s + new Vector3(0, y, 0) + out_ * (off + .006f * Maker.Wave(s * 1.3f, y * 1.3f, 4101)); } int nu = Math.Max(1, (int)((b - a) / .12f)), nv = Math.Max(1, (int)((high - low) / .12f));
            m.Sheet(Ochre, (u, v) => P(u, v, .05f), nu, nv, out_, (u, v) => new(float.Lerp(a, b, u) + from.X + from.Z, -float.Lerp(low, high, v)), (u, v) => { float y = float.Lerp(low, high, v), s = float.Lerp(a, b, u), wet = 1 - S(.12f, .75f + .25f * Maker.Wave(s * 2, 1, 4102), y); return new(Vector3.Lerp(Vector3.One, new(.52f, .50f, .44f), wet * .8f) * (1 - .25f * S(1.9f, 2.4f, y)), 1); });
            if (high > F) inside.Sheet(Within, (u, v) => P(u, v, -.05f), nu, nv, -out_, (u, v) => new(float.Lerp(a, b, u) + from.X + from.Z, -float.Lerp(low, high, v)), (u, v) => new(Vector3.One * (1 - .30f * S(1.7f, 2.4f, float.Lerp(low, high, v))), 1));
        }
        float at = 0; foreach (var (a, b, low, high) in holes)
        {
            Part(at, a, -.12f, top); Part(a, b, -.12f, low); Part(a, b, high, top); at = b; Vector3 P(float s, float y, float off) => from + along * s + new Vector3(0, y, 0) + out_ * off;
            foreach (var (p, q, n) in ((Vector2, Vector2, Vector3)[])[(new(a, low), new(b, low), Vector3.UnitY), (new(a, high), new(b, high), -Vector3.UnitY), (new(a, low), new(a, high), along), (new(b, low), new(b, high), -along)]) inside.Quad(Within, P(p.X, p.Y, -.052f), P(p.X, p.Y, .052f), P(q.X, q.Y, .052f), P(q.X, q.Y, -.052f), n, new(.8f, .8f, .8f, 1), default, new(.1f, 0), new(.1f, 1), new(0, 1));
        }
        Part(at, len, -.12f, top);
    }
    /// <summary>A window where the clay was left out and the canes in it show, with paper behind them.</summary>
    private static void Canes(Maker m, Maker inside, Vector3 from, Vector3 along, Vector3 out_, float a, float b, float low, float high, int seed)
    {
        for (float s = a + .05f; s < b; s += .072f) { float d = .018f * (Dice((int)(s * 100) + seed, 1) - .5f); m.Bamboo(Looks.Cane, from + along * (s + d) + new Vector3(0, low - .02f, 0) + out_ * .012f, from + along * (s - d) + new Vector3(0, high + .02f, 0) + out_ * .012f, .0085f, new(1.5f, 1.3f, 1.1f), 6); } for (float y = low + .07f; y < high; y += .11f) m.Bamboo(Looks.Cane, from + along * (a - .02f) + new Vector3(0, y, 0) + out_ * .028f, from + along * (b + .02f) + new Vector3(0, y + .01f, 0) + out_ * .028f, .0085f, new(1.5f, 1.3f, 1.1f), 6);
        // The frame of the paper, inside.
        foreach (float y in (float[])[low - .02f, high + .02f]) inside.Timber(Pale, from + along * (a - .05f) + new Vector3(0, y, 0) - out_ * .066f, from + along * (b + .05f) + new Vector3(0, y, 0) - out_ * .066f, .028f, .022f, Vector3.UnitY, null, .0006f); foreach (float s in (float[])[a - .02f, (a + b) / 2, b + .02f]) inside.Timber(Pale, from + along * s + new Vector3(0, low, 0) - out_ * .066f, from + along * s + new Vector3(0, high, 0) - out_ * .066f, .018f, .018f, along, null, .0006f);
    }
    private static readonly (Vector3 From, Vector3 Along, Vector3 Out, float A, float B, float Low, float High)[] Lights = [(new(-X, 0, -Z), Vector3.UnitX, -Vector3.UnitZ, .28f, .92f, F + .55f, F + 1.16f), (new(-X, 0, Z), Vector3.UnitX, Vector3.UnitZ, .34f, 1.06f, F + .98f, F + 1.52f), (new(X, 0, -Z), Vector3.UnitZ, Vector3.UnitX, 1.5f, 2.35f, F + .30f, F + .92f)];
    private static void Papers(Maker m, Look paper) { foreach (var (from, along, out_, a, b, low, high) in Lights) m.Flat(paper, from + along * a + new Vector3(0, low, 0) - out_ * .050f, along * (b - a), new(0, high - low, 0), out_, null, 6, 6, .001f); }
    private static void Torn(Maker m) { foreach (var (from, along, out_, a, b, low, high) in Lights) { Vector3 P(float u, float v) => from + along * float.Lerp(a, b, u) + new Vector3(0, float.Lerp(low, high, v), 0) - out_ * .050f; float Whole(float u, float v) => .30f + Maker.Wave(u * 2.6f + a * 9, v * 2.6f + from.Z, 4190) + .35f * Maker.Wave(u * 11, v * 11 + a, 4191); m.Sheet(Looks.Paper, (u, v) => P(u, v) - out_ * (.030f * S(.25f, 0, Whole(u, v))), 44, 40, out_, (u, v) => new(u * (b - a), v * (high - low)), (_, _) => new(.72f, .66f, .54f, 1), null, (u, v) => Whole(u, v) < 0); } }

    private static readonly ThatchRoof Reed = new() { Long = X + .92f, Deep = Z + 1.02f, Eave = 2.74f, Ridge = 4.55f, Gable = 3.72f, Top = .80f, Thick = .32f };

    private static void Build(Maker m, Maker fine, Maker inside)
    {
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) { m.Log(Bark, L(x * X, z * Z, -.1f), new(x * X, Plate + .05f, z * Z), .062f, .055f, default, null, .05f, 12); m.Slab(Looks.Field, L(x * X, z * Z, .02f), new(.34f, .22f, .34f), x + z * 2, new(.72f), 4, null, 18); }
        // Clay, with a door as high as a knee and a hip. The board before it stands open by a hand.
        var (back, front, right) = (Lights[0], Lights[1], Lights[2]); Clay(m, inside, back.From, back.Along, back.Out, 2 * X, Plate, (back.A, back.B, back.Low, back.High), (1.48f, 2.72f, F + .05f, F + 1.78f)); Clay(m, inside, front.From, front.Along, front.Out, 2 * X, Plate, (front.A, front.B, front.Low, front.High), (1.84f, 2.50f, F, F + .68f)); Clay(m, inside, right.From, right.Along, right.Out, 2 * Z, Plate, (right.A, right.B, right.Low, right.High)); Clay(m, inside, new(-X, 0, -Z), Vector3.UnitZ, -Vector3.UnitX, 2 * Z, Plate, (.30f, .96f, F, F + 1.62f));
        foreach (var (from, along, out_, a, b, low, high) in Lights) Canes(m, inside, from, along, out_, a, b, low, high, (int)(from.X * 9 + a * 30));
        foreach (float y in (float[])[F - .02f, F + .70f]) { m.Timber(Old, new(.02f, y, Z + .075f), new(1.24f, y, Z + .075f), .035f, .045f, Vector3.UnitY, null, .002f); } for (int i = 0; i < 3; i++) { float x = .32f + i * .215f; m.Timber(Old, new(x, F + .01f, Z + .072f), new(x, F + .68f, Z + .072f), .212f, .016f, Vector3.UnitX, new Vector3(.9f + .3f * Dice(i, 2)), .002f); } foreach (float y in (float[])[F + .14f, F + .54f]) m.Timber(Old, new(.23f, y, Z + .088f), new(.85f, y, Z + .088f), .028f, .014f, Vector3.UnitY, new(.85f), .001f); fine.Turned(Looks.Iron, new(.79f, F + .34f, Z + .084f), [new(0, .004f), new(.022f, .004f), new(.026f, .010f), new(.027f, 0)], null, 18, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2));
        // The door of the host, of paper on both sides.
        inside.Flat(Looks.Paper, new(-X + .02f, F, -Z + .30f), new(0, 0, .66f), new(0, 1.62f, 0), Vector3.UnitX, new(.34f, .30f, .24f), 4, 8, .002f); m.Flat(Old, new(-X - .02f, F - .02f, -Z + .28f), new(0, 0, .70f), new(0, 1.66f, 0), -Vector3.UnitX, null, 4, 8); foreach (float z in (float[])[-Z + .30f, -Z + .96f]) inside.Timber(Looks.Black, new(-X + .035f, F, z), new(-X + .035f, F + 1.62f, z), .024f, .02f, Vector3.UnitZ, null, .0005f); foreach (float y in (float[])[F + .02f, F + 1.62f]) inside.Timber(Looks.Black, new(-X + .035f, y, -Z + .30f), new(-X + .035f, y, -Z + .96f), .03f, .02f, Vector3.UnitY, null, .0005f); inside.Turned(Looks.Iron, new(-X + .038f, F + .70f, -Z + .88f), [new(0, .004f), new(.02f, .004f), new(.024f, .008f), new(.025f, 0)], null, 16, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -PI / 2));
        Alcove(m, inside, fine); Above(m, fine, inside); Before(m, fine); Behind(m, fine); Ground_(m, fine);
    }

    private static void Alcove(Maker m, Maker inside, Maker fine)
    {
        const float a = .06f, b = 1.30f, deep = .50f; float low = F + .05f, high = F + 1.78f; foreach (var (p, d, n, w) in ((Vector3, Vector3, Vector3, float)[])[(new(a, low, -Z - deep), Vector3.UnitX, Vector3.UnitZ, b - a), (new(a, low, -Z), -Vector3.UnitZ, Vector3.UnitX, deep), (new(b, low, -Z), -Vector3.UnitZ, -Vector3.UnitX, deep)]) { inside.Flat(Within, p, d * w, new(0, high - low, 0), n, new(.90f), 10, 14, .004f); m.Flat(Ochre, (p - n * .06f - d * .06f) with { Y = -.1f }, d * (w + .12f), new(0, high + .2f, 0), -n, new(.85f), 6, 10, .005f); } foreach (float cx in (float[])[a - .05f, b + .05f]) m.Log(Bark, L(cx, -Z - deep - .05f, -.1f), new(cx, high + .16f, -Z - deep - .05f), .046f, .042f, default, null, .04f, 10);
        inside.Flat(Pale, new(a, low, -Z - deep), new(b - a, 0, 0), new(0, 0, deep), Vector3.UnitY, new(.75f, .66f, .58f)); inside.Flat(Pale, new(a, high, -Z - deep), new(b - a, 0, 0), new(0, 0, deep), -Vector3.UnitY, new(.5f)); inside.Log(Bark, new(a - .02f, low - .025f, -Z + .02f), new(b + .02f, low - .025f, -Z + .02f), .036f, .034f, default, null, .02f, 12); inside.Log(Bark, new(a - .03f, F, -Z + .03f), new(a - .035f, Ceiling, -Z + .03f), .052f, .046f, new(.02f, 0, .01f), new(1.1f, .8f, .6f), .10f, 14); inside.Bamboo(Looks.Cane, new(a, high, -Z + .01f), new(b, high, -Z + .01f), .022f, new(1.4f, 1.2f, 1), 10);
        m.Flat(Old, new(a - .1f, high + .12f, -Z - deep - .14f), new(b - a + .2f, 0, 0), new(0, .22f, deep + .1f), Vector3.UnitY, null, 4, 3);
        // One sign on old silk.
        float x = .72f, z = -Z - deep + .018f, top = F + 1.62f; inside.Sheet(Looks.Brocade, (u, v) => new(x + (u - .5f) * .40f, top - v * 1.16f, z + .008f * Sin(v * 5)), 6, 20, Vector3.UnitZ, (u, v) => new(u * .4f, v * 1.2f), (_, _) => new(3.2f, 3.0f, 2.6f, 1)); inside.Sheet(Hanging, (u, v) => new(x + (u - .5f) * .33f, top - .20f - v * .72f, z + .0025f + .008f * Sin((.17f + v * .62f) * 5)), 6, 16, Vector3.UnitZ, (u, v) => new(u * .33f, v * .72f)); foreach (float y in (float[])[top, top - 1.16f]) inside.Tube(Looks.Black, [new(x - .225f, y, z + .010f), new(x + .225f, y, z + .010f)], _ => y == top ? .007f : .013f, null, 10, null, 0, true); inside.Cord(Looks.Hemp, .0022f, new(x - .11f, top, z + .01f), new(x, top + .09f, z), new(x + .11f, top, z + .01f)); Brushed.Write(inside, "待", new(x - .125f, top - .33f, z + .016f), new(.25f, 0, 0), new(0, -.27f, 0), .16f);
        // A piece of bamboo on a nail for one flower.
        inside.Tube(Looks.Green, [Vase - new Vector3(0, .22f, 0), Vase - new Vector3(0, .02f, 0)], _ => .034f, new(.8f, .75f, .5f), 16, null, 0, true); inside.Turned(Looks.Dark, Vase - new Vector3(0, .019f, 0), [new(0, 0), new(.028f, 0), new(.028f, .001f), new(0, .001f)], null, 14);
    }

    /// <summary>The ceiling of split cedar on canes, the roof, and the small roof over the door.</summary>
    private static void Above(Maker m, Maker fine, Maker inside)
    {
        for (int i = 0; i < 11; i++) { float x = -X + (i + .5f) * 2 * X / 11; inside.Timber(Looks.Shingle, new(x, Ceiling + .010f, -Z), new(x, Ceiling + .010f, Z), 2 * X / 11 + .012f, .008f, Vector3.UnitX, new Vector3(1.0f + .35f * Dice(i, 3)), .0015f); } for (int i = 0; i < 6; i++) { float z = -Z + .24f + i * .47f; inside.Bamboo(Looks.Cane, new(-X, Ceiling - .014f, z), new(X, Ceiling - .014f, z), .014f, new(1.5f, 1.25f, 1), 8); }
        foreach (int s in (int[])[-1, 1]) { m.Log(Bark, new(-X - .5f, Plate + .05f, s * Z), new(X + .5f, Plate + .05f, s * Z), .062f, .055f, default, null, .05f, 11); m.Log(Bark, new(s * X, Plate + .11f, -Z - .55f), new(s * X, Plate + .11f, Z + .55f), .060f, .052f, default, null, .05f, 11); } Reed.Build(m, fine, 1100);
        for (int i = 0; i < 9; i++) foreach (int s in (int[])[-1, 1]) { float x = -X - .4f + i * (2 * X + .8f) / 8; if (Abs(x) > Reed.Top - .1f && Reed.Under(x, Z + .8f) < Plate) continue; m.Bamboo(Looks.Cane, new(x, Reed.Under(x, Z + .8f) - .03f, s * (Z + .8f)), new(x, Reed.Under(x, Z - .3f) - .03f, s * (Z - .3f)), .022f, null, 7); }
        // Boards over the way in, on two posts that nobody has squared.
        float Low(float z) => 2.27f - .27f * (z - Z); foreach (float x in (float[])[-1.55f, 1.62f]) { m.Log(Bark, L(x, 2.55f, -.05f), new(x, Low(2.55f) - .08f, 2.55f), .050f, .042f, new(.03f, 0, .01f), null, .09f, 11); m.Slab(Looks.Field, L(x, 2.55f, .01f), new(.30f, .16f, .28f), x, new(.75f), 4, null, 16); } m.Log(Bark, new(-1.85f, Low(2.55f) - .05f, 2.55f), new(1.95f, Low(2.55f) - .04f, 2.55f), .046f, .040f, default, null, .06f, 11);
        for (int i = 0; i < 9; i++) { float x = -1.72f + i * .445f; m.Bamboo(Looks.Bamboo, new(x, Low(Z) - .03f, Z + .02f), new(x, Low(2.86f) - .03f, 2.86f), .017f, null, 7); } for (int row = 0; row < 5; row++) for (int i = 0; i < 17; i++) { float x = -1.90f + (i + .5f) * .235f, z0 = 2.95f - row * .30f, z1 = Max(Z + .02f, z0 - .42f); m.Timber(Looks.Shingle, new(x, Low(z0) + .002f + .004f * row, z0), new(x, Low(z1) + .020f, z1), .242f, .014f, Vector3.UnitX, new Vector3(.60f + .42f * Dice(row * 40 + i, 4)), .0015f); } foreach (float z in (float[])[1.75f, 2.35f, 2.84f]) m.Bamboo(Looks.Bamboo, new(-1.95f, Low(z) + .055f, z), new(2.12f, Low(z) + .055f, z), .016f, null, 8);
    }

    private static void Before(Maker m, Maker fine)
    {
        // The stone for the knees, and the hooks for a blade: two above for whoever comes, two below that have been kept free.
        m.Slab(Looks.Granite, L(.75f, 1.88f, .05f), new(.66f, .34f, .46f), .05f, new(.80f), 5, p => .03f * Exp(-p.LengthSquared() * 3), 28);
        m.Timber(Old, new(Tag_.X, .86f, Z + .066f), new(Tag_.X, 1.40f, Z + .066f), .62f, .022f, Vector3.UnitX, new(.95f), .003f); foreach (float y in (float[])[1.02f, 1.27f]) foreach (int s in (int[])[-1, 1]) m.Tube(Pale, [new(Tag_.X + s * .23f, y, Z + .07f), new(Tag_.X + s * .23f, y - .008f, Z + .14f), new(Tag_.X + s * .23f, y + .012f, Z + .172f), new(Tag_.X + s * .23f, y + .045f, Z + .176f)], t => .013f - .004f * t, new(.8f, .7f, .6f), 9, null, 0, true);
        Put(fine, new(Tag_.X + .02f, 1.115f, Z + .098f), 0, q => { q.Cord(Looks.Hemp, .002f, new(-.012f, .0f, 0), new(0, .050f, -.012f), new(.012f, .0f, 0)); q.Timber(Pale, new(0, -.13f, 0), new(0, .01f, 0), .055f, .010f, Vector3.UnitX, new(1.15f, 1.1f, 1.0f), .0008f); Brushed.Scrawl(q, new(-.018f, -.006f, .0062f), new(.034f, 0, 0), new(0, -.036f, 0), 11, 3, .13f); });
        // The gate: two posts, a lid of boards, and a leaf of bamboo that stands open inward.
        foreach (int s in (int[])[-1, 1]) m.Log(Bark, L(s * .72f, Gate, -.15f), L(s * .72f, Gate, 2.02f), .052f, .045f, new(.015f * s, 0, 0), null, .06f, 11); float g = L(0, Gate).Y; m.Log(Bark, new(-.98f, g + 1.93f, Gate), new(.98f, g + 1.95f, Gate), .040f, .036f, default, null, .05f, 10); foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 9; i++) m.Timber(Looks.Shingle, new(-.92f + i * .23f, g + 2.02f, Gate + s * .30f), new(-.92f + i * .23f, g + 2.17f, Gate), .238f, .014f, Vector3.UnitX, new Vector3(.60f + .42f * Dice(i + s * 20, 5)), .0015f); m.Bamboo(Looks.Bamboo, new(-1.05f, g + 2.195f, Gate), new(1.05f, g + 2.195f, Gate), .030f, null, 10);
        { var hinge = L(-.66f, Gate - .02f); float open = 1.95f; var d = new Vector3(Cos(open), 0, -Sin(open)); for (int i = 0; i < 9; i++) m.Bamboo(Looks.Bamboo, hinge + d * (.05f + i * .145f) + new Vector3(0, .08f, 0), hinge + d * (.05f + i * .145f) + new Vector3(0, 1.22f, 0), .010f, null, 6); foreach (float y in (float[])[.18f, .66f, 1.14f]) m.Bamboo(Looks.Bamboo, hinge + d * .02f + new Vector3(0, y, .015f), hinge + d * 1.26f + new Vector3(0, y, .015f), .014f, null, 7); }
        // The low fence, tied with black cord.
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i <= Rails; i++) { var a = Rail(s, i); var foot = L(a.X, a.Y); m.Log(Bark, foot - new Vector3(0, .12f, 0), foot + new Vector3(0, .88f, 0), .032f, .028f, default, null, .05f, 8); if (i == Rails) break; var b = Rail(s, i + 1); foreach (float y in (float[])[.22f, .48f, .74f]) m.Bamboo(Looks.Bamboo, L(a.X, a.Y, y), L(b.X, b.Y, y), .013f, null, 7); for (int k = 1; k < 4; k++) { var p = Vector2.Lerp(a, b, k / 4f); var q = L(p.X, p.Y); float z = k % 2 == 0 ? .016f : -.016f; m.Bamboo(Looks.Bamboo, q + new Vector3(0, -.05f, z), q + new Vector3(0, .84f + .05f * Dice(i * 9 + k + s, 6), z), .013f, null, 7); foreach (float y in (float[])[.22f, .48f, .74f]) fine.Lash(Looks.Border, q + new Vector3(0, y, 0), Vector3.Normalize(new(1, 1, 0)), .022f, .0035f, 2); } }
        // A lantern of stone, and water for the hands.
        var lamp = L(Lamp_.X, Lamp_.Z); m.Turned(Looks.Granite, lamp - new Vector3(0, .15f, 0), [new(0, 0), new(.13f, 0), new(.115f, .30f), new(.12f, .62f), new(.10f, .64f)], new(.72f), 20, null, .02f); m.Slab(Looks.Granite, lamp + new Vector3(0, .54f, 0), new(.42f, .11f, .42f), 0, new(.75f), 7, null, 24); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Box(Looks.Granite, new(.055f, .22f, .055f), lamp + new Vector3(x * .115f, .70f, z * .115f), new(.75f), .010f); m.Turned(Looks.Granite, lamp + new Vector3(0, .80f, 0), [new(0, 0), new(.32f, .02f), new(.35f, .05f), new(.34f, .085f), new(.20f, .17f), new(.08f, .22f), new(.075f, .25f), new(.05f, .33f), new(0, .36f)], new(.72f), 24, null, .02f);
        foreach (int s in (int[])[-1, 1]) { m.Flat(Looks.Pane, lamp + new Vector3(-.09f, .60f, s * .10f), new(.18f, 0, 0), new(0, .2f, 0), new(0, 0, s)); m.Flat(Looks.Pane, lamp + new Vector3(s * .10f, .60f, -.09f), new(0, 0, .18f), new(0, .2f, 0), new(s, 0, 0)); }
        var tub = L(Basin.X, Basin.Z); m.Turned(Looks.Basin, tub - new Vector3(0, .12f, 0), [new(0, 0), new(.36f, .02f), new(.40f, .22f), new(.36f, .46f), new(.27f, .50f), new(.19f, .48f), new(.17f, .38f), new(0, .34f)], new(.85f), 26, null, .035f); fine.Turned(Looks.Water, tub + new Vector3(0, .345f, 0), [new(0, 0), new(.20f, 0), new(.20f, .001f), new(0, .001f)], null, 24); for (int i = 0; i < 11; i++) { float a = i * Tau / 11 + .2f; m.Stone(Looks.Field, L(Basin.X + Cos(a) * .62f, Basin.Z + Sin(a) * .58f, .02f), new Vector3(.28f, .18f, .22f) * (.7f + .6f * Dice(i, 7)), a, .7f, new(.72f), 14); }
        m.Bamboo(Looks.Bamboo, L(Basin.X + .42f, Basin.Z - .30f, -.1f), L(Basin.X + .42f, Basin.Z - .30f, .82f), .034f, null, 11); m.Bamboo(Looks.Bamboo, L(Basin.X + .46f, Basin.Z - .33f, .76f), tub + new Vector3(.05f, .66f, -.04f), .020f, null, 10); fine.Tube(Pass.Snow.Ice, [.. Enumerable.Range(0, 7).Select(i => tub + new Vector3(.045f - .006f * i, .655f - .31f * i * i / 36f, -.036f + .004f * i))], _ => .0045f, new(.10f, 0, 0), 6); foreach (float z in (float[])[-.10f, .10f]) fine.Bamboo(Looks.Green, tub + new Vector3(-.34f, .385f, z), tub + new Vector3(.32f, .385f, z + .02f), .009f, null, 7); Put(fine, tub + new Vector3(-.02f, .395f, .02f), .5f, Ladle);
    }

    /// <summary>The side that the host never sees: a sill, a stone, and the flowers of fifty-eight springs.</summary>
    private static void Behind(Maker m, Maker fine)
    {
        m.Timber(Old, new(-1.22f, F + .515f, -Z - .10f), new(-.42f, F + .515f, -Z - .10f), .15f, .026f, Vector3.UnitZ, new(.95f), .003f); var at = L(Stone.X, Stone.Z);
        // Two feet, side by side, deep enough for rain to stand in them.
        float Foot(float x, float z) { float f = 0; foreach (int s in (int[])[-1, 1]) f = Max(f, Exp(-Pow(Pow((x - s * .105f) / .058f, 2) + Pow(z / .135f, 2), 1.6f))); return f; }
        m.Sheet(Looks.Field, (u, v) => { float a = u * Tau, r = v, x = Cos(a) * r * .37f * (1 + .06f * Maker.Wave(Cos(a) * 2, Sin(a) * 2, 4120)), z = Sin(a) * r * .27f * (1 + .05f * Maker.Wave(Cos(a) * 2, Sin(a) * 2, 4121)), down = v > .86f ? Pow((v - .86f) / .14f, 2) * .20f : 0; return at + new Vector3(x, .115f - down - .040f * Foot(x, z) + .006f * Maker.Wave(x * 9, z * 9, 4122), z); }, 72, 40, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * .8f, Sin(u * Tau) * v * .6f), (u, v) => { float x = Cos(u * Tau) * v * .37f, z = Sin(u * Tau) * v * .27f; return new(Vector3.One * (.72f - .22f * Foot(x, z)), 1 - .7f * Foot(x, z)); });
        for (int k = 0; k < 58; k++) { float age = 1 - .84f * k / 57f, a = Dice(k, 8) * Tau, r = .33f * Sqrt(Dice(k, 9)) * (.45f + .55f * age), top = .13f * (1 - age) * (1 - r * 1.8f); Put(m, L(Heap.X + Cos(a) * r * 1.15f, Heap.Z + Sin(a) * r * .75f, .030f + top), k, q => Camellia(q, Pow(age, .55f), k), .5f * (Dice(k, 10) - .5f), .5f * (Dice(k, 11) - .5f)); }
        // Splits of wood under the eaves, for a fire that must not go out.
        Put(m, L(.72f, -2.30f), 0, q => Firewood(q, 1.3f, .72f, .36f)); Put(m, L(1.72f, -.55f), PI / 2, q => Firewood(q, 1.5f, .95f, .36f)); Put(m, L(1.78f, .85f, .02f), .05f, Broom, 0, -.13f);
    }

    /// <summary>A camellia, which does not lose its petals but falls whole. Age goes from 0 for today to 1 for earth.</summary>
    private static void Camellia(Maker m, float age, int k)
    {
        var red = Vector3.Lerp(Vector3.Lerp(new(.62f, .022f, .030f), new(.26f, .050f, .028f), S(0, .35f, age)), new(.070f, .040f, .024f), S(.25f, .9f, age)); float flat = 1 - .62f * S(.1f, 1, age), wide = 1 + .10f * age;
        for (int p = 0; p < 6; p++) { float a = p * Tau / 6 + .3f * (p % 2) + k; Vector3 way = new(Cos(a), 0, Sin(a)), side = new(-Sin(a), 0, Cos(a)); int seed = k * 7 + p; m.Sheet(Petal, (u, v) => { float w = (u - .5f) * .046f * Sin(PI * (.16f + .70f * v)), r = .040f * v * wide, up = (.026f * Pow(v, 1.5f) + .004f * (p % 2) + 9 * w * w) * flat + .004f * age * Maker.Wave(u * 3 + seed, v * 3, 4130); return way * (r - 5 * w * w) + side * w + new Vector3(0, up, 0); }, 5, 5, Vector3.UnitY, (u, v) => new(u * .04f, v * .04f), (u, v) => new(red * (.75f + .45f * v) * (1 - .35f * age * Dice(seed, 12)), 1)); }
        var gold = Vector3.Lerp(new(.90f, .55f, .06f), new(.10f, .06f, .03f), S(.05f, .5f, age)); for (int i = 0; i < 13; i++) { float a = i * 2.4f, r = .0085f * Sqrt((i + .5f) / 13); Vector3 foot = new(Cos(a) * r * .7f, .002f, Sin(a) * r * .7f), tip = new(Cos(a) * r, .022f * flat, Sin(a) * r); m.Stalk(Petal, foot, tip, .0022f, gold * 1.2f); m.Stone(Petal, tip, new(.0036f), 0, .1f, gold, 5); }
    }
    private static void Leaves(Maker m, int k, bool dry) { for (int i = 0; i < 2; i++) { float a = k + i * 2.5f; Vector3 way = new(Cos(a), -.10f, Sin(a)), side = new(-Sin(a), 0, Cos(a)); m.Sheet(Looks.Leafy, (u, v) => way * (.012f + .075f * v) + side * ((u - .5f) * .038f * Sin(PI * (.08f + .9f * v))) + new Vector3(0, -.004f - .018f * v * v + 6 * Pow((u - .5f) * .038f, 2), 0), 4, 7, Vector3.UnitY, (u, v) => new(u * .04f, v * .08f), (_, _) => dry ? new(1.3f, .8f, .8f, 1) : new(.35f, .75f, .45f, 1)); } }

    /// <summary>Moss, and in it the way that a guest goes: slowly, since no two stones are a step apart.</summary>
    private static readonly Vector3[] Steps = [new(.02f, 0, 6.72f), new(-.30f, 0, 6.10f), new(.05f, 0, 5.52f), new(-.10f, 0, 4.86f), new(.38f, 0, 4.38f), new(.30f, 0, 3.72f), new(.72f, 0, 3.24f), new(.62f, 0, 2.62f), new(1.32f, 0, 3.62f), new(1.86f, 0, 3.66f), new(.05f, 0, 7.42f)];
    private static void Ground_(Maker m, Maker fine)
    {
        m.Sheet(Moss, (u, v) => { float a = u * Tau, r = v; for (int i = 0; i < 3; i++) { float e = Garden(Cos(a) * 4.7f * r, 2.3f + Sin(a) * 5.3f * r); r *= v / Max(.01f, e) * .5f + .5f; } float x = Cos(a) * 4.7f * r, z = 2.3f + Sin(a) * 5.3f * r; float near = 9; foreach (var s in Steps) near = Min(near, Vector2.Distance(new(x, z), new(s.X, s.Z))); return L(x, z, .035f + .035f * Maker.Wave(x * 1.7f, z * 1.7f, 4140) * S(.3f, .8f, near) + .012f * Maker.Wave(x * 6, z * 6, 4141) - .12f * S(.90f, 1, v)); }, 150, 96, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * 4.7f * v, Sin(u * Tau) * 5.3f * v), (u, v) => { float x = Cos(u * Tau) * 4.7f * v, z = 2.3f + Sin(u * Tau) * 5.3f * v, t = .5f + .5f * Maker.Wave(x * .9f, z * .9f, 4142), dry = S(.25f, -.1f, Max(Abs(x) - 1.9f, Abs(z) - 1.9f)); return new(Vector3.Lerp(new Vector3(.85f, .95f, .8f) * (.7f + .55f * t), new(2.1f, 1.35f, 2.6f), dry * .85f), 1); });
        for (int i = 0; i < Steps.Length; i++) { var s = Steps[i]; m.Slab(Looks.Field, L(s.X, s.Z, .010f), new(.50f + .10f * Dice(i, 13), .16f, .40f + .10f * Dice(i, 14)), Dice(i, 15) * 3, new(.78f), 3.4f, p => .02f * Exp(-p.LengthSquared() * 2), 26); }
        for (int i = 0; i < 70; i++) { float a = Dice(i, 16) * Tau, r = .74f + .22f * Dice(i, 17), x = Cos(a) * 4.7f * r, z = 2.3f + Sin(a) * 5.3f * r; if (Abs(x) < 1.6f && z > 1 || Abs(x) < 1.6f && z < -1.6f) continue; var foot = L(x, z, .02f); for (int k = 0; k < 15; k++) { float q = k * 2.4f + i; var out_ = new Vector3(Cos(q), 0, Sin(q)); float l = .10f + .17f * Dice(i * 9 + k, 18); fine.Stalk(Looks.Leafy, foot + out_ * .02f, foot + out_ * l + new Vector3(0, l * (1.5f - .9f * Dice(i * 5 + k, 24)), 0), .0085f, new Vector3(.8f, 1.35f, .5f) * (.7f + .6f * Dice(i * 9 + k, 19)), new(0, .05f, 0)); } }
    }

    // ---------------------------------------------------------------- the room, warm and cold

    private static void Room(Maker m, bool cold)
    {
        var mat = cold ? Dusty : Looks.Tatami; void Mat(float x0, float x1, float z0, float z1, bool along) { m.Sheet(mat, (u, v) => new(float.Lerp(x0, x1, u) , F, float.Lerp(z0, z1, v)), 3, 3, Vector3.UnitY, (u, v) => along ? new(v * (z1 - z0), u * (x1 - x0)) : new(u * (x1 - x0), v * (z1 - z0))); foreach (int s in (int[])[0, 1]) { if (along) m.Box(Looks.Border, new(.026f, .004f, z1 - z0), new Vector3(s == 0 ? x0 + .013f : x1 - .013f, F + .001f, (z0 + z1) / 2), new Vector3(1.6f), .001f); else m.Box(Looks.Border, new(x1 - x0, .004f, .026f), new Vector3((x0 + x1) / 2, F + .001f, s == 0 ? z0 + .013f : z1 - .013f), new Vector3(1.6f), .001f); } }
        const float e = 1.40f, k = .455f; Mat(-e, -k, -e, k, true); Mat(-k, e, -e, -k, false); Mat(k, e, -k, e, true); Mat(-e, k, k, e, false); float hx0 = Fire.X - .21f, hx1 = Fire.X + .21f, hz0 = Fire.Z - .21f, hz1 = Fire.Z + .21f; Mat(-k, hx0, -k, k, true); Mat(hx1, k, -k, k, true); Mat(hx0, hx1, -k, hz0, false); Mat(hx0, hx1, hz1, k, false);
        // The fire is let into the floor, with a frame of black lacquer round it.
        foreach (int s in (int[])[-1, 1]) { m.Box(cold ? Looks.Under : Looks.Black, new(.42f, .055f, .036f), Fire + new Vector3(0, -.024f, s * .192f), null, .003f); m.Box(cold ? Looks.Under : Looks.Black, new(.036f, .055f, .35f), Fire + new Vector3(s * .192f, -.024f, 0), null, .003f); m.Flat(Looks.Sooty, Fire + new Vector3(-.175f, -.24f, s * .175f), new(.35f, 0, 0), new(0, .20f, 0), new(0, 0, -s), new(.5f)); m.Flat(Looks.Sooty, Fire + new Vector3(s * .175f, -.24f, -.175f), new(0, 0, .35f), new(0, .20f, 0), new(-s, 0, 0), new(.5f)); }
        m.Sheet(Looks.Ash, (u, v) => { float x = (u - .5f) * .35f, z = (v - .5f) * .35f, r = Sqrt(x * x + z * z); return Fire + new Vector3(x, -.165f + .035f * S(.04f, .16f, r) + .004f * Maker.Wave(x * 30, z * 30, 4150), z); }, 20, 20, Vector3.UnitY, (u, v) => new(u * .35f, v * .35f), (_, _) => cold ? new(.75f, .75f, .76f, 1) : new(1.25f, 1.2f, 1.15f, 1)); for (int i = 0; i < 11; i++) { float a = i * 2.4f, r = .075f * Sqrt(i / 11f); var p = Fire + new Vector3(Cos(a) * r, -.145f + .012f * Dice(i, 20), Sin(a) * r); m.Tube(cold ? Looks.Coal : i % 3 == 0 ? Looks.Coal : Looks.Ember, [p, p + new Vector3(.05f * Cos(a * 3), .018f, .05f * Sin(a * 3))], _ => .013f, null, 8, null, 0, true); }
        for (int i = 0; i < 3; i++) { float a = i * Tau / 3 + .4f; m.Tube(Looks.Iron, [Fire + new Vector3(Cos(a) * .115f, -.19f, Sin(a) * .115f), Fire + new Vector3(Cos(a) * .115f, -.07f, Sin(a) * .115f), Fire + new Vector3(Cos(a) * .085f, -.062f, Sin(a) * .085f)], _ => .006f, null, 7); } Put(m, Fire + new Vector3(0, .015f, 0), .4f, q => Iron_(q, cold));
        // Water that is cold, in a jar with a black lid, the box for the tea, a cloth, a bowl for what is poured away.
        Put(m, new(-.72f, F, -.72f), .3f, q => { q.Turned(Looks.Celadon, default, [new(0, 0), new(.075f, 0), new(.088f, .02f), new(.092f, .12f), new(.084f, .165f), new(.076f, .165f), new(.074f, .13f), new(0, .12f)], new(.8f, .85f, .9f), 30); q.Turned(Looks.Black, new(0, .162f, 0), [new(0, .004f), new(.084f, .004f), new(.086f, .010f), new(.016f, .014f), new(.014f, .026f), new(.010f, .032f), new(0, .033f)], null, 30); }); Put(m, new(-.52f, F, -.52f), 0, q => q.Turned(Looks.Black, default, [new(0, 0), new(.026f, 0), new(.034f, .012f), new(.035f, .045f), new(.0355f, .046f), new(.033f, .062f), new(.018f, .072f), new(0, .074f)], null, 28)); Put(m, new(-.86f, F, .46f), .2f, q => Bowl(q, Rust, .072f, .070f));
        Put(m, Seat with { Y = F }, 0, q => { var one = new Maker(); Things.Seat(one); if (cold) one.Tone(_ => new(.40f, .38f, .36f)); q.Join(one, Matrix4x4.Identity); }, 0, 0, .95f); if (!cold) Put(m, Host, 0, Things.Seat, 0, 0, .95f); if (cold) Fallen(m);
        Put(m, new(-1.12f, F, 1.10f), .2f, q => { var lamp = new Maker(); Things.Lamp(lamp); lamp.Tone(_ => new(cold ? .16f : .62f)); q.Join(lamp, Matrix4x4.Identity); }); Put(m, Vase + new Vector3(0, .045f, .030f), .4f, q => { Camellia(q, cold ? .75f : 0, 3); Leaves(q, 2, cold); q.Tube(Looks.Cane, [new(0, 0, 0), new(0, -.03f, -.02f), new(0, -.10f, -.03f)], _ => .003f, null, 6); }, .55f);
    }
    /// <summary>What has come down from the roof in fifty-nine years, and what the wind has brought in through the torn paper.</summary>
    private static void Fallen(Maker m)
    {
        for (int i = 0; i < 420; i++) { float x = 2.7f * (Dice(i, 30) - .5f), z = 2.7f * (Dice(i, 31) - .5f), a = Dice(i, 32) * Tau, l = .03f + .10f * Pow(Dice(i, 33), 2); if (Max(Abs(x - Fire.X), Abs(z - Fire.Z)) < .22f) continue; var at = new Vector3(x, F + .004f, z); m.Stalk(Looks.Straw, at, at + new Vector3(Cos(a) * l, .003f + .012f * Dice(i, 34), Sin(a) * l), .0035f, new Vector3(.62f, .52f, .42f) * (.5f + .7f * Dice(i, 35))); }
        for (int i = 0; i < 90; i++) { float a = Dice(i, 36) * Tau, r = 1.5f * Pow(Dice(i, 37), .8f); var c = i % 2 == 0 ? new Vector2(-.82f, -1.3f) : new Vector2(1.3f, .5f); float x = c.X + Cos(a) * r, z = c.Y + Sin(a) * r; if (Abs(x) > 1.33f || Abs(z) > 1.33f || Max(Abs(x - Fire.X), Abs(z - Fire.Z)) < .22f) continue; float q = Dice(i, 38) * Tau, s = .018f + .012f * Dice(i, 39); Vector3 at = new(x, F + .006f, z), way = new(Cos(q), .15f, Sin(q)), side = new(-Sin(q), .1f, Cos(q)); m.Sheet(Looks.Leafy, (u, v) => at + way * (s * 2 * v) + side * ((u - .5f) * s * 1.7f * Sin(PI * (.06f + .9f * v))) + new Vector3(0, .008f * Sin(v * 3) + .010f * Pow(u * 2 - 1, 2), 0), 3, 5, Vector3.UnitY, (u, v) => new(u * .04f, v * .06f), (_, _) => new(new Vector3(2.6f, 1.15f, .9f) * (.5f + .6f * Dice(i, 40)), 1)); }
    }
    private static void Iron_(Maker m, bool cold)
    {
        var look = cold ? Rust : Looks.Iron; m.Turned(look, default, [new(0, -.085f), new(.075f, -.080f), new(.115f, -.045f), new(.128f, 0), new(.120f, .050f), new(.092f, .082f), new(.060f, .092f), new(.058f, .104f), new(.062f, .108f), new(.052f, .108f), new(.050f, .09f), new(0, .085f)], null, 40); foreach (int s in (int[])[-1, 1]) m.Lash(look, new(s * .118f, .060f, 0), Vector3.UnitZ, .017f, .005f, 1, false);
        // The lid lies a little aside, so that it sings.
        m.Turned(look, new(.010f, .106f, .006f), [new(0, .004f), new(.055f, 0), new(.060f, .004f), new(.058f, .010f), new(.012f, .018f), new(.010f, .024f), new(.014f, .034f), new(0, .040f)], new(1.1f, .95f, .8f), 32, Quaternion.CreateFromYawPitchRoll(0, .05f, .06f));
        for (int i = 0; i < 40; i++) { float a = i * Tau / 40; for (int k = 0; k < 3; k++) m.Stone(look, new(Cos(a + k * .08f) * (.1275f - .0012f * k * k), .006f + k * .015f, Sin(a + k * .08f) * (.1275f - .0012f * k * k)), new(.0062f), 0, .1f, null, 5); }
    }

    /// <summary>A cup for tea as a hand forms it. The one with the chip is black, and where the chip is one sees the clay.</summary>
    private static void Cup(Maker m, bool chip)
    {
        const float r = .058f, high = .076f; Vector2[] line = [new(0, .006f), new(.024f, .005f), new(.026f, 0), new(.031f, 0), new(.031f, .009f), new(.046f, .014f), new(.055f, .028f), new(.0585f, .050f), new(r, high - .003f), new(.0565f, high), new(.0545f, high - .003f), new(.0535f, .050f), new(.049f, .026f), new(.034f, .013f), new(0, .010f)];
        float[] sums = new float[line.Length]; for (int i = 1; i < line.Length; i++) sums[i] = sums[i - 1] + Vector2.Distance(line[i - 1], line[i]); Vector2 On_(float v) { float s = v * sums[^1]; int i = 1; while (i < line.Length - 1 && sums[i] < s) i++; return Vector2.Lerp(line[i - 1], line[i], (s - sums[i - 1]) / Max(1e-5f, sums[i] - sums[i - 1])); }
        float Gap(float a) { float d = IEEERemainder(a - .6f, Tau) * r; return chip ? .0115f * Pow(Max(0, 1 - Pow(d / .0125f, 2)), .6f) * (1 + .25f * Maker.Wave(d * 300, 1, 4160)) : 0; }
        m.Sheet(chip ? Raku : Shino, (u, v) => { float a = u * Tau; var p = On_(v); float up = p.Y / high, lip = .0022f * Sin(a * 2 + 1) + .0014f * Sin(a * 3), y = p.Y + lip * up * up, rr = p.X * (1 + .020f * Sin(a * 3 + 2) * up + .012f * Maker.Wave(Cos(a) * 2, p.Y * 40 + Sin(a) * 2, 4161)); y = Min(y, high - Gap(a) + .001f * Maker.Wave(a * 20, v * 40, 4162) * Min(1, Gap(a) * 400)); return new(Cos(a) * rr, y, Sin(a) * rr); }, 96, 56, Vector3.UnitY, (u, v) => new(u * .36f, v * .2f), (u, v) => { float a = u * Tau, g = Gap(a), y = On_(v).Y; float bare = g > .0015f ? S(high - g - .004f, high - g + .0005f, y) : 0; return new(Vector3.Lerp(chip ? new Vector3(1, .95f, .9f) * (1 + .7f * S(.05f, .076f, y)) : Vector3.One * (1 - .5f * S(.012f, 0, y)), new(9f, 6.8f, 4.8f), bare), 1); },
            (u, v, n) => { float a = u * Tau; Vector2 d = On_(Min(1, v + .004f)) - On_(Max(0, v - .004f)); var side = new Vector3(Cos(a) * d.Y, -d.X, Sin(a) * d.Y); return Vector3.Dot(n, side) < 0 ? -n : n; });
    }
    /// <summary>The green in it, one metre wide, with the foam of the whisk.</summary>
    private static void Green(Maker m) => m.Sheet(Tea, (u, v) => new(Cos(u * Tau) * v, .012f * Pow(v, 6) + .010f * Maker.Wave(Cos(u * Tau) * v * 3, Sin(u * Tau) * v * 3, 4170), Sin(u * Tau) * v), 48, 16, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * .06f, Sin(u * Tau) * v * .06f), (u, v) => { float x = Cos(u * Tau) * v, z = Sin(u * Tau) * v, f = .5f + .5f * Maker.Wave(x * 5, z * 5, 4171), b = S(.62f, .72f, .5f + .5f * Maker.Wave(x * 21, z * 21, 4172)); return new(Vector3.Lerp(new(.75f, .85f, .7f), new(1.35f, 1.35f, 1.6f), f * .7f + b * .3f), 1); });
    private static void Whisk(Maker m) { m.Tube(Looks.Bamboo, [new(0, .050f, 0), new(0, .105f, 0)], _ => .0125f, new(1.2f, 1.1f, .9f), 14, null, 0, true); m.Lash(Looks.Border, new(0, .050f, 0), Vector3.UnitY, .0125f, .0016f, 3, false); foreach (int ring in (int[])[0, 1]) for (int i = 0; i < (ring == 0 ? 44 : 22); i++) { float a = i * Tau / (ring == 0 ? 44 : 22), r = ring == 0 ? .027f : .011f; Vector3 o = new(Cos(a), 0, Sin(a)); m.Tube(Looks.Bamboo, [o * .0115f + new Vector3(0, .052f, 0), o * (r * .85f) + new Vector3(0, .030f, 0), o * r + new Vector3(0, .010f, 0), o * (r * .82f) + new Vector3(0, .0f, 0)], t => .0010f - .0006f * t, new(1.3f, 1.2f, .95f), 3); } }

    private static readonly Lazy<(House Hut, House Warm, House Cold, House Lit, House Dim, House Torn, House Chip, House Whole, House Green, House Whisk, House Flower)> Made = new(() => (new("tea-hut", Build, 8) { Plain = 34 }, new("tea-room", (m, _, _) => Room(m, false), 3) { Throws = false }, new("tea-room-cold", (m, _, _) => Room(m, true), 3) { Throws = false }, new("tea-lit", (m, _, _) => Papers(m, Looks.Lit), 3) { Throws = false }, new("tea-dim", (m, _, _) => Papers(m, Looks.Paper), 3) { Throws = false }, new("tea-torn", (m, _, _) => Torn(m), 3) { Throws = false },
        new("tea-cup-chip", (m, _, _) => Cup(m, true), 1), new("tea-cup-whole", (m, _, _) => Cup(m, false), 1), new("tea-green", (m, _, _) => Green(m), 1) { Throws = false }, new("tea-whisk", (m, _, _) => Whisk(m), 1), new("tea-flower", (m, _, _) => { Camellia(m, 0, 1); Leaves(m, 1, false); }, 1)));
    private static readonly Lazy<Mesh[]> Near_ = new(() => { var m = new Maker(); Cup(m, true); return m.Done(casts: false); }), NearTea = new(() => { var m = new Maker(); Green(m); return m.Done(casts: false); });
    private static Task? _coming; private static ParticleEmitter[]? _smoke; private static readonly PuffField Steam = new(60, new PuffStyle { Erosion = .55f, Translucency = .75f, Billows = 1.6f });

    // ---------------------------------------------------------------- the picture

    /// <summary>How high the tea stands in a cup, and how wide it is there.</summary>
    private static Matrix4x4 Filled(float level) { float y = .013f + .040f * level, r = level < .02f ? .0001f : float.Lerp(.033f, .0533f, Pow(level, .45f)); return Matrix4x4.CreateScale(r) * Matrix4x4.CreateTranslation(0, y, 0); }
    private static void Shows(Canvas canvas, House cup, House tea, Matrix4x4 at, float level, int copy) { cup.Draw(canvas, at, moves: true, copy: copy); if (level > .02f) tea.Draw(canvas, Filled(level) * at, RenderPass.Color, true, copy); }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Middle); if (far > 420) return; if (far < 240 || Show.Stage != null) _coming ??= OperatingSystem.IsBrowser() ? Task.CompletedTask : Backstage.Run(() => { var made = Made.Value; _ = Near_.Value; _ = NearTea.Value; foreach (var house in (House[])[made.Hut, made.Warm, made.Cold, made.Lit, made.Dim, made.Torn, made.Chip, made.Whole, made.Green, made.Whisk, made.Flower]) while (house.Ahead()) { } foreach (var part in Folk.People.Ahead((Id, Folk.Likeness.Kind.Within, true))) part(); }); if (_coming == null) return; if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); if (Show.Stage != null) _coming.Wait(); if (!_coming.IsCompleted) return;
        var made = Made.Value; bool gone = Gone(w); var n = Of(w); float t = canvas.Time, glow = Homestead.Glow(canvas), strong = Math.Clamp(glow * 1.6f, .30f, 1); bool dusk = w.Hour is > 16.6f or < 7;
        made.Hut.Draw(canvas, Place); (gone ? made.Torn : dusk ? made.Lit : made.Dim).Draw(canvas, Place, RenderPass.Color, light: dusk && !gone ? glow * .55f : 1);
        if (!gone && far < 160) { _smoke ??= [new(EffectLibrary.Smoke(.34f, .30f).Layers[0].Effect, 61, At(Reed.Top - .1f, Reed.Gable + .45f, 0), 0)]; _smoke[0].Advance(t); _smoke[0].Draw(canvas.Scene); }
        if (!gone && dusk) { var lamp = At(L(Lamp_.X, Lamp_.Z, .70f)); canvas.Lights.Add(LocalLight.Point(lamp, new Vector3(1, .56f, .24f) * .26f * strong * (1 + .05f * Sin(t * 8) + .03f * Sin(t * 19)), 6, false) with { Scatter = .2f, Falloff = 1.3f, Specular = .3f }); }
        if (far > 30) return; if (!gone && far < 16) made.Flower.Draw(canvas, Matrix4x4.CreateTranslation(-.70f, F + .531f, -Z - .11f) * Place);
        if (far > 16) return; (gone ? made.Cold : made.Warm).Draw(canvas, Place, RenderPass.Color); float flick = 1 + .05f * Sin(t * 7.3f) + .04f * Sin(t * 17);
        if (!gone) { canvas.Lights.Add(LocalLight.Point(At(-1.12f, F + .42f, 1.10f), new Vector3(1, .60f, .28f) * (dusk ? .26f : .12f) * strong * flick, 4.2f, far < 5) with { Falloff = 1.2f, Specular = .4f }); canvas.Lights.Add(LocalLight.Point(At(Fire + new Vector3(.02f, .20f, .02f)), new Vector3(1, .36f, .10f) * .10f * strong * flick, 2.2f, false) with { Falloff = 1.3f }); }
        if (!dusk && far < 6) foreach (var (from, along, out_, a, b, low, high) in Lights) canvas.Lights.Add(LocalLight.Point(At(from + along * ((a + b) / 2) + new Vector3(0, (low + high) / 2, 0) - out_ * .30f), new Vector3(.92f, .96f, 1) * (gone ? .50f : .30f), 3.0f, false) with { Falloff = 1.1f, Specular = .1f });
        float slide = float.Lerp(n.SlideBefore, n.Slide, canvas.Blend), lift = float.Lerp(n.LiftBefore, n.Lift, canvas.Blend), sip = float.Lerp(n.SipBefore, n.Sip, canvas.Blend); var chips = Matrix4x4.CreateRotationY(-1.4f + PI * float.Lerp(n.SpinBefore, n.Spin, canvas.Blend));
        if (gone) { if (lift <= 0) Shows(canvas, made.Chip, made.Green, chips * Matrix4x4.CreateTranslation(Mine) * Place, w.Fact("tea.end") == "alone" ? 1 : 0, 0); made.Whole.Draw(canvas, Matrix4x4.CreateRotationY(2.1f) * Matrix4x4.CreateTranslation(His) * Place); return; }
        // The host.
        var feet = At(Host); bool says = w.VoiceTicks > 0 && w.Voice == n.Text, sips = n.Takes; float beat = sips ? sip : t * 3.1f; Vector3 look = n.Whisks ? At(-.5f, F + .2f, 0) : Told(w) && !sips && !n.Ready ? At(-.2f, F + .25f, .1f) : n.Sits || far < 6 ? canvas.Eye : At(.7f, F + .4f, 1);
        Folk.People.Draw(canvas, new(Id, feet, Vector3.Normalize(At(Seat) - feet) with { Y = 0 }, look, true, says && n.Text.Contains('“') ? n.Text[n.Text.IndexOf('“')..] : null, (w.Tick - n.At) / 60f, Bow: n.Whisks ? .14f : .04f, Within: true, Does: n.Whisks ? Folk.Work.Whisks : sips ? Folk.Work.Sips : Folk.Work.None, Beat: beat));
        var body = Folk.People.Place(Id); var bowl = Folk.People.Tools(Id).Left.Translation + Vector3.TransformNormal(new(-.066f, -.040f, .004f), body); if (n.Whisks) { Shows(canvas, made.Chip, made.Green, chips * (body with { Translation = bowl }), .9f, 0); var tool = Folk.People.Tools(Id).Right; made.Whisk.Draw(canvas, Matrix4x4.CreateTranslation(0, -.078f, 0) * Matrix4x4.CreateRotationX(PI / 2) * tool, moves: true); }
        else if (lift <= 0) { var from = new Vector3(-.60f, F, .06f); var at = Vector3.Lerp(from, Mine, slide) + new Vector3(0, .05f * Sin(PI * slide), .16f * Sin(PI * slide)); Shows(canvas, made.Chip, made.Green, chips * Matrix4x4.CreateTranslation(at) * Place, n.Sat == 0 || slide <= 0 && !n.Ready ? 0 : n.Level, 0); made.Whisk.Draw(canvas, Matrix4x4.CreateTranslation(-.56f, F, -.36f) * Place, moves: true); }
        if (sips) { var tools = Folk.People.Tools(Id); var mid = (tools.Left.Translation + tools.Right.Translation) / 2; Shows(canvas, made.Whole, made.Green, Matrix4x4.CreateTranslation(0, -.036f, 0) * Matrix4x4.CreateRotationX(-.75f * S(.6f, 1, sip)) * (body with { Translation = mid }), 1 - sip * .3f, 1); }
        else Shows(canvas, made.Whole, made.Green, Matrix4x4.CreateRotationY(2.1f) * Matrix4x4.CreateTranslation(His) * Place, .9f, 1);
        Steam.Clear(); void Rise(Vector3 from, int many, float high, float wide, float cover, int own) { for (int i = 0; i < many; i++) { float life = 2.4f + Dice(i + own, 21), clock = t / life + i / (float)many; int turn = (int)Floor(clock); float age = clock - turn, a = Dice(own + i * 31 + turn * 17, 22) - .5f, b = Dice(own + i * 37 + turn * 13, 23) - .5f, size = float.Lerp(wide * .5f, wide * 2.2f, age); float seen = cover * Easing.Smooth(age * 5) * Easing.Smooth((1 - age) * 1.6f); Steam.Add(new Puff(from + new Vector3(a, 0, b) * (wide * (.4f + age * 1.6f)) + new Vector3(0, high * age, 0), size, new(.60f, .62f, .64f), seen, a + .5f, 0, .3f + .7f * age, t - age * life, size * (1 + .5f * age))); } }
        if (far < 7) { Rise(At(Fire + new Vector3(.05f, .14f, .03f)), 9, .75f, .07f, .30f, 0); if (lift <= 0 && n.Level > .1f && (slide > 0 || n.Whisks)) Rise(n.Whisks ? bowl + new Vector3(0, .06f, 0) : At(Vector3.Lerp(new(-.60f, F, .06f), Mine, slide) + new Vector3(0, .07f, 0)), 5, .26f, .035f, .16f, 90); } if (Steam.Count > 0) Steam.Draw(canvas.Scene);
    }
    private const string Id = "denzo/host";

    /// <summary>The cup in both hands, for whoever sits there. True when the blade is outside.</summary>
    public static bool Holds(Canvas canvas, ProjectGame w, Blade.Limbs limbs, in Matrix4x4 eyes)
    {
        if (!Games.TryGetValue(w, out var n) || !n.Sits) return false; float lift = Easing.Smooth(float.Lerp(n.LiftBefore, n.Lift, canvas.Blend)); if (lift <= 0 || _coming?.IsCompleted != true) return true;
        // From the mat before the knees to the breast, and from there to the mouth.
        Matrix4x4.Invert(eyes, out var back); var rest = Vector3.Transform(At(Mine), back); float drinks = n.Tilt; var held = new Vector3(0, -.255f, -.36f); var lips = new Vector3(0, -.118f, -.112f); var at = Vector3.Lerp(Vector3.Lerp(rest, held, lift), lips, drinks) + new Vector3(0, .03f * Sin(PI * lift), 0); at += new Vector3(.0015f * Sin(canvas.Time * 1.3f), .002f * Sin(canvas.Time * 1.7f), 0);
        float tip = .10f * lift + 1.02f * drinks; var turn = Matrix4x4.CreateRotationX(tip); var world = Matrix4x4.CreateRotationY(-1.4f + PI * float.Lerp(n.SpinBefore, n.Spin, canvas.Blend) + PI / 2) * turn * Matrix4x4.CreateTranslation(at) * eyes;
        void Add(Mesh mesh, Matrix4x4 m, string id) => canvas.Scene.Batches.Add(new(mesh, [new(m, Vector4.One)]) { FirstPerson = true, Layers = 1 | Blade.Limbs.Layer, Id = id }); foreach (var part in Near_.Value) Add(part, world, "tea-held"); if (n.Level > .02f) { var level = Filled(n.Level); foreach (var part in NearTea.Value) Add(part, level * Matrix4x4.CreateRotationX(-tip * .55f) * turn * Matrix4x4.CreateTranslation(at) * eyes, "tea-held-green"); }
        var up = Vector3.TransformNormal(Vector3.UnitY, turn); var on = at + up * .008f; static Vector3 Flip(Vector3 v) => new(-v.X, v.Y, v.Z); var (a, q, c) = Blade.Limbs.Around(on, up, Vector3.Normalize(new Vector3(.86f, 0, .50f)), .0575f); limbs.Right = (a, q, c, 1); (a, q, c) = Blade.Limbs.Around(Flip(on), up, Vector3.Normalize(new Vector3(.86f, 0, .50f)), .0575f); limbs.Hand = (a, q, c, 1);
        limbs.Bare = true; limbs.Twist = 0; limbs.Shoulders = new(0, -.30f, .06f); limbs.Wide = .06f; limbs.Wring = limbs.Off = limbs.Over = limbs.Falls = 0; limbs.Inside = limbs.Sticks = false; limbs.Draw(canvas.Scene, Blade.Strokes.Low, eyes); (limbs.Right, limbs.Hand, limbs.Bare, limbs.Wide) = (null, null, false, 0); return true;
    }
}
