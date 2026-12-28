#!/usr/bin/env dotnet
// Usage: dotnet run tests/redline-worklet.cs [-- artifacts/redline-web]
// Exercise the shipped processor in 128-frame quanta with a known stall.
// A real AudioContext cannot guarantee the point at which the queue drains.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Microsoft.Playwright;

var directory = args.Length == 0 ? "src/Mantis.Web/wwwroot" : args.Single();
var source = File.ReadAllText(Path.Combine(directory, "main.js"));
const string marker = "const mixProcessor = `";
int start = source.IndexOf(marker, StringComparison.Ordinal);
if (start < 0) throw new InvalidOperationException("No browser mixer.");
start += marker.Length;
string processor = source[start..source.IndexOf('`', start)];
using var pw = await Playwright.CreateAsync();
string? exe = Environment.GetEnvironmentVariable("CHROMIUM_PATH");
await using var browser = await pw.Chromium.LaunchAsync(new()
{
    ExecutablePath = exe, Channel = exe == null ? "msedge" : null, Headless = true
});
var page = await browser.NewPageAsync();
Console.WriteLine(await page.EvaluateAsync<string>("""
    () => {
        let Mixer, currentFrame = 0, sampleRate, reported;
        const registerProcessor = (_, type) => Mixer = type;
        class AudioWorkletProcessor { port = { postMessage: message => reported = message }; }
    """ + processor + """
        const check = (ok, message) => { if (!ok) throw Error(message) };
        for (const rate of [44100, 48000, 96000]) {
            sampleRate = rate;
            for (const tail of [false, true]) {
                const mixer = new Mixer({processorOptions: {tail}});
                const left = new Float32Array(128), right = new Float32Array(128);
                const send = data => mixer.port.onmessage({data});
                const sine = i => .4 * Math.sin(2 * Math.PI * 184 * i / rate);
                let last = 0, step = 0;
                function run() {
                    mixer.process([], [[left, right]]);
                    currentFrame += 128;
                    let power = 0;
                    for (let i = 0; i < left.length; i++) {
                        check(left[i] === -right[i] && Math.abs(left[i]) <= .401, "stereo or peak");
                        step = Math.max(step, Math.abs(left[i] - last));
                        last = left[i];
                        power += last * last;
                    }
                    return power;
                }
                const block = Float32Array.from({length: 2 * (Math.ceil(rate * .09) + 45)},
                    (_, i) => (i % 2 ? -1 : 1) * sine(i >> 1));
                check(run() === 0, "unprimed signal");
                send(block);
                for (let i = 0; i < Math.floor(block.length / 256); i++) {
                    run();
                    check(left[0] === block[i * 256], "healthy audio changed");
                }
                const quanta = Math.ceil(rate * .06 / 128);
                run();
                for (let i = 1; i < quanta; i++)
                    check(tail ? run() > .05 : run() === 0, "short gap");
                send(block);
                for (let i = 0; i < quanta; i++) run();
                if (tail) check(step < .04, "click across gap or recovery");
                // Replay the longer gap seen on a loaded stage transition.
                // Count the frames remaining in the live block before starvation.
                const remaining = block.length / 2 - 128 * quanta;
                const longGap = Math.ceil((remaining + .29 * rate) / 128);
                for (let i = 0; i < longGap; i++) {
                    const power = run();
                    if (tail) check(power > .01, "early silence in 290 ms gap");
                }
                send(block);
                for (let i = 0; i < quanta; i++) run();
                if (tail) check(step < .04, "click after long gap");
                for (let i = 0; i < 8 * quanta; i++) run();
                check(run() === 0 && reported.underruns === 3, "bounded decay or missing underrun");
                check(reported.starved > 0 && (reported.covered > 0) === tail, "telemetry");
                send(block);
                for (let i = 0; i < quanta; i++) run();
                send("flush");
                check(run() === 0, "flush played a stale tail");
                send(new Float32Array(384));
                check(run() === 0 && run() === 0, "stale audio after resume");
            }
        }
        return "Verified live audio, 60 and 290 ms gaps, recovery, decay, counters and flush at 44.1, 48 and 96 kHz.";
    }
    """));
