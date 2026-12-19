var<private> mapRegion_1: vec4<f32>;
var<private> coord_1: vec4<f32>;
var<private> gl_FrontFacing_1: bool;
var<private> baseFactor_1: vec4<f32>;
var<private> albedo_1: vec4<f32>;
@group(2) @binding(0)
var baseMapTexture: texture_2d<f32>;
@group(2) @binding(1)
var baseMapSampler: sampler;

fn backFace_u0028_() -> bool {
    let _e19 = gl_FrontFacing_1;
    let _e21 = mapRegion_1[3u];
    return (_e19 == ((i32(_e21) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local: vec2<f32>;

    let _e22 = mapRegion_1[1u];
    let _e24 = (*bit);
    if ((i32(_e22) & _e24) != 0i) {
        let _e27 = coord_1;
        local = _e27.zw;
    } else {
        let _e29 = coord_1;
        local = _e29.xy;
    }
    let _e31 = local;
    return _e31;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e21 = mapRegion_1[0u];
    let _e23 = (*bit_1);
    return ((i32(_e21) & _e23) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base: vec4<f32>;
    var param: i32;
    var param_1: i32;
    var flags: i32;
    var mode: i32;
    var phi_115_: bool;
    var phi_130_: bool;

    let _e24 = baseFactor_1;
    let _e25 = albedo_1;
    base = (_e24 * _e25);
    param = 1i;
    let _e27 = hasMap_u0028_i1_u003b((&param));
    if _e27 {
        param_1 = 1i;
        let _e28 = mapUV_u0028_i1_u003b((&param_1));
        let _e29 = textureSample(baseMapTexture, baseMapSampler, _e28);
        let _e30 = base;
        base = (_e30 * _e29);
    }
    let _e33 = mapRegion_1[3u];
    flags = i32(_e33);
    let _e35 = flags;
    mode = (_e35 & 3i);
    let _e37 = flags;
    let _e39 = ((_e37 & 4i) == 0i);
    phi_115_ = _e39;
    if _e39 {
        let _e40 = backFace_u0028_();
        phi_115_ = _e40;
    }
    let _e42 = phi_115_;
    if _e42 {
        discard;
    }
    let _e43 = mode;
    let _e44 = (_e43 == 1i);
    phi_130_ = _e44;
    if _e44 {
        let _e46 = base[3u];
        let _e48 = mapRegion_1[2u];
        phi_130_ = (_e46 < _e48);
    }
    let _e51 = phi_130_;
    if _e51 {
        discard;
    }
    let _e52 = mode;
    if (_e52 != 2i) {
        base[3u] = 1f;
    }
    let _e55 = base;
    return _e55;
}

fn main_1() {
    let _e19 = mappedBase_u0028_();
    return;
}

@fragment
fn main(@location(14) @interpolate(flat) mapRegion: vec4<f32>, @location(1) coord: vec4<f32>, @builtin(front_facing) gl_FrontFacing: bool, @location(11) @interpolate(flat) baseFactor: vec4<f32>, @location(0) albedo: vec4<f32>) {
    mapRegion_1 = mapRegion;
    coord_1 = coord;
    gl_FrontFacing_1 = gl_FrontFacing;
    baseFactor_1 = baseFactor;
    albedo_1 = albedo;
    main_1();
}
