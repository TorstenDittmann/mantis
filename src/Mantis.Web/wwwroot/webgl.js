import { litVertex, litFragment, shadowVertex, shadowFragment,
    mappedVertex, mappedFragment, cutoutVertex, cutoutFragment, customVertex, customFragment, mappedCustomFragment,
    fogVertex, fogFragment, postFragment, screenFragment,
    motionVertex, motionFragment, mappedMotionVertex, mappedMotionFragment, temporalFragment,
    effectsFragment, occlusionFragment } from './lighting.js';

const vertex = `#version 300 es
layout(location = 0) in vec3 position;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec4 color;
layout(location = 3) in vec2 uv;
layout(location = 4) in mat4 model;
layout(location = 8) in vec4 tint;
uniform mat4 viewProjection;
out vec4 albedo;
out vec2 coord;

void main() {
    gl_Position = viewProjection * model * vec4(position, 1.0);
    // The shared projection uses a 0..1 depth range. WebGL expects -1..1.
    gl_Position.z = 2.0 * gl_Position.z - gl_Position.w;
    vec3 sun = normalize(vec3(-.5, 1., .35));
    float light = all(equal(normal, vec3(0.))) ? 1.
        : .58 + .42 * max(0., dot(normalize(mat3(model) * normal), sun));
    albedo = color * tint * vec4(vec3(light), 1.);
    coord = uv;
}`;

const fragment = `#version 300 es
precision highp float;
uniform sampler2D atlas;
in vec4 albedo;
in vec2 coord;
out vec4 pixel;

void main() {
    pixel = albedo * texture(atlas, coord);
    if (pixel.a < .01) discard;
}`;

// A single triangle covers the viewport. Both framebuffers use WebGL's
// bottom-left pixel origin, so there is no UV interpolation or vertical flip.
const postVertex = `#version 300 es
void main() {
    vec2 corner = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2);
    gl_Position = vec4(corner * 2.0 - 1.0, 0.0, 1.0);
}`;

// postFragment and screenFragment come from Mantis.Graphics/Shaders/post.frag. The lens holds
// the pixel size (negative for a row count), scanline and vignette amounts, then 1 for a
// view texture, which stores linear values in sRGB storage, top row first like an image.

// Mirrors Mantis.Graphics/Shaders/bloom.frag. Step: 0 prefilters the world, 1 halves a level,
// 2 upsamples onto a larger one, then exposure and the destination size in pixels. With
// bloomAuto at 1 the prefilter also multiplies by the automatic exposure in bloomExposure.
const bloomFragment = `#version 300 es
precision highp float;
uniform highp sampler2D bloomSource;
uniform highp sampler2D bloomDetail;
uniform highp sampler2D bloomExposure;
uniform vec4 bloomParameters;
uniform vec4 bloomStep;
uniform float bloomAuto;
out vec4 pixel;

vec3 downsample(vec2 uv) {
    vec2 t = 1. / vec2(textureSize(bloomSource, 0));
    vec3 center = texture(bloomSource, uv).rgb;
    vec3 inner = texture(bloomSource, uv + t * vec2(-1., -1.)).rgb + texture(bloomSource, uv + t * vec2(1., -1.)).rgb
               + texture(bloomSource, uv + t * vec2(-1., 1.)).rgb + texture(bloomSource, uv + t * vec2(1., 1.)).rgb;
    vec3 corners = texture(bloomSource, uv + t * vec2(-2., -2.)).rgb + texture(bloomSource, uv + t * vec2(2., -2.)).rgb
                 + texture(bloomSource, uv + t * vec2(-2., 2.)).rgb + texture(bloomSource, uv + t * vec2(2., 2.)).rgb;
    vec3 edges = texture(bloomSource, uv + t * vec2(0., -2.)).rgb + texture(bloomSource, uv + t * vec2(-2., 0.)).rgb
               + texture(bloomSource, uv + t * vec2(2., 0.)).rgb + texture(bloomSource, uv + t * vec2(0., 2.)).rgb;
    return center * .125 + inner * .125 + corners * .03125 + edges * .0625;
}

vec3 upsample(vec2 uv) {
    vec2 t = 1. / vec2(textureSize(bloomSource, 0));
    vec3 sum = texture(bloomSource, uv).rgb * 4.;
    sum += (texture(bloomSource, uv + vec2(t.x, 0.)).rgb + texture(bloomSource, uv - vec2(t.x, 0.)).rgb
          + texture(bloomSource, uv + vec2(0., t.y)).rgb + texture(bloomSource, uv - vec2(0., t.y)).rgb) * 2.;
    sum += texture(bloomSource, uv + t).rgb + texture(bloomSource, uv - t).rgb
         + texture(bloomSource, uv + vec2(t.x, -t.y)).rgb + texture(bloomSource, uv + vec2(-t.x, t.y)).rgb;
    return sum / 16.;
}

void main() {
    vec2 uv = gl_FragCoord.xy / bloomStep.zw;
    vec3 rgb;
    if (bloomStep.x < .5) {
        float exposure = bloomStep.y * (bloomAuto > .5 ? exp2(texelFetch(bloomExposure, ivec2(0), 0).x) : 1.);
        rgb = min(max(downsample(uv), vec3(0.)) * exposure, vec3(256.));
        float brightness = max(rgb.r, max(rgb.g, rgb.b));
        float knee = bloomParameters.y;
        float soft = clamp(brightness - bloomParameters.x + knee, 0., 2. * knee);
        soft = soft * soft / (4. * knee + 1e-5);
        rgb *= max(soft, brightness - bloomParameters.x) / max(brightness, 1e-5);
    } else if (bloomStep.x < 1.5) {
        rgb = downsample(uv);
    } else {
        rgb = mix(texture(bloomDetail, uv).rgb, upsample(uv), mix(.05, .95, bloomParameters.z));
    }
    pixel = vec4(rgb, 1.);
}`;

export function createRenderer(canvas, runtime, { cinematic, paused, commands, quality = 'auto', profile = false }) {
    if (!['auto', 'review', 'standard', 'cinematic'].includes(quality))
        throw new Error('Invalid quality. Expected auto, review, standard or cinematic.');
    const gl = canvas.getContext('webgl2', {
        alpha: false, antialias: quality === 'auto' ? cinematic : quality === 'cinematic',
        // Ask for the discrete GPU on dual-GPU laptops; every Mantis scene is a 3D or effects-heavy draw.
        powerPreference: 'high-performance'
    });
    if (!gl) throw new Error('WebGL 2 is unavailable. Enable graphics acceleration or use a browser with software rendering.');
    const info = (cinematic || commands || profile) && gl.getExtension('WEBGL_debug_renderer_info');
    const renderer = info ? gl.getParameter(info.UNMASKED_RENDERER_WEBGL) : '';
    // Profiling must not change the automatic quality of a simple game.
    const software = !!(cinematic || commands) && /swiftshader|llvmpipe|softpipe|software/i.test(renderer);
    const screenSamples = Math.max(1, gl.getParameter(gl.SAMPLES));
    const meter = profile ? createProfiler(gl, renderer || gl.getParameter(gl.RENDERER) || 'WebGL 2',
        quality, screenSamples) : null;

    const mapNames = ['baseMap', 'normalMap', 'metalRoughMap', 'occlusionMap', 'emissiveMap'];
    const mapUnits = [gl.TEXTURE5, gl.TEXTURE6, gl.TEXTURE7, gl.TEXTURE8, gl.TEXTURE9];
    function pipeline(vs, fs, custom = false, mappedCustom = false) {
        const program = gl.createProgram();
        for (const [type, source] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
            const shader = gl.createShader(type);
            gl.shaderSource(shader, source);
            gl.compileShader(shader);
            if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(shader));
            gl.attachShader(program, shader);
            gl.deleteShader(shader);
        }
        gl.linkProgram(program);
        if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(program));
        gl.useProgram(program);
        const uniforms = { program };
        for (const name of ['viewProjection', 'lightViewProjection', 'eyeTime', 'sunExposure', 'flash', 'haze', 'material',
            'pbrBase', 'pbrEmissionNormal', 'pbrFactors', 'pbrRegion', 'pbrTransmission'])
            uniforms[name] = gl.getUniformLocation(program, name);
        gl.uniform1i(gl.getUniformLocation(program, 'atlas'), 0);
        gl.uniform1i(gl.getUniformLocation(program, 'shadowMap'), 1);
        if (fs === mappedFragment || fs === cutoutFragment || mappedCustom) {
            for (let i = 0; i < (fs === cutoutFragment ? 1 : mapNames.length); i++)
                gl.uniform1i(gl.getUniformLocation(program, mapNames[i]), 5 + i);
            // Unit 14 holds the opaque copy for transmissive materials. The atlas stands in.
            if (fs === mappedFragment || mappedCustom) gl.uniform1i(gl.getUniformLocation(program, 'refractionColor'), 14);
        }
        if (custom) uniforms.surfaceParameters = gl.getUniformLocation(program, 'surfaceParameters[0]');
        if (fs === litFragment || fs === mappedFragment || custom) {
            uniforms.localLights = gl.getUniformLocation(program, 'localLights[0]');
            uniforms.localMatrices = gl.getUniformLocation(program, 'localMatrices[0]');
            uniforms.localShadowMap = gl.getUniformLocation(program, 'localShadowMap');
            uniforms.environmentMap = gl.getUniformLocation(program, 'environmentMap');
            for (const name of ['cascadeMatrices[0]', 'cameraInverse', 'cameraViewProjection', 'cascadeSplits',
                'cascadeTexels', 'cascadeDepths', 'cascadeView', 'cascadeSettings', 'cloudLayer', 'cloudMotion', 'weatherData[0]'])
                uniforms[name.replace('[0]', '')] = gl.getUniformLocation(program, name);
            gl.uniform1i(gl.getUniformLocation(program, 'localLightData'), 10);
            // Unit 11 holds the camera depth for contact shadows. Unit 1 stands in when absent.
            uniforms.sceneDepth = gl.getUniformLocation(program, 'sceneDepth');
            gl.uniform1i(uniforms.sceneDepth, 1);
            gl.uniform1i(uniforms.localShadowMap, 1);
            gl.uniform1i(uniforms.environmentMap, 0);
            gl.uniform4f(uniforms.localLights, 0, -1, 0, 0);
            uniforms.hasLightingHeader = false;
            // Occlusion, the previous world and the previous camera depth. See bindReflectionUnits.
            gl.uniform1i(gl.getUniformLocation(program, 'ambientOcclusion'), OCCLUSION_UNIT);
            gl.uniform1i(gl.getUniformLocation(program, 'reflectionHistory'), REFLECTION_UNIT);
            gl.uniform1i(gl.getUniformLocation(program, 'previousDepth'), PREVIOUS_DEPTH_UNIT);
            uniforms.reflectionMatrices = gl.getUniformLocation(program, 'reflectionMatrices[0]');
            uniforms.reflectionData = gl.getUniformLocation(program, 'reflectionData[0]');
            uniforms.reflectionFlags = gl.getUniformLocation(program, 'reflectionData[3]');
            gl.uniform4f(gl.getUniformLocation(program, 'reflectionData[2]'), 0, 1, 0, 0);
        }
        return uniforms;
    }

    function texture(filter = gl.NEAREST) {
        const texture = gl.createTexture();
        if (!texture) throw new Error('Cannot allocate a texture.');
        gl.bindTexture(gl.TEXTURE_2D, texture);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, filter);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, filter);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
        return texture;
    }

    // Unit 0 holds the atlas, 1 sun depth, 2 resolved color, 3 local depth and 4 the environment.
    // Units 5 to 9 hold material maps, 10 the local light records and clusters, and 11 the camera
    // depth for contact shadows.
    // Keep compiled programs across toggles but release unused image storage.
    function release(target) {
        if (target.multisample) gl.deleteFramebuffer(target.multisample);
        if (target.framebuffer) gl.deleteFramebuffer(target.framebuffer);
        if (target.color) gl.deleteRenderbuffer(target.color);
        if (target.depth) gl.deleteRenderbuffer(target.depth);
        if (target.map) gl.deleteTexture(target.map);
    }

    function framebuffer() {
        const buffer = gl.createFramebuffer();
        if (!buffer) throw new Error('Cannot allocate a framebuffer.');
        gl.bindFramebuffer(gl.FRAMEBUFFER, buffer);
        return buffer;
    }

    function checkFramebuffer() {
        if (gl.checkFramebufferStatus(gl.FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE)
            throw new Error('Incomplete WebGL render target.');
    }

    function shadowSize() {
        const lowPower = quality === 'auto' && !paused && (software || matchMedia('(pointer: coarse)').matches);
        return quality === 'review' || lowPower ? 1024 : 2048;
    }

    // Match LocalLightBuffer. Four shadow slots each reserve six face matrices after three header vectors.
    const FACES = 6, SLOTS = 4, MATRIX_OFFSET = 3 * 4, LIGHT_TEXELS = 256;
    function shadows(size, local = false, width = local ? size * FACES : size, height = local ? size * SLOTS : size,
        unit = local ? gl.TEXTURE3 : gl.TEXTURE1) {
        const target = { size, width, height, framebuffer: framebuffer() };
        try {
            gl.activeTexture(unit);
            target.map = texture();
            gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, width, height);
            gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, target.map, 0);
            gl.drawBuffers([gl.NONE]);
            gl.readBuffer(gl.NONE);
            checkFramebuffer();
            return target;
        } catch (error) {
            release(target);
            throw error;
        } finally {
            gl.activeTexture(gl.TEXTURE0);
            gl.bindFramebuffer(gl.FRAMEBUFFER, null);
        }
    }

    function worldTarget(width, height, colorFormat, samples = worldSamples(colorFormat)) {
        const target = { width, height, colorFormat, samples, framebuffer: framebuffer() };
        function attach(name, format, attachment) {
            const buffer = target[name] = gl.createRenderbuffer();
            if (!buffer) throw new Error('Cannot allocate a renderbuffer.');
            gl.bindRenderbuffer(gl.RENDERBUFFER, buffer);
            if (samples > 1) gl.renderbufferStorageMultisample(gl.RENDERBUFFER, samples, format, width, height);
            else gl.renderbufferStorage(gl.RENDERBUFFER, format, width, height);
            gl.framebufferRenderbuffer(gl.FRAMEBUFFER, attachment, gl.RENDERBUFFER, buffer);
        }
        try {
            gl.activeTexture(gl.TEXTURE2);
            target.map = texture();
            gl.texStorage2D(gl.TEXTURE_2D, 1, colorFormat, width, height);
            gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, target.map, 0);
            if (samples > 1) {
                checkFramebuffer();
                target.multisample = framebuffer();
                attach('color', colorFormat, gl.COLOR_ATTACHMENT0);
            }
            attach('depth', gl.DEPTH_COMPONENT24, gl.DEPTH_ATTACHMENT);
            checkFramebuffer();
            return target;
        } catch (error) {
            release(target);
            if (samples > 1 && !gl.isContextLost()) return worldTarget(width, height, colorFormat, 1);
            throw error;
        } finally {
            gl.activeTexture(gl.TEXTURE0);
            gl.bindRenderbuffer(gl.RENDERBUFFER, null);
            gl.bindFramebuffer(gl.FRAMEBUFFER, null);
        }
    }

    function worldSamples(colorFormat) {
        if (screenSamples === 1) return 1;
        // Color and depth must agree. Unsupported counts may be rounded up by
        // the driver, so select an explicitly supported count for both formats.
        const counts = format => gl.getInternalformatParameter(gl.RENDERBUFFER, format, gl.SAMPLES) ?? [];
        const depth = counts(gl.DEPTH_COMPONENT24);
        let samples = 1;
        for (const n of counts(colorFormat))
            if (n > samples && n <= screenSamples && depth.includes(n)) samples = n;
        return samples;
    }

    let halfFloatColor;
    // Debug captures need exact bytes, so their world is single-sampled.
    function offscreen(width, height, hdr, debug = false) {
        if (debug) return worldTarget(width, height, gl.RGBA8, 1);
        if (!hdr) return worldTarget(width, height, gl.RGBA8);
        halfFloatColor ??= !!(gl.getExtension('EXT_color_buffer_float') || gl.getExtension('EXT_color_buffer_half_float'));
        let reason = 'No floating-point color buffer extension.';
        if (halfFloatColor) {
            try {
                return worldTarget(width, height, gl.RGBA16F);
            } catch (error) {
                if (gl.isContextLost()) throw error;
                reason = 'RGBA16F framebuffer unavailable: ' + error.message;
            }
        }
        const target = worldTarget(width, height, gl.RGBA8);
        target.hdrReason = reason;
        return target;
    }

    let basic, shadow, lit, mapped, cutout, post, light, localAtlas, world, environment, sceneDepth, refraction;
    // Bloom levels match Mantis.Rendering.Bloom: level i is the canvas size shifted right by i + 1.
    const BLOOM_LEVELS = 7, BLOOM_SOURCE = 12, BLOOM_DETAIL = 13;
    let bloomProgram, bloomSampler, bloomTargets = null;
    function bloomLevels(width, height) {
        let levels = 1;
        while (levels < BLOOM_LEVELS && Math.min(width >> (levels + 1), height >> (levels + 1)) >= 2) levels++;
        return levels;
    }

    function releaseBloom() {
        if (!bloomTargets) return;
        for (const target of [...bloomTargets.down, ...bloomTargets.up]) {
            gl.deleteFramebuffer(target.framebuffer);
            gl.deleteTexture(target.map);
        }
        bloomTargets = null;
    }

    // Allocate the halving and upsample chains in RGBA16F. Bloom only runs while HDR is active.
    function prepareBloom(active, width, height) {
        if (!active) return releaseBloom();
        if (bloomTargets && bloomTargets.width === width && bloomTargets.height === height) return;
        releaseBloom();
        const levels = bloomLevels(width, height);
        const chain = { width, height, down: [], up: [], bytes: 0 };
        function level(w, h) {
            const target = { width: w, height: h, framebuffer: null, map: texture(gl.LINEAR) };
            chain.bytes += 8 * w * h;
            gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RGBA16F, w, h);
            target.framebuffer = framebuffer();
            gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, target.map, 0);
            return target;
        }
        gl.activeTexture(gl.TEXTURE0 + BLOOM_SOURCE);
        bloomTargets = chain;
        try {
            for (let i = 0; i < levels; i++) {
                const w = Math.max(1, width >> (i + 1)), h = Math.max(1, height >> (i + 1));
                chain.down.push(level(w, h));
                checkFramebuffer();
                if (i < levels - 1) {
                    chain.up.push(level(w, h));
                    checkFramebuffer();
                }
            }
        } catch (error) {
            // Glow is optional. Draw the frame without it.
            if (gl.isContextLost()) throw error;
            releaseBloom();
        } finally {
            gl.activeTexture(gl.TEXTURE0);
        }
    }

    // Threshold the resolved world into level zero, halve it down the chain, then blend each
    // level into the next larger one. Returns the half-resolution result.
    // A non-null exposure image on unit 15 multiplies the prefilter by the automatic exposure.
    function drawBloom(parameters, exposure, source = world, autoExposure = null) {
        if (!bloomTargets || exposure <= 0) return null;
        if (!bloomProgram) {
            bloomProgram = pipeline(postVertex, bloomFragment);
            gl.uniform1i(gl.getUniformLocation(bloomProgram.program, 'bloomSource'), BLOOM_SOURCE);
            gl.uniform1i(gl.getUniformLocation(bloomProgram.program, 'bloomDetail'), BLOOM_DETAIL);
            gl.uniform1i(gl.getUniformLocation(bloomProgram.program, 'bloomExposure'), EXPOSURE_UNIT);
            bloomProgram.auto = gl.getUniformLocation(bloomProgram.program, 'bloomAuto');
            bloomProgram.parameters = gl.getUniformLocation(bloomProgram.program, 'bloomParameters');
            bloomProgram.step = gl.getUniformLocation(bloomProgram.program, 'bloomStep');
            bloomSampler = gl.createSampler();
            for (const [name, value] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR],
                [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]])
                gl.samplerParameteri(bloomSampler, name, value);
            gl.bindSampler(BLOOM_SOURCE, bloomSampler);
            gl.bindSampler(BLOOM_DETAIL, bloomSampler);
        }
        gl.useProgram(bloomProgram.program);
        gl.uniform4fv(bloomProgram.parameters, parameters);
        gl.uniform1f(bloomProgram.auto, autoExposure ? 1 : 0);
        const { down, up } = bloomTargets;
        function step(kind, source, detail, destination) {
            gl.bindFramebuffer(gl.FRAMEBUFFER, destination.framebuffer);
            gl.viewport(0, 0, destination.width, destination.height);
            gl.activeTexture(gl.TEXTURE0 + BLOOM_SOURCE);
            gl.bindTexture(gl.TEXTURE_2D, source.map);
            gl.activeTexture(gl.TEXTURE0 + BLOOM_DETAIL);
            gl.bindTexture(gl.TEXTURE_2D, detail ? detail.map : null);
            gl.activeTexture(gl.TEXTURE0);
            gl.uniform4f(bloomProgram.step, kind, exposure, destination.width, destination.height);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
            stats.drawCalls++;
            meter?.draw(1);
        }
        step(0, source, null, down[0]);
        for (let i = 1; i < down.length; i++) step(1, down[i - 1], null, down[i]);
        let smaller = down[down.length - 1];
        for (let i = down.length - 2; i >= 0; i--) {
            step(2, smaller, down[i], up[i]);
            smaller = up[i];
        }
        // Leave only the result bound, on the unit the post pass reads.
        gl.activeTexture(gl.TEXTURE0 + BLOOM_DETAIL);
        gl.bindTexture(gl.TEXTURE_2D, null);
        gl.activeTexture(gl.TEXTURE0 + BLOOM_SOURCE);
        gl.bindTexture(gl.TEXTURE_2D, smaller.map);
        gl.activeTexture(gl.TEXTURE0);
        return smaller;
    }

    // Ambient occlusion and screen-space reflections. While lit draws run, units 12, 13 and 15 hold
    // the blurred occlusion, the previous frame's world and the previous camera depth. Bloom and
    // TAA rebind the same units during post-processing. The block holds ReflectionBuffer followed
    // by the occlusion pass data. See docs/reflections.md.
    const OCCLUSION_UNIT = 12, REFLECTION_UNIT = 13, PREVIOUS_DEPTH_UNIT = 15, REFLECTION_FLOATS = 112;
    let occlusion = null, occlusionProgram = null, reflection = null, previousDepth = null;
    let reflectionBlock = 0, reflectionPass = [0, 0];

    function colorTarget(width, height, format, unit) {
        const target = { width, height, colorFormat: format, framebuffer: framebuffer() };
        try {
            gl.activeTexture(gl.TEXTURE0 + unit);
            target.map = texture(gl.LINEAR);
            gl.texStorage2D(gl.TEXTURE_2D, 1, format, width, height);
            gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, target.map, 0);
            checkFramebuffer();
            return target;
        } catch (error) {
            release(target);
            throw error;
        } finally {
            gl.activeTexture(gl.TEXTURE0);
            gl.bindFramebuffer(gl.FRAMEBUFFER, null);
        }
    }

    function releaseOcclusion() {
        if (!occlusion) return;
        release(occlusion.raw);
        release(occlusion.blurred);
        occlusion = null;
    }

    function releaseReflection() {
        if (reflection) release(reflection);
        if (previousDepth) release(previousDepth);
        reflection = previousDepth = null;
    }

    // Allocate after the world and camera depth. Fresh history images hold nothing to reflect,
    // so a frame that creates them draws without tracing.
    function prepareReflections(block, occlude, width, height) {
        reflectionBlock = block;
        const data = runtime.localHeapViewF32(), r = block >>> 2;
        const requested = !!block && data[r + 71] > .5;
        if (block) {
            if (!data[r + 66]) data[r + 66] = quality === 'review' ? 16 : quality === 'cinematic' ? 48 : 32;
            const o = r + REFLECTION_FLOATS;
            if (!data[o + 34]) data[o + 34] = quality === 'review' ? 8 : quality === 'cinematic' ? 16 : 12;
        }
        if (!occlude || occlusion && (occlusion.width !== width || occlusion.height !== height)) releaseOcclusion();
        if (occlude && !occlusion) occlusion = {
            width, height,
            raw: colorTarget(width, height, gl.RGBA8, OCCLUSION_UNIT),
            blurred: colorTarget(width, height, gl.RGBA8, OCCLUSION_UNIT)
        };
        const keep = requested && world && sceneDepth;
        if (!keep || reflection && (reflection.width !== width || reflection.height !== height
            || reflection.colorFormat !== world.colorFormat)) releaseReflection();
        if (keep && !reflection) {
            reflection = colorTarget(width, height, world.colorFormat, REFLECTION_UNIT);
            previousDepth = shadows(height, false, width, height, gl.TEXTURE0 + PREVIOUS_DEPTH_UNIT);
            data[r + 70] = 0;
        }
        if (!reflection && block) data[r + 70] = 0;
        stats.occlusionStatus = occlusion ? 'active' : 'off';
        stats.reflectionStatus = !requested ? 'off' : data[r + 70] > .5 ? 'active' : 'reset';
        stats.reflectionProbes = block ? data[r + 72] : 0;
        stats.reflectionSteps = requested ? data[r + 66] : 0;
        stats.occlusionSamples = occlusion ? data[r + REFLECTION_FLOATS + 34] : 0;
        stats.reflectionBytes = (occlusion ? 8 * width * height : 0)
            + (reflection ? width * height * ((reflection.colorFormat === gl.RGBA16F ? 8 : 4) + 4) : 0);
        stats.targetCount += (occlusion ? 2 : 0) + (reflection ? 2 : 0);
        bindReflectionUnits();
    }

    // A reset frame keeps its history images but has nothing in them to reflect yet.
    function tracing() {
        return !!reflection && runtime.localHeapViewF32()[(reflectionBlock >>> 2) + 70] > .5;
    }

    function bindReflectionUnits() {
        gl.activeTexture(gl.TEXTURE0 + OCCLUSION_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, occlusion ? occlusion.blurred.map : null);
        gl.activeTexture(gl.TEXTURE0 + REFLECTION_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, reflection ? reflection.map : null);
        gl.activeTexture(gl.TEXTURE0 + PREVIOUS_DEPTH_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, previousDepth ? previousDepth.map : null);
        gl.activeTexture(gl.TEXTURE0);
    }

    // The depth prepass writes into the older image. The newer one becomes the previous depth.
    function swapSceneDepth() {
        if (!previousDepth || !sceneDepth) return;
        [sceneDepth, previousDepth] = [previousDepth, sceneDepth];
        gl.activeTexture(gl.TEXTURE11);
        gl.bindTexture(gl.TEXTURE_2D, sceneDepth.map);
        gl.activeTexture(gl.TEXTURE0 + PREVIOUS_DEPTH_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, previousDepth.map);
        gl.activeTexture(gl.TEXTURE0);
    }

    // Keep this frame's resolved world, before grading, for the next frame's reflections.
    function keepReflectionHistory(source, width, height) {
        if (!reflection || source !== world) return;
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER, world.framebuffer);
        gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, reflection.framebuffer);
        gl.blitFramebuffer(0, 0, width, height, 0, 0, width, height, gl.COLOR_BUFFER_BIT, gl.NEAREST);
    }

    // Trace occlusion around each pixel, then blur a 4 x 4 block into the image the opaque pass reads.
    function drawOcclusion(width, height) {
        if (!occlusion || !sceneDepth || !reflectionBlock) return;
        if (!occlusionProgram) {
            occlusionProgram = pipeline(postVertex, occlusionFragment);
            const at = name => gl.getUniformLocation(occlusionProgram.program, name);
            gl.uniform1i(at('sceneDepth'), 11);
            gl.uniform1i(at('rawOcclusion'), OCCLUSION_UNIT);
            occlusionProgram.matrices = at('occlusionMatrices[0]');
            occlusionProgram.settings = at('occlusionData[0]');
            occlusionProgram.eye = at('occlusionData[1]');
        }
        const data = runtime.localHeapViewF32(), o = (reflectionBlock >>> 2) + REFLECTION_FLOATS;
        gl.bindVertexArray(null);
        gl.disable(gl.DEPTH_TEST);
        gl.disable(gl.BLEND);
        try {
            gl.useProgram(occlusionProgram.program);
            gl.uniformMatrix4fv(occlusionProgram.matrices, false, data, o, 32);
            gl.uniform4fv(occlusionProgram.eye, data, o + 36, 4);
            gl.viewport(0, 0, width, height);
            gl.activeTexture(gl.TEXTURE0 + OCCLUSION_UNIT);
            gl.bindTexture(gl.TEXTURE_2D, null);
            gl.bindFramebuffer(gl.FRAMEBUFFER, occlusion.raw.framebuffer);
            gl.uniform4f(occlusionProgram.settings, data[o + 32], data[o + 33], data[o + 34], 0);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
            gl.bindTexture(gl.TEXTURE_2D, occlusion.raw.map);
            gl.bindFramebuffer(gl.FRAMEBUFFER, occlusion.blurred.framebuffer);
            gl.uniform4f(occlusionProgram.settings, data[o + 32], data[o + 33], data[o + 34], 1);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
            stats.drawCalls += 2;
            meter?.draw(1);
            meter?.draw(1);
        } finally {
            gl.bindTexture(gl.TEXTURE_2D, occlusion.blurred.map);
            gl.activeTexture(gl.TEXTURE0);
            gl.bindFramebuffer(gl.FRAMEBUFFER, null);
            gl.enable(gl.BLEND);
            gl.enable(gl.DEPTH_TEST);
        }
    }

    // Temporal anti-aliasing keeps motion vectors with their own depth and two history images in the
    // world format. Units 13, 15 and 12 hold the history and this frame's and the previous frame's
    // motion while the resolve runs. Motion targets swap each frame.
    const HISTORY_UNIT = 13, MOTION_UNIT = 15, PREVIOUS_MOTION_UNIT = 12;
    // Debug views match Mantis.Rendering.DebugView. Unit 16 briefly binds the world for a motion capture.
    const DEBUG_MOTION = 10, DEBUG_OVERDRAW = 11, MOTION_STEPS = 8, DEBUG_UNIT = 16;
    let temporal = null, motionProgram, mappedMotionProgram, temporalProgram, temporalSampler;
    function releaseTemporal() {
        if (!temporal) return;
        for (const m of temporal.motions) {
            gl.deleteFramebuffer(m.framebuffer);
            gl.deleteTexture(m.map);
        }
        gl.deleteRenderbuffer(temporal.depth);
        for (const h of temporal.history) {
            gl.deleteFramebuffer(h.framebuffer);
            gl.deleteTexture(h.map);
        }
        temporal = null;
    }

    // Returns false when the browser cannot render motion vectors to a half-float target.
    // Motion blur without anti-aliasing keeps the motion vectors but no history.
    function prepareTemporal(active, width, height, colorFormat, keepHistory = true) {
        if (!active) {
            releaseTemporal();
            return false;
        }
        if (temporal && temporal.width === width && temporal.height === height && temporal.colorFormat === colorFormat
            && (temporal.history.length > 0) === keepHistory)
            return true;
        releaseTemporal();
        halfFloatColor ??= !!(gl.getExtension('EXT_color_buffer_float') || gl.getExtension('EXT_color_buffer_half_float'));
        if (!halfFloatColor) return false;
        const target = { width, height, colorFormat, history: [], motions: [], index: 0, fresh: true,
            bytes: width * height * (2 * 8 + 4 + (keepHistory ? 2 * (colorFormat === gl.RGBA16F ? 8 : 4) : 0)) };
        gl.activeTexture(gl.TEXTURE0 + MOTION_UNIT);
        try {
            target.depth = gl.createRenderbuffer();
            gl.bindRenderbuffer(gl.RENDERBUFFER, target.depth);
            gl.renderbufferStorage(gl.RENDERBUFFER, gl.DEPTH_COMPONENT24, width, height);
            for (let i = 0; i < 2; i++) {
                const motion = { framebuffer: framebuffer(), map: texture() };
                target.motions.push(motion);
                gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RGBA16F, width, height);
                gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, motion.map, 0);
                gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.RENDERBUFFER, target.depth);
                checkFramebuffer();
            }
            for (let i = 0; i < (keepHistory ? 2 : 0); i++) {
                const history = { framebuffer: framebuffer(), map: texture(gl.LINEAR) };
                target.history.push(history);
                gl.texStorage2D(gl.TEXTURE_2D, 1, colorFormat, width, height);
                gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, history.map, 0);
                checkFramebuffer();
            }
            temporal = target;
            return true;
        } catch (error) {
            if (gl.isContextLost()) throw error;
            temporal = target;
            releaseTemporal();
            return false;
        } finally {
            gl.bindTexture(gl.TEXTURE_2D, null);
            gl.activeTexture(gl.TEXTURE0);
            gl.bindRenderbuffer(gl.RENDERBUFFER, null);
            gl.bindFramebuffer(gl.FRAMEBUFFER, null);
        }
    }

    function motionPipeline(vs, fs) {
        const program = pipeline(vs, fs);
        for (const name of ['previousViewProjection', 'jitterTime'])
            program[name] = gl.getUniformLocation(program.program, name);
        gl.uniform1i(gl.getUniformLocation(program.program, 'baseMap'), 5);
        return program;
    }

    // Opaque surfaces of the main camera with their previous positions. The temporal block holds this
    // frame's and the previous unjittered camera, the jitter, both times, the feedback and a reset flag.
    // previousIds holds, per packed draw, an instance slot that held the previous transforms, or -1.
    function drawMotion(draws, count, materials, maps, block, previousIds) {
        motionProgram ??= motionPipeline(motionVertex, motionFragment);
        mappedMotionProgram ??= motionPipeline(mappedMotionVertex, mappedMotionFragment);
        const data = runtime.localHeapViewF32(), ids = runtime.localHeapViewI32();
        const t = block >>> 2, start = draws >>> 2;
        // Keep the previous frame's vectors for the resolve.
        temporal.motions.reverse();
        gl.bindFramebuffer(gl.FRAMEBUFFER, temporal.motions[0].framebuffer);
        gl.viewport(0, 0, temporal.width, temporal.height);
        gl.clearColor(0, 0, 1, 0);
        gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
        gl.disable(gl.BLEND);
        // A scratch vertex array per pass, so cached draw state never holds a previous buffer.
        const vao = gl.createVertexArray();
        gl.bindVertexArray(vao);
        for (let i = 0; i < 15; i++) gl.enableVertexAttribArray(i);
        for (const j of [4, 5, 6, 7, 8, 10, 11, 12, 13]) gl.vertexAttribDivisor(j, 1);
        const ready = new Set();
        let shader = null;
        try {
            for (let i = start; i < start + count; i += 5) {
                const surface = ids[i + 3], drawIndex = (i - start) / 5;
                if (!(ids[i + 4] & COLOR) || surface === 5) continue;
                const textured = surface === 9 || surface === 11;
                const variant = textured ? mappedMotionProgram : motionProgram;
                if (shader !== variant) {
                    shader = variant;
                    gl.useProgram(shader.program);
                    if (!ready.has(shader)) {
                        ready.add(shader);
                        gl.uniformMatrix4fv(shader.viewProjection, false, data, t, 16);
                        gl.uniformMatrix4fv(shader.previousViewProjection, false, data, t + 16, 16);
                        gl.uniform4fv(shader.jitterTime, data, t + 32, 4);
                    }
                }
                gl.uniform4f(shader.material, textured ? 9 : surface, textured ? 1 : 0, 0, 0);
                if (textured) {
                    const p = (materials >>> 2) + drawIndex * 20, binding = (maps >>> 2) + drawIndex * 11;
                    gl.uniform4fv(shader.pbrBase, data, p, 4);
                    gl.uniform4fv(shader.pbrRegion, data, p + 12, 4);
                    bindMaps(ids, binding + 1, true);
                    gl.bindBuffer(gl.ARRAY_BUFFER, uv1[ids[binding]].buffer);
                    gl.enableVertexAttribArray(14);
                    gl.vertexAttribPointer(14, 2, gl.FLOAT, false, 8, 0);
                } else gl.disableVertexAttribArray(14);
                const vertex = vertices[ids[i]], index = indices[ids[i + 1]], group = instances[ids[i + 2]];
                const replaced = ids[(previousIds >>> 2) + drawIndex];
                gl.bindBuffer(gl.ARRAY_BUFFER, vertex.buffer);
                gl.vertexAttribPointer(0, 3, gl.FLOAT, false, 48, 0);
                gl.vertexAttribPointer(1, 3, gl.FLOAT, false, 48, 12);
                gl.vertexAttribPointer(2, 4, gl.FLOAT, false, 48, 24);
                gl.vertexAttribPointer(3, 2, gl.FLOAT, false, 48, 40);
                gl.bindBuffer(gl.ARRAY_BUFFER, previousBuffer(vertex));
                gl.vertexAttribPointer(9, 3, gl.FLOAT, false, 48, 0);
                gl.bindBuffer(gl.ARRAY_BUFFER, group.buffer);
                for (let j = 0; j < 5; j++) gl.vertexAttribPointer(j + 4, 4, gl.FLOAT, false, 80, j * 16);
                gl.bindBuffer(gl.ARRAY_BUFFER, replaced >= 0 ? instances[replaced].buffer : previousBuffer(group));
                for (let j = 0; j < 4; j++) gl.vertexAttribPointer(j + 10, 4, gl.FLOAT, false, 80, j * 16);
                gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, index.buffer);
                gl.drawElementsInstanced(gl.TRIANGLES, index.count, gl.UNSIGNED_INT, 0, group.count);
                stats.drawCalls++;
                meter?.draw(Math.floor(index.count / 3) * group.count);
            }
        } finally {
            gl.bindVertexArray(null);
            gl.deleteVertexArray(vao);
            gl.bindBuffer(gl.ARRAY_BUFFER, null);
            gl.enable(gl.BLEND);
        }
    }

    // Blend the resolved world with the reprojected history into the other history image.
    // Returns the image to grade.
    function resolveTemporal(source, width, height, exposure, block, reset) {
        if (!temporalProgram) {
            temporalProgram = pipeline(postVertex, temporalFragment);
            gl.uniform1i(gl.getUniformLocation(temporalProgram.program, 'sceneColor'), 2);
            gl.uniform1i(gl.getUniformLocation(temporalProgram.program, 'historyColor'), HISTORY_UNIT);
            gl.uniform1i(gl.getUniformLocation(temporalProgram.program, 'motionVectors'), MOTION_UNIT);
            gl.uniform1i(gl.getUniformLocation(temporalProgram.program, 'previousMotion'), PREVIOUS_MOTION_UNIT);
            temporalProgram.blend = gl.getUniformLocation(temporalProgram.program, 'temporalBlend');
            temporalSampler = gl.createSampler();
            for (const [name, value] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR],
                [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]])
                gl.samplerParameteri(temporalSampler, name, value);
        }
        const previous = temporal.history[temporal.index], next = temporal.history[temporal.index ^ 1];
        temporal.index ^= 1;
        const data = runtime.localHeapViewF32(), t = block >>> 2;
        gl.bindFramebuffer(gl.FRAMEBUFFER, next.framebuffer);
        gl.viewport(0, 0, width, height);
        gl.activeTexture(gl.TEXTURE2);
        gl.bindTexture(gl.TEXTURE_2D, source.map);
        gl.activeTexture(gl.TEXTURE0 + HISTORY_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, previous.map);
        gl.bindSampler(HISTORY_UNIT, temporalSampler);
        gl.activeTexture(gl.TEXTURE0 + MOTION_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, temporal.motions[0].map);
        gl.activeTexture(gl.TEXTURE0 + PREVIOUS_MOTION_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, temporal.motions[1].map);
        gl.activeTexture(gl.TEXTURE0);
        gl.useProgram(temporalProgram.program);
        gl.uniform4f(temporalProgram.blend, data[t + 36], stats.hdrStatus === 'active' && exposure > 0 ? exposure : 1,
            reset || temporal.fresh ? 1 : 0, 0);
        temporal.fresh = false;
        gl.drawArrays(gl.TRIANGLES, 0, 3);
        stats.drawCalls++;
        meter?.draw(1);
        // Leave neither image where a later pass could write it.
        gl.activeTexture(gl.TEXTURE0 + HISTORY_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, null);
        gl.bindSampler(HISTORY_UNIT, null);
        gl.activeTexture(gl.TEXTURE0 + MOTION_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, null);
        gl.activeTexture(gl.TEXTURE0 + PREVIOUS_MOTION_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, null);
        gl.activeTexture(gl.TEXTURE0);
        return { map: next.map, framebuffer: next.framebuffer, width, height };
    }

    // Post effects in exposed linear light before bloom: metering and adaptation into two 1 x 1
    // targets that swap each frame, depth of field and motion blur. All targets are RGBA16F, so the
    // effects run only while HDR is active. Their programs read units 13, 15 and 12, and the grade
    // and bloom read the exposure on unit 15. Matches EffectsPass.cs.
    const EFFECT_UNITS = [13, 15, 12], EXPOSURE_UNIT = 15, METER_BLOCK = 16, BLUR_TILE = 32;
    const EFFECT_FLOATS = 36 + 4 * 48;
    let effects = null, effectsProgram;
    function releaseEffects() {
        if (!effects) return;
        for (const target of effects.targets) release(target);
        effects = null;
    }
    function prepareEffects(block, width, height, depth, motion) {
        const data = runtime.localHeapViewF32(), e = block >>> 2;
        const want = { auto: !!block && data[e + 22] > .5, focus: !!block && data[e + 27] > .5 && !!depth,
            blur: !!block && data[e + 34] > .5 && motion };
        if (!block || stats.hdrStatus !== 'active' || !(want.auto || want.focus || want.blur)) return releaseEffects();
        if (effects && effects.width === width && effects.height === height && effects.auto === want.auto
            && effects.focus === want.focus && effects.blur === want.blur) return;
        releaseEffects();
        const next = { width, height, ...want, targets: [], bytes: 0, index: 0, fresh: true };
        function target(w, h) {
            const t = { width: w, height: h, framebuffer: framebuffer(), map: texture() };
            next.targets.push(t);
            gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RGBA16F, w, h);
            gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t.map, 0);
            checkFramebuffer();
            next.bytes += 8 * w * h;
            return t;
        }
        gl.activeTexture(gl.TEXTURE0 + EFFECT_UNITS[0]);
        try {
            if (want.auto) {
                next.blocks = target(Math.ceil(width / METER_BLOCK), Math.ceil(height / METER_BLOCK));
                next.exposure = [target(1, 1), target(1, 1)];
            }
            if (want.focus) next.focusColor = target(width, height);
            if (want.blur) {
                next.tiles = target(Math.ceil(width / BLUR_TILE), Math.ceil(height / BLUR_TILE));
                next.blurColor = target(width, height);
            }
            effects = next;
        } catch (error) {
            // The effects are optional. Draw the frame without them.
            if (gl.isContextLost()) throw error;
            effects = next;
            releaseEffects();
        } finally {
            gl.bindTexture(gl.TEXTURE_2D, null);
            gl.activeTexture(gl.TEXTURE0);
            gl.bindFramebuffer(gl.FRAMEBUFFER, null);
        }
    }

    // One step of effects.frag into a target, reading up to three images.
    function effectStep(mode, extra, data, destination, images, taps = -1) {
        if (!effectsProgram) {
            effectsProgram = pipeline(postVertex, effectsFragment);
            ['effectSource', 'effectAux', 'effectExtra'].forEach((name, i) =>
                gl.uniform1i(gl.getUniformLocation(effectsProgram.program, name), EFFECT_UNITS[i]));
            effectsProgram.mode = gl.getUniformLocation(effectsProgram.program, 'effectMode');
            effectsProgram.data = gl.getUniformLocation(effectsProgram.program, 'effectData[0]');
            effectsProgram.taps = gl.getUniformLocation(effectsProgram.program, 'effectTaps[0]');
        }
        gl.useProgram(effectsProgram.program);
        gl.uniform4f(effectsProgram.mode, mode, extra, 0, 0);
        gl.uniform4fv(effectsProgram.data, data);
        if (taps >= 0) gl.uniform4fv(effectsProgram.taps, runtime.localHeapViewF32(), taps, 4 * 48);
        images.forEach((image, i) => {
            gl.activeTexture(gl.TEXTURE0 + EFFECT_UNITS[i]);
            gl.bindTexture(gl.TEXTURE_2D, image);
        });
        gl.activeTexture(gl.TEXTURE0);
        gl.bindFramebuffer(gl.FRAMEBUFFER, destination.framebuffer);
        gl.viewport(0, 0, destination.width, destination.height);
        gl.drawArrays(gl.TRIANGLES, 0, 3);
        stats.drawCalls++;
        meter?.draw(1);
        for (const unit of EFFECT_UNITS) {
            gl.activeTexture(gl.TEXTURE0 + unit);
            gl.bindTexture(gl.TEXTURE_2D, null);
        }
        gl.activeTexture(gl.TEXTURE0);
    }

    // Depth of field, motion blur, then metering. Returns the image bloom and the grade read and
    // the exposure image, or null without automatic exposure.
    function drawEffects(block, source) {
        if (!effects) return { source, exposure: null };
        const data = runtime.localHeapViewF32(), e = block >>> 2;
        if (effects.focus) {
            effectStep(2, 0, [data[e + 24], data[e + 25], data[e + 26], 0, data[e + 28], data[e + 29], data[e + 30],
                data[e + 31], 0, 0, 0, 0], effects.focusColor, [source.map, sceneDepth.map, source.map], e + 36);
            source = effects.focusColor;
            stats.effects.push('depthOfField');
        }
        if (effects.blur && temporal) {
            const parameters = [data[e + 32], data[e + 33], 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
            const motion = temporal.motions[0].map;
            effectStep(3, effects.tiles.height, parameters, effects.tiles, [source.map, motion, source.map]);
            effectStep(4, 0, parameters, effects.blurColor, [source.map, motion, effects.tiles.map]);
            source = effects.blurColor;
            stats.effects.push('motionBlur');
        }
        let exposure = null;
        if (effects.auto) {
            effectStep(0, effects.blocks.height, new Float32Array(12), effects.blocks, [source.map, source.map, source.map]);
            const previous = effects.exposure[effects.index];
            effects.index ^= 1;
            exposure = effects.exposure[effects.index];
            // New targets hold no exposure yet, so the first frame jumps to the metered value.
            const reset = effects.fresh || data[e + 21] > .5 ? 1 : 0;
            effects.fresh = false;
            effectStep(1, 0, [data[e + 16], data[e + 17], data[e + 18], data[e + 19], data[e + 20], reset, 0, 0,
                0, 0, 0, 0], exposure, [source.map, effects.blocks.map, previous.map]);
            stats.effects.push('autoExposure');
        }
        return { source, exposure };
    }

    // Motion vectors of the last frame as RGBA floats, bottom row first. For tests.
    function readMotion() {
        if (!temporal) return null;
        const pixels = new Float32Array(temporal.width * temporal.height * 4);
        gl.bindFramebuffer(gl.FRAMEBUFFER, temporal.motions[0].framebuffer);
        gl.readPixels(0, 0, temporal.width, temporal.height, gl.RGBA, gl.FLOAT, pixels);
        gl.bindFramebuffer(gl.FRAMEBUFFER, null);
        return pixels;
    }

    // A single-sample copy of the opaque world in its color format, sampled by transmissive materials.
    function refractionTarget(width, height, colorFormat) {
        const target = { width, height, colorFormat, framebuffer: framebuffer() };
        try {
            gl.activeTexture(gl.TEXTURE14);
            target.map = texture();
            gl.texStorage2D(gl.TEXTURE_2D, 1, colorFormat, width, height);
            gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, target.map, 0);
            checkFramebuffer();
            return target;
        } catch (error) {
            release(target);
            throw error;
        } finally {
            gl.activeTexture(gl.TEXTURE0);
            gl.bindFramebuffer(gl.FRAMEBUFFER, null);
        }
    }

    // Resolve the opaque world into the copy, then keep drawing the transparent pass into the world.
    function copyOpaque(width, height) {
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER, world.multisample ?? world.framebuffer);
        gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, refraction.framebuffer);
        gl.blitFramebuffer(0, 0, width, height, 0, 0, width, height, gl.COLOR_BUFFER_BIT, gl.NEAREST);
        gl.bindFramebuffer(gl.FRAMEBUFFER, world.multisample ?? world.framebuffer);
        gl.activeTexture(gl.TEXTURE14);
        gl.bindTexture(gl.TEXTURE_2D, refraction.map);
        gl.activeTexture(gl.TEXTURE0);
    }

    // Match CascadeBuffer: four cascade matrices, the camera inverse and view-projection, then five vectors.
    const CASCADE_VECTORS = 96;
    function targets(lighting, tint, width, height, hdr, localShadowFaces, cascadeCount, cascadeResolution, depthPass,
        refract, debug = false) {
        // Cascades share one atlas with a tile per cascade. Changing the count replaces it.
        const lightWidth = cascadeCount ? cascadeCount * cascadeResolution : shadowSize();
        const lightHeight = cascadeCount ? cascadeResolution : lightWidth;
        if (light && (!lighting || light.width !== lightWidth || light.height !== lightHeight)) {
            release(light);
            light = null;
        }
        if (sceneDepth && (!depthPass || sceneDepth.width !== width || sceneDepth.height !== height)) {
            release(sceneDepth);
            sceneDepth = null;
        }
        if (localAtlas && !localShadowFaces) {
            release(localAtlas);
            localAtlas = null;
        }
        if (world && (!tint || world.width !== width || world.height !== height || world.hdrRequested !== hdr
            || world.debug !== debug)) {
            release(world);
            world = null;
        }
        if (lighting) light ??= shadows(lightHeight, false, lightWidth, lightHeight);
        // Local tiles follow the square map size even when cascades replace it.
        if (localShadowFaces) localAtlas ??= shadows(shadowSize() / 8, true);
        if (depthPass) sceneDepth ??= shadows(height, false, width, height, gl.TEXTURE11);
        if (tint && !world) {
            world = offscreen(width, height, hdr, debug);
            world.debug = debug;
            // Reuse a fallback target too. Only resizing or changing modes
            // warrants another allocation attempt, never adjusting exposure.
            world.hdrRequested = hdr;
        }
        // Refraction implies the post stage, so the world target exists.
        if (refraction && (!refract || !world || refraction.width !== width || refraction.height !== height
            || refraction.colorFormat !== world.colorFormat)) {
            release(refraction);
            refraction = null;
        }
        if (refract && world) refraction ??= refractionTarget(width, height, world.colorFormat);
        // Frames without a copy bind the atlas, so the unit never feeds back into a target.
        gl.activeTexture(gl.TEXTURE14);
        gl.bindTexture(gl.TEXTURE_2D, atlas);
        gl.activeTexture(gl.TEXTURE0);
        stats.hdrReason = world?.hdrReason ?? null;
        stats.hdrStatus = !hdr ? 'off' : stats.hdrReason ? 'fallback' : 'active';
        stats.worldFormat = world?.colorFormat === gl.RGBA16F ? 'rgba16f' : 'rgba8';
        stats.localShadowFaces = localShadowFaces;
        stats.shadowCascades = cascadeCount;
        stats.targetCount = (light ? 1 : 0) + (localAtlas ? 1 : 0) + (sceneDepth ? 1 : 0) + (refraction ? 1 : 0)
            + (world ? world.multisample ? 3 : 2 : 0);
    }

    gl.enable(gl.DEPTH_TEST);
    gl.depthFunc(gl.LEQUAL);
    gl.enable(gl.BLEND);
    gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
    const atlas = texture();

    const vertices = [], indices = [], instances = [];
    const uv1 = [], images = [], samplers = [];
    const stats = { readMotion: () => readMotion(), temporalStatus: 'off', temporalBytes: 0, effects: [], effectBytes: 0,
        occlusionStatus: 'off', reflectionStatus: 'off', reflectionBytes: 0, reflectionProbes: 0, reflectionSteps: 0,
        occlusionSamples: 0, drawCalls: 0, uploadedBytes: 0, geometryBuffers: 0, geometryBytes: 0,
        atlasBytes: 0, environmentBytes: 0, materialBytes: 0, vertexArrays: 0,
        targetCount: 0, localShadowFaces: 0, localShadowsDropped: 0, shadowCascades: 0, software, hdrStatus: 'off', hdrReason: null, worldFormat: 'rgba8',
        renderTextures: 0, viewBytes: 0, atmosphereSteps: 0 };
    if (meter) {
        stats.instrument = meter.instrument;
        canvas.addEventListener('webglcontextlost', () => meter.discard('context-lost'));
        window.addEventListener('pagehide', () => meter.discard('page-hidden'));
    }
    function setTexture(data, width, height) {
        gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, width, height, 0, gl.RGBA, gl.UNSIGNED_BYTE,
            runtime.localHeapViewU8(), data >>> 0);
        stats.atlasBytes = width * height * 4;
        stats.uploadedBytes += stats.atlasBytes;
    }

    // RGBA32F light records and cluster lists. Shaders read texels with texelFetch only.
    let lightData = null, lightRows = 0;
    function setLocalLights(data, rows) {
        stats.localLightBytes = 0;
        if (!rows) return;
        gl.activeTexture(gl.TEXTURE10);
        try {
            if (rows > lightRows) {
                if (lightData) gl.deleteTexture(lightData);
                lightRows = Math.ceil(rows / 16) * 16;
                lightData = texture();
                gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RGBA32F, LIGHT_TEXELS, lightRows);
            }
            gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, LIGHT_TEXELS, rows, gl.RGBA, gl.FLOAT,
                runtime.localHeapViewF32(), data >>> 2);
        } finally {
            gl.activeTexture(gl.TEXTURE0);
        }
        // Reported apart from geometry and texture uploads, which stay zero on unchanged frames.
        stats.localLightBytes = rows * LIGHT_TEXELS * 16;
    }

    // Cluster counters for the main camera, read by the profiler.
    function setLocalLightStats(count, visible, assignments, peakPerCluster, overflow, buildMs) {
        stats.localLights = { count, visible, assignments, peakPerCluster, overflow, buildMs };
    }

    function setEnvironment(data, width, height) {
        let next = null;
        if (data) {
            gl.activeTexture(gl.TEXTURE4);
            try {
                next = texture(gl.LINEAR);
                // The source pointer is in bytes, the WebGL offset in half-float elements.
                gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA16F, width, height, 0, gl.RGBA, gl.HALF_FLOAT,
                    runtime.localHeapViewU16(), data >>> 1);
                const error = gl.getError();
                if (error !== gl.NO_ERROR) throw Error('Environment upload failed: WebGL ' + error);
            } catch (error) {
                // Match the managed identity cache, which changes only after a successful upload.
                if (next) gl.deleteTexture(next);
                gl.bindTexture(gl.TEXTURE_2D, environment ?? null);
                throw error;
            } finally {
                gl.activeTexture(gl.TEXTURE0);
            }
        }
        if (environment) gl.deleteTexture(environment);
        environment = next;
        stats.environmentBytes = environment ? width * height * 8 : 0;
        stats.uploadedBytes += stats.environmentBytes;
    }

    function releaseImage(id) {
        const image = images[id];
        if (!image) return;
        gl.deleteTexture(image.handle);
        stats.materialBytes -= image.bytes;
        images[id] = null;
    }

    function setMaterialTexture(id, data, width, height, srgb, mip) {
        gl.activeTexture(gl.TEXTURE5);
        let handle;
        try {
            handle = texture();
            gl.texImage2D(gl.TEXTURE_2D, 0, srgb ? gl.SRGB8_ALPHA8 : gl.RGBA8, width, height,
                0, gl.RGBA, gl.UNSIGNED_BYTE, runtime.localHeapViewU8(), data >>> 0);
            if (gl.getError() !== gl.NO_ERROR) throw Error('Material image upload failed.');
        } catch (error) {
            if (handle) gl.deleteTexture(handle);
            throw error;
        } finally {
            gl.activeTexture(gl.TEXTURE0);
        }
        releaseImage(id);
        const bytes = width * height * 4;
        images[id] = { handle, width, height, bytes };
        stats.materialBytes += bytes;
        stats.uploadedBytes += bytes;
        if (mip) addMips(id);
    }

    // A newly visible sampler can require mipmaps on an already resident image.
    // GPU-generated levels consume storage, but do not cross the WASM boundary.
    function addMips(id) {
        const image = images[id];
        gl.activeTexture(gl.TEXTURE5);
        try {
            gl.bindTexture(gl.TEXTURE_2D, image.handle);
            gl.generateMipmap(gl.TEXTURE_2D);
            if (gl.getError() !== gl.NO_ERROR) throw Error('Material mip generation failed.');
        } finally {
            gl.activeTexture(gl.TEXTURE0);
        }
        let { width, height } = image;
        while (width > 1 || height > 1) {
            width = Math.max(1, width >> 1);
            height = Math.max(1, height >> 1);
            const bytes = width * height * 4;
            image.bytes += bytes;
            stats.materialBytes += bytes;
        }
    }

    // Prepared encodings in Mantis.Rendering.TextureFormat order. Bit i is set when the browser
    // can sample format i. RGBA8 is always available as the decoded fallback.
    const bptc = gl.getExtension('EXT_texture_compression_bptc');
    const rgtc = gl.getExtension('EXT_texture_compression_rgtc');
    const astc = gl.getExtension('WEBGL_compressed_texture_astc');
    const etc = gl.getExtension('WEBGL_compressed_texture_etc');
    const anisotropic = gl.getExtension('EXT_texture_filter_anisotropic');
    const maxAnisotropy = anisotropic ? gl.getParameter(anisotropic.MAX_TEXTURE_MAX_ANISOTROPY_EXT) : 1;
    const compressed = [null,
        bptc && [bptc.COMPRESSED_RGBA_BPTC_UNORM_EXT, bptc.COMPRESSED_SRGB_ALPHA_BPTC_UNORM_EXT],
        rgtc && [rgtc.COMPRESSED_RED_GREEN_RGTC2_EXT, null],
        astc && [astc.COMPRESSED_RGBA_ASTC_4x4_KHR, astc.COMPRESSED_SRGB8_ALPHA8_ASTC_4x4_KHR],
        etc && [etc.COMPRESSED_RGBA8_ETC2_EAC, etc.COMPRESSED_SRGB8_ALPHA8_ETC2_EAC],
        etc && [etc.COMPRESSED_RG11_EAC, null]];
    stats.textureFormats = ['rgba8', 'bc7', 'bc5', 'astc4x4', 'etc2-rgba8', 'eac-rg11'].filter((_, i) => i === 0 || compressed[i]);
    stats.maxAnisotropy = maxAnisotropy;
    function textureFormats() {
        return compressed.reduce((mask, entry, i) => entry || i === 0 ? mask | 1 << i : mask, 0);
    }

    // One complete prepared chain, every level from the base to 1x1, in a single heap range.
    function setPreparedTexture(id, format, srgb, data, bytes, width, height) {
        gl.activeTexture(gl.TEXTURE5);
        let handle;
        try {
            handle = texture();
            let offset = data >>> 0, total = 0;
            for (let level = 0, w = width, h = height; ; level++) {
                const size = format === 0 ? w * h * 4 : Math.ceil(w / 4) * Math.ceil(h / 4) * 16;
                if (format === 0)
                    gl.texImage2D(gl.TEXTURE_2D, level, srgb ? gl.SRGB8_ALPHA8 : gl.RGBA8, w, h, 0, gl.RGBA,
                        gl.UNSIGNED_BYTE, runtime.localHeapViewU8(), offset);
                else
                    gl.compressedTexImage2D(gl.TEXTURE_2D, level, compressed[format][srgb ? 1 : 0], w, h, 0,
                        runtime.localHeapViewU8(), offset, size);
                offset += size;
                total += size;
                if (w === 1 && h === 1) break;
                w = Math.max(1, w >> 1);
                h = Math.max(1, h >> 1);
            }
            if (total !== bytes) throw Error('Prepared texture size mismatch.');
            if (gl.getError() !== gl.NO_ERROR) throw Error('Prepared texture upload failed.');
        } catch (error) {
            if (handle) gl.deleteTexture(handle);
            throw error;
        } finally {
            gl.activeTexture(gl.TEXTURE0);
        }
        releaseImage(id);
        images[id] = { handle, width, height, bytes };
        stats.materialBytes += bytes;
        stats.uploadedBytes += bytes;
    }

    function setMaterialSampler(id, wrapS, wrapT, min, mag, anisotropy) {
        const sampler = gl.createSampler();
        if (!sampler) throw Error('Cannot allocate a material sampler.');
        gl.samplerParameteri(sampler, gl.TEXTURE_WRAP_S, wrapS);
        gl.samplerParameteri(sampler, gl.TEXTURE_WRAP_T, wrapT);
        gl.samplerParameteri(sampler, gl.TEXTURE_MIN_FILTER, min);
        gl.samplerParameteri(sampler, gl.TEXTURE_MAG_FILTER, mag);
        if (anisotropic && anisotropy > 1 && (min === gl.LINEAR_MIPMAP_LINEAR || min === gl.LINEAR_MIPMAP_NEAREST)
            && mag === gl.LINEAR)
            gl.samplerParameterf(sampler, anisotropic.TEXTURE_MAX_ANISOTROPY_EXT, Math.min(anisotropy, maxAnisotropy));
        if (samplers[id]) gl.deleteSampler(samplers[id]);
        samplers[id] = sampler;
    }

    // Render textures drawn by camera views. Each slot keeps an sRGB image with its
    // framebuffer and, once a view draws it, world attachments at the texture's size.
    const feeds = [];
    function setRenderTexture(id, width, height) {
        releaseFeed(id);
        const feed = { width, height, bytes: width * height * 4, world: null, framebuffer: framebuffer() };
        try {
            gl.activeTexture(gl.TEXTURE5);
            feed.image = texture();
            // One level. A mip filter still samples it as complete.
            gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAX_LEVEL, 0);
            gl.texStorage2D(gl.TEXTURE_2D, 1, gl.SRGB8_ALPHA8, width, height);
            gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, feed.image, 0);
            checkFramebuffer();
            gl.clearColor(0, 0, 0, 1);
            gl.clear(gl.COLOR_BUFFER_BIT);
        } catch (error) {
            if (feed.image) gl.deleteTexture(feed.image);
            gl.deleteFramebuffer(feed.framebuffer);
            throw error;
        } finally {
            gl.activeTexture(gl.TEXTURE0);
            gl.bindFramebuffer(gl.FRAMEBUFFER, null);
        }
        feeds[id] = feed;
        stats.renderTextures++;
        stats.viewBytes += feed.bytes;
    }

    function releaseFeed(id) {
        const feed = feeds[id];
        if (!feed) return;
        if (feed.world) release(feed.world);
        gl.deleteFramebuffer(feed.framebuffer);
        gl.deleteTexture(feed.image);
        stats.renderTextures--;
        stats.viewBytes -= feed.bytes;
        feeds[id] = null;
    }

    function retireRenderTextures(ids, count) {
        const heap = runtime.localHeapViewI32();
        for (let i = 0; i < count; i++) releaseFeed(heap[(ids >>> 2) + i]);
    }

    function bindMaps(ids, offset, depth) {
        // A missing map uses a complete texture with its own non-mip filter.
        // The presence mask in the material decides which values to sample.
        for (let i = 0; i < (depth ? 1 : mapUnits.length); i++) {
            const image = ids[offset++];
            const sampler = ids[offset++];
            gl.activeTexture(mapUnits[i]);
            gl.bindTexture(gl.TEXTURE_2D, image === -1 ? atlas : image < -1 ? feeds[-2 - image].image : images[image].handle);
            gl.bindSampler(5 + i, image === -1 ? null : samplers[sampler]);
        }
        gl.activeTexture(gl.TEXTURE0);
    }

    // .NET owns the source data. WebGL copies directly from the current wasm
    // heap within each synchronous import, so growing the heap is safe.
    function upload(target, slot, src, bytes, mode, previous = false) {
        if (previous && slot.capacity > 0) keepPrevious(slot);
        gl.bindBuffer(target, slot.buffer);
        if (slot.capacity >= bytes && slot.capacity <= 2 * bytes) {
            gl.bufferSubData(target, 0, runtime.localHeapViewU8(), src >>> 0, bytes);
        } else {
            gl.bufferData(target, runtime.localHeapViewU8(), mode, src >>> 0, bytes);
            stats.geometryBytes += bytes - slot.capacity;
            slot.capacity = bytes;
        }
        stats.uploadedBytes += bytes;
    }

    // With temporal anti-aliasing, copy a vertex or instance buffer aside before an update replaces it.
    // The motion pass of the next submission reads the copy as the previous positions.
    let submissions = 0;
    function keepPrevious(slot) {
        if (!slot.previous) {
            slot.previous = gl.createBuffer();
            slot.previousCapacity = 0;
        }
        gl.bindBuffer(gl.ARRAY_BUFFER, slot.previous);
        if (slot.previousCapacity !== slot.capacity) {
            gl.bufferData(gl.ARRAY_BUFFER, slot.capacity, gl.DYNAMIC_COPY);
            slot.previousCapacity = slot.capacity;
        }
        gl.bindBuffer(gl.COPY_READ_BUFFER, slot.buffer);
        gl.copyBufferSubData(gl.COPY_READ_BUFFER, gl.ARRAY_BUFFER, 0, 0, slot.capacity);
        gl.bindBuffer(gl.COPY_READ_BUFFER, null);
        slot.previousSubmission = submissions + 1;
    }

    function previousBuffer(slot) {
        return slot.previous && slot.previousSubmission === submissions ? slot.previous : slot.buffer;
    }

    function newBuffer() {
        stats.geometryBuffers++;
        return { buffer: gl.createBuffer(), capacity: 0 };
    }

    function releaseBuffer(slot) {
        if (slot.previous) gl.deleteBuffer(slot.previous);
        gl.deleteBuffer(slot.buffer);
        stats.geometryBuffers--;
        stats.geometryBytes -= slot.capacity;
    }

    function releaseVao(group) {
        if (!group.vao) return;
        group.vertex.groups.delete(group);
        group.index.groups.delete(group);
        group.uv?.groups.delete(group);
        gl.deleteVertexArray(group.vao);
        group.vertex = group.index = group.vao = null;
        group.uv = undefined;
        stats.vertexArrays--;
    }

    // A VAO can keep a deleted mesh's buffers alive, including when its instance
    // group survives but has no active pass this frame. Detach those references too.
    function retire(vertexIds, vertexCount, indexIds, indexCount, groupIds, groupCount) {
        gl.bindVertexArray(null);
        const ids = runtime.localHeapViewI32();
        for (let i = 0; i < groupCount; i++) {
            const id = ids[(groupIds >>> 2) + i];
            releaseVao(instances[id]);
            releaseBuffer(instances[id]);
            instances[id] = null;
        }
        retireSlots(vertices, ids, vertexIds, vertexCount);
        retireSlots(indices, ids, indexIds, indexCount);
    }

    function retireSlots(slots, ids, pointer, count) {
        for (let i = 0; i < count; i++) {
            const id = ids[(pointer >>> 2) + i], slot = slots[id];
            for (const group of slot.groups) releaseVao(group);
            releaseBuffer(slot);
            slots[id] = null;
        }
    }

    function retireMaps(uvIds, uvCount, imageIds, imageCount, samplerIds, samplerCount) {
        gl.bindVertexArray(null);
        const ids = runtime.localHeapViewI32();
        retireSlots(uv1, ids, uvIds, uvCount);
        for (let i = 0; i < imageCount; i++) releaseImage(ids[(imageIds >>> 2) + i]);
        for (let i = 0; i < samplerCount; i++) {
            const id = ids[(samplerIds >>> 2) + i];
            gl.deleteSampler(samplers[id]);
            samplers[id] = null;
        }
    }

    function setVertices(id, data, bytes, dynamic, previous = false) {
        const vertex = vertices[id] ??= { ...newBuffer(), groups: new Set() };
        upload(gl.ARRAY_BUFFER, vertex, data, bytes, dynamic ? gl.DYNAMIC_DRAW : gl.STATIC_DRAW, previous);
    }

    function setIndices(id, data, count) {
        const index = indices[id] ??= { ...newBuffer(), groups: new Set() };
        // ELEMENT_ARRAY_BUFFER is VAO state. Do not edit a previous draw's bindings.
        gl.bindVertexArray(null);
        upload(gl.ELEMENT_ARRAY_BUFFER, index, data, count * 4, gl.STATIC_DRAW);
        index.count = count;
    }

    function setInstances(id, data, count, previous = false) {
        const group = instances[id] ??= newBuffer();
        upload(gl.ARRAY_BUFFER, group, data, count * 80, gl.DYNAMIC_DRAW, previous);
        group.count = count;
    }

    function setUv1(id, data, bytes) {
        const uv = uv1[id] ??= { ...newBuffer(), groups: new Set() };
        upload(gl.ARRAY_BUFFER, uv, data, bytes, gl.STATIC_DRAW);
    }

    // Hundreds of spatial batches can share a mesh. Keep a VAO per instance
    // slot so both passes can reuse all attribute pointers on subsequent frames.
    function bind(vertex, index, group, uv) {
        // Disabling an attribute alone retains the buffer through its VAO.
        if (group.uv && !uv) releaseVao(group);
        if (!group.vao) {
            group.vao = gl.createVertexArray();
            stats.vertexArrays++;
        }
        gl.bindVertexArray(group.vao);
        if (group.vertex === vertex && group.index === index && group.uv === uv) return;
        group.vertex?.groups.delete(group);
        group.index?.groups.delete(group);
        group.uv?.groups.delete(group);
        group.vertex = vertex;
        group.index = index;
        group.uv = uv;
        vertex.groups.add(group);
        index.groups.add(group);
        gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, index.buffer);
        gl.bindBuffer(gl.ARRAY_BUFFER, vertex.buffer);
        // Vertex: XYZ, normal, RGBA, UV. Instance: 4x4 model matrix, RGBA.
        for (let i = 0; i < 9; i++) gl.enableVertexAttribArray(i);
        gl.vertexAttribPointer(0, 3, gl.FLOAT, false, 48, 0);
        gl.vertexAttribPointer(1, 3, gl.FLOAT, false, 48, 12);
        gl.vertexAttribPointer(2, 4, gl.FLOAT, false, 48, 24);
        gl.vertexAttribPointer(3, 2, gl.FLOAT, false, 48, 40);
        gl.bindBuffer(gl.ARRAY_BUFFER, group.buffer);
        for (let j = 0; j < 5; j++) {
            gl.vertexAttribDivisor(j + 4, 1);
            gl.vertexAttribPointer(j + 4, 4, gl.FLOAT, false, 80, j * 16);
        }
        if (uv) {
            uv.groups.add(group);
            gl.bindBuffer(gl.ARRAY_BUFFER, uv.buffer);
            gl.enableVertexAttribArray(9);
            gl.vertexAttribPointer(9, 2, gl.FLOAT, false, 8, 0);
        }
    }

    // Keep the bits in sync with Mantis.Rendering.RenderPass.
    const COLOR = 1, SHADOW = 2, OVERLAY = 4, TRANSPARENT = 8, SOFT_SHIFT = 8;
    const identity = new Float32Array([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]);
    let frame = 0;
    function prepareShader(shader, data, matrix, lighting, pass, local, lightMatrix, cascades = 0) {
        gl.useProgram(shader.program);
        // Column-major GLSL reads System.Numerics row vectors transposed.
        if (pass === OVERLAY) gl.uniformMatrix4fv(shader.viewProjection, false, identity);
        else gl.uniformMatrix4fv(shader.viewProjection, false, data, matrix >>> 2, 16);
        if (lighting) {
            const p = lighting >>> 2;
            gl.uniformMatrix4fv(shader.lightViewProjection, false, data, lightMatrix, 16);
            gl.uniform4fv(shader.eyeTime, data, p + 16, 4);
            gl.uniform4fv(shader.sunExposure, data, p + 20, 4);
            gl.uniform4fv(shader.flash, data, p + 24, 4);
            gl.uniform4fv(shader.haze, data, p + 28, 4);
            // Opaque and transparent draws share the lighting header. Negative
            // intensity means no environment. Zero is a valid dark environment.
            if (pass !== SHADOW && shader.headerFrame !== frame && (local || shader.hasLightingHeader)) {
                shader.headerFrame = frame;
                shader.hasLightingHeader = !!local;
                gl.uniform1i(shader.localShadowMap, localAtlas ? 3 : 1);
                gl.uniform1i(shader.environmentMap, environment ? 4 : 0);
                if (local) gl.uniform4fv(shader.localLights, data, local >>> 2, MATRIX_OFFSET);
                else gl.uniform4f(shader.localLights, 0, -1, 0, 0);
                if (localAtlas) gl.uniformMatrix4fv(shader.localMatrices, false, data,
                    (local >>> 2) + MATRIX_OFFSET, FACES * SLOTS * 16);
            }
            if (pass !== SHADOW && shader.cascadeView && shader.cascadeFrame !== frame && (cascades || shader.hasCascades)) {
                shader.cascadeFrame = frame;
                shader.hasCascades = !!cascades;
                if (cascades) {
                    const c = cascades >>> 2;
                    gl.uniformMatrix4fv(shader.cascadeMatrices, false, data, c, 64);
                    gl.uniformMatrix4fv(shader.cameraInverse, false, data, c + 64, 16);
                    gl.uniformMatrix4fv(shader.cameraViewProjection, false, data, c + 80, 16);
                    const v = c + CASCADE_VECTORS;
                    gl.uniform4fv(shader.cascadeSplits, data, v, 4);
                    gl.uniform4fv(shader.cascadeTexels, data, v + 4, 4);
                    gl.uniform4fv(shader.cascadeDepths, data, v + 8, 4);
                    gl.uniform4fv(shader.cascadeView, data, v + 12, 4);
                    gl.uniform4fv(shader.cascadeSettings, data, v + 16, 4);
                } else gl.uniform4f(shader.cascadeView, 0, 0, 0, 0);
                gl.uniform1i(shader.sceneDepth, sceneDepth ? 11 : 1);
            }
            // Probes and reflection settings change once per frame. The flags change per pass.
            if (pass !== SHADOW && shader.reflectionData) {
                if (shader.reflectionFrame !== frame) {
                    shader.reflectionFrame = frame;
                    // Reflections march through the camera depth, also without cascades.
                    gl.uniform1i(shader.sceneDepth, sceneDepth ? 11 : 1);
                    if (reflectionBlock) {
                        const r = reflectionBlock >>> 2;
                        gl.uniformMatrix4fv(shader.reflectionMatrices, false, data, r, 64);
                        gl.uniform4fv(shader.reflectionData, data, r + 64, 48);
                    } else gl.uniform4fv(shader.reflectionData, new Float32Array([0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0]));
                }
                gl.uniform4f(shader.reflectionFlags, reflectionPass[0], reflectionPass[1], 0, 0);
            }
            // Cloud shadows follow the atmosphere. Zero thickness turns them off.
            if (pass !== SHADOW && shader.cloudLayer && shader.cloudFrame !== frame) {
                shader.cloudFrame = frame;
                if (fogData) {
                    gl.uniform4fv(shader.cloudLayer, data, (fogData >>> 2) + FOG_CLOUDS, 4);
                    gl.uniform4fv(shader.cloudMotion, data, (fogData >>> 2) + FOG_CLOUDS + 4, 4);
                } else gl.uniform4f(shader.cloudLayer, 0, 0, 0, 0);
            }
            // Weather follows Scene.Weather. Zeros leave surfaces dry and clear.
            if (pass !== SHADOW && shader.weatherData && shader.weatherFrame !== frame) {
                shader.weatherFrame = frame;
                if (weatherData) gl.uniform4fv(shader.weatherData, data, weatherData >>> 2, WEATHER_FLOATS);
                else gl.uniform4fv(shader.weatherData, NO_WEATHER);
            }
        }
    }

    // Match WeatherBuffer: four vectors, then two per shelter.
    const WEATHER_FLOATS = 80, NO_WEATHER = new Float32Array(WEATHER_FLOATS);
    let weatherData = 0;

    // Match AtmosphereBuffer: two matrices, then 32 vectors. The host fills in its step count.
    const FOG_CLOUDS = 56, FOG_STEPS = 50, FOG_LINEAR = 51;
    let fogData = 0, fog;
    function atmosphere(width, height, local, cascades) {
        if (!fog) {
            fog = pipeline(fogVertex, fogFragment);
            const at = name => gl.getUniformLocation(fog.program, name);
            gl.uniform1i(at('sceneDepth'), 11);
            gl.uniform1i(at('shadowMap'), 1);
            gl.uniform1i(at('localLightData'), 10);
            for (const name of ['localLights[0]', 'cascadeMatrices[0]', 'cascadeSplits', 'cascadeTexels',
                'cascadeDepths', 'cascadeView', 'fogMatrices[0]', 'fogData[0]', 'weatherData[0]'])
                fog[name.replace('[0]', '')] = at(name);
        }
        const data = runtime.localHeapViewF32(), f = fogData >>> 2;
        gl.useProgram(fog.program);
        if (local) gl.uniform4fv(fog.localLights, data, local >>> 2, MATRIX_OFFSET);
        else gl.uniform4f(fog.localLights, 0, -1, 0, 0);
        if (cascades) {
            const c = cascades >>> 2, v = c + CASCADE_VECTORS;
            gl.uniformMatrix4fv(fog.cascadeMatrices, false, data, c, 64);
            gl.uniform4fv(fog.cascadeSplits, data, v, 4);
            gl.uniform4fv(fog.cascadeTexels, data, v + 4, 4);
            gl.uniform4fv(fog.cascadeDepths, data, v + 8, 4);
            gl.uniform4fv(fog.cascadeView, data, v + 12, 4);
        } else gl.uniform4f(fog.cascadeView, 0, 0, 0, 0);
        gl.uniformMatrix4fv(fog.fogMatrices, false, data, f, 32);
        gl.uniform4fv(fog.fogData, data, f + 32, 128);
        if (weatherData) gl.uniform4fv(fog.weatherData, data, weatherData >>> 2, WEATHER_FLOATS);
        else gl.uniform4fv(fog.weatherData, NO_WEATHER);
        gl.bindFramebuffer(gl.FRAMEBUFFER, world ? world.multisample ?? world.framebuffer : null);
        gl.viewport(0, 0, width, height);
        gl.bindVertexArray(null);
        gl.disable(gl.DEPTH_TEST);
        // Scattered light plus the world times the transmittance. Alpha stays.
        gl.blendFuncSeparate(gl.ONE, gl.SRC_ALPHA, gl.ZERO, gl.ONE);
        try {
            gl.drawArrays(gl.TRIANGLES, 0, 3);
            stats.drawCalls++;
            meter?.draw(1);
        } finally {
            gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
            gl.enable(gl.DEPTH_TEST);
        }
    }

    // Prepared surface functions follow the engine template. Compile each on first use.
    const surfacePrograms = [];
    function setSurfaceShader(id, source, name) {
        const old = surfacePrograms[id];
        if (old?.program) gl.deleteProgram(old.program.program);
        if (old?.mapped) gl.deleteProgram(old.mapped.program);
        surfacePrograms[id] = { source, name, program: null, mapped: null };
    }
    function retireSurfaceShader(id) {
        const entry = surfacePrograms[id];
        if (entry?.program) gl.deleteProgram(entry.program.program);
        if (entry?.mapped) gl.deleteProgram(entry.mapped.program);
        delete surfacePrograms[id];
    }
    // A mesh with surface maps uses the mapped vertex stage and starts the function from its samples.
    function surfaceProgram(id, withMaps) {
        const entry = surfacePrograms[id];
        if (!entry) throw new Error(`Unknown surface shader ${id}.`);
        try {
            if (withMaps) entry.mapped ??= pipeline(mappedVertex, mappedCustomFragment + '\n' + entry.source, true, true);
            else entry.program ??= pipeline(customVertex, customFragment + '\n' + entry.source, true);
        }
        catch (e) { throw new Error(`Surface shader '${entry.name}' failed to compile. ${e.message}`); }
        return withMaps ? entry.mapped : entry.program;
    }

    // A camera depth pass draws the shadow casters of the color pass with the shadow programs.
    function drawPass(standard, matrix, draws, count, lighting, pass, materials, maps,
        local = 0, lightMatrix = lighting >>> 2, surfaces = 0, parameters = 0, cascades = 0, camera = false, exclude = -1,
        fogDepth = false, debug = 0) {
        const data = runtime.localHeapViewF32(), ids = runtime.localHeapViewI32();
        // A debug capture sends its view, then the Scene.Batches index of each packed draw.
        const view = debug ? ids[debug >>> 2] : 0;
        const start = draws >>> 2;
        const linear = stats.hdrStatus === 'active' ? 1 : 0;
        const ready = new Set();
        let shader, material = -1;
        // WebRenderer sends vertex, index, instance, surface and pass for each draw.
        for (let i = start; i < start + count; i += 5) {
            // With an atmosphere the camera depth holds every opaque surface, so fog stops at the ground.
            if (fogDepth ? !(ids[i + 4] & COLOR) : !(ids[i + 4] & pass) || camera && !(ids[i + 4] & COLOR)) continue;
            const surface = ids[i + 3];
            // Water, smoke and sky receive light without casting a shadow.
            if (pass === SHADOW && (surface === 5 || surface === 7 || surface === 2 && !fogDepth)) continue;
            // Keep submission order, including mixed transparent draws. Each
            // variant gets the camera and shadow projection once per pass.
            const textured = surface === 9 || surface === 11, drawIndex = (i - start) / 5;
            // A view never samples the texture it is drawing.
            if (textured && exclude >= 0 && samplesFeed(ids, (maps >>> 2) + drawIndex * 11 + 1, exclude)) continue;
            // Surface shaders replace the lit color program. Shadows use the shared depth program.
            const custom = (surface === 10 || surface === 11) && lighting && pass !== SHADOW;
            let variant = standard;
            if (custom) {
                variant = surfaceProgram(ids[(surfaces >>> 2) + drawIndex], textured);
            } else if (textured) {
                variant = pass === SHADOW ? (cutout ??= pipeline(cutoutVertex, cutoutFragment))
                    : (mapped ??= pipeline(mappedVertex, mappedFragment));
            }
            if (shader !== variant) {
                shader = variant;
                material = -1;
                if (ready.has(shader)) gl.useProgram(shader.program);
                else {
                    prepareShader(shader, data, matrix, lighting, pass, local, lightMatrix, cascades);
                    ready.add(shader);
                }
            }
            if (custom) gl.uniform4fv(shader.surfaceParameters, data, (parameters >>> 2) + drawIndex * 16, 16);
            if (view) {
                gl.uniform4f(shader.material, surface, linear, ids[(debug >>> 2) + 1 + drawIndex], view);
                material = -1;
            } else if (lighting && material !== surface) {
                gl.uniform4f(shader.material, surface, linear, 0, 0);
                material = surface;
            }
            // The free fourth transmission component carries the soft distance. Soft transparent draws carry
            // millimeters above the pass bits and read the main camera depth, so camera views draw them hard.
            const soft = pass === TRANSPARENT && exclude < 0 ? (ids[i + 4] >>> SOFT_SHIFT) / 1000 : 0;
            // PBR draws share the surface selector but not their parameters. Read
            // 20 floats per packed draw, including slots skipped by this pass.
            if (lighting && materials && (surface === 8 || textured || surface === 10)) {
                const p = (materials >>> 2) + drawIndex * 20;
                gl.uniform4fv(shader.pbrBase, data, p, 4);
                gl.uniform4fv(shader.pbrEmissionNormal, data, p + 4, 4);
                gl.uniform4fv(shader.pbrFactors, data, p + 8, 4);
                gl.uniform4fv(shader.pbrRegion, data, p + 12, 4);
                gl.uniform4fv(shader.pbrTransmission, data, p + 16, 4);
                // Packed materials leave the fourth component zero.
                if (soft) gl.uniform4f(shader.pbrTransmission, data[p + 16], data[p + 17], data[p + 18], soft);
                shader.softness = soft;
            } else if (lighting && (shader.softness ?? 0) !== soft) {
                gl.uniform4f(shader.pbrTransmission, 0, 0, 0, soft);
                shader.softness = soft;
            }
            let uv;
            if (textured) {
                const binding = (maps >>> 2) + drawIndex * 11;
                uv = uv1[ids[binding]];
                bindMaps(ids, binding + 1, pass === SHADOW);
            }
            const vertex = vertices[ids[i]], index = indices[ids[i + 1]], group = instances[ids[i + 2]];
            bind(vertex, index, group, uv);
            gl.drawElementsInstanced(gl.TRIANGLES, index.count, gl.UNSIGNED_INT, 0, group.count);
            stats.drawCalls++;
            meter?.draw(Math.floor(index.count / 3) * group.count);
        }
    }

    // Matches RenderGraph.DepthCoversOpaque: soft transparent draws need every opaque surface in the camera depth.
    function softDraws(draws, count) {
        const ids = runtime.localHeapViewI32(), start = draws >>> 2;
        for (let i = start; i < start + count; i += 5)
            if ((ids[i + 4] & TRANSPARENT) && ids[i + 4] >>> SOFT_SHIFT) return true;
        return false;
    }

    function samplesFeed(ids, offset, feed) {
        for (let j = 0; j < 5; j++)
            if (ids[offset + 2 * j] === -2 - feed) return true;
        return false;
    }

    // Prepared screen functions follow the engine's post template. Compile each on first use.
    const screenPrograms = [];
    function setScreenShader(id, source, name) {
        const old = screenPrograms[id];
        if (old?.program) gl.deleteProgram(old.program.program);
        screenPrograms[id] = { source, name, program: null };
    }
    function retireScreenShader(id) {
        const entry = screenPrograms[id];
        if (entry?.program) gl.deleteProgram(entry.program.program);
        delete screenPrograms[id];
    }
    function postProgram(fragmentSource) {
        const program = pipeline(postVertex, fragmentSource);
        gl.uniform1i(gl.getUniformLocation(program.program, 'sceneColor'), 2);
        program.tint = gl.getUniformLocation(program.program, 'postTint');
        program.lens = gl.getUniformLocation(program.program, 'postLens');
        program.glow = gl.getUniformLocation(program.program, 'postGlow');
        program.grade = gl.getUniformLocation(program.program, 'postGrade[0]');
        gl.uniform1i(gl.getUniformLocation(program.program, 'bloomColor'), BLOOM_SOURCE);
        gl.uniform1i(gl.getUniformLocation(program.program, 'exposureMap'), EXPOSURE_UNIT);
        program.parameters = gl.getUniformLocation(program.program, 'screenParameters[0]');
        program.frame = gl.getUniformLocation(program.program, 'screenFrame');
        return program;
    }
    function screenProgram(id) {
        const entry = screenPrograms[id];
        if (!entry) throw new Error(`Unknown screen shader ${id}.`);
        try { entry.program ??= postProgram(screenFragment + '\n' + entry.source); }
        catch (e) { throw new Error(`Screen shader '${entry.name}' failed to compile. ${e.message}`); }
        return entry.program;
    }

    // Grade the source target into the canvas or a view texture. The lens holds four floats.
    // A screen slot holds a program ID or -1, Lens.Time, two unused floats and eight vec4 parameters.
    const SCREEN_FLOATS = 36;
    const NEUTRAL_GRADE = new Float32Array(16);
    function postProcess(tint, width, height, exposure, lens, source = world, destination = null, bloom = null,
        screen = 0, temporalBlock = 0, reset = false, effectBlock = 0) {
        post ??= postProgram(postFragment);
        const data = runtime.localHeapViewF32(), s = screen >>> 2;
        const program = screen && data[s] >= 0 ? screenProgram(data[s]) : post;
        if (source.multisample) {
            gl.bindFramebuffer(gl.READ_FRAMEBUFFER, source.multisample);
            gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, source.framebuffer);
            gl.blitFramebuffer(0, 0, width, height, 0, 0, width, height, gl.COLOR_BUFFER_BIT, gl.NEAREST);
        }
        keepReflectionHistory(source, width, height);
        gl.bindVertexArray(null);
        gl.disable(gl.DEPTH_TEST);
        gl.disable(gl.BLEND);
        if (temporalBlock && temporal?.history.length) {
            source = resolveTemporal(source, width, height, exposure, temporalBlock, reset);
            stats.effects.push('temporal');
        }
        const active = stats.hdrStatus === 'active';
        const effect = destination === null && active ? drawEffects(effectBlock, source) : { source, exposure: null };
        source = effect.source;
        gl.activeTexture(gl.TEXTURE0 + EXPOSURE_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, effect.exposure?.map ?? null);
        gl.activeTexture(gl.TEXTURE0);
        const glow = bloom && active ? drawBloom(bloom, exposure, source, effect.exposure) : null;
        if (glow) stats.effects.push('bloom');
        const heap = runtime.localHeapViewF32(), g = effectBlock >>> 2;
        const graded = destination === null && active && !!effectBlock && heap[g + 11] > .5;
        if (graded) stats.effects.push('grading');
        if (!glow && bloomTargets) {
            // Never leave a chain texture where a later pass could write it.
            gl.activeTexture(gl.TEXTURE0 + BLOOM_SOURCE);
            gl.bindTexture(gl.TEXTURE_2D, null);
        }
        gl.bindFramebuffer(gl.FRAMEBUFFER, destination);
        gl.viewport(0, 0, width, height);
        gl.activeTexture(gl.TEXTURE2);
        gl.bindTexture(gl.TEXTURE_2D, source.map);
        gl.activeTexture(gl.TEXTURE0);
        try {
            gl.useProgram(program.program);
            const offset = tint >>> 2;
            gl.uniform4f(program.tint, data[offset], data[offset + 1], data[offset + 2],
                stats.hdrStatus === 'active' ? exposure : 0);
            gl.uniform4f(program.lens, ...lens);
            gl.uniform4f(program.glow, glow ? bloom[3] : 0, effect.exposure ? 1 : 0, 0, 0);
            if (graded) gl.uniform4fv(program.grade, heap, g, 16);
            else gl.uniform4fv(program.grade, NEUTRAL_GRADE);
            if (program !== post) {
                gl.uniform4fv(program.parameters, data, s + 4, 32);
                gl.uniform4f(program.frame, data[s + 1], 0, 0, 0);
            }
            gl.drawArrays(gl.TRIANGLES, 0, 3);
            stats.drawCalls++;
            meter?.draw(1);
        } finally {
            gl.activeTexture(gl.TEXTURE0 + EXPOSURE_UNIT);
            gl.bindTexture(gl.TEXTURE_2D, null);
            gl.activeTexture(gl.TEXTURE0);
            gl.enable(gl.BLEND);
            gl.enable(gl.DEPTH_TEST);
        }
    }

    // RenderPlan.PackedStages is ordered low nibble first. Stage IDs are
    // distinct from the per-batch RenderPass bits used inside drawPass.
    // Draw each camera view's world at its texture size, then grade it into the texture.
    // WebRenderer packs 68 floats per view: lighting with the view's eye, camera, clear
    // color, tint, lens, the render texture slot, width and height, then the int offsets
    // of the view's light header and cluster texels in viewLights, their row count, and
    // the offset of the view's cascades, whose splits follow the view's eye.
    function renderViews(views, viewCount, alpha, draws, count, materials, maps, local, surfaces, parameters, exposure,
        viewLights, mainTexels, mainRows, cascades, screens = 0) {
        lit ??= pipeline(litVertex, litFragment);
        for (let v = 0; v < viewCount; v++) {
            const base = views + v * VIEW_BYTES, data = runtime.localHeapViewF32(), p = base >>> 2;
            const id = data[p + 60], width = data[p + 61], height = data[p + 62], feed = feeds[id];
            const camera = base + 128, ints = runtime.localHeapViewI32();
            // Clusters follow the camera. A new header frame makes every program reload it.
            setLocalLights(viewLights + 4 * ints[p + 65], ints[p + 66]);
            const viewLocal = local ? viewLights + 4 * ints[p + 64] : 0;
            const viewCascades = cascades ? viewLights + 4 * ints[p + 67] : 0;
            frame++;
            gl.bindFramebuffer(gl.FRAMEBUFFER, feed.world.multisample ?? feed.world.framebuffer);
            gl.viewport(0, 0, width, height);
            gl.clearColor(data[p + 48], data[p + 49], data[p + 50], data[p + 51]);
            gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
            drawPass(lit, camera, draws, count, base, COLOR, materials, maps, viewLocal, p, surfaces, parameters,
                viewCascades, false, id);
            if (alpha) {
                gl.depthMask(false);
                try {
                    drawPass(lit, camera, draws, count, base, TRANSPARENT, materials, maps, viewLocal, p,
                        surfaces, parameters, viewCascades, false, id);
                } finally { gl.depthMask(true); }
            }
            postProcess(base + 208, width, height, exposure,
                [data[p + 56], data[p + 57], data[p + 58], 1], feed.world, feed.framebuffer,
                null, screens && screens + (v + 1) * SCREEN_FLOATS * 4);
        }
        setLocalLights(mainTexels, mainRows);
        frame++;
    }

    // Allocate world attachments before the frame is recorded. Keep them across frames
    // until the HDR mode changes or the texture retires.
    const VIEW_BYTES = 68 * 4;
    function prepareViews(views, viewCount) {
        const hdr = stats.hdrStatus === 'active', data = runtime.localHeapViewF32();
        for (let v = 0; v < viewCount; v++) {
            const p = (views + v * VIEW_BYTES >>> 2), feed = feeds[data[p + 60]];
            if (feed.world && feed.world.hdrRequested !== hdr) {
                release(feed.world);
                feed.world = null;
            }
            if (!feed.world) {
                feed.world = offscreen(data[p + 61], data[p + 62], hdr);
                feed.world.hdrRequested = hdr;
            }
        }
        let count = 0;
        for (const feed of feeds) if (feed) count += 1 + (feed.world ? feed.world.multisample ? 3 : 2 : 0);
        stats.targetCount += count;
    }

    function submit(matrix, color, draws, count, lighting, stages, tint, materials, exposure = 0,
        local = 0, tiles = 0, localShadowFaces = 0, maps = 0, surfaces = 0, parameters = 0,
        cascades = 0, cascadeCount = 0, cascadeResolution = 0, localShadowsDropped = 0,
        lens = 0, views = 0, viewCount = 0, viewLights = 0, mainTexels = 0, mainRows = 0, refract = 0, fogBuffer = 0, bloom = 0,
        screens = 0, temporalBlock = 0, previousIds = 0, weather = 0, debug = 0, effectBlock = 0, reflections = 0) {
        frame++;
        submissions++;
        fogData = fogBuffer;
        weatherData = weather;
        stats.atmosphereSteps = 0;
        stats.drawCalls = 0;
        stats.localShadowsDropped = localShadowsDropped;
        const width = gl.drawingBufferWidth, height = gl.drawingBufferHeight;
        // Nine stages need more than 32 bits, so read the packed stages without bitwise operators.
        const order = [];
        for (let s = stages; s > 0; s = Math.floor(s / 16)) order.push(s % 16);
        const depthPass = order.includes(6) || order.includes(8) || order.includes(10), alpha = order.includes(3);
        const view = debug ? runtime.localHeapViewI32()[debug >>> 2] : 0;
        // Depth of field needs every opaque surface in the camera depth, like the atmosphere.
        const focusDepth = !!effectBlock && runtime.localHeapViewF32()[(effectBlock >>> 2) + 27] > .5;
        targets(lighting, tint, width, height, exposure > 0, localShadowFaces, cascadeCount, cascadeResolution, depthPass,
            !!refract, !!view);
        // Overdraw adds one step per fragment that passes the depth test. Alpha keeps the cleared value.
        if (view === DEBUG_OVERDRAW) gl.blendFuncSeparate(gl.ONE, gl.ONE, gl.ZERO, gl.ONE);
        try {
            prepareViews(views, viewCount);
            prepareBloom(!!bloom && !!tint && stats.hdrStatus === 'active', width, height);
            const antialias = !!temporalBlock && runtime.localHeapViewF32()[(temporalBlock >>> 2) + 38] > .5;
            const motion = prepareTemporal(!!temporalBlock && !!world, width, height, world?.colorFormat, antialias);
            if (!motion) temporalBlock = 0;
            stats.temporalStatus = !antialias ? 'off' : motion ? 'active' : 'fallback';
            stats.temporalBytes = temporal ? temporal.bytes : 0;
            if (temporal) stats.targetCount += 1 + temporal.motions.length + temporal.history.length;
            prepareEffects(effectBlock, width, height, sceneDepth, motion);
            stats.effects = [];
            stats.effectBytes = effects ? effects.bytes : 0;
            if (effects) stats.targetCount += effects.targets.length;
            const reset = !!temporalBlock && runtime.localHeapViewF32()[(temporalBlock >>> 2) + 37] > .5;
            if (bloomTargets) stats.targetCount += bloomTargets.down.length + bloomTargets.up.length;
            prepareReflections(lighting ? reflections : 0, order.includes(10), width, height);
            reflectionPass = [0, 0];
            stats.bloomLevels = bloomTargets ? bloomTargets.down.length : 0;
            stats.bloomBytes = bloomTargets ? bloomTargets.bytes : 0;
            const data = runtime.localHeapViewF32(), p = color >>> 2;
            if (fogData) {
                // Fill in the step count for this quality unless the scene chose one, like NativeHost.
                const f = fogData >>> 2;
                if (!data[f + FOG_STEPS]) data[f + FOG_STEPS] = quality === 'review' ? 12 : quality === 'cinematic' ? 48 : 24;
                data[f + FOG_LINEAR] = stats.hdrStatus === 'active' ? 1 : 0;
                stats.atmosphereSteps = data[f + FOG_STEPS];
            }
            meter?.recordFrame(stats, data, matrix, width, height, light, world, localAtlas, sceneDepth, refraction);
            for (const stage of order) {
                switch (stage) {
                    case 1: // Shadow
                        shadow ??= pipeline(shadowVertex, shadowFragment);
                        meter?.beginPass('shadow', light.size);
                        gl.bindFramebuffer(gl.FRAMEBUFFER, light.framebuffer);
                        gl.viewport(0, 0, light.width, light.height);
                        gl.clear(gl.DEPTH_BUFFER_BIT);
                        if (!cascadeCount) drawPass(shadow, matrix, draws, count, lighting, SHADOW, materials, maps);
                        for (let i = 0; i < cascadeCount; i++) {
                            meter?.beginCascade();
                            gl.viewport(i * cascadeResolution, 0, cascadeResolution, cascadeResolution);
                            drawPass(shadow, matrix, draws, count, lighting, SHADOW, materials, maps, 0, (cascades >>> 2) + i * 16);
                            meter?.endCascade();
                        }
                        if (localAtlas) {
                            // Clear the atlas once. WebGL places slot zero in the bottom row.
                            gl.bindFramebuffer(gl.FRAMEBUFFER, localAtlas.framebuffer);
                            gl.clear(gl.DEPTH_BUFFER_BIT);
                            const ids = runtime.localHeapViewI32(), size = localAtlas.size;
                            for (let i = 0; i < localShadowFaces; i++) {
                                const tile = ids[(tiles >>> 2) + i];
                                gl.viewport((tile % FACES) * size, Math.floor(tile / FACES) * size, size, size);
                                drawPass(shadow, matrix, draws, count, lighting, SHADOW, materials, maps, 0,
                                    (local >>> 2) + MATRIX_OFFSET + tile * 16);
                            }
                        }
                        break;
                    case 2: // Opaque, including the original color batches
                        if (lighting) lit ??= pipeline(litVertex, litFragment);
                        else basic ??= pipeline(vertex, fragment);
                        meter?.beginPass('color');
                        gl.bindFramebuffer(gl.FRAMEBUFFER, world ? world.multisample ?? world.framebuffer : null);
                        gl.viewport(0, 0, width, height);
                        gl.clearColor(data[p], data[p + 1], data[p + 2], data[p + 3]);
                        gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
                        // Only the main opaque pass reads occlusion. It and the glass trace reflections.
                        reflectionPass = [occlusion ? 1 : 0, tracing() ? 1 : 0];
                        drawPass(lighting ? lit : basic, matrix, draws, count, lighting, COLOR, materials, maps, local,
                            lighting >>> 2, surfaces, parameters, cascades, false, -1, false, debug);
                        reflectionPass = [0, 0];
                        if (refraction) copyOpaque(width, height);
                        break;
                    case 3: // Preserve opaque depth and batch order, without writing depth.
                        meter?.beginPass('transparent');
                        gl.depthMask(false);
                        reflectionPass = [0, tracing() ? 1 : 0];
                        try {
                            drawPass(lighting ? lit : basic, matrix, draws, count, lighting, TRANSPARENT, materials, maps, local,
                                lighting >>> 2, surfaces, parameters, cascades, false, -1, false, debug);
                        }
                        finally {
                            gl.depthMask(true);
                            reflectionPass = [0, 0];
                        }
                        break;
                    case 4: {
                        meter?.beginPass('postProcess');
                        if (view === DEBUG_OVERDRAW) gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
                        const l = lens >>> 2;
                        const b = bloom >>> 2;
                        // A motion capture shows the encoded vectors instead of resolving the history.
                        if (view === DEBUG_MOTION) showMotion(width, height);
                        postProcess(tint, width, height, exposure, lens ? [data[l], data[l + 1], data[l + 2], 0] : [1, 0, 0, 0],
                            world, null, bloom ? data.slice(b, b + 4) : null, screens,
                            view === DEBUG_MOTION ? 0 : temporalBlock, reset, effectBlock);
                        break;
                    }
                    case 5: // HUD with a fresh depth buffer. Debug captures inspect the world only.
                        if (view) break;
                        basic ??= pipeline(vertex, fragment);
                        meter?.beginPass('overlay');
                        gl.clear(gl.DEPTH_BUFFER_BIT);
                        drawPass(basic, matrix, draws, count, 0, OVERLAY, 0, 0);
                        break;
                    case 6: // Camera depth of shadow casters for contact shadows, or of all opaque surfaces for fog
                        shadow ??= pipeline(shadowVertex, shadowFragment);
                        meter?.beginPass('depth');
                        swapSceneDepth();
                        gl.bindFramebuffer(gl.FRAMEBUFFER, sceneDepth.framebuffer);
                        gl.viewport(0, 0, width, height);
                        gl.clear(gl.DEPTH_BUFFER_BIT);
                        drawPass(shadow, matrix, draws, count, lighting, SHADOW, materials, maps, 0, matrix >>> 2,
                            0, 0, 0, true, -1, !!fogData || focusDepth || !!occlusion || !!reflection || softDraws(draws, count));
                        break;
                    case 7: // Views, after the shared shadow maps and before the world samples them
                        meter?.beginPass('views');
                        renderViews(views, viewCount, alpha, draws, count, materials, maps, local, surfaces, parameters, exposure,
                            viewLights, mainTexels, mainRows, cascades, screens);
                        break;
                    case 8: // Atmosphere over the world, after transparent draws and before grading
                        meter?.beginPass('atmosphere');
                        atmosphere(width, height, local, cascades);
                        break;
                    case 9: // Motion vectors for temporal anti-aliasing. The post stage blends the history.
                        meter?.beginPass('motion');
                        if (temporalBlock) drawMotion(draws, count, materials, maps, temporalBlock, previousIds);
                        break;
                    case 10: // Ambient occlusion from the camera depth, before the opaque pass reads it
                        meter?.beginPass('occlusion');
                        drawOcclusion(width, height);
                        break;
                    default:
                        throw new Error('Unknown render stage.');
                }
                meter?.endPass();
            }
        } finally {
            if (view === DEBUG_OVERDRAW) gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
        }
    }

    // Replace the single-sample debug world with this frame's motion vectors, encoded like
    // RenderDebug.EncodeMotion. Both images keep WebGL's bottom row first.
    function showMotion(width, height) {
        const motion = readMotion(), pixels = new Uint8Array(width * height * 4);
        const step = value => Math.min(255, Math.max(0, Math.round(value)));
        if (motion && temporal.width === width && temporal.height === height) {
            for (let i = 0; i < pixels.length; i += 4) {
                pixels[i] = step(128 + motion[i] * width * .5 * MOTION_STEPS);
                pixels[i + 1] = step(128 - motion[i + 1] * height * .5 * MOTION_STEPS);
                pixels[i + 2] = step(motion[i + 3] * 255);
                pixels[i + 3] = 255;
            }
        }
        gl.activeTexture(gl.TEXTURE0 + DEBUG_UNIT);
        gl.bindTexture(gl.TEXTURE_2D, world.map);
        gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, width, height, gl.RGBA, gl.UNSIGNED_BYTE, pixels);
        gl.bindTexture(gl.TEXTURE_2D, null);
        gl.activeTexture(gl.TEXTURE0);
    }
    runtime.setModuleImports('renderer', {
        setTexture, setEnvironment, setLocalLights, setLocalLightStats, setVertices, setIndices, setInstances, retire, submit,
        setUv1, setMaterialTexture, setMaterialSampler, addMips, retireMaps, setSurfaceShader, retireSurfaceShader,
        setScreenShader, retireScreenShader,
        canvasWidth: () => gl.drawingBufferWidth, canvasHeight: () => gl.drawingBufferHeight,
        // The last world target; a reset frame is unjittered, so the first frame needs no answer.
        worldMultisampled: () => (world ? world.samples : screenSamples) > 1,
        textureFormats, setPreparedTexture,
        setRenderTexture, retireRenderTextures,
        beginSubmission: () => meter?.beginSubmission(stats.uploadedBytes)
    });
    return stats;
}

// One measurement owns all queries for its frame. Never attach delayed GPU
// results to a newer CPU frame, even if a paused view redraws the same tick.
export function createProfiler(gl, driver, preset, samples, output = window) {
    const ext = gl.getExtension('EXT_disjoint_timer_query_webgl2');
    const pending = [];
    let pollId = null, serial = 0, tick = 0, simulationMs = 0;
    let current, pass, passStart, drawing, submission;
    output.mantisGpuProfile = null;

    function release(frame, status) {
        frame.data.gpuStatus = status;
        for (const { query } of frame.queries) gl.deleteQuery(query);
    }

    function discard(status) {
        if (pollId !== null) cancelAnimationFrame(pollId);
        pollId = null;
        for (const frame of pending) release(frame, status);
        pending.length = 0;
        output.mantisGpuProfile = null;
    }

    function schedule() {
        if (pollId === null && pending.length) pollId = requestAnimationFrame(poll);
    }

    function poll() {
        pollId = null;
        if (gl.isContextLost()) return discard('context-lost');
        // Checking availability never waits for completion. A disjoint event
        // invalidates every outstanding interval, including any just completed.
        for (const frame of pending)
            frame.ready = frame.queries.every(({ query }) => gl.getQueryParameter(query, gl.QUERY_RESULT_AVAILABLE));
        if (gl.getParameter(ext.GPU_DISJOINT_EXT)) return discard('disjoint');
        for (let i = pending.length - 1; i >= 0; i--) {
            const frame = pending[i];
            if (!frame.ready && ++frame.polls < 180) continue;
            pending.splice(i, 1);
            if (!frame.ready) {
                release(frame, 'timeout');
                continue;
            }
            const ns = frame.queries.map(({ query }) => gl.getQueryParameter(query, gl.QUERY_RESULT));
            if (ns.some(n => !Number.isFinite(n) || n < 0)) {
                release(frame, 'invalid');
                continue;
            }
            frame.queries.forEach(({ pass }, j) => { pass.gpuMs = ns[j] / 1e6; });
            release(frame, 'ready');
            if (!output.mantisGpuProfile || output.mantisGpuProfile.frame < frame.data.frame)
                output.mantisGpuProfile = frame.data;
        }
        schedule(); // Paused games may never submit another frame.
    }

    function beginSubmission(uploadedBytes = 0) {
        if (!current) return;
        submission = performance.now();
        current.data.sceneMs = submission - drawing;
        current.uploadStart = uploadedBytes;
    }

    function recordFrame(stats, heap, matrix, width, height, light, world, localAtlas, sceneDepth, refraction) {
        if (!current) return;
        const data = current.data, offset = matrix >>> 2;
        data.width = width;
        data.height = height;
        // Snapshot before the synchronous WebRenderer call unpins the matrix.
        data.viewProjection = Array.from(heap.subarray(offset, offset + 16));
        data.uploadedBytes = stats.uploadedBytes - current.uploadStart;
        data.geometryBytes = stats.geometryBytes;
        data.quality.samples = world?.samples ?? samples;
        data.targetCount = stats.targetCount;
        data.localShadowFaces = stats.localShadowFaces ?? 0;
        data.localShadowsDropped = stats.localShadowsDropped ?? 0;
        data.shadowCascades = stats.shadowCascades ?? 0;
        const lights = stats.localLights;
        data.localLights = lights ? { ...lights, bytes: stats.localLightBytes ?? 0 } : null;
        data.atmosphereSteps = stats.atmosphereSteps ?? 0;
        data.hdrStatus = stats.hdrStatus;
        data.hdrReason = stats.hdrReason;
        data.worldFormat = stats.worldFormat;
        data.bloomLevels = stats.bloomLevels ?? 0;
        data.temporalStatus = stats.temporalStatus ?? 'off';
        data.occlusionStatus = stats.occlusionStatus ?? 'off';
        data.reflectionStatus = stats.reflectionStatus ?? 'off';
        data.reflectionProbes = stats.reflectionProbes ?? 0;
        data.reflectionSteps = stats.reflectionSteps ?? 0;
        data.occlusionSamples = stats.occlusionSamples ?? 0;
        // Filled while the frame records. The array is replaced on the next frame.
        data.effects = stats.effects ?? [];
        // Estimate D24 as a 4-byte storage slot like RGBA8. Exclude the default
        // framebuffer. MSAA uses a separate single-sample color resolve texture.
        let targetBytes = light ? 4 * light.width * light.height : 0;
        if (localAtlas) targetBytes += 4 * localAtlas.width * localAtlas.height;
        if (sceneDepth) targetBytes += 4 * sceneDepth.width * sceneDepth.height;
        if (refraction) targetBytes += (refraction.colorFormat === gl.RGBA16F ? 8 : 4) * refraction.width * refraction.height;
        targetBytes += stats.bloomBytes ?? 0;
        targetBytes += stats.temporalBytes ?? 0;
        targetBytes += stats.reflectionBytes ?? 0;
        targetBytes += stats.effectBytes ?? 0;
        if (world) {
            const colorBytes = stats.worldFormat === 'rgba16f' ? 8 : 4;
            targetBytes += width * height * ((colorBytes + 4) * world.samples + (world.multisample ? colorBytes : 0));
        }
        data.textures = { atlasBytes: stats.atlasBytes, environmentBytes: stats.environmentBytes ?? 0,
            materialBytes: stats.materialBytes ?? 0, targetBytes, targetCount: stats.targetCount,
            renderTextures: stats.renderTextures ?? 0, renderTextureBytes: stats.viewBytes ?? 0 };
    }

    function beginPass(name, shadowSize) {
        if (!current) return;
        current.data.stages.push(name === 'color' ? 'opaque' : name === 'overlay' ? 'hud' : name);
        if (name === 'shadow') current.data.quality.shadowSize = shadowSize;
        pass = current.data.passes[name] = { cpuMs: 0, gpuMs: null, drawCalls: 0, triangles: 0 };
        if (current.data.gpuStatus === 'pending') {
            const query = gl.createQuery();
            if (query) {
                current.queries.push({ pass, query });
                gl.beginQuery(ext.TIME_ELAPSED_EXT, query);
            } else current.data.gpuStatus = 'invalid';
        }
        passStart = performance.now();
    }

    // Per-cascade submissions inside the shadow pass, in atlas order.
    let cascadeStart;
    function beginCascade() {
        if (!pass) return;
        pass.cascades ??= [];
        cascadeStart = { drawCalls: pass.drawCalls, triangles: pass.triangles };
    }
    function endCascade() {
        if (!pass) return;
        pass.cascades.push({ drawCalls: pass.drawCalls - cascadeStart.drawCalls,
            triangles: pass.triangles - cascadeStart.triangles });
    }

    function draw(triangles) {
        if (!pass) return;
        pass.drawCalls++;
        pass.triangles += triangles;
    }

    function endPass() {
        if (!current) return;
        pass.cpuMs = performance.now() - passStart;
        if (current.data.gpuStatus === 'pending') gl.endQuery(ext.TIME_ELAPSED_EXT);
        current.data.drawCalls += pass.drawCalls;
        current.data.triangles += pass.triangles;
        pass = null;
    }

    function instrument(host) {
        // The .NET exports are read-only. Decorate only the simulation entry
        // points and Draw. Do not charge startup or trace validation to a tick.
        const game = Object.create(host);
        for (const name of ['Seek', 'Advance', 'AdvanceCommands', 'Animate']) {
            if (!host[name]) continue;
            Object.defineProperty(game, name, { value(...args) {
                const start = performance.now();
                tick = host[name](...args);
                simulationMs += performance.now() - start;
                return tick;
            } });
        }
        Object.defineProperty(game, 'Draw', { value(...args) {
            // Bound outstanding work to eight frames (at most 40 queries).
            if (pending.length === 8) release(pending.shift(), 'backlog');
            const data = {
                frame: ++serial, tick, quality: { preset, shadowSize: 0, samples }, driver,
                simulationMs, sceneMs: null, submissionMs: null,
                targetCount: 0, stages: [], drawCalls: 0, triangles: 0,
                passes: { shadow: null, views: null, color: null, transparent: null, postProcess: null, overlay: null },
                gpuStatus: ext ? 'pending' : 'unavailable'
            };
            simulationMs = 0;
            current = { data, queries: [], polls: 0, uploadStart: 0 };
            drawing = performance.now();
            try {
                host.Draw(...args);
                data.submissionMs = performance.now() - submission;
                if (data.gpuStatus === 'pending') pending.push(current);
                else release(current, data.gpuStatus);
                output.mantisProfile = data;
            } catch (error) {
                if (pass) endPass();
                release(current, 'invalid');
                throw error;
            } finally {
                current = null;
            }
            schedule();
        } });
        return game;
    }

    return { instrument, beginSubmission, recordFrame, beginPass, beginCascade, endCascade, draw, endPass, discard };
}
