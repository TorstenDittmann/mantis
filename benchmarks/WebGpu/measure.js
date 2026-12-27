async ({ warmup, frames }) => {
    const runtime = getDotnetRuntime(0);
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const game = Mantis.Web.Program, renderer = window.mantisRenderer;
    await renderer.idle();
    const { drawCalls, triangles, stages } = mantisProfile;
    const snapshot = game.Snapshot();
    const cpu = [], interval = [], allocations = [];
    let skipped = 0, last, depth = 0, counts;
    for (let i = -warmup; i < frames;) {
        await new Promise(requestAnimationFrame);
        if (renderer.behind) {
            if (i >= 0) skipped++;
            continue;
        }
        if (i >= 0) window.startProbe?.();
        const start = performance.now();
        game.Draw(true, 16 / 9, 0, 1);
        renderer.drawn();
        if (renderer.held || renderer.inFlight > 2 || mantisProfile.drawCalls !== drawCalls ||
            mantisProfile.triangles !== triangles) throw Error('Unexpected frame');
        if (i >= 0) {
            if (window.endProbe) {
                const current = window.endProbe();
                if (counts && current !== counts) throw Error('Unstable operation counts');
                counts = current;
            }
            depth = Math.max(depth, renderer.inFlight);
            cpu.push(mantisProfile.submissionMs);
            interval.push(start - last);
            allocations.push(mantisProfile.recordAllocatedBytes);
        }
        last = start;
        i++;
    }
    await renderer.idle();
    if (snapshot !== game.Snapshot()) throw Error('Replay changed');
    function stats(values) {
        values.sort((a, b) => a - b);
        return [50, 95, 99].map(p => +values[Math.ceil(values.length * p / 100) - 1].toFixed(3));
    }
    if (counts) {
        const gpu = await window.timestamps();
        return JSON.stringify({ ...JSON.parse(counts), commands: window.lastCommands, gpuSamples: gpu.length, gpuMs: gpu.length ? stats(gpu) : null });
    }
    return JSON.stringify({ adapter: renderer.adapter, depth, drawCalls, triangles, stages, cpuMs: stats(cpu),
        intervalMs: stats(interval), skipped, allocated: stats(allocations) });
}
