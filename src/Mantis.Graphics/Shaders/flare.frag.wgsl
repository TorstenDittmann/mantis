// One part of a lens flare. See flare.vert.wgsl and Mantis.Rendering.FlareShape. Every shape is zero at the edge of its quad.
const PI: f32 = 3.141592653589793;

// How far outside a hexagon with a corner on the right a point lies, 1 on its edge.
fn blades(p: vec2<f32>) -> f32 {
    let q = abs(p);
    return max(q.x * 0.8660254 + q.y * 0.5, q.y) / 0.8660254;
}

fn halo(r: f32, middle: f32) -> f32 {
    let d = (r - middle) / 0.045;
    return exp(-d * d);
}

@fragment
fn main(@builtin(position) position: vec4<f32>, @location(0) @interpolate(flat) color: vec3<f32>,
        @location(1) @interpolate(flat) shape: vec2<f32>, @location(2) @interpolate(linear) at: vec2<f32>) -> @location(0) vec4<f32> {
    let r = length(at);
    let inside = max(1.0 - r, 0.0);
    var light = vec3<f32>(0.0);
    switch i32(shape.x + 0.5) {
        case 0: { light = vec3<f32>(inside * inside * inside / (1.0 + 20.0 * r * r)); }
        case 1: {
            let across = max(1.0 - at.y * at.y, 0.0);
            let along = max(1.0 - abs(at.x), 0.0);
            light = vec3<f32>(across * across * across * along * along * along);
        }
        case 2: {
            // Rays get thinner outward, and every second one is shorter.
            let turn = atan2(at.y, at.x) + 0.35;
            let half = 0.5 * shape.y;
            let ray = pow(abs(cos(half * turn)), 14.0 + 90.0 * r);
            let long = 0.7 + 0.3 * cos(turn * max(floor(half), 1.0) * 2.0 / 3.0);
            let reach = max(1.0 - r / long, 0.0);
            light = vec3<f32>(ray * reach * reach * reach / (1.0 + 6.0 * r));
        }
        case 3: {
            let d = blades(at);
            light = vec3<f32>((0.45 + 0.55 * smoothstep(0.3, 0.9, d)) * (1.0 - smoothstep(0.88, 1.0, d)));
        }
        default: { light = vec3<f32>(halo(r, 0.9), halo(r, 0.86), halo(r, 0.81)) * smoothstep(1.0, 0.95, r); }
    }
    return vec4<f32>(color * light, 0.0);
}
