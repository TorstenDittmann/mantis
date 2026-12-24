import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({quality, frames}) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = frames[0][0];
    canvas.height = frames[0][1];
    const stats = await createRenderer(canvas, runtime, { quality, profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = stats.instrument({ Draw: flags => Mantis.Probe.Program.Render(flags) });
    return stats.each(frames, async ([width, height, flags, points]) => {
        if (canvas.width !== width) canvas.width = width;
        if (canvas.height !== height) canvas.height = height;
        game.Draw(flags);
        const profile = window.mantisProfile;
        const { stages, targetCount, passes, quality, textures } = profile;
        if (targetCount !== textures.targetCount)
            throw Error(JSON.stringify({ targetCount, textures }));
        if (profile.width !== width || profile.height !== height)
            throw Error('Profile did not follow canvas size');
        const counts = {};
        // The depth prepass, views, atmosphere, motion, occlusion, accumulation and splat keys appear only on frames that run them.
        for (const name of ['shadow', 'color', 'transparent', 'postProcess', 'overlay', 'depth', 'views', 'atmosphere', 'motion',
                            'occlusion', 'accumulation', 'resolve', 'splats']) {
            const stage = ({ color: 'opaque', overlay: 'hud', accumulation: 'accumulate' })[name] ?? name;
            if (stages.includes(stage) ? !(passes[name]?.cpuMs >= 0) : (passes[name] ?? null) !== null)
                throw Error(JSON.stringify({ stages, passes }));
            counts[stage.toLowerCase()] = passes[name] ? [passes[name].drawCalls, passes[name].triangles] : [0, 0];
        }
        const frame = await stats.pixels();
        if (frame.width !== width || frame.height !== height) throw Error('Capture did not follow canvas size');
        const pixels = points.map(([x, y]) => [...frame.pixels.subarray(4 * (y * width + x), 4 * (y * width + x) + 4)]);
        return { stages, samples: quality.samples, targets: targetCount, releases: profile.targetReleases,
            passes: counts, draws: profile.drawCalls, triangles: profile.triangles, uploaded: profile.uploadedBytes,
            geometry: profile.geometryBytes, atlas: textures.atlasBytes, targetBytes: textures.targetBytes,
            live: stats.live().textures.length, pixels };
    });
}
