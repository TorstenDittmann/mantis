namespace MantisProject;

/// <summary>
/// Builds the bodies of creatures behind the page before a chapter, so that nothing stutters when the first one comes. Name it in
/// <see cref="Chapter.Places"/>: <c>new Menagerie("oldone", "dog")</c>. Without it they are built when they are first seen.
/// </summary>
internal sealed class Menagerie(params string[] kinds) : Place
{
    public override void Lay(World world, Level level) { }
    public override IEnumerable<float> Load(World world)
    {
        // Nobody knows how many steps there are, so the bar comes closer and closer to its end.
        float done = 0; foreach (string kind in kinds) foreach (bool _ in kind switch
        {
            "oldone" => ElderLook.Load(), "dog" => HoundLook.Load(), "bird" => BirdLook.Load(false), "penguin" => BirdLook.Load(true), "seal" => SealBody.Load(), "orca" => OrcaBody.Load(), _ => throw new ArgumentException($"No creature is called '{kind}'."),
        }) yield return done += (1 - done) * .015f;
        yield return 1;
    }
}
