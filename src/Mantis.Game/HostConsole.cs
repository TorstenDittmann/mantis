using System.Text;

namespace Mantis.Game;

/// <summary>Console streams that other programs read and write.</summary>
public static class HostConsole
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// Use UTF-8 without a byte order mark for every standard stream that goes to a file or another program. Windows
    /// would use the code page of the console. A stream of a real console stays as it is, and so does the code page,
    /// which would outlive this process. Call it before anything keeps <see cref="Console.Out"/>.
    /// </summary>
    public static void UseUtf8()
    {
        if (Console.IsOutputRedirected) Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), Utf8) { AutoFlush = true });
        if (Console.IsErrorRedirected) Console.SetError(new StreamWriter(Console.OpenStandardError(), Utf8) { AutoFlush = true });
        if (Console.IsInputRedirected) Console.SetIn(new StreamReader(Console.OpenStandardInput(), Utf8));
    }
}
