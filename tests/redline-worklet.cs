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
// Exercise the shipping queue policy with a deterministic audio clock. A
// real-time test cannot force exactly when the browser stalls for a panel.
int setup = source.IndexOf("function setupAudio(", StringComparison.Ordinal);
int end = source.IndexOf("\n}", setup, StringComparison.Ordinal);
Console.WriteLine(await page.EvaluateAsync<string>("""
    async () => {
        const window = {}, params = new URLSearchParams();
        let enabled, click, pump, seconds, frames, rate;
        const button = {contains: () => false, setAttribute() {}};
        const $ = () => button;
        const document = {
            querySelector: s => s.includes('audio-tail') || enabled,
            addEventListener: (name, f) => { if (name === 'click') click = f; }
        };
        const setInterval = f => { pump = f; }, clearInterval = () => {};
        class AudioContext {
            state = 'running';
            sampleRate = rate;
            audioWorklet = {addModule() {}};
            get currentTime() { return seconds; }
            addEventListener() {}
        }
        class AudioWorkletNode {
            port = { postMessage(data) { if (data === 'flush') frames = 0; else frames += data.length / 2; } };
            connect() {}
        }
        const mixProcessor = '', runtime = { localHeapViewF32: () => new Float32Array(16384) };
        const game = {
            AudioOpen() {}, AudioEnable() {}, AudioStop() {}, AudioStatus: () => '{}',
            AudioMix(n) { if (n < 128 || n > 8192) throw Error('Invalid mix size'); return 0; }
        };
    """ + source[setup..(end + 2)] + """
        for (rate of [44100, 48000, 96000]) for (enabled of [false, true]) {
            frames = seconds = 0;
            const host = setupAudio(runtime, game);
            click({ isTrusted: true });
            await Promise.resolve();
            await Promise.resolve();
            pump();
            const base = enabled ? .108 : .08;
            const initial = frames;
            if (Math.abs(frames - rate * base) > 1) throw Error('Wrong initial queue depth');
            if (!enabled) {
                if (host.impact) throw Error('Non-participating game received a reserve');
                continue;
            }
            seconds = .008;
            host.impact();
            if (frames !== initial) throw Error('Re-entered the game during Advance');
            host.beforeDraw();
            seconds += .145;
            if (frames < seconds * rate) throw Error('Impact depleted the queue');
            for (; seconds < 1.1; seconds += .02) pump();
            if (window.mantisAudio().lead !== base || frames / rate - seconds > base)
                throw Error('Temporary reserve stuck');
            host.impact();
            host.stop();
            if (frames || window.mantisAudio().lead !== base) throw Error('Reserve survived stop');
        }
        return 'Verified opt-in, impact, 145 ms stall, drain and stop at three sample rates.';
    }
    """));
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
