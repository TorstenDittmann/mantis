// Screen interface program: distance-field glyphs, images, rounded panels with borders, lines, arcs and polygons. See ui.vert.wgsl.
@group(2) @binding(0)
var uiTexture: texture_2d<f32>;
@group(2) @binding(1)
var uiSampler: sampler;

// The share of a pixel covered by a band this wide, seen from this far off its center line.
fn band(distance: f32, half: f32, pixel: f32) -> f32 {
    return clamp((distance + half) / pixel + 0.5, 0.0, 1.0) - clamp((distance - half) / pixel + 0.5, 0.0, 1.0);
}

fn segmentDistance(p: vec2<f32>, a: vec2<f32>, b: vec2<f32>) -> f32 {
    let line = b - a;
    let t = dot(p - a, line);
    // Measure from the shared point itself, so two segments agree exactly around their join.
    if (t <= 0.0) { return length(p - a); }
    if (t >= dot(line, line)) { return length(p - b); }
    return abs(line.x * (p.y - a.y) - line.y * (p.x - a.x)) / length(line);
}

// A segment of a polyline draws only the pixels nearest to it, so neighbors never blend twice.
// The small bias moves the border between them off pixel centers, where rounding could go either way.
fn lineCoverage(p: vec2<f32>, a: vec2<f32>, b: vec2<f32>, around: vec4<f32>, flags: i32, half: f32, pixel: f32) -> f32 {
    let own = segmentDistance(p, a, b);
    let bias = pixel * 0.013;
    let before = (flags & 1) != 0;
    let after = (flags & 2) != 0;
    if (before && segmentDistance(p, around.xy, a) <= own + bias) { return 0.0; }
    if (after && segmentDistance(p, b, around.zw) + bias < own) { return 0.0; }
    let line = b - a;
    let span = length(line);
    if ((flags & 4) == 0 || span == 0.0) { return band(own, half, pixel); }
    let along = dot(p - a, line) / span;
    var distance = own;
    var ends = 1.0;
    if (!before) {
        ends = clamp(along / pixel + 0.5, 0.0, 1.0);
        if (along < 0.0) { distance = abs(line.x * (p.y - a.y) - line.y * (p.x - a.x)) / span; }
    }
    if (!after) {
        ends += clamp((span - along) / pixel + 0.5, 0.0, 1.0) - 1.0;
        if (along > span) { distance = abs(line.x * (p.y - a.y) - line.y * (p.x - a.x)) / span; }
    }
    return band(distance, half, pixel) * max(ends, 0.0);
}

fn arcCoverage(offset: vec2<f32>, radius: f32, half: f32, shape: vec4<f32>, kind: f32, pixel: f32) -> f32 {
    let along = band(length(offset) - radius, half, pixel);
    if (kind == -16.0) { return along; }
    // Mirror the arc onto one side of its middle. Then only one end is left.
    let q = vec2<f32>(dot(offset, shape.xy), abs(offset.y * shape.x - offset.x * shape.y));
    let inside = q.x * shape.w - q.y * shape.z;
    if (kind == -18.0) {
        if (inside >= 0.0) { return along; }
        return band(length(q - shape.zw * radius), half, pixel);
    }
    // Opposite the end, the line through it is not a border.
    if (dot(q, shape.zw) <= 0.0) { return select(0.0, along, inside >= 0.0); }
    return along * clamp(inside / pixel + 0.5, 0.0, 1.0);
}

fn displayColor(linear: vec3<f32>) -> vec3<f32> {
    let c = clamp(linear, vec3<f32>(0.0), vec3<f32>(1.0));
    return select(1.055 * pow(c, vec3<f32>(1.0 / 2.4)) - 0.055, 12.92 * c, c <= vec3<f32>(0.0031308));
}

@fragment
fn main(@builtin(position) pixelCenter: vec4<f32>, @location(0) color: vec4<f32>, @location(1) uv: vec2<f32>, @location(2) local: vec2<f32>,
        @location(3) @interpolate(flat) shape: vec4<f32>, @location(4) @interpolate(flat) extra: vec4<f32>,
        @location(5) screen: vec2<f32>, @location(6) @interpolate(flat) clip: vec4<f32>,
        @location(7) @interpolate(flat) place: vec4<f32>) -> @location(0) vec4<f32> {
    // Sample and take derivatives in uniform control flow, then choose the result.
    let texel = textureSample(uiTexture, uiSampler, uv);
    let size = vec2<f32>(textureDimensions(uiTexture));
    let texels = fwidth(uv * size);
    let unitsPerPixel = fwidth(local);

    // Glyph: texels per screen pixel set the edge width at any size.
    let pixelsPerTexel = 1.0 / max(0.5 * (texels.x + texels.y), 1e-5);
    let distance = (texel.r - 0.5) * extra.y + extra.z;
    let glyph = vec4<f32>(color.rgb, color.a * clamp(distance * pixelsPerTexel + 0.5, 0.0, 1.0));

    // Panel: a rounded box's signed distance, negative inside, in logical units.
    let half = shape.xy;
    let radius = min(shape.z, min(half.x, half.y));
    let q = abs(local) - half + vec2<f32>(radius);
    let edge = length(max(q, vec2<f32>(0.0))) + min(max(q.x, q.y), 0.0) - radius;
    let pixel = max(0.7071 * length(unitsPerPixel), 1e-5);
    let fill = clamp(0.5 - edge / pixel, 0.0, 1.0);
    let border = select(0.0, clamp(0.5 + (edge + shape.w) / pixel, 0.0, 1.0), shape.w > 0.0);
    let mixed = mix(color, extra, border);
    let panel = vec4<f32>(mixed.rgb, mixed.a * fill);

    // Lines and arcs keep the logical size of a pixel in extra.zw. Interpolated positions differ a little
    // between segments, and this one does not, so a pixel on a join belongs to exactly one of them.
    let at = pixelCenter.xy * extra.zw;

    var result = panel;
    if (extra.x == -1.0) {
        result = glyph;
    } else if (extra.x == -2.0) {
        result = texel * color;
        // A camera view. Its texture gave linear light.
        if (extra.y == 1.0) { result = vec4<f32>(displayColor(texel.rgb) * color.rgb, color.a); }
    } else if (extra.x == -20.0) {
        result = vec4<f32>(color.rgb, color.a * clamp(local.x, 0.0, 1.0));
    } else if (extra.x <= -16.0) {
        result = vec4<f32>(color.rgb, color.a * arcCoverage(at - place.xy, place.z, extra.y, shape, extra.x, extra.w));
    } else if (extra.x <= -8.0) {
        result = vec4<f32>(color.rgb, color.a * lineCoverage(at, place.xy, place.zw, shape,
            i32(-8.0 - extra.x), extra.y, extra.w));
    }
    // Clip rectangle, top above bottom in clip space.
    let inside = screen.x >= clip.x && screen.x <= clip.z && screen.y <= clip.y && screen.y >= clip.w;
    return vec4<f32>(result.rgb, select(0.0, result.a, inside));
}
