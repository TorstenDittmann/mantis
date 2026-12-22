namespace Mantis.Game;

/// <summary>
/// A mix bus: voices routed to it and the buses that output into it are summed, run through its
/// effects in order, scaled by its volume and sent to its output bus. The master bus has no output.
/// Change effects and their settings from game code at any tick. Hosts pick the changes up on the
/// next played tick.
/// </summary>
public sealed class AudioBus
{
    public const int MaxEffects = 8;
    private float _volume = 1;

    internal AudioBus(string name, int index, AudioBus? output)
    {
        Name = name;
        Index = index;
        Output = output;
    }

    public string Name { get; }
    /// <summary>The bus number hosts use. Master is 0 and the five group buses follow in AudioGroup order.</summary>
    public int Index { get; }
    /// <summary>The bus this one mixes into, or null for the master bus.</summary>
    public AudioBus? Output { get; }

    /// <summary>Linear gain from 0 through 1 after the effects.</summary>
    public float Volume
    {
        get => _volume;
        set => _volume = AudioEffect.Range(value, 0, 1, nameof(Volume));
    }

    /// <summary>Effects applied in order, at most <see cref="MaxEffects"/>. Add each effect object to one bus only.</summary>
    public List<AudioEffect> Effects { get; } = [];

    public override string ToString() => Name;
}

/// <summary>Settings for one effect on a bus. Hosts keep the signal state, so changing a setting never resets a tail.</summary>
public abstract class AudioEffect
{
    private protected AudioEffect() { }

    /// <summary>A disabled effect passes audio through unchanged and keeps no tail.</summary>
    public bool Enabled { get; set; } = true;

    internal abstract EffectProcessor Create(int rate);

    internal static float Range(float value, float min, float max, string name) =>
        float.IsFinite(value) && value >= min && value <= max ? value
            : throw new ArgumentOutOfRangeException(name, $"{name} must be between {min} and {max}.");
}

/// <summary>
/// A stereo room reverb (Schroeder and Moorer's comb and all-pass network, as in Freeverb). RoomSize
/// sets the decay, Damping softens high frequencies in the tail, Wet and Dry set the blend and Width
/// spreads the tail across the stereo field. All five change smoothly at runtime.
/// </summary>
public sealed class Reverb : AudioEffect
{
    private float _room = .5f, _damping = .5f, _wet = .3f, _dry = 1, _width = 1;
    public float RoomSize { get => _room; set => _room = Range(value, 0, 1, nameof(RoomSize)); }
    public float Damping { get => _damping; set => _damping = Range(value, 0, 1, nameof(Damping)); }
    public float Wet { get => _wet; set => _wet = Range(value, 0, 1, nameof(Wet)); }
    public float Dry { get => _dry; set => _dry = Range(value, 0, 1, nameof(Dry)); }
    public float Width { get => _width; set => _width = Range(value, 0, 1, nameof(Width)); }
    internal override EffectProcessor Create(int rate) => new ReverbProcessor(rate);
}

/// <summary>A 12 dB per octave low-pass filter, such as for a muffled room or an underwater bus.</summary>
public sealed class LowPassFilter : AudioEffect
{
    private float _cutoff = 20_000, _resonance = .7071f;
    /// <summary>Corner frequency in hertz, from 10 to 22,000. Hosts cap it just under half their rate.</summary>
    public float Cutoff { get => _cutoff; set => _cutoff = Range(value, 10, 22_000, nameof(Cutoff)); }
    /// <summary>Q from 0.1 to 10. 0.707 is flat.</summary>
    public float Resonance { get => _resonance; set => _resonance = Range(value, .1f, 10, nameof(Resonance)); }
    internal override EffectProcessor Create(int rate) => new BiquadProcessor(rate, false);
}

/// <summary>A 12 dB per octave high-pass filter, such as for a radio or a thin telephone voice.</summary>
public sealed class HighPassFilter : AudioEffect
{
    private float _cutoff = 20, _resonance = .7071f;
    public float Cutoff { get => _cutoff; set => _cutoff = Range(value, 10, 22_000, nameof(Cutoff)); }
    public float Resonance { get => _resonance; set => _resonance = Range(value, .1f, 10, nameof(Resonance)); }
    internal override EffectProcessor Create(int rate) => new BiquadProcessor(rate, true);
}

/// <summary>
/// A stereo-linked feed-forward compressor with a soft knee. Levels are in dBFS and times in seconds.
/// </summary>
public sealed class Compressor : AudioEffect
{
    private float _threshold = -18, _ratio = 4, _attack = .005f, _release = .15f, _makeup, _knee = 6;
    public float Threshold { get => _threshold; set => _threshold = Range(value, -60, 0, nameof(Threshold)); }
    public float Ratio { get => _ratio; set => _ratio = Range(value, 1, 20, nameof(Ratio)); }
    public float Attack { get => _attack; set => _attack = Range(value, .0001f, 1, nameof(Attack)); }
    public float Release { get => _release; set => _release = Range(value, .001f, 5, nameof(Release)); }
    public float Makeup { get => _makeup; set => _makeup = Range(value, 0, 24, nameof(Makeup)); }
    public float Knee { get => _knee; set => _knee = Range(value, 0, 24, nameof(Knee)); }
    internal override EffectProcessor Create(int rate) => new CompressorProcessor(rate);
}

/// <summary>
/// A hard limiter. Gain drops instantly to keep every sample at or under Ceiling (dBFS), then
/// recovers over Release seconds. The master bus starts with one.
/// </summary>
public sealed class Limiter : AudioEffect
{
    private float _ceiling = -1, _release = .1f;
    public float Ceiling { get => _ceiling; set => _ceiling = Range(value, -24, 0, nameof(Ceiling)); }
    public float Release { get => _release; set => _release = Range(value, .001f, 2, nameof(Release)); }
    internal override EffectProcessor Create(int rate) => new LimiterProcessor(rate);
}

/// <summary>A stereo echo of up to two seconds with feedback. A change of Time glides like tape.</summary>
public sealed class Delay : AudioEffect
{
    public const float MaxTime = 2;
    private float _time = .25f, _feedback = .35f, _wet = .3f, _dry = 1;
    public float Time { get => _time; set => _time = Range(value, .001f, MaxTime, nameof(Time)); }
    public float Feedback { get => _feedback; set => _feedback = Range(value, 0, .95f, nameof(Feedback)); }
    public float Wet { get => _wet; set => _wet = Range(value, 0, 1, nameof(Wet)); }
    public float Dry { get => _dry; set => _dry = Range(value, 0, 1, nameof(Dry)); }
    internal override EffectProcessor Create(int rate) => new DelayProcessor(rate);
}

/// <summary>The signal state of one effect. Runs on the audio thread without allocating.</summary>
internal abstract class EffectProcessor
{
    /// <summary>Copy settings. Called on the host thread while the mixer is locked.</summary>
    public abstract void Configure(AudioEffect effect);
    /// <summary>Process interleaved stereo in place.</summary>
    public abstract void Process(Span<float> stereo, int frames);
    /// <summary>Drop any tail, such as after a seek.</summary>
    public abstract void Reset();

    protected static float Flush(float value) => MathF.Abs(value) < 1e-20f ? 0 : value;
    public static float Decibels(float db) => MathF.Pow(10, db / 20);
}

/// <summary>Stands in for an effect that failed. It leaves the signal alone.</summary>
internal sealed class BypassProcessor : EffectProcessor
{
    public static readonly BypassProcessor Instance = new();
    public override void Configure(AudioEffect effect) { }
    public override void Process(Span<float> stereo, int frames) { }
    public override void Reset() { }
}

internal sealed class ReverbProcessor : EffectProcessor
{
    private static readonly int[] CombTuning = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
    private static readonly int[] AllPassTuning = [556, 441, 341, 225];
    private const int Spread = 23;
    private readonly float[][] _combs, _allPasses;
    private readonly int[] _combIndex, _allPassIndex;
    private readonly float[] _store;
    private float _feedback, _damp, _wet1, _wet2, _dry;
    private float _targetFeedback, _targetDamp, _targetWet1, _targetWet2, _targetDry;
    private bool _fresh = true;

    public ReverbProcessor(int rate)
    {
        double scale = rate / 44100.0;
        _combs = new float[16][];
        _allPasses = new float[8][];
        for (int i = 0; i < 8; i++)
        {
            _combs[i] = new float[Math.Max(1, (int)(CombTuning[i] * scale))];
            _combs[8 + i] = new float[Math.Max(1, (int)((CombTuning[i] + Spread) * scale))];
        }
        for (int i = 0; i < 4; i++)
        {
            _allPasses[i] = new float[Math.Max(1, (int)(AllPassTuning[i] * scale))];
            _allPasses[4 + i] = new float[Math.Max(1, (int)((AllPassTuning[i] + Spread) * scale))];
        }
        _combIndex = new int[16];
        _allPassIndex = new int[8];
        _store = new float[16];
    }

    public override void Configure(AudioEffect effect)
    {
        var reverb = (Reverb)effect;
        _targetFeedback = reverb.RoomSize * .28f + .7f;
        _targetDamp = reverb.Damping * .4f;
        float wet = reverb.Wet * 3;
        _targetWet1 = wet * (reverb.Width / 2 + .5f);
        _targetWet2 = wet * ((1 - reverb.Width) / 2);
        _targetDry = reverb.Dry;
        if (_fresh)
        {
            (_feedback, _damp, _wet1, _wet2, _dry) = (_targetFeedback, _targetDamp, _targetWet1, _targetWet2, _targetDry);
            _fresh = false;
        }
    }

    public override void Process(Span<float> stereo, int frames)
    {
        float step = 1f / frames;
        float dFeedback = (_targetFeedback - _feedback) * step, dDamp = (_targetDamp - _damp) * step;
        float dWet1 = (_targetWet1 - _wet1) * step, dWet2 = (_targetWet2 - _wet2) * step, dDry = (_targetDry - _dry) * step;
        for (int i = 0; i < frames; i++)
        {
            float inL = stereo[2 * i], inR = stereo[2 * i + 1];
            float input = (inL + inR) * .015f, outL = 0, outR = 0;
            float damp1 = _damp, damp2 = 1 - _damp;
            for (int c = 0; c < 8; c++)
            {
                outL += Comb(c, input, damp1, damp2);
                outR += Comb(8 + c, input, damp1, damp2);
            }
            for (int a = 0; a < 4; a++)
            {
                outL = AllPass(a, outL);
                outR = AllPass(4 + a, outR);
            }
            stereo[2 * i] = outL * _wet1 + outR * _wet2 + inL * _dry;
            stereo[2 * i + 1] = outR * _wet1 + outL * _wet2 + inR * _dry;
            _feedback += dFeedback;
            _damp += dDamp;
            _wet1 += dWet1;
            _wet2 += dWet2;
            _dry += dDry;
        }
        (_feedback, _damp, _wet1, _wet2, _dry) = (_targetFeedback, _targetDamp, _targetWet1, _targetWet2, _targetDry);
    }

    private float Comb(int c, float input, float damp1, float damp2)
    {
        var buffer = _combs[c];
        int index = _combIndex[c];
        float output = buffer[index];
        _store[c] = Flush(output * damp2 + _store[c] * damp1);
        buffer[index] = input + _store[c] * _feedback;
        _combIndex[c] = index + 1 == buffer.Length ? 0 : index + 1;
        return output;
    }

    private float AllPass(int a, float input)
    {
        var buffer = _allPasses[a];
        int index = _allPassIndex[a];
        float stored = buffer[index];
        buffer[index] = Flush(input + stored * .5f);
        _allPassIndex[a] = index + 1 == buffer.Length ? 0 : index + 1;
        return stored - input;
    }

    public override void Reset()
    {
        foreach (var comb in _combs) Array.Clear(comb);
        foreach (var pass in _allPasses) Array.Clear(pass);
        Array.Clear(_store);
    }
}

internal sealed class BiquadProcessor(int rate, bool high) : EffectProcessor
{
    private float _b0 = 1, _b1, _b2, _a1, _a2;
    private float _x1L, _x2L, _y1L, _y2L, _x1R, _x2R, _y1R, _y2R;
    private float _cutoff = -1, _q = -1;

    public override void Configure(AudioEffect effect)
    {
        (float cutoff, float q) = effect switch
        {
            LowPassFilter low => (low.Cutoff, low.Resonance),
            HighPassFilter pass => (pass.Cutoff, pass.Resonance),
            _ => throw new ArgumentException("Expected a filter.", nameof(effect))
        };
        if (cutoff == _cutoff && q == _q) return;
        (_cutoff, _q) = (cutoff, q);
        (_b0, _b1, _b2, _a1, _a2) = Coefficients(rate, cutoff, q, high);
    }

    /// <summary>Audio EQ Cookbook (Bristow-Johnson) low- and high-pass coefficients, normalized.</summary>
    internal static (float, float, float, float, float) Coefficients(int rate, float cutoff, float q, bool high)
    {
        double w = 2 * Math.PI * Math.Min(cutoff, .49 * rate) / rate, cos = Math.Cos(w), alpha = Math.Sin(w) / (2 * q);
        double a0 = 1 + alpha;
        double b1 = high ? -(1 + cos) : 1 - cos, b0 = high ? (1 + cos) / 2 : (1 - cos) / 2;
        return ((float)(b0 / a0), (float)(b1 / a0), (float)(b0 / a0), (float)(-2 * cos / a0), (float)((1 - alpha) / a0));
    }

    public override void Process(Span<float> stereo, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            float l = stereo[2 * i], r = stereo[2 * i + 1];
            float yl = _b0 * l + _b1 * _x1L + _b2 * _x2L - _a1 * _y1L - _a2 * _y2L;
            float yr = _b0 * r + _b1 * _x1R + _b2 * _x2R - _a1 * _y1R - _a2 * _y2R;
            (_x2L, _x1L, _y2L, _y1L) = (_x1L, l, _y1L, Flush(yl));
            (_x2R, _x1R, _y2R, _y1R) = (_x1R, r, _y1R, Flush(yr));
            stereo[2 * i] = yl;
            stereo[2 * i + 1] = yr;
        }
    }

    public override void Reset() => _x1L = _x2L = _y1L = _y2L = _x1R = _x2R = _y1R = _y2R = 0;
}

internal sealed class CompressorProcessor(int rate) : EffectProcessor
{
    private float _threshold, _slope, _knee, _attack, _release, _makeup, _envelope;

    public override void Configure(AudioEffect effect)
    {
        var c = (Compressor)effect;
        _threshold = c.Threshold;
        _slope = 1 / c.Ratio - 1;
        _knee = c.Knee;
        _attack = MathF.Exp(-1 / (c.Attack * rate));
        _release = MathF.Exp(-1 / (c.Release * rate));
        _makeup = c.Makeup;
    }

    /// <summary>Gain change in dB, zero or negative, for a level in dBFS.</summary>
    internal static float Reduction(float level, float threshold, float slope, float knee)
    {
        float over = level - threshold;
        if (2 * over <= -knee) return 0;
        if (knee > 0 && 2 * MathF.Abs(over) < knee) return slope * (over + knee / 2) * (over + knee / 2) / (2 * knee);
        return slope * over;
    }

    public override void Process(Span<float> stereo, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            float peak = MathF.Max(MathF.Abs(stereo[2 * i]), MathF.Abs(stereo[2 * i + 1]));
            float target = peak < 1e-6f ? 0 : Reduction(20 * MathF.Log10(peak), _threshold, _slope, _knee);
            float coefficient = target < _envelope ? _attack : _release;
            _envelope = target + coefficient * (_envelope - target);
            float gain = Decibels(_envelope + _makeup);
            stereo[2 * i] *= gain;
            stereo[2 * i + 1] *= gain;
        }
    }

    public override void Reset() => _envelope = 0;
}

internal sealed class LimiterProcessor(int rate) : EffectProcessor
{
    private float _ceiling = 1, _release, _gain = 1;

    public override void Configure(AudioEffect effect)
    {
        var limiter = (Limiter)effect;
        _ceiling = Decibels(limiter.Ceiling);
        _release = MathF.Exp(-1 / (limiter.Release * rate));
    }

    public override void Process(Span<float> stereo, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            float l = stereo[2 * i], r = stereo[2 * i + 1];
            float peak = MathF.Max(MathF.Abs(l), MathF.Abs(r));
            float wanted = peak > _ceiling ? _ceiling / peak : 1;
            _gain = wanted < _gain ? wanted : wanted + _release * (_gain - wanted);
            // Recovery can overshoot what this sample allows. Never let a sample past the ceiling.
            float gain = MathF.Min(_gain, wanted);
            stereo[2 * i] = l * gain;
            stereo[2 * i + 1] = r * gain;
        }
    }

    public override void Reset() => _gain = 1;
}

internal sealed class DelayProcessor : EffectProcessor
{
    private readonly int _rate;
    private readonly float[] _left, _right;
    private int _write;
    private float _delay = -1, _targetDelay, _feedback, _wet, _dry;

    public DelayProcessor(int rate)
    {
        _rate = rate;
        int length = (int)(Delay.MaxTime * rate) + 4;
        _left = new float[length];
        _right = new float[length];
    }

    public override void Configure(AudioEffect effect)
    {
        var delay = (Delay)effect;
        _targetDelay = delay.Time * _rate;
        if (_delay < 0) _delay = _targetDelay;
        _feedback = delay.Feedback;
        _wet = delay.Wet;
        _dry = delay.Dry;
    }

    public override void Process(Span<float> stereo, int frames)
    {
        int length = _left.Length;
        for (int i = 0; i < frames; i++)
        {
            // Glide toward a new time at most half a sample per sample.
            _delay += Math.Clamp(_targetDelay - _delay, -.5f, .5f);
            // Wrap whole samples only. Adding the length to a tiny negative float can round to the length itself.
            int whole = (int)MathF.Ceiling(_delay);
            float fraction = whole - _delay;
            int index = _write - whole;
            if (index < 0) index += length;
            int next = index + 1 == length ? 0 : index + 1;
            float l = _left[index] + fraction * (_left[next] - _left[index]);
            float r = _right[index] + fraction * (_right[next] - _right[index]);
            float inL = stereo[2 * i], inR = stereo[2 * i + 1];
            _left[_write] = Flush(inL + l * _feedback);
            _right[_write] = Flush(inR + r * _feedback);
            _write = _write + 1 == length ? 0 : _write + 1;
            stereo[2 * i] = inL * _dry + l * _wet;
            stereo[2 * i + 1] = inR * _dry + r * _wet;
        }
    }

    public override void Reset()
    {
        Array.Clear(_left);
        Array.Clear(_right);
    }
}
