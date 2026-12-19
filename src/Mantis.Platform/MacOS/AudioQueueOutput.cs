using System.Runtime.InteropServices;

namespace Mantis.Platform.MacOS;

/// <summary>
/// An AudioToolbox output queue with three buffers, refilled on the queue's own thread. Core Audio converts the
/// float stream to the device's rate and follows changes of the default output device.
/// </summary>
internal sealed unsafe partial class AudioQueueOutput : AudioOutput
{
    private const string Lib = "/System/Library/Frameworks/AudioToolbox.framework/AudioToolbox";

    [StructLayout(LayoutKind.Sequential)]
    private struct StreamDescription
    {
        public double SampleRate;
        public uint FormatId, FormatFlags, BytesPerPacket, FramesPerPacket, BytesPerFrame, ChannelsPerFrame, BitsPerChannel, Reserved;
    }

    // AudioQueueBuffer: capacity, data, size, user data, then packet descriptions.
    [StructLayout(LayoutKind.Sequential)]
    private struct QueueBuffer
    {
        public uint Capacity;
        public void* Data;
        public uint Size;
    }

    [LibraryImport(Lib)]
    private static partial int AudioQueueNewOutput(StreamDescription* format,
        delegate* unmanaged<nint, nint, QueueBuffer*, void> callback, nint userData, nint runLoop, nint mode, uint flags, nint* queue);

    [LibraryImport(Lib)] private static partial int AudioQueueAllocateBuffer(nint queue, uint bytes, QueueBuffer** buffer);
    [LibraryImport(Lib)] private static partial int AudioQueueEnqueueBuffer(nint queue, QueueBuffer* buffer, uint packets, nint descriptions);
    [LibraryImport(Lib)] private static partial int AudioQueueStart(nint queue, nint startTime);
    [LibraryImport(Lib)] private static partial int AudioQueueStop(nint queue, byte immediate);
    [LibraryImport(Lib)] private static partial int AudioQueueDispose(nint queue, byte immediate);

    private GCHandle _self;
    private nint _queue;
    private volatile bool _stopping;

    private AudioQueueOutput(int sampleRate, int channels, AudioMixer mixer) : base(sampleRate, channels, mixer) { }

    public static AudioQueueOutput? Create(int sampleRate, int channels, AudioMixer mixer)
    {
        var output = new AudioQueueOutput(sampleRate, channels, mixer);
        output._self = GCHandle.Alloc(output);
        var format = new StreamDescription
        {
            SampleRate = sampleRate, FormatId = 0x6C70636D, // 'lpcm'
            FormatFlags = 1 | 8, // kAudioFormatFlagIsFloat | kAudioFormatFlagIsPacked
            BytesPerPacket = (uint)(channels * sizeof(float)), FramesPerPacket = 1,
            BytesPerFrame = (uint)(channels * sizeof(float)), ChannelsPerFrame = (uint)channels, BitsPerChannel = 32
        };
        nint queue;
        if (AudioQueueNewOutput(&format, &Refill, GCHandle.ToIntPtr(output._self), 0, 0, 0, &queue) != 0)
        {
            output._self.Free();
            return null;
        }
        output._queue = queue;
        uint bytes = (uint)(AudioDevice.BlockFrames * channels * sizeof(float));
        for (int i = 0; i < 3; i++)
        {
            QueueBuffer* buffer;
            if (AudioQueueAllocateBuffer(queue, bytes, &buffer) != 0)
            {
                output.Dispose();
                return null;
            }
            output.Fill(buffer);
        }
        if (AudioQueueStart(queue, 0) != 0)
        {
            output.Dispose();
            return null;
        }
        return output;
    }

    private void Fill(QueueBuffer* buffer)
    {
        int samples = (int)(buffer->Capacity / sizeof(float));
        Mix(new Span<float>(buffer->Data, samples));
        buffer->Size = (uint)(samples * sizeof(float));
        AudioQueueEnqueueBuffer(_queue, buffer, 0, 0);
    }

    [UnmanagedCallersOnly]
    private static void Refill(nint userData, nint queue, QueueBuffer* buffer)
    {
        if (GCHandle.FromIntPtr(userData).Target is AudioQueueOutput { _stopping: false } output) output.Fill(buffer);
    }

    public override void Dispose()
    {
        if (_stopping) return;
        _stopping = true;
        if (_queue != 0)
        {
            AudioQueueStop(_queue, 1);
            AudioQueueDispose(_queue, 1);
            _queue = 0;
        }
        if (_self.IsAllocated) _self.Free();
    }
}
