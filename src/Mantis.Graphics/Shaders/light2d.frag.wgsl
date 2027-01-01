// See light2d.vert.wgsl. The shadow map holds the distance to the first solid for 1024 directions around a diamond,
// four in a texel, as parts of the radius.
@group(2) @binding(0)
var shadowMap: texture_2d<f32>;
@group(2) @binding(1)
var shadowSampler: sampler;

const columns: i32 = 1024;

fn blocker(column: i32, row: i32) -> f32 {
    let c = (column + columns) % columns;
    return textureLoad(shadowMap, vec2<i32>(c / 4, row), 0)[c % 4];
}

fn visibility(at: f32, row: i32, distance: f32, reach: f32) -> f32 {
    let low = floor(at);
    let near = f32(distance <= blocker(i32(low), row) + reach);
    let far = f32(distance <= blocker(i32(low) + 1, row) + reach);
    return mix(near, far, at - low);
}

fn turn(v: vec2<f32>) -> f32 {
    let x = v.x / max(abs(v.x) + abs(v.y), 1e-6);
    return select(3.0 + x, 1.0 - x, v.y >= 0.0);
}

const bayer = array<f32, 16>(0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0);

@fragment
fn main(@builtin(position) position: vec4<f32>, @location(0) @interpolate(flat) place: vec4<f32>,
        @location(1) @interpolate(flat) color: vec4<f32>, @location(2) @interpolate(flat) spot: vec4<f32>,
        @location(3) @interpolate(flat) shadow: vec4<f32>, @location(4) @interpolate(flat) origin: vec2<f32>) -> @location(0) vec4<f32> {
    let way = (position.xy - place.xy) / place.z;
    let distance = length(way);
    if (distance >= 1.0) { discard; }
    var light = pow(1.0 - distance, place.w);
    let along = select(vec2<f32>(1.0, 0.0), way / max(distance, 1e-6), distance > 1e-6);
    light *= smoothstep(spot.z, spot.w, dot(along, spot.xy));
    if (shadow.x >= 0.0) {
        let row = i32(shadow.x);
        let middle = turn(way) * f32(columns) / 4.0 - 0.5;
        // A lamp with a size is hidden bit by bit. Seen from this pixel it covers an angle that shrinks with the
        // distance, so look for blockers over the directions that lead past it.
        let spread = clamp(shadow.y / max(distance, 0.02), 0.0, 0.5) * f32(columns) / 6.0;
        var open = 0.0;
        if (spread == 0.0) {
            // A sharp lamp uses one direction. Keep the same rounding at dither thresholds.
            let visible = visibility(middle, row, distance, color.w);
            for (var i = 0; i < 9; i++) { open += visible; }
        } else {
            for (var i = -4; i <= 4; i++) {
                open += visibility(middle + f32(i) / 4.0 * spread, row, distance, color.w);
            }
        }
        light *= open / 9.0;
    }
    if (shadow.z > 0.0) {
        let cell = vec2<i32>(position.xy + origin) & vec2<i32>(3);
        light = floor(light * shadow.z + (bayer[cell.y * 4 + cell.x] + 0.5) / 16.0) / shadow.z;
    }
    return vec4<f32>(color.rgb * light, 0.0);
}
