// dotnet run tests/bridge-browser.cs -- website/build [--qualify|--profile|--measure] [--fixed] [--no-taa] [--fast] [--port 48175]
// Use an isolated hardware Chrome (CHROMIUM_PATH) for timing. The smoke path also works with software WebGPU.
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/BridgeWakes/Game.csproj
#:property PublishAot=false
using Mantis.TestSupport;
using Microsoft.Playwright;
using System.Text.Json;
using System.Diagnostics;
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
bool qualify = args.Contains("--qualify"), profile = args.Contains("--profile");
bool measure = args.Contains("--measure");
bool timed = qualify || profile || measure;
if (args.Count(a=>a is "--measure" or "--profile" or "--qualify") > 1)
    throw new ArgumentException("Choose one timing mode");
bool native = args.Contains("--fixed"), noTaa = args.Contains("--no-taa");
bool fast = args.Contains("--fast");
var variant = (fast ? "fast-" : "") + (native ? "fixed-" : "") + (noTaa ? "no-taa-" : "");
if((native || noTaa || fast) && !timed) throw new ArgumentException("Playback overrides need a timing mode");
var output = Directory.CreateDirectory(Path.Combine("artifacts", "bridge-results")).FullName;
using var pw = await Playwright.CreateAsync();
await using var browser = await pw.Chromium.LaunchAsync(new()
{
    ExecutablePath = Environment.GetEnvironmentVariable("CHROMIUM_PATH"),
    Headless = true, Args = ["--enable-gpu", "--enable-unsafe-webgpu"]
});
int portArg = Array.IndexOf(args,"--port");
await using var site = portArg<0 ? await StaticSite.Start(Path.GetFullPath(args[0])) : null;
string home=site?.Url ?? $"http://127.0.0.1:{int.Parse(args[portArg+1])}/";
bool streaming=File.Exists(Path.Combine(args[0],"public","films","BridgeWakes","bridge-layout.js"));
bool recording=!streaming && File.Exists(Path.Combine(args[0],"public","bridge-wakes.mp4"));
var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1920, Height = 1080 }, DeviceScaleFactor = 1 });
var errors = Browser.Errors(page);
page.Console += (_, m) => { if (m.Type == "error") Console.WriteLine(m.Text); };
page.PageError += (_, reason) => Console.WriteLine(reason);
int mediaRequests = 0;
page.Request += (_, request) => {
    if (request.Url.Contains("images/bridge/") && !request.Url.EndsWith("poster.webp")) mediaRequests++;
};
void Require(bool ok, string reason) => Check.That(ok, reason);
ILocator Button(string name) => page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
async Task Click(string name) => await Button(name).ClickAsync(new(){ Timeout = 20000 });
var clock = Stopwatch.StartNew();
string route = home+"bridge-wakes.html";
if (!timed)
{
    // A stale preview server can serve the latest HTML and still return
    // 404 for renamed modules. Exercise the poster before and after hydration.
    var cold=await browser.NewPageAsync(new(){JavaScriptEnabled=false});
    await cold.GotoAsync(route);
    Require(await cold.Locator("a[href='public/films/BridgeWakes/index.html']").IsVisibleAsync(),
        "The static poster has no standalone player");
    Require(await cold.Locator("a[href='public/bridge-wakes.mp4']").IsVisibleAsync()==recording,
        "The recording link disagrees with the build");
    await cold.CloseAsync();
    await page.GotoAsync(home+"showcase.html");
    await page.Locator("a[href='bridge-wakes.html']").First.ClickAsync();
}
else
{
    var query = new List<string>();
    if(profile) query.Add("profile=1");
    if(native) query.Add("scale=1");
    if(noTaa) query.Add("taa=off");
    if(fast) query.Add("fx=fast");
    await page.GotoAsync(route+"?"+string.Join("&",query));
}
await Button("Play with sound").WaitForAsync();
Require(await page.Locator("a[href='public/bridge-wakes.mp4']").IsVisibleAsync()==recording,
    "Recording link lost during hydration");
await page.WaitForFunctionAsync("() => document.fonts.status === 'loaded'");
if (!timed)
{
    await page.ScreenshotAsync(new() { Path = Path.Combine(output,"poster.png") });
    await page.SetViewportSizeAsync(390,844);
    await page.ScreenshotAsync(new() { Path = Path.Combine(output,"phone.png") });
    await page.SetViewportSizeAsync(1280,720);
}
Require(page.Frames.Count == 1, "Loaded the game before play");

// Hold every optional response until the first shot has actually moved.
var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
const string details = "**/BridgeWakes/detail/*.bin";
if(streaming && !timed)
    await page.RouteAsync(details, async request => { await release.Task; await request.ContinueAsync(); });
Console.WriteLine($"Page ready in {clock.ElapsedMilliseconds} ms, Chrome {browser.Version}");
clock.Restart();
await Click("Play with sound");
await Button("Pause").WaitForAsync(new(){ Timeout = 100000 });
var frame = page.Frames.Single(f => f != page.MainFrame);
await frame.WaitForFunctionAsync("() => window.mantisFilm?.tick > 0");
Console.WriteLine($"Click to motion {clock.ElapsedMilliseconds} ms");
Console.WriteLine(await frame.EvaluateAsync<string>("JSON.stringify([mantisRenderer.adapter, mantisRenderer.software, document.querySelector('canvas').width, document.querySelector('canvas').height, performance.getEntriesByType('resource').reduce((n,r)=>n+r.transferSize,0)])"));
await frame.WaitForFunctionAsync("() => window.mantisAudio?.()?.loopsStarted === 3 && mantisAudio().activeVoices >= 3");
await frame.WaitForFunctionAsync("() => mantisAudio().peak > .001");
if (profile)
{
    await frame.EvaluateAsync("""
    () => {
        window.profiles = [];
        const original = mantisRenderer.drawn;
        mantisRenderer.drawn = () => {
            original();
            const p = mantisProfile;
            // Fixed full-scale frames omit the redundant internal dimensions.
            profiles.push([p.tick,p.quality.renderWidth ?? p.width,p.quality.renderHeight ?? p.height,
                p.submissionMs,p.triangles,p.temporalStatus,p.quality.samples,p.simulationMs,p.reflectionStatus]);
        };
    }
    """);
}
if (!timed)
{
    if(streaming)
    {
        await frame.WaitForFunctionAsync("() => window.mantisDetail && mantisFilm.tick>=30");
        Require(await frame.EvaluateAsync<bool>("mantisDetail.applied===0 && mantisDetail.expected>0"),
            "Cold playback required optional texture downloads");
        release.TrySetResult();
    }
    await Click("Pause");
    if(streaming)
    {
        await frame.WaitForFunctionAsync("() => mantisDetail.applied+mantisDetail.missed===mantisDetail.expected");
        Require(await frame.EvaluateAsync<bool>("mantisDetail.missed===0 && mantisDetail.bytes>0"),
            "Could not refine all scene textures");
        Console.WriteLine(await frame.EvaluateAsync<string>("JSON.stringify(mantisDetail)"));
        await page.UnrouteAsync(details);
    }
    int hold = await frame.EvaluateAsync<int>("mantisFilm.tick");
    await Task.Delay(300);
    Require(hold == await frame.EvaluateAsync<int>("mantisFilm.tick"), "Pause advanced");
    const string Visibility = """
        hidden => {
            for (const doc of [document, document.querySelector('iframe').contentDocument]) {
                if (hidden) Object.defineProperty(doc,'hidden',{value:true,configurable:true});
                else delete doc.hidden;
                doc.dispatchEvent(new Event('visibilitychange'));
            }
        }
        """;
    await page.EvaluateAsync(Visibility,true);
    await page.EvaluateAsync(Visibility,false);
    await Task.Delay(150);
    Require(hold == await frame.EvaluateAsync<int>("mantisFilm.tick"), "Lost manual pause on return");
    await page.Keyboard.PressAsync("m");
    await Button("Unmute").WaitForAsync();
    // Install the smoke clock while paused. On a slow host the screenshot
    // and visibility checks can otherwise run past the first checkpoint.
    // Leave time to exercise both resume paths before the CPU comparison.
    Require(hold + 24 < 259, $"Startup reached tick {hold} before the first pause");
    await frame.EvaluateAsync("""
    () => {
        const raf = requestAnimationFrame;
        window.goal = mantisFilm.tick + 18;
        // As in a browser, all callbacks on one refresh see one timestamp.
        // A late texture upload must not advance the test clock a second time.
        let stamp, refresh;
        window.requestAnimationFrame = cb => raf(t => {
            if (!window.goal) return cb(t);
            if (t !== refresh) {
                refresh = t;
                stamp ??= t;
                stamp += Math.max(0, Math.min(35, goal - mantisFilm.tick)) * (1000/60);
            }
            cb(stamp);
        });
    }
    """);
    await Click("Resume");
    await Click("Unmute");
    await frame.WaitForFunctionAsync($"() => mantisFilm.tick > {hold} + 12");
    await page.ScreenshotAsync(new() { Path = Path.Combine(output,"running.png") });
    await page.EvaluateAsync(Visibility,true);
    hold = await frame.EvaluateAsync<int>("mantisFilm.tick");
    await Task.Delay(220);
    Require(hold == await frame.EvaluateAsync<int>("mantisFilm.tick"), "Background clock advanced");
    await frame.EvaluateAsync("() => window.goal = 259");
    await page.EvaluateAsync(Visibility,false);
    await frame.WaitForFunctionAsync($"() => mantisFilm.tick > {hold} + 3");
    var cpu = new MantisProject.ProjectGame();
    cpu.Reset();
    var snapshots = new List<JsonElement>();
    foreach (int goal in new[] {
        259,310,643,775,955,1153,1399,1470,1509,1517,1557,1597,1639,1644,1665,1670,1701,1744,1749,1750,1775,1785,1791,1799,1817,
        1837,1872,1904,1923,1942,1973,1974,1980,1991,1995,2012,2024,2028,2032,2049,2059,
        2071,2081,2093,2094,2111,2112,2124,2136,2170,2198,2216,2298,2324,2328,2360,2377,2394,
        2450,2466,2490,2495,2507,2508,2514,2577,2648,2666,2735,2784,2810,2829,2904,2938,2998,3024,3032,3105,3146,3153,
        3164,3184,3206,3223,3245,3246,3253,3294,3316,3336,3420,3435,3492,3506,3595,3606,3620,3654,3684,3687,3696,3710,3716,3724,3732,3736,3747,3760,3768,3776,3777,3786,3792,3798,3800,3806,3816,3822,3834,3852,3864,3876,3896,3932,4105,
        4500
    })
    {
        await frame.EvaluateAsync("tick => window.goal = tick",goal);
        await frame.WaitForFunctionAsync($"() => mantisFilm.tick >= {goal} && +document.body.dataset.tick >= {goal}");
        Require(await frame.EvaluateAsync<bool>($"mantisFilm.tick === {goal} && +document.body.dataset.tick === {goal}"),
            $"Skipped the requested frame at tick {goal}");
        await frame.EvaluateAsync("() => mantisRenderer.idle()");
        while (cpu.Tick < goal) Require(cpu.Step(),"CPU replay stopped early");
        var sample = await frame.EvaluateAsync<JsonElement>("mantisFilm.snapshot()");
        if (goal==2198) Require(await frame.EvaluateAsync<bool>("mantisAudio().loopsStarted >= 4"),
            "The damaged machine never started arcing");
        snapshots.Add(sample);
        var state = sample.GetProperty("state");
        foreach (var (key, value) in cpu.State)
        {
            var actual = state.GetProperty(key);
            if (key == "contact") Require(actual.GetBoolean()==(bool)value!, $"Contact mismatch at {goal}");
            else Require(Math.Abs(actual.GetDouble()-double.Parse(value!.ToJsonString(),CultureInfo.InvariantCulture)) < .001,
                $"Replay disagreed on {key} at {goal}");
        }
        if (goal<4500) await page.ScreenshotAsync(new(){Path=Path.Combine(output,$"browser-{goal}.png")});
    }
    File.WriteAllText(Path.Combine(output,"stunt.json"),JsonSerializer.Serialize(snapshots));
    await frame.EvaluateAsync("() => window.goal = 0");
}

bool passed = true;
int runs = qualify ? 3 : 1;
for (int n=1;n<=runs;n++)
{
    if (n>1) await Click("Replay");
    await Button("How we made it").WaitForAsync(new() { Timeout = 105000 });
    Require(await frame.EvaluateAsync<bool>("document.body.dataset.tick === '4500' && mantisFilm.snapshot().completed"), "Final hold");
    Require(mediaRequests==0, "Breakdown fetched before viewer requested it");
    var report = await frame.EvaluateAsync<JsonElement>("mantisFilm.report()");
    if (timed)
    {
        var id = variant + (profile ? "profile" : measure ? "measure" : "run-"+n);
        File.WriteAllText(Path.Combine(output,id+".json"),report.GetRawText());
        Require(!report.GetProperty("software").GetBoolean(), "Hardware adapter required");
        Require(report.GetProperty("width").GetInt32()==1920 && report.GetProperty("height").GetInt32()==1080, "Unexpected canvas");
        var samples = report.GetProperty("samples").EnumerateArray().Select(v =>
            (tick:v[0].GetInt32(), interval:v[1].GetDouble(), scale:v[2].GetDouble())).ToArray();
        Console.WriteLine($"{id}: {samples.Length} frames, minimum scale {samples.Min(v=>v.scale):F2}");
        Require(samples.All(v=>v.scale>=(native ? 1 : .75) && v.scale<=1), "Scale out of range");
        foreach(var (from,to) in new[]{(0,4500),(0,900),(900,1800),(1800,3300),(3300,4500)})
        {
            var times=samples.Skip(1).Where(v=>(from==0 || v.tick>from) && v.tick<=to).Select(v=>v.interval).Order().ToArray();
            int count=times.Length;
            double missed=Math.Max(0,1-count/(double)(to-from));
            double p95=times[(int)Math.Ceiling(count*.95)-1];
            double worst=times[^1];
            double fps=count*1000/times.Sum();
            Console.WriteLine($"  {from}-{to}: {fps:F2} FPS, missed {missed:P2}, p95 {p95:F2} ms, worst {worst:F2} ms");
            if (missed>.01000001 || worst>50) passed=false;
        }
        if (profile)
        {
            Require(await frame.EvaluateAsync<bool>("profiles.length>0 && profiles.every(v=>v[1]>=1440 && v[2]>=810)"),"Internal floor");
            string aa = noTaa ? "off" : "active";
            Require(await frame.EvaluateAsync<bool>($"profiles.every(v=>v[5]==='{aa}' && v[6]===1)"),
                $"Expected standard shading, one sample per pixel, temporal AA {aa}");
            Require(await frame.EvaluateAsync<bool>(fast ? "profiles.every(v=>v[8]==='off')" : "profiles.some(v=>v[8]==='active')"),
                "Reflection pass disagrees with the requested effects");
            if(native) Require(await frame.EvaluateAsync<bool>("profiles.every(v=>v[1]===1920 && v[2]===1080)"), "Upscaled frame in native pass");
            File.WriteAllText(Path.Combine(output,variant+"dimensions.json"), await frame.EvaluateAsync<string>("JSON.stringify(profiles)"));
        }
    }
}
if (!timed)
{
    await page.ScreenshotAsync(new(){Path=Path.Combine(output,"ending.png")});
    await Click("How we made it");
    var studies=page.Locator("[data-study]");
    await studies.First.WaitForAsync();
    Require(await studies.CountAsync()==6 && await page.GetByRole(AriaRole.Tab).CountAsync()==0,
        "Expected six chapters in one scrolling breakdown");
    Require(await page.Locator(".stats").CountAsync()==1,"Missing playback report");
    Require(await page.Locator(".stats strong").EvaluateAsync<bool>(
        "node => getComputedStyle(node).fontSize === getComputedStyle(node.parentNode).fontSize"),
        "Playback legend inherited the homepage display type");
    foreach (var study in await studies.AllAsync())
    {
        var slider=study.GetByRole(AriaRole.Slider);
        await slider.ScrollIntoViewIfNeededAsync();
        var start=int.Parse(await slider.InputValueAsync());
        await slider.PressAsync("ArrowRight");
        Require(int.Parse(await slider.InputValueAsync())==start+1,"Unresponsive comparison");
        await study.Locator("img").Last.ScrollIntoViewIfNeededAsync();
    }
    await page.Locator(".end img").ScrollIntoViewIfNeededAsync();
    await page.WaitForFunctionAsync("() => [...document.querySelectorAll('.story img')].every(i=>i.complete && i.naturalWidth>0)");
    Require(await page.Locator("video").CountAsync()==0,"Unexpected video in breakdown");
    await page.ScreenshotAsync(new(){Path=Path.Combine(output,"breakdown.png"),FullPage=true});
    int before = await frame.EvaluateAsync<int>("mantisAudio().loopsStarted");
    await Click("Replay");
    await frame.WaitForFunctionAsync("() => mantisFilm.tick > 6 && mantisFilm.tick < 150");
    await frame.WaitForFunctionAsync($"() => mantisAudio().loopsStarted === {before+3}");
    await page.GotoAsync(route+"?salvo=1");

    await Click("Play muted");
    await Button("Unmute").WaitForAsync(new(){ Timeout=90000 });
    var mutedFrame = page.Frames.Single(f=>f!=page.MainFrame);
    await mutedFrame.WaitForFunctionAsync("() => mantisFilm.tick >= 1770 && mantisFilm.tick < 1980",
        null,new(){Timeout=3000});
    // Delay one of every three callbacks. This misses refreshes while keeping the median near 60 Hz.
    // Only this deliberately slowed smoke path exercises the ceiling. Timed runs use the native clock.
    await mutedFrame.EvaluateAsync("""
        () => {
            const raf = requestAnimationFrame;
            let n = 0;
            window.requestAnimationFrame = cb => ++n % 3 ? raf(cb) : raf(() => raf(cb));
        }
        """);
    await mutedFrame.WaitForFunctionAsync("() => mantisFilm.report().samples.some(x=>x[2]<0.99)");
    var observed = await mutedFrame.EvaluateAsync<double>("Math.min(...mantisFilm.report().samples.map(x=>x[2]))");
    Require(observed >= .75 && observed < .99, "Unexpected response to pressure");
    Console.WriteLine($"Deliberately delayed smoke frames triggered {observed:P0} scale.");
    Require(await mutedFrame.EvaluateAsync<bool>("mantisAudio() === null"),"Muted playback opened the mixer");
    await Click("Pause");
    await page.GotoAsync(route+"?jump=1");
    await page.EvaluateAsync("""
        () => {
            window.savedContext = window.AudioContext;
            window.AudioContext = class { constructor(){ throw new DOMException('Denied','NotAllowedError'); } };
        }
        """);
    await Click("Play with sound");
    await Button("Retry sound").WaitForAsync(new(){Timeout=90000});
    var jumpFrame = page.Frames.Single(f=>f!=page.MainFrame);
    await jumpFrame.WaitForFunctionAsync("() => mantisFilm.tick >= 3294 && mantisFilm.tick < 3492",
        null,new(){Timeout=3000});
    await page.EvaluateAsync("() => { window.AudioContext = window.savedContext; }");
    await Click("Retry sound");
    await Button("Mute").WaitForAsync();
    await page.GotoAsync(route);
    await page.RouteAsync("**/BridgeWakes/main.js", route => route.AbortAsync());
    await Click("Play muted");
    await page.GetByRole(AriaRole.Alert).WaitForAsync(new(){Timeout=10000});
    await page.UnrouteAsync("**/BridgeWakes/main.js");
    await page.GotoAsync(route);
    await page.EvaluateAsync("() => Object.defineProperty(navigator, 'gpu', {value:undefined})");
    await Click("Play muted");
    await page.GetByRole(AriaRole.Alert).WaitForAsync();
    Require(page.Frames.Count==1,"Attempted unavailable WebGPU");
    if(recording)
    {
        var recordingLink=page.Locator("a[href='public/bridge-wakes.mp4']");
        Require(await recordingLink.IsVisibleAsync(),"Missing recording when WebGPU is unavailable");
        await recordingLink.ClickAsync();
        await page.WaitForFunctionAsync("() => document.querySelector('video')?.readyState >= 2");
        await page.EvaluateAsync("""
            async () => {
                const video=document.querySelector('video');
                video.muted=true;
                video.currentTime=30.3;
                await video.play();
            }
            """);
        await page.WaitForFunctionAsync("() => document.querySelector('video').currentTime > 35.2");
        Require(await page.EvaluateAsync<bool>("document.querySelector('video').duration === 75"),
            "Recording does not cover the entire film");
        Console.WriteLine("Recording played through the rocket volley.");
    }
    // The standalone story must also work on a device with no WebGPU.
    var story=await browser.NewPageAsync(new(){ViewportSize=new(){Width=390,Height=844},HasTouch=true});
    await story.AddInitScriptAsync("Object.defineProperty(navigator, 'gpu', {value:undefined})");
    int downloads=0;
    story.Request+=(_,r)=>{if(r.Url.Contains("/films/BridgeWakes/"))downloads++;};
    await story.GotoAsync(route+"?making=1");
    await story.GetByRole(AriaRole.Slider).First.WaitForAsync();
    Require(downloads==0 && await story.Locator("iframe,video,.stats").CountAsync()==0,
        "Direct reading mode must not start the player or fabricate a run");
    Require(await story.EvaluateAsync<bool>("document.body.scrollWidth<=innerWidth"),"Story exceeds phone width");
    await story.GetByRole(AriaRole.Link,new(){Name="Watch film",Exact=true}).ClickAsync();
    await story.GetByRole(AriaRole.Button,new(){Name="Play muted"}).WaitForAsync();
    await story.CloseAsync();
    if (File.Exists(Path.Combine(args[0],"public","films","Pelagic","index.html")))
    {
        await page.GotoAsync(home+"pelagic.html");
        await page.Locator(".player.ready").WaitForAsync(new(){Timeout=90000});
        var other = page.Frames.Single(f => f != page.MainFrame);
        await other.WaitForFunctionAsync("() => +document.body.dataset.tick > 1");
        await Click("Pause Pelagic");
        await Task.Delay(180);
        int frozen = await other.EvaluateAsync<int>("+document.body.dataset.tick");
        await Task.Delay(180);
        Require(frozen == await other.EvaluateAsync<int>("+document.body.dataset.tick"),"Legacy pause");
        await Click("Play Pelagic");
        await other.WaitForFunctionAsync($"() => +document.body.dataset.tick !== {frozen}");
    }
}
Require(errors.Count==0,string.Join("\n",errors));
Console.WriteLine(!timed ? "Playback checks passed." : passed ? "Run met timing limits." : "Playback completed outside timing limits.");
if (qualify && !passed) throw new CheckFailed("Playback succeeded but the reference timing limits were exceeded.");
