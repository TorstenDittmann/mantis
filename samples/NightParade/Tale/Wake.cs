using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The first morning. On the road of lanterns Chiyo asks one question, and there are three answers to it, or none. Then one walks into one's
/// own wake. Nobody has seen the hunter yet: one can listen, eat, write a name on the board, and people look up one after the other until it
/// is quiet. What was said on the road, and whether it was true, and what one has overheard, decide what happens after the quiet.
/// </summary>
internal sealed class Wake : Hunt
{
    public override string Id => "wake";
    public override string Title => "Your own wake";
    public override Place Where => Isle.Of("lanterns");
    public override Step[] Steps { get; } = [new("road", Road), new("wake", Feast)];
    public override bool Ready(ProjectGame w) => w.Fact("hunt.ape") is "killed" or "bound" or "settled" && w.Hour is > 4 and < 12 && Far(w.Hunter.Feet, Lantern) < 60;

    // ---------------------------------------------------------------- people

    /// <summary>Somebody at the wake, or Chiyo on the road.</summary>
    internal sealed class Guest(string id, float u, float v, bool sits, float sleepy = 0)
    {
        public readonly string Id = id; public readonly float U = u, V = v, Sleepy = sleepy;
        public Vector3 Feet, Before, Ahead = new(0, 0, 1), Look; public Vector3? Goal;
        /// <summary>From 0 to 1: how sure somebody is that there is a face that ought not to be there.</summary>
        public float Doubt; public int Saw = -1, Told = -1; public bool Sits = sits;
        public bool Knows => Saw >= 0;
        /// <summary>For the picture: something stands on the hands, how far the back is bent, and how far the cloth has slipped from the neck.</summary>
        public bool Holds; public float Bow, Slip;
        /// <summary>What the hands do meanwhile. Whoever works and looks at nothing (a Look of zero) looks at the work.</summary>
        public Folk.Work Does;
        /// <summary>The way home, point by point, and how long until one gets up for it. Behind its last point is a door.</summary>
        public readonly Queue<Vector3> Home = []; public float Hurry = 1; public int Stays; public bool Gone; private int _way;
        public void Tick()
        {
            if (Home.Count > 0 && --Stays < 0) { if (Goal is not { } g || Far(g, Feet) < .5f || ++_way > 1300) { if (Goal == Home.Peek()) { _way = 0; Home.Dequeue(); if (Home.Count == 0) { Gone = true; return; } } Goal = Home.Peek(); } }
            Before = Feet; if (Goal is { } to && Flat(to - Feet) is var way && Length(way) > .25f) { Sits = false; Ahead = Turn(Ahead, Unit(way), .12f); Feet = Ground.Walk(Feet, Scale(Ahead, 1.25f * Hurry / 60), .22f); return; }
            if (Far(Look, Feet) > .3f) Ahead = Turn(Ahead, Unit(Flat(Look - Feet)), Knows ? .035f : .06f);
        }
    }

    /// <summary>What one game remembers of a step that runs.</summary>
    internal sealed class Now
    {
        public Guest? Chiyo; public Guest[] Guests = [], Street = []; public readonly HashSet<string> Heard = []; public int Quiet = -1, Ticks, Ate = -9999, Ask = -1, Wait, Asking = -1, Last, Left = 4, Pick = -1, Stuck, Aside; public int Boy = -1; public bool Lit, Asked, Done; public string Answer = ""; public Vector3 Was;
        public int Eyes => Guests.Count(g => g.Knows && g.Id is not ("kichi" or "suma"));
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); Leavers.Remove(w); }
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); Games.Remove(w); w.Dog.Leave(); }

    // ---------------------------------------------------------------- places

    private static readonly Lazy<IReadOnlyList<Vector3>> Bed = new(() => Isle.Beds.First());
    private static Vector3 Nearest(Vector3 to) => Bed.Value.MinBy(p => Far(p, to));
    /// <summary>The eighth lantern stands beside the road, on the side of the hill.</summary>
    internal static readonly Lazy<(Vector3 At, Vector3 On)> Eighth = new(() => { int i = Enumerable.Range(1, Bed.Value.Count - 2).MinBy(k => Far(Bed.Value[k], Isle.Of("lanterns").At)); var on = Unit(Flat(Bed.Value[i + 1] - Bed.Value[i - 1])); if (Dot(on, Isle.Of("momiji").At - Bed.Value[i]) < 0) on = -on; return (Ground.On(Bed.Value[i] + Scale(Right(on), 3.4f)), on); });
    internal static Vector3 Lantern => Eighth.Value.At;
    /// <summary>The tables stand along the street, where it comes into the town. U goes along it into the town, V to the right.</summary>
    private static readonly Lazy<Vector3> Into = new(() => Unit(Flat(Homes.Momiji.On(0, 0) - Homes.Momiji.On(Homes.Street.Wake, 0))));
    internal static Vector3 On(float u, float v, float up = 0) => Homes.Momiji.On(Homes.Street.Wake - u, u > 32 ? -v - .13f : Homes.Street.Across(v), up);
    internal static Vector3 Along => Into.Value;
    /// <summary>From the houses of the teahouse side out into the street.</summary>
    internal static Vector3 Across => Scale(Right(Along), -1);
    private static Vector3 Board => On(6.7f, 0, 1.25f);
    private static Vector3 Rice => On(6.0f, 0, .62f);
    private static Vector3 Seat => On(-3.9f, -1.55f, .4f);

    // ---------------------------------------------------------------- the road

    private static IEnumerable<Func<bool>> Road(ProjectGame w)
    {
        var n = Of(w); var c = n.Chiyo = new("chiyo", 0, 0, true); n.Lit = true; var (at, on) = Eighth.Value; var spot = Ground.On(at + Scale(on, -.9f) - Scale(Right(on), .35f));
        c.Feet = c.Before = spot; c.Look = at; c.Ahead = Unit(Flat(at - spot)); var beside = Ground.On(spot - Scale(Right(on), .85f) - Scale(on, .2f)); int t = 0;
        // Whoever has answered, stopped there and comes back is not asked a second time.
        n.Answer = w.Fact("wake.told"); if (n.Answer != "") c.Sits = false; else
        {
            // The dog is there first. She has not looked up before it breathes on her hand.
            yield return () => Far(w.Hunter.Feet, spot) < 27; w.Dog.Visit(beside, spot);
            yield return () => { if (w.Dog.Visits) return true; w.Dog.Visit(beside, spot); return ++t > 700; };
            c.Look = beside; t = 0; yield return () => ++t > 40; w.Dog.Visit(beside, spot, true); w.Cue("pant", beside, .6f);
            t = 0; yield return () => ++t > 80 && Far(w.Hunter.Feet, spot) < 6.5f; c.Look = w.Hunter.Feet; w.Speak("“You have a dog,” she says. “Then you are not one.”", 260);
            t = 0; yield return () => { c.Look = w.Hunter.Feet; return ++t > 330; }; w.Speak("“They are burying you just now. That is the smoke.”", 260);
            t = 0; yield return () => { c.Look = w.Hunter.Feet; return ++t > 300; }; c.Sits = false; w.Speak("“Is it dead?”", 100000); n.Asked = true;
            // Whoever goes on without a word has answered too.
            yield return () => { c.Look = w.Hunter.Feet; if (n.Answer == "" && Far(w.Hunter.Feet, spot) > 15) Answer(w, "silent"); return n.Answer != ""; };
            t = 0; yield return () => ++t > 330;
        }
        c.Look = at; t = 0; yield return () => ++t > 70; n.Lit = false; w.Cue("blow", at, 1); w.Dog.Leave();
        t = 0; yield return () => ++t > 80; c.Look = w.Hunter.Feet; if (Far(w.Hunter.Feet, spot) < 12) w.Speak("“I can not come in with you,” she says. “I am supposed to be crying.”", 300);
        t = 0; yield return () => { if (Far(w.Hunter.Feet, spot) < 8) c.Look = w.Hunter.Feet; return Far(w.Hunter.Feet, spot) > 22; };
    }

    private static readonly (PlayerButtons Press, string Key, string Says, string Told)[] Answers = [(Interact, "[look]", "“Yes.”", "killed"), (Reload | Inventory, "[scroll]", "“It is in here.”", "bound"), (Use, "[charm]", "“No.”", "settled")];

    private static void Answer(ProjectGame w, string told)
    {
        var n = Of(w); n.Answer = w.Facts["wake.told"] = told; n.Asked = false; w.Facts["met.chiyo"] = "1"; if (told != "silent" && told != w.Fact("hunt.ape")) w.Facts["wake.lie"] = "1";
        w.Speak(told switch
        {
            "killed" => "She nods for a long time. “Then I was the last one,” she says.",
            "bound" => "She takes one step back from the paper. “Is it asleep?”",
            "settled" => "“My father has told everybody yes,” she says. For a moment she nearly laughs.",
            _ => ""
        }, told == "silent" ? 1 : 320);
    }

    // ---------------------------------------------------------------- the wake

    /// <summary>What people say to each other as long as they do not know. Who comes close enough hears it, each thing once.</summary>
    private static readonly (string By, string Fact, string Text)[] Talk =
    [
        ("gonta", "", "“Did anybody ask for the name?” “I thought that you had.”"),
        ("sada", "", "“A brave hunter.” “Yes. And a very good soup.”"),
        ("genzo", "pay", "“All forty mon went into this?” “The headman says that the dead do not count money.”"),
        ("jinbei", "ran", "“We only put it down for a moment,” says one of the bearers in his sleep."),
        ("suma", "eighth", "“The eighth one is finished,” Granny Suma tells her cup. “It lies in the drawer.”"),
        ("tadasuke", "speech", "“... a person of few words,” the headman tries, under his breath. “No. A person of great courage.”"),
        ("gonta", "", "“And if it did not work?” “Eat.”")
    ];
    // The bearer dreams of the tree in which one met him.
    private static IEnumerable<(string By, string Fact, string Text)> Talks(ProjectGame w) => Talk.Select(t => t.By == "jinbei" && Great.Asides.Dreams(w) is { } dream ? (t.By, t.Fact, dream) : t);
    /// <summary>What everybody knows about the miller. Two of them can not both be right.</summary>
    private static readonly (string By, string Whom, string Text)[] Known =
    [
        ("genzo", "the smith", "“His wheel turned all summer,” says the smith. “I heard it every night.”"),
        ("tadasuke", "the headman", "“The stream was dry all summer,” says the headman. “It stands in the book.”"),
        ("kichi", "the boy", "“It bowed to me,” whispers the boy. “I bowed too. Then it had to go home.”"),
        ("gonta", "the man at the end", "“He buys cucumbers. He does not like cucumbers.”"),
        ("sada", "his neighbour", "“His girl says good evening to the water.”"),
        ("wife", "the mother", "“We fetch our water up here now.”"),
        ("suma", "Granny Suma", "“His father promised things as well,” says Granny Suma."),
        ("otama", "the woman with the jug", "“Twice,” says the woman with the jug.")
    ];
    private const string Paid = "“You have been paid,” says the headman.", Together = "“It turned,” says the smith. “It was dry,” says the headman.", Boy = "“Then who turned it?” asks the boy.";
    /// <summary>Whether one has heard both and can now let them hear each other.</summary>
    private static bool Both(ProjectGame w) => w.Fact("asked.genzo") != "" && w.Fact("asked.tadasuke") == "1" && w.Fact("heard.wheel") == "";
    private static void Ask(ProjectGame w, string id)
    {
        var n = Of(w); n.Last = n.Ticks; var who = n.Guests.First(g => g.Id == id); who.Look = w.Hunter.Feet; w.Cue("cup", who.Feet + new Vector3(0, .5f, 0), .4f);
        if (Both(w) && id is "genzo" or "tadasuke" && w.Fact("asked." + id) != "") { w.Facts["heard.wheel"] = "1"; n.Boy = n.Ticks + 300; w.Speak(Together, 280); n.Guests.First(g => g.Id == "genzo").Look = n.Guests.First(g => g.Id == "tadasuke").Feet; n.Guests.First(g => g.Id == "tadasuke").Look = n.Guests.First(g => g.Id == "genzo").Feet; return; }
        // Who took the money has had what there was to have from the headman.
        bool closed = id == "tadasuke" && w.Fact("wake.pay") == "paid"; n.Left--; w.Facts["asked." + id] = closed ? "paid" : "1"; string text = closed ? Paid : Known.First(k => k.By == id).Text; w.Speak(text, 170 + text.Length * 2);
    }
    /// <summary>Who says a line at the tables, for the picture of the mouth.</summary>
    internal static string? Teller(string text) => text == Paid ? "tadasuke" : text == Boy ? "kichi" : text.Contains("in his sleep") ? "jinbei" : Talk.FirstOrDefault(t => t.Text == text).By ?? Known.FirstOrDefault(t => t.Text == text).By;
    private static Guest[] Everybody() =>
    [
        new("gonta", -4.0f, 2.75f, true, .25f), new("sada", -2.6f, 2.75f, true, .35f), new("otama", -.5f, 2.95f, false), new("genzo", 1.1f, 2.75f, true), new("jinbei", -1.4f, -2.75f, true, 1), new("suma", .6f, -2.75f, true),
        new("kichi", 1.9f, -1.2f, true), new("wife", 2.4f, 2.75f, true, .15f), new("tadasuke", 4.7f, 1.0f, false, .3f), new("oyuki", -6.6f, 4.3f, false)
    ];

    /// <summary>
    /// Not everybody was asked. One sweeps leaves under the maple, one stands at his door and does nothing, and one has just come down the road with his box.
    /// They do their work slowly, and when it gets quiet at the tables, they are quiet too.
    /// </summary>
    private static Guest[] Uninvited() => [new("sada/broom", 12.5f, 2.2f, false), new("gonta/door", 12.4f, -1.9f, false), new("shichi", 33, .2f, false)];
    private static void Street(ProjectGame w, Now n)
    {
        for (int i = 0; i < n.Street.Length; i++)
        {
            var g = n.Street[i]; g.Tick(); bool hush = n.Quiet >= 0 && n.Ticks > n.Quiet + 50 + i * 35 && !n.Done; if (hush) { g.Goal = null; g.Look = On(2, 0); continue; }
            int k = n.Ticks + i * 210, turn = k / 460;
            if (i == 0) { g.Hurry = .5f; g.Goal = On(12.5f + turn % 3 * 1.3f, 2.2f - turn % 2 * .7f); g.Look = g.Goal.Value + Scale(Along, turn % 2 == 0 ? .6f : -.6f) + Scale(Right(Along), -.5f); }
            else if (i == 1) g.Look = turn % 3 == 0 ? On(2, 0) : n.Street[0].Feet;
            else { g.Hurry = .62f; g.Goal = On(14.2f, -1.2f); g.Look = n.Street[1].Feet; if (Far(g.Feet, g.Goal.Value) < 1) g.Goal = null; }
        }
    }

    private static IEnumerable<Func<bool>> Feast(ProjectGame w)
    {
        var n = Of(w); n.Guests = Everybody(); n.Street = Uninvited(); foreach (var g in n.Street) { g.Feet = g.Before = On(g.U, g.V); g.Look = On(2, 0); g.Ahead = Scale(Along, -1); } foreach (var g in n.Guests) { g.Feet = g.Before = On(g.U, g.V); g.Look = Table(g); g.Ahead = Unit(Flat(g.Look - g.Feet)); }
        // "hunt:wake:wake:home" is for pictures of the end: everybody goes home at once.
        if (Show.Stage?.StartsWith("hunt:wake:wake:home") == true) { foreach (var g in n.Guests.Concat(n.Street)) { Leave(g); Leaving(w).Add(g); } n.Guests = []; n.Street = []; yield return () => false; }
        // Whoever stopped after the pay comes back to the same tables. Nobody pays twice, and what has been asked stays asked.
        int t = 0; if (w.Fact("wake.pay") is var pay && pay != "")
        {
            n.Answer = pay; n.Quiet = n.Ticks; n.Left = Math.Max(0, 4 - n.Guests.Count(g => w.Fact("asked." + g.Id) != "")); foreach (var g in n.Guests) g.Saw = 0;
            n.Chiyo = new("chiyo", 0, 0, false) { Feet = On(-5.2f, .3f), Before = On(-5.2f, .3f), Look = On(4, 0) }; yield return () => ++t > 60;
        }
        else
        {
            yield return () => n.Quiet >= 0 || Far(w.Hunter.Feet, On(0, 0)) < 13;
            w.Dog.Visit(On(-7.4f, -.6f), On(0, 0));
            yield return () => n.Quiet >= 0; w.Speak("", 0); foreach (var g in n.Guests) if (!g.Knows && g.Id != "jinbei") g.Told = n.Ticks + 10 + g.Id.Length * 9;
            // Nobody says anything, and neither does the game. That is the whole scene.
            yield return () => n.Ticks > n.Quiet + 430; var c = n.Chiyo = new("chiyo", 0, 0, false); c.Feet = c.Before = On(-15, .4f); c.Goal = On(-5.2f, .3f); t = 0;
            yield return () => { c.Look = On(4, 0); return ++t > 720 || Far(c.Feet, c.Goal!.Value) < .5f; };
            string told = w.Fact("wake.told"); foreach (var g in n.Guests) g.Look = c.Feet;
            w.Speak(told switch { "killed" => "“It is dead,” says Chiyo. “I asked.”", "bound" => "“It is in there,” says Chiyo. “In the paper, on the back.”", "settled" => "“It is alive,” says Chiyo. “And the hunter came back all the same.”", _ => "“I asked,” says Chiyo. “I got no answer.”" }, 270);
            t = 0; yield return () => ++t > 300; foreach (var g in n.Guests) g.Look = w.Hunter.Feet; Turned(w, n, told);
            t = 0; yield return () => ++t > 330; var old = n.Guests.First(g => g.Id == "oyuki");
            if (w.Fact("wake.lie") != "") { old.Goal = w.Hunter.Feet - Scale(w.Hunter.Ahead, 1.3f); t = 0; yield return () => ++t > 420 || Far(old.Feet, w.Hunter.Feet) < 1.9f; old.Goal = null; old.Look = w.Hunter.Feet; w.Speak("“That is not what I saw,” says Oyuki.", 300); t = 0; yield return () => ++t > 340; }
            var head = n.Guests.First(g => g.Id == "tadasuke"); if (Far(head.Feet, w.Hunter.Feet) > 3) { head.Goal = w.Hunter.Feet + Scale(Unit(Flat(head.Feet - w.Hunter.Feet)), 1.9f); t = 0; yield return () => ++t > 500 || Far(head.Feet, w.Hunter.Feet) < 2.4f; head.Goal = null; }
            head.Look = w.Hunter.Feet; w.Speak("“We have already eaten,” says the headman. “All forty mon of it.”", 100000); n.Ask = n.Ticks;
            yield return () => { head.Look = w.Hunter.Feet; return n.Answer != "" || Far(w.Hunter.Feet, On(0, 0)) > 34; }; if (n.Answer == "") { w.Facts["wake.pay"] = "left"; w.Speak("", 0); } n.Ask = -1;
            t = 0; yield return () => ++t > 420; if (n.Answer == "eighth") { foreach (var g in n.Guests) g.Look = Table(g); n.Guests.First(g => g.Id == "suma").Look = w.Hunter.Feet; }
        }
        t = 0; yield return () => ++t > 160; bool near = Far(w.Hunter.Feet, On(0, 0)) < 16; bool open = w.Fact("hunt.mill") is "" or "asked"; if (near) w.Speak(open ? "“The miller sat here all night,” says the woman with the jug. “He asked me twice what you cost.”" : "“The miller sat here all night,” says the woman with the jug. “He told nobody that he knew you.”", 340);
        // They want to go home, and nobody gets up first. Until then one can ask them, and four answers are all that one gets.
        // Whoever has been at the pond before knows more about it than they do.
        if (near && open)
        {
            t = 0; yield return () => ++t > 200; foreach (var g in n.Guests) { g.Goal = null; g.Look = Table(g); } n.Asking = n.Last = n.Ticks;
            yield return () => Far(w.Hunter.Feet, On(0, 0)) > 17 || n.Ticks - n.Last > (n.Left > 0 ? 1000 : Both(w) ? 900 : 260); n.Asking = -1;
        }
        w.Dog.Leave(); n.Done = true;
        t = 0; yield return () => ++t > 260 || Far(w.Hunter.Feet, On(0, 0)) > 40;
        // It is over. One after the other gets up and goes through a door, and in the end somebody stands there who has none.
        var rest = Leaving(w); rest.Clear(); foreach (var g in n.Guests.Concat(n.Street)) { g.Goal = null; g.Hurry = 1; Leave(g); rest.Add(g); } n.Street = []; if (n.Chiyo is { } girl) { girl.Goal = null; Leave(girl); rest.Add(girl); } n.Guests = []; n.Chiyo = null;
        t = 0; yield return () => ++t > 420 || Far(w.Hunter.Feet, On(0, 0)) > 40; w.Finish(Verdict.None);
    }
    /// <summary>Who is still on the way home from the wake. They go on walking when the contract has ended.</summary>
    internal static List<Guest> Leaving(ProjectGame w) => Leavers.GetValue(w, _ => []); private static readonly ConditionalWeakTable<ProjectGame, List<Guest>> Leavers = [];
    /// <summary>Where the oldest bride stands when everybody has gone.</summary>
    internal static Vector3 Alone => On(9.4f, -1.0f);
    private static void Leave(Guest g)
    {
        float side = g.Feet is var at && Dot(at - On(0, 0), Right(Along)) < 0 ? -1 : 1; (int House, int Order) = g.Id switch { "gonta" => (14, 0), "sada" => (14, 1), "jinbei" => (24, 2), "wife" => (24, 3), "kichi" => (24, 4), "genzo" => (22, 1), "otama" => (15, 0), "suma" => (23, 5), "oyuki" => (0, 1), "sada/broom" => (13, 2), "gonta/door" => (22, 0), "shichi" => (15, 6), _ => (31, g.Id == "chiyo" ? 6 : 5) }; g.Stays = 20 + Order * 55;
        float u = Dot(g.Feet - On(0, 0), Along); g.Home.Enqueue(On(u, side * 3.15f)); if (House == 0) { g.Home.Clear(); g.Home.Enqueue(On(u, side * 3.15f)); g.Home.Enqueue(On(8.6f, side * 3.15f)); g.Home.Enqueue(Alone); return; }
        var door = House == 31 ? (At: Town.Head, Out: Town.Out(false)) : House == 23 ? (At: Town.Suma, Out: Town.Out(true)) : Homes.Momiji.Doors.First(d => d.House == House) is var d ? (d.At, d.Out) : default; float to = Dot(door.At - On(0, 0), Along), across = Dot(door.At - On(0, 0), Right(Along));
        // Round the end of the tables, if the door is on the other side.
        if (House == 31 || across * side < 0) { float end = to > 0 || House == 31 ? 8.6f : -6.2f; g.Home.Enqueue(On(end, side * 3.15f)); if (House == 31) g.Home.Enqueue(On(12, 0)); else g.Home.Enqueue(On(end, -side * 3.15f)); }
        if (House != 31) g.Home.Enqueue(On(to, MathF.Sign(across) * 3.15f)); g.Home.Enqueue(Ground.On(door.At + Scale(door.Out, .1f)));
    }
    /// <summary>One tick for those who go home. Each door is heard.</summary>
    internal static void Walk(ProjectGame w) { var rest = Leaving(w); foreach (var g in rest) { if (g.Stays == 0 && g.Sits) w.Cue("bench", g.Feet, .6f); g.Tick(); if (g.Gone && g.Id != "oyuki") w.Cue("door", g.Feet, .7f); } if (rest.RemoveAll(g => g.Gone && g.Id != "oyuki") > 0 && rest.Count(g => g.Id != "oyuki") == 0) w.Cue("last-broom", On(3, 1.5f), .8f); }

    /// <summary>From six to eight the sun stands behind whoever comes in from the ridge. The own shadow is there first: this long, and this way.</summary>
    private const float Shade = 8; private static Vector3 Falls => Unit(Along + Scale(Right(Along), .25f));
    /// <summary>Whether the shadow of the hunter lies on the table before this guest.</summary>
    private static bool Shaded(ProjectGame w, Guest g)
    {
        if (w.Hour is < 6 or > 8 || w.Weather is "rain" or "snow") return false; var h = w.Hunter; var at = Table(g) - h.Feet; float s = Math.Clamp(Dot(Flat(at), Falls), 0, h.Crouched ? Shade * .6f : Shade); return s > .8f && Far(Table(g), h.Feet + Scale(Falls, s)) < .55f;
    }
    private static Vector3 Table(Guest g) => g.Id switch { "tadasuke" => Board, "kichi" => On(-7, 0), "oyuki" => On(0, 2), _ => On(g.U, g.V > 0 ? 1.9f : -1.9f) };

    /// <summary>What the answer from the road does to the people here.</summary>
    private static void Turned(ProjectGame w, Now n, string told)
    {
        Guest Who(string id) => n.Guests.First(g => g.Id == id);
        switch (told)
        {
            case "killed": Who("oyuki").Goal = On(-30, 6); w.Speak("Behind you somebody puts a full cup down and leaves.", 300); break;
            case "bound": foreach (var g in n.Guests) if (g.Id is not ("suma" or "jinbei" or "kichi" or "oyuki") && Far(g.Feet, w.Hunter.Feet) < 5.5f) g.Goal = Ground.On(g.Feet + Scale(Unit(Flat(g.Feet - w.Hunter.Feet)), 1.7f)); w.Cue("wood", On(0, 1), .9f); break;
            case "settled": foreach (string id in (string[])["gonta", "sada", "wife"]) Who(id).Goal = On(16 + id.Length, 5); w.Speak("One hears the bars being put across the doors.", 330); break;
        }
    }

    /// <summary>How many still talk on each side of the table. Whoever has seen the hunter does not finish the sentence, and Jinbei snores on.</summary>
    private static void Murmur(ProjectGame w, Now n)
    {
        if (n.Guests.Length == 0) return; float Talks(int side) { var there = n.Guests.Where(g => g.V * side > 0 && g.Sleepy < 1).ToArray(); return there.Count(g => !g.Knows) / (float)there.Length; }
        w.Table.Talk(On(-.5f, 2.5f, 1), Talks(1), On(1.2f, -2, 1), Talks(-1), n.Guests.FirstOrDefault(g => g.Id == "jinbei") is { Sits: true } sleeper ? sleeper.Feet + new Vector3(0, .8f, 0) : null);
    }

    /// <summary>It gets quiet at once, whoever has or has not looked up.</summary>
    private static void Hush(ProjectGame w) { var n = Of(w); if (n.Quiet < 0) { n.Quiet = n.Ticks; w.Facts["wake.come"] = "1"; } }

    public override void Tick(ProjectGame w)
    {
        // Who goes to the mill instead has missed it. They did not wait.
        if (w.Hunter.Feet is var here && Far(here, Isle.Of("mill").At) < 40) { w.Finish(Verdict.None); return; }
        var n = Of(w); n.Ticks++; if (n.Ticks == n.Boy) { w.Speak(Boy, 230); foreach (var g in n.Guests) g.Look = g.Id == "kichi" ? w.Hunter.Feet : n.Guests.First(k => k.Id == "kichi").Feet; n.Last = n.Ticks; } n.Chiyo?.Tick(); foreach (var g in n.Guests) g.Tick(); Street(w, n); Murmur(w, n); if (n.Guests.Length == 0 || n.Quiet >= 0) { foreach (var g in n.Guests) if (g.Told == n.Ticks && !g.Knows) { g.Saw = n.Ticks; g.Look = w.Hunter.Feet; } else if (g.Knows && n.Ask < 0 && n.Quiet + 700 > n.Ticks) g.Look = w.Hunter.Feet; return; }
        var h = w.Hunter; float eats = n.Ticks - n.Ate < 1100 ? .30f : 1, moves = (h.Crouched ? .4f : h.Noise > .7f ? 2.6f : h.Noise > .3f ? 1.25f : .8f) * (w.Fact("sandals") != "" ? .6f : 1);
        foreach (var g in n.Guests)
        {
            if (g.Knows) { g.Look = h.Feet; continue; }
            if (g.Told == n.Ticks) { g.Saw = n.Ticks; continue; }
            float far = Far(g.Feet, h.Feet), front = Dot(g.Ahead, Unit(Flat(h.Feet - g.Feet))); if (g.Sleepy >= 1 || far > 10) continue;
            // Somebody who sits there and eats is a guest. Somebody who runs is not.
            float sees = far < .9f ? 1.4f : front > .35f ? 1 - far / 11 : front > -.2f ? .25f * (1 - far / 8) : 0;
            // A shadow on the table that belongs to none of those who sit there. One looks for whose it is, also behind oneself.
            if (Shaded(w, g)) { sees = MathF.Max(sees, .85f); if (g.Doubt < .3f) g.Doubt = .3f; }
            g.Doubt = Math.Clamp(g.Doubt + (sees > 0 ? sees * eats * moves * (1 - g.Sleepy * .6f) / 330 : -.0012f), 0, 1);
            if (g.Doubt > .45f && n.Ticks % 90 < 40) g.Look = h.Feet; else if (g.Told < 0) g.Look = Table(g);
            if (g.Doubt < 1) continue;
            g.Saw = n.Ticks; if (g.Id == "kichi") { w.Speak("The boy sees you, and puts a finger to his lips.", 220); continue; } if (g.Id == "suma") continue;
            w.Cue("gasp", g.Feet + new Vector3(0, 1.1f, 0), .25f);
            // Whoever sits next to a face like that looks where it looks.
            foreach (var other in n.Guests) if (!other.Knows && other.Told < 0 && other.Sleepy < 1 && other.Id is not ("suma" or "kichi" or "oyuki") && Far(other.Feet, g.Feet) < 2.7f) other.Told = n.Ticks + 170 + other.Id.Length * 13;
        }
        if (n.Eyes >= 4) { Hush(w); return; }
        // Talk goes on, and it carries about three steps.
        if (w.VoiceTicks == 0 && n.Ticks > 200 && ++n.Wait > 70) foreach (var (by, fact, text) in Talks(w)) if (!n.Heard.Contains(text) && n.Guests.First(g => g.Id == by) is { Knows: false } g && Far(g.Feet, h.Feet) < 3.7f) { n.Heard.Add(text); n.Wait = 0; if (fact != "") w.Facts["heard." + fact] = "1"; w.Speak(text, 150 + text.Length * 2); break; }
    }

    // ---------------------------------------------------------------- the hands

    internal static readonly (string Name, string Called, string Book)[] People =
    [
        ("Nagi", "the calm", "When the wind lies down and the sea is flat."), ("Sora", "the sky", "Empty, and never the same."), ("Rin", "the cold", "The kind that makes the air ring."),
        ("Akira", "the clear", "Bright, as after rain."), ("Kaoru", "the scent", "Somebody was here just now."), ("Haru", "the spring", "It comes late to this island.")
    ];
    /// <summary>The name that stands on the board, or empty.</summary>
    public static string Name(ProjectGame w) => w.Fact("name");
    public override Riddle? Riddle(ProjectGame w) => w.Fact("hunt.wake") != "wake" ? null : new([], People, Array.FindIndex(People, p => p.Name == Name(w)), Name(w) != "" ? "It is written." : Far(w.Hunter.Feet, Board) < 3.5f ? "" : "The brush lies in front of the board.", i =>
    {
        w.Facts["name"] = People[i].Name; w.Reading = false; w.Cue("brush", Board, .9f); foreach (var g in Of(w).Guests) if (g.Id is "tadasuke" && !g.Knows && g.Told < 0) g.Told = Of(w).Ticks + 260;
    });

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.Guests.Length == 0 || n.Ask >= 0) yield break;
        if (n.Asking >= 0)
        {
            foreach (var (by, whom, _) in Known)
            {
                var g = n.Guests.First(x => x.Id == by); bool both = by is "genzo" or "tadasuke" && Both(w); if (Far(g.Feet, w.Hunter.Feet) > 3 || !both && (n.Left <= 0 || w.Fact("asked." + by) != "")) continue;
                yield return new("wake.ask." + by, g.Feet + new Vector3(0, g.Sits ? .95f : 1.45f, 0), both ? by == "genzo" ? "“The headman says that it was dry.”" : "“The smith says that it turned.”" : "Ask " + whom + " about the miller", x => Ask(x, by)) { Reach = 2.5f };
            }
            if (Name(w) != "") yield break;
        }
        if (n.Quiet < 0 && n.Ate < 0) yield return new("wake.eat", Seat, "Sit down and eat", g => { Of(g).Ate = Of(g).Ticks; g.Facts["wake.ate"] = "1"; g.Hunter.Health = MathF.Min(100, g.Hunter.Health + 40); g.Cue("wood", Seat, .4f); g.Tell("It is still warm.", 140); }) { Reach = 2.3f };
        if (Name(w) == "") yield return new("wake.name", Board, "Write your name on it", g => { g.Unroll(); g.Focus = 0; }) { Reach = 2.4f };
        else if (w.Fact("wake.board") == "") yield return new("wake.board", Board, "Take it along", g => { g.Facts["wake.board"] = "1"; g.Cue("wood", Board, .8f); Hush(g); }) { Reach = 2.4f };
        if (w.Fact("wake.rice") == "") yield return new("wake.rice", Rice, "Eat the rice of the dead", g => { g.Facts["wake.rice"] = "1"; g.Cue("wood", Rice, .5f); Hush(g); }) { Reach = 2.2f };
        if (n.Quiet >= 0) yield break; Vector3 Face(string id) { var g = n.Guests.First(x => x.Id == id); return g.Feet + new Vector3(0, g.Sits ? .95f : 1.45f, 0); }
        yield return new("wake.jinbei", Face("jinbei"), "Wake him", g => { var j = n.Guests.First(x => x.Id == "jinbei"); j.Saw = n.Ticks; j.Sits = false; g.Cue("scream", j.Feet, .8f); Hush(g); }) { Reach = 2.2f };
        yield return new("wake.headman", Face("tadasuke"), "Thank him for the speech", g => { n.Guests.First(x => x.Id == "tadasuke").Saw = n.Ticks; g.Facts["wake.thanked"] = "1"; g.Cue("wood", Board, 1); Hush(g); }) { Reach = 2.4f };
    }

    /// <summary>What one can say now: the key, the words, and what they do.</summary>
    private static (PlayerButtons Press, string Key, string Says, string Does)[] Sayings(ProjectGame w)
    {
        var n = Of(w); if (n.Asked) return Answers; if (n.Ask < 0) return [];
        (PlayerButtons, string, string, string)[] all = [(Interact, "[look]", "“Then pay me again.”", "paid"), (Reload | Inventory, "[scroll]", "“Keep it.”", "kept"), (Use, "[charm]", "“For whom is the eighth one?”", "eighth")];
        return w.Fact("heard.eighth") != "" ? all : all[..2];
    }
    public override (string Do, string Then)[]? Choices(ProjectGame w) => [.. Sayings(w).Select(s => ($"{s.Key} {s.Says}", ""))];
    public override bool Asks(ProjectGame w) => Sayings(w).Length > 0;

    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); foreach (var (press, _, _, does) in Sayings(w))
        {
            if ((input.Pressed & press) == 0) continue; if (n.Asked) { Answer(w, does); return true; }
            n.Answer = w.Facts["wake.pay"] = does; n.Ask = -1;
            w.Speak(does switch
            {
                "paid" => "His hat goes round. Everybody puts a coin in it, and nobody looks at you.",
                "kept" => "He takes out his book and writes it down. He writes everything down.",
                _ => "Nobody looks at Chiyo."
            }, 330); if (does == "paid") Town.Pay(w, 40); return true;
        }
        // Steel at a table is heard by everybody.
        if ((input.Pressed & (Fire | Vault)) != 0 && n.Guests.Length > 0 && Far(w.Hunter.Feet, On(0, 0)) < 11) Hush(w);
        return Asks(w);
    }

    public override void Draw(ProjectGame w, Canvas canvas) => WakePicture.Draw(w, Of(w), canvas);

    // ---------------------------------------------------------------- the pilot

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Stuck > 0) { } PlayerCommand Press(PlayerButtons b) => w.Tick % 24 == 0 ? new(Held: b, Pressed: b) : default;
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to, bool run)
        {
            n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 40 : -40; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside);
            return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: run ? Sprint : None));
        }
        PlayerCommand Go(Vector3 to, bool run) { if (Far(to, h.Feet) < 14) return Walk(to, run); int near = Enumerable.Range(0, Bed.Value.Count).MinBy(i => Far(Bed.Value[i], h.Feet)), goal = Enumerable.Range(0, Bed.Value.Count).MinBy(i => Far(Bed.Value[i], to)); return Walk(Bed.Value[Math.Clamp(near + 2 * Math.Sign(goal - near), 0, Bed.Value.Count - 1)], run); }
        PlayerCommand Use_(string id, Vector3 at) => Far(at, h.Feet) > 1.7f ? Go(at, false) : Look(at, w.Offer?.Id == id ? Press(Interact) : default);
        if (n.Pick < 0) n.Pick = (int)(random.Value() * 3.999f);
        if (Asks(w)) { var says = Sayings(w); if (n.Asked && n.Pick == 3) return Go(On(0, 0), true); return Press(says[n.Pick % says.Length].Press & (Interact | Reload | Use)); }
        if (w.Fact("hunt.wake") == "road") return n.Answer != "" || w.Fact("wake.told") != "" ? n.Lit && n.Answer != "silent" ? default : Go(On(0, 0), true) : Far(h.Feet, n.Chiyo?.Feet ?? Lantern) > 4 ? Go(n.Chiyo?.Feet ?? Lantern, true) : Look((n.Chiyo?.Feet ?? Lantern) + new Vector3(0, 1.2f, 0), default);
        if (n.Asking >= 0 && !n.Done)
        {
            // Whoever listens well asks the boy and the two who can not both be right. Others ask whom they stand beside, and go.
            if (w.VoiceTicks > 40) return default; bool Open(string id) => n.Left > 0 && w.Fact("asked." + id) == "" && n.Guests.Any(g => g.Id == id && Far(g.Feet, On(0, 0)) < 11);
            string? next = Both(w) ? Far(h.Feet, n.Guests.First(g => g.Id == "genzo").Feet) < Far(h.Feet, n.Guests.First(g => g.Id == "tadasuke").Feet) ? "genzo" : "tadasuke" : skill < .5f && n.Left < 3 ? null : skill < .5f ? n.Guests.Where(g => Known.Any(k => k.By == g.Id) && Open(g.Id)).MinBy(g => Far(g.Feet, h.Feet))?.Id : ((string[])["kichi", "genzo", "tadasuke", "suma", "gonta", "otama"]).FirstOrDefault(Open);
            return next == null ? default : Use_("wake.ask." + next, n.Guests.First(g => g.Id == next) is var who ? who.Feet + new Vector3(0, who.Sits ? .95f : 1.45f, 0) : default);
        }
        if (n.Quiet < 0 && w.Fact("sandals") == "" && Far(h.Feet, On(0, 0)) > 15) return Use_("road.sandals", Offering.At + new Vector3(0, .12f, 0));
        if (n.Done) return default; if (n.Quiet >= 0 || n.Guests.Length == 0) return Far(h.Feet, On(0, 0)) > 12 ? Go(On(0, 0), true) : default;
        // A careful guest eats, listens, writes a name and only then thanks the headman. A careless one runs in.
        if (skill < .5f) return Use_("wake.headman", n.Guests.First(g => g.Id == "tadasuke").Feet + new Vector3(0, 1.45f, 0));
        if (n.Ate < 0) return Use_("wake.eat", Seat); if (n.Ticks - n.Ate < 500) return default;
        if (w.Fact("heard.eighth") == "" && n.Ticks - n.Ate < 1500) return Far(On(.4f, -.9f), h.Feet) > .6f ? Walk(On(.4f, -.9f), false) : default;
        return Name(w) == "" ? Use_("wake.name", Board) : Use_("wake.headman", n.Guests.First(g => g.Id == "tadasuke").Feet + new Vector3(0, 1.45f, 0));
    }
}
