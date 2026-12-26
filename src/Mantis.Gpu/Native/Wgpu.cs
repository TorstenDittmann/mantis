using System.Reflection;
using System.Runtime.InteropServices;

namespace Mantis.Gpu.Native;

public static unsafe partial class Wgpu
{
    public const string Library = "wgpu_native";

    static Wgpu() => NativeLibrary.SetDllImportResolver(typeof(Wgpu).Assembly, Resolve);

    // Probe runtimes/<rid>/native and the app folder, then the default search path. MANTIS_WGPU names a library directly.
    private static nint Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name != Library) return 0;
        if (Environment.GetEnvironmentVariable("MANTIS_WGPU") is { Length: > 0 } custom)
            return NativeLibrary.Load(custom);
        // A phone's app package holds the one library for its processor, where the system's loader looks. iOS only
        // accepts libraries inside a framework.
        if (OperatingSystem.IsAndroid()) return NativeLibrary.Load("libwgpu_native.so", assembly, path);
        if (OperatingSystem.IsIOS()) return NativeLibrary.Load("@rpath/wgpu_native.framework/wgpu_native");
        string os = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
        string arch = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x64";
        string file = OperatingSystem.IsWindows() ? "wgpu_native.dll"
            : OperatingSystem.IsMacOS() ? "libwgpu_native.dylib" : "libwgpu_native.so";
        string root = AppContext.BaseDirectory;
        // wgpu looks for this one by its name alone, which misses the game's folder when dotnet.exe runs it.
        if (OperatingSystem.IsWindows()) NativeLibrary.TryLoad(Path.Combine(root, "dxcompiler.dll"), out _);
        foreach (var candidate in new[]
                 {
                     Path.Combine(root, "runtimes", $"{os}-{arch}", "native", file),
                     Path.Combine(root, file)
                 })
            if (File.Exists(candidate)) return NativeLibrary.Load(candidate);
        return NativeLibrary.TryLoad(name, assembly, path, out var handle) ? handle : 0;
    }

    /// <summary>wgpu.h: WGPUNativeFeature_ShaderEarlyDepthTest.</summary>
    internal const FeatureName ShaderEarlyDepthTest = (FeatureName)0x00030020;

    /// <summary>wgpu.h: process callbacks and optionally block until the queue drains.</summary>
    [LibraryImport(Library, EntryPoint = "wgpuDevicePoll")]
    public static partial uint DevicePoll(nint device, uint wait, ulong* submissionIndex);

    /// <summary>
    /// wgpu.h: the start of WGPUInstanceExtras. Zero in every later field keeps wgpu's own choice, and zero flags leave
    /// out only the check of indirect draws, the one flag a release build of wgpu sets by itself.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Size = 256)]
    internal struct InstanceExtras
    {
        public ChainedStruct Chain;
        public ulong Backends, Flags;
        public const SType Kind = (SType)0x00030004;
    }

    [LibraryImport(Library, EntryPoint = "wgpuQueueSubmitForIndex")]
    internal static partial ulong QueueSubmitForIndex(nint queue, nuint commandCount, nint* commands);

    [LibraryImport(Library, EntryPoint = "wgpuGetVersion")]
    public static partial uint GetVersion();

    public static StringView Text(byte* utf8, int length) => new() { Data = utf8, Length = (nuint)length };

    public static string? Read(StringView view)
    {
        if (view.Data == null) return null;
        return view.Length == nuint.MaxValue ? Marshal.PtrToStringUTF8((nint)view.Data)
            : System.Text.Encoding.UTF8.GetString(view.Data, (int)view.Length);
    }
}
