var<private> currentClip_1: vec4<f32>;
var<private> previousClip_1: vec4<f32>;
var<private> motion: vec4<f32>;
var<private> gl_FragCoord_1: vec4<f32>;

fn main_1() {
    var current: vec2<f32>;
    var previous: vec2<f32>;
    var local: vec4<f32>;

    let _e13 = currentClip_1;
    let _e16 = currentClip_1[3u];
    current = (_e13.xy / vec2(_e16));
    let _e19 = previousClip_1;
    let _e22 = previousClip_1[3u];
    previous = (_e19.xy / vec2(max(_e22, 0.000001f)));
    let _e27 = previousClip_1[3u];
    if (_e27 > 0.000001f) {
        let _e29 = current;
        let _e30 = previous;
        let _e31 = (_e29 - _e30);
        let _e33 = gl_FragCoord_1[2u];
        local = vec4<f32>(_e31.x, _e31.y, _e33, 1f);
    } else {
        let _e38 = gl_FragCoord_1[2u];
        local = vec4<f32>(0f, 0f, _e38, 0.5f);
    }
    let _e40 = local;
    motion = _e40;
    return;
}

@fragment
fn main(@location(4) currentClip: vec4<f32>, @location(5) previousClip: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    currentClip_1 = currentClip;
    previousClip_1 = previousClip;
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e7 = motion;
    return _e7;
}
