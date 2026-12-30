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
        let enabled, click, key, press, pump, seconds, frames, rate, worklet;
        const button = {contains: () => false, setAttribute() {}};
        const $ = () => button;
        const document = {
            querySelector: s => s.includes('audio-tail') || enabled,
            addEventListener(name, f) {
                if (name === 'click') click = f;
                if (name === 'keydown') key = f;
                if (name === 'pointerdown') press = f;
            }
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
            constructor() { worklet = this; }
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
            press = undefined;
            const host = setupAudio(runtime, game);
            click({ isTrusted: true });
            await Promise.resolve();
            await Promise.resolve();
            pump();
            const base = enabled ? .128 : .08;
            const initial = frames;
            if (Math.abs(frames - rate * base) > 1) throw Error('Wrong initial queue depth');
            if (!enabled) {
                if (host.impact || press) throw Error('Non-participating game received a reserve');
                continue;
            }
            // A timer fired 8 ms ago. Refill even this young queue to cover
            // a 110 ms road build plus 14 ms of scheduling and dispatch.
            seconds = .008;
            host.beforeDraw();
            seconds += .124;
            if (frames < seconds * rate) throw Error('Road build depleted the queue');
            pump();
            for (const action of [press, key]) {
                const before = frames;
                action({isTrusted: true, code: 'KeyA'});
                if (frames !== before) throw Error('Input mixed before Advance');
                host.beforeDraw();
                seconds += .156;
                if (frames < seconds * rate) throw Error('Stage change depleted the queue');
                pump();
                if (window.mantisAudio().lead !== base) throw Error('Input reserve stuck');
            }
            key({isTrusted: true, code: 'KeyA', repeat: true});
            press({isTrusted: false});
            host.beforeDraw();
            if (window.mantisAudio().lead !== base) throw Error('Repeat or synthetic press armed a reserve');
            const beforeHit = frames;
            host.impact();
            if (frames !== beforeHit) throw Error('Re-entered the game during Advance');
            host.beforeDraw();
            seconds += .145;
            if (frames < seconds * rate) throw Error('Impact depleted the queue');
            if (window.mantisAudio().lead !== .168) throw Error('Impact reserve ended early');
            for (; seconds < 1.6; seconds += .02) pump();
            if (window.mantisAudio().lead !== base || frames / rate - seconds > base)
                throw Error('Temporary reserve stuck');
            worklet.port.onmessage({data:{underruns:1,starved:128,covered:128}});
            if (window.mantisAudio().lead <= base) throw Error('No response to a worklet underrun');
            for (let i = 0; i < 260; i++, seconds += .02) pump();
            if (window.mantisAudio().lead !== base || window.mantisAudio().starvedFrames !== 128)
                throw Error('Stable playback retained extra lead or lost telemetry');
            press({isTrusted: true});
            host.impact();
            host.stop();
            if (frames || window.mantisAudio().lead !== base) throw Error('Reserve survived stop');
            host.beforeDraw();
            if (window.mantisAudio().lead !== base) throw Error('Pending action survived stop');
        }
        return 'Verified 124 ms road stall, 156 ms stage changes, 145 ms impact, recovery and reset at three rates.';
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
