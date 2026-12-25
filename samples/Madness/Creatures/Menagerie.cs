namespace MantisProject;

/// <summary>
/// Builds the bodies of creatures behind the page before a chapter, so that nothing stutters when the first one comes. Name it in
/// <see cref="Chapter.Places"/>: <c>new Menagerie("oldone", "dog")</c>. Dogs, Old Ones and birds that are there from the start come by themselves (<see cref="Here"/>).
/// </summary>
internal sealed class Menagerie(params string[] kinds) : Place
{
    public override void Lay(World world, Level level) { }
    /// <summary>The kinds that a chapter begins with.</summary>
    public static Menagerie Here(World world) => new([.. world.Beings.Select(b => b switch { Dog => "dog", OldOne => "oldone", Penguin p => p.Tall > 1 ? "bird" : "penguin", Flock => "bird", Seal => "seal", _ => "" }).Where(k => k != "").Distinct()]);
    private string[] Kinds => kinds;
    /// <summary>Another place begins: let go of the bodies of all kinds that it does not name. The dogs alone are sixty megabytes.</summary>
    public static void Keep(World world)
    {
        var named = world.Level.Places.OfType<Menagerie>().Append(Here(world)).SelectMany(m => m.Kinds).ToHashSet();
        foreach (var (kind, forget) in ((string, Action)[])[("oldone", ElderLook.Forget), ("dog", HoundLook.Forget), ("bird", () => BirdLook.Forget(false)), ("penguin", () => BirdLook.Forget(true)), ("seal", SealBody.Forget), ("orca", OrcaBody.Forget), ("living", Living.Forget)]) if (!named.Contains(kind)) forget();
    }
    public override IEnumerable<float> Load(World world)
    {
        // Nobody knows how many steps there are, so the bar comes closer and closer to its end.
        float done = 0; foreach (string kind in kinds) foreach (bool _ in kind switch
        {
            "oldone" => ElderLook.Load(), "dog" => HoundLook.Load(), "bird" => BirdLook.Load(false), "penguin" => BirdLook.Load(true), "seal" => SealBody.Load(), "orca" => OrcaBody.Load(), "living" => Living.Load(), _ => throw new ArgumentException($"No creature is called '{kind}'."),
        }) yield return done += (1 - done) * .015f;
        yield return 1;
    }
}
