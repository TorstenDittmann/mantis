// Compare two clean Mantis SDK builds, optionally emit a normalized release, or verify a package.
// Usage: dotnet run tools/reproduce_sdk.cs -- REVISION REBUILD [--emit-release]
//        dotnet run tools/reproduce_sdk.cs -- --verify RELEASE_DIR CANDIDATE.nupkg
// REVISION is a trusted local Git commit or tag and REBUILD a new directory. --emit-release also writes a verified,
// normalized release feed. --verify checks a candidate package against a trusted release directory without building.
#:project Support/Mantis.Tools.csproj
#:property PublishAot=false
using Mantis.Tools;

const string Usage = "Usage: dotnet run tools/reproduce_sdk.cs -- [--emit-release | --verify] SOURCE TARGET";
bool emit = args.Contains("--emit-release"), verify = args.Contains("--verify");
var positional = args.Where(a => a is not ("--emit-release" or "--verify" or "--")).ToList();
if ((emit && verify) || positional.Count != 2 || positional.Any(a => a.StartsWith("--", StringComparison.Ordinal)))
    return Refuse("Expected SOURCE and TARGET, with at most one of --emit-release and --verify.");
try
{
    if (verify)
        return Reproduce.Verify(Path.GetFullPath(positional[0]), Path.GetFullPath(positional[1]));
    Reproduce.Run(positional[0], Path.GetFullPath(positional[1]), emit);
    return 0;
}
catch (ToolExit exit)
{
    if (!string.IsNullOrEmpty(exit.Message))
        Console.Error.WriteLine(exit.Message);
    return exit.Code;
}
catch (Exception error) when (error is ReleaseError or IOException or UnauthorizedAccessException or InvalidDataException
    or KeyNotFoundException or System.Xml.XmlException)
{
    return Refuse(error.Message);
}

static int Refuse(string message)
{
    Console.Error.WriteLine(Usage);
    Console.Error.WriteLine($"reproduce_sdk: error: {message}");
    return 2;
}
