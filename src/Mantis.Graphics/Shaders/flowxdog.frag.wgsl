// Adapted from https://vgpu.sh/primitives/flow-xdog-lines and anisotropic-kuwahara
// (MIT, see Mantis.Rendering/vgpu-LICENSE.txt). All five passes share the Effect block.
struct Effect {
    mode: vec4f,
    kernels: vec4f,
    tone: vec4f,
}
@group(3) @binding(0) var<uniform> effect: Effect;
@group(2) @binding(0) var src: texture_2d<f32>;
@group(2) @binding(1) var linearSampler: sampler;
// The tangent field in pass 3, the graded picture in pass 4.
@group(2) @binding(2) var aux: texture_2d<f32>;

fn read(p: vec2i) -> vec3f {
    return textureLoad(src, clamp(p, vec2i(0), vec2i(textureDimensions(src)) - 1), 0).rgb;
}

fn tensor(p: vec2i) -> vec3f {
    let nw = read(p + vec2i(-1, -1));
    let ne = read(p + vec2i(1, -1));
    let sw = read(p + vec2i(-1, 1));
    let se = read(p + vec2i(1, 1));
    // Scale the Sobel gradients so weak edges survive RGBA16F storage.
    let x = 4.0 * (ne - nw + se - sw + 2.0 * (read(p + vec2i(1, 0)) - read(p - vec2i(1, 0))));
    let y = 4.0 * (sw - nw + se - ne + 2.0 * (read(p + vec2i(0, 1)) - read(p - vec2i(0, 1))));
    return vec3f(dot(x,x), dot(y,y), dot(x,y));
}

fn smoothTensor(p: vec2i, axis: vec2i) -> vec3f {
    var sum = vec4f(0);
    for (var i = -6; i <= 6; i++) {
        sum += vec4f(read(p + i * axis), 1) * exp(-f32(i * i) / 8.0);
    }
    return sum.xyz / sum.w;
}

// Choose the longer of two equivalent eigenvectors, including on horizontal and vertical edges.
fn tangent(t: vec3f) -> vec2f {
    let d = t.x - t.y;
    let b = 2.0 * t.z;
    let gap = length(vec2f(d, b));
    if (gap == 0.0) { return vec2f(1, 0); }
    return normalize(select(vec2f(gap - d, -b), vec2f(-b, gap + d), d >= 0.0));
}

fn across(pos: vec2f, texel: vec2f, t: vec2f) -> f32 {
    let normal = vec2f(-t.y, t.x);
    let widths = effect.kernels.x * vec2f(1, effect.kernels.y);
    let radius = i32(ceil(2.0 * widths.y)) - 1;
    var total = vec2f(0);
    var mass = vec2f(0);
    for (var i = -radius; i <= radius; i++) {
        let rgb = textureSampleLevel(src, linearSampler, (pos + f32(i) * normal) * texel, 0.0).rgb;
        let z = f32(i) / widths;
        let w = select(vec2f(0), exp(-0.5 * z * z), abs(z) < vec2f(2));
        total += w * dot(rgb, vec3f(0.2126, 0.7152, 0.0722));
        mass += w;
    }
    let g = total / mass;
    return g.x + effect.kernels.z * (g.x - g.y);
}

fn along(pos: vec2f, texel: vec2f) -> vec4f {
    let last = vec2i(textureDimensions(src)) - 1;
    let center = textureLoad(src, vec2i(pos), 0);
    let sigma = effect.kernels.w;
    var total = center.r;
    var mass = 1.0;
    for (var side = -1; side <= 1; side += 2) {
        var direction = f32(side) * center.yz;
        var point = pos;
        for (var i = 1; f32(i) < 2.0 * sigma; i++) {
            point += direction;
            let z = f32(i) / sigma;
            let w = exp(-0.5 * z * z);
            total += w * textureSampleLevel(src, linearSampler, point * texel, 0.0).r;
            mass += w;
            // Eigenvector signs are arbitrary. Keep walking in the same direction at sign seams.
            let next = textureLoad(src, clamp(vec2i(point), vec2i(0), last), 0).yz;
            direction = select(next, -next, dot(direction, next) < 0.0);
        }
    }
    let value = total / mass;
    let grey = 1.0 + tanh(effect.tone.y * min(value - effect.tone.x, 0.0));
    let color = textureLoad(aux, vec2i(pos), 0);
    let paper = select(vec3f(1), color.rgb, effect.tone.w > 0.0);
    return vec4f(mix(color.rgb, paper * grey, effect.tone.z), color.a);
}

@fragment fn main(@builtin(position) pos: vec4f) -> @location(0) vec4f {
    let p = vec2i(pos.xy);
    let texel = 1.0 / vec2f(textureDimensions(src));
    switch i32(effect.mode.x) {
        case 0: { return vec4f(tensor(p), 1); }
        case 1: { return vec4f(smoothTensor(p, vec2i(1, 0)), 1); }
        case 2: { return vec4f(tangent(smoothTensor(p, vec2i(0, 1))), 0, 1); }
        case 3: {
            let t = textureLoad(aux, p, 0).xy;
            return vec4f(across(pos.xy, texel, t), t, 1);
        }
        default: { return along(pos.xy, texel); }
    }
}
