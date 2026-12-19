// Match a release tag to the Mantis tool version in the checked-out revision.
// Usage: dotnet run tools/release_tag.cs -- [TAG]
// Prints the expected tag, or checks TAG against it.
#:project Support/Mantis.Tools.csproj
#:property PublishAot=false
using Mantis.Tools;

var tags = args.Where(a => a != "--").ToArray();
if (tags.Length > 1)
{
    Console.Error.WriteLine("Usage: dotnet run tools/release_tag.cs -- [TAG]");
    return 2;
}
try
{
    Console.WriteLine(Release.Tag(Release.CliProject, tags.FirstOrDefault()));
    return 0;
}
catch (ReleaseError error)
{
    Console.Error.WriteLine("Usage: dotnet run tools/release_tag.cs -- [TAG]");
    Console.Error.WriteLine($"release_tag: error: {error.Message}");
    return 2;
}
