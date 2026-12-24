using System.Runtime.InteropServices;

namespace Mantis.Platform.Windows;

/// <summary>
/// Shared-mode WASAPI on the default render endpoint, event driven, with the engine converting the float stream
/// to the mix format (AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM). COM interfaces are called through their vtables.
/// The output reports itself lost when its device is removed or another one becomes the default, and AudioDevice opens the new one.
/// </summary>
internal sealed unsafe partial class WasapiOutput : AudioOutput
{
    private static readonly Guid ClsidEnumerator = new("BCDE0395-E52F-467C-8E3D-C4579291692E");
    private static readonly Guid IidEnumerator = new("A95664D2-9614-4F35-A746-DE8DB63617E6");
    private static readonly Guid IidAudioClient = new("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2");
    private static readonly Guid IidRenderClient = new("F294ACFC-3146-4483-A7BF-ADDCA7C260E2");
    private static readonly Guid FloatSubtype = new("00000003-0000-0010-8000-00AA00389B71");

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveFormatExtensible
    {
        public ushort FormatTag, Channels;
        public uint SamplesPerSecond, AverageBytesPerSecond;
        public ushort BlockAlign, BitsPerSample, Size, ValidBitsPerSample;
        public uint ChannelMask;
        public Guid SubFormat;
    }

    [LibraryImport("ole32.dll")] private static partial int CoInitializeEx(nint reserved, uint model);
    [LibraryImport("ole32.dll")] private static partial void CoUninitialize();
    [LibraryImport("ole32.dll")] private static partial void CoTaskMemFree(nint memory);
    [LibraryImport("ole32.dll")] private static partial int CoCreateInstance(Guid* clsid, nint outer, uint context, Guid* iid, nint* instance);
    [LibraryImport("kernel32.dll")] private static partial nint CreateEventW(nint attributes, int manualReset, int initialState, nint name);
    [LibraryImport("kernel32.dll")] private static partial uint WaitForSingleObject(nint handle, uint milliseconds);
    [LibraryImport("kernel32.dll")] private static partial int CloseHandle(nint handle);

    private readonly Action _lost;
    private readonly Thread _thread;
    private readonly ManualResetEventSlim _ready = new();
    private volatile bool _stopping;
    private bool _started, _gone;

    private WasapiOutput(int sampleRate, int channels, AudioMixer mixer, Action lost) : base(sampleRate, channels, mixer)
    {
        _lost = lost;
        _thread = new Thread(Run) { IsBackground = true, Name = "Mantis WASAPI", Priority = ThreadPriority.Highest };
    }

    public static WasapiOutput? Create(int sampleRate, int channels, AudioMixer mixer, Action lost)
    {
        var output = new WasapiOutput(sampleRate, channels, mixer, lost);
        output._thread.Start();
        output._ready.Wait();
        if (output._started) return output;
        output._thread.Join();
        return null;
    }

    private static nint Method(nint instance, int index) => (*(nint**)instance)[index];

    private static void Release(nint instance)
    {
        if (instance != 0) ((delegate* unmanaged[Stdcall]<nint, uint>)Method(instance, 2))(instance);
    }

    private void Run()
    {
        nint enumerator = 0, device = 0, client = 0, render = 0, wake = 0;
        bool com = CoInitializeEx(0, 0) >= 0; // COINIT_MULTITHREADED
        try
        {
            Guid clsid = ClsidEnumerator, iid = IidEnumerator, clientId = IidAudioClient, renderId = IidRenderClient;
            const uint ClsctxAll = 0x17;
            if (CoCreateInstance(&clsid, 0, ClsctxAll, &iid, &enumerator) < 0) return;
            // IMMDeviceEnumerator::GetDefaultAudioEndpoint(eRender, eConsole)
            if (((delegate* unmanaged[Stdcall]<nint, int, int, nint*, int>)Method(enumerator, 4))(enumerator, 0, 0, &device) < 0) return;
            // IMMDevice::Activate
            if (((delegate* unmanaged[Stdcall]<nint, Guid*, uint, nint, nint*, int>)Method(device, 3))(device, &clientId, ClsctxAll, 0, &client) < 0) return;
            var format = new WaveFormatExtensible
            {
                FormatTag = 0xFFFE, Channels = (ushort)Channels, SamplesPerSecond = (uint)SampleRate,
                AverageBytesPerSecond = (uint)(SampleRate * Channels * sizeof(float)), BlockAlign = (ushort)(Channels * sizeof(float)),
                BitsPerSample = 32, Size = 22, ValidBitsPerSample = 32,
                ChannelMask = Channels == 2 ? 3u : Channels == 1 ? 4u : 0, SubFormat = FloatSubtype
            };
            const uint EventCallback = 0x00040000, AutoConvert = 0x80000000, DefaultQuality = 0x08000000;
            long duration = 3L * AudioDevice.BlockFrames * 10_000_000 / SampleRate; // 100 ns units
            // IAudioClient::Initialize(AUDCLNT_SHAREMODE_SHARED, ...)
            if (((delegate* unmanaged[Stdcall]<nint, int, uint, long, long, WaveFormatExtensible*, Guid*, int>)Method(client, 3))(
                    client, 0, EventCallback | AutoConvert | DefaultQuality, duration, 0, &format, null) < 0) return;
            uint bufferFrames;
            if (((delegate* unmanaged[Stdcall]<nint, uint*, int>)Method(client, 4))(client, &bufferFrames) < 0) return;
            wake = CreateEventW(0, 0, 0, 0);
            if (wake == 0 || ((delegate* unmanaged[Stdcall]<nint, nint, int>)Method(client, 13))(client, wake) < 0) return;
            if (((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Method(client, 14))(client, &renderId, &render) < 0) return;
            var feed = new Feeder
            {
                Client = client, Render = render, BufferFrames = bufferFrames,
                GetPadding = (delegate* unmanaged[Stdcall]<nint, uint*, int>)Method(client, 6),
                GetBuffer = (delegate* unmanaged[Stdcall]<nint, uint, byte**, int>)Method(render, 3),
                ReleaseBuffer = (delegate* unmanaged[Stdcall]<nint, uint, uint, int>)Method(render, 4)
            };
            if (!Feed(feed) || ((delegate* unmanaged[Stdcall]<nint, int>)Method(client, 10))(client) < 0) return;
            _started = true;
            _ready.Set();
            string? name = IdOf(device);
            long check = Environment.TickCount64 + 1000;
            while (!_stopping)
            {
                WaitForSingleObject(wake, 200);
                if (_stopping) break;
                // AUDCLNT_E_DEVICE_INVALIDATED and other fatal errors
                if (_gone = !Feed(feed)) break;
                // A stream stays on its device when the player picks another one or plugs in headphones.
                if (Environment.TickCount64 < check) continue;
                check = Environment.TickCount64 + 1000;
                if (_gone = DefaultId(enumerator) is { } current && name != null && current != name) break;
            }
            ((delegate* unmanaged[Stdcall]<nint, int>)Method(client, 11))(client);
        }
        finally
        {
            Release(render);
            Release(client);
            Release(device);
            Release(enumerator);
            if (wake != 0) CloseHandle(wake);
            if (com) CoUninitialize();
            _ready.Set();
        }
        if (_gone) _lost();
    }

    // IMMDevice::GetId
    private static string? IdOf(nint device)
    {
        nint text;
        if (((delegate* unmanaged[Stdcall]<nint, nint*, int>)Method(device, 5))(device, &text) < 0) return null;
        string? id = Marshal.PtrToStringUni(text);
        CoTaskMemFree(text);
        return id;
    }

    private static string? DefaultId(nint enumerator)
    {
        nint device;
        if (((delegate* unmanaged[Stdcall]<nint, int, int, nint*, int>)Method(enumerator, 4))(enumerator, 0, 0, &device) < 0) return null;
        string? id = IdOf(device);
        Release(device);
        return id;
    }

    private struct Feeder
    {
        public nint Client, Render;
        public uint BufferFrames;
        public delegate* unmanaged[Stdcall]<nint, uint*, int> GetPadding;
        public delegate* unmanaged[Stdcall]<nint, uint, byte**, int> GetBuffer;
        public delegate* unmanaged[Stdcall]<nint, uint, uint, int> ReleaseBuffer;
    }

    // Fill whatever the endpoint buffer has room for.
    private bool Feed(in Feeder f)
    {
        uint padding;
        if (f.GetPadding(f.Client, &padding) < 0) return false;
        uint frames = f.BufferFrames - padding;
        if (frames == 0) return true;
        byte* data;
        if (f.GetBuffer(f.Render, frames, &data) < 0) return false;
        Mix(new Span<float>(data, (int)frames * Channels));
        return f.ReleaseBuffer(f.Render, frames, 0) >= 0;
    }

    public override void Dispose()
    {
        if (_stopping) return;
        _stopping = true;
        if (_thread.IsAlive) _thread.Join(2000);
    }
}
