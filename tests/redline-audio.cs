#!/usr/bin/env dotnet
// Drive Redline through the desktop and browser mixer without drawing frames.
// Usage: dotnet run -c Release tests/redline-audio.cs [-- drive.wav]
#:project ../samples/Redline/Game.csproj
#:include Support/Check.cs
#:property PublishAot=false
using Mantis.Game;
using Mantis.TestSupport;
using MantisProject;
using static Mantis.Game.PlayerButtons;

return await Check.Run(() =>
{
    const int rate = 48000, ticks = 540;
    using var wave = args.Length == 0 ? null : WaveRecorder.Create(args.Single(), rate);
    var mixer = new SoundMixer(rate) { Capture = wave };
    var player = new AudioPlayer(mixer);
    var samples = new float[2 * (rate / Game.TicksPerSecond)];
    var game = new ProjectGame();
    var loops = new AudioLoops();
    game.Reset();

    // Switching the garage selection must keep the same live loop key
    // while changing its tuning. Leave the optional drive recording alone.
    var pitches = new HashSet<float>();
    game.StepCommand(new(MoveY: -1));
    for (int model = 0; model < 5; model++)
    {
        loops.Clear();
        game.Loops(loops);
        Check.That(loops.Contains("idle") && !loops.Contains("tyres"));
        for (int i = 0; i < loops.Count; i++)
        {
            var (key, sound) = loops[i];
            if (key == "idle")
                Check.That(sound.Volume > 0 && sound.Pitch is > 0 and < 2 && pitches.Add(sound.Pitch), model);
        }
        game.StepCommand(new(Pressed: Vault));
    }
    Check.Equal("Lynx RS", (string)game.VehicleState["car"]!);
    game.Reset();

    double idle = 0, drive = 0, stereo = 0;
    float left = 0, right = 0, peak = 0, boundary = 0;
    bool upshift = false, slide = false, cockpit = false;
    for (int tick = 1; tick <= ticks; tick++)
    {
        // Start Copper Ridge in the default cabin, then switch to chase and slide.
        bool drift = tick is >= 300 and < 342;
        game.StepCommand(new(MoveX: drift ? .55f : 0, Lean: tick == 61 ? 1 : 0,
            MoveY: tick < 61 || tick >= 470 ? 0 : 1, Held: drift ? Jump : None, Pressed: tick == 255 ? Crouch : None));
        loops.Clear();
        game.Loops(loops);
        Check.Equal(tick >= 61, loops.Contains("rain"));
        if (tick <= 60) Check.That(loops.Contains("idle") && !loops.Contains("tyres"));
        if (drift && loops.Contains("scrub")) slide = true;
        for (int i = 0; i < loops.Count; i++)
        {
            var (key, sound) = loops[i];
            if (key == "rain") Check.That(sound.Volume > 0 && sound.Group == AudioGroup.Ambience);
            if (key != "intake") continue;
            Check.Equal(tick is >= 61 and < 255, sound.LowPass > 0);
            cockpit |= sound.LowPass > 0;
        }
        foreach (var e in game.Events)
            if (e.Kind == "shift" && e.ObjectId == "up" && game.SpatialSoundFor(e) != null) upshift = true;

        player.Advance(game);
        mixer.Mix(samples);
        // Watch for clicks when a new tick starts or changes layers. Impacts
        // can have much steeper transients within the block.
        boundary = Math.Max(boundary, Math.Max(Math.Abs(samples[0] - left), Math.Abs(samples[1] - right)));
        (left, right) = (samples[^2], samples[^1]);
        double energy = 0;
        for (int i = 0; i < samples.Length; i += 2)
        {
            float l = samples[i], r = samples[i + 1];
            peak = Math.Max(peak, Math.Max(Math.Abs(l), Math.Abs(r)));
            energy += l * l + r * r;
            stereo += (l - r) * (l - r);
        }
        double rms = Math.Sqrt(energy / samples.Length);
        Check.That(double.IsFinite(rms) && rms > .001, $"tick {tick}, RMS {rms}");
        if (tick <= 60) idle += rms / 60;
        if (tick is > 180 and <= 240)
        {
            Check.That(loops.Contains("exhaust") && loops.Contains("tyres"));
            drive += rms / 60;
        }
    }
    double difference = Math.Sqrt(stereo / (ticks * (rate / Game.TicksPerSecond)));
    Console.WriteLine($"Redline RMS idle {idle:F4}, driving {drive:F4}, L-R {difference:F4}, peak {peak:F4}, max tick step {boundary:F4}.");
    Check.That(upshift && slide && cockpit, $"upshift {upshift}, slide {slide}, cockpit {cockpit}");
    Check.That(drive > idle && difference > .005);
    Check.That(peak < .9 && boundary < .35);
    Check.That(!mixer.TryTakeFault(out var fault), fault);
    if (wave != null) Check.Equal((long)ticks * rate / Game.TicksPerSecond, wave.Frames);
    return Task.CompletedTask;
});
