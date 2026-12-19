// Package a verified, unsigned Mantis SDK with instructions from its source revision.
// Usage: dotnet run tools/beta_kit.cs -- REBUILD DESTINATION [--tag TAG] [--commit COMMIT]
// REBUILD is a directory created by reproduce_sdk.cs --emit-release. DESTINATION receives the ZIP and its checksum.
// --tag and --commit require the rebuilt version and commit to match.
#:project Support/Mantis.Tools.csproj
#:property PublishAot=false
using Mantis.Tools;

const string Usage = "Usage: dotnet run tools/beta_kit.cs -- REBUILD DESTINATION [--tag TAG] [--commit COMMIT]";
var positional = new List<string>();
string? tag = null, commit = null;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] is "--tag" or "--commit" && i + 1 < args.Length)
    {
        if (args[i] == "--tag")
            tag = args[++i];
        else
            commit = args[++i];
    }
    else if (args[i] != "--" && !args[i].StartsWith("--", StringComparison.Ordinal))
        positional.Add(args[i]);
    else
        return Refuse($"Unexpected argument {args[i]}");
}
if (positional.Count != 2)
    return Refuse("Expected REBUILD and DESTINATION.");
try
{
    Console.WriteLine(Release.BetaKit(Path.GetFullPath(positional[0]), Path.GetFullPath(positional[1]), tag, commit));
    return 0;
}
catch (Exception error) when (error is ReleaseError or IOException or ToolExit)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

static int Refuse(string message)
{
    Console.Error.WriteLine(Usage);
    Console.Error.WriteLine(message);
    return 2;
}
