import * as THREE from './three.module.js';

// The grid uses Mantis' basic scene.vert path. Keep its per-vertex light and
// display-space tints, with Three's own nonuniform-scale normal transformation.
function gridMaterial(tint) {
    return new THREE.ShaderMaterial({
        vertexColors: true, side: THREE.DoubleSide,
        uniforms: { tint: { value: tint } },
        vertexShader: `
            uniform vec3 tint;
            varying vec3 lit;
            void main() {
                #include <beginnormal_vertex>
                #include <defaultnormal_vertex>
                // Grid camera faces -Z, so view and world normals coincide.
                float light = 1.0;
                if (normal != vec3(0.0))
                    light = .58 + .42 * max(dot(normalize(transformedNormal),
                        normalize(vec3(-.5, 1., .35))), 0.);
                lit = color * tint * light;
                #ifdef USE_INSTANCING_COLOR
                    lit *= instanceColor;
                #endif
                #include <begin_vertex>
                #include <project_vertex>
            }`,
        fragmentShader: `
            varying vec3 lit;
            void main() { gl_FragColor = vec4(lit, 1.0); }`,
    });
}

// The exporter writes System.Numerics matrices in field order. Matrix4.fromArray
// takes these rows as columns, including the translation at offsets 12 to 14.
function makeScene(data, settings) {
    const { width, height, instanced, shadows, grid, unlit, shadowSize } = settings;
    const h = data.orthoHeight / 2, w = grid ? 320 : h * width / height;
    const camera = new THREE.OrthographicCamera(-w, w, h, -h, data.near, data.far);
    camera.position.fromArray(data.eye);
    camera.lookAt(...data.target);
    const scene = new THREE.Scene();
    if (!grid && !unlit) {
        const span = data.span;
        const sun = new THREE.DirectionalLight(new THREE.Color().fromArray(data.sunLight ?? [1, 1, 1]), Math.PI);
        sun.target.position.fromArray(data.target);
        sun.position.fromArray(data.sun).normalize().multiplyScalar(1.5 * span).add(sun.target.position);
        sun.castShadow = shadows;
        sun.shadow.mapSize.set(shadowSize, shadowSize);
        sun.shadow.bias = -.00024;
        sun.shadow.normalBias = .022;
        const half = span / 2;
        const lightCamera = sun.shadow.camera;
        // Lighting.DirectionalShadow snaps translation at its default 2048
        // resolution even when the host renders into a smaller atlas.
        const view = new THREE.Matrix4().lookAt(sun.position, sun.target.position, lightCamera.up)
            .setPosition(sun.position).invert();
        const step = span / 2048;
        const shift = t => t - Math.round(t / step) * step;
        const x = shift(view.elements[12]), y = shift(view.elements[13]);
        Object.assign(lightCamera, {
            left: x - half, right: x + half, top: y + half, bottom: y - half, near: .05, far: 3 * span,
        });
        lightCamera.updateProjectionMatrix();
        scene.add(sun, sun.target, new THREE.AmbientLight(0xffffff, .12 * Math.PI));
    }

    let geometryBytes = 0, instanceBytes = 0;
    const materials = new Map();
    function material(group, rgb) {
        const roughness = group.roughness ?? .95;
        const metalness = group.metallic ?? 0;
        const color = new THREE.Color().fromArray(group.baseColor ?? [1, 1, 1]).multiply(new THREE.Color().fromArray(rgb));
        const emissive = new THREE.Color().fromArray(group.emissive ?? [0, 0, 0]);
        const key = [roughness, metalness, ...color, ...emissive].join(',');
        if (!materials.has(key)) {
            const common = { vertexColors: true, color, side: THREE.DoubleSide, shadowSide: THREE.DoubleSide };
            materials.set(key, unlit ? new THREE.MeshBasicMaterial(common) : grid ? gridMaterial(color)
                : new THREE.MeshStandardMaterial({ ...common, roughness, metalness, emissive }));
        }
        return materials.get(key);
    }

    for (const group of data.groups) {
        const geometry = new THREE.BufferGeometry();
        geometry.setIndex(new THREE.Uint32BufferAttribute(group.indices, 1));
        geometry.setAttribute('position', new THREE.Float32BufferAttribute(group.positions, 3));
        geometry.setAttribute('normal', new THREE.Float32BufferAttribute(group.normals, 3));
        geometry.setAttribute('color', new THREE.Float32BufferAttribute(group.colors, 3));
        geometryBytes += geometry.index.array.byteLength;
        for (const attr of Object.values(geometry.attributes)) geometryBytes += attr.array.byteLength;
        function add(mesh) {
            mesh.castShadow = shadows && (group.castShadow ?? true);
            mesh.receiveShadow = shadows;
            mesh.frustumCulled = false;
            mesh.matrixAutoUpdate = false;
            scene.add(mesh);
        }
        if (instanced) {
            const mesh = new THREE.InstancedMesh(geometry, material(group, [1, 1, 1]), group.instances.length);
            const matrix = new THREE.Matrix4(), color = new THREE.Color();
            group.instances.forEach(({ model, color: rgb }, i) => {
                mesh.setMatrixAt(i, matrix.fromArray(model));
                mesh.setColorAt(i, color.fromArray(rgb));
            });
            instanceBytes += mesh.instanceMatrix.array.byteLength + mesh.instanceColor.array.byteLength;
            add(mesh);
        } else {
            for (const { model, color } of group.instances) {
                const mesh = new THREE.Mesh(geometry, material(group, color));
                mesh.matrix.fromArray(model);
                add(mesh);
            }
        }
    }
    return { scene, camera, geometryBytes, instanceBytes };
}

function summary(values) {
    if (!values) return null;
    const sorted = [...values].sort((a, b) => a - b);
    const count = sorted.length;
    return {
        count, mean: sorted.reduce((a, b) => a + b, 0) / count,
        median: (sorted[(count - 1) >> 1] + sorted[count >> 1]) / 2,
        p95: sorted[Math.ceil(.95 * count) - 1],
    };
}

const nextFrame = () => new Promise(resolve => requestAnimationFrame(resolve));

// Do not poll in the measured loop. Query results become available only after
// yielding to the event loop. A disjoint invalidates the entire set.
function gpuTimers(gl, frames, shadows) {
    const ext = gl.getExtension('EXT_disjoint_timer_query_webgl2');
    if (!ext) return null;
    const queries = Array.from({ length: frames * (shadows ? 2 : 1) }, () => gl.createQuery());
    gl.getParameter(ext.GPU_DISJOINT_EXT);
    let current = 0;
    return {
        start() { gl.beginQuery(ext.TIME_ELAPSED_EXT, queries[current++]); },
        end() { gl.endQuery(ext.TIME_ELAPSED_EXT); },
        async collect() {
            if (current !== queries.length) throw new Error('Unexpected shadow pass count');
            const deadline = performance.now() + 5000;
            while (!gl.getQueryParameter(queries.at(-1), gl.QUERY_RESULT_AVAILABLE)) {
                if (performance.now() > deadline) return { gpuStatus: 'timeout' };
                await nextFrame();
            }
            if (gl.getParameter(ext.GPU_DISJOINT_EXT)) return { gpuStatus: 'disjoint' };
            const times = queries.map(q => gl.getQueryParameter(q, gl.QUERY_RESULT) / 1e6);
            for (const q of queries) gl.deleteQuery(q);
            const color = shadows ? times.filter((_, i) => i % 2 === 1) : times;
            const shadow = shadows ? times.filter((_, i) => i % 2 === 0) : null;
            const gpu = shadows ? color.map((ms, i) => ms + shadow[i]) : color;
            return { gpuStatus: 'timestamps', gpu, color, shadow };
        },
    };
}

export async function benchmark(params) {
    const number = (name, fallback) => {
        const value = Number(params.get(name) ?? fallback);
        if (!Number.isSafeInteger(value) || value < 1) throw new Error('Invalid ' + name);
        return value;
    };
    const name = params.get('scene') ?? 'grid';
    const grid = name === 'grid', unlit = params.get('unlit') === '1';
    const settings = {
        scene: name, width: number('width', 1920), height: number('height', 1080),
        frames: number('frames', 180), warmup: number('warmup', 60),
        instanced: params.get('instanced') !== '0', sync: params.get('sync') === '1',
        grid, unlit, shadows: !grid && !unlit && params.get('shadows') !== '0', shadowSize: number('shadowSize', 1024),
    };
    const { width, height, frames, warmup, shadows, sync } = settings;
    const response = await fetch('./' + encodeURIComponent(name) + '.json');
    if (!response.ok) throw new Error('Missing scene ' + name);
    const data = await response.json();
    const { scene, camera, geometryBytes, instanceBytes } = makeScene(data, settings);
    const canvas = document.querySelector('canvas');
    const renderer = new THREE.WebGLRenderer({ canvas, antialias: false, powerPreference: 'high-performance' });
    renderer.setSize(width, height, false);
    renderer.shadowMap.enabled = shadows;
    renderer.shadowMap.type = THREE.PCFShadowMap;
    renderer.info.autoReset = false; // Count both shadow and color draws.
    const clear = new THREE.Color().fromArray(data.clear);
    if (grid || unlit) renderer.outputColorSpace = THREE.LinearSRGBColorSpace;
    else clear.convertSRGBToLinear(); // Mantis writes ClearColor straight into RGBA8.
    renderer.setClearColor(clear);
    const gl = renderer.getContext();
    if (gl.drawingBufferWidth !== width || gl.drawingBufferHeight !== height)
        throw new Error('WebGL drawing buffer size mismatch');
    const debug = gl.getExtension('WEBGL_debug_renderer_info');
    const device = gl.getParameter(debug?.UNMASKED_RENDERER_WEBGL ?? gl.RENDERER);
    const samples = gl.getParameter(gl.SAMPLES) || 1;
    const pixel = new Uint8Array(4);
    const wait = () => gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, pixel);
    const cpu = [], frame = [];
    const timers = gpuTimers(gl, frames, shadows);
    const renderShadows = renderer.shadowMap.render;
    let measuring = false, shadowDrawCalls = 0, shadowTriangles = 0;
    if (shadows) {
        // Switch the timer at Three's shadow/color boundary without drawing the scene twice.
        renderer.shadowMap.render = function (...args) {
            renderShadows.apply(this, args);
            if (measuring) {
                timers?.end();
                timers?.start();
                shadowDrawCalls = renderer.info.render.calls;
                shadowTriangles = renderer.info.render.triangles;
            }
        };
    }
    for (let i = 0; i < warmup; i++) {
        renderer.info.reset();
        renderer.render(scene, camera);
        if (sync) wait();
        else await nextFrame();
    }
    measuring = true;
    for (let i = 0; i < frames; i++) {
        renderer.info.reset();
        timers?.start();
        const start = performance.now();
        renderer.render(scene, camera);
        cpu.push(performance.now() - start);
        timers?.end();
        if (sync) wait();
        else await nextFrame();
        frame.push(performance.now() - start);
    }
    measuring = false;
    const jsHeapBytes = performance.memory?.usedJSHeapSize ?? null;
    const { gpuStatus, gpu, color, shadow } = await timers?.collect() ?? { gpuStatus: 'unavailable' };
    const error = gl.getError();
    if (gl.isContextLost() || error !== gl.NO_ERROR) throw new Error('WebGL error ' + error);
    window.png = () => {
        renderer.render(scene, camera);
        return canvas.toDataURL();
    };
    return {
        ...settings, revision: THREE.REVISION, renderer: device, samples,
        userAgent: navigator.userAgent, crossOriginIsolated,
        drawCalls: renderer.info.render.calls, triangles: renderer.info.render.triangles,
        shadowDrawCalls, shadowTriangles, geometryBytes, instanceBytes, jsHeapBytes,
        ...renderer.info.memory,
        frameMs: summary(frame), cpuMs: summary(cpu), gpuMs: summary(gpu),
        gpuStatus, gpuShadowMs: summary(shadow), gpuColorMs: summary(color),
        rawMs: { frame, cpu, gpu, color, shadow },
    };
}
