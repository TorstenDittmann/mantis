#!/usr/bin/env dotnet
// Usage: dotnet run benchmarks/redline-stage.cs -- artifacts/redline-web [--fixed [--profile]] [--discrete] [--corsa|--rain|--hood|--east|--west] [--chase] [--short|--metres=N] [--simulation] [--audio] [--progress]
// Steer through a stage in real time. Measure new rendered frames observed by requestAnimationFrame,
// including stalls after the countdown. These timings do not measure display presentation.
#:project ../tests/Support/Mantis.TestSupport.csproj
#:include ../samples/Redline/*.cs
#:property PublishAot=false
using Mantis.TestSupport;
using MantisProject;
using Microsoft.Playwright;
using System.Text.Json;

int metres = 0;
var options = args.Skip(1).ToList();
foreach (string option in options.Where(o => o.StartsWith("--metres=", StringComparison.Ordinal)).ToArray())
{
    if (metres != 0 || !int.TryParse(option.AsSpan(9), out metres) || metres <= 0 || options.Contains("--short"))
        throw new ArgumentException("Choose --short or one positive --metres=N distance.");
    options.Remove(option);
}
if (args.Length < 1 || options.Except(["--corsa", "--rain", "--hood", "--east", "--west", "--chase", "--fixed", "--profile",
    "--discrete", "--short", "--simulation", "--audio", "--progress"]).Any())
    throw new ArgumentException("Expected a player directory and optional --metres=N --corsa --rain --hood --east --west --chase --fixed --profile --discrete --short --simulation --audio --progress.");
if (args.Count(a => a is "--corsa" or "--rain" or "--hood" or "--east" or "--west") > 1)
    throw new ArgumentException("Select only one stage.");
int stage = args.Contains("--corsa") ? 1 : args.Contains("--rain") ? 2 : args.Contains("--hood") ? 3 :
    args.Contains("--east") ? 4 : args.Contains("--west") ? 5 : 0;
bool locked = args.Contains("--fixed"), discrete = args.Contains("--discrete");
bool profile = args.Contains("--profile");
if (profile && !locked) throw new ArgumentException("Use --fixed to compare CPU profiles at the same resolution.");
string folder = Path.GetFullPath(args[0]);
await using var site = await StaticSite.Start(folder);
using var pw = await Playwright.CreateAsync();
string? exe = Environment.GetEnvironmentVariable("CHROMIUM_PATH");
await using var browser = await pw.Chromium.LaunchAsync(new()
{
    ExecutablePath = exe, Channel = exe == null ? "msedge" : null, Headless = true,
    Args = discrete ? ["--enable-gpu", "--force-high-performance-gpu"] : ["--enable-gpu"]
});
var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1920, Height = 1080 }, DeviceScaleFactor = 1 });
page.SetDefaultTimeout(180000);
var errors = Browser.Errors(page);
bool progress = args.Contains("--progress");
if (progress)
    page.Console += (_, message) =>
    {
        if (message.Text.StartsWith("Redline ", StringComparison.Ordinal)) Console.Error.WriteLine(message.Text);
    };
await page.AddInitScriptAsync("""
    window.pad = {connected: true, mapping: 'standard', index: 0, axes: [0,0,0,0],
        buttons: Array.from({length: 16}, () => ({value: 0}))};
    Object.defineProperty(navigator, 'getGamepads', {value: () => [pad]});
    """);
if (locked)
{
    // Player exports ignore URL options. Override just the resolution input in this browser context.
    // Leave the files on disk and the renderer, quality, clock and input paths untouched.
    const string match = "resolution, playback:";
    string source = File.ReadAllText(Path.Combine(folder, "main.js"));
    if (!source.Contains(match)) throw new InvalidOperationException("Cannot fix the internal scale on this player.");
    string script = source.Replace(match, "resolution: 'off|1', playback:");
    // Collect CPU samples separately from ordinary pacing runs. Profiling itself costs frame time.
    if (profile)
    {
        const string draw = "game.Draw(is3D, resize(), yaw, moving ? remainder : 1);";
        if (!script.Contains(draw)) throw new InvalidOperationException("Cannot time draws on this player.");
        script = script.Replace("const profile = params.get('profile') === '1';", "const profile = true;")
            .Replace(draw, "const startDraw = performance.now(); " + draw + " window.drawMs = performance.now() - startDraw;");
    }
    await page.RouteAsync("**/main.js", r => r.FulfillAsync(new() { Body = script, ContentType = "text/javascript" }));
}
await page.GotoAsync(site.Url);
await page.WaitForFunctionAsync("() => document.body.dataset.ready === 'true'");
var ready = await page.EvaluateAsync<JsonElement>("""
    async () => {
        const runtime = getDotnetRuntime(0);
        const {Mantis} = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
        window.vehicle = () => JSON.parse(Mantis.Web.Program.Snapshot()).state.vehicle;
        const canvas = document.querySelector('canvas');
        return {ms: performance.getEntriesByName('mantis-ready')[0].startTime,
            adapter: mantisRenderer.adapter, software: mantisRenderer.software,
            width: canvas.width, height: canvas.height, textures: window.mantisAssets?.textures};
    }
    """);
if (ready.GetProperty("software").GetBoolean() || ready.GetProperty("width").GetInt32() != 1920 ||
    ready.GetProperty("height").GetInt32() != 1080) throw new InvalidOperationException(ready.ToString());
bool sound = args.Contains("--audio");
if (sound)
{
    await page.Locator("canvas").First.ClickAsync();
    await page.WaitForFunctionAsync("() => window.mantisAudio?.()?.activeVoices > 0");
}
if (args.Contains("--simulation") && await page.EvaluateAsync<bool>("() => vehicle().handling === 'casual'"))
{
    await page.Keyboard.PressAsync("Shift");
    await page.WaitForFunctionAsync("() => vehicle().handling === 'simulation'");
}
if (stage != 0)
{
    // Directions are sampled axes. Hold until a tick registers the intended
    // stage, then release the key before pressing the throttle.
    string key = stage switch { 1 => "d", 2 => "e", 3 => "Space", 4 => "q", _ => "a" };
    await page.Keyboard.DownAsync(key);
    try { await page.WaitForFunctionAsync("stage => vehicle().stage === stage", stage, new() { Timeout = 10000 }); }
    finally { await page.Keyboard.UpAsync(key); }
}
if (stage == 2)
{
    await page.Keyboard.PressAsync("c");
    await page.WaitForFunctionAsync("() => vehicle().camera === 5");
}
bool chase = args.Contains("--chase");
if (chase)
{
    await page.Keyboard.PressAsync("r");
    await page.WaitForFunctionAsync("() => vehicle().camera === 0");
}
await page.WaitForTimeoutAsync(4500);
async Task<JsonElement?> AudioHealth() =>
    sound ? await page.EvaluateAsync<JsonElement>("() => mantisAudio()") : null;
var audioBefore = await AudioHealth();
var result = await page.EvaluateAsync<JsonElement>("""
    ({limit, metres, line, hood, progress, status}) => new Promise((resolve, reject) => {
        let audio = status && JSON.parse(status);
        // Corsa Alta samples the lateral offset twice per metre. Mount Hood
        // samples the unwrapped tangent angle once per metre instead.
        const survey = line ? s => {
            const u = (hood ? 1 : 2)*(s+16), i = Math.floor(u);
            return line[i] + (line[i+1] - line[i])*(u-i);
        } : vehicle().stage === 2
            ? s => 16*Math.sin(s/38) - 7*Math.sin(s/18) + 2.8*Math.sin(s/12)
            : s => 22*Math.sin(s/59) - 10*Math.sin(s/27) + 3*Math.sin(s/14);
        const angle = hood ? survey : s => Math.atan(survey(s+.5) - survey(s-.5));
        // Integrate the road tangent into a chord relative to the current
        // station, so the pilot can see round bends in any compass direction.
        function target(s, ahead, offset) {
            if (!hood) return Math.atan((survey(s+ahead) - survey(s) - offset) / ahead);
            const a = angle(s), b = angle(s + ahead/2) - a, c = angle(s + ahead) - a;
            return Math.atan2((4*Math.sin(b) + Math.sin(c))*ahead/6 - offset,
                (1 + 4*Math.cos(b) + Math.cos(c))*ahead/6);
        }
        const stick = x => Math.sign(x) * (.18 + .82 * Math.min(1, Math.abs(x)));
        const begin = performance.now(), samples = [], slow = [], cpu = [];
        let last = mantisRenderer.frames, firstDraw, heading, ticks, texturesAtGo, held = false;
        let bestStation = -1, progressAt = 0, stopped = false;
        // A suspended renderer can leave requestAnimationFrame running with a
        // frozen frame counter. Detect that even on a 40 minute route timeout.
        const watchdog = setInterval(() => {
            if (performance.now() - begin - progressAt < 30000) return;
            clearInterval(watchdog);
            stopped = true;
            reject(Error('No progress for 30 seconds at ' + bestStation.toFixed(1) + ' m'));
        }, 2000);
        // One record per kilometre and per audio shortage. Sampling once a
        // second keeps the mixer status call out of the per-frame hot path.
        const checkpoints = [], audioEvents = [], runtime = getDotnetRuntime(0);
        let nextKm = 0, nextAudio = 0, recentGap = 0, recentStation = 0;
        function checkpoint(now, v, final) {
            const s = v.station, elapsedMs = Math.round(now - samples[0]);
            if (audio && (now >= nextAudio || final)) {
                const a = mantisAudio();
                if (a.underruns !== audio.underruns || a.starvedFrames !== audio.starvedFrames)
                    audioEvents.push({station: Math.round(s), elapsedMs, underruns: a.underruns,
                        starvedFrames: a.starvedFrames, coveredFrames: a.coveredFrames,
                        worstRecentMs: +recentGap.toFixed(2), worstRecentStation: Math.round(recentStation)});
                audio = a;
                recentGap = 0;
                nextAudio = now + 1000;
            }
            if (s < nextKm && !final) return;
            const fps = elapsedMs ? +((samples.length - 1) * 1000 / elapsedMs).toFixed(2) : null;
            const wasmMiB = runtime.localHeapViewF32().buffer.byteLength / 1048576;
            checkpoints.push({station: Math.round(s), elapsedMs, fps, wasmMiB, impacts: v.impacts,
                textures: window.mantisAssets?.textures?.applied, underruns: audio?.underruns});
            if (progress) console.info('Redline ' + JSON.stringify(checkpoints.at(-1)));
            nextKm += 1000;
        }
        // Attribute each gap to the 100 m section where it ended. In addition
        // to the existing >50 ms trace, retain the worst gap even in otherwise
        // smooth sections so regular streaming costs are visible.
        const sections = [];
        let section;
        function drive() {
            if (stopped) return;
            const now = performance.now() - begin;
            held ||= mantisRenderer.held;
            if (mantisRenderer.frames !== last) {
                last = mantisRenderer.frames;
                const v = vehicle(), s = v.station, u = v.speed;
                if (s > bestStation + .5) { bestStation = s; progressAt = now; }
                // Follow the centreline with yaw damping. Slow before the tightest bend in sight.
                const worldHeading = hood ? angle(s) + v.heading : v.heading;
                const delta = heading == null || ticks === v.timeTicks ? 0 :
                    (worldHeading - heading) * 60 / (v.timeTicks - ticks);
                heading = worldHeading;
                ticks = v.timeTicks;
                const casual = v.handling === 'casual';
                const ahead = hood && !casual ? 5.5 + u*.43 : 6 + u*(casual ? .44 : .46);
                const aim = target(s, ahead, v.offset);
                let goal = casual ? 38 : hood ? 31 : 32;
                for (let i = 0; i < 95; i += 4) {
                    const curve = Math.max(.002, Math.abs(angle(s+i+10) - angle(s+i-10)) / 20);
                    const cap = hood
                        ? (casual ? 11.5 : 4.9) / curve + Math.max(0, i-10) * (casual ? 16 : 7)
                        : (casual ? 15 : 5.1) / curve + Math.max(0, i-9) * (casual ? 16 : 7);
                    goal = Math.min(goal, Math.sqrt(cap));
                }
                pad.axes[0] = stick(casual
                    ? (aim - v.heading - .03*delta) * (1.4 + .0036*u*u)
                    : hood ? (aim - v.heading - .06*delta) * (.96 + .0044*u*u)
                    : (aim - v.heading - .067*delta) * (.86 + .004*u*u));
                pad.axes[1] = -stick((goal - u) * .65);
                const final = v.finished || now > limit || (metres > 0 && s >= metres);
                if (ticks > 0) {
                    texturesAtGo ??= {...window.mantisAssets?.textures};
                    firstDraw ??= last;
                    // Preserve the expensive frames even when they fall between periodic samples.
                    const gap = samples.length ? now - samples.at(-1) : 0;
                    if (window.mantisProfile && (samples.length % 10 === 0 || gap > 40)) {
                        const {frame, submissionMs, uploadMs, uploadedBytes, drawCalls, passes,
                            allocatedBytes, collections, fullCollections} = window.mantisProfile;
                        if (passes && frame !== cpu.at(-1)?.frame)
                            cpu.push({frame, station:s, gapMs:+gap.toFixed(2), drawMs:+window.drawMs.toFixed(2),
                                submissionMs, uploadMs, uploadedBytes, drawCalls, allocatedBytes, collections, fullCollections,
                                shadowRedraws:passes.shadow?.cascades?.filter(c=>c.redrawn).length,
                                shadow:passes.shadow?.cpuMs, views:passes.views?.cpuMs,
                                depth:passes.depth?.cpuMs, color:passes.color?.cpuMs,
                                postProcess:passes.postProcess?.cpuMs});
                    }
                    const at = +now.toFixed(2);
                    if (samples.length) {
                        const ms = at - samples.at(-1);
                        const from = Math.floor(s / 100) * 100;
                        if (section?.from !== from) {
                            section = {from, intervals: 0, over33ms: 0, held: 0, worstMs: 0, station: 0};
                            sections.push(section);
                        }
                        section.intervals++;
                        if (held) section.held++;
                        if (ms > 1000 / 30) section.over33ms++;
                        if (ms > section.worstMs) {
                            section.worstMs = +ms.toFixed(2);
                            section.station = +s.toFixed(2);
                        }
                        if (ms > recentGap) { recentGap = ms; recentStation = s; }
                        if (ms > 50) slow.push({ms: +ms.toFixed(2), station: +s.toFixed(2), held});
                    }
                    samples.push(at);
                    if (s >= nextKm || (audio && now >= nextAudio) || final) checkpoint(now, v, final);
                }
                held = false;
                if (final) {
                    clearInterval(watchdog);
                    // A callback can miss a counter change. Report submissions
                    // over the same interval separately from callback timing.
                    resolve({samples, slow, cpu, sections, checkpoints, audioEvents, vehicle: v, submissions: last - firstDraw,
                        texturesAtGo, texturesAtEnd: {...window.mantisAssets?.textures}});
                    return;
                }
            }
            requestAnimationFrame(drive);
        }
        pad.axes[1] = -1;
        drive();
    })
    """, new { metres, limit = args.Contains("--short") ? 22000 : ProjectGame.DriverLimit(stage),
        line = ProjectGame.DriverSurvey(stage), hood = stage >= 3, progress, status = audioBefore?.GetRawText() });
var audioAfter = await AudioHealth();
var cpu = result.GetProperty("cpu");
if (profile && cpu.GetArrayLength() == 0) throw new InvalidOperationException("No CPU samples recorded.");
if (result.GetProperty("vehicle").GetProperty("camera").GetInt32() != (chase ? 0 : 5))
    throw new InvalidOperationException("Unexpected driving camera.");
if (result.GetProperty("vehicle").GetProperty("stage").GetInt32() != stage)
    throw new InvalidOperationException("Unexpected driving stage.");
if (metres > 0 && result.GetProperty("vehicle").GetProperty("station").GetDouble() < metres)
    throw new InvalidOperationException($"Car did not reach {metres} m.");
if (!args.Contains("--short") && metres == 0 && !result.GetProperty("vehicle").GetProperty("finished").GetBoolean())
    throw new InvalidOperationException("Driving time expired before the finish.");
if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
var samples = result.GetProperty("samples").Deserialize<double[]>()!;
if (samples.Length < 2) throw new InvalidOperationException("No driving intervals recorded.");
double elapsed = samples[^1] - samples[0];
int submissions = result.GetProperty("submissions").GetInt32();
var gaps = samples.Zip(samples.Skip(1), (a, b) => b - a).Order().ToArray();
double Percentile(double fraction) => Math.Round(gaps[(int)Math.Ceiling(fraction * gaps.Length) - 1], 2);
Console.WriteLine(JsonSerializer.Serialize(new
{
    browser = browser.Version, ready, audioBefore, audioAfter, fixedScale = locked, discreteRequested = discrete,
    texturesAtGo = result.GetProperty("texturesAtGo"), texturesAtEnd = result.GetProperty("texturesAtEnd"),
    elapsedMs = elapsed, observations = samples.Length, observedPerSecond = Math.Round(1000 * gaps.Length / elapsed, 2),
    submissions, submissionsPerSecond = Math.Round(1000 * submissions / elapsed, 2),
    medianMs = Percentile(.5), p95Ms = Percentile(.95), p99Ms = Percentile(.99), longestMs = Percentile(1),
    over33ms = gaps.Count(x => x > 1000d/30), over100ms = gaps.Count(x => x > 100),
    vehicle = result.GetProperty("vehicle"), slow = result.GetProperty("slow"), samplesMs = samples, cpu,
    sections = result.GetProperty("sections"), checkpoints = result.GetProperty("checkpoints"),
    audioEvents = result.GetProperty("audioEvents")
}));

namespace MantisProject
{
    public sealed partial class ProjectGame
    {
        internal static int DriverLimit(int stage) => stage < 3 ? 155000 : StageLength(stage) * 100;

        // The pilot looks 95 m ahead plus 10 m on either side for curvature.
        // Include the reverse allowance behind the start as well.
        internal static float[]? DriverSurvey(int stage)
        {
            if (stage is 0 or 2) return null;
            Car car = new() { Stage = stage };
            var line = new float[(stage == 1 ? 2 : 1) * (StageLength(stage) + 16 + 112) + 1];
            for (int i = 0; i < line.Length; i++)
                line[i] = stage == 1 ? car.Road(i * .5f - 16) : HoodYaw(stage, i - 16);
            return line;
        }
    }
}
