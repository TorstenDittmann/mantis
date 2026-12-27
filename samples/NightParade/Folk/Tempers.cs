namespace MantisProject.Folk;

/// <summary>What brows and mouth say about you before somebody has said a word. Everybody looks at a stranger in a way of their own, clear enough to be read across a table.</summary>
internal static class Tempers
{
    private static (string, float)[] Both(params (string Shape, float Much)[] all) => [.. all.SelectMany(s => s.Shape is "browInnerUp" or "jawOpen" ? [s] : new[] { (s.Shape + "Left", s.Much), (s.Shape + "Right", s.Much * .82f) })];
    private static readonly (string, float)[]
        // Glad that somebody comes at all.
        Warm = Both(("mouthSmile", .42f), ("cheekSquint", .30f), ("browOuterUp", .30f), ("browInnerUp", .20f)),
        // A stranger with a sword is one thing more to watch.
        Wary = Both(("browDown", .55f), ("mouthPress", .16f), ("mouthFrown", .10f)),
        // Something has happened to them, or will.
        Worried = Both(("browInnerUp", .75f), ("mouthFrown", .28f), ("mouthPress", .20f)),
        Tired = Both(("browInnerUp", .34f), ("eyeBlink", .20f), ("mouthFrown", .22f)),
        // One brow up.
        Curious = [("browOuterUpLeft", .70f), ("browInnerUp", .22f), ("browDownRight", .18f), ("mouthSmileLeft", .24f), ("mouthPressRight", .12f)],
        Stern = Both(("browDown", .40f), ("mouthFrown", .26f)),
        Calm = Both(("mouthSmile", .10f));
    private static readonly Dictionary<string, (string, float)[]> Of_ = new (string Names, (string, float)[] Has)[]
    {
        ("otama tokuji genpachi isa haru masa nami tenzo gonta", Warm), ("kanbei jinbei muneji sakon yahei hayato kume tazu mosuke", Wary), ("oyuki tadasuke wife sen nurse miller setsu rintaro kyuzo mei", Worried),
        ("toyo aged tome kurobei ferryman yohei umeno sakubei ofuku", Tired), ("suzu kichi shoan sada shichi koyuki umi sango suma kinu", Curious), ("genzo denzo priest dokai rosen isaku roku eko", Stern), ("yuki chiyo donen gyoku kuzuha shino", Calm)
    }.SelectMany(t => t.Names.Split(' ').Select(n => (n, t.Has))).ToDictionary(t => t.n, t => t.Has);
    private static readonly (string, float)[][] Others = [Wary, Curious, Tired, Warm, Stern];
    public static (string, float)[] Of(string who) => Of_.TryGetValue(who, out var has) ? has : Others[who.Sum(c => c) % Others.Length];
}
