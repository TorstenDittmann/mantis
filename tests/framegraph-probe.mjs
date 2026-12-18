import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

// Count real API calls independently of the renderer's stats. Track all handles
// including the FBOs, so replacing a size-dependent target cannot hide a leak.
function monitor(gl, kinds) {
    const live = new Set();
    const counts = { releases: 0, live };
    for (const kind of kinds) {
        const create = gl['create' + kind].bind(gl);
        const remove = gl['delete' + kind].bind(gl);
        gl['create' + kind] = () => {
            const object = create();
            if (object) live.add(object);
            return object;
        };
        gl['delete' + kind] = object => {
            if (!live.delete(object)) throw Error('Invalid delete' + kind);
            remove(object);
            if (gl['is' + kind](object)) throw Error(kind + ' still live');
            counts.releases++;
        };
    }
    return counts;
}

export async function run({quality, frames}) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: quality === 'cinematic' });
    const storage = monitor(gl, ['Texture', 'Renderbuffer']);
    const fbos = monitor(gl, ['Framebuffer']);
    const stats = createRenderer(canvas, runtime, { quality, profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = stats.instrument({ Draw: flags => Mantis.Probe.Program.Render(flags) });
    return frames.map(([width, height, flags, points]) => {
        if (canvas.width !== width) canvas.width = width;
        if (canvas.height !== height) canvas.height = height;
        game.Draw(flags);
        const profile = window.mantisProfile;
        const { stages, targetCount, passes, quality, textures } = profile;
        if (targetCount !== stats.targetCount || targetCount !== storage.live.size - 1 || targetCount !== textures.targetCount)
            throw Error(JSON.stringify({ targetCount, reported: stats.targetCount, withAtlas: storage.live.size }));
        if (profile.width !== width || profile.height !== height)
            throw Error('Profile did not follow canvas size');
        const counts = {};
        // The depth prepass, views, atmosphere, motion and occlusion keys appear only on frames that run them.
        for (const name of ['shadow', 'color', 'transparent', 'postProcess', 'overlay', 'depth', 'views', 'atmosphere', 'motion', 'occlusion']) {
            const stage = ({ color: 'opaque', overlay: 'hud' })[name] ?? name;
            if (stages.includes(stage) ? !(passes[name]?.cpuMs >= 0) : (passes[name] ?? null) !== null)
                throw Error(JSON.stringify({ stages, passes }));
            counts[stage.toLowerCase()] = passes[name] ? [passes[name].drawCalls, passes[name].triangles] : [0, 0];
        }
        const pixels = points.map(([x, y]) => {
            const rgba = new Uint8Array(4);
            gl.readPixels(x, height - 1 - y, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, rgba);
            return [...rgba];
        });
        if (gl.getError() !== gl.NO_ERROR || gl.isContextLost()) throw Error('WebGL draw failed');
        return { stages, samples: quality.samples, targets: targetCount, releases: storage.releases,
            passes: counts, draws: profile.drawCalls, triangles: profile.triangles, uploaded: profile.uploadedBytes,
            geometry: profile.geometryBytes, atlas: textures.atlasBytes, targetBytes: textures.targetBytes,
            matrix: profile.viewProjection, fbos: fbos.live.size, pixels };
    });
}
