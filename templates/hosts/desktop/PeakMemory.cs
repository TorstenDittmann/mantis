using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

// Shared by project receipts and the CPU-only tile benchmark.
internal static class PeakMemory
{
    public static void Record(JsonObject report) =>
        Record(report, ProcessPeak, OperatingSystem.IsMacOS() ? MacPeak : null);

    internal static void Record(JsonObject report, Func<long> sample, Func<long>? fallback)
    {
        long peak = Read(sample);
        if (peak <= 0 && fallback != null) peak = Read(fallback);
        report["peakWorkingSetBytes"] = peak > 0 ? peak : null;
        report["peakWorkingSetReason"] = peak > 0 ? null : "The operating system supplied no process peak.";
    }

    private static long Read(Func<long> sample)
    {
        try { return sample(); }
        catch (Exception e) when (e is NotSupportedException or InvalidOperationException or System.ComponentModel.Win32Exception
            or IOException or UnauthorizedAccessException or System.Security.SecurityException
            or DllNotFoundException or EntryPointNotFoundException)
        {
            return 0;
        }
    }

    private static long ProcessPeak()
    {
        using var process = Process.GetCurrentProcess();
        return process.PeakWorkingSet64;
    }

    // .NET can return zero on macOS. Darwin's ru_maxrss is in bytes.
    private static long MacPeak()
    {
        // struct rusage: two 16-byte timevals, then ru_maxrss and thirteen more longs.
        var usage = new long[18];
        return GetResourceUsage(0, usage) == 0 ? usage[4] : 0;
    }

    [DllImport("libc", EntryPoint = "getrusage")]
    private static extern int GetResourceUsage(int who, [Out] long[] usage);
}
