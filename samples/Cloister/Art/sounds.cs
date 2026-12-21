// Synthesise Cloister's two recordings as 16-bit mono WAV files: an organ bed and a murmured voice.
// Usage: dotnet run samples/Cloister/Art/sounds.cs -- OUT_DIR
// Then encode them as the sample ships them:
//   ffmpeg -i OUT_DIR/organ.wav -c:a libvorbis -q:a 2 samples/Cloister/Assets/Sounds/organ.ogg
//   ffmpeg -i OUT_DIR/voice.wav -c:a libvorbis -q:a 3 samples/Cloister/Assets/Sounds/voice.ogg
using System.Buffers.Binary;

const int Rate = 22050;
string output = args.Length == 1 ? args[0] : throw new ArgumentException("Usage: sounds.cs OUT_DIR");
Directory.CreateDirectory(output);
Write(Path.Combine(output, "organ.wav"), Organ());
Write(Path.Combine(output, "voice.wav"), Voice());
return 0;

// Four chords of six seconds each. Every partial completes a whole number of cycles in 24 seconds and the
// chord weights are periodic, so the clip loops without a seam.
static float[] Organ()
{
    const float Seconds = 24;
    int frames = (int)(Rate * Seconds);
    var samples = new float[frames];
    float[][] chords =
    [
        [110.00f, 164.81f, 220.00f, 261.63f, 329.63f],
        [87.31f, 130.81f, 174.61f, 220.00f, 261.63f],
        [130.81f, 196.00f, 261.63f, 329.63f, 392.00f],
        [98.00f, 146.83f, 196.00f, 246.94f, 293.66f]
    ];
    float[] harmonics = [1, .5f, .32f, .2f, .12f, .07f];
    for (int c = 0; c < chords.Length; c++)
        foreach (float note in chords[c])
            for (int h = 0; h < harmonics.Length; h++)
            {
                // Round to whole cycles per loop.
                double hz = Math.Round(note * (h + 1) * Seconds) / Seconds;
                if (hz > 4000) continue;
                double step = Math.Tau * hz / Rate;
                for (int i = 0; i < frames; i++)
                {
                    // A raised cosine centred on the chord's six seconds, overlapping its neighbours by a second.
                    double t = (double)i / Rate, centre = 6 * c + 3;
                    double d = Math.Abs(((t - centre) % Seconds + Seconds * 1.5) % Seconds - Seconds / 2);
                    double w = d < 2.5 ? 1 : d < 3.5 ? .5 + .5 * Math.Cos(Math.PI * (d - 2.5)) : 0;
                    if (w == 0) continue;
                    // A slow tremulant, also periodic in the loop.
                    double trem = 1 + .06 * Math.Sin(Math.Tau * 120 * t / Seconds);
                    samples[i] += (float)(w * trem * harmonics[h] * Math.Sin(step * i));
                }
            }
    Normalize(samples, .5f);
    return samples;
}

// A murmured line: a pulse train at a falling pitch through three formants that move between vowels, shaped
// into syllables and phrases. It carries the rhythm and timbre of speech without words.
static float[] Voice()
{
    const float Seconds = 6;
    int frames = (int)(Rate * Seconds);
    var samples = new float[frames];
    (float F1, float F2, float F3)[] vowels = [(730, 1090, 2440), (530, 1840, 2480), (270, 2290, 3010), (570, 840, 2410), (440, 1020, 2240)];
    var random = new Random(11);
    var syllables = new List<(double Start, double Length, int Vowel)>();
    // Two phrases with a breath between them, silent at both ends so the loop restarts cleanly.
    foreach (var (from, to) in new[] { (.35, 2.6), (3.2, 5.5) })
        for (double t = from; t < to - .12;)
        {
            double length = .12 + .14 * random.NextDouble();
            syllables.Add((t, length, random.Next(vowels.Length)));
            t += length + .03 * random.NextDouble();
        }
    var f = new double[3];
    var state = new (double Y1, double Y2)[3];
    double phase = 0;
    for (int i = 0; i < frames; i++)
    {
        double t = (double)i / Rate;
        int s = syllables.FindLastIndex(x => x.Start <= t);
        double amp = 0;
        if (s >= 0 && t < syllables[s].Start + syllables[s].Length)
        {
            double u = (t - syllables[s].Start) / syllables[s].Length;
            amp = Math.Sin(Math.PI * u);
            var v = vowels[syllables[s].Vowel];
            // Glide the formants toward the syllable's vowel.
            f[0] += (v.F1 - f[0]) * .004;
            f[1] += (v.F2 - f[1]) * .004;
            f[2] += (v.F3 - f[2]) * .004;
        }
        double phrase = t < 3 ? (t - .35) / 2.25 : (t - 3.2) / 2.3;
        double pitch = 150 - 35 * Math.Clamp(phrase, 0, 1) + 6 * Math.Sin(Math.Tau * 5 * t);
        phase += pitch / Rate;
        // A band-limited glottal pulse: a few harmonics with a falling tilt, plus breath.
        double source = 0;
        for (int h = 1; h <= 24 && h * pitch < Rate / 2.2; h++) source += Math.Sin(Math.Tau * h * phase) / h;
        source = source * .7 + (random.NextDouble() - .5) * .15;
        double voiced = 0;
        for (int k = 0; k < 3; k++)
        {
            // Two-pole resonators at each formant with a bandwidth of 90 Hz.
            double r = Math.Exp(-Math.PI * 90 / Rate), theta = Math.Tau * Math.Max(f[k], 200) / Rate;
            double y = (1 - r) * source + 2 * r * Math.Cos(theta) * state[k].Y1 - r * r * state[k].Y2;
            state[k] = (y, state[k].Y1);
            voiced += y / (k + 1);
        }
        samples[i] = (float)(amp * voiced);
    }
    Normalize(samples, .6f);
    return samples;
}

static void Normalize(float[] samples, float peak)
{
    float max = samples.Max(Math.Abs);
    for (int i = 0; i < samples.Length; i++) samples[i] *= peak / max;
}

static void Write(string path, float[] samples)
{
    using var file = File.Create(path);
    Span<byte> header = stackalloc byte[44];
    int data = samples.Length * 2;
    "RIFF"u8.CopyTo(header);
    BinaryPrimitives.WriteInt32LittleEndian(header[4..], 36 + data);
    "WAVEfmt "u8.CopyTo(header[8..]);
    BinaryPrimitives.WriteInt32LittleEndian(header[16..], 16);
    BinaryPrimitives.WriteInt16LittleEndian(header[20..], 1);
    BinaryPrimitives.WriteInt16LittleEndian(header[22..], 1);
    BinaryPrimitives.WriteInt32LittleEndian(header[24..], Rate);
    BinaryPrimitives.WriteInt32LittleEndian(header[28..], Rate * 2);
    BinaryPrimitives.WriteInt16LittleEndian(header[32..], 2);
    BinaryPrimitives.WriteInt16LittleEndian(header[34..], 16);
    "data"u8.CopyTo(header[36..]);
    BinaryPrimitives.WriteInt32LittleEndian(header[40..], data);
    file.Write(header);
    var bytes = new byte[data];
    for (int i = 0; i < samples.Length; i++)
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(2 * i), (short)Math.Round(Math.Clamp(samples[i], -1, 1) * 32767));
    file.Write(bytes);
}
