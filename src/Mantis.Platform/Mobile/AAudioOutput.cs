using System.Runtime.InteropServices;

namespace Mantis.Platform;

/// <summary>
/// Android's AAudio, from Android 8 on. Mantis writes from its own thread, and the system converts the float stream to
/// the device's rate. A device that goes away, such as headphones, ends the stream, and a new one opens on the next.
/// </summary>
internal sealed unsafe partial class AAudioOutput : ThreadedOutput
{
    private const string Lib = "aaudio";
    private const int Ok = 0, FormatFloat = 2, UsageGame = 14, ContentMovie = 3;

    [LibraryImport(Lib)] private static partial int AAudio_createStreamBuilder(nint* builder);
    [LibraryImport(Lib)] private static partial void AAudioStreamBuilder_setSampleRate(nint builder, int rate);
    [LibraryImport(Lib)] private static partial void AAudioStreamBuilder_setChannelCount(nint builder, int channels);
    [LibraryImport(Lib)] private static partial void AAudioStreamBuilder_setFormat(nint builder, int format);
    [LibraryImport(Lib)] private static partial void AAudioStreamBuilder_setBufferCapacityInFrames(nint builder, int frames);
    [LibraryImport(Lib)] private static partial void AAudioStreamBuilder_setUsage(nint builder, int usage);
    [LibraryImport(Lib)] private static partial void AAudioStreamBuilder_setContentType(nint builder, int type);
    [LibraryImport(Lib)] private static partial int AAudioStreamBuilder_openStream(nint builder, nint* stream);
    [LibraryImport(Lib)] private static partial int AAudioStreamBuilder_delete(nint builder);
    [LibraryImport(Lib)] private static partial int AAudioStream_getFramesPerBurst(nint stream);
    [LibraryImport(Lib)] private static partial int AAudioStream_setBufferSizeInFrames(nint stream, int frames);
    [LibraryImport(Lib)] private static partial int AAudioStream_requestStart(nint stream);
    [LibraryImport(Lib)] private static partial int AAudioStream_requestStop(nint stream);
    [LibraryImport(Lib)] private static partial int AAudioStream_close(nint stream);
    [LibraryImport(Lib)] private static partial int AAudioStream_getXRunCount(nint stream);
    [LibraryImport(Lib)] private static partial int AAudioStream_write(nint stream, void* buffer, int frames, long timeoutNanoseconds);

    private nint _stream;
    private int _runs;

    private AAudioOutput(int sampleRate, int channels, AudioMixer mixer, nint stream, Action lost)
        : base(sampleRate, channels, mixer, "Mantis AAudio", null, lost) => _stream = stream;

    public static AAudioOutput? Create(int sampleRate, int channels, AudioMixer mixer, Action lost)
    {
        nint builder, stream = 0;
        if (AAudio_createStreamBuilder(&builder) != Ok) return null;
        AAudioStreamBuilder_setSampleRate(builder, sampleRate);
        AAudioStreamBuilder_setChannelCount(builder, channels);
        AAudioStreamBuilder_setFormat(builder, FormatFloat);
        AAudioStreamBuilder_setBufferCapacityInFrames(builder, AudioDevice.BlockFrames * 4);
        if (OperatingSystem.IsAndroidVersionAtLeast(28))
        {
            AAudioStreamBuilder_setUsage(builder, UsageGame);
            AAudioStreamBuilder_setContentType(builder, ContentMovie);
        }
        int opened = AAudioStreamBuilder_openStream(builder, &stream);
        AAudioStreamBuilder_delete(builder);
        if (opened != Ok) return null;
        // Two mixed blocks, and at least two of the device's own.
        AAudioStream_setBufferSizeInFrames(stream, Math.Max(AudioDevice.BlockFrames * 2, AAudioStream_getFramesPerBurst(stream) * 2));
        if (AAudioStream_requestStart(stream) != Ok)
        {
            AAudioStream_close(stream);
            return null;
        }
        var output = new AAudioOutput(sampleRate, channels, mixer, stream, lost);
        output.Start();
        return output;
    }

    protected override bool Write(float[] block)
    {
        int frames = block.Length / Channels, done = 0;
        fixed (float* samples = block)
            while (done < frames)
            {
                int written = AAudioStream_write(_stream, samples + done * Channels, frames - done, 500_000_000);
                // Nothing taken for half a second means that the device is gone too.
                if (written <= 0) return false;
                done += written;
            }
        for (int runs = AAudioStream_getXRunCount(_stream); _runs < runs; _runs++) Underrun();
        return true;
    }

    protected override void Close()
    {
        if (_stream == 0) return;
        AAudioStream_requestStop(_stream);
        AAudioStream_close(_stream);
        _stream = 0;
    }
}
