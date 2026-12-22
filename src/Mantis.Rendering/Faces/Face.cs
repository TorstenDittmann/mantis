namespace Mantis.Rendering;

/// <summary>
/// Blink with an expression that closes the eyes, about once every so many seconds. Give each character its own seed
/// so that a crowd does not blink together.
/// </summary>
public sealed record Blinking(string Expression, float Every = 4, int Seed = 0);

/// <summary>
/// A character's face in gameplay: one expression at a time with eased changes, one spoken line and blinking. Advance
/// it in the fixed tick with <see cref="Update"/> and lay it over the pose's weights with <see cref="Evaluate"/>.
/// <see cref="Capture"/> and <see cref="Restore"/> let a replay seek resume in the middle of a word.
/// </summary>
public sealed class Face
{
    private const uint Magic = 0x31434146; // "FAC1"
    // Seconds to take over the mouth at the start of a line and to give it back at the end.
    private const float Handover = .08f;

    private struct Voice
    {
        public int Line; // -1 for none.
        public float Time, Weight;
        public bool Ending;
    }

    private readonly FaceRig _rig;
    private readonly MotionClip[] _lines;
    private readonly Blinking? _blinking;
    private readonly int _blink = -1;
    private readonly float[] _from, _scratch;
    private int _expression = -1;
    private float _weight, _progress = 1, _duration;
    private Voice _voice = new() { Line = -1 }, _before = new() { Line = -1 };

    internal Face(FaceRig rig, Blinking? blinking, MotionClip[] lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        _rig = rig;
        _blinking = blinking;
        if (blinking != null)
        {
            _blink = rig.Find(blinking.Expression);
            if (!(blinking.Every >= 1 && float.IsFinite(blinking.Every)))
                throw new ArgumentException("Expected at least a second between blinks.", nameof(blinking));
        }
        _lines = lines.ToArray();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in _lines)
            if (line == null || line.LastMorph >= rig.Model.Morphs.Count || !names.Add(line.Name))
                throw new ArgumentException("Expected uniquely named clips of this rig.", nameof(lines));
        _from = new float[rig.Model.Morphs.Count];
        _scratch = new float[_from.Length];
    }

    public FaceRig Rig => _rig;
    /// <summary>Seconds advanced since the face was created. Blinks follow it.</summary>
    public double Time { get; private set; }
    /// <summary>The expression the face has or eases toward. Null is the resting face.</summary>
    public string? Expression => _expression < 0 ? null : _rig.Expressions[_expression];
    /// <summary>The line being spoken, or null.</summary>
    public string? Line => _voice is { Line: >= 0, Ending: false } ? _lines[_voice.Line].Name : null;
    /// <summary>Seconds since the current line began.</summary>
    public float LineTime => Line == null ? 0 : _voice.Time;

    /// <summary>
    /// Ease from the current face to an expression over some seconds. Null returns to the resting face. Asking again for
    /// the current expression changes nothing, so a game may call this every tick.
    /// </summary>
    public void Express(string? expression, float weight = 1, float seconds = .3f)
    {
        if (!(weight is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(weight));
        if (!(seconds >= 0 && float.IsFinite(seconds))) throw new ArgumentOutOfRangeException(nameof(seconds));
        int target = expression == null ? -1 : _rig.Find(expression);
        if (target == _expression && (target < 0 || weight == _weight)) return;
        for (int m = 0; m < _from.Length; m++) _from[m] = Expressed(m);
        (_expression, _weight, _progress, _duration) = (target, weight, seconds > 0 ? 0 : 1, seconds);
    }

    /// <summary>Start a line, from an offset in seconds if its sound did. A line already being spoken gives way to it.</summary>
    public void Say(string line, float from = 0)
    {
        int index = Array.FindIndex(_lines, l => l.Name == line);
        if (index < 0) throw new KeyNotFoundException($"Unknown line '{line}'.");
        if (!(from >= 0 && float.IsFinite(from))) throw new ArgumentOutOfRangeException(nameof(from));
        _before = _voice;
        _voice = new() { Line = index, Time = from };
    }

    /// <summary>Stop speaking. The mouth returns to the expression.</summary>
    public void Quiet() => _voice.Ending = _voice.Line >= 0;

    /// <summary>Advance by seconds of game time.</summary>
    public void Update(float seconds)
    {
        if (!(seconds >= 0 && float.IsFinite(seconds))) throw new ArgumentOutOfRangeException(nameof(seconds));
        Time += seconds;
        if (_progress < 1) _progress = MathF.Min(1, _progress + seconds / _duration);
        float step = seconds / Handover;
        if (_voice.Line >= 0)
        {
            _voice.Time += seconds;
            if (_voice.Time >= _lines[_voice.Line].Duration) _voice.Ending = true;
            _voice.Weight = Math.Clamp(_voice.Weight + (_voice.Ending ? -step : step), 0, 1);
        }
        if (_before.Line >= 0)
        {
            // An interrupted line stays underneath until the new one covers it.
            _before.Time += seconds;
            if (_voice.Line < 0 || _voice.Ending) _before.Weight = MathF.Max(0, _before.Weight - step);
            if (_voice.Weight == 1 || _before.Weight == 0) _before = new() { Line = -1 };
        }
        if (_voice is { Line: >= 0, Ending: true, Weight: 0 }) _voice = new() { Line = -1 };
    }

    private float Expressed(int morph)
    {
        float target = _expression < 0 ? 0 : _rig.Shape(_expression)[morph] * _weight;
        return _progress >= 1 ? target : float.Lerp(_from[morph], target, _progress * _progress * (3 - 2 * _progress));
    }

    /// <summary>
    /// Lay the face over a full set of weights in <see cref="SkinnedModel.Morphs"/> order, which holds the rig's
    /// defaults or an animator's result. The expression adds to it. A spoken line then takes over the shapes of the
    /// mouth, and a blink closes the eyes whatever the expression does with them.
    /// </summary>
    public void Evaluate(Span<float> morphs)
    {
        if (morphs.Length != _from.Length) throw new ArgumentException("Expected one weight per shape of the rig.", nameof(morphs));
        for (int m = 0; m < morphs.Length; m++) morphs[m] += Expressed(m);
        Speak(_before, morphs);
        Speak(_voice, morphs);
        float closed = Closed();
        if (closed <= 0) return;
        var shape = _rig.Shape(_blink);
        for (int m = 0; m < morphs.Length; m++)
            if (shape[m] != 0) morphs[m] = float.Lerp(morphs[m], _rig.Model.MorphDefaults[m] + shape[m], closed);
    }

    private void Speak(in Voice voice, Span<float> morphs)
    {
        if (voice.Line < 0 || voice.Weight <= 0) return;
        var line = _lines[voice.Line];
        line.SampleMorphs(_scratch, voice.Time, loop: false);
        foreach (var track in line.Morphs) morphs[track.Morph] = float.Lerp(morphs[track.Morph], _scratch[track.Morph], voice.Weight);
    }

    // One blink in each stretch of time, at a place drawn from the seed. Time alone decides it, so a seek needs no history.
    private float Closed()
    {
        if (_blinking == null) return 0;
        double stretch = Math.Floor(Time / _blinking.Every);
        ulong z = unchecked((ulong)(long)stretch * 0x9e3779b97f4a7c15 + (ulong)(uint)_blinking.Seed * 0xbf58476d1ce4e5b9 + 0x94d049bb133111eb);
        z = unchecked((z ^ z >> 30) * 0xbf58476d1ce4e5b9);
        z = unchecked((z ^ z >> 27) * 0x94d049bb133111eb);
        z ^= z >> 31;
        const float Close = .07f, Hold = .04f, Open = .14f;
        double start = (.1 + .6 * ((z & 0xffffff) / 16777216.0)) * _blinking.Every;
        float t = (float)(Time - stretch * _blinking.Every - start);
        float amount = t <= 0 ? 0 : t < Close ? t / Close : t < Close + Hold ? 1 : 1 - (t - Close - Hold) / Open;
        amount = Math.Clamp(amount, 0, 1);
        return amount * amount * (3 - 2 * amount);
    }

    /// <summary>Save the expression, the line and the time. Restore into a face created with the same rig and lines.</summary>
    public byte[] Capture()
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream))
        {
            w.Write(Magic);
            w.Write(Time);
            w.Write(_expression);
            w.Write(_weight);
            w.Write(_progress);
            w.Write(_duration);
            w.Write(_from.Length);
            foreach (float f in _from) w.Write(f);
            foreach (var voice in (ReadOnlySpan<Voice>)[_voice, _before])
            {
                w.Write(voice.Line);
                w.Write(voice.Time);
                w.Write(voice.Weight);
                w.Write(voice.Ending);
            }
        }
        return stream.ToArray();
    }

    public void Restore(ReadOnlySpan<byte> data)
    {
        using var r = new BinaryReader(new MemoryStream(data.ToArray()));
        try
        {
            if (r.ReadUInt32() != Magic) throw new InvalidDataException("Not a face snapshot.");
            double time = r.ReadDouble();
            int expression = r.ReadInt32();
            float weight = r.ReadSingle(), progress = r.ReadSingle(), duration = r.ReadSingle();
            if (!(time >= 0 && double.IsFinite(time)) || expression < -1 || expression >= _rig.Expressions.Count ||
                !(weight is >= 0 and <= 1) || !(progress is >= 0 and <= 1) || !(duration >= 0 && float.IsFinite(duration)) ||
                progress < 1 && duration == 0 || r.ReadInt32() != _from.Length)
                throw new InvalidDataException("The snapshot belongs to another face.");
            var from = new float[_from.Length];
            for (int i = 0; i < from.Length; i++)
                if (!float.IsFinite(from[i] = r.ReadSingle())) throw new InvalidDataException("Invalid shape weight.");
            Span<Voice> voices = stackalloc Voice[2];
            foreach (ref var voice in voices)
            {
                voice = new() { Line = r.ReadInt32(), Time = r.ReadSingle(), Weight = r.ReadSingle(), Ending = r.ReadBoolean() };
                if (voice.Line < -1 || voice.Line >= _lines.Length || !(voice.Time >= 0 && float.IsFinite(voice.Time)) ||
                    !(voice.Weight is >= 0 and <= 1))
                    throw new InvalidDataException("Invalid spoken line.");
            }
            if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("Trailing face data.");
            Time = time;
            (_expression, _weight, _progress, _duration) = (expression, weight, progress, duration);
            from.CopyTo(_from, 0);
            (_voice, _before) = (voices[0], voices[1]);
        }
        catch (EndOfStreamException)
        {
            throw new InvalidDataException("Truncated face snapshot.");
        }
    }
}
