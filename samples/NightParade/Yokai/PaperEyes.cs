using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;
using static MantisProject.Yokai.PaperHouse;
using Town = MantisProject.Tale.Town;

namespace MantisProject.Yokai;

/// <summary>What the eyes do. Shut: nobody sees them. Wakes: they open. Seeks: they look where they want a black stone. Winces: a wrong one. Answers: the other side lays. Stares: they look at the stone that was moved.
/// Beholds: they look at you. Rushes: the game plays itself. Rests: it is over. Offended: not tonight. Dark: you are carried out.</summary>
internal enum Eyes_ { Shut, Wakes, Seeks, Winces, Answers, Stares, Beholds, Rushes, Rests, Offended, Dark }

/// <summary>
/// "House to let." Sohei made paper and played go, every evening for eleven years, with the headman. The last game was never finished, and now the paper looks at the board.
/// After Toriyama Sekien (1781), who drew eyes in every window of a torn paper door and thought that a player of go may have lived there. There is nobody to fight.
/// Facts: "let" asked, "let.moves" how many moves were laid since, "let.stone" back once the moved stone lies where it lay, "let.wrong", "let.torn" how often the paper tore, "let.leaves" what one did with the six doors:
/// c cut, p pasted, "let.lamp", "let.door", "let.name", "let.paid".
/// </summary>
internal sealed class PaperEyes : Hunt
{
    /// <summary>What the scroll keeps of it. Tale.</summary>
    public override (string Name, string Picture, string Said)? Page(string ending) => ("Mokumokuren", "mokumoku", ending switch { "killed" => "It is only a wall now, and the wind comes in.", "bound" => "Held against the light, this page looks back.", _ => "White won by three points, and both of them sleep." });
    public override string Id => "let"; public override string Title => "House to let";
    private static readonly Lazy<Place> Here_ = new(() => new("let-house", "Momiji", Region.Red, Home.At.X, Home.At.Z, 12, "hunt")); public override Place Where => Here_.Value;
    public override Step[] Steps { get; } = [new("night", Night)];
    public override bool Ready(ProjectGame w) => w.Fact("let") == "asked" && Far(w.Hunter.Feet, Home.At) < 15;
    private static IEnumerable<Func<bool>> Night(ProjectGame w) { yield return () => Of(w).Ends != Verdict.None; w.Finish(Of(w).Ends); }

    // ---------------------------------------------------------------- the game of go

    /// <summary>The last game, from its first stone to its last. Black is Sohei. It stops at <see cref="Stopped"/>, and if nobody cheats white wins by three points.</summary>
    private const string Moves = "qdddppcqcodpdogqhqjpjqiqidckekdiiphphoiomcpcqiqjpjphpgqhoipiohognepfqgqfnpnqfcgdrhpigpfpipopoqhpepeqipoopohpgoeoippqqqhpigoripinjohphfieipkpkohpfqfripjnjmhpfdfeipirhrhprbbgiphegehponpnipgfgghpeeedipjrkrhpegjeipkqlqhphmimiplpnohpoqopipefdfhpdeceipdgcfhpfffggebfipmqmphpcglripndnchpmdmeipodoehpdhchcidnbhnfmflglejdipojnjpkpmhpngphofqnipomilhpfhgiipknlohpolnmipplqmhphd--begc--qpiprqcdhprphlqorn--rlrmsmsnqlrrichchbiplnhdmo--fbebsq----";
    public const int Stopped = 152, Turn = 8, Last = 16; public static readonly (int X, int Y) True = (2, 10), False = (3, 10); public static int Whole_ => Moves.Length / 2;
    public static (int X, int Y)? Move(int k) => k >= Whole_ || Moves[k * 2] == '-' ? null : (Moves[k * 2] - 'a', Moves[k * 2 + 1] - 'a');
    /// <summary>The board after so many moves: 0 empty, 1 black, 2 white.</summary>
    public static byte[] After(int moves)
    {
        var b = new byte[361]; var seen = new int[361]; int mark = 0; var way = new Stack<int>(); var group = new List<int>();
        for (int k = 0; k < Math.Min(moves, Whole_); k++)
        {
            if (Move(k) is not { } m) continue; byte own = (byte)(1 + k % 2); int at = m.Y * 19 + m.X; b[at] = own;
            foreach (int next in Beside(at)) if (b[next] != 0 && b[next] != own)
                {
                    mark++; way.Clear(); group.Clear(); way.Push(next); seen[next] = mark; bool free = false;
                    while (way.Count > 0) { int p = way.Pop(); group.Add(p); foreach (int q in Beside(p)) if (b[q] == 0) free = true; else if (b[q] == b[next] && seen[q] != mark) { seen[q] = mark; way.Push(q); } }
                    if (!free) foreach (int p in group) b[p] = 0;
                }
        }
        return b;
    }
    private static IEnumerable<int> Beside(int p) { if (p % 19 > 0) yield return p - 1; if (p % 19 < 18) yield return p + 1; if (p >= 19) yield return p - 19; if (p < 342) yield return p + 19; }

    // ---------------------------------------------------------------- what is

    internal sealed class Now
    {
        public Eyes_ Mood, Was; public int Ticks, At = -1, Rush; public (int X, int Y) Cursor = (9, 9); public bool Points, Holds; public float Open, OpenBefore, Warm; public Vector3 Gaze = Point(9, 9), GazeBefore = Point(9, 9);
        public byte[] Stones = []; public int Drawn = -1; public (int X, int Y, bool White, Vector3 From)? Flies; public int Fly; public (int X, int Y)? Swept; public float Lid, LidBefore; public Verdict Ends; public bool Hinted; public int Cut = -1, Named;
        public int Plan = -1, Wait, Stuck, Aside, Tries; public Vector3 Trod; public (int X, int Y)? Guess; public int GuessFor = -1; public string Staged = "";
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    public override void Clear(ProjectGame w) { base.Clear(w); var n = Of(w); if (n.Ends == Verdict.None) { Games.Remove(w); Of(w).Staged = n.Staged; } }
    public static int Number(ProjectGame w, string fact) => int.TryParse(w.Fact(fact), out int n) ? n : 0; public static int Laid(ProjectGame w) => Number(w, "let.moves"); public static bool Back(ProjectGame w) => w.Fact("let.stone") == "back";
    public static bool Burns(ProjectGame w) => w.Fact("let.lamp") == "1"; public static string Doors(ProjectGame w) => w.Fact("let.leaves") is { Length: Doors_ } s ? s : "......"; /* Once the game is over the house stands open. */ public static bool Slid(ProjectGame w) => w.Fact("let.door") == "open" || Over(w);
    public static bool Over(ProjectGame w) => w.Fact("hunt.let") is "killed" or "bound" or "settled"; private static bool Late(ProjectGame w) => w.Hour is > 18 or < 5.2f; private static bool Whole(ProjectGame w) => Doors(w) == "......";
    public static float Lid(ProjectGame w, float blend) => Games.TryGetValue(w, out var n) ? n.LidBefore + (n.Lid - n.LidBefore) * blend : 0;
    /// <summary>What lies on the board just now, the moved stone and the one that flies left out.</summary>
    public static byte[] Stones(ProjectGame w)
    {
        var n = Of(w); int moves = w.Fact("hunt.let") == "settled" ? Whole_ : Stopped + Laid(w); bool back = Back(w) || w.Fact("hunt.let") == "settled"; int key = moves * 4 + (back ? 1 : 0) + (n.Holds ? 2 : 0); if (n.Drawn == key) return n.Stones;
        n.Stones = After(moves); if (!back) { n.Stones[True.Y * 19 + True.X] = 0; n.Stones[False.Y * 19 + False.X] = (byte)(n.Holds ? 0 : 2); } n.Drawn = key; return n.Stones;
    }
    /// <summary>The point of the board that the eyes ask for now, in the measure of the house.</summary>
    internal static Vector3 Looked(ProjectGame w) { var n = Of(w); var (x, y) = n.Mood == Eyes_.Stares ? n.Holds ? True : False : Wanted(w); return Point(x, y); }
    private static (int X, int Y) Wanted(ProjectGame w) => Move(Stopped + Laid(w)) ?? (9, 9);

    // ---------------------------------------------------------------- sixty times a second

    public static void Step(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var n = Of(w); var h = w.Hunter; var p = In(h.Feet); bool inside = Within(p); if (n.Staged != "" && (w.Running is PaperEyes || n.Staged is "road" or "guide" or "done" or "cut" or "pasted")) Poses(w, n); n.OpenBefore = n.Open; n.GazeBefore = n.Gaze; n.LidBefore = n.Lid; n.Ticks++; if (n.Cut >= 0 && ++n.Cut > 40) n.Cut = -1;
        Shut(w, h, p); Paid(w); if (h.Seated && inside && h.Wants && n.Mood != Eyes_.Dark) (h.Seated, h.Low) = (false, 1.02f);
        if (n.Fly > 0 && --n.Fly == 0 && n.Flies is { } down) { w.Cue("go-stone", On(Point(down.X, down.Y)), .8f); n.Flies = null; }
        if (w.Running is not PaperEyes) { n.Open = MathF.Max(0, n.Open - .01f); if (n.Mood != Eyes_.Shut && !Over(w)) n.Mood = Eyes_.Shut; return; }
        if (Far(h.Feet, Home.At) > 70 && n.Mood != Eyes_.Dark) { w.Rest("night"); return; }
        Points(w, n, h, p); if (h.JustSwung && inside && p.Z < .2f && In(h.Feet + h.Ahead).Z < p.Z - .55f && n.Mood is not (Eyes_.Dark or Eyes_.Rushes)) Slash(w, n, p);
        float open = 0; var look = Point(9, 9); n.Warm = 0; bool dazzled = inside && h.Lamp.Lit && h.Lamp.Yours;
        switch (n.Mood)
        {
            case Eyes_.Shut: if (inside && Late(w) && Burns(w) && Doors(w).Contains('.') && Ends(w) == null) Go(n, Eyes_.Wakes); break;
            case Eyes_.Wakes: open = Math.Clamp((n.Ticks - 70) / 260f, 0, .7f); look = In(h.Eyes); if (n.Ticks is 72 or 190 or 236 or 270) w.Cue("silk-opens", On(new(.4f * (n.Ticks % 5 - 2), 1.5f, Wall)), .5f); if (n.Ticks > 420) Go(n, Whole(w) ? Next(w) : Eyes_.Beholds); break;
            case Eyes_.Seeks: var to = Wanted(w); look = Point(to.X, to.Y); open = .42f; if (n.Points && h.Seated) { n.Warm = Warmth(n.Cursor, to); open += .55f * n.Warm; } if (n.Ticks % 520 == 300 && n.Named > 0) w.Cue("paper", On(new(0, 1.4f, Wall)), .2f); break;
            case Eyes_.Winces: look = Point(n.Swept?.X ?? 9, n.Swept?.Y ?? 9); open = n.Ticks < 26 ? 1 : 0; if (n.Ticks == 26) Tear(w); if (n.Ticks > 130) { n.Swept = null; Go(n, Number(w, "let.wrong") >= 4 ? Eyes_.Dark : Next(w)); } break;
            case Eyes_.Answers:
                var reply = Move(Stopped + Laid(w)); open = .55f; if (reply is { } r) look = Point(r.X, r.Y);
                if (n.Ticks == 74 && reply is { } a) { (n.Flies, n.Fly) = ((a.X, a.Y, true, Bowl(true)), 46); w.Facts["let.moves"] = (Laid(w) + 1).ToString(); } if (n.Ticks > 160) Go(n, Next(w)); break;
            case Eyes_.Stares: look = n.Holds ? Point(True.X, True.Y) : Point(False.X, False.Y); open = 1; if (n.Points && h.Seated) n.Warm = Warmth(n.Cursor, n.Holds ? True : False); if (!n.Holds) open = .72f + .28f * n.Warm; break;
            case Eyes_.Beholds: look = In(h.Eyes); open = Whole(w) ? .8f : 1; if (Whole(w) && n.Ticks > 330) Go(n, Next(w)); break;
            case Eyes_.Rushes: Rush(w, n, ref look, ref open); break;
            case Eyes_.Rests: look = Point(9, 9); open = MathF.Max(0, .8f - n.Ticks / 420f); if (n.Ticks == 60) w.Tell("White has won by three points. He would have won anyway.", 330); if (n.Ticks > 520) n.Ends = Verdict.Settled; break;
            case Eyes_.Offended: if (!Late(w)) { n.Mood = Eyes_.Shut; w.Facts.Remove("let.name"); } break;
            case Eyes_.Dark: open = 1; look = In(h.Eyes); n.Lid = Math.Clamp(n.Ticks / 70f, 0, 1); if (n.Ticks == 30) { w.Facts.Remove("let.lamp"); w.Cue("blow-hands", On(Lamp), .9f); } if (n.Ticks == 150) Out(w, n); if (n.Ticks > 210) { n.Lid = Math.Clamp(1 - (n.Ticks - 210) / 110f, 0, 1); open = 0; if (n.Ticks > 320) Go(n, Eyes_.Shut); } break;
        }
        if (n.Mood is not (Eyes_.Dark or Eyes_.Wakes or Eyes_.Shut or Eyes_.Offended or Eyes_.Rests) && (!Burns(w) || !inside && p.Z > 6)) { open = 0; if (n.Open < .02f && n.Mood != Eyes_.Rushes) Go(n, Eyes_.Shut); }
        // They cannot bear a bright light, and then they see nothing else.
        if (dazzled && n.Mood is Eyes_.Seeks or Eyes_.Stares) { open *= .22f; look = In(h.Lamp.At); if (dazzled && !n.Hinted && n.Ticks > 200) { n.Hinted = true; w.Tell("They squint at the lantern on your belt, and at nothing else.", 260); } if (!dazzled) { open /= .22f; look = n.Mood == Eyes_.Seeks ? Point(Wanted(w).X, Wanted(w).Y) : n.Holds ? Point(True.X, True.Y) : Point(False.X, False.Y); } }
        n.Open += Math.Clamp(open - n.Open, -.09f, .035f); n.Gaze += Scale(look - n.Gaze, .16f);
    }
    private static float Warmth((int X, int Y) a, (int X, int Y) b) { float d = MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)); return d <= 1.5f ? 1 : Math.Clamp(1 - (d - 1) / 8f, 0, .85f); }
    private static void Go(Now n, Eyes_ mood) => (n.Was, n.Mood, n.Ticks) = (n.Mood, mood, 0);
    private static Eyes_ Next(ProjectGame w) => Laid(w) >= Turn && !Back(w) ? Eyes_.Stares : Laid(w) > Last ? Eyes_.Rushes : Laid(w) % 2 == 1 ? Eyes_.Answers : Eyes_.Seeks;
    private static Vector3 Bowl(bool white) => new(white ? Board.X - .34f : Board.X + .34f, F + .10f, white ? Board.Z - .22f : Board.Z + .20f);

    /// <summary>Where on the board one looks.</summary>
    private static void Points(ProjectGame w, Now n, Hunter h, Vector3 p)
    {
        n.Points = false; if (!h.Seated || !Within(p)) return; var eye = In(h.Eyes); var far = In(h.Eyes + h.Sight) - eye; if (far.Y > -.1f) return; float t = (F + Top - eye.Y) / far.Y; var at = eye + Scale(far, t); if (t is < 0 or > 1.7f) return;
        int x = (int)MathF.Round((at.X - Board.X) / Across) + 9, y = (int)MathF.Round((at.Z - Board.Z) / Along) + 9; if (x is < 0 or > 18 || y is < 0 or > 18) return; (n.Points, n.Cursor) = (true, (x, y));
    }

    private static void Lay(ProjectGame w)
    {
        var n = Of(w); if (!n.Points || n.Fly > 0) return; var c = n.Cursor; var hand = In(w.Hunter.Eyes + Scale(w.Hunter.Ahead, .28f)) - new Vector3(0, .34f, 0);
        if (n.Holds) { if (Warmth(c, True) >= 1) { n.Holds = false; w.Facts["let.stone"] = "back"; (n.Flies, n.Fly) = ((True.X, True.Y, true, hand), 26); Go(n, Eyes_.Beholds); w.Hush(); } else { n.Holds = false; Wrong(w, n, c, true); } return; }
        if (n.Mood == Eyes_.Seeks && Warmth(c, Wanted(w)) >= 1) { var at = Wanted(w); (n.Flies, n.Fly) = ((at.X, at.Y, false, hand), 22); w.Facts["let.moves"] = (Laid(w) + 1).ToString(); Go(n, Laid(w) > Last ? Eyes_.Rushes : Eyes_.Answers); return; }
        if (n.Mood is Eyes_.Seeks or Eyes_.Stares) Wrong(w, n, c, false);
    }
    private static void Wrong(ProjectGame w, Now n, (int X, int Y) at, bool white) { w.Facts["let.wrong"] = (Number(w, "let.wrong") + 1).ToString(); n.Swept = at; (n.Flies, n.Fly) = ((at.X, at.Y, white, In(w.Hunter.Eyes) - new Vector3(0, .4f, .25f)), 14); Go(n, Eyes_.Winces); }
    private static void Tear(ProjectGame w) { int torn = Number(w, "let.torn") + 1; w.Facts["let.torn"] = torn.ToString(); w.Cue("paper-tears", On(new(torn % 2 == 0 ? -1 : 1.2f, 1.5f, Wall)), .9f); if (torn == 1) w.Once("The stone rolls into your lap. In the wall the paper tears, and there are more of them.", 260); }

    private static void Rush(ProjectGame w, Now n, ref Vector3 look, ref float open)
    {
        open = .75f; int k = Stopped + Laid(w); if (Move(k) is { } next) look = Point(next.X, next.Y); if (n.Ticks < 60) return; if (n.Rush > 0) { n.Rush--; return; }
        if (k >= Whole_) { Go(n, Eyes_.Rests); return; }
        // First as people play, and then faster than two pairs of hands could.
        int gone = Laid(w) - Last; n.Rush = Math.Max(5, 44 - gone * 2); if (Move(k) is { } m) { (n.Flies, n.Fly) = ((m.X, m.Y, k % 2 == 1, Bowl(k % 2 == 1)), Math.Min(26, n.Rush)); } w.Facts["let.moves"] = (Laid(w) + 1).ToString();
    }

    private static void Out(ProjectGame w, Now n)
    {
        var h = w.Hunter; h.Seated = false; h.Feet = h.FeetBefore = Ground.On(On(-1.3f, 0, 5.4f)); w.Hour = 6.1f; w.Facts["let.wrong"] = "0"; w.Facts.Remove("let.door"); n.Holds = false; w.Tell("Somebody has carried you out and laid you before the door. Your sandals stand beside you, side by side.", 360);
    }

    /// <summary>Whoever strikes at the paper cuts the door in front of them from the top to the bottom.</summary>
    private static void Slash(ProjectGame w, Now n, Vector3 p)
    {
        var ahead = In(w.Hunter.Feet + w.Hunter.Ahead) - p; float x = p.X + ahead.X / MathF.Max(.2f, -ahead.Z) * (p.Z - Wall); int leaf = Math.Clamp((int)((x + X) / .894f), 0, Doors_ - 1); if (p.Z - Wall > 1.7f) return; Did(w, leaf, 'c'); w.Cue("paper-tears", On(new(x, 1.4f, Wall)), 1); n.Cut = 0;
    }
    private static void Did(ProjectGame w, int leaf, char what)
    {
        var n = Of(w); var all = Doors(w).ToCharArray(); bool first = Whole(w); all[leaf] = what; w.Facts["let.leaves"] = new string(all); if (first) { n.Holds = false; if (n.Open > .05f) Go(n, Eyes_.Beholds); w.Tell(what == 'c' ? "Nobody cries out. The others only open wider." : "Under the wet paper it goes on blinking for a while.", 280); }
        if (Ends(w) is { } end) { n.Ends = end; w.Tell(end == Verdict.Killed ? "Now it is only a wall with holes. The house is dry, quiet and well situated." : "The wall is white. When the lamp stands behind you, something in it does not quite lie flat.", 340); }
    }
    private static Verdict? Ends(ProjectGame w) { var all = Doors(w); return all.Contains('.') ? null : all.Count(c => c == 'c') >= 3 ? Verdict.Killed : Verdict.Bound; }

    /// <summary>A shut door is as hard as the wall beside it.</summary>
    private static void Shut(ProjectGame w, Hunter h, Vector3 p) { if (Slid(w) || p.X is < -1.95f or > -.1f || p.Z is < 3.1f or > 4.0f || p.Y > 2) return; h.Feet = On(p.X, 0, p.Z > 3.55f ? 4.0f : 3.1f) with { Y = h.Feet.Y }; }

    // ---------------------------------------------------------------- what the headman says

    private const string Won = "“I won the last game,” says the headman. “He could not bear it.”", Three = "“By three points?” He counts out twenty mon. Then he counts them again.", Let = "“Now one can let it,” says the headman, and counts out twenty mon.", White = "“New paper,” says the headman. “How clean it is.” He counts out twenty mon.", Ten = "“You asked it for the wrong name,” says the headman. “One heard it as far as here.” He keeps ten of the twenty.";
    public static string? Says(ProjectGame w)
    {
        string end = w.Fact("hunt.let"); if (w.Fact("let") != "asked") return null;
        if (Over(w)) return w.Fact("let.paid") != "" ? end == "settled" && w.Hour > 15 ? "“I would have won without it,” says the headman. He does not say it to you." : null : w.Fact("let.fined") != "" ? Ten : end switch { "killed" => Let, "bound" => White, _ => Three };
        return Won;
    }
    private static void Paid(ProjectGame w) { if (w.VoiceTicks > 0 && w.Fact("let.paid") == "" && w.Voice is Three or Let or White or Ten && w.VoiceTicks > 0) { w.Facts["let.paid"] = "1"; Town.Pay(w, w.Voice == Ten ? 10 : 20); } if (w.Voice == Won) w.Facts["let.lie"] = "1"; }

    // ---------------------------------------------------------------- the hands

    internal static readonly Vector3 Leaf_ = new(-1.32f, 1.15f, 3.62f), Cups = Jar + new Vector3(.24f, .05f, 0), Strokes = new(X - .1f, 1.32f, Wall + 1.83f), Pile = new(2.3f, F + .24f, -.62f), Script = new(0, 1.42f, Wall);
    public static IEnumerable<Handle> Handles_(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || Far(w.Hunter.Feet, Home.At) > 12) yield break; var n = Of(w); var h = w.Hunter; var p = In(h.Feet); bool inside = Within(p), runs = w.Running is PaperEyes;
        if (!h.Seated && !Over(w)) yield return new("let.door", On(Slid(w) ? Leaf_ + new Vector3(.55f, 0, 0) : Leaf_), Slid(w) ? "Slide the door shut" : "Slide the door open", g => { if (Slid(g)) g.Facts.Remove("let.door"); else g.Facts["let.door"] = "open"; g.Cue("door", On(Leaf_), .7f); }) { Reach = 2.1f };
        if (!inside) yield break;
        if (!h.Seated || !n.Points) yield return new("let.lamp", On(Lamp + new Vector3(0, .35f, 0)), Burns(w) ? "Put out the lamp" : "Light the lamp", g => { if (Burns(g)) { g.Facts.Remove("let.lamp"); g.Cue("blow-hands", On(Lamp), .6f); } else { g.Facts["let.lamp"] = "1"; g.Cue("burn", On(Lamp), .25f); } }) { Reach = 2.5f };
        if (h.Seated)
        {
            if (runs && !Late(w) && n.Mood == Eyes_.Shut) yield return new("let.dusk", On(Point(9, 9)), "Wait for the evening", g => { g.Hour = 18.8f; g.Cue("breath", g.Hunter.Eyes, .3f); }) { Reach = 2.5f };
            else if (runs && n.Points && n.Fly == 0 && n.Mood is Eyes_.Seeks or Eyes_.Stares && runs)
            {
                var at = On(Point(n.Cursor.X, n.Cursor.Y)); bool that = n.Mood == Eyes_.Stares && !n.Holds && Warmth(n.Cursor, False) >= 1; if (that) yield return new("let.take", at, "Take up the white stone", g => { var m = Of(g); m.Holds = true; m.Ticks = 0; g.Cue("cup", at, .4f); g.Tell("Under every other stone the wood is clean. Under this one lies dust.", 300); }) { Reach = 2.2f };
                else if (n.Holds || Stones(w)[n.Cursor.Y * 19 + n.Cursor.X] == 0) yield return new("let.lay", at, n.Holds ? "Lay the white stone here" : "Lay a black stone here", Lay) { Reach = 2.2f };
            }
            if (Named(w, n)) yield return Name_(); yield break;
        }
        // Whoever has pasted or cut one door has given another answer. Nobody lays stones with them any more.
        if (runs && !Whole(w) && p.Z < 1.2f && Far(p, Mine) < 1.6f) w.Once("The stones lie as they lay. Nobody plays with somebody who does that to a door.", 260);
        if (runs && Whole(w) || Over(w)) if (p.Z < 1.2f) yield return new("let.sit", On(Mine + new Vector3(0, .05f, 0)), "Sit down at the board", g => { var m = g.Hunter; m.Feet = m.FeetBefore = On(Mine + new Vector3(0, 0, .02f)); (m.Seated, m.Low) = (true, .80f); m.Pitch = -.62f; var way = On(0, 0, -1) - On(0, 0, 0); m.Yaw = Math.Atan2(-way.X, -way.Z); g.Cue("cloth", m.Feet, .6f); }) { Reach = 2.3f };
        yield return new("let.cups", On(Cups), "Look at the cups", g => { g.Facts["let.sign.cups"] = "1"; g.Tell("One was drunk. The other was poured, and dried up like that.", 260); }) { Reach = 2.5f };
        yield return new("let.other", On(His + new Vector3(0, .05f, 0)), "Look at the cushion", g => { g.Facts["let.sign.seat"] = "1"; g.Tell("Both are worn. There is dust on the one, and none on the other.", 280); }) { Reach = 2.4f };
        yield return new("let.tally", On(Strokes), "Count the strokes", g => { g.Facts["let.sign.tally"] = "1"; g.Tell("Forty-five on the right, forty-six on the left. The last one is cut deeper than all the others.", 300); }) { Reach = 2.0f };
        if (!runs) yield break; if (Named(w, n)) yield return Name_();
        if (w.Fact("let.paste") == "" && n.Mood != Eyes_.Rests) yield return new("let.paste", On(Pile), "Take the new paper and the glue", g => { g.Facts["let.paste"] = "1"; g.Cue("paper", On(Pile), .9f); }) { Reach = 2.1f };
        else if (n.Mood is not (Eyes_.Rests or Eyes_.Rushes or Eyes_.Dark)) for (int i = 0; i < Doors_; i++) { int k = i; if (Doors(w)[i] == '.' && MathF.Abs(p.X - Middle(i).X) < .7f) yield return new("let.over." + i, On(Middle(i)), "Paste new paper over it", g => { Did(g, k, 'p'); g.Cue("brush", On(Middle(k)), 1); }) { Reach = 1.6f }; }
        Handle Name_() => new("let.name", On(Script), "Say the name", Call) { Reach = 3.4f };
    }
    public static Vector3 Middle(int leaf) { var (a, _) = Cell(leaf, 2, 3); return a + new Vector3(0, .05f, 0); }

    private static bool Named(ProjectGame w, Now n) => w.Fact("let.name") != "" && n.Named == 0 && n.Mood is Eyes_.Seeks or Eyes_.Stares or Eyes_.Beholds && w.Fact("let.name") != "" && n.Named == 0;
    private static void Call(ProjectGame w)
    {
        var n = Of(w); if (w.Fact("let.name") == Names[0].Id) { n.Named = 1; w.Facts["let.wrong"] = Math.Max(0, Number(w, "let.wrong") - 2).ToString(); w.Cue("silk-opens", On(Script), .9f); w.Tell("They half close, the way a cat does. It is long since anybody was polite here.", 300); return; }
        w.Facts["let.fined"] = "1"; n.Holds = false; Go(n, Eyes_.Offended); w.Cue("paper", On(Script), 1); w.Tell("All at once they are shut. You have come into a house and called it by a stranger's name.", 320);
    }
    private static readonly (string Id, string Name, string Called, string Book)[] Names =
    [
        ("mokumokuren", "Mokumokuren", "eyes upon eyes", "Where a house stands empty they look out of the old paper doors. Of whoever lived there they keep only what he looked at."),
        ("yurei", "Yurei", "a dead man", "He hangs in the air without feet, over the place where he was wronged, and he wants the one who did it."),
        ("dodomeki", "Dodomeki", "a hundred eyes", "A woman with long arms who stole coins. From each coin an eye has grown on her skin.")
    ];
    public override Tale.Riddle? Riddle(ProjectGame w)
    {
        var found = new List<(string, string)>(); if (Laid(w) > 0) found.Add(("let_eyes", "At the board, not at me")); if (w.Fact("let.sign.cups") != "") found.Add(("let_cups", "Poured for two")); if (w.Fact("let.sign.tally") != "") found.Add(("let_tally", "One cut deeper")); if (w.Fact("let.sign.seat") != "") found.Add(("let_seat", "No dust on one")); if (Back(w)) found.Add(("let_stone", "Moved by one line"));
        return new([.. found], [.. Names.Select(n => (n.Name, n.Called, n.Book))], Array.FindIndex(Names, n => n.Id == w.Fact("let.name")), found.Count < 1 ? "One thing is not yet a name." : Of(w).Named > 0 || w.Fact("let.fined") != "" && Of(w).Mood == Eyes_.Offended ? "The ink is dry." : "", i => { w.Facts["let.name"] = Names[i].Id; w.Reading = false; w.Cue("brush", w.Hunter.Eyes, .8f); });
    }
    /// <summary>Whoever sits lays stones and does not draw.</summary>
    public override bool Hands(ProjectGame w, PlayerCommand input) { var n = Of(w); if (!w.Hunter.Seated || !Within(In(w.Hunter.Feet))) return false; if ((input.Pressed & Fire) != 0 && w.Offer is { Id: "let.lay" or "let.take" } offer) offer.Use(w); return (input.Pressed & Fire) != 0; }

    /// <summary>For the studio: let:road, let:room, let:day, let:board, let:seeks, let:near, let:stares, let:beholds, let:torn, let:done, let:cut, let:pasted, let:guide.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string how = words.Length > 1 ? words[1] : "road"; w.Facts["let"] = "asked"; var n = Of(w); Vector3 at = new(-.95f, .45f, 1.4f), look = new(-.35f, 1.0f, -2); w.Hour = how is "road" or "day" ? 16.6f : 20;
        if (how == "road") (at, look) = (new(-3.4f, 0, 10.5f), new(-.6f, 1.5f, 3)); else if (how == "guide") (at, look) = (new(1.5f, 0, 11), new(-1, 1, 3)); else { w.Facts["let.door"] = "open"; if (how != "day") w.Facts["let.lamp"] = "1"; }
        if (how is "seeks" or "near" or "torn" or "board" or "stares" or "beholds" or "far") { if (how == "stares") w.Facts["let.moves"] = Turn.ToString(); if (how == "torn") w.Facts["let.torn"] = "3"; }
        if (how == "done") w.Facts["hunt.let"] = "settled"; if (how == "cut") { w.Facts["hunt.let"] = "killed"; w.Facts["let.leaves"] = "cccccc"; } if (how == "pasted") { w.Facts["hunt.let"] = "bound"; w.Facts["let.leaves"] = "pppppp"; }
        n.Staged = how; if (how is "board" or "stares" or "far") at = Mine; var from = how is "road" or "guide" ? Ground.On(On(at)) : On(at); var to = On(look) - from; return (from, Math.Atan2(-to.X, -to.Z));
    }

    // The hunter does not stand there yet when a stage is chosen.
    private static void Poses(ProjectGame w, Now n)
    {
        string how = n.Staged; n.Staged = ""; var h = w.Hunter; if (how is "seeks" or "near" or "torn" or "board" or "stares" or "beholds" or "far") { n.Open = .5f; Go(n, how == "stares" ? Eyes_.Stares : how == "beholds" ? Eyes_.Beholds : Eyes_.Seeks); } if (how is "beholds" or "seeks" or "torn" or "near" or "cut" or "pasted" or "done") h.Pitch = h.PitchBefore = 0; if (how is not ("road" or "guide" or "day")) h.Lamp.Lit = false; if (how is "board" or "stares" or "far") { (h.Seated, h.Low) = (true, .80f); h.Pitch = h.PitchBefore = how == "far" ? -.05 : -.62; }
    }

    // ---------------------------------------------------------------- the pilot

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; var p = In(h.Feet); if (n.Wait > 0) n.Wait--; PlayerCommand Press(PlayerButtons b) { n.Wait = 24; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 at) { var to = On(at); n.Stuck = Far(n.Trod, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Trod = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 34 : -34; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? .8 : 0)); }
        PlayerCommand Do(string id, Vector3 at) => Look(On(at), w.Offer?.Id == id && n.Wait == 0 ? Press(Interact) : default);
        if (n.Plan < 0) n.Plan = w.Leans != Verdict.None ? w.Wishes(random) switch { Verdict.Killed => 1, Verdict.Bound => 2, _ => 0 } : random.Value() is var v && v < .62f ? 0 : v < .81f ? 1 : 2; if (n.Plan == 0 && !Whole(w)) n.Plan = Doors(w).Contains('p') ? 2 : 1; if (n.Mood == Eyes_.Dark) return default;
        if (n.Mood == Eyes_.Offended && w.Hour is > 17 or < 5 && n.Mood == Eyes_.Offended) { w.Hour = 6; return default; }
        if (!Within(p)) { if (p.Z > 5.2f || MathF.Abs(p.X + 1.3f) > .5f) return Walk(new(-1.3f, 0, 4.6f)); return Slid(w) ? Walk(new(-1.3f, 0, 2.7f)) : Do("let.door", Leaf_); }
        if (!Burns(w)) return Far(p, Lamp) > 1.5f ? Walk(p.Z > 2.3f ? new(-1.0f, 0, 2.0f) : Lamp + new Vector3(.1f, 0, 1.2f)) : Do("let.lamp", Lamp + new Vector3(0, .35f, 0));
        // Somebody who looks round first finds something for the scroll.
        if (skill > .55f && w.Fact("let.sign.cups") == "" && n.Mood == Eyes_.Shut) return Far(p, Cups) > 1.4f ? Walk(Cups + new Vector3(.1f, 0, 1.0f)) : Do("let.cups", Cups);
        if (n.Plan > 0 && (n.Plan == 1 ? n.Mood is not (Eyes_.Shut or Eyes_.Wakes) : Back(w) || Late(w) && skill < .5f))
        {
            if (n.Plan == 2 && w.Fact("let.paste") == "") return h.Seated ? new(MoveY: -1) : Far(p, Pile) > 1.5f ? Walk(new(1.5f, 0, -.1f)) : Do("let.paste", Pile); int leaf = Doors(w).IndexOf('.'); if (leaf < 0) return default; if (h.Seated) return new(MoveY: 1);
            // Between the lamp and the paper there is just room for one, and one gets there on the right, past the board.
            var spot = new Vector3(MathF.Min(2.2f, Middle(leaf).X), F, -1.52f); if (p.Z > 2.0f) return Walk(new(-1.0f, 0, 1.6f)); if (p.Z > -1.25f) return Walk(MathF.Abs(p.X - 1.3f) > .3f && p.Z < 1.2f && p.X < 1 ? new(p.X, 0, 1.4f) : p.X < 1 ? new(1.3f, 0, 1.2f) : new(1.3f, 0, -1.5f)); if (Far(p, spot) > .25f) return Walk(spot); return n.Plan == 2 ? Do("let.over." + leaf, Middle(leaf)) : Look(On(Middle(leaf)), n.Wait == 0 && Dot(Unit(Flat(On(Middle(leaf)) - h.Feet)), h.Ahead) > .97f ? new PlayerCommand(Held: Fire, Pressed: Fire) is var hit && (n.Wait = 70) > 0 ? hit : default : default);
        }
        if (!h.Seated) return Far(p, Mine) > 1.5f ? Walk(p.Z > 2.3f ? new(-1.0f, 0, 2.0f) : new(-.35f, 0, 1.2f)) : Do("let.sit", Mine + new Vector3(0, .05f, 0));
        if (!Late(w)) return Do("let.dusk", Point(9, 9)); if (h.Lamp.Lit && h.Lamp.Yours && n.Hinted && n.Wait == 0) { n.Wait = 24; return new(Held: HandLamp.Key, Pressed: HandLamp.Key); }
        if (n.Mood is not (Eyes_.Seeks or Eyes_.Stares) || n.Fly > 0) return default; if (skill > .75f && w.Fact("let.name") == "" && Laid(w) > 1) { w.Facts["let.name"] = "mokumokuren"; return default; }
        // The gaze says roughly where, and how wide they are says how near.
        int key = Laid(w) * 2 + (n.Holds ? 1 : 0); if (n.GuessFor != key) (n.GuessFor, n.Guess, n.Tries) = (key, null, 0); var goal = n.Mood == Eyes_.Seeks ? Wanted(w) : n.Holds ? True : False; float loose = MathF.Max(1.2f, (6 - 3 * skill) / (1 + n.Tries * .45f));
        if (n.Guess == null) { n.Tries++; float a = (random.Value() - .5f) * 2, b = (random.Value() - .5f) * 2; n.Guess = (Math.Clamp(goal.X + (int)MathF.Round(a * loose), 0, 18), Math.Clamp(goal.Y + (int)MathF.Round(b * loose), 0, 18)); n.Wait = 40; }
        var g2 = n.Guess.Value; var aim = Point(g2.X, g2.Y); if (n.Cursor != g2 || !n.Points || n.Wait > 0) return Look(On(aim), default);
        bool sure = n.Warm > .93f || random.Chance((1 - skill) * .22f); if (!sure) { n.Guess = null; return Look(On(aim), default); } if (w.Offer?.Id is "let.lay" or "let.take") { n.Guess = null; return Press(Interact); } n.Guess = null; return default;
    }
}
