#!/usr/bin/env dotnet
// Usage: dotnet run benchmarks/redline-stage.cs -- artifacts/redline-web [--fixed [--profile]] [--discrete] [--corsa|--rain|--hood|--east|--west] [--chase] [--short] [--simulation] [--audio]
// Steer through a stage in real time. Measure new rendered frames observed by requestAnimationFrame,
// including stalls after the countdown. These timings do not measure display presentation.
#:project ../tests/Support/Mantis.TestSupport.csproj
#:include ../samples/Redline/*.cs
#:property PublishAot=false
using Mantis.TestSupport;
using MantisProject;
using Microsoft.Playwright;
using System.Text.Json;

if (args.Length < 1 || args.Skip(1).Except(["--corsa", "--rain", "--hood", "--east", "--west", "--chase", "--fixed", "--profile",
    "--discrete", "--short", "--simulation", "--audio"]).Any())
    throw new ArgumentException("Expected a player directory and optional --corsa --rain --hood --east --west --chase --fixed --profile --discrete --short --simulation --audio.");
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
    if (profile) script = script.Replace("const profile = params.get('profile') === '1';", "const profile = true;");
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
    ({limit, line, hood}) => new Promise((resolve, reject) => {
        const timeout = setTimeout(() => reject(Error('No frames arriving')), limit + 30000);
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
        let bestStation = -1, progressAt = 0;
        function drive() {
            const now = performance.now() - begin;
            held ||= mantisRenderer.held;
            if (mantisRenderer.frames !== last) {
                last = mantisRenderer.frames;
                const v = vehicle(), s = v.station, u = v.speed;
                if (s > bestStation + .5) { bestStation = s; progressAt = now; }
                if (now - progressAt > 30000) {
                    clearTimeout(timeout);
                    return reject(Error('No progress for 30 seconds at ' + s + ' m'));
                }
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
                if (ticks > 0) {
                    texturesAtGo ??= {...window.mantisAssets?.textures};
                    firstDraw ??= last;
                    if (samples.length % 10 === 0 && window.mantisProfile) {
                        const {frame, submissionMs, uploadMs, drawCalls, passes} = window.mantisProfile;
                        if (passes && frame !== cpu.at(-1)?.frame)
                            cpu.push({frame, station:s, submissionMs, uploadMs, drawCalls,
                                shadow:passes.shadow?.cpuMs, views:passes.views?.cpuMs,
                                depth:passes.depth?.cpuMs, color:passes.color?.cpuMs,
                                postProcess:passes.postProcess?.cpuMs});
                    }
                    if (samples.length && now - samples.at(-1) > 50)
                        slow.push({ms: +(now - samples.at(-1)).toFixed(2), station: +s.toFixed(2), held});
                    samples.push(+now.toFixed(2));
                }
                held = false;
                if (v.finished || now > limit) {
                    clearTimeout(timeout);
                    // A callback can miss a counter change. Report submissions
                    // over the same interval separately from callback timing.
                    resolve({samples, slow, cpu, vehicle: v, submissions: last - firstDraw,
                        texturesAtGo, texturesAtEnd: {...window.mantisAssets?.textures}});
                    return;
                }
            }
            requestAnimationFrame(drive);
        }
        pad.axes[1] = -1;
        drive();
    })
    """, new { limit = args.Contains("--short") ? 22000 : ProjectGame.DriverLimit(stage),
        line = ProjectGame.DriverSurvey(stage), hood = stage >= 3 });
var audioAfter = await AudioHealth();
var cpu = result.GetProperty("cpu");
if (profile && cpu.GetArrayLength() == 0) throw new InvalidOperationException("No CPU samples recorded.");
if (result.GetProperty("vehicle").GetProperty("camera").GetInt32() != (chase ? 0 : 5))
    throw new InvalidOperationException("Unexpected driving camera.");
if (result.GetProperty("vehicle").GetProperty("stage").GetInt32() != stage)
    throw new InvalidOperationException("Unexpected driving stage.");
if (!args.Contains("--short") && !result.GetProperty("vehicle").GetProperty("finished").GetBoolean())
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
    vehicle = result.GetProperty("vehicle"), slow = result.GetProperty("slow"), samplesMs = samples, cpu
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
