namespace Mantis;

// The SDK appends the commit to the informational version, after any existing build metadata.
internal static class BuildRevision
{
    internal static string? Parse(string? version)
    {
        if (version == null || !version.Contains('+')) return null;
        string revision = version[(version.LastIndexOfAny(['+', '.']) + 1)..];
        return revision.Length is 40 or 64 && revision.All(char.IsAsciiHexDigit) ? revision : null;
    }
}
