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
        foreach (string kind in kinds) switch (kind)
        {
            case "oldone": _ = ElderLook.Far; yield return .5f; _ = ElderLook.Near; yield return 1; break;
            case "dog": _ = HoundLook.Far; yield return .3f; _ = HoundLook.Middle; yield return .6f; _ = HoundLook.Near; yield return 1; break;
            default: throw new ArgumentException($"No creature is called '{kind}'.");
        }
    }
}
