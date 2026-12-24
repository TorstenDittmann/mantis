using System.Buffers.Binary;

namespace Mantis.Game;

/// <summary>Encoded audio held in memory. Decodes all at once or through a cursor per playing voice.</summary>
internal abstract class SoundSource
{
    public int Rate { get; protected init; }
    public int Channels { get; protected init; }
    public int Frames { get; protected init; }
    public int LoopStart { get; protected init; }
    public int LoopEnd { get; protected init; }
    public IReadOnlyDictionary<string, string> Comments { get; protected init; } = new Dictionary<string, string>();
    public abstract long EncodedBytes { get; }
    public abstract float[] DecodeAll();
    /// <summary>A reader for one voice. Called on the host thread. Reads happen on the audio thread.</summary>
    public abstract SoundCursor Open();
    /// <summary>Do any one-time work streaming needs, such as building a seek table.</summary>
    public virtual void Prepare() { }

    protected (int Start, int End) LoopFrom(int start, int end) =>
        start >= 0 && start < Frames && end > start && end <= Frames ? (start, end) : (0, Frames);
}

/// <summary>Reads interleaved frames from one source for one voice, in clip order.</summary>
internal abstract class SoundCursor
{
    public abstract void Seek(int frame);
    /// <summary>Read up to frames into interleaved output. Returns the frames read. Zero means the end.</summary>
    public abstract int Read(Span<float> output, int frames);
}

internal sealed class WaveSource : SoundSource
{
    private readonly byte[] _data;
    private readonly int _offset, _bits, _block;
    private readonly bool _float;

    public WaveSource(byte[] data)
    {
        _data = data;
        int at = 12, format = 0, channels = 0, rate = 0, bits = 0, block = 0, dataOffset = -1, dataLength = 0;
        int loopStart = -1, loopEnd = -1;
        while (at <= data.Length - 8)
        {
            var id = data.AsSpan(at, 4);
            long size = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(at + 4));
            int body = at + 8;
            long available = Math.Min(size, data.Length - body);
            if (id.SequenceEqual("fmt "u8) && available >= 16)
            {
                format = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(body));
                channels = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(body + 2));
                rate = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(body + 4)), int.MaxValue);
                block = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(body + 12));
                bits = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(body + 14));
                // WAVE_FORMAT_EXTENSIBLE names the real format in the first bytes of its subformat GUID.
                if (format == 0xFFFE && available >= 40) format = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(body + 24));
            }
            else if (id.SequenceEqual("data"u8))
            {
                dataOffset = body;
                dataLength = (int)available;
            }
            else if (id.SequenceEqual("smpl"u8) && available >= 60 &&
                BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(body + 28)) > 0)
            {
                loopStart = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(body + 44)), int.MaxValue);
                // The sampler chunk names the last frame of the loop. Store the frame after it.
                loopEnd = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(body + 48)) + 1L, int.MaxValue);
            }
            at = (int)Math.Min(body + size + (size & 1), int.MaxValue);
        }
        if (dataOffset < 0 || channels == 0) throw new InvalidDataException("A WAV file needs fmt and data chunks.");
        _float = format == 3;
        if (!(format == 1 && bits is 8 or 16 or 24 or 32 || format == 3 && bits is 32 or 64))
            throw new InvalidDataException($"Unsupported WAV format {format} with {bits} bits. Use PCM 8, 16, 24 or 32-bit, or float.");
        if (block != channels * bits / 8) throw new InvalidDataException("Invalid WAV block alignment.");
        _offset = dataOffset;
        _bits = bits;
        _block = block;
        Rate = rate;
        Channels = channels;
        Frames = dataLength / block;
        (LoopStart, LoopEnd) = LoopFrom(loopStart, loopEnd);
    }

    public override long EncodedBytes => _data.LongLength;

    public override float[] DecodeAll()
    {
        var samples = new float[(long)Frames * Channels];
        Convert(0, Frames, samples);
        return samples;
    }

    private void Convert(int frame, int frames, Span<float> output)
    {
        int count = frames * Channels, at = _offset + frame * _block;
        var bytes = _data.AsSpan(at, frames * _block);
        switch (_bits)
        {
            case 8:
                for (int i = 0; i < count; i++) output[i] = (bytes[i] - 128) / 128f;
                break;
            case 16:
                for (int i = 0; i < count; i++) output[i] = BinaryPrimitives.ReadInt16LittleEndian(bytes[(2 * i)..]) / 32768f;
                break;
            case 24:
                for (int i = 0; i < count; i++)
                    output[i] = (bytes[3 * i] << 8 | bytes[3 * i + 1] << 16 | bytes[3 * i + 2] << 24) / 2147483648f;
                break;
            case 32 when _float:
                for (int i = 0; i < count; i++) output[i] = Clean(BinaryPrimitives.ReadSingleLittleEndian(bytes[(4 * i)..]));
                break;
            case 32:
                for (int i = 0; i < count; i++) output[i] = BinaryPrimitives.ReadInt32LittleEndian(bytes[(4 * i)..]) / 2147483648f;
                break;
            default:
                for (int i = 0; i < count; i++) output[i] = Clean((float)BinaryPrimitives.ReadDoubleLittleEndian(bytes[(8 * i)..]));
                break;
        }
    }

    // Float files can hold anything. Keep the mixer's input finite and in range.
    private static float Clean(float value) => float.IsFinite(value) ? Math.Clamp(value, -1, 1) : 0;

    public override SoundCursor Open() => new Cursor(this);

    private sealed class Cursor(WaveSource source) : SoundCursor
    {
        private int _frame;

        public override void Seek(int frame) => _frame = Math.Clamp(frame, 0, source.Frames);

        public override int Read(Span<float> output, int frames)
        {
            int count = Math.Min(frames, source.Frames - _frame);
            if (count <= 0) return 0;
            source.Convert(_frame, count, output);
            _frame += count;
            return count;
        }
    }
}

internal sealed class VorbisSource : SoundSource
{
    private readonly byte[] _data;
    private VorbisDecoder? _setup;
    private List<(int Page, long Sample)>? _seeks;
    private readonly object _scan = new();

    // Loading reads only the first two headers and the pages' headers. The codebooks, which can take far
    // more memory than the file, are parsed on first playback.
    public VorbisSource(byte[] data)
    {
        _data = data;
        (Channels, Rate, Comments) = VorbisDecoder.ReadInfo(data);
        long granule = new OggPackets(data).LastGranule(out int packets);
        // A packet holds at most half of the largest block, 4,096 frames. More is damage, and would take memory for silence.
        if (granule < 0 || granule > Math.Min(int.MaxValue, packets * 4096L)) throw new InvalidDataException("The Ogg stream has no valid length.");
        Frames = (int)granule;
        int start = Tag("LOOPSTART"), end = Tag("LOOPEND");
        if (start >= 0 && end < 0 && Tag("LOOPLENGTH") is > 0 and var length) end = start + length;
        (LoopStart, LoopEnd) = LoopFrom(start, end);
    }

    private int Tag(string name) =>
        Comments.TryGetValue(name, out var text) && int.TryParse(text.Trim(), out int value) ? value : -1;

    public override long EncodedBytes => _data.LongLength;

    private VorbisDecoder Setup()
    {
        lock (_scan) return _setup ??= new VorbisDecoder(_data);
    }

    public override float[] DecodeAll()
    {
        var decoder = new VorbisDecoder(Setup(), _data);
        var samples = new float[(long)Frames * Channels];
        decoder.Restart();
        int written = 0;
        while (written < Frames)
        {
            int count = decoder.Next();
            if (count < 0) break;
            count = Math.Min(count, Frames - written);
            Interleave(decoder.Output, 0, count, samples.AsSpan(written * Channels), Channels);
            written += count;
        }
        return samples;
    }

    internal static void Interleave(float[][] planar, int from, int count, Span<float> output, int channels)
    {
        if (channels == 1)
        {
            var mono = planar[0];
            for (int i = 0; i < count; i++) output[i] = Math.Clamp(mono[from + i], -1, 1);
            return;
        }
        var left = planar[0];
        var right = planar[1];
        for (int i = 0; i < count; i++)
        {
            output[2 * i] = Math.Clamp(left[from + i], -1, 1);
            output[2 * i + 1] = Math.Clamp(right[from + i], -1, 1);
        }
    }

    public override void Prepare() => Seeks();

    private List<(int Page, long Sample)> Seeks()
    {
        lock (_scan)
            return _seeks ??= new VorbisDecoder(Setup(), _data).Scan().Seeks;
    }

    public override SoundCursor Open() => new Cursor(this, Seeks());

    private sealed class Cursor(VorbisSource source, List<(int Page, long Sample)> seeks) : SoundCursor
    {
        private readonly VorbisDecoder _decoder = new(source.Setup(), source._data);
        private int _frame, _pending, _taken;
        private bool _ended;

        public override void Seek(int frame)
        {
            frame = Math.Clamp(frame, 0, source.Frames);
            int low = 0, high = seeks.Count - 1, found = -1;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                if (seeks[mid].Sample <= frame) { found = mid; low = mid + 1; }
                else high = mid - 1;
            }
            if (found < 0)
            {
                _decoder.Restart();
                _frame = 0;
            }
            else
            {
                _decoder.Resume(seeks[found].Page);
                _frame = (int)seeks[found].Sample;
            }
            _pending = _taken = 0;
            _ended = false;
            // Decode forward to the requested frame. Seek points sit at most a page apart.
            while (_frame < frame && Fill())
            {
                int skip = Math.Min(_pending - _taken, frame - _frame);
                _taken += skip;
                _frame += skip;
            }
        }

        private bool Fill()
        {
            if (_taken < _pending) return true;
            if (_ended) return false;
            while (true)
            {
                int count = _decoder.Next();
                if (count < 0)
                {
                    _ended = true;
                    return false;
                }
                if (count == 0) continue;
                _pending = count;
                _taken = 0;
                return true;
            }
        }

        public override int Read(Span<float> output, int frames)
        {
            int read = 0, channels = source.Channels;
            while (read < frames && _frame < source.Frames && Fill())
            {
                int count = Math.Min(Math.Min(_pending - _taken, frames - read), source.Frames - _frame);
                Interleave(_decoder.Output, _taken, count, output[(read * channels)..], channels);
                _taken += count;
                _frame += count;
                read += count;
            }
            return read;
        }
    }
}
