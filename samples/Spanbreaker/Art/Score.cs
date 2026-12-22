// dotnet run samples/Spanbreaker/Art/Score.cs
// Print the race's original music and the small synthesized cues to Assets/Audio. Needs ffmpeg with libvorbis.
// The music is two loops of the same 32 bars: drums, bass and chords in one, arpeggio and lead in the other. The game
// starts them together and turns up the second as the race gets close.
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static System.Math;

static string Here([CallerFilePath] string f = "") => Path.GetDirectoryName(f)!;
string folder = Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Here(), "../Assets/Audio"))).FullName;
const int Rate = 48000, Bars = 32;
const double Tempo = 144, Beat = 60 / Tempo, Step = Beat / 4;
int length = (int)Round(Bars * 4 * Beat * Rate);
var rng = new Random(7219);

// Every note wraps around the end of the loop, tails included, so the seam is the same as any other bar.
double[] Track() => new double[2 * length];
static double Hz(double note) => 440 * Pow(2, (note - 69) / 12);
static double Saw(double phase, double dt)
{
    phase -= Floor(phase);
    double v = 2 * phase - 1;
    // Round the corner over two samples to keep the edge from folding back into the audible range.
    if (phase < dt) { double t = phase / dt; v -= t + t - t * t - 1; }
    else if (phase > 1 - dt) { double t = (phase - 1) / dt; v -= t * t + t + t + 1; }
    return v;
}
void Put(double[] to, int i, double left, double right)
{
    i = (i % length + length) % length;
    to[2 * i] += left;
    to[2 * i + 1] += right;
}

// Detuned saws through a swept two-pole low-pass filter.
void Synth(double[] to, double at, double note, double seconds, double gain, int voices, double detune, double low, double high, double fall,
    double attack = .004, double release = .06, double resonance = .5, double width = .6, double glide = 0)
{
    int start = (int)(at * Rate), count = (int)((seconds + release) * Rate);
    var phase = Enumerable.Range(0, voices).Select(_ => rng.NextDouble()).ToArray();
    double l1 = 0, l2 = 0, r1 = 0, r2 = 0;
    for (int i = 0; i < count; i++)
    {
        double t = (double)i / Rate, f0 = Hz(note - glide * Exp(-t * 26));
        double l = 0, r = 0;
        for (int v = 0; v < voices; v++)
        {
            double u = voices == 1 ? 0 : 2.0 * v / (voices - 1) - 1, dt = f0 * Pow(2, u * detune / 12) / Rate;
            phase[v] += dt;
            double s = Saw(phase[v], dt);
            l += s * (1 - width * Max(0, u));
            r += s * (1 + width * Min(0, u));
        }
        double cut = Min(.45, 2 * Sin(PI * Min(Rate * .22, low + (high - low) * Exp(-fall * t)) / Rate)), q = 1.7 * (1 - resonance);
        l1 += cut * (l - l2 - q * l1); l2 += cut * l1;
        r1 += cut * (r - r2 - q * r1); r2 += cut * r1;
        double e = Min(1, t / attack) * (t < seconds ? 1 : Exp(-(t - seconds) * 5 / release)) * gain / Sqrt(voices);
        Put(to, start + i, l2 * e, r2 * e);
    }
}
void Kick(double[] to, double at, double gain)
{
    double phase = 0;
    for (int i = 0; i < Rate * .34; i++)
    {
        double t = (double)i / Rate;
        phase += (47 + 160 * Exp(-t * 42) + 900 * Exp(-t * 420)) / Rate;
        double s = Tanh(2.3 * Sin(2 * PI * phase)) * Exp(-t * 9.5) * Min(1, (.34 - t) * 40) * gain;
        Put(to, (int)(at * Rate) + i, s, s);
    }
}
void Noise(double[] to, double at, double seconds, double decay, double low, double high, double gain, double pan = 0, double tone = 0)
{
    double hp = 0, lp = 0, hr = 0, lr = 0, a = 1 - Exp(-2 * PI * high / Rate), b = 1 - Exp(-2 * PI * low / Rate);
    for (int i = 0; i < Rate * seconds; i++)
    {
        double t = (double)i / Rate, n = rng.NextDouble() * 2 - 1, m = rng.NextDouble() * 2 - 1;
        lp += a * (n - lp); hp += b * (lp - hp);
        lr += a * (m - lr); hr += b * (lr - hr);
        double e = Exp(-t * decay) * Min(1, (seconds - t) * 60) * gain, body = tone > 0 ? .8 * Sin(2 * PI * (tone + 90 * Exp(-t * 60)) * t) * Exp(-t * 18) : 0;
        Put(to, (int)(at * Rate) + i, ((lp - hp) + body) * e * (1 - Max(0, pan)), ((lr - hr) * .7 + (lp - hp) * .3 + body) * e * (1 + Min(0, pan)));
    }
}
// Ping-pong echoes in time with the track, darker each time. Runs twice around the loop to settle.
void Echo(double[] track, double steps, double wet, double feedback)
{
    int delay = (int)(steps * Step * Rate);
    var line = new double[2 * delay];
    double dl = 0, dr = 0;
    var dry = (double[])track.Clone();
    for (int n = 0; n < 2 * length; n++)
    {
        int i = n % length, k = n % delay;
        dl += .32 * (line[2 * k] - dl); dr += .32 * (line[2 * k + 1] - dr);
        line[2 * k] = dry[2 * i] * .8 + dr * feedback;
        line[2 * k + 1] = dry[2 * i + 1] * .8 + dl * feedback;
        if (n < length) continue;
        track[2 * i] += wet * dl; track[2 * i + 1] += wet * dr;
    }
}
void Hall(double[] track, double wet)
{
    var dry = (double[])track.Clone();
    foreach (int delay in new[] { 1777, 2467, 3323, 4597, 6211, 7993 })
    {
        var line = new double[2 * delay];
        double l = 0, r = 0;
        for (int n = 0; n < 2 * length; n++)
        {
            int i = n % length, k = n % delay;
            l += .24 * (line[2 * k] - l); r += .24 * (line[2 * k + 1] - r);
            line[2 * k] = dry[2 * i] + .6 * (l - r) ;
            line[2 * k + 1] = dry[2 * i + 1] + .6 * (r + l);
            if (n < length) continue;
            track[2 * i] += wet * l; track[2 * i + 1] += wet * r;
        }
    }
}
void Print(double[] track, string name, double level, int quality)
{
    double peak = 1e-9, square = 0;
    foreach (double v in track) { peak = Max(peak, Abs(v)); square += v * v; }
    // Bring the loudness to a target, then bend the peaks instead of cutting them.
    double gain = level / Sqrt(square / track.Length);
    var pcm = new float[track.Length];
    for (int i = 0; i < pcm.Length; i++) pcm[i] = (float)(.94 * Tanh(track[i] * gain));
    var info = new ProcessStartInfo("ffmpeg") { RedirectStandardInput = true, UseShellExecute = false };
    foreach (string arg in $"-loglevel error -y -f f32le -ar {Rate} -ac 2 -i - -c:a libvorbis -q:a {quality} -fflags +bitexact -flags:a +bitexact -map_metadata -1".Split(' ')) info.ArgumentList.Add(arg);
    info.ArgumentList.Add(Path.Combine(folder, name + ".ogg"));
    using var process = Process.Start(info)!;
    process.StandardInput.BaseStream.Write(MemoryMarshal.AsBytes<float>(pcm));
    process.StandardInput.Close();
    process.WaitForExit();
    if (process.ExitCode != 0) throw new IOException(name);
    Console.WriteLine($"{name}: {track.Length / 2.0 / Rate:0.000} s, peak before limiting {peak * gain:0.00}");
}

// D minor with a leading tone at each turn. One root and chord for every two bars.
int[] roots = [38, 38, 34, 36, 38, 41, 34, 33];
int[][] chords = [[62, 65, 69], [62, 65, 69], [58, 62, 65], [60, 64, 67], [62, 65, 69], [60, 65, 69], [58, 62, 67], [57, 61, 64]];
// Sixteenths of the bass over one bar. 0 rests, 1 is the root, 2 the octave, 3 the fifth.
int[] rolling = [1, 0, 1, 1, 0, 1, 1, 2, 1, 0, 1, 1, 0, 1, 3, 2];
int[] charging = [1, 1, 2, 1, 1, 2, 1, 1, 2, 1, 1, 2, 1, 2, 3, 2];

double[] drums = Track(), bass = Track(), pads = Track(), arp = Track(), lead = Track();
for (int bar = 0; bar < Bars; bar++)
{
    int part = bar / 8, turn = bar % 8;
    double start = bar * 4 * Beat;
    bool breather = part == 2 && turn < 4;
    int root = roots[(bar / 2) % 8];
    int[] chord = chords[(bar / 2) % 8];
    for (int b = 0; b < 4; b++)
    {
        double at = start + b * Beat;
        if (!breather || b == 0) Kick(drums, at, .95);
        if (b % 2 == 1 && !(breather && turn < 2)) Noise(drums, at, .26, 15, 900, 7800, .62, 0, 176);
        if (!breather) Noise(drums, at + Beat / 2, .16, 24, 6500, 15000, .3, .15);
    }
    for (int s = 0; s < 16; s++)
    {
        double at = start + s * Step;
        Noise(drums, at, .05, 90, 8200, 16000, s % 4 == 0 ? .13 : s % 2 == 0 ? .19 : .11, s % 2 == 0 ? -.25 : .3);
        // A run of snares pulls each eight bars into the next.
        if (turn == 7 && s >= 8) Noise(drums, at, .12, 30, 1100, 8000, .16 + .04 * (s - 8), 0, 205);
        int step = (part % 2 == 0 ? rolling : charging)[s];
        if (step == 0 || breather && s % 2 == 1) continue;
        double note = root + step switch { 2 => 12, 3 => 7, _ => 0 };
        double open = breather ? 500 + 260 * turn : 900 + 500 * (part % 2) + 380 * Sin(2 * PI * (bar * 16 + s) / 128.0);
        Synth(bass, at, note, Step * .82, .5, 3, .11, 130, open * 2.1, 17, .003, .03, .62, .3);
        Synth(bass, at, note - 12, Step * .9, .3, 1, 0, 90, 260, 8, .004, .03, .2, 0);
    }
    if (bar % 2 == 0)
        foreach (int note in chord)
            Synth(pads, start, note, 8 * Beat - .1, part is 1 or 3 || breather ? .13 : .085, 7, .17, 900, 1500 + 500 * part, .5, .18, .5, .25, .95);
    if (turn == 0) Noise(drums, start, 1.9, 2.4, 3000, 14000, .34);
    // Rising noise into the drops.
    if (turn == 7) for (int s = 0; s < 32; s++) Noise(drums, start + s * Step / 2, Step, 1, 1200 + 180 * s, 5000 + 260 * s, .006 * s);

    for (int s = 0; s < 16; s++)
    {
        int i = (s * 3 + bar) % 5;
        int note = i switch { 3 => chord[0] + 12, 4 => chord[1] + 12, _ => chord[i] };
        if (part == 0 && turn < 4 && s % 2 == 1) continue;
        Synth(arp, start + s * Step, note + (part == 3 ? 12 : 0), Step * .5, .3 * (s % 4 == 0 ? 1.15 : .85), 2, .09, 500, 3600 + 1500 * Sin(2 * PI * bar / 16), 30, .002, .05, .5, .5);
    }
}
// The tune: a long call over two bars, a shorter answer, then the same with the last phrase going up.
(double Beat, int Note, double Length)[] tune =
[
    (0, 74, 1.5), (1.5, 77, 1), (2.5, 76, .5), (3, 74, 1), (4, 69, 2.5), (6.5, 72, .5), (7, 74, 1),
    (8, 77, 1.5), (9.5, 74, 1), (10.5, 72, .5), (11, 70, 1), (12, 72, 2), (14, 76, 1), (15, 79, 1),
    (16, 81, 1.5), (17.5, 79, 1), (18.5, 77, .5), (19, 76, 1), (20, 77, 2.5), (22.5, 76, .5), (23, 72, 1),
    (24, 74, 1.5), (25.5, 70, 1), (26.5, 74, .5), (27, 79, 1), (28, 76, 1.5), (29.5, 73, 1), (30.5, 76, .5), (31, 81, 1)
];
foreach (int from in new[] { 8, 24 })
    foreach (var (beat, note, hold) in tune)
    {
        double at = (from * 4 + beat) * Beat;
        Synth(lead, at, note, hold * Beat * .92, .34, 7, .2, 1500, 5200, 3, .008, .12, .35, .8, 1.2);
        if (from == 24) Synth(lead, at, note - 12, hold * Beat * .92, .2, 3, .12, 1200, 3600, 3, .008, .1, .3, .3);
    }
foreach (var (beat, note, hold) in tune.Where(n => n.Beat < 16))
    Synth(lead, (64 + beat) * Beat, note - 12, hold * Beat * .8, .17, 3, .1, 700, 1900, 2, .03, .2, .3, .5);

Echo(arp, 3, .5, .42);
Echo(lead, 6, .34, .36);
Hall(pads, .11); Hall(lead, .07); Hall(arp, .05);
// The kick pushes everything else down for a moment.
for (int i = 0; i < length; i++)
{
    double beat = (double)i / Rate / Beat, u = beat - Floor(beat), bar = beat / 4;
    bool breather = bar % 32 is >= 16 and < 20;
    double duck = breather ? 1 : 1 - .62 * Exp(-u * 5.2) * Min(1, u * 60 + .3);
    for (int k = 2 * i; k < 2 * i + 2; k++)
    {
        bass[k] *= duck; pads[k] *= duck; arp[k] *= .5 + .5 * duck; lead[k] *= .6 + .4 * duck;
    }
}
double[] drive = Track(), chase = Track();
for (int i = 0; i < drive.Length; i++)
{
    drive[i] = .78 * drums[i] + .8 * bass[i] + pads[i];
    chase[i] = .8 * arp[i] + lead[i];
}
Print(drive, "race-drive", .24, 5);
Print(chase, "race-chase", .13, 4);

// Short cues, each printed in its own small loop length.
void Cue(string name, double seconds, double level, Action<double[]> play)
{
    int whole = length;
    length = (int)(seconds * Rate);
    var track = Track();
    play(track);
    for (int i = 0; i < length; i++) { double e = Min(1, (length - i) / (.02 * Rate)); track[2 * i] *= e; track[2 * i + 1] *= e; }
    Print(track, name, level, 4);
    length = whole;
}
void Bell(double[] to, double at, double hz, double gain, double decay, double pan = 0)
{
    for (int i = 0; at * Rate + i < length - 1; i++)
    {
        double t = (double)i / Rate, e = Min(1, t * 900) * Exp(-t * decay) * gain;
        double s = (Sin(2 * PI * hz * t + 1.1 * Exp(-t * 14) * Sin(2 * PI * hz * 2.01 * t)) + .3 * Sin(2 * PI * hz * 3 * t) * Exp(-t * 20)) * e;
        Put(to, (int)(at * Rate) + i, s * (1 - Max(0, pan)), s * (1 + Min(0, pan)));
    }
}
Cue("count", .42, .13, t => { Bell(t, 0, Hz(69), 1, 11); Bell(t, 0, Hz(57), .7, 13); });
Cue("go", 1.1, .16, t => { foreach (int n in new[] { 69, 74, 77, 81 }) Synth(t, 0, n, .5, .5, 5, .16, 1200, 7000, 5, .003, .3, .4, .8); Kick(t, 0, .9); });
Cue("cell", .5, .1, t => { Bell(t, 0, Hz(86), .8, 12, -.3); Bell(t, .055, Hz(93), 1, 9, .3); });
Cue("near", .62, .1, t =>
{
    // Air folding past the helmet: noise swept up and away.
    double l = 0, r = 0, l2 = 0, r2 = 0;
    for (int i = 0; i < length; i++)
    {
        double s = (double)i / Rate, u = s / .62, e = Sin(PI * Pow(u, .55)), cut = Min(.42, 2 * Sin(PI * (500 + 5200 * Sin(PI * Min(1, u * 1.3))) / Rate));
        double n = rng.NextDouble() * 2 - 1, m = rng.NextDouble() * 2 - 1;
        l += cut * (n - l2 - .45 * l); l2 += cut * l;
        r += cut * (m - r2 - .45 * r); r2 += cut * r;
        Put(t, i, l * e * (1 - .7 * u), r * e * (.3 + .7 * u));
    }
});
Cue("boost", 1.25, .16, t =>
{
    Noise(t, 0, 1.2, 3.1, 300, 5200, 1.1);
    for (int i = 0; i < 40; i++) Noise(t, i * .012, .08, 20, 500 + 70 * i, 1500 + 200 * i, .5);
    Kick(t, 0, .8);
});
Cue("menu", .12, .07, t => Bell(t, 0, Hz(81), 1, 42));
Cue("select", .7, .12, t => { Bell(t, 0, Hz(74), 1, 9); Bell(t, .07, Hz(81), 1, 7); Bell(t, .14, Hz(86), .8, 6); });
