#!/usr/bin/env dotnet
// Makes the voices of the crows and the beat of their wings. Needs ffmpeg.
// Usage: dotnet run samples/NightParade/Art/hounds/voices.cs
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.CompilerServices;
using static System.Math;

string folder = Path.Combine(Path.GetDirectoryName(Here())!, "ogg"); Directory.CreateDirectory(folder);
const int Rate = 44100; uint seed = 1;
double Dice() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return seed / 4294967296.0; }

// A throat that rattles: two strings that beat against each other, with breath in it, through the pipe of the beak.
for (int take = 0; take < 5; take++)
{
    seed = (uint)(take * 7919 + 11); int calls = take is 1 or 3 ? 3 : take == 4 ? 1 : 2; double pitch = 1 + (Dice() - .5) * .16, long_ = take == 4 ? .52 : .26 + .07 * Dice(), gap = .17 + .06 * Dice();
    var x = new double[(int)(Rate * (calls * (long_ + gap) + .25))]; var pipe = new Pipe[] { new(1180 * pitch, 5), new(1720 * pitch, 7), new(2650 * pitch, 8), new(3900 * pitch, 6) }; double[] loud = [1, .95, .55, .28]; double one = 0, two = 0, drift = 0;
    for (int i = 0; i < x.Length; i++)
    {
        double t = i / (double)Rate, u = t % (long_ + gap), k = u / long_; int n = (int)(t / (long_ + gap)); double on = n < calls && k < 1 ? Min(1, k * 14) * Pow(1 - k, .55) * (n == 0 ? 1 : .86) : 0;
        drift += ((Dice() - .5) * .5 - drift) * .004; double f = 455 * pitch * (1 + .13 * Sin(PI * Min(1, k * 1.25)) - .10 * k + drift * .9 - .02 * n);
        one += f / Rate; two += f * .5 * 1.031 / Rate; double a = one % 1, b = two % 1, pulse = (a < .22 ? Sin(PI * a / .22) : -.18) * (.62 + .38 * Sign(Sin(2 * PI * b))) + (Dice() - .5) * (.55 + .4 * k); double y = 0;
        for (int p = 0; p < 4; p++) y += pipe[p].Run(pulse * on) * loud[p]; x[i] = Tanh(y * 1.5);
    }
    Save($"caw_{take}", x, -11);
}
// Many wings at once: each stroke is a soft blow of air and a rustle of quills.
for (int take = 0; take < 3; take++)
{
    seed = (uint)(take * 104729 + 5); var x = new double[(int)(Rate * 2.6)]; int birds = 5;
    for (int b = 0; b < birds; b++)
    {
        double start = Dice() * .4, beat = 5.4 + Dice() * 1.4, away = .9 + .5 * Dice(), low = 0, mid = 0, last = 0;
        for (int i = 0; i < x.Length; i++) { double t = i / (double)Rate - start; if (t < 0) continue; double k = t * beat * (1 - .06 * t) % 1, blow = k < .42 ? Pow(Sin(PI * k / .42), 2) : .12 * Pow(Sin(PI * (k - .42) / .58), 2), n = Dice() - .5; low += (n - low) * .055; mid += (n - mid) * .32; double quill = mid - last; last = mid; x[i] += (low * 4.2 + quill * 1.1 * blow) * blow * Exp(-t * away); }
    }
    Save($"wings_{take}", x, -15);
}

void Save(string name, double[] x, double loud)
{
    double most = x.Max(Abs), gain = Pow(10, loud / 20) / Max(1e-9, most); string wav = Path.Combine(Path.GetTempPath(), name + ".wav");
    using (var w = new BinaryWriter(File.Create(wav))) { int n = x.Length * 2; w.Write("RIFF"u8); w.Write(36 + n); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(n); for (int i = 0; i < x.Length; i++) w.Write((short)(Clamp(x[i] * gain * Min(1, (x.Length - i) / 2000.0), -1, 1) * 32767)); }
    var go = Process.Start(new ProcessStartInfo("ffmpeg", ["-v", "error", "-y", "-i", wav, "-c:a", "libvorbis", "-q:a", "5", Path.Combine(folder, name + ".ogg")]))!; go.WaitForExit(); File.Delete(wav); Console.WriteLine($"{name} {x.Length / (double)Rate:F2} s");
}
static string Here([CallerFilePath] string path = "") => path;

/// <summary>One resonance of the pipe.</summary>
sealed class Pipe(double at, double sharp)
{
    private readonly double _w = 2 * Sin(PI * at / 44100), _q = 1 / sharp; private double _low, _band;
    public double Run(double x) { double high = x - _low - _q * _band; _band += _w * high; _low += _w * _band; return _band * _q * 2; }
}
