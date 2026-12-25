using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mantis.Platform.MacOS;

/// <summary>
/// Frameworks that only macOS has. The tools for iOS link an app to every framework that an import names by its path, also
/// to one that nothing calls there, so these go by short names that load on first use.
/// </summary>
internal static class MacLibraries
{
    public const string Graphics = "macOS.ApplicationServices", Power = "macOS.IOKit";

#pragma warning disable CA2255 // The imports are all over this assembly, and each needs this before its first call.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        if (OperatingSystem.IsMacOS()) NativeLibrary.SetDllImportResolver(typeof(MacLibraries).Assembly, Load);
    }

    private static nint Load(string name, Assembly assembly, DllImportSearchPath? path) => name switch
    {
        Graphics => NativeLibrary.Load("/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices"),
        Power => NativeLibrary.Load("/System/Library/Frameworks/IOKit.framework/IOKit"),
        _ => 0
    };
}
