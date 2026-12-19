var<private> mapRegion_1: vec4<f32>;
var<private> gl_FrontFacing_1: bool;
var<private> baseFactor_1: vec4<f32>;
var<private> albedo_1: vec4<f32>;
@group(2) @binding(0)
var baseMapTexture: texture_2d<f32>;
@group(2) @binding(1)
var baseMapSampler: sampler;
var<private> coord_1: vec4<f32>;
var<private> currentClip_1: vec4<f32>;
var<private> previousClip_1: vec4<f32>;
var<private> motion: vec4<f32>;
var<private> gl_FragCoord_1: vec4<f32>;

fn main_1() {
    var flags: i32;
    var mode: i32;
    var back: bool;
    var alpha: f32;
    var local: vec2<f32>;
    var current: vec2<f32>;
    var previous: vec2<f32>;
    var local_1: vec4<f32>;

    let _e33 = mapRegion_1[3u];
    flags = i32(_e33);
    let _e35 = flags;
    mode = (_e35 & 3i);
    let _e37 = gl_FrontFacing_1;
    let _e38 = flags;
    back = (_e37 == ((_e38 & 8i) != 0i));
    let _e42 = flags;
    let _e45 = back;
    if (((_e42 & 4i) == 0i) && _e45) {
        discard;
    }
    let _e47 = mode;
    if (_e47 == 1i) {
        let _e50 = baseFactor_1[3u];
        let _e52 = albedo_1[3u];
        alpha = (_e50 * _e52);
        let _e55 = mapRegion_1[0u];
        if ((i32(_e55) & 1i) != 0i) {
            let _e60 = mapRegion_1[1u];
            if ((i32(_e60) & 1i) != 0i) {
                let _e64 = coord_1;
                local = _e64.zw;
            } else {
                let _e66 = coord_1;
                local = _e66.xy;
            }
            let _e68 = local;
            let _e69 = textureSample(baseMapTexture, baseMapSampler, _e68);
            let _e71 = alpha;
            alpha = (_e71 * _e69.w);
        }
        let _e73 = alpha;
        let _e75 = mapRegion_1[2u];
        if (_e73 < _e75) {
            discard;
        }
    }
    let _e77 = currentClip_1;
    let _e80 = currentClip_1[3u];
    current = (_e77.xy / vec2(_e80));
    let _e83 = previousClip_1;
    let _e86 = previousClip_1[3u];
    previous = (_e83.xy / vec2(max(_e86, 0.000001f)));
    let _e91 = previousClip_1[3u];
    if (_e91 > 0.000001f) {
        let _e93 = current;
        let _e94 = previous;
        let _e95 = (_e93 - _e94);
        let _e97 = gl_FragCoord_1[2u];
        local_1 = vec4<f32>(_e95.x, _e95.y, _e97, 1f);
    } else {
        let _e102 = gl_FragCoord_1[2u];
        local_1 = vec4<f32>(0f, 0f, _e102, 0.5f);
    }
    let _e104 = local_1;
    motion = _e104;
    return;
}

@fragment
fn main(@location(3) @interpolate(flat) mapRegion: vec4<f32>, @builtin(front_facing) gl_FrontFacing: bool, @location(2) @interpolate(flat) baseFactor: vec4<f32>, @location(0) albedo: vec4<f32>, @location(1) coord: vec4<f32>, @location(4) currentClip: vec4<f32>, @location(5) previousClip: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    mapRegion_1 = mapRegion;
    gl_FrontFacing_1 = gl_FrontFacing;
    baseFactor_1 = baseFactor;
    albedo_1 = albedo;
    coord_1 = coord;
    currentClip_1 = currentClip;
    previousClip_1 = previousClip;
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e17 = motion;
    return _e17;
}
