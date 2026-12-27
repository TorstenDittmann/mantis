namespace MantisProject.Folk;

/// <summary>How somebody feels about you.</summary>
internal enum Temper { Warm, Wary, Worried, Tired, Curious, Stern, Calm, Glad, Relieved, Grieves, Cold, Afraid }

/// <summary>What brows and mouth say about you before somebody has said a word. Everybody looks at a stranger in a way of their own, clear enough to be read across a table. Whoever has a part in a contract looks at you differently after it.</summary>
internal static class Tempers
{
    private static (string, float)[] Both(params (string Shape, float Much)[] all) => [.. all.SelectMany(s => s.Shape is "browInnerUp" or "jawOpen" ? [s] : new[] { (s.Shape + "Left", s.Much), (s.Shape + "Right", s.Much * .82f) })];
    private static readonly Dictionary<Temper, (string, float)[]> Faces = new()
    {
        // Glad that somebody comes at all.
        [Temper.Warm] = Both(("mouthSmile", .42f), ("cheekSquint", .30f), ("browOuterUp", .30f), ("browInnerUp", .20f)),
        // A stranger with a sword is one thing more to watch.
        [Temper.Wary] = Both(("browDown", .55f), ("mouthPress", .16f), ("mouthFrown", .10f)),
        // Something has happened to them, or will.
        [Temper.Worried] = Both(("browInnerUp", .75f), ("mouthFrown", .28f), ("mouthPress", .20f)),
        [Temper.Tired] = Both(("browInnerUp", .34f), ("eyeBlink", .20f), ("mouthFrown", .22f)),
        // One brow up.
        [Temper.Curious] = [("browOuterUpLeft", .70f), ("browInnerUp", .22f), ("browDownRight", .18f), ("mouthSmileLeft", .24f), ("mouthPressRight", .12f)],
        [Temper.Stern] = Both(("browDown", .40f), ("mouthFrown", .26f)),
        [Temper.Calm] = Both(("mouthSmile", .10f)),
        // What comes of a contract lies in the whole head, see Lasts. Here is only what stays of it while somebody speaks.
        [Temper.Glad] = Both(("mouthSmile", .40f), ("cheekSquint", .20f), ("browOuterUp", .20f)),
        [Temper.Relieved] = Both(("mouthSmile", .20f), ("browInnerUp", .20f)),
        [Temper.Grieves] = Both(("browInnerUp", .50f), ("mouthFrown", .30f)),
        [Temper.Cold] = Both(("browDown", .40f), ("mouthPress", .20f)),
        [Temper.Afraid] = Both(("browInnerUp", .50f), ("browOuterUp", .30f))
    };
    private static readonly Dictionary<string, Temper> Born = new (string Names, Temper Has)[]
    {
        ("otama tokuji genpachi isa haru masa nami tenzo gonta", Temper.Warm), ("kanbei jinbei muneji sakon yahei hayato kume tazu mosuke", Temper.Wary), ("oyuki tadasuke wife sen nurse miller setsu rintaro kyuzo mei", Temper.Worried),
        ("toyo aged tome kurobei ferryman yohei umeno sakubei ofuku", Temper.Tired), ("suzu kichi shoan sada shichi koyuki umi sango suma kinu", Temper.Curious), ("genzo denzo priest dokai rosen isaku roku eko", Temper.Stern), ("yuki chiyo donen gyoku kuzuha shino", Temper.Calm)
    }.SelectMany(t => t.Names.Split(' ').Select(n => (n, t.Has))).ToDictionary(t => t.n, t => t.Has);
    private static readonly Temper[] Others = [Temper.Wary, Temper.Curious, Temper.Tired, Temper.Warm, Temper.Stern];
    /// <summary>The face of a temper, as shapes from 0 to 1. Always the same array for the same temper.</summary>
    public static (string, float)[] Of(Temper temper) => Faces[temper];

    /// <summary>The feeling that never quite leaves somebody after a contract: it draws brows, mouth, eyes and the head on its shoulders as a line does that is said with it, only less.</summary>
    public static (Feeling Feels, float Much) Lasts(Temper temper) => temper switch { Temper.Glad => (Feeling.Fond, .85f), Temper.Relieved => (Feeling.Fond, .45f), Temper.Grieves => (Feeling.Grieves, .80f), Temper.Cold => (Feeling.Shut, .75f), Temper.Afraid => (Feeling.Fears, .55f), _ => default };

    /// <summary>The game that is being drawn. The picture sets it, and the game itself reads nothing of all this.</summary>
    internal static ProjectGame? World;
    /// <summary>How somebody feels now: what the contracts have done to them, and otherwise the way they always look.</summary>
    public static Temper Now(string who) => World is { } w && Since(w, who) is { } feels ? feels : Born.TryGetValue(who, out var has) ? has : Others[who.Sum(c => c) % Others.Length];

    // The same three endings for everybody: killed, kept in the scroll, let live.
    private static Temper? Ended(ProjectGame w, string hunt, Temper killed, Temper bound, Temper settled) => Answers.How(w, hunt) switch { "killed" => killed, "bound" => bound, "settled" => settled, _ => null };

    /// <summary>What has come of the contracts for somebody, as their own words say it. Null for whoever has no part in one.</summary>
    private static Temper? Since(ProjectGame w, string who) => who switch
    {
        // Momiji. Before the ride the bride has given up and her father worries. Afterwards it counts what one has told her, and whoever has told her nothing gets that look.
        "chiyo" => Tale.Bride.Waits(w) ? Temper.Grieves : w.Fact("wake.told") switch { "killed" => Temper.Relieved, "bound" => Temper.Wary, "settled" => Temper.Glad, "silent" => Temper.Cold, _ => null },
        "tadasuke" => Tale.Bride.Waits(w) ? Temper.Worried : w.Fact("wake.pay") switch { "eighth" => Temper.Cold, "kept" => Temper.Stern, _ => null },
        "oyuki" => Ended(w, "ape", Temper.Grieves, Temper.Worried, Temper.Glad),
        "suma" => w.Fact("oyuki.home") == "suma" ? Temper.Glad : null,
        "otama" => w.Fact("otama") switch { "asked" => Temper.Tired, "told" => Temper.Relieved, _ => null },
        "yahei" => Ended(w, "leaves", Temper.Tired, Temper.Wary, Temper.Glad),
        // The mill and the road above it. The miller sleeps when it is gone, and his daughter does not.
        "miller" => Ended(w, "mill", Temper.Relieved, Temper.Wary, Temper.Tired),
        "suzu" => Ended(w, "mill", Temper.Grieves, Temper.Worried, Temper.Glad),
        "shichi" => Ended(w, "lantern", Temper.Relieved, Temper.Afraid, Temper.Afraid),
        "mohei" => Ended(w, "count", Temper.Cold, Temper.Wary, Temper.Curious),
        "ofuku" => Ended(w, "count", Temper.Grieves, Temper.Worried, Temper.Relieved),
        // Yunomori: he was her husband, and he goes on putting wood on it.
        "yasu" => Ended(w, "water", Temper.Grieves, Temper.Worried, Temper.Relieved),
        "shino" => Ended(w, "water", Temper.Wary, Temper.Cold, Temper.Warm),
        "isaku" => Ended(w, "water", Temper.Tired, Temper.Tired, Temper.Glad),
        "koyuki" => Ended(w, "water", Temper.Grieves, Temper.Worried, Temper.Glad),
        // The four with a mirror, a needle, a knife and a broom: they have dug the graves themselves.
        "sen" or "umeno" or "kyubei" or "kume" or "denzo" => Ended(w, "roots", Temper.Tired, Temper.Tired, Temper.Relieved),
        // Nobody contradicts them any more.
        "donen" or "tenzo" or "rosen" or "shoan" or "eko" or "gyoku" => Ended(w, "tengu", Temper.Grieves, Temper.Worried, Temper.Warm),
        // Amagaura has its boats back, or only its quiet.
        "haru" or "tome" or "heita" or "umi" or "nami" or "isa" or "genpachi" or "sango" => Ended(w, "ladle", Temper.Relieved, Temper.Wary, Temper.Glad),
        _ => null
    };
}
